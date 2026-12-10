use crate::{config::Config, server};
use sha1::{Digest, Sha1};
use std::{
    collections::BTreeMap,
    fs,
    path::{Path, PathBuf},
};
pub(crate) const CORE: [&str; 4] = [
    "RecRoom.exe",
    "GameAssembly.dll",
    "UnityPlayer.dll",
    "RecRoom_Data/il2cpp_data/Metadata/global-metadata.dat",
];
pub(crate) const PATCH: &str = "BepInEx/plugins/KromaRec.Patch.dll";

fn complete(dir: &Path) -> bool {
    dir.is_absolute() && CORE.iter().all(|file| dir.join(file).is_file())
}

fn detect_from(
    local: impl IntoIterator<Item = PathBuf>,
    platform: impl FnOnce() -> Option<PathBuf>,
) -> Option<PathBuf> {
    local.into_iter().find(|dir| complete(dir))
        .or_else(|| platform().filter(|dir| complete(dir)))
}

pub fn detect() -> Option<PathBuf> {
    let local = [
        std::env::var_os("RECROOM_PATH").map(PathBuf::from),
        std::env::var_os("USERPROFILE").map(|p| PathBuf::from(p).join("Games/KromaRec-20230414")),
        Some(PathBuf::from(r"C:\Games\KromaRec-20230414")),
    ];
    detect_from(local.into_iter().flatten(), || {
        crate::platform::steam_game().map(|(_, dir)| dir)
    })
}

// Use the same offline metadata reader as build.ps1 and the installer.
pub(crate) fn verify_local(game: &Path, manifest: &Path, interop: bool) -> Result<&'static str, String> {
    if !complete(game) {
        return Err("Select a complete local Rec Room installation.".into());
    }
    let tmp = tempfile::tempdir().map_err(|e| e.to_string())?;
    for (name, data) in [
        ("Test-LocalGame.ps1", include_bytes!("../../scripts/Test-LocalGame.ps1").as_slice()),
        ("Test-InteropBindings.ps1", include_bytes!("../../scripts/Test-InteropBindings.ps1").as_slice()),
        ("loader-core-sha256.json", include_bytes!("../../scripts/loader-core-sha256.json").as_slice()),
    ] {
        fs::write(tmp.path().join(name), data).map_err(|e| e.to_string())?;
    }
    #[cfg(windows)]
    let mut cmd = {
        use std::os::windows::process::CommandExt;
        let system = std::env::var_os("SystemRoot").ok_or("Windows system directory unavailable.")?;
        let mut cmd = std::process::Command::new(Path::new(&system).join("System32/WindowsPowerShell/v1.0/powershell.exe"));
        cmd.creation_flags(0x08000000);
        cmd
    };
    #[cfg(not(windows))]
    let mut cmd = std::process::Command::new("pwsh");
    cmd.args(["-NoProfile", "-NonInteractive", "-File"])
        .arg(tmp.path().join("Test-LocalGame.ps1")).arg("-GamePath").arg(game);
    if interop {
        cmd.arg("-RequireInterop");
    }
    let out = cmd.output().map_err(|e| format!("Cannot run the local PowerShell compatibility check: {e}"))?;
    if !out.status.success() {
        return Err(format!("Local compatibility check failed. {}", String::from_utf8_lossy(&out.stderr).trim()));
    }
    if manifest.as_os_str().is_empty() {
        Ok("Local format checks passed. Depot identity unverified.")
    } else {
        verify_record(game, manifest)?;
        Ok("Local format checks passed. Four core files match the selected record.")
    }
}

