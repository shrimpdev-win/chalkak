use std::{
    env,
    ffi::OsStr,
    fs::{self, File, OpenOptions},
    io,
    os::windows::{ffi::OsStrExt, fs::OpenOptionsExt},
    path::{Component, Path, PathBuf},
    ptr, thread,
    time::Duration,
};
use windows_sys::Win32::{
    Foundation::{HWND, POINT, RECT},
    Graphics::{
        Dwm::DwmSetWindowAttribute,
        Gdi::{GetMonitorInfoW, MonitorFromPoint, HMONITOR, MONITORINFO, MONITOR_DEFAULTTONEAREST},
    },
    Security::Cryptography::{BCryptGenRandom, BCRYPT_USE_SYSTEM_PREFERRED_RNG},
    Storage::FileSystem::{
        GetDriveTypeW, FILE_ATTRIBUTE_REPARSE_POINT, FILE_FLAG_BACKUP_SEMANTICS,
        FILE_FLAG_OPEN_REPARSE_POINT, FILE_READ_ATTRIBUTES, FILE_SHARE_READ, FILE_SHARE_WRITE,
    },
    System::LibraryLoader::{
        SetDefaultDllDirectories, SetDllDirectoryW, LOAD_LIBRARY_SEARCH_DEFAULT_DIRS,
    },
    UI::WindowsAndMessaging::{GetCursorPos, MessageBoxW, MB_ICONERROR},
};
use winreg::{enums::HKEY_CURRENT_USER, RegKey};

pub fn close_browser(view: wry::WebView, context: wry::WebContext) {
    use std::os::windows::io::{AsRawHandle, FromRawHandle, OwnedHandle};
    use windows_sys::Win32::System::Threading::{
        OpenProcess, WaitForSingleObject, PROCESS_SYNCHRONIZE,
    };
    use wry::WebViewExtWindows;

    // Pin just this profile's browser process before closing its last controller.
    // Chromium may write cache files after the last window has disappeared.
    let mut pid = 0;
    let process = unsafe {
        view.webview()
            .BrowserProcessId(&mut pid)
            .ok()
            .and_then(|_| {
                let handle = OpenProcess(PROCESS_SYNCHRONIZE, 0, pid);
                (!handle.is_null()).then(|| OwnedHandle::from_raw_handle(handle))
            })
    };
    drop(view);
    drop(context);
    if let Some(process) = process {
        unsafe {
            WaitForSingleObject(process.as_raw_handle(), 5000);
        }
    }
}

fn webview_override(key: &OsStr) -> bool {
    key.to_string_lossy()
        .to_ascii_uppercase()
        .starts_with("WEBVIEW2_")
}

pub fn harden() -> bool {
    // Called on the only thread, before probing the runtime or spawning the engine.
    unsafe {
        if SetDefaultDllDirectories(LOAD_LIBRARY_SEARCH_DEFAULT_DIRS) == 0
            || SetDllDirectoryW([0u16].as_ptr()) == 0
        {
            return false;
        }
    }
    for (key, _) in env::vars_os() {
        if webview_override(&key) {
            env::remove_var(key);
        }
    }
    true
}

fn wide(value: &OsStr) -> Vec<u16> {
    value.encode_wide().chain([0]).collect()
}

pub fn message(title: &str, body: &str) {
    unsafe {
        MessageBoxW(
            ptr::null_mut(),
            wide(body.as_ref()).as_ptr(),
            wide(title.as_ref()).as_ptr(),
            MB_ICONERROR,
        );
    }
}

pub fn dark_mode() -> bool {
    RegKey::predef(HKEY_CURRENT_USER)
        .open_subkey(r"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")
        .and_then(|key| key.get_value::<u32, _>("AppsUseLightTheme"))
        .unwrap_or(1)
        == 0
}

pub fn style_window(hwnd: HWND, dark: bool) {
    // Windows 10 ignores the Windows 11 corner preference.
    for (attribute, value) in [(33, 2i32), (20, i32::from(dark))] {
        unsafe {
            DwmSetWindowAttribute(
                hwnd,
                attribute,
                ptr::from_ref(&value).cast(),
                size_of::<i32>() as u32,
            );
        }
    }
}

pub fn work_area(monitor: Option<HMONITOR>) -> Option<RECT> {
    let mut info: MONITORINFO = unsafe { std::mem::zeroed() };
    info.cbSize = size_of::<MONITORINFO>() as u32;
    unsafe {
        let monitor = monitor.unwrap_or_else(|| {
            let mut point = POINT { x: 0, y: 0 };
            GetCursorPos(&mut point);
            MonitorFromPoint(point, MONITOR_DEFAULTTONEAREST)
        });
        (GetMonitorInfoW(monitor, &mut info) != 0).then_some(info.rcWork)
    }
}

