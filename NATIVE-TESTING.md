# Windows acceptance and evidence collection

Use the authorized 20230414 installation. Keep one redirect plugin and leave TLS, platform authorization and integrity protections active. Back up the previous plugin and profile outside BepInEx. Run from the extracted source directory with the game closed.

## 1. Build once

```powershell
$game = "C:\Games\KromaRec-20230414"
dotnet run --project .\tests\Checks.csproj
.\build.ps1 -GamePath "C:\Games\KromaRec-20230414" -InspectRecNet
```

Check recnet-signatures.txt for GPGHDDABLEF, CDMLNBEJKKH::.ctor and FACHPIFDBPF::.ctor. All three take Il2CppSystem.Uri, BestHTTP.HTTPMethods and Il2CppSystem.Action with CDMLNBEJKKH and JIOJMFNAIND. The factory returns CDMLNBEJKKH. Copy only bin/Release/net6.0/KromaRec-Patch.dll to BepInEx/plugins after a successful genuine build. Never install test outputs.

## 2. Compare transports

Use config/backend-pairing.md. Start with the same backend profile as the failing run. Hold the 33 or 36 keys constant when comparing HTTP and HTTPS. If the previous profile is unknown, record the count printed by preflight. Use the 36-key profile to observe the advertised DataCollection origin without sending telemetry. The optional 33-key comparison omits this service.

```powershell
$cfg = ".\config\local-http.cfg"
dotnet run --project .\tests\Checks.csproj -- $cfg
if ($LASTEXITCODE -ne 0) { throw "Preflight failed" }
$active = Join-Path $game "BepInEx\config\net.kromarec.patch.cfg"
(Get-Content -LiteralPath $cfg) -replace '^Trace RecNet URI = false$', 'Trace RecNet URI = true' |
    Set-Content -LiteralPath $active -Encoding ASCII
```

Use only disposable test accounts on isolated HTTP. Start the game normally and stop after startup succeeds or fails. Keep each run separate. Before launching again, extract only recognized events.

```powershell
.\scripts\Read-RecNetTrace.ps1 -GamePath $game |
    Set-Content -Encoding ASCII .\http-events.txt
```

Switch the server to the trusted HTTPS deployment, change $cfg to ".\config\https.cfg" and repeat the preflight, profile installation and launch. Save the second output as https-events.txt. If TCP or trust fails, record that failure separately. A failed discovery cannot establish constructor behavior. Repeat once with Trace RecNet URI = false to check whether the observer changed the outcome. Restore false after testing.

## 3. Read the evidence

- The marker installed targets=3 confirms registration only. The first 48 constructor or factory entries are eligible for logging per process. No entry may mean a different code path, inlining or a missing detour. The unavailable marker means registration failed. Check the signatures before interpreting missing calls.
- Each entry has a sequence number, managed thread and call ID. A matching return indicates the postfix ran. Compare callback forward and returned with the first constructor entries. Nesting provides ordering evidence on the same thread. Neither call order nor a missing return proves causality.
- The output classifies OriginalString by shape, equality to AbsoluteUri and presence of a query or fragment. Raw strings, unknown hostnames, unknown paths, headers, bodies and pointer values stay out of this trace. The flags managedAgree and originMatch compare the observed IL2CPP fields against .NET parsing and the validated service origin respectively. For relative values the trace omits absolute-only properties.
- Look for input=null, absolute=False, path=duplicate, original=multiple, managedAgree=False or originMatch=no. For the LAN the API routes should show api.rec.test and port 8080 for HTTP or 443 for HTTPS. DataCollection has its own origin. Its absence in the minimal directory yields unknown. Telemetry stays disabled. A DataCollection dispatch is not a success criterion.
- If the expected URI reaches a constructor but only the trusted HTTPS run succeeds, repeat with identical keys and the same public port in separate runs before attributing failure to scheme alone. Compare matching API requests in backend startup logs. If both fail, collect the first exception's method names and the event order. A successful callback cannot attest to a later asynchronous continuation.
- Report the build version, profile and key count, sanitized event files, unresolved signature names and server method/status results. Review before sharing. Do not include raw game logs, tokens, private keys or account details.

Only after startup works, verify platform sign-in, a fresh Match ticket, encrypted NameServer admission, Master and Game handoff, room entry and two-client synchronization. Test leave and rejoin. Roll back by restoring both saved files while the game is closed.
