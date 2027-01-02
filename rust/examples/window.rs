//! The window with a pretend watcher and pretend macros, and made-up numbers. It never looks at a game, presses a key in it or sends anything.
//!   window                                the window itself, to try it
//!   window pictures FOLDER SCALE [THEME]  a picture of each page in each theme, for example: window pictures out 150
//!   window drive                          a pretend mouse clicks through the real window, to see it move
//!   window measure THEME SECONDS [WHAT]   how much the window draws and how much processor time it needs. WHAT: watch, still (Performance Mode), back, hidden, covered, idle, macro
#[cfg(not(windows))] fn main() { eprintln!("This example is for Windows."); }
#[cfg(windows)] use dao::{contract, rules};
#[cfg(windows)] mod pretend;
#[cfg(windows)] fn main() { app::main() }
#[cfg(windows)]
mod app {
    use super::{contract::{self, MacroStatus}, pretend::{days, gain, state, tape, turn, Echo, Gaze, Hour}, rules::{Time, SECOND}};
    use dao::{picture::Picture, win::{gfx, run, secret::SEAL, window::{sw, tab, Id, Win}}, window::{brain::{Brain, Number, Page, Switch, CULTIVATE, MIMIC}, settings::Settings}};
    use std::{cell::Cell, path::{Path, PathBuf}, rc::Rc, sync::Arc, time::{Duration, Instant}};
    const LINK: &str = "https://discord.com/api/webhooks/111/secret-One_1"; const DAY: Time = 20_458 * contract::DAY + 12 * 3600 * SECOND;

    fn folder() -> PathBuf { let d = std::env::temp_dir().join(format!("dao-window-example-{}", std::process::id())); std::fs::create_dir_all(&d).unwrap(); let _ = std::fs::remove_file(d.join("settings.txt")); d }
    pub fn main() {
        let a: Vec<String> = std::env::args().skip(1).collect(); let arg = |n: usize| a.get(n).map(String::as_str).unwrap_or("");
        match arg(0) { "pictures" => { gfx::start().unwrap(); let out = Path::new(arg(1)); std::fs::create_dir_all(out).unwrap(); for t in 0..6 { if arg(3).is_empty() || arg(3) == t.to_string() { pictures(out, arg(2).parse().unwrap(), t); } } } "drive" => drive(), "measure" => measure(arg(1).parse().unwrap(), arg(2).parse().unwrap(), arg(3)), _ => try_it() }
    }

