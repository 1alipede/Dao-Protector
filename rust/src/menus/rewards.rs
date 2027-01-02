//! The free rewards: when to look at them, and the message about them. The game has new ones at 00:00 UTC each day. What is claimed is not looked at again before that.
use super::{caps, clock, day_of, day_text, re, stamp, utc, RewardVisit, Span, Zone, DAY, HOUR, LONG_AGO};
use crate::discord::body;
use crate::rules::{Time, MINUTE, SECOND};

/// None when this visit claimed nothing. `last`: when three hours of play can be reached, or None. `reset`: when new ones come. Both in UTC.
pub fn note(v: &RewardVisit, last: Option<Time>, reset: Time) -> Option<String> {
    if v.day == 0 && v.took.is_empty() { return None; } let mut s = vec![];
    if v.day != 0 { s.push(format!("**Daily:** {}", if v.day > 0 { format!("Day {}", v.day) } else { "claimed".into() })); } if !v.took.is_empty() { s.push(format!("**Playtime:** {}", v.took.join(", "))); }
    if let Some(l) = last { s.push(format!("**Next:** the other playtime rewards, {}", clock(l))); } s.push(format!("**New rewards:** {}", clock(reset)));
    Some(body("🎁 Rewards Claimed", &s.join("\n"), 0x3CE2A4, ""))
}

