# Launcher 0.3.0 integration

The December 3 source archive (SHA-256 1a7f16ae82a09466cc3b5b8c352c445b899576ef101bdad1c3e6a161c20804d6) hardcodes 0.5.0 in src/install.rs. It can display a correctly hashed 0.5.1 receipt but blocks Play and embeds older sources for Install or update.

Apply the supplied change from a clean Launcher 0.3.0 source root, adjusting the patch path.

~~~powershell
$change = 'C:\KR\Patch\launcher\Launcher-0.3.0-for-Patch-0.5.1.patch'
git apply --check $change
if ($LASTEXITCODE) { throw 'Check the launcher source revision.' }
git apply $change
if ($LASTEXITCODE) { throw 'Launcher update failed.' }
cargo test --locked
if ($LASTEXITCODE) { throw 'Launcher tests failed.' }
cargo build --release --locked
~~~

The diff updates the compatibility version, UI, embedded production inputs and optional approved DLL environment key KROMAREC_PATCH_051_SHA256. The optional value is the lowercase SHA-256 of a verified genuine 0.5.1 DLL at launcher build time. Without it the launcher compiles its embedded sources against the selected local installation. Regenerate distribution checksums when repackaging. The included change references Apache-2.0 Launcher sources, with the license in launcher/. The patch and RecFlare sources retain their accompanying licenses.

Setup installs BepInEx/plugins/KromaRec.Patch.dll, preserves BepInEx/config/net.kromarec.patch.cfg and writes KromaRec-backups/installed.sha256 as ASCII version, space and lowercase digest. A manual copy lacks the managed receipt required for Play. A matching previous managed DLL is backed up under its lowercase digest with .bin extension and previous.sha256. A mismatched backup stops the update. A manual DLL can have a byte backup without a managed rollback record. Rollback to an earlier version also requires the matching launcher for Play. A receipt checks consistency and cannot prove artifact provenance.

The diff applied to a clean copy and all 12 embedded inputs matched this archive byte for byte. Building or running the launcher remains pending. Keep the launcher and game closed during external setup. The launcher lock and Inno mutex are independent.
