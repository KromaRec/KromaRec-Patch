# Native acceptance

1. Verify the depot, record the loader version and build using BUILDING.md. Confirm the protected game starts through its supported platform flow. Check for the 0.5.0 hook installation line.
2. Enable General.Debug, run both trust checks, then confirm the native discovery callback accepts the directory. Compare the first failing stage if the checks disagree.
3. Log in with a disposable local account, verify the profile and load the dorm. Confirm connection-info succeeds and Luxon admits the same account through NameServer, Master and Game.
4. Check the SDK’s actual ServerAddress at the initial auth boundary (particularly with DNS names). Verify the AppSettings factory and marker-based auth-object readback against the real generated wrappers. If a binding differs, record only type names, signatures and marker readback. Keep tokens and account data out of logs.
5. Join two authorized clients to the same instance. Exercise events, leave/rejoin, logout and account switch. Check the previous ticket is rejected after revocation. Measure native CPU/RAM and record telemetry settings readback.
6. Build and install the signed-off DLL using the 0.5.0 installer, then rerun setup to verify an existing config survives repair.

The managed fixtures in tests represent API shapes for deterministic regression tests. They cannot establish IL2CPP marshaling, Harmony detours, native TLS, platform startup, VR or rendered gameplay.

### Record the Windows run

Enable General.Debug in the game config, close the game, and record a new start time before each launch. Substitute the hostnames used by the deployment.

~~~powershell
$start = Get-Date
$game = 'C:\Games\KromaRec-20230414'
.\scripts\Test-DiscoverySchannel.ps1 -Discovery https://ns.rec.test
py -3 tools/https_preflight.py https://ns.rec.test --match-url https://match.rec.test
~~~

Expect HTTP 200 on Schannel and PASS on the Python check. For a private CA, Python accepts its operator-verified public certificate through --ca. Launch the exact build through its supported platform and record the screen reached. While it runs:

~~~powershell
.\KromaRecClient\scripts\Test-PlatformStartup.ps1 -GamePath $game -Since $start
Get-Process RecRoom | Select-Object Id, CPU, WorkingSet64, PrivateMemorySize64
~~~

| Stage | Acceptance evidence |
| --- | --- |
| Native load and trust | Fresh loader log with version, installed hooks and service origins accepted. If BestHTTP rejects discovery, record the first error type, target host and certificate chain. |
| Account | Account A signs in and loads its profile after refresh. A fresh connection-info request starts after the token callback. |
| Photon | The actual NameServer address matches the config, encryption is available, and Luxon admits A through Master to Game. Exercise DNS and IP configurations separately. |
| Rooms | Two clients see one another and movement in the same instance, then leave and rejoin. Record the last confirmed stage if rendering fails. |
| Session boundary | B signs in after A signs out. Only B appears on the new peer. Password change revokes the previous session. Record event order without credentials. |
| Installer | Fresh install succeeds, incompatible depot is rejected, repair keeps edited config, uninstall preserves a pre-existing loader. Record file hashes in a disposable game copy. |

If BestHTTP never invokes a session-change completion callback, the patch keeps ticket admission paused. Record the request category and state if this occurs. Revocation of an operation already handed to the SDK is enforced by the server.