pub(crate) fn verify_record(game: &Path, path: &Path) -> Result<(), String> {
    if !game.is_absolute() {
        return Err("Choose an absolute game directory.".into());
    }
    if !path.is_absolute() {
        return Err("Choose the trusted Steam manifest export in Settings.".into());
    }
    let record =
        fs::read_to_string(path).map_err(|_| "Cannot read the trusted manifest export.")?;
    let mut depot = Vec::new();
    let mut manifest = Vec::new();
    let mut rows = BTreeMap::new();
    for line in record.lines() {
        if let Some(id) = line.strip_prefix("Content Manifest for Depot ") {
            depot.push(id.trim());
        }
        if let Some(id) = line.strip_prefix("Manifest ID / date") {
            manifest.push(
                id.trim_start()
                    .strip_prefix(':')
                    .and_then(|s| s.split_once('/'))
                    .map(|(s, _)| s.trim()),
            );
        }
        let v: Vec<_> = line.split_whitespace().collect();
        if v.len() != 5 {
            continue;
        }
        let name = v[4].replace('\\', "/");
        if let Some(&key) = CORE.iter().find(|k| k.eq_ignore_ascii_case(&name)) {
            if rows.insert(key, (v[0], v[2])).is_some() {
                return Err("Duplicate core file in manifest.".into());
            }
        }
    }
    if depot != ["471711"] || manifest != [Some("6426603215211043630")] {
        return Err("Expected depot 471711 and manifest 6426603215211043630.".into());
    }
    for name in CORE {
        let (size, hash) = rows.get(name).ok_or("Manifest lacks a required file.")?;
        let mut file = fs::File::open(game.join(name)).map_err(|_| format!("Missing {name}."))?;
        if Some(file.metadata().map_err(|e| e.to_string())?.len()) != size.parse().ok() {
            return Err(format!("Incorrect size for {name}."));
        }
        let mut digest = Sha1::new();
        std::io::copy(&mut file, &mut digest).map_err(|e| e.to_string())?;
        if !format!("{:x}", digest.finalize()).eq_ignore_ascii_case(hash) {
            return Err(format!("Manifest mismatch for {name}."));
        }
    }
    Ok(())
}
fn patch_values(text: &str) -> Result<BTreeMap<(String, String), String>, String> {
    let mut result = BTreeMap::new();
    let mut section = "";
    for raw in text.lines() {
        let line = raw.trim().trim_start_matches('\u{feff}');
        if line.starts_with('[') && line.ends_with(']') {
            section = &line[1..line.len() - 1];
        } else if !line.starts_with(['#', ';']) {
            if let Some((k, v)) = line.split_once('=') {
                if result
                    .insert((section.to_string(), k.trim().into()), v.trim().into())
                    .is_some()
                {
                    return Err("Duplicate patch setting.".into());
                }
            }
        }
    }
    Ok(result)
}
pub fn launch(c: &Config, ns: &url::Url, match_url: &url::Url) -> Result<(), String> {
    let dir = &c.game_dir;
    if !dir.is_absolute() {
        return Err("Select an absolute game folder in Settings.".into());
    }
    for f in [
        PATCH,
        "winhttp.dll",
        "doorstop_config.ini",
        "dotnet/coreclr.dll",
        "BepInEx/core/BepInEx.Unity.IL2CPP.dll",
    ] {
        if !dir.join(f).is_file() {
            return Err(format!("Missing {f}. Install the patch and loader first."));
        }
    }
    let _lock = crate::install::lock(dir)?;
    let cfg = fs::read_to_string(dir.join("BepInEx/config/net.kromarec.patch.cfg"))
        .map_err(|_| "Missing BepInEx patch configuration.")?;
    let data = patch_values(&cfg)?;
    let setting = |sec: &str, k: &str| {
        data.get(&(sec.to_owned(), k.to_owned()))
            .map(String::as_str)
            .ok_or_else(|| format!("Missing {sec}.{k} in patch config."))
    };
    if !setting("General", "Enabled")?.eq_ignore_ascii_case("true") {
        return Err("Enable the KromaRec patch first.".into());
    }
    if server::origin(setting("Backend", "BaseUrl")?)? != *ns
        || (!setting("Backend", "MatchUrl")?.is_empty()
            && server::origin(setting("Backend", "MatchUrl")?)? != *match_url)
    {
        return Err("Patch BaseUrl or MatchUrl differs from the selected server. Update net.kromarec.patch.cfg.".into());
    }
    crate::install::verify_loader(dir)?;
    crate::install::require_compatible(dir)?;
    verify_local(dir, &c.manifest, true)?;
    crate::platform::launch(dir)?;
    #[cfg(windows)]
    if c.exit_after_launch {
        crate::platform::wait_for_game(dir)?;
    }
    Ok(())
}
#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn existing_installation_needs_no_platform_lookup() {
        let dir = tempfile::tempdir().unwrap();
        let local = dir.path().to_path_buf();
        assert!(detect_from([local.clone()], || None).is_none());
        for name in CORE {
            let path = local.join(name);
            fs::create_dir_all(path.parent().unwrap()).unwrap();
            fs::write(path, b"local").unwrap();
        }
        let found = detect_from([local.clone()], || panic!("unexpected platform lookup"));
        assert_eq!(found.as_ref(), Some(&local));
        assert_eq!(detect_from([], || Some(local.clone())), Some(local));
    }

    #[test]
    #[ignore = "requires PowerShell"]
    fn manifest_free_local_validation() {
        let dir = tempfile::tempdir().unwrap();
        let root = dir.path();
        let data = root.join("RecRoom_Data");
        fs::create_dir_all(data.join("il2cpp_data/Metadata")).unwrap();
        let mut pe = [0u8; 256];
        pe[..2].copy_from_slice(b"MZ");
        pe[60] = 128;
        pe[128..134].copy_from_slice(&[80, 69, 0, 0, 0x64, 0x86]);
        pe[152..154].copy_from_slice(&[0x0b, 0x02]);
        for name in &CORE[..3] {
            fs::write(root.join(name), pe).unwrap();
        }
        let mut managers = [0u8; 64];
        managers[11] = 22;
        managers[48..59].copy_from_slice(b"2020.3.33f1");
        fs::write(data.join("globalgamemanagers"), managers).unwrap();
        fs::write(root.join(CORE[3]), [0xaf, 0x1b, 0xb1, 0xfa, 27, 0, 0, 0]).unwrap();
        let empty = Path::new("");
        assert!(verify_local(root, empty, false).unwrap().contains("unverified"));
        assert!(verify_local(root, empty, true).is_err());
        assert!(verify_local(root, &root.join("missing-record.txt"), false).is_err());
        fs::write(data.join("globalgamemanagers"), []).unwrap();
        assert!(verify_local(root, empty, false).is_err());
    }

    #[test]
    fn require_matching_files_and_unique_record() {
        let dir = tempfile::tempdir().unwrap();
        let root = dir.path();
        let record = root.join("record.txt");
        let mut lines=String::from("Content Manifest for Depot 471711\nManifest ID / date : 6426603215211043630 / fixture\n");
        for name in CORE {
            let path = root.join(name);
            fs::create_dir_all(path.parent().unwrap()).unwrap();
            fs::write(path, b"fixture").unwrap();
            lines += &format!("7 1 {:x} 0 {name}\n", Sha1::digest(b"fixture"));
        }
        fs::write(&record, &lines).unwrap();
        verify_record(root, &record).unwrap();
        fs::write(root.join(CORE[0]), b"changed").unwrap();
        assert!(verify_record(root, &record).is_err());
        fs::write(root.join(CORE[0]), b"fixture").unwrap();
        fs::write(&record, format!("{lines}{lines}")).unwrap();
        assert!(verify_record(root, &record).is_err());
    }
}
