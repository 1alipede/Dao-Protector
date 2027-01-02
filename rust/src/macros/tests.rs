//! The tests of the C# app (MacroTest.cs), with a pretend game, clock, keyboard and folder. No real input is ever sent or heard by them.
use super::{performer::Fingers, recorder::combos::{ALT, CONTROL, SHIFT}, shelf::Ways, stage::{self, Area, Ears, Heard, Listener, Stage}, track::{Act, Do, Track, LEFT, MIDDLE, RIGHT}, Macro};
use crate::contract::{MacroInfo, MacroMode, MacroStatus, Macros};
use std::{any::Any, cmp::Ordering, fs::{self, File}, io, path::{Path, PathBuf}, sync::{atomic::{AtomicBool, AtomicI32, AtomicU32, Ordering::SeqCst}, Arc, Mutex, MutexGuard}, thread::{self, sleep}, time::{Duration, Instant}};

// ------------------------------------------------------------ what is pretended
#[derive(Clone, Copy, Debug)] struct Sent { t: f64, a: Act, there: bool }
type Cover = Arc<dyn Fn(i32, i32) -> bool + Send + Sync>;
struct Pretend {
    t: f64, late: f64, cost: f64, in_front: bool, is_open: bool, real_time: bool, refuse: bool, refuse_up: bool, throw_front: bool, throw_at: Option<usize>,
    game: Area, covered: Cover, pointer: (i32, i32), keys: Vec<i32>, all: Vec<Sent>,
    /// What is down in the pretend game, and what the engine did wrong.
    down: Vec<Act>, wrong: Vec<String>,
    plan: Vec<(f64, Box<dyn FnOnce() + Send>)>,
    /// A window of an administrator is in front: Windows says yes to everything, and does nothing.
    admin: bool,
    /// Keys that the user holds down.
    user: Vec<i32>, resent: u32,
}
/// A game window, a clock and a keyboard that only record.
struct FakeStage { p: Mutex<Pretend>, working: Arc<AtomicI32>, exact: Arc<AtomicI32> }
impl FakeStage {
    fn new() -> Arc<Self> {
        Arc::new(FakeStage { working: Arc::default(), exact: Arc::default(), p: Mutex::new(Pretend {
            t: 1000.0, late: 0.0, cost: 0.0, in_front: true, is_open: true, real_time: false, refuse: false, refuse_up: false, throw_front: false, throw_at: None,
            game: Area { x: 100, y: 50, w: 1000, h: 800 }, covered: Arc::new(|_, _| false), pointer: (600, 450), keys: vec![], all: vec![], down: vec![], wrong: vec![], plan: vec![], admin: false, user: vec![], resent: 0,
        }) })
    }
    fn p(&self) -> MutexGuard<'_, Pretend> { super::lock(&self.p) }
    /// Something that happens at this time of the pretend clock.
    fn at(&self, t: f64, what: impl FnOnce() + Send + 'static) { self.p().plan.push((t, Box::new(what))); }
    fn of(&self, what: Do) -> Vec<Sent> { self.p().all.iter().filter(|s| s.a.what == what).copied().collect() }
    fn sent(&self) -> Vec<Sent> { self.p().all.clone() }
    fn down(&self) -> usize { self.p().down.len() }
}
impl Pretend {
    fn inside(&self, x: i32, y: i32) -> bool { let g = self.game; x >= g.x && y >= g.y && x < g.x + g.w && y < g.y + g.h }
    fn free(&self, x: i32, y: i32) -> bool { self.in_front && self.is_open && self.inside(x, y) && !(self.covered)(x, y) }
}
struct Ends(Vec<Arc<AtomicI32>>);
impl Drop for Ends { fn drop(&mut self) { for n in &self.0 { n.fetch_sub(1, SeqCst); } } }
impl Stage for FakeStage {
    fn clock(&self) -> f64 { let p = self.p(); if p.real_time { stage::clock() } else { p.t } }
    fn rest(&self, seconds: f64, exact: bool) {
        let mut p = self.p();
        if p.real_time { drop(p); stage::rest(seconds, exact); return; }
        p.t += seconds + p.late;
        let t = p.t; let (mut due, later): (Vec<_>, Vec<_>) = std::mem::take(&mut p.plan).into_iter().partition(|x| x.0 <= t);
        p.plan = later; drop(p);
        due.sort_by(|a, b| a.0.total_cmp(&b.0));
        for (_, what) in due { what(); }
    }
    fn work(&self, exact: bool) -> Box<dyn Any + Send> {
        let all = if exact { vec![self.working.clone(), self.exact.clone()] } else { vec![self.working.clone()] };
        for n in &all { n.fetch_add(1, SeqCst); }
        Box::new(Ends(all))
    }
    fn front(&self) -> Option<Area> { let p = self.p(); if p.throw_front { drop(p); panic!("no window"); } (p.in_front && p.is_open).then_some(p.game) }
    fn open(&self) -> bool { self.p().is_open }
    fn free(&self, x: i32, y: i32) -> bool { self.p().free(x, y) }
    fn cursor(&self) -> Option<(i32, i32)> { Some(self.p().pointer) }
    fn held(&self) -> Vec<i32> { self.p().keys.clone() }
    fn is_down(&self, a: &Act) -> bool { let p = self.p(); !p.admin && (p.down.iter().any(|d| d.same(a)) || p.user.contains(&a.code)) }
    fn blocked(&self) -> bool { self.p().admin }
    fn send(&self, a: &Act, there: bool) -> bool {
        let mut p = self.p(); let up = matches!(a.what, Do::Up | Do::Release); let is = p.down.iter().any(|d| d.same(a));
        if p.throw_at.is_some_and(|n| p.all.len() >= n) && !up { p.throw_at = None; p.down.push(*a); drop(p); panic!("no keyboard"); }
        if p.refuse || p.refuse_up && up { return false; }
        if p.admin { return true; }
        if up && p.user.contains(&a.code) && !is { p.resent += 1; return true; }
        if !up && !(p.in_front && p.is_open) { p.wrong.push(format!("{:?} while the game is not in front", a.what)); }
        if there || a.what == Do::Move { p.pointer = (a.x, a.y); }
        if a.is_click() && !p.free(p.pointer.0, p.pointer.1) { p.wrong.push("a click outside of the game".into()); }
        if a.what == Do::Turn && there { p.wrong.push("a turn has no place".into()); }
        if matches!(a.what, Do::Down | Do::Press) { if is { p.wrong.push("pressed twice".into()); } p.down.push(*a); }
        if up { let n = p.down.len(); p.down.retain(|d| !d.same(a)); if n - p.down.len() != 1 { p.wrong.push("let go of what was not down".into()); } }
        let t = if p.real_time { stage::clock() } else { p.t };
        p.all.push(Sent { t, a: *a, there }); p.t += p.cost;
        true
    }
    fn place(&self, vk: i32) -> i32 {
        let row = |keys: &str, first: i32| keys.bytes().position(|k| k as i32 == vk).map(|n| first + n as i32);
        match vk { 0x09 => 0x0F, 0x1B => 0x01, 0x20 => 0x39, 0x70..=0x79 => vk - 0x70 + 0x3B, _ => row("QWERTYUIOP", 0x10).or_else(|| row("ASDFGHJKL", 0x1E)).or_else(|| row("ZXCVBNM", 0x2C)).unwrap_or(0) }
    }
}

/// A keyboard and a mouse that the test plays itself.
#[derive(Default)] struct FakeEar { ears: Mutex<Option<Ears>>, stopped: AtomicBool }
impl FakeEar {
    fn hear(&self, h: Heard) { (super::lock(&self.ears).as_ref().unwrap().heard)(h) }
    fn tick(&self) -> bool { (super::lock(&self.ears).as_ref().unwrap().tick)() }
    fn failed(&self) { (super::lock(&self.ears).as_ref().unwrap().failed)() }
    fn stopped(&self) -> bool { self.stopped.load(SeqCst) }
}
struct Wire(Arc<FakeEar>);
impl Listener for Wire { fn start(&mut self, ears: Ears) -> bool { *super::lock(&self.0.ears) = Some(ears); true } fn stop(&mut self) { self.0.stopped.store(true, SeqCst); } }

#[derive(Default)] struct FakeWays { binned: Mutex<Vec<PathBuf>>, no_bin: AtomicBool, locked: Mutex<Option<PathBuf>> }
impl FakeWays { fn is_locked(&self, p: &Path) -> bool { super::lock(&self.locked).as_deref() == Some(p) } }
impl Ways for FakeWays {
    fn key_name(&self, code: i32) -> String { match code { 0x11 => "W".into(), 0x27 => ";".into(), _ => String::new() } }
    fn order(&self, a: &str, b: &str) -> Ordering {
        let parts = |s: &str| { let n = s.trim_end_matches(|c: char| c.is_ascii_digit()).len(); (s[..n].to_lowercase(), s[n..].parse::<u64>().unwrap_or(0)) };
        parts(a).cmp(&parts(b))
    }
    fn open(&self, p: &Path) -> io::Result<File> { if self.is_locked(p) { Err(io::ErrorKind::PermissionDenied.into()) } else { File::open(p) } }
    fn rename(&self, from: &Path, to: &Path) -> io::Result<()> {
        let only_case = from.to_string_lossy().to_lowercase() == to.to_string_lossy().to_lowercase();
        if self.is_locked(from) || to.exists() && !only_case { Err(io::ErrorKind::PermissionDenied.into()) } else { fs::rename(from, to) }
    }
    fn bin(&self, p: &Path) -> bool { if self.no_bin.load(SeqCst) { return false; } super::lock(&self.binned).push(p.into()); fs::remove_file(p).is_ok() }
}

/// A macro part with everything around it pretended, in a folder of its own.
struct Rig { stage: Arc<FakeStage>, folder: PathBuf, ears: Arc<Mutex<Vec<Arc<FakeEar>>>>, ways: Arc<FakeWays>, m: Arc<Macro> }
impl Drop for Rig { fn drop(&mut self) { self.m.finish(); let _ = fs::remove_dir_all(&self.folder); let _ = fs::remove_file(&self.folder); } }
const W: i32 = 0x11; const A: i32 = 0x1E; const R: i32 = 0x13; const D: i32 = 0x20; const S: i32 = 0x1F; const P: i32 = 0x19; const CTRL: i32 = 0x1D; const SHIFT_KEY: i32 = 0x2A; const ALT_KEY: i32 = 0x38; const F8: i32 = 0x42;
const VK_F8: u32 = 0x77;
/// What Windows calls a place on the keyboard, as far as the tests need it.
fn vk(code: i32) -> i32 { match code { CTRL => 0x11, SHIFT_KEY => 0x10, ALT_KEY => 0x12, 0x0F => 0x09, 0x1C => 0x0D, 0x27 => 0xBA, F8 => 0x77, 0xE05B => 0x5B, 0xE05C => 0x5C, 0xE048 => 0x26, W => 0x57, A => 0x41, R => 0x52, D => 0x44, S => 0x53, P => 0x50, 0x21 => 0x46, 0x2D => 0x58, _ => 0xFE } }
fn rig() -> Rig {
    static N: AtomicU32 = AtomicU32::new(0);
    let folder = std::env::temp_dir().join(format!("macrotest {} {}", std::process::id(), N.fetch_add(1, SeqCst)));
    let (stage, ears, ways) = (FakeStage::new(), Arc::new(Mutex::new(vec![])), Arc::new(FakeWays::default()));
    let all: Arc<Mutex<Vec<Arc<FakeEar>>>> = ears.clone();
    let m = Macro::with(stage.clone(), Box::new(move || { let e = Arc::new(FakeEar::default()); super::lock(&all).push(e.clone()); Box::new(Wire(e)) }), ways.clone(), folder.clone());
    Rig { stage, folder, ears, ways, m: Arc::new(m) }
}
impl Rig {
    fn p(&self) -> MutexGuard<'_, Pretend> { self.stage.p() }
    fn now(&self) -> MacroStatus { self.m.now() }
    fn ears(&self) -> usize { super::lock(&self.ears).len() }
    fn ear(&self) -> Arc<FakeEar> { super::lock(&self.ears).last().unwrap().clone() }
    fn path_of(&self, name: &str) -> PathBuf { self.folder.join(format!("{name}.txt")) }
    fn files(&self) -> usize { fs::read_dir(&self.folder).map_or(0, |d| d.count()) }
    // ---- recording
    fn go(&self, seconds: f64) {
        let ear = self.ear(); let tick = || { if !ear.stopped() { ear.tick(); } };
        tick(); let end = self.p().t + seconds - 1e-9;
        loop { { let mut p = self.p(); if p.t >= end { return; } let step = (end + 1e-9 - p.t).min(0.01); p.t += step; } tick(); }
    }
    fn key(&self, code: i32, down: bool) { self.ear().hear(Heard { what: if down { Do::Down } else { Do::Up }, code, vk: vk(code), ..Heard::default() }); }
    fn tap(&self, code: i32) { self.key(code, true); self.go(0.05); self.key(code, false); }
    fn button(&self, b: i32, down: bool) { self.ear().hear(Heard { what: if down { Do::Press } else { Do::Release }, code: b, ..Heard::default() }); }
    fn wheel(&self, n: i32) { self.ear().hear(Heard { what: Do::Wheel, code: n, ..Heard::default() }); }
    fn injected(&self, what: Do, code: i32) { self.ear().hear(Heard { what, code, vk: if code == 0 { 0 } else { vk(code) }, injected: true, ..Heard::default() }); }
    /// The mouse moves by this much, and the pointer too when the game does not hold it.
    fn mouse(&self, dx: i32, dy: i32, pointer: bool) { if pointer { let mut p = self.p(); p.pointer.0 += dx; p.pointer.1 += dy; } self.ear().hear(Heard { what: Do::Turn, x: dx, y: dy, ..Heard::default() }); }
    fn done(&self) -> Track { self.m.stop(); self.saved() }
    fn saved(&self) -> Track { let n = self.now().name; if n.is_empty() { Track::default() } else { self.read(&n) } }
    fn read(&self, name: &str) -> Track { let p = self.path_of(name); Track::read(File::open(&p).unwrap(), &p).unwrap() }
    /// A recording of one key.
    fn record_a(&self) { assert_eq!(self.m.record(), None); self.go(0.1); self.tap(A); }
    fn in_the_way(&self) { fs::remove_dir_all(&self.folder).unwrap(); fs::write(&self.folder, "in the way").unwrap(); }
    // ---- playing
    fn write(&self, name: &str, length: i32, lines: &[&str]) {
        fs::create_dir_all(&self.folder).unwrap();
        fs::write(self.path_of(name), format!("Dao Protector macro, version 1\r\nsize 1000 800\r\nlength {length}\r\n{}\r\n", lines.join("\r\n"))).unwrap();
    }
    /// Waits until it is idle again. False when that takes far too long.
    fn idle(&self) -> bool { let w = Instant::now(); while self.now().mode != MacroMode::Idle { if w.elapsed().as_secs() > 60 { self.m.stop(); return false; } sleep(Duration::from_millis(1)); } true }
    fn play(&self, name: &str, rounds: i32, speed: f64) -> Option<String> { let why = self.m.play(name, rounds, speed); if why.is_none() && !self.idle() { return Some("it never ended".into()); } why }
    /// Nothing is held and nothing went wrong.
    fn clean(&self) -> bool { let p = self.p(); p.down.is_empty() && p.wrong.is_empty() }
    fn info(&self) -> String { let n = self.now(); let p = self.p(); format!("{:?} held: {:?} [{}] [{}]", p.wrong, p.down, n.text, n.stopped_why) }
    /// Runs at this time of the pretend clock, with the macro and the stage.
    fn at(&self, t: f64, what: impl FnOnce(&Macro, &FakeStage) + Send + 'static) { let (m, s) = (self.m.clone(), self.stage.clone()); self.stage.at(t, move || what(&m, &s)); }
}
fn is(a: Act, at: i32, what: Do, code: i32) -> bool { a.at == at && a.what == what && a.code == code }
fn keys(t: &Track) -> Vec<Act> { t.acts.iter().filter(|a| a.is_key()).copied().collect() }
fn of(t: &Track, what: Do) -> Vec<Act> { t.acts.iter().filter(|a| a.what == what).copied().collect() }
fn sentence(s: &str) -> bool { s.trim_start_matches('"').chars().next().is_some_and(|c| c.is_uppercase() || s.starts_with('"')) && (s.ends_with('.') || s.ends_with('?')) && s.chars().count() < 160 }
fn told(s: &Option<String>) -> bool { s.as_deref().is_some_and(sentence) }
fn ms(n: u64) { sleep(Duration::from_millis(n)); }
/// A place where something that happens later leaves what it saw.
fn slot<T: Default>() -> (Arc<Mutex<T>>, Arc<Mutex<T>>) { let a = Arc::new(Mutex::new(T::default())); (a.clone(), a) }
fn get<T: Clone>(m: &Mutex<T>) -> T { super::lock(m).clone() }
fn put<T>(m: &Mutex<T>, v: T) { *super::lock(m) = v; }

// ------------------------------------------------------------ recording
#[test] fn records_keys() {
    let r = rig();
    assert!(r.m.record().is_none() && r.now().mode == MacroMode::Recording);
    r.go(0.1); r.key(W, true); r.go(0.5);
    let n = r.now(); assert!(n.inputs == 1 && (n.milliseconds - 600).abs() <= 20 && n.text == "Recording. 1 input.", "{n:?}");
    for _ in 0..5 { r.key(W, true); }            // Windows repeats a held key
    r.key(W, false); r.go(0.4);
    let t = r.done(); let k = keys(&t);
    assert!(k.len() == 2 && is(k[0], 100, Do::Down, W) && is(k[1], 600, Do::Up, W), "a held key is one press and one release, at their times: {t:?}");
    assert_eq!(t.length, 1000, "the length goes on until the stop");
    let n = r.now(); assert!(n.mode == MacroMode::Idle && n.name == "Macro 1" && r.m.all() == [MacroInfo { name: "Macro 1".into(), milliseconds: 1000, inputs: 1 }], "{n:?}");
    assert!(r.ear().stopped(), "the listener is off");
    assert!(n.stopped_why.is_empty() && sentence(&n.text), "a stop by the user has no reason");
    r.m.stop(); assert!(r.now().name == "Macro 1" && r.m.all().len() == 1, "a second stop does nothing");
    r.record_a(); r.m.stop();
    assert!(r.now().name == "Macro 2" && r.m.all().len() == 2 && r.ears() == 2, "the next one has a listener of its own");
}
#[test] fn records_all_kinds() {
    let r = rig(); r.m.record(); r.go(0.1);
    r.p().pointer = (400, 250); r.button(LEFT, true); r.go(0.05); r.button(LEFT, false); r.wheel(-120); r.tap(0xE048);
    let t = r.done(); let (p, q, w) = (of(&t, Do::Press), of(&t, Do::Release), of(&t, Do::Wheel));
    assert!(p.len() == 1 && (p[0].x, p[0].y, p[0].code) == (300, 200, LEFT) && q.len() == 1, "a click has its place inside of the game: {t:?}");
    assert!(w.len() == 1 && w[0].code == -120 && w[0].x == 300, "the wheel");
    assert!(keys(&t).len() == 2 && keys(&t)[0].code == 0xE048, "an extended key keeps its flag");
    assert_eq!(t.inputs(), 3);
    assert!(t.acts[0].what == Do::Move && (t.acts[0].x, t.acts[0].y) == (500, 400), "the place of the pointer at the start is known");
}
#[test] fn input_of_programs_is_missed() {
    let r = rig(); r.m.record(); r.go(0.1); r.injected(Do::Down, W); r.injected(Do::Press, 0); r.m.stop();
    assert!(r.m.all().is_empty() && r.now().text.contains("program") && r.now().missed, "{:?}", r.now());
    r.record_a(); r.go(0.1); let before = r.now().missed;
    r.injected(Do::Press, 0); r.go(0.1); let during = r.now().missed; let (t, n) = (r.done(), r.now());
    assert!(!before && during && n.missed && n.stopped_why.is_empty() && n.text.starts_with("Saved as Macro 1. ") && n.text.contains("touchpad") && sentence(&n.text) && t.inputs() == 1, "{n:?}");
    r.record_a(); r.m.stop();
    assert!(!r.now().missed && r.now().text == "Saved as Macro 2.", "the next recording starts without it");
}
#[test] fn power_and_mail_keys_are_left_out() {
    let r = rig(); r.m.record(); r.go(0.1);
    for code in [0xE037, 0xE05F, 0xE06C, 0, 0x54, 0x7F, 0xE12A] { r.ear().hear(Heard { what: Do::Down, code, vk: 0x5F, ..Heard::default() }); }
    r.tap(A); let t = r.done(); assert_eq!(keys(&t).len(), 2, "{t:?}");
}
#[test] fn refuses_to_record() {
    let r = rig(); r.p().is_open = false;
    assert!(told(&r.m.record()) && r.now().mode == MacroMode::Idle && r.ears() == 0, "no recording without the game");
    r.p().is_open = true; r.m.record();
    assert!(told(&r.m.record()) && r.ears() == 1, "not twice at once");
    r.write("x", 100, &["0 down 11"]); assert!(told(&r.m.play("x", 1, 1.0)), "no playing while it records");
}
#[test] fn a_folder_that_cannot_be_written_is_told_first() { let r = rig(); fs::write(&r.folder, "a file is in the way").unwrap(); assert!(told(&r.m.record()) && r.ears() == 0); }