    /// The window without Windows around it, in a time of its own.
    struct Bench { w: Win, g: Arc<Gaze>, m: Arc<Echo>, t: Rc<Cell<f64>>, hour: Hour }
    impl Bench {
        fn open(theme: usize, k: f32, lines: &str) -> Bench {
            let file = folder().join("settings.txt"); std::fs::write(&file, format!("theme {}\r\n{lines}", dao::window::settings::THEMES[theme].to_lowercase())).unwrap(); let hour = Hour::default(); let (g, m) = (Arc::new(Gaze { hour: hour.clone(), ..Default::default() }), Arc::new(Echo::default())); let t = Rc::new(Cell::new(100.0)); let (t2, h2) = (t.clone(), hour.clone());
            dao::win::ink::set_cold(false); let b = Brain::new(g.clone(), m.clone(), Settings::load(&file, SEAL)); let w = Win::new(b, Box::new(move || { let now = DAY + (t2.get() * 1000.0) as i64; h2.set(now); (t2.get(), now) }), Some(k)); let mut a = Bench { w, g, m, t, hour }; a.w.refresh(); a
        }
        fn after(&mut self, s: f64) { self.t.set(self.t.get() + s); self.w.refresh(); while self.w.gliding() && s > 1.0 { self.t.set(self.t.get() + 0.05); self.w.glide(); } }
        fn now(&self) -> Time { self.hour.now() }
        fn on(&mut self, s: Switch) { if !self.w.b.on(s) { self.w.click(sw(s)); } }
        fn start(&mut self) { self.w.click(Id::Start); }
        /// As if it had watched for a while. Then this look comes: `ago` seconds after the last gain, or an alert.
        fn train(&mut self, what: &str, ago: i64, alert: bool) {
            self.g.with(|e| { e.lit = [Some(true), Some(false), Some(true), Some(true)]; e.left = Some((3 * 60 + 12) * 60_000); }); self.w.b.type_link(LINK); self.on(Switch::Afk); self.start();
            for n in 0..84 { self.t.set(self.t.get() + 1.0); let now = DAY + (self.t.get() * 1000.0) as i64; self.g.look(gain(now, what, (n % 13 == 5) as i64)); self.w.refresh(); }
            let now = DAY + (self.t.get() * 1000.0) as i64; let mut s = gain(now, what, ago); if alert { s.alerted = true; s.alerts = 1; s.text = "Not cultivating. Alert sent.".into(); } self.g.look(s); self.w.refresh(); self.calm();
        }
        fn calm(&mut self) { for _ in 0..40 { self.t.set(self.t.get() + 0.033); self.w.refresh(); } while self.w.gliding() { self.t.set(self.t.get() + 0.033); self.w.glide(); } self.w.refresh(); self.w.frame(); }
        fn save(&mut self, to: &Path) { self.calm(); save(&self.w.picture(), to); }
    }
    fn save(p: &Picture, to: &Path) { let mut e = png::Encoder::new(std::fs::File::create(to).unwrap(), p.w as u32, p.h as u32); e.set_color(png::ColorType::Rgb); e.write_header().unwrap().write_image_data(&p.data.chunks(4).flat_map(|c| [c[2], c[1], c[0]]).collect::<Vec<_>>()).unwrap(); }

