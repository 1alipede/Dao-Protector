//! Turns what the user does in the game into a macro. Nothing that belongs to another window gets in here.
use super::{stage::{Area, Gone, Heard, Stage}, track::{Act, Do, Track, RIGHT}};
use std::{collections::{HashMap, HashSet}, sync::{Arc, RwLock}};

/// Key combinations that belong to the app or to Windows, never to a macro. A combination is the number of its key and these bits, as in Windows Forms.
pub mod combos {
    use super::*;
    pub const SHIFT: u32 = 0x10000; pub const CONTROL: u32 = 0x20000; pub const ALT: u32 = 0x40000;
    pub const MODIFIERS: u32 = 0xFFFF_0000;
    /// Alt+Tab, Alt+Escape, Ctrl+Escape, Alt+F4, Alt+Space. They leave the game or close it.
    const WINDOWS: [u32; 5] = [ALT | 0x09, ALT | 0x1B, CONTROL | 0x1B, ALT | 0x73, ALT | 0x20];

    pub fn modifier(code: i32) -> u32 { match code { 0x1D | 0xE01D => CONTROL, 0x38 | 0xE038 => ALT, 0x2A | 0x36 => SHIFT, _ => 0 } }
    fn is(stage: &dyn Stage, k: u32, code: i32, vk: i32) -> bool {
        let k = (k & !MODIFIERS) as i32;
        if k == 0 { return false; }
        // Windows leaves out the flag of the arrows and their neighbors.
        let mut own = stage.place(k);
        if (0x21..=0x28).contains(&k) || k == 0x2D || k == 0x2E { own |= 0xE000; }
        k == vk || own == code
    }
    /// The combination that is complete now. Extra Ctrl, Alt and Shift do not save a key.
    pub fn hit(stage: &dyn Stage, own: &[u32], code: i32, vk: i32, mods: u32) -> Option<u32> { own.iter().chain(&WINDOWS).copied().find(|k| is(stage, *k, code, vk) && k & MODIFIERS & !mods == 0) }
    /// Ctrl, Alt and Shift as far as some combination needs them.
    pub fn mods(own: &[u32]) -> u32 { own.iter().chain(&WINDOWS).fold(0, |m, k| m | k & MODIFIERS) }
    /// The inputs without the main keys of all combinations. The hotkeys may have changed since the recording, and a file may come from somebody else.
    pub fn without(stage: &dyn Stage, acts: &[Act], own: &[u32]) -> Vec<Act> {
        // Sets, and each question only once: a file can hold the same key 120,000 times.
        let (mut left, mut mods, mut skip, mut asked) = (Vec::with_capacity(acts.len()), HashSet::new(), HashSet::new(), HashMap::new());
        for a in acts {
            if a.what == Do::Down {
                let m = mods.iter().fold(0, |m, c| m | modifier(*c));
                if *asked.entry((m, a.code)).or_insert_with(|| hit(stage, own, a.code, 0, m).is_some()) { skip.insert(a.code); continue; }
                if modifier(a.code) != 0 { mods.insert(a.code); }
            } else if a.what == Do::Up { if skip.remove(&a.code) { continue; } mods.remove(&a.code); }
            left.push(*a);
        }
        left
    }
}

/// Seconds. Moves: 100 a second are smooth, and the file stays small.
const EVERY: f64 = 0.0095; const SETTLE: f64 = 0.05; const TOO_OLD: f64 = 0.25;
/// The Windows keys. Their places on the keyboard have the same numbers.
const LWIN: i32 = 0x5B; const RWIN: i32 = 0x5C;

pub struct Recorder {
    stage: Arc<dyn Stage>, own: Arc<RwLock<Vec<u32>>>, track: Track, held: Vec<Act>,
    /// Keys that are down but do not count until they were let go: as Windows numbers them when they were down before, and by their place otherwise.
    before: HashSet<i32>, ignored: HashSet<i32>,
    gone: Gone, game: Area, front: bool, moved: bool, total: f64, since: f64, last_move: f64,
    dx: i32, dy: i32, pointer: (i32, i32), place: (i32, i32),
    inputs: i32, milliseconds: i32, saw_injected: bool, closed: bool,
}
impl Recorder {
    pub fn new(stage: Arc<dyn Stage>, own: Arc<RwLock<Vec<u32>>>) -> Self {
        Recorder { stage, own, track: Track::default(), held: vec![], before: HashSet::new(), ignored: HashSet::new(), gone: Gone::default(), game: Area::default(), front: false, moved: false, total: 0.0, since: 0.0, last_move: 0.0, dx: 0, dy: 0, pointer: (i32::MIN, 0), place: (0, 0), inputs: 0, milliseconds: 0, saw_injected: false, closed: false }
    }
    pub fn waiting(&self) -> bool { !self.front }
    pub fn inputs(&self) -> i32 { self.inputs }
    pub fn milliseconds(&self) -> i32 { self.milliseconds }
    /// A click or a key came from no real device while the game was in front.
    pub fn saw_injected(&self) -> bool { self.saw_injected }
    /// The game has no window any more.
    pub fn closed(&self) -> bool { self.closed }
    pub fn too_long(&self) -> bool { self.milliseconds >= Track::MAX_MS }
    pub fn too_many(&self) -> bool { self.track.acts.len() >= Track::MAX_ACTS }
    fn own(&self) -> Vec<u32> { self.own.read().unwrap_or_else(|e| e.into_inner()).clone() }

