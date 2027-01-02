//! The living eye: asleep when nothing is watched, and it blinks and looks around while it watches.
#[derive(Clone, Copy, PartialEq, Eq, Debug)] pub enum EyeMood { Asleep, Watching, Alarm, Blind }
pub struct Eye { mood: EyeMood, time: f64, open: f64, look: i32, bright: bool, busy: bool }
impl Default for Eye { fn default() -> Self { Eye { mood: EyeMood::Asleep, time: 0.0, open: 0.0, look: 0, bright: false, busy: false } } }
impl Eye {
    /// From closed to wide open. Few steps, so that each picture is made only once.
    pub const STEPS: f64 = 6.0;
    pub fn open(&self) -> i32 { (self.open * Self::STEPS).round_ties_even() as i32 }
    /// -1 looks left, 1 looks right.
    pub fn look(&self) -> i32 { self.look }
    /// For the alarm: light and dark in turn.
    pub fn bright(&self) -> bool { self.bright }
    pub fn mood(&self) -> EyeMood { self.mood }
    /// It moves fast now, so it needs more pictures a second.
    pub fn busy(&self) -> bool { self.busy }
    /// Goes on by some seconds. True when it looks different now.
    pub fn tick(&mut self, seconds: f64, now: EyeMood) -> bool {
        let before = self.key(); if now != self.mood { self.mood = now; self.time = 0.0; } self.time += seconds;
        let mut want: f64 = match self.mood { EyeMood::Asleep => 0.0, EyeMood::Blind => 0.5, EyeMood::Alarm => 1.0, EyeMood::Watching => 0.84 };
        // Every nine seconds: one blink, a look to each side, and later two quick blinks.
        let t = self.time % 9.0; let near = |at: f64| t > at && t < at + 0.16; let watching = self.mood == EyeMood::Watching;
        if watching && (near(2.6) || near(7.4) || near(7.9)) { want = 0.0; }
        self.look = if !watching { 0 } else if t > 4.0 && t < 4.9 { -1 } else if t > 5.1 && t < 6.0 { 1 } else { 0 };
        self.bright = self.mood != EyeMood::Alarm || self.time % 1.0 < 0.5;
        let way = seconds * if self.mood == EyeMood::Asleep { 2.0 } else { 9.0 };
        self.open = if self.open < want { want.min(self.open + way) } else { want.max(self.open - way) };
        self.busy = (self.open - want).abs() > 0.01 || watching && (t > 2.3 && t < 3.0 || t > 7.1 && t < 8.3);
        self.key() != before
    }
    pub fn key(&self) -> i32 { (self.mood as i32 * 100 + self.open() * 10 + self.look + 1) * 2 + self.bright as i32 }
}
#[cfg(test)]
mod tests {
    use super::*;
    #[test] fn eyes() {
        let mut e = Eye::default(); let (mut blinks, mut left, mut right, mut shut) = (0, 0, 0, false);
        for _ in 0..40 { e.tick(0.05, EyeMood::Asleep); } assert_eq!(e.open(), 0); assert!(!e.tick(0.2, EyeMood::Asleep), "asleep, nothing moves");
        for n in 0..360 { e.tick(0.05, EyeMood::Watching); if n > 10 { if e.open() == 0 && !shut { blinks += 1; } shut = e.open() == 0; if e.look() < 0 { left += 1; } if e.look() > 0 { right += 1; } } }
        assert_eq!(blinks, 6, "three blinks in nine seconds"); assert!(left > 10 && right > 10);
        let (mut least, mut light) = (9, 0); for n in 0..200 { e.tick(0.05, EyeMood::Alarm); if n > 10 { least = least.min(e.open()); } if e.bright() { light += 1; } }
        assert_eq!(least, 6, "wide open"); assert!(light > 80 && light < 120, "flashes"); for _ in 0..40 { e.tick(0.05, EyeMood::Blind); } assert_eq!(e.open(), 3);
        // The slow clock must still show a blink.
        let (mut slow, mut closed) = (Eye::default(), 0); for n in 0..400 { let s = if slow.busy() { 0.05 } else { 0.2 }; slow.tick(s, EyeMood::Watching); if n > 20 && slow.open() == 0 { closed += 1; } } assert!(closed > 5);
    }
}
