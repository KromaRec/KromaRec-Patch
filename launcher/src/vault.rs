#[cfg(windows)]
mod os {
    use windows_sys::Win32::Security::Credentials::*;
    fn wide(s: &str) -> Vec<u16> {
        s.encode_utf16().chain(Some(0)).collect()
    }
    pub fn store(key: &str, token: &str) -> Result<(), String> {
        if token.len() > 2560 || token.is_empty() {
            return Err("Credential Manager token size exceeded.".into());
        }
        let mut name = wide(key);
        // Borrowed buffers remain valid for the synchronous CredWriteW call.
        let mut entry: CREDENTIALW = unsafe { std::mem::zeroed() };
        entry.Type = CRED_TYPE_GENERIC;
        entry.TargetName = name.as_mut_ptr();
        entry.CredentialBlob = token.as_ptr() as *mut u8;
        entry.CredentialBlobSize = token.len() as u32;
        entry.Persist = CRED_PERSIST_LOCAL_MACHINE;
        if unsafe { CredWriteW(&entry, 0) } == 0 {
            return Err("Could not save this session in Windows Credential Manager.".into());
        }
        Ok(())
    }
    pub fn load(key: &str) -> Result<String, String> {
        let mut out = std::ptr::null_mut();
        if unsafe { CredReadW(wide(key).as_ptr(), CRED_TYPE_GENERIC, 0, &mut out) } == 0 {
            return Err("No accessible saved session for these destinations.".into());
        }
        // CredRead allocates the structure and blob together. Copy before CredFree.
        let result = unsafe {
            let c = &*out;
            if c.CredentialBlob.is_null()
                || c.CredentialBlobSize == 0
                || c.CredentialBlobSize > 2560
            {
                None
            } else {
                std::str::from_utf8(std::slice::from_raw_parts(
                    c.CredentialBlob,
                    c.CredentialBlobSize as usize,
                ))
                .ok()
                .map(str::to_owned)
            }
        };
        unsafe { CredFree(out.cast()) };
        result.ok_or_else(|| "Invalid saved session.".into())
    }
    pub fn remove(key: &str) -> Result<(), String> {
        if unsafe { CredDeleteW(wide(key).as_ptr(), CRED_TYPE_GENERIC, 0) } == 0
            && std::io::Error::last_os_error().raw_os_error() != Some(1168)
        {
            return Err("Could not remove the Windows credential.".into());
        }
        Ok(())
    }
}
#[cfg(not(windows))]
mod os {
    use std::{
        collections::HashMap,
        sync::{LazyLock, Mutex},
    };
    static MEMORY: LazyLock<Mutex<HashMap<String, String>>> = LazyLock::new(Default::default);
    pub fn store(key: &str, token: &str) -> Result<(), String> {
        MEMORY.lock().unwrap().insert(key.into(), token.into());
        Ok(())
    }
    pub fn load(key: &str) -> Result<String, String> {
        MEMORY
            .lock()
            .unwrap()
            .get(key)
            .cloned()
            .ok_or_else(|| "No saved session for these destinations.".into())
    }
    pub fn remove(key: &str) -> Result<(), String> {
        MEMORY.lock().unwrap().remove(key);
        Ok(())
    }
}
pub use os::{load, remove, store};
