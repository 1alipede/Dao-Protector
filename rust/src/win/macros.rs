//! The real keyboard, mouse, window and files for the macros. It sends normal key presses, moves and clicks, only to the window in front, and hears the user only during a recording.
use crate::macros::{lock, safely, shelf::Ways, stage::{Area, Ears, Heard, Listener, Stage}, track::{Act, Do}, Macro};
use std::{any::Any, cmp::Ordering, fs::{File, OpenOptions}, io, os::windows::{ffi::OsStrExt, fs::OpenOptionsExt}, path::{Path, PathBuf}, sync::{atomic::{AtomicBool, Ordering::SeqCst}, Arc, Mutex}, thread, time::{Duration, Instant}};
use windows::{core::{w, HSTRING, PCWSTR, PWSTR}, Win32::{
    Foundation::{CloseHandle, BOOL, HWND, LPARAM, POINT, RECT},
    Graphics::Gdi::ClientToScreen,
    Media::{timeBeginPeriod, timeEndPeriod},
    Storage::FileSystem::{MoveFileExW, MOVE_FILE_FLAGS},
    System::{Com::{CoInitializeEx, CoUninitialize, COINIT_APARTMENTTHREADED}, SystemInformation::GetTickCount, Threading::*},
    UI::{Input::{KeyboardAndMouse::*, *}, Shell::*, WindowsAndMessaging::*},
}};

impl Macro {
    /// `process`: the name of the game's program, without ".exe". `folder`: where the macros are saved, usually `folder()`. Call `finish` before the app ends.
    pub fn new(process: &str, folder: PathBuf) -> Macro {
        let m = Macro::with(Arc::new(Desktop::new(process)), Box::new(|| Box::new(RawListener::default())), Arc::new(Files), folder);
        m.stop_on_crash(); m
    }
}
/// The folder "macros" beside the app, as in the C# app.
pub fn folder() -> PathBuf { std::env::current_exe().ok().and_then(|p| p.parent().map(Path::to_path_buf)).unwrap_or_default().join("macros") }

// ------------------------------------------------------------ while something plays or records
/// Windows 11 slows programs in the background down, and this one always is while the game is played. Only for as long as there is work: an idle app may be slowed down as much as Windows likes.
struct Awake { exact: bool }
static AWAKE: Mutex<u32> = Mutex::new(0);
impl Awake {
    fn new(exact: bool) -> Self {
        let mut n = lock(&AWAKE); *n += 1; if *n == 1 { throttle(PROCESS_POWER_THROTTLING_EXECUTION_SPEED | PROCESS_POWER_THROTTLING_IGNORE_TIMER_RESOLUTION); }
        // Waits of 1 ms: timing matters while it plays.
        if exact { unsafe { timeBeginPeriod(1); let _ = SetThreadPriority(GetCurrentThread(), THREAD_PRIORITY_HIGHEST); } }
        Awake { exact }
    }
}
impl Drop for Awake {
    fn drop(&mut self) {
        if self.exact { unsafe { timeEndPeriod(1); } }
        let mut n = lock(&AWAKE); *n -= 1; if *n == 0 { throttle(0); }
    }
}
/// These things are never slowed down. 0: Windows decides again.
fn throttle(never: u32) {
    let t = PROCESS_POWER_THROTTLING_STATE { Version: 1, ControlMask: never, StateMask: 0 };
    let _ = unsafe { SetProcessInformation(GetCurrentProcess(), ProcessPowerThrottling, &t as *const _ as *const _, size_of_val(&t) as u32) };
}

