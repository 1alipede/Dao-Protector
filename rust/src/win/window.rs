//! The window: one native window without a frame, in which the app draws every part itself. It only shows what the `Brain` says and tells it what the user does.
//! What is seen is kept as one picture. Only what changes is drawn into it, and only that goes to the screen.
use super::{emblem::{Emblem, Mood}, gfx::*, ink::{self, ink, look, own}, layer::{Bubble, Veil}, parts::{self, Part, Sign, Skin, ROWS}, secret, typing::{Did, Field, Step}};
use crate::{contract::MacroMode, picture::Rect, rules::Time, window::{brain::{pages_of, Brain, Focus, Host, Light, Number, Page, Switch, CULTIVATE, HOME, MAKER, MAKER_ID, MIMIC}, color::{mix, Color, WHITE}, keys::{self, Key}, scene::{Act, Scene}, settings::THEMES, tips}};
use std::{collections::HashMap, rc::Rc, sync::atomic::{AtomicBool, AtomicU32, Ordering}};
use windows::Win32::{Foundation::{HWND, POINT, RECT}, Graphics::Gdi::ClientToScreen, UI::{HiDpi::GetDpiForWindow, Input::KeyboardAndMouse::*, WindowsAndMessaging::*}};

/// The size of the large window and of the small one at 100 %.
pub const W: i32 = 440; pub const HIGH: i32 = 738; pub const BAR: (i32, i32) = (340, 56);
pub const RELEASE: &str = concat!("Version ", env!("CARGO_PKG_VERSION"), " Rust");
/// The window stays on top of the others. Before a click in the game it goes behind it for a moment: `win::mouse` asks here.
pub static PINNED: AtomicBool = AtomicBool::new(false);

#[derive(Clone, Copy, PartialEq, Eq, Hash, Debug)]
pub enum Id { Wheel, Start, Trial, Rec, Pause, Mode(usize), Tab(u8), Link, Change, Ping, Lamps, Num(u8), Sw(u8), Picker, Shelf, Rename, Remove, Week, Back, Themes, Chip(usize), Web, Maker, Gear, Pin, Shape, Hide, Close, Hints, Topic(usize), Guide, Title, Info(usize) }
use Id::*;
const PAGES: [Page; 7] = [Page::Watching, Page::Feeding, Page::Messages, Page::Sums, Page::Discord, Page::Replay, Page::Shelf];
const SWITCHES: [Switch; 16] = [Switch::Afk, Switch::Feed, Switch::Claim, Switch::Herbs, Switch::Stats, Switch::Daily, Switch::Alerts, Switch::Calm, Switch::Wish(0), Switch::Wish(1), Switch::Wish(2), Switch::Wish(3), Switch::Need(0), Switch::Need(1), Switch::Need(2), Switch::Need(3)];
const NUMBERS: [Number; 6] = [Number::Seconds, Number::Minutes, Number::Often, Number::Rest, Number::Rounds, Number::Speed];
pub fn tab(p: Page) -> Id { Tab(PAGES.iter().position(|q| *q == p).unwrap_or(0) as u8) }
pub fn sw(s: Switch) -> Id { Sw(SWITCHES.iter().position(|q| *q == s).unwrap_or(0) as u8) }
pub fn num(n: Number) -> Id { Num(NUMBERS.iter().position(|q| *q == n).unwrap_or(0) as u8) }
const AFK: Id = Sw(0); const FEED: Id = Sw(1); const CLAIM: Id = Sw(2); const HERBS: Id = Sw(3); const STATS: Id = Sw(4); const DAILY: Id = Sw(5); const ALERTS: Id = Sw(6); const CALM: Id = Sw(7); const SECONDS: Id = Num(0); const MINUTES: Id = Num(1); const OFTEN: Id = Num(2); const REST: Id = Num(3); const ROUNDS: Id = Num(4); const SPEED: Id = Num(5);
/// Every part, in the order in which the Tab key goes through them. The signs that explain come last, so that they lie on top.
fn order(mini: bool) -> Vec<Id> {
    let mut all = if mini { vec![Wheel, Rec, Start] } else { vec![Start, Trial, Rec, Pause] }; all.extend([Mode(0), Mode(2)]); all.extend((0..7).map(Tab)); all.extend([Link, Change, Ping, ALERTS, Lamps, SECONDS, AFK, Picker, ROUNDS, SPEED, Shelf, Title, Rename, Remove, CLAIM, HERBS, STATS, FEED]); all.extend((8..16).map(Sw));
    all.extend([Week, DAILY, Back, CALM, Themes, MINUTES, OFTEN, REST, Chip(2), Chip(3), Web, Maker, Gear, Pin, Shape, Hide, Close, Hints, Topic(0), Topic(1), Topic(2), Guide]); all.extend((0..INFOS.len()).map(Info)); all
}
/// The middle of each row of the settings, which rows begin a part, what stands there, and the names of the parts. The controls are on the right.
const SETTINGS: [(Id, &str, f32); 7] = [(CALM, "Performance Mode", 128.0), (Themes, "Theme", 166.0), (MINUTES, "Anti AFK Clicks Every", 232.0), (OFTEN, "Status Card Every", 270.0), (REST, "Pause For", 308.0), (Chip(2), "Record", 374.0), (Chip(3), "Play", 412.0)]; const LAST_ROW: f32 = 478.0;
const HEADS: [(&str, f32); 4] = [("General", 128.0), ("Cultivation", 232.0), ("Macro", 374.0), ("About", LAST_ROW)];
/// The explanations behind the small "i": what each belongs to, its name and its words.
pub const INFOS: [(Id, &str, &str); 24] = [
    (CALM, "Performance Mode", "Turns off all animations, so that the app uses as little power as possible.\nThe watch and the macros work exactly the same."),
    (Themes, "Theme", "How the app looks. It works the same in each one.\nThe moon is red while you train Physique and silver while you train Qi. It gets darker while no gain comes, and the brush stroke gets shorter."),
    (Chip(2), "Record", "Starts and stops recording a macro. It works in every window.\nTo change the key, click it, then press the new one."), (Chip(3), "Play", "Plays the chosen macro, and stops it. It works in every window.\nTo change the key, click it, then press the new one."),
    (Link, "Webhook", "The channel that gets the messages.\nIn Discord: Server Settings, Integrations, Webhooks, New Webhook, Copy Webhook URL. Then paste it here.\nKeep it secret: whoever has it can write in that channel."),
    (SECONDS, "Alert After", "So long without a gain, then the alert goes out. To change it, press Stop first."), (MINUTES, "Anti AFK Clicks Every", "How often Anti AFK right-clicks in the game. Roblox closes it after 20 minutes without any input."),
    (AFK, "Anti AFK", "Right-clicks in the game before Roblox closes it for being idle. How often is in the settings.\nIt waits for a moment in which you leave the mouse and the keyboard alone. It does not click in the middle of a macro.\nWhen your training stops, it presses Qi or Physique in the toolbar again, whichever you trained last.\nA minimized Roblox is opened for the click and minimized again."),
    (FEED, "Auto Pills", "Takes the Supreme pills of what you train: Qi pills for Qi, Physique pills for Physique. It uses up the pills in your pouch.\nThe weakest ones come first. At 3 h 20 min it takes one of the strongest, lets all of it run out and begins again.\nThe pill of what you do not train is paused. Pills for both, like the Fortune Pill, are left alone, unless you turn that on below.\nFor it Roblox comes to the front, usually for less than a minute. It waits while you play or run a macro."),
    (Sw(8), "Sleep Mode", "For the night: it never takes a 10x pill and uses the next strongest instead.\nWhile a 10x pill runs, it adds nothing. It goes on when that pill is over."),
    (Sw(9), "Lower Grades First", "Saves your strongest pills: it fills the time with weaker ones, also below Supreme.\nThen it puts only one or two of the strongest on top. The time gets shorter then: a stronger pill counts the time of weaker ones for less.\nIt takes lower grades only when you have a Supreme pill to go on top."),
    (Sw(10), "Wait for Boosts", "Pills are taken and run only while the boosts marked below are on.\nWhen one is missing, your pill is paused. It goes on when they are back.\nFor it the app looks at the boost list in the game every few minutes."),
    (Sw(11), "Fortune Pill", "Lets a Fortune Pill that you already took run while no Qi or Body Pill runs, and pauses it again after that.\nIt never takes a new one."),
    (HERBS, "Herb Timer", "Looks at your garden in the game about once an hour and tells you in Discord when the herbs are ready to harvest.\nFor it Roblox comes to the front for some seconds. It waits while you play or run a macro."), (ALERTS, "Alerts", "A message with a picture of the game when the gains stop."),
    (STATS, "Status Card", "Every so many minutes a message with your boosts, the time left of your pills and a picture of your stats.\nFor it Roblox comes to the front for some seconds. The app opens the boost list and the stats, takes a picture and closes them again.\nIt waits while you play and while a macro records or plays.\nHow often it goes out is in the settings."),
    (OFTEN, "Status Card Every", "How often the Status Card goes to Discord. Its switch is on the Auto page of Cultivation."),
    (CLAIM, "Claim Rewards", "Claims the free Daily and Playtime Rewards in the game, and tells you in Discord what you got.\nWhat is claimed is not looked at again until the game resets, once a day.\nFor it Roblox comes to the front for some seconds. It waits while you play or run a macro."),
    (DAILY, "Daily Card", "One message about the finished day, soon after midnight on this PC: how long you trained, what you gained, your pills and stops.\nTo know what you gained, the app opens your stats in the game when you begin, every three hours and before midnight.\nWithout it the hours still count, but not the gains."),
    (REST, "Pause For", "How long a pause lasts. The button Pause is beside Start.\nIt also begins by itself when you walk in the game, and then it counts from your last step.\nMeanwhile no alert goes out and nothing is pressed. After it the app goes back to training."),
    (Lamps, "Boosts and Pill", "The boosts for what you train, and how long your pill still works.\nBright: it is on. Red: it is missing. Gray: not known yet.\nIt comes from the last look at the boost list, which Wait for Boosts and the Status Card take."),
    (Ping, "ID to Ping", "The alerts ping this Discord user. Leave it empty for no ping."), (ROUNDS, "Repeat", "How often it plays. At the right end it plays until you stop it.\nThe arrow keys change it one by one."), (SPEED, "Speed", "1x is as fast as you recorded it."),
];
/// The signs of these lie on the part itself, the others stand beside the name on the window.
fn joined(id: Id) -> bool { matches!(id, Lamps) || matches!(id, Sw(n) if n != 7) }

/// Real time, or the one of a test.
pub type Clock = Box<dyn Fn() -> (f64, Time)>;
struct Ctl { id: Id, at: Rect, skin: Skin, dirty: bool, /** The old look, and since when it melts into the new one. */ melt: Option<(Pic, f64)>, /** Where the knob of a switch came from, and since when it slides. */ slide: Option<(f32, f64)> }
/// Something the window cannot do while it is in the middle of something else.
#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)] pub enum After { #[default] Nothing, Drag, Minimize, Close, Menu }
struct Fade { old: Pic, since: f64 }
/// The window changes its shape: the old look, the new look and the mix of both that can be seen, from which place of the screen.
struct Morph { veil: Veil, former: Pic, latter: Pic, mix: Pic, since: f64, from: RECT, back: bool }
/// How many scenes, looks and copies to the screen there were, for the measure.
pub static COUNT: [AtomicU32; 3] = [const { AtomicU32::new(0) }; 3];
fn count(n: usize) { COUNT[n].fetch_add(1, Ordering::Relaxed); }

