# 0.5.7 comparison

Start with direct HTTP in the existing isolated setup and a fresh game process. Repeat with the optional split profile in README.md or a trusted HTTPS deployment. Keep the client build and backend data constant. Enable KROMAREC_TRACE_STARTUP on the test server for this comparison only.

With General.Debug enabled, look for Unity startup frame capture active and Unity startup scheme, null or key frames. The optional main-thread listener accepts up to ten matching reports and prints method names only. Stripped builds, worker-thread reports and exceptions logged without stacks may yield no frames. Use Player.log if unavailable. A logging frame alone is insufficient to identify the throwing method. Compare the first exception stack with the wrapper names in the authorized local build.

Expect API http port 8080 or API https port 443 followed by BestHTTP startup origin matches and three backend 200 responses. Stop at any trust failure. If HTTPS reaches transport and HTTP consistently fails before it, retain real HTTPS. If both fail before transport, inspect the first null-reference stack and RecNet initialization. Do not infer the dictionary key from timing. Disable debug and server tracing after testing.

# 0.5.7 acceptance on Windows x64

## First run for notebook

Use the isolated disposable profile in README.md. Set Debug = true under [General] for one fresh process. Stop before login if bootstrap fails.

1. Expect discovery via HTTP on port 8080 and service origins accepted. A missing-service warning means the response was rejected.
2. Check for IL2CPP constructed all three API URIs. This checks only the URI class before the discovery callback. A rejection here identifies a lower-level failure.
3. Look for Resolved relative API request or BestHTTP startup with an origin match. If neither appears for a failing path after a successful probe, investigate construction before transport. Compare against a separately configured trusted HTTPS deployment with the same backend data.
4. Correlate only method, path and status with the server. Require HTTP 200 on both config GETs. Track Gamesight separately. Disable debug again. Never share raw credentials or session data.

## Standalone management

1. Use a dedicated test profile with Steam closed. Open the rebuilt launcher. Confirm the server check, profile sign-in, restore, logout and settings work independently. Change servers and verify old reviewed destinations and account text clear. Confirm the launcher does not start Steam for these tasks.
2. Select a local folder without a registered Steam path, leaving the manifest field empty. Repeat with a trusted record if available. Verify file errors on an incomplete copy and a wrong record. With an authorized complete test copy verify the local loader ZIP and repair a missing file. Preserve edited configuration. Never use synthetic wrappers for the real build.
3. Confirm Play reports a missing or different registration without executing the selected game directly. Use only an authorized matching registered build for the game tests. Record BLOCKED if the platform cannot supply that context.
4. Confirm a mismatched receipt or loader fails, then repair using trusted files. An earlier managed rollback must restore the former checksum and config. Test the Inno folder picker with a folder whose name differs from its suggested directory. Check the final plugin path for accidental nesting.

## Platform-dependent game acceptance

1. Run the local compatibility checks, record the loader version and build using BUILDING.md. Confirm the protected game starts through its supported platform flow. Check for the 0.5.7 hook installation line.
2. Enable General.Debug, run both trust checks, then confirm the native discovery callback accepts the directory. Compare the first failing stage if the checks disagree.
3. Log in with a disposable local account, verify the profile and load the dorm. Confirm connection-info succeeds and Luxon admits the same account through NameServer, Master and Game.
4. Check the SDK’s actual ServerAddress at the initial auth boundary (particularly with DNS names). Verify the AppSettings factory and marker-based auth-object readback against the real generated wrappers. If a binding differs, record only type names, signatures and marker readback. Keep tokens and account data out of logs.
5. Join two authorized clients to the same instance. Exercise events, leave/rejoin, logout and account switch. Check the previous ticket is rejected after revocation. Measure native CPU/RAM and record telemetry settings readback.
6. Build and install the signed-off DLL using the 0.5.7 installer, then rerun setup to verify an existing config survives repair.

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
.\KromaRecClient\scripts\Test-PlatformStartup.ps1 -GamePath $game -Since $start -IncludeSteam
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

## Two authorized Windows clients

Use separate machines, separate entitled platform sessions, two disposable backend accounts and one agreed server configuration. Verify build identity, trusted discovery, fresh profile and handoff on each. Record UTC times, the stage and pass or failure per client. Keep logs free of request bodies, authentication headers, tokens, sensitive query strings and personal identifiers.

1. Have A enter an accessible room. B joins through supported matchmaking or an invitation. Confirm the same instance on the server and both avatars in each view. A rejected private join must leave the existing instance intact.
2. A walks, turns and performs a visible gesture. B reports the sequence. Reverse roles. Use a supported shared object and confirm pickup, move and release in both views. Record unsupported gestures or objects as NOT TESTED. Check for duplicate avatars and stale transforms.
3. Disconnect B briefly, rejoin, then switch rooms and return. Verify A remains connected, the old presence clears and events from the former room stop. Observe one membership per account.
4. Log B out, switch to a third disposable account on the same client and verify the new profile and membership. Check password rotation, expired admission and denial of revoked credentials in the server audit. Require a fresh connection-info response on recovery.
5. Close and relaunch both clients. Compare idle, active and post-reconnect CPU time, working set and private bytes over equal intervals. Repeat three times. Check one hook installation per process, no duplicate events and no callbacks restoring prior sessions.
6. On a disposable copy, update from a managed installation, compare the configuration hash before and after repair, verify current and previous receipts against their DLL files, test rollback, then reinstall. Alter a disposable backup to check rejection. Close the game and launcher before setup or removal.

If Schannel succeeds and the game rejects the certificate, capture the issuing chain, SAN, time validity and SNI for the first failing service. Confirm the proxy sends intermediates. Compare with a certificate chain accepted by the actual client. Windows root trust and Python --ca apply to their own verifiers. The recorded native result could not isolate the failing BestHTTP trust check.
