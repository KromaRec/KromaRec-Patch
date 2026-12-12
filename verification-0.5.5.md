# Verification · 0.5.5

| Result | Scope |
| --- | --- |
| PASS | Linux .NET 6.0.428 managed regression, HTTP allowlist and invalid directory rejection, Cecil fixture signatures, genuine loader API with simulated game types, both BepInEx configs and local example. |
| PASS | Real disposable KromaRec 0.10.6 HTTPS directory over loopback test adapter and 0.10.7 local HTTP. Signup, profile, refresh, account switch, connection-info and managed Photon credential checks. Actual 0.10.7 WS upgrade, SignalR OnConnect and ping via backend test peer. |
| PASS | 0.10.7 network_test.py, 33 origins, proxy headers and bind policy. Local TLS proxy with private CA, hostname and untrusted-chain rejection. |
| PASS | Luxon 1.5 encrypted loopback probe on 0.10.7 including 36 Authenticate and one AuthenticateOnce response, rejoin and room traffic. |
| PASS | Installer staging and 225 payload checks with marker assembly. Launcher 17 Rust tests, separate HTTPS profile test and Windows GNU cross-build. Archive clean extraction, CRC and internal hashes. |
| BLOCKED | No genuine Rec Room Interop and Windows session here. No production DLL, native hooks, game HTTP/WS selection, Inno execution or gameplay verification. |
| NOT TESTED | Live Cloudflare Tunnel, physical LAN and native client resource use. |

Run tests/backend104.py with the extracted 0.10.7 Linux directory and free loopback port 8080. The backend's tools directory supplies the WS peer. Use tests/preflight104.py with the backend executable for HTTPS and tools/encrypted_luxon_probe.py with the release directory for Luxon.
