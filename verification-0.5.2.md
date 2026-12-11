# Verification · 0.5.2 manifest-free · 2026-12-10

## Windows build confirmed by the developer · 2026-12-10

PASS on Windows x64 using genuine local Rec Room Interop without a Steam manifest. Managed tests and both BepInEx configuration tests passed. Release DLL compilation took 46.98 seconds with 0 errors and 0 warnings. Developer-reported DLL SHA-256: `308CA2A1BB9A36CCFB76C30B8F347F51941F713DEAD354A29B206A164E5D7F4A`. Native gameplay remains unverified.

Preserve the quoted `"-t:Rebuild"` argument to Run-DotNet and the sibling-first, nested-fallback configuration lookup with optional -ClientPath in subsequent versions.


Linux x86-64, .NET SDK 6.0.428, official BepInEx Unity IL2CPP pre.2 Windows loader, Rust 1.100.1. Backend release ZIP SHA-256 c5980717f83e77e0137a7e111747ba8109b34f67987cc7391f0d7636d2408baa. Each PASS describes only the test named.

| Result | Scope | Observation |
| --- | --- | --- |
| PASS | Local build preflight | Header-only fixtures accepted the expected PE, Unity and IL2CPP fields. Wrong signatures, offsets, platform, Unity revision and metadata version failed. Without a manifest the build reached the loader and genuine-proxy gates. A malformed record beside the game was ignored. The explicit matching and mismatched records exercised the strict path. Rejection left the fixture game files unchanged. |
| PASS | Managed plugin | ProtocolChecks covered routing, ticket expiry, reconnect, callback ordering and account changes. Cecil accepted the supported fixture bindings and rejected altered signatures. All production C# source compiled in the LoaderApi test project with the genuine loader API and simulated game APIs. Both example configurations parsed through BepInEx. |
| PASS | KromaRec 0.10.6 | Real disposable backend, managed signup, profile, connection info, account switching. Smoke, rooms and admin suites covered reservations, privacy, SignalR, revocation and reconnection. An initial parallel test run contended for the ProtocolChecks build output. Sequential execution passed. |
| PASS | HTTPS | Local TLS bridge exercised valid trust, untrusted certificate, hostname mismatch, conflicting match origin, DNS, refusal, HTTP 401 and 503. |
| PASS | Luxon 1.5 | Encrypted wire tests against both backend binaries passed NameServer, Master and Game handoffs, expiry, admission, live revocation and rejoin. Each run observed 36 Authenticate replies, one AuthenticateOnce reply and 900 room event deliveries. |
| PASS | Installer staging | Prepared both default and strict packages with a disposable marker assembly. Checked 225 actual loader payload files and destinations, embedded preflight scripts, config defaults, receipt, invalid input rejection and staging rollback after compiler failure. |
| PASS | Launcher 0.3.0 | 16 standard tests and three opt-in tests passed. The latter exercised the shared manifest-free reader, official loader repair and a real disposable backend sign-in/profile/logout session. Built and linked the Windows x64 development executable using the GNU cross-target. |
| PASS | Archive | Clean extraction, inventory, root build entry, all source bytes, SHA256SUMS coverage and ZIP CRC. Outer digest accompanies the download. |
| BLOCKED | Linux worker production DLL | No generated Rec Room 20230414 game assemblies on this worker. The production project rejected the loader-only directory with KRBUILD_INTEROP. |
| BLOCKED | Native acceptance | No Windows game, authorized platform session or Inno Setup compiler. Native Setup, Windows PowerShell, protected launch, Harmony detours, BestHTTP trust and two real clients require the Windows acceptance procedure. |
| NOT TESTED | Other targets | Independent standalone game launch, backend 0.10.5 in this revision and native resource consumption. |

## Reproduction

Use a disposable copy of the supplied KromaRec 0.10.6 Linux directory as BACKEND. Enable execution on its Linux binaries. Set LOADER_ZIP to the verified IL2CPP pre.2 archive, CORE to its extracted BepInEx/core,. Use absolute paths. The tests need Python 3 with assertions and cryptography, OpenSSL, PowerShell, the pinned SDK, Rust and Linux OpenSSL development files. Run in the extracted patch root.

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
cargo test --locked --manifest-path launcher/Cargo.toml
cargo test --locked --manifest-path launcher/Cargo.toml manifest_free_local_validation -- --ignored
KR_TEST_LOADER="$LOADER_ZIP" cargo test --locked --manifest-path launcher/Cargo.toml genuine_loader_repair -- --ignored
python3 launcher/scripts/test-backend.py "$BACKEND"
~~~

The retained backend104.py and preflight104.py names refer to the original harness. Their version guards include 0.10.6. For cross-compilation use the Windows GNU Rust target with MinGW-w64 and cargo build --locked --manifest-path launcher/Cargo.toml --target x86_64-pc-windows-gnu. Native Windows build steps are in BUILDING.md and LAUNCHER-INTEGRATION.md.
