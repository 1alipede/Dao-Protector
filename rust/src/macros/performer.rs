//! Plays one macro.
use super::{lock, recorder::scale, safely, stage::{Gone, Stage}, track::{Act, Do, Track, RIGHT}};
use std::sync::{atomic::{AtomicBool, Ordering::SeqCst}, Arc, Mutex};

#[derive(Default)] struct Down {
    down: Vec<Act>,
    /// Releases that were sent while another window was in front, and how often. Task Manager and other programs of an administrator drop them without a word.
    doubts: Vec<(Act, u32)>,
    closed: bool,
}
/// Everything that a playing macro presses goes through here. It knows what is down, and nothing gets through any more once it is closed.
pub struct Fingers { stage: Arc<dyn Stage>, gate: Mutex<Down> }
impl Fingers {
    pub fn new(stage: Arc<dyn Stage>) -> Self { Fingers { stage, gate: Mutex::default() } }
    pub fn empty(&self) -> bool { let d = lock(&self.gate); d.down.is_empty() && d.doubts.is_empty() }

    /// One input that is not a release. False when it was not made: closed, the game is not in front, or something covers it there.
    pub fn make(&self, a: Act, there: bool) -> bool {
        let mut d = lock(&self.gate);
        if d.closed || self.stage.front().is_none() { return false; }
        if a.is_click() {
            let Some((x, y)) = (if there { Some((a.x, a.y)) } else { self.stage.cursor() }) else { return false; };
            if !self.stage.free(x, y) { return false; }
        }
        if !matches!(a.what, Do::Down | Do::Press) { return self.stage.send(&a, there); }
        if d.down.iter().any(|o| o.same(&a)) { return true; }
        d.doubts.retain(|o| !o.0.same(&a));
        d.down.push(a);                          // first, so that an error in the middle of it does not leave it held
        if self.stage.send(&a, there) { return true; }
        d.down.pop(); false
    }
    /// Lets go of one key or button. `there` counts only while the game is in front.
    pub fn let_go(&self, a: Act, there: bool) {
        let mut d = lock(&self.gate);
        let Some(n) = d.down.iter().position(|o| o.same(&a)) else { return; };
        let there = there && !d.closed && safely(|| self.stage.front().is_some()).unwrap_or(false);
        if self.up(&mut d, a, there) { d.down.remove(n); }
    }
    /// Lets go of everything, the last one first. What Windows does not take stays due, so this is called again until it is empty.
    pub fn let_go_all(&self) {
        let mut d = lock(&self.gate);
        if !d.doubts.is_empty() { self.again(&mut d); }
        for n in (0..d.down.len()).rev() { let a = d.down[n]; if self.up(&mut d, a, false) { d.down.remove(n); } }
    }
    /// Looks whether the releases worked, once a window is in front that does not drop them. A key that is down again after three of them is held by the user, so it is left to them.
    fn again(&self, d: &mut Down) {
        // After an error the next call tries again.
        safely(|| {
            if self.stage.blocked() { return; }
            d.doubts.retain_mut(|o| { if !self.stage.is_down(&o.0) { return false; } o.1 += 1; o.1 <= 3 });
            for o in &d.doubts { self.stage.send(&o.0, false); }
        });
    }
    fn up(&self, d: &mut Down, mut a: Act, there: bool) -> bool {
        a.what = if a.is_key() { Do::Up } else { Do::Release };
        // Also after an error the others still have to be let go.
        if !safely(|| self.stage.send(&a, there)).unwrap_or(false) { return false; }
        if !safely(|| self.stage.front().is_some()).unwrap_or(false) { d.doubts.push((a, 0)); }
        true
    }
    pub fn close(&self) { lock(&self.gate).closed = true; self.let_go_all(); }
}