    // ---- which window is in front
    /// True while the game is in front. Notices the change by itself.
    fn look(&mut self, now: f64) -> bool {
        let game = self.stage.front();
        if let Some(b) = game { self.game = b; }
        match game {
            Some(b) if !self.front => {
                self.front = true; self.since = now; self.gone.back();
                if self.track.w == 0 { self.track.w = b.w.min(16384); self.track.h = b.h.min(16384); }
                // What is down now was pressed for the other window, for example Alt+Tab.
                self.ignored.clear(); self.before = self.stage.held().into_iter().collect();
                if self.see_pointer() { let a = self.placed(Act::new(Do::Move, 0)); self.add(a, now); }
            }
            None if self.front => { self.let_go(now); self.total += now - self.since; self.front = false; self.moved = false; self.dx = 0; self.dy = 0; }
            _ => {}
        }
        self.count(now);
        self.front
    }
    /// Where the pointer is now. False when that is another window, or the frame of this one.
    fn see_pointer(&mut self) -> bool {
        let Some(p) = self.stage.cursor() else { return false; };
        self.pointer = p; self.stage.free(p.0, p.1)
    }
    fn count(&mut self, now: f64) { self.milliseconds = Track::MAX_MS.min(((self.total + if self.front { now - self.since } else { 0.0 }) * 1000.0).round_ties_even() as i32); }

    pub fn tick(&mut self) {
        let now = self.stage.clock();
        if !self.look(now) { if self.gone.now(&*self.stage, now) { self.closed = true; } }
        else if now - self.last_move >= EVERY { self.moves(now); }
    }

    pub fn hear(&mut self, h: Heard) {
        if h.what == Do::Turn {
            if !self.front || h.injected { return; }
            self.dx = self.dx.saturating_add(h.x); self.dy = self.dy.saturating_add(h.y); self.moved = true;
            let t = self.stage.clock();
            if t - self.last_move >= EVERY { self.moves(t); }
            return;
        }
        let now = self.stage.clock();
        if !self.look(now) { return; }
        if h.injected { self.saw_injected = true; return; }
        // From before the window changed, or so late that nobody knows which window it was for.
        let stray = h.age > TOO_OLD || now - h.age < self.since + SETTLE;
        let a = Act::new(h.what, h.code);
        match h.what {
            Do::Down => if stray { self.ignored.insert(h.code); } else { self.key_down(h, now); },
            Do::Up => {
                self.before.remove(&h.vk); self.ignored.remove(&h.code);
                if self.holds(&a) { self.moves(now); self.release(a, now); }
            }
            Do::Press | Do::Wheel => {
                if stray || self.holds(&a) { return; }
                self.moves(now);
                if !self.see_pointer() { return; }
                let a = self.placed(a);
                self.add(a, now);
                if h.what == Do::Press { self.held.push(a); }
            }
            Do::Release => {
                if !self.holds(&a) { return; }
                self.moves(now); self.see_pointer();
                let a = self.placed(a); self.release(a, now);
            }
            Do::Move | Do::Turn => {}
        }
    }

