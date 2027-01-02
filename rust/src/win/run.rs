//! Opens the window and runs it until the user closes it. Nothing here runs while nothing happens: the program sleeps in Windows until a message, a timer that is needed, or the next picture of something that glides.
use super::{gfx, layer, secret, window::{After, Win, BAR, HIGH, W}};
use crate::{contract::{Macros, Watcher}, rules::Time, window::{brain::Brain, keys::{self, Key}, settings::Settings}};
use std::{cell::RefCell, panic::{catch_unwind, AssertUnwindSafe}, path::Path, sync::{atomic::Ordering, Arc, OnceLock}, time::Instant};
use windows::{core::{w, PCWSTR}, Win32::{Foundation::*, Graphics::{Dwm::DwmFlush, Gdi::{BeginPaint, EndPaint, PAINTSTRUCT}}, System::{LibraryLoader::GetModuleHandleW, SystemInformation::GetLocalTime, Threading::{CreateEventW, SetEvent, INFINITE}}, UI::{Controls::WM_MOUSELEAVE, HiDpi::{SetProcessDpiAwarenessContext, DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2}, Input::KeyboardAndMouse::*, WindowsAndMessaging::*}}};

/// If the window stays on top now. Before a click in the game it has to go behind it for a moment.
pub fn pinned() -> bool { super::window::PINNED.load(Ordering::Relaxed) }

/// Local wall clock time in milliseconds since 1970-01-01.
pub fn local_time() -> Time {
    let t = unsafe { GetLocalTime() }; let (y, m, d) = (t.wYear as i64 - (t.wMonth <= 2) as i64, t.wMonth as i64, t.wDay as i64); let era = y.div_euclid(400); let yoe = y - era * 400; let doy = (153 * (m + if m > 2 { -3 } else { 9 }) + 2) / 5 + d - 1; let days = era * 146_097 + yoe * 365 + yoe / 4 - yoe / 100 + doy - 719_468;
    ((days * 24 + t.wHour as i64) * 60 + t.wMinute as i64) * 60_000 + t.wSecond as i64 * 1000 + t.wMilliseconds as i64
}

static BELL: OnceLock<isize> = OnceLock::new();
/// False when another copy already runs, also the app in C#: that one is asked to come to the front. Call it before anything else is started. `run` asks too.
pub fn first() -> bool { first_of(w!("Local\\Dao Protector")) }
fn first_of(name: PCWSTR) -> bool {
    if BELL.get().is_some() { return true; }
    unsafe {
        // Without the right to it, the other copy runs as an administrator.
        let Ok(bell) = CreateEventW(None, false, false, name) else { return false; }; if GetLastError() != ERROR_ALREADY_EXISTS { return BELL.set(bell.0 as isize).is_ok(); }
        let _ = AllowSetForegroundWindow(ASFW_ANY); let _ = SetEvent(bell); let _ = CloseHandle(bell); false
    }
}

