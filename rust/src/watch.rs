//! The watch: looks at the game once a second until it is stopped, tells what it sees, sends alerts, clicks against the idle kick and goes back to training.
//! It knows the game and the internet only through `Game` and `Post`, so a test can pretend both, and the clock too.
use crate::{contract::{State, DAY}, discord::{self, Shot}, picture::Picture, popups::{self, Steady}, rules::*, toolbar::{self, Training}};
use std::{sync::{Arc, Condvar, Mutex, MutexGuard}, thread, time::Duration};

/// The game as the watch sees and touches it. It is made on the thread of the watch and stays there. `wanted` is asked again right before a press.
pub trait Game {
    fn now(&self) -> Time;
    /// The window of the game, or 0, and the window in front.
    fn window(&mut self) -> isize; fn front(&self) -> isize;
    fn take(&mut self) -> Result<Result<Picture, View>, String>;
    fn gain(&mut self, p: &Picture) -> Option<String>; fn text(&mut self, p: &Picture) -> String;
    fn click(&mut self, wanted: &dyn Fn() -> bool) -> bool; fn press(&mut self, at: (f64, f64), wanted: &dyn Fn() -> bool) -> bool;
    /// Nobody uses mouse and keyboard; someone uses the game; someone walks in it.
    fn quiet(&self) -> bool; fn playing(&mut self) -> bool; fn walks(&mut self) -> bool;
}
/// Link, message and picture. None when it arrived, otherwise what went wrong.
pub type Post = Arc<dyn Fn(&str, &str, Option<&Shot>) -> Option<String> + Send + Sync>;

/// What one look brought, for the visits to the menus of the game.
pub struct Glance { pub now: Time, pub quiet: bool, /** Nothing speaks against a visit. */ pub free: bool, /** What is trained at this moment, by a gain in this look. */ pub trains: Option<&'static str>,
    /** What was trained within the last seconds. */ pub lately: Option<&'static str>, pub kind: Option<&'static str>, pub gain: Option<String>, pub training: bool, pub session: i64, pub stops: u32, pub restarts: u32 }
/// The visits to the menus: pills, boosts, garden, rewards, status card and totals.
pub trait Errands<G: ?Sized>: Send {
    /// At every look, for the totals. Someone plays. The training stopped, or was started again from here.
    fn look(&mut self, g: &Glance); fn played(&mut self, now: Time); fn stopped(&mut self, now: Time); fn restarted(&mut self, now: Time);
    /// What to say while the next visit goes on, or None when none is due.
    fn due(&mut self, g: &Glance) -> Option<String>;
    /// Makes it. False when the user came back.
    fn go(&mut self, g: &Glance, game: &mut G, wanted: &dyn Fn() -> bool) -> bool;
    /// Closes what a visit has left open in the game. True: nothing is open any more.
    fn clear(&mut self, game: &mut G, wanted: &dyn Fn() -> bool) -> bool;
    /// Why the newest card did not arrive.
    fn trouble(&self) -> Option<String> { None }
}
/// None of them.
pub struct NoErrands;
impl<G: ?Sized> Errands<G> for NoErrands { fn look(&mut self, _: &Glance) {} fn played(&mut self, _: Time) {} fn stopped(&mut self, _: Time) {} fn restarted(&mut self, _: Time) {} fn due(&mut self, _: &Glance) -> Option<String> { None } fn go(&mut self, _: &Glance, _: &mut G, _: &dyn Fn() -> bool) -> bool { false } fn clear(&mut self, _: &mut G, _: &dyn Fn() -> bool) -> bool { true } }

/// Days since 1970-01-01.
pub fn days(y: i64, m: i64, d: i64) -> i64 { let (y, m) = if m > 2 { (y, m - 3) } else { (y - 1, m + 9) }; let (era, yoe) = (y.div_euclid(400), y.rem_euclid(400)); era * 146_097 + yoe * 365 + yoe / 4 - yoe / 100 + (153 * m + 2) / 5 + d - 1 - 719_468 }
/// "3:04:05 PM"
pub fn clock(t: Time) -> String { let s = t.rem_euclid(DAY) / 1000; let h = s / 3600; format!("{}:{:02}:{:02} {}", (h + 11) % 12 + 1, s / 60 % 60, s % 60, if h < 12 { "AM" } else { "PM" }) }
fn lock<T>(m: &Mutex<T>) -> MutexGuard<'_, T> { m.lock().unwrap_or_else(|e| e.into_inner()) }