// ------------------------------------------------------------ another window in front
#[test] fn nothing_of_another_window() {
    let r = rig(); r.m.record(); r.go(0.1); r.key(W, true); r.button(LEFT, true); r.go(0.2);
    r.p().in_front = false; r.go(0.02);
    assert!(r.now().waiting && sentence(&r.now().text) && !r.ear().tick(), "says that it waits, and does not listen then");
    for c in "SECRET".bytes() { let h = Heard { what: Do::Down, code: 0x20 + c as i32 % 16, vk: c as i32, ..Heard::default() }; r.ear().hear(h); r.go(0.05); r.ear().hear(Heard { what: Do::Up, ..h }); r.go(0.3); }
    r.button(LEFT, true); r.button(LEFT, false); r.mouse(50, 50, true); r.wheel(120); r.key(W, false); r.go(5.0);
    r.p().in_front = true; r.go(0.2);
    assert!(!r.now().waiting && r.ear().tick(), "goes on when the game is back");
    r.tap(A); let t = r.done(); let k = keys(&t);
    assert!(k.len() == 4 && k.iter().all(|a| a.code == W || a.code == A) && of(&t, Do::Press).len() == 1 && of(&t, Do::Wheel).is_empty(), "{t:?}");
    assert!(k[1].what == Do::Up && k[1].code == W && (300..=320).contains(&k[1].at) && of(&t, Do::Release).len() == 1, "held keys and buttons are let go when it leaves");
    assert!(t.length < 600, "the time away is cut out");
}
#[test] fn keys_from_just_before_the_change() {
    let r = rig(); r.p().in_front = false; r.m.record(); r.go(3.0);
    assert!(r.now().waiting && r.now().milliseconds == 0, "waits at the start");
    // The last key in the other window closes it, and the game comes to the front before the key is looked at.
    r.key(0x2D, true); r.p().in_front = true; r.key(0x1C, true); r.key(S, true); r.go(0.1);
    r.ear().hear(Heard { what: Do::Down, code: D, vk: 0x44, age: 0.2, ..Heard::default() });            // it is older than the change of the window
    r.go(1.0);
    r.ear().hear(Heard { what: Do::Down, code: 0x21, vk: 0x46, age: 0.4, ..Heard::default() });         // it waited so long that nobody knows where it belongs
    r.key(0x1C, false); r.tap(A);
    let t = r.done(); assert!(keys(&t).len() == 2 && keys(&t)[0].code == A, "{t:?}");
}
#[test] fn what_was_held_before_does_not_count() {
    let r = rig(); r.p().in_front = false; r.m.record(); r.go(1.0);
    { let mut p = r.p(); p.keys = vec![0x12, 0x09, 0x50, 1]; p.in_front = true; }           // Alt+Tab brings the game to the front, and the P of a password is still down
    r.go(0.2); r.key(ALT_KEY, true); r.key(0x0F, true); r.key(P, true); r.key(ALT_KEY, false); r.key(0x0F, false); r.key(P, true); r.key(P, false); r.button(LEFT, false);
    r.go(0.1); r.tap(P);
    let t = r.done(); let k = keys(&t); assert!(k.len() == 2 && k[0].code == P && k[0].at >= 300 && of(&t, Do::Release).is_empty(), "{t:?}");
}
#[test] fn another_window_on_top() {
    let r = rig(); r.record_a();
    { let mut p = r.p(); p.covered = Arc::new(|x, _| x < 300); p.pointer = (200, 200); }
    r.button(LEFT, true); r.button(LEFT, false); r.wheel(120); r.mouse(5, 5, true); r.go(0.1);
    r.p().pointer.0 = 1500; r.button(LEFT, true); r.button(LEFT, false); r.mouse(5, 5, true); r.go(0.1);
    let t = r.done(); assert!([Do::Press, Do::Release, Do::Wheel].iter().all(|d| of(&t, *d).is_empty()) && of(&t, Do::Move).len() == 1, "{t:?}");
}