/// Seconds. It looks at the game at least every SLICE, waits SETTLE after the game is back, and after a pause longer than BEHIND it does not catch up.
const SLICE: f64 = 0.015; const SETTLE: f64 = 0.25; const BEHIND: f64 = 0.5;
const NOT_IN_FRONT: &str = "Waiting until Roblox is in front."; const COVERED: &str = "Waiting. Something covers the game where the next click belongs.";

/// Gets the round, the way in it in milliseconds, and why it waits.
pub type Tell = Box<dyn Fn(i32, i32, Option<&str>) + Send + Sync>;
pub struct Performer { stage: Arc<dyn Stage>, length: i32, w: i32, h: i32, acts: Vec<Act>, rounds: i32, speed: f64, tell: Tell, fingers: Fingers, stop: AtomicBool }
impl Performer {
    /// `acts`: the ones of the track that may be played.
    pub fn new(stage: Arc<dyn Stage>, track: &Track, acts: Vec<Act>, rounds: i32, speed: f64, tell: Tell) -> Self {
        Performer { fingers: Fingers::new(stage.clone()), stage, length: track.length, w: track.w, h: track.h, acts, rounds, speed, tell, stop: AtomicBool::new(false) }
    }
    /// Any thread. When it returns, everything is let go, and nothing is pressed any more.
    pub fn stop(&self) { self.stop.store(true, SeqCst); self.fingers.close(); }
    fn stopped(&self) -> bool { self.stop.load(SeqCst) }

    /// Plays on the thread that calls it. Gives why it stopped by itself, or "".
    pub fn run(&self) -> &'static str {
        let why = safely(|| {
            self.hands_off();
            let mut r = Run { p: self, gone: Gone::default(), hold: vec![], spot: Act::default(), start: self.stage.clock(), round: 1, why: "" };
            while r.round() && r.round != self.rounds { r.round = if r.round == i32::MAX { 1 } else { r.round + 1 }; }
            r.why
        });
        self.fingers.close();
        why.unwrap_or("Something went wrong, so the macro stopped.")
    }
    /// Ctrl, Alt, Shift or a Windows key may still be down from the hotkey that started this, and would change the first keys. After two seconds they are the user's business.
    fn hands_off(&self) {
        let end = self.stage.clock() + 2.0;
        while !self.stopped() && self.stage.clock() < end {
            if !self.stage.held().iter().any(|k| matches!(k, 0x10..=0x12 | 0x5B | 0x5C)) { return; }
            self.stage.rest(SLICE, false);
        }
    }
    /// Windows does not take a release while its lock screen is open, so it is sent until it does.
    pub fn finish(&self) { while !self.fingers.empty() { self.stage.rest(0.05, false); self.fingers.let_go_all(); } }
}

