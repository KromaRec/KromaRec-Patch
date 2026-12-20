# KromaRec-Patch 0.7.5

Windows x64 source candidate for Rec Room 20230414, BepInEx 6 IL2CPP, .NET SDK 6.0.428, KromaRec 0.10.9 and Luxon 1.5. Native HTTPS acceptance is open. The package contains no DLL. The patch protects a newer directory from an older callback setup failure. It keeps native TLS unchanged. The standalone preflight can verify the approved root and compare TLS 1.2. See HANDOFF.md and verification-0.7.5.md for outstanding tests. Read TLS-COMPATIBILITY.md before changing trust settings.

For one native diagnosis use NATIVE-TESTING.md immediately after installation. The existing Debug switch enables two read-only snapshots. The collector can also inspect an existing installation without compiling anything. That path lacks 0.7.5 runtime snapshots.

## Verify the download

Download the ZIP and sidecar together. In a normal Windows PowerShell session, adjust the Downloads path if needed. The hash detects inconsistency. Verify the source of the files separately.

```powershell
$zip = Join-Path $HOME 'Downloads\KromaRec-Patch-0.7.5.zip'
$expected = ((Get-Content -LiteralPath "$zip.sha256" -Raw) -split '\s+')[0]
if ((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne $expected) { throw 'Checksum mismatch' }
$dir = Join-Path $HOME ('Downloads\KR075-' + [guid]::NewGuid().ToString('N'))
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

For the optional Get-TrustedRoot.ps1, Read-RecNetTrace.ps1 or Collect-NativeEvidence.ps1 use the same review procedure on that individual file. Unblocking does not satisfy AllSigned or override policy. If scripts are restricted, use the approved signing process or the direct dotnet commands below. No policy change or administrator shell is needed for ordinary compilation.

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

## Preflight and installation

Select the profile to test. No credentials are sent. The preflight uses OS certificate and name validation with online revocation checks. Stop if it fails. Successful managed requests do not validate native BestHTTP.

```powershell
$profilePath = '.\config\net.kromarec.patch.cfg'
dotnet run --project .\tests\Checks.csproj -- $profilePath
if ($LASTEXITCODE -ne 0) { throw 'Resolve preflight failure before installing' }
$dll = '.\bin\Release\net6.0\KromaRec-Patch.dll'
if ([Reflection.AssemblyName]::GetAssemblyName((Resolve-Path $dll).Path).Version.ToString(3) -ne '0.7.5') { throw 'Wrong build' }
$plugins = Join-Path $game 'BepInEx\plugins'
$config = Join-Path $game 'BepInEx\config'
$active = Join-Path $config 'net.kromarec.patch.cfg'
$installed = Join-Path $plugins 'KromaRec-Patch.dll'
$backup = Join-Path $HOME ('KR-backup-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $backup | Out-Null
New-Item -ItemType Directory -Force -Path $plugins,$config | Out-Null
foreach ($item in $installed,$active) {
    if (Test-Path -LiteralPath $item) { Copy-Item -LiteralPath $item -Destination $backup -ErrorAction Stop }
}
Write-Output "Backup $backup"
Copy-Item -LiteralPath $dll -Destination $installed -Force -ErrorAction Stop
Copy-Item -LiteralPath $profilePath -Destination $active -Force -ErrorAction Stop
Get-FileHash -LiteralPath $installed -Algorithm SHA256
```

Keep a single redirect plugin. Check subdirectories for old copies. Start through the supported platform. Follow NATIVE-TESTING.md. To roll back, close the game and restore both saved files. If either file was previously absent, remove only its new copy. No release or installer is published by these commands.
