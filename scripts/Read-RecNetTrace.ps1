[CmdletBinding()]
param([string]$GamePath = 'C:\Games\KromaRec-20230414', [string]$PlayerLog)
$ErrorActionPreference = 'Stop'
# Fixed labels only. The original log can contain credentials.
$markers = [ordered]@{
    'Loading \[KromaRec-Patch 0\.7\.5\]' = 'loader-075'
    'Discovery original callback threw' = 'callback-threw'
    'Directory accepted, .* services=36' = 'directory-36'
    'Directory accepted, .* services=33' = 'directory-33'
    'Discovery failed, HTTP status' = 'discovery-http-error'
    'Discovery validation failed' = 'validation-exception'
    'Discovery callback returned, present=False' = 'callback-absent'
    'CertificateExpiredException|certificate_expired\(45\)' = 'certificate-expired'
    'CertificateNotYetValidException' = 'certificate-not-yet-valid'
    'certificate_revoked\(44\)|RevocationStatusUnknown|OfflineRevocation' = 'revocation-error'
    'unknown_ca\(48\)|UntrustedRoot|PartialChain' = 'issuer-error'
    'RemoteCertificateNameMismatch' = 'hostname-mismatch'
    'bad_certificate\(42\)' = 'bad-certificate'
    'unsupported_certificate\(43\)' = 'unsupported-certificate'
    'handshake_failure\(40\)' = 'handshake-failed'
    'BestHTTP\.SecureProtocol\..*TlsClientProtocol' = 'bc-handshake'
    'System\.Net\.Security\.SslStream' = 'sslstream-frame'
    'CDMLNBEJKKH[.:]+GPGHDDABLEF' = 'factory-frame'
    '(CDMLNBEJKKH|FACHPIFDBPF)[.:]+ctor' = 'constructor-frame' 
    'Loading \[KromaRec-Patch 0\.7\.4\]' = 'loader-074'
    'Discovery callback returned, .*accepted=False' = 'directory-not-accepted'
    'Discovery callback returned, .*accepted=True' = 'callback-accepted'
    'BestHTTP\.OnBeforeHeaderSendDelegate[:.]Invoke' = 'header-delegate-frame'
    'Running => PreparingToExit' = 'exit-start'
    'PreparingToExit => ReadyForExit' = 'exit-ready'
    'VoiceClient.*Error disconnecting' = 'voice-disconnect-error'
    'PUNClient.*Error disconnecting' = 'pun-disconnect-error'
    'Uploading Crash Report' = 'crash-report-message'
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
$logs = [ordered]@{ Loader = (Join-Path $GamePath 'BepInEx/LogOutput.log') }
if ($PlayerLog) { $logs['Unity'] = $PlayerLog }
foreach ($source in $logs.Keys) {
    $lineNumber = 0
    foreach ($line in [IO.File]::ReadLines((Get-Item -LiteralPath $logs[$source]).FullName)) {
        $lineNumber++
        if ($source -eq 'Loader' -and $line -cmatch 'Discovery TLS (dispatch|completion) alternate=(on|off|unknown|missing|null|unavailable) custom=(?:missing|null|unavailable|pending|(?:native|wrapper)\.[A-Za-z0-9._+`]{1,160}) manager=(?:missing|null|unavailable|pending|(?:native|wrapper)\.[A-Za-z0-9._+`]{1,160}) validator=(?:missing|null|unavailable|pending|(?:native|wrapper)\.[A-Za-z0-9._+`]{1,160}) defaultValidator=(?:missing|null|unavailable|pending|(?:native|wrapper)\.[A-Za-z0-9._+`]{1,160}) exception=(?:missing|null|unavailable|pending|(?:native|wrapper)\.[A-Za-z0-9._+`]{1,160})\s*$') {
            "$source L$lineNumber $($Matches[0].Trim())"
        }
        foreach ($pattern in $markers.Keys) {
            if ($line -cmatch $pattern) { "$source L$lineNumber $($markers[$pattern])" }
        }
    }
}
