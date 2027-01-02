//! The window without a window of Windows: where its parts stand, the keyboard, and when it may sleep. In each theme and at each scale.
use super::*;
use crate::{contract, rules::{self, SECOND}, win::gfx, window::settings::{Settings, tests::{place, PRETEND}}};
use std::{cell::Cell, sync::Arc};
#[path = "../../examples/pretend/mod.rs"] mod pretend;
use pretend::{gain, turn, Echo, Gaze, Hour};

const DAY: Time = 20_458 * contract::DAY + 12 * 3600 * SECOND;
struct Bench { w: Win, g: Arc<Gaze>, m: Arc<Echo>, t: Rc<Cell<f64>> }
impl Bench {
    fn open(name: &str, theme: usize, k: f32, lines: &str) -> Bench {
        gfx::start().unwrap(); let file = place(name); std::fs::write(&file, format!("theme {}\r\n{lines}", crate::window::settings::THEMES[theme].to_lowercase())).unwrap(); let hour = Hour::default(); let (g, m, t) = (Arc::new(Gaze { hour: hour.clone(), ..Default::default() }), Arc::new(Echo::default()), Rc::new(Cell::new(100.0))); let t2 = t.clone();
        let b = Brain::new(g.clone(), m.clone(), Settings::load(&file, PRETEND)); let mut w = Win::new(b, Box::new(move || { let now = DAY + (t2.get() * 1000.0) as i64; hour.set(now); (t2.get(), now) }), Some(k)); w.active = true; w.refresh(); Bench { w, g, m, t }
    }
    fn after(&mut self, s: f64) { self.t.set(self.t.get() + s); self.w.refresh(); while self.w.gliding() { self.t.set(self.t.get() + 0.05); self.w.glide(); } self.w.refresh(); }
    fn gain(&mut self) { let now = DAY + (self.t.get() * 1000.0) as i64; self.g.look(gain(now, "+12.6Sx Physique", 0)); self.after(0.0); }
    /// Everything is inside of the window, and no part touches another one. The signs "i" may lie on the part they belong to.
    fn tidy(&self, where_: &str) {
        let all = self.w.shown(); assert!(!all.is_empty()); let whole = self.w.back.rect(); for (n, (id, r)) in all.iter().enumerate() {
            assert!(r.w > 0 && r.h > 0 && r.within(whole) == *r, "{where_}: {id:?} is outside: {r:?}"); for (other, q) in &all[n + 1..] { if matches!(id, Info(_)) != matches!(other, Info(_)) || matches!((id, other), (Shelf, Title) | (Title, Shelf)) { continue; } let c = r.within(*q); assert!(c.w < 1 || c.h < 1, "{where_}: {id:?} {r:?} touches {other:?} {q:?}"); }
        }
    }
}
#[test] fn parts() {
    for theme in 0..6 { for k in [1.0, 1.5, 2.0] {
        let mut a = Bench::open("parts", theme, k, ""); let at = |s: &str| format!("theme {theme}, {k}, {s}"); let p = |n: f32| gfx::round(n * k); assert_eq!((a.w.back.w, a.w.back.h), (p(440.0), p(738.0))); a.m.add(&["Farm Loop", "Boss Rotation"]);
        let modes: Vec<Id> = a.w.shown().iter().map(|s| s.0).filter(|i| matches!(i, Mode(_))).collect(); assert_eq!(modes, [Mode(0), Mode(2)], "two modes, no alchemy");
        for s in [Switch::Feed, Switch::Wish(2)] { a.w.click(sw(s)); } for page in [Page::Watching, Page::Feeding, Page::Messages, Page::Sums, Page::Discord] { a.w.click(tab(page)); a.after(1.0); assert_eq!(a.w.b.page(), page); a.tidy(&at(&format!("{page:?}"))); }
        a.w.click(Mode(2)); for page in [Page::Replay, Page::Shelf] { a.w.click(tab(page)); a.after(1.0); a.tidy(&at(&format!("{page:?}"))); } a.w.click(Rename); a.after(1.0); assert!(a.w.bounds(Title).is_some()); a.tidy(&at("a new name")); a.w.click(Gear); a.after(1.0); a.tidy(&at("settings"));
        a.w.click(Hints); for n in 0..3 { a.w.click(Topic(n)); a.after(1.0); } a.w.click(Shape); a.after(1.0); assert!(a.w.b.mini); assert_eq!((a.w.back.w, a.w.back.h), (p(340.0), p(56.0)), "the small bar"); a.tidy(&at("small")); a.w.click(Wheel); a.after(1.0); assert_eq!(a.w.b.mode, CULTIVATE, "its ring goes to the other mode"); a.tidy(&at("small"));
        a.w.click(Shape); a.after(1.0); assert_eq!(a.w.back.h, p(738.0), "large again");
    } }
}
/// The longest words that a switch can show stand beside its name.
#[test] fn room() {
    for theme in 0..6 { let mut a = Bench::open("room", theme, 1.0, ""); a.w.click(tab(Page::Feeding)); a.after(1.0); assert!(a.w.room_in(sw(Switch::Feed), "NO SERVER 2X") > 0.0, "{theme}"); a.w.click(tab(Page::Messages)); a.after(1.0); for (s, words) in [(Switch::Claim, "NEXT IN 23:59"), (Switch::Herbs, "READY IN 7:11"), (Switch::Stats, "NEXT 119:59")] { assert!(a.w.bounds(sw(s)).is_some()); assert!(a.w.room_in(sw(s), words) > 0.0, "theme {theme}: {words}"); } }
}
#[test] fn tab_key() {
    let mut a = Bench::open("tab", 0, 1.0, ""); let all = a.w.stops(); assert!(all.len() > 8); a.w.focus = None; let mut seen = vec![]; for _ in 0..all.len() { a.w.key(keys::TAB, false); seen.push(a.w.focus.unwrap()); } assert_eq!(seen, all, "forward through every part"); a.w.key(keys::TAB, false); assert_eq!(a.w.focus, Some(all[0]), "and around");
    a.w.key(keys::TAB | keys::SHIFT, false); assert_eq!(a.w.focus, all.last().copied(), "and back"); a.w.focus = Some(SECONDS); let was = a.w.b.said(Number::Seconds); a.w.key(keys::DOWN - 1, false); assert_ne!(a.w.b.said(Number::Seconds), was, "the arrows move a slider");
}
/// Every sign belongs to a part that is there, and explains it.
#[test] fn signs() {
    let mut a = Bench::open("signs", 0, 1.0, ""); let mut seen = std::collections::BTreeSet::new(); let mut look = |a: &Bench| for (id, _) in a.w.shown() { if let Info(n) = id { let (own, name, text) = INFOS[n]; assert!(a.w.bounds(own).is_some() && !name.is_empty() && text.len() > 20, "{name}"); seen.insert(n); } };
    a.w.click(sw(Switch::Feed)); a.w.click(sw(Switch::Wish(2))); for page in [Page::Watching, Page::Feeding, Page::Messages, Page::Sums, Page::Discord] { a.w.click(tab(page)); a.after(1.0); look(&a); } a.w.click(Mode(2)); a.w.click(tab(Page::Replay)); a.after(1.0); look(&a); a.w.click(Gear); a.after(1.0); look(&a); assert_eq!(seen.len(), INFOS.len(), "each one can be found");
}
/// Nothing runs while nothing changes.
#[test] fn sleeps() {
    for theme in 0..6 {
        let mut a = Bench::open("sleeps", theme, 1.0, ""); a.after(3.0); assert_eq!(a.w.sleep(), None, "theme {theme}: idle, no timer"); a.w.click(Start); a.gain(); a.after(0.1); assert!(a.w.sleep().is_some_and(|m| m >= 30), "theme {theme}: never quicker than the original");
        // Performance Mode: once a second for the clock, and no pictures of something that moves.
        a.w.click(Gear); a.w.click(CALM); a.w.click(Back); for _ in 0..5 { a.gain(); a.after(1.0); } assert_eq!(a.w.moves, 0, "theme {theme}"); for _ in 0..30 { a.after(1.0); assert_eq!(a.w.moves, 0); let ms = a.w.sleep().unwrap(); assert!((20..=1020).contains(&ms)); } assert!(!a.w.gliding());
        // Nobody can see it: the same, without Performance Mode.
        let mut a = Bench::open("sleeps", theme, 1.0, ""); a.w.click(Start); a.gain(); a.after(0.1); a.w.seen = (false, false); a.w.active = false; a.w.moves = a.w.pace(); assert_eq!(a.w.pace(), 0, "theme {theme}: no pictures while covered"); assert!(a.w.sleep().unwrap() >= 20);
        let mut a = Bench::open("sleeps", theme, 1.0, "mode macro"); a.m.add(&["Farm Loop"]); a.after(1.0); a.w.click(Start); a.m.with(|m| m.see = turn(3, 10, 9000, false)); a.after(2.0); let front = a.w.pace(); a.w.active = false; assert!(front > 0 && a.w.pace() >= front * 2, "theme {theme}: slower while it is not in front");
    }
}
/// In Blade two facts stand on the stage. They have to stay there when the next picture is drawn.
#[test] fn facts_stay() {
    for theme in 0..6 { let mut a = Bench::open("facts", theme, 1.0, ""); a.w.click(Start); a.gain(); a.after(2.0); for n in 0..3 { let r = a.w.area_of(look().b().facts[n].area); let lit = |w: &Win| { let p = Pic::new(r.w, r.h); p.copy(&w.back, 0, 0, r); p.dots(|d| d.iter().filter(|c| Color(0xff000000 | **c).brightness() > 0.5).count()) }; assert!(lit(&a.w) > 8, "theme {theme}, {n}"); for _ in 0..3 { a.t.set(a.t.get() + 0.05); a.w.frame(); } assert!(lit(&a.w) > 8, "theme {theme}, {n}: after some pictures"); } }
}
/// A drawing is smooth when it is asked to be. The GDI+ of Wine does not show it, so only the setting can be checked there.
#[test] fn smooth() { gfx::start().unwrap(); let p = Pic::new(4, 4); let g = p.graphics(); g.smooth(); assert!(g.is_smooth()); g.sharp(); assert!(!g.is_smooth()); }
