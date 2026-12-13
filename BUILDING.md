# 0.6.0 build output

The normal build also reads selected RecNet wrapper declarations using the loader’s existing Mono.Cecil and writes obj/RecNet-signatures.txt. It skips pointer-only wrapper constructors and marks missing members UNRESOLVED. The report lists candidate overloads and never contains runtime values. It cannot identify the called overload, prove native behavior or replace the production compile. Six configuration checks run before Release compilation. Keep the report outside the game.

# Build on Windows x64

Extract the complete archive to a source folder outside the game. Use x64 PowerShell, .NET SDK 6.0.428, an authorized local Rec Room 20230414 installation, the pinned BepInEx 6.0.0-pre.2 Unity IL2CPP win-x64 distribution and the wrappers generated for that installation. Keep the entire BepInEx/interop directory. The SDK selection comes from global.json. PowerShell must permit running the project scripts under the machine’s existing policy. Setup and Launcher use Windows PowerShell for the same check.

~~~powershell
.\build.ps1 -GamePath "C:\Games\KromaRec-20230414"
~~~

The script reads the local game and runs the managed regression, binding, configuration and loader API checks before a Release rebuild. Success prints the absolute path and SHA-256 of bin/Release/net6.0/KromaRec.Patch.dll, assembly version 0.6.0.0. On failure, ignore any older DLL. Build outputs are written to the source tree. Game acquisition and installation are separate operations.

The developer reported be.697 in the prior game run. Verify the actual loader files against scripts/loader-core-sha256.json. A matching display version alone is insufficient. Never bypass a failed hash check.

The script resolves relative paths from its own directory. By default it checks ../KromaRecClient first, then ./KromaRecClient. Use `-ClientPath .\KromaRecClient` to select the bundled client even when a sibling exists. It checks both default configs and all four alternative profiles. Preserve the quoted "-t:Rebuild" argument.

## Local validation

The preflight reads the AMD64 PE32+ headers of RecRoom.exe, GameAssembly.dll and UnityPlayer.dll, the Unity version from RecRoom_Data/globalgamemanagers (serialized format 22, 2020.3.33f1), and the IL2CPP metadata magic and version 27. It checks seven loader hashes, generated assembly identities and Il2CppInterop.Runtime references. Cecil inspects the AppSettings factory, Photon peer hierarchy, both Photon authentication overloads and the BestHTTP SendRequestImpl(HTTPRequest) binding. The production compiler resolves the other managed references against the full local wrapper directory. Generate missing wrappers with the matching loader through an authorized start, then close the game. The official loader ZIP has SHA-256 616ec7eb06cf11b2a0000e8fcef04d1b12bb58e84a2e0bdac9523234fc193ceb.

These checks establish technical characteristics. Wrapper provenance depends on trusted local generation. A trusted depot text export enables an additional comparison of four game files. Pass it explicitly with `-ManifestPath 'C:\KR\trusted-record.txt'`. Omitting the option skips this comparison, including when a record exists beside the game. The build performs no Steam lookup or game download. Platform authorization remains a separate requirement for running the game.

## Installation

For a single manual deployment, run the build against the intended installation, close the game, back up any current plugin and copy the successful DLL into BepInEx/plugins. Copy config/net.kromarec.patch.cfg to BepInEx/config only if absent. For a different target, run scripts/Test-LocalGame.ps1 with its -GamePath and -RequireInterop first. Use the updated launcher or installer for managed receipts, repair and rollback.

To package a successful production DLL, use Inno Setup 6.4.3. From the extracted root run:

~~~powershell
.\KromaRecClient\scripts\Build-Installer.ps1 -PatchDll .\bin\Release\net6.0\KromaRec.Patch.dll -BepInExZip C:\KR\BepInEx-Unity.IL2CPP-win-x64-6.0.0-pre.2.zip -Iscc 'C:\Program Files (x86)\Inno Setup 6\ISCC.exe'
~~~

The installer checks local compatibility and generated wrappers on its destination. Providing -DepotManifest at packaging additionally embeds four trusted hashes. This strict package can bootstrap a matching clean installation that has yet to generate wrappers. With the default package, use the launcher's loader action and a supported game start first if wrappers are missing. -StageOnly prepares the checked payload without invoking Inno. A successful compiler writes KromaRecClient/Output/KromaRecSetup-20230414.exe. Keep the whole project together while building either installer.

See LAUNCHER-INTEGRATION.md for the Rust build and NATIVE-TESTING.md for Windows acceptance.
