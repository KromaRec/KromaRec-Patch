# 0.6.0 experimental verification · 2026-12-13

Linux x86-64, .NET SDK 6.0.428, pinned Windows BepInEx Unity IL2CPP pre.2 dependencies, local KromaRec 0.10.8 Linux package (SHA-256 e3472c00ff76fc43d8fb3d90e81753fc22dcc7379f862e040d19f074fbcf3d44). Tests use temporary local data.

| Result | Scope | Evidence |
|---|---|---|
| FAIL | Historical 0.5.9 native runs | HTTP failed after directory acceptance. Private-CA HTTPS stopped during certificate processing. |
| PASS | Managed regression | ProtocolChecks covered 33 required keys, malformed UTF-8, duplicate names, ports, downgrades, callback identity and thread, duplicate completions, re-entry and rollback, stale credentials, session races and expiry. |
| PASS | Loader API compilation and Cecil fixtures | Real pinned loader and Interop runtime with game stand-ins. Zero build errors and warnings. Valid and invalid binding fixtures distinguished. |
| PASS | Configuration and build paths | Six BepInEx config parses, duplicate MatchUrl rejected, EU and file checks, PowerShell from outside the root with sibling, nested, explicit and missing paths. Harness stops before game validation. |
| PASS | Direct HTTP and HTTPS | 0.10.8 startup and network suites, strict proxy mode, all 33 origins, real loopback TLS on 8080. Managed adapter prepared URLs and Python sent the requests. Gamesight POST 200 empty, GameConfigs and Amplitude GET 200 JSON. |
| PASS | TLS controls | Temporary CA, negative issuer and name tests, HTTPS profile creation and refusal to overwrite. Schannel output classification tested with a curl fixture. |
| PASS | Accounts and notifications | Disposable account, profile, renewal, account switch, connection-info, revocation and local SignalR upgrade, OnConnect and ping. HTTPS SignalR negotiation also passed. |
| PASS | Luxon 1.5 wire tests | Encrypted NameServer replies for 36 Authenticate and 1 AuthenticateOnce, Master and Game handoff, invalid admission rejection, eviction, two peers, rejoin and a 10-actor room with 900 deliveries. Simulated peers. |
| PASS | Installer staging | Pinned loader, disposable marker assembly, 225 payload hash and destination checks, validation failures. Test outputs excluded. |
| PASS | Launcher 0.3.0 source | 18 standard Rust tests plus 3 separately run optional tests for PowerShell fixture validation, real loader repair and live profile through a disposable TLS bridge. Windows GNU development cross-build passed. |
| PASS | Packaging | Clean ZIP extraction, CRC, exact inventory, required sources and profiles, every SHA256SUMS entry, managed checks and script path tests from extraction. |
| BLOCKED | Genuine production DLL and native startup | No authorized Windows game, genuine local game Interop or resolved constructor report available here. No production DLL supplied. |
| NOT TESTED | Deployment and gameplay | Actual Windows installer and Launcher GUI, live Schannel, Caddy, public tunnel, WSS end to end, native account, Photon, rooms, interaction and reconnect. See NATIVE-TESTING.md. |

## Repeat selected checks

Run from the root with the SDK, Python 3 with cryptography for the Luxon probe, Rust with Cargo, PowerShell 7, OpenSSL and an extracted 0.10.8 release available on Linux. Set B to the absolute backend folder and CORE to the verified loader core directory. Keep loopback 8080 free.

~~~sh
dotnet run -c Release --project tests/ProtocolChecks.csproj
pwsh -NoProfile -File tests/Bindings.ps1 -LoaderPath "$CORE"
dotnet build tests/LoaderApi -c Release -p:LoaderPath="$CORE"
python3 tests/profile_files.py
python3 tests/build_paths.py
python3 tests/platform_boundaries.py
python3 tests/backend104.py "$B"
python3 tests/preflight104.py "$B/bin/kromarec" --same-port
python3 tests/preflight104.py "$B/bin/kromarec"
python3 tools/encrypted_luxon_probe.py "$B"
cargo test --locked --manifest-path launcher/Cargo.toml
python3 launcher/scripts/test-backend.py "$B"
~~~

The historical filenames backend104.py and preflight104.py accept the current package. BUILDING.md covers genuine Windows checks.
