use std::path::{Path, PathBuf};
fn fields(line: &str) -> Option<(&str, &str)> {
    let (key, tail) = line.trim().strip_prefix('"')?.split_once('"')?;
    let value = tail.trim().strip_prefix('"')?.strip_suffix('"')?;
    (!value.contains('"')).then_some((key, value))
}
fn registered(library: &Path) -> Option<PathBuf> {
    let base = library.join("steamapps");
    let manifest = std::fs::read_to_string(base.join("appmanifest_471710.acf")).ok()?;
    let mut fields = manifest.lines().filter_map(fields);
    if fields.clone().find(|(k, _)| *k == "appid")?.1 != "471710" {
        return None;
    }
    let name = fields.find(|(k, _)| *k == "installdir")?.1;
    if name.is_empty() || name.contains(['/', '\\', ':']) || name == ".." || name == "." {
        return None;
    }
    let dir = base.join("common").join(name);
    dir.join("RecRoom.exe").is_file().then_some(dir)
}
pub fn steam_game() -> Option<(PathBuf, PathBuf)> {
    #[cfg(windows)]
    let base: PathBuf = {
        use winreg::{enums::HKEY_CURRENT_USER, RegKey};
        let key = RegKey::predef(HKEY_CURRENT_USER)
            .open_subkey("Software\\Valve\\Steam")
            .ok()?;
        PathBuf::from(key.get_value::<String, _>("SteamPath").ok()?)
    };
    #[cfg(not(windows))]
    let base = PathBuf::from(std::env::var_os("KR_TEST_STEAM")?);
    if !base.is_absolute() {
        return None;
    }
    let list =
        std::fs::read_to_string(base.join("steamapps/libraryfolders.vdf")).unwrap_or_default();
    let mut libs = std::iter::once(base.clone()).chain(
        list.lines()
            .filter_map(fields)
            .filter(|(k, _)| *k == "path")
            .map(|(_, v)| PathBuf::from(v.replace("\\\\", "\\"))),
    );
    let game = libs.find_map(|lib| registered(&lib))?;
    Some((base.join("steam.exe"), game))
}
pub fn launch(selected: &Path) -> Result<(), String> {
    let (steam,game)=steam_game().ok_or("Steam has no registered installation of app 471710. Select an authorized Steam installation.")?;
    if selected
        .canonicalize()
        .map_err(|_| "Cannot resolve game directory.")?
        != game
            .canonicalize()
            .map_err(|_| "Cannot resolve Steam game directory.")?
    {
        return Err(
            "Steam would start a different installation. Select its registered 20230414 folder."
                .into(),
        );
    }
    if !steam.is_file() {
        return Err("Steam executable missing. Local installation management remains available.".into());
    }
    std::process::Command::new(steam)
        .args(["-applaunch", "471710"])
        .spawn()
        .map_err(|_| "Could not start Steam.")?;
    Ok(())
}
#[cfg(windows)]
pub fn wait_for_game(dir: &Path) -> Result<(), String> {
    use std::os::windows::ffi::OsStringExt;
    use windows_sys::Win32::{
        Foundation::{CloseHandle, INVALID_HANDLE_VALUE},
        System::{
            Diagnostics::ToolHelp::{
                CreateToolhelp32Snapshot, Process32FirstW, Process32NextW, PROCESSENTRY32W,
                TH32CS_SNAPPROCESS,
            },
            Threading::{
                OpenProcess, QueryFullProcessImageNameW, PROCESS_QUERY_LIMITED_INFORMATION,
            },
        },
    };
    fn running(expected: &Path) -> bool {
        // All snapshot/process handles are owned here and released before returning.
        unsafe {
            let snapshot = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
            if snapshot == INVALID_HANDLE_VALUE {
                return false;
            }
            let mut item: PROCESSENTRY32W = std::mem::zeroed();
            item.dwSize = std::mem::size_of_val(&item) as u32;
            let mut more = Process32FirstW(snapshot, &mut item);
            let mut found = false;
            while more != 0 && !found {
                let end = item
                    .szExeFile
                    .iter()
                    .position(|&n| n == 0)
                    .unwrap_or(item.szExeFile.len());
                if String::from_utf16_lossy(&item.szExeFile[..end])
                    .eq_ignore_ascii_case("RecRoom.exe")
                {
                    let handle =
                        OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, 0, item.th32ProcessID);
                    if !handle.is_null() {
                        let mut path = vec![0u16; 32768];
                        let mut len = path.len() as u32;
                        if QueryFullProcessImageNameW(handle, 0, path.as_mut_ptr(), &mut len) != 0 {
                            let actual =
                                PathBuf::from(std::ffi::OsString::from_wide(&path[..len as usize]));
                            found = actual.canonicalize().is_ok_and(|p| p == expected);
                        }
                        CloseHandle(handle);
                    }
                }
                more = Process32NextW(snapshot, &mut item);
            }
            CloseHandle(snapshot);
            found
        }
    }
    let exe = dir
        .join("RecRoom.exe")
        .canonicalize()
        .map_err(|_| "Cannot resolve the verified game executable.")?;
    for _ in 0..40 {
        if running(&exe) {
            return Ok(());
        }
        std::thread::sleep(std::time::Duration::from_secs(1));
    }
    Err("Steam received the request. The verified game process was not observed within 40 seconds. Check Steam and the startup screen.".into())
}
#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn authentic_library_path() {
        let d = tempfile::tempdir().unwrap();
        let base = d.path().join("steamapps");
        let game = base.join("common/Rec Room");
        std::fs::create_dir_all(&game).unwrap();
        std::fs::write(game.join("RecRoom.exe"), []).unwrap();
        let manifest = base.join("appmanifest_471710.acf");
        std::fs::write(
            &manifest,
            "\"appid\" \"471710\"\n\"installdir\" \"Rec Room\"",
        )
        .unwrap();
        assert_eq!(registered(d.path()).unwrap(), game);
        std::fs::write(
            manifest,
            "\"appid\" \"471710\"\n\"installdir\" \"../Rec Room\"",
        )
        .unwrap();
        assert!(registered(d.path()).is_none());
    }
}
