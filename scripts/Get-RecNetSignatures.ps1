# The caller loads the pinned Mono.Cecil from the verified BepInEx installation.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$InteropPath)
$ErrorActionPreference = 'Stop'
$targets = [ordered]@{
    'CDMLNBEJKKH' = @('.ctor','GPGHDDABLEF')
    'FACHPIFDBPF' = @('.ctor')
    'NDFLHBFOIGB' = @('CEKNNIFPOPG')
    'NDFLHBFOIGB/CNKMFIAEBDB' = @('MoveNext')
    'NOEJICCJIPP' = @('KJMINOEBABI')
    'CHNLCOIEBMH/MALENFONBBN' = @('Invoke')
}
$found = @{}
'Generated wrapper declarations only. Overloads do not establish native call arguments.'
foreach ($file in Get-ChildItem -LiteralPath $InteropPath -Filter '*.dll' -File |
         Where-Object { $_.BaseName -match '^(Assembly-CSharp|RecRoom|RecNet|BestHTTP)' }) {
    $assembly = $null
    try {
        $assembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($file.FullName)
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
        Write-Warning "Unable to inspect $($file.Name) for optional startup signatures."
    } finally { if ($assembly) { $assembly.Dispose() } }
}
foreach ($name in $targets.Keys) {
    foreach ($member in $targets[$name]) {
        if (!$found.ContainsKey("${name}::$member")) { "UNRESOLVED ${name}::$member" }
    }
}