const TICK: usize = 1;
thread_local! { static WIN: RefCell<Option<Win>> = const { RefCell::new(None) }; static TIMER: std::cell::Cell<Option<(u32, bool)>> = const { std::cell::Cell::new(None) }; }
/// Does something with the window. Nothing while it is in the middle of something else: Windows sometimes calls from inside of a call. An error that nobody expected stops the macros and is said, and the watch goes on.
fn with<T: Default>(h: HWND, f: impl FnOnce(&mut Win) -> T) -> Option<T> {
    WIN.with(|w| { let Ok(mut w) = w.try_borrow_mut() else { return None; }; let w = w.as_mut()?; let done = catch_unwind(AssertUnwindSafe(|| f(w))).unwrap_or_else(|e| { let why = e.downcast_ref::<String>().cloned().or_else(|| e.downcast_ref::<&str>().map(|s| s.to_string())).unwrap_or_else(|| "an error".into()); let _ = catch_unwind(AssertUnwindSafe(|| w.fail(&why))); T::default() }); plan(h, w); Some(done) })
}
/// The one timer: as often as something moves, once a second for changing words, or not at all.
fn plan(h: HWND, w: &Win) {
    let want = w.sleep(); let moves = want.is_some_and(|m| m < 250);
    match want { None => if TIMER.take().is_some() { let _ = unsafe { KillTimer(h, TICK) }; }, Some(ms) => {
        // A beat goes on by itself. A single look is asked for anew each time.
        if moves && TIMER.get() == Some((ms, true)) { return; } TIMER.set(Some((ms, moves)));
        // Windows may put it together with other timers, so that the processor wakes up less often.
        unsafe { SetCoalescableTimer(h, TICK, ms, None, if moves { 0 } else { 60 }); }
    } }
}
fn after(h: HWND, a: After) {
    unsafe {
        match a {
            After::Drag => { let _ = ReleaseCapture(); SendMessageW(h, WM_NCLBUTTONDOWN, WPARAM(HTCAPTION as usize), LPARAM(0)); } After::Minimize => { let _ = ShowWindow(h, SW_MINIMIZE); } After::Close => { let _ = PostMessageW(h, WM_CLOSE, WPARAM(0), LPARAM(0)); }
            After::Menu => {
                let Some(Some((copy, any))) = with(h, |w| w.menu()) else { return; }; let Ok(m) = CreatePopupMenu() else { return; }; let can = |on: bool| if on { MF_STRING } else { MF_STRING | MF_GRAYED };
                for (n, on, s) in [(1, any, w!("Undo")), (0, true, w!("")), (2, copy, w!("Cut")), (3, copy, w!("Copy")), (4, secret::paste(h).is_some(), w!("Paste")), (5, any, w!("Delete")), (0, true, w!("")), (6, any, w!("Select All"))] { let _ = AppendMenuW(m, if n == 0 { MF_SEPARATOR } else { can(on) }, n, s); }
                let mut p = POINT::default(); let _ = GetCursorPos(&mut p); let n = TrackPopupMenu(m, TPM_RETURNCMD | TPM_RIGHTBUTTON, p.x, p.y, 0, h, None).0; let _ = DestroyMenu(m); if n > 0 { with(h, |w| w.command(n)); }
            } After::Nothing => {}
        }
    }
}
fn held(k: VIRTUAL_KEY) -> bool { unsafe { GetKeyState(k.0 as i32) < 0 } }
fn key(w: WPARAM) -> Key { w.0 as u32 & 0xffff | if held(VK_SHIFT) { keys::SHIFT } else { 0 } | if held(VK_CONTROL) { keys::CONTROL } else { 0 } | if held(VK_MENU) { keys::ALT } else { 0 } }
fn place(l: LPARAM) -> (i32, i32) { (l.0 as i16 as i32, (l.0 >> 16) as i16 as i32) }

