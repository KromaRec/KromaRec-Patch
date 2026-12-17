# Verification · 0.7.2 · 2026-12-17

PASS applies only to the named scope. FAIL is an observed failure. BLOCKED identifies missing prerequisites. NOT TESTED means no test was performed.

| Scope | Status | Evidence |
| --- | --- | --- |
| 0.7.1 native loading, HTTP discovery and callback | PASS | Developer report for the previous version, API HTTP port 8080, callback present and forwarded |
| 0.7.1 native startup | FAIL | Four invalid-scheme construction errors and notebook |
| 0.7.2 managed tests | PASS | SDK 6.0.428, three profiles, 13 origin cases, five maps, alias checks, malformed maps, callbacks, ticket invalidation, simulated encrypted-peer and argument checks |
| Trailing slash regression | PASS | Reproduced acceptance on 0.7.1 with altered captures. 0.7.2 rejects all five altered maps. |
| Observer and export | PASS | Actual HarmonyX on managed test methods, three ordered entries and returns, unchanged input object, rejected unmatched declarations, filtered test log with injected private markers |
| build.ps1 -InspectRecNet | PASS | Linux PowerShell 7.4.13, real BepInEx core, simulated game types, x64, path with spaces. Zero warnings or errors. Missing real RecNet signatures reported as unresolved. |
| KromaRec 0.10.9 | PASS | Package SHA256SUMS, discovery_test.py, startup_test.py, both profiles, proxy mode 443 and 8443, custom labels, empty Gamesight acknowledgement, GameConfigs and Amplitude |
| Managed live HTTP and HTTPS | PASS | Direct loopback HTTP 8080 and TLS 8443 through a temporary reverse proxy. 33 and 36 services, 455 configs, Gamesight and Amplitude, both untrusted certificate tests rejected. Temporary trust scoped to the test process. |
| Test accounts and encrypted Luxon 1.5 | PASS | Backend room tests using 0.6.0 encrypted_luxon_probe.py. Synthetic protocol clients accepted 36 Authenticate and 1 AuthenticateOnce responses. Name, Master, Game, bidirectional events, leave, rejoin, eviction and rejection cases passed. Ten synthetic actors and 900 deliveries. This test runs independently of the plugin. |
| 0.7.2 genuine compile, plugin load and native observers | BLOCKED | No genuine generated proxies or Windows game runtime available. The supplied declarations provide signatures only. |
| Native HTTP and HTTPS service initialization, request construction, GameConfigs and Amplitude | BLOCKED | No 0.7.2 native argument trace or game-originated HTTP results |
| Native account, Photon ticket transmission, room entry and multiplayer | BLOCKED | Requires successful native startup and authorized game clients |
| Local TLS listener on 443 in this environment | BLOCKED | Permission denied binding a privileged port. Live TLS tested on 8443. |
| User LAN, DNS, Caddy, Voice, Chat and VR | NOT TESTED | No access to those systems |

## Reproduction

See README.md and NATIVE-TESTING.md. For the optional managed Harmony test, point HarmonyCore to the matching BepInEx/core folder. Use a temporary output directory outside the game.

```powershell
$core = "C:\Games\KromaRec-20230414\BepInEx\core"
$out = Join-Path $env:TEMP ("kr-checks-" + [guid]::NewGuid())
dotnet build .\tests\Checks.csproj "-p:HarmonyCore=$core" -o $out
dotnet (Join-Path $out "RecNet.Runtime.dll")
```

This optional test assembly intentionally uses the target assembly name to exercise resolution. It contains simulated types. Never copy it into the game. Production compilation excludes all test code. No DLL is distributed.

Run the backend's tools/discovery_test.py and tools/startup_test.py with bin/kromarec as argument from its extracted directory. The encrypted transport harness from patch 0.6.0 takes the backend package root as argument. No backend changes were made.