/// The hotkeys as Windows has them.
struct Hands(HWND);
impl Host for Hands {
    fn take_key(&mut self, id: i32, k: Key) -> bool { let m = MOD_NOREPEAT | if k & keys::ALT != 0 { MOD_ALT } else { MOD_NOREPEAT } | if k & keys::CONTROL != 0 { MOD_CONTROL } else { MOD_NOREPEAT } | if k & keys::SHIFT != 0 { MOD_SHIFT } else { MOD_NOREPEAT }; self.0.is_invalid() || unsafe { RegisterHotKey(self.0, id, m, keys::code(k)) }.is_ok() }
    fn drop_key(&mut self, id: i32) { if !self.0.is_invalid() { let _ = unsafe { UnregisterHotKey(self.0, id) }; } }
    fn down(&self, k: Key) -> bool { unsafe { GetAsyncKeyState(keys::code(k) as i32) < 0 } }
}

pub struct Win {
    pub b: Brain, hwnd: HWND, clock: Clock, hands: Hands, /** The scale of the window, and that of the screen. */ k: f32, full: f32, given: bool,
    back: Pic, stage: Pic, kept: [(String, Pic); 3], grounds: HashMap<String, Rc<Pic>>, all: Vec<Ctl>, place_key: String, view: String, sky: String, drawn: [String; 7], dirty: Vec<Rect>,
    focus: Option<Id>, cues: bool, /** The window has the keyboard. */ pub active: bool, hover: Option<Id>, held: Option<Id>, inside: bool,
    link: Field, ping: Field, title: Field, arrow: i32, top: usize, row: Option<usize>, wheel: i32, theme: Option<usize>, day: Option<usize>, guide: f32, guide_to: f32, /** How much of each of the four boosts is there, and since when they come or go. */ folds: Option<([f32; 4], f64)>,
    fade: Option<Fade>, morph: Option<Morph>, changing: bool, last: f64, looked: f64, seen: (bool, bool), moves: i32, emblem: Emblem, pub bubble: Bubble, corner: POINT, put: POINT, caret: Option<(i32, i32, i32)>,
}
const MELT: f64 = 0.18; const BLEND: f64 = 0.24; const MORPH: f64 = 0.32; const FOLD: f64 = 0.22; const GAP: f64 = 0.035;
/// Quick at first and soft at the end. From 0 to 1.
fn ease(t: f64) -> f64 { 1.0 - (1.0 - t.clamp(0.0, 1.0)).powi(3) }
/// Soft at both ends, for one picture that fades into another.
fn even(t: f64) -> f64 { let t = t.clamp(0.0, 1.0); t * t * (3.0 - 2.0 * t) }

impl Win {
    /// `scale`: given by a test, otherwise it is that of the screen. Without a window of Windows it can still draw and be used.
    pub fn new(b: Brain, clock: Clock, scale: Option<f32>) -> Win {
        ink::choose(b.settings.theme); let (link, ping) = (b.settings.link.clone(), b.settings.ping.clone()); let k = scale.unwrap_or(1.0);
        let mut w = Win { b, hwnd: HWND::default(), clock, hands: Hands(HWND::default()), k, full: k, given: scale.is_some(), back: Pic::new(1, 1), stage: Pic::new(1, 1), kept: std::array::from_fn(|_| (String::new(), Pic::new(1, 1))), grounds: HashMap::new(), all: vec![], place_key: String::new(), view: String::new(), sky: String::new(), drawn: Default::default(), dirty: vec![], focus: Some(Start), cues: false, active: false, hover: None, held: None, inside: false,
            link: Field::new(true, 1000, "Paste the link here"), ping: Field::new(false, 40, "Optional: your Discord ID"), title: Field::new(false, 40, ""), arrow: 0, top: 0, row: None, wheel: 0, theme: None, day: None, guide: 0.0, guide_to: 0.0, folds: None, fade: None, morph: None, changing: false, last: 0.0, looked: -9.0, seen: (true, true), moves: 0, emblem: Emblem::default(), bubble: Bubble::default(), corner: POINT::default(), put: POINT { x: i32::MIN, y: 0 }, caret: None };
        w.link.set(&link); w.ping.set(&ping); PINNED.store(w.b.settings.on_top, Ordering::Relaxed); w.size(); w
    }
    /// The window of Windows is there now.
    pub fn attach(&mut self, h: HWND) {
        self.hwnd = h; self.hands = Hands(h); if !self.given { self.full = unsafe { GetDpiForWindow(h) }.max(96) as f32 / 96.0; } self.k = self.suit(); self.size(); self.b.take_keys(&mut self.hands); let (w, high) = self.outer(); let r = self.room(); let x = r.left + (r.right - r.left - w) / 2; let y = r.top + ((r.bottom - r.top - high) / 2).max(0);
        let _ = unsafe { SetWindowPos(h, if self.b.settings.on_top { HWND_TOPMOST } else { HWND_NOTOPMOST }, x, y, w, high, SWP_NOACTIVATE) }; self.edge();
    }
    /// The free part of the screen that the window is on.
    fn room(&self) -> RECT { super::layer::work_area(self.hwnd) }
    /// The scale of Windows, or less when the large window would not fit on the screen.
    fn suit(&self) -> f32 { if self.b.mini || self.given { self.full } else { let r = self.room(); self.full.min((r.bottom - r.top) as f32 / (HIGH as f32 + 10.0)) } }
    fn outer(&self) -> (i32, i32) { let (w, h) = if self.b.mini { BAR } else { (W, HIGH) }; (self.p(w as f32), self.p(h as f32)) }
    /// A new size or a new scale: everything is made anew.
    fn size(&mut self) { let (w, h) = self.outer(); self.back = Pic::new(w, h); self.grounds.clear(); self.place_key.clear(); for c in &mut self.all { c.melt = None; } self.everything(); }
    fn everything(&mut self) { self.dirty = vec![self.back.rect()]; self.drawn = Default::default(); }
    fn p(&self, n: f32) -> i32 { round(n * self.k) }
    fn area(&self, x: f32, y: f32, w: f32, h: f32) -> Rect { Rect::new(self.p(x), self.p(y), self.p(w), self.p(h)) }
    fn area_of(&self, r: RectF) -> Rect { self.area(r.X, r.Y, r.Width, r.Height) }
    /// The line around the small window. On Windows 11 it follows the round corners.
    fn edge(&self) { super::layer::edge(self.hwnd, self.b.mini.then(|| ink().line)); }
    /// How far the pages of the theme are moved. All their places are written for a page that begins at 526.
    fn d() -> f32 { look().b().page - 526.0 }

    // ---- Where everything stands

    /// The place of a part, or nothing while it is not there.
    fn place(&self, id: Id) -> Option<Rect> {
        let (b, l, d) = (&self.b, look().b(), Self::d()); let (full, page) = (!b.setup && !b.mini, b.page()); let a = |x, y, w, h| Some(self.area(x, y, w, h)); let on = |p: Page| full && page == p; let (set, play) = (b.setup && !b.tips, b.mode == MIMIC);
        match id {
            Wheel if b.mini => a(4.0, 4.0, 48.0, 48.0), Rec if b.mini && play => a(198.0, 11.0, 34.0, 34.0), Start if b.mini => a(236.0, 11.0, 34.0, 34.0), Shape if b.mini => a(277.0, 12.0, 28.0, 32.0), Close if b.mini => a(305.0, 12.0, 28.0, 32.0),
            Shape => a(320.0, 6.0, 34.0, 32.0), Close => a(396.0, 6.0, 34.0, 32.0), Gear if !b.mini => a(244.0, 6.0, 34.0, 32.0), Pin if !b.mini => a(282.0, 6.0, 34.0, 32.0), Hide if !b.mini => a(358.0, 6.0, 34.0, 32.0),
            Mode(n) if full => Some(self.area_of(l.mode_at(n))), Start if full => Some(self.area_of(l.start)), Trial if on(Page::Discord) => Some(self.area_of(l.second)), Rec if full && play => Some(self.area_of(l.second)), Pause if full && !play && page != Page::Discord => Some(self.area_of(l.second)),
            Tab(n) if full => {
                // The names of the pages reach from one edge to the other, or they stand close together.
                let all = pages_of(b.mode); let at = all.iter().position(|p| *p == PAGES[n as usize])?; let long: Vec<f32> = all.iter().map(|p| self.tab_wide(*p)).collect(); let gap = if l.tab_gap != 0.0 { l.tab_gap } else if all.len() == 2 { 50.0 } else { (396.0 - long.iter().sum::<f32>()) / (all.len() - 1) as f32 };
                let x = 22.0 + long[..at].iter().sum::<f32>() + gap * at as f32; a(x - 7.0, l.tabs - 13.0, long[at] + 14.0, 30.0)
            }
            Lamps if on(Page::Watching) => a(22.0, 526.0 + d, 396.0, 24.0), SECONDS if on(Page::Watching) => a(22.0, 576.0 + d, 396.0, 36.0), AFK if on(Page::Watching) => a(22.0, 626.0 + d, 396.0, 34.0),
            FEED if on(Page::Feeding) => a(22.0, 532.0 + d, 396.0, 34.0), Sw(n @ 8..=11) if on(Page::Feeding) => { let n = (n - 8) as f32; a(if n % 2.0 == 0.0 { 22.0 } else { 228.0 }, 574.0 + 38.0 * (n / 2.0).floor() + d, 190.0, 30.0) }
            // The boosts have their own place even while they are not there, so that nothing moves away below the mouse.
            Sw(n @ 12..=15) if on(Page::Feeding) && (b.settings.wishes[2] || self.folds.is_some()) => { let n = (n - 12) as f32; let (x, y) = (self.p(22.0 + 100.5 * n), self.p(651.0 + d)); let right = if n == 3.0 { self.p(228.0) + self.p(190.0) } else { self.p(116.5 + 100.5 * n) }; Some(Rect::new(x, y, right - x, self.p(673.0 + d) - y)) }
            CLAIM if on(Page::Messages) => a(22.0, 534.0 + d, 396.0, 34.0), HERBS if on(Page::Messages) => a(22.0, 576.0 + d, 396.0, 34.0), STATS if on(Page::Messages) => a(22.0, 618.0 + d, 396.0, 34.0), Week if on(Page::Sums) => a(22.0, 532.0 + d, 396.0, 92.0), DAILY if on(Page::Sums) => a(22.0, 632.0 + d, 396.0, 34.0),
            Link if on(Page::Discord) && b.field() => a(138.0, 541.0 + d, 272.0, 20.0), Change if on(Page::Discord) && !b.field() => a(334.0, 538.0 + d, 78.0, 26.0), Ping if on(Page::Discord) => a(138.0, 583.0 + d, 272.0, 20.0), ALERTS if on(Page::Discord) => a(22.0, 618.0 + d, 396.0, 34.0),
            Picker if on(Page::Replay) => a(22.0, 540.0 + d, 396.0, 36.0), ROUNDS if on(Page::Replay) => a(22.0, 608.0 + d, 190.0, 36.0), SPEED if on(Page::Replay) => a(228.0, 608.0 + d, 190.0, 36.0), Shelf if on(Page::Shelf) => a(22.0, 532.0 + d, 396.0, 104.0), Rename if on(Page::Shelf) => a(22.0, 643.0 + d, 96.0, 26.0), Remove if on(Page::Shelf) => a(322.0, 643.0 + d, 96.0, 26.0),
            // The field for a new name lies in the list, over the row of the macro.
            Title if on(Page::Shelf) && b.naming.is_some() => { let s = self.place(Shelf)?; let (k, high) = (s.h as f32 / 104.0, s.h as f32 / ROWS as f32); let at = b.choice().and_then(|c| b.saved.iter().position(|m| m.name == c.name))? as i32 - self.top as i32; Some(Rect::new(s.x + (14.0 * k) as i32, s.y + (at as f32 * high + high * 0.12) as i32, (s.w as f32 - 134.0 * k) as i32, (high * 0.76) as i32)) }
            Back if b.setup => a(22.0, 48.0, 76.0, 26.0), Hints if set => a(342.0, 48.0, 76.0, 26.0), Web if set => a(22.0, LAST_ROW - 18.0, 190.0, 36.0), Maker if set => a(228.0, LAST_ROW - 18.0, 190.0, 36.0), Themes if set => a(100.0, 148.0, 318.0, 36.0), CALM | MINUTES | OFTEN | REST | Chip(_) if set => { let y = SETTINGS.iter().find(|r| r.0 == id)?.2; a(228.0, y - 18.0, 190.0, 36.0) }
            Guide if b.tips => a(22.0, 134.0, 396.0, 584.0), Topic(n) if b.tips => { let long = tips::PAGES.map(|t| parts::tab_wide(t, 0, self.k) / self.k); let gap = (396.0 - long.iter().sum::<f32>()) / 2.0; a(22.0 + long[..n].iter().sum::<f32>() + gap * n as f32 - 7.0, 91.0, long[n] + 14.0, 30.0) }
            Info(n) => {
                let of = INFOS[n].0; if of == Link && on(Page::Discord) { return a(34.0 + ink::wide(INFOS[n].1, 12.5 * self.k) / self.k, 541.0 + d, 20.0, 20.0); } let on = self.place(of)?; if joined(of) { let side = (on.h - 2).min(round(20.0 * self.k)); let h = on.h as f32; let x = match of { Lamps => on.w as f32 - 20.0 * h / 24.0, Sw(8..=15) => parts::option_sign(h, false, INFOS[n].1), _ => parts::toggle_sign(h, INFOS[n].1) }; return Some(Rect::new(on.x + round(x), on.y + (on.h - side) / 2, side, side)); }
                if let Some(r) = SETTINGS.iter().find(|r| r.0 == of) { return a(22.0 + (ink::wide(r.1, 14.0 * self.k) / self.k).floor() + 5.0, r.2 - 10.0, 20.0, 20.0); }
                if let Num(_) = of { return a(on.x as f32 / self.k + 4.0 + ink::wide(INFOS[n].1, 14.0 * self.k) / self.k, if of == SECONDS { 556.0 } else { 588.0 } + d, 20.0, 18.0); } a(34.0 + ink::wide(INFOS[n].1, 12.5 * self.k) / self.k, 583.0 + d, 20.0, 20.0)
            }
            _ => None,
        }
    }
    fn tab_number(&self, p: Page) -> i32 { if p == Page::Shelf { self.b.saved.len() as i32 } else { 0 } }
    fn tab_wide(&self, p: Page) -> f32 { parts::tab_wide(Self::tab_name(p), self.tab_number(p), self.k) / self.k }
    fn tab_name(p: Page) -> &'static str { match p { Page::Watching => "Watch", Page::Feeding => "Pills", Page::Messages => "Auto", Page::Sums => "Totals", Page::Discord => "Discord", Page::Replay => "Play", Page::Shelf => "Macros" } }
    /// Puts every part in its place. Only when something moved.
    fn lay(&mut self) {
        let b = &self.b; let key = format!("{:?}{}{}{}{}{:?}{}{}{}", b.view(), b.mini, self.k, b.saved.len(), b.field(), b.naming, self.top, b.settings.wishes[2] || self.folds.is_some(), b.choice().map_or("", |c| &c.name)); if key == self.place_key { return; } self.place_key = key;
        let mut old: HashMap<Id, Ctl> = self.all.drain(..).map(|c| (c.id, c)).collect(); let mut all = vec![]; for id in order(self.b.mini) { let Some(at) = self.place(id) else { continue; }; all.push(match old.remove(&id) { Some(c) if c.at == at => c, _ => { self.dirty(at); Ctl { id, at, skin: Skin::default(), dirty: true, melt: None, slide: None } } }); } for c in old.into_values() { self.dirty(c.at); } self.all = all;
        if self.hover.is_some_and(|h| self.ctl(h).is_none()) { self.hover = None; } if self.focus.is_some_and(|f| self.ctl(f).is_none()) { self.focus = None; }
    }
    fn ctl(&self, id: Id) -> Option<&Ctl> { self.all.iter().find(|c| c.id == id) }
    fn dirty(&mut self, r: Rect) { if !self.dirty.contains(&r) { self.dirty.push(r); } }
    /// This part has to be drawn anew.
    fn touch(&mut self, id: Id) { if let Info(n) = id { if joined(INFOS[n].0) { self.touch(INFOS[n].0); } else if let Some(r) = self.ctl(id).map(|c| c.at) { self.dirty(r); } return; } if let Some(c) = self.all.iter_mut().find(|c| c.id == id) { c.dirty = true; } }

