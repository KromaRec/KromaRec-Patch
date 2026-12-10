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
$env:KROMAREC_DEPOT_MANIFEST = $manifest
.\build.ps1 -GamePath "C:\Games\KromaRec-20230414"
~~~

The wrapper also accepts -ManifestPath. With neither setting it looks for manifest_471711_6426603215211043630.txt in the game root, game\manifest, the patch project root and the manifest directory beside the game directory, in that order. Use only a trusted export from the authorized depot. To obtain just the record with existing Steam access use the following command.

~~~powershell
.\KromaRecClient\scripts\Get-Game.ps1 -GamePath $game -ManifestDirectory C:\KR\manifest -ManifestOnly
~~~

Run build.ps1 from a fresh x64 PowerShell process. It verifies the selected SDK, four depot records, seven pinned loader files and three generated assembly identities and their Il2CppInterop.Runtime references. The metadata check rejects unrelated or renamed assemblies and checks the zero-argument AppSettings factory and both Photon authentication signatures. The isolated tests/Bindings.ps1 fixture test also rejects a static method. Only trusted local generation establishes their provenance. Keep all generated dependencies, including Unity analytics, BestHTTP and Il2CppSystem. The build uses the entire interop directory. Each test and build failure stops the wrapper. The only success artifact is bin\Release\net6.0\KromaRec.Patch.dll, version 0.5.2.0, with its absolute path and SHA-256 printed together. Ignore artifacts left over from earlier builds after any failure. The build writes under the project and leaves the game directory untouched.

## Optional installer build

Run after the production wrapper succeeds. Keep $manifest and $loader set as above.

~~~powershell
.\KromaRecClient\scripts\Build-Installer.ps1 -BepInExZip $loader -PatchDll .\bin\Release\net6.0\KromaRec.Patch.dll -DepotManifest $manifest -Iscc 'C:\Program Files (x86)\Inno Setup 6\ISCC.exe'
~~~

Use Inno Setup 6.4.3. Build-Installer.ps1 verifies the assembly name/version, depot manifest and loader checksum. The result is KromaRecClient/Output/KromaRecSetup-20230414.exe. For manual installation, copy only the built plugin DLL and the example config as described in README.md. KRBUILD_INTEROP means the build could not locate genuine generated assemblies.

## Launcher

The full Launcher 0.3.0 source is in launcher/. See LAUNCHER-INTEGRATION.md. Its Rust build embeds the current source inputs from the parent tree and can run independently of the game. It does not generate the production game DLL until a verified local installation is selected and the installation action is requested.
