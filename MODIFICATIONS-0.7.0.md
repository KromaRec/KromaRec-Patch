# Direct fork review

Baseline [recflare/patch 68f42eb6614e4fa788603bc0dd8124527c382e30](https://github.com/recflare/patch/tree/68f42eb6614e4fa788603bc0dd8124527c382e30). No previous KromaRec-Patch source was used. The original LICENSE matches the GitHub copy. MIT copyright 2026 djdevin and the Lapis notice remain intact.

| Original file | Change |
| --- | --- |
| LICENSE, NOTICES, .gitignore, GamePath.props.example | Unchanged |
| Plugin.cs | Changed identity, version and defaults. Added validation, region and local HTTP flag. Removed unsafe options and scene-time interference with platform checks. Kept Harmony assembly registration and scene opt-out retries. |
| RecNetPlugin.csproj | Renamed KromaRec-Patch.csproj, updated product and version, retained namespace and net6.0, targeted x64. Replaced floating packages and fixed proxy inventory with local core and generated references. Excluded tests and removed automatic deployment. |
| Patches/SendRequestPatch.cs | Preserved BestHTTP prefix and UriBuilder. Match exact discovery host ignoring case. Apply scheme, host and port. Removed request and response dumps and callback wrapping. Converted attribute syntax to C# 10. |
| Patches/PhotonPatches.cs | Kept 20230414 target HPEENKELKDJ.MGKINLFMJLB, UDP and App IDs. Read configured region, changed zero-port fallback to 5058 and checked port conversion. |
| Patches/AmplitudePatch.cs | Used C# 10 attribute arrays, removed sensitive log details and fixed four prefixes so disabling the opt-out allows original calls. |
| Patches/BacktracePatch.cs | Log only host or a fixed placeholder. |
| Patches/UnityTelemetryPatch.cs | Look up optional Unity properties by reflection, retain five attempts and verify readback. Simplified status logs. |
| Patches/DisableTLSPinning.cs, EACPatches.cs, ImageSigningPatch.cs | Omitted to preserve TLS, platform and signature checks. |
| Patches/CorruptDUIDPatch.cs, DUIDMismatchPatch.cs, DUIDProbePatch.cs, DeviceIdResponsePatch.cs | Omitted device manipulation, probes and response overrides. |
| README.md, CLAUDE.md | Replaced setup guide and omitted upstream internal notes. References in inherited comments describe upstream notes. |

Added Origin.cs for shared validation, global.json and build.ps1 for compilation, config/net.kromarec.patch.cfg and config/local-http.cfg for deployment, tests/Checks.csproj and tests/Program.cs for offline checks, CHANGELOG.md, MODIFICATIONS.md and SHA256SUMS. No backend or installer changes.

## Verification on Linux

- SDK 6.0.428 managed checks passed for both profiles and 13 origin cases. Run with the README command.
- PowerShell 7.4.13 rejected missing Interop. A separate simulated build using real BepInEx core and temporary dummy game types passed with a path containing spaces, zero warnings and zero errors. A temporary harness invoked the actual methods directly with simulated objects. It verified path and query preservation, two unrelated hosts left unchanged and EU Photon settings. No simulated DLLs or fixtures ship.
- Verified the KromaRec 0.10.8 package checksums. In that package, python3 tools/startup_test.py bin/kromarec passed local HTTP and HTTPS proxy mode response checks. python3 tools/rooms_smoke.py bin/kromarec --secure-luxon bin/luxon-kromarec-x86_64-linux-gnu passed with real server processes and synthetic UDP peers, including rejoin, invalid ticket rejection and 900 deliveries with 10 actors. These tests run independently of the plugin.
- No genuine 20230414 Interop or Windows game runtime was available. Compilation against genuine proxies, Harmony binding, TLS pinning compatibility, native ticket forwarding and gameplay are unverified. No claim of successful native login or multiplayer.