    // ---- What everything shows

    fn skin(&self, id: Id) -> Skin {
        let b = &self.b; let i = ink(); let accent = own(b.mode); let on = b.watcher.on(); let doing = b.doing.mode; let (tape, idle) = (doing == MacroMode::Recording, doing == MacroMode::Idle); let none = Skin { enabled: true, shown: 1.0, glow: accent, ..Default::default() }; let text = |s: &str| Skin { text: s.into(), ..none.clone() };
        match id {
            Start => { let play = b.mode == MIMIC; let on = if play { doing == MacroMode::Playing } else { on }; Skin { glow: if on { i.bad } else { accent }, fill: Some(if on && b.alarm() && !play { parts::ALARM } else if on || play { look().deep(b.mode) } else { look().rest() }), strong: !play || on || idle && !b.saved.is_empty(), enabled: !play || !tape, more: if play && !b.mini { b.key_of(3) } else { String::new() }, sign: if !b.mini { Sign::None } else if on { Sign::Stop } else { Sign::Play }, ..text(if on { "Stop" } else { "Start" }) } }
            Rec => Skin { glow: if tape { i.bad } else { i.violet }, fill: Some(if tape { look().tape() } else { look().deep(2) }), strong: tape || idle && b.saved.is_empty(), enabled: tape || idle, more: if b.mini { String::new() } else { b.key_of(2) }, sign: if !b.mini { Sign::None } else if tape { Sign::Stop } else { Sign::Dot }, ..text(if tape { "Stop" } else { "Record" }) },
            Pause => { let until = b.watcher.paused_until(); Skin { fill: Some(look().deep(0)), strong: until.is_some(), enabled: on, ..text(&until.map_or("Pause".into(), |u| format!("Resume {}", crate::window::brain::clock(u - b.now)))) } }
            Trial => text("Send a Test"), Mode(n) => { let l = b.lights()[n]; Skin { glow: own(n), lit: b.mode == n, state: l as i32, bright: l != Light::Look || b.still() || b.t % 1.0 < 0.5, ..text(if n == MIMIC { "Macro" } else { "Cultivation" }) } }
            Tab(n) => { let p = PAGES[n as usize]; Skin { lit: b.page() == p, number: self.tab_number(p), wrong: p == Page::Discord && b.discord_note().1, ..text(Self::tab_name(p)) } } Topic(n) => Skin { glow: [i.jade, ink::cult(), i.violet][n], lit: b.topic == n, ..text(tips::PAGES[n]) },
            Change => text("Change"), Rename => Skin { glow: i.violet, enabled: idle && !b.saved.is_empty(), ..text("Rename") }, Remove => Skin { glow: if b.unsure.is_some() { i.bad } else { i.violet }, enabled: idle && !b.saved.is_empty(), ..text(if b.unsure.is_some() { "Sure?" } else { "Delete" }) }, Back => text("Back"), Hints => text("Tips"),
            Sw(n) => { let s = SWITCHES[n as usize]; let name = match s { Switch::Calm => "", Switch::Need(n) => parts::LAMPS[n], _ => INFOS.iter().find(|f| f.0 == id).map_or("", |f| f.1) }; Skin { lit: b.on(s), more: b.words(s), glow: if s == Switch::Calm { mix(i.dim, i.text, 0.5) } else { accent }, quiet: match s { Switch::Calm => true, Switch::Wish(_) | Switch::Need(_) => !b.settings.pills, _ => false }, ..text(name) } }
            Num(n) => { let n = NUMBERS[n as usize]; Skin { number: b.number(n), glow: match n { Number::Seconds => accent, Number::Rounds | Number::Speed => i.violet, _ => ink::cult() }, enabled: b.free(n), ..text(&b.said(n)) } }
            Lamps => { let left = if on { b.watcher.pill_left() } else { None }; Skin { lamps: if on { b.watcher.boosts() } else { [None; 4] }, more: left.map_or(String::new(), |l| format!("{}:{:02}", l / 3_600_000, l / 60_000 % 60)), ..none } }
            Picker => { let (name, about) = b.picked(); Skin { glow: i.violet, strong: b.saved.len() > 1, wrong: about.is_empty(), enabled: idle, more: about, ..text(&name) } } Shelf => Skin { glow: i.violet, enabled: idle, number: self.top as i32, more: b.saved.iter().map(|m| format!("{}{}|", m.name, m.milliseconds)).collect(), ..text(&b.picked().0) },
            Week => Skin { more: b.days().iter().map(|d| format!("{}{:?}{}{}|", d.date, crate::window::week::facts(d), (d.qi_seconds / 60.0) as i32, (d.physique_seconds / 60.0) as i32)).collect(), ..none }, Themes => Skin { number: b.settings.theme as i32, ..none },
            Chip(n) => Skin { glow: i.violet, lit: b.waiting == Some(n), wrong: b.taken[n], ..text(&keys::name(b.keys[n])) }, Web => Skin { glow: mix(i.dim, i.text, 0.7), ..text("GitHub") }, Maker => Skin { glow: parts::MAKER, more: b.maker_says().into(), ..text(MAKER) }, Gear => Skin { lit: b.setup, ..none }, Pin => Skin { lit: b.settings.on_top, ..none },
            Guide => Skin { number: b.topic as i32, ..none }, Link => text(&b.link_text), Ping => text(&b.ping_text), Title => text(&b.title), _ => none,
        }
    }
    /// The old look melts into the new one. The time and the beat of the red light change hard.
    fn melts(id: Id, a: &Skin, b: &Skin) -> bool { let same = |a: &Skin, b: &Skin| a.text == b.text && a.glow == b.glow && a.fill == b.fill && a.strong == b.strong && a.lit == b.lit && a.number == b.number && a.wrong == b.wrong && a.state == b.state && a.quiet == b.quiet; match id { Num(_) | Shelf | Guide | Link | Ping | Title | Week | Themes | Sw(0..=7) => false, Lamps => a.lamps != b.lamps || a.more.is_empty() != b.more.is_empty(), Maker => a.more != b.more, _ => !same(a, b) } }
    /// Things may glide. In Performance Mode, and while nobody sees it, they may not.
    fn glides(&self) -> bool { !self.b.still() && self.seen.1 && !self.changing && self.morph.is_none() }
    /// Keeps the look that a part has now, so that it melts into the next one.
    fn soften(&mut self, id: Id) { if !self.glides() || self.fade.is_some() { return; } let t = self.b.t; if let Some(c) = self.all.iter_mut().find(|c| c.id == id) { let p = Pic::new(c.at.w, c.at.h); p.copy(&self.back, 0, 0, c.at); c.melt = Some((p, t)); c.dirty = true; } }
    fn sync(&mut self) {
        for n in 0..self.all.len() {
            let id = self.all[n].id; if matches!(id, Info(_)) { continue; } let mut s = self.skin(id); let t = self.b.t; let glides = self.glides();
            if let Sw(k) = id { if k < 8 { let to = s.lit as i32 as f32; let c = &mut self.all[n]; if c.skin.enabled && c.skin.lit != s.lit && glides { c.slide = Some((c.skin.shown, t)); } s.shown = match c.slide { Some((from, since)) if glides => { let w = (t - since) / MELT; if w >= 1.0 { c.slide = None; to } else { from + (to - from) * ease(w) as f32 } } _ => { c.slide = None; to } }; } else if k >= 12 { s.shown = self.fold(k as usize - 12); } }
            let c = &self.all[n]; if c.skin == s { continue; } if c.skin.enabled && Self::melts(id, &c.skin, &s) { self.soften(id); } let c = &mut self.all[n]; c.skin = s; c.dirty = true;
        }
        self.link.set(&self.b.link_text); self.ping.set(&self.b.ping_text); if self.b.naming.is_some() { self.title.set(&self.b.title); }
    }
    /// The boosts below `Wait for Boosts` come one after the other, and go the same way.
    fn fold(&self, n: usize) -> f32 { let to = self.b.settings.wishes[2] as i32 as f32; match &self.folds { None => to, Some((from, since)) => from[n] + (to - from[n]) * ease((self.b.t - since - n as f64 * GAP) / FOLD) as f32 } }

