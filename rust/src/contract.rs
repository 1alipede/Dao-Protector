//! What the window and the engines know of each other. Times are local wall clock time in milliseconds since 1970-01-01 (see `rules::Time`),
//! so `time / DAY` is the day and `time % DAY` the time of day.
use crate::rules::{Time, View};
pub const DAY: i64 = 86_400_000;

/// What the window shows after each look.
#[derive(Clone, Debug)]
pub struct State {
    pub text: String, pub gain: Option<String>, pub kind: Option<&'static str>,
    /// `seen`: this look showed a gain.
    pub good: bool, pub alerted: bool, pub seen: bool, pub view: View,
    /// Since when there is no gain.
    pub last_gain: Time, pub alerts: u32,
    /// The next click against the idle kick, or None when that is off.
    pub next_click: Option<Time>, pub click_fails: bool, pub paused: bool,
}
impl State {
    /// The game cannot be seen at all. The window shows that at once, although the alert waits.
    pub fn hidden(&self) -> bool { matches!(self.view, View::Minimized | View::Closed) }
    pub fn alarm(&self) -> bool { !self.paused && (self.alerted || self.hidden()) }
}

/// The choices for Auto Pills. `sleep`: never the pills of 10x. `lower`: also pills below Supreme for the time. `boosts`: only while the boosts below run. `fortune`: the Fortune Pill runs while no refined pill does.
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct PillWishes { pub sleep: bool, pub lower: bool, pub boosts: bool, pub fortune: bool, pub server: bool, pub blessing: bool, pub mandate: bool, pub territory: bool }
impl Default for PillWishes { fn default() -> Self { PillWishes { sleep: false, lower: false, boosts: false, fortune: false, server: true, blessing: true, mandate: true, territory: true } } }

/// The totals of one day. `date`: days since 1970-01-01.
#[derive(Clone, PartialEq, Debug, Default)]
pub struct Day {
    pub date: i64, pub qi_seconds: f64, pub physique_seconds: f64, pub watch_seconds: f64,
    pub stops: u32, pub restarts: u32, pub pills: u32, pub brews: u32, pub rewards: u32,
    /// The totals of the profile, first and last seen that day, and what came on top between the looks.
    pub qi_first: Option<f64>, pub qi_last: Option<f64>, pub qi_gained: Option<f64>, pub physique_first: Option<f64>, pub physique_last: Option<f64>, pub physique_gained: Option<f64>,
    pub sent: bool,
}

/// The part that watches the gains, as the window uses it (IWatcher in the original). Every call returns at once, apart from `test`.
pub trait Watcher: Send + Sync {
    fn on(&self) -> bool; fn set_on(&self, on: bool);
    /// The newest look, or None before the first one of a session.
    fn now(&self) -> Option<State>;
    /// Seconds without a gain before the alert. Counts from the next session on.
    fn set_seconds(&self, n: i64);
    /// The webhook link and the Discord user ID to ping, "" for none.
    fn set_link(&self, link: &str); fn set_ping(&self, id: &str);
    /// The link for the status cards, or "".
    fn set_cards(&self, link: &str);
    fn keep_awake(&self, on: bool, minutes: i64); fn next_click(&self) -> Option<Time>;
    fn report(&self, on: bool, minutes: i64); fn next_report(&self) -> Option<Time>;
    fn pills(&self, on: bool); fn wish(&self, w: PillWishes); fn pill_words(&self) -> String;
    fn herbs(&self, on: bool); fn herb_words(&self) -> String;
    fn claim(&self, on: bool); fn claim_words(&self) -> String;
    fn daily(&self, on: bool); fn days(&self) -> Vec<Day>;
    fn set_paused(&self, on: bool); fn paused_until(&self) -> Option<Time>; fn set_pause_for(&self, minutes: i64);
    /// Server 2x, Blessing, Mandate and Territory for what is trained. None: not known.
    fn boosts(&self) -> [Option<bool>; 4];
    /// How long the pill of what is trained still works, in milliseconds.
    fn pill_left(&self) -> Option<i64>;
    /// Anti AFK has the game in front for its click.
    fn visiting(&self) -> bool;
    /// Sends a test alert. Takes a while. "" when it arrived, otherwise one plain sentence.
    fn test(&self) -> String;
    /// Before the app ends: stops, and keeps the totals.
    fn finish(&self);
}

#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)] pub enum MacroMode { #[default] Idle, Recording, Playing }
#[derive(Clone, PartialEq, Debug, Default)] pub struct MacroInfo { pub name: String, pub milliseconds: i32, pub inputs: i32 }
/// One moment of the macro part (MacroStatus in the original).
#[derive(Clone, PartialEq, Debug, Default)]
pub struct MacroStatus { pub mode: MacroMode, pub waiting: bool, pub text: String, pub stopped_why: String, pub name: String, pub round: i32, pub rounds: i32, pub milliseconds: i32, pub length: i32, pub inputs: i32, pub missed: bool }
/// Records keys and mouse in Roblox and plays them again (IMacro in the original). None means it worked, Some is one short sentence why not.
pub trait Macros: Send + Sync {
    fn now(&self) -> MacroStatus; fn all(&self) -> Vec<MacroInfo>;
    /// The virtual key codes of the app itself. They are never recorded.
    fn set_own(&self, keys: &[u32]);
    /// True while Anti AFK has the game in front for its click.
    fn set_visited(&self, f: Box<dyn Fn() -> bool + Send + Sync>);
    fn record(&self) -> Option<String>; fn play(&self, name: &str, rounds: i32, speed: f64) -> Option<String>; fn stop(&self);
    fn rename(&self, from: &str, to: &str) -> Option<String>; fn delete(&self, name: &str) -> Option<String>;
    /// Before the app ends: lets go of every key and button.
    fn finish(&self);
}
