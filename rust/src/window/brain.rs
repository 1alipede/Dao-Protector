//! What the window says and what its buttons and hotkeys do. It knows no drawing and no Windows, so all of it can be tested anywhere.
//! It only shows what the watcher and the macros say, and turns them on and off.
use super::{keys::{self, Key}, scene::{Act, Scene}, settings::{self, Settings, MOST_ROUNDS}};
use crate::{contract::{Day, MacroInfo, MacroMode, MacroStatus, Macros, PillWishes, State, Watcher}, discord, rules::{AntiAfk, Time, View}};
use std::sync::Arc;

/// The modes: cultivation and macros. 1 is alchemy, which Lite does not have.
pub const CULTIVATE: usize = 0; pub const MIMIC: usize = 2;
#[derive(Clone, Copy, PartialEq, Eq, Debug)] pub enum Page { Watching, Feeding, Messages, Sums, Discord, Replay, Shelf }
pub fn pages_of(mode: usize) -> &'static [Page] { if mode == MIMIC { &[Page::Replay, Page::Shelf] } else { &[Page::Watching, Page::Feeding, Page::Messages, Page::Sums, Page::Discord] } }
/// What the light of a mode says.
#[derive(Clone, Copy, PartialEq, Eq, PartialOrd, Ord, Debug, Default)] pub enum Light { #[default] Off, On, Look }
/// The switches, in the order of their pages.
#[derive(Clone, Copy, PartialEq, Eq, Debug)] pub enum Switch { Afk, Feed, Claim, Herbs, Stats, Daily, Alerts, Calm, Wish(usize), Need(usize) }
#[derive(Clone, Copy, PartialEq, Eq, Debug)] pub enum Number { Seconds, Minutes, Often, Rest, Rounds, Speed }
/// Where the keyboard goes after something happened.
#[derive(Clone, Copy, PartialEq, Eq, Debug)] pub enum Focus { Start, Back, Shelf, Change, Shape, Title, Link, Guide }

/// What only Windows can do with the hotkeys.
pub trait Host { fn take_key(&mut self, id: i32, key: Key) -> bool; fn drop_key(&mut self, id: i32); fn down(&self, key: Key) -> bool; }

/// Tells if somebody left something open in the game and went away, so that it may no longer keep the click against the idle kick away: after a minute without the game in front.
/// The watcher asks about once a second, and the click itself brings the game to the front for a moment.
pub struct Away { /** When it was asked last, and since when the game is in front, or is not. */ asked: f64, since: f64, front: bool, left: bool }
impl Default for Away { fn default() -> Self { Away { asked: f64::NEG_INFINITY, since: 0.0, front: false, left: false } } }
impl Away {
    const LONG: f64 = 60.0; const SILENCE: f64 = 10.0;
    /// `back`: so many seconds in front count as a return. A click is shorter than 2.
    pub fn look(&mut self, in_front: bool, t: f64, back: f64) -> bool {
        // Nobody asked for a while, so nobody knows where the game was: begin anew, on the careful side.
        if t - self.asked > Self::SILENCE { self.left = false; self.front = in_front; self.since = t; }
        self.asked = t; if self.front != in_front { self.front = in_front; self.since = t; }
        if self.front && t - self.since >= back { self.left = false; } if !self.front && t - self.since > Self::LONG { self.left = true; } self.left
    }
    pub fn forget(&mut self) { self.asked = f64::NEG_INFINITY; }
}
/// Tells if a macro runs, so that the click of Anti AFK does not land in it. While it only waits for the game it presses nothing there, and then Roblox would close the game for being idle.
/// For the part that joins the watcher and the macros: the window itself does not click.
#[derive(Default)] pub struct OpenMacro { away: Away }
impl OpenMacro {
    /// `t`: seconds of any clock that never goes back.
    pub fn look(&mut self, s: &MacroStatus, t: f64) -> bool {
        if s.mode == MacroMode::Idle { self.away.forget(); return false; }
        // The macros know about the click and wait on during it, so they go on only when the user is back.
        !self.away.look(!s.waiting, t, 0.0)
    }
    /// Another macro begins.
    pub fn forget(&mut self) { self.away.forget(); }
}

const MAKER_TIME: f64 = 2.0;
pub const KEY_WORDS: [&str; 4] = ["Start / Stop", "Check View", "Record", "Play"];
pub const HOME: &str = "https://github.com/1alipede/Dao-Protector"; pub const MAKER: &str = "loaf"; pub const MAKER_ID: &str = "alipede";

/// A sentence that stands there for some seconds.
#[derive(Default, Clone)] struct Said { text: String, bad: bool, until: f64 }

pub struct Brain {
    pub watcher: Arc<dyn Watcher>, pub macros: Arc<dyn Macros>, pub settings: Settings,
    /// The time in seconds, and the time of day. Set before anything else happens.
    pub t: f64, pub now: Time,
    pub mode: usize, open: [Page; 2],
    /// The page of the settings is open, over everything else. `tips`: the tips are open over it, and `topic` is their page.
    pub setup: bool, pub tips: bool, pub topic: usize,
    /// The window is the small bar.
    pub mini: bool,
    /// What the field of the link and of the ID hold, and if the user is in the one of the link. A good link shows only a word.
    pub link_text: String, pub ping_text: String, pub link_focused: bool, before: String,
    /// The field for a new name, and if the user is in it.
    pub title: String, pub title_focused: bool,
    pub focus: Option<Focus>,
    /// The hotkeys now, the numbers that Windows knows them by, and which ones another program has.
    pub keys: [Key; 4], ids: [i32; 4], pub taken: [bool; 4], last_id: i32,
    /// While a macro runs: more combinations for its two keys, by the number that Windows knows them by, and what ran when they were taken.
    spare: Vec<(i32, Key)>, spare_for: MacroMode,
    /// The key that waits for a new one, and the one that was just chosen and is still held down.
    pub waiting: Option<usize>, pub fresh: Option<usize>, key_note: Said,
    /// Why something was refused, in the mode where it happened.
    aside: Said, aside_mode: usize,
    // What is shown now, in any mode. `third`: a small line below the other two. `bad`: the note is a warning.
    pub big: String, pub small: String, pub third: String, pub note: String, pub bad: bool,
    last: f64, pub turn: f64, save_told: String,
    // Cultivation. `state`: the newest look.
    pub state: Option<State>, looked_at: f64, pub looks: Vec<bool>, look_count: u32, seen_count: u32, alert_count: u32, began: Option<f64>, session: f64, gain_at: f64,
    /// How full the ring is. It follows the time without a gain softly, and goes to `aim`.
    pub level: f64, aim: f64, told: Said,
    // Macros. `doing`: the newest moment, `saved`: all of them. `halted`: the user stopped it. `done`: all rounds were played.
    pub doing: MacroStatus, pub saved: Vec<MacroInfo>, unlisted: bool, answer: String, halted: bool, pub done: bool, round_at: f64, rounds_seen: i32,
    /// How far the round is in the ring. It follows softly.
    pub swept: f64,
    /// The macro that gets a new name, and the one that Delete asks about.
    pub naming: Option<String>, pub unsure: Option<String>, asked_at: f64,
    testing: bool, test: Said, lost: bool, lost_at: f64, maker: &'static str, maker_at: f64,
    // The small window: its line, an end that is never cut off, and if something needs the user. `other`: what another mode does, and which one.
    pub line: String, pub rest: String, pub line_bad: bool, pub other: Light, pub other_mode: usize,
}