/// Ends the watch at once, also while something waits.
#[derive(Default)] pub struct Stop { on: Mutex<bool>, bell: Condvar }
impl Stop {
    pub fn set(&self) { *lock(&self.on) = true; self.bell.notify_all(); }
    pub fn is(&self) -> bool { *lock(&self.on) }
    /// True when it was stopped meanwhile.
    pub fn wait(&self, ms: u64) -> bool { *self.bell.wait_timeout_while(lock(&self.on), Duration::from_millis(ms), |on| !*on).unwrap_or_else(|e| e.into_inner()).0 }
}

struct Message { alert: Alert, gone: bool, last: Option<(String, String)>, seconds: i64, shot: Option<Shot> }
#[derive(Default)] struct Mailbox { link: String, ping: String, /** Counts the messages, so that an old one is not tried again after a newer one. */ newest: u32, open: Option<Arc<Message>>, unsent: Option<String>, arrived: bool }
/// Brings the alerts to Discord in the background, and again when the internet is gone for a moment.
#[derive(Clone)] pub struct Mail { post: Post, stop: Arc<Stop>, gate: Arc<Mutex<Mailbox>>, again: u64 }
impl Mail {
    /// `again`: milliseconds between two tries.
    pub fn new(post: Post, stop: Arc<Stop>, again: u64) -> Self { Mail { post, stop, gate: Default::default(), again } }
    /// An alert that did not arrive yet goes to a new link at once.
    pub fn reach(&self, link: &str, ping: &str) { let mut m = lock(&self.gate); m.ping = ping.into(); if m.link != link { m.link = link.into(); m.newest += 1; m.unsent = None; self.deliver(&m); } }
    fn send(&self, message: Message) {
        let mut m = lock(&self.gate); m.newest += 1; m.arrived = false;
        // Without a link nobody got the alert, so nobody needs to hear later that it is over.
        m.open = if message.alert == Alert::Back && m.link.is_empty() { None } else { Some(Arc::new(message)) }; self.deliver(&m);
    }
    /// The alert is over without a word. If it did not arrive yet, it never will.
    fn forget(&self) { let mut m = lock(&self.gate); m.newest += 1; m.open = None; m.unsent = None; m.arrived = false; }
    fn deliver(&self, m: &Mailbox) {
        let Some(message) = m.open.clone() else { return }; if m.link.is_empty() { return; }
        let (me, mine) = (self.clone(), m.newest);
        let _ = thread::Builder::new().name("Discord".into()).spawn(move || for _ in 0..20 {
            let (to, body) = { let m = lock(&me.gate); if mine != m.newest || me.stop.is() { return; } (m.link.clone(), discord::alert(message.alert, message.gone, message.last.as_ref().map(|(a, b)| (a.as_str(), b.as_str())), message.seconds, &m.ping)) };
            let bad = (me.post)(&to, &body, message.shot.as_ref());
            { let mut m = lock(&me.gate); if mine != m.newest { return; } m.arrived = bad.is_none(); m.unsent = bad; if m.arrived { m.open = None; return; } }
            if me.stop.wait(me.again) { return; }
        });
    }
    fn about(&self, alerted: bool) -> Option<String> { let m = lock(&self.gate); m.unsent.clone().or_else(|| alerted.then(|| if m.arrived { "Alert sent." } else if m.link.is_empty() { "The alert shows only here, nothing is sent to Discord." } else { "Sending the alert…" }.into())) }
}

