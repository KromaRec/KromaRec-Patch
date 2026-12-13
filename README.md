# KromaRec-Patch 0.6.0 · experimental Windows x64 source

Target environment is an authorized Rec Room 20230414 installation, Unity 2020.3.33f1, BepInEx 6 IL2CPP, HarmonyX, KromaRec 0.10.8 and Luxon 1.5. The native startup failure remains unresolved. This package contains source only. See verification-0.6.0.md for the test boundaries.

## Start here

1. Compare the ZIP with its separate SHA-256 file. Extract to a new source folder outside the game. Keep KromaRecClient and launcher with the project.
2. Follow BUILDING.md. Generate Interop locally using the authorized platform launch and matching loader. Close the game and build in x64 PowerShell with SDK 6.0.428.

~~~powershell
.\build.ps1 -GamePath "C:\Games\KromaRec-20230414"
~~~

3. Select **one** profile below. Back up the current plugin and configuration. Deploy only the newly built DLL. Preserve existing settings and edit each key once. See NATIVE-TESTING.md for the exact acceptance procedure and LAUNCHER-INTEGRATION.md for managed updates.

## Isolated HTTP and WS

Use config/local-http.cfg or the identical config/net.kromarec.patch.cfg. Merge the 34 mappings from config/local-hosts.example into the Windows hosts file after checking for conflicts. All names must resolve to the same test server, 192.168.1.219 here or 127.0.0.1 for loopback. Restrict TCP 8080 to the single test PC 192.168.1.206. See BACKEND-REQUIREMENTS.md.

The defaults are http://ns.rec.test:8080, empty MatchUrl, EU region `eu`, UDP NameServer 192.168.1.219:5058 and AppId 7a6eafd9-8a49-47bd-98da-c743525a3e72. No proxy or CA is required. Plaintext exposes credentials and tickets. Use only disposable accounts on an isolated network. The original game's support for HTTP service requests remains unknown.

## Public HTTPS and WSS

Use an operator-controlled DNS domain and publicly trusted TLS termination for discovery and every service. The .test profiles are lab examples. With Python 3 available, replace the example hostnames and verify the configured server before deployment.

~~~powershell
py -3 .\tools\https_preflight.py https://ns.example.org --write-profile .\verified-https.cfg --photon-host udp.example.org
~~~

This optional command uses Python's default trust store, checks all 33 services, exercises startup routes and SignalR negotiation, and writes a new configuration with a pinned MatchUrl. It refuses to overwrite a file. Verify the operator and domain independently. A passing preflight does not certify BestHTTP or Schannel. Configure Luxon separately. Preserve all TLS, revocation and platform checks.

Read ROOT-CAUSE-ANALYSIS.md for evidence and limitations. The historical 0.5.x reports refer only to their corresponding versions. Licenses and notices for inherited code remain included.
