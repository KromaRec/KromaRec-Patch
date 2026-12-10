use crate::{config::Config, game, install};
use sha2::{Digest, Sha256};
use std::io::{Read, Seek};
use std::path::Path;
const DIGEST: &str = "616ec7eb06cf11b2a0000e8fcef04d1b12bb58e84a2e0bdac9523234fc193ceb";
const URL:&str="https://github.com/BepInEx/BepInEx/releases/download/v6.0.0-pre.2/BepInEx-Unity.IL2CPP-win-x64-6.0.0-pre.2.zip";
fn download() -> Result<std::fs::File, String> {
    let agent = crate::server::agent()?;
    let mut url = url::Url::parse(URL).unwrap();
    for _ in 0..4 {
        let r = agent.get(url.as_str()).call().map_err(|_| {
            "Download failed. Check HTTPS connectivity or choose a local loader ZIP."
        })?;
        if [301, 302, 303, 307, 308].contains(&r.status()) {
            url = url
                .join(
                    r.header("Location")
                        .ok_or("Missing download destination.")?,
                )
                .map_err(|_| "Invalid redirect.")?;
            if url.scheme() != "https"
                || !url.username().is_empty()
                || url.password().is_some()
                || !matches!(
                    url.host_str(),
                    Some(
                        "github.com"
                            | "release-assets.githubusercontent.com"
                            | "objects.githubusercontent.com"
                    )
                )
                || url.port_or_known_default() != Some(443)
            {
                return Err("Untrusted BepInEx download redirect.".into());
            }
            continue;
        }
        if r.status() != 200 {
            return Err("Unexpected download response.".into());
        }
        let mut file = tempfile::tempfile().map_err(|e| e.to_string())?;
        let limit = 48 * 1024 * 1024;
        if std::io::copy(&mut r.into_reader().take(limit + 1), &mut file)
            .map_err(|_| "Download interrupted.")?
            > limit
        {
            return Err("Oversized BepInEx archive.".into());
        }
        file.rewind().map_err(|e| e.to_string())?;
        return Ok(file);
    }
    Err("Too many download redirects.".into())
}
pub fn install(c: &Config, local: Option<&Path>, progress: impl Fn(&str)) -> Result<(), String> {
    game::verify_local(&c.game_dir, &c.manifest, false)?;
    progress("Verifying BepInEx archive…");
    let file = match local {
        Some(p) => std::fs::File::open(p).map_err(|_| "Cannot open the selected ZIP.")?,
        None => download()?,
    };
    let _lock = install::lock(&c.game_dir)?;
    apply(&c.game_dir, file, progress)
}
fn apply(root: &Path, mut file: std::fs::File, progress: impl Fn(&str)) -> Result<(), String> {
    if file.metadata().map_err(|e| e.to_string())?.len() > 48 * 1024 * 1024 {
        return Err("Oversized BepInEx archive.".into());
    }
    let mut sha = Sha256::new();
    std::io::copy(&mut file, &mut sha).map_err(|_| "Failed to hash BepInEx archive.")?;
    if format!("{:x}", sha.finalize()) != DIGEST {
        return Err(
            "BepInEx archive SHA-256 mismatch. Choose the official win-x64 IL2CPP pre.2 ZIP."
                .into(),
        );
    }
    file.rewind().map_err(|e| e.to_string())?;
    let mut archive = zip::ZipArchive::new(file).map_err(|_| "Cannot read verified ZIP.")?;
    let mut missing = Vec::new();
    progress("Checking installed loader files…");
    for i in 0..archive.len() {
        let mut entry = archive.by_index(i).map_err(|_| "Invalid archive entry.")?;
        if entry.is_dir() {
            continue;
        }
        let name = entry.name().to_owned();
        if entry.enclosed_name().is_none() {
            return Err("Invalid component path.".into());
        }
        let dest = install::checked(root, &name)?;
        if !dest.exists() {
            missing.push((i, dest));
            continue;
        }
        if !dest.is_file() {
            return Err(format!("Expected file at {name}."));
        }
        if name == "doorstop_config.ini" || name == "changelog.txt" {
            continue;
        }
        let mut sha = Sha256::new();
        std::io::copy(&mut entry, &mut sha).map_err(|_| "Cannot read loader component.")?;
        if install::fingerprint(&dest)? != format!("{:x}", sha.finalize()) {
            return Err(format!(
                "Conflicting loader component at {name}. Back it up outside the game and retry."
            ));
        }
    }
    let count = missing.len();
    for (n, (i, path)) in missing.into_iter().enumerate() {
        let mut data = Vec::new();
        archive
            .by_index(i)
            .map_err(|_| "Cannot open payload.")?
            .read_to_end(&mut data)
            .map_err(|_| "Incomplete loader file.")?;
        install::atomic(&path, &data, false)?;
        if n % 25 == 0 || n + 1 == count {
            progress(&format!(
                "Installing loader components · {} / {count}",
                n + 1
            ));
        }
    }
    Ok(())
}
#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn rejects_untrusted_archive() {
        let d = tempfile::tempdir().unwrap();
        assert!(apply(d.path(), tempfile::tempfile().unwrap(), |_| {}).is_err());
        assert_eq!(d.path().read_dir().unwrap().count(), 0);
    }
    #[test]
    #[ignore = "requires the genuine BepInEx ZIP"]
    fn genuine_loader_repair() {
        let d = tempfile::tempdir().unwrap();
        let path = std::env::var("KR_TEST_LOADER").unwrap();
        let run = || apply(d.path(), std::fs::File::open(&path).unwrap(), |_| {});
        run().unwrap();
        assert!(install::loader_present(d.path()));
        install::verify_loader(d.path()).unwrap();
        let core = d.path().join("BepInEx/core/0Harmony.dll");
        let bytes = std::fs::read(&core).unwrap();
        std::fs::write(&core, b"bad").unwrap();
        assert!(install::verify_loader(d.path()).is_err());
        std::fs::write(&core, bytes).unwrap();
        let ini = d.path().join("doorstop_config.ini");
        std::fs::write(&ini, b"custom").unwrap();
        std::fs::remove_file(d.path().join("winhttp.dll")).unwrap();
        run().unwrap();
        assert_eq!(std::fs::read(ini).unwrap(), b"custom");
        std::fs::write(d.path().join("winhttp.dll"), b"conflicting").unwrap();
        assert!(run().is_err());
    }
}
