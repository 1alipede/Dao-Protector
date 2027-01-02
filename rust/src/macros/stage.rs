//! What the macros need of the outside: the game's window, the clock, what really presses, and what hears the user. The tests put recording ones here, so that they never send real input.
use super::track::{Act, Do};
use std::{any::Any, sync::{Arc, OnceLock, RwLock}, thread::sleep, time::{Duration, Instant}};

#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)] pub struct Area { pub x: i32, pub y: i32, pub w: i32, pub h: i32 }

pub trait Stage: Send + Sync {
    /// Seconds, only going up.
    fn clock(&self) -> f64 { clock() }
    /// `exact`: to a fraction of a millisecond, which costs some processor time.
    fn rest(&self, seconds: f64, exact: bool) { rest(seconds, exact) }
    /// Kept as long as something plays (`exact`, called on the thread that plays) or records. What it changes in Windows ends with it, so that an idle app costs nothing.
    fn work(&self, exact: bool) -> Box<dyn Any + Send>;
    /// The inside of the game's window on the screen while it is in front, otherwise None.
    fn front(&self) -> Option<Area>;
    /// True while the game has a window at all.
    fn open(&self) -> bool;
    /// True when the game is in front and no other window covers it at this point of the screen.
    fn free(&self, x: i32, y: i32) -> bool;
    fn cursor(&self) -> Option<(i32, i32)>;
    /// The keys that are down at this moment, as Windows numbers them.
    fn held(&self) -> Vec<i32>;
    /// True while Windows counts this key or button as down.
    fn is_down(&self, a: &Act) -> bool;
    /// True while the window in front belongs to a program that runs as administrator. Windows says that it took a release then, but drops it.
    fn blocked(&self) -> bool;
    /// Sends one input. x and y are points of the screen here, or the way of a Turn. `there`: puts the pointer at x, y first, in one piece with the press, so that nothing can come between. False when Windows did not take it.
    fn send(&self, a: &Act, there: bool) -> bool;
    /// The place on the keyboard of a key that Windows numbers like this, as in `Act::code`, or 0.
    fn place(&self, vk: i32) -> i32;
}

pub fn clock() -> f64 { static START: OnceLock<Instant> = OnceLock::new(); START.get_or_init(Instant::now).elapsed().as_secs_f64() }
pub fn rest(seconds: f64, exact: bool) {
    if !exact { sleep(Duration::from_millis(((seconds * 1000.0) as u64).max(1))); return; }
    // A sleep is only right to 1-2 ms: the rest is waited out.
    let end = clock() + seconds;
    loop {
        let left = end - clock();
        if left <= 0.0 { return; }
        if left > 0.003 { sleep(Duration::from_millis(((left - 0.002) * 1000.0) as u64)); } else { for _ in 0..50 { std::hint::spin_loop(); } }
    }
}

pub type Visited = Arc<dyn Fn() -> bool + Send + Sync>;
/// A stage on which the game is not in front while Anti AFK visits it, whatever the screen shows.
pub struct Unvisited { pub inner: Arc<dyn Stage>, pub visited: Arc<RwLock<Visited>> }
impl Unvisited {
    fn visited(&self) -> bool { let f = self.visited.read().unwrap_or_else(|e| e.into_inner()).clone(); super::safely(|| f()).unwrap_or(false) }
}
impl Stage for Unvisited {
    fn front(&self) -> Option<Area> { self.inner.front().filter(|_| !self.visited()) }
    fn free(&self, x: i32, y: i32) -> bool { self.inner.free(x, y) && !self.visited() }
    fn clock(&self) -> f64 { self.inner.clock() }
    fn rest(&self, seconds: f64, exact: bool) { self.inner.rest(seconds, exact) }
    fn work(&self, exact: bool) -> Box<dyn Any + Send> { self.inner.work(exact) }
    fn open(&self) -> bool { self.inner.open() }
    fn cursor(&self) -> Option<(i32, i32)> { self.inner.cursor() }
    fn held(&self) -> Vec<i32> { self.inner.held() }
    fn is_down(&self, a: &Act) -> bool { self.inner.is_down(a) }
    fn blocked(&self) -> bool { self.inner.blocked() }
    fn send(&self, a: &Act, there: bool) -> bool { self.inner.send(a, there) }
    fn place(&self, vk: i32) -> i32 { self.inner.place(vk) }
}

/// One input of the user, as it came in.
#[derive(Clone, Copy, Debug, Default)]
pub struct Heard {
    /// Down, Up, Press, Release, Wheel, or Turn for any way that the mouse moved.
    pub what: Do,
    /// As in `Act`.
    pub code: i32,
    /// The number that Windows gives the key.
    pub vk: i32, pub x: i32, pub y: i32,
    /// A program sent it, not a keyboard or a mouse.
    pub injected: bool,
    /// How many seconds ago it happened.
    pub age: f64,
}

/// What a listener calls, all on its own thread. `tick`: about 100 times a second. It says whether the game is in front, and only then the listener listens at all.
pub struct Ears { pub heard: Box<dyn Fn(Heard) + Send>, pub tick: Box<dyn Fn() -> bool + Send>, pub failed: Box<dyn Fn() + Send> }
/// Hears the keyboard and the mouse, only between start and stop.
pub trait Listener: Send {
    /// False: there is no thread for it. Nothing is called on the thread that calls this.
    fn start(&mut self, ears: Ears) -> bool;
    /// Returns at once.
    fn stop(&mut self);
}

/// Tells when the game has been without a window for a second. Looking for one takes a while, so it looks only twice a second.
#[derive(Default)] pub struct Gone { next: f64, since: Option<f64> }
impl Gone {
    pub fn back(&mut self) { *self = Gone::default(); }
    pub fn now(&mut self, stage: &dyn Stage, now: f64) -> bool {
        if now < self.next { return false; }
        self.next = now + 0.5;
        if stage.open() { self.since = None; false } else { now - *self.since.get_or_insert(now) >= 1.0 }
    }
}