    /// The same moments as in the pictures of the original.
    fn pictures(out: &Path, size: u32, theme: usize) {
        let k = size as f32 / 100.0; let (body, qi) = ("+12.6Sx Physique", "+35.2Sx Qi"); let of = |name: &str, lines: &str, show: &dyn Fn(&mut Bench)| { let mut a = Bench::open(theme, k, lines); show(&mut a); a.save(&out.join(format!("theme{theme}-{name}-{size}.png"))); };
        of("01-watch", "", &|a| a.train(body, 0, false));
        of("02-pills", "", &|a| { for s in [Switch::Feed, Switch::Wish(0), Switch::Wish(2), Switch::Wish(3)] { a.on(s); } a.g.with(|e| e.pill_words = "NO SERVER 2X".into()); a.train(qi, 0, false); a.w.click(tab(Page::Feeding)); });
        of("03-auto", "", &|a| { for s in [Switch::Claim, Switch::Herbs, Switch::Stats] { a.on(s); } a.g.with(|e| { e.claim_words = "NEXT IN 2:15".into(); e.herb_words = "READY IN 7:11".into(); }); a.train(body, 0, false); let n = a.now(); a.g.with(|e| e.card = Some(n + 107 * 60 * SECOND)); a.w.click(tab(Page::Messages)); });
        of("04-totals", "", &|a| { a.g.with(|e| e.week = days(20_458)); a.on(Switch::Daily); a.train(body, 0, false); a.w.click(tab(Page::Sums)); });
        of("05-discord", "", &|a| { a.train(qi, 0, false); a.w.click(tab(Page::Discord)); });
        of("05-discord-field", "", &|a| { a.w.click(tab(Page::Discord)); a.w.active = true; a.w.b.type_ping("somebody"); a.w.b.link_focused = true; for c in "https://example.test/hidden".chars() { let at = a.w.bounds(Id::Link).unwrap(); if c == 'h' { a.w.mouse_down(at.x + 2, at.y + 5, false, false); a.w.mouse_up(at.x + 2, at.y + 5); } a.w.letter(c); } });
        let (w1, w2) = if theme == 0 { (qi, body) } else { (body, qi) }; of("06-waning", "", &|a| a.train(w1, 31, false)); of("07-almost", "", &|a| a.train(w2, 50, false)); of("08-stopped", "", &|a| a.train(body, 75, true));
        of("09-paused", "", &|a| { a.train(body, 0, false); a.w.click(Id::Pause); a.after(28.0); }); of("10-idle", "", &|_| {}); of("11-linking", "", &|a| a.start());
        let farm = ["Farm Loop", "Boss Rotation", "Daily Quests"]; of("18-macro", "mode macro\r\nmacro rounds 10\r\nmacro name Farm Loop", &|a| { a.m.add(&farm); a.start(); a.m.with(|m| m.see = turn(3, 10, 9000, false)); });
        of("19-macros", "mode macro", &|a| { a.m.add(&["Alchemy Walk", "Boss Rotation", "Daily Quests", "Farm Loop", "Night Run"]); a.after(0.1); a.w.click(tab(Page::Shelf)); }); of("20-record", "mode macro", &|a| { a.w.click(Id::Rec); a.m.with(|m| m.see = tape(23000, 41, false)); });
        of("20-macro-idle", "mode macro", &|a| { a.m.add(&farm); }); of("20-macro-waits", "mode macro", &|a| { a.m.add(&farm); a.start(); }); of("20-macro-done", "mode macro", &|a| { a.m.add(&farm); a.start(); a.m.with(|m| m.see = turn(3, 3, 23900, false)); a.after(0.1); a.m.end(""); a.after(2.0); }); of("20-macro-stopped", "mode macro", &|a| { a.m.add(&farm); a.start(); a.m.end("Roblox was closed, so the macro stopped."); });
        of("20-rename", "mode macro", &|a| { a.m.add(&farm); a.after(0.1); a.w.click(tab(Page::Shelf)); a.w.active = true; a.w.click(Id::Rename); });
        of("21-settings", "", &|a| { a.w.click(Id::Gear); }); for n in 0..3 { of(&format!("22-tips{n}"), "", &|a| { a.w.click(Id::Gear); a.w.click(Id::Hints); a.w.click(Id::Topic(n)); }); }
        of("25-small-watch", "", &|a| { a.train(body, 0, false); a.w.click(Id::Shape); }); of("26-small-qi", "", &|a| { a.train(qi, 0, false); a.w.click(Id::Shape); for _ in 0..900 { a.t.set(a.t.get() + 0.033); a.w.refresh(); } }); of("28-small-macro", "mode macro", &|a| { a.m.add(&["Farm Loop"]); a.start(); a.m.with(|m| m.see = turn(3, 10, 9000, false)); a.after(0.1); a.w.click(Id::Shape); }); of("29-small-idle", "small on", &|_| {});
        let p = dao::win::layer::Bubble::picture(dao::win::window::INFOS[8].1, dao::win::window::INFOS[8].2, k); save(&p.picture(), &out.join(format!("theme{theme}-30-bubble-{size}.png"))); let _ = (CULTIVATE, MIMIC, Number::Seconds, state as fn(Time) -> contract::State, MacroStatus::default());
        println!("theme {theme} at {size}");
    }

