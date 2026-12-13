> Historical evidence for earlier releases. For 0.6.0 see AUDIT.md and verification-0.6.0.md.

# Code audit • 0.5.2

## Manifest-free revision

Source baseline: the 0.5.2 ZIP, SHA-256 9865602f0a1b59a5ff490fa50642c3a5452f450d9179b98be7ce662e2b80f425. Its internal hashes passed before editing. The older findings below describe the preceding revision.

The original build searched multiple directories and stopped before looking at Interop if a depot export was absent. Setup and the Launcher also required the export for local operations. The revised entry points share scripts/Test-LocalGame.ps1. The installer builder embeds depot hashes only on explicit request. An invalid selected record fails verification. Format-only success is reported as unverified depot identity.

The prior metadata reader did not check the BestHTTP hook or the Photon peer hierarchy even though the plugin uses them. The updated reader inspects those bindings before production compilation. Test fixtures cover a missing HTTPRequest argument and a static Photon overload. No production C# plugin source changed. The reviewed diff affects the build and compatibility scripts, installer packaging and destination validation, Launcher management actions and UI, test fixtures and documentation. Game platform launch, certificate validation, HTTP callbacks and ticket handling use the original 0.5.2 implementation.

## Earlier 0.5.2 audit


The original 0.5.1 ZIP matched 1afe39e237fa9f7f77a1ba483d7db1bad5013cb3970f0a4f562ff0dc872bbe52 and its internal checksums. Review included the C# production compile list, loader references, regression fixtures, launcher sources, configuration, setup and build scripts. The Steam-specific findings are in STEAM-DEPENDENCY-AUDIT.md.

| Source | Findings and disposition |
| --- | --- |
| Plugin.cs, UnityTelemetryPatch.cs | Updated assembly and plugin version together. Preserved explicit Unity aliases, independent supported setters, missing API isolation, duplicate-load guard and Harmony cleanup. Failed hook registration requests cleanup. Native unload still needs a real run. |
| SendRequestPatch.cs | Older callbacks decoded obsolete bodies. Added pre-decode eligibility checks and a lifetime snapshot across request classification. Commit checks still reject mid-parse invalidations. Callback forwarding stays in finally. The pending-session barrier assumes a terminal BestHTTP callback. A lost completion requires investigation and a restart. |
| PhotonTicketCache.cs, TicketAuth.cs | Added synchronized IsPending. Retained memory-only credentials, response bounds, expiry margin, canonical subject and audience checks. Authentication checks the configured NameServer and encryption, then rechecks the credential after constructing the SDK object. An already-dispatched operation relies on server revocation. |
| AuthFactory.cs, PhotonBindings.cs, PhotonPatches.cs | Reviewed marker readback, enum aliases, null AppSettings and instance signatures. Added isolated build-time Cecil checks for both Photon bindings and the zero-argument AppSettings factory. Native method ownership, peer address and detours remain unverified. |
| ClientSettings.cs, StartupTrace.cs | Preserved exact HTTPS authority matching, explicit MatchUrl agreement, port and directory validation. Live 0.10.6 map accepted. |
| build.ps1, csproj and scripts | Verified root entry, SDK selection, expected local assembly identities, pinned hash list, failure propagation and production-only project. The synthetic binding test uses a distinct managed test assembly after production prerequisites. Only the production project can produce an installable build. |
| KromaRecClient | Setup previously offered direct launcher shortcuts outside the verified flow and could append a folder to the selected installation. Removed shortcuts, selected the exact directory and kept identity gates. Process enumeration is opt-in. No game acquisition during setup. |
| launcher/src | Removed duplicate registry and guessed Steam searches from game.rs. Added local-first discovery, matching loader hashes, receipt repair, shared operation locking and rejection of conflicting service origins. Server changes are held during active work. A new sign-in clears stale profile text. |
| Tests | Added stale body decode assertions, live second-account handoff, production metadata shape tests, installation discovery and receipt recovery, integrity checks on real loader bytes, standalone source checks and a paired benchmark. |

The launcher test vault is in-memory on Linux. Windows Credential Manager, Steam registration and native install behavior require Windows. Repair operations use individual atomic writes with integrity checks. A power loss between DLL and receipt updates can require repair. A saved receipt is a consistency check and does not authenticate origin. No proprietary game assemblies, credentials or release binaries are included.