    // ---- The scene and what stands on the window

    fn see(&self) -> Scene { let b = &self.b; let mut s = b.see(ink::cold()); s.k = self.k; s.color = self.big_color(); s.mood = self.mood(); s }
    /// The color of what goes on in this mode, for both shapes of the window.
    fn mood(&self) -> Color { let (b, i) = (&self.b, ink()); if b.mode == MIMIC { return if b.broken() || b.doing.mode != MacroMode::Idle && b.doing.waiting { i.warn } else if b.doing.mode == MacroMode::Idle && !b.done { i.dim } else { i.violet }; } match &b.state { _ if !b.watcher.on() => i.dim, Some(s) if s.alarm() => if s.view == crate::rules::View::Minimized { i.gold } else { i.bad }, _ => ink::cult() } }
    /// The color of the strong word.
    fn big_color(&self) -> Color { let (b, i) = (&self.b, ink()); if b.mode == MIMIC { if b.broken() { self.mood() } else if b.doing.mode == MacroMode::Idle && !b.done { i.dim } else { i.text } } else if !b.watcher.on() { i.dim } else if b.alarm() { self.mood() } else { i.text } }
    /// What does not move, for each mode and each sky. The buttons show it around themselves.
    fn ground(&mut self) -> Rc<Pic> {
        let b = &self.b; let which = format!("{}{}", if b.mini { "bar".into() } else if b.tips { "tips".into() } else if b.setup { "setup".into() } else { b.mode.to_string() }, if b.setup { ink::cold().to_string() } else { self.sky.clone() }); if let Some(g) = self.grounds.get(&which) { return g.clone(); } if self.grounds.len() > 5 { self.grounds.clear(); }
        let to = Pic::new(self.back.w, self.back.h); { let (g, l, s, i) = (to.graphics(), look(), self.see(), ink()); g.clear(i.back); g.smooth().scale(self.k, self.k); let was = g.save();
            if b.mini { l.bar(&g, &s); g.restore(was); self.bar_edge(&g); } else { if b.setup { l.setup(&g, &s); } else { l.ground(&g, &s); } g.restore(was); if b.setup { self.setup_ground(&g); } let n = l.b(); ink::spaced(&g, n.title, n.title_size, i.text, if b.setup { 22.0 } else { n.title_x }, 22.0, n.title_gap); } g.flush(); }
        let to = Rc::new(to); self.grounds.insert(which, to.clone()); to
    }
    fn setup_ground(&self, g: &Graphics) {
        let i = ink(); ink::say(g, if self.b.tips { "Tips" } else { "Settings" }, 20.0, i.text, 220.0, 61.0, 0.5); if self.b.tips { return; } for ((name, y), c) in HEADS.iter().zip([i.dim, ink::cult(), i.violet, i.dim]) { ink::say(g, name, 12.5, c, 22.0, y - 30.0, 0.0); }
        ink::say(g, RELEASE, 12.0, i.dim, 418.0, LAST_ROW - 30.0, 1.0); for (_, name, y) in SETTINGS { ink::say(g, name, 14.0, i.text, 22.0, y, 0.0); } for (_, y) in &HEADS[1..] { g.line(mix(i.back, i.line, 0.8), 1.0, 22.0, y - 45.0, 418.0, y - 45.0); }
    }
    /// A thin edge, and a line before the last two signs.
    fn bar_edge(&self, g: &Graphics) { let (w, h, t) = (self.back.w, self.back.h, (self.k as i32).max(1)); let was = g.save(); g.reset(); g.sharp(); for r in [(0, 0, w, t), (0, h - t, w, t), (0, 0, t, h), (w - t, 0, t, h)] { g.slab(ink().line, r.0 as f32, r.1 as f32, r.2 as f32, r.3 as f32); } g.restore(was); g.line(ink().line, 1.0, 273.5, 18.0, 273.5, 38.0); }
    fn text_end(&self) -> f32 { if self.b.mode == MIMIC { 190.0 } else { 228.0 } }
    fn bar_text(&self, g: &Graphics) {
        const FROM: f32 = 60.0; let b = &self.b; let (i, room) = (ink(), self.text_end() - FROM); let big = ink::calm(&b.big, true); let heavy = !look().b().plain_numbers || !big.chars().any(|c| c.is_ascii_digit()); let mut size = 17.5; while size > 13.0 && ink::font(size, heavy).wide(&big) > room { size -= 1.0; }
        // As much of a text as there is room for, with dots at its end when something is missing.
        let cut = |s: &str, f: &Font, room: f32| { if s.is_empty() || f.wide(s) <= room { return s.to_string(); } let c: Vec<char> = s.chars().collect(); let mut n = c.len() - 1; let part = |n: usize| c[..n].iter().collect::<String>(); while n > 1 && f.wide(&(part(n) + "…")) > room { n -= 1; } part(n).trim_end_matches([' ', '.', ',']).to_string() + "…" };
        let f = ink::font(size, heavy); ink::say_with(g, &cut(&big, &f, room), &f, self.big_color(), FROM, 19.0, 0.0); let f = ink::font(12.4, false); let line = cut(&b.line, &f, room - f.wide(&b.rest)) + &b.rest; ink::say_with(g, &line, &f, if b.line_bad { i.warn } else { i.dim }, FROM, 39.0, 0.0);
    }
    /// The ring of the small window says the same as the large one. A light beside it: something goes on in another mode.
    fn bar_ring(&self, to: &Pic, at: Rect, ground: &Pic) {
        let small = Pic::new(at.w, at.h); { let c = Canvas::begin(&small, at, self.k, ground, (at.x, at.y)); look().tiny(&c, &self.see()); c.g.flush(); } to.copy(&small, at.x, at.y, small.rect());
        let g = to.graphics(); g.smooth().translate(at.x as f32, at.y as f32).scale(self.k, self.k); if self.b.other != Light::Off { g.dot(ink().back, 41.0, 7.0, 5.5); g.dot(if self.b.other == Light::Look { ink().bad } else { own(self.b.other_mode) }, 41.0, 7.0, 3.5); }
        if self.hover == Some(Wheel) || self.has_focus(Wheel) { g.ring(ink().text.fade(0.55), 1.2, 24.0, 24.0, 21.5); }
    }
    fn note_area(&self) -> Rect { if self.b.setup { return self.area(20.0, 676.0, 400.0, 44.0); } let r = look().b().note; self.area(r.X - 2.0, r.Y - 1.0, r.Width + 4.0, r.Height + 1.0) }
    fn draw_note(&self, g: &Graphics) {
        let (b, l, i) = (&self.b, look().b(), ink()); let c = if b.bad { i.warn } else { i.text }; let r = if b.setup { rc(22.0, 678.0, 396.0, 40.0) } else { l.note }; if b.note.is_empty() { return; }
        if l.note_side == 0.5 || b.setup {
            // In the middle. Each sentence of its own has its rows.
            let mut high = if b.note.chars().count() < 46 { if b.setup { 15.5 } else { l.note_size } } else { 13.8 }; let rows = loop { let f = ink::font(high, false); let rows: Vec<String> = b.note.split('\n').flat_map(|s| ink::rows(s, &f, r.Width)).collect(); if rows.len() as f32 * high * 1.3 <= r.Height + 2.0 || high < 11.0 { break rows; } high -= 0.4; };
            let mut top = r.Y + (r.Height - rows.len() as f32 * high * 1.3) / 2.0; for s in rows { ink::say(g, &s, high, c, r.X + r.Width / 2.0, top + high * 0.65, 0.5); top += high * 1.3; } return;
        }
        // At one side. The first sentence is large when it is short, and the others are quieter.
        let (first, more) = b.note.split_once('\n').unwrap_or((&b.note, "")); let more = more.replace('\n', " "); let x = r.X + r.Width * l.note_side; let (mut one, mut two) = (l.note_size, 12.4f32); if ink::wide(first, one) > r.Width { one = one.min(13.6); }
        let (a, z) = loop { let a = ink::rows(first, &ink::font(one, false), r.Width); let z = if more.is_empty() { vec![] } else { ink::rows(&more, &ink::font(two, false), r.Width) }; if a.len() as f32 * one * 1.32 + z.len() as f32 * two * 1.32 <= r.Height + 2.0 || one < 11.0 { break (a, z); } one -= 0.4; two = two.min(one); };
        let mut y = r.Y + (r.Height - a.len() as f32 * one * 1.32 - z.len() as f32 * two * 1.32) / 2.0; for s in a { ink::say(g, &s, one, c, x, y + one * 0.66, l.note_side); y += one * 1.32; } for s in z { ink::say(g, &s, two, i.dim, x, y + two * 0.66, l.note_side); y += two * 1.32; }
    }
    fn draw_fact(&self, g: &Graphics, n: usize) {
        let (b, i, p) = (&self.b, ink(), look().b().facts[n]); let (value, name) = (&b.facts()[n], b.fact_name(n)); let c = if value == "–" { i.dim } else if b.mode == CULTIVATE && n == 2 && value != "0" { i.bad } else { i.text };
        ink::say(g, name, p.name_size, i.dim, p.name.0, p.name.1, p.name_side); ink::say(g, value, p.value_size, c, if p.behind { p.name.0 + ink::wide(name, p.name_size) + 6.0 } else { p.value.0 }, p.value.1, p.value_side);
    }
    /// What stands on the window itself on a page: the names of the sliders, and the fields of Discord.
    fn draw_page(&self, g: &Graphics) {
        let (b, i, d) = (&self.b, ink(), Self::d()); let above = |n: Number, name: &str, x: f32, wide: f32, y: f32| { let c = if b.free(n) { i.text } else { i.dim }; ink::say(g, name, 14.0, c, x, y + 6.0 + d, 0.0); ink::say(g, &b.said(n), 14.0, c, x + wide, y + 6.0 + d, 1.0); };
        match b.page() {
            Page::Watching => above(Number::Seconds, "Alert After", 22.0, 396.0, 559.0), Page::Replay => { above(Number::Rounds, "Repeat", 22.0, 190.0, 591.0); above(Number::Speed, "Speed", 228.0, 190.0, 591.0); }
            Page::Discord => {
                for (name, y) in [("Webhook", 551.0), ("ID to Ping", 593.0)] { ink::field(g, rc(21.0, y - 18.0 + d, 398.0, 36.0), 1.0, mix(i.line, i.dim, 0.2), 1.1, 0.0, i.text); ink::say(g, name, 12.5, i.dim, 32.0, y + d, 0.0); }
                if !b.field() { look().mark(g, 145.0, 551.0 + d, 5.0, 1.0, i.good, i.dim, 1.0); ink::say(g, "Connected", 14.5, i.text, 158.0, 551.0 + d, 0.0); } let (note, bad) = b.discord_note(); g.text_in(&note, &ink::font(if note.len() > 60 { 11.0 } else { 11.4 }, false), if bad { i.warn } else { i.dim }, rc(20.0, 656.0 + d, 402.0, 19.0), crate::win::gfx::Shape::Loose);
            } _ => {}
        }
    }

    // ---- Drawing

