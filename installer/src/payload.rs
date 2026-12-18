use crate::{platform, Cli};
use serde::Serialize;
use sha2::{Digest, Sha256};
use std::{
    cmp::Ordering,
    fs::{File, OpenOptions},
    io::{self, BufRead, BufReader, Read, Write},
    os::windows::{fs::OpenOptionsExt, process::CommandExt},
    process::{Command, Stdio},
};
use windows_sys::Win32::Storage::FileSystem::{FILE_FLAG_OPEN_REPARSE_POINT, FILE_SHARE_READ};

const ENGINE: &[u8] = include_bytes!(concat!(env!("OUT_DIR"), "/engine.bin"));
const DIGEST: &str = env!("ENGINE_SHA256");
const CREATE_NO_WINDOW: u32 = 0x08000000;
pub const LICENSE: &str = include_str!(concat!(env!("OUT_DIR"), "/license.txt"));

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Failure {
    Temp,
    Integrity,
    Engine(i32),
}

impl Failure {
    pub fn code(self) -> i32 {
        match self {
            Self::Temp => 1632,
            Self::Integrity => 13,
            Self::Engine(code) => code,
        }
    }

    pub fn message(self) -> &'static str {
        match self.code() {
            1632 => "temp",
            13 => "integrity",
            1618 => "busy",
            1638 => "newer",
            1460 => "close_app",
            183 => "conflict",
            1601 => "options_error",
            _ => "unknown",
        }
    }
}

impl From<io::Error> for Failure {
    fn from(_: io::Error) -> Self {
        Self::Temp
    }
}

#[derive(Clone, Copy, Debug, Serialize, PartialEq, Eq)]
#[serde(rename_all = "lowercase")]
pub enum Mode {
    New,
    Update,
    Reinstall,
    Downgrade,
}

#[derive(Debug, Serialize)]
pub struct Snapshot {
    pub lang: String,
    pub installed: String,
    pub mode: Mode,
    pub desktop: bool,
    pub autostart: bool,
}

fn version(value: &str) -> Option<[u32; 4]> {
    let mut digits = [0; 4];
    if !(3..=4).contains(&value.split('.').count()) {
        return None;
    }
    for (field, part) in digits.iter_mut().zip(value.split('.')) {
        if !part.bytes().all(|byte| byte.is_ascii_digit()) {
            return None;
        }
        *field = part.parse().ok()?;
    }
    Some(digits)
}

impl Snapshot {
    fn parse(line: &str, cli: &Cli) -> Option<Self> {
        let parts: Vec<_> = line.trim_end().split('|').collect();
        let [lang @ ("en" | "ko" | "zh" | "ja"), installed, desktop @ ("0" | "1"), autostart @ ("0" | "1")] =
            parts.as_slice()
        else {
            return None;
        };
        let mode = if installed.is_empty() {
            Mode::New
        } else {
            match version(installed)?.cmp(&version(env!("CARGO_PKG_VERSION"))?) {
                Ordering::Less => Mode::Update,
                Ordering::Equal => Mode::Reinstall,
                Ordering::Greater => Mode::Downgrade,
            }
        };
        Some(Self {
            lang: lang.to_string(),
            installed: installed.to_string(),
            mode,
            desktop: cli.desktop.unwrap_or(*desktop == "1"),
            autostart: cli.autostart.unwrap_or(*autostart == "1"),
        })
    }
}

fn verify(mut stream: impl Read) -> Result<(), Failure> {
    let mut sha = Sha256::new();
    let size = io::copy(&mut stream, &mut sha)?;
    if size != ENGINE.len() as u64 || format!("{:x}", sha.finalize()) != DIGEST {
        return Err(Failure::Integrity);
    }
    Ok(())
}

// Field order matters: drop the read lock before cleaning up the pinned directory.
pub struct Engine {
    _lock: File,
    dir: platform::Scratch,
}

impl Engine {
    pub fn stage() -> Result<Self, Failure> {
        verify(ENGINE)?;
        let dir = platform::Scratch::create()?;
        let path = dir.path().join("setup.exe");
        {
            let mut file = OpenOptions::new()
                .write(true)
                .create_new(true)
                .share_mode(0)
                .custom_flags(FILE_FLAG_OPEN_REPARSE_POINT)
                .open(&path)?;
            file.write_all(ENGINE)?;
            file.sync_all()?;
        }
        let lock = OpenOptions::new()
            .read(true)
            .share_mode(FILE_SHARE_READ)
            .custom_flags(FILE_FLAG_OPEN_REPARSE_POINT)
            .open(path)?;
        if !platform::regular(&lock)? {
            return Err(Failure::Integrity);
        }
        verify(&lock)?;
        Ok(Self { _lock: lock, dir })
    }

