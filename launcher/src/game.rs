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
    verify_record(dir, &c.manifest)?;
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