// ------------------------------------------------------------ the keys of the app
#[test] fn a_hotkey_is_not_stored() {
    let r = rig(); r.m.set_own(&[VK_F8]); r.p().keys = vec![VK_F8 as i32]; r.m.record(); r.go(0.1);
    r.key(F8, true); r.key(F8, false);            // still down from the start
    r.tap(A); r.go(0.1); r.key(F8, true); r.key(F8, true);           // and the one that stops it
    let t = r.done(); assert!(keys(&t).len() == 2 && keys(&t)[0].code == A, "{t:?}");
}
#[test] fn a_combination_leaves_nothing() {
    let r = rig(); r.m.set_own(&[CONTROL | SHIFT | 0x52]); r.p().keys = vec![0x11, 0x10, 0x52]; r.m.record(); r.go(0.02);
    // Ctrl goes up first, and the R repeats without it.
    r.key(CTRL, false); r.key(R, true); r.key(R, false); r.key(SHIFT_KEY, false);
    r.go(0.1); r.tap(R); r.go(0.1); r.key(CTRL, true); r.go(0.05); r.key(SHIFT_KEY, true); r.go(0.05); r.key(R, true);
    let t = r.done(); assert!(keys(&t).len() == 2 && keys(&t).iter().all(|a| a.code == R), "Ctrl+Shift+R leaves nothing, a plain R stays: {t:?}");
}
#[test] fn a_half_pressed_hotkey_leaves_nothing() {
    let r = rig(); r.m.set_own(&[CONTROL | 0x52]); r.record_a(); r.go(0.1); r.key(CTRL, true); r.go(0.05);
    let t = r.done();                             // Windows told the app about the hotkey before the R came in here
    assert!(keys(&t).len() == 2 && keys(&t)[0].code == A, "{t:?}");
}
#[test] fn a_shift_that_was_used_stays() {
    let r = rig(); r.m.set_own(&[SHIFT | VK_F8]); r.m.record(); r.go(0.1);
    r.key(SHIFT_KEY, true); r.go(0.05); r.key(W, true); r.go(0.5); r.key(F8, true); r.key(F8, false); r.go(0.1); r.key(SHIFT_KEY, true); r.key(SHIFT_KEY, false); r.key(W, false);
    let t = r.done(); let k = keys(&t);
    assert!(k.len() == 4 && is(k[0], 100, Do::Down, SHIFT_KEY) && is(k[2], 650, Do::Up, SHIFT_KEY) && k[1].code == W && is(k[3], 750, Do::Up, W), "{t:?}");
}
#[test] fn windows_key_combinations_leave_nothing() {
    let r = rig(); r.record_a();
    r.key(0xE05B, true); r.go(0.02); r.tap(D); r.key(SHIFT_KEY, true); r.tap(S); r.key(S, true); r.key(0xE05B, false); r.key(S, true); r.key(S, false); r.key(SHIFT_KEY, false); r.go(0.1);
    r.key(SHIFT_KEY, true); r.key(0xE05C, true); r.tap(S); r.key(0xE05C, false); r.key(SHIFT_KEY, false); r.go(0.1); r.tap(R);
    let t = r.done(); let k = keys(&t); assert!(k.len() == 4 && k[0].code == A && k[2].code == R, "{t:?}");
}
#[test] fn a_windows_key_from_before() {
    let r = rig(); r.p().in_front = false; r.m.record(); r.go(1.0); { let mut p = r.p(); p.keys = vec![0x5B]; p.in_front = true; }
    r.go(0.1); r.tap(D); r.key(0xE05B, false); r.go(0.1); r.tap(D);
    let t = r.done(); assert!(keys(&t).len() == 2 && keys(&t)[0].at > 200, "{t:?}");
}
#[test] fn alt_tab_is_not_stored() {
    let r = rig(); r.m.set_own(&[]); r.record_a(); r.key(ALT_KEY, true); r.key(0x0F, true); r.go(0.02); r.p().in_front = false; r.go(1.0);
    let t = r.done(); assert!(keys(&t).len() == 2 && keys(&t)[0].code == A, "played, it would leave the game: {t:?}");
}

