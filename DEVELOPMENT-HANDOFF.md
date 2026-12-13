# 0.6.0 · 2026-12-13 · native acceptance pending

Use the matching installer or rebuild Launcher 0.3.0 from this tree. Preserve the 12 embedded build inputs, EU and AppId defaults, quoted "-t:Rebuild", script-relative sibling-first and nested fallback layouts, optional -ClientPath and manifest-free build. Keep all six profiles, especially config/https-8080.cfg. Never append a second MatchUrl.

0.5.9 direct HTTP got past discovery before a null and constructor failure. Private HTTPS stopped earlier. 0.6.0 uses only SendRequestImpl for routing and response observation. First confirm that the configured server still receives GET /. Then run the trusted HTTPS comparison and collect genuine obj/RecNet-signatures.txt, the first sanitized stack and time-correlated server statuses. Keep distinctions between directory acceptance, native initialization and gameplay. Do not infer native state from managed fixtures. See ROOT-CAUSE-ANALYSIS.md and NATIVE-TESTING.md. No server changes are pending on current evidence.

Earlier entries below record historical results. Current instructions take precedence.

# 0.5.9 · experimental candidate

Do not repeat the successful standalone URI probe or treat a request rewrite as a pre-constructor fix. The 0.5.8 Windows log shows three CDMLNBEJKKH..ctor failures and zero startup sends. A real Windows A/B result and obj/RecNet-signatures.txt are missing. Follow NATIVE-TESTING.md. Keep the KromaRec API, Luxon admission, EU defaults, both config paths and manifest-free build. Do not mark this candidate accepted until the three requests arrive from the game and startup passes notebook.

# 0.5.8 · 2026-12-12

The supplied 0.5.7 Windows log confirms successful HTTP discovery and three failures with the same first constructor frame, CDMLNBEJKKH..ctor. See AUDIT.md. No genuine Interop was available here. Preserve obj/RecNet-signatures.txt from a genuine build for comparison with the actual exception stack. Never publish proprietary assemblies, credentials or raw logs.

The default development profile uses Debug true and empty MatchUrl. A plain 0.10.8 local-http backend still supplies HTTP. Use the split profile or fully trusted HTTPS to test the scheme hypothesis. The default profile recognizes the split map without another config edit. For persistent downgrade protection pin the TLS profile explicitly. Keep the EU defaults, original app ID, quoted "-t:Rebuild", both layouts, -ClientPath and manifest-free build.

# 0.5.7 · 2026-12-12

The developer confirmed native 0.5.6 loading, local discovery and three successful IL2CPP URI probes. No matching BestHTTP startup markers appear in the provided log. Do not repeat the relative URI fix. Retrieve the earliest Unity exception frames and compare actual HTTP and trusted HTTPS service runs using NATIVE-TESTING.md. Never assume a generated wrapper identifies a throwing method without its exception stack.

The 0.10.8 Gamesight route now returns 200. Preserve the exact local HTTP profile, the explicit HTTPS service pin, EU 192.168.1.219:5058 and unchanged RealtimeAppId. Keep the quoted "-t:Rebuild", sibling and nested resolution, -ClientPath, script-relative paths and both repository configs. No genuine 0.5.7 build or native result yet.

# 0.5.6 · URI construction

Windows 0.5.5 loaded with local HTTP. The supplied log records Invalid URI scheme during construction of three API requests before notebook. It contains neither the constructed URL nor a throwing method for the exception. A null reference precedes the errors and a dictionary lookup fails later during shutdown. Neither has a key or caller that ties it to discovery. All required keys exist on the disposable 0.10.7 server.

Confirmed code defect in 0.5.5: SendRequestImpl read AbsoluteUri even for relative input. Managed System.Uri throws InvalidOperationException in that case. This alone does not reproduce the native message. The 0.5.6 resolver can only run if RecNet hands BestHTTP a request. The simulated URI policy failure exercises diagnostic isolation only. Keep the two stages separate.

Use NATIVE-TESTING.md to locate the first missing marker. If construction stops upstream, capture a symbolized exception stack and the scheme and port only. Check the actual RecNet builder before any further hook changes. Never log query strings, tokens or request bodies. Keep HTTPS validation, the isolated local allowlist, EU settings, quoted "-t:Rebuild", both layouts, -ClientPath and all config checks.

# 0.5.5

