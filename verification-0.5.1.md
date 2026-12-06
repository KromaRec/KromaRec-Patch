# Verification • 0.5.1 • 2026-12-06

| Result | Scope | Evidence |
| --- | --- | --- |
| PASS | Baseline | Restored the five missing corrections and tested them before the version change. See CODE-AUDIT.md. |
| PASS | Managed Release | ProtocolChecks and simulated game hooks, telemetry collision and missing setter, concurrent invalidation, rediscovery, response ordering, expiry, duplicate denial, 32 concurrent calls, reset and observer recovery. Deliberate missing-method and conversion warnings contain only exception types. |
| PASS | Full production sources with fixtures | All production C# compiled with the pinned BepInEx, HarmonyX and Il2CppInterop libraries plus simulated game types. Zero warnings and errors. An initial SDK process exited abnormally. Independent repeat builds succeeded. |
| PASS | Configuration | Both examples loaded through the real BepInEx ConfigFile. Installer defaults matched. The PowerShell wrapper configuration loop was exercised separately. |
| PASS | KromaRec 0.10.5 | Live loopback signup, profile, refresh, connection-info through the managed adapter, password change and HTTP 401 for the previous bearer. Server smoke, room privacy, matchmaking, SignalR and restart passed. |
| PASS | HTTPS | Temporary TLS proxy, correctly trusted CA and host, rejected unknown CA and incorrect host, discovery mismatch, Orientation and SignalR negotiation. Injected DNS/refusal errors and real proxy 401/503 responses produced distinct redacted diagnostics. |
| PASS | Luxon 1.5 | Separate encrypted wire probe against musl and glibc backend variants. Each accepted 36 Authenticate and 1 AuthenticateOnce responses. NameServer, Master, Game, rejoin, logout, password revocation, ban eviction, invalid and expired credentials, unauthorized joins and server loss tested. Each run delivered 900 events to ten synthetic actors. |
| PASS | Build and staging checks | Six PowerShell files parsed. Build rejected bad depot, missing loader, missing interop and renamed fixture DLL. Test game files were unchanged. Installer StageOnly used an explicitly disposable versioned marker assembly and synthetic manifest. Checked 225 pinned hashes and destinations, receipt, corrupt archive, duplicate headers and recovery after unavailable compiler. |
| PASS | Launcher source | Applied the included diff to a fresh 0.3.0 tree and compared all 12 embedded input files with the delivered sources. |
| BLOCKED | Production DLL | Actual Release command stopped at KRBUILD_INTEROP. No local genuine game assemblies. No DLL is distributed. |
| BLOCKED | Native deployment | No Windows game, Schannel client, Inno compiler or Windows launcher build environment. Installer EXE, native install, repair, rollback, actual launcher Play and IL2CPP runtime need acceptance. |
| NOT TESTED | Native behavior | BestHTTP trust, game sign-in, Steam initialization, rendered rooms, movement, gestures, interactions, native telemetry readback, CPU and memory. |
| NOT TESTED | Planned backend | No 0.10.6 release was used. See BACKEND-REQUIREMENTS-0.10.6.md. |
| PASS | Archive | Clean extraction, file inventory, required root files, production source comparison, CRC and manifest verification. Archive SHA-256 is provided externally. |

## Reproduce independent checks

Use Python 3 with cryptography and assertions enabled, OpenSSL, PowerShell 7 and SDK 6.0.428. Set CORE to BepInEx/core extracted from the verified loader in BUILDING.md, LOADER_ZIP to that ZIP, and BACKEND to the absolute KromaRec 29482bf0b81eed9a6ce85e48ab7110e2672adaf7 checkout. Grant execute permission to its Linux binaries in an isolated copy. Run from the patch root.

~~~sh
sha256sum -c SHA256SUMS
dotnet run --project tests/ProtocolChecks.csproj -c Release -- --measure-cache
dotnet build tests/LoaderApi -c Release -p:LoaderPath="$CORE"
dotnet run --project tests/BepInExConfig -c Release -p:LoaderPath="$CORE" -- config/net.kromarec.patch.cfg
dotnet run --project tests/BepInExConfig -c Release -p:LoaderPath="$CORE" -- KromaRecClient/config/net.kromarec.patch.cfg
python3 tests/backend104.py "$BACKEND"
python3 tests/preflight104.py "$BACKEND/bin/kromarec"
python3 "$BACKEND/tools/smoke.py" "$BACKEND/bin/kromarec"
python3 "$BACKEND/tools/rooms_smoke.py" "$BACKEND/bin/kromarec"
python3 tools/encrypted_luxon_probe.py "$BACKEND"
python3 tools/encrypted_luxon_probe.py "$BACKEND" --glibc
python3 tests/installer_stage.py "$LOADER_ZIP"
~~~

The historical filenames backend104.py and Backend103Check.cs are retained. The backend version check accepted 0.10.5. BUILDING.md and NATIVE-TESTING.md cover the production path.
