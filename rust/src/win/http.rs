//! Sends one message over the internet with the means of Windows, always encrypted.
use crate::discord::{form, trouble, without_picture, Shot};
use std::ffi::c_void;
use windows::{core::{w, HSTRING, PCWSTR}, Win32::Networking::WinHttp::*};

pub struct Answer { /** 0: nobody answered. */ pub code: u32, pub text: String }
struct Handle(*mut c_void);
impl Drop for Handle { fn drop(&mut self) { if !self.0.is_null() { unsafe { let _ = WinHttpCloseHandle(self.0); } } } }

/// Waits for the answer.
pub fn send(method: &str, link: &str, kind: &str, data: &[u8]) -> Answer { ask(method, link, kind, data).unwrap_or(Answer { code: 0, text: String::new() }) }
fn ask(method: &str, link: &str, kind: &str, data: &[u8]) -> Option<Answer> {
    let (host, path) = link.strip_prefix("https://")?.split_once('/')?;
    unsafe {
        let s = Handle(WinHttpOpen(w!("DaoProtector/1.0"), WINHTTP_ACCESS_TYPE_AUTOMATIC_PROXY, PCWSTR::null(), PCWSTR::null(), 0)); if s.0.is_null() { return None; }
        WinHttpSetTimeouts(s.0, 15000, 15000, 30000, 30000).ok()?;
        let c = Handle(WinHttpConnect(s.0, &HSTRING::from(host), INTERNET_DEFAULT_HTTPS_PORT, 0)); if c.0.is_null() { return None; }
        let r = Handle(WinHttpOpenRequest(c.0, &HSTRING::from(method), &HSTRING::from(format!("/{path}")), PCWSTR::null(), PCWSTR::null(), std::ptr::null(), WINHTTP_FLAG_SECURE)); if r.0.is_null() { return None; }
        // The link is a secret, so it is never carried on to another address.
        WinHttpSetOption(Some(r.0), WINHTTP_OPTION_REDIRECT_POLICY, Some(&WINHTTP_OPTION_REDIRECT_POLICY_NEVER.to_ne_bytes())).ok()?;
        let head: Vec<u16> = format!("Content-Type: {kind}").encode_utf16().collect();
        WinHttpSendRequest(r.0, Some(&head), Some(data.as_ptr() as *const c_void), data.len() as u32, data.len() as u32, 0).ok()?; WinHttpReceiveResponse(r.0, std::ptr::null_mut()).ok()?;
        let (mut code, mut n) = (0u32, 4u32); WinHttpQueryHeaders(r.0, WINHTTP_QUERY_STATUS_CODE | WINHTTP_QUERY_FLAG_NUMBER, PCWSTR::null(), Some(&mut code as *mut _ as *mut c_void), &mut n, std::ptr::null_mut()).ok()?;
        let mut text = vec![]; let mut b = [0u8; 4096];
        loop { let mut got = 0; if WinHttpReadData(r.0, b.as_mut_ptr() as *mut c_void, b.len() as u32, &mut got).is_err() || got == 0 || text.len() > 1 << 20 { break; } text.extend_from_slice(&b[..got as usize]); }
        Some(Answer { code, text: String::from_utf8_lossy(&text).into_owned() })
    }
}
/// None when Discord took the message, otherwise what went wrong.
pub fn post(link: &str, body: &str, shot: Option<&Shot>) -> Option<String> {
    let code = match shot { None => send("POST", link, "application/json", body.as_bytes()).code, Some(s) => { let mark = "daoprotector7f3c9a51d2e84b06"; send("POST", link, &format!("multipart/form-data; boundary={mark}"), &form(body, s, mark)).code } };
    if shot.is_some() && without_picture(code) { return post(link, body, None); } trouble(code)
}
