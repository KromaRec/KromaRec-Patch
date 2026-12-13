use crate::{config::Config, game, patch_source, server};
use sha2::{Digest, Sha256};
use std::{
    fs,
    io::Write,
    path::{Path, PathBuf},
    process::Command,
};
use tempfile::NamedTempFile;
pub const VERSION: &str = "0.5.9";
const CFG: &str = "BepInEx/config/net.kromarec.patch.cfg";
const RECEIPT: &str = "KromaRec-backups/installed.sha256";
const LOADER: [&str; 4] = [
    "winhttp.dll",
    "doorstop_config.ini",
    "dotnet/coreclr.dll",
    "BepInEx/core/BepInEx.Unity.IL2CPP.dll",
];
pub fn loader_present(dir: &Path) -> bool {
    dir.is_absolute() && LOADER.iter().all(|p| dir.join(p).is_file())
}
pub(crate) fn verify_loader(root: &Path) -> Result<(), String> {
    let hashes: std::collections::BTreeMap<String, String> =
        serde_json::from_str(include_str!("../../scripts/loader-core-sha256.json"))
            .map_err(|_| "Invalid embedded loader checksums.")?;
    for (name, expected) in hashes {
        let component = checked(root, &format!("BepInEx/core/{name}"))?;
        if fingerprint(&component).ok().as_deref() != Some(expected.as_str()) {
            return Err(format!("Missing or mismatched {name}. Check the pre.2 loader installation."));
        }
    }
    Ok(())
}