    fn stage_area(&self) -> Rect { self.area_of(look().b().stage) }
    /// The words do not have to be where something moves.
    fn word_area(&self) -> Rect { self.area_of(look().b().words) }
    fn apart(&self) -> bool { let (s, w) = (self.stage_area(), self.word_area()); w.within(s) != w }
    fn draw_stage(&mut self) {
        let (at, ground, s) = (self.stage_area(), self.ground(), self.see()); if self.stage.w != at.w || self.stage.h != at.h { self.stage = Pic::new(at.w, at.h); } { let c = Canvas::begin(&self.stage, at, self.k, &ground, (0, 0)); look().moves(&c, &s); if !self.apart() { look().say(&c, &s); } c.g.flush(); } self.facts_on_stage(at); self.back.copy(&self.stage, at.x, at.y, self.stage.rect()); count(0);
    }
    /// Facts that stand where something moves. They are drawn when they change, and only laid over each picture.
    fn facts_on_stage(&mut self, at: Rect) {
        for n in 0..3 {
            let r = self.area_of(look().b().facts[n].area); if r.within(at) != r { continue; }
            let key = format!("{}|{}|{}|{}|{}|{}", self.b.settings.theme, self.b.mode, self.b.fact_name(n), self.b.facts()[n], self.k, ink::cold());
            if self.kept[n].0 != key { let p = Pic::new(r.w, r.h); { let g = p.graphics(); g.smooth().translate(-r.x as f32, -r.y as f32).scale(self.k, self.k); self.draw_fact(&g, n); g.flush(); } self.kept[n] = (key, p); }
            let p = &self.kept[n].1; self.stage.lay(self.stage.rect(), p, r.x - at.x, r.y - at.y, p.rect(), 1.0);
        }
    }
    fn draw_words(&mut self) { let (at, ground, s) = (self.word_area(), self.ground(), self.see()); let p = Pic::new(at.w, at.h); { let c = Canvas::begin(&p, at, self.k, &ground, (0, 0)); look().say(&c, &s); c.g.flush(); } self.back.copy(&p, at.x, at.y, p.rect()); }
    fn touches(a: Rect, b: Rect) -> bool { let c = a.within(b); c.w > 0 && c.h > 0 }
    /// Draws what has changed, and gives it to the screen.
    fn paint(&mut self) {
        if !self.seen.1 { return; } let ground = self.ground(); let mut show = vec![]; let mut fresh = false;
        for r in std::mem::take(&mut self.dirty) {
            let r = r.within(self.back.rect()); if r.w < 1 || r.h < 1 { continue; } self.back.copy(&ground, r.x, r.y, r); show.push(r);
            if !self.b.mini && !self.b.setup {
                let (stage, words) = (self.stage_area(), self.word_area()); let whole = r; if Self::touches(r, stage) { if fresh { let both = r.within(stage); self.back.copy(&self.stage, both.x, both.y, Rect::new(both.x - stage.x, both.y - stage.y, both.w, both.h)); } else { self.draw_stage(); fresh = true; if stage.within(whole) != stage { show.push(stage); } } } if self.apart() && Self::touches(r, words) { self.draw_words(); show.push(words); }
            }
            { let g = self.back.graphics(); g.smooth().scale(self.k, self.k); g.only(r); if self.b.mini { self.bar_text(&g); } else if self.b.setup { if !self.b.tips && Self::touches(r, self.note_area()) { self.draw_note(&g); } }
            else { if Self::touches(r, self.note_area()) { self.draw_note(&g); } for n in 0..3 { let f = self.area_of(look().b().facts[n].area); if Self::touches(r, f) && f.within(self.stage_area()) != f { self.draw_fact(&g, n); } } if Self::touches(r, self.area(0.0, 526.0 + Self::d(), W as f32, 150.0)) { self.draw_page(&g); } } g.flush(); }
            for c in &mut self.all { if Self::touches(r, c.at) { c.dirty = true; } }
        }
        let mut signs = vec![]; for n in 0..self.all.len() { if !self.all[n].dirty { continue; } self.all[n].dirty = false; let (id, at) = (self.all[n].id, self.all[n].at); if matches!(id, Info(_)) { signs.push(n); continue; } self.draw_part(n, &ground); show.push(at); for m in 0..self.all.len() { if let Info(i) = self.all[m].id { if INFOS[i].0 == id && joined(id) { self.all[m].dirty = false; signs.push(m); } } } }
        signs.sort_unstable(); signs.dedup(); for n in signs { let (id, r) = (self.all[n].id, self.all[n].at); let g = self.back.graphics(); g.smooth(); parts::info(&g, r.x as f32 + r.w as f32 / 2.0, r.y as f32 + r.h as f32 / 2.0, self.k, self.hover == Some(id)); g.flush(); show.push(r); }
        if show.is_empty() { return; } count(2); self.show(&show);
    }
    fn has_focus(&self, id: Id) -> bool { self.active && self.focus == Some(id) }
    fn draw_part(&mut self, n: usize, ground: &Pic) {
        let (id, at, t, k) = (self.all[n].id, self.all[n].at, self.b.t, self.k); let s = self.all[n].skin.clone(); let p = Part { w: at.w as f32, h: at.h as f32, s: &s, hover: self.hover == Some(id), down: self.held == Some(id) && self.inside, focus: self.has_focus(id), cues: self.cues };
        if id == Wheel { let back = std::mem::replace(&mut self.back, Pic::new(1, 1)); self.bar_ring(&back, at, ground); self.back = back; return; }
        // A field shows the ground of its box, which is a part of the window.
        let back = std::mem::replace(&mut self.back, Pic::new(1, 1)); let g = back.graphics(); g.smooth(); g.only(at); if matches!(id, Link | Ping) { back.copy(ground, at.x, at.y, at); g.scale(k, k); self.draw_page(&g); g.reset(); } else if id == Title { g.slab(ink().paper, at.x as f32, at.y as f32, at.w as f32, at.h as f32); } else { back.copy(ground, at.x, at.y, at); }
        g.translate(at.x as f32, at.y as f32);
        match id {
            Start | Trial | Rec | Pause => parts::button(&g, &p, at.x > self.p(W as f32 / 2.0)), Mode(n) => parts::mode(&g, &p, n), Tab(_) | Topic(_) => parts::tab(&g, &p), Change | Rename | Remove | Back | Hints => parts::small(&g, &p),
            Sw(n @ 8..) => parts::option(&g, &p, n >= 12), Sw(_) => parts::toggle(&g, &p), Num(n) => { let (a, z, _) = Brain::range(NUMBERS[n as usize]); parts::slider(&g, &p, a, z, matches!(NUMBERS[n as usize], Number::Seconds | Number::Rounds | Number::Speed)); }
            Lamps => parts::lamps(&g, &p, round(20.0 * k).min(at.h - 2) as f32), Picker => parts::picker(&g, &p, self.arrow), Shelf => parts::shelf(&g, &p, &self.b.saved, self.top, self.row), Themes => parts::themes(&g, &p, self.theme), Week => parts::days(&g, &p, &self.b.days(), self.day), Chip(_) => parts::chip(&g, &p), Web => parts::mark(&g, &p, parts::GITHUB, false), Maker => parts::mark(&g, &p, parts::DISCORD, true),
            Gear => parts::bar(&g, &p, 3), Pin => parts::bar(&g, &p, 0), Shape => parts::bar(&g, &p, if self.b.mini { 5 } else { 4 }), Hide => parts::bar(&g, &p, 1), Close => parts::bar(&g, &p, 2),
            Guide => { let glow = [ink().jade, ink::cult(), ink().violet][self.b.topic]; let all = parts::guide(Some(&g), p.w, k, tips::ALL[self.b.topic], glow, self.guide); let over = all - p.h; if over > 0.0 { let bar = (24.0 * k).max(p.h * p.h / all); g.slab(if p.focus { ink().jade } else { mix(ink().line, ink().dim, 0.3) }, p.w - 3.0 * k, (p.h - bar) * (self.guide / over).min(1.0), 3.0 * k, bar); } }
            Link | Ping | Title => { let f = match id { Link => &mut self.link, Ping => &mut self.ping, _ => &mut self.title }; let x = f.draw(&g, p.w, p.h, if id == Title { 13.5 } else { 15.0 } * k, p.focus); if p.focus { self.caret = Some((at.x + x as i32, at.y + 1, at.h - 2)); } } _ => {}
        }
        g.flush(); drop(g); let c = &mut self.all[n]; if let Some((old, since)) = &c.melt { let left = 1.0 - ease((t - since) / MELT); if left > 0.0 { back.lay(at, old, at.x, at.y, old.rect(), left); } else { c.melt = None; } } self.back = back;
    }
    /// What the user sees now. In the middle of a transition that is a mix.
    fn seen_now(&self) -> Pic { let p = Pic::new(self.back.w, self.back.h); p.copy(&self.back, 0, 0, self.back.rect()); if let Some(f) = &self.fade { p.lay(p.rect(), &f.old, 0, 0, f.old.rect(), 1.0 - even((self.b.t - f.since) / BLEND)); } p }
    fn show(&mut self, parts: &[Rect]) { if self.hwnd.is_invalid() { return; } let caret = self.caret.filter(|_| self.active && matches!(self.focus, Some(Link | Ping | Title))); if self.fade.is_some() { let p = self.seen_now(); super::layer::show(self.hwnd, &p, &[p.rect()], caret); } else { super::layer::show(self.hwnd, &self.back, parts, caret); } }
    /// Windows asks for the whole window again.
    pub fn show_all(&mut self) { self.paint(); let r = self.back.rect(); self.show(&[r]); }

    // ---- What happens now