fn long(s: f64) -> String { let s = s as i64; if s < 60 { format!("{s} S") } else if s < 3600 { format!("{} MIN", s / 60) } else { format!("{} H {} MIN", s / 3600, s / 60 % 60) } }
/// Minutes and seconds.
pub fn clock(ms: i64) -> String { let s = ms.max(0) / 1000; format!("{}:{:02}", s / 60, s % 60) }
fn hours(ms: i64) -> String { let s = ms.max(0) / 1000; format!("{}:{:02}:{:02}", s / 3600, s / 60 % 60, s % 60) }
/// A short time with its tenths, because many macros are short.
pub fn span(ms: f64) -> String { if ms < 59950.0 { format!("{:.1} s", ms / 1000.0) } else if ms < 3_600_000.0 { clock(ms as i64) } else { hours(ms as i64) } }
fn inputs(n: i32) -> String { if n == 1 { "1 input".into() } else { format!("{n} inputs") } }
fn share(part: u32, rest: u32) -> String { if part + rest == 0 { "–".into() } else { format!("{}%", 100 * part / (part + rest)) } }
fn calm(s: &str) -> String { let mut c = s.chars(); match c.next() { Some(f) => f.to_string() + &c.as_str().to_lowercase(), None => String::new() } }
pub fn speed_words(n: i32) -> String { let s = format!("{:.2}", n as f64 / 100.0); s.trim_end_matches('0').trim_end_matches('.').to_string() + "x" }
pub fn rounds_words(n: i32) -> String { if n > MOST_ROUNDS { "Until Stopped".into() } else if n == 1 { "1 Time".into() } else { format!("{n} Times") } }
/// The same look as before? Each look is a new one, but some say the same twice.
fn same(a: &State, b: &State) -> bool { a.text == b.text && a.gain == b.gain && a.kind == b.kind && a.seen == b.seen && a.view == b.view && a.last_gain == b.last_gain && a.alerts == b.alerts && a.paused == b.paused && a.alerted == b.alerted }

impl Brain {
    pub fn new(watcher: Arc<dyn Watcher>, macros: Arc<dyn Macros>, settings: Settings) -> Self {
        let hot = settings.hot; let b = Brain {
            t: 0.0, now: 0, mode: if settings.mode == MIMIC { MIMIC } else { CULTIVATE }, open: [Page::Watching, Page::Replay], setup: false, tips: false, topic: 0, mini: settings.small, link_text: settings.link.clone(), ping_text: settings.ping.clone(), link_focused: false, before: String::new(), title: String::new(), title_focused: false, focus: None,
            keys: [keys::NONE, keys::NONE, hot[2], hot[3]], ids: [-1; 4], taken: [false; 4], last_id: 0, spare: vec![], spare_for: MacroMode::Idle, waiting: None, fresh: None, key_note: Said::default(), aside: Said::default(), aside_mode: 0,
            big: String::new(), small: String::new(), third: String::new(), note: String::new(), bad: false, last: 0.0, turn: 0.0, save_told: String::new(), state: None, looked_at: -99.0, looks: vec![], look_count: 0, seen_count: 0, alert_count: 0, began: None, session: 0.0, gain_at: -99.0, level: 0.0, aim: 0.0, told: Said::default(),
            doing: MacroStatus::default(), saved: vec![], unlisted: true, answer: String::new(), halted: false, done: false, round_at: -99.0, rounds_seen: 0, swept: 0.0, naming: None, unsure: None, asked_at: 0.0, testing: false, test: Said::default(), lost: false, lost_at: -99.0, maker: "", maker_at: -99.0, line: String::new(), rest: String::new(), line_bad: false, other: Light::Off, other_mode: 0,
            watcher, macros, settings,
        };
        // The game comes to the front for the click too, and a macro must not take that for the user.
        let w = b.watcher.clone(); b.macros.set_visited(Box::new(move || w.visiting()));
        let s = &b.settings; b.watcher.claim(s.rewards); b.watcher.daily(s.daily); b.watcher.set_pause_for(s.rest as i64); b.watcher.pills(s.pills); b.watcher.herbs(s.herbs); b.reach(); b.awake(); b.prefer(); b.regular(); b
    }
    pub fn still(&self) -> bool { self.settings.performance }
    pub fn page(&self) -> Page { self.open[if self.mode == MIMIC { 1 } else { 0 }] }
    /// What tells one look of the window from another. When it changes, the old look fades into the new one.
    pub fn view(&self) -> (usize, Page, bool, bool, usize, usize) { (self.mode, self.page(), self.setup, self.tips, self.topic, self.settings.theme) }

    // ---- The settings

    /// Opens the page of the settings over everything else, or closes it. What runs goes on. The page needs the large window.
    pub fn gear(&mut self, on: bool) {
        if on == self.setup { return; } if on { self.shrink(false); }
        self.leave(); if self.waiting.is_some() { self.quiet(); } self.tips = false; self.setup = on; self.focus = Some(if on { Focus::Back } else { Focus::Start });
    }
    /// Back: from the tips to the settings, and from there to the app.
    pub fn backward(&mut self) { if self.tips { self.tips = false; self.focus = Some(Focus::Back); } else { self.gear(false); } }
    /// Opens the tips over the settings.
    pub fn advise(&mut self, topic: usize) { self.topic = topic; if !self.tips { self.tips = true; self.focus = Some(Focus::Guide); } }
    /// The tips that belong to the open mode.
    pub fn topic_of_mode(&self) -> usize { if self.mode == MIMIC { 2 } else { 1 } }
    pub fn theme(&mut self, n: usize) { if n != self.settings.theme { self.settings.theme = n; self.save(); } }
    /// The user wants the small bar, or the large window.
    pub fn shrink(&mut self, on: bool) { if on == self.mini { return; } self.gear(false); self.leave(); if self.waiting.is_some() { self.quiet(); } self.mini = on; self.settings.small = on; self.focus = Some(Focus::Shape); self.save(); }
    pub fn pin(&mut self) { self.settings.on_top = !self.settings.on_top; self.save(); }
    pub fn browser(&mut self, worked: bool) { self.lost = !worked; self.lost_at = self.t; }
    pub fn name_copied(&mut self, worked: bool) { self.maker = if worked { "Copied" } else { "Try Again" }; self.maker_at = self.t; }
    /// What just happened to the name of the maker, or "".
    pub fn maker_says(&self) -> &'static str { self.maker }
    fn save(&mut self) -> bool {
        let Some(e) = self.settings.save() else { self.save_told.clear(); return true; };
        let text = format!("Could not save your choice: {e}"); self.save_told = text.clone(); if self.mode == MIMIC { self.refuse(&text); } else { self.tell(&text, true); } false
    }
    fn decide_setup(&mut self) {
        self.note.clear(); self.bad = false;
        if self.taken.contains(&true) { self.note = self.taken_words() + " used by another program. Choose another key."; self.bad = true; }
        if !self.save_told.is_empty() { self.note = self.save_told.clone(); self.bad = true; }
        if self.lost && self.t < self.lost_at + 8.0 { self.note = format!("The browser could not be opened. The page is {}", &HOME[8..]); self.bad = true; }
        self.say_more();
    }
    fn taken_words(&self) -> String { let k: Vec<String> = (2..4).filter(|n| self.taken[*n]).map(|n| keys::name(self.keys[n])).collect(); k.join(" and ") + if k.len() == 1 { " is" } else { " are" } }