    fn command(&self) -> Command {
        let mut cmd = Command::new(self.dir.path().join("setup.exe"));
        cmd.current_dir(self.dir.path())
            .creation_flags(CREATE_NO_WINDOW)
            .stdin(Stdio::null())
            .stdout(Stdio::null())
            .stderr(Stdio::null());
        cmd
    }

    pub fn native(&self, cli: &Cli) -> Result<i32, Failure> {
        let mut cmd = self.command();
        if cli.silent {
            cmd.arg("/silent");
        }
        if cli.uninstall {
            cmd.arg("/uninstall");
        }
        for (name, state) in [("desktop", cli.desktop), ("autostart", cli.autostart)] {
            if let Some(on) = state {
                cmd.arg(format!("/{name}={}", u8::from(on)));
            }
        }
        Ok(cmd.status()?.code().unwrap_or(1603))
    }

    fn modern(&self) -> Command {
        let mut cmd = self.command();
        cmd.args(["/silent", "/modern"]);
        cmd
    }

    pub fn inspect(&self, cli: &Cli) -> Result<Snapshot, Failure> {
        let output = self
            .modern()
            .arg("/inspect")
            .stdout(Stdio::piped())
            .output()?;
        if !output.status.success() || output.stdout.len() > 96 {
            return Err(Failure::Engine(1603));
        }
        Snapshot::parse(&String::from_utf8_lossy(&output.stdout), cli).ok_or(Failure::Engine(1603))
    }
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub struct Choices {
    pub desktop: bool,
    pub autostart: bool,
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Task {
    Install(Choices),
    RetryOptions(Choices),
    Launch,
}

pub fn execute(task: Task, progress: impl Fn(&'static str)) -> Result<(), Failure> {
    if matches!(task, Task::Install(_)) {
        progress("verify");
    } else if matches!(task, Task::RetryOptions(_)) {
        progress("options");
    }
    let engine = Engine::stage()?;
    let mut cmd = engine.modern();
    let status = match task {
        Task::Launch => cmd.arg("/launch").status()?,
        Task::Install(choices) | Task::RetryOptions(choices) => {
            cmd.arg(format!("/desktop={}", u8::from(choices.desktop)))
                .arg(format!("/autostart={}", u8::from(choices.autostart)));
            if matches!(task, Task::RetryOptions(_)) {
                cmd.arg("/retryOptions").status()?
            } else {
                progress("install");
                let mut child = cmd.stdout(Stdio::piped()).spawn()?;
                if let Some(pipe) = child.stdout.take() {
                    let mut stage = String::new();
                    if BufReader::new(pipe.take(32)).read_line(&mut stage).is_ok()
                        && stage.trim() == "options"
                    {
                        progress("options");
                    }
                }
                // Even a closed progress pipe must not release the verified file early.
                child.wait()?
            }
        }
    };
    if status.success() {
        Ok(())
    } else {
        Err(Failure::Engine(status.code().unwrap_or(1603)))
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn compares_versions_numerically_and_preserves_options() {
        for (v, expected) in [
            ("", Mode::New),
            ("1.2.0", Mode::Update),
            ("1.3.0", Mode::Reinstall),
            ("1.3.0.0", Mode::Reinstall),
            ("1.3.0.1", Mode::Downgrade),
            ("1.10.0", Mode::Downgrade),
        ] {
            let info = Snapshot::parse(&format!("ko|{v}|1|0\n"), &Cli::default()).unwrap();
            assert_eq!(info.mode, expected);
            assert!(info.desktop && !info.autostart);
        }
        let cli = Cli {
            desktop: Some(false),
            autostart: Some(true),
            ..Cli::default()
        };
        let info = Snapshot::parse("zh|1.3.0|1|0", &cli).unwrap();
        assert!(!info.desktop && info.autostart);
        for input in [
            "en|1.3.0|4|0",
            "ko|unsafe|0|1",
            "fr||0|1",
            "ja|1.2.3.4.5|0|1",
        ] {
            assert!(Snapshot::parse(input, &cli).is_none());
        }
        assert_eq!(Failure::Engine(1638).message(), "newer");
        assert_eq!(Failure::Engine(1601).message(), "options_error");
    }

    #[test]
    fn detects_corruption_and_locks_the_staged_payload() {
        let mut bytes = ENGINE.to_vec();
        bytes[100] ^= 1;
        assert_eq!(verify(&bytes[..]), Err(Failure::Integrity));
        let engine = Engine::stage().unwrap();
        let path = engine.dir.path().join("setup.exe");
        assert!(OpenOptions::new().write(true).open(&path).is_err());
        assert!(std::fs::remove_file(&path).is_err());
        assert_eq!(
            engine.command().arg("/D=invalid").status().unwrap().code(),
            Some(87)
        );
        engine.inspect(&Cli::default()).unwrap();
        drop(engine);
        assert!(!path.exists());
    }
}
