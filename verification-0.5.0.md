# Pre-native verification of 0.5.0

Review completed on 2026-12-03. Input ZIP SHA-256 was f4f6a199b5a31cb5354da0907e1fb34096152015442b5d4ffaecd19706e39f67. Its internal manifest passed before edits. The original managed suite passed, but the added logout-overlap regression failed on the original code. The revised hooks pass it.

| Test | Result and boundary |
| --- | --- |
| Release build of all production C# with SDK 6.0.428 | Passed using real pinned BepInEx, HarmonyX and Il2CppInterop assemblies and fixture game types. Zero warnings or errors. The test target has a different assembly identity from the game plugin. |
| Production hooks on managed fixtures | Passed overlapping logout and failed refresh, rejected directory with explicit pin, password change, delayed callbacks, 5-second expiry margin, single-use completion, oversized response before decoding, unencrypted refusal and untouched Master handoff. A two-thread test suspended auth-object construction, invalidated the session and confirmed the stale argument was discarded. |
| Live KromaRec 0.10.5 and disposable SQLite | Signup, profile, refresh and fresh connection-info passed. The hook accepted the live ticket using fixture game types. Password rotation cleared the client credential and the real server rejected the prior bearer at connection-info. |
| HTTPS proxy | Accepted the test CA and correct service names, reached Orientation metadata and SignalR negotiation, rejected an untrusted CA, a trusted certificate for the wrong host and a conflicting match origin. |
| Luxon 1.5, independent encrypted wire client | 36 Authenticate and 1 AuthenticateOnce successes. NameServer, Master and Game handoffs, rejoin and negative admission checks passed. Ten synthetic actors received 900 event deliveries. |
| Installer | PowerShell parsed all five scripts. Actual StageOnly consumed a fixture assembly and synthetic manifest with the genuine loader ZIP. Verified 225 staged file hashes and their Inno destinations. Both config examples matched the decoded wizard defaults and loaded in BepInEx ConfigFile. Corrupt loader, conflicting depot headers and altered game-file fixtures produced the expected rejection. |
| Native targets | Actual plugin Release build stopped at KRBUILD_INTEROP. No genuine game interop or Windows game was available. Wine aborted at startup during the review. Installer EXE compilation, install/repair/uninstall, IL2CPP detours, BestHTTP trust, platform initialization, telemetry, in-game performance and rendered gameplay are unverified. |

Backend revision 29482bf0b81eed9a6ce85e48ab7110e2672adaf7. The network probe exercises backend binaries independently of the plugin. Its memory and event measurements describe the synthetic server test.

## Reproduce

Use SDK 6.0.428, Python 3 with cryptography, OpenSSL and PowerShell 7. Set BACKEND to the pinned checkout or corresponding extracted 0.10.5 release and LOADER_ZIP to the verified pre.2 Windows x64 IL2CPP ZIP. Extract that ZIP to a temporary directory, grant the current user read/traverse permission if needed, and set CORE to its BepInEx/core directory. Grant execute permission to the Linux test binaries in the disposable backend checkout.

~~~sh
dotnet run --project tests/ProtocolChecks.csproj -c Release
dotnet build tests/LoaderApi/LoaderApi.csproj -c Release -p:LoaderPath="$CORE"
dotnet run --project tests/BepInExConfig -c Release -p:LoaderPath="$CORE" -- config/net.kromarec.patch.cfg
dotnet run --no-build --project tests/BepInExConfig -c Release -- KromaRecClient/config/net.kromarec.patch.cfg
python3 tests/backend104.py "$BACKEND"
python3 tests/preflight104.py "$BACKEND/bin/kromarec"
python3 tools/encrypted_luxon_probe.py "$BACKEND"
python3 tests/installer_stage.py "$LOADER_ZIP"
sha256sum -c SHA256SUMS
~~~

Run with Python assertions enabled. Use BUILDING.md and DEVELOPMENT-HANDOFF.md for the genuine Windows build and acceptance sequence. All generated fixture binaries are excluded from this archive.
