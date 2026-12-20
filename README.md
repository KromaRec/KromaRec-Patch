# KromaRec-Patch 0.7.6

Windows x64 source candidate for Rec Room 20230414, Unity 2020.3.33f1, BepInEx 6.0.0-be.697 IL2CPP, SDK 6.0.428, KromaRec 0.10.9 and Luxon 1.5. Native alert 90 remains unresolved. There is no binary in this archive.

The patch checks both original and effective URIs and rejects exchanges carrying transport exceptions before publishing a directory or caching a Match ticket. No certificate validator is installed or replaced. See NATIVE-TESTING.md for the shortest run and verification-0.7.6.md for test boundaries.

## Verify the download

Download the ZIP and sidecar together. In a normal Windows PowerShell session, adjust the Downloads path if needed. The hash detects inconsistency. Verify the source of the files separately.

```powershell
$zip = Join-Path $HOME 'Downloads\KromaRec-Patch-0.7.6.zip'
$expected = ((Get-Content -LiteralPath "$zip.sha256" -Raw) -split '\s+')[0]
if ((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne $expected) { throw 'Checksum mismatch' }
$dir = Join-Path $HOME ('Downloads\KR076-' + [guid]::NewGuid().ToString('N'))
Expand-Archive -LiteralPath $zip -DestinationPath $dir
Set-Location -LiteralPath (Join-Path $dir 'KromaRec-Patch')
Get-Content -LiteralPath .\SHA256SUMS | ForEach-Object {
    $hash, $name = $_ -split '  ', 2
    if ((Get-FileHash -LiteralPath $name -Algorithm SHA256).Hash -ne $hash) { throw "Mismatch $name" }
}
```

## Script permissions

PowerShell can refuse to start build.ps1 before any code in it runs. Inspect the active policy and the downloaded scripts first.

```powershell
Get-ExecutionPolicy -List
Get-ExecutionPolicy
Get-Content -LiteralPath .\build.ps1
Get-Content -LiteralPath .\scripts\Get-RecNetSignatures.ps1
Get-Item -LiteralPath .\build.ps1 -Stream Zone.Identifier -ErrorAction SilentlyContinue
Get-Item -LiteralPath .\scripts\Get-RecNetSignatures.ps1 -Stream Zone.Identifier -ErrorAction SilentlyContinue
```

Only after reviewing and trusting those two files, remove their individual download markers if necessary under RemoteSigned.

```powershell
Unblock-File -LiteralPath .\build.ps1
Unblock-File -LiteralPath .\scripts\Get-RecNetSignatures.ps1
```

For install.ps1 and the optional Get-TrustedRoot.ps1, Read-RecNetTrace.ps1 or Collect-NativeEvidence.ps1 use the same review procedure on that individual file. Unblocking does not satisfy AllSigned or override policy. If scripts are restricted, use the approved signing process or the direct dotnet commands below. No policy change or administrator shell is needed for ordinary compilation.

## Compile

Use the authentic game build and its own generated proxies. Close the game. Keep platform authorization and integrity protections enabled. The existing sibling KromaRecClient may remain in place. Its older installer targets a different configuration format. The build neither writes to the sibling nor needs a Steam manifest.

```powershell
$game = 'C:\Games\KromaRec-20230414'
dotnet --list-sdks
dotnet --version
dotnet run --project .\tests\Checks.csproj
if ($LASTEXITCODE -ne 0) { throw 'Managed checks failed' }
.\build.ps1 -GamePath "C:\Games\KromaRec-20230414" -InspectRecNet
```

The version must be 6.0.428 from this directory. The script checks required files, identities and proxy structure. These checks cannot authenticate the original files. The optional switch uses Mono.Cecil to read signatures into recnet-signatures.txt. UNRESOLVED on optional TLS names means the spelling was absent or the type was not inspected. No verifier is invoked.

Where policy permits compilation but forbids scripts, use the following command after confirming the installation and proxies manually. This skips the PowerShell preflight and inspection.

```powershell
dotnet build .\KromaRec-Patch.csproj -c Release "-p:GamePath=$game" "-t:Rebuild"
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
```

## Choose one profile

| File under config | Discovery | Scope |
| --- | --- | --- |
| net.kromarec.patch.cfg or https.cfg | https://ns.rec.test | LAN, Caddy on 192.168.1.219 port 443 |
| public-https.cfg | https://ns.example.org | Replace example.org with a domain you control, including for Tunnel |
| local-http.cfg | http://ns.rec.test:8080 | Isolated diagnostic test only. Native startup failed here in 0.7.2. |

All use EU, the configured Realtime UUID and 192.168.1.219 UDP 5058. Edit the Photon address for non-LAN users to match a reachable advertised address. Never include a signing or gate key. See config/backend-pairing.md and TLS-COMPATIBILITY.md. Debug and optional URI instrumentation are off. Old Trace RecNet URI settings are ignored.

## Install from source

Close the game. Review install.ps1 and the helpers as above. The installer always builds against the selected game with inspection, so the separate compilation step is optional. No prebuilt plugin is used.

```powershell
.\install.ps1 -GamePath "C:\Games\KromaRec-20230414" -DebugDiscovery
```

The installer saves the previous DLL and configuration outside the game in the printed backup folder. It checks the copied DLL hash. Existing settings are retained. The switch sets the single Debug entry to true until you restore it. With no existing configuration the LAN HTTPS template is installed. Close the game before rolling back and restore those two files from the backup. If one file did not exist before, remove only its newly installed copy.

Check the installed configuration before starting. Keep HTTPS on ns.rec.test, Allow Local HTTP = false, Disable Telemetry = true and EU Photon 192.168.1.219 port 5058. The optional managed preflight in TLS-COMPATIBILITY.md can be run if the deployment changes. Follow NATIVE-TESTING.md for collection.
