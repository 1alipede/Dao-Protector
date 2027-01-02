//! Locks the webhook link for this Windows user, in the same way as .NET does it, so that both apps can read it. And the clipboard.
use crate::window::settings::Seal;
use windows::{core::PCWSTR, Win32::{Foundation::{LocalFree, HANDLE, HGLOBAL, HLOCAL, HWND}, Security::Cryptography::{CryptProtectData, CryptUnprotectData, CRYPTPROTECT_UI_FORBIDDEN, CRYPT_INTEGER_BLOB}, System::{DataExchange::{CloseClipboard, EmptyClipboard, GetClipboardData, OpenClipboard, SetClipboardData}, Memory::{GlobalAlloc, GlobalLock, GlobalSize, GlobalUnlock, GMEM_MOVEABLE}, Ole::CF_UNICODETEXT}}};

pub const SEAL: Seal = Seal { lock, open };
/// Copies what Windows gave, wipes its memory and gives it back.
unsafe fn take(out: CRYPT_INTEGER_BLOB) -> Vec<u8> { let all = std::slice::from_raw_parts_mut(out.pbData, out.cbData as usize); let b = all.to_vec(); all.fill(0); LocalFree(HLOCAL(out.pbData as *mut _)); b }
fn lock(b: &[u8]) -> Option<Vec<u8>> { let (from, mut out) = (CRYPT_INTEGER_BLOB { cbData: b.len() as u32, pbData: b.as_ptr() as *mut u8 }, CRYPT_INTEGER_BLOB::default()); unsafe { CryptProtectData(&from, PCWSTR::null(), None, None, None, CRYPTPROTECT_UI_FORBIDDEN, &mut out).ok()?; Some(take(out)) } }
fn open(b: &[u8]) -> Option<Vec<u8>> { let (from, mut out) = (CRYPT_INTEGER_BLOB { cbData: b.len() as u32, pbData: b.as_ptr() as *mut u8 }, CRYPT_INTEGER_BLOB::default()); unsafe { CryptUnprotectData(&from, None, None, None, None, CRYPTPROTECT_UI_FORBIDDEN, &mut out).ok()?; Some(take(out)) } }

/// False when another program holds the clipboard.
pub fn copy(h: HWND, text: &str) -> bool {
    let all: Vec<u16> = text.encode_utf16().chain([0]).collect();
    unsafe {
        if OpenClipboard(h).is_err() { return false; } let done = (|| { EmptyClipboard().ok()?; let m = GlobalAlloc(GMEM_MOVEABLE, all.len() * 2).ok()?; let p = GlobalLock(m) as *mut u16; if p.is_null() { return None; } p.copy_from_nonoverlapping(all.as_ptr(), all.len()); let _ = GlobalUnlock(m); SetClipboardData(CF_UNICODETEXT.0 as u32, HANDLE(m.0)).ok() })().is_some(); let _ = CloseClipboard(); done
    }
}
pub fn paste(h: HWND) -> Option<String> {
    unsafe { OpenClipboard(h).ok()?; let text = (|| { let m = HGLOBAL(GetClipboardData(CF_UNICODETEXT.0 as u32).ok()?.0); let p = GlobalLock(m) as *const u16; if p.is_null() { return None; } let all = std::slice::from_raw_parts(p, GlobalSize(m) / 2); let n = all.iter().position(|c| *c == 0).unwrap_or(all.len()); let s = String::from_utf16_lossy(&all[..n]); let _ = GlobalUnlock(m); Some(s) })(); let _ = CloseClipboard(); text }
}
#[cfg(test)]
mod tests { use super::*; #[test] fn locked() { let b = b"https://example.test/made-up"; let l = lock(b).unwrap(); assert!(!l.windows(7).any(|w| w == b"example")); assert_eq!(open(&l).as_deref(), Some(&b[..])); assert_eq!(open(b"nonsense"), None); } }
