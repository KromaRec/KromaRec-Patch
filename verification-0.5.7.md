# Verification 0.5.7

| Status | Evidence |
|---|---|
| PASS | SDK 6.0.428 ProtocolChecks, simulated HTTPS-only API callback, mixed map and downgrade rejection, missing keys, listener registration and removal, sanitized names, ticket and session regressions. |
| PASS | PowerShell syntax, Cecil fixture signatures, genuine loader API with simulated game types (0 warnings and 0 errors), four BepInEx configs and platform boundaries. |
| PASS | KromaRec 0.10.8 local HTTP loopback. 33 origins matched. GET gameconfigs, GET amplitude and POST gamesight returned 200. Signup, profile, refresh, account switch, ticket adapter and SignalR WS passed. |
| PASS | 0.10.8 strict https-proxy with a test TLS proxy. Directory matches split fixture. All three routes returned 200. Private CA, hostname and untrusted-chain checks passed. |
| PASS | Luxon encrypted loopback probe, 36 Authenticate and one AuthenticateOnce response, room traffic and rejoin. Launcher 17 tests passed, three ignored. Installer staging with marker DLL and 225 payload checks. |
| PASS | Clean extraction, inventory, CRC and internal hashes. |
| BLOCKED | No genuine game Interop or Windows game session. No production DLL, native listener, RecNet constructor, notebook resolution or gameplay verified. |
| NOT TESTED | Example Caddy deployment, actual split LAN run, native installer, Cloudflare Tunnel. |

Run build.ps1 as in BUILDING.md. For Linux pass the 0.10.8 release directory to tests/backend104.py and tools/encrypted_luxon_probe.py, and its bin/kromarec to tests/preflight104.py. Fixtures and non-game peers do not verify native compatibility.
