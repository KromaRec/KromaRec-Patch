# Verification · 0.5.9 experimental

| Result | Scope |
|---|---|
| FAIL | Historical native 0.5.8 direct HTTP run. Three construction failures and notebook. |
| PASS | 0.5.8 source hashes, PowerShell syntax, .NET 6.0.428 managed regression, callback identity, same thread, duplicate completion, malformed map, response status, session and ticket tests. |
| PASS | Cecil fixtures, pinned BepInEx and Il2CppInterop with simulated game types, zero compiler errors and warnings. Six BepInEx config checks. |
| PASS | 0.10.8 local HTTP loopback and strict HTTPS proxy tests. All 33 hosts and ports matched on 8080. The managed request adapter produced three targets from the live HTTPS map. Python sent them to a real TLS listener on loopback 8080. Gamesight POST 200 empty, GameConfigs and Amplitude GET 200 JSON. Trust and hostname rejection tested separately. |
| PASS | Disposable signup, profile, renewal, account switch, ticket adapter and SignalR. Luxon loopback encrypted Authenticate 36 and AuthenticateOnce 1, rejoin and room traffic. |
| PASS | Installer staging on marker DLL and 225 payload checks. Launcher 18 Rust tests passed, three ignored. ZIP CRC, clean extraction, inventory and hashes. |
| BLOCKED | No genuine Rec Room Interop, signature report, actual Windows game or native constructor arguments. No production DLL and no 0.5.9 native acceptance. |
| NOT TESTED | Actual Caddy config, physical LAN, Cloudflare Tunnel, Windows installer and gameplay. |

Run tests/backend104.py against the extracted 0.10.8 directory, then tests/preflight104.py against bin/kromarec with --same-port and again without the flag. Keep loopback 8080 free. The local TLS test uses a temporary test CA, no permanent trust changes. Use tools/encrypted_luxon_probe.py with the release directory for wire tests.
