//! When to send an alert, when to click, when to go back to training and when to pause. Knows no window and no Discord.

/// A moment of the local wall clock in milliseconds since 1970-01-01.
pub type Time = i64;
pub const SECOND: i64 = 1000;
pub const MINUTE: i64 = 60 * SECOND;
const NEVER: Time = i64::MAX;
const LONG_AGO: Time = i64::MIN / 4;

/// What one look at the game showed.
#[derive(Clone, Copy, PartialEq, Eq, Debug)] pub enum View { Gain, NoGain, Minimized, Closed }
#[derive(Clone, Copy, PartialEq, Eq, Debug)] pub enum Alert { None, Stopped, Minimized, Closed, Back }

pub struct Watch { stop_after: i64, last_gain: Time, since: Time, hit: Option<Time>, alerted: Option<Time>, sent: u32, empty: u32 }
impl Watch {
    /// After the first alert, this often again, and at most this many times.
    const REMIND_EVERY: i64 = 5 * MINUTE;
    const REMINDERS: u32 = 3;
    /// One look can misread something. Two within this time count.
    const TOGETHER: i64 = 10 * SECOND;
    /// A look can miss a gain that is there. So many without a gain in a row count.
    const EMPTY: u32 = 5;
    pub fn new(start: Time, stop_after: i64) -> Self { Watch { stop_after, last_gain: start, since: start, hit: None, alerted: None, sent: 0, empty: 0 } }
    pub fn last_gain(&self) -> Time { self.last_gain }
    pub fn since(&self) -> Time { self.since }
    pub fn alerted(&self) -> bool { self.alerted.is_some() }
    /// Instead of look, while a missing gain means nothing. An alert that was out is over without a word.
    pub fn hold(&mut self, now: Time) { self.since = now; self.hit = None; self.alerted = None; self.sent = 0; self.empty = 0; }
    /// `known`: something else shows that nobody cultivates, such as a lost connection.
    pub fn look(&mut self, now: Time, view: View, known: bool) -> Alert {
        self.empty = if view == View::NoGain { self.empty + 1 } else { 0 };
        if view == View::Gain {
            let sure = self.hit.is_some_and(|h| now - h <= Self::TOGETHER);
            self.hit = Some(now);
            if sure {
                self.last_gain = now; self.since = now; self.sent = 0;
                return if self.alerted.take().is_some() { Alert::Back } else { Alert::None };
            }
        }
        if now - self.since < self.stop_after { return Alert::None; }
        if self.alerted.is_some_and(|a| self.sent > Self::REMINDERS || now - a < Self::REMIND_EVERY) { return Alert::None; }
        // A single look with a gain is not sure yet, so wait for the next one.
        if view == View::Gain || view == View::NoGain && self.empty < Self::EMPTY && !known { return Alert::None; }
        self.alerted = Some(now); self.sent += 1;
        match view { View::Closed => Alert::Closed, View::Minimized => Alert::Minimized, _ => Alert::Stopped }
    }
}

