[CmdletBinding()]
param(
    [string]$GamePath = 'C:\Games\KromaRec-20230414',
    [string]$PlayerLog = "$env:USERPROFILE\AppData\LocalLow\Against Gravity\Rec Room\Player.log"
)
$ErrorActionPreference = 'Stop'
$root = (Get-Item -LiteralPath $GamePath).FullName
$loader = Get-Item -LiteralPath (Join-Path $root 'BepInEx/LogOutput.log')
$unity = Get-Item -LiteralPath $PlayerLog
$interop = Join-Path $root 'BepInEx/interop'
Add-Type -LiteralPath (Join-Path $root 'BepInEx/core/Mono.Cecil.dll')
# Re-read the installed proxies so that an old source-tree report cannot be mistaken for this build.
$events = @(& (Join-Path $PSScriptRoot 'Read-RecNetTrace.ps1') -GamePath $root -PlayerLog $unity.FullName)
$observed = @(foreach ($eventLine in $events) {
    foreach ($hit in [regex]::Matches($eventLine, ' (?:custom|manager)=native\.([A-Za-z0-9._+`]+)')) {
        $hit.Groups[1].Value
    }
})
$signatures = & (Join-Path $PSScriptRoot 'Get-RecNetSignatures.ps1') -InteropPath $interop -ObservedTypes $observed
$output = Join-Path (Split-Path -Parent $PSScriptRoot) 'native-evidence-076.txt'
$report = @(
    'Local metadata and event labels only. File-local line numbers. No automatic upload.'
    if (!($events -match ' loader-076$')) { 'CHECK no 0.7.6 loader banner found' }
    if (!($events -match ' Discovery TLS dispatch ')) { 'CHECK no HTTPS snapshot. Confirm Debug and Discovery.' }
    if ([Math]::Abs(($loader.LastWriteTimeUtc - $unity.LastWriteTimeUtc).TotalMinutes) -gt 10) {
        'CHECK log modification times differ by over ten minutes. Verify same launch.'
    }
    if ($observed.Count -gt 0 -and !($signatures -match '^TLS CLASS MATCH ')) {
        'CHECK native class not matched by wrapper name. Obfuscation or stripping possible.'
    }
    $events
    'Static declarations only. SCAN FAILED or missing declarations are inconclusive.'
    $signatures | Where-Object { $_ -match '^(SCAN |TLS |UNRESOLVED |.*::(NotifyServerCertificate|GPGHDDABLEF|\.ctor|get_CurrentUri|get_Exception|Connect|Invoke|MoveNext)\()' }
)
$report | Set-Content -LiteralPath $output -Encoding UTF8
Write-Output "Review $output before sharing."
