//! The watch as the window uses it: sessions, and the visits to the menus of the game. What is known about pills, herbs, rewards and totals outlives a session.
use crate::{contract::{self, Day, PillWishes, State}, discord::{self, Shot}, menus::*, menus::{notice, report, totals_card}, picture::Picture, rules::*, watch::*};
use std::{fs, panic::{catch_unwind, AssertUnwindSafe}, path::PathBuf, sync::{atomic::{AtomicBool, Ordering::SeqCst}, Arc, Mutex, MutexGuard}, thread::{self, JoinHandle}, time::{Duration, Instant}};

fn lock<T>(m: &Mutex<T>) -> MutexGuard<'_, T> { m.lock().unwrap_or_else(|e| e.into_inner()) }

/// The visits to the menus of the game. Each gives None when the user came back in the middle. `wanted` is asked all the time.
pub trait Menus {
    fn take_pills(&mut self, kind: &str, plan: &mut PillPlan, wanted: &dyn Fn() -> bool) -> Option<PillVisit>;
    fn garden(&mut self, wanted: &dyn Fn() -> bool) -> Option<GardenVisit>; fn rewards(&mut self, wanted: &dyn Fn() -> bool) -> Option<RewardVisit>;
    fn tour(&mut self, wanted: &dyn Fn() -> bool) -> Option<Tour>; fn leftovers(&mut self, wanted: &dyn Fn() -> bool) -> bool;
    /// The totals of Qi and Physique in the picture of the profile.
    fn stats(&mut self, profile: &Picture) -> (Option<f64>, Option<f64>);
}

/// What outlives a session. No lock is ever held during a visit or while something is sent.
struct Known {
    zone: Zone, pills: Mutex<PillKeeper>, herbs: Mutex<Herbs>, gifts: Mutex<Rewards>, signs: Mutex<Signs>, clock: Mutex<ReportClock>, study: Mutex<Study>, totals: Mutex<Totals>, daily: AtomicBool,
    /// The card about a day is on its way.
    sending: AtomicBool, goal: Mutex<Goal>, memory: Option<PathBuf>, post: Post,
}
/// Where the cards go, "" for nowhere, whom they ping, and why the newest one did not arrive.
#[derive(Default)] struct Goal { link: String, ping: String, trouble: Option<String> }

