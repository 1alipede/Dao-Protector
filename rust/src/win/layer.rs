//! What the window needs from Windows to be seen: its picture on the screen, a picture that lies over it for a moment, and the bubbles that explain.
use super::{gfx::{rc, Pic, Shape}, ink::{font, ink, say_top}};
use crate::{picture::Rect, window::color::{mix, Color}};
use std::{cell::Cell, ffi::c_void};
use windows::{core::{w, HSTRING}, Win32::{Foundation::*, Graphics::{Dwm::*, Gdi::*}, System::LibraryLoader::GetModuleHandleW, UI::{Shell::ShellExecuteW, WindowsAndMessaging::*}}};

fn head(w: i32, h: i32) -> BITMAPINFO { BITMAPINFO { bmiHeader: BITMAPINFOHEADER { biSize: 40, biWidth: w, biHeight: -h, biPlanes: 1, biBitCount: 32, ..Default::default() }, ..Default::default() } }
thread_local! { static CARET: Cell<Option<i32>> = const { Cell::new(None) }; }
/// Copies these parts of the picture to the window. `caret`: where the line of the keyboard blinks, x, y and how high. Windows makes it blink, so nothing here has to run for it.
pub fn show(h: HWND, p: &Pic, parts: &[Rect], caret: Option<(i32, i32, i32)>) {
    unsafe {
        let had = CARET.get().is_some(); if had { let _ = HideCaret(h); } let dc = GetDC(h); for r in parts { let r = r.within(p.rect()); if r.w > 0 && r.h > 0 { p.dots(|d| SetDIBitsToDevice(dc, r.x, r.y, r.w as u32, r.h as u32, r.x, 0, 0, r.h as u32, d[(r.y * p.w) as usize..].as_ptr() as *const c_void, &head(p.w, r.h), DIB_RGB_COLORS)); } } ReleaseDC(h, dc);
        if let Some((x, y, high)) = caret { if CARET.get() != Some(high) { let _ = CreateCaret(h, HBITMAP::default(), 1, high); CARET.set(Some(high)); let _ = SetCaretPos(x, y); let _ = ShowCaret(h); } else { let _ = SetCaretPos(x, y); let _ = ShowCaret(h); } } else if had { no_caret(); }
    }
}
pub fn no_caret() { if CARET.take().is_some() { let _ = unsafe { DestroyCaret() }; } }
pub fn bounds(h: HWND) -> RECT { let mut r = RECT::default(); let _ = unsafe { GetWindowRect(h, &mut r) }; r }
/// The screen without the taskbar.
pub fn work_area(h: HWND) -> RECT { let mut i = MONITORINFO { cbSize: size_of::<MONITORINFO>() as u32, ..Default::default() }; unsafe { let _ = GetMonitorInfoW(MonitorFromWindow(h, MONITOR_DEFAULTTONEAREST), &mut i); } if i.rcWork.right > i.rcWork.left { i.rcWork } else { RECT { left: 0, top: 0, right: 1920, bottom: 1040 } } }
/// Round corners on Windows 11, and the color of the thin line around the window. None: the usual one. An older Windows does not know this.
pub fn edge(h: HWND, c: Option<Color>) { if h.is_invalid() { return; } let (round, line) = (2i32, c.map_or(u32::MAX, |c| (c.b() << 16 | c.g() << 8 | c.r()) as u32)); unsafe { let _ = DwmSetWindowAttribute(h, DWMWA_WINDOW_CORNER_PREFERENCE, &round as *const _ as *const c_void, 4); let _ = DwmSetWindowAttribute(h, DWMWA_BORDER_COLOR, &line as *const _ as *const c_void, 4); } }
/// How much of the window can be seen, up to 255. Then it is an ordinary window again.
pub fn see_through(h: HWND, alpha: u8) { unsafe { let s = GetWindowLongW(h, GWL_EXSTYLE); let l = WS_EX_LAYERED.0 as i32; if alpha < 255 { if s & l == 0 { SetWindowLongW(h, GWL_EXSTYLE, s | l); } let _ = SetLayeredWindowAttributes(h, COLORREF(0), alpha, LWA_ALPHA); } else if s & l != 0 { let _ = SetLayeredWindowAttributes(h, COLORREF(0), 255, LWA_ALPHA); SetWindowLongW(h, GWL_EXSTYLE, s & !l); } } }
/// False when no browser could be opened.
pub fn browse(url: &str) -> bool { unsafe { ShellExecuteW(None, w!("open"), &HSTRING::from(url), None, None, SW_SHOWNORMAL) }.0 as isize > 32 }
/// Brings the answer of a test back to the thread of the window.
pub const ANSWER: u32 = WM_APP + 2;
static ANSWERS: std::sync::Mutex<Vec<(String, String)>> = std::sync::Mutex::new(vec![]);
/// `to`: the link that was tested.
pub fn answer(h: isize, wrong: String, to: String) { ANSWERS.lock().unwrap_or_else(|e| e.into_inner()).push((wrong, to)); if h != 0 { let _ = unsafe { PostMessageW(super::hwnd(h), ANSWER, WPARAM(0), LPARAM(0)) }; } }
pub fn answers() -> Vec<(String, String)> { std::mem::take(&mut *ANSWERS.lock().unwrap_or_else(|e| e.into_inner())) }