pub fn random_id() -> io::Result<String> {
    let mut bytes = [0u8; 16];
    let status = unsafe {
        BCryptGenRandom(
            ptr::null_mut(),
            bytes.as_mut_ptr(),
            bytes.len() as u32,
            BCRYPT_USE_SYSTEM_PREFERRED_RNG,
        )
    };
    if status != 0 {
        return Err(io::Error::other("BCryptGenRandom"));
    }
    Ok(format!("{:032x}", u128::from_le_bytes(bytes)))
}

pub fn regular(file: &File) -> io::Result<bool> {
    use std::os::windows::fs::MetadataExt;
    let meta = file.metadata()?;
    Ok(meta.is_file() && meta.file_attributes() & FILE_ATTRIBUTE_REPARSE_POINT == 0)
}

fn pin_directory(path: &Path) -> io::Result<File> {
    use std::os::windows::fs::MetadataExt;
    let handle = OpenOptions::new()
        // Attribute-only handles bypass Windows share checks. Request directory read
        // access as well so withholding FILE_SHARE_DELETE really prevents a rename.
        .access_mode(
            FILE_READ_ATTRIBUTES | windows_sys::Win32::Storage::FileSystem::FILE_LIST_DIRECTORY,
        )
        .share_mode(FILE_SHARE_READ | FILE_SHARE_WRITE)
        .custom_flags(FILE_FLAG_BACKUP_SEMANTICS | FILE_FLAG_OPEN_REPARSE_POINT)
        .open(path)?;
    let meta = handle.metadata()?;
    if !meta.is_dir() || meta.file_attributes() & FILE_ATTRIBUTE_REPARSE_POINT != 0 {
        return Err(io::Error::other("unsafe temporary directory"));
    }
    Ok(handle)
}

// Keep every ancestor pinned against rename and deletion. Never accept a redirected
// network location, device path, or a reparse point as a staging parent.
fn pin_parent(path: &Path) -> io::Result<Vec<File>> {
    use std::path::Prefix;
    let mut parts = path.components();
    let local =
        matches!(parts.next(), Some(Component::Prefix(p)) if matches!(p.kind(), Prefix::Disk(_)));
    if !local
        || parts.next() != Some(Component::RootDir)
        || !parts.all(|part| matches!(part, Component::Normal(_)))
    {
        return Err(io::Error::other("invalid temporary path"));
    }
    let mut chain: Vec<_> = path.ancestors().collect();
    let root = chain
        .pop()
        .ok_or_else(|| io::Error::other("missing drive"))?;
    if unsafe { GetDriveTypeW(wide(root.as_os_str()).as_ptr()) } != 3 {
        return Err(io::Error::other("expected fixed local storage"));
    }
    chain.into_iter().rev().map(pin_directory).collect()
}

pub struct Scratch {
    path: PathBuf,
    pins: Vec<File>,
}

impl Scratch {
    pub fn create() -> io::Result<Self> {
        Self::under(&env::temp_dir())
    }

    fn under(parent: &Path) -> io::Result<Self> {
        let mut pins = pin_parent(parent)?;
        let path = parent.join(format!("Chalkak-{}", random_id()?));
        fs::create_dir(&path)?;
        pins.push(pin_directory(&path)?);
        Ok(Self { path, pins })
    }

    pub fn path(&self) -> &Path {
        &self.path
    }
}

impl Drop for Scratch {
    fn drop(&mut self) {
        // Retain the directory lock during retries. Only remove the two known children
        // of our private directory. Once unlocked, the directory itself must be empty.
        let removed = |result: io::Result<()>| match result {
            Ok(()) => true,
            Err(error) => error.kind() == io::ErrorKind::NotFound,
        };
        for _ in 0..40 {
            if removed(fs::remove_file(self.path.join("setup.exe")))
                && removed(fs::remove_dir_all(self.path.join("WebView")))
            {
                break;
            }
            thread::sleep(Duration::from_millis(50));
        }
        self.pins.pop();
        let _ = fs::remove_dir(&self.path);
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn rejects_all_environment_override_names() {
        for name in [
            "WEBVIEW2_BROWSER_EXECUTABLE_FOLDER",
            "WebView2_Additional_Browser_Arguments",
            "WEBVIEW2_",
        ] {
            assert!(webview_override(name.as_ref()));
        }
        assert!(!webview_override("SAFE_WEBVIEW2_NAME".as_ref()));
    }

    #[test]
    fn stage_parent_is_local_and_pinned() {
        for path in [
            r"relative",
            r"\\server\share",
            r"C:\one\..\two",
            r"\\?\C:\Windows",
        ] {
            assert!(pin_parent(Path::new(path)).is_err());
        }
        let outer = Scratch::create().unwrap();
        let child = Scratch::under(outer.path()).unwrap();
        let path = child.path().to_owned();
        assert!(fs::rename(&path, outer.path().join("swapped")).is_err());
        drop(child);
        assert!(!path.exists());
    }
}
