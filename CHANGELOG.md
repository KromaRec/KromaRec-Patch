# 0.6.0 · experimental · 2026-12-13

- Consolidate BestHTTP dispatch, remove speculative relative routing and the reflected Unity log listener, and stream validation of the 33 origins.
- Invalidate admission and nested tickets on escaping discovery callback errors. Reject duplicate INI keys before binding.
- Add a verified HTTPS profile export, build profile checks, regression tests and updated Setup and Launcher sources.
- Native RecNet initialization remains open. See NATIVE-TESTING.md before deployment.

# 0.5.9 · experimental · 2026-12-13

- Preserve real 4xx/5xx discovery responses for the game. Validate the successful directory directly from bounded UTF-8 bytes before handing off the untouched response. Remove the three pre-callback URI probes.
- Add a same-port HTTPS profile for external termination and a managed adapter test against live 0.10.8 through TLS on 8080. Update loader fixtures, Setup and Launcher version checks.
- Native notebook remains unresolved. No changes to the backend or native constructors.

# 0.5.8 · 2026-12-12

- Align empty MatchUrl with the launcher for isolated HTTP discovery. Accept a complete allowlisted HTTP or HTTPS directory before the game callback. Reject mixed maps and mid-session downgrades.
- Align development examples, plugin and Setup defaults. Preserve explicit pins, a separate HTTPS template, EU Photon settings and existing user configs.
- Include a focused wrapper signature report in build.ps1 and add live directory, constructor-input, listener and installer tests. No new runtime hooks. Native notebook resolution remains unverified.

# 0.5.7 · 2026-12-12

- Support an explicit HTTP discovery and HTTPS services test profile, with exact validation of all 33 service origins before the game callback. Retain the existing isolated HTTP and regular HTTPS profiles.
- Add optional sanitized Unity startup frames, four build configuration checks, launcher and Setup support, and 0.10.8 HTTP and TLS regressions.
- No changes to the relative URI resolver, Photon admission, session lifecycle or certificate validation. Native notebook resolution remains open.

# 0.5.6 · 2026-12-12

- Retain the validated API origin. Guard relative BestHTTP URIs before reading AbsoluteUri. Resolve only the three known method and path pairs in isolated HTTP mode.
- Add debug-only IL2CPP URI checks, API submission markers and missing-service reporting. Add local config to the build checks and align installer and launcher receipts.
- Native notebook resolution remains open. See verification-0.5.6.md.

# 0.5.5 · 2026-12-12

- Support explicit local HTTP for the default 0.10.7 test directory. Require isolated Windows hosts entries, exact service mapping and consistent transport. Reject invalid discovery bodies before passing them to the game.
- Update Launcher origin handling, installer validation and local account, ticket and WS regression tests. Retain the EU defaults, public HTTPS and manifest-free build.

# 0.5.4 · 2026-12-11

- Set the configurable Luxon default to 192.168.1.219:5058, region eu, across plugin, examples, launcher and Setup. Preserve existing installs.
- Add a Schannel check against the installed BaseUrl and correlate recent discovery logs. Test all required service certificates on demand. A supplied private CA augments normal public roots in the diagnostic process.
- Retry declined Unity settings once at a subsequent AppSettings call on the loading thread. Guard the public HTTP hook against relative URIs.
- Retain encrypted tickets, callback ownership and the manifest-free build fixes.

# 0.5.3 · 2026-12-11

- Route ns.rec.net in the public BestHTTP SendRequest overload before connection preparation. Keep session and ticket observation in SendRequestImpl. Check both signatures before building.
- Add a discovery transport warning and optional origin-only debugging. Extend trusted HTTPS checks to Auth, Accounts and Matchmaking and add a TLS 1.2 diagnostic mode.
- Request Unity tracking limits before disabling collection. Update the installer, embedded launcher sources and receipt version together.

# 0.5.2 • 2026-12-07

## 0.5.2 manifest-free revision

- Build and install from the selected local game and generated Interop. An explicitly supplied trusted depot record still enforces the four fingerprints.
- Use one read-only compatibility reader for the build, Launcher and Setup. Reject wrong architecture, unsupported Unity or IL2CPP metadata and incompatible Photon bindings.
- Exercise both installer packaging modes, rejected local inputs and the Launcher path without Steam.


- Integrated Launcher 0.3.0 source directly with the current production files. Local discovery prefers existing complete directories and defers Steam lookup to the platform adapter. Setup accepts an exact existing directory and stops creating direct game shortcuts.
- Preserved the Steam Play path and the separate optional acquisition utility. Added optional Steam process diagnostics. Existing installs use local game-file checks.
- Added loader core hash checks to Launcher install and Play, receipt-only repair for identical DLLs, conflict rejection for discovery origins and consistent installation locking.
- Discarded obsolete ticket and discovery responses before text decoding. Guarded requests crossing a reset and retained commit-time generation checks.
- Expanded the build wrapper with Cecil binding validation. Added 0.10.6 live account switching, launcher integration, dependency boundary and performance checks.

# 0.5.1 • 2026-12-06

- Restored the corrected Unity aliases, rediscovery session guard, root build entry point, regression coverage and installer receipts from the prior repair.
- Isolated optional telemetry controls. Added Harmony teardown, per-lifetime session counters and single-use response forwarding. Moved IL2CPP callback creation outside the session lock.
- Added recovery for delegate conversion failures, diagnostics for HTTP and trust problems, concurrent duplicate and reset tests, and a verified embedded-source update for Launcher 0.3.0.
- Versioned the DLL, BepInEx metadata, installer, receipt, log check and test fixtures together. Added hash-checked backup and installer staging recovery.

# 0.5.0

- Restored the reference AppSettings factory hook for Realtime UDP, server, port, region and app ID. Voice and Chat keep their game settings.
- Replaced the unconditional 0.4.0 authentication rejection with per-operation custom authentication on the configured encrypted NameServer peer.
- Guarded discovery and ticket callbacks against out-of-order completion. Preserved game callbacks. Restricted redirect handling for discovery and credential endpoints.
- Reduced the plugin to required network hooks and Unity’s supported telemetry controls. Removed body and query logging.
- Updated the installer’s required DLL identity and setup version. Serialized installer staging and compilation across concurrent builds.

## Pre-native review, 2026-12-03

- Prevented connection-info callbacks overlapping logout, token renewal, login or password rotation from restoring stale credentials.
- Required successful directory validation with an explicit MatchUrl and rechecked the ticket after constructing the Photon auth argument.
- Consumed successful ticket responses once and checked raw response size before decoding. Retained only the Auth and Match origins after directory validation.
- Rejected conflicting depot manifest headers. Added installer staging regressions and a compile-only test using the pinned loader APIs.
