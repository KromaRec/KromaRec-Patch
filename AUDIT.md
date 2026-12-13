# Incremental review · 0.6.0

Inputs include the 0.5.3 through 0.5.9 patch snapshots, prior handoffs and verification reports, Windows startup evidence, upstream source and the actual 0.10.8 package. The 0.5.9 baseline ZIP SHA-256 is 28e7e2ad9ed51483ec4ff1d5e7ebf68cff0ef1b6352dd804df424866c8abc1f7.

## Hook inventory and decisions

| Item | Observed history and decision |
|---|---|
| DiscoveryPatch on HTTPManager.SendRequest | 0.5.3 added public dispatch routing. Later code also routed at SendRequestImpl. Removed the public prefix and its required binding. The shared prefix already observed discovery. Check earlier connection selection risk on Windows. |
| SendRequestPatch on HTTPManager.SendRequestImpl | Retained for discovery and account and ticket callbacks. 0.5.5 added local HTTP. 0.5.6 and 0.5.7 used the same request patch. The relative fallback could only operate downstream. Removed it and per-path startup logging. |
| StartupFrames | 0.5.7 added the Unity log listener. The known frames are recorded. Removed the reflected subscription, lifetime management and test doubles. The separate URI probe had already been removed by 0.5.9. |
| PhotonPatches | Unchanged since 0.5.4. Keep the 20230414 AppSettings postfix, configurable Realtime UDP server and EU. |
| TicketAuth | Stable across the seven snapshots. Keep regular and once authentication prefixes, server handoff and credential invalidation. Reflection remains where required to validate obfuscated bindings. |
| UnityTelemetryPatch | Stable since 0.5.4. Supported opt-out with optional retry, no analytics transport hook. Unity may reject its settings. |

## Final review

- Reviewed changes to Plugin, ClientSettings, ServiceDirectory and dispatch against the baseline. Preserved HTTP errors, callback identity, synchronous re-entry and stale response guards. Added rollback if an exception escapes and rejected duplicate settings. See ROOT-CAUSE-ANALYSIS.md for limits.
- Reviewed the project references, Cecil gate, build paths, six profiles, version checks, installer receipt and Launcher source list. No new runtime package. The old partial 0.10.6 overlay is excluded. No backend or Luxon binary is bundled.
- Reviewed profile export and test fixtures. HTTPS checks continue to enforce chain and host validation. The loopback test proxy disables issuance of TLS session tickets for short certificate-only probes to avoid close races. This test-only setting is unrelated to Photon tickets.
- No Steam dependency in the plugin compilation path. Discovery of registered installations and authorized launch remain isolated in the Launcher. The Steam failure remains independently unverified. No entitlement, security, telemetry collection or anti-cheat changes.
- Remaining risks include the timing of the consolidated hook, native exception propagation, incomplete native service state, unknown HTTP rules and private-CA interoperability. The tests do not model native coroutine execution. No new hook on an unverified type was added.
