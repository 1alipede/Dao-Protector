//! Puts the icon, the name, the version and the manifest into the program, so that Windows shows honestly what it is.
use std::{env, fs, path::Path, process::Command};
fn main() {
    println!("cargo:rerun-if-changed=assets/icon.ico"); println!("cargo:rerun-if-changed=build.rs");
    if env::var("CARGO_CFG_TARGET_OS").as_deref() != Ok("windows") || env::var("CARGO_CFG_TARGET_ENV").as_deref() != Ok("gnu") { return; }
    let (out, here) = (env::var("OUT_DIR").unwrap(), env::var("CARGO_MANIFEST_DIR").unwrap()); let v = env::var("CARGO_PKG_VERSION").unwrap();
    let manifest = r#"<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<assembly xmlns="urn:schemas-microsoft-com:asm.v1" manifestVersion="1.0"><trustInfo xmlns="urn:schemas-microsoft-com:asm.v3"><security><requestedPrivileges><requestedExecutionLevel level="asInvoker" uiAccess="false"/></requestedPrivileges></security></trustInfo>
<compatibility xmlns="urn:schemas-microsoft-com:compatibility.v1"><application><supportedOS Id="{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}"/></application></compatibility>
<application xmlns="urn:schemas-microsoft-com:asm.v3"><windowsSettings><dpiAwareness xmlns="http://schemas.microsoft.com/SMI/2016/WindowsSettings">PerMonitorV2</dpiAwareness></windowsSettings></application></assembly>"#;
    fs::write(Path::new(&out).join("app.manifest"), manifest).unwrap();
    let rc = format!("1 ICON \"{here}/assets/icon.ico\"\n1 24 \"{out}/app.manifest\"\n1 VERSIONINFO\nFILEVERSION {n},0\nPRODUCTVERSION {n},0\nBEGIN\nBLOCK \"StringFileInfo\"\nBEGIN\nBLOCK \"040904b0\"\nBEGIN\nVALUE \"FileDescription\", \"Dao Protector Lite (Rust)\"\nVALUE \"ProductName\", \"Dao Protector Lite\"\nVALUE \"FileVersion\", \"{v}\"\nVALUE \"ProductVersion\", \"{v} Rust\"\nVALUE \"OriginalFilename\", \"Dao Protector Lite.exe\"\nEND\nEND\nBLOCK \"VarFileInfo\"\nBEGIN\nVALUE \"Translation\", 0x409, 1200\nEND\nEND\n", n = v.replace('.', ","));
    let (file, res) = (format!("{out}/app.rc"), format!("{out}/app.res.o")); fs::write(&file, rc).unwrap();
    // The tool has another name on Windows. Without it only the version goes in, and the file has no icon of its own.
    let ok = ["x86_64-w64-mingw32-windres", "windres"].iter().any(|t| Command::new(t).args([&file, "-O", "coff", "-o", &res]).status().is_ok_and(|s| s.success()));
    if ok { println!("cargo:rustc-link-arg-bins={res}"); } else {
        fs::write(&res, object(&version_info(&v))).unwrap(); println!("cargo:rustc-link-arg-bins={res}"); println!("cargo:warning=windres was not found, so the file gets its version, but no icon");
    }
}

/// One block of a VERSIONINFO: its length, the length of its value, 1 for text, its name, the value and the blocks inside. Each part begins at a multiple of 4.
fn block(name: &str, value: &[u8], text: bool, inside: &[Vec<u8>]) -> Vec<u8> {
    let even = |b: &mut Vec<u8>| while b.len() % 4 != 0 { b.push(0); };
    let count = if text { value.len() / 2 } else { value.len() } as u16; let mut b = vec![0, 0]; b.extend(count.to_le_bytes()); b.extend((text as u16).to_le_bytes()); b.extend(wide(name)); even(&mut b); b.extend(value);
    for i in inside { even(&mut b); b.extend(i); } let all = b.len() as u16; b[..2].copy_from_slice(&all.to_le_bytes()); b
}
fn wide(s: &str) -> Vec<u8> { s.encode_utf16().chain([0]).flat_map(u16::to_le_bytes).collect() }

/// The same version and names as in the text for windres above.
fn version_info(v: &str) -> Vec<u8> {
    let n: Vec<u32> = v.split('.').map(|p| p.parse().unwrap()).collect(); let (high, low) = (n[0] << 16 | n[1], n[2] << 16);
    let fixed: Vec<u8> = [0xFEEF04BD, 0x10000, high, low, high, low, 0x3F, 0, 0x40004, 1, 0, 0, 0].into_iter().flat_map(u32::to_le_bytes).collect();
    let texts = [("FileDescription", "Dao Protector Lite (Rust)".to_string()), ("ProductName", "Dao Protector Lite".into()), ("FileVersion", v.into()), ("ProductVersion", format!("{v} Rust")), ("OriginalFilename", "Dao Protector Lite.exe".into())].map(|(k, t)| block(k, &wide(&t), true, &[]));
    let strings = block("StringFileInfo", &[], true, &[block("040904b0", &[], true, &texts)]); let language = block("VarFileInfo", &[], true, &[block("Translation", &[0x09, 0x04, 0xB0, 0x04], false, &[])]);
    block("VS_VERSION_INFO", &fixed, false, &[strings, language])
}

/// An object file with one section, .rsrc, that holds this one resource: type 16 (version), name 1, language 0x409.
fn object(data: &[u8]) -> Vec<u8> {
    let mut r: Vec<u8> = vec![]; for (id, to) in [(16u32, 0x8000_0018u32), (1, 0x8000_0030), (0x409, 0x48)] { r.extend([0; 12]); r.extend([0, 0, 1, 0]); r.extend(id.to_le_bytes()); r.extend(to.to_le_bytes()); }
    for n in [0x58, data.len() as u32, 0, 0] { r.extend(n.to_le_bytes()); } r.extend(data); while r.len() % 4 != 0 { r.push(0); }
    let (size, after) = (r.len() as u32, 60 + r.len() as u32); let mut o: Vec<u8> = vec![0x64, 0x86, 1, 0, 0, 0, 0, 0]; o.extend((after + 10).to_le_bytes()); o.extend(1u32.to_le_bytes()); o.extend([0; 4]);
    o.extend(b".rsrc\0\0\0"); for n in [0, 0, size, 60, after, 0, 1, 0x4030_0040] { o.extend(n.to_le_bytes()); } o.extend(r);
    // The place of the data is only known when the program is put together: the linker adds it here.
    o.extend(0x48u32.to_le_bytes()); o.extend(0u32.to_le_bytes()); o.extend(3u16.to_le_bytes());
    o.extend(b".rsrc\0\0\0"); o.extend(0u32.to_le_bytes()); o.extend([1, 0, 0, 0, 3, 0]); o.extend(4u32.to_le_bytes()); o
}