// ------------------------------------------------------------ the mouse
#[test] fn a_fast_mouse_gives_few_moves() {
    let r = rig(); r.record_a(); r.p().pointer = (150, 100);
    for n in 0..2000 { r.mouse((n % 4 == 0) as i32, (n % 5 == 0) as i32, true); r.p().t += 0.001; if n % 10 == 0 { r.ear().tick(); } }
    r.go(0.05); let t = r.done(); let m = of(&t, Do::Move);
    assert!((150..=205).contains(&m.len()), "at most 100 moves a second: {}", m.len());
    let gap = m[2..].windows(2).map(|w| w[1].at - w[0].at).max().unwrap(); assert!(gap <= 21, "and they stay smooth: {gap} ms");
    let l = m[m.len() - 1]; assert_eq!((l.x, l.y), (550, 450), "the last one is exact");
}
#[test] fn turns_lose_nothing() {
    let r = rig(); r.m.record(); r.go(0.1); r.button(RIGHT, true); r.go(0.05);
    for n in 0..500 { r.mouse(3, -1, false); r.p().t += 0.001; if n % 10 == 0 { r.ear().tick(); } }
    r.button(RIGHT, false); r.go(0.1); r.mouse(10, 0, true); r.go(0.05);
    let t = r.done(); let u = of(&t, Do::Turn);
    assert!(u.iter().map(|a| a.x).sum::<i32>() == 1500 && u.iter().map(|a| a.y).sum::<i32>() == -500 && u.len() <= 60, "{u:?}");
    let (down, up) = (t.acts.iter().position(|a| a.what == Do::Press).unwrap(), t.acts.iter().position(|a| a.what == Do::Release).unwrap());
    assert!(t.acts[down + 1..up].iter().all(|a| a.what == Do::Turn) && t.acts.last().unwrap().what == Do::Move, "no places in between, and places again after it");
}
#[test] fn a_held_pointer_gives_turns() {
    let r = rig(); r.record_a(); for _ in 0..100 { r.mouse(5, 0, false); r.go(0.01); }
    let t = r.done(); assert!(of(&t, Do::Turn).iter().map(|a| a.x).sum::<i32>() == 500 && of(&t, Do::Move).len() == 1);
}
#[test] fn a_drag_stays_at_the_edge() {
    let r = rig(); r.m.record(); r.go(0.1); r.p().pointer.0 = 1090; r.button(LEFT, true); r.go(0.05); r.mouse(300, 0, true); r.go(0.05); r.button(LEFT, false);
    let t = r.done(); let q = of(&t, Do::Release); assert!(q.len() == 1 && q[0].x == 999 && t.acts.iter().all(|a| a.x < 1000), "{t:?}");
}
#[test] fn a_window_that_moves_and_grows() {
    let r = rig(); r.m.record(); r.go(0.1); r.p().pointer = (600, 450); r.button(LEFT, true); r.go(0.05); r.button(LEFT, false);
    r.p().game = Area { x: 300, y: 300, w: 2000, h: 1600 }; r.go(0.1); r.p().pointer = (1300, 1100); r.button(LEFT, true); r.go(0.05); r.button(LEFT, false);
    let t = r.done(); let p = of(&t, Do::Press); assert!(p.len() == 2 && p[0].x == 500 && (p[1].x, p[1].y) == (500, 400) && t.w == 1000, "{t:?}");
}

// ------------------------------------------------------------ how a recording ends
#[test] fn an_empty_one_is_not_saved() {
    let r = rig(); r.m.record(); r.go(1.0); r.mouse(100, 0, true); r.go(0.1); r.m.stop();
    assert!(r.m.all().is_empty() && r.now().name.is_empty() && sentence(&r.now().text) && r.now().text.contains("Nothing")); assert_eq!(r.files(), 0);
}
#[test] fn what_is_held_is_let_go_at_the_end() {
    let r = rig(); r.m.record(); r.go(0.1); r.key(W, true); r.go(0.1); r.button(RIGHT, true); r.go(0.1);
    let t = r.done(); assert!(keys(&t).len() == 2 && is(keys(&t)[1], 300, Do::Up, W) && of(&t, Do::Release).len() == 1, "{t:?}");
}
#[test] fn stops_at_30_minutes() {
    let r = rig(); r.record_a(); for _ in 0..1810 { if r.ear().stopped() { break; } r.p().t += 1.0; r.ear().tick(); }
    let n = r.now(); assert!(n.mode == MacroMode::Idle && sentence(&n.stopped_why) && n.stopped_why.contains("30 minutes") && r.ear().stopped() && r.saved().length == 1_800_000, "{n:?}");
}
#[test] fn stops_at_too_many_inputs() {
    let r = rig(); r.m.record(); r.go(0.1); r.key(W, true); let ear = r.ear();
    for n in 0..130_000 { if ear.stopped() { break; } r.p().t += 0.002; r.key(A, n % 2 == 0); }
    let t = r.saved(); assert!(sentence(&r.now().stopped_why) && t.acts.len() >= Track::MAX_ACTS && t.acts.last().unwrap().what == Do::Up, "{:?}", r.now());
    assert!(r.play("Macro 1", 1, 1.0).is_none() && r.clean() && r.stage.of(Do::Down).len() > 59000, "and it can be played: {}", r.info());
}
#[test] fn a_closed_game_ends_the_recording() {
    let r = rig(); r.m.record(); r.go(0.1); r.key(W, true); r.go(0.1); r.p().is_open = false; r.go(5.0);
    let n = r.now(); assert!(n.mode == MacroMode::Idle && sentence(&n.stopped_why) && n.name == "Macro 1" && keys(&r.saved()).len() == 2, "{n:?}");
}
#[test] fn a_listener_that_fails() {
    let r = rig(); r.m.record(); r.go(0.1); r.ear().failed();
    assert!(r.now().mode == MacroMode::Idle && sentence(&r.now().stopped_why), "{:?}", r.now());
    let old = r.ear(); r.record_a();
    old.failed(); for c in [W, A, R] { old.hear(Heard { what: Do::Down, code: c, vk: c, ..Heard::default() }); } assert!(!old.tick());
    assert!(r.now().mode == MacroMode::Recording && r.now().inputs <= 1, "an old listener has no say in a new recording"); r.go(0.02); assert_eq!(r.now().inputs, 1);
    r.p().throw_front = true; r.key(W, true); r.p().throw_front = false;
    assert!(r.now().mode == MacroMode::Idle && sentence(&r.now().stopped_why) && r.m.all().len() == 1, "after an error it still saves what it has");
}
#[test] fn closing_the_app_saves() {
    let r = rig(); r.record_a(); r.m.finish();
    assert!(r.path_of("Macro 1").exists() && r.ear().stopped() && r.stage.working.load(SeqCst) == 0);
    assert!(told(&r.m.record()) && told(&r.m.play("Macro 1", 1, 1.0)), "nothing starts after that");
}