fn hash(data: &[u8]) -> String {
    format!("{:x}", Sha256::digest(data))
}
pub(crate) fn fingerprint(path: &Path) -> Result<String, String> {
    let mut f = fs::File::open(path).map_err(|_| "Cannot open patch DLL.")?;
    let mut digest = Sha256::new();
    std::io::copy(&mut f, &mut digest).map_err(|_| "Cannot read patch DLL.")?;
    Ok(format!("{:x}", digest.finalize()))
}
enum PatchState {
    Missing,
    Managed(String),
    Manual(Option<String>),
}
fn inspect(dir: &Path) -> Result<PatchState, String> {
    let dll = dir.join(game::PATCH);
    if !dir.is_absolute() || !dll.is_file() {
        return Ok(PatchState::Missing);
    }
    match fs::read_to_string(dir.join(RECEIPT)) {
        Ok(receipt) => {
            let (version, expected) = receipt
                .trim()
                .split_once(' ')
                .ok_or("Invalid install receipt. Reinstall the patch.")?;
            if fingerprint(&dll)? != expected {
                return Err("Integrity mismatch · reinstall patch".into());
            }
            Ok(PatchState::Managed(version.to_owned()))
        }
        Err(e) if e.kind() == std::io::ErrorKind::NotFound => {
            #[cfg(windows)]
            if let Some(v) = crate::pe_version::read(&dll) {
                return Ok(PatchState::Manual(Some(v)));
            }
            Ok(PatchState::Manual(None))
        }
        Err(_) => Err("Cannot read install receipt.".into()),
    }
}
pub fn installed(dir: &Path) -> Result<String, String> {
    Ok(match inspect(dir)? {
        PatchState::Missing => "Missing".into(),
        PatchState::Managed(v) => format!("{v} · verified"),
        PatchState::Manual(Some(v)) => format!("{v} · manual install"),
        PatchState::Manual(None) => "Manual install · version unknown".into(),
    })
}
pub fn require_compatible(dir: &Path) -> Result<(), String> {
    match inspect(dir)? {
        PatchState::Managed(v) if v == VERSION => Ok(()),
        _ => Err(format!(
            "Patch version could not be matched to {VERSION}. Choose Client → Install or update."
        )),
    }
}
pub struct Photon {
    pub host: String,
    pub port: String,
    pub region: String,
    pub app: String,
}
impl Photon {
    fn config(&self, ns: &url::Url, m: &url::Url) -> Result<String, String> {
        let Self {
            host,
            port,
            region,
            app,
        } = self;
        if host.len() > 253
            || host.split('.').any(|p| {
                p.is_empty()
                    || p.len() > 63
                    || p.starts_with('-')
                    || p.ends_with('-')
                    || !p.bytes().all(|b| b.is_ascii_alphanumeric() || b == b'-')
            })
        {
            return Err(
                "Enter the Photon DNS name or IPv4 address from your server operator.".into(),
            );
        }
        let port = port
            .parse::<u16>()
            .ok()
            .filter(|p| *p > 0)
            .ok_or("Enter a port from 1 to 65535.")?;
        if !(2..=16).contains(&region.len())
            || !region
                .bytes()
                .all(|b| b.is_ascii_lowercase() || b.is_ascii_digit() || b == b'-')
        {
            return Err("Invalid Photon region.".into());
        }
        let groups: Vec<_> = app.split('-').collect();
        if !groups.iter().map(|s| s.len()).eq([8, 4, 4, 4, 12])
            || !groups
                .iter()
                .flat_map(|s| s.bytes())
                .all(|b| b.is_ascii_digit() || matches!(b, b'a'..=b'f'))
            || !app.bytes().any(|b| b != b'0' && b != b'-')
        {
            return Err("Enter the server's lowercase Realtime App ID.".into());
        }
        let local = ns.scheme() == "http";
        let match_origin = if local && m.scheme() == "http" {
            String::new()
        } else {
            m.origin().ascii_serialization()
        };
        Ok(format!("[General]\nEnabled = true\nDebug = {}\n\n[Backend]\nBaseUrl = {}\nMatchUrl = {}\n\n[Photon]\nNameServerHost = {host}\nNameServerPort = {port}\nRegion = {region}\nRealtimeAppId = {app}\n\n[Analytics]\nDisableTelemetry = true\n", local, ns.origin().ascii_serialization(), match_origin))
    }
}
pub(crate) fn checked(root: &Path, rel: &str) -> Result<PathBuf, String> {
    if !root.is_absolute()
        || Path::new(rel)
            .components()
            .any(|c| !matches!(c, std::path::Component::Normal(_)))
    {
        return Err("Invalid component path.".into());
    }
    let mut p = root.to_path_buf();
    for component in Path::new(rel).components() {
        p.push(component);
        match fs::symlink_metadata(&p) {
            Ok(md) => {
                let linked = md.file_type().is_symlink();
                #[cfg(windows)]
                let linked = linked || {
                    use std::os::windows::fs::MetadataExt;
                    md.file_attributes() & 0x400 != 0
                };
                if linked {
                    return Err(format!(
                        "Choose an installation without redirected patch paths: {rel}"
                    ));
                }
            }
            Err(e) if e.kind() == std::io::ErrorKind::NotFound => {}
            Err(e) => return Err(e.to_string()),
        }
    }
    Ok(p)
}
pub(crate) fn atomic(path: &Path, bytes: &[u8], replace: bool) -> Result<(), String> {
    let parent = path.parent().unwrap();
    fs::create_dir_all(parent).map_err(|e| e.to_string())?;
    let mut f = NamedTempFile::new_in(parent).map_err(|e| e.to_string())?;
    f.write_all(bytes)
        .and_then(|_| f.as_file().sync_all())
        .map_err(|e| e.to_string())?;
    if replace {
        f.persist(path)
    } else {
        f.persist_noclobber(path)
    }
    .map_err(|e| e.to_string())?;
    Ok(())
}
fn commit(root: &Path, dll: &[u8], cfg: Option<&str>) -> Result<(), String> {
    let target = checked(root, game::PATCH)?;
    let config = checked(root, CFG)?;
    let receipt = checked(root, RECEIPT)?;
    let mut replace_dll = true;
    if target.exists() {
        let previous = fs::read(&target).map_err(|e| e.to_string())?;
        replace_dll = previous != dll;
        if replace_dll {
            let id = hash(&previous);
            let backup = checked(root, &format!("KromaRec-backups/{id}.bin"))?;
            if !backup.exists() {
                atomic(&backup, &previous, false)?;
            } else if fingerprint(&backup)? != id {
                return Err("Backup integrity mismatch.".into());
            }
            if let Ok(old) = fs::read_to_string(&receipt) {
                if parse_receipt(&old).is_ok_and(|(_, h)| h == id) {
                    atomic(&checked(root, PREVIOUS)?, old.as_bytes(), true)?;
                }
            }
        }
    }
    if !config.exists() {
        atomic(
            &config,
            cfg.ok_or("Patch configuration disappeared. Retry installation.")?
                .as_bytes(),
            false,
        )?;
    }
    let digest = hash(dll);
    // An identical repair only needs to renew the receipt.
    if replace_dll {
        atomic(&target, dll, true)?;
    }
    if fingerprint(&target)? != digest {
        return Err("Installed file failed SHA-256 verification.".into());
    }
    atomic(&receipt, format!("{VERSION} {digest}\n").as_bytes(), true)
}
pub fn install(c: &Config, ns: Option<&url::Url>, photon: Photon) -> Result<(), String> {
    let root = &c.game_dir;
    if !root.is_absolute() || !loader_present(root) {
        return Err("Select a game with BepInEx 6.0.0-pre.2 IL2CPP installed, then start it once to generate interop.".into());
    }
    game::verify_local(root, &c.manifest, true)?;
    let _lock = lock(root)?;
    verify_loader(root)?;
    let cfg = if checked(root, CFG)?.exists() {
        None
    } else {
        let ns = ns.ok_or("Save the discovery server in Settings before first installation.")?;
        Some(photon.config(ns, &server::check(ns)?)?)
    };
    let bytes = patch_bytes(root)?;
    commit(root, &bytes, cfg.as_deref())
}
pub(crate) fn lock(root: &Path) -> Result<fs::File, String> {
    let lock = fs::OpenOptions::new()
        .read(true)
        .write(true)
        .create(true)
        .truncate(false)
        .open(checked(root, ".kromarec-install.lock")?)
        .map_err(|e| e.to_string())?;
    lock.try_lock()
        .map_err(|_| "Another patch installation is active.")?;
    Ok(lock)
}
fn patch_bytes(root: &Path) -> Result<Vec<u8>, String> {
    if let Some(expected) = option_env!("KROMAREC_PATCH_059_SHA256") {
        let path = std::env::current_exe()
            .map_err(|e| e.to_string())?
            .with_file_name("KromaRec.Patch.dll");
        let bytes =
            fs::read(path).map_err(|_| "Place the approved 0.5.9 DLL beside the launcher.")?;
        if expected.len() != 64 || hash(&bytes) != expected {
            return Err("Approved patch SHA-256 mismatch.".into());
        }
        return Ok(bytes);
    }
    let tmp = tempfile::tempdir().map_err(|e| e.to_string())?;
    for &(name, bytes) in patch_source::FILES {
        let path = tmp.path().join(name);
        fs::create_dir_all(path.parent().unwrap())
            .and_then(|_| fs::write(path, bytes))
            .map_err(|e| e.to_string())?;
    }
    for f in [
        "Assembly-CSharp.dll",
        "PhotonRealtime.dll",
        "Photon3Unity3D.dll",
    ] {
        if !root.join("BepInEx/interop").join(f).is_file() {
            return Err(format!("Missing {f}. Launch the authorized game in Steam once with the pinned loader, then close it."));
        }
    }
    let dotnet = std::env::var_os("ProgramW6432")
        .or_else(|| std::env::var_os("ProgramFiles"))
        .map(PathBuf::from)
        .ok_or("Patch compilation requires Windows x64.")?
        .join("dotnet/dotnet.exe");
    let mut cmd = Command::new(dotnet);
    #[cfg(windows)]
    {
        use std::os::windows::process::CommandExt;
        cmd.creation_flags(0x08000000);
    }
    let result = cmd
        .current_dir(tmp.path())
        .env("RECROOM_PATH", root)
        .env("DOTNET_CLI_TELEMETRY_OPTOUT", "1")
        .env("DOTNET_NOLOGO", "1")
        .args([
            "build",
            "KromaRec-Patch.csproj",
            "--configuration",
            "Release",
        ])
        .output()
        .map_err(|_| "Install x64 .NET SDK 6.0.428 to build the patch.")?;
    if !result.status.success() {
        return Err("Patch build failed. Check SDK 6.0.428, loader and generated interop. See LAUNCHER-INTEGRATION.md.".into());
    }
    fs::read(tmp.path().join("bin/Release/net6.0/KromaRec.Patch.dll"))
        .map_err(|_| "Patch build produced no DLL.".into())
}
const PREVIOUS: &str = "KromaRec-backups/previous.sha256";
fn parse_receipt(s: &str) -> Result<(&str, &str), String> {
    let (version, digest) = s.trim().split_once(' ').ok_or("Invalid backup record.")?;
    if version.len() > 32
        || version.is_empty()
        || !version.bytes().all(|b| b.is_ascii_digit() || b == b'.')
        || digest.len() != 64
        || !digest.bytes().all(|b| b.is_ascii_hexdigit())
    {
        return Err("Invalid backup record.".into());
    }
    Ok((version, digest))
}
pub fn rollback(c: &Config) -> Result<String, String> {
    game::verify_local(&c.game_dir, &c.manifest, true)?;
    let _lock = lock(&c.game_dir)?;
    restore_previous(&c.game_dir)?;
    installed(&c.game_dir)
}
fn restore_previous(root: &Path) -> Result<(), String> {
    let prev = fs::read_to_string(checked(root, PREVIOUS)?)
        .map_err(|_| "No previous managed patch is available.".to_owned())?;
    let (_, digest) = parse_receipt(&prev)?;
    let bytes = fs::read(checked(root, &format!("KromaRec-backups/{digest}.bin"))?)
        .map_err(|_| "Missing backup DLL.")?;
    if hash(&bytes) != digest {
        return Err("Backup SHA-256 mismatch.".into());
    }
    atomic(&checked(root, game::PATCH)?, &bytes, true)?;
    atomic(&checked(root, RECEIPT)?, prev.as_bytes(), true)
}
#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn development_defaults_and_service_pin() {
        let photon = Photon { host: "192.168.1.219".into(), port: "5058".into(),
            region: "eu".into(), app: "7a6eafd9-8a49-47bd-98da-c743525a3e72".into() };
        let ns = url::Url::parse("http://ns.rec.test:8080").unwrap();
        let http = url::Url::parse("http://match.rec.test:8080").unwrap();
        let tls = url::Url::parse("https://match.rec.test").unwrap();
        let cfg = photon.config(&ns, &http).unwrap();
        assert!(cfg.contains("Debug = true") && cfg.contains("MatchUrl = \n"));
        assert!(photon.config(&ns, &tls).unwrap().contains("MatchUrl = https://match.rec.test"));
    }
    #[test]
    fn local_repair_restores_receipt_without_platform_or_network() {
        let d = tempfile::tempdir().unwrap();
        let p = d.path();
        commit(p, b"old", Some("keep")).unwrap();
        commit(p, b"new", None).unwrap();
        fs::remove_file(p.join(RECEIPT)).unwrap();
        assert!(require_compatible(p).is_err());
        commit(p, b"new", None).unwrap();
        require_compatible(p).unwrap();
        assert_eq!(fs::read_to_string(p.join(RECEIPT)).unwrap(), format!("0.5.9 {}\n", hash(b"new")));
        restore_previous(p).unwrap();
        assert_eq!(fs::read(p.join(game::PATCH)).unwrap(), b"old");
        assert_eq!(fs::read(p.join(CFG)).unwrap(), b"keep");
    }
    #[test]
    fn update_keeps_config_and_backup_and_checks_hash() {
        let d = tempfile::tempdir().unwrap();
        let p = d.path();
        commit(p, b"one", Some("personal settings")).unwrap();
        commit(p, b"two", Some("replacement")).unwrap();
        assert_eq!(fs::read(p.join(CFG)).unwrap(), b"personal settings");
        assert_eq!(
            fs::read(p.join(format!("KromaRec-backups/{}.bin", hash(b"one")))).unwrap(),
            b"one"
        );
        assert!(installed(p).unwrap().contains(VERSION));
        require_compatible(p).unwrap();
        fs::write(p.join(RECEIPT), format!("0.0.1 {}", hash(b"two"))).unwrap();
        assert!(require_compatible(p).is_err());
        fs::write(p.join(game::PATCH), b"modified").unwrap();
        assert!(installed(p).is_err());
        restore_previous(p).unwrap();
        assert_eq!(fs::read(p.join(game::PATCH)).unwrap(), b"one");
        assert_eq!(fs::read(p.join(CFG)).unwrap(), b"personal settings");
        fs::write(
            p.join(format!("KromaRec-backups/{}.bin", hash(b"one"))),
            b"bad",
        )
        .unwrap();
        assert!(restore_previous(p).is_err());
    }
    #[cfg(unix)]
    #[test]
    fn rejects_redirected_plugin_folder() {
        let d = tempfile::tempdir().unwrap();
        let other = tempfile::tempdir().unwrap();
        std::os::unix::fs::symlink(other.path(), d.path().join("BepInEx")).unwrap();
        assert!(commit(d.path(), b"plugin", Some("cfg")).is_err());
        assert!(!other.path().join("plugins").exists());
    }
}

