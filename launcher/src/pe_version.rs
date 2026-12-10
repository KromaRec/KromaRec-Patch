// Read Windows version resources as data without loading the plugin.
use std::{ffi::c_void, mem::size_of, os::windows::ffi::OsStrExt, path::Path, ptr};
use windows_sys::Win32::Storage::FileSystem::{
    GetFileVersionInfoSizeW, GetFileVersionInfoW, VerQueryValueW, VS_FIXEDFILEINFO,
};
pub fn read(path: &Path) -> Option<String> {
    let name: Vec<u16> = path.as_os_str().encode_wide().chain(Some(0)).collect();
    // The size is supplied by Windows for this path. Keep the backing buffer alive through the query.
    unsafe {
        let size = GetFileVersionInfoSizeW(name.as_ptr(), ptr::null_mut());
        if size == 0 || size > 4 * 1024 * 1024 {
            return None;
        }
        let mut data = vec![0u32; (size as usize).div_ceil(4)];
        let buffer = data.as_mut_ptr().cast::<c_void>();
        if GetFileVersionInfoW(name.as_ptr(), 0, size, buffer) == 0 {
            return None;
        }
        let mut value = ptr::null_mut();
        let mut len = 0;
        if VerQueryValueW(buffer, [92u16, 0].as_ptr(), &mut value, &mut len) == 0
            || len < size_of::<VS_FIXEDFILEINFO>() as u32
            || value.is_null()
        {
            return None;
        }
        let off = (value as usize).checked_sub(buffer as usize)?;
        if off.checked_add(size_of::<VS_FIXEDFILEINFO>())? > size as usize {
            return None;
        }
        let info = value.cast::<VS_FIXEDFILEINFO>().read_unaligned();
        if info.dwSignature != 0xfeef04bd {
            return None;
        }
        let a = info.dwFileVersionMS;
        let b = info.dwFileVersionLS;
        Some(format!(
            "{}.{}.{}.{}",
            a >> 16,
            a & 65535,
            b >> 16,
            b & 65535
        ))
    }
}
