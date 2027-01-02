//! One right-click in the game, so that Roblox does not close it for being idle, and presses on certain places. Then mouse and window go back.
use super::hwnd;
use std::{thread::sleep, time::Duration};
use windows::Win32::{Foundation::{BOOL, HWND, LPARAM, POINT, RECT, TRUE, WPARAM}, Graphics::{Dwm::{DwmGetWindowAttribute, DWMWA_EXTENDED_FRAME_BOUNDS}, Gdi::ClientToScreen}, System::{SystemInformation::GetTickCount, Threading::{AttachThreadInput, GetCurrentProcessId, GetCurrentThreadId}}, UI::{Input::KeyboardAndMouse::*, WindowsAndMessaging::*}};

fn rest(ms: u64) { sleep(Duration::from_millis(ms)); }
pub fn in_front() -> isize { unsafe { GetForegroundWindow().0 as isize } }
pub fn can_see(h: isize) -> bool { h != 0 && !unsafe { IsIconic(hwnd(h)) }.as_bool() }
/// When Windows last got a key or a move of the mouse.
fn mark() -> u32 { unsafe { let mut i = LASTINPUTINFO { cbSize: 8, dwTime: 0 }; if GetLastInputInfo(&mut i).as_bool() { i.dwTime } else { GetTickCount() } } }
fn still() -> u32 { unsafe { GetTickCount() }.wrapping_sub(mark()) }
fn down(key: u16) -> bool { unsafe { GetAsyncKeyState(key as i32) < 0 } }
fn cursor() -> Option<POINT> { let mut p = POINT::default(); unsafe { GetCursorPos(&mut p) }.ok().map(|_| p) }
fn over(h: isize, p: POINT) -> bool { unsafe { GetAncestor(WindowFromPoint(p), GA_ROOT) == hwnd(h) } }

/// Someone, or an auto clicker, uses the game right now.
pub fn playing(h: isize) -> bool { can_see(h) && in_front() == h && still() < 3000 && cursor().is_some_and(|p| over(h, p)) }
/// W, A, S or D is down in the game, without Ctrl, Alt or a Windows key.
pub fn walks(h: isize) -> bool { h != 0 && in_front() == h && ![0x11, 0x12, 0x5B, 0x5C].into_iter().any(down) && [0x57, 0x41, 0x53, 0x44].into_iter().any(down) }
/// Nobody types, drags or moves the mouse at this moment.
pub fn quiet() -> bool { ![1, 2, 4, 0x10, 0x11, 0x12, 0x5B, 0x5C].into_iter().any(down) && still() >= 2000 }