/// A window of its own without any part: it only shows one picture, and the mouse and the focus go through it.
struct Sheet(HWND);
impl Sheet {
    fn new(owner: HWND, top: bool) -> Sheet {
        unsafe extern "system" fn plain(h: HWND, m: u32, w: WPARAM, l: LPARAM) -> LRESULT { if m == WM_NCHITTEST { return LRESULT(HTTRANSPARENT as isize); } DefWindowProcW(h, m, w, l) }
        unsafe { let i: HINSTANCE = GetModuleHandleW(None).unwrap_or_default().into(); let name = w!("DaoProtectorSheet"); RegisterClassW(&WNDCLASSW { lpfnWndProc: Some(plain), hInstance: i, lpszClassName: name, ..Default::default() }); let ex = WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | if top { WS_EX_TOPMOST } else { WS_EX_LAYERED }; Sheet(CreateWindowExW(ex, name, w!(""), WS_POPUP, 0, 0, 1, 1, owner, None, i, None).unwrap_or_default()) }
    }
    /// Shows a part of the picture there. Windows itself mixes it with what is below.
    fn show(&self, p: &Pic, part: Rect, x: i32, y: i32, alpha: u8) {
        unsafe {
            if self.0.is_invalid() { return; } let (w, h) = (part.w.max(1), part.h.max(1)); let dc = CreateCompatibleDC(None); let mut mem: *mut c_void = std::ptr::null_mut(); let Ok(bits) = CreateDIBSection(dc, &head(w, h), DIB_RGB_COLORS, &mut mem, None, 0) else { let _ = DeleteDC(dc); return; }; let was = SelectObject(dc, bits); let to = std::slice::from_raw_parts_mut(mem as *mut u32, (w * h) as usize);
            p.dots(|d| for row in 0..h.min(p.h - part.y) { let n = w.min(p.w - part.x).max(0) as usize; let (a, b) = ((row * w) as usize, ((part.y + row) * p.w + part.x) as usize); to[a..a + n].copy_from_slice(&d[b..b + n]); });
            let _ = UpdateLayeredWindow(self.0, None, Some(&POINT { x, y }), Some(&SIZE { cx: w, cy: h }), dc, Some(&POINT::default()), COLORREF(0), Some(&BLENDFUNCTION { BlendOp: 0, BlendFlags: 0, SourceConstantAlpha: alpha, AlphaFormat: 1 }), ULW_ALPHA); SelectObject(dc, was); let _ = DeleteObject(bits); let _ = DeleteDC(dc); if !IsWindowVisible(self.0).as_bool() { let _ = ShowWindow(self.0, SW_SHOWNOACTIVATE); }
        }
    }
}
impl Drop for Sheet { fn drop(&mut self) { if !self.0.is_invalid() { let _ = unsafe { DestroyWindow(self.0) }; } } }
/// A picture of the window that lies over it while it changes its shape.
pub struct Veil(Sheet);
impl Veil { pub fn new(owner: HWND, top: bool) -> Veil { Veil(Sheet::new(owner, top)) } pub fn show(&self, p: &Pic, part: Rect, at: RECT, alpha: u8) { self.0.show(p, part, at.left, at.top, alpha); } }

