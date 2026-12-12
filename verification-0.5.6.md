# Verification · 0.5.6 · 2026-12-12

| Result | Scope |
|---|---|
| PASS | SDK 6.0.428 ProtocolChecks, three relative routes, method filtering, query escapes, custom HTTPS port, invalid origins, missing services, simulated scheme rejection, session and ticket regressions. |
| PASS | PowerShell parsing, Cecil fixtures, genuine loader API build with simulated game types (0 warnings and 0 errors), patch, installer and isolated HTTP ConfigFile tests. |
| PASS | KromaRec 0.10.7 loopback. Exact 33-key directory, all 33 Host probes returned HTTP responses, including route errors. Both API configuration GETs returned 200 JSON. Signup, profile, refresh, account switch, ticket adapter and WS SignalR passed. |
| FAIL | Empty POST /api/gamesight/event to api.rec.test:8080 returned 404. No matching route found in 0.10.7 source. No success synthesized. This result cannot explain a pre-send URI exception. |
| PASS | Local HTTPS proxy preflight with test CA, rejection checks, encrypted Luxon loopback (36 Authenticate, 1 AuthenticateOnce), installer staging with test DLL and 225 payload checks, 17 launcher tests with 3 ignored, platform boundaries. |
| PASS | ZIP CRC, clean extraction, full inventory and SHA256SUMS verification. |
| BLOCKED | No genuine game Interop or Windows game session. No production DLL. Actual RecNet scheme policy, notebook, null reference, dictionary error and gameplay remain unresolved. |
| NOT TESTED | Live Cloudflare Tunnel, physical LAN and native installer. |

Reproduce with build.ps1 on Windows. Linux checks use tests/backend104.py and tools/encrypted_luxon_probe.py with the extracted 0.10.7 release directory, and tests/preflight104.py with its bin/kromarec executable. Managed fixtures use System.Uri and a deliberately injected failure. They cannot establish native behavior.