fn mouse(what: MOUSE_EVENT_FLAGS, dx: i32, dy: i32, data: i32) { let i = INPUT { r#type: INPUT_MOUSE, Anonymous: INPUT_0 { mi: MOUSEINPUT { dx, dy, mouseData: data as u32, dwFlags: what, time: 0, dwExtraInfo: 0 } } }; unsafe { SendInput(&[i], size_of::<INPUT>() as i32); } }
fn alt() { for up in [KEYBD_EVENT_FLAGS(0), KEYEVENTF_KEYUP] { let i = INPUT { r#type: INPUT_KEYBOARD, Anonymous: INPUT_0 { ki: KEYBDINPUT { wVk: VK_LMENU, wScan: 0x38, dwFlags: up, time: 0, dwExtraInfo: 0 } } }; unsafe { SendInput(&[i], size_of::<INPUT>() as i32); } if up.0 == 0 { rest(70); } } }
fn held() -> bool { let mut r = RECT::default(); unsafe { GetClipCursor(&mut r) }.is_ok() && r.right - r.left < 3 && r.bottom - r.top < 3 }
/// Alt holds the mouse at one point of the game. Then no press reaches a button, so Alt is pressed once more. False when it stays held.
pub fn loose(mut held: impl FnMut() -> bool, alt: impl FnOnce(), mut wait: impl FnMut(u64)) -> bool {
    // The game takes the mouse a moment after it came to the front.
    for _ in 0..6 { if held() { break; } wait(50); }
    if !held() { return true; }
    // It lets go at its next picture, or a good while later.
    alt(); for _ in 0..40 { if !held() { break; } wait(50); } !held()
}

fn front(h: isize) -> bool {
    for _ in 0..3 { unsafe {
        let now = GetForegroundWindow(); if now == hwnd(h) { return true; }
        // Windows lets only the program in front give its place away, so join it for a moment.
        let (me, other) = (GetCurrentThreadId(), if now.is_invalid() { 0 } else { GetWindowThreadProcessId(now, None) }); let joined = other != 0 && other != me && AttachThreadInput(me, other, true).as_bool();
        let _ = BringWindowToTop(hwnd(h)); let _ = SetForegroundWindow(hwnd(h)); if joined { let _ = AttachThreadInput(me, other, false); }
        for _ in 0..15 { if in_front() == h { return true; } rest(10); }
    } } false
}
/// Opens a minimized game and waits until it answers.
fn open(h: isize, large: bool) -> bool {
    unsafe {
        let _ = ShowWindowAsync(hwnd(h), if large { SW_RESTORE } else { SW_SHOWNOACTIVATE });
        for _ in 0..100 {
            rest(20); let mut r = RECT::default();
            if !can_see(h) || GetClientRect(hwnd(h), &mut r).is_err() || r.right <= 0 || r.bottom <= 0 || SendMessageTimeoutW(hwnd(h), WM_NULL, WPARAM(0), LPARAM(0), SMTO_ABORTIFHUNG, 500, None).0 == 0 { continue; }
            // Windows still moves it into its place for a moment.
            rest(250); return can_see(h);
        }
    } false
}
fn on_top(h: HWND) -> bool { unsafe { GetWindowLongW(h, GWL_EXSTYLE) as u32 & WS_EX_TOPMOST.0 != 0 } }
const STILL: SET_WINDOW_POS_FLAGS = SET_WINDOW_POS_FLAGS(0x4013);
/// A window of this program that stays on top would cover the buttons of the game, so it goes behind the game for a moment.
fn aside(game: isize) -> Vec<isize> {
    unsafe extern "system" fn each(h: HWND, with: LPARAM) -> BOOL { let all = &mut *(with.0 as *mut Vec<isize>); let mut of = 0; GetWindowThreadProcessId(h, Some(&mut of)); if of == GetCurrentProcessId() && IsWindowVisible(h).as_bool() && on_top(h) { all.push(h.0 as isize); } TRUE }
    let mut mine: Vec<isize> = vec![];
    unsafe { let _ = EnumWindows(Some(each), LPARAM(&mut mine as *mut _ as isize)); for h in &mine { let _ = SetWindowPos(hwnd(*h), hwnd(game), 0, 0, 0, 0, STILL); } }
    for _ in 0..30 { if !mine.iter().any(|h| on_top(hwnd(*h))) { break; } rest(10); } mine
}
/// Moves the mouse to this part of the game, 0 to 1 from the left and from the top. None when something else lies there.
fn go(h: isize, at: (f64, f64)) -> Option<POINT> {
    let mut f = RECT::default();
    // The window without its shadow, which is what the picture shows.
    unsafe { DwmGetWindowAttribute(hwnd(h), DWMWA_EXTENDED_FRAME_BOUNDS, &mut f as *mut _ as *mut _, 16) }.ok()?;
    let p = POINT { x: f.left + ((f.right - f.left) as f64 * at.0) as i32, y: f.top + ((f.bottom - f.top) as f64 * at.1) as i32 };
    for n in 0..2 {
        let _ = unsafe { SetCursorPos(p.x, p.y) };
        // Small real moves, so that Roblox sees the mouse on the button.
        mouse(MOUSEEVENTF_MOVE, 1, 0, 0); mouse(MOUSEEVENTF_MOVE, -1, 0, 0); rest(120);
        if !held() { break; } if n > 0 || in_front() != h || !loose(held, alt, rest) { return None; }
    }
    (in_front() == h && over(h, p)).then_some(p)
}
/// One click in the game that is in front. `at`: the left button there, None: the right button somewhere free.
fn once(h: isize, at: Option<(f64, f64)>, wanted: &dyn Fn() -> bool) -> bool {
    let (mut r, mut zero) = (RECT::default(), POINT::default()); if unsafe { GetClientRect(hwnd(h), &mut r) }.is_err() || !unsafe { ClientToScreen(hwnd(h), &mut zero) }.as_bool() { return false; }
    let ready = match at {
        Some(at) => go(h, at).is_some(),
        // Never click into anything else, such as a window that stays on top.
        None => [0.5, 0.38, 0.62, 0.3, 0.7].into_iter().any(|x| { let p = POINT { x: zero.x + (r.right as f64 * x) as i32, y: zero.y + (r.bottom as f64 * 0.6) as i32 }; let _ = unsafe { SetCursorPos(p.x, p.y) }; rest(40); in_front() == h && over(h, p) }),
    };
    if !ready || !wanted() { return false; }
    let left = (unsafe { GetSystemMetrics(SM_SWAPBUTTON) } != 0) != at.is_some();
    mouse(if left { MOUSEEVENTF_LEFTDOWN } else { MOUSEEVENTF_RIGHTDOWN }, 0, 0, 0); rest(60); mouse(if left { MOUSEEVENTF_LEFTUP } else { MOUSEEVENTF_RIGHTUP }, 0, 0, 0); rest(60); true
}

/// The right-click against the idle kick. A minimized game is opened for it and minimized again. False when it was not safe. `wanted` is asked again right before it.
pub fn click(h: isize, wanted: &dyn Fn() -> bool) -> bool { act(h, wanted, false, &|| true, |_| once(h, None, wanted)) }
/// The left button at one place of the game.
pub fn press(h: isize, at: (f64, f64), wanted: &dyn Fn() -> bool, pinned: &dyn Fn() -> bool) -> bool { act(h, wanted, true, pinned, |_| once(h, Some(at), wanted)) }

/// The hands for several presses. As soon as someone moves the mouse or types, they do nothing more.
pub struct Hands<'a> { h: isize, wanted: &'a dyn Fn() -> bool, mine: POINT, mark: u32 }
impl Hands<'_> {
    pub fn alone(&self) -> bool { (self.wanted)() && in_front() == self.h && cursor().is_some_and(|p| p == self.mine || held()) && mark() == self.mark }
    pub fn rest(&self, mut ms: u64) -> bool { while ms > 0 { if !self.alone() { return false; } let n = ms.min(50); rest(n); ms -= n; } self.alone() }
    // What this did itself is no sign of the user. Windows counts it a moment later.
    fn did(&mut self) { rest(40); self.mine = cursor().unwrap_or_default(); self.mark = mark(); }
    pub fn press(&mut self, at: (f64, f64)) -> bool { if !self.alone() { return false; } let done = once(self.h, Some(at), self.wanted); self.did(); done }
    pub fn turn(&mut self, at: (f64, f64), n: i32) -> bool { if !self.alone() || go(self.h, at).is_none() { return false; } for _ in 0..n.abs() { mouse(MOUSEEVENTF_WHEEL, 0, 0, 120 * n.signum()); rest(15); } self.did(); true }
}
/// Keeps the game in front for several presses.
pub fn stay(h: isize, wanted: &dyn Fn() -> bool, pinned: &dyn Fn() -> bool, work: impl FnOnce(&mut Hands) -> bool) -> bool { act(h, wanted, true, pinned, |_| { let mut hands = Hands { h, wanted, mine: cursor().unwrap_or_default(), mark: mark() }; work(&mut hands) }) }

/// Puts everything back, whatever happens in between.
struct Back<'a> { h: isize, before: isize, old: Option<POINT>, aside: Vec<isize>, opened: bool, pinned: &'a dyn Fn() -> bool }
impl Drop for Back<'_> {
    fn drop(&mut self) { unsafe {
        if let Some(p) = self.old { let _ = SetCursorPos(p.x, p.y); }
        if !self.aside.is_empty() && (self.pinned)() { for w in &self.aside { let _ = SetWindowPos(hwnd(*w), HWND_TOPMOST, 0, 0, 0, 0, STILL); } }
        // Nothing was in front: then the desktop, because the game must not stay there.
        if self.before == 0 { self.before = GetShellWindow().0 as isize; }
        let other = self.before != 0 && self.before != self.h; if other { front(self.before); }
        // Minimized, and the focus stays where it is.
        if self.opened { let _ = ShowWindowAsync(hwnd(self.h), SW_SHOWMINNOACTIVE); for _ in 0..50 { if !can_see(self.h) { break; } rest(20); } if other { front(self.before); } }
    } }
}
/// `exact`: it presses certain places, so nothing of this program may cover them.
fn act(h: isize, wanted: &dyn Fn() -> bool, exact: bool, pinned: &dyn Fn() -> bool, work: impl FnOnce(()) -> bool) -> bool {
    if h == 0 || !wanted() { return false; }
    let mut back = Back { h, before: in_front(), old: None, aside: vec![], opened: false, pinned };
    if !can_see(h) {
        let mut p = WINDOWPLACEMENT { length: 44, ..Default::default() }; let large = unsafe { GetWindowPlacement(hwnd(h), &mut p) }.is_ok() && p.flags.0 & WPF_RESTORETOMAXIMIZED.0 != 0;
        back.opened = true; let ready = open(h, large);
        // In front without help from here: the user opened it at the same moment, so it stays open.
        if !large && back.before != 0 && back.before != h && in_front() == h && still() < 1500 { back.opened = false; back.before = h; }
        if !ready || !wanted() { return false; }
    }
    if exact { back.aside = aside(h); }
    if !front(h) { return false; } let Some(old) = cursor() else { return false; }; back.old = Some(old);
    if !loose(held, alt, rest) || !wanted() { return false; }
    work(())
}