// ------------------------------------------------------------ timing
#[test] fn no_error_adds_up() {
    let r = rig(); r.write("x", 1000, &["100 down 11", "350 up 11", "600 press left 500 400", "650 release left 500 400"]);
    { let mut p = r.p(); p.late = 0.0007; p.cost = 0.0003; }          // every wait is a little too long, and every press costs time
    assert!(r.play("x", 50, 1.0).is_none() && r.stage.of(Do::Down).len() == 50 && r.clean(), "{}", r.info());
    let worst = r.stage.of(Do::Down).iter().enumerate().map(|(n, s)| (s.t - 1000.0 - n as f64 - 0.1).abs()).fold(0.0, f64::max);
    assert!(worst < 0.003, "round 50 is as exact as round 1: {worst}");
    let n = r.now(); assert!(n.mode == MacroMode::Idle && sentence(&n.text) && n.stopped_why.is_empty() && n.name == "x", "{n:?}");
    assert!((r.p().t - 1050.0).abs() < 0.02, "it ends with the full length");
}
#[test] fn speeds() {
    for speed in [0.5, 1.0, 3.0] {
        let r = rig(); r.write("x", 3000, &["300 down 11", "600 up 11", "2700 down 1E", "2900 up 1E"]);
        assert_eq!(r.play("x", 2, speed), None); let at: Vec<f64> = r.stage.of(Do::Down).iter().map(|s| (s.t - 1000.0) * speed).collect();
        assert!(at.len() == 4 && [0.3, 2.7, 3.3, 5.7].iter().zip(&at).all(|(a, b)| (a - b).abs() < 1e-6), "{speed}: {at:?}");
    }
}
#[test] fn status_while_it_plays() {
    let r = rig(); r.write("x", 2000, &["100 down 11", "200 up 11", "300 down 1E", "400 up 1E"]);
    let ((s, a), (z, b)) = (slot::<MacroStatus>(), slot::<MacroStatus>());
    r.at(1003.0, move |m, _| put(&a, m.now())); r.at(1041.0, move |m, _| { put(&b, m.now()); m.stop(); });
    assert_eq!(r.m.play("x", 0, 1.0), None); r.idle(); let (s, z, n) = (get(&s), get(&z), r.now());
    assert!(z.round == 21 && z.rounds == 0 && n.mode == MacroMode::Idle && n.stopped_why.is_empty(), "0 rounds: until it is stopped: {z:?}");
    assert!(s.mode == MacroMode::Playing && s.round == 2 && (s.milliseconds - 1000).abs() < 40 && s.length == 2000 && s.inputs == 2 && s.name == "x" && !s.waiting && sentence(&s.text), "{s:?}");
}
#[test] fn after_the_pc_stood_still() {
    let r = rig(); let lines: Vec<String> = (0..100).map(|n| format!("{} {} 11", n * 200, if n % 2 == 0 { "down" } else { "up" })).collect();
    r.write("x", 20000, &lines.iter().map(|s| &**s).collect::<Vec<_>>()); r.at(1005.0, |_, s| s.p().t += 10.0); r.play("x", 1, 1.0);
    let all = r.stage.sent(); let least = all.windows(2).map(|w| w[1].t - w[0].t).fold(99.0, f64::min);
    assert!(all.len() == 100 && least > 0.19, "the inputs do not come all at once: {least}");
}
#[test] fn refuses_to_play() {
    let r = rig(); r.write("x", 100, &["0 down 11", "50 up 11"]);
    for v in [0.49, 3.01, 0.0, -1.0, f64::NAN, f64::INFINITY] { assert!(told(&r.m.play("x", 1, v)), "speed {v}"); }
    assert!(told(&r.m.play("x", -1, 1.0)));
    for n in ["y", "", "..\\x", "../x", &r.path_of("x").to_string_lossy(), "x.txt"] { assert!(told(&r.m.play(n, 1, 1.0)), "no macro named {n}"); }
    r.p().is_open = false; assert!(told(&r.m.play("x", 1, 1.0)), "not without the game");
    { let mut p = r.p(); p.is_open = true; p.in_front = false; } assert_eq!(r.m.play("x", 0, 1.0), None);
    assert!(told(&r.m.play("x", 1, 1.0)) && told(&r.m.record()), "not twice at once, and no recording meanwhile");
    assert!(told(&r.m.rename("x", "z")) && told(&r.m.delete("X")) && r.path_of("x").exists(), "the one that plays keeps its name");
    r.m.stop(); assert!(r.stage.sent().is_empty(), "nothing was pressed");
}

// ------------------------------------------------------------ playing with another window in front
#[test] fn waits_while_another_window_is_in_front() {
    let r = rig(); r.write("x", 4000, &["500 down 11", "700 press left 300 200", "3000 release left 300 200", "3500 up 11"]);
    let ((w, a), (back, b)) = (slot::<(MacroStatus, usize, usize)>(), slot::<f64>()); let c = w.clone();
    r.at(1002.0, |_, s| s.p().in_front = false); r.at(1002.04, move |m, s| put(&a, (m.now(), s.down(), s.sent().len())));
    r.at(1060.0, move |_, s| { let mut p = s.p(); put(&b, p.t); if p.all.len() != get(&c).2 { p.wrong.push("it sent something while it waited".into()); } p.in_front = true; });
    r.play("x", 1, 1.0); let ((w, held, _), back) = (get(&w), get(&back));
    assert!(held == 0 && w.waiting && w.mode == MacroMode::Playing && sentence(&w.text), "lets go of everything and says that it waits: {w:?}");
    let (d, p, u) = (r.stage.of(Do::Down), r.stage.of(Do::Press), r.stage.of(Do::Up));
    assert!(d.len() == 2 && p.len() == 2 && d[1].t >= back + 0.1 && d[1].t < back + 0.6 && p[1].there && p[1].a.x == 400, "presses again what was held, a moment after the game is back: {}", r.info());
    assert!(u.len() == 2 && (u[1].t - d[1].t - 1.5).abs() < 0.03, "the time that was left goes on from there"); assert!(r.clean(), "{}", r.info());
}
#[test] fn presses_nothing_during_a_visit() {
    // Anti AFK brings the game to the front for its click. That is not the user coming back.
    let r = rig(); let visited = Arc::new(AtomicBool::new(false)); let (v, on, off) = (visited.clone(), visited.clone(), visited.clone()); r.m.set_visited(Box::new(move || v.load(SeqCst)));
    r.write("x", 4000, &["500 down 11", "3500 up 11"]); let ((sent, a), (back, b)) = (slot::<usize>(), slot::<f64>());
    r.at(1002.0, |_, s| s.p().in_front = false); r.at(1003.0, move |_, s| put(&a, s.sent().len()));
    r.at(1070.0, move |_, s| { on.store(true, SeqCst); s.p().in_front = true; }); r.at(1074.0, |_, s| s.p().in_front = false); r.at(1074.1, move |_, _| off.store(false, SeqCst));
    r.at(1075.0, move |_, s| { let mut p = s.p(); if p.all.len() != get(&sent) { p.wrong.push("it pressed during the visit".into()); } });
    r.at(1080.0, move |_, s| { let mut p = s.p(); put(&b, p.t); p.in_front = true; });
    r.play("x", 1, 1.0); let (d, back) = (r.stage.of(Do::Down), get(&back));
    assert!(d.len() == 2 && d[1].t >= back + 0.2 && r.clean(), "{}", r.info()); assert!(d[1].t < back + 0.5, "and the user does not wait longer than usual after that");
}
#[test] fn a_visit_while_it_plays() {
    let r = rig(); let visited = Arc::new(AtomicBool::new(false)); let (v, on, off) = (visited.clone(), visited.clone(), visited.clone()); r.m.set_visited(Box::new(move || v.load(SeqCst)));
    r.write("x", 4000, &["500 down 11", "3500 up 11"]); let (held, h) = slot::<Option<usize>>();
    r.at(1001.0, move |_, _| on.store(true, SeqCst)); r.at(1001.1, move |_, s| put(&h, Some(s.down()))); r.at(1003.0, move |_, _| off.store(false, SeqCst));
    r.play("x", 1, 1.0); assert!(get(&held) == Some(0) && r.stage.of(Do::Down).len() == 2 && r.clean(), "lets go of everything: {}", r.info());
    r.m.set_visited(Box::new(|| panic!("no answer"))); r.p().all.clear(); r.play("x", 1, 1.0);
    assert!(r.stage.sent().len() == 2 && r.now().stopped_why.is_empty(), "an error in it counts as false: {}", r.info());
}
#[test] fn nothing_from_a_visit_is_recorded() {
    let r = rig(); let visited = Arc::new(AtomicBool::new(false)); let v = visited.clone(); r.m.set_visited(Box::new(move || v.load(SeqCst)));
    r.record_a(); r.go(0.1); r.p().in_front = false; r.go(70.0); visited.store(true, SeqCst); r.p().in_front = true; r.go(1.0);
    assert!(!r.ear().tick() && r.now().waiting, "the listener stays off during a visit");
    r.tap(P); r.button(RIGHT, true); r.button(RIGHT, false); r.mouse(9, 9, true); r.injected(Do::Press, 0); r.key(S, true); r.p().keys = vec![0x53];
    visited.store(false, SeqCst); r.go(1.0);      // the user came to the game in that moment, with the S still down
    r.key(S, true); r.key(S, false); r.go(0.1); r.tap(R);
    let t = r.done(); let k = keys(&t); assert!(k.len() == 4 && k[0].code == A && k[2].code == R && of(&t, Do::Press).is_empty() && t.length < 2000 && !r.now().missed, "{t:?}");
}
#[test] fn begins_when_the_game_comes() {
    let r = rig(); r.write("x", 200, &["0 down 11", "100 up 11"]); r.p().in_front = false; r.at(1030.0, |_, s| s.p().in_front = true); r.play("x", 1, 1.0);
    let all = r.stage.sent(); assert!(all.len() == 2 && all[0].t > 1030.0 && r.clean(), "{}", r.info());
}
#[test] fn waits_for_the_hotkey() {
    let r = rig(); r.write("x", 200, &["0 down 11", "100 up 11"]); r.p().keys = vec![0x11, 0x50]; r.at(1000.5, |_, s| s.p().keys = vec![]); r.play("x", 1, 1.0);
    let first = r.stage.sent()[0].t; r.p().keys = vec![0x5B]; let t0 = r.p().t; r.play("x", 1, 1.0); let all = r.stage.sent();
    assert!((1000.5..1000.6).contains(&first) && all.len() == 4 && all[2].t - t0 < 2.1, "waits until Ctrl, Alt, Shift and Win are let go, but not forever: {first}");
}
#[test] fn the_check_comes_right_before_the_press() {
    let r = rig(); r.write("x", 1000, &["300 down 11", "310 down 1E", "400 up 11", "500 up 1E"]); r.at(1000.3, |_, s| s.p().in_front = false); r.at(1005.0, |_, s| s.p().in_front = true);
    r.play("x", 1, 1.0); assert!(r.stage.of(Do::Down).len() == 2 && r.stage.sent()[0].t > 1005.0 && r.clean(), "{}", r.info());
}
#[test] fn a_click_on_a_covered_place_waits() {
    let r = rig(); r.write("x", 1000, &["100 down 11", "200 move 250 150", "300 press left 300 200", "350 release left 300 200", "500 up 11"]); let (w, a) = slot::<(MacroStatus, Option<usize>)>();
    r.p().covered = Arc::new(|x, _| x < 500); r.at(1002.0, move |m, s| put(&a, (m.now(), Some(s.down())))); r.at(1010.0, |_, s| s.p().covered = Arc::new(|_, _| false));
    r.play("x", 1, 1.0); let (p, (w, held)) = (r.stage.of(Do::Press), get(&w));
    assert!(w.waiting && held == Some(0) && sentence(&w.text) && p.len() == 1 && p[0].t > 1010.0 && (p[0].a.x, p[0].a.y) == (400, 250), "{w:?}"); assert!(r.clean(), "{}", r.info());
    let r = rig(); r.write("x", 1000, &["300 wheel 120 300 200"]); r.p().covered = Arc::new(|_, _| true); r.at(1005.0, |m, _| m.stop());
    r.m.play("x", 1, 1.0); r.idle(); assert!(r.stage.sent().is_empty() && r.now().stopped_why.is_empty(), "so does the wheel, and it can be stopped there");
}
#[test] fn a_press_that_windows_does_not_take() {
    let r = rig(); r.write("x", 1000, &["100 down 11", "500 up 11"]); r.p().refuse = true; r.at(1003.0, |_, s| s.p().refuse = false); r.play("x", 1, 1.0);
    let all = r.stage.sent(); assert!(all.len() == 2 && all[0].t > 1003.0 && r.clean(), "is tried again: {}", r.info());
}

