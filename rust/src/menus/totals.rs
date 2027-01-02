//! The totals of each day by the clock of this PC, kept in a small text file, the same one as before.
use super::{day_of, day_text, in_seconds, Span, DAY, LONG_AGO};
pub use crate::contract::Day;
use crate::rules::{Time, MINUTE, SECOND};
use std::{collections::BTreeMap, fs, path::{Path, PathBuf}, thread::sleep, time::Duration};

/// Something to tell about. Some seconds after midnight are nothing.
fn any(d: &Day) -> bool { d.watch_seconds.max(d.qi_seconds + d.physique_seconds) >= 60.0 || d.stops + d.restarts + d.pills + d.brews + d.rewards > 0 || d.qi_gained.is_some_and(|g| g > 0.0) || d.physique_gained.is_some_and(|g| g > 0.0) }
/// As the earlier program wrote it: "5", "1.5E+27".
fn full(n: f64) -> String {
    if n == 0.0 { return "0".into(); } let (mut most, mut s) = (15, format!("{n:.14e}")); if s.parse() != Ok(n) { most = 17; s = format!("{n:.16e}"); }
    let (number, power) = s.split_once('e').unwrap_or((&s, "0")); let power: i32 = power.parse().unwrap_or(0); let number = number.trim_end_matches('0').trim_end_matches('.');
    if power >= most || power < -4 { format!("{number}E{}{:02}", if power < 0 { '-' } else { '+' }, power.abs()) } else { format!("{n}") }
}
/// One line of the file: "2026-12-27 qi=3780 physique=18720 watch=25200 stops=3 restarts=3 pills=7 brews=2 rewards=1 qifirst=2.2E+28 ... sent".
pub fn line(d: &Day) -> String {
    let mut s = day_text(d.date); for (name, n) in [("qi", d.qi_seconds), ("physique", d.physique_seconds), ("watch", d.watch_seconds)] { s += &format!(" {name}={}", (n * 10.0).round_ties_even() / 10.0); }
    for (name, n) in [("stops", d.stops), ("restarts", d.restarts), ("pills", d.pills), ("brews", d.brews), ("rewards", d.rewards)] { s += &format!(" {name}={n}"); }
    for (name, n) in [("qifirst", d.qi_first), ("qilast", d.qi_last), ("qigained", d.qi_gained), ("physiquefirst", d.physique_first), ("physiquelast", d.physique_last), ("physiquegained", d.physique_gained)] { if let Some(n) = n { s += &format!(" {name}={}", full(n)); } }
    if d.sent { s + " sent" } else { s }
}
/// The day of such a line, or None when anything in it is broken or missing.
pub fn from(line: &str) -> Option<Day> {
    let parts: Vec<&str> = line.trim().split(' ').collect(); if !(9..=40).contains(&parts.len()) { return None; } let mut d = Day { date: day_of(parts[0])?, ..Default::default() }; let mut all: BTreeMap<&str, f64> = BTreeMap::new();
    for part in &parts[1..] { if *part == "sent" { d.sent = true; continue; } let (name, n) = part.split_once('=').filter(|p| !p.0.is_empty())?; all.insert(name, n.parse().ok().filter(|n| real(*n))?); }
    // A day has 24 hours, or 25 when the clocks change.
    let of = |name: &str, most: f64| all.get(name).copied().filter(|n| *n <= most); let time = |name| of(name, 90001.0); let count = |name| of(name, 1e6).map(|n| n as u32); let total = |name| of(name, 1e99);
    d.qi_seconds = time("qi")?; d.physique_seconds = time("physique")?; d.watch_seconds = time("watch")?; d.stops = count("stops")?; d.restarts = count("restarts")?; d.pills = count("pills")?; d.brews = count("brews")?; d.rewards = count("rewards")?;
    d.qi_first = total("qifirst"); d.qi_last = total("qilast"); d.qi_gained = total("qigained"); d.physique_first = total("physiquefirst"); d.physique_last = total("physiquelast"); d.physique_gained = total("physiquegained"); Some(d)
}
fn real(n: f64) -> bool { n >= 0.0 && n.is_finite() }
type Number = Option<f64>;
/// The first and the last look, and what came on top between the looks. After a rebirth a total is smaller, so this is not always last less first.
fn look(n: f64, first: &mut Number, last: &mut Number, gained: &mut Number) { match last { Some(l) if first.is_some() => *gained = Some(gained.unwrap_or(0.0) + (n - *l).max(0.0)), _ => *first = Some(n) } *last = Some(n); }
fn see_qi(d: &mut Day, n: f64) { look(n, &mut d.qi_first, &mut d.qi_last, &mut d.qi_gained); }
fn see_physique(d: &mut Day, n: f64) { look(n, &mut d.physique_first, &mut d.physique_last, &mut d.physique_gained); }
/// Puts the earlier part of the same day in front.
fn before(d: &mut Day, old: &Day) {
    d.qi_seconds += old.qi_seconds; d.physique_seconds += old.physique_seconds; d.watch_seconds += old.watch_seconds; d.stops += old.stops; d.restarts += old.restarts; d.pills += old.pills; d.brews += old.brews; d.rewards += old.rewards; d.sent |= old.sent;
    let join = |first: &mut Number, last: &mut Number, gained: &mut Number, old: [Number; 3]| { if old[1].is_none() { return; } let (f, l, g) = (*first, *last, *gained); *first = old[0]; *last = old[1]; *gained = old[2]; if let Some(f) = f { look(f, first, last, gained); *gained = gained.map(|n| n + g.unwrap_or(0.0)); *last = l; } };
    join(&mut d.qi_first, &mut d.qi_last, &mut d.qi_gained, [old.qi_first, old.qi_last, old.qi_gained]); join(&mut d.physique_first, &mut d.physique_last, &mut d.physique_gained, [old.physique_first, old.physique_last, old.physique_gained]);
}