struct Run<'a> {
    p: &'a Performer, gone: Gone,
    /// What the macro holds at this point, also while it waits and nothing is really down. Oldest first.
    hold: Vec<Act>,
    /// The last place of the pointer.
    spot: Act,
    start: f64, round: i32, why: &'static str,
}
impl Run<'_> {
    fn round(&mut self) -> bool {
        let p = self.p;
        for a in &p.acts {
            if !self.until(a.at, !matches!(a.what, Do::Wheel | Do::Move | Do::Turn)) { return false; }
            while !self.attempt(*a) { if !self.wait(Some(*a)) { return false; } }
        }
        if !self.until(p.length, false) { return false; }
        // The next round counts from where this one had to end, so no error adds up.
        self.start += p.length as f64 / 1000.0 / p.speed;
        self.hold.clear(); p.fingers.let_go_all();
        true
    }

    /// Waits for this moment of the round. False when it is over.
    fn until(&mut self, ms: i32, exact: bool) -> bool {
        loop {
            if self.p.stopped() { return false; }
            if self.p.stage.front().is_none() { if !self.wait(None) { return false; } continue; }
            let left = self.start + ms as f64 / 1000.0 / self.p.speed - self.p.stage.clock();
            self.tell(self.p.stage.clock(), None);
            if left < -BEHIND { self.start -= left; }
            if left <= 0.0 { return true; }
            self.p.stage.rest(left.min(SLICE), exact && left <= SLICE);
        }
    }
    fn tell(&self, at: f64, waits: Option<&str>) { (self.p.tell)(self.round, (((at - self.start) * self.p.speed * 1000.0) as i32).min(self.p.length).max(0), waits); }

    fn turning(&self) -> bool { self.hold.iter().any(|a| a.code == RIGHT && !a.is_key()) }
    /// Changes the place in the game to the one on the screen, in the window as it is now. None when the game is not in front.
    fn on_screen(&self, a: Act) -> Option<Act> {
        let b = self.p.stage.front()?;
        Some(Act { x: b.x + scale(a.x, self.p.w, b.w), y: b.y + scale(a.y, self.p.h, b.h), ..a })
    }

    fn attempt(&mut self, a: Act) -> bool {
        // While the camera turns, the game holds the pointer. Putting it somewhere would jerk the camera.
        let there = !self.turning(); let f = &self.p.fingers;
        match a.what {
            Do::Down => { if !f.make(a, false) { return false; } self.take(a); }
            Do::Up => { self.hold.retain(|h| !h.same(&a)); f.let_go(a, false); }
            Do::Turn => return f.make(a, false),
            Do::Move => if there { if !self.on_screen(a).is_some_and(|s| f.make(s, true)) { return false; } self.spot = a; },
            Do::Wheel => return self.on_screen(a).is_some_and(|s| f.make(s, there)),
            Do::Press => { if !self.on_screen(a).is_some_and(|s| f.make(s, there)) { return false; } if there { self.spot = a; } self.take(a); }
            Do::Release => {
                self.hold.retain(|h| !h.same(&a)); if there { self.spot = a; }
                let s = if there { self.on_screen(a) } else { None };
                f.let_go(s.unwrap_or(a), s.is_some());
            }
        }
        true
    }
    /// A file can press the same key many times, and it is held only once.
    fn take(&mut self, a: Act) { if !self.hold.iter().any(|h| h.same(&a)) { self.hold.push(a); } }

    /// Lets go of everything until the game is in front and free for the next input, then takes everything up again. This time does not count. False when it is over.
    fn wait(&mut self, next: Option<Act>) -> bool {
        let (p, from) = (self.p, self.p.stage.clock()); let mut since = None;
        self.gone.back();
        loop {
            let now = p.stage.clock();
            p.fingers.let_go_all();
            if p.stopped() { return false; }
            let front = p.stage.front().is_some(); let mut ready = front;
            if let (true, Some(n)) = (ready, next.filter(Act::is_click)) { ready = self.free(if self.turning() { self.spot } else { n }); }
            if ready && self.hold.iter().any(|h| !h.is_key()) { ready = self.free(self.spot); }
            if front { self.gone.back(); } else if self.gone.now(&*p.stage, now) { self.why = "Roblox was closed, so the macro stopped."; return false; }
            self.tell(from, Some(if front && !ready { COVERED } else { NOT_IN_FRONT }));
            if !ready { since = None; } else {
                // The hands of the user may still be on Alt+Tab or on the click that brought the game back.
                if now - *since.get_or_insert(now) >= SETTLE && self.take_up() { self.start += p.stage.clock() - from; return true; }
            }
            p.stage.rest(SLICE, false);
        }
    }
    fn free(&self, a: Act) -> bool { self.on_screen(a).is_some_and(|a| self.p.stage.free(a.x, a.y)) }
    fn take_up(&self) -> bool {
        let mut turning = false;
        for h in &self.hold {
            let mut a = *h;
            if !a.is_key() { match self.on_screen(Act { x: self.spot.x, y: self.spot.y, ..a }) { Some(s) => a = s, None => return false } }
            if !self.p.fingers.make(a, !a.is_key() && !turning) { return false; }
            turning |= !a.is_key() && a.code == RIGHT;
        }
        true
    }
}