#[derive(Clone, Copy, PartialEq, Debug)] enum Next { Pills(&'static str), Rewards, Garden, Card, Study }
struct Chores { known: Arc<Known>, stop: Arc<Stop>, next: Option<Next>, daily_next: Time, again: u64 }
impl Chores {
    /// A card in the background, and again when it does not arrive. An old one is worth nothing, so it is not tried for ever.
    fn tell(&self, body: impl Fn(&str) -> Option<String> + Send + 'static, shot: Option<Shot>, tries: u32) {
        let (k, stop, again) = (self.known.clone(), self.stop.clone(), self.again);
        let _ = thread::Builder::new().name("Discord card".into()).spawn(move || for _ in 0..tries {
            let (to, who) = { let g = lock(&k.goal); (g.link.clone(), g.ping.clone()) }; if to.is_empty() || stop.is() { return; } let Some(body) = body(&who) else { return };
            let bad = (k.post)(&to, &body, shot.as_ref()); let fine = bad.is_none(); lock(&k.goal).trouble = bad; if fine || stop.wait(again) { return; }
        });
    }
    /// The card about the day before, soon after midnight, or later when the app was closed then.
    fn yesterday(&mut self, now: Time) {
        let k = &self.known; let to = lock(&k.goal).link.clone(); if !k.daily.load(SeqCst) || to.is_empty() || k.sending.load(SeqCst) || now < self.daily_next && self.daily_next - now < HOUR { return; }
        self.daily_next = now + MINUTE; let Some(d) = lock(&k.totals).finished(now) else { return }; k.sending.store(true, SeqCst); let (body, mine) = (totals_card::card(&d, now, k.zone), k.clone());
        let started = thread::Builder::new().name("Discord day".into()).spawn(move || { if (mine.post)(&to, &body, None).is_none() { lock(&mine.totals).sent(&d); } mine.sending.store(false, SeqCst); }); if started.is_err() { k.sending.store(false, SeqCst); }
    }
    /// The boosts and the stats. None when the user came back.
    fn tour<G: Game + Menus + ?Sized>(&self, game: &mut G, wanted: &dyn Fn() -> bool) -> Option<Tour> {
        let t = game.tour(wanted)?; let now = game.now(); if let (true, Some(b)) = (t.whole, &t.boosts) { lock(&self.known.signs).read(now, b); }
        let (qi, physique) = t.stats.as_ref().map_or((None, None), |p| game.stats(p)); lock(&self.known.totals).profile(now, qi, physique); lock(&self.known.study).done(now, qi, physique); Some(t)
    }
}
impl<G: Game + Menus + ?Sized> Errands<G> for Chores {
    fn look(&mut self, g: &Glance) {
        let k = &self.known; let cards = !lock(&k.goal).link.is_empty();
        if cards { let ring = lock(&k.herbs).ring(g.now); if let Some(next) = ring { let zone = k.zone; self.tell(move |who| Some(notice::ripe(next, zone, who)), None, 20); } }
        lock(&k.totals).look(g.now, g.lately); let carry = lock(&k.study).carry(g.now); if let Some((qi, physique)) = carry { lock(&k.totals).profile(g.now, qi, physique); }
        self.yesterday(g.now);
    }
    fn played(&mut self, now: Time) { let k = &self.known; lock(&k.clock).played(now); lock(&k.pills).played(now); lock(&k.herbs).played(now); lock(&k.gifts).played(now); lock(&k.study).played(now); }
    fn stopped(&mut self, now: Time) { lock(&self.known.totals).stopped(now); }
    fn restarted(&mut self, now: Time) { lock(&self.known.totals).restarted(now); }
    fn due(&mut self, g: &Glance) -> Option<String> {
        let k = &self.known; let cards = !lock(&k.goal).link.is_empty();
        let pills = lock(&k.pills).due(g.now, g.trains, g.quiet);
        self.next = if let (true, Some(kind)) = (pills, g.trains) { Some(Next::Pills(kind)) } else if lock(&k.gifts).due(g.now, g.quiet) { Some(Next::Rewards) } else if cards && lock(&k.herbs).due(g.now, g.quiet) { Some(Next::Garden) }
            else if cards && lock(&k.clock).due(g.now, g.quiet) { Some(Next::Card) } else if g.trains.is_some() && lock(&k.study).due(g.now, g.quiet) { Some(Next::Study) } else { None };
        Some(match self.next? {
            Next::Pills(kind) => { let p = lock(&k.pills).plan(kind, g.now); if p.glance { "Looking at your boosts.".into() } else if p.wishes.boosts { "Looking at your boosts and pills.".into() } else { format!("Taking pills for {kind}.") } }
            Next::Rewards => "Claiming your rewards.".into(), Next::Garden => "Looking at your garden.".into(), Next::Card => "Reading your boosts and stats for Discord.".into(), Next::Study => "Looking at your stats for the totals.".into(),
        })
    }
    fn go(&mut self, g: &Glance, game: &mut G, wanted: &dyn Fn() -> bool) -> bool {
        let k = self.known.clone();
        match self.next.take() {
            None => false,
            Some(Next::Pills(kind)) => {
                let mut plan = lock(&k.pills).plan(kind, game.now()); let v = game.take_pills(kind, &mut plan, &|| wanted() && lock(&k.pills).on()); let now = game.now();
                let mut keeper = lock(&k.pills); keeper.keep(kind, plan); let Some(mut v) = v else { keeper.later(now, kind); return false; }; keeper.done(now, kind, &mut v); let told = keeper.known(kind, &v); drop(keeper);
                if let Some(all) = &v.all { lock(&k.signs).read(now, all); } if let Some(n) = v.now { lock(&k.signs).took(now, kind, Some(n)); } lock(&k.totals).took(now, v.took() as u32);
                if notice::pills(kind, &v, told, "").is_some() { self.tell(move |who| notice::pills(kind, &v, told, who), None, 20); } true
            }
            Some(Next::Rewards) => {
                let v = game.rewards(&|| wanted() && lock(&k.gifts).on()); let now = game.now(); let mut gifts = lock(&k.gifts); let Some(v) = v else { gifts.later(now); return false; };
                let (body, memory) = (gifts.done(now, Some(&v)), gifts.memory()); drop(gifts); lock(&k.totals).claimed(now, v.count());
                // When it cannot be kept, it looks once more after the next start.
                if let Some(f) = &k.memory { let _ = fs::write(f, memory); } if let Some(b) = body { self.tell(move |_| Some(b.clone()), None, 20); } true
            }
            Some(Next::Garden) => {
                let v = game.garden(&|| wanted() && lock(&k.herbs).on()); let now = game.now(); let mut herbs = lock(&k.herbs); let Some(v) = v else { herbs.later(now); return false; };
                let body = herbs.done(now, v.page.as_ref()); drop(herbs); if let Some(b) = body { self.tell(move |_| Some(b.clone()), None, 4); } true
            }
            Some(Next::Card) => {
                let Some(t) = self.tour(game, wanted) else { lock(&k.clock).later(game.now()); return false; }; let now = game.now(); lock(&k.clock).done(now);
                let r = Report { boosts: t.boosts, garden: lock(&k.herbs).about(now), stops: g.stops, restarts: g.restarts, kind: g.kind.unwrap_or_default().into(), gain: g.gain.clone().unwrap_or_default(), training: g.training, session: now - (g.now - g.session) };
                let (body, shot) = (report::card(&r, now, k.zone), t.stats.as_ref().and_then(|p| Shot::of(p, None))); self.tell(move |_| Some(body.clone()), shot, 4); true
            }
            Some(Next::Study) => { if self.tour(game, wanted).is_none() { lock(&k.study).later(game.now()); return false; } true }
        }
    }
    fn clear(&mut self, game: &mut G, wanted: &dyn Fn() -> bool) -> bool { game.leftovers(wanted) }
    fn trouble(&self) -> Option<String> { lock(&self.known.goal).trouble.clone() }
}