    // ---- The modes and the pages

    /// Shows this mode, also the next time.
    pub fn go(&mut self, n: usize) {
        self.gear(false); if self.mode == n { return; }
        if self.waiting.is_some() { self.quiet(); } if self.link_focused { self.focus = Some(Focus::Start); } self.leave(); self.mode = n; self.unlisted = true; self.settings.mode = n; self.save();
        // The ring fills up before the eyes of the user.
        if n == CULTIVATE { self.level = 0.0; }
    }
    /// The mode after this one, for the ring of the small window.
    pub fn next_mode(&self) -> usize { if self.mode == MIMIC { CULTIVATE } else { MIMIC } }
    pub fn turn_to(&mut self, p: Page) { self.leave(); self.gear(false); let m = if self.mode == MIMIC { 1 } else { 0 }; self.open[m] = p; if self.link_focused { self.focus = Some(Focus::Start); } if self.waiting.is_some() { self.quiet(); } }
    /// The field of the link is there: without a good one, or while the user is in it.
    pub fn field(&self) -> bool { self.settings.link.is_empty() || self.link_focused }
    /// Change: the link can be typed again.
    pub fn change_link(&mut self) { self.before = self.settings.link.clone(); self.link_focused = true; self.focus = Some(Focus::Link); }
    /// Escape in the field: the old link is back. True when the field is closed.
    pub fn old_link(&mut self) { if !self.before.is_empty() { let b = self.before.clone(); self.type_link(&b); } self.shut(); }
    /// The user is done with the field of the link. Without a good link it stays.
    pub fn shut(&mut self) { if !self.settings.link.is_empty() { self.link_focused = false; self.before.clear(); self.focus = Some(Focus::Change); } }

    // ---- The switches and the numbers

    pub fn on(&self, s: Switch) -> bool { let t = &self.settings; match s { Switch::Afk => t.afk, Switch::Feed => t.pills, Switch::Claim => t.rewards, Switch::Herbs => t.herbs, Switch::Stats => t.stats, Switch::Daily => t.daily, Switch::Alerts => t.alerts, Switch::Calm => t.performance, Switch::Wish(n) => t.wishes[n], Switch::Need(n) => t.needs[n] } }
    pub fn set(&mut self, s: Switch, on: bool) {
        let t = &mut self.settings;
        match s {
            Switch::Afk => { t.afk = on; self.awake(); } Switch::Feed => { t.pills = on; self.watcher.pills(on); } Switch::Claim => { t.rewards = on; self.watcher.claim(on); } Switch::Herbs => { t.herbs = on; self.watcher.herbs(on); self.test.text.clear(); }
            Switch::Stats => { t.stats = on; self.regular(); self.test.text.clear(); } Switch::Daily => { t.daily = on; self.watcher.daily(on); self.test.text.clear(); } Switch::Alerts => { t.alerts = on; self.reach(); self.test.text.clear(); }
            Switch::Calm => { t.performance = on; self.turn = 0.0; } Switch::Wish(n) => { t.wishes[n] = on; self.prefer(); } Switch::Need(n) => { t.needs[n] = on; self.prefer(); }
        }
        self.save();
    }
    /// A few words more on a switch, in capital letters as the engines say them.
    pub fn words(&self, s: Switch) -> String {
        let t = &self.settings; let on = self.watcher.on(); let no_link = || "NO LINK".to_string();
        match s {
            Switch::Afk => match self.watcher.next_click().filter(|_| t.afk) { None => String::new(), Some(_) if self.state.as_ref().is_some_and(|s| s.click_fails) => "CANNOT CLICK".into(), Some(n) if n > self.now => format!("NEXT {}", clock(n - self.now)), Some(n) => format!("WAITING {}", clock(n - self.now + AntiAfk::PATIENCE)) },
            Switch::Feed if t.pills && on => self.watcher.pill_words(), Switch::Claim if t.rewards && on => self.watcher.claim_words(),
            Switch::Herbs if t.herbs => if t.link.is_empty() { no_link() } else if on { self.watcher.herb_words() } else { String::new() },
            Switch::Daily if t.daily && t.link.is_empty() => no_link(),
            Switch::Stats if t.stats => if t.link.is_empty() { no_link() } else { match self.watcher.next_report() { None => String::new(), Some(n) if n > self.now => format!("NEXT {}", clock(n - self.now)), Some(_) => "WAITING".into() } },
            _ => String::new(),
        }
    }
    /// The number after the last one of the rounds means: until it is stopped.
    pub fn number(&self, n: Number) -> i32 { let s = &self.settings; match n { Number::Seconds => s.seconds, Number::Minutes => s.minutes, Number::Often => s.often, Number::Rest => s.rest, Number::Rounds => if s.rounds == 0 { MOST_ROUNDS + 1 } else { s.rounds }, Number::Speed => s.speed } }
    /// Least, most and step.
    pub fn range(n: Number) -> (i32, i32, i32) { use crate::rules::Pause; match n { Number::Seconds => (settings::LEAST_SECONDS, settings::MOST_SECONDS, 5), Number::Minutes => (AntiAfk::LEAST as i32, AntiAfk::MOST as i32, 1), Number::Often => (settings::OFTEN.0, settings::OFTEN.1, settings::OFTEN_STEP), Number::Rest => (Pause::LEAST as i32, Pause::MOST as i32, 1), Number::Rounds => (1, MOST_ROUNDS + 1, 1), Number::Speed => (settings::LEAST_SPEED, settings::MOST_SPEED, 25) } }
    pub fn said(&self, n: Number) -> String { let v = self.number(n); match n { Number::Seconds => format!("{v} s"), Number::Rounds => rounds_words(v), Number::Speed => speed_words(v), _ => format!("{v} min") } }
    /// It works at once. It is saved when the user has finished, with `chosen`, and not at every step.
    pub fn set_number(&mut self, n: Number, v: i32) {
        let (least, most, _) = Self::range(n); let v = v.clamp(least, most); if v == self.number(n) { return; } let s = &mut self.settings;
        match n { Number::Seconds => s.seconds = v, Number::Minutes => { s.minutes = v; self.awake(); } Number::Often => { s.often = v; self.regular(); } Number::Rest => { s.rest = v; self.watcher.set_pause_for(v as i64); } Number::Rounds => s.rounds = if v > MOST_ROUNDS { 0 } else { v }, Number::Speed => s.speed = v }
    }
    pub fn chosen(&mut self) { self.save(); }
    /// What cannot be changed now: the time until the alert while it watches, and everything of a macro while one runs.
    pub fn free(&self, n: Number) -> bool { match n { Number::Seconds => !self.watcher.on(), Number::Rounds | Number::Speed => self.doing.mode == MacroMode::Idle, _ => true } }
    fn prefer(&self) { let (w, n) = (self.settings.wishes, self.settings.needs); self.watcher.wish(PillWishes { sleep: w[0], lower: w[1], boosts: w[2], fortune: w[3], server: n[0], blessing: n[1], mandate: n[2], territory: n[3] }); }
    fn regular(&self) { self.watcher.report(self.settings.stats, self.settings.often as i64); }
    fn awake(&self) { self.watcher.keep_awake(self.settings.afk, self.settings.minutes as i64); }

