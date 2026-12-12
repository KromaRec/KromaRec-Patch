## 0.5.5 local development

Use the custom origin http://ns.rec.test:8080 only after completing the isolated setup in README.md. The launcher checks the fixed directory and limits rec.test:8080 resolution to loopback or 192.168.1.219. Use only disposable test accounts. The HTTPS instructions below apply to public deployments.

# Launcher 0.3.0 for Patch 0.5.5

This distribution contains the revised Launcher sources in launcher/. Keep that folder inside the extracted project. Its include_bytes! declarations compile the 12 production inputs from the parent project and include_str! shares the seven pinned loader hashes. An older Launcher executable embeds its previous version. Build this one to use Install or repair and Play with 0.5.5.

## Build and use

On Windows x64 install stable Rust with the MSVC toolchain and Visual Studio C++ Build Tools. Rust 1.100.1 and Slint 1.13.1 were used for cross-checks. From the extracted root run the following in PowerShell.

~~~powershell
cargo test --locked --manifest-path .\launcher\Cargo.toml
if ($LASTEXITCODE) { throw 'Launcher tests failed.' }
cargo build --release --locked --manifest-path .\launcher\Cargo.toml
if ($LASTEXITCODE) { throw 'Launcher build failed.' }
.\launcher\target\release\kromarec-launcher.exe
~~~

1. Save the existing installation folder in Settings. Leave the manifest field empty or select a trusted local record for the additional four-file hash check. Use Verify saved installation. Discovery prefers a saved path, RECROOM_PATH, the user Games folder, C:\Games\KromaRec-20230414 and finally registered Steam libraries. The folder picker handles arbitrary installations.
2. Under advanced settings, enter the operator's discovery HTTPS origin. The default https://ns.rec.test is a deployment example. Check the server, review the displayed auth, account and match hosts, and sign in with a KromaRec test account. Restore and logout operate on the saved host tuple. The game handles its own login. No password or bearer goes to the game command line.
3. Under Client, select the verified local loader ZIP or request its pinned download. Existing generated proxies can be reused from a matching trusted installation. Generate missing proxies through a supported platform launch and close the game first. Set the Luxon endpoint and use Install or repair. Existing configuration wins. Apply server URLs backs up the config and edits only the backend keys.
4. The launcher compiles with the Windows x64 SDK in a temporary project using RECROOM_PATH. Run the root build.ps1 separately for the full diagnostic suite, including managed regression and configuration checks. The optional build-time KROMAREC_PATCH_055_SHA256 pins a separately approved genuine DLL beside the executable. Leave it unset for source builds.
5. Play requires a successful server check, matching enabled config, local loader, compatible local game and generated wrappers, matching 0.5.5 receipt and registered Steam directory. A launch request alone cannot prove gameplay.

## State and recovery

The plugin path is BepInEx/plugins/KromaRec.Patch.dll. Both installers use KromaRec-backups/installed.sha256 with version, a space and lowercase SHA-256. The matching previous managed receipt and <digest>.bin allow rollback. The launcher refuses corrupt backup data, serializes operations with a local file lock, and repairs an identical plugin's receipt without replacing the DLL. An earlier restored plugin needs its compatible launcher. After interruption, check hashes before retrying. Setup and Launcher have distinct locks. Close the other program while performing updates.

The original Launcher 0.3.0 archive SHA-256 is 1a7f16ae82a09466cc3b5b8c352c445b899576ef101bdad1c3e6a161c20804d6. Its Apache-2.0 license is included. This source delivery omits old compiled binaries, duplicate client snapshots and the previous installer for the launcher itself.
