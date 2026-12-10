# Verification of KromaRec-Patch 0.5.2 • 7 December 2026

Linux x86-64, .NET SDK 6.0.428, PowerShell 7.4.13 and Rust 1.100.1. Production means a plugin built with the game's own generated IL2CPP assemblies. The archive supplies sources, tests, licenses and documentation.

| Result | Scope | Evidence and limitations |
| --- | --- | --- |
| PASS | Baseline and audit | Recovered Patch 0.5.1 and verified its ZIP and internal hashes. Reviewed C#, build and setup, Launcher and 0.10.6 sources. The platform boundary test checks references, versions and the exact set of 12 embedded inputs. See CODE-AUDIT.md and STEAM-DEPENDENCY-AUDIT.md. |
| PASS | Managed hooks | Config, telemetry namespace and missing optional API, callback ordering, simultaneous invalidation, rediscovery, reset, duplicate completion, skipped stale bodies, failed observer setup, expiry and handoff tests. Injected errors produce fixed messages with exception type. |
| PASS | Fixture compilation | All production C# sources compiled in Release with actual pre.2 loader APIs and simulated game types. Zero warnings and errors. The isolated Cecil fixture accepted the expected binding shapes and rejected a static authentication method. |
| PASS | Configuration | Both INI examples parsed with BepInEx ConfigFile. Installer defaults and telemetry preference matched. Eight PowerShell scripts parsed. Steam process checks were opt-in. |
| PASS | KromaRec 0.10.6 | Real disposable backend and SQLite, signup, account profile, renewal, connection-info, password revocation, HTTP 401 and second-account handoff through managed game fixtures. Separate smoke, rooms and admin tests exercised relationships, invitations, party notifications, privacy, SignalR, QoS, v2 allocation, revocation and 300 reconnects. |
| PASS | HTTPS | Local TLS bridge with temporary trust root. Correct host accepted, untrusted certificate and wrong host rejected, MatchUrl conflict rejected. DNS and connection failures were injected. HTTP 401 and 503 came from the test proxy. Orientation and SignalR negotiation passed. |
| PASS | Luxon 1.5 | Independent encrypted wire harness with both musl and glibc backend binaries. Each run accepted 36 Authenticate and one AuthenticateOnce replies. Handoffs, rejoin, 900 deliveries across ten actors, expired and unauthorized joins, live eviction and backend loss exercised. |
| PASS | Installer staging | Disposable marker assembly and synthetic depot record, genuine pinned loader. Checked 225 hashes and destinations, config, receipt, compiler failure recovery, bad manifest, missing loader or proxies and renamed fixture rejection. The production wrapper did not modify test game files. |
| PASS | Launcher 0.3.0 | 16 ordinary Rust tests including headless Slint, local detection without Steam lookup, configuration, origin checks, receipt repair and rollback. Both ignored integration cases ran separately and passed. Genuine loader repair and tamper detection, live HTTPS password login, invalid password rejection, profile, restore, origin isolation and logout used the Linux process-local test vault. |
| PASS | Windows launcher cross-build | Cargo check and development build linked an x86_64-pc-windows-gnu PE32+ executable. Its 23 distinct direct DLL imports included no Steam library. The build artifact is excluded from the source ZIP. |
| PASS | Performance comparison | The paired microbenchmark is documented in PERFORMANCE.md. These are managed workload timings. |
| PASS | Packaging | Clean extraction, CRC, exact inventory, root build.ps1, all required deliverables, byte comparisons and all SHA256SUMS entries checked. The outer ZIP digest is provided with the download. |
| BLOCKED | Genuine production build | The production project stopped at KRBUILD_INTEROP. This machine has no genuine 20230414 proxies. No game DLL was produced or included. |
| BLOCKED | Native Windows environment | No Windows game session or Inno Setup compiler. Native Steam initialization, Credential Manager, Schannel, BestHTTP, detours and real installation or uninstall remain pending. |
| NOT TESTED | Independent game launch | No documented supported Steam-free start was identified for the selected depot. Play preserves the registered platform path. |
| NOT TESTED | Native gameplay | Two authorized clients, rendered movement, gestures, interactions, VR, telemetry readback and client resource use require NATIVE-TESTING.md. |

## Reproduction

Use a disposable copy of the supplied KromaRec 0.10.6 Linux directory as BACKEND. Enable execution on its Linux binaries. Set LOADER_ZIP to the verified IL2CPP pre.2 archive, CORE to its extracted BepInEx/core, and PREVIOUS to a clean 0.5.1 source directory. Use absolute paths. The tests need Python 3 with assertions and cryptography, OpenSSL, PowerShell, the pinned SDK, Rust and Linux OpenSSL development files. Run in the extracted patch root.

~~~sh
sha256sum -c SHA256SUMS
python3 tests/platform_boundaries.py
dotnet run --project tests/ProtocolChecks.csproj -c Release
pwsh -NoProfile -File tests/Bindings.ps1 -LoaderPath "$CORE"
dotnet build tests/LoaderApi -c Release -p:LoaderPath="$CORE"
dotnet run --project tests/BepInExConfig -c Release -p:LoaderPath="$CORE" -- config/net.kromarec.patch.cfg
dotnet run --project tests/BepInExConfig -c Release -p:LoaderPath="$CORE" -- KromaRecClient/config/net.kromarec.patch.cfg
python3 tests/backend104.py "$BACKEND"
python3 tests/preflight104.py "$BACKEND/bin/kromarec"
python3 "$BACKEND/tools/smoke.py" "$BACKEND/bin/kromarec"
python3 "$BACKEND/tools/admin_test.py" "$BACKEND/bin/kromarec"
python3 "$BACKEND/tools/rooms_smoke.py" "$BACKEND/bin/kromarec"
python3 tools/encrypted_luxon_probe.py "$BACKEND"
python3 tools/encrypted_luxon_probe.py "$BACKEND" --glibc
python3 tests/installer_stage.py "$LOADER_ZIP"
python3 tests/compare_performance.py "$PREVIOUS"
cargo test --locked --manifest-path launcher/Cargo.toml
KR_TEST_LOADER="$LOADER_ZIP" cargo test --locked --manifest-path launcher/Cargo.toml genuine_loader_repair -- --ignored
python3 launcher/scripts/test-backend.py "$BACKEND"
~~~

The retained backend104.py and preflight104.py names refer to the original harness. Their version guards include 0.10.6. For cross-compilation use the Windows GNU Rust target with MinGW-w64 and cargo build --locked --manifest-path launcher/Cargo.toml --target x86_64-pc-windows-gnu. Native Windows build steps are in BUILDING.md and LAUNCHER-INTEGRATION.md.