    fn time(&mut self) { let (t, now) = (self.clock)(); self.b.t = t; self.b.now = now; }
    /// Something happened, or some time is over: takes it all in and shows it.
    pub fn refresh(&mut self) {
        self.time(); count(1); self.look_around(); self.b.tick(&mut self.hands); self.looked = self.b.t; self.last = self.b.t;
        if let Some(c) = self.b.state.as_ref().and_then(|s| s.kind).map(|k| k == "Qi") { if c != ink::cold() { self.before_change(); ink::set_cold(c); } } if self.b.settings.theme != ink::theme() { self.before_change(); ink::choose(self.b.settings.theme); self.grounds.clear(); self.place_key.clear(); self.edge(); }
        let (sky, view) = (look().sky(&self.see()), format!("{:?}", self.b.view())); if self.b.mini != (self.back.w == self.p(BAR.0 as f32) && self.back.h == self.p(BAR.1 as f32)) { self.reshape(); }
        if view != self.view || sky != self.sky && !self.b.setup { if !self.view.is_empty() { self.before_change(); } if view != self.view { self.guide = 0.0; self.guide_to = 0.0; self.folds = None; self.bubble.hide(); } self.view = view; self.sky = sky; self.everything(); }
        if !self.b.settings.wishes[2] || self.b.still() { if self.b.still() { self.folds = None; } } self.move_focus(); self.keep_row(); self.lay(); self.sync(); self.changing = false; self.news(); self.icon(); self.paint(); PINNED.store(self.b.settings.on_top, Ordering::Relaxed);
    }
    /// Everything looks another way in a moment. The old look fades away over it.
    fn before_change(&mut self) { if self.changing { return; } if self.glides() && !self.b.mini && self.back.w > 1 { self.fade = Some(Fade { old: self.seen_now(), since: self.b.t }); } for c in &mut self.all { c.melt = None; } self.changing = true; self.everything(); }
    /// What each part of the window showed when it was drawn last.
    fn tell(&mut self, part: usize, what: String, at: Rect) -> bool { if self.drawn[part] == what { return false; } self.drawn[part] = what; self.dirty(at); true }
    fn news(&mut self) {
        let b = &self.b; let color = self.big_color().0; let words = format!("{}{}|{}|{}", b.mode, b.big, b.small, b.third); let pace = self.pace(); let note = format!("{}{}{}", b.setup, b.note, b.bad);
        if b.mini { let (say, ring) = (format!("{words}|{}|{}{}{color}", b.line, b.rest, b.line_bad), format!("{words}{:?}{}{:x}{}", b.other, b.other_mode, self.mood().0, if pace == 0 { b.now0() } else { String::new() })); let at = self.area(58.0, 4.0, self.text_end() - 56.0, 48.0); self.tell(1, say, at); if self.drawn[0] != ring { self.drawn[0] = ring; self.touch(Wheel); } self.moves = pace; return; }
        if b.setup { self.moves = 0; let at = self.note_area(); self.tell(1, note, at); return; }
        let (facts, still) = (b.facts(), if pace == 0 { b.now0() } else { String::new() }); let (bad, page) = (b.discord_note(), match b.page() { Page::Watching => format!("{}{}", b.said(Number::Seconds), b.watcher.on()), Page::Replay => format!("{}{}{}", b.said(Number::Rounds), b.said(Number::Speed), b.free(Number::Speed)), Page::Discord => String::new(), _ => String::new() }); let page = format!("{:?}{}{:?}{page}", b.page(), b.field(), if b.page() == Page::Discord { Some(bad) } else { None });
        let (stage, word, n) = (self.stage_area(), self.word_area(), self.note_area()); self.moves = pace; self.tell(0, format!("{words}{still}{color}"), stage); if self.apart() { self.tell(2, format!("{words}{color}"), word); } self.tell(1, note, n); for (n, f) in facts.iter().enumerate() { let at = self.area_of(look().b().facts[n].area); self.tell(3 + n, format!("{}{f}{}", self.b.fact_name(n), self.b.watcher.on()), at); }
        // Only the line with the words: the parts of the page lie below it.
        let d = Self::d(); let at = match self.b.page() { Page::Watching => self.area(20.0, 556.0 + d, 400.0, 19.0), Page::Replay => self.area(20.0, 588.0 + d, 400.0, 19.0), _ => self.area(0.0, 526.0 + d, W as f32, 150.0) }; self.tell(6, page, at);
    }
    /// So many milliseconds until the next picture of the scene, or 0 when nothing moves. What stopped by itself waits for the user, maybe for hours, so nothing moves then.
    fn pace(&self) -> i32 {
        let (b, s) = (&self.b, self.see()); if b.still() || b.setup || !self.seen.0 || b.mode != CULTIVATE && s.act == Act::Stop { return 0; } let mut p = look().pace(&s); if p > 0 && p < 34 { p = 30; } if p == 0 && b.settling() { p = 33; } if b.mini { p = if p > 0 && p < 90 { 66 } else { 0 }; }
        // The user looks at something else: half of the pictures are enough.
        if p > 0 && !self.active { (p * 2).max(66) } else { p }
    }
    /// The next picture, and nothing else. Every quarter of a second all the rest is looked at too.
    pub fn frame(&mut self) {
        let t = (self.clock)().0; if self.moves == 0 || t - self.looked > 0.23 || self.b.doing.mode != MacroMode::Idle || self.b.mode == MIMIC { self.refresh(); if self.moves > 0 && !self.dirty.is_empty() { return; } } else { self.time(); self.b.drift(); }
        if self.moves == 0 { return; } if self.b.mini { self.touch(Wheel); count(0); self.paint(); return; } self.draw_stage(); let at = self.stage_area(); let mut again = false; for c in &mut self.all { if Self::touches(c.at, at) { c.dirty = true; again = true; } } if again { let ground = self.ground(); for n in 0..self.all.len() { if self.all[n].dirty && !matches!(self.all[n].id, Info(_)) { self.all[n].dirty = false; self.draw_part(n, &ground); } } } self.show(&[at]);
    }
    /// How long the window may sleep, in milliseconds, or None when nothing can change without the user.
    pub fn sleep(&self) -> Option<u32> {
        if self.moves > 0 { return Some(self.moves as u32); } if !self.b.lives() { return None; } if self.b.still() && self.b.fresh.is_none() || !self.seen.1 || !self.active { let ms = self.b.now.rem_euclid(1000) as u32; return Some(1000 - ms + 20); } Some(250)
    }
    /// Which parts can be seen: what moves, and anything at all. Other windows can cover it.
    fn look_around(&mut self) {
        if self.hwnd.is_invalid() { self.seen = (true, true); return; } let was = self.seen; let hidden = unsafe { IsIconic(self.hwnd) }.as_bool(); let (low, top) = if self.b.mini { (44, 12) } else { ((look().b().stage.Y + look().b().stage.Height) as i32 - 42, look().b().stage.Y.max(12.0) as i32) };
        let a = !hidden && (self.active || self.uncovered(top, low)); let any = a || !hidden && !self.b.mini && self.uncovered(16, HIGH - 16); self.seen = (a, any); if any && !was.1 { self.everything(); }
    }
    /// False when other windows cover this part from top to bottom, so nobody would see it change.
    pub fn uncovered(&self, top: i32, bottom: i32) -> bool {
        let rows = ((bottom - top) / 120).max(2); (0..3 * (rows + 1)).any(|n| { let mut p = POINT { x: self.p((24 + if self.b.mini { 100 } else { 196 } * (n % 3)) as f32), y: self.p(top as f32 + (bottom - top) as f32 * (n / 3) as f32 / rows as f32) }; unsafe { let _ = ClientToScreen(self.hwnd, &mut p); GetAncestor(WindowFromPoint(p), GA_ROOT) == self.hwnd } })
    }
    fn icon(&mut self) {
        let b = &self.b; let l = b.lights(); let mood = if l.contains(&Light::Look) { Mood::Look } else if l.contains(&Light::On) { Mood::Runs } else { Mood::Rest }; if !self.emblem.tick(b.t, b.settings.theme, mood, b.still(), if self.seen.1 { 1.0 } else { 2.0 }) || self.hwnd.is_invalid() { return; }
        for (which, size) in [(1, SM_CXICON), (0, SM_CXSMICON)] { let h = self.emblem.icon(unsafe { GetSystemMetrics(size) }); unsafe { SendMessageW(self.hwnd, WM_SETICON, windows::Win32::Foundation::WPARAM(which), windows::Win32::Foundation::LPARAM(h.0 as isize)); } }
    }
    /// The picture of the window as it is now, for the tests and the guide.
    pub fn picture(&self) -> crate::picture::Picture { self.back.picture() }
    pub fn bounds(&self, id: Id) -> Option<Rect> { self.ctl(id).map(|c| c.at) }
    /// Every part that is there now, with its place.
    pub fn shown(&self) -> Vec<(Id, Rect)> { self.all.iter().map(|c| (c.id, c.at)).collect() }
    /// What is left between the name of a switch and its words at the right end.
    pub fn room_in(&self, id: Id, words: &str) -> f32 { self.ctl(id).map_or(0.0, |c| parts::toggle_room(c.at.w as f32, c.at.h as f32, &c.skin.text, words) / self.k) }

    // ---- Transitions. What is below them is already new, so nobody sees anything half drawn.

    /// Something glides now.
    pub fn gliding(&self) -> bool { self.fade.is_some() || self.morph.is_some() || self.folds.is_some() || (self.guide - self.guide_to).abs() > 0.01 || self.bubble.gliding() || self.seen.1 && self.all.iter().any(|c| c.melt.is_some() || c.slide.is_some()) }
    /// One step of everything that glides, once for each picture of the screen.
    pub fn glide(&mut self) {
        let was = self.b.t; self.time(); let (t, past) = (self.b.t, (self.b.t - was).clamp(0.0, 0.1)); if self.morph.is_some() { self.unveil(); } if !self.glides() { self.fade = None; self.folds = None; self.guide = self.guide_to; for c in &mut self.all { c.melt = None; c.slide = None; c.dirty = true; } }
        if let Some((_, since)) = self.folds { if t - since >= FOLD + 3.0 * GAP { self.folds = None; } self.lay(); } if self.guide != self.guide_to { self.guide += (self.guide_to - self.guide) * (1.0 - 0.72f32.powf(past as f32 / 0.015)); if (self.guide - self.guide_to).abs() < 0.6 { self.guide = self.guide_to; } self.touch(Guide); }
        for c in &mut self.all { if let Some((_, since)) = &c.melt { c.dirty = true; if t - since >= MELT { c.melt = None; } } } self.sync(); let done = self.fade.as_ref().is_some_and(|f| t - f.since >= BLEND); let fades = self.fade.is_some(); if done { self.fade = None; } self.paint(); if fades { let r = self.back.rect(); self.show(&[r]); } self.bubble.step(t);
    }
    /// The large window becomes the small bar, or the other way around, from the same corner.
    fn reshape(&mut self) {
        let old = self.seen_now(); let soft = self.glides() && !self.hwnd.is_invalid() && self.back.w > 1; self.fade = None; let was = super::layer::bounds(self.hwnd); self.k = self.suit(); self.size(); self.changing = true; self.hover = None; self.held = None; if self.hwnd.is_invalid() { return; }
        let (w, h) = self.outer(); let room = self.room(); let end = if was.left == self.put.x && was.top == self.put.y { self.corner } else { POINT { x: was.right, y: was.top } };
        // All of it can be seen, and when the screen is too small, at least the top. Who did not move the window meanwhile gets it back at the old place.
        let (x, y) = (room.left.max((room.right - w).min(end.x - w)), room.top.max((room.bottom - h).min(end.y))); let veil = soft.then(|| { let v = Veil::new(self.hwnd, self.b.settings.on_top); v.show(&old, old.rect(), was, 255); super::layer::see_through(self.hwnd, 0); v });
        let _ = unsafe { SetWindowPos(self.hwnd, HWND::default(), x, y, w, h, SWP_NOZORDER | SWP_NOACTIVATE) }; self.corner = POINT { x: was.right, y: was.top }; self.put = POINT { x, y }; self.edge();
        if let Some(veil) = veil { let (aw, ah) = (w.max(old.w), h.max(old.h)); let space = |p: &Pic| { let c = Pic::new(aw, ah); { let g = c.graphics(); g.clear(ink().back); g.flush(); } c.copy(p, aw - p.w, 0, p.rect()); c }; self.morph = Some(Morph { veil, former: space(&old), latter: Pic::new(aw, ah), mix: Pic::new(aw, ah), since: f64::NAN, from: was, back: false }); }
    }
    fn unveil(&mut self) {
        let t = self.b.t; let Some(m) = &mut self.morph else { return; }; if m.since.is_nan() { m.since = t; let l = &m.latter; { let g = l.graphics(); g.clear(ink().back); g.flush(); } l.copy(&self.back, l.w - self.back.w, 0, self.back.rect()); }
        let way = (t - m.since) / MORPH; let to = super::layer::bounds(self.hwnd);
        // The window is there again below the last picture, and a moment later the picture goes.
        if way >= 1.15 || self.b.still() { super::layer::see_through(self.hwnd, 255); self.morph = None; self.everything(); self.paint(); return; }
        let e = ease(way); let between = |a: i32, b: i32| (a as f64 + (b - a) as f64 * e).round() as i32; let (right, wide) = (between(m.from.right, to.right), between(m.from.right - m.from.left, to.right - to.left)); let (top, high) = (between(m.from.top, to.top), between(m.from.bottom - m.from.top, to.bottom - to.top));
        m.mix.copy(&m.former, 0, 0, m.mix.rect()); m.mix.lay(m.mix.rect(), &m.latter, 0, 0, m.latter.rect(), (e * 1.25).min(1.0)); m.veil.show(&m.mix, Rect::new(m.mix.w - wide, 0, wide, high), RECT { left: right - wide, top, right, bottom: top + high }, 255); if way >= 1.0 && !m.back { m.back = true; super::layer::see_through(self.hwnd, 255); let r = self.back.rect(); super::layer::show(self.hwnd, &self.back, &[r], None); }
    }

    // ---- The keyboard goes from part to part