    // ---- Cultivation

    pub fn watch(&mut self, on: bool) {
        if on == self.watcher.on() { return; }
        if on { self.looks.clear(); self.look_count = 0; self.seen_count = 0; self.alert_count = 0; self.began = None; self.session = 0.0; self.told.text.clear(); self.level = 0.0; self.watcher.set_seconds(self.settings.seconds as i64); } else { self.tell("Stopped.", false); }
        self.state = None; self.watcher.set_on(on);
    }
    pub fn pause(&mut self) { let on = self.watcher.paused_until().is_some(); self.watcher.set_paused(!on); }
    fn tell(&mut self, text: &str, bad: bool) { self.told = Said { text: text.into(), bad, until: self.t + 8.0 }; }
    /// Takes in a new look of the watcher. There is about one a second.
    fn learn(&mut self) {
        let on = self.watcher.on(); if let (Some(b), true) = (self.began, on) { self.session = self.t - b; }
        let Some(s) = (if on { self.watcher.now() } else { None }) else { return; };
        // Two looks without a gain can say the same, for example while an alert is out. There is one a second, so then the time tells them apart. Each gain has its own time.
        if self.state.as_ref().is_some_and(|o| same(o, &s)) && (s.seen || self.t - self.looked_at < 1.0) { return; }
        self.looked_at = self.t; self.alert_count = s.alerts; if self.began.is_none() { self.began = Some(self.t); } let (paused, seen) = (s.paused, s.seen); self.state = Some(s);
        // During a pause nobody has to train, so these looks say nothing.
        if paused { return; }
        self.look_count += 1; if seen { self.seen_count += 1; self.gain_at = self.t; } self.looks.push(seen); if self.looks.len() > 100 { self.looks.remove(0); }
    }
    fn quiet_for(&self) -> f64 { self.state.as_ref().map_or(0.0, |s| (self.now - s.last_gain).max(0) as f64 / 1000.0) }
    fn say(&mut self, big: &str, small: &str, note: &str) { self.big = big.into(); self.small = small.into(); self.note = note.into(); }
    pub fn alarm(&self) -> bool { self.watcher.on() && self.state.as_ref().is_some_and(|s| s.alarm()) }
    fn alert_goal(&self) -> &str { if self.settings.alerts { &self.settings.link } else { "" } }
    /// What cultivation has to say.
    fn decide_watch(&mut self) {
        let (on, quiet, s) = (self.watcher.on(), self.quiet_for(), self.state.clone()); self.third.clear(); self.bad = false; let until = self.watcher.paused_until();
        match &s {
            _ if !on => self.say("IDLE", "", "Press Start when you begin to train."),
            None => self.say("LINKING", "FINDING THE GAME", "Looking for the game..."),
            Some(s) if until.is_some() => { let (left, why) = (until.unwrap_or(0) - self.now, if s.paused && s.text.starts_with("You are walking") { "You are walking. " } else { "" }); self.say("PAUSED", &format!("{} LEFT", clock(left)), &format!("{why}No alert goes out and nothing is pressed.")); }
            Some(s) if s.alarm() => { self.say(match s.view { View::Closed => "NO GAME", View::Minimized => "NO VIEW", _ => "STOPPED" }, &format!("FOR {}", long(quiet)), &s.text); self.bad = true; }
            Some(s) => {
                let big = match &s.gain { Some(g) => g.split(' ').next().unwrap_or(g), None if s.seen || s.kind.is_some() => "TRAINING", None => "WAITING" }; let small = match s.kind { Some(k) => k.to_uppercase(), None if s.seen => "GAIN SEEN".into(), None => "FOR A GAIN".into() };
                self.say(big, &small, &s.text);
                // The ring says how much and of what.
                if s.gain.is_some() { if self.note.starts_with("Cultivating") { self.note = "Cultivating.".into(); } self.third = if quiet < 3.0 { "NOW".into() } else { long(quiet) + " AGO" }; }
                self.bad = s.text.starts_with("Could not");
            }
        }
        if !self.told.text.is_empty() && (!on || self.t < self.told.until) { self.note = self.told.text.clone(); self.bad = self.told.bad; }
        // It works without Discord, but nobody should wait for a message that never comes.
        if !self.alarm() && self.big != "PAUSED" && self.note.chars().count() < 60 && self.alert_goal().is_empty() { self.note += if self.settings.link.is_empty() { "\nThere is no webhook link, so no alert is sent." } else { "\nAlerts are switched off, so no alert is sent." }; }
        if !self.test.text.is_empty() && self.page() != Page::Discord { self.note = self.test.text.clone(); self.bad = self.test.bad; }
        if self.t < self.key_note.until { self.note = self.key_note.text.clone(); self.bad = self.key_note.bad; }
    }
    pub fn days(&self) -> Vec<Day> { self.watcher.days() }

    // ---- Macros