/// All times in here are in UTC. `day`: the day of the game that all the rest is about. `reach`: when three hours of play can be reached.
pub struct Rewards { zone: Zone, on: bool, daily: bool, all: bool, bad: bool, day: Time, due: Time, played: Time, reach: Option<Time>, broken: u32, unread: u32 }
impl Rewards {
    /// The last playtime reward needs this much.
    pub const WHOLE: Span = 3 * HOUR; const AWAY: Span = 10 * SECOND; const SOON: Span = 20 * SECOND;
    pub fn new(zone: Zone) -> Self { Rewards { zone, on: false, daily: false, all: false, bad: false, day: LONG_AGO, due: LONG_AGO, played: LONG_AGO, reach: None, broken: 0, unread: 0 } }
    pub fn on(&self) -> bool { self.on }
    /// What is claimed today stays known when it is switched off and on. After trouble it looks again at once.
    pub fn set(&mut self, on: bool) { if on && !self.on { if self.bad || self.broken > 0 { self.due = self.reach.unwrap_or(LONG_AGO); } self.bad = false; self.broken = 0; self.unread = 0; } self.on = on; }
    pub fn played(&mut self, now: Time) { self.played = utc(self.zone, now); }
    /// A new day has new rewards. Gives the time in UTC.
    fn today(&mut self, now: Time) -> Time {
        let now = utc(self.zone, now); let day = now - now.rem_euclid(DAY); if self.day == day || self.day == day + DAY { return now; }
        self.day = day; self.daily = false; self.all = false; self.bad = false; self.reach = None; self.broken = 0; self.unread = 0; self.due = day + Self::SOON; now
    }
    fn reset(&self) -> Time { self.day + DAY }
    pub fn due(&mut self, now: Time, quiet: bool) -> bool { let now = self.today(now); self.on && quiet && !(self.daily && self.all) && now >= self.due && (now - self.played).abs() >= Self::AWAY }
    /// The user came back in the middle.
    pub fn later(&mut self, now: Time) { let now = self.today(now); self.broken += 1; self.due = now + if self.broken % 3 == 0 { 30 } else { 1 } * MINUTE; }
    /// After a visit. Gives the message about it, or None when it claimed nothing.
    pub fn done(&mut self, now: Time, v: Option<&RewardVisit>) -> Option<String> {
        let now = self.today(now); self.broken = 0; let Some(v) = v.filter(|v| v.opened) else { self.trouble(now); return None; };
        let today = now - now.rem_euclid(DAY); let mine = today + DAY - now; let claimed = v.day != 0 || !v.took.is_empty();
        // The clock of this PC may run ahead or behind. Around the reset, the game says which day it is there.
        let off = v.resets.map_or(0, |r| r - mine); const ALMOST: Span = 23 * HOUR + 30 * MINUTE;
        if let Some(r) = v.resets.filter(|_| off < -ALMOST) { self.reach = None; self.due = now + r + 90 * SECOND; return note(v, None, now + r); }
        if v.resets.is_none() && !claimed && mine > DAY - 10 * MINUTE { self.trouble(now); return None; }
        if off > ALMOST && self.day == today { self.day += DAY; self.daily = false; self.all = false; }
        self.daily |= v.daily; self.all |= v.playtime; self.reach = None;
        if self.daily && self.all { self.bad = false; self.unread = 0; }
        else {
            match v.played { Some(p) if self.daily && p < Self::WHOLE => { self.bad = false; self.unread = 0; self.due = now + (Self::WHOLE - p + MINUTE).max(5 * MINUTE); if self.due < self.reset() { self.reach = Some(self.due); } }
                // With all of the playtime claimed and not the daily, or the other way round after three hours: something is left that should have been claimed, or nobody knows how long the user has played.
                _ => self.trouble(now) }
        }
        note(v, self.reach, self.reset())
    }
    /// Again in ten minutes, but not for ever.
    fn trouble(&mut self, now: Time) { self.bad = true; self.reach = None; self.unread += 1; self.due = now + if self.unread < 3 { 10 * MINUTE } else { HOUR }; }
    /// A few capital letters for the switch, or "".
    pub fn words(&mut self, now: Time) -> String {
        let now = self.today(now); if !self.on { return String::new(); } if self.daily && self.all { return "ALL CLAIMED".into(); } if self.bad { return "CANNOT READ".into(); } if now >= self.due { return "WAITING".into(); }
        let minutes = (self.due.min(self.reset() + Self::SOON) - now + MINUTE - 1) / MINUTE; format!("NEXT IN {}:{:02}", minutes / 60, minutes % 60)
    }
    /// One line with what is claimed, for the next start of the program (the whole of rewards.txt): "2026-12-27 daily", "2026-12-27 daily playtime" or "2026-12-27 daily next 2026-12-27T05:20:00Z". Empty when nothing is claimed.
    pub fn memory(&self) -> String {
        if !self.daily && !self.all && self.reach.is_none() { return String::new(); }
        format!("{}{}{}{}", day_text(self.day.div_euclid(DAY)), if self.daily { " daily" } else { "" }, if self.all { " playtime" } else { "" }, self.reach.map(|r| format!(" next {}", stamp(r))).unwrap_or_default())
    }
    /// Takes such a line. One that is not clear counts as nothing.
    pub fn remember(&mut self, line: &str) {
        self.day = LONG_AGO; self.due = LONG_AGO; self.daily = false; self.all = false; self.bad = false; self.reach = None; self.broken = 0; self.unread = 0;
        let Some(m) = caps(re!(r"\A([0-9]{4}-[0-9][0-9]-[0-9][0-9])( daily)?( playtime)?(?: next (\S+))?\z"), line) else { return; }; let Some(of) = day_of(&m[1]).map(|d| d * DAY) else { return; };
        if let Some(n) = m.get(4) { let Some(next) = time_of(n.as_str()).filter(|n| (of..=of + DAY).contains(n)) else { return; }; self.reach = Some(next); self.due = next; }
        self.day = of; self.daily = m.get(2).is_some(); self.all = m.get(3).is_some();
    }
}
/// "2026-12-27T05:20:00Z" as a time in UTC.
fn time_of(s: &str) -> Option<Time> { let m = caps(re!(r"\A([0-9-]{10})T([0-9][0-9]):([0-9][0-9]):([0-9][0-9])Z\z"), s)?; let n = |i: usize| m[i].parse::<i64>().unwrap_or(99); (n(2) < 24 && n(3) < 60 && n(4) < 60).then_some(())?; Some(day_of(&m[1])? * DAY + n(2) * HOUR + n(3) * MINUTE + n(4) * SECOND) }
