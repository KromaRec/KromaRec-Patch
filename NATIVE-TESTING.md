# One native run · 0.7.5

If the last failed run is still on disk, the collector below can inspect it immediately. Older loaders will lack the two new TLS lines. Preserve that report separately before testing a new build.

Use Windows PowerShell from the extracted KromaRec-Patch directory. Follow README.md for checksums, trusted script review, build, backup and installation. The build command is `.\build.ps1 -GamePath "C:\Games\KromaRec-20230414" -InspectRecNet`. The loader requires genuine generated proxies. Preserve the existing 36-service LAN profile. No repeat of the managed test matrix is needed.

1. With the game closed, set Debug = true under Advanced in the installed BepInEx\config\net.kromarec.patch.cfg. Keep telemetry disabled and Allow Local HTTP = false.
2. Launch once through the authorized platform, reproduce the failure or reach the interface and close normally. Do not restart before collecting.
3. Review the collector and both helper scripts. Follow README.md for trusted files marked as downloaded. Run the following in a fresh shell from the source directory.

```powershell
.\scripts\Collect-NativeEvidence.ps1 -GamePath "C:\Games\KromaRec-20230414"
Get-Content .\native-evidence-075.txt
```

If Unity writes elsewhere, supply -PlayerLog with the full Player.log path. Restore Debug = false. Share only the reviewed report. It is overwritten on subsequent collection. No automatic upload. The two logs have independent line numbers. Check modification times and loader version before interpreting them. MVID identifies a generated module, not a game release. TLS SHAPE marks a possible verifier by parameter types only. Missing wrappers can reflect stripping, spelling or an unscanned assembly.

## Acceptance

4. Look for discovery on HTTPS 443, acceptance of the HTTPS API origin, and callback return. A callback return without directory acceptance is a failure. On a pre-HTTP failure record the first TLS exception before looking at later RecNet messages. Do not enter credentials on unexpected routing.
5. Check native BestHTTP dispatch and the matching backend methods and HTTP results for POST /api/gamesight/event, GET /api/gameconfigs/v1/all and GET /api/config/v1/amplitude. Enable KROMAREC_TRACE_STARTUP=true temporarily only if needed. DataCollection remains disabled. Do not require a collector upload. A dispatch marker is weaker evidence than server receipt.
6. If startup succeeds, test normal platform authorization, account login, profile and fresh Match connection information, then encrypted Photon NameServer, Master and Game handoff. Verify bidirectional movement in one room with two authorized players. Test leave, rejoin and new admission after logout. Do not capture passwords, credentials or packet payloads.

If the process disappears, record the time and check Windows Application events 1000/1001 for the game locally. An upload label or a disconnect exception during teardown does not establish a native crash. Keep dumps and raw logs private.
