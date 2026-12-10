# Development handoff • 0.5.2

Start with a clean extraction. Confirm ARCHIVE-INVENTORY.txt, SHA256SUMS and root build.ps1. The launcher/ tree depends on parent sources. The separately distributed older Launcher executable expects a different patch.

1. Build the updated Launcher with LAUNCHER-INTEGRATION.md. Check server and account operations first with Steam closed. Verify no credentials appear in launcher settings or logs.
2. Select the existing authorized 20230414 installation. Verify its trusted manifest, review loader identity and use existing matching generated proxies if available. Missing Interop needs a supported game start. Use BUILDING.md to produce the real DLL and record its SHA-256.
3. Perform installation, update, repair and rollback from a disposable copy. Build the optional Inno package only with the verified production DLL. Use NATIVE-TESTING.md for platform, TLS and two-client acceptance.
4. For a failure capture the stage, UTC time, sanitized host, method and status, or type and signature for binding problems. Keep secrets out of reports. Reproduce a backend divergence against 0.10.6 before proposing an API change.

The Windows launcher dev target linked successfully on Linux. The game itself, Windows credential store, native hooks, real setup execution, platform licensing and BestHTTP trust remain open. No verified supported standalone route was found for this Steam build.
