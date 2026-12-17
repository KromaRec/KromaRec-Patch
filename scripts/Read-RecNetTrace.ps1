# Output only recognized fixed events and bounded fields, never raw log lines.
[CmdletBinding()]
param([string]$GamePath = 'C:\Games\KromaRec-20230414')
$ErrorActionPreference = 'Stop'
$log = Join-Path $GamePath 'BepInEx/LogOutput.log'
$pathPattern = '(?:/api/gamesight/event|/api/gameconfigs/v1/all|/api/config/v1/amplitude|/data/event|other|duplicate|empty)'
$entry = 'enter=(?:factory|CD-ctor|FA-ctor) id=\d{1,2} method=(?:GET|POST|other) (?:input=null|absolute=(?:True|False) path=' + $pathPattern + ' original=(?:empty|authority|multiple|rooted|other) suffix=(?:True|False)(?: scheme=(?:http|https|other) host=(?:api\.rec\.test|datacollection\.rec\.test|ns\.rec\.test|API|DataCollection|other) port=-?\d{1,5} managedAgree=(?:True|False) originMatch=(?:unknown|yes|no) canonical=(?:True|False))?)'
$eventPattern = '\[KR-URI\] (?:unavailable|seq=\d{1,8} thread=\d{1,10} (?:installed targets=3|callback=(?:forward|reject|returned) generation=\d{1,8}|read-failed|return=\d{1,2}|' + $entry + '))\s*$'
$markers = [ordered]@{
    'Loading \[KromaRec-Patch 0\.7\.2\]' = 'loader-072'
    'Directory accepted, API http port' = 'directory-http'
    'Directory accepted, API https port' = 'directory-https'
    'Discovery callback returned, present=True, forwarded=True' = 'callback-present-forwarded'
    'Invalid URI scheme' = 'invalid-scheme'
    'Failed to construct Web request' = 'construct-failed'
    'error code: notebook' = 'notebook'
    'Connection refused' = 'tcp-refused'
    'unexpected_message\(10\)' = 'tls-alert-10'
    'NullReferenceException' = 'null-reference'
    'KeyNotFoundException' = 'missing-key'
}
$lineNumber = 0
foreach ($line in [IO.File]::ReadLines((Get-Item -LiteralPath $log).FullName)) {
    $lineNumber++
    if ($line -cmatch $eventPattern) { "L$lineNumber $($Matches[0].Trim())"; continue }
    if ($line -cmatch ('BestHTTP dispatch (https?) port (\d{1,5}) (' + $pathPattern + ')\s*$')) {
        "L$lineNumber dispatch $($Matches[1]) port=$($Matches[2]) path=$($Matches[3])"
        continue
    }
    foreach ($pattern in $markers.Keys) {
        if ($line -cmatch $pattern) { "L$lineNumber $($markers[$pattern])"; break }
    }
}