/// The words that show when the mouse rests on a part. For a small "i" they have the name of the function on top, and come faster.
#[derive(Default)] pub struct Bubble { what: (String, String), owner: HWND, k: f32, sheet: Option<(Sheet, Pic, POINT)>, /** Since when it is there. */ since: Option<f64>, }
/// The timers of the window for it: when it comes, and when it goes by itself.
pub const COME: usize = 2; pub const LEAVE: usize = 3;
impl Bubble {
    /// The mouse is on something else now.
    pub fn over(&mut self, owner: HWND, title: String, text: String, quick: bool, k: f32) {
        let was = self.sheet.is_some(); self.hide(); self.owner = owner; self.k = k; self.what = (title, text); if self.what.1.is_empty() || owner.is_invalid() { return; } unsafe { SetTimer(owner, COME, match (quick, was) { (true, true) => 60, (true, false) => 120, (false, true) => 100, _ => 500 }, None); }
    }
    pub fn hide(&mut self) { if self.owner.is_invalid() { return; } unsafe { let _ = KillTimer(self.owner, COME); let _ = KillTimer(self.owner, LEAVE); } self.sheet = None; self.since = None; }
    /// The time to come is there.
    pub fn come(&mut self, t: f64, still: bool) {
        unsafe { let _ = KillTimer(self.owner, COME); SetTimer(self.owner, LEAVE, 25000, None); } let p = Self::picture(&self.what.0, &self.what.1, self.k); let (mut at, room) = (POINT::default(), work_area(self.owner)); let _ = unsafe { GetCursorPos(&mut at) }; let low = at.y + (21.0 * self.k) as i32; at.y = if low + p.h > room.bottom { (at.y - p.h - 4).max(room.top) } else { low }; at.x = at.x.min(room.right - p.w).max(room.left);
        let s = Sheet::new(self.owner, true); s.show(&p, p.rect(), at.x, at.y, if still { 255 } else { 1 }); self.since = (!still).then_some(t); self.sheet = Some((s, p, at));
    }
    pub fn gliding(&self) -> bool { self.since.is_some() && self.sheet.is_some() }
    pub fn step(&mut self, t: f64) { let Some(since) = self.since else { return; }; let way = ((t - since) / 0.15).clamp(0.0, 1.0); if let Some((s, p, at)) = &self.sheet { s.show(p, p.rect(), at.x, at.y, (255.0 * way) as u8); } if way >= 1.0 { self.since = None; } }
    /// How it looks.
    pub fn picture(title: &str, text: &str, k: f32) -> Pic {
        let i = ink(); let named = !title.is_empty(); let left = if named { 12.0 } else { 8.0 } * k; let most = 300.0 * k; let f = font(13.0 * k, false); let head = if named { font(14.0 * k, false).high() + 6.0 * k } else { 0.0 }; let from = if named { 10.0 } else { 5.0 } * k + head; let rows: Vec<(&str, (f32, f32))> = text.split('\n').map(|s| (s, f.measure(s, most, Shape::Rows))).collect();
        let wide = rows.iter().map(|r| r.1.0).fold(if named { font(14.0 * k, false).wide(title) } else { 0.0 }, f32::max); let gap = if named { 6.0 } else { 1.0 } * k; let high = from + rows.iter().map(|r| r.1.1).sum::<f32>() + gap * (rows.len() - 1) as f32;
        let p = Pic::new((wide + 2.0 * left + k).ceil() as i32, (high + if named { 11.0 } else { 5.0 } * k).ceil() as i32); let g = p.graphics(); g.clear(i.panel); g.smooth(); if named { say_top(&g, title, 14.0 * k, i.text, left, 10.0 * k, 0.0); }
        let mut y = from; for (s, z) in rows { g.text_in(s, &f, if named { mix(i.dim, i.text, 0.7) } else { i.text }, rc(left, y, most + k, z.1 + k), Shape::Rows); y += z.1 + gap; } g.sharp(); g.draw_rect(&super::gfx::Pen::new(mix(i.line, i.dim, 0.35), 1.0), rc(0.0, 0.0, p.w as f32 - 1.0, p.h as f32 - 1.0)); g.flush(); drop(g); p
    }
}
