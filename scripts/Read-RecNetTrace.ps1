[CmdletBinding()]
param([string]$GamePath = 'C:\Games\KromaRec-20230414')
$ErrorActionPreference = 'Stop'
# Fixed labels only. The original log can contain credentials.
$markers = [ordered]@{
    'Loading \[KromaRec-Patch 0\.7\.3\]' = 'loader-073'
    'RecNet constructor and factory hooks disabled' = 'plugin-load-complete-hooks-off'
    'Discovery GET https://' = 'https-discovery'
    'Discovery GET http://' = 'http-discovery'
    'Discovery failed before HTTP' = 'transport-failed'
    'Discovery rejected' = 'directory-rejected'
    'Directory accepted, API http port' = 'directory-http'
    'Directory accepted, API https port' = 'directory-https'
    'Discovery callback returned, present=True, forwarded=True' = 'callback-returned'
    'LegacyTlsAuthentication.NotifyServerCertificate' = 'certificate-handler'
    'user_canceled\(90\)' = 'alert-90'
    'Invalid URI scheme' = 'invalid-scheme'
    'Failed to construct Web request' = 'construct-failed'
    'error code: notebook' = 'notebook'
    'Connection refused' = 'tcp-refused'
    'unexpected_message\(10\)' = 'tls-alert-10'
    'error code: summer' = 'summer'
    'NullReferenceException' = 'null-reference'
    'KeyNotFoundException' = 'missing-key'
    'Match ticket accepted=True' = 'ticket-parsed'
    'BestHTTP dispatch .* /api/gameconfigs/v1/all' = 'gameconfigs-dispatch'
    'BestHTTP dispatch .* /api/config/v1/amplitude' = 'amplitude-dispatch'
    'BestHTTP dispatch .* /api/gamesight/event' = 'gamesight-dispatch'
}
$lineNumber = 0
$log = Join-Path $GamePath 'BepInEx/LogOutput.log'
foreach ($line in [IO.File]::ReadLines((Get-Item -LiteralPath $log).FullName)) {
    $lineNumber++
    foreach ($pattern in $markers.Keys) {
        if ($line -cmatch $pattern) { "L$lineNumber $($markers[$pattern])" }
    }
}