pub struct Totals {
    file: Option<PathBuf>, days: BTreeMap<i64, Day>, lost: Day,
    /// `changed`: something is not in the file yet. `read`: what was in the file is known, so it may be written over.
    changed: bool, read: bool, looked: Time, saved: Time,
}
impl Totals {
    /// So many days are kept.
    pub const MOST: usize = 60;
    /// A longer time between two looks does not count: the PC slept, or the watch was off.
    const GAP: Span = 10 * SECOND; const EVERY: Span = MINUTE;
    /// A card about an older day is not news any more.
    const OLD: i64 = 2;
    /// `file`: None keeps everything only in memory.
    pub fn new(file: Option<PathBuf>) -> Self {
        let mut t = Totals { file: file.filter(|f| !f.as_os_str().is_empty()), days: BTreeMap::new(), lost: Day::default(), changed: false, read: false, looked: LONG_AGO, saved: LONG_AGO };
        // Another program, such as one for backups, can hold it for a moment.
        for _ in 0..4 { if t.load() { break; } sleep(Duration::from_millis(50)); } t
    }
    /// About once a second while the watch runs. `kind`: "Qi", "Physique", or None when nothing is trained.
    pub fn look(&mut self, now: Time, kind: Option<&str>) {
        let mut from = std::mem::replace(&mut self.looked, now); if from == LONG_AGO || now <= from || now - from > Self::GAP { return; }
        let midnight = now - now.rem_euclid(DAY); if from < midnight { self.add(from, midnight - from, kind); from = midnight; }
        if now > from { self.add(now, now - from, kind); } self.change(now, false);
    }
    fn add(&mut self, at: Time, time: Span, kind: Option<&str>) { let (d, n) = (self.get(at), in_seconds(time)); d.watch_seconds += n; match kind { Some("Qi") => d.qi_seconds += n, Some("Physique") => d.physique_seconds += n, _ => {} } }
    pub fn stopped(&mut self, now: Time) { self.get(now).stops += 1; self.change(now, true); }
    pub fn restarted(&mut self, now: Time) { self.get(now).restarts += 1; self.change(now, false); }
    pub fn took(&mut self, now: Time, pills: u32) { if pills > 0 { self.get(now).pills += pills; self.change(now, false); } }
    pub fn claimed(&mut self, now: Time, rewards: u32) { if rewards > 0 { self.get(now).rewards += rewards; self.change(now, false); } }
    /// The totals that the profile shows, None for one that could not be read.
    pub fn profile(&mut self, now: Time, qi: Option<f64>, physique: Option<f64>) {
        let (qi, physique) = (qi.filter(|n| real(*n)), physique.filter(|n| real(*n))); if qi.is_none() && physique.is_none() { return; }
        let d = self.get(now); if let Some(n) = qi { see_qi(d, n); } if let Some(n) = physique { see_physique(d, n); } self.change(now, false);
    }
    /// The day so far.
    pub fn of(&self, now: Time) -> Day { let date = now.div_euclid(DAY); self.days.get(&date).cloned().unwrap_or(Day { date, ..Default::default() }) }
    /// So many days up to today, the oldest first, also those without anything.
    pub fn last(&self, now: Time, count: i64) -> Vec<Day> { (0..count.max(0)).map(|n| self.of(now + (n + 1 - count) * DAY)).collect() }
    /// The newest day that is over, has something in it and was not sent yet, or None.
    pub fn finished(&mut self, now: Time) -> Option<Day> {
        let today = now.div_euclid(DAY); for d in self.days.values_mut() { if !d.sent && today - d.date > Self::OLD { d.sent = true; self.changed = true; } }
        self.days.values().rev().find(|d| !d.sent && d.date < today && any(d)).cloned()
    }
    /// Its card arrived, so it is not sent again.
    pub fn sent(&mut self, d: &Day) { if let Some(mine) = self.days.get_mut(&d.date).filter(|m| !m.sent) { mine.sent = true; self.changed = true; self.write(); } }
    pub fn save(&mut self) { self.write(); }