    // ---- keys
    fn key_down(&mut self, h: Heard, now: f64) {
        let k = Act::new(Do::Down, h.code);
        if self.before.contains(&h.vk) || self.ignored.contains(&h.code) || self.holds(&k) { return; }       // Windows repeats a held key
        // Win+D and the like belong to Windows. Without the Windows key, which is never stored, a plain D would be left.
        let win = h.vk == LWIN || h.vk == RWIN;
        if win { self.take_back(combos::MODIFIERS, now); }
        if win || [LWIN, RWIN].iter().any(|w| self.ignored.contains(&(0xE000 | w)) || self.before.contains(w)) { self.ignored.insert(h.code); return; }
        let mut mods = self.held.iter().filter(|a| a.is_key()).map(|a| a.code).chain(self.ignored.iter().copied()).fold(0, |m, c| m | combos::modifier(c));
        for (vk, m) in [(0x10, combos::SHIFT), (0x11, combos::CONTROL), (0x12, combos::ALT)] { if self.before.contains(&vk) { mods |= m; } }
        if let Some(hit) = combos::hit(&*self.stage, &self.own(), h.code, h.vk, mods) { self.take_back(hit, now); self.ignored.insert(h.code); return; }
        if !Track::key_allowed(h.code) { return; }
        self.moves(now);
        self.add(k, now); self.held.push(k);
    }
    /// The Ctrl, Alt and Shift of a hotkey vanish from the recording. One that was used in the game since then stays, and is let go here.
    fn take_back(&mut self, mods: u32, now: f64) {
        for k in self.held.clone() {
            if !k.is_key() || combos::modifier(k.code) & mods == 0 { continue; }
            let Some(at) = self.track.acts.iter().rposition(|a| a.what == Do::Down && a.code == k.code) else { continue; };
            let used = self.track.acts[at + 1..].iter().any(|a| a.is_click() || a.what == Do::Down && combos::modifier(a.code) == 0);
            if used { self.release(Act::new(Do::Up, k.code), now); }
            else { self.track.acts.remove(at); self.inputs -= 1; self.held.retain(|h| !h.same(&k)); }
            self.ignored.insert(k.code);
        }
    }
    fn holds(&self, a: &Act) -> bool { self.held.iter().any(|h| h.same(a)) }

    // ---- the mouse
    /// Stores where the mouse went since the last time.
    fn moves(&mut self, now: f64) {
        if !self.moved || !self.look(now) { return; }
        let Some((x, y)) = self.stage.cursor() else { return; };
        let still = (x, y) == self.pointer; let turning = self.held.iter().any(|a| a.what == Do::Press && a.code == RIGHT);
        // Roblox holds the pointer in place while the camera turns. Then only the way of the mouse counts.
        if turning || still {
            if !turning && self.dx.saturating_abs().saturating_add(self.dy.saturating_abs()) < 3 { return; }       // a shaking hand
            if (self.dx != 0 || self.dy != 0) && (turning || self.stage.free(x, y)) { self.add(Act { what: Do::Turn, x: self.dx.clamp(-30000, 30000), y: self.dy.clamp(-30000, 30000), ..Act::default() }, now); }
        } else {
            self.pointer = (x, y);
            if self.held.iter().any(|a| a.what == Do::Press) || self.stage.free(x, y) { let a = self.placed(Act::new(Do::Move, 0)); self.add(a, now); }
        }
        self.dx = 0; self.dy = 0; self.moved = false; self.last_move = now;
    }
    /// The place of the pointer in a game of the size that it had at the start. A drag that leaves the game stays at its edge.
    fn placed(&mut self, mut a: Act) -> Act {
        a.x = scale(self.pointer.0.saturating_sub(self.game.x), self.game.w, self.track.w); a.y = scale(self.pointer.1.saturating_sub(self.game.y), self.game.h, self.track.h);
        self.place = (a.x, a.y); a
    }

    // ---- the list
    fn add(&mut self, mut a: Act, now: f64) {
        self.count(now); a.at = self.milliseconds;
        self.track.acts.push(a);
        if a.counts() { self.inputs += 1; }
    }
    fn release(&mut self, a: Act, now: f64) { self.held.retain(|h| !h.same(&a)); self.add(a, now); }
    fn let_go(&mut self, now: f64) {
        self.take_back(combos::mods(&self.own()), now);           // half of a hotkey, or of Alt+Tab
        for h in self.held.clone().into_iter().rev() {
            self.release(if h.is_key() { Act::new(Do::Up, h.code) } else { Act { what: Do::Release, code: h.code, x: self.place.0, y: self.place.1, at: 0 } }, now);
        }
    }

    /// The whole recording. Asks nothing of the game, so that it also works after an error. None when there is no input in it.
    pub fn finish(&mut self) -> Option<Track> {
        let now = self.stage.clock();
        if self.front { self.let_go(now); self.count(now); }
        self.track.length = Track::MIN_MS.max(self.milliseconds);
        (self.inputs > 0).then(|| std::mem::take(&mut self.track))
    }
}
/// The same place in a window of another size, and never outside of it.
pub fn scale(v: i32, from: i32, to: i32) -> i32 { (((v as f64 + 0.5) * to as f64 / from as f64).floor() as i32).min(to - 1).max(0) }
