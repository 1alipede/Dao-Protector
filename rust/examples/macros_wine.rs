//! Tries the real Windows side of the macros with a window of its own in place of the game. It sends real input to that window, so run it under Wine with a screen of its own, not on a PC that is in use.
//! "keys": also waits for real keys and a real mouse, which something outside has to press.
#[cfg(not(windows))] fn main() {}
#[cfg(windows)]
fn main() { app::main() }

#[cfg(windows)]
mod app {
    use dao::{contract::{MacroMode, Macros}, macros::{stage::Stage, track::{Act, Do}, Macro}, win::macros::Desktop};
    use std::{fs, path::PathBuf, sync::{atomic::{AtomicBool, Ordering::SeqCst}, Mutex}, thread::{self, sleep}, time::{Duration, Instant}};
    use windows::{core::w, Win32::{Foundation::*, System::Threading::{GetCurrentProcess, GetProcessTimes}, UI::{Input::KeyboardAndMouse::GetAsyncKeyState, WindowsAndMessaging::*}}};

    static LOG: Mutex<Vec<(Instant, u32, usize, i32, i32)>> = Mutex::new(vec![]);
    static CRASH: AtomicBool = AtomicBool::new(false);
    unsafe extern "system" fn proc(h: HWND, m: u32, w: WPARAM, l: LPARAM) -> LRESULT {
        if CRASH.swap(false, SeqCst) { panic!("a crash on purpose, in the window"); }
        if matches!(m, WM_KEYDOWN | WM_KEYUP | WM_SYSKEYDOWN | WM_SYSKEYUP | WM_MOUSEWHEEL) || (WM_LBUTTONDOWN..=WM_MBUTTONUP).contains(&m) { LOG.lock().unwrap().push((Instant::now(), m, w.0, l.0 as i16 as i32, (l.0 >> 16) as i16 as i32)); }
        if m == WM_CLOSE { PostQuitMessage(0); return LRESULT(0); }
        DefWindowProcW(h, m, w, l)
    }
    fn ms(n: u64) { sleep(Duration::from_millis(n)); }
    fn say(name: &str, ok: bool, info: String) { println!("{} {name}  {info}", if ok { "PASS" } else { "FAIL" }); }
    fn processor() -> f64 { unsafe { let mut t = [FILETIME::default(); 4]; let [a, b, c, d] = &mut t; GetProcessTimes(GetCurrentProcess(), a, b, c, d).unwrap(); [t[2], t[3]].iter().map(|f| f.dwLowDateTime as f64 / 1e4).sum() } }
    fn take() -> Vec<(Instant, u32, usize, i32, i32)> { std::mem::take(&mut LOG.lock().unwrap()) }
    fn down(k: i32) -> bool { unsafe { GetAsyncKeyState(k) < 0 } }

    pub fn main() {
        let mode = std::env::args().nth(1).unwrap_or_default();
        unsafe {
            let class = WNDCLASSW { lpfnWndProc: Some(proc), lpszClassName: w!("MacroTry"), ..Default::default() }; RegisterClassW(&class);
            let h = CreateWindowExW(WINDOW_EX_STYLE(0), w!("MacroTry"), w!("Macro try"), WS_OVERLAPPEDWINDOW | WS_VISIBLE, 60, 40, 820, 640, None, None, None, None).unwrap();
            let _ = SetForegroundWindow(h); let id = h.0 as isize;
            thread::spawn(move || { work(HWND(id as *mut _), &mode); let _ = PostMessageW(HWND(id as *mut _), WM_CLOSE, WPARAM(0), LPARAM(0)); });
            let mut m = MSG::default(); while GetMessageW(&mut m, None, 0, 0).as_bool() { let _ = TranslateMessage(&m); DispatchMessageW(&m); }
        }
    }
    fn write(folder: &PathBuf, name: &str, w: i32, h: i32, length: i32, lines: &[&str]) { fs::create_dir_all(folder).unwrap(); fs::write(folder.join(format!("{name}.txt")), format!("Dao Protector macro, version 1\r\nsize {w} {h}\r\nlength {length}\r\n{}\r\n", lines.join("\r\n"))).unwrap(); }
    fn idle(m: &Macro) { let t = Instant::now(); while m.now().mode != MacroMode::Idle && t.elapsed().as_secs() < 30 { ms(5); } }