struct Session { id: u64, control: Control, mail: Mail, thread: Option<JoinHandle<()>> }
#[derive(Default)] struct Inner { session: Option<Session>, old: Option<JoinHandle<()>>, count: u64, now: Option<State>, seconds: i64, link: String, ping: String, awake: bool, minutes: i64, pause: i64, reports: bool, every: i64, gone: bool }
/// How the watch gets at the game. `make` runs on the thread of the watch. `picture`: one picture of the game now, for the test alert.
pub struct World<G> { pub make: fn() -> Result<G, String>, pub clock: fn() -> Time, pub front: fn() -> isize, pub zone: Zone, pub picture: fn() -> Option<Picture>, pub post: Post }
pub struct Engine<G> { world: World<G>, known: Arc<Known>, inner: Arc<Mutex<Inner>>, /** One for all sessions, because a click can still go on for a moment after Stop. */ visit: Arc<Mutex<Visit>>, busy: Mutex<Busy>, again: u64 }
impl<G: Game + Menus + 'static> Engine<G> {
    /// `folder`: where the totals and the claimed rewards are kept. None: nowhere.
    pub fn new(world: World<G>, folder: Option<PathBuf>) -> Self {
        let memory = folder.as_ref().map(|f| f.join("rewards.txt")); let mut gifts = Rewards::new(world.zone); if let Some(s) = memory.as_ref().and_then(|f| fs::read_to_string(f).ok()) { gifts.remember(s.trim_start_matches('\u{feff}').trim()); }
        let known = Known { zone: world.zone, pills: Default::default(), herbs: Mutex::new(Herbs::new(world.zone)), gifts: Mutex::new(gifts), signs: Default::default(), clock: Default::default(), study: Default::default(), totals: Mutex::new(Totals::new(folder.map(|f| f.join("totals.txt")))), daily: false.into(), sending: false.into(), goal: Default::default(), memory, post: world.post.clone() };
        Engine { world, known: known.into(), inner: Arc::new(Mutex::new(Inner { seconds: 60, minutes: AntiAfk::USUAL, pause: Pause::USUAL, every: Report::USUAL, ..Default::default() })), visit: Default::default(), busy: Mutex::new(Arc::new(|| false)), again: 15_000 }
    }
    /// Asked all the time: a macro plays or records in the game. Set before the first session.
    pub fn set_busy(&self, f: impl Fn() -> bool + Send + Sync + 'static) { *lock(&self.busy) = Arc::new(f); }
    fn kind(&self) -> Option<&'static str> { lock(&self.inner).now.as_ref().and_then(|s| s.kind) }
    fn time(&self) -> Time { (self.world.clock)() }
    fn start(&self, i: &mut Inner) {
        let now = self.time(); let control = Control { visit: self.visit.clone(), busy: lock(&self.busy).clone(), ..Default::default() }; lock(&control.afk).set(now, i.awake, i.minutes); lock(&control.pause).set_minutes(i.pause);
        // The first card comes soon after each start.
        { let mut c = lock(&self.known.clock); *c = ReportClock::default(); c.set(now, i.reports, i.every); }
        let mail = Mail::new(self.world.post.clone(), control.stop.clone(), self.again); mail.reach(&i.link, &i.ping); i.count += 1;
        let (id, inner, make, seconds, c, m, known, again) = (i.count, self.inner.clone(), self.world.make, i.seconds, control.clone(), mail.clone(), self.known.clone(), self.again);
        let thread = thread::Builder::new().name("Watch".into()).spawn(move || {
            // What an old session still says is ignored.
            let tell = |s: State| { let mut i = lock(&inner); if i.session.as_ref().is_some_and(|s| s.id == id) { i.now = Some(s); } }; let ended = |why: String| tell(State { text: format!("Stopped: {why}"), gain: None, kind: None, good: false, alerted: false, seen: false, view: View::Closed, last_gain: now, alerts: 0, next_click: None, click_fails: false, paused: false });
            let run = catch_unwind(AssertUnwindSafe(|| match make() { Err(e) => ended(e), Ok(mut game) => Runner::new(now, seconds, c.clone(), m, Chores { known: known.clone(), stop: c.stop.clone(), next: None, daily_next: i64::MIN / 4, again }).run(&mut game, &tell) }));
            if run.is_err() { ended("something unexpected went wrong. Stop and start it again.".into()); } lock(&known.totals).save();
        }).ok();
        if thread.is_some() { i.session = Some(Session { id, control, mail, thread }); }
    }
    fn stop(i: &mut Inner) { if let Some(s) = i.session.take() { s.control.stop.set(); i.old = s.thread; } }
}
impl<G: Game + Menus + 'static> contract::Watcher for Engine<G> {
    fn on(&self) -> bool { lock(&self.inner).session.is_some() }
    fn set_on(&self, on: bool) { let mut i = lock(&self.inner); if on == i.session.is_some() || on && i.gone { return; } i.now = None; if on { self.start(&mut i) } else { Self::stop(&mut i) } }
    fn now(&self) -> Option<State> { lock(&self.inner).now.clone() }
    fn set_seconds(&self, n: i64) { lock(&self.inner).seconds = n; }
    fn set_link(&self, link: &str) { let mut i = lock(&self.inner); i.link = link.into(); if let Some(s) = &i.session { s.mail.reach(&i.link, &i.ping); } }
    fn set_ping(&self, id: &str) { lock(&self.known.goal).ping = id.into(); let mut i = lock(&self.inner); i.ping = id.into(); if let Some(s) = &i.session { s.mail.reach(&i.link, &i.ping); } }
    fn set_cards(&self, link: &str) { let mut g = lock(&self.known.goal); if g.link != link { g.link = link.into(); g.trouble = None; } }
    fn keep_awake(&self, on: bool, minutes: i64) { let now = self.time(); let mut i = lock(&self.inner); (i.awake, i.minutes) = (on, minutes); if let Some(s) = &i.session { lock(&s.control.afk).set(now, on, minutes); } }
    fn next_click(&self) -> Option<Time> { lock(&self.inner).session.as_ref().and_then(|s| lock(&s.control.afk).next()) }
    fn report(&self, on: bool, minutes: i64) { { let mut i = lock(&self.inner); (i.reports, i.every) = (on, minutes); } lock(&self.known.clock).set(self.time(), on, minutes); }
    fn next_report(&self) -> Option<Time> { if !self.on() || lock(&self.known.goal).link.is_empty() { None } else { lock(&self.known.clock).next() } }
    fn pills(&self, on: bool) { lock(&self.known.pills).set(on); } fn wish(&self, w: PillWishes) { lock(&self.known.pills).wish(w); }
    fn pill_words(&self) -> String { let s = lock(&self.inner).now.as_ref().map(|s| s.kind); s.map_or(String::new(), |kind| lock(&self.known.pills).words(self.time(), kind)) }
    fn herbs(&self, on: bool) { lock(&self.known.herbs).set(on); } fn herb_words(&self) -> String { lock(&self.known.herbs).words(self.time()) }
    fn claim(&self, on: bool) { lock(&self.known.gifts).set(on); } fn claim_words(&self) -> String { lock(&self.known.gifts).words(self.time()) }
    fn daily(&self, on: bool) { self.known.daily.store(on, SeqCst); lock(&self.known.study).set(on); } fn days(&self) -> Vec<Day> { lock(&self.known.totals).last(self.time(), 7) }
    fn set_paused(&self, on: bool) { let now = self.time(); if let Some(s) = &lock(&self.inner).session { let mut p = lock(&s.control.pause); if on { p.start(now) } else { p.end() } } }
    fn paused_until(&self) -> Option<Time> { let now = self.time(); lock(&self.inner).session.as_ref().and_then(|s| lock(&s.control.pause).until(now)) }
    fn set_pause_for(&self, minutes: i64) { let mut i = lock(&self.inner); i.pause = minutes; if let Some(s) = &i.session { lock(&s.control.pause).set_minutes(minutes); } }
    fn boosts(&self) -> [Option<bool>; 4] { let kind = self.kind(); lock(&self.known.signs).on(self.time(), kind) } fn pill_left(&self) -> Option<i64> { let kind = self.kind(); lock(&self.known.signs).pill(self.time(), kind) }
    fn visiting(&self) -> bool { lock(&self.visit).on(self.time(), (self.world.front)()) }
    fn test(&self) -> String {
        let (to, who) = { let i = lock(&self.inner); (i.link.clone(), i.ping.clone()) }; if to.is_empty() { return "Paste your webhook link first.".into(); }
        let shot = (self.world.picture)().and_then(|p| Shot::of(&p, None)); (self.world.post)(&to, &discord::body("🔔 The Test Works", "Alerts from Dao Protector will come to this channel.", 0x4FD8FF, &who), shot.as_ref()).unwrap_or_default()
    }
    fn finish(&self) {
        let old = { let mut i = lock(&self.inner); i.gone = true; i.now = None; Self::stop(&mut i); i.old.take() };
        // A visit puts the mouse and the windows back first. That takes a moment.
        if let Some(t) = old { let from = Instant::now(); while !t.is_finished() && from.elapsed() < Duration::from_secs(3) { thread::sleep(Duration::from_millis(20)); } } lock(&self.known.totals).save();
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::contract::Watcher;
    use std::sync::atomic::{AtomicI64, AtomicU32};
    /// A pretend game that trains Qi all the time. `back`: the user comes back in every visit.
    struct Pretend { at: Time, went: Vec<String>, back: bool, asked: bool }
    fn pretend() -> Pretend { Pretend { at: 9 * HOUR, went: vec![], back: false, asked: false } }
    impl Game for Pretend {
        fn now(&self) -> Time { self.at } fn window(&mut self) -> isize { 5 } fn front(&self) -> isize { 6 } fn take(&mut self) -> Result<Result<Picture, View>, String> { Ok(Ok(Picture::new(64, 36, [0; 3]))) }
        fn gain(&mut self, _: &Picture) -> Option<String> { Some("+5.5T Qi".into()) } fn text(&mut self, _: &Picture) -> String { String::new() } fn click(&mut self, _: &dyn Fn() -> bool) -> bool { true } fn press(&mut self, _: (f64, f64), _: &dyn Fn() -> bool) -> bool { true }
        fn quiet(&self) -> bool { true } fn playing(&mut self) -> bool { false } fn walks(&mut self) -> bool { false }
    }
    impl Pretend { fn visit<T>(&mut self, what: &str, wanted: &dyn Fn() -> bool, v: T) -> Option<T> { self.went.push(what.into()); self.asked = wanted(); self.at += 5 * SECOND; (!self.back).then_some(v) } }
    impl Menus for Pretend {
        fn take_pills(&mut self, kind: &str, _: &mut PillPlan, w: &dyn Fn() -> bool) -> Option<PillVisit> { self.visit(&format!("pills {kind}"), w, PillVisit { now: Some(Running { times: 10.0, left: 2 * HOUR, paused: false }), taken: vec![10.0, 10.0], wait: Some(2 * HOUR), look: 2 * HOUR, ..Default::default() }) }
        fn garden(&mut self, w: &dyn Fn() -> bool) -> Option<GardenVisit> { self.visit("garden", w, GardenVisit { page: Some(GardenPage { growing: 1, ready: 0, times: vec![HOUR] }) }) }
        fn rewards(&mut self, w: &dyn Fn() -> bool) -> Option<RewardVisit> { self.visit("rewards", w, RewardVisit { opened: true, daily: true, day: 3, took: vec!["5 min"], played: Some(6 * MINUTE), resets: Some(8 * HOUR), playtime: false }) }
        fn tour(&mut self, w: &dyn Fn() -> bool) -> Option<Tour> { self.visit("tour", w, Tour { boosts: Some(vec![]), whole: true, stats: Some(Picture::new(64, 36, [9; 3])) }) }
        fn leftovers(&mut self, _: &dyn Fn() -> bool) -> bool { self.went.push("leftovers".into()); true } fn stats(&mut self, _: &Picture) -> (Option<f64>, Option<f64>) { (Some(5e13), None) }
    }
    type Sent = Arc<Mutex<Vec<String>>>;
    fn known(folder: Option<PathBuf>) -> (Arc<Known>, Sent) {
        let sent: Sent = Default::default(); let s = sent.clone(); fn make() -> Result<Pretend, String> { Ok(pretend()) } fn zero() -> Time { 9 * HOUR }
        let e = Engine::new(World { make, clock: zero, front: || 0, zone: |_| 0, picture: || None, post: Arc::new(move |to, body, shot| { assert!(discord_ok(body), "{body}"); s.lock().unwrap().push(format!("{to}|{}|{}", shot.is_some(), body)); None }) }, folder); e.set_cards("C"); e.set_ping("42"); (e.known, sent)
    }
    /// Cheap check that the braces and brackets of the message fit.
    fn discord_ok(body: &str) -> bool { let (mut open, mut text, mut skip) = (vec![], false, false); for c in body.chars() { if skip { skip = false; continue; } match c { '\\' if text => skip = true, '"' => text = !text, _ if text => {} '{' | '[' => open.push(c), '}' => if open.pop() != Some('{') { return false; }, ']' => if open.pop() != Some('[') { return false; }, _ => {} } } open.is_empty() && !text }
    fn all(k: &Known) { let now = 9 * HOUR; lock(&k.pills).set(true); lock(&k.herbs).set(true); lock(&k.gifts).set(true); lock(&k.clock).set(now, true, 30); k.daily.store(true, SeqCst); lock(&k.study).set(true); }
    fn play(k: &Arc<Known>, game: &mut Pretend, seconds: i64) -> Vec<String> {
        let (c, said) = (Control::default(), Mutex::new(vec![])); let post: Post = Arc::new(|_, _, _| None); let mut r = Runner::new(game.at, 60, c.clone(), Mail::new(post, c.stop.clone(), 5), Chores { known: k.clone(), stop: c.stop.clone(), next: None, daily_next: i64::MIN / 4, again: 5 });
        for _ in 0..seconds { game.at += SECOND; r.look(game, &|s: State| { let mut a = said.lock().unwrap(); if a.last() != Some(&s.text) { a.push(s.text); } }); } thread::sleep(Duration::from_millis(80)); said.into_inner().unwrap()
    }
    #[test] fn every_visit_in_its_order() {
        let (k, sent) = known(None); all(&k); let mut g = pretend(); let said = play(&k, &mut g, 120);
        assert_eq!(g.went, ["pills Qi", "rewards", "garden", "tour", "tour"], "once for the totals, and after a minute for the first card"); for s in ["Taking pills for Qi.", "Claiming your rewards.", "Looking at your garden.", "Reading your boosts and stats for Discord."] { assert!(said.iter().any(|t| t == s), "{s} in {said:?}"); }
        assert!(g.asked); let d = lock(&k.totals).of(g.at); assert_eq!((d.pills, d.rewards, d.stops), (2, 2, 0)); assert_eq!(d.qi_last, Some(5e13)); assert!(d.qi_seconds > 60.0);
        let s = sent.lock().unwrap(); assert!(s.iter().all(|m| m.starts_with("C|"))); assert_eq!(s.iter().filter(|m| m.starts_with("C|true")).count(), 1, "one card with a picture"); assert!(s.len() >= 3, "{s:?}");
    }
    #[test] fn nothing_that_is_off() { let (k, sent) = known(None); let mut g = pretend(); play(&k, &mut g, 120); assert!(g.went.is_empty()); assert!(sent.lock().unwrap().is_empty()); }
    #[test] fn without_a_link_no_garden_and_no_card() { let (k, sent) = known(None); all(&k); lock(&k.goal).link.clear(); let mut g = pretend(); play(&k, &mut g, 120); assert_eq!(g.went, ["pills Qi", "rewards", "tour"]); assert!(sent.lock().unwrap().is_empty()); }
    #[test] fn rests_when_the_user_comes_back() { let (k, _) = known(None); lock(&k.pills).set(true); let mut g = pretend(); g.back = true; play(&k, &mut g, 60 * 9); assert_eq!(g.went.iter().filter(|w| *w == "pills Qi").count(), 3, "three quick tries, then ten minutes of rest: {:?}", g.went); assert_eq!(lock(&k.totals).of(g.at).pills, 0); }
    #[test] fn claimed_rewards_are_remembered() {
        let f = std::env::temp_dir().join(format!("dao-engine-{}", std::process::id())); let _ = fs::remove_dir_all(&f); fs::create_dir_all(&f).unwrap(); let (k, _) = known(Some(f.clone())); lock(&k.gifts).set(true); let mut g = pretend(); play(&k, &mut g, 20); assert_eq!(g.went, ["rewards"]);
        lock(&k.totals).save(); let (again, _) = known(Some(f.clone())); assert_eq!(lock(&again.gifts).memory(), lock(&k.gifts).memory()); assert_eq!(lock(&again.totals).of(g.at).rewards, 2); let _ = fs::remove_dir_all(f);
    }
    #[test] fn the_day_before_gets_one_card() {
        let (k, sent) = known(None); k.daily.store(true, SeqCst); { let mut t = lock(&k.totals); t.took(9 * HOUR - DAY, 4); } let mut g = pretend(); play(&k, &mut g, 90); let s = sent.lock().unwrap(); assert_eq!(s.len(), 1, "{s:?}"); assert!(s[0].starts_with("C|false|"));
    }
    #[test] fn sessions() {
        static AT: AtomicI64 = AtomicI64::new(9 * HOUR); static MADE: AtomicU32 = AtomicU32::new(0);
        let posts: Sent = Default::default(); let p = posts.clone(); let e = Engine::new(World { make: || { if MADE.fetch_add(1, SeqCst) == 1 { return Err("no reader".into()); } Ok(pretend()) }, clock: || AT.load(SeqCst), front: || 0, zone: |_| 0, picture: || Some(Picture::new(64, 36, [0; 3])), post: Arc::new(move |to, _, shot| { p.lock().unwrap().push(format!("{to} {}", shot.is_some())); None }) }, None);
        let until = |f: &dyn Fn() -> bool| { for _ in 0..300 { if f() { return true; } thread::sleep(Duration::from_millis(10)); } false };
        assert!(!e.on() && e.now().is_none()); assert_eq!(e.test(), "Paste your webhook link first."); e.set_link("L"); assert_eq!(e.test(), ""); assert_eq!(*posts.lock().unwrap(), ["L true"]);
        e.keep_awake(true, 10); assert_eq!(e.next_click(), None); e.set_on(true); assert!(until(&|| e.now().is_some())); assert_eq!(e.next_click(), Some(9 * HOUR + MINUTE)); e.set_paused(true); assert_eq!(e.paused_until(), Some(9 * HOUR + 5 * MINUTE)); e.set_paused(false); assert_eq!(e.paused_until(), None);
        e.set_cards("C"); e.report(true, 30); assert_eq!(e.next_report(), Some(9 * HOUR + MINUTE)); e.set_on(false); assert_eq!(e.next_report(), None); AT.store(10 * HOUR, SeqCst); assert!(!e.on() && e.now().is_none()); e.set_on(true); assert!(until(&|| e.now().is_some_and(|s| s.text == "Stopped: no reader"))); assert_eq!(e.next_report(), Some(10 * HOUR + MINUTE), "anew with each session"); let from = Instant::now(); e.finish(); assert!(from.elapsed() < Duration::from_secs(2)); e.set_on(true); assert!(!e.on(), "not after the end"); assert_eq!(e.days().len(), 7);
    }
}