unsafe extern "system" fn handle(h: HWND, m: u32, wp: WPARAM, lp: LPARAM) -> LRESULT {
    let done = LRESULT(0); let (x, y) = place(lp);
    match m {
        WM_ERASEBKGND => return LRESULT(1),
        WM_PAINT => { let mut p = PAINTSTRUCT::default(); BeginPaint(h, &mut p); let _ = EndPaint(h, &p); with(h, |w| w.show_all()); return done; }
        WM_TIMER => { match wp.0 { TICK => { if TIMER.get().is_some_and(|t| !t.1) { let _ = KillTimer(h, TICK); } with(h, |w| w.frame()); } layer::COME => { with(h, |w| { let (t, still) = (w.b.t, w.b.still()); w.bubble.come(t, still); w.glide(); }); } layer::LEAVE => { with(h, |w| w.bubble.hide()); } _ => {} } return done; }
        WM_MOUSEMOVE => { let _ = TrackMouseEvent(&mut TRACKMOUSEEVENT { cbSize: size_of::<TRACKMOUSEEVENT>() as u32, dwFlags: TME_LEAVE, hwndTrack: h, dwHoverTime: 0 }); with(h, |w| w.mouse_move(x, y, wp.0 & 1 != 0)); return done; }
        WM_MOUSELEAVE => { with(h, |w| w.mouse_move(-1, -1, false)); return done; }
        WM_LBUTTONDOWN | WM_LBUTTONDBLCLK => { let a = with(h, |w| Act(w.mouse_down(x, y, wp.0 & 4 != 0, m == WM_LBUTTONDBLCLK))).unwrap_or_default(); if a.0 == After::Nothing { SetCapture(h); } after(h, a.0); return done; }
        WM_LBUTTONUP => { let a = with(h, |w| Act(w.mouse_up(x, y))).unwrap_or_default(); let _ = ReleaseCapture(); after(h, a.0); return done; } WM_RBUTTONUP => { let a = with(h, |w| Act(w.mouse_right(x, y))).unwrap_or_default(); after(h, a.0); return done; }
        WM_MOUSEWHEEL => { with(h, |w| w.mouse_wheel((wp.0 >> 16) as i16 as i32)); return done; }
        WM_KEYDOWN | WM_SYSKEYDOWN => { let (used, a) = with(h, |w| { let (u, a) = w.key(key(wp), lp.0 >> 30 & 1 == 1); (u, Act(a)) }).unwrap_or_default(); after(h, a.0); if used { return done; } }
        // Letting go of Alt would open the menu of the window.
        WM_SYSKEYUP if wp.0 as u16 == VK_MENU.0 || wp.0 as u16 == VK_F10.0 => return done, WM_SYSCHAR if wp.0 != 32 => return done,
        WM_CHAR => { thread_local! { static HALF: std::cell::Cell<u16> = const { std::cell::Cell::new(0) }; } let c = wp.0 as u16; if (0xD800..0xDC00).contains(&c) { HALF.set(c); return done; } let all = [HALF.take(), c]; for c in char::decode_utf16(all.into_iter().filter(|c| *c != 0)).flatten() { with(h, |w| w.letter(c)); } return done; }
        WM_HOTKEY => { with(h, |w| w.hotkey(wp.0 as i32)); return done; }
        WM_ACTIVATE => { let on = wp.0 & 0xffff != 0; with(h, |w| w.activate(on)); } WM_SIZE => { with(h, |w| w.refresh()); }
        WM_SETCURSOR if lp.0 as u16 as u32 == HTCLIENT => { let hand = with(h, |w| w.cursor()).unwrap_or(0); let _ = SetCursor(LoadCursorW(None, match hand { 1 => IDC_HAND, 2 => IDC_HELP, 3 => IDC_IBEAM, _ => IDC_ARROW }).unwrap_or_default()); return LRESULT(1); }
        WM_DPICHANGED => { let r = *(lp.0 as *const RECT); with(h, |w| w.rescale(wp.0 as u32 & 0xffff, r.left, r.top)); return done; } WM_DISPLAYCHANGE | WM_SETTINGCHANGE => { with(h, |w| w.refresh()); }
        layer::ANSWER => { for (wrong, to) in layer::answers() { with(h, |w| w.tested(&wrong, &to)); } return done; }
        WM_CLOSE => { end(h); let _ = DestroyWindow(h); return done; } WM_ENDSESSION if wp.0 != 0 => { end(h); return done; } WM_DESTROY => { end(h); PostQuitMessage(0); return done; } _ => {}
    }
    DefWindowProcW(h, m, wp, lp)
}
/// What is still to do once the window is free again.
#[derive(Default)] struct Act(After);
/// Only once, however the window ends. Nobody has to look at a window that does not answer, so it is gone first.
fn end(h: HWND) { let Some(mut w) = WIN.with(|w| w.try_borrow_mut().ok().and_then(|mut w| w.take())) else { return; }; unsafe { let _ = KillTimer(h, TICK); let _ = ShowWindow(h, SW_HIDE); } w.finish(); }

