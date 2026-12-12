# KromaRec-Patch 0.5.4

Reviewed Windows x64 source distribution for Rec Room 20230414, BepInEx 6 IL2CPP and the KromaRec 0.10.6 / Luxon 1.5 stack. The plugin builds on RecFlare’s BestHTTP discovery and Photon AppSettings hooks. The package includes the installer source under KromaRecClient. Native acceptance is pending.

Run the following in the extracted root with your existing authorized game directory and its generated Interop assemblies.

~~~powershell
.\build.ps1 -GamePath "C:\Games\KromaRec-20230414"
~~~

The launcher/ directory contains the updated Rust and Slint Launcher 0.3.0 source. Build it as described in LAUNCHER-INTEGRATION.md. Use Settings to select your existing game. Leave the manifest field empty for local compatibility checks. Verify the saved installation, choose your HTTPS server, then use Client to install or repair the loader and patch. KromaRec account and server checks can run before selecting a game.

Play uses Steam app 471710 for the registered depot. Standalone launch of this exact game executable is unverified. See STEAM-DEPENDENCY-AUDIT.md and STANDALONE-COMPATIBILITY.md. The package contains source only.

For manual installation, close the game and install KromaRec.Patch.dll into BepInEx/plugins and copy config/net.kromarec.patch.cfg into BepInEx/config only if absent. Keep one active patch. Edit BaseUrl to the discovery HTTPS origin. Leave MatchUrl empty to accept the match service from the directory, or set the same HTTPS origin explicitly. Set NameServerHost to the Luxon endpoint reachable from the gaming PC and use the operator’s region, realtime app ID and UDP port. Restart after configuration changes.

The game performs account login and renewal. Both explicit and automatic match selection require an accepted discovery directory. Login, refresh, password change and logout invalidate cached credentials at request start. Connection-info must start after all observed session changes complete. The plugin watches discovery and connection-info responses. It allocates a fresh Photon authentication object for each eligible NameServer operation. Master and Game continue using the SDK’s server-issued credentials. Ticket data stays in process memory. The plugin has no polling loop or background HTTP client. General.Debug logs discovery and sanitized HTTP outcomes. DisableTelemetry requests Unity’s exposed analytics settings. The engine can decline them.

### Upgrading from 0.5.3

Close the game. Back up the old DLL outside plugins, replace it with the 0.5.4 Release DLL and preserve your existing configuration. For managed installations update through the rebuilt launcher or Setup to refresh the receipt. Check for the 0.5.4 hooks installed line. Use the supported desktop launch mode if VR is unavailable.

## EU defaults for existing deployments

KromaRec-0.10.6-EU contains only changed backend files. Merge them into the matching 0.10.6 source tree and rebuild to update the compiled fallback and PhotonConfig.CloudRegion. Set KROMAREC_PHOTON_REGION=eu in the active server environment. Merge packaging/luxon.config.example.yml into Luxon's active config.yml, preserving your local options. Restart both services. The LAN example assumes NameServer, Master and Game share the same host. Keep the private gate on loopback.

For an existing installation edit BepInEx\config\net.kromarec.patch.cfg if needed. Set Photon.NameServerHost to 192.168.1.219, NameServerPort to 5058 and Region to eu for this LAN. This host is the UDP endpoint. Discovery still uses https://ns.rec.test. Close the game before editing.

### Check the native TLS failure

Enable General.Debug temporarily. Start once through the authorized platform, close the game and run from the source directory in Windows PowerShell.

~~~powershell
.\scripts\Test-DiscoverySchannel.ps1 -GamePath "C:\Games\KromaRec-20230414" -Tls12
python tools/https_preflight.py https://ns.rec.test --tls12 --all-services --ca C:\KR\root.crt
~~~

Use the public certificate of your verified issuing CA for --ca. Omit --ca to use default roots alone. The extra CA applies only to Python. Omit --tls12 for normal protocol negotiation. The optional all-services check contacts every required origin from the trusted directory without account credentials.

For Caddy internal TLS, resolve ns.rec.test and the advertised service hosts to the HTTPS proxy on the client network. Confirm the leaf SAN covers each name, the server supplies its intermediate chain and the client clock is correct. Have the administrator verify the CA fingerprint independently and provision the public root through Windows trusted root management. Keep CA private keys on the issuer. For public TLS use a domain you control with matching backend service URLs, DNS and a publicly trusted full chain. Change BaseUrl only when the deployment actually uses that domain.

SCHANNEL=HTTP_RESPONSE means Windows received HTTP 200. LAST_LOG_DISCOVERY is an observation from the last 2,000 log lines and can be stale. If the certificate stage still fails in the game, compare the actual SNI and chain at the proxy. The game may enforce a separate policy. No supported game-specific trust import has been verified. This revision does not change native certificate verification.

Steam initialization and OpenVR errors are separate startup checks. Use the supported desktop launch option where available. Run KromaRecClient/scripts/Test-PlatformStartup.ps1 with -GamePath and -Since set to the test start time. The launcher retains the registered platform Play route. Independent standalone gameplay remains unverified.

See verification-0.5.4.md and NATIVE-TESTING.md.