    /// A watcher that trains: one gain a second, and now and then none for a while.
    fn train(g: Arc<Gaze>) { std::thread::spawn(move || { let mut n = 0i64; loop { std::thread::sleep(Duration::from_secs(1)); n += 1; let now = run::local_time(); g.hour.set(now); let quiet = n % 40 - 20; if g.with(|e| e.on) { g.look(gain(now, if n / 120 % 2 == 0 { "+12.6Sx Physique" } else { "+35.2Sx Qi" }, quiet.max(0))); } } }); }
    fn try_it() {
        let (g, m) = (Arc::new(Gaze::default()), Arc::new(Echo::default())); g.hour.set(run::local_time()); m.add(&["Farm Loop", "Boss Rotation", "Daily Quests", "Herb Run", "Sell All"]); g.with(|e| { e.week = days(run::local_time() / contract::DAY); e.lit = [Some(true), Some(false), Some(true), None]; e.left = Some(11_520_000); }); train(g.clone()); run::open(g, m, &folder(), None, |_| {}).unwrap();
    }
    /// Clicks at places of the large window at 100 %, one every two seconds.
    fn drive() {
        let (g, m) = (Arc::new(Gaze::default()), Arc::new(Echo::default())); g.hour.set(run::local_time()); m.add(&["Farm Loop", "Boss Rotation", "Daily Quests", "Herb Run", "Sell All"]); g.with(|e| { e.week = days(run::local_time() / contract::DAY); e.lit = [Some(true), Some(false), Some(true), None]; }); train(g.clone()); let (g2, m2) = (g.clone(), m.clone());
        run::open(g, m, &folder(), Some(1.0), move |h| { std::thread::spawn(move || { for (x, y, what) in [(117, 691, "Start"), (129, 493, "Pills"), (30, 613, "Wait for Boosts"), (390, 493, "Discord"), (270, 537, "the field"), (395, 63, "Macro"), (1000, 493, "Macros"), (117, 691, "play"), (117, 691, "stop"), (261, 22, "settings"), (341, 166, "Talisman"), (59, 61, "Back"), (337, 22, "small"), (291, 28, "large"), (375, 22, "minimize")] { std::thread::sleep(Duration::from_secs(2)); run::test_click(h, x, y); std::thread::sleep(Duration::from_millis(100)); println!("{what}: watch {} macro {:?}", g2.with(|e| e.on), m2.with(|m| m.see.mode)); } std::thread::sleep(Duration::from_secs(3)); std::process::exit(0); }); }).unwrap();
    }
    /// Draws nothing that a user would not see: the real window on the screen, with its own timers.
    fn measure(theme: usize, seconds: u64, what: &str) {
        let d = folder(); std::fs::write(d.join("settings.txt"), format!("theme {}\r\n{}{}", dao::window::settings::THEMES[theme].to_lowercase(), if what == "still" { "performance on\r\n" } else { "" }, if what == "macro" { "mode macro\r\n" } else { "" })).unwrap();
        let (g, m) = (Arc::new(Gaze::default()), Arc::new(Echo::default())); m.add(&["Farm Loop"]); g.hour.set(run::local_time()); if what != "idle" && what != "macro" { use contract::Watcher; g.set_on(true); g.look(gain(run::local_time(), "+12.6Sx Physique", 0)); }
        // A gain every five seconds, as in the game.
        let g2 = g.clone(); std::thread::spawn(move || for n in 1.. { std::thread::sleep(Duration::from_secs(1)); let now = run::local_time(); g2.hour.set(now); if g2.with(|e| e.on) { g2.look(gain(now, "+12.6Sx Physique", n % 5)); } }); let what = what.to_string();
        run::open(g, m.clone(), &d, None, move |h| { std::thread::spawn(move || { run::test_state(h, &what, &|| { use contract::Macros; m.play("Farm Loop", 0, 1.0); m.with(|m| m.see = turn(3, 0, 9000, false)); }); std::thread::sleep(Duration::from_secs(3)); let (a, c) = (run::used(), Instant::now()); std::thread::sleep(Duration::from_secs(seconds)); let (b, s) = (run::used(), c.elapsed().as_secs_f64());
            println!("theme {theme} {what}: {:.1} pictures, {:.1} looks and {:.1} copies to the screen a second, {:.2} % of one processor", (b.1[0] - a.1[0]) as f64 / s, (b.1[1] - a.1[1]) as f64 / s, (b.1[2] - a.1[2]) as f64 / s, (b.0 - a.0) * 100.0 / s); std::process::exit(0); }); }).unwrap();
    }
}