/// What the window can change while the watch runs.
#[derive(Clone)] pub struct Control { pub afk: Arc<Mutex<AntiAfk>>, pub pause: Arc<Mutex<Pause>>, pub visit: Arc<Mutex<Visit>>, pub stop: Arc<Stop>, /** A macro plays or records in the game, so nothing may be pressed there. */ pub busy: Busy }
impl Default for Control { fn default() -> Self { Control { afk: Default::default(), pause: Default::default(), visit: Default::default(), stop: Default::default(), busy: Arc::new(|| false) } } }
pub type Busy = Arc<dyn Fn() -> bool + Send + Sync>;

pub struct Runner<G: Game + ?Sized, E: Errands<G>> {
    seconds: i64, control: Control, mail: Mail, errands: E, watch: Watch, steady: Steady, resume: Resume, left: Leftover, last: Option<(Picture, Time)>,
    began: Time, lately: Time, alerts: u32, stops: u32, restarts: u32, rested: bool, /** A macro ran at the last look. */ brewed: bool,
    /// `stopped`: until the next gain. `pressed`: this started it again. `ours`: a visit may have stopped it, so that is no stop.
    stopped: bool, pressed: bool, ours: bool, game: std::marker::PhantomData<fn(&G)>,
}
impl<G: Game + ?Sized, E: Errands<G>> Runner<G, E> {
    pub fn new(now: Time, seconds: i64, control: Control, mail: Mail, errands: E) -> Self {
        Runner { seconds, control, mail, errands, watch: Watch::new(now, seconds * SECOND), steady: Steady::default(), resume: Resume::default(), left: Leftover::default(), last: None, began: now, lately: Time::MIN / 4, alerts: 0, stops: 0, restarts: 0, rested: false, brewed: false, stopped: false, pressed: false, ours: false, game: Default::default() }
    }
    /// Until it is stopped.
    pub fn run(mut self, game: &mut G, tell: &dyn Fn(State)) {
        loop {
            self.look(game, tell);
            // A second between two looks. Meanwhile it looks for steps, because half a second of walking counts.
            for _ in 0..4 { if self.control.stop.wait(250) { return; } let walks = game.walks() && !(self.control.busy)(); lock(&self.control.pause).walk(game.now(), walks); }
        }
    }
    /// A visit brings the game to the front, and that is not the user.
    fn visit<T>(&mut self, game: &mut G, work: impl FnOnce(&mut Self, &mut G) -> T) -> T {
        let (h, front) = (game.window(), game.front()); lock(&self.control.visit).begin(h, front); let done = work(self, game);
        // Asked at once, so that a user who comes back soon after it is not taken for the visit.
        let (now, front) = (game.now(), game.front()); let mut v = lock(&self.control.visit); v.end(now); v.on(now, front); done
    }
    /// One look at the game and what follows from it.
    pub fn look(&mut self, game: &mut G, tell: &dyn Fn(State)) {
        let (control, mut view, mut seen, mut lost, mut trouble, mut square) = (self.control.clone(), View::NoGain, None, false, None, None);
        match game.take() {
            Err(e) => trouble = Some(format!("Could not look at the game: {e}")),
            Ok(Err(v)) => view = v,
            Ok(Ok(p)) => {
                let now = game.now(); seen = game.gain(&p); let gone = now - self.watch.since();
                if seen.is_some() { view = View::Gain; } else {
                    if let Some(kind) = self.steady.kind { if lock(&control.afk).on() && gone >= 4 * SECOND { square = Some((toolbar::find(&p, kind), p.w, p.h)); } }
                    if !self.watch.alerted() && gone >= self.seconds * SECOND { lost = popups::is_disconnected(&game.text(&p)); }
                }
                self.last = Some((p, now));
            }
        }
        // A look can take a while. Nothing is sent or clicked after Stop.
        if control.stop.is() { return; }
        let now = game.now();
        if let Some(line) = &seen {
            self.steady.add(line); self.resume.fresh(); self.lately = now; self.left.gained();
            if self.stopped && self.pressed { self.restarts += 1; self.errands.restarted(now); } (self.stopped, self.pressed, self.ours) = (false, false, false);
        }
        let gain = self.steady.gain.clone(); let hidden = matches!(view, View::Minimized | View::Closed);
        let (paused, walked) = { let p = lock(&control.pause); (p.on(now), p.walked()) };
        // What stopped meanwhile was no stop, and the way back to training begins anew.
        if paused { self.ours = true; } else if self.rested { self.resume.fresh(); } self.rested = paused;
        let mut alert = Alert::None;
        if paused { if self.watch.alerted() { self.mail.forget(); } self.watch.hold(now); } else { alert = self.watch.look(now, view, false); }
        if alert != Alert::None {
            if alert != Alert::Back { self.alerts += 1; if !self.stopped { self.stopped = true; self.stops += 1; self.errands.stopped(now); } }
            let shot = self.last.as_ref().and_then(|(p, at)| Shot::of(p, (hidden || now - at > 5 * SECOND).then(|| format!("The last picture I took, at {}", clock(*at)))));
            self.mail.send(Message { alert, gone: lost, last: gain.clone().map(|g| (g, clock(self.watch.last_gain()))), seconds: self.seconds, shot });
        }
        self.keep_awake(game);
        let mut back = match square { Some((s, w, h)) if !paused && !lost => self.back(game, s, w, h), _ => None };
        let now = game.now(); let quiet = (now - self.watch.since()) / SECOND; let about = if paused { None } else { self.mail.about(self.watch.alerted()) };
        let mut text = if paused { if walked { "You are walking, so it is paused." } else { "Paused." }.to_string() } else if let Some(t) = trouble { t } else if view == View::Closed { "Roblox is not open.".into() } else if view == View::Minimized { "Roblox is minimized. Open its window.".into() }
            else if seen.is_some() || gain.is_some() && now - self.watch.last_gain() < 5 * SECOND { gain.as_ref().map_or("Cultivating.".into(), |g| format!("Cultivating: {g}")) } else if self.watch.alerted() { "Not cultivating.".into() } else { format!("No gain seen for {quiet} seconds.") };
        // There is room for two sentences.
        if back.is_none() { back = self.errands.trouble(); if about.is_none() { if let Some(b) = &back { text = format!("{text} {b}"); } } } else if about.as_deref().is_none_or(|a| a == "Alert sent.") { text = format!("{text} {}", back.unwrap_or_default()); }
        if let Some(a) = &about { text = format!("{text} {a}"); }
        let (next_click, click_fails) = { let a = lock(&control.afk); (a.next(), a.fails()) };
        let state = State { text, gain: gain.clone(), kind: self.steady.kind, good: !paused && !hidden && quiet < 5 && about.is_none(), alerted: self.watch.alerted() && !paused, seen: seen.is_some(), view, last_gain: self.watch.since(), alerts: self.alerts, next_click, click_fails, paused };
        tell(state.clone());
        // A pill runs out whether one trains or not, so only a gain just now counts as training. A gain shows only every few seconds.
        let g = Glance { now, quiet: game.quiet(), free: !paused && view != View::Closed && !lost, trains: if view == View::Gain && !paused { self.steady.kind } else { None }, lately: if now - self.lately < 8 * SECOND { self.steady.kind } else { None }, kind: self.steady.kind, gain, training: !hidden && quiet < 8, session: now - self.began, stops: self.stops, restarts: self.restarts };
        self.errands.look(&g);
        if !g.free || game.window() == 0 { return; }
        let (c, n) = (control.clone(), NowOf::new(now)); let wanted = move || !c.stop.is() && !lock(&c.pause).on(n.now()) && !(c.busy)();
        if self.left.due(now, g.quiet) {
            if (control.busy)() { return; }
            tell(State { text: "Closing what is still open in the game.".into(), ..state }); let done = self.visit(game, |me, game| me.errands.clear(game, &wanted));
            self.left.tried(game.now(), done); if done && !self.watch.alerted() { self.watch.hold(game.now()); }
        } else if let Some(text) = self.errands.due(&g) {
            if (control.busy)() { return; }
            tell(State { text, ..state }); let done = self.visit(game, |me, game| me.errands.go(&g, game, &wanted));
            // Nobody could see a gain behind the open menus.
            let now = game.now(); self.ours = true; self.left.visited(now); if done { lock(&control.afk).used(now); } if !self.watch.alerted() { self.watch.hold(now); }
        }
    }
    fn keep_awake(&mut self, game: &mut G) {
        // One look longer than the macro itself, so that the pause after it is never too short.
        let busy = (self.control.busy)(); if busy || self.brewed { lock(&self.control.afk).wait(game.now()); } self.brewed = busy;
        if game.window() == 0 { return; } let (now, playing, c) = (game.now(), game.playing(), self.control.clone());
        if playing { self.left.played(now); self.errands.played(now); }
        if !lock(&c.afk).on() { return; }
        // Who plays may have stopped the training to do something else, so that counts at every look.
        if playing { lock(&c.afk).used(now); self.resume.played(now); return; }
        let due = lock(&c.afk).due(now, game.quiet()); if !due { return; }
        let done = self.visit(game, |me, game| { let c = me.control.clone(); game.click(&move || !c.stop.is() && !(c.busy)()) });
        let now = game.now(); let mut a = lock(&c.afk); if done { a.used(now) } else if (c.busy)() { a.wait(now) } else { a.failed(now) }
    }
    /// Goes back to training when that stopped. Gives what to say about it.
    fn back(&mut self, game: &mut G, s: toolbar::Square, w: i32, h: i32) -> Option<String> {
        let (kind, last, now) = (self.steady.kind?, self.watch.since(), game.now()); if game.window() == 0 || (self.control.busy)() { return None; }
        // A golden square trains already, and a press would stop it.
        if s.is == Training::Off && self.resume.due(now, last, game.quiet()) {
            let (c, n) = (self.control.clone(), NowOf::new(now)); let done = self.visit(game, |_, game| game.press(((s.x as f64 + 0.5) / w as f64, (s.y as f64 + 0.5) / h as f64), &move || !c.stop.is() && !lock(&c.pause).on(n.now()) && !(c.busy)()));
            let now = game.now(); self.resume.tried(now);
            if done { lock(&self.control.afk).used(now); if !self.ours { if !self.stopped { self.stops += 1; self.errands.stopped(now); } (self.stopped, self.pressed) = (true, true); } }
        }
        if self.resume.over() { Some(format!("Pressing {kind} did not help.")) } else if self.resume.tries() > 0 { Some(format!("Pressed {kind} in the toolbar.")) } else if s.is == Training::Unknown && now - last >= 10 * SECOND { Some(format!("I cannot see {kind} in the toolbar.")) } else { None }
    }
}
/// The clock during a visit, without asking the game.
struct NowOf { from: Time, since: std::time::Instant }
impl NowOf { fn new(from: Time) -> Self { NowOf { from, since: std::time::Instant::now() } } fn now(&self) -> Time { self.from + self.since.elapsed().as_millis() as i64 } }