/// When the next click is due. Roblox closes the game after 20 minutes without any.
pub struct AntiAfk { on: bool, minutes: i64, failed: u32, next: Time }
impl Default for AntiAfk { fn default() -> Self { AntiAfk { on: false, minutes: Self::USUAL, failed: 0, next: 0 } } }
impl AntiAfk {
    pub const LEAST: i64 = 1; pub const MOST: i64 = 18; pub const USUAL: i64 = 10;
    /// Wait this long for a moment when nobody uses the mouse or the keyboard, then click anyway.
    pub const PATIENCE: i64 = 20 * SECOND;
    pub fn on(&self) -> bool { self.on }
    pub fn next(&self) -> Option<Time> { self.on.then_some(self.next) }
    pub fn fails(&self) -> bool { self.on && self.failed >= 3 }
    pub fn set(&mut self, now: Time, on: bool, minutes: i64) {
        let minutes = minutes.clamp(Self::LEAST, Self::MOST);
        // Nobody knows how long the game was idle before, so the first click comes after a minute.
        if on && !self.on { self.next = now + MINUTE; self.failed = 0; } else { self.next = self.next.min(now + minutes * MINUTE); }
        self.on = on; self.minutes = minutes;
    }
    /// The game was used, by the user or by a click from here.
    pub fn used(&mut self, now: Time) { self.next = now + self.minutes * MINUTE; self.failed = 0; }
    /// Something that no click may land in, such as a macro, runs at this moment: not before ten seconds after it.
    pub fn wait(&mut self, now: Time) { self.next = self.next.max(now + 10 * SECOND); }
    /// Three quick tries, then one a minute: each try can open a minimized game.
    pub fn failed(&mut self, now: Time) { self.failed += 1; self.next = now + if self.failed < 3 { 10 * SECOND } else { MINUTE }; }
    pub fn due(&self, now: Time, quiet: bool) -> bool { self.on && now >= self.next && (quiet || now - self.next >= Self::PATIENCE) }
}

/// When to press Physique or Qi in the toolbar again, after the training stopped.
pub struct Resume { played: Time, next: Time, due: Time, tries: u32 }
impl Default for Resume { fn default() -> Self { Resume { played: LONG_AGO, next: LONG_AGO, due: NEVER, tries: 0 } } }
impl Resume {
    const GAP: i64 = 6 * SECOND; const AWAY: i64 = 15 * SECOND; const MOST: u32 = 8;
    pub fn tries(&self) -> u32 { self.tries }
    /// The presses change nothing, so it does not go on for ever: each one brings the game to the front.
    pub fn over(&self) -> bool { self.tries >= Self::MOST }
    /// A gain, or the end of a pause: it begins anew.
    pub fn fresh(&mut self) { self.tries = 0; self.next = LONG_AGO; self.due = NEVER; }
    pub fn played(&mut self, now: Time) { self.played = now; }
    pub fn tried(&mut self, now: Time) { self.tries += 1; self.next = now + if self.tries < 3 { 10 * SECOND } else { MINUTE }; self.due = NEVER; }
    /// `last`: the last gain. It waits for a quiet moment, but not for ever.
    pub fn due(&mut self, now: Time, last: Time, quiet: bool) -> bool {
        if self.over() || now - last < Self::GAP || now - self.played < Self::AWAY && now >= self.played || now < self.next { self.due = NEVER; return false; }
        if self.due == NEVER { self.due = now; }
        quiet || now - self.due >= AntiAfk::PATIENCE
    }
}

/// Anti AFK brings the game to the front for its click. Until it is gone from there, a game in front does not mean that the user came back.
#[derive(Default)]
pub struct Visit { game: isize, on: bool, over: bool, was: bool, end: Time }
impl Visit {
    const MOST: i64 = 3 * SECOND;
    /// `front`: the window in front right before the click.
    pub fn begin(&mut self, game: isize, front: isize) { self.game = game; self.was = front == game; self.on = true; self.over = false; }
    pub fn end(&mut self, now: Time) { self.over = true; self.end = now; }
    /// A visit that is over once does not come back. The clock of the PC can be set back, so the sign does not count.
    pub fn on(&mut self, now: Time, front: isize) -> bool { self.on = self.on && (!self.over || !self.was && (now - self.end).abs() < Self::MOST && front == self.game); self.on }
}

