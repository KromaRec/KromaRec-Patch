# Build on Windows x64

Use .NET SDK 6.0.428 (global.json pins it), an authorized copy of Rec Room Steam depot 471711 manifest 6426603215211043630, its trusted manifest text, and the official BepInEx-Unity.IL2CPP-win-x64-6.0.0-pre.2.zip. Its SHA-256 is 616ec7eb06cf11b2a0000e8fcef04d1b12bb58e84a2e0bdac9523234fc193ceb. KromaRecClient/scripts/Get-Game.ps1 supports the authorized manifest download. Check the four depot identity files before generating wrappers.

From the extracted archive root in PowerShell:

~~~powershell
$game = 'C:\Games\KromaRec-20230414'
$manifest = 'C:\KR\manifest\manifest_471711_6426603215211043630.txt'
if ((.\scripts\Test-DepotIdentity.ps1 -GamePath $game -ManifestPath $manifest) -ne 'DEPOT_CORE_FILES_MATCH') {
    throw 'The core files did not match the trusted depot record.'
}
$loader = 'C:\KR\BepInEx-Unity.IL2CPP-win-x64-6.0.0-pre.2.zip'
if ((Get-FileHash $loader -Algorithm SHA256).Hash -ne '616ec7eb06cf11b2a0000e8fcef04d1b12bb58e84a2e0bdac9523234fc193ceb') {
    throw 'Unexpected BepInEx package.'
}
~~~

Continue with a verified depot. Extract the pinned loader to the game directory and launch the authorized build once, then close it. Confirm BepInEx/interop contains generated Assembly-CSharp.dll, PhotonRealtime.dll and Photon3Unity3D.dll. Keep the generated directory together with its corresponding BepInEx/core.

~~~powershell
dotnet --version  # Expected 6.0.428 from this directory
dotnet run --project tests/ProtocolChecks.csproj -c Release
if ($LASTEXITCODE) { throw 'Protocol checks failed.' }
dotnet build KromaRec-Patch.csproj -c Release "-p:GamePath=$game"
if ($LASTEXITCODE) { throw 'Native build failed.' }
Get-FileHash .\bin\Release\net6.0\KromaRec.Patch.dll
.\KromaRecClient\scripts\Build-Installer.ps1 -BepInExZip $loader -PatchDll .\bin\Release\net6.0\KromaRec.Patch.dll -DepotManifest $manifest -Iscc 'C:\Program Files (x86)\Inno Setup 6\ISCC.exe'
~~~

Use Inno Setup 6.4.3. Build-Installer.ps1 verifies the assembly name/version, depot manifest and loader checksum. The result is KromaRecClient/Output/KromaRecSetup-20230414.exe. For manual installation, copy only the built plugin DLL and the example config as described in README.md. KRBUILD_INTEROP means the build could not locate genuine generated assemblies.
