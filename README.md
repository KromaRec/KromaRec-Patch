# KromaRec-Patch 0.5.2

Reviewed Windows x64 source distribution for Rec Room 20230414, BepInEx 6 IL2CPP and the KromaRec 0.10.6 / Luxon 1.5 stack. The plugin builds on RecFlare’s BestHTTP discovery and Photon AppSettings hooks. The package includes the installer source under KromaRecClient. Native acceptance is pending.

Run the following in the extracted root with your existing authorized game directory and its generated Interop assemblies.

~~~powershell
.\build.ps1 -GamePath "C:\Games\KromaRec-20230414"
~~~

The launcher/ directory contains the updated Rust and Slint Launcher 0.3.0 source. Build it as described in LAUNCHER-INTEGRATION.md. Use Settings to select your existing game. Leave the manifest field empty for local compatibility checks. Verify the saved installation, choose your HTTPS server, then use Client to install or repair the loader and patch. KromaRec account and server checks can run before selecting a game.

Play uses Steam app 471710 for the registered depot. Standalone launch of this exact game executable is unverified. See STEAM-DEPENDENCY-AUDIT.md and STANDALONE-COMPATIBILITY.md. The package contains source only.

For manual installation, close the game and install KromaRec.Patch.dll into BepInEx/plugins and copy config/net.kromarec.patch.cfg into BepInEx/config only if absent. Keep one active patch. Edit BaseUrl to the discovery HTTPS origin. Leave MatchUrl empty to accept the match service from the directory, or set the same HTTPS origin explicitly. Set NameServerHost to the Luxon endpoint reachable from the gaming PC and use the operator’s region, realtime app ID and UDP port. Restart after configuration changes.

The game performs account login and renewal. Both explicit and automatic match selection require an accepted discovery directory. Login, refresh, password change and logout invalidate cached credentials at request start. Connection-info must start after all observed session changes complete. The plugin watches discovery and connection-info responses. It allocates a fresh Photon authentication object for each eligible NameServer operation. Master and Game continue using the SDK’s server-issued credentials. Ticket data stays in process memory. The plugin has no polling loop or background HTTP client. General.Debug logs discovery and sanitized HTTP outcomes. DisableTelemetry requests Unity’s exposed analytics settings. The engine can decline them.

### HTTPS

Configure DNS for the discovery and advertised service names. Serve the matching certificate and intermediate chain on the reverse proxy. For a private CA, distribute its public root through the deployment’s trusted Windows administrator. Test Windows trust from the gaming PC with scripts/Test-DiscoverySchannel.ps1. Run tools/https_preflight.py against the same deployment using the operator’s public CA PEM if required. The --ca option belongs to the preflight process.

The game uses BestHTTP with its own configured verifier. A successful Windows or Python test establishes only that client’s trust path. A native rejection after both tests pass remains a compatibility blocker. Capture the discovery hostname, certificate chain and first native error. The plugin leaves the transport choice, verifier and platform checks intact.

See verification-0.5.2.md for test coverage and NATIVE-TESTING.md for Windows acceptance.