// ------------------------------------------------------------ it always lets go
const HELD: [&str; 5] = ["100 down 11", "150 down E048", "200 press right 500 400", "250 press left 500 400", "9000 up 11"];
fn holding(lines: usize) -> Rig { let r = rig(); r.write("x", 10000, &HELD[..lines]); r }
/// Four things are held, by the real clock.
fn holding_now(rounds: i32) -> Rig { let r = holding(5); r.p().real_time = true; assert_eq!(r.m.play("x", rounds, 3.0), None); for _ in 0..500 { if r.stage.down() == 4 { break; } ms(5); } assert_eq!(r.stage.down(), 4); r }
fn until_free(r: &Rig) { for _ in 0..300 { if r.stage.down() == 0 { break; } ms(10); } }
#[test] fn a_stop_lets_go_before_it_returns() {
    let r = holding(5); let (seen, a) = slot::<(usize, usize, usize)>();
    r.at(1002.0, move |m, s| { let n = s.down(); m.stop(); put(&a, (n, s.down(), s.p().wrong.len())); }); r.play("x", 1, 1.0);
    for _ in 0..100 { if r.stage.exact.load(SeqCst) == 0 { break; } ms(5); }
    assert_eq!(get(&seen), (4, 0, 0)); assert!(r.stage.sent().len() == 8 && r.clean(), "and nothing comes after it");
}
#[test] fn the_end_of_a_round_lets_go() { let r = holding(5); r.play("x", 2, 1.0); assert!(r.clean() && r.stage.of(Do::Down).len() == 4, "{}", r.info()); }
#[test] fn a_closed_game_ends_it() { let r = holding(5); r.at(1002.0, |_, s| s.p().is_open = false); r.play("x", 1, 1.0); assert!(r.clean() && sentence(&r.now().stopped_why) && r.p().t < 1006.0, "{}", r.info()); }
#[test] fn an_error_lets_go() {
    let r = holding(5); r.p().throw_at = Some(3); r.play("x", 1, 1.0); assert!(r.clean() && sentence(&r.now().stopped_why), "while pressing: {}", r.info());
    let r = holding(5); r.at(1002.0, |_, s| s.p().throw_front = true); r.play("x", 1, 1.0); r.p().throw_front = false; assert!(r.clean() && sentence(&r.now().stopped_why), "while looking for the window: {}", r.info());
}
#[test] fn closing_the_app_lets_go() {
    let r = holding_now(0); r.m.finish(); assert!(r.clean(), "{}", r.info());
    for _ in 0..200 { if r.stage.working.load(SeqCst) == 0 { break; } ms(5); } assert_eq!((r.stage.working.load(SeqCst), r.stage.exact.load(SeqCst)), (0, 0));
}
#[test] fn a_dropped_macro_lets_go() {
    let Rig { stage, folder, m, .. } = &*std::mem::ManuallyDrop::new(holding_now(0)); drop(unsafe { std::ptr::read(m) });
    assert_eq!(stage.down(), 0); let _ = fs::remove_dir_all(folder);
}
#[test] fn a_release_that_windows_does_not_take() {
    // Windows takes no input while its lock screen is open.
    let r = holding_now(1); r.p().refuse_up = true; r.m.stop(); let n = r.stage.down(); ms(200); r.p().refuse_up = false; until_free(&r);
    assert!(n == 4 && r.clean(), "is sent again: {n} {}", r.info());
}
#[test] fn task_manager_in_front() {
    let r = rig(); r.write("x", 4000, &[HELD[0], HELD[1], HELD[2], HELD[3], "3000 up 11"]); let ((n, a), (later, b)) = (slot::<usize>(), slot::<Option<usize>>());
    r.at(1002.0, |_, s| { let mut p = s.p(); p.in_front = false; p.admin = true; }); r.at(1060.0, move |_, s| { put(&a, s.down()); s.p().admin = false; }); r.at(1060.1, move |_, s| put(&b, Some(s.down()))); r.at(1062.0, |_, s| s.p().in_front = true);
    r.play("x", 1, 1.0); assert!(get(&n) == 4 && get(&later) == Some(0) && r.clean() && r.stage.of(Do::Down).len() == 4, "lets go as soon as Windows takes it: {}", r.info());
    let r = holding_now(1); { let mut p = r.p(); p.in_front = false; p.admin = true; } ms(100); r.m.stop(); ms(200); let n = r.stage.down(); r.p().admin = false; until_free(&r);
    assert!(n == 4 && r.clean(), "also when it was stopped there: {n} {}", r.info());
}
#[test] fn a_key_that_the_user_holds_is_left() {
    let r = rig(); r.write("x", 4000, &["500 down 11", "3500 up 11"]); r.at(1002.0, |_, s| { let mut p = s.p(); p.in_front = false; p.user.push(W); }); r.at(1030.0, |_, s| { let mut p = s.p(); p.user.clear(); p.in_front = true; });
    r.play("x", 1, 1.0); let n = r.p().resent; assert!(n <= 3 && r.clean(), "{n} {}", r.info());
}
/// The last look before each press, without everything else that also looks.
#[test] fn the_last_look() {
    let s = FakeStage::new(); let f = Fingers::new(s.clone()); let (w, click) = (Act::new(Do::Down, W), Act { what: Do::Press, x: 200, y: 200, ..Act::default() });
    s.p().in_front = false; assert!(!f.make(w, false) && !f.make(click, true) && s.sent().is_empty() && f.empty(), "nothing is pressed when the game went away in the last moment");
    s.p().in_front = true; assert!(f.make(w, false) && f.make(click, true) && s.down() == 2 && !f.empty());
    f.close(); assert!(s.down() == 0 && !f.make(w, false) && !f.make(click, true) && s.sent().len() == 4 && f.empty() && s.p().wrong.is_empty(), "nothing is pressed after the end");
}
/// New here: an idle app costs nothing, so nothing of the work is left after it.
#[test] fn nothing_is_left_of_the_work() {
    let r = rig(); let n = |r: &Rig| (r.stage.working.load(SeqCst), r.stage.exact.load(SeqCst)); assert_eq!(n(&r), (0, 0));
    r.record_a(); assert_eq!(n(&r), (1, 0)); r.m.stop(); assert_eq!(n(&r), (0, 0));
    let (seen, a) = slot::<(i32, i32)>(); let t = r.p().t; r.at(t + 0.1, move |_, s| put(&a, (s.working.load(SeqCst), s.exact.load(SeqCst)))); r.play("Macro 1", 1, 1.0); assert_eq!((get(&seen), n(&r)), ((1, 1), (0, 0)));
    r.p().throw_at = Some(0); r.play("Macro 1", 1, 1.0); assert!(sentence(&r.now().stopped_why)); assert_eq!(n(&r), (0, 0), "also after an error");
}

