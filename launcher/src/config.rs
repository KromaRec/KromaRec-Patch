use crate::server::origin;
use crate::theme::{validate, Appearance, Mode};
use serde::{Deserialize, Serialize};
use std::{
    fs,
    io::Write,
    path::{Path, PathBuf},
};
#[derive(Clone, Debug, Default, Serialize, Deserialize)]
#[serde(default)]
pub struct Config {
    pub game_dir: PathBuf,
    pub manifest: PathBuf,
    pub exit_after_launch: bool,
    pub custom_server: bool,
    pub custom_origin: String,
    pub appearance: Appearance,
}
impl Config {
    pub fn server(&self, default: Option<&str>) -> Result<url::Url, String> {
        let value = if self.custom_server {
            &self.custom_origin
        } else {
            default.ok_or("This build has no official discovery address. Select a custom server under Settings.")?
        };
        let url = origin(value)?;
        if url.scheme() == "http" && url.as_str() != "http://ns.rec.test:8080/" {
            return Err("Use http://ns.rec.test:8080 for isolated test accounts only.".into());
        }
        Ok(url)
    }
    pub fn check(&self) -> Result<(), String> {
        if self.custom_server || !self.custom_origin.is_empty() {
            self.server(Some(&self.custom_origin))?;
        }
        for (name, colors) in &self.appearance.themes {
            if name.trim().is_empty() || name.len() > 64 {
                return Err("Theme names must be 1–64 bytes.".into());
            }
            validate(colors)?;
        }
        if self.appearance.mode == Mode::Custom
            && !self
                .appearance
                .themes
                .contains_key(&self.appearance.selected)
        {
            return Err("Choose a saved theme.".into());
        }
        Ok(())
    }
    pub fn read(path: &Path) -> Result<Self, String> {
        let s = match fs::read_to_string(path) {
            Ok(s) => s,
            Err(e) if e.kind() == std::io::ErrorKind::NotFound => return Ok(Self::default()),
            Err(e) => return Err(e.to_string()),
        };
        let c: Self = toml::from_str(&s).map_err(|_| "Invalid TOML settings.")?;
        c.check()?;
        Ok(c)
    }
    pub fn save(&self, path: &Path) -> Result<(), String> {
        self.check()?;
        let parent = path.parent().ok_or("Invalid settings location.")?;
        fs::create_dir_all(parent).map_err(|e| e.to_string())?;
        let mut f = tempfile::NamedTempFile::new_in(parent).map_err(|e| e.to_string())?;
        f.write_all(
            toml::to_string_pretty(self)
                .map_err(|e| e.to_string())?
                .as_bytes(),
        )
        .and_then(|_| f.as_file().sync_all())
        .map_err(|e| e.to_string())?;
        f.persist(path).map_err(|e| e.to_string())?;
        Ok(())
    }
}
