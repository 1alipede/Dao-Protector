//! When to look at the stats in the game for the totals: at the beginning of a day, every three hours, and shortly before midnight.
use super::{Span, DAY, HOUR, LONG_AGO};
use crate::rules::{Time, MINUTE, SECOND};

pub struct Study { on: bool, broken: u32, bad: u32, played: Time, last: Time, next: Time, qi: Option<f64>, physique: Option<f64> }
impl Default for Study { fn default() -> Self { Study { on: false, broken: 0, bad: 0, played: LONG_AGO, last: LONG_AGO, next: LONG_AGO, qi: None, physique: None } } }
impl Study {
    const AWAY: Span = 10 * SECOND; const EVERY: Span = 3 * HOUR; const LATE: Span = 23 * HOUR + 55 * MINUTE;
    /// Switching it on looks soon.
    pub fn set(&mut self, on: bool) { if on && !self.on { self.broken = 0; self.bad = 0; self.next = LONG_AGO; } self.on = on; }
    pub fn on(&self) -> bool { self.on }
    pub fn played(&mut self, now: Time) { self.played = now; }
    pub fn due(&self, now: Time, quiet: bool) -> bool {
        self.on && quiet && now >= self.next && (now - self.played).abs() >= Self::AWAY && (self.last.div_euclid(DAY) != now.div_euclid(DAY) || now - self.last >= Self::EVERY || now.rem_euclid(DAY) >= Self::LATE && self.last.rem_euclid(DAY) < Self::LATE)
    }
    /// The user came back in the middle. Three quick tries, then it rests.
    pub fn later(&mut self, now: Time) { self.broken += 1; self.next = now + if self.broken % 3 == 0 { 30 } else { 1 } * MINUTE; }
    /// Somebody looked, also for the status card. None: that number could not be read.
    pub fn done(&mut self, now: Time, qi: Option<f64>, physique: Option<f64>) {
        self.broken = 0; if qi.is_none() && physique.is_none() { self.bad += 1; self.next = now + if self.bad < 3 { 10 } else { 180 } * MINUTE; return; }
        self.bad = 0; self.last = now; self.qi = qi; self.physique = physique;
    }
    /// Qi and Physique once after midnight, when the last look is only some minutes old: then the new day begins with the same numbers, without another look.
    pub fn carry(&mut self, now: Time) -> Option<(Option<f64>, Option<f64>)> {
        if self.last == LONG_AGO || self.last.div_euclid(DAY) == now.div_euclid(DAY) || now < self.last || now - self.last > 10 * MINUTE { return None; }
        self.last = now; Some((self.qi, self.physique))
    }
}
