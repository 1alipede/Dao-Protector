//! The garden of the game (Alchemy, tab Garden): what it shows, and the herb timer.
use super::pill_reader::{frames, open, Game, Place, Strip};
use super::{caps, notice, re, Span, Words, Zone, HOUR, LONG_AGO};
use crate::picture::Picture;
use crate::rules::{Time, MINUTE, SECOND};

#[derive(Clone, PartialEq, Debug, Default)]
pub struct GardenPage {
    /// From the line "10 growing, 0 ready" at the top.
    pub growing: i32, pub ready: i32,
    /// How long the herbs still grow, from the plots that are wholly visible. Those that are not clear are left out.
    pub times: Vec<Span>,
}
/// One look at the garden. `page`: None when it could not be read.
#[derive(Clone, Debug, Default)] pub struct GardenVisit { pub page: Option<GardenPage> }

const HEADS: [&str; 4] = ["# growing, # ready", "## growing, # ready", "# growing, ## ready", "## growing, ## ready"]; const CLOCKS: [&str; 4] = ["#:##", "##:##", "#:##:##", "##:##:##"];
/// Three plots stand side by side.
const MIDDLES: [f64; 3] = [515.0, 664.0, 813.0];

/// None when the garden is not open, when something covers it or when the line at the top is not clear.
pub fn read(reader: &mut dyn Words, game: &Picture) -> Option<GardenPage> {
    let (g, at) = open(reader, game, "Garden")?; let mut s = Strip::new(&g, at.area(438.0, 358.0, 720.0, 382.0), at.one).gray();
    let head = s.find("head", 16.0, at.y(375.0), 2.5, &|_| at.x(441.0), &|_| at.x(448.0), &HEADS).filter(|h| h.sure())?; if !s.blank(head.line, 16.0 * head.k, at.x(439.0), head.left) { return None; }
    let m = caps(re!(r"\A(\d+) growing, (\d+) ready\z"), &head.text)?;
    // Like the plots stand there: the upper ones first, and from left to right.
    let mut plots: Vec<(f64, f64)> = MIDDLES.iter().flat_map(|x| frames(&g, at.area(x - 58.0, 380.0, x + 58.0, 892.0), at.one, 73.5).into_iter().map(|y| (*x, (y - at.top) / at.one)).collect::<Vec<_>>()).collect();
    let top = plots.iter().map(|p| p.1).fold(f64::MAX, f64::min); let row = |p: &(f64, f64)| ((p.1 - top) / 156.0).round_ties_even(); plots.sort_by(|a, b| row(a).total_cmp(&row(b)).then(a.0.total_cmp(&b.0)));
    Some(GardenPage { growing: m[1].parse().ok()?, ready: m[2].parse().ok()?, times: plots.iter().filter_map(|p| time(&g, &at, p.0, p.1)).collect() })
}
/// The time at the bottom of a plot, or None. `x` and `y`: the middle of the plot.
fn time(g: &Game, at: &Place, x: f64, y: f64) -> Option<Span> {
    let mut s = Strip::new(g, at.area(x - 60.0, y + 41.0, x + 60.0, y + 66.0), at.one); let f = s.find("herb", 18.0, at.y(y + 58.0), 2.5, &|k| at.x(x - 10.0 - 30.0 * k), &|_| at.x(x - 10.0), &CLOCKS).filter(|f| f.sure())?;
    if ((f.left + f.right) / 2.0 - at.x(x)).abs() > 4.0 * at.one || !s.blank(f.line, 18.0 * f.k, at.x(x - 56.0), f.left) || !s.blank(f.line, 18.0 * f.k, f.right, at.x(x + 56.0)) { return None; }
    let n: Vec<i64> = f.text.split(':').map(|p| p.parse().ok()).collect::<Option<_>>()?; let (hours, minutes, seconds) = (if n.len() > 2 { n[0] } else { 0 }, n[n.len() - 2], n[n.len() - 1]);
    (minutes < 60 && seconds < 60).then_some(hours * HOUR + minutes * MINUTE + seconds * SECOND)
}