    fn stops(&self) -> Vec<Id> { self.all.iter().filter(|c| c.skin.enabled && !matches!(c.id, Info(_) | Lamps | Week)).map(|c| c.id).collect() }
    fn focus_on(&mut self, id: Option<Id>) {
        if self.focus == id { return; } let was = self.focus; self.focus = id; for f in [was, id].into_iter().flatten() { self.touch(f); } if let (Some(Chip(n)), true) = (was, self.b.waiting.is_some()) { if self.b.waiting == Some(n) { self.b.ask(None); } } self.b.link_focused = id == Some(Link); if was == Some(Title) && id != Some(Title) { self.b.title_focused = false; } for f in [&mut self.link, &mut self.ping, &mut self.title] { f.clear_mark(); } if !matches!(id, Some(Link | Ping | Title)) { self.caret = None; super::layer::no_caret(); }
    }
    /// Where the keyboard goes after something happened.
    fn move_focus(&mut self) {
        let Some(f) = self.b.focus.take() else { return; }; self.lay(); let id = match f { Focus::Start => Start, Focus::Back => Back, Focus::Shelf => Shelf, Focus::Change => Change, Focus::Shape => Shape, Focus::Title => Title, Focus::Link => Link, Focus::Guide => Guide }; self.focus_on(Some(id)); if id == Title { self.b.title_focused = true; self.title.set(&self.b.title); self.title.all(); } if id == Link { self.link.set(&self.b.link_text); self.link.all(); }
    }
    fn next_focus(&mut self, back: bool) { let all = self.stops(); if all.is_empty() { return; } let n = all.len(); let at = self.focus.and_then(|f| all.iter().position(|a| *a == f)); let to = match at { None => if back { n - 1 } else { 0 }, Some(i) => if back { (i + n - 1) % n } else { (i + 1) % n } }; self.cues = true; self.focus_on(Some(all[to])); if all[to] == Link { self.link.all(); } if all[to] == Ping { self.ping.all(); } }

    // ---- What the user does

    /// A click on a part, with the mouse or the keyboard.
    pub fn click(&mut self, id: Id) -> After {
        self.time(); let b = &mut self.b;
        match id {
            Start => if b.mode == MIMIC { b.play_stop(); } else { let on = b.watcher.on(); b.watch(!on); }, Rec => b.tape(), Pause => b.pause(), Trial => self.try_out(), Wheel => { let n = b.next_mode(); b.go(n); } Mode(n) => b.go(n), Tab(n) => b.turn_to(PAGES[n as usize]),
            Sw(n) => { let s = SWITCHES[n as usize]; let on = !b.on(s); b.set(s, on); if s == Switch::Wish(2) { let from = match &self.folds { Some(_) => [0, 1, 2, 3].map(|n| { self.b.settings.wishes[2] = !on; let v = self.fold(n); self.b.settings.wishes[2] = on; v }), None => [!on as i32 as f32; 4] }; self.folds = self.glides().then_some((from, self.b.t)); } if s == Switch::Calm && on { self.fade = None; for c in &mut self.all { c.melt = None; c.slide = None; c.dirty = true; } } }
            Picker => if self.arrow != 0 { let w = self.arrow; b.step(w); } else { b.turn_to(Page::Shelf); }, Rename => { self.reveal(); self.b.rename(); } Remove => b.remove(), Change => b.change_link(), Back => b.backward(), Gear => { let on = !b.setup; b.gear(on); } Hints => { let t = b.topic_of_mode(); b.advise(t); } Topic(n) => b.advise(n),
            Chip(n) => { let w = if b.waiting == Some(n) { None } else { Some(n) }; b.ask(w); } Web => { let ok = super::layer::browse(HOME); self.b.browser(ok); } Maker => { let ok = secret::copy(self.hwnd, MAKER_ID); self.b.name_copied(ok); }
            Pin => { b.pin(); let on = b.settings.on_top; PINNED.store(on, Ordering::Relaxed); if !self.hwnd.is_invalid() { let _ = unsafe { SetWindowPos(self.hwnd, if on { HWND_TOPMOST } else { HWND_NOTOPMOST }, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE) }; } }
            Shape => { let on = !b.mini; b.shrink(on); } Hide => return After::Minimize, Close => return After::Close, _ => {}
        } self.refresh(); After::Nothing
    }
    fn try_out(&mut self) { if !self.b.try_out() { return; } let (w, to, h) = (self.b.watcher.clone(), self.b.settings.link.clone(), self.hwnd.0 as isize); std::thread::spawn(move || { let wrong = std::panic::catch_unwind(std::panic::AssertUnwindSafe(|| w.test())).unwrap_or_else(|_| "The test could not be sent.".into()); super::layer::answer(h, wrong, to); }); }
    /// The answer of a test came.
    pub fn tested(&mut self, wrong: &str, to: &str) { self.time(); self.b.tested(wrong, to); self.refresh(); }
    fn hit(&self, x: i32, y: i32) -> Option<Id> { let on = |c: &&Ctl| x >= c.at.x && y >= c.at.y && x < c.at.x + c.at.w && y < c.at.y + c.at.h; self.all.iter().rev().filter(on).find(|c| c.skin.enabled || matches!(c.id, Info(_))).map(|c| c.id) }
    pub fn mouse_move(&mut self, x: i32, y: i32, left: bool) {
        let over = if x < 0 { None } else { self.hit(x, y) }; let part = self.hover.or(self.held).and_then(|h| self.ctl(h)).map(|c| (c.id, c.at));
        if let (Some(id), true) = (self.held, left) { if let Some(at) = self.ctl(id).map(|c| c.at) { let inside = x >= at.x && y >= at.y && x < at.x + at.w && y < at.y + at.h; if inside != self.inside { self.inside = inside; self.touch(id); } match id { Num(n) => { self.slide_to(n, x - at.x); return; } Link | Ping | Title => { self.field_point(id, x - at.x, true); self.paint(); return; } _ => {} } } self.paint(); return; }
        if over != self.hover { self.time(); for id in [self.hover, over].into_iter().flatten() { if !matches!(id, Num(_) | Shelf | Guide | Link | Ping | Title | Sw(0..=7)) { self.soften(if let Info(n) = id { if joined(INFOS[n].0) { INFOS[n].0 } else { id } } else { id }); } self.touch(id); } self.hover = over; self.arrow = 0; self.row = None; if self.theme.is_some() || self.day.is_some() { self.theme = None; self.day = None; } let (title, text, quick) = match over { Some(id) => self.hint(id), None if x >= 0 => (String::new(), self.note_hint(), false), None => Default::default() }; self.bubble.over(self.hwnd, title, text, quick, self.k); }
        if let Some((id, at)) = over.and_then(|o| self.ctl(o)).map(|c| (c.id, c.at)).or(part) { let (px, py) = (x - at.x, y - at.y); let (w, h) = (at.w as f32, at.h as f32); let had = (self.arrow, self.row, self.theme, self.day);
            if over == Some(id) { match id { Picker => { let side = 34.0 * h / 36.0; self.arrow = if self.b.saved.len() < 2 { 0 } else if (px as f32) < side { -1 } else if px as f32 >= w - side { 1 } else { 0 }; } Shelf => self.row = Some(self.top + (py as f32 / (h / ROWS as f32)) as usize).filter(|r| *r < self.b.saved.len()), Themes => self.theme = parts::theme_at(w, h, px as f32), Week => self.day = parts::day_at(h, px as f32, self.b.days().len()), _ => {} } }
            if had != (self.arrow, self.row, self.theme, self.day) { if matches!(id, Themes | Week) { self.soften(id); } self.touch(id); } }
        self.paint();
    }
    fn slide_to(&mut self, n: u8, x: i32) { let num = NUMBERS[n as usize]; let Some(at) = self.ctl(Num(n)).map(|c| c.at) else { return; }; let (least, most, step) = Brain::range(num); let (from, long) = parts::slider_line(at.w as f32, at.h as f32, matches!(num, Number::Seconds | Number::Rounds | Number::Speed)); let v = ((least as f32 + (most - least) as f32 * (x as f32 - from) / long) / step as f32).round_ties_even() as i32 * step; self.time(); self.b.set_number(num, v); self.refresh(); }
    fn field_point(&mut self, id: Id, x: i32, keep: bool) { let size = if id == Title { 13.5 } else { 15.0 } * self.k; match id { Link => &mut self.link, Ping => &mut self.ping, _ => &mut self.title }.point(x as f32, size, keep); self.touch(id); }
    /// The left button goes down. `Drag`: on no part, so the window moves with the mouse. `twice`: a double click.
    pub fn mouse_down(&mut self, x: i32, y: i32, shift: bool, twice: bool) -> After {
        self.time(); self.bubble.hide(); let Some(id) = self.hit(x, y) else { self.b.click_ground(); self.refresh(); return After::Drag; }; if matches!(id, Info(_)) { return After::Nothing; } let Some(at) = self.ctl(id).map(|c| c.at) else { return After::Nothing; }; let (px, py) = (x - at.x, y - at.y); self.held = Some(id); self.inside = true;
        if !matches!(id, Lamps | Week) { self.focus_on(Some(id)); if id == Title { self.b.title_focused = true; } } self.touch(id);
        match id { Num(n) => self.slide_to(n, px), Link | Ping | Title => { self.field_point(id, px, shift); if twice { match id { Link => &mut self.link, Ping => &mut self.ping, _ => &mut self.title }.all(); } self.refresh(); } Shelf => { let n = self.top + (py as f32 / (at.h as f32 / ROWS as f32)) as usize; self.pick(n as i32, false); } Themes => { if let Some(n) = parts::theme_at(at.w as f32, at.h as f32, px as f32) { self.b.theme(n); } self.refresh(); } _ => self.refresh() } After::Nothing
    }
    pub fn mouse_up(&mut self, x: i32, y: i32) -> After {
        let Some(id) = self.held.take() else { return After::Nothing; }; self.time(); if !matches!(id, Num(_) | Shelf | Link | Ping | Title | Themes | Guide) { self.soften(id); } self.touch(id); let inside = self.ctl(id).is_some_and(|c| x >= c.at.x && y >= c.at.y && x < c.at.x + c.at.w && y < c.at.y + c.at.h);
        match id { Num(_) => { self.b.chosen(); self.refresh(); After::Nothing } Link | Ping | Title | Shelf | Themes | Guide | Lamps | Week => { self.refresh(); After::Nothing } _ if inside => self.click(id), _ => { self.refresh(); After::Nothing } }
    }
    /// The right button: the usual menu of a field for text.
    pub fn mouse_right(&mut self, x: i32, y: i32) -> After { let Some(id @ (Link | Ping | Title)) = self.hit(x, y) else { return After::Nothing; }; self.focus_on(Some(id)); if id == Title { self.b.title_focused = true; } self.refresh(); After::Menu }
    /// What the field of the keyboard can do now: undo, cut and copy, and if it holds something.
    pub fn menu(&self) -> Option<(bool, bool)> { let f = self.field()?; Some((f.copy().is_some(), !f.text().is_empty())) }
    fn field(&self) -> Option<&Field> { match self.focus { Some(Link) => Some(&self.link), Some(Ping) => Some(&self.ping), Some(Title) => Some(&self.title), _ => None } }
    fn field_mut(&mut self) -> Option<&mut Field> { match self.focus { Some(Link) => Some(&mut self.link), Some(Ping) => Some(&mut self.ping), Some(Title) => Some(&mut self.title), _ => None } }
    /// The wheel turns the list of the macros, wherever the mouse is on its page, and the tips. 120 is one step; a touchpad sends smaller ones.
    pub fn mouse_wheel(&mut self, delta: i32) {
        if self.b.tips { self.roll(-delta as f32 * 0.5 * self.k); return; } if self.b.setup || self.b.mini || self.b.page() != Page::Shelf { return; } self.time(); self.b.leave(); self.wheel += delta; let rows = self.wheel / 120; self.wheel -= rows * 120; let most = self.b.saved.len().saturating_sub(ROWS) as i32; self.top = (self.top as i32 - rows).clamp(0, most) as usize; self.row = None; self.refresh();
    }
    fn roll(&mut self, way: f32) { let Some(h) = self.ctl(Guide).map(|c| c.at) else { return; }; let limit = (parts::guide(None, h.w as f32, self.k, tips::ALL[self.b.topic], WHITE, 0.0) - h.h as f32).max(0.0); self.guide_to = (self.guide_to + way).clamp(0.0, limit); if self.b.still() { self.guide = self.guide_to; } self.touch(Guide); self.paint(); }
    /// How far down the tips are and can go.
    pub fn guide_at(&self) -> f32 { self.guide_to }
    /// Chooses a macro in the list and scrolls just so far that it is seen.
    fn pick(&mut self, n: i32, clamp: bool) { let all = self.b.saved.len() as i32; let n = if clamp { n.clamp(0, (all - 1).max(0)) } else { n }; if n < 0 || n >= all { self.refresh(); return; } self.b.named(true); let name = self.b.saved[n as usize].name.clone(); self.b.choose(&name); self.reveal(); self.refresh(); }
    fn reveal(&mut self) { if let Some(n) = self.b.choice().and_then(|c| self.b.saved.iter().position(|m| m.name == c.name)) { self.top = self.top.min(n).max((n + 1).saturating_sub(ROWS)); } }
    /// The list follows when another macro is chosen or some are gone.
    fn keep_row(&mut self) { self.top = self.top.min(self.b.saved.len().saturating_sub(ROWS)); let name = self.b.picked().0; if self.ctl(Shelf).is_some_and(|c| c.skin.text != name) { self.reveal(); } }