    fn busy(&self) -> bool { self.macros.now().mode != MacroMode::Idle }
    /// Says for a few seconds why something does not happen.
    fn refuse(&mut self, text: &str) { self.aside = Said { text: text.into(), bad: true, until: self.t + 7.0 }; self.aside_mode = self.mode; }
    /// The macro that Start plays, or None when there is none.
    pub fn choice(&self) -> Option<&MacroInfo> { self.saved.iter().find(|m| m.name == self.settings.chosen).or(self.saved.first()) }
    pub fn choose(&mut self, name: &str) { self.unsure = None; if name != self.settings.chosen { self.settings.chosen = name.into(); self.save(); } }
    /// The next macro, or the one before.
    pub fn step(&mut self, way: i32) { let n = self.saved.len() as i32; if let Some(at) = self.choice().and_then(|c| self.saved.iter().position(|m| m.name == c.name)) { let to = self.saved[(at as i32 + way + n).rem_euclid(n) as usize].name.clone(); self.choose(&to); } }
    /// Starts a recording, or ends it.
    pub fn tape(&mut self) {
        match self.macros.now().mode { MacroMode::Recording => { self.halt(); return; } MacroMode::Playing => { self.refuse("The macro is still playing. Stop it first, then record."); return; } _ => {} }
        self.quiet(); self.leave(); self.aside.text.clear(); match self.macros.record() { Some(why) => self.refuse(&why), None => self.begun() }
    }
    /// Plays the chosen macro, or ends that.
    pub fn play_stop(&mut self) {
        match self.macros.now().mode { MacroMode::Playing => { self.halt(); return; } MacroMode::Recording => { self.refuse("A macro is being recorded. Stop that first, then play."); return; } _ => {} }
        self.quiet(); self.leave(); self.aside.text.clear(); self.saved = self.macros.all(); let Some(name) = self.choice().map(|m| m.name.clone()) else { self.refuse("Record a macro first."); return; };
        match self.macros.play(&name, self.settings.rounds, self.settings.speed as f64 / 100.0) { Some(why) => self.refuse(&why), None => self.begun() }
    }
    fn begun(&mut self) { self.answer.clear(); self.halted = false; self.done = false; self.rounds_seen = 0; self.swept = 0.0; }
    fn halt(&mut self) { self.quiet(); self.halted = true; self.answer = "Stopped.".into(); self.macros.stop(); }
    /// Takes in the newest moment of the macros.
    fn mind(&mut self, past: f64, host: &mut dyn Host) {
        let was = std::mem::replace(&mut self.doing, self.macros.now()); // The list is read from the disk, so only while it can be seen, and not for each picture while a macro runs: then it does not change.
        if self.mode == MIMIC && (self.doing.mode == MacroMode::Idle || self.doing.mode != was.mode || self.unlisted) { self.saved = self.macros.all(); self.unlisted = false; } self.spare(self.doing.mode, host);
        let mut finished = if self.doing.mode == MacroMode::Playing { self.doing.round - 1 } else { self.rounds_seen };
        if was.mode != MacroMode::Idle && self.doing.mode == MacroMode::Idle {
            if was.mode == MacroMode::Recording { self.taped(); } else if !self.halted && self.doing.stopped_why.is_empty() { self.done = true; finished = was.rounds; }
        }
        if finished > self.rounds_seen { self.rounds_seen = finished; self.round_at = self.t; self.swept = 0.0; }
        let want = if self.doing.mode == MacroMode::Playing && self.doing.length > 0 { (self.doing.milliseconds as f64 / self.doing.length as f64).min(1.0) } else { 0.0 };
        self.swept = if self.still() || want < self.swept { want } else { self.swept + (want - self.swept) * (1.0 - (-14.0 * past).exp()) };
        if self.unsure.is_some() && (self.t > self.asked_at + 5.0 || self.doing.mode != MacroMode::Idle) { self.unsure = None; }
        if self.naming.is_some() && !self.title_focused { self.named(true); }
    }
    /// A recording has ended. It is chosen at once, so that Start plays it. Without a name nothing was saved.
    fn taped(&mut self) {
        if !self.doing.name.is_empty() { self.settings.chosen = self.doing.name.clone(); self.save(); }
        // When it stopped by itself, the reason counts more.
        if self.halted || self.doing.stopped_why.is_empty() { self.answer = self.doing.text.clone(); }
    }
    /// Opens the field for a new name, in the row of the chosen macro.
    pub fn rename(&mut self) {
        let Some(name) = self.choice().map(|m| m.name.clone()) else { return; }; if self.busy() { return; }
        self.unsure = None; self.settings.chosen = name.clone(); self.title = name.clone(); self.naming = Some(name); self.title_focused = true; self.focus = Some(Focus::Title);
    }
    /// The user is done with the field. False when the name was refused, and then it stays open.
    pub fn named(&mut self, keep: bool) -> bool {
        let Some(from) = self.naming.take() else { return true; }; let to = self.title.trim().to_string(); let asked = keep && !to.is_empty() && to != from; let names: Vec<String> = self.saved.iter().map(|m| m.name.clone()).collect();
        let no = if asked { self.macros.rename(&from, &to) } else { None };
        if let Some(no) = &no { self.refuse(no); if self.title_focused { self.naming = Some(from); return false; } }
        else if asked {
            // The engine may have cleaned the name, so it is looked up.
            self.saved = self.macros.all(); if let Some(n) = self.saved.iter().find(|m| !names.contains(&m.name)).map(|m| m.name.clone()) { if self.settings.chosen == from { self.settings.chosen = n; } } self.save();
        }
        if self.title_focused { self.title_focused = false; self.focus = Some(Focus::Shelf); } true
    }
    /// The first press asks, the second one deletes. A double click is not an answer.
    pub fn remove(&mut self) {
        let Some(name) = self.choice().map(|m| m.name.clone()) else { return; }; if self.busy() { return; } self.named(true);
        if self.unsure.as_ref() != Some(&name) { self.unsure = Some(name); self.asked_at = self.t; self.aside.text.clear(); return; }
        if self.t < self.asked_at + 0.5 { return; } self.unsure = None; let at = self.saved.iter().position(|m| m.name == name).unwrap_or(0);
        if let Some(why) = self.macros.delete(&name) { self.refuse(&why); return; }
        self.saved = self.macros.all(); let next = self.saved.get(at.min(self.saved.len().saturating_sub(1))).map(|m| m.name.clone()).unwrap_or_default(); self.choose(&next);
    }
    /// Another page or mode: nothing is asked any more, and a new name counts.
    pub fn leave(&mut self) { self.unsure = None; if self.naming.is_some() { if self.title_focused { self.title_focused = false; self.focus = Some(Focus::Start); } self.named(true); } }
    /// A click beside everything.
    pub fn click_ground(&mut self) { if self.waiting.is_some() { self.ask(None); } if self.link_focused { self.shut(); } self.named(true); self.unsure = None; }

