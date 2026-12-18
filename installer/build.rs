use sha2::{Digest, Sha256};
use std::{env, fs, path::PathBuf};

fn main() {
    const ENGINE: &str = "../dist/찰칵 설치.exe";
    const ICON: &str = "../src/app.ico";
    for file in [ENGINE, ICON, "setup.manifest", "../LICENSE"] {
        println!("cargo:rerun-if-changed={file}");
    }
    let out = PathBuf::from(env::var_os("OUT_DIR").unwrap());
    let bytes = fs::read(ENGINE).expect("build the native engine with build.ps1 first");
    assert!(bytes.starts_with(b"MZ"), "expected a Windows setup image");
    // Copy and hash the same snapshot even if another native build finishes meanwhile.
    fs::write(out.join("engine.bin"), &bytes).expect("stage engine");
    fs::write(out.join("license.txt"), fs::read("../LICENSE").unwrap()).expect("stage GPL");
    println!("cargo:rustc-env=ENGINE_SHA256={:x}", Sha256::digest(&bytes));

    let version = env!("CARGO_PKG_VERSION");
    let pe_version = format!("{version}.0");
    tauri_winres::WindowsResource::new()
        .set_icon(ICON)
        .set_manifest_file("setup.manifest")
        .set("ProductName", "Chalkak (찰칵)")
        .set("CompanyName", "shrimpdev")
        .set("FileDescription", "Chalkak Setup (찰칵 설치)")
        .set(
            "LegalCopyright",
            "Copyright © 2026 shrimpdev. GPL-3.0-only.",
        )
        .set(
            "OriginalFilename",
            &format!("Chalkak_{version}_x64-setup.exe"),
        )
        .set("ProductVersion", &pe_version)
        .set("FileVersion", &pe_version)
        .compile()
        .expect("embed setup resources");
}
