#![allow(dead_code)] // The example and the tests each use a part of it.
//! Stands in for the watcher and the macros, with made-up numbers, for the tests and the example. Nothing here looks at a game, presses a key or sends anything.
use super::{contract::*, rules::{Time, View, MINUTE, SECOND}};
use std::sync::{Arc, Mutex, atomic::{AtomicI64, Ordering}};

/// The time that the tests have. 0: the real one of the PC.
#[derive(Clone, Default)] pub struct Hour(pub Arc<AtomicI64>);
impl Hour { pub fn now(&self) -> Time { self.0.load(Ordering::SeqCst) } pub fn set(&self, t: Time) { self.0.store(t, Ordering::SeqCst); } }

#[derive(Default)]
pub struct Eyes {
    pub on: bool, pub see: Option<State>, pub starts: u32, pub begun: i64, pub seconds: i64, pub tests: u32, pub finished: u32, pub breaks: u32, pub answer: String, pub awake: String, pub reports: String, pub link: String, pub ping: String, pub cards: String, pub next: Option<Time>, pub card: Option<Time>, pub rest: Option<Time>, pub rest_for: i64,
    pub pills: bool, pub pill_words: String, pub herbs: bool, pub herb_words: String, pub claim: bool, pub claim_words: String, pub daily: bool, pub week: Vec<Day>, pub wishes: PillWishes, pub lit: [Option<bool>; 4], pub left: Option<i64>, pub visit: bool,
}
/// Never looks at anything.
#[derive(Default)] pub struct Gaze { pub e: Mutex<Eyes>, pub hour: Hour }
impl Gaze { pub fn with<T>(&self, f: impl FnOnce(&mut Eyes) -> T) -> T { f(&mut self.e.lock().unwrap()) } pub fn look(&self, s: State) { self.with(|e| e.see = Some(s)); } }
impl Watcher for Gaze {
    fn on(&self) -> bool { self.with(|e| e.on) }
    fn set_on(&self, on: bool) { self.with(|e| { if on && !e.on { e.starts += 1; e.begun = e.seconds; } if on != e.on { e.see = None; } e.on = on; }) }
    fn now(&self) -> Option<State> { self.with(|e| e.see.clone()) } fn set_seconds(&self, n: i64) { self.with(|e| e.seconds = n) }
    fn set_link(&self, l: &str) { self.with(|e| e.link = l.into()) } fn set_ping(&self, l: &str) { self.with(|e| e.ping = l.into()) } fn set_cards(&self, l: &str) { self.with(|e| e.cards = l.into()) }
    fn keep_awake(&self, on: bool, m: i64) { self.with(|e| e.awake = format!("{on} {m}")) } fn next_click(&self) -> Option<Time> { self.with(|e| e.next.filter(|_| e.on)) }
    fn report(&self, on: bool, m: i64) { self.with(|e| e.reports = format!("{on} {m}")) } fn next_report(&self) -> Option<Time> { self.with(|e| e.card.filter(|_| e.on)) }
    fn pills(&self, on: bool) { self.with(|e| e.pills = on) } fn wish(&self, w: PillWishes) { self.with(|e| e.wishes = w) } fn pill_words(&self) -> String { self.with(|e| e.pill_words.clone()) }
    fn herbs(&self, on: bool) { self.with(|e| e.herbs = on) } fn herb_words(&self) -> String { self.with(|e| e.herb_words.clone()) }
    fn claim(&self, on: bool) { self.with(|e| e.claim = on) } fn claim_words(&self) -> String { self.with(|e| e.claim_words.clone()) }
    fn daily(&self, on: bool) { self.with(|e| e.daily = on) } fn days(&self) -> Vec<Day> { self.with(|e| e.week.clone()) }
    fn set_paused(&self, on: bool) { let now = self.hour.now(); self.with(|e| { if on { e.breaks += 1; e.rest = Some(now + e.rest_for * MINUTE); } else { e.rest = None; } }) }
    fn paused_until(&self) -> Option<Time> { let now = self.hour.now(); self.with(|e| e.rest.filter(|r| e.on && *r > now)) } fn set_pause_for(&self, m: i64) { self.with(|e| e.rest_for = m) }
    fn boosts(&self) -> [Option<bool>; 4] { self.with(|e| e.lit) } fn pill_left(&self) -> Option<i64> { self.with(|e| e.left) } fn visiting(&self) -> bool { self.with(|e| e.visit) }
    fn test(&self) -> String { self.with(|e| { e.tests += 1; e.answer.clone() }) } fn finish(&self) { self.with(|e| { e.finished += 1; e.on = false; }) }
}