    fn round_words(&self) -> String { format!("{}{}", self.doing.round, if self.doing.rounds > 0 { format!(" / {}", self.doing.rounds) } else { String::new() }) }
    /// It stopped by itself, and the user has not been told anything else since then.
    pub fn broken(&self) -> bool { self.doing.mode == MacroMode::Idle && !self.doing.stopped_why.is_empty() && self.answer.is_empty() }
    /// What the macros have to say.
    fn decide_macro(&mut self) {
        let s = self.doing.clone(); let tape = s.mode == MacroMode::Recording; let time = clock(s.milliseconds as i64); self.third.clear(); self.bad = false;
        if s.mode == MacroMode::Idle {
            let answer = self.answer.clone();
            if self.broken() { self.say("STOPPED", "BY ITSELF", &format!("{}{}", s.stopped_why, if s.missed { format!(" {}", s.text) } else { String::new() })); self.bad = true; }
            else if self.done { let n = self.rounds_seen; self.say("DONE", &format!("{n} ROUND{}", if n == 1 { "" } else { "S" }), "Start plays it again."); }
            else { let note = if !answer.is_empty() { answer.clone() } else { match self.choice() { None => "Press Record, then play in Roblox.".into(), Some(m) => format!("Press Start to play {}.", m.name) } }; self.say("IDLE", "", &note); }
            self.bad |= answer.starts_with("Something") || s.missed && answer == s.text;
            if answer.is_empty() && !self.done && !self.broken() && self.taken.contains(&true) { self.note = self.taken_words() + " used by another program. Choose another one in the settings, or use the buttons."; }
        } else if s.waiting {
            let first = if tape { s.inputs == 0 && s.milliseconds == 0 } else { s.round <= 1 && s.milliseconds == 0 }; self.bad = true;
            // It can also wait because something covers the place of a click. Then only the engine knows what to say.
            if s.text.contains("covers") { self.say("WAITING", "GAME IS COVERED", &s.text); }
            else { let note = if first { format!("Now click on Roblox. The {} starts there.", if tape { "recording" } else { "macro" }) } else if tape { "Roblox is not in front. Click on it, and the recording goes on.".into() } else { "Roblox is not in front. Click on it to go on.".to_string() }; self.say("WAITING", "FOR THE GAME", &note); }
            if !first { self.third = if tape { format!("REC {time}") } else { format!("ROUND {}", self.round_words()) }; }
        } else if tape { self.say(&time, "REC", "Recording. Stop saves it."); } else { let r = self.round_words(); self.say(&r, "ROUND", &format!("Playing {}.", s.name)); }
        if let Some(u) = &self.unsure { self.note = format!("Press again to move {u} to the Recycle Bin."); self.bad = true; }
        self.say_more();
    }
    /// What counts more than the rest for some seconds: a key that is chosen, and something that was refused.
    fn say_more(&mut self) {
        if let Some(n) = self.waiting { self.note = format!("Press the new key for {}. Esc keeps {}.", KEY_WORDS[n], keys::name(self.keys[n])); self.bad = false; }
        else if self.t < self.key_note.until { self.note = self.key_note.text.clone(); self.bad = self.key_note.bad; }
        else if self.t < self.aside.until && !self.aside.text.is_empty() && self.aside_mode == self.mode { self.note = self.aside.text.clone(); self.bad = true; }
    }
    /// The three numbers below the note.
    pub fn facts(&self) -> [String; 3] {
        if self.mode != MIMIC { return [hours((self.session * 1000.0) as i64), share(self.seen_count, self.look_count - self.seen_count), self.alert_count.to_string()]; }
        let none = || "–".to_string(); let d = &self.doing; if d.mode == MacroMode::Recording { return [span(d.milliseconds as f64), d.inputs.to_string(), none()]; }
        // The length and the inputs of the macro, and how long all rounds take, or what is left of them.
        let plays = d.mode == MacroMode::Playing; let Some(m) = (if plays { self.saved.iter().find(|i| i.name == d.name) } else { None }).or(self.choice()) else { return [none(), none(), none()]; };
        let all = if plays { d.rounds } else { self.settings.rounds }; let one = m.milliseconds as f64 * 100.0 / self.settings.speed as f64; let mut left = one * all as f64;
        if plays && d.length > 0 { left -= one * ((d.round.max(1) - 1) as f64 + (d.milliseconds as f64 / d.length as f64).min(1.0)); }
        [span(m.milliseconds as f64), m.inputs.to_string(), if all == 0 { "No end".into() } else { span(left.max(0.0)) }]
    }
    pub fn fact_name(&self, n: usize) -> &'static str { if self.mode != MIMIC { ["Session", "With a gain", "Alerts"][n] } else if n == 2 && self.doing.mode == MacroMode::Playing { "Time left" } else { ["Length", "Inputs", "Total time"][n] } }
    /// The name on the page of the macros, and how long it is, for the field with the two arrows.
    pub fn picked(&self) -> (String, String) { let m = if self.doing.mode == MacroMode::Playing { self.saved.iter().find(|i| i.name == self.doing.name) } else { None }.or(self.choice()); m.map_or(("No macros yet".into(), String::new()), |m| (m.name.clone(), format!("{}, {}", span(m.milliseconds as f64), inputs(m.inputs)))) }

    // ---- Discord

    /// Where the alerts go, or "" for nowhere.
    fn reach(&self) { self.watcher.set_link(self.alert_goal()); self.watcher.set_cards(&self.settings.link); self.watcher.set_ping(&self.settings.ping); }
    /// The link or the ID was typed. "" when it is wrong, and then it is not used.
    pub fn type_link(&mut self, text: &str) { self.link_text = text.into(); let t = text.trim(); let good = if discord::is_link(t) { t.to_string() } else { String::new() }; self.test.text.clear(); if good != self.settings.link { self.settings.link = good; self.reach(); self.save(); } }
    pub fn type_ping(&mut self, text: &str) { self.ping_text = text.into(); let t = text.trim(); let good = if settings::is_id(t) { t.to_string() } else { String::new() }; self.test.text.clear(); if good != self.settings.ping { self.settings.ping = good; self.reach(); self.save(); } }
    /// A test alert with a picture of the game. True when it has to be sent now, on a thread of its own, which then calls `tested`.
    pub fn try_out(&mut self) -> bool {
        if self.testing { return false; } let there = self.page() == Page::Discord;
        if self.settings.link.is_empty() { self.tried(if there { "Paste a webhook link first." } else { "Paste a webhook link on the Discord page first." }, true); return false; }
        if !self.settings.alerts { self.tried(if there { "Turn on Alerts first." } else { "Turn on Alerts on the Discord page first." }, true); return false; }
        self.testing = true; self.tried("Sending a test...", false); true
    }
    /// `to`: the link when it was sent. For another one the answer means nothing.
    pub fn tested(&mut self, wrong: &str, to: &str) { self.testing = false; if to == self.settings.link { if wrong.is_empty() { self.tried("Test sent. Look in Discord.", false); } else { self.tried(wrong, true); } } }
    fn tried(&mut self, text: &str, bad: bool) { self.test = Said { text: text.into(), bad, until: self.t + 20.0 }; }
    /// One sentence about Discord, or "" while there is nothing to say, and if it is a warning. Never the link.
    pub fn discord_note(&self) -> (String, bool) {
        if self.test.bad && !self.test.text.is_empty() { return (self.test.text.clone(), true); }
        if !self.link_text.trim().is_empty() && self.settings.link.is_empty() { return ("This is not a Discord webhook link, so nothing is sent.".into(), true); }
        if !self.ping_text.trim().is_empty() && self.settings.ping.is_empty() { return ("A Discord ID has only numbers, 17 to 20 of them. Nobody is pinged.".into(), true); }
        (if !self.test.text.is_empty() { self.test.text.clone() } else if self.settings.link.is_empty() { "Discord: Edit Channel > Integrations > Webhooks > Copy Webhook URL".into() } else { String::new() }, false)
    }