/// The herb timer: when to look at the garden, and when herbs are ready.
pub struct Herbs { zone: Zone, on: bool, known: bool, bad: bool, told: bool, due: Time, played: Time, broken: u32, growing: usize, ready: i32, times: Vec<Time> }
impl Herbs {
    /// What gets ready within this time is one message.
    pub const TOGETHER: Span = 5 * MINUTE; const AWAY: Span = 10 * SECOND;
    pub fn new(zone: Zone) -> Self { Herbs { zone, on: false, known: false, bad: false, told: false, due: LONG_AGO, played: LONG_AGO, broken: 0, growing: 0, ready: 0, times: vec![] } }
    pub fn on(&self) -> bool { self.on }
    pub fn set(&mut self, on: bool) { if on && !self.on { *self = Herbs { played: self.played, ..Herbs::new(self.zone) }; } self.on = on; }
    pub fn played(&mut self, now: Time) { self.played = now; }
    pub fn due(&self, now: Time, quiet: bool) -> bool { self.on && quiet && now >= self.due && (now - self.played).abs() >= Self::AWAY }
    /// The user came back in the middle.
    pub fn later(&mut self, now: Time) { self.broken += 1; self.due = now + if self.broken % 3 == 0 { 30 } else { 1 } * MINUTE; }
    /// After a visit. Gives the message that a new timer runs, or None. `p`: None when the garden could not be read.
    pub fn done(&mut self, now: Time, p: Option<&GardenPage>) -> Option<String> {
        self.due = now + HOUR; self.bad = p.is_none_or(|p| p.growing > 0 && p.times.is_empty());
        // The times that are known already still count.
        let Some(p) = p.filter(|_| !self.bad) else { self.broken += 1; if self.broken < 3 { self.due = now + 10 * MINUTE; } return None; };
        self.broken = 0; let fresh = !self.known; self.known = true; let mut times: Vec<Time> = if p.growing == 0 { vec![] } else { p.times.iter().map(|t| now + t).collect() }; times.sort(); let before = std::mem::replace(&mut self.times, times);
        self.growing = p.growing as usize; if p.ready == 0 { self.told = false; } self.ready = p.ready; let (first, last) = (*self.times.first()?, *self.times.last()?);
        // Dew and rain make herbs faster, so a timer that moved is a new one too.
        let moved = fresh || before.is_empty() || !self.times.iter().all(|t| before.iter().any(|o| (o - t).abs() < 2 * MINUTE));
        moved.then(|| notice::planted(self.growing, first, last, self.zone))
    }
    /// Asked every second. Some once when herbs got ready, with the time when more are ready, or None for these were the last ones.
    pub fn ring(&mut self, now: Time) -> Option<Option<Time>> {
        if !self.on { return None; }
        if self.ready > 0 && !self.told { self.told = true; return Some(self.times.first().copied()); }
        let first = *self.times.first()?; let last = *self.times.iter().rev().find(|t| **t - first <= Self::TOGETHER)?; if now < last { return None; }
        self.times.retain(|t| *t > last); self.ready += 1; self.growing = self.times.len(); self.told = true;
        // Soon after it, because then there is often something new in the ground.
        self.due = self.due.min(now + 10 * MINUTE); Some(self.times.first().copied())
    }
    /// A few capital letters for the switch, or "".
    pub fn words(&self, now: Time) -> String {
        if !self.on { return String::new(); } if self.ready > 0 { return "HARVEST NOW".into(); }
        if let Some(f) = self.times.first() { let t = (f - now).max(0); return format!("READY IN {}:{:02}", t / HOUR, t % HOUR / MINUTE); }
        if self.bad { "CANNOT READ" } else if self.known { "NOTHING PLANTED" } else { "WAITING" }.into()
    }
    /// One line for the status card, or None when nothing is known.
    pub fn about(&self, now: Time) -> Option<String> {
        if !self.on || !self.known { return None; } let mut s = vec![]; if self.ready > 0 { s.push("🌿 **Ready to harvest**".to_string()); }
        if let (Some(a), Some(b)) = (self.times.first(), self.times.last()) { s.push(format!("🌱 **{} growing**: {} in {}", self.growing, if self.times.len() > 1 && b - a > Self::TOGETHER { "the first" } else { "ready" }, notice::long((a - now).max(0)))); }
        Some(if s.is_empty() { "⚪ Nothing planted".into() } else { s.join("\n") })
    }
}
