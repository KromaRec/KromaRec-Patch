# Native acceptance · 0.7.6

Use the authorized Windows installation that generated the proxies. Verify the archive and review the scripts as described in README.md. Close the game. From the extracted KromaRec-Patch directory use Windows PowerShell x64.

```powershell
$game = 'C:\Games\KromaRec-20230414'
dotnet --version
.\install.ps1 -GamePath $game -DebugDiscovery
```

The SDK must be 6.0.428. The installer runs the following build itself. For compilation without installation use only this command.

```powershell
.\build.ps1 -GamePath "C:\Games\KromaRec-20230414" -InspectRecNet
```

1. Check the installed HTTPS configuration. Keep the existing 36-service profile and Easy-RSA infrastructure. Launch once through the authorized platform. Allow the game to exit normally or close it after reaching the interface.
2. Before another launch collect the report. It reads the generated proxies and the two local logs. Review it before sharing. Do not send raw logs, game files, passwords, certificates or private keys.

```powershell
.\scripts\Collect-NativeEvidence.ps1 -GamePath $game
Get-Content .\native-evidence-076.txt
```

3. Restore Debug = false under Advanced in BepInEx\config\net.kromarec.patch.cfg. If the game uses a different Player.log location supply -PlayerLog with its full path.

## Decision points

- Compare custom, manager, sameInstance and exception at dispatch and completion. TLS CLASS MATCH correlates the observed class name with a generated wrapper. It cannot prove invocation. Stripping, obfuscation or nested classes can prevent a match. A retained 0.7.5 log lacks these fields.
- If alert 90 persists, retain the first exception label, class matches and verifier declarations. Do not switch providers or enter credentials after failed Discovery.
- For a positive test require a matching server HTTP 200, directory-36, callback-accepted, actual API receipt and successful game initialization. Check Gamesight, GameConfigs and Amplitude separately. If URI errors persist after HTTPS success, compare first constructor and dispatch events. No telemetry uploads are required.
- Before deployment use an isolated test endpoint and disposable test PKI to verify rejection of wrong host, untrusted, expired and revoked leaves. Expect no HTTP on rejection. Do not alter the working LAN PKI.
- Only after successful startup test authorized login, profile, Match ticket, encrypted Luxon NameServer, Master, Game, room entry and two-way interaction between two clients. Confirm clean shutdown.
