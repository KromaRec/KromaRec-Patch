# KromaRec-Patch 0.5.9 · experimental candidate

Reviewed Windows x64 source distribution for Rec Room 20230414, BepInEx 6 IL2CPP and the KromaRec 0.10.6–0.10.8 / Luxon 1.5 stack. The plugin builds on RecFlare’s BestHTTP discovery and Photon AppSettings hooks. The package includes the installer source under KromaRecClient. Native acceptance is pending.

The shipped development config selects http://ns.rec.test:8080, empty MatchUrl and debug logging. Use only a restricted test network and disposable credentials. Direct HTTP still presents HTTP to RecNet. The 0.5.8 native log failed in CDMLNBEJKKH..ctor with that transport. To compare HTTPS services while retaining HTTP discovery, follow the split setup below. For public deployments start with config/https.cfg and replace the example hostname before launch.

Run the following in the extracted root with your existing authorized game directory and its generated Interop assemblies.

~~~powershell
.\build.ps1 -GamePath "C:\Games\KromaRec-20230414"
~~~

The launcher/ directory contains the updated Rust and Slint Launcher 0.3.0 source. Build it as described in LAUNCHER-INTEGRATION.md. Use Settings to select your existing game. Leave the manifest field empty for local compatibility checks. Verify the saved installation, choose the same discovery origin as the plugin, then use Client to install or repair the loader and patch. KromaRec account and server checks can run before selecting a game.

Play uses Steam app 471710 for the registered depot. Standalone launch of this exact game executable is unverified. See STEAM-DEPENDENCY-AUDIT.md and STANDALONE-COMPATIBILITY.md. The package contains source only.

For manual installation, close the game and install KromaRec.Patch.dll into BepInEx/plugins and copy config/net.kromarec.patch.cfg into BepInEx/config only if absent. Keep one active patch. Set BaseUrl using one of the modes below. Leave MatchUrl empty to accept the match service from the directory, or set the advertised match origin explicitly. Set NameServerHost to the Luxon endpoint reachable from the gaming PC and use the operator’s region, realtime app ID and UDP port. Restart after configuration changes.

The game performs account login and renewal. Both explicit and automatic match selection require an accepted discovery directory. Login, refresh, password change and logout invalidate cached credentials at request start. Connection-info must start after all observed session changes complete. The plugin watches discovery and connection-info responses. It allocates a fresh Photon authentication object for each eligible NameServer operation. Master and Game continue using the SDK’s server-issued credentials. Ticket data stays in process memory. The plugin has no polling loop or background HTTP client. General.Debug logs discovery and sanitized HTTP outcomes. DisableTelemetry requests Unity’s exposed analytics settings. The engine can decline them.

### Upgrading from 0.5.8

Close the game. Back up the old DLL outside plugins, replace it with the 0.5.9 Release DLL and preserve your existing configuration. For managed installations update through the rebuilt launcher or Setup to refresh the receipt. Check for the 0.5.9 hooks installed line. Use the supported desktop launch mode if VR is unavailable.

For notebook see ROOT-CAUSE-ANALYSIS.md. The new comparison keeps the 33 hostnames and port 8080 fixed while switching transport. Use NATIVE-TESTING.md before changing the active setup. Changing only BaseUrl cannot turn an HTTP listener into a TLS server. Direct HTTP remains an isolated control, with no expectation that this alone fixes notebook.

## Optional isolated test with HTTP discovery and HTTPS services

This test separates directory delivery from the scheme RecNet receives. It requires a different server setup. Switching only the client config will reject a plain HTTP map. Prefer end-to-end HTTPS when available.

1. Use a disposable 0.10.8 instance on a trusted machine. Stop the previous LAN HTTP listener. Set KROMAREC_NETWORK_MODE=https-proxy, KROMAREC_DOMAIN=rec.test, KROMAREC_HTTPS_PORT=443 and KROMAREC_BIND=127.0.0.1:8080. Keep the Photon gate private. Preserve eu and the existing app ID.
2. Keep the 34 isolated hosts mappings below. The example config/Caddyfile.split.example binds to the specific LAN address 192.168.1.219. Replace both client ACL entries with the isolated test PC address and firewall TCP 443 and 8080 to that PC only. Put only config/local-tls-services.json in /srv/kromarec-discovery. Validate the example with Caddy before use. The LAN HTTP listener serves a static discovery GET only. All 33 services require genuine TLS on 443. The certificate must be trusted by the game for each hostname. Stop if trust fails. Never bypass validation or expose this profile publicly.
3. The default empty MatchUrl now accepts a complete HTTPS map from http://ns.rec.test:8080. For a strict pin even on the first discovery after restart, set MatchUrl = https://match.rec.test as in config/local-tls-services.cfg. This requires all 33 services to use HTTPS. Preserve the rest of the active configuration. A public HTTPS deployment instead uses the normal HTTPS profile below.
4. Keep Debug = true under General for one run and compare the markers in NATIVE-TESTING.md. Do not sign in until the service scheme and origin are correct. To restore direct HTTP, stop the test proxy, restore local-http on the backend and explicitly restore config/local-http.cfg. Never reuse production credentials.

## Isolated local HTTP with KromaRec 0.10.8

1. Use the backend's docs/NETWORK.md and config/local-http.env.example. Set KROMAREC_NETWORK_MODE=local-http, KROMAREC_DOMAIN=rec.test, KROMAREC_BIND=192.168.1.219:8080 and KROMAREC_HTTP_CLIENT to the test PC's private IPv4 address. Use a disposable database, unique test credentials and a private network restricted to that PC. Keep the Photon gate private. Never expose this listener through a tunnel. Passwords and tokens traverse HTTP in clear text. The client cannot distinguish a reused password from a disposable one.
2. On the Windows test PC back up %SystemRoot%\System32\drivers\etc\hosts. Merge the 34 lines from config/local-hosts.example, replacing conflicting rec.test entries. For a server running on the same machine use 127.0.0.1 throughout the mappings and bind the backend to loopback. Keep the test names out of HTTP proxies. Remove these temporary mappings when done.
3. With the game closed, use config/local-http.cfg as BepInEx\config\net.kromarec.patch.cfg on a fresh install. For an existing config edit only [Backend] BaseUrl = http://ns.rec.test:8080 and leave MatchUrl empty. This exact URL explicitly selects the test transport. Use the same URL in Launcher custom settings or Setup. Verify that the plugin logs the local HTTP warning and the hooks installed line.
4. The test directory must match config/local-services.json. The backend advertises notify.rec.test:8080 for SignalR. The game owns WebSocket selection. Confirm ws://notify.rec.test:8080/hub/v1 in the server logs before considering native WS functional.

Photon remains separate. Use 192.168.1.219, UDP 5058, eu and the existing RealtimeAppId. For loopback-only Luxon use 127.0.0.1. The KromaRec-0.10.6-EU folder is a historical overlay only for 0.10.6.

## Public HTTPS and WSS

Use HTTPS for 0.10.6. For 0.10.8 select https-proxy, the deployment domain, external port 443 and a loopback backend. Point the optional Cloudflare Tunnel at that local HTTP listener. Route discovery and every advertised service hostname, preserving Host, forwarded HTTPS scheme and WebSocket upgrades. Use https://ns.YOUR-DOMAIN in the client and Launcher. Keep MatchUrl empty. Public certificate validation stays enabled. There is no automatic HTTP fallback. Provide separately reachable Luxon endpoints for UDP. The HTTP tunnel does not carry this game transport.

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

See verification-0.5.9.md and NATIVE-TESTING.md.