fn retarget(original: &str, ns: &url::Url, m: &url::Url) -> Result<String, String> {
    let mut in_backend = false;
    let mut found = [false; 2];
    let mut output = String::with_capacity(original.len() + 64);
    for line in original.split_inclusive('\n') {
        let text = line.trim().trim_start_matches('\u{feff}');
        if text.starts_with('[') && text.ends_with(']') {
            in_backend = text == "[Backend]";
        }
        if in_backend {
            if let Some((key, _)) = text.split_once('=') {
                if let Some((i, value)) = match key.trim() {
                    "BaseUrl" => Some((0, ns)),
                    "MatchUrl" => Some((1, m)),
                    _ => None,
                } {
                    if found[i] {
                        return Err("Duplicate Backend URL in patch configuration.".into());
                    }
                    found[i] = true;
                    let (prefix, rest) = line.split_once('=').unwrap();
                    if i == 1 && rest.trim().eq_ignore_ascii_case("https://match.rec.test") && m.scheme() == "http" {
                        return Err("Refusing to overwrite the HTTPS service pin with a plaintext match origin.".into());
                    }
                    let leading = rest.trim_end_matches(['\r', '\n']);
                    output.push_str(prefix);
                    output.push('=');
                    output.push_str(&leading[..leading.len() - leading.trim_start().len()]);
                    output.push_str(&value.origin().ascii_serialization());
                    output.push_str(&rest[leading.len()..]);
                    continue;
                }
            }
        }
        output.push_str(line);
    }
    if found != [true, true] {
        return Err("Missing Backend.BaseUrl or Backend.MatchUrl in patch configuration.".into());
    }
    Ok(output)
}
pub fn configure_server(c: &Config, ns: &url::Url) -> Result<(), String> {
    let root = &c.game_dir;
    if !root.is_absolute() || !loader_present(root) {
        return Err("Select your patched game folder in Settings.".into());
    }
    let target = checked(root, CFG)?;
    let m = server::check(ns)?;
    let _lock = lock(root)?;
    let original = fs::read_to_string(&target)
        .map_err(|_| "Could not read the existing patch configuration.")?;
    let new = retarget(&original, ns, &m)?;
    if new == original {
        return Ok(());
    }
    let digest = hash(original.as_bytes());
    let backup = checked(root, &format!("KromaRec-backups/config-{digest}.cfg"))?;
    if backup.exists() {
        if fs::read(&backup).map_err(|e| e.to_string())? != original.as_bytes() {
            return Err("Configuration backup mismatch.".into());
        }
    } else {
        atomic(&backup, original.as_bytes(), false)?
    }
    atomic(&target, new.as_bytes(), true)
}
#[cfg(test)]
mod configuration_tests {
    use super::*;
    #[test]
    fn retarget_only_backend_preserves_unknown_values_and_crlf() {
        let old="\u{feff}[Backend]\r\n# Custom comment\r\n  BaseUrl = https://old.test\r\nMatchUrl=https://old.test\r\n[Photon]\r\nRegion = eu\r\n[Other]\r\nBaseUrl = custom";
        let ns = server::origin("https://ns.test").unwrap();
        let m = server::origin("https://match.test").unwrap();
        assert_eq!(
            retarget(old, &ns, &m).unwrap(),
            old.replacen("https://old.test", "https://ns.test", 1)
                .replace("https://old.test", "https://match.test")
        );
        let local = url::Url::parse("http://ns.rec.test:8080").unwrap();
        let plain = url::Url::parse("http://match.rec.test:8080").unwrap();
        assert!(retarget("[Backend]\nBaseUrl=http://ns.rec.test:8080\nMatchUrl=https://match.rec.test", &local, &plain).is_err());
        assert!(retarget("[Backend]\nBaseUrl=x", &ns, &m).is_err());
        assert!(retarget("[Backend]\nBaseUrl=x\nBaseUrl=y\nMatchUrl=z", &ns, &m).is_err());
    }
}
