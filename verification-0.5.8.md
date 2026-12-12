# Verification 0.5.8

| Status | Evidence |
|---|---|
| PASS | Verified source 0.5.7 hashes. Parsed Windows log from that version. |
| PASS | SDK 6.0.428, managed callback and URI arguments for all three routes, empty and pinned MatchUrl, missing and null data, mixed map and downgrade rejection, reset, session and ticket regressions. |
| PASS | PowerShell parser, Cecil signature reader on synthetic declarations, managed loader API build with genuine loader and simulated game types, zero compiler warnings and errors. Five BepInEx config files including both repository defaults. |
| PASS | 0.10.8 HTTP and strict HTTPS proxy tests. All 33 origins matched. Managed callback consumed live TLS directory data via test adapter. POST Gamesight and both GETs returned 200 under both transports. TLS trust and hostname rejection, account lifecycle, WS and SignalR passed. |
| PASS | Luxon 1.5 loopback, 36 Authenticate and 1 AuthenticateOnce encrypted responses, rejoin and room traffic. Launcher 18 Rust tests passed, 3 ignored. Installer staging with marker DLL and 225 payload checks passed in an isolated CLI environment after the initial dotnet process crashed. |
| PASS | ZIP extraction, CRC, inventory and SHA256SUMS verification. |
| BLOCKED | No genuine 20230414 Interop, game metadata or Windows session. Native signatures, constructor input, production DLL, notebook, null and missing key failures and gameplay remain unverified. |
| NOT TESTED | Native installer, Caddy LAN deployment, Cloudflare Tunnel and two physical clients. |

Run build.ps1 for the Windows workflow. On Linux run tests/backend104.py and tools/encrypted_luxon_probe.py with the extracted 0.10.8 release directory and tests/preflight104.py with its bin/kromarec. See NATIVE-TESTING.md for the controlled comparison.