/// Opens the window and stays until it is closed. Everything is saved in `folder`, next to the program. When another copy already runs, that one comes to the front and this ends at once.
pub fn run(watcher: Arc<dyn Watcher>, macros: Arc<dyn Macros>, folder: &Path) -> Result<(), String> {
    if !first() { return Ok(()); } open(watcher, macros, folder, None, |_| {})
}
/// The same for tests and measures: without asking for another copy, at this scale. `ready`: gets the window once it is there.
pub fn open(watcher: Arc<dyn Watcher>, macros: Arc<dyn Macros>, folder: &Path, scale: Option<f32>, ready: impl FnOnce(isize)) -> Result<(), String> {
    unsafe {
        // Real points on every screen. Before the first window.
        let _ = SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2); gfx::start()?;
        let i: HINSTANCE = GetModuleHandleW(None).map_err(super::say)?.into(); let name = w!("DaoProtectorLite");
        RegisterClassW(&WNDCLASSW { style: CS_DROPSHADOW | CS_DBLCLKS, lpfnWndProc: Some(handle), hInstance: i, lpszClassName: name, ..Default::default() });
        let b = Brain::new(watcher, macros, Settings::load(&folder.join("settings.txt"), secret::SEAL)); let (wide, high) = if b.mini { BAR } else { (W, HIGH) };
        let h = CreateWindowExW(WS_EX_APPWINDOW, name, w!("Dao Protector Lite"), WS_POPUP | WS_MINIMIZEBOX | WS_SYSMENU, 0, 0, wide, high, None, None, i, None).map_err(super::say)?;
        let from = Instant::now(); let mut w = Win::new(b, Box::new(move || (from.elapsed().as_secs_f64(), local_time())), scale); w.attach(h); w.active = false; w.refresh(); WIN.set(Some(w)); let _ = ShowWindow(h, SW_SHOW); let _ = SetForegroundWindow(h); with(h, |w| w.refresh()); ready(h.0 as isize);
        // Another copy rings when it is started.
        let bell: Vec<HANDLE> = BELL.get().map(|b| HANDLE(*b as *mut _)).into_iter().collect(); let mut m = MSG::default();
        loop {
            while PeekMessageW(&mut m, None, 0, 0, PM_REMOVE).as_bool() { if m.message == WM_QUIT { return Ok(()); } let _ = TranslateMessage(&m); DispatchMessageW(&m); }
            let glides = WIN.with(|w| w.try_borrow().is_ok_and(|w| w.as_ref().is_some_and(|w| w.gliding())));
            if glides { with(h, |w| w.glide()); let t = Instant::now(); if DwmFlush().is_err() || t.elapsed().as_millis() < 3 { std::thread::sleep(std::time::Duration::from_millis(10)); } continue; }
            if MsgWaitForMultipleObjectsEx((!bell.is_empty()).then_some(&bell), INFINITE, QS_ALLINPUT, MWMO_INPUTAVAILABLE) == WAIT_OBJECT_0 && !bell.is_empty() { if IsIconic(h).as_bool() { let _ = ShowWindow(h, SW_RESTORE); } let _ = SetForegroundWindow(h); }
        }
    }
}

/// For the measure: brings the window into a state, from another thread. back: it is not in front. hidden: it is minimized. Otherwise it is in front.
pub fn test_state(h: isize, what: &str, macros: &dyn Fn()) { let h = super::hwnd(h); unsafe { match what { "hidden" => { let _ = ShowWindowAsync(h, SW_MINIMIZE); } "macro" => { macros(); let _ = PostMessageW(h, WM_SIZE, WPARAM(0), LPARAM(0)); let _ = PostMessageW(h, WM_ACTIVATE, WPARAM(1), LPARAM(0)); } "back" => { let _ = PostMessageW(h, WM_ACTIVATE, WPARAM(0), LPARAM(0)); } "covered" => { let _ = PostMessageW(h, WM_ACTIVATE, WPARAM(0), LPARAM(0)); std::thread::spawn(|| { let _ = CreateWindowExW(WS_EX_TOPMOST | WS_EX_NOACTIVATE, windows::core::w!("EDIT"), None, WS_POPUP | WS_VISIBLE, 0, 0, 4000, 4000, None, None, None, None); let mut m = MSG::default(); while GetMessageW(&mut m, None, 0, 0).as_bool() { DispatchMessageW(&m); } }); } _ => { let _ = PostMessageW(h, WM_ACTIVATE, WPARAM(1), LPARAM(0)); } } } }
/// The processor time of this program in seconds, and how many scenes, looks and copies to the screen the window made.
pub fn used() -> (f64, [u32; 3]) {
    use windows::Win32::System::Threading::{GetCurrentProcess, GetProcessTimes}; let mut t = [FILETIME::default(); 4]; let [a, b, k, u] = &mut t; let _ = unsafe { GetProcessTimes(GetCurrentProcess(), a, b, k, u) }; let s = |f: &FILETIME| ((f.dwHighDateTime as u64) << 32 | f.dwLowDateTime as u64) as f64 / 1e7;
    let n = |i: usize| super::window::COUNT[i].load(Ordering::Relaxed); (s(k) + s(u), [n(0), n(1), n(2)])
}
/// For the example: a click of the left button at this place of the window, from another thread. It is a message to this window, not a real mouse.
pub fn test_click(h: isize, x: i32, y: i32) { let (h, at) = (super::hwnd(h), LPARAM((y << 16 | x & 0xffff) as isize)); unsafe { let _ = PostMessageW(h, WM_MOUSEMOVE, WPARAM(0), at); let _ = PostMessageW(h, WM_LBUTTONDOWN, WPARAM(1), at); let _ = PostMessageW(h, WM_LBUTTONUP, WPARAM(0), at); } }

/// The program could not open its window.
pub fn sorry(why: &str) { let _ = unsafe { MessageBoxW(None, &windows::core::HSTRING::from(why), w!("Dao Protector Lite"), MB_OK | MB_ICONWARNING) }; }