    /// A key. `again`: it is held down since before. True when it was used.
    pub fn key(&mut self, k: Key, again: bool) -> (bool, After) {
        self.time(); let (code, shift, control) = (keys::code(k), k & keys::SHIFT != 0, k & keys::CONTROL != 0);
        // Every key comes here first while a new one is waited for, also Tab, Enter and F10.
        if self.b.waiting.is_some() { if !again { self.b.press(k, &mut self.hands); self.refresh(); } return (true, After::Nothing); }
        if k & keys::ALT != 0 { return (false, After::Nothing); } let used = (true, After::Nothing);
        if let Some(id @ (Link | Ping | Title)) = self.focus {
            if id == Title && matches!(code, keys::ENTER | keys::ESCAPE) { self.b.named(code == keys::ENTER); self.refresh(); return used; } if id == Link && code == keys::ESCAPE && !self.b.setup { self.b.old_link(); self.refresh(); return used; }
            if let Some(d) = self.edit(k, shift, control) { self.typed(id, d); return used; }
        }
        match code {
            keys::ESCAPE if self.b.setup => { self.b.backward(); self.refresh(); return used; } keys::ESCAPE if self.b.mini => { self.b.shrink(false); self.refresh(); return used; } keys::TAB if !control => { self.next_focus(shift); self.refresh(); return used; } _ => {}
        }
        let Some(id) = self.focus.filter(|f| self.ctl(*f).is_some_and(|c| c.skin.enabled)) else { return (false, After::Nothing); }; let way = match code { keys::LEFT | keys::DOWN => -1, keys::RIGHT | keys::UP => 1, _ => 0 };
        match id {
            Num(n) if way != 0 => { let n = NUMBERS[n as usize]; let v = self.b.number(n) + way * Brain::range(n).2; self.b.set_number(n, v); self.b.chosen(); }
            Themes if way != 0 => { let to = self.b.settings.theme as i32 + if matches!(code, keys::LEFT | keys::UP) { -1 } else { 1 }; if (0..THEMES.len() as i32).contains(&to) { self.b.theme(to as usize); } } Picker if matches!(code, keys::LEFT | keys::RIGHT) => self.b.step(way),
            Shelf if matches!(code, keys::PAGE_UP..=keys::DOWN) => { let at = self.b.choice().and_then(|c| self.b.saved.iter().position(|m| m.name == c.name)).map_or(-1, |n| n as i32); let page = ROWS as i32; let to = match code { keys::UP => at - 1, keys::DOWN => at + 1, keys::PAGE_UP => at - page, keys::PAGE_DOWN => at + page, keys::HOME => 0, keys::END => i32::MAX, _ => return used }; self.pick(to, true); return used; }
            Shelf if code == 0x71 => return (true, self.click(Rename)), Shelf if code == keys::DELETE => return (true, self.click(Remove)),
            Guide if matches!(code, keys::PAGE_UP..=keys::DOWN) => { let (k, h) = (self.k, self.ctl(Guide).map_or(0, |c| c.at.h) as f32); self.roll(match code { keys::UP => -40.0 * k, keys::DOWN => 40.0 * k, keys::PAGE_UP => -h * 0.8, keys::PAGE_DOWN => h * 0.8, keys::HOME => -99999.0, keys::END => 99999.0, _ => 0.0 }); return used; }
            // On a button the arrow keys go on to the next part.
            _ if way != 0 => self.next_focus(matches!(code, keys::LEFT | keys::UP)), _ if matches!(code, keys::SPACE | keys::ENTER) && !again && !matches!(id, Num(_) | Themes | Shelf | Guide) && (code == keys::SPACE || !matches!(id, Sw(_))) => { self.cues = true; self.arrow = 0; return (true, self.click(id)); } _ => return (false, After::Nothing),
        } self.cues = true; self.refresh(); used
    }
    /// A key in a field. None when it means something else.
    fn edit(&mut self, k: Key, shift: bool, control: bool) -> Option<Did> {
        let h = self.hwnd; let f = self.field_mut()?; let mut go = |s: Step| { f.go(s, shift); Did::Moved };
        Some(match (keys::code(k), control) {
            (keys::LEFT, c) => go(if c { Step::WordLeft } else { Step::Left }), (keys::RIGHT, c) => go(if c { Step::WordRight } else { Step::Right }), (keys::UP, _) => go(Step::Left), (keys::DOWN, _) => go(Step::Right), (keys::HOME, _) => go(Step::Home), (keys::END, _) => go(Step::End), (8, c) => f.erase(true, c), (46, _) if shift => { if let Some(s) = f.copy() { secret::copy(h, &s); f.put("") } else { Did::Nothing } } (46, c) => f.erase(false, c),
            (65, true) => { f.all(); Did::Moved } (67, true) | (45, true) => { if let Some(s) = f.copy() { secret::copy(h, &s); } Did::Nothing } (88, true) => if let Some(s) = f.copy() { secret::copy(h, &s); f.put("") } else { Did::Nothing }, (86, true) => f.put(&secret::paste(h).unwrap_or_default()), (45, false) if shift => f.put(&secret::paste(h).unwrap_or_default()), (90, true) => f.undo(), _ => return None,
        })
    }
    /// A point of the menu of a field: 1 undo, 2 cut, 3 copy, 4 paste, 5 delete, 6 all.
    pub fn command(&mut self, n: i32) { self.time(); let Some(id) = self.focus else { return; }; let c = keys::CONTROL; let k = match n { 1 => 90 | c, 2 => 88 | c, 3 => 67 | c, 4 => 86 | c, 5 => keys::DELETE, 6 => 65 | c, _ => return }; if let Some(d) = self.edit(k, false, k & c != 0) { self.typed(id, d); } }
    /// A letter.
    pub fn letter(&mut self, c: char) { if c.is_control() { return; } self.time(); let Some(id) = self.focus else { return; }; if let Some(f) = self.field_mut() { let d = f.put(c.encode_utf8(&mut [0; 4])); self.typed(id, d); } }
    fn typed(&mut self, id: Id, d: Did) { if d == Did::Changed { match id { Link => { let t = self.link.text(); self.b.type_link(&t); } Ping => { let t = self.ping.text(); self.b.type_ping(&t); } _ => self.b.title = self.title.text() } } self.touch(id); self.refresh(); }
    pub fn hotkey(&mut self, id: i32) { self.time(); self.b.hotkey(id, &mut self.hands); self.refresh(); }
    /// The window gets the keyboard, or loses it.
    pub fn activate(&mut self, on: bool) { if self.active == on { return; } self.active = on; if let Some(f) = self.focus { self.touch(f); } if !on { if self.b.waiting.is_some() { self.time(); self.b.ask(None); } self.held = None; super::layer::no_caret(); self.bubble.hide(); } self.refresh(); }
    /// Another screen with another scale. Windows says where the window should be.
    pub fn rescale(&mut self, dpi: u32, x: i32, y: i32) { self.full = dpi as f32 / 96.0; self.given = false; self.k = self.suit(); ink::drop_all(); self.stage = Pic::new(1, 1); self.size(); let (w, h) = self.outer(); let _ = unsafe { SetWindowPos(self.hwnd, HWND::default(), x, y, w, h, SWP_NOZORDER | SWP_NOACTIVATE) }; self.refresh(); }
    /// After an error that nobody expected: the watch goes on, because an alert too much is better than none.
    pub fn fail(&mut self, why: &str) { self.changing = false; self.fade = None; self.morph = None; self.b.fail(why); self.everything(); self.refresh(); }
    /// However the window ends, the watcher and the macros end too, and only once.
    pub fn finish(&mut self) { self.bubble.hide(); self.morph = None; self.b.give_keys(&mut self.hands); self.b.watcher.finish(); self.b.macros.stop(); self.b.macros.finish(); self.emblem.free(); }

    /// The explanation of a part: its name, its words, and if it comes quickly.
    pub fn hint(&self, id: Id) -> (String, String, bool) {
        let b = &self.b; if let Info(n) = id { return (INFOS[n].1.into(), INFOS[n].2.into(), true); } let key = |s: &str, n: usize| { let k = b.key_of(n); if k.is_empty() { s.to_string() } else { format!("{s}, {k}") } };
        let text = match id {
            Start if b.mini => { let s = if self.skin(Start).text == "Stop" { "Stop" } else { "Start" }; if b.mode == MIMIC { key(s, 3) } else { s.into() } } Rec if b.mini => key(if b.doing.mode == MacroMode::Recording { "Stop Recording" } else { "Record" }, 2),
            Wheel => { let busy = match b.other { Light::Off => String::new(), l => format!("{} {}\n", if b.other_mode == MIMIC { "Macro" } else { "Cultivation" }, if l == Light::Look { "needs a look." } else { "is running." }) }; format!("{busy}Click for {}.", if b.mode == MIMIC { "Cultivation" } else { "Macro" }) }
            Start => if b.mode == MIMIC { "Plays the macro while Roblox is in front, and waits while it is not." } else { "It only looks at the game. Only Anti AFK ever clicks in it." }.into(), Rec => "Records your keys and your mouse, only while Roblox is in front.\nChat that you type in Roblox is recorded too.".into(), Trial => "Sends a test alert with a picture of the game.".into(),
            Shape => if b.mini { "Makes the window large again. Esc does the same." } else { "Shrinks the window to a small bar" }.into(), Hide => "Minimize".into(), Close => "Close".into(), Gear => "Settings".into(), Back => "Back to the app. Esc does the same.".into(), Pin => if b.settings.on_top { "Stays on top. Click to stop that." } else { "Stay on top of other windows" }.into(),
            Sw(12) => "The Server 2x of what you train, Qi or Physique.".into(), Sw(13) => "Heaven's Blessing for what you train.".into(), Sw(14) => "The Mandate of Heaven of your sect.".into(), Sw(15) => "The boost of your Sect Territory. Any percentage is enough.".into(),
            Picker => "The macro that Start plays. Click its name to see all of them.".into(), Shelf => "Click a macro to choose it.".into(), Rename => "Gives the chosen macro another name.".into(), Remove => "Deletes the chosen macro. It asks once more.".into(), Web => "Opens the page of the app in your browser.".into(), Maker => format!("Copies the username {MAKER_ID}."), Hints => "How to use everything, and what to do when something does not work.".into(), _ => String::new(),
        }; (String::new(), text, false)
    }
    /// How the mouse looks: 0 as usual, 1 a hand, 2 a question, 3 over a text.
    pub fn cursor(&self) -> i32 { match self.hover { Some(Info(_)) => 2, Some(Link | Ping | Title) => 3, None | Some(Lamps | Week | Guide) => 0, _ => 1 } }
    /// The whole sentence, for the small window.
    pub fn note_hint(&self) -> String { if self.b.mini { self.b.note.clone() } else { String::new() } }
}
#[cfg(test)] #[path = "window_tests.rs"] mod tests;
