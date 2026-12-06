# Development handoff • 0.5.1

Use a clean extraction and verify SHA256SUMS. Keep the previous release and config backup outside the plugin directory. The source archive includes no production DLL. Begin with BUILDING.md and record the selected SDK, authorized manifest, BepInEx build and generated assembly versions.

1. Run the root wrapper. If a loader hash differs, compare the exact official pre.2 package. The historical be.697 log alone cannot establish binary identity. For binding errors capture method signatures, assembly names and diagnostics only.
2. Build the Inno package with the verified 0.5.1.0 DLL. Rebuild Launcher separately using LAUNCHER-INTEGRATION.md. Record the DLL digest, receipt and final installed location.
3. Run NATIVE-TESTING.md in order. Stop at a failed entitlement, signature, admission or certificate check and record the first failure. Collect only redacted evidence.
4. Compare real calls to the tested 0.10.5 contracts before requesting backend changes. Re-run verification-0.5.1.md for a new backend and update the accepted-version guards only after contract review.

Unresolved items include native BestHTTP validation, the SDK endpoint representation when DNS resolves to an IP, IL2CPP callback lifetime, gameplay synchronization, installer execution and native performance. A never-completed account request blocks fresh ticket capture for the current lifetime. Restart the client after investigating a missing terminal callback. The plugin performs no timer-based release of that guard.