    fn work(h: HWND, mode: &str) {
        ms(1000);
        let folder = std::env::temp_dir().join(format!("macro try {}", std::process::id()));
        let stage = Desktop::new("macros_wine"); let m = Macro::new("macros_wine", folder.clone());
        let Some(b) = stage.front() else { say("the window is in front", false, String::new()); return; };
        say("the window is in front", stage.open() && stage.free(b.x + 5, b.y + 5) && !stage.blocked(), format!("{b:?}"));
        write(&folder, "held", b.w, b.h, 60000, &["100 down 11", "150 down 2A", "200 press left 300 200", "50000 up 11"]);

        if mode == "crash" {
            assert_eq!(m.play("held", 1, 1.0), None); ms(1000); println!("held before the crash: left button {}", down(1)); thread::spawn(|| loop { if !down(1) { println!("PASS the left button is let go"); return; } ms(1); });
            CRASH.store(true, SeqCst); unsafe { let _ = PostMessageW(h, WM_NULL, WPARAM(0), LPARAM(0)); } ms(5000); println!("FAIL it is still there"); return;
        }
        if mode != "keys" {
            // A file of a game half as large: every place has to land twice as far.
            write(&folder, "x", b.w / 2, b.h / 2, 1000, &["100 down 11", "200 up 11", "300 press left 100 50", "350 release left 100 50", "400 wheel -120 100 50", "500 press right 20 30", "520 turn 15 0", "550 release right 20 30", "600 down E048", "650 up E048"]);
            ms(100); take(); assert_eq!(m.play("x", 2, 1.0), None); idle(&m); ms(100);
            let log = take(); let first = log.first().map(|l| l.0);
            for l in &log { println!("  {:7.1} ms  {:#05x} {:#x} {},{}", (l.0 - first.unwrap()).as_secs_f64() * 1000.0, l.1, l.2, l.3, l.4); }
            say("a short track arrives in the window, twice", log.iter().map(|l| l.1).collect::<Vec<_>>() == [WM_KEYDOWN, WM_KEYUP, WM_LBUTTONDOWN, WM_LBUTTONUP, WM_MOUSEWHEEL, WM_RBUTTONDOWN, WM_RBUTTONUP, WM_KEYDOWN, WM_KEYUP].repeat(2), format!("{} {:?}", log.len(), m.now()));
            let clicks: Vec<_> = log.iter().filter(|l| l.1 == WM_LBUTTONDOWN).map(|l| (l.3, l.4)).collect(); say("at the right place", clicks.len() == 2 && clicks.iter().all(|c| (c.0 - 201).abs() <= 1 && (c.1 - 101).abs() <= 1), format!("{clicks:?}"));

            // By what the window gets: Wine gives a key that is sent by its place no number, so it cannot be asked for it.
            take(); assert_eq!(m.play("held", 1, 1.0), None); ms(600); let before = take(); m.stop(); ms(50); let after = take(); idle(&m);
            let what = |l: &[(Instant, u32, usize, i32, i32)]| l.iter().map(|l| (l.1, if l.1 < WM_MOUSEMOVE { l.4 & 0xFF } else { 0 })).collect::<Vec<_>>();
            say("a stop lets go of everything, the last one first", what(&before) == [(WM_KEYDOWN, 0x11), (WM_KEYDOWN, 0x2A), (WM_LBUTTONDOWN, 0)] && what(&after) == [(WM_LBUTTONUP, 0), (WM_KEYUP, 0x2A), (WM_KEYUP, 0x11)] && !down(1), format!("{:x?} {:x?}", what(&before), what(&after)));

            assert_eq!(m.play("held", 1, 1.0), None); ms(600);
            unsafe { let other = CreateWindowExW(WINDOW_EX_STYLE(0), w!("STATIC"), w!("x"), WS_POPUP | WS_VISIBLE, b.x + 250, b.y + 150, 100, 100, h, None, None, None).unwrap(); let _ = SetForegroundWindow(other); ms(300); println!("  a window of the same program on top: {:?}", m.now().text); let _ = DestroyWindow(other); } m.stop();

            m.stop(); ms(200); let (a, t) = (processor(), Instant::now()); ms(3000); let used = processor() - a; say("idle, it uses no processor time", used < 1.0, format!("{used} ms of {:?}", t.elapsed()));

            take(); assert_eq!(m.record(), None); ms(300); let now = m.now();
            for a in [Act::new(Do::Down, 0x1E), Act::new(Do::Up, 0x1E), Act { what: Do::Turn, x: 5, y: 5, ..Act::default() }, Act::new(Do::Press, 2), Act::new(Do::Release, 2)] { stage.send(&a, false); ms(40); }
            ms(100); let after = m.now(); m.stop(); println!("  {now:?}\n  {after:?}\n  {:?}", m.now());
            println!("  the next one fails under Wine: it says that SendInput comes from a device"); say("input of a program is not recorded, and told as missed", after.mode == MacroMode::Recording && !after.waiting && after.missed && after.inputs == 0 && m.all().len() == 2, take().len().to_string());
            write(&folder, "gone", 400, 300, 100, &["0 down 11"]); println!("  delete: {:?}, there: {}", m.delete("gone"), folder.join("gone.txt").exists());
        } else {
            assert_eq!(m.record(), None); println!("PRESS NOW"); ms(6000); println!("  {:?}", m.now()); m.stop(); println!("  {:?}", m.now());
            println!("{}", fs::read_to_string(folder.join(format!("{}.txt", m.now().name))).unwrap_or_default());
        }
        m.finish(); say("nothing starts after the end", m.record().is_some(), String::new()); let _ = fs::remove_dir_all(folder);
    }
}