// ------------------------------------------------------------ the stage
pub struct Desktop { file: String }
impl Desktop {
    pub fn new(process: &str) -> Self { Desktop { file: format!("{process}.exe") } }
    /// Asked anew each time: Windows gives the number of a closed program to another one.
    fn is_game(&self, window: HWND) -> bool { unsafe {
        let mut pid = 0; GetWindowThreadProcessId(window, Some(&mut pid));
        if pid == 0 { return false; }
        let Ok(h) = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid) else { return false; };
        let (mut name, mut size) = ([0u16; 1024], 1024);
        let ok = QueryFullProcessImageNameW(h, PROCESS_NAME_WIN32, PWSTR(name.as_mut_ptr()), &mut size).is_ok();
        let _ = CloseHandle(h);
        ok && String::from_utf16_lossy(&name[..size as usize]).rsplit(['\\', '/']).next().is_some_and(|n| crate::macros::shelf::same(n, &self.file))
    } }
}
fn down(key: i32) -> bool { unsafe { GetAsyncKeyState(key) < 0 } }
fn metric(what: SYSTEM_METRICS_INDEX) -> i32 { unsafe { GetSystemMetrics(what) } }
/// Left and right may be swapped in Windows. The button that the finger is on.
fn finger(button: i32) -> i32 { if button < 2 && metric(SM_SWAPBUTTON) != 0 { 1 - button } else { button } }
/// Windows wants a place as a part of 65536. The middle of the pixel, so that rounding never lands on the next one.
fn whole(at: i32, first: SYSTEM_METRICS_INDEX, size: SYSTEM_METRICS_INDEX) -> i32 { ((at as f64 - metric(first) as f64 + 0.5) * 65536.0 / metric(size).max(1) as f64) as i32 }
fn mouse(flags: MOUSE_EVENT_FLAGS, dx: i32, dy: i32, data: i32) -> INPUT { INPUT { r#type: INPUT_MOUSE, Anonymous: INPUT_0 { mi: MOUSEINPUT { dx, dy, mouseData: data as u32, dwFlags: flags, time: 0, dwExtraInfo: 0 } } } }
fn send(what: &[INPUT]) -> bool { unsafe { SendInput(what, size_of::<INPUT>() as i32) == what.len() as u32 } }

impl Stage for Desktop {
    fn work(&self, exact: bool) -> Box<dyn Any + Send> { Box::new(Awake::new(exact)) }
    fn front(&self) -> Option<Area> { unsafe {
        let h = GetForegroundWindow(); let (mut r, mut p) = (RECT::default(), POINT::default());
        if h.is_invalid() || !self.is_game(h) || GetClientRect(h, &mut r).is_err() || !ClientToScreen(h, &mut p).as_bool() || r.right < 200 || r.bottom < 150 { return None; }
        Some(Area { x: p.x, y: p.y, w: r.right, h: r.bottom })
    } }
    fn open(&self) -> bool {
        struct Find<'a>(&'a Desktop, bool);
        // A closed Roblox can stay in the background without a window. A minimized window still counts as visible.
        unsafe extern "system" fn each(h: HWND, l: LPARAM) -> BOOL { let f = &mut *(l.0 as *mut Find); f.1 = IsWindowVisible(h).as_bool() && f.0.is_game(h); (!f.1).into() }
        let mut f = Find(self, false);
        // It calls it an error when the search ends early.
        let _ = unsafe { EnumWindows(Some(each), LPARAM(&mut f as *mut _ as isize)) };
        f.1
    }
    fn free(&self, x: i32, y: i32) -> bool {
        let Some(g) = self.front() else { return false; };
        if x < g.x || y < g.y || x >= g.x + g.w || y >= g.y + g.h { return false; }
        unsafe { let h = WindowFromPoint(POINT { x, y }); !h.is_invalid() && GetAncestor(h, GA_ROOT) == GetForegroundWindow() }
    }
    fn cursor(&self) -> Option<(i32, i32)> { let mut p = POINT::default(); unsafe { GetCursorPos(&mut p) }.ok().map(|_| (p.x, p.y)) }
    fn held(&self) -> Vec<i32> { (1..255).filter(|k| down(*k)).collect() }
    fn is_down(&self, a: &Act) -> bool {
        if !a.is_key() { return down([1, 2, 4, 5, 6][finger(a.code) as usize]); }
        // What the keys of the number block are called while Num Lock is on, from 7 on.
        const NUMBERS: [i32; 13] = [0x67, 0x68, 0x69, 0, 0x64, 0x65, 0x66, 0, 0x61, 0x62, 0x63, 0x60, 0x6E];
        down(unsafe { MapVirtualKeyW(a.code as u32, MAPVK_VSC_TO_VK_EX) } as i32) || (0x47..=0x53).contains(&a.code) && down(NUMBERS[a.code as usize - 0x47])
    }
    fn blocked(&self) -> bool { unsafe {
        let h = GetForegroundWindow(); let mut pid = 0;
        if h.is_invalid() { return true; }        // the lock screen, or a window is just changing
        if self.is_game(h) { return false; }
        // The same rule that drops the input also keeps this program from opening such a process.
        GetWindowThreadProcessId(h, Some(&mut pid));
        OpenProcess(PROCESS_QUERY_INFORMATION, false, pid).map(|p| CloseHandle(p)).is_err()
    } }
    fn send(&self, a: &Act, there: bool) -> bool {
        if a.is_key() {
            // By the place of the key, which the game reads.
            let mut flags = KEYEVENTF_SCANCODE; if a.code > 0xFF { flags |= KEYEVENTF_EXTENDEDKEY; } if a.what == Do::Up { flags |= KEYEVENTF_KEYUP; }
            return send(&[INPUT { r#type: INPUT_KEYBOARD, Anonymous: INPUT_0 { ki: KEYBDINPUT { wVk: VIRTUAL_KEY(0), wScan: (a.code & 0xFF) as u16, dwFlags: flags, time: 0, dwExtraInfo: 0 } } }]);
        }
        // To a place, counted over all screens together.
        let go = || mouse(MOUSEEVENTF_ABSOLUTE | MOUSEEVENTF_VIRTUALDESK | MOUSEEVENTF_MOVE, whole(a.x, SM_XVIRTUALSCREEN, SM_CXVIRTUALSCREEN), whole(a.y, SM_YVIRTUALSCREEN, SM_CYVIRTUALSCREEN), 0);
        let press = match a.what {
            Do::Move => return send(&[go()]),
            Do::Turn => return send(&[mouse(MOUSEEVENTF_MOVE, a.x, a.y, 0)]),
            Do::Wheel => mouse(MOUSEEVENTF_WHEEL, 0, 0, a.code),
            _ => {
                let (b, up) = (finger(a.code), a.what == Do::Release);
                if b > 2 { mouse(if up { MOUSEEVENTF_XUP } else { MOUSEEVENTF_XDOWN }, 0, 0, b - 2) } else { mouse(MOUSE_EVENT_FLAGS((if up { 4 } else { 2 }) << (2 * b)), 0, 0, 0) }
            }
        };
        if there { send(&[go(), press]) } else { send(&[press]) }
    }
    fn place(&self, vk: i32) -> i32 { unsafe { MapVirtualKeyW(vk as u32, MAPVK_VK_TO_VSC_EX) as i32 } }
}

// ------------------------------------------------------------ the listener
/// Hears the real keyboard and mouse with Raw Input, on a thread of its own, which exists only during a recording.
/// Raw Input and not a hook: Windows waits for a hook with every key and every mouse move of the whole PC, so a slow moment here would slow the game down.
/// Of Raw Input this program only gets a copy. It also gives the bare way of the mouse, which turns the camera, and tells real devices from programs.
/// While another window is in front it is switched off, so keys that are typed there do not even arrive here.
#[derive(Default)] pub struct RawListener { quit: Arc<AtomicBool>, on: Arc<AtomicBool> }
impl RawListener { /// True while Windows sends the input here.
    pub fn on(&self) -> bool { self.on.load(SeqCst) } }
const TICK: Duration = Duration::from_millis(10);

impl Listener for RawListener {
    fn start(&mut self, ears: Ears) -> bool {
        /// Windows knows only one listener for each program, so a new one waits until the old one is gone.
        static TURN: Mutex<()> = Mutex::new(());
        let (quit, on) = (self.quit.clone(), self.on.clone());
        thread::Builder::new().name("Macro listener".into()).spawn(move || {
            let done = safely(|| { let _turn = lock(&TURN); listen(&quit, &on, &ears) });
            if !matches!(done, Some(Ok(()))) && !quit.load(SeqCst) { (ears.failed)(); }
        }).is_ok()
    }
    fn stop(&mut self) { self.quit.store(true, SeqCst); }
}
impl Drop for RawListener { fn drop(&mut self) { self.stop(); } }

/// The window that gets the messages. However its thread ends, Windows sends nothing here any more after it.
struct Ear<'a> { window: HWND, on: &'a AtomicBool }
impl Ear<'_> {
    fn set(&self, yes: bool) -> windows::core::Result<()> {
        if yes == self.on.load(SeqCst) { return Ok(()); }
        // INPUTSINK: although the window is not in front, which this program never is while the game is played.
        let (flags, to) = if yes { (RIDEV_INPUTSINK, self.window) } else { (RIDEV_REMOVE, HWND::default()) };
        let device = |usage| RAWINPUTDEVICE { usUsagePage: 1, usUsage: usage, dwFlags: flags, hwndTarget: to };
        self.on.store(false, SeqCst);
        unsafe { RegisterRawInputDevices(&[device(2), device(6)], size_of::<RAWINPUTDEVICE>() as u32) }?;           // mouse and keyboard
        self.on.store(yes, SeqCst); Ok(())
    }
}
impl Drop for Ear<'_> { fn drop(&mut self) { let _ = self.set(false); let _ = unsafe { DestroyWindow(self.window) }; } }

fn listen(quit: &AtomicBool, on: &AtomicBool, ears: &Ears) -> windows::core::Result<()> { unsafe {
    // A window that only gets messages. Nobody can see it.
    let window = CreateWindowExW(WINDOW_EX_STYLE(0), w!("STATIC"), PCWSTR::null(), WINDOW_STYLE(0), 0, 0, 0, 0, HWND_MESSAGE, None, None, None)?;
    let ear = Ear { window, on }; let (mut last, mut m) = (None::<Instant>, MSG::default());
    while !quit.load(SeqCst) {
        if last.is_none_or(|l| l.elapsed() >= TICK) { last = Some(Instant::now()); let front = (ears.tick)(); ear.set(front && !quit.load(SeqCst))?; }
        if !PeekMessageW(&mut m, None, 0, 0, PM_REMOVE).as_bool() { MsgWaitForMultipleObjects(None, false, TICK.as_millis() as u32, QS_ALLINPUT); continue; }
        if m.message == WM_INPUT && ear.on.load(SeqCst) { read(HRAWINPUT(m.lParam.0 as *mut _), (GetTickCount().wrapping_sub(m.time) as i32).max(0) as f64 / 1000.0, &ears.heard); }
        DispatchMessageW(&m);
    }
    Ok(())
} }
fn read(input: HRAWINPUT, age: f64, heard: &dyn Fn(Heard)) {
    // Room for more than a mouse or a keyboard ever sends, and lying as Windows wants it.
    let mut b = [0u64; 32]; let (mut size, header) = (size_of_val(&b) as u32, size_of::<RAWINPUTHEADER>() as u32);
    let got = unsafe { GetRawInputData(input, RID_INPUT, Some(b.as_mut_ptr().cast()), &mut size, header) };
    if got == u32::MAX || got <= header { return; }
    hear(unsafe { &*b.as_ptr().cast::<RAWINPUT>() }, age, finger, heard);
}
/// What one message of Windows means. It may be several inputs.
fn hear(r: &RAWINPUT, age: f64, finger: fn(i32) -> i32, heard: &dyn Fn(Heard)) {
    let mut h = Heard { age, injected: r.header.hDevice.0.is_null(), ..Heard::default() };       // no device: SendInput of some program
    if r.header.dwType == RIM_TYPEKEYBOARD.0 {
        let k = unsafe { r.data.keyboard }; let flags = k.Flags as u32;
        h.code = k.MakeCode as i32 & 0xFF | if flags & RI_KEY_E0 != 0 { 0xE000 } else if flags & RI_KEY_E1 != 0 { 0xE100 } else { 0 };
        h.vk = k.VKey as i32;
        if h.vk >= 0xFF { return; }               // the second half of a key that sends two
        h.what = if flags & RI_KEY_BREAK != 0 { Do::Up } else { Do::Down };
        heard(h); return;
    }
    if r.header.dwType != RIM_TYPEMOUSE.0 { return; }
    let m = unsafe { r.data.mouse }; let (buttons, data) = unsafe { (m.Anonymous.Anonymous.usButtonFlags as u32, m.Anonymous.Anonymous.usButtonData) };
    let places = m.usFlags.0 & MOUSE_MOVE_ABSOLUTE.0 != 0;
    // A graphics tablet or a remote desktop sends places and no way, so only the pointer counts there.
    if m.lLastX != 0 || m.lLastY != 0 || places { let (x, y) = if places { (0, 0) } else { (m.lLastX, m.lLastY) }; heard(Heard { what: Do::Turn, x, y, ..h }); }
    for n in 0..5 { for (up, what) in [Do::Press, Do::Release].into_iter().enumerate() {
        if buttons & 1 << (2 * n + up as u32) != 0 { heard(Heard { what, code: finger(n as i32), ..h }); }       // left and right may be swapped in Windows
    } }
    if buttons & RI_MOUSE_WHEEL != 0 { heard(Heard { what: Do::Wheel, code: data as i16 as i32, ..h }); }
}

// ------------------------------------------------------------ files and names
pub struct Files;
impl Ways for Files {
    fn key_name(&self, code: i32) -> String {
        let mut s = [0u16; 64]; let n = unsafe { GetKeyNameTextW((code & 0xFF) << 16 | if code > 0xFF { 1 << 24 } else { 0 }, &mut s) };
        String::from_utf16_lossy(&s[..n.clamp(0, 64) as usize])
    }
    fn order(&self, a: &str, b: &str) -> Ordering { unsafe { StrCmpLogicalW(&HSTRING::from(a), &HSTRING::from(b)) }.cmp(&0) }
    /// 1 and 4: others may read and delete it meanwhile.
    fn open(&self, p: &Path) -> io::Result<File> { OpenOptions::new().read(true).share_mode(1 | 4).open(p) }
    /// Not the one of Rust, which replaces a file that is there.
    fn rename(&self, from: &Path, to: &Path) -> io::Result<()> { unsafe { MoveFileExW(&HSTRING::from(from), &HSTRING::from(to), MOVE_FILE_FLAGS(0)) }.map_err(|_| io::Error::last_os_error()) }
    fn bin(&self, p: &Path) -> bool {
        if !p.is_file() { return false; }
        // The list of files ends with an empty one.
        let from: Vec<u16> = p.as_os_str().encode_wide().chain([0, 0]).collect();
        // ALLOWUNDO: into the bin. WANTNUKEWARNING: ask first where there is no bin, such as on a USB stick. The rest: no other questions and windows.
        let mut job = SHFILEOPSTRUCTW { wFunc: FO_DELETE, pFrom: PCWSTR(from.as_ptr()), fFlags: (FOF_WANTNUKEWARNING | FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_SILENT | FOF_NOERRORUI).0 as u16, ..Default::default() };
        unsafe {
            // The shell wants this on its thread, which .NET did by itself.
            let com = CoInitializeEx(None, COINIT_APARTMENTTHREADED).is_ok();
            let ok = SHFileOperationW(&mut job) == 0 && !job.fAnyOperationsAborted.as_bool() && !p.exists();
            if com { CoUninitialize(); }
            ok
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use std::sync::atomic::AtomicU32;
    fn temp(name: &str) -> PathBuf { let p = std::env::temp_dir().join(format!("macro test {} {name}", std::process::id())); let _ = std::fs::remove_dir_all(&p); std::fs::create_dir_all(&p).unwrap(); p }

    #[test] fn the_real_clock_and_window_calls_work() {
        // Only looks. Nothing is sent.
        let d = Desktop::new("RobloxPlayerBeta"); let t = d.clock(); d.rest(0.02, true); let took = d.clock() - t;
        d.front(); d.open(); d.cursor(); d.blocked(); d.held();
        for code in [0x11, 0x47, 0x4A, 0x53, 0xE048] { d.is_down(&Act::new(Do::Down, code)); } for n in 0..5 { d.is_down(&Act::new(Do::Press, n)); }
        assert!((0.02..0.2).contains(&took) && !d.free(-30000, -30000), "{took}");
        let d = Desktop::new("no such game"); assert!(d.front().is_none() && !d.open() && !d.free(0, 0), "no window belongs to a game that does not exist");
    }
    #[test] fn the_real_listener_hears_nothing_while_the_game_is_not_in_front() {
        for _ in 0..3 {
            let (ticks, heard, failed) = (Arc::new(AtomicU32::new(0)), Arc::new(AtomicU32::new(0)), Arc::new(AtomicU32::new(0))); let (a, b, c) = (ticks.clone(), heard.clone(), failed.clone());
            let mut l = RawListener::default();
            assert!(l.start(Ears { heard: Box::new(move |_| { b.fetch_add(1, SeqCst); }), tick: Box::new(move || { a.fetch_add(1, SeqCst); false }), failed: Box::new(move || { c.fetch_add(1, SeqCst); }) }));
            let rest = |ms| thread::sleep(Duration::from_millis(ms));
            rest(200); assert!(!l.on()); l.stop(); rest(60); let then = ticks.load(SeqCst); rest(60);
            assert!(then > 1 && then == ticks.load(SeqCst) && heard.load(SeqCst) == 0 && failed.load(SeqCst) == 0, "{then} ticks");
        }
    }
    #[test] fn what_a_raw_message_means() {
        let all = |r: &RAWINPUT, finger: fn(i32) -> i32| { let v = std::cell::RefCell::new(vec![]); hear(r, 0.1, finger, &|h| v.borrow_mut().push((h.what, h.code, h.vk, h.x, h.y, h.injected))); v.into_inner() };
        let key = |code, flags, vk| { let mut r = RAWINPUT::default(); r.header.dwType = 1; r.header.hDevice.0 = 1 as *mut _; r.data.keyboard = RAWKEYBOARD { MakeCode: code, Flags: flags, VKey: vk, ..Default::default() }; r };
        let same = |n| n; let swapped = |n| if n < 2 { 1 - n } else { n };
        assert_eq!(all(&key(0x11, 0, 0x57), same), [(Do::Down, 0x11, 0x57, 0, 0, false)]); assert_eq!(all(&key(0x48, 3, 0x26), same), [(Do::Up, 0xE048, 0x26, 0, 0, false)]); assert!(all(&key(0x2A, 2, 0xFF), same).is_empty());
        let mouse = |flags, x, y, b, data| { let mut r = RAWINPUT::default(); let mut m = RAWMOUSE { usFlags: MOUSE_STATE(flags), lLastX: x, lLastY: y, ..Default::default() }; m.Anonymous.Anonymous = RAWMOUSE_0_0 { usButtonFlags: b, usButtonData: data }; r.data.mouse = m; r };
        assert_eq!(all(&mouse(0, 3, -4, 0, 0), same), [(Do::Turn, 0, 0, 3, -4, true)], "no device: a program sent it"); assert_eq!(all(&mouse(1, 300, 400, 0, 0), same), [(Do::Turn, 0, 0, 0, 0, true)], "places are no way");
        assert_eq!(all(&mouse(0, 0, 0, 1 | 8 | 0x40 | 0x100, 0), same).iter().map(|h| (h.0, h.1)).collect::<Vec<_>>(), [(Do::Press, 0), (Do::Release, 1), (Do::Press, 3), (Do::Press, 4)]);
        assert_eq!(all(&mouse(0, 0, 0, 1, 0), swapped)[0].1, 1); assert_eq!(all(&mouse(0, 0, 0, 0x400, -120i16 as u16), same), [(Do::Wheel, -120, 0, 0, 0, true)]);
    }
    #[test] fn real_files() {
        let d = temp("files"); let (a, b) = (d.join("a.txt"), d.join("b.txt")); std::fs::write(&a, "a").unwrap(); std::fs::write(&b, "b").unwrap();
        assert!(Files.rename(&a, &b).is_err() && std::fs::read(&b).unwrap() == b"b" && a.exists(), "a file is never replaced");
        { let _busy = OpenOptions::new().read(true).write(true).share_mode(0).open(&b).unwrap(); assert!(Files.open(&b).is_err() && Files.rename(&b, &d.join("c.txt")).is_err(), "a file that is open elsewhere"); } assert!(Files.open(&b).is_ok());
        let mut names = ["Macro 10", "Macro 2", "a", "Zed"]; names.sort_by(|a, b| Files.order(a, b)); assert_eq!(names, ["a", "Macro 2", "Macro 10", "Zed"]);
        assert_eq!(Files.key_name(0x11), "W"); let d2 = Desktop::new("x"); assert_eq!([d2.place(0x77), d2.place(0x57)], [0x42, 0x11]); assert!(!Files.bin(&d.join("none.txt"))); let _ = std::fs::remove_dir_all(d);
    }
    /// Wine cannot do this (its own "ren" neither), so there this test fails, and `names` of the other tests too.
    #[test] fn only_large_and_small_letters() { let d = temp("letters"); std::fs::write(d.join("a.txt"), "a").unwrap(); Files.rename(&d.join("a.txt"), &d.join("A.txt")).unwrap(); let ok = std::fs::read_dir(&d).unwrap().flatten().any(|f| f.file_name() == "A.txt"); let _ = std::fs::remove_dir_all(d); assert!(ok); }
    #[test] fn the_real_recycle_bin() { let d = temp("bin"); let p = d.join("macro test, may be deleted.txt"); std::fs::write(&p, "x").unwrap(); assert!(Files.bin(&p) && !p.exists()); assert!(!Files.bin(&p), "no to a missing one"); let _ = std::fs::remove_dir_all(d); }
    #[test] fn awake_only_for_as_long_as_there_is_work() { let (a, b) = (Awake::new(true), Awake::new(false)); assert_eq!(*lock(&AWAKE), 2); drop(a); drop(b); assert_eq!(*lock(&AWAKE), 0); }
}