// ------------------------------------------------------------ where it clicks
#[test] fn places_in_other_windows() {
    for b in [Area { x: 700, y: 300, w: 1000, h: 800 }, Area { x: -1500, y: -200, w: 500, h: 400 }, Area { x: 0, y: 0, w: 3000, h: 1200 }] {
        let r = rig(); r.write("x", 500, &["0 move 0 0", "50 press left 500 200", "80 release left 500 200", "100 press middle 999 799", "150 release middle 999 799"]); r.p().game = b; r.play("x", 1, 1.0);
        let p = r.stage.of(Do::Press); let most = if b.w == 1000 { 0 } else { 2 }; assert!(r.clean() && p.len() == 2 && p.iter().all(|s| s.there) && p[1].a.code == MIDDLE, "{}", r.info());
        assert!((p[0].a.x - b.x - b.w / 2).abs() <= most && (p[0].a.y - b.y - b.h / 4).abs() <= most && r.p().inside(p[1].a.x, p[1].a.y), "{b:?} {p:?}");
    }
}
#[test] fn plays_turns() {
    let r = rig(); r.write("x", 1000, &["100 press right 500 400", "200 turn 40 -7", "250 press left 500 400", "300 release left 500 400", "310 move 20 20", "400 turn 3 2", "500 release right 500 400", "600 move 10 10", "650 turn 5 5"]);
    r.p().game = Area { x: 0, y: 0, w: 2000, h: 1600 }; r.play("x", 1, 1.0); let (u, m, p) = (r.stage.of(Do::Turn), r.stage.of(Do::Move), r.stage.of(Do::Press));
    assert!(u.len() == 3 && (u[0].a.x, u[0].a.y) == (40, -7), "the way of a turn is played as it is, also in a larger window");
    assert!(m.len() == 1 && m[0].t > 1000.55 && p.len() == 2 && p[0].there && !p[1].there && r.stage.of(Do::Release).iter().all(|s| !s.there) && r.clean(), "the pointer is not put anywhere while the right button is held: {}", r.info());
}
#[test] fn a_macro_never_presses_the_hotkeys() {
    let r = rig(); r.m.set_own(&[VK_F8, CONTROL | 0x52]);
    r.write("x", 1000, &["0 down 42", "50 up 42", "100 down 1D", "120 down 13", "140 up 13", "160 up 1D", "200 down 13", "250 up 13", "300 down 38", "310 down 3E", "320 up 3E", "330 up 38"]);
    r.play("x", 1, 1.0); let k: Vec<i32> = r.stage.of(Do::Down).iter().map(|s| s.a.code).collect(); assert!(k == [CTRL, R, ALT_KEY] && r.clean(), "nor Alt+F4: {k:x?}"); assert_eq!(ALT, 0x40000);
}

// ------------------------------------------------------------ with the real clock
#[test] fn a_stop_in_a_long_pause() {
    let r = rig(); r.write("x", 600_000, &["50 down 11", "500000 up 11"]); r.p().real_time = true; r.m.play("x", 1, 1.0); ms(400);
    let n = r.stage.down(); let (w, m) = (Instant::now(), r.m.clone()); thread::spawn(move || m.stop()).join().unwrap(); let took = w.elapsed();
    assert!(n == 1 && r.clean() && r.now().mode == MacroMode::Idle && took.as_millis() < 50, "{took:?} {}", r.info());
    assert!(r.m.play("x", 1, 1.0).is_none() && r.now().mode == MacroMode::Playing, "and the next one can start at once"); ms(200); r.m.stop(); assert!(r.clean(), "{}", r.info());
}
#[test] fn real_presses_are_exact() {
    let r = rig(); let lines: Vec<String> = (1..=60).map(|n| format!("{} {} 11", n * 23, if n % 2 == 1 { "down" } else { "up" })).collect();
    r.write("x", 1500, &lines.iter().map(|s| &**s).collect::<Vec<_>>()); r.p().real_time = true; let (mut half, mut worst) = (99.0, 99.0);
    for _ in 0..4 {                               // a busy PC gets more tries: this asks what the engine can do
        r.p().all.clear(); r.play("x", 1, 1.0);
        // Against the middle one, so that one late first press does not count 60 times.
        let mut at: Vec<f64> = r.stage.sent().iter().enumerate().map(|(n, s)| s.t - n as f64 * 0.023).collect(); let all = at.clone(); at.sort_by(f64::total_cmp); let middle = at[at.len() / 2];
        let mut off: Vec<f64> = all.iter().map(|t| (t - middle).abs() * 1000.0).collect(); off.sort_by(f64::total_cmp); half = off[off.len() / 2]; worst = off[off.len() - 1];
        if half < 2.0 { break; }
    }
    println!("middle {half} ms, worst {worst} ms"); assert!(half < 2.0, "middle {half} ms, worst {worst} ms");
}
#[test] fn many_quick_stops() {
    let r = rig(); r.write("x", 200, &["0 down 11", "10 press left 5 5", "150 release left 5 5", "180 up 11"]); r.p().real_time = true;
    for n in 0..30 { r.m.play("x", 0, 3.0); ms(n % 7 * 5); let t: Vec<_> = (0..2).map(|_| { let m = r.m.clone(); thread::spawn(move || m.stop()) }).collect(); for x in t { x.join().unwrap(); } assert_eq!(r.stage.down(), 0); }
    assert!(r.clean() && r.now().mode == MacroMode::Idle, "{}", r.info());
}