/// While the user plays: no alert, nothing is pressed and no visit. It begins with the button, or by itself when the user walks.
pub struct Pause { until: Time, down: Time, last: Time, pressed: bool, minutes: i64, walked: bool }
impl Default for Pause { fn default() -> Self { Pause { until: LONG_AGO, down: 0, last: LONG_AGO, pressed: false, minutes: Self::USUAL, walked: false } } }
impl Pause {
    pub const LEAST: i64 = 1; pub const MOST: i64 = 15; pub const USUAL: i64 = 5;
    /// One short press is no walk. Two looks further apart than NEAR are not one long press.
    const LONG: i64 = 500; const NEAR: i64 = 1200;
    pub fn walked(&self) -> bool { self.walked }
    pub fn minutes(&self) -> i64 { self.minutes }
    pub fn set_minutes(&mut self, n: i64) { self.minutes = n.clamp(Self::LEAST, Self::MOST); }
    /// It can never be longer than the longest one, also when somebody sets the clock back.
    pub fn on(&self, now: Time) -> bool { now < self.until && self.until - now <= Self::MOST * MINUTE }
    pub fn until(&self, now: Time) -> Option<Time> { self.on(now).then_some(self.until) }
    pub fn start(&mut self, now: Time) { self.until = now + self.minutes * MINUTE; self.walked = false; }
    pub fn end(&mut self) { self.until = LONG_AGO; self.pressed = false; self.walked = false; }
    /// Asked some times a second. `keys`: W, A, S or D is down in the game. The pause counts from the last step.
    pub fn walk(&mut self, now: Time, keys: bool) {
        if !keys { self.pressed = false; return; }
        if !self.pressed || (now - self.last).abs() > Self::NEAR { self.pressed = true; self.down = now; }
        self.last = now;
        if now - self.down < Self::LONG { return; }
        let (end, on) = (now + self.minutes * MINUTE, self.on(now));
        if !on { self.walked = true; }
        if !on || end > self.until { self.until = end; }
    }
}

/// A visit can end in the middle, and then a window of the game may still hide the gains. This tells when to look for that.
#[derive(Default)]
pub struct Leftover { on: bool, tries: u32, from: Time, next: Option<Time>, played: Option<Time> }
impl Leftover {
    const GAP: i64 = 12 * SECOND; const AWAY: i64 = 15 * SECOND; const MOST: u32 = 3;
    pub fn visited(&mut self, now: Time) { self.on = true; self.tries = 0; self.from = now; self.next = None; }
    pub fn gained(&mut self) { self.on = false; }
    pub fn played(&mut self, now: Time) { self.played = Some(now); }
    pub fn due(&self, now: Time, quiet: bool) -> bool {
        self.on && quiet && self.tries < Self::MOST && self.next.is_none_or(|n| now >= n) && now - self.from >= Self::GAP && self.played.is_none_or(|p| (now - p).abs() >= Self::AWAY)
    }
    /// `done`: nothing is open any more.
    pub fn tried(&mut self, now: Time, done: bool) { self.tries += 1; self.next = Some(now + MINUTE); if done { self.on = false; } }
}

