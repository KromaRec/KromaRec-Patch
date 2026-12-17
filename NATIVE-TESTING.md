# Native acceptance

Use README.md for verification, individual script review, compilation and installation. Use a single authorized 20230414 game client and an unchanged 0.10.9 server first. Close the game between runs. Keep 36 services and the EU server configuration constant.

1. With the LAN HTTPS pair in TLS-COMPATIBILITY.md, check Windows time, DNS and reachability. Verify the served issuer independently and use the read-only root check if appropriate. Run curl and the strict .NET preflight. Record status flags, chain length, validity and SAN presence. If the certificate cannot meet policy, switch to a real domain with a publicly trusted certificate. Never disable checks.
2. Run build.ps1 with -InspectRecNet. Inspect recnet-signatures.txt. This lists declarations only. Both URI constructors and the factory have zero installed diagnostic hooks by design. A stale Trace RecNet URI entry cannot enable them. Ensure no old DLL is present.
3. For one test set Debug = true under Advanced in the installed configuration. Leave Disable Telemetry = true. Start normally. Expect the 0.7.3 load and hooks-disabled line. A loader banner alone does not establish successful plugin initialization. If the old patch-backend warnings persist, capture their method names and check other plugins.
4. Look for discovery on HTTPS 443, acceptance of the HTTPS API origin, and callback return. A callback return without directory acceptance is a failure. On a pre-HTTP failure record the first TLS exception before looking at later RecNet messages. Do not enter credentials on unexpected routing.
5. Check native BestHTTP dispatch and the matching backend methods and HTTP results for POST /api/gamesight/event, GET /api/gameconfigs/v1/all and GET /api/config/v1/amplitude. Enable KROMAREC_TRACE_STARTUP=true temporarily only if needed. DataCollection remains disabled. Do not require a collector upload. A dispatch marker is weaker evidence than server receipt.
6. If startup succeeds, test normal platform authorization, account login, profile and fresh Match connection information, then encrypted Photon NameServer, Master and Game handoff. Verify bidirectional movement in one room with two authorized players. Test leave, rejoin and new admission after logout. Do not capture passwords, credentials or packet payloads.

After reviewing the optional script, unblock only that file if RemoteSigned requires it. Extract fixed labels before the next game launch.

```powershell
Get-Content -LiteralPath .\scripts\Read-RecNetTrace.ps1
Unblock-File -LiteralPath .\scripts\Read-RecNetTrace.ps1
.\scripts\Read-RecNetTrace.ps1 -GamePath 'C:\Games\KromaRec-20230414' |
    Set-Content -Encoding ASCII .\lan-events.txt
```

Name subsequent output files public-events.txt and tunnel-events.txt. Restore Debug = false. Compare issuer type, transport stage, profile count, first native error, API receipt and admission results. Send only reviewed event labels and optional method signatures. Never send the raw log, server environment, private key or account data.

Local HTTP is for a disconnected development network with disposable accounts only. It exposed valid HTTP URI inputs that the game rejected. It is not a fallback for failed TLS. A public domain changes the hostname and often the chain, so a successful public run would show a viable deployment without identifying a specific private-CA rule.