    fn get(&mut self, at: Time) -> &mut Day {
        let date = at.div_euclid(DAY); let fresh = Day { date, ..Default::default() };
        // Older than all that are kept: it counts for nothing.
        if self.days.len() >= Self::MOST && self.days.keys().next().is_some_and(|first| date < *first) { self.lost = fresh; return &mut self.lost; }
        if !self.days.contains_key(&date) { self.days.insert(date, fresh); self.trim(); } self.days.entry(date).or_default()
    }
    /// By their number, not by today's date: a clock that is wrong once must not delete everything.
    fn trim(&mut self) { while self.days.len() > Self::MOST { self.days.pop_first(); } }
    fn change(&mut self, now: Time, at_once: bool) { self.changed = true; if at_once || (now - self.saved).abs() >= Self::EVERY { self.saved = now; self.write(); } }
    /// False when the file is there but cannot be read now.
    fn load(&mut self) -> bool {
        let Some(file) = self.file.as_ref().filter(|_| !self.read) else { return true; };
        if file.is_file() {
            let Ok(all) = fs::read(file) else { return false; }; let mut old: BTreeMap<i64, Day> = BTreeMap::new(); for d in String::from_utf8_lossy(&all).trim_start_matches('\u{feff}').split(['\r', '\n']).filter_map(from) { old.insert(d.date, d); }
            for (date, d) in old { match self.days.get_mut(&date) { Some(mine) => before(mine, &d), None => { self.days.insert(date, d); } } }
        }
        self.trim(); self.read = true; true
    }
    /// First a new file, then it takes the place of the old one, so that a crash never leaves half a file. When that fails, everything stays in memory until the next time.
    fn write(&mut self) {
        if self.file.is_none() || !self.changed || !self.load() { return; } let Some(file) = &self.file else { return; };
        let mut name = file.as_os_str().to_owned(); name.push(".new"); let fresh = Path::new(&name); let text: String = self.days.values().map(|d| line(d) + "\r\n").collect();
        let done = || -> std::io::Result<()> { if let Some(f) = file.parent().filter(|f| !f.as_os_str().is_empty()) { fs::create_dir_all(f)?; } fs::write(fresh, text)?; fs::rename(fresh, file) };
        if done().is_ok() { self.changed = false; } else { let _ = fs::remove_file(fresh); }
    }
}