The exact discovery URL http://ns.rec.test:8080 selects the isolated development profile. Keep the local directory fixture synchronized with 0.10.7 and the hosts example. Production uses HTTPS and WSS. Authentication, refresh and encrypted Photon admission stay with the existing clients and server. RecFlare's public SendRequest hook is retained with a configured authority and scheme. No native certificate override or automatic downgrade is used.

Keep the quoted "-t:Rebuild", sibling-first and nested client discovery, -ClientPath, script-relative paths, both config tests and EU defaults. The 0.5.3 native load was confirmed by the developer. Verify 0.5.5 separately, including the game’s response to a rejected discovery body, WS selection and a two-client session.

# Permanent European default · 2026-12-12

Keep NameServerHost = 192.168.1.219, NameServerPort = 5058 and Region = eu in future versions across Patch, Client, Launcher, KromaRec and Luxon. Preserve explicit operator overrides. Existing installations must update the active BepInEx config, KROMAREC_PHOTON_REGION=eu and Luxon config.yml Regions list together. Protocol fixtures use loopback addresses only for isolation.

# 0.5.4 handoff

The developer confirmed native 0.5.3 hooks and a GET targeting ns.rec.test:443. LegacyTlsAuthentication.NotifyServerCertificate still reported user_canceled(90) before summer. Routing is confirmed. Certificate acceptance remains open. See README for the differential test. Check a fresh process with Debug enabled and correlate its time with Caddy. Never infer successful gameplay from a managed or wire test.

Keep the quoted "-t:Rebuild", sibling-first and nested client path resolution, optional -ClientPath, both config tests and optional manifest. Keep the requested LAN Photon default configurable. The 0.5.2 digest below belongs only to that earlier build.

# 0.5.3 connection handoff

The developer confirmed native 0.5.2 loading. Its BestHTTP LegacyTlsAuthentication.NotifyServerCertificate raised user_canceled(90) before RecNet reported summer. This identifies the certificate processing stage. The log does not identify a particular trust anchor or establish that a new routing hook will solve it. Preserve both build fixes below and the 0.5.2 evidence as historical results.

Next native checkpoint: verify both BestHTTP signatures, build the new plugin, check its load line and compare the HTTPS origin with the reverse proxy log. Require an accepted directory before testing login and encrypted Photon admission. Steam startup and OpenVR Init_PathRegistryNotFound are separate game/platform issues. Desktop startup still uses the platform's supported launch settings. Unity can reject preferences.

# Development handoff • 0.5.2

## Windows build confirmed by the developer · 2026-12-10

PASS on Windows x64 using genuine local Rec Room Interop without a Steam manifest. Managed tests and both BepInEx configuration tests passed. Release DLL compilation took 46.98 seconds with 0 errors and 0 warnings. Developer-reported DLL SHA-256: `308CA2A1BB9A36CCFB76C30B8F347F51941F713DEAD354A29B206A164E5D7F4A`. Native gameplay remains unverified.

Preserve the quoted `"-t:Rebuild"` argument to Run-DotNet and the sibling-first, nested-fallback configuration lookup with optional -ClientPath in subsequent versions.


Start with a clean extraction. Confirm ARCHIVE-INVENTORY.txt, SHA256SUMS and root build.ps1. The launcher/ tree depends on parent sources. The separately distributed older Launcher executable expects a different patch.

1. Build the updated Launcher with LAUNCHER-INTEGRATION.md. Check server and account operations first with Steam closed. Verify no credentials appear in launcher settings or logs.
2. Select the existing authorized 20230414 installation. Start with the manifest field empty. Run the local preflight and use its matching generated proxies. If a trusted depot export is available, repeat with it and record both outcomes. Missing Interop needs a supported game start. Use BUILDING.md to produce the real DLL and record its SHA-256.
3. Perform installation, update, repair and rollback from a disposable copy. Build the optional Inno package only with the verified production DLL. Use NATIVE-TESTING.md for platform, TLS and two-client acceptance.
4. For a failure capture the stage, UTC time, sanitized host, method and status, or type and signature for binding problems. Keep secrets out of reports. Reproduce a backend divergence against 0.10.6 before proposing an API change.

The Windows launcher dev target linked successfully on Linux. The game itself, Windows credential store, native hooks, real setup execution, platform licensing and BestHTTP trust remain open. No verified supported standalone route was found for this Steam build.

## Repository layout for subsequent versions

Development uses sibling Projects/KromaRec-Patch and Projects/KromaRecClient repositories. Preserve both configuration checks. build.ps1 prefers the sibling client, then the nested copy shipped in the archive. An explicit -ClientPath overrides discovery. Relative arguments resolve from the build script directory.
