//! The macro part: starts and stops the recording and the playing, and tells the window about it. Knows no Windows, so it is tested anywhere. The Windows side is in win/macros.rs.
pub mod performer;
pub mod recorder;
pub mod shelf;
pub mod stage;
#[cfg(test)] mod tests;
pub mod track;
use crate::contract::{MacroInfo, MacroMode, MacroStatus, Macros};
use performer::Performer;
use recorder::{combos, Recorder};
use shelf::{same, Shelf, Ways};
use stage::{Ears, Listener, Stage, Unvisited, Visited};
use std::{any::Any, cell::Cell, panic::{catch_unwind, AssertUnwindSafe}, path::PathBuf, sync::{mpsc, Arc, Mutex, MutexGuard, Once, RwLock, Weak}, thread, time::Duration};
use track::Track;

const OPEN_FIRST: &str = "Open Roblox first."; const BROKEN: &str = "Something went wrong, so the recording stopped.";
const DEAF: &str = "Windows did not let the app listen to the keyboard and the mouse.";

/// An error in another thread is no reason to hold a key forever, so a lock goes on to work after one.
pub(crate) fn lock<T>(m: &Mutex<T>) -> MutexGuard<'_, T> { m.lock().unwrap_or_else(|e| e.into_inner()) }
thread_local! { static SAFE: Cell<u32> = const { Cell::new(0) }; }
/// None after an error (a panic) in it. The caller deals with it.
pub(crate) fn safely<T>(f: impl FnOnce() -> T) -> Option<T> {
    SAFE.set(SAFE.get() + 1);
    let r = catch_unwind(AssertUnwindSafe(f)).ok();
    SAFE.set(SAFE.get() - 1); r
}

pub type NewListener = Box<dyn Fn() -> Box<dyn Listener> + Send + Sync>;
struct Tape { id: u64, recorder: Recorder, listener: Box<dyn Listener>, _work: Box<dyn Any + Send> }
#[derive(Default)]
struct Core {
    tape: Option<Tape>, performer: Option<(u64, Arc<Performer>)>, last_id: u64,
    /// A recording that could not be saved so far, and whether it missed something.
    unsaved: Option<Track>, missed: bool,
    disposed: bool,
}
struct Inner {
    stage: Arc<dyn Stage>, new_listener: NewListener, shelf: Arc<Shelf>, own: Arc<RwLock<Vec<u32>>>, visited: Arc<RwLock<Visited>>,
    /// Always taken before `now`. Whoever only reads `now` never waits for it.
    gate: Mutex<Core>, now: Mutex<MacroStatus>,
}
pub struct Macro { inner: Arc<Inner> }

impl Macro {
    pub fn with(stage: Arc<dyn Stage>, new_listener: NewListener, ways: Arc<dyn Ways>, folder: PathBuf) -> Macro {
        let visited: Arc<RwLock<Visited>> = Arc::new(RwLock::new(Arc::new(|| false)));
        Macro { inner: Arc::new(Inner {
            stage: Arc::new(Unvisited { inner: stage, visited: visited.clone() }), new_listener, shelf: Shelf::new(folder, ways), own: Arc::default(), visited,
            gate: Mutex::default(), now: Mutex::new(MacroStatus { text: "Ready.".into(), ..MacroStatus::default() }),
        }) }
    }
    /// When the app crashes, everything is let go before it ends, whoever owns this. An error that the macros deal with themselves is no crash.
    pub fn stop_on_crash(&self) {
        static LIVE: Mutex<Vec<Weak<Inner>>> = Mutex::new(vec![]); static HOOK: Once = Once::new();
        { let mut all = lock(&LIVE); all.retain(|w| w.strong_count() > 0); all.push(Arc::downgrade(&self.inner)); }
        HOOK.call_once(|| {
            let before = std::panic::take_hook();
            std::panic::set_hook(Box::new(move |info| {
                if SAFE.get() == 0 {
                    for m in lock(&LIVE).iter().filter_map(Weak::upgrade).collect::<Vec<_>>() {
                        // On a thread of its own, and not for long: the one that crashes may hold a lock that this needs.
                        let (done, wait) = mpsc::channel();
                        if thread::Builder::new().spawn(move || { safely(|| m.stop()); let _ = done.send(()); }).is_ok() { let _ = wait.recv_timeout(Duration::from_secs(1)); }
                    }
                }
                before(info);
            }));
        });
    }
}
impl Drop for Macro { fn drop(&mut self) { self.finish(); } }

impl Inner {
    fn now(&self) -> MacroStatus { lock(&self.now).clone() }
    fn set(&self, s: MacroStatus) { *lock(&self.now) = s; }