    // ---- The hotkeys

    /// Takes the hotkeys from Windows. Once, when the window is there.
    pub fn take_keys(&mut self, host: &mut dyn Host) { for n in 2..4 { self.last_id += 1; self.ids[n] = self.last_id; self.taken[n] = !host.take_key(self.last_id, self.keys[n]); } self.tell_own(); }
    /// The app ends: every key is free again.
    pub fn give_keys(&mut self, host: &mut dyn Host) { self.spare(MacroMode::Idle, host); for n in 2..4 { if !self.taken[n] { host.drop_key(self.ids[n]); } } }
    /// With Shift, Ctrl and Alt in the upper half, as in `keys::Key`.
    fn tell_own(&self) { self.macros.set_own(&self.keys[2..]); }
    /// Waits for a new key.
    pub fn ask(&mut self, n: Option<usize>) { self.waiting = n; self.key_note.until = -99.0; }
    /// Something else happens, so the keys have nothing more to say.
    fn quiet(&mut self) { self.ask(None); }
    /// A key came while one is waited for. It becomes the hotkey, or the old one stays and the note says why.
    pub fn press(&mut self, k: Key, host: &mut dyn Host) {
        let code = keys::code(k); let Some(n) = self.waiting else { return; }; if matches!(code, 16..=18 | 91 | 92 | 160..=165) { return; }
        // One of these may be the new key.
        let runs = self.spare_for; self.spare(MacroMode::Idle, host);
        self.last_id += 1; let (id, other) = (self.last_id, 5 - n); let stays = format!(" {} stays.", keys::name(self.keys[n])); self.waiting = None; let mut bad = false;
        let no = keys::refuse(k).or_else(|| (self.keys[other] == k).then(|| format!("{} is already the key for {}.", keys::name(k), KEY_WORDS[other])));
        let note = if code == keys::ESCAPE || k == self.keys[n] && !self.taken[n] { stays.trim().to_string() } else if let Some(no) = no { bad = true; no + &stays } else if !host.take_key(id, k) { bad = true; format!("{} is used by another program.{stays}", keys::name(k)) }
        else {
            // The new key is safe, so the old one can go.
            if !self.taken[n] { host.drop_key(self.ids[n]); } self.keys[n] = k; self.settings.hot[n] = k; self.ids[n] = id; self.taken[n] = false; self.fresh = Some(n); self.tell_own();
            let mut s = format!("{} is now the key for {}.", keys::name(k), KEY_WORDS[n]); if !self.save() { bad = true; s += " It could not be saved, so it is gone after closing."; } s
        };
        self.spare(runs, host); self.key_note = Said { text: note, bad, until: self.t + 6.0 };
    }
    /// Windows gives a hotkey only when exactly its Ctrl, Alt and Shift are down. A macro can hold one of them itself, and then nobody could stop it. So while one runs, its two keys work with all the others too.
    fn spare(&mut self, now: MacroMode, host: &mut dyn Host) {
        if now == self.spare_for { return; } for (id, _) in std::mem::take(&mut self.spare) { host.drop_key(id); } self.spare_for = now; if now == MacroMode::Idle { return; }
        // The key that stops it comes first, if both are the same but for these three.
        for n in if now == MacroMode::Recording { [2, 3] } else { [3, 2] } { if self.taken[n] { continue; } for with in 0..8 {
            let k = keys::code(self.keys[n]) | if with & 1 != 0 { keys::SHIFT } else { 0 } | if with & 2 != 0 { keys::CONTROL } else { 0 } | if with & 4 != 0 { keys::ALT } else { 0 };
            if self.keys.contains(&k) || self.spare.iter().any(|s| s.1 == k) || keys::refuse(k).is_some() { continue; }
            self.last_id += 1; if host.take_key(self.last_id, k) { self.spare.push((self.last_id, k)); }
        } }
    }
    /// Windows says that one of the hotkeys was pressed.
    pub fn hotkey(&mut self, id: i32, host: &mut dyn Host) {
        let mut n = (2..4).find(|n| self.ids[*n] == id);
        if n.is_none() { if let Some(more) = self.spare.iter().find(|s| s.0 == id).map(|s| s.1) { if self.waiting.is_some() { self.press(more, host); return; } n = (if self.spare_for == MacroMode::Recording { [2, 3] } else { [3, 2] }).into_iter().find(|i| keys::code(self.keys[*i]) == keys::code(more)); } }
        // While a new key is waited for, a hotkey is only a key. And the press that chose a key does not count as its first use.
        let Some(n) = n else { return; }; if self.waiting.is_none() && self.fresh.is_some_and(|f| self.keys[f] == self.keys[n]) { return; } if self.waiting.is_some() { self.press(self.keys[n], host); return; }
        self.go(MIMIC); if n == 2 { self.tape(); } else { self.play_stop(); }
    }
    /// The hotkey for a button, or "" while another program has it.
    pub fn key_of(&self, n: usize) -> String { if self.taken[n] { String::new() } else { keys::name(self.keys[n]) } }

    // ---- What happens now