#[derive(Default)] pub struct Tapes { pub see: MacroStatus, pub kept: Vec<MacroInfo>, /** What it was asked for, in order. */ pub asked: Vec<String>, /** Refuses the next thing. */ pub no: Option<String>, /** What the recording left out, in words. */ pub left: String, pub finished: u32, pub own: Vec<u32> }
/// Never listens to a key and never presses one.
#[derive(Default)] pub struct Echo { pub m: Mutex<Tapes>, pub visited: Mutex<Option<Box<dyn Fn() -> bool + Send + Sync>>> }
fn info(name: &str, milliseconds: i32, inputs: i32) -> MacroInfo { MacroInfo { name: name.into(), milliseconds, inputs } }
impl Echo {
    pub fn with<T>(&self, f: impl FnOnce(&mut Tapes) -> T) -> T { f(&mut self.m.lock().unwrap()) }
    pub fn add(&self, names: &[&str]) { self.with(|m| for n in names { let k = m.kept.len() as i32; m.kept.push(info(n, 24000 + 9000 * k, 57 + 31 * k)); }) }
    /// What it was asked since the last time.
    pub fn asked(&self) -> String { self.with(|m| std::mem::take(&mut m.asked).join(", ")) }
    fn ask(m: &mut Tapes, what: String) -> Option<String> { if m.no.is_some() { return m.no.clone(); } m.asked.push(what); None }
    /// It ends, by the user or by itself. A recording with inputs is kept.
    pub fn end(&self, why: &str) {
        self.with(|m| {
            let s = m.see.clone(); let mut name = s.name.clone(); if s.mode == MacroMode::Recording && s.inputs > 0 { let n = (1..).find(|n| !m.kept.iter().any(|k| k.name == format!("Macro {n}"))).unwrap(); name = format!("Macro {n}"); m.kept.push(info(&name, s.milliseconds, s.inputs)); }
            let text = if s.mode == MacroMode::Playing { "Stopped.".into() } else { (if name.is_empty() { "Nothing was recorded.".into() } else { format!("Saved as {name}.") }) + &m.left }; m.see = MacroStatus { stopped_why: why.into(), name, missed: !m.left.is_empty(), text, ..Default::default() };
        })
    }
}
pub fn tape(milliseconds: i32, inputs: i32, waiting: bool) -> MacroStatus { MacroStatus { mode: MacroMode::Recording, milliseconds, inputs, waiting, ..Default::default() } }
pub fn turn(round: i32, rounds: i32, milliseconds: i32, waiting: bool) -> MacroStatus { MacroStatus { mode: MacroMode::Playing, name: "Farm Loop".into(), round, rounds, milliseconds, length: 24000, inputs: 57, waiting, ..Default::default() } }
impl Macros for Echo {
    fn now(&self) -> MacroStatus { self.with(|m| m.see.clone()) } fn all(&self) -> Vec<MacroInfo> { self.with(|m| { let mut k = m.kept.clone(); k.sort_by_key(|i| i.name.to_lowercase()); k }) }
    fn set_own(&self, k: &[u32]) { self.with(|m| m.own = k.to_vec()) } fn set_visited(&self, f: Box<dyn Fn() -> bool + Send + Sync>) { *self.visited.lock().unwrap() = Some(f); }
    fn record(&self) -> Option<String> { self.with(|m| { let no = Self::ask(m, "record".into()); if no.is_none() { m.see = tape(0, 0, true); } no }) }
    fn play(&self, name: &str, rounds: i32, speed: f64) -> Option<String> { self.with(|m| { let no = Self::ask(m, format!("play {name} {rounds} {speed}")); let i = m.kept.iter().find(|k| k.name == name).unwrap().clone(); if no.is_none() { m.see = MacroStatus { name: name.into(), length: i.milliseconds, inputs: i.inputs, ..turn(1, rounds, 0, true) }; } no }) }
    fn stop(&self) { if self.now().mode == MacroMode::Idle { return; } self.with(|m| m.asked.push("stop".into())); self.end(""); }
    fn rename(&self, from: &str, to: &str) -> Option<String> { self.with(|m| { let no = Self::ask(m, format!("rename {from} to {to}")); if no.is_none() { let i = m.kept.iter_mut().find(|k| k.name == from).unwrap(); i.name = to.replace('?', ""); } no }) }
    fn delete(&self, name: &str) -> Option<String> { self.with(|m| { let no = Self::ask(m, format!("delete {name}")); if no.is_none() { m.kept.retain(|k| k.name != name); } no }) }
    fn finish(&self) { self.stop(); self.with(|m| m.finished += 1) }
}

/// A look that shows nothing special.
pub fn state(now: Time) -> State { State { text: String::new(), gain: None, kind: None, good: true, alerted: false, seen: false, view: View::NoGain, last_gain: now, alerts: 0, next_click: None, click_fails: false, paused: false } }
/// A look with this gain, such as "+12.6Sx Physique". `ago`: seconds since then.
pub fn gain(now: Time, what: &str, ago: i64) -> State { State { text: if ago == 0 { format!("Cultivating: {what}") } else { format!("No gain seen for {ago} seconds.") }, gain: Some(what.into()), kind: Some(if what.ends_with("Physique") { "Physique" } else { "Qi" }), seen: ago == 0, view: if ago == 0 { View::Gain } else { View::NoGain }, ..state(now - ago * SECOND) } }
/// Seven days with made-up numbers. The last one is today.
pub fn days(today: i64) -> Vec<Day> {
    let (body, qi) = ([0.0, 3.2, 8.5, 11.2, 0.0, 6.4, 5.2], [2.1, 1.0, 0.0, 0.5, 0.0, 4.0, 1.05]);
    (0..7).map(|n| Day { date: today + n as i64 - 6, physique_seconds: body[n] * 3600.0, qi_seconds: qi[n] * 3600.0, pills: n as u32, stops: 6 - n as u32, physique_gained: (body[n] > 0.0).then_some(1.3e27 * n as f64), qi_gained: Some(4e26), ..Default::default() }).collect()
}