    /// None, or why nothing can start now.
    fn busy(&self, c: &Core) -> Option<&'static str> {
        if c.disposed { Some("The app is closing.") } else if c.tape.is_some() { Some("Stop the recording first.") } else if c.performer.is_some() { Some("Stop the macro first.") } else if self.stage.open() { None } else { Some(OPEN_FIRST) }
    }

    // ---- recording
    fn record(self: &Arc<Self>) -> Option<String> {
        let mut c = lock(&self.gate);
        if let Some(why) = self.busy(&c) { return Some(why.into()); }
        if c.unsaved.is_some() { if let Some(why) = self.keep(&mut c, "") { return Some(why); } }
        if let Some(why) = self.shelf.ready() { return Some(why); }
        c.last_id += 1; let id = c.last_id;
        let mut listener = (self.new_listener)();
        let (a, b, f) = (self.clone(), self.clone(), self.clone());
        let started = listener.start(Ears {
            heard: Box::new(move |h| { a.during(id, |r| r.hear(h)); }),
            tick: Box::new(move || b.during(id, |r| { r.tick(); b.show(r); !r.waiting() }).unwrap_or(false)),
            failed: Box::new(move || { let mut c = lock(&f.gate); if c.tape.as_ref().is_some_and(|t| t.id == id) { f.save(&mut c, DEAF); } }),
        });
        if !started { return Some(DEAF.into()); }
        c.tape = Some(Tape { id, recorder: Recorder::new(self.stage.clone(), self.own.clone()), listener, _work: self.stage.work(false) });
        self.set(MacroStatus { mode: MacroMode::Recording, waiting: true, text: "Recording starts when Roblox is in front.".into(), ..MacroStatus::default() });
        None
    }
    /// On the thread of the listener. An old one that is still ending is ignored.
    fn during<T>(&self, id: u64, what: impl FnOnce(&mut Recorder) -> T) -> Option<T> {
        let mut c = lock(&self.gate);
        let r = &mut c.tape.as_mut().filter(|t| t.id == id)?.recorder;
        let Some(done) = safely(|| what(r)) else { self.save(&mut c, BROKEN); return None; };
        if r.closed() { self.save(&mut c, "Roblox was closed, so the recording stopped."); }
        else if r.too_long() { self.save(&mut c, "The recording stopped at 30 minutes, the most that one macro can have."); }
        else if r.too_many() { self.save(&mut c, "The recording stopped, because one macro cannot have more inputs."); }
        Some(done)
    }
    fn show(&self, r: &Recorder) {
        let n = r.inputs();
        self.set(MacroStatus {
            mode: MacroMode::Recording, waiting: r.waiting(), milliseconds: r.milliseconds(), length: r.milliseconds(), inputs: n, missed: r.saw_injected(),
            text: if r.waiting() { "Waiting until Roblox is in front.".into() } else { format!("Recording. {n} input{}.", if n == 1 { "" } else { "s" }) }, ..MacroStatus::default()
        });
    }
    /// Ends the recording and saves it. `why`: when it stops by itself.
    fn save(&self, c: &mut Core, mut why: &str) {
        let Some(mut t) = c.tape.take() else { return; };
        t.listener.stop(); c.missed = t.recorder.saw_injected();
        match safely(|| t.recorder.finish()) { Some(track) => c.unsaved = track, None => why = BROKEN }
        if c.unsaved.is_some() { self.keep(c, why); return; }
        self.set(MacroStatus { text: if c.missed { "Nothing was recorded. Input from another program or a touchpad does not count." } else { "Nothing was recorded." }.into(), stopped_why: why.into(), missed: c.missed, ..MacroStatus::default() });
    }
    /// Saves the recording that is not saved yet. When that fails, it stays for the next try. None, or why not.
    fn keep(&self, c: &mut Core, why: &str) -> Option<String> {
        let t = c.unsaved.as_ref()?;
        let s = MacroStatus { inputs: t.inputs(), milliseconds: t.length, length: t.length, missed: c.missed, ..MacroStatus::default() };
        match self.shelf.save(t) {
            Ok(name) => {
                c.unsaved = None;
                self.set(MacroStatus { text: format!("Saved as {name}.{}", if c.missed { " Clicks of a touchpad or of another program were not recorded." } else { "" }), name, stopped_why: why.into(), ..s });
                None
            }
            Err(failed) => { self.set(MacroStatus { text: failed.clone(), stopped_why: failed.clone(), ..s }); Some(failed) }
        }
    }

    // ---- playing
    fn play(self: &Arc<Self>, name: &str, rounds: i32, speed: f64) -> Option<String> {
        let mut c = lock(&self.gate);
        let why = self.busy(&c);
        if let Some(why) = why.filter(|w| *w != OPEN_FIRST) { return Some(why.into()); }
        if !(0.5..=3.0).contains(&speed) { return Some("The speed can be 0.5 to 3.".into()); }
        if rounds < 0 { return Some("Choose 1 round or more, or 0 to play until you stop it.".into()); }
        let (t, real) = match self.shelf.load(name) { Ok(t) => t, Err(why) => return Some(why) };
        if let Some(why) = why { return Some(why.into()); }
        c.last_id += 1; let id = c.last_id;
        let base = MacroStatus { name: real, rounds, length: t.length, inputs: t.inputs(), ..MacroStatus::default() };
        let (s, me) = (base.clone(), Arc::downgrade(self));
        let status = move |round: i32, ms: i32, waits: Option<&str>| MacroStatus {
            mode: MacroMode::Playing, round, milliseconds: ms, waiting: waits.is_some(),
            text: match (waits, rounds) { (Some(w), _) => w.into(), (_, 1) => "Playing.".into(), (_, 0) => format!("Playing round {round}."), _ => format!("Playing round {round} of {rounds}.") }, ..s.clone()
        };
        let first = status(1, 0, None);
        let tell = Box::new(move |round: i32, ms: i32, waits: Option<&str>| {
            let Some(me) = me.upgrade() else { return; };
            let c = lock(&me.gate);
            if c.performer.as_ref().is_some_and(|p| p.0 == id) { me.set(status(round, ms, waits)); }
        });
        let own = self.own.read().unwrap_or_else(|e| e.into_inner()).clone();
        let p = Arc::new(Performer::new(self.stage.clone(), &t, combos::without(&*self.stage, &t.acts, &own), rounds, speed, tell));
        let (me, q) = (self.clone(), p.clone());
        let work = move || {
            let why = { let _work = me.stage.work(true); q.run() };
            {
                let mut c = lock(&me.gate);
                if c.performer.as_ref().is_some_and(|p| p.0 == id) {
                    c.performer = None;
                    let round = me.now().round;
                    me.set(MacroStatus { round, text: if !why.is_empty() { "Stopped.".into() } else if rounds == 1 { "Finished.".into() } else { format!("Finished. {rounds} rounds played.") }, stopped_why: why.into(), ..base });
                }
            }
            q.finish();
        };
        if thread::Builder::new().name("Macro".into()).spawn(work).is_err() { return Some("Windows did not let the app start the macro.".into()); }
        c.performer = Some((id, p)); self.set(first);
        None
    }

    fn stop(&self) {
        let mut c = lock(&self.gate);
        if c.tape.is_some() { self.save(&mut c, ""); } else if c.performer.is_none() && c.unsaved.is_some() { self.keep(&mut c, ""); }
        let Some((_, p)) = c.performer.take() else { return; };
        p.stop();
        let s = self.now();
        self.set(MacroStatus { name: s.name, rounds: s.rounds, round: s.round, length: s.length, inputs: s.inputs, text: "Stopped.".into(), ..MacroStatus::default() });
    }

    // ---- the saved ones
    fn in_use(&self, c: &Core, name: &str) -> Option<String> { (c.performer.is_some() && same(&self.now().name, name)).then(|| "Stop the macro first.".into()) }
    fn rename(&self, from: &str, to: &str) -> Option<String> {
        let c = lock(&self.gate);
        if let Some(why) = self.in_use(&c, from) { return Some(why); }
        match self.shelf.rename(from, to) { Ok(real) => { self.renamed(from, &real); None } Err(why) => Some(why) }
    }
    fn delete(&self, name: &str) -> Option<String> {
        if let Some(why) = self.in_use(&lock(&self.gate), name) { return Some(why); }
        // Windows may ask the user something here, and a macro that plays must not wait for that.
        if let Some(why) = self.shelf.delete(name) { return Some(why); }
        let _c = lock(&self.gate); self.renamed(name, ""); None
    }
    /// The status goes on to name a macro that exists.
    fn renamed(&self, from: &str, to: &str) {
        let s = self.now();
        if s.mode != MacroMode::Idle || !same(&s.name, from) { return; }
        self.set(MacroStatus { name: to.into(), text: if to.is_empty() { "Deleted.".into() } else { format!("Renamed to {to}.") }, waiting: false, ..s });
    }
    fn finish(&self) {
        self.stop();
        let mut c = lock(&self.gate);
        if c.disposed { return; }
        c.disposed = true;
        if c.unsaved.is_some() { self.keep(&mut c, ""); }
    }
}

impl Macros for Macro {
    fn now(&self) -> MacroStatus { self.inner.now() }
    fn all(&self) -> Vec<MacroInfo> { self.inner.shelf.all() }
    /// With Ctrl, Alt and Shift as in Windows Forms: see `recorder::combos`.
    fn set_own(&self, keys: &[u32]) { *self.inner.own.write().unwrap_or_else(|e| e.into_inner()) = keys.to_vec(); }
    fn set_visited(&self, f: Box<dyn Fn() -> bool + Send + Sync>) { *self.inner.visited.write().unwrap_or_else(|e| e.into_inner()) = f.into(); }
    fn record(&self) -> Option<String> { self.inner.record() }
    fn play(&self, name: &str, rounds: i32, speed: f64) -> Option<String> { self.inner.play(name, rounds, speed) }
    fn stop(&self) { self.inner.stop() }
    fn rename(&self, from: &str, to: &str) -> Option<String> { self.inner.rename(from, to) }
    fn delete(&self, name: &str) -> Option<String> { self.inner.delete(name) }
    fn finish(&self) { self.inner.finish() }
}