    pub fn tick(&mut self, host: &mut dyn Host) {
        let past = (self.t - self.last).clamp(0.0, 1.0); self.last = self.t; if !self.still() { self.turn += past; }
        if self.fresh.is_some_and(|f| !host.down(self.keys[f])) { self.fresh = None; }
        if !self.test.text.is_empty() && !self.testing && self.t > self.test.until { self.test = Said::default(); }
        if !self.maker.is_empty() && self.t > self.maker_at + MAKER_TIME { self.maker = ""; }
        self.learn(); self.mind(past, host); if self.mode == MIMIC { self.decide_macro(); } else { self.decide_watch(); } if self.setup { self.decide_setup(); } if self.mini { self.decide_line(); }
        let l = self.lights(); self.other = Light::Off; let o = self.next_mode(); if l[o] > self.other { self.other = l[o]; self.other_mode = o; }
        self.spin(past);
    }
    /// Between two looks: only what moves goes on.
    pub fn drift(&mut self) { let past = (self.t - self.last).clamp(0.0, 1.0); self.last = self.t; if !self.still() { self.turn += past; } self.spin(past); }
    /// After an error that nobody expected: the macros stop, and it is said. The watch goes on, because an alert too much is better than none.
    pub fn fail(&mut self, why: &str) { self.halted = true; self.macros.stop(); let text = format!("Something went wrong: {why}"); self.answer = text.clone(); self.tell(&text, true); }
    /// What cultivation, alchemy and the macros do.
    pub fn lights(&self) -> [Light; 3] { [if self.alarm() { Light::Look } else if self.watcher.on() { Light::On } else { Light::Off }, Light::Off, if self.broken() { Light::Look } else if self.doing.mode != MacroMode::Idle { Light::On } else { Light::Off }] }
    fn spin(&mut self, past: f64) {
        // In whole seconds when nothing moves, so that the ring stays the same between two looks.
        let quiet = if self.still() { self.quiet_for().floor() } else { self.quiet_for() };
        let want = if !self.watcher.on() { 0.0 } else if let Some(u) = self.watcher.paused_until() { (((u - self.now) / 1000) as f64 / (60.0 * self.settings.rest as f64)).min(1.0) } else { match &self.state { None => 1.0, Some(s) if s.paused => 1.0, Some(s) if s.alarm() => 0.0, _ => (1.0 - quiet / self.settings.seconds as f64).max(0.0) } };
        self.aim = want; if self.still() { self.level = want; return; } self.level += (want - self.level) * (1.0 - (-7.0 * past).exp());
    }
    /// The ring still goes to its place.
    pub fn settling(&self) -> bool { self.mode == CULTIVATE && (self.level - self.aim).abs() > 0.004 }
    /// 1 right after something happened, and 0 after so many seconds.
    fn flash(&self, since: f64, lasts: f64) -> f64 { if self.still() { 0.0 } else { (1.0 - (self.t - since) / lasts).max(0.0) } }
    /// What goes on, for the theme. The colors and the scale are added by the window. `cold`: Qi was trained last.
    pub fn see(&self, cold: bool) -> Scene {
        let (d, w) = (&self.doing, &self.state); let on = self.watcher.on(); let chosen = self.choice().and_then(|c| self.saved.iter().position(|m| m.name == c.name)).map_or(-1, |n| n as i32);
        let act = if self.mode != MIMIC { match w { _ if !on => Act::Off, None => Act::Seek, _ if self.watcher.paused_until().is_some() => Act::Pause, Some(s) if s.alarm() => Act::Stop, Some(s) if s.paused => Act::Pause, _ => Act::Run } }
            else { match d.mode { MacroMode::Idle => if self.done { Act::Done } else if self.broken() { Act::Stop } else { Act::Off }, _ if d.waiting => Act::Seek, MacroMode::Recording => Act::Tape, _ => Act::Play } };
        Scene {
            mode: self.mode, still: self.still(), setup: self.setup, mini: self.mini, act, cold, level: self.level, wait: self.settings.seconds, turn: self.turn, flash: if self.mode == MIMIC { self.flash(self.round_at, 1.1) } else if on { self.flash(self.gain_at, 1.1) } else { 0.0 },
            swept: self.swept, round: d.round, rounds: d.rounds, ms: d.milliseconds as i64, macros: self.saved.len() as i32, chosen, big: self.big.clone(), small: self.small.clone(), third: self.third.clone(), alarm: self.mode != MIMIC && act == Act::Stop, ..Scene::default()
        }
    }
    /// All that the scene shows, so that it is drawn only when that changes, for when nothing moves by itself.
    pub fn now0(&self) -> String {
        if self.mode != MIMIC { return format!("{:.3}|{:?}|{}{:?}", self.level, self.state.as_ref().map(|s| (s.view, s.kind, s.alarm(), s.paused)), self.watcher.on(), self.watcher.paused_until()); }
        let d = &self.doing; format!("{:?}{}{}{}{}{:?}{}", d.mode, d.waiting, self.done, self.broken(), self.saved.len(), self.choice().map(|c| &c.name), if d.mode == MacroMode::Recording { d.milliseconds / 1000 } else { (self.swept * 180.0) as i32 })
    }
    /// Something goes on that can change without a click: then the window has to look again now and then. Otherwise it sleeps until something comes.
    pub fn lives(&self) -> bool {
        let soon = |u: f64| self.t <= u + 0.1; self.watcher.on() || self.doing.mode != MacroMode::Idle || self.fresh.is_some() || self.testing || self.unsure.is_some() || self.settling() && !self.still() || soon(self.key_note.until) || !self.aside.text.is_empty() && soon(self.aside.until) || !self.test.text.is_empty() || !self.maker.is_empty() || self.lost && soon(self.lost_at + 8.0) || soon(self.round_at + 1.1) || !self.told.text.is_empty() && soon(self.told.until) || self.broken() || self.alarm()
    }

    // ---- The small window. The large one has room for a sentence. Here only the part that counts is left, and the sentence is the tooltip.

    fn put(&mut self, text: &str, end: &str) { self.line = text.into(); self.rest = end.into(); }
    fn decide_line(&mut self) {
        self.line_bad = self.bad; if self.t < self.aside.until && !self.aside.text.is_empty() && self.aside_mode == self.mode { let a = self.aside.text.clone(); self.put(&a, ""); } else if self.mode == MIMIC { self.line_macro(); } else { self.line_watch(); }
        // One line, whatever the sentence was.
        self.line = self.line.replace('\n', " ");
    }
    fn line_watch(&mut self) {
        let (on, s, small, told) = (self.watcher.on(), self.state.clone(), self.small.clone(), !self.told.text.is_empty() && self.told.bad); let could = s.as_ref().is_some_and(|s| s.text.starts_with("Could not"));
        if told && (!on || self.t < self.told.until) { let t = self.told.text.clone(); self.put(&t, ""); self.line_bad = true; } else if !on { self.put("Not watching", ""); self.line_bad = false; }
        else { match &s {
            None => self.put("Finding the game", ""), _ if self.watcher.paused_until().is_some() => { self.put(&small.to_lowercase(), ""); self.line_bad = false; } Some(s) if s.alarm() || could => self.put(&s.text, ""),
            Some(s) if s.gain.is_some() => { let end = format!(", {}", self.third.to_lowercase()); self.put(s.kind.unwrap_or("Gain"), &end); } _ => self.put(&calm(&small), ""),
        } }
        if on && !self.alarm() && self.test.text.is_empty() { self.line_bad = told && self.t < self.told.until || could; }
    }
    fn line_macro(&mut self) {
        let s = self.doing.clone(); let time = self.facts()[2].clone(); let time = if time == "No end" { "no end".to_string() } else { time };
        if self.broken() { self.put(&s.stopped_why, ""); } else if s.mode == MacroMode::Idle && !self.answer.is_empty() && self.answer != "Stopped." { let a = self.answer.clone(); self.put(&a, ""); } else if self.done { let c = calm(&self.small); self.put(&c, ""); }
        else if s.mode == MacroMode::Idle { match self.choice().map(|m| m.name.clone()) { None => self.put("No macros yet", ""), Some(m) => self.put(&m, &format!(", {time}")) } }
        else if s.waiting { self.put(if s.text.contains("covers") { "The game is covered" } else { "Click on Roblox" }, ""); } else if s.mode == MacroMode::Recording { self.put("Recording", ""); } else { self.put(&s.name, &format!(", {time}{}", if time == "no end" { "" } else { " left" })); }
    }
}
#[cfg(test)]
mod tests { include!("brain_tests.rs"); }