#[cfg(test)]
mod tests {
    use super::*;
    use View::*;
    /// Some(view): that look. None: hold.
    fn play(stop: i64, steps: &[(i64, Option<View>)]) -> String {
        let (mut w, mut all, mut at) = (Watch::new(0, stop * SECOND), vec![], 0);
        for (n, v) in steps { for _ in 0..*n { match v { None => w.hold(at * SECOND), Some(v) => { let a = w.look(at * SECOND, *v, false); if a != Alert::None { all.push(format!("{at}{a:?}")); } } } at += 1; } }
        all.join(" ")
    }
    #[test] fn alerts() {
        let (g, n, m, c) = (Some(Gain), Some(NoGain), Some(Minimized), Some(Closed));
        for (steps, want) in [
            (vec![(600, g)], ""), (vec![(60, g), (29, n), (60, g)], ""), (vec![(60, g), (60, n), (10, g)], "89Stopped 121Back"), (vec![(60, g), (40, c)], "89Closed"), (vec![(60, g), (40, m)], "89Minimized"), (vec![(60, n)], "30Stopped"),
            (vec![(60, g), (3600, n)], "89Stopped 389Stopped 689Stopped 989Stopped"), (vec![(60, g), (60, n), (1, g), (30, n)], "89Stopped"), (vec![(60, g), (20, n), (1, g), (20, n)], "89Stopped"), (vec![(60, g), (28, n), (1, g), (20, n)], "93Stopped"), (vec![(60, g), (30, n), (1, g), (330, n)], "89Stopped 389Stopped"),
            (vec![(60, g), (60, n), (3600, None), (10, g)], "89Stopped"), (vec![(60, g), (25, n), (600, None), (29, n), (5, g)], ""), (vec![(60, g), (600, None), (40, n)], "689Stopped"), (vec![(60, g), (600, None), (40, c)], "689Closed"), (vec![(60, None), (1, g), (5, None), (1, g), (40, n)], "95Stopped")] { assert_eq!(play(30, &steps), want, "{steps:?}"); }
    }
    /// Looks that take four seconds, as on a busy PC.
    #[test] fn slow_pc() {
        for (looks, want) in [("gggnnnnggnnnngg", ""), ("gggnnnnnnn", "7Stopped"), ("gggnnnngnnnnnn", "12Stopped"), ("gggmmmmm", "6Minimized"), ("gggkkkkk", "6Stopped"), ("gggnnnmnnnngg", "6Minimized 12Back")] {
            let mut w = Watch::new(0, 15 * SECOND);
            let all: Vec<String> = looks.chars().enumerate().filter_map(|(i, c)| { let a = w.look(4 * SECOND * i as i64, match c { 'g' => Gain, 'm' => Minimized, _ => NoGain }, c == 'k'); (a != Alert::None).then(|| format!("{i}{a:?}")) }).collect();
            assert_eq!(all.join(" "), want, "{looks}");
        }
        let mut w = Watch::new(0, 30 * SECOND); w.hold(99); assert_eq!((w.last_gain(), w.since()), (0, 99));
    }
    #[test] fn anti_afk() {
        let s = |n: i64| n * SECOND; let mut a = AntiAfk::default(); assert!(!a.due(s(3600), true)); assert_eq!(a.next(), None);
        a.set(0, true, 10); assert!(!a.due(s(59), true)); assert!(a.due(s(60), true)); a.used(s(60)); assert!(!a.due(s(659), true)); assert!(a.due(s(660), true)); assert!(!a.due(s(679), false)); assert!(a.due(s(680), false));
        a.used(s(660)); a.set(s(660), true, 3); assert!(a.due(s(840), true)); a.used(0); a.set(0, true, 15); a.used(0); assert_eq!(a.next(), Some(s(900))); a.set(0, true, 99); a.used(0); assert_eq!(a.next(), Some(s(1080)));
        a.failed(0); a.failed(0); assert_eq!(a.next(), Some(s(10))); a.failed(0); assert!(a.fails()); assert_eq!(a.next(), Some(s(60))); a.used(0); assert!(!a.fails()); a.set(0, false, 10); assert!(!a.due(s(3600), true));
        a.set(0, true, 10); a.used(0); a.wait(s(30)); assert_eq!(a.next(), Some(s(600))); a.wait(s(900)); assert!(!a.due(s(909), true)); assert!(a.due(s(910), true)); assert!(!a.due(s(929), false)); assert!(a.due(s(930), false));
    }
    #[test] fn back_to_training() {
        let s = |n: f64| (n * 1000.0) as i64; let mut r = Resume::default();
        assert!(!r.due(s(5.9), 0, true)); assert!(r.due(s(6.0), 0, true)); assert!(!r.due(s(6.0), 0, false)); assert!(!r.due(s(25.9), 0, false)); assert!(r.due(s(26.0), 0, false));
        r.played(s(10.0)); assert!(!r.due(s(24.9), 0, true)); assert!(r.due(s(25.0), 0, true)); r.tried(s(25.0)); assert_eq!(r.tries(), 1); assert!(!r.due(s(34.9), 0, true)); assert!(r.due(s(35.0), 0, true));
        r.tried(s(35.0)); r.tried(s(45.0)); assert!(!r.due(s(104.0), 0, true)); assert!(r.due(s(105.0), 0, true)); for n in 0..5 { r.tried(s(105.0 + 60.0 * n as f64)); } assert!(!r.due(s(9999.0), 0, true)); assert!(r.over());
        r.fresh(); assert!(!r.over()); assert!(r.due(s(9999.0), s(9990.0), true));
    }
    #[test] fn visits() {
        let (game, other, none, s) = (5, 6, 0, |n: f64| (n * 1000.0) as i64); let mut v = Visit::default();
        assert!(!v.on(0, other)); v.begin(game, other); assert!(v.on(0, other) && v.on(s(60.0), game) && v.on(s(60.0), other)); v.end(s(60.0)); assert!(v.on(s(60.0), game) && v.on(s(62.9), game)); assert!(!v.on(s(62.9), other)); assert!(!v.on(s(62.95), game));
        v.begin(game, other); v.end(0); assert!(v.on(s(2.9), game)); assert!(!v.on(s(3.0), game)); assert!(!v.on(s(1.0), game)); v.begin(game, other); v.end(0); assert!(!v.on(s(-3600.0), game)); v.begin(game, none); v.end(0); assert!(v.on(s(1.0), game)); assert!(!v.on(s(1.0), none));
        v.begin(game, game); assert!(v.on(0, game)); v.end(0); assert!(!v.on(0, game));
    }
    #[test] fn pauses() {
        let s = |n: f64| (n * 1000.0) as i64; let mut p = Pause::default(); assert!(!p.on(0)); assert_eq!(p.minutes(), 5); p.start(0); assert!(p.on(s(299.0))); assert_eq!(p.until(0), Some(s(300.0))); assert!(!p.on(s(300.0))); assert_eq!(p.until(s(300.0)), None);
        p.start(0); p.end(); assert!(!p.on(0)); p.set_minutes(99); assert_eq!(p.minutes(), 15); p.set_minutes(0); assert_eq!(p.minutes(), 1); p.set_minutes(3);
        p.walk(0, true); assert!(!p.on(0)); p.walk(250, true); assert!(!p.on(250)); p.walk(500, true); assert!(p.on(500) && p.walked()); p.walk(s(60.0), true); p.walk(s(60.25), false); assert_eq!(p.until(s(61.0)), Some(s(180.5))); p.walk(s(70.0), true); p.walk(s(70.5), true); p.walk(s(71.0), true); assert_eq!(p.until(s(71.0)), Some(s(251.0)));
        p.end(); p.walk(s(71.5), true); assert!(!p.on(s(71.5))); p.walk(s(72.0), true); assert!(p.on(s(72.0))); p.end(); p.walk(s(80.0), false); p.set_minutes(15); p.start(s(80.0)); p.set_minutes(1); p.walk(s(90.0), true); p.walk(s(91.0), true); assert_eq!(p.until(s(91.0)), Some(s(980.0)));
        p.end(); p.start(0); assert!(!p.on(s(-7200.0))); assert!(!p.walked()); let mut p = Pause::default(); p.walk(0, true); p.walk(s(5.0), true); assert!(!p.on(s(5.0)));
    }
    #[test] fn leftovers() {
        let s = |n: i64| n * SECOND; let mut o = Leftover::default(); assert!(!o.due(0, true)); o.visited(0); assert!(!o.due(s(11), true)); assert!(o.due(s(13), true)); assert!(!o.due(s(13), false)); o.played(s(13)); assert!(!o.due(s(27), true)); assert!(o.due(s(29), true));
        o.tried(s(29), false); assert!(!o.due(s(80), true)); assert!(o.due(s(90), true)); o.tried(s(90), true); assert!(!o.due(s(3600), true)); o.visited(0); o.gained(); assert!(!o.due(s(60), true)); o.visited(0); for _ in 0..3 { o.tried(0, false); } assert!(!o.due(s(3600), true)); o.visited(s(3600)); assert!(o.due(s(3960), true));
    }
}