// ------------------------------------------------------------ files
#[test] fn round_trip() {
    let r = rig(); r.m.record(); r.go(0.1); r.tap(W); r.tap(0x27); r.button(RIGHT, true); r.mouse(-9, 4, false); r.go(0.05); r.button(RIGHT, false); r.mouse(9, 9, true); r.go(0.02);
    for b in 0..5 { r.button(b, true); r.go(0.02); r.button(b, false); } r.wheel(120);
    let t = r.done(); let text = fs::read_to_string(r.path_of("Macro 1")).unwrap(); let mut again = vec![]; t.write(&mut again, &|c| r.ways.key_name(c)).unwrap();
    assert!(text.as_bytes() == again && t.acts.len() > 15 && t.inputs() == 9, "{} {}", t.acts.len(), t.inputs());
    assert!(["down 11 ; W\r\n", "press right 500 400", "turn -9 4"].iter().all(|s| text.contains(s)) && text.starts_with("Dao Protector macro"), "a person can read it: {text}"); assert_eq!(r.files(), 1);
}
/// New here: a file as the C# app writes it, letter by letter, and as an editor may save it.
#[test] fn files_of_the_old_app() {
    let old = "Dao Protector macro, version 1\r\n; Each line: milliseconds after the start, what happens, and where in the game (x and y).\r\n; Keys are written as their place on the keyboard. Everything after a ; is only a note.\r\nsize 1264 681\r\nlength 2500\r\n0 move 632 340\r\n100 down 11 ; W\r\n180 down E048 ; Nach-Oben\r\n200 up 11 ; W\r\n300 press side1 5 6\r\n310 release side1 5 6\r\n400 wheel -240 7 8\r\n500 turn -30 12\r\n";
    let r = rig(); r.write("x", 100, &[]);
    let mut wide = vec![0xFF, 0xFE]; wide.extend(old.encode_utf16().flat_map(u16::to_le_bytes)); let mut big = vec![0xFE, 0xFF]; big.extend(old.encode_utf16().flat_map(u16::to_be_bytes));
    for bytes in [old.as_bytes().to_vec(), [b"\xEF\xBB\xBF", old.as_bytes()].concat(), old.replace("\r\n", "\n").into_bytes(), old.replace("\r\n", "\r").into_bytes(), old.replace(' ', "  ").replacen("  ", " ", 4).into_bytes(), wide, big] {
        fs::write(r.path_of("x"), bytes).unwrap(); let t = r.read("x");
        assert!((t.length, t.w, t.h, t.acts.len(), t.inputs()) == (2500, 1264, 681, 8, 4) && t.acts[4] == Act { at: 300, what: Do::Press, code: 3, x: 5, y: 6 } && t.acts[6].code == -240 && t.acts[7].x == -30, "{t:?}");
        let name = |c| match c { 0x11 => "W".into(), 0xE048 => "Nach-Oben".into(), _ => String::new() };
        let mut b = vec![]; t.write(&mut b, &name).unwrap(); assert_eq!(String::from_utf8(b).unwrap(), old);
    }
}
#[test] fn damaged_files() {
    let r = rig(); let head = "Dao Protector macro, version 1\r\nsize 1000 800\r\nlength 1000\r\n"; let ok = "0 down 11\r\n10 up 11\r\n"; let h = |s: &str| format!("{head}{s}\r\n");
    let all = [
        ("nothing", String::new()), ("other text", "my shopping list\r\nmilk".into()), ("newer", head.replace("version 1", "version 2") + ok), ("no size", format!("Dao Protector macro, version 1\r\nlength 1000\r\n{ok}")), ("no length", format!("Dao Protector macro, version 1\r\nsize 1000 800\r\n{ok}")),
        ("no inputs", head.into()), ("only moves", h("0 move 1 1")), ("word", h("0 explode 11")), ("back in time", h("10 down 11\r\n5 up 11")), ("after the end", h("0 down 11\r\n1001 up 11")), ("minus", h("-5 down 11")),
        ("place outside", h("0 press left 1000 5")), ("place below 0", h("0 press left -1 5")), ("windows key", h("0 down E05B")), ("key 0", h("0 down 0")), ("large number", h("0 down 99999999999")), ("half a line", format!("{head}{ok}20 press le")), ("too many words", h("0 down 11 12")),
        ("button", h("0 press nose 5 5")), ("wheel", h("0 wheel 99999 5 5")), ("turn", h("0 down 11\r\n0 turn 99999999 0")), ("31 minutes", head.replace("length 1000", "length 1860000") + ok), ("length 0", head.replace("length 1000", "length 0") + ok), ("large window", head.replace("1000 800", "99999 800") + ok),
        ("binary", "MZ\0\0\x01\x02\u{ff}".into()), ("zeros", h("0 down 11") + &"\0".repeat(500)), ("plus", h("0 down +11")), ("no place", h("0 press")), ("short", h("0")), ("no key", h("0 down")),
    ];
    fs::create_dir_all(&r.folder).unwrap(); for (n, s) in &all { fs::write(r.path_of(n), s).unwrap(); }
    File::create(r.path_of("huge")).unwrap().set_len(20 << 20).unwrap();
    r.write("good", 100, &["0 down 11", "50 up 11"]); fs::write(r.folder.join("readme.md"), "x").unwrap(); r.m.rename("good", "fine");
    assert!(r.m.all().len() == 1 && r.m.all()[0].name == "fine", "only the good one is listed: {:?}", r.m.all());
    for n in all.iter().map(|a| a.0).chain(["huge"]) { let why = r.m.play(n, 1, 1.0); assert!(told(&why), "{n}: {why:?}"); }
    assert_eq!(r.m.play("back in time", 1, 1.0).unwrap(), "\"back in time\" is damaged in line 5, so it was not opened.");
    assert!(r.stage.sent().is_empty(), "nothing was pressed");
    put(&r.ways.locked, Some(r.path_of("fine"))); assert!(told(&r.m.play("fine", 1, 1.0)) && told(&r.m.rename("fine", "other")), "a file that is open elsewhere is refused and cannot be renamed");
    assert!(r.m.delete("zeros").is_none() && super::lock(&r.ways.binned).len() == 1, "a damaged one can still be deleted");
}
#[test] fn a_recording_that_cannot_be_saved() {
    let r = rig(); r.record_a(); r.in_the_way(); r.m.stop();
    let n = r.now(); assert!(n.mode == MacroMode::Idle && sentence(&n.stopped_why) && n.name.is_empty(), "{n:?}");
    assert!(told(&r.m.record()) && r.ears() == 1, "no new recording while the old one is not safe"); r.m.stop(); assert!(sentence(&r.now().stopped_why), "a stop that does not help keeps saying it");
    fs::remove_file(&r.folder).unwrap(); r.m.stop();
    let n = r.now(); assert!(n.name == "Macro 1" && n.stopped_why.is_empty() && n.text == "Saved as Macro 1." && keys(&r.saved()).len() == 2 && r.m.all().len() == 1, "the next stop saves it: {n:?}");
    r.m.stop(); assert_eq!(r.m.all().len(), 1, "only once");
}
#[test] fn it_is_saved_later() {
    let r = rig(); r.record_a(); r.in_the_way(); r.m.stop(); fs::remove_file(&r.folder).unwrap();
    assert!(r.m.record().is_none() && r.path_of("Macro 1").exists() && r.now().mode == MacroMode::Recording, "the next recording saves the old one first");
    r.go(0.1); r.tap(R); r.in_the_way(); r.m.stop(); fs::remove_file(&r.folder).unwrap(); r.m.finish(); assert_eq!(keys(&r.read("Macro 1"))[0].code, R, "so does closing the app");
    let r = rig(); r.record_a(); r.in_the_way(); r.m.stop(); fs::remove_file(&r.folder).unwrap(); r.write("x", 60000, &["0 down 11"]); r.p().real_time = true;
    let why = r.m.play("x", 1, 1.0); r.m.finish(); assert!(why.is_none() && r.path_of("Macro 1").exists() && r.clean(), "also while another macro plays: {}", r.info());
}
#[test] fn short_trouble_is_waited_out() {
    let r = rig(); r.record_a(); r.in_the_way(); let f = r.folder.clone(); let t = thread::spawn(move || { ms(150); fs::remove_file(f).unwrap(); }); r.m.stop(); t.join().unwrap();
    assert!(r.now().name == "Macro 1" && r.now().stopped_why.is_empty(), "{:?}", r.now());
}
#[test] fn hostile_files_hold_nothing_up() {
    // It took 49 seconds once. The limits leave room for a busy PC.
    for line in ["60000 down 1D", "60000 down 11", "60000 press left 5 5"] {
        let r = rig(); r.write("x", 60000, &vec![line; 120_000]); let w = Instant::now(); let why = r.m.play("x", 1, 1.0); let start = w.elapsed().as_secs_f64(); let ended = why.is_none() && r.idle(); let all = w.elapsed().as_secs_f64();
        assert!(ended && start < 5.0 && all < 20.0 && r.clean(), "{line}: {start} s to start, {all} s in all, {}", r.info());
    }
    let r = rig(); let lines: Vec<String> = (0..60000).flat_map(|n| { let k = n % 100 + 1; [format!("60000 down {:X}", if k == 0x54 { 1 } else { k }), "60000 down E01D".into()] }).collect();
    r.write("y", 60000, &lines.iter().map(|s| &**s).collect::<Vec<_>>()); let w = Instant::now(); assert_eq!(r.m.play("y", 1, 1.0), None); let start = w.elapsed().as_secs_f64(); r.idle(); assert!(start < 5.0 && r.clean(), "neither do all keys at once: {start} s");
}
#[test] fn a_dropped_in_file_appears() {
    let r = rig(); assert!(r.m.all().is_empty()); r.write("from a friend", 100, &["0 down 11"]);
    for _ in 0..60 { if !r.m.all().is_empty() { break; } ms(100); } assert_eq!(r.m.all().len(), 1);
}

// ------------------------------------------------------------ names
#[test] fn names() {
    let r = rig(); fs::create_dir_all(&r.folder).unwrap(); fs::write(r.path_of("Macro 1"), "something of the user").unwrap(); r.record_a(); r.m.stop();
    assert!(r.now().name == "Macro 2" && fs::read_to_string(r.path_of("Macro 1")).unwrap() == "something of the user", "a new recording never replaces a file");
    let to = |from: &str, name: &str, becomes: &str| { assert_eq!(r.m.rename(from, name), None); let all = r.m.all(); assert!(all.len() == 1 && all[0].name == becomes && r.path_of(becomes).exists(), "{name}: {all:?}"); };
    to("macro 2", "Farm Qi", "Farm Qi"); assert_eq!(r.now().name, "Farm Qi", "the status goes on to use the right name");
    to("Farm Qi", "FARM qi", "FARM qi"); to("FARM qi", "FARM qi", "FARM qi"); to("FARM qi", "  a<b>:c\"/\\|?*\t  d. ", "abc d"); to("abc d", "..\\..\\evil", "evil"); assert_eq!(r.files(), 2, "no way out of the folder");
    let x = "x".repeat(40); to("evil", &"x".repeat(60), &x); to(&x, "abc\u{202E}txt\u{200B}", "abctxt"); to("abctxt", "\u{4fee}\u{70bc} \u{e4}", "\u{4fee}\u{70bc} \u{e4}"); to("\u{4fee}\u{70bc} \u{e4}", "x", "x");
    for n in ["", "   ", "...", "???", "con", "CON", "nul", "Com1", "lpt9", "con.txt", "aux ", "COM\u{b9}", "conin$", "Macro 1"] { let why = r.m.rename("x", n); assert!(told(&why) && r.path_of("x").exists(), "{n}: {why:?}"); }
    assert!(told(&r.m.rename("nope", "y")) && ["nope", "..\\x", ""].iter().all(|n| told(&r.m.delete(n))), "no such macro");
    r.ways.no_bin.store(true, SeqCst); assert!(told(&r.m.delete("x")) && r.m.all().len() == 1, "a delete that does not work is told");
    r.ways.no_bin.store(false, SeqCst); assert!(r.m.delete("X").is_none() && get(&r.ways.binned) == [r.path_of("x")] && r.m.all().is_empty(), "delete goes to the Recycle Bin");
}
#[test] fn sorted_as_a_person_would() {
    let r = rig(); for n in ["Macro 10", "Macro 2", "a", "Zed"] { r.write(n, 100, &["0 down 11"]); } r.m.rename("Zed", "Zed 1");
    assert_eq!(r.m.all().iter().map(|m| &*m.name).collect::<Vec<_>>(), ["a", "Macro 2", "Macro 10", "Zed 1"]);
}
