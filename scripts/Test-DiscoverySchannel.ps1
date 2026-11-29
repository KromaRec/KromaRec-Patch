[CmdletBinding()]
param([Parameter(Mandatory)][uri]$Discovery)

$ErrorActionPreference = 'Stop'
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
$output = @(& $curl -q --noproxy '*' --connect-timeout 5 --max-time 15 --silent --show-error --output NUL --write-out '%{http_code}' --url $Discovery.AbsoluteUri 2>&1)
$exitCode = $LASTEXITCODE
$detail = ($output | ForEach-Object { $_.ToString() }) -join ' '
$status = if ($exitCode -eq 0 -and $detail -match '^\d{3}$') { $detail } else { '000' }
$stage = if ($exitCode -eq 0) { 'HTTP_RESPONSE' }
    elseif ($detail -match 'CRYPT_E_NO_REVOCATION_CHECK|0x80092012') { 'REVOCATION_CHECK_UNAVAILABLE' }
    elseif ($detail -match 'SEC_E_UNTRUSTED_ROOT|0x80090325') { 'UNTRUSTED_ROOT' }
    else { 'TRANSPORT_ERROR' }
"SCHANNEL=$stage CURL_EXIT=$exitCode HTTP=$status"