#[cfg(test)]
mod tests {
    use super::*;
    use crate::picture::{tests::all, Rect};
    /// A pretend game. Each letter of `script` is one second: g trains Qi, n trains no more with the idle square, w the same while someone walks, m minimized, c closed, d disconnected.
    struct Pretend { at: Time, script: Vec<char>, idle: Picture, presses: Vec<(f64, f64)>, clicks: Vec<Time>, busy: bool, heals: bool }
    impl Pretend {
        fn new(script: &str) -> Self { let (_, t) = all("toolbar").into_iter().find(|(n, _)| n == "idle idle 12").unwrap(); let mut idle = Picture::new(1920, 1008, [120, 80, 90]); idle.put(&t.cut(Rect::new(0, 0, 960, 198)), 480, 810); Pretend { at: 0, script: script.chars().collect(), idle, presses: vec![], clicks: vec![], busy: false, heals: false } }
        fn c(&self) -> char { if self.heals && !self.presses.is_empty() { 'g' } else { self.script[((self.at / SECOND) as usize).min(self.script.len() - 1)] } }
    }
    impl Game for Pretend {
        fn now(&self) -> Time { self.at } fn window(&mut self) -> isize { if self.c() == 'c' { 0 } else { 5 } } fn front(&self) -> isize { 6 }
        fn take(&mut self) -> Result<Result<Picture, View>, String> { Ok(match self.c() { 'c' => Err(View::Closed), 'm' => Err(View::Minimized), _ => Ok(self.idle.clone()) }) }
        fn gain(&mut self, _: &Picture) -> Option<String> { (self.c() == 'g').then(|| "+5.5T Qi".into()) } fn text(&mut self, _: &Picture) -> String { if self.c() == 'd' { "Disconnected".into() } else { String::new() } }
        fn click(&mut self, wanted: &dyn Fn() -> bool) -> bool { if wanted() { self.clicks.push(self.at / SECOND); true } else { false } } fn press(&mut self, at: (f64, f64), wanted: &dyn Fn() -> bool) -> bool { if wanted() { self.presses.push(at); true } else { false } }
        fn quiet(&self) -> bool { !self.busy } fn playing(&mut self) -> bool { self.busy } fn walks(&mut self) -> bool { self.c() == 'w' }
    }
    type Sent = Arc<Mutex<Vec<String>>>;
    fn play(game: &mut Pretend, seconds: i64, control: &Control, link: &str, post: impl Fn(&str) -> Option<String> + Send + Sync + 'static) -> (Sent, Vec<State>) {
        let sent: Sent = Default::default(); let s = sent.clone();
        let mail = Mail::new(Arc::new(move |to, body, shot| { let title = body.split("\"title\":\"").nth(1).unwrap().split('"').next().unwrap(); s.lock().unwrap().push(format!("{to} {title}{}", if shot.is_some() { " +picture" } else { "" })); post(to) }), control.stop.clone(), 5);
        mail.reach(link, "42"); let (mut r, states) = (Runner::new(0, seconds, control.clone(), mail, NoErrands), Mutex::new(vec![]));
        for n in 0..game.script.len() as i64 { game.at = n * SECOND; for q in 0..4 { let walks = game.walks(); lock(&control.pause).walk(game.at + 250 * q, walks); } r.look(game, &|s| states.lock().unwrap().push(s)); if states.lock().unwrap().last().is_some_and(|s| s.text.contains("Sending")) { thread::sleep(Duration::from_millis(30)); } }
        thread::sleep(Duration::from_millis(60)); (sent, states.into_inner().unwrap())
    }
    fn runs(s: &str, n: usize) -> String { s.repeat(n) }
    #[test] fn clocks() { assert_eq!([clock(0), clock(13 * 3_600_000 + 61_000), clock(12 * 3_600_000)], ["12:00:00 AM", "1:01:01 PM", "12:00:00 PM"]); assert_eq!([days(1970, 1, 1), days(2000, 3, 1), days(2024, 2, 29), days(2027, 1, 1)], [0, 11_017, 19_782, 20_819]); }
    #[test] fn alerts_and_back() {
        let (sent, states) = play(&mut Pretend::new(&(runs("g", 20) + &runs("n", 20) + &runs("g", 5))), 15, &Control::default(), "L", |_| None);
        assert_eq!(*sent.lock().unwrap(), ["L ⚠️ You Stopped Cultivating +picture", "L ✅ Cultivating Again +picture"]); assert_eq!(states[10].text, "Cultivating: +5.5T Qi"); assert!(states[10].good && !states[10].alarm()); assert_eq!(states[30].text, "No gain seen for 11 seconds."); assert!(states[36].alarm()); assert_eq!(states[39].text, "Not cultivating. Alert sent."); assert!(!states[44].alarm());
    }
    #[test] fn other_alerts() {
        for (c, title) in [("m", "🙈 I Cannot See the Game"), ("c", "❌ Roblox Is Closed"), ("d", "🔌 Roblox Disconnected")] { let (sent, _) = play(&mut Pretend::new(&(runs("g", 20) + &runs(c, 20))), 15, &Control::default(), "L", |_| None); assert_eq!(*sent.lock().unwrap(), [format!("L {title} +picture")]); }
        let (sent, states) = play(&mut Pretend::new(&(runs("g", 20) + &runs("n", 20))), 15, &Control::default(), "", |_| None); assert!(sent.lock().unwrap().is_empty()); assert!(states[39].text.ends_with("nothing is sent to Discord."));
    }
    #[test] fn tries_again_without_internet() {
        let count = Arc::new(Mutex::new(0)); let c = count.clone(); let (sent, _) = play(&mut Pretend::new(&(runs("g", 20) + &runs("n", 20))), 15, &Control::default(), "L", move |_| { let mut c = c.lock().unwrap(); *c += 1; (*c < 3).then(|| "Discord cannot be reached. Check your internet.".into()) });
        assert_eq!(sent.lock().unwrap().len(), 3);
    }
    #[test] fn goes_back_to_training() {
        let control = Control::default(); lock(&control.afk).set(0, true, 10); let mut g = Pretend::new(&(runs("g", 20) + &runs("n", 30))); g.heals = true; let (sent, states) = play(&mut g, 30, &control, "L", |_| None);
        assert_eq!(g.presses.len(), 1); let p = g.presses[0]; assert!((p.0 * 1920.0 - 640.0).abs() < 9.0 && (p.1 * 1008.0 - 967.0).abs() < 9.0, "{p:?}"); assert!(sent.lock().unwrap().is_empty()); assert!(states[49].good);
        let mut g = Pretend::new(&(runs("g", 20) + &runs("n", 30))); play(&mut g, 30, &Control::default(), "L", |_| None); assert!(g.presses.is_empty(), "only with Anti AFK");
    }
    #[test] fn clicks_against_the_idle_kick() {
        let control = Control::default(); lock(&control.afk).set(0, true, 1); let mut g = Pretend::new(&runs("g", 200)); play(&mut g, 30, &control, "", |_| None); assert_eq!(g.clicks, [60, 120, 180]);
        let control = Control::default(); lock(&control.afk).set(0, true, 1); g = Pretend::new(&runs("g", 200)); g.busy = true; play(&mut g, 30, &control, "", |_| None); assert!(g.clicks.is_empty(), "not while someone plays");
    }
    #[test] fn pauses_while_walking() {
        let control = Control::default(); lock(&control.afk).set(0, true, 10); let mut g = Pretend::new(&(runs("g", 20) + "ww" + &runs("n", 40))); let (sent, states) = play(&mut g, 15, &control, "L", |_| None);
        assert!(sent.lock().unwrap().is_empty() && g.presses.is_empty()); assert_eq!(states[40].text, "You are walking, so it is paused."); assert!(!states[40].alarm());
    }
    /// While a macro plays in the game, nothing is clicked, nothing is pressed and no walk pauses the watch.
    #[test] fn never_into_a_macro() {
        let on = Arc::new(std::sync::atomic::AtomicBool::new(true)); let o = on.clone(); let control = Control { busy: Arc::new(move || o.load(std::sync::atomic::Ordering::SeqCst)), ..Default::default() }; lock(&control.afk).set(0, true, 1);
        let mut g = Pretend::new(&(runs("g", 20) + &runs("n", 180))); play(&mut g, 300, &control, "", |_| None); assert!(g.clicks.is_empty() && g.presses.is_empty()); let next = lock(&control.afk).next(); assert_eq!(next, Some(209 * SECOND), "ten seconds after the macro at the earliest");
        on.store(false, std::sync::atomic::Ordering::SeqCst); let mut g = Pretend::new(&(runs("g", 20) + &runs("n", 30))); play(&mut g, 300, &control, "", |_| None); assert!(!g.presses.is_empty(), "and then it goes back to training");
    }
    #[test] fn nothing_after_stop() { let control = Control::default(); control.stop.set(); let (sent, states) = play(&mut Pretend::new(&runs("n", 60)), 15, &control, "L", |_| None); assert!(sent.lock().unwrap().is_empty() && states.is_empty()); }
}
