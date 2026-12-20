# The caller loads the pinned Mono.Cecil from the verified BepInEx installation.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$InteropPath)
$ErrorActionPreference = 'Stop'
$targets = [ordered]@{
    'Org.BouncyCastle.Crypto.Tls.LegacyTlsAuthentication' = @('NotifyServerCertificate')
    'BestHTTP.SecureProtocol.Org.BouncyCastle.Crypto.Tls.LegacyTlsAuthentication' = @('NotifyServerCertificate')
    'BestHTTP.HTTPManager' = @('get_DefaultCertificateVerifyer','get_DefaultCertificateVerifier','get_UseAlternateSSLDefaultValue','get_UseAlternateSSLDefault','get_DefaultServerCertificateValidator')
    'BestHTTP.HTTPRequest' = @('get_CustomCertificateVerifyer','get_CustomCertificateVerifier','get_Exception','get_CurrentUri','get_UseAlternateSSL','get_CustomServerCertificateValidator')
    'BestHTTP.OnBeforeHeaderSendDelegate' = @('Invoke')
    'BestHTTP.HTTPConnection' = @('Connect')
    'CDMLNBEJKKH' = @('.ctor','GPGHDDABLEF')
    'FACHPIFDBPF' = @('.ctor')
    'NDFLHBFOIGB' = @('CEKNNIFPOPG')
    'NDFLHBFOIGB/CNKMFIAEBDB' = @('MoveNext')
    'NOEJICCJIPP' = @('KJMINOEBABI')
    'CHNLCOIEBMH/MALENFONBBN' = @('Invoke')
}
$found = @{}
$tlsCount = 0
$contract = '(ICertificateVerif(yer|ier)|TlsAuthentication|ServerCertificateValidat(or|ion)|ICertificateValidator)$'
$policy = 'CertificateVerif|CertificateValid|AlternateSSL|TrustAnchor|TrustedRoot|RootCert|TrustStore|X509Store|CheckRevocation|HostnameVerif|CertificatePinn|CertificateHandler|X509ChainPolicy|RevocationMode|TlsClientFactory|TlsClientHandler|ValidateServerCertificate|VerifyServerCertificate|OnCertificateValidate'
'TLS inventory lists candidates only. No runtime values or verifier methods are read or called.' 
'Generated wrapper declarations only. Overloads do not establish native call arguments.'
$primary = '^(Assembly-CSharp|RecRoom|RecNet|BestHTTP|BouncyCastle|Il2CppBestHTTP|Il2CppOrg|Il2CppSystem$|Org\.BouncyCastle)'
foreach ($file in Get-ChildItem -LiteralPath $InteropPath -Filter '*.dll' -File) {
    $assembly = $null
    try {
        $assembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($file.FullName)
        if ($file.BaseName -notmatch $primary -and
            !($assembly.MainModule.AssemblyReferences.Name -match 'BestHTTP|BouncyCastle')) { continue }
        "SCAN $($file.Name) MVID=$($assembly.MainModule.Mvid)"
        $scanShape = $file.BaseName -match 'BestHTTP|BouncyCastle' -or
            ($assembly.MainModule.GetTypeReferences().Name -contains 'X509CertificateStructure')
        foreach ($candidate in $assembly.MainModule.GetTypes()) {
            $name = $candidate.FullName
            $interfaces = foreach ($entry in $candidate.Interfaces) {
                if ($entry.InterfaceType.FullName -match $contract) { $entry.InterfaceType.FullName }
            }
            # Generated wrappers can lose their managed interface list. Match
            # verifier-shaped methods only in modules referencing TLS metadata.
            $shape = $false
            if ($scanShape -and !$interfaces -and $candidate.HasMethods) {
                foreach ($m in $candidate.Methods) {
                    if ($m.ReturnType.FullName -eq 'System.Boolean' -and $m.Parameters.Count -le 3 -and
                        $m.FullName -match 'X509CertificateStructure' -and $m.FullName -match 'System\.Uri') {
                        $shape = $true
                        "TLS SHAPE $($m.FullName)"
                    }
                }
            }
            if (!$shape -and !$interfaces -and $candidate.BaseType.FullName -notmatch $contract -and $name -notmatch $contract -and $name -notmatch $policy -and
                $name -notmatch '^BestHTTP\.(HTTPManager|HTTPRequest|HTTPConnection)$') { continue }
            $tlsCount++
            "TLS TYPE $($file.Name) $name base=$($candidate.BaseType.FullName) interfaces=$($interfaces -join ',')"
            foreach ($field in $candidate.Fields) {
                if ($field.Name -notmatch '^Native(FieldInfo|MethodInfo)' -and
                    ($field.Name -match $policy -or $field.FieldType.FullName -match $contract)) {
                    "TLS FIELD $($field.FullName)"
                }
            }
            foreach ($method in $candidate.Methods) {
                if ($method.ReturnType.FullName -match $contract -or
                    ($method.Name -eq '.ctor' -and $name -match $contract) -or
                    $method.Name -match $policy -or $method.Name -match '^(IsValid|Validate|NotifyServerCertificate|GetAuthentication)$' -or
                    ($interfaces -and $method.ReturnType.FullName -eq 'System.Boolean')) {
                    "TLS MEMBER $($method.FullName)"
                }
            }
        }
        foreach ($name in $targets.Keys) {
            $type = $assembly.MainModule.GetType($name)
            if (!$type) { continue }
            foreach ($method in $type.Methods) {
                if ($targets[$name] -cnotcontains $method.Name) { continue }
                if ($method.Name -eq '.ctor' -and $method.Parameters.Count -eq 1 -and
                    $method.Parameters[0].ParameterType.FullName -eq 'System.IntPtr') { continue }
                $found["${name}::$($method.Name)"] = $true
                $params = foreach ($arg in $method.Parameters) { "$($arg.ParameterType.FullName) $($arg.Name)" }
                "$($file.Name) $($method.ReturnType.FullName) ${name}::$($method.Name)($($params -join ', '))"
            }
        }
    } catch {
        "SCAN FAILED $($file.Name)"
        Write-Warning "Unable to inspect $($file.Name) for optional startup signatures."
    } finally { if ($assembly) { $assembly.Dispose() } }
}
foreach ($name in $targets.Keys) {
    foreach ($member in $targets[$name]) {
        if (!$found.ContainsKey("${name}::$member")) { "UNRESOLVED ${name}::$member" }
    }
}
"TLS candidate type count=$tlsCount. Missing metadata is inconclusive."
