[CmdletBinding()]
param(
    [Parameter(Mandatory, ParameterSetName='Origin')][uri]$Discovery,
    [Parameter(Mandatory, ParameterSetName='Installed')][string]$GamePath,
    [switch]$Tls12
)

$ErrorActionPreference = 'Stop'
if ($PSCmdlet.ParameterSetName -eq 'Installed') {
    $config = Join-Path $GamePath 'BepInEx/config/net.kromarec.patch.cfg'
    $backend = $false
    $origins = @(foreach ($line in Get-Content -LiteralPath $config) {
        if ($line -match '^\s*\[([^]]+)\]') { $backend = $Matches[1] -eq 'Backend' }
        elseif ($backend -and $line -match '^\s*BaseUrl\s*=\s*(.+?)\s*$') { $Matches[1] }
    })
    if ($origins.Count -ne 1) { throw 'Expected one Backend.BaseUrl in the installed config.' }
    $Discovery = [uri]$origins[0]
}
if (!$Discovery.IsAbsoluteUri -or $Discovery.Scheme -ne 'https' -or
    $Discovery.UserInfo -or $Discovery.PathAndQuery -ne '/' -or $Discovery.Fragment) {
    throw 'Supply a bare HTTPS discovery origin.'
}
$curl = (Get-Command curl.exe -CommandType Application).Source
$version = (& $curl -q --version) -join ' '
if ($version -notmatch 'Schannel') {
    throw 'This check requires curl.exe with Schannel.'
}
# Capture stderr privately. Emit only a status, an exit code and a fixed verdict.
$ErrorActionPreference = 'Continue'
$protocol = @()
if ($Tls12) { $protocol = @('--tlsv1.2','--tls-max','1.2') }
$output = @(& $curl -q @protocol --noproxy '*' --connect-timeout 5 --max-time 15 --silent --show-error --output NUL --write-out '%{http_code}' --url $Discovery.AbsoluteUri 2>&1)
$exitCode = $LASTEXITCODE
$detail = ($output | ForEach-Object { $_.ToString() }) -join ' '
$status = if ($exitCode -eq 0 -and $detail -match '^\d{3}$') { $detail } else { '000' }
$stage = if ($exitCode -eq 0 -and $status -eq '200') { 'HTTP_RESPONSE' }
    elseif ($exitCode -eq 0 -and $status -in @('401','403')) { 'AUTHENTICATION_OR_AUTHORIZATION' }
    elseif ($exitCode -eq 0) { 'HTTP_ERROR' }
    elseif ($exitCode -eq 6) { 'DNS_FAILURE' }
    elseif ($exitCode -eq 7) { 'TCP_FAILURE' }
    elseif ($exitCode -eq 28) { 'TIMEOUT' }
    elseif ($detail -match 'SEC_E_WRONG_PRINCIPAL|CERT_E_CN_NO_MATCH|0x80090322|0x800B010F|subject name does not match') { 'TLS_HOSTNAME_MISMATCH' }
    elseif ($detail -match 'CRYPT_E_NO_REVOCATION_CHECK|0x80092012') { 'REVOCATION_CHECK_UNAVAILABLE' }
    elseif ($detail -match 'SEC_E_UNTRUSTED_ROOT|0x80090325') { 'UNTRUSTED_ROOT' }
    elseif ($detail -match 'CERT_E_EXPIRED|SEC_E_CERT_EXPIRED|0x800B0101') { 'CERTIFICATE_DATE_INVALID' }
    elseif ($detail -match 'CERT_E_CHAINING|0x800B010A') { 'INCOMPLETE_CHAIN' }
    elseif ($exitCode -eq 60) { 'CERTIFICATE_VALIDATION_FAILED' }
    elseif ($exitCode -eq 35) { 'TLS_HANDSHAKE_FAILED' }
    else { 'TRANSPORT_ERROR' }
"SCHANNEL=$stage CURL_EXIT=$exitCode HTTP=$status"

if ($PSCmdlet.ParameterSetName -eq 'Installed') {
    $log = Join-Path $GamePath 'BepInEx/LogOutput.log'
    if (Test-Path -LiteralPath $log -PathType Leaf) {
        $endpoint = [regex]::Escape("$($Discovery.IdnHost):$($Discovery.Port)")
        $state = 'UNKNOWN'
        foreach ($line in Get-Content -LiteralPath $log -Tail 2000) {
            if ($line -match 'Discovery GET via HTTPS to ') {
                $state = if ($line -match "Discovery GET via HTTPS to $endpoint\.") { 'STARTED' } else { 'OTHER_ORIGIN' }
            } elseif ($state -eq 'STARTED' -and $line -match 'RecNet discovery: service origins accepted') {
                $state = 'DIRECTORY_ACCEPTED'
            } elseif ($state -eq 'STARTED' -and $line -match 'Discovery failed before HTTP') {
                $state = 'TRANSPORT_FAILED'
            } elseif ($state -eq 'TRANSPORT_FAILED' -and $line -match 'LegacyTlsAuthentication\.NotifyServerCertificate') {
                $state = 'CERTIFICATE_STAGE_OBSERVED'
            }
        }
        "LAST_LOG_DISCOVERY=$state"
        if ($stage -eq 'HTTP_RESPONSE' -and $state -eq 'CERTIFICATE_STAGE_OBSERVED') {
            'Windows accepted this origin. Check the game trust policy and the certificate served at the time of the logged request.'
        }
    }
}
