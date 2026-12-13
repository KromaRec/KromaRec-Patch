# Native acceptance on Windows x64

Use an authorized 20230414 installation, matching loader, Unity 2020.3.33f1 and genuine local wrappers. Preserve platform and certificate protections. Do not attach unsupported tools to the game.

## Prepare a clean run

1. Close the game and installers. In the extracted root use x64 PowerShell. Verify the SHA256SUMS before building. Keep the report and the printed DLL hash for this build.

~~~powershell
$ErrorActionPreference = 'Stop'
foreach ($row in Get-Content .\SHA256SUMS) {
    $expected,$file = $row -split '  ',2
    if ((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $expected) { throw $file }
}
$game = 'C:\Games\KromaRec-20230414'
.\build.ps1 -GamePath $game
Get-Content .\obj\RecNet-signatures.txt
~~~

2. Stop on any build error. Keep UNRESOLVED entries marked. Rerun after correcting any failed prerequisite. For a manually managed installation only, verify there is a single copy of this plugin. Back up the current files outside the game. Managed users should update using the matching installer or launcher to preserve receipts.

~~~powershell
$dst = "$game\BepInEx\plugins\KromaRec.Patch.dll"
$cfg = "$game\BepInEx\config\net.kromarec.patch.cfg"
$backup = New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([guid]::NewGuid().ToString()))
foreach ($path in @($dst,$cfg)) {
    if (Test-Path -LiteralPath $path) { Copy-Item -LiteralPath $path -Destination $backup.FullName }
}
$backup.FullName
$built = '.\bin\Release\net6.0\KromaRec.Patch.dll'
Copy-Item -LiteralPath $built -Destination $dst
if ((Get-FileHash $dst).Hash -ne (Get-FileHash $built).Hash) { throw 'Copy mismatch' }
if (!(Test-Path $cfg)) { Copy-Item .\config\local-http.cfg $cfg }
notepad.exe $cfg
~~~

3. Set Enabled and Debug true temporarily. Keep each key unique. Compare the installed config against the selected profile, including MatchUrl. Keep EU, RealtimeAppId and reachable Photon host. Restart between runs. On the backend enable KROMAREC_TRACE_STARTUP=true temporarily. Restrict trace collection to fixed labels and statuses.

## Controlled comparison

**A.** Apply README local network restrictions and hosts mappings. Use config/local-http.cfg. Check that the following prints 33 and http://api.rec.test:8080.

~~~powershell
$map = curl.exe --noproxy "*" -fsS http://ns.rec.test:8080/ | ConvertFrom-Json
@($map.PSObject.Properties).Count
$map.API
~~~

**B.** On the same authorized installation use the trusted HTTPS configuration generated as in README.md. Set BaseUrl and MatchUrl to the verified values. Test the installed discovery origin before the game.

~~~powershell
.\scripts\Test-DiscoverySchannel.ps1 -GamePath $game
.\scripts\Test-DiscoverySchannel.ps1 -GamePath $game -Tls12
~~~

If trust fails, stop B and resolve the certificate deployment. Never turn off validation. Use https-8080.cfg only for a separately trusted matching lab listener. Keep the same backend release and user flow. Record changes in hostname, port and trust so a successful B is interpreted correctly.

**For each run** finish and stop all probes first. Record a fresh server log boundary and run time, then launch through the authorized platform. Preflight itself contacts the three routes. Exclude its requests. Record the first Unity exception, its enclosing call stack and the following milestones independently. Check BepInEx/LogOutput.log, the matching Unity Player.log, backend startup traces and Luxon admission events.

| # | Required observation for PASS | 0.6.0 here |
|---|---|---|
| 1 | BepInEx starts with the expected game and loader | BLOCKED |
| 2 | Loading KromaRec Patch 0.6.0 and `KromaRec 0.6.0 hooks installed.` | BLOCKED |
| 3 | GET / returns 200. For A expect `Discovery GET via HTTP to ns.rec.test:8080.` and `RecNet discovery: service origins accepted. API http port 8080.` For B expect HTTPS and its actual port | BLOCKED |
| 4 | Game consumes the service map without null, scheme or key failures and progresses beyond notebook | BLOCKED |
| 5 | Server records game-originated POST /api/gamesight/event 200 empty, GET /api/gameconfigs/v1/all 200 list and GET /api/config/v1/amplitude 200 object. Confirm the game accepts the responses | BLOCKED |
| 6 | Disposable login, profile and renewal work. Logout and account change discard old session state | NOT TESTED |
| 7 | Fresh connection-info ticket accepted, expired and revoked tickets refused | NOT TESTED |
| 8 | Encrypted NameServer authentication and Master and Game handoffs succeed in eu | NOT TESTED |
| 9 | Orientation or another supported room loads | NOT TESTED |
| 10 | Two distinct authorized clients on trusted HTTPS see the same room and instance | NOT TESTED |
| 11 | Movement, gestures and supported object interactions visible in both directions | NOT TESTED |
| 12 | Disconnect one client, rejoin and switch rooms without duplicate actors or stale identity | NOT TESTED |

If the first null recurs, compare wrapper declarations with the actual first failing frame. Where authorized runtime information exists, record only the selected overload, service key, initialization state, scheme, host, port and path. Determine whether the dictionary was populated before the first null and identify any later missing key. Signatures alone cannot supply these values. If step 3 regresses, check whether connection selection precedes the shared dispatch. If B fails before HTTP it gives no scheme-policy result.

For the Steam error, compare the same platform-supported startup with the patch disabled and enabled, under an entitled account. Record platform readiness and timing separately. KromaRecClient/scripts/Test-PlatformStartup.ps1 accepts -GamePath, -Since, -PlayerLog and -IncludeSteam. Never alter entitlement checks. Disable tracing and debug after the test, restore the backed-up pair or use managed rollback, and revert temporary hosts entries.
