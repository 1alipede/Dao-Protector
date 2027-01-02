//! The rules: what is taken, when a visit comes and what the messages say. And the ways in the pretend games.
use super::{pretend::*, *};
use crate::contract::{Day, PillWishes};
use serde_free::*;

const S: Span = SECOND; const M: Span = MINUTE;
fn plain(_: Time) -> Span { 0 }
fn minutes(n: f64) -> Span { of_seconds(n * 60.0) }
fn pill(times: f64, adds: f64, count: i32) -> PillRow { PillRow::new("Qi", times, minutes(adds), count) }
fn weak(times: f64, adds: f64, count: i32) -> PillRow { PillRow { lower: true, ..pill(times, adds, count) } }
fn on(times: f64, left: f64) -> Running { runs(times, left, false) }
fn wish(f: impl FnOnce(&mut PillWishes)) -> PillWishes { let mut w = PillWishes::default(); f(&mut w); w }
/// "3:39:45"
fn hms(t: Span) -> String { format!("{}:{:02}:{:02}", t / HOUR, t / M % 60, t / S % 60) }
/// Numbers that look random and are the same each time.
struct Dice(u64);
impl Dice { fn next(&mut self, n: usize) -> usize { self.0 = self.0.wrapping_mul(6364136223846793005).wrapping_add(1442695040888963407); (self.0 >> 33) as usize % n } fn part(&mut self) -> f64 { self.next(1_000_000) as f64 / 1e6 } }

/// A small reader of JSON, to see that the cards are whole.
mod serde_free {
    #[derive(Clone, PartialEq, Debug)] pub enum Json { Text(String), Other(String), List(Vec<Json>), Map(Vec<(String, Json)>) }
    impl Json {
        pub fn get(&self, name: &str) -> &Json { let Json::Map(m) = self else { panic!("no map: {self:?}") }; &m.iter().find(|p| p.0 == name).unwrap_or_else(|| panic!("no {name}")).1 }
        pub fn has(&self, name: &str) -> bool { matches!(self, Json::Map(m) if m.iter().any(|p| p.0 == name)) }
        pub fn list(&self) -> &[Json] { let Json::List(l) = self else { panic!("no list: {self:?}") }; l }
        pub fn text(&self) -> &str { let Json::Text(t) = self else { panic!("no text: {self:?}") }; t }
    }
    pub fn json(s: &str) -> Json { let c: Vec<char> = s.chars().collect(); let mut at = 0; let v = value(&c, &mut at); assert_eq!(at, c.len(), "something after the end: {s}"); v }
    fn value(c: &[char], at: &mut usize) -> Json {
        match c[*at] {
            '{' => { let mut m = vec![]; *at += 1; while c[*at] != '}' { if c[*at] == ',' { *at += 1; } let Json::Text(k) = value(c, at) else { panic!("a name") }; assert_eq!(c[*at], ':'); *at += 1; m.push((k, value(c, at))); } *at += 1; Json::Map(m) }
            '[' => { let mut l = vec![]; *at += 1; while c[*at] != ']' { if c[*at] == ',' { *at += 1; } l.push(value(c, at)); } *at += 1; Json::List(l) }
            '"' => { let mut s = String::new(); *at += 1; while c[*at] != '"' { assert!(c[*at] >= ' '); if c[*at] == '\\' { *at += 1; match c[*at] { 'n' => s.push('\n'), 'u' => { let n: String = c[*at + 1..*at + 5].iter().collect(); s.push(char::from_u32(u32::from_str_radix(&n, 16).unwrap()).unwrap()); *at += 4; } o => s.push(o) } } else { s.push(c[*at]); } *at += 1; } *at += 1; Json::Text(s) }
            _ => { let mut s = String::new(); while !matches!(c[*at], ',' | '}' | ']') { s.push(c[*at]); *at += 1; } Json::Other(s) }
        }
    }
}

// ---- Which pill ----

/// A game that takes pills as the real one says: "Another adds its time. A stronger one of its kind replaces a weaker."
fn take(plan: &mut PillPlan, mut now: Running, have: &mut [PillRow], hours: f64) -> String {
    let (mut took, mut t, end): (Vec<String>, Span, Span) = (vec![], 0, of_seconds(hours * 3600.0));
    while t < end {
        let (p, wait) = plan.next(now, have);
        if let Some(i) = p { let p = &mut have[i]; let sum = mixed(now, p.times, p.adds); if sum > PillPlan::FULL || now.left > 0 && p.times < now.times { took.push("WASTE".into()); } took.push(format!("{:.1}", p.times)); now.times = now.times.max(p.times); now.left = sum; p.count -= 1; plan.pressed(); plan.taken(); if took.len() > 200 { return "too many".into(); } continue; }
        let Some(w) = wait else { took.push("none".into()); break; }; if w <= 0 { return "waits for nothing".into(); } took.push(format!("[{}]", now.left / M)); t += w; now.left -= w; if now.left <= 0 { now = Running::default(); }
    }
    took.join(" ")
}
#[test] fn plans() {
    let go = |now, mut have: Vec<PillRow>, hours| take(&mut PillPlan::default(), now, &mut have, hours); let full = PillPlan::FULL;
    assert_eq!(go(on(9.1, 199.0), vec![pill(9.1, 45.0, 3), pill(10.0, 37.5, 3)], 0.5), "10.0 [216]"); assert_eq!(take(&mut PillPlan::with(wish(|w| w.lower = true)), on(0.0, 0.0), &mut [weak(2.0, 30.0, 9), pill(8.5, 10.0, 1), pill(9.1, 30.0, 5)], 0.5), "2.0 2.0 2.0 2.0 2.0 2.0 2.0 2.0 8.5 9.1 9.1 [98]");
    assert_eq!(PillPlan::after(Running { times: 7.75, left: 65 * M + 46 * S, paused: false }, &pill(9.1, 30.0, 1)) / S, 84 * 60 + 48); assert_eq!(PillPlan::after(on(9.1, 60.0), &pill(9.1, 30.0, 1)), 90 * M); assert_eq!(PillPlan::after(on(0.0, 0.0), &pill(9.1, 30.0, 1)), 30 * M);
    for (now, have, hours, want) in [(on(0.0, 0.0), vec![pill(10.0, 37.5, 3), pill(9.1, 30.0, 36), pill(7.75, 45.0, 3)], 1.0, "7.8 7.8 7.8 9.1 9.1 9.1 10.0 [219]"), (on(7.75, 153.5), vec![pill(10.0, 37.5, 3), pill(9.1, 30.0, 36)], 0.5, "9.1 9.1 9.1 10.0 [233]"), (on(10.0, 90.0), vec![pill(10.0, 37.5, 3), pill(9.1, 30.0, 36)], 1.0, "[90]"),
        (on(0.0, 0.0), vec![pill(10.0, 37.5, 50)], 9.0, "10.0 10.0 10.0 10.0 10.0 10.0 [225] 10.0 [240] 10.0 10.0 10.0 10.0 10.0 10.0 [225] 10.0 [240] 10.0 10.0 10.0 10.0 10.0 10.0 [225]"), (on(9.1, 100.0), vec![pill(9.1, 30.0, 3)], 0.1, "9.1 9.1 9.1 [190]"), (on(0.0, 0.0), vec![], 5.0, "none"), (on(9.1, 231.0), vec![pill(10.0, 31.5, 1), pill(10.0, 37.5, 1)], 0.5, "10.0 [239]"),
        (on(7.75, 100.0), vec![pill(7.25, 30.0, 9), pill(7.75, 45.0, 1), pill(9.1, 30.0, 9)], 0.5, "7.8 9.1 9.1 9.1 [210] 9.1 [240]"), (on(12.0, 90.0), vec![pill(10.0, 37.5, 3), pill(9.1, 30.0, 36)], 1.0, "[90]")] { assert_eq!(go(now, have, hours), want); }
    let (mut alone, one) = (PillPlan::default(), [pill(7.25, 30.0, 9)]); assert_eq!(alone.next(on(9.1, 60.0), &one), (None, Some(HOUR))); assert!(alone.resting()); assert_eq!(alone.next(on(0.0, 0.0), &one).0, Some(0));
    let (mut late, two) = (PillPlan::default(), [pill(9.1, 30.0, 9), pill(10.0, 37.5, 2)]); let (p, w) = late.next(on(9.1, 230.0), &two); assert_eq!((p, w), (None, Some(5 * M + S))); assert!(PillPlan::after(Running { times: 9.1, left: 230 * M - w.unwrap(), paused: false }, &two[1]) <= full);
    assert_eq!(late.next(on(9.1, 150.0), &two).0, Some(1)); late.pressed(); late.missed(); assert_eq!(late.next(on(9.1, 150.0), &two).0, Some(1)); late.pressed(); late.taken(); late.missed(); assert!(late.resting());
    assert_eq!(late.next(on(10.0, 187.0), &two), (None, Some(187 * M))); assert_eq!(late.next(on(10.0, 3.0), &two).0, None); assert_eq!(late.next(on(0.0, 0.0), &two).0, Some(0));
    // Whatever the pouch holds: never over 4 hours, never a pill while it rests, and the best one is always the last of a round.
    let mut r = Dice(7); for _ in 0..3000 { let have = (0..1 + r.next(6)).map(|_| pill(((2.0 + r.part() * 8.0) * 100.0).round() / 100.0, [15.0, 30.0, 31.5, 37.5, 45.0][r.next(5)], 1 + r.next(8) as i32)).collect(); let (o, l) = (r.next(2) == 1, 1 + r.next(239)); let s = go(if o { on(5.0, l as f64) } else { on(0.0, 1.0 * 0.0) }, have, 30.0); assert!(!s.contains("WASTE") && !s.contains("too many") && !s.contains("nothing"), "{s}"); }
}
#[test] fn choices() {
    let go = |sleep, lower, now, mut have: Vec<PillRow>, hours| take(&mut PillPlan::with(wish(|w| { w.sleep = sleep; w.lower = lower; })), now, &mut have, hours); let (none, many) = (on(0.0, 0.0), || pill(9.1, 30.0, 36));
    for (sleep, lower, now, have, hours, want) in [(true, false, none, vec![pill(10.0, 37.5, 9), many(), pill(7.75, 45.0, 3)], 1.0, "7.8 7.8 7.8 9.1 9.1 9.1 9.1 [232]"), (true, false, on(10.0, 90.0), vec![pill(10.0, 37.5, 9), many()], 2.0, "[90] 9.1 9.1 9.1 9.1 9.1 9.1 9.1 9.1 [240]"), (true, false, none, vec![pill(10.0, 37.5, 9)], 2.0, "none"),
        (false, true, none, vec![many(), weak(5.85, 45.0, 2), weak(3.0, 30.0, 9)], 1.0, "3.0 3.0 3.0 3.0 3.0 3.0 3.0 3.0 5.9 5.9 9.1 9.1 [173]"), (false, true, none, vec![many(), weak(5.85, 45.0, 1), weak(3.0, 30.0, 2)], 1.0, "3.0 3.0 5.9 9.1 9.1 [101]"), (false, true, none, vec![pill(9.1, 30.0, 9)], 1.0, "9.1 9.1 9.1 9.1 9.1 9.1 9.1 9.1 [240]"), (false, true, none, vec![weak(5.85, 45.0, 2), weak(3.0, 30.0, 9)], 1.0, "none"),
        (false, true, on(9.1, 60.0), vec![many(), weak(3.0, 30.0, 9)], 1.5, "[60] 3.0 3.0 3.0 3.0 3.0 3.0 3.0 3.0 9.1 9.1 [119]"), (false, true, on(5.85, 30.0), vec![many(), weak(3.0, 30.0, 9)], 0.1, "[30]"), (false, true, on(5.85, 150.0), vec![many(), weak(3.0, 30.0, 9)], 0.1, "9.1 9.1 [149]"),
        (true, true, none, vec![pill(10.0, 37.5, 9), many(), pill(7.75, 45.0, 1), weak(3.0, 30.0, 4), weak(12.0, 60.0, 4)], 1.0, "3.0 3.0 3.0 3.0 7.8 9.1 9.1 [127]")] { assert_eq!(go(sleep, lower, now, have, hours).replace("5.8 ", "5.9 "), want); }
    let mut r = Dice(11); let text = |x: f64| format!("{x:.1}");
    for _ in 0..3000 {
        let mut have: Vec<PillRow> = (0..1 + r.next(8)).map(|_| { let t = if r.next(5) == 0 { 10.0 } else { ((2.0 + r.part() * 7.5) * 100.0).round() / 100.0 }; let mut p = pill(t, [10.0, 15.0, 30.0, 31.5, 37.5, 45.0][r.next(6)], 1 + r.next(8) as i32); p.lower = t < 7.0 && r.next(3) > 0; p }).collect(); let (o, sleep, l) = (r.next(2) == 1, r.next(2) == 1, 1 + r.next(239)); let before = have.clone();
        let most = have.iter().filter(|p| !p.lower && !(sleep && p.times == 10.0)).map(|p| p.times).fold(0.0, f64::max); let s = take(&mut PillPlan::with(wish(|w| { w.sleep = sleep; w.lower = true; })), if o { on(5.0, l as f64) } else { none }, &mut have, 3.9);
        // In a round with weak pills there are no more than two strong ones.
        let sure = have.iter().filter(|p| text(p.times) == text(most)).count() == have.iter().filter(|p| p.times == most).count(); let spent = sure && s.split('[').map(|x| x.split(' ').filter(|y| y.contains('.')).collect::<Vec<_>>()).any(|x| x.iter().any(|y| *y != text(most)) && x.iter().filter(|y| **y == text(most)).count() > 2);
        assert!(!s.contains("WASTE") && !s.contains("too many") && !s.contains("nothing") && !spent && !(sleep && have.iter().zip(&before).any(|(a, b)| a.times == 10.0 && a.count < b.count)), "{sleep} {o} {most} {s}");
    }
}
#[test] fn when_to_take() {
    let mut k = PillKeeper::default(); let mut d = 20454 * DAY; let (q, p) = (Some("Qi"), Some("Physique")); let visit = |now: Running, wait: Option<Span>| PillVisit { now: Some(now), wait, ..Default::default() };
    assert!(!k.due(d, q, true) && k.words(d, q).is_empty()); k.set(true); assert!(k.due(d, q, true) && !k.due(d, None, true) && !k.due(d, q, false)); assert_eq!(k.words(d, q), "WAITING"); k.played(d); assert!(!k.due(d + 9 * S, q, true)); d += 10 * S; assert!(k.due(d, q, true));
    k.done(d, "Qi", &mut PillVisit { taken: vec![10.0], ..visit(on(10.0, 237.5), Some(minutes(237.5))) }); assert_eq!(k.words(d, q), "3:57 LEFT"); assert_eq!(k.words(d + HOUR, q), "2:57 LEFT"); assert!(!k.due(d + 237 * M, q, true) && k.due(d + 238 * M, q, true));
    assert!(k.due(d, p, true)); k.done(d, "Physique", &mut visit(on(0.0, 0.0), None)); assert_eq!(k.words(d, p), "NO PILLS"); assert!(!k.due(d + 59 * M, p, true) && k.due(d + 61 * M, p, true));
    k.done(d, "Physique", &mut visit(runs(10.0, 17.0, true), Some(17 * M))); assert_eq!(k.words(d, p), "PAUSED"); k.later(d, "Physique"); assert!(k.due(d + 61 * S, p, true)); k.later(d, "Physique"); k.later(d, "Physique"); assert!(!k.due(d + 9 * M, p, true));
    k.done(d, "Physique", &mut PillVisit::default()); assert_eq!(k.words(d, p), "CANNOT TAKE"); assert!(!k.due(d + 11 * M, p, true)); k.done(d, "Qi", &mut PillVisit { refused: true, ..visit(on(1.0, 1.0), None) }); assert!(!k.due(d + 9 * DAY, q, true)); k.set(true); assert!(!k.due(d + 9 * DAY, q, true)); k.set(false); k.set(true); assert!(k.due(d, q, true));
    // Going over to the other kind: a visit soon, so that the right pill runs and the other one rests.
    let mut k = PillKeeper::default(); k.set(true); let full = || PillVisit { rests: true, ..visit(on(10.0, 200.0), Some(200 * M)) }; k.due(d, q, true); k.done(d, "Qi", &mut full()); k.due(d, p, true); k.done(d, "Physique", &mut full()); d += M;
    assert!(!k.due(d, p, true) && !k.due(d, q, true) && !k.due(d + 19 * S, q, true)); assert_eq!(k.words(d + 19 * S, q), "WAITING"); assert!(k.due(d + 21 * S, q, true)); k.later(d + 21 * S, "Qi"); assert!(!k.due(d + 50 * S, q, true) && k.due(d + 82 * S, q, true)); k.done(d + 82 * S, "Qi", &mut PillVisit::default()); assert!(!k.due(d + 200 * S, q, true) && k.due(d + 12 * M, q, true));
    k.done(d + 12 * M, "Qi", &mut full()); assert!(!k.due(d + 13 * M, q, true)); assert_eq!(k.words(d + 13 * M, q), "3:19 LEFT"); assert!(!k.due(d + 14 * M, p, true) && !k.due(d + 14 * M + 5 * S, q, true) && !k.due(d + 15 * M, q, true));
}
/// The plan of a visit is a copy. What it learned counts, but not when Auto Pills was switched off and on meanwhile.
#[test] fn the_plan_comes_back() {
    let mut k = PillKeeper::default(); k.set(true); let have = [pill(9.1, 30.0, 9), pill(10.0, 37.5, 2)]; let mut plan = k.plan("Qi", 0); assert_eq!(plan.next(on(9.1, 230.0), &have).0, None); assert_eq!(plan.next(on(9.1, 190.0), &have).0, Some(1)); plan.pressed(); k.keep("Qi", plan.clone()); assert!(k.plan("Qi", 0).resting() && !k.plan("Physique", 0).resting());
    k.set(false); k.set(true); assert!(!k.plan("Qi", 0).resting()); k.keep("Qi", plan); assert!(!k.plan("Qi", 0).resting());
}
fn b(name: &str, about: &str, left: Option<f64>) -> Boost { Boost { name: name.into(), about: about.into(), left: left.map(minutes), ..Default::default() } }
#[test] fn boosts_that_are_missing() {
    let all = wish(|w| w.boosts = true); let miss = |list: &[Boost], kind: &str, w: PillWishes| Boosts::missing(list, kind, w).join(", ");
    let full = [b("Mandate of Heaven", "+100% Qi and Physique: your sect is 1st this...", Some(2700.0)), b("Heaven's Blessing", "1.5x Qi and Physique", Some(12.0)), b("Sect Territory", "+25% Qi and Physique", None), b("Server 2x Qi", "2x Qi gain for everyone in this server", Some(25.0)), b("Admin Abuse: 2.5x Gains", "", Some(100.0)), b("Refined Qi Pill", "7.75x Qi gain", Some(200.0))];
    assert_eq!(miss(&full, "Qi", all), ""); assert_eq!(miss(&full, "Physique", all), "Server 2x Physique"); assert_eq!(miss(&[], "Qi", all), "Server 2x Qi, Heaven's Blessing, Mandate of Heaven, Sect Territory"); let only = PillWishes { server: false, territory: false, mandate: false, ..all };
    assert_eq!(miss(&[], "Qi", only), "Heaven's Blessing"); assert_eq!(miss(&[b("Physique Blessing", "1.5x Physique gain", Some(9.0))], "Qi", only), "Heaven's Blessing"); assert!(miss(&[b("Fortune Blessing", "1.5x Drop Luck", Some(9.0))], "Qi", all).contains("Heaven's Blessing"));
    assert_eq!(miss(&["Heavcn's Blcssing", "Sect Tcrritory (25%)", "Mandatc of Heavon", "Server Qi"].map(|n| b(n, "", Some(9.0))), "Qi", all), ""); let mut paused = full.clone(); paused[0].paused = true; assert_eq!(miss(&paused, "Qi", all), "Mandate of Heaven");
    // The one for Qi and the one for both are written alike.
    let three = PillWishes { server: false, ..all }; let with = |name: &str, about: &str| { let l = [b("Sect Territory", "", Some(14.0)), b("Mandate of Heaven", "+100% Qi and Physique: your sect is 1st this...", Some(2640.0)), b(name, about, Some(57.0))]; miss(&l, "Physique", three) + "/" + &miss(&l, "Qi", three) };
    assert_eq!(with("Heaven's Blessing: Physique", "1.5x Physique gain for everyone in this server"), "/Heaven's Blessing"); assert_eq!(with("Heaven's Blessing: Qi", "1.5x Qi gain for everyone in this server"), "Heaven's Blessing/"); for both in ["Twofold", "Qi & Physique", "Both"] { assert_eq!(with(&format!("Heaven's Blessing: {both}"), if both == "Both" { "" } else { "1.5x Qi & Physique gain for everyone in this server" }), "/", "{both}"); }
    assert_eq!(Boosts::until(&full, "Qi", all), 12 * M + 20 * S); assert_eq!(Boosts::until(&full, "Qi", PillWishes { server: false, blessing: false, territory: false, ..all }), 30 * M); assert_eq!(Boosts::until(&[b("Server 2x Qi", "", Some(0.1))], "Qi", all), M);
}
#[test] fn when_boosts_are_missing() {
    let (d, q) = (20454 * DAY, Some("Qi")); let all = wish(|w| w.boosts = true); let at = |n: f64| d + minutes(n); let mut k = PillKeeper::default(); k.set(true); k.wish(all); assert!(k.due(d, q, true)); let plan = k.plan("Qi", d); assert!(!plan.glance && plan.wishes == all);
    let good = |left: f64, look: i64| PillVisit { now: Some(on(10.0, left)), rests: true, wait: Some(minutes(left)), look: look * M, ..Default::default() }; let look = PillVisit { now: Some(on(10.0, 188.0)), glanced: true, look: 30 * M, ..Default::default() };
    k.done(d, "Qi", &mut good(200.0, 12)); assert!(!k.due(at(11.0), q, true) && k.due(at(12.0), q, true) && k.plan("Qi", at(12.0)).glance); k.later(at(12.0), "Qi"); assert!(!k.due(at(12.5), q, true) && k.due(at(13.0), q, true) && k.plan("Qi", at(13.0)).glance);
    k.done(at(13.0), "Qi", &mut look.clone()); assert_eq!(k.words(at(13.0), q), "3:07 LEFT"); assert!(!k.due(at(42.0), q, true)); let gone = |names: &[&str], held| PillVisit { now: Some(runs(10.0, 0.0, true)), missing: names.iter().map(|n| n.to_string()).collect(), held, ..Default::default() }; k.done(at(43.0), "Qi", &mut gone(&["Heaven's Blessing"], true)); assert_eq!(k.words(at(43.0), q), "NO BLESSING");
    assert!(!k.due(at(47.0), q, true) && k.due(at(48.0), q, true) && !k.plan("Qi", at(48.0)).glance); k.done(at(48.0), "Qi", &mut gone(&["Heaven's Blessing", "Server 2x Qi"], false)); assert_eq!(k.words(at(48.0), q), "2 BOOSTS MISSING");
    let mut v = good(157.0, 15); k.done(at(53.0), "Qi", &mut v); assert!(v.back); assert_eq!(k.words(at(53.0), q), "2:37 LEFT"); let unread = PillVisit { unread: true, ..Default::default() }; k.done(at(68.0), "Qi", &mut unread.clone()); assert_eq!(k.words(at(68.0), q), "2:22 LEFT"); assert!(!k.due(at(77.0), q, true) && k.due(at(78.0), q, true));
    k.done(at(78.0), "Qi", &mut gone(&["Heaven's Blessing"], true)); k.wish(PillWishes::default()); assert!(k.due(at(79.0), q, true)); k.wish(PillWishes::default()); k.done(at(79.0), "Qi", &mut good(157.0, 15)); k.wish(PillWishes::default()); assert!(!k.due(at(80.0), q, true) && !k.due(at(99.0), q, true));
    let mut k = PillKeeper::default(); k.set(true); k.wish(all); k.done(d, "Qi", &mut unread.clone()); assert_eq!(k.words(d, q), "CANNOT READ"); assert!(!k.due(at(9.0), q, true) && k.due(at(10.0), q, true));
    for (name, words) in [("Server 2x Qi", "NO SERVER 2X"), ("Mandate of Heaven", "NO MANDATE"), ("Sect Territory", "NO TERRITORY")] { k.done(d, "Qi", &mut gone(&[name], false)); assert_eq!(k.words(d, q), words); }
    let mut k = PillKeeper::default(); k.set(true); k.wish(wish(|w| w.fortune = true)); k.done(d, "Qi", &mut PillVisit { now: Some(on(9.1, 20.0)), ..Default::default() }); assert!(!k.due(at(20.0), q, true) && k.due(at(21.0), q, true));
    // What was said already.
    let mut k = PillKeeper::default(); k.set(true); k.wish(all); let (one, two, none) = (gone(&["Heaven's Blessing"], false), gone(&["Heaven's Blessing", "Server 2x Qi"], false), PillVisit { now: Some(Running::default()), ..Default::default() });
    for (v, known) in [(&one, false), (&one, true), (&two, false), (&good(1.0, 1), false), (&two, false), (&none, false), (&none, true), (&unread, true), (&look, true)] { assert_eq!(k.known("Qi", v), known); }
}

// ---- What the messages say ----

#[test] fn notices() {
    let say = |v: &PillVisit, told| { let s = notice::pills("Qi", v, told, "77").unwrap_or_default(); if !s.is_empty() { json(&s); } s }; let has = |s: &str, all: &[&str]| for a in all { assert!(s.contains(a), "{a} in {s}"); };
    let mut v = PillVisit { now: Some(on(9.1, 225.0)), taken: vec![7.75, 7.75, 9.1], wait: Some(minutes(22.5)), ..Default::default() }; let s = say(&v, false); has(&s, &["💊 Took 3 Qi Pills", "**Taken:** 2 of 7.75x, 1 of 9.1x\\n**Now active:** 9.1x Qi, 3 h 45 min left\\n**Next:** One of the strongest, in 22 min."]); assert!(!s.contains("<@77>"));
    v.rests = true; has(&say(&v, false), &["**Next:** Nothing until it runs out. Then I start again."]); v.empty = true; has(&say(&v, false), &["**Next:** Your pouch has no more of them."]); let mut v = PillVisit { now: Some(on(9.1, 225.0)), wait: Some(3 * M), ..Default::default() }; assert_eq!(say(&v, false), ""); v.wait = None; has(&say(&v, false), &["📭 No Supreme Qi Pills Left", "<@77>"]); assert_eq!(say(&v, true), "");
    let mut o = PillVisit { now: Some(on(9.1, 225.0)), rested: Some(runs(10.0, 17.0, true)), rests: true, wait: Some(225 * M), ..Default::default() }; let s = say(&o, false); has(&s, &["⏸️ Paused Your Physique Pill", "You train Qi now.\\n\\n**Paused:** 10x Physique, 17 min left\\n**Now active:** 9.1x Qi, 3 h 45 min left"]); assert!(!s.contains("<@77>"));
    o.taken.push(9.1); has(&say(&o, false), &["💊 Took 1 Qi Pill\"", "**Paused:** 10x Physique, 17 min left"]); o.taken.clear(); o.wait = None; has(&say(&o, false), &["📭", "**Paused:** 10x Physique, 17 min left"]); has(&say(&o, true), &["⏸️"]);
    v.refused = true; has(&say(&v, true), &["⛔ Could Not Take a Qi Pill", "<@77>"]); assert_eq!(say(&PillVisit::default(), false), ""); has(&notice::ripe(None, plain, "77"), &["All your herbs are ready.", "<@77>"]); has(&notice::ripe(Some(61_000), plain, ""), &["**More ready:** <t:61:t> (<t:61:R>)\\n**What to do:**"]);
    // Boosts and the Fortune Pill.
    let blessing = vec!["Heaven's Blessing".to_string()]; let mut gone = PillVisit { now: Some(runs(10.0, 0.0, true)), missing: blessing.clone(), held: true, ..Default::default() }; let s = say(&gone, false); has(&s, &["⏸️ Paused Your Qi Pill", "**Missing:** Heaven's Blessing", "every 5 minutes", "Your pill goes on when it is back"]); assert!(!s.contains("<@77>") && !s.contains("active"));
    let wait = PillVisit { held: false, ..gone.clone() }; has(&say(&wait, false), &["⏳ Waiting for Boosts"]); assert_eq!(say(&wait, true), ""); for quiet in [PillVisit { glanced: true, now: Some(on(1.0, 1.0)), ..Default::default() }, PillVisit { unread: true, ..Default::default() }] { assert_eq!(say(&quiet, false), ""); }
    let mut good = PillVisit { now: Some(on(10.0, 157.0)), rests: true, wait: Some(157 * M), back: true, ..Default::default() }; has(&say(&good, false), &["▶️ Your Boosts Are Back", "**Now active:** 10x Qi, 2 h 37 min left"]); good.back = false; good.fortune = Some(false); has(&say(&good, false), &["🍀 Fortune Pill Paused"]); good.fortune = None; assert_eq!(say(&good, false), "");
    let luck = PillVisit { now: Some(Running::default()), fortune: Some(true), ..Default::default() }; has(&say(&luck, true), &["🍀 Fortune Pill Running"]); has(&say(&luck, false), &["📭", "**Fortune Pill:** running"]); gone.fortune = Some(true); has(&say(&gone, false), &["**Fortune Pill:** running"]); has(&say(&PillVisit { now: Some(Running::default()), kept: true, ..Default::default() }, false), &["Sleep Mode"]);
}
#[test] fn herbs() {
    let page = |growing, ready, times: &[f64]| GardenPage { growing, ready, times: times.iter().map(|t| minutes(*t)).collect() }; let d = 20454 * DAY + 8 * HOUR; let mut h = Herbs::new(plain); assert!(!h.due(d, true) && h.words(d).is_empty() && h.about(d).is_none()); h.set(true); assert!(h.due(d, true) && !h.due(d, false)); assert_eq!(h.words(d), "WAITING"); assert_eq!(h.about(d), None);
    h.played(d); assert!(!h.due(d + 9 * S, true)); let s = h.done(d, Some(&page(3, 0, &[431.0, 431.1, 432.0]))).unwrap(); assert!(s.contains("Herb Timer Started") && s.contains("3 herbs are growing.") && s.contains("**Ready:** <t:") && !s.contains("First"), "{s}");
    assert_eq!(h.words(d), "READY IN 7:11"); assert_eq!(h.about(d).unwrap(), "🌱 **3 growing**: ready in 7 h 11 min"); assert!(!h.due(d + 59 * M, true) && h.due(d + 61 * M, true)); assert_eq!(h.done(d + HOUR, Some(&page(3, 0, &[371.0, 371.1, 372.0]))), None);
    assert!(h.done(d + HOUR, Some(&page(3, 0, &[300.0, 300.1, 301.0]))).is_some()); let one = d + HOUR; assert_eq!(h.ring(one + minutes(300.5)), None); assert_eq!(h.ring(one + 301 * M), Some(None)); assert_eq!(h.ring(one + 302 * M), None); assert_eq!(h.words(one + 302 * M), "HARVEST NOW"); assert!(h.due(one + 312 * M, true));
    assert_eq!(h.done(one + 312 * M, Some(&page(0, 3, &[]))), None); assert_eq!(h.ring(one + 313 * M), None); assert_eq!(h.about(one).unwrap(), "🌿 **Ready to harvest**"); h.done(one + 400 * M, Some(&page(0, 0, &[]))); assert_eq!(h.words(one), "NOTHING PLANTED"); assert_eq!(h.about(one).unwrap(), "⚪ Nothing planted");
    h.done(d, Some(&page(2, 0, &[10.0, 60.0]))); assert_eq!(h.about(d).unwrap(), "🌱 **2 growing**: the first in 10 min"); assert_eq!(h.ring(d + 10 * M), Some(Some(d + HOUR))); assert_eq!(h.ring(d + HOUR), Some(None));
    h.set(false); h.set(true); assert_eq!(h.done(d, Some(&page(0, 2, &[]))), None); assert!(h.ring(d).is_some()); h.set(false); h.set(true); h.done(d, None); assert_eq!(h.words(d), "CANNOT READ"); assert!(h.due(d + 11 * M, true)); h.done(d, None); h.done(d, None); assert!(!h.due(d + 11 * M, true)); h.set(false); h.set(true); h.done(d, Some(&page(2, 0, &[]))); assert_eq!(h.words(d), "CANNOT READ"); h.later(d); assert!(h.due(d + M, true));
}
#[test] fn signs() {
    let d = 20454 * DAY + 8 * HOUR; let mut s = Signs::default(); let (q, p) = (Some("Qi"), Some("Physique")); assert_eq!(s.on(d, q), [None; 4]); assert_eq!(s.pill(d, q), None); let yes = |a: [bool; 4]| a.map(Some);
    s.read(d, &[b("Server 2x Qi", "", Some(10.0)), b("Mandate of Heaven", "", Some(600.0)), b("Sect Territory", "", None), b("Refined Qi Pill", "10x Qi gain", Some(120.0)), Boost { paused: true, ..b("Refined Body Pill", "9x Physique gain", None) }]);
    assert_eq!(s.on(d, q), yes([true, false, true, true])); assert_eq!(s.on(d, p), yes([false, false, true, true])); assert_eq!(s.on(d + 11 * M, q), yes([false, false, true, true])); assert_eq!(s.on(d, None), [None; 4]); assert_eq!(s.on(d + 4 * HOUR, q), [None; 4]);
    assert_eq!(s.pill(d + 30 * M, q), Some(90 * M)); assert_eq!(s.pill(d, p), None); assert_eq!(s.pill(d + 2 * HOUR, q), None); s.took(d, "Qi", Some(on(10.0, 232.0))); assert_eq!(s.pill(d + 2 * M, q), Some(230 * M)); for none in [Some(runs(10.0, 232.0, true)), Some(Running::default()), None] { s.took(d, "Qi", none); assert_eq!(s.pill(d, q), None); }
}
#[test] fn studies() {
    let d = 20454 * DAY + 10 * HOUR; let mut s = Study::default(); assert!(!s.due(d, true)); s.set(true); assert!(s.due(d, true) && !s.due(d, false)); s.played(d); assert!(!s.due(d + 9 * S, true) && s.due(d + 10 * S, true)); s.later(d); assert!(!s.due(d + 59 * S, true) && s.due(d + 61 * S, true)); s.later(d); s.later(d); assert!(!s.due(d + 29 * M, true) && s.due(d + 31 * M, true));
    s.done(d, Some(5.0), None); assert!(!s.due(d + 179 * M, true) && s.due(d + 181 * M, true)); let d = 20454 * DAY + 23 * HOUR; s.done(d, Some(5.0), Some(7.0)); assert!(!s.due(d + 54 * M, true) && s.due(d + 56 * M, true)); s.done(d + 56 * M, Some(6.0), Some(8.0)); assert!(!s.due(d + 58 * M, true)); assert_eq!(s.carry(d + 59 * M), None);
    assert_eq!(s.carry(d + 61 * M), Some((Some(6.0), Some(8.0)))); assert_eq!(s.carry(d + 61 * M), None); assert!(!s.due(d + 61 * M, true)); s.done(d, Some(6.0), Some(8.0)); assert_eq!(s.carry(d + 61 * M), None); assert!(s.due(d + 61 * M, true));
    let mut s = Study::default(); s.set(true); s.done(d, None, None); assert!(!s.due(d + 9 * M, true) && s.due(d + 11 * M, true)); s.done(d, None, None); s.done(d, None, None); assert!(!s.due(d + 50 * M, true));
}
#[test] fn report_clock() {
    let (mut c, t) = (ReportClock::default(), 20454 * DAY); assert_eq!(c.next(), None); assert!(!c.due(t, true)); c.set(t, true, 30); assert_eq!(c.next(), Some(t + M)); assert!(!c.due(t + 59 * S, true) && c.due(t + 60 * S, true) && !c.due(t + 5 * HOUR, false)); c.played(t + 60 * S); assert!(!c.due(t + 69 * S, true) && c.due(t + 70 * S, true));
    c.done(t + 70 * S); assert_eq!(c.next(), Some(t + 1870 * S)); c.set(t + 80 * S, true, 5); assert_eq!(c.next(), Some(t + 380 * S)); for (at, next) in [(400, 460), (500, 560), (600, 900), (900, 960)] { c.later(t + at * S); assert_eq!(c.next(), Some(t + next * S)); } c.set(t, true, 1); c.done(t); assert_eq!(c.next(), Some(t + 5 * M)); c.set(t, false, 5); assert_eq!(c.next(), None);
}

const NOW: Time = 20813 * DAY + 6 * HOUR + 30 * M;
fn full(boosts: Vec<Boost>) -> Report { Report { boosts: Some(boosts), stops: 1, restarts: 1, kind: "Qi".into(), gain: "+13.7T Qi".into(), training: true, session: 3 * HOUR + 32 * M + 10 * S, garden: None } }
fn paused(name: &str, about: &str) -> Boost { Boost { paused: true, ..b(name, about, None) } }
fn ready(name: &str) -> Boost { Boost { ready: true, ..b(name, "", None) } }
/// The fields of the card, and the rules of Discord.
fn fields(r: &Report) -> Vec<(String, String)> {
    let body = report::card(r, NOW, plain); let all = json(&body); let embeds = all.get("embeds").list(); let card = &embeds[0]; let mut found = vec![("title".to_string(), card.get("title").text().to_string()), ("about".into(), card.get("description").text().into())]; let list = card.get("fields").list(); assert!(embeds.len() == 1 && list.len() <= 25 && !all.has("content"));
    for f in list { let (n, v) = (f.get("name").text(), f.get("value").text()); assert!(!n.trim().is_empty() && n.len() <= 256 && !v.trim().is_empty() && v.encode_utf16().count() <= 1024); found.push((n.into(), v.into())); }
    assert!(found.iter().map(|f| f.0.encode_utf16().count() + f.1.encode_utf16().count()).sum::<usize>() < 5700); assert_eq!(all.get("allowed_mentions"), &Json::Map(vec![("parse".into(), Json::List(vec![]))]));
    // With the picture it is still one message, and the picture is in the card.
    let with = json(&crate::discord::with_picture(&body, Some("Small line"))); let with = &with.get("embeds").list()[0]; assert!(with.has("image") && with.has("footer") && with.has("fields")); found
}
fn of(r: &Report, name: &str) -> String { fields(r).iter().find(|f| f.0 == name).map_or("(no field)".into(), |f| f.1.replace('\n', " / ")) }
fn names(r: &Report) -> String { fields(r).iter().map(|f| f.0.clone()).collect::<Vec<_>>().join(", ") }
#[test] fn status_cards() {
    let list = || vec![b("Mandate of Heaven", "", Some(54.0 * 60.0)), b("Admin Abuse: 2.5x Awakening Luck", "", Some(699.9)), b("Admin Abuse: 2.5x Drops", "", Some(699.9)), b("Admin Abuse: 1.5x Gains", "", Some(699.1)), ready("Heaven-Defying Pill"), b("Refined Qi Pill", "7.75x Qi gain", Some(154.2)), paused("Refined Body Pill", "10x Physique gain"), b("Server 2x Physique", "", Some(29.8))];
    let r = full(list()); for (name, want) in [("title", "📈 Cultivating Qi"), ("about", "**Last gain:** +13.7T / **Watching for:** 3 h 32 min / **Training stopped:** 1 time, started again 1 time"), ("Pills", "🟢 **Refined Qi Pill** (7.75x): 2 h 34 min left / ⏸️ **Refined Body Pill** (10x): paused / ✨ **Heaven-Defying Pill**: ready to use"), ("Server Boosts", "⚪ **2x Qi**: not active / 🟢 **2x Physique**: 29 min left"), ("Admin Abuse", "🟢 **11 h 39 min left** / 2.5x Awakening Luck, Drops / 1.5x Gains"), ("Other Boosts", "🟢 **Mandate of Heaven**: 2 d 6 h left")] { assert_eq!(of(&r, name), want); }
    assert_eq!(names(&r), "title, about, Pills, Server Boosts, Admin Abuse, Other Boosts"); let s = report::card(&r, NOW, plain); assert!(s.starts_with("{\"username\":\"Dao Protector\",") && s.ends_with("}]}]}")); assert!(s.contains("\"timestamp\":\"2026-12-26T06:30:00Z\""), "{s}"); assert!(report::card(&r, NOW, |_| HOUR).contains("T05:30:00Z"));
    let r = full(vec![b("Admin Abuse: 2.5x Drops", "", Some(660.0)), b("Admin Abuse: 2.5x Gains", "", Some(60.0)), b("Admin Abuse: Drop Luck", "", None)]); assert_eq!(of(&r, "Admin Abuse"), "🟢 **2.5x Drops**: 11 h 00 min left / 🟢 **2.5x Gains**: 1 h 00 min left / ❔ **Drop Luck**: time not read");
    let r = full(vec![b("Admin Abuse: 2.5x Drops", "", None), b("Refined Qi Pill", "", None), b("Server 2x Qi", "", Some(0.7)), b("Server 2x Physique", "", Some(59.98))]); assert_eq!(of(&r, "Admin Abuse"), "❔ **Time not read** / 2.5x Drops"); assert_eq!(of(&r, "Pills"), "❔ **Refined Qi Pill**: time not read / ⚪ **Refined Body Pill**: not active"); assert_eq!(of(&r, "Server Boosts"), "🟢 **2x Qi**: under 1 min left / 🟢 **2x Physique**: 59 min left");
    let mut r = full(vec![]); assert_eq!(of(&r, "Pills") + ", " + &of(&r, "Admin Abuse"), "⚪ **Refined Qi Pill**: not active / ⚪ **Refined Body Pill**: not active, ⚪ Not active"); r.boosts = None; assert_eq!(names(&r), "title, about, Boosts"); assert_eq!(of(&r, "Boosts"), "❔ The boost list could not be read this time."); r.garden = Some("⚪ Nothing planted".into()); assert_eq!(of(&r, "Garden"), "⚪ Nothing planted");
    let head = |r: &Report| of(r, "title") + ", " + &of(r, "about"); r.training = false; r.stops = 0; r.restarts = 0; r.session = 5 * S; assert_eq!(head(&r), "💤 Not Cultivating, **Watching for:** under 1 min / **Training stopped:** never"); r.training = true; r.gain.clear(); r.stops = 3; r.restarts = 2; assert_eq!(head(&r), "📈 Cultivating Qi, **Watching for:** under 1 min / **Training stopped:** 3 times, started again 2 times"); r.restarts = 0; assert!(head(&r).ends_with("3 times, not started again"));
    r.kind.clear(); assert_eq!(of(&r, "title"), "📈 Cultivating"); r.gain = "+34.2Sx Physique".into(); assert!(head(&r).starts_with("📈 Cultivating Physique, **Last gain:** +34.2Sx /")); assert_eq!(fields(&Report::default()).len(), 3);
    // What the reader makes of the picture may look like anything.
    let evil = "@everyone <@123> [x](https://evil.example/a) **b** `c` ||d|| ~~e~~ <#5> \\ \" \n# big\r\n> q _u_ \u{202E}\u{200B} discord.gg/abc <t:1:R> \u{1F600}";
    for s in [evil, "- item", "1. item", "-# small", "> quote", "+ item", "### head", "* star", "12) item"] {
        let mut r = full(vec![b(&format!("{s} Pill"), "", Some(60.0)), b(&format!("Admin Abuse: {s}"), "", Some(60.0)), b(&format!("Admin Abuse: x {s}"), "", None), b(&format!("Server 2x Qi {s}"), "", Some(60.0)), b(s, "", Some(60.0))]); r.gain = s.into(); r.kind = s.into();
        // The signs and the bold names are from the card itself. What is left came from the game.
        for (n, f) in fields(&r).iter().enumerate() { let text = if n == 0 { f.1.trim_start_matches("📈 ").to_string() } else { f.1.clone() }; for l in text.split('\n') { let l = swap(re!(r"\A\*\*([^*\n]+)\*\*"), &swap(re!(r"\A(🟢|⏸️|✨|⚪|❔) "), l, ""), "$1"); assert!(!hit(re!(r"[@<>\[\]*`|~#\\_\x{202E}\x{200B}]|[^\x{0}-\x{FFFF}]|//|gg/|\A\s*(?:[-+>]|\d+[.)])\s"), &l), "{s:?}: {l}"); } }
    }
    // As many and as long as they come.
    let w = "W".repeat(400); let many: Vec<Boost> = (0..60).flat_map(|n| [b(&format!("{n}{w} Pill"), "", Some(n as f64 * 60.0)), b(&format!("Admin Abuse: {n}x {w}"), "", Some(n as f64 * 60.0)), b(&format!("Admin Abuse: {n}x B{w}"), "", Some(300.0)), b(&format!("{n}{w}"), "", None), b(&format!("Server 2x Qi {n}{w}"), "", None)]).collect();
    fields(&full(many.clone())); fields(&full(many.into_iter().filter(|x| x.name.starts_with("Admin") && x.name.contains(&format!("B{w}"))).collect())); assert!(hit(re!(r"\+\d+ more\z"), &of(&full((1..61).map(|n| b(&format!("Kind {n} Pill"), "", Some(n as f64 * 60.0))).collect()), "Pills")));
}

// ---- The list of the boosts ----

fn say(list: &[Boost]) -> String { list.iter().map(|b| format!("{} = {}", b.name, if b.paused { "Paused".into() } else if b.ready { "READY".into() } else { b.left.map_or("?".into(), hms) })).collect::<Vec<_>>().join(" | ") }
#[test] fn joining() {
    let t = |name: &str, h: f64, m: f64, s: f64| b(name, "", Some(h * 60.0 + m + s / 60.0)); let join = |s: &[Vec<Boost>]| say(&Boosts::join(s)); assert!(Boosts::join(&[]).is_empty() && Boosts::join(&[vec![], vec![]]).is_empty());
    let one = || vec![t("A", 1.0, 0.0, 0.0), t("B", 0.0, 30.0, 5.0), paused("C", "")]; let two = || vec![t("B", 0.0, 30.0, 2.0), paused("C", ""), b("D", "", None)]; let three = || vec![t("D", 5.0, 0.0, 0.0), ready("E")];
    assert_eq!(join(&[one(), two(), three()]), "A = 1:00:00 | B = 0:30:02 | C = Paused | D = 5:00:00 | E = READY"); assert_eq!(join(&[three(), two(), one()]), "A = 1:00:00 | B = 0:30:05 | C = Paused | D = 5:00:00 | E = READY"); assert_eq!(join(&[one(), one(), one()]), say(&one()));
    let a = |h, m, s| vec![t("A", h, m, s)]; for (s, want) in [(vec![a(54.0, 0.0, 0.0), a(53.0, 0.0, 0.0)], "A = 53:00:00"), (vec![a(24.0, 0.0, 0.0), a(23.0, 59.0, 58.0)], "A = 23:59:58"), (vec![a(1.0, 0.0, 0.0), a(3.0, 0.0, 0.0)], "A = ?"), (vec![a(1.0, 0.0, 9.0), a(7.0, 0.0, 5.0), a(1.0, 0.0, 2.0)], "A = 1:00:02"), (vec![vec![paused("A", "")], a(0.0, 17.0, 31.0)], "A = 0:17:31"),
        (vec![vec![t("A", 1.0, 0.0, 0.0), t("A", 3.0, 0.0, 0.0)], vec![t("A", 2.0, 59.0, 58.0), b("Z", "", None)]], "A = 1:00:00 | A = 2:59:58 | Z = ?"), (vec![vec![t("Admin Abuse: 2.5x Drops", 1.0, 0.0, 0.0)], vec![t("Admin Abuse: 1.5x Drops", 1.0, 0.0, 0.0)]], "Admin Abuse: 2.5x Drops = 1:00:00 | Admin Abuse: 1.5x Drops = 1:00:00"), (vec![vec![t("Admin Abuse: 2.5x Drops", 1.0, 0.0, 0.0)], vec![t("Admin Abuse: Drops", 0.0, 59.0, 58.0)]], "Admin Abuse: 2.5x Drops = 0:59:58"),
        (vec![vec![t("Moonlit Garden Blessing", 1.0, 0.0, 0.0)], vec![t("Moonlit Gardcn Blessing", 0.0, 59.0, 58.0)]], "Moonlit Garden Blessing = 0:59:58"), (vec![vec![t("Refined Qi Pill", 1.0, 0.0, 0.0), t("Refined Body Pill", 1.0, 0.0, 0.0), t("Server 2x Qi", 1.0, 0.0, 0.0)]], "Refined Qi Pill = 1:00:00 | Refined Body Pill = 1:00:00 | Server 2x Qi = 1:00:00"),
        (vec![vec![t("Heaven's Blessing: Qi", 0.0, 57.0, 0.0), t("Heaven's Blessing: Physique", 0.0, 56.0, 0.0)], vec![t("Heaven's Blessing: Qi", 0.0, 56.0, 58.0), t("Heaven's Blessing: Physique", 0.0, 55.0, 58.0)]], "Heaven's Blessing: Qi = 0:56:58 | Heaven's Blessing: Physique = 0:55:58")] { assert_eq!(join(&s), want); }
}
/// The names of the shrine's boosts say what they are for, and that may not get lost.
#[test] fn names_of_boosts() {
    let fix = |s: &str| boosts::fix(s).unwrap_or_default(); assert_eq!(fix("Heaven's Blessing"), "Heaven's Blessing"); for s in ["Heaven's Blessing: Qi", "Heaven's Blessing Qi", "Heavens Blessing: Qi", "Heaven's Blessing:Qi", "Heavcn's Blessing: 0i"] { assert_eq!(fix(s), "Heaven's Blessing: Qi", "{s}"); } for s in ["Heaven's Blessing: Physique", "Heaven's Blessing Physique", "Heaven's Blcssing: Physiquc"] { assert_eq!(fix(s), "Heaven's Blessing: Physique", "{s}"); }
    assert_eq!(fix("Heaven's Blessing: Twofold"), "?Heaven's Blessing: Twofold"); for (s, want) in [("Refincd Qi Pill", "Refined Qi Pill"), ("Refined Pill", "?Refined Pill"), ("Heaven Defying Pill", "?Heaven Defying Pill"), ("Heaven - Defying Pill", "Heaven-Defying Pill"), ("Admin Abuse: 2.5x Drop Luck", "Admin Abuse: 2.5x Drop Luck"), ("Admin Abuse: Gains", "~Admin Abuse: Gains"), ("Admin Abuse: 2.5x Drop", "?Admin Abuse: 2.5x Drop"), ("Server 2x Physiquc", "Server 2x Physique"), ("x", "")] { assert_eq!(fix(s), want, "{s}"); }
    let small = |s: &str| boosts::small(s).unwrap_or_default(); for (s, want) in [("7.75x Qi gain", "7.75x Qi gain"), ("7.75x 0i gain Paused", "7.75x Qi gain"), ("lOx Physiquc gain", "10x Physique gain"), ("2x Qi gain for everyone in this server", "2x Qi gain for everyone in this server"), ("1.5x Qi & Physique gain for everyone in this server", "1.5x Qi & Physique gain for everyone in this server"), ("your sect is 1st", "your sect is 1st"), ("Qi gain", ""), ("7.75x gain", "~7.75x gain")] { assert_eq!(small(s), want, "{s}"); }
}

// ---- The totals ----

const NOON: Time = 20814 * DAY + 12 * HOUR; const MIDNIGHT: Time = 20815 * DAY;
fn watch(t: &mut Totals, from: Time, seconds: i64, kind: Option<&str>) -> Time { for n in 0..=seconds { t.look(from + n * S, kind); } from + seconds * S }
fn day(d: &Day) -> String { let n = |v: Option<f64>| v.map_or("-".into(), |v| format!("{}", (v * 1e6).round() / 1e6)); let r = |v: f64| (v * 10.0).round() / 10.0; format!("{} q{} p{} w{} {}/{}/{}/{}/{} {}>{}={} {}>{}={}{}", &day_text(d.date)[5..], r(d.qi_seconds), r(d.physique_seconds), r(d.watch_seconds), d.stops, d.restarts, d.pills, d.brews, d.rewards, n(d.qi_first), n(d.qi_last), n(d.qi_gained), n(d.physique_first), n(d.physique_last), n(d.physique_gained), if d.sent { " sent" } else { "" }) }
const NOTHING: &str = " q0 p0 w0 0/0/0/0/0 ->-=- ->-=-";
#[test] fn days_of_the_year() { for n in [-800_000, -1, 0, 59, 60, 11_016, 20_513, 20_814, 800_000] { let (y, m, d) = date(n); assert_eq!(days(y, m, d), Some(n)); } assert_eq!(date(20814), (2026, 12, 27)); assert_eq!(days(2026, 2, 29), None); assert_eq!(days(2026, 13, 1), None); }
#[test] fn totals_of_a_day() {
    let none = || Totals::new(None); let mut t = none(); assert_eq!(day(&t.of(NOON)), format!("12-27{NOTHING}")); let at = watch(&mut t, NOON, 60, Some("Qi")); assert_eq!(day(&t.of(at)), "12-27 q60 p0 w60 0/0/0/0/0 ->-=- ->-=-"); let at = watch(&mut t, at, 30, Some("Physique")); let at = watch(&mut t, at, 20, None); t.look(at + 5 * S, Some("Luck")); assert_eq!(day(&t.of(at)), "12-27 q60 p30 w115 0/0/0/0/0 ->-=- ->-=-");
    // Gaps: a slow PC counts, one that slept does not. A clock that is set back takes nothing away.
    let mut t = none(); for (at, want) in [(0, 0.0), (10 * S, 10.0), (20_100, 10.0), (3 * HOUR, 10.0), (3 * HOUR + S, 11.0), (2 * HOUR, 11.0), (2 * HOUR + 2 * S, 13.0)] { t.look(NOON + at, Some("Qi")); assert_eq!(t.of(NOON).qi_seconds, want); }
    for (a, c, before, after) in [(-3000, 5000, 3.0, 5.0), (-2000, 0, 2.0, 0.0), (-6000, 6000, 0.0, 0.0)] { let mut t = none(); t.look(MIDNIGHT + a, Some("Physique")); t.look(MIDNIGHT + c, Some("Physique")); assert_eq!((t.of(NOON).physique_seconds, t.of(MIDNIGHT).physique_seconds), (before, after)); } let mut t = none(); watch(&mut t, MIDNIGHT - 100_500, 200, Some("Qi")); assert_eq!((t.of(NOON).qi_seconds, t.of(MIDNIGHT).qi_seconds), (100.5, 99.5));
    let mut t = none(); t.stopped(NOON); t.stopped(NOON); t.restarted(NOON); t.took(NOON, 3); t.took(NOON, 2); t.took(NOON, 0); t.claimed(NOON, 1); t.claimed(NOON, 0); t.stopped(MIDNIGHT); assert_eq!(day(&t.of(NOON)), "12-27 q0 p0 w0 2/1/5/0/1 ->-=- ->-=-"); assert_eq!(t.last(MIDNIGHT, 4).iter().map(|d| format!("{}:{}", &day_text(d.date)[5..], d.stops)).collect::<Vec<_>>().join(" "), "12-25:0 12-26:0 12-27:2 12-28:1"); assert_eq!((t.last(MIDNIGHT, 0).len(), t.last(MIDNIGHT, -3).len()), (0, 0));
    // The numbers of the profile. A rebirth takes the value away. What came before and after it counts.
    let mut t = none(); t.profile(NOON, None, None); assert_eq!(day(&t.of(NOON)), format!("12-27{NOTHING}")); for (q, p, want) in [(Some(22.0), Some(7.4), "22>22=- 7.4>7.4=-"), (None, Some(7.6), "22>22=- 7.4>7.6=0.2"), (Some(22.0), Some(8.1), "22>22=0 7.4>8.1=0.7"), (Some(3.0), Some(8.1), "22>3=0 7.4>8.1=0.7"), (Some(5.0), Some(8.2), "22>5=2 7.4>8.2=0.8")] { t.profile(NOON, q, p); assert!(day(&t.of(NOON)).ends_with(want), "{} {want}", day(&t.of(NOON))); }
    let mut t = none(); for v in [100.0, 150.0, 0.0, 30.0, 10.0, 11.0] { t.profile(NOON, Some(v), None); } t.profile(NOON, Some(f64::NAN), Some(f64::INFINITY)); t.profile(NOON, Some(-5.0), Some(-1.0)); assert!(day(&t.of(NOON)).ends_with("100>11=81 ->-=-")); t.profile(MIDNIGHT, Some(20.0), None); assert!(day(&t.of(MIDNIGHT)).ends_with("20>20=- ->-=-"));
}
#[test] fn totals_in_a_file() {
    use std::{fs, path::PathBuf}; let folder = std::env::temp_dir().join(format!("dao-totals-{}", std::process::id())); let _ = fs::remove_dir_all(&folder); fs::create_dir_all(&folder).unwrap(); let count = std::cell::Cell::new(0); let fresh = || { count.set(count.get() + 1); folder.join(format!("{}.txt", count.get())) }; let open = |f: &PathBuf| Totals::new(Some(f.clone()));
    let f = fresh(); let mut t = open(&f); assert!(!f.exists()); let at = watch(&mut t, NOON, 30, Some("Qi")); t.took(at, 4); t.claimed(at, 2); t.profile(at, Some(22e27), Some(7.4e27)); t.profile(at, Some(22.123456789e27), Some(8.1e27)); t.stopped(at); assert_eq!(open(&f).of(at), t.of(at));
    t.restarted(at); t.look(at + 5 * S, Some("Qi")); assert_eq!(open(&f).of(at).restarts, 0); watch(&mut t, at + 5 * S, 60, Some("Qi")); assert_eq!(open(&f).of(at).restarts, 1); t.took(at + 70 * S, 1); assert_eq!(open(&f).of(at).pills, 4); t.save(); assert_eq!(open(&f).of(at), t.of(at)); assert_eq!(fs::read_dir(&folder).unwrap().count(), 1);
    let was = fs::metadata(&f).unwrap().modified().unwrap(); sleep(30); t.save(); assert_eq!(fs::metadata(&f).unwrap().modified().unwrap(), was); fn sleep(ms: u64) { std::thread::sleep(std::time::Duration::from_millis(ms)); }
    // How often it writes while it only watches.
    let f = fresh(); let mut t = open(&f); let (mut writes, mut last) = (0, vec![]); for n in 0..600 { t.look(NOON + n * S, Some("Qi")); if let Ok(s) = fs::read(&f) { if s != last { writes += 1; last = s; } } } assert!((9..=11).contains(&writes), "{writes}");
    // A folder that is not there yet, and one that cannot be.
    let f = folder.join("new/deep/days.txt"); open(&f).stopped(NOON); assert_eq!(open(&f).of(NOON).stops, 1); for bad in [Some(folder.clone()), Some("/proc/no/such\0name".into()), Some("".into())] { let mut t = Totals::new(bad); t.stopped(NOON); t.save(); assert_eq!(t.of(NOON).stops, 1); }
    // Broken lines are skipped, the others stay.
    let f = fresh(); let mut t = open(&f); t.stopped(NOON); t.stopped(NOON - DAY); t.took(NOON, 7); t.save(); let whole = fs::read_to_string(&f).unwrap(); assert!(whole.ends_with("\r\n")); let line = whole.lines().find(|l| l.starts_with("2026-12-27")).unwrap().replace("12-27", "12-25");
    for evil in ["garbage".to_string(), "2026-12-26".into(), "2026-13-45 qi=1".into(), line.replace("stops=1", "stops=x"), line.replace("stops=1", "stops=-1"), line.replace("qi=0", "qi=NaN"), line.replace("qi=0", "qi=1E+99"), line[..25].into(), "\0\0\0\0".into(), String::new(), "x".repeat(100_000)] { fs::write(&f, format!("{evil}\r\n{whole}{evil}")).unwrap(); let t = open(&f); assert_eq!((t.of(NOON).stops, t.of(NOON).pills, t.of(NOON - DAY).stops, t.of(NOON - 2 * DAY)), (1, 7, 1, Day { date: 20812, ..Default::default() }), "{evil:.40}"); }
    let mut r = Dice(5); fs::write(&f, (0..5000).map(|_| r.next(256) as u8).collect::<Vec<_>>()).unwrap(); let mut t = open(&f); assert_eq!(t.of(NOON).stops, 0); t.stopped(NOON); assert_eq!(open(&f).of(NOON).stops, 1); fs::write(&f, "").unwrap(); assert_eq!(open(&f).of(NOON).stops, 0);
    // As the earlier program wrote it, and both ways the same.
    let old = "2026-12-27 qi=3780 physique=18720.5 watch=25200 stops=3 restarts=3 pills=7 brews=2 rewards=1 qifirst=2.2E+28 qilast=2.25E+28 qigained=5E+26 physiquefirst=5 physiquelast=1234567 physiquegained=0 sent"; assert_eq!(totals::line(&totals::from(old).unwrap()), old);
    // Sixty days are kept, and a day before all of them deletes none.
    let f = fresh(); let mut t = open(&f); for n in 0..100 { t.stopped(NOON + n * DAY); } t.stopped(0); let t = open(&f); assert_eq!((t.last(NOON + 99 * DAY, 100).iter().filter(|d| d.stops > 0).count(), t.last(NOON + 99 * DAY, 60).iter().filter(|d| d.stops > 0).count()), (60, 60)); let _ = fs::remove_dir_all(&folder);
}
#[test] fn finished_days() {
    let mut t = Totals::new(None); assert_eq!(t.finished(NOON), None); watch(&mut t, NOON, 300, Some("Qi")); assert_eq!(t.finished(NOON + 5 * HOUR), None); let d = t.finished(MIDNIGHT).unwrap(); assert_eq!(day(&d), "12-27 q300 p0 w300 0/0/0/0/0 ->-=- ->-=-"); assert!(t.finished(MIDNIGHT + S).is_some()); t.sent(&d); assert_eq!(t.finished(MIDNIGHT + 9 * HOUR), None); assert!(t.of(NOON).sent && !d.sent);
    for n in [1, 2, 3, 10] { let mut t = Totals::new(None); t.stopped(NOON); assert_eq!(t.finished(NOON + n * DAY).is_some(), n < 3); assert_eq!(t.of(NOON).sent, n > 2); } let mut t = Totals::new(None); t.stopped(NOON - DAY); t.stopped(NOON); let d = t.finished(MIDNIGHT).unwrap(); assert_eq!(d.date, 20814); t.sent(&d); assert_eq!(t.finished(MIDNIGHT).unwrap().date, 20813); let mut t = Totals::new(None); t.stopped(NOON + 3 * DAY); assert_eq!(t.finished(NOON), None);
    for (n, kind, some) in [(40, Some("Qi"), false), (90, None, true)] { let mut t = Totals::new(None); watch(&mut t, NOON, n, kind); assert_eq!(t.finished(MIDNIGHT).is_some(), some); } let mut t = Totals::new(None); t.profile(NOON, Some(5.0), Some(5.0)); assert_eq!(t.finished(MIDNIGHT), None); t.profile(NOON, Some(6.0), Some(5.0)); assert!(t.finished(MIDNIGHT).is_some());
}
#[test] fn cards_about_a_day() {
    for (n, want) in [(1.3e27, "1.3Oc"), (459.9e21, "459.9Sx"), (12.5e9, "12.5B"), (4e27, "4Oc"), (220e27, "220Oc"), (0.0, "0"), (0.01, "0"), (7.0, "7"), (999.0, "999"), (1000.0, "1K"), (1049.0, "1K"), (1050.0, "1.1K"), (999949.0, "999.9K"), (999950.0, "1M"), (3e12, "3T"), (3.2e15, "3.2Qa"), (3e18, "3Qi"), (3e24, "3Sp"), (3e30, "3No"), (3e33, "3Dc"), (5e36, "5000Dc"), (-1.3e27, "-1.3Oc"), (8.1e27 - 7.4e27, "700Sp"), (f64::NAN, "?"), (f64::INFINITY, "?")] { assert_eq!(profile::short(n), want); }
    let full = || Day { date: 20814, physique_seconds: 18760.0, qi_seconds: 3780.0, watch_seconds: 25200.0, stops: 3, restarts: 3, pills: 7, brews: 2, rewards: 1, qi_gained: Some(4e27), physique_gained: Some(1.3e27), ..Default::default() };
    let card = |d: &Day| { let c = json(&totals_card::card(d, MIDNIGHT + 5 * S, plain)); let c = c.get("embeds").list()[0].clone(); assert_eq!(c.get("timestamp").text(), "2026-12-28T00:00:05Z"); format!("{} / {}", c.get("title").text(), c.get("description").text().replace('\n', " / ")) };
    assert_eq!(card(&full()), "📅 Your Day: December 27 / **Trained:** Physique 5 h 12 min, Qi 1 h 03 min / **Gained:** Physique +1.3Oc, Qi +4Oc / **Pills Taken:** 7 / **Stops:** 3, started again 3 times / **Brews:** 2 / **Rewards Claimed:** 1");
    let mut d = Day { date: 20814, qi_seconds: 3780.0, watch_seconds: 25200.0, ..Default::default() }; assert_eq!(card(&d), "📅 Your Day: December 27 / **Trained:** Qi 1 h 03 min / **Pills Taken:** none / **Stops:** none"); d.stops = 1; assert!(card(&d).ends_with("**Stops:** 1, not started again")); d.restarts = 1; assert!(card(&d).ends_with("**Stops:** 1, started again 1 time"));
    let mut d = full(); d.qi_gained = Some(0.0); assert!(card(&d).contains("**Gained:** Physique +1.3Oc / ")); d.physique_gained = Some(0.0); assert!(!card(&d).contains("Gained")); for (q, p, w, want) in [(25200.0, 18760.0, 25200.0, "Qi 7 h 00 min, Physique 5 h 12 min / "), (0.0, 0.0, 25200.0, "nothing in 7 h 00 min / "), (0.0, 0.0, 0.0, "nothing / "), (59.0, 86400.0, 0.0, "Physique 24 h 00 min / "), (59.0, 0.0, 0.0, "Qi under 1 min / ")] { d.qi_seconds = q; d.physique_seconds = p; d.watch_seconds = w; assert!(card(&d).contains(&format!("**Trained:** {want}")), "{}", card(&d)); }
}

// ---- The clock of the rewards ----

fn rewards_at(day: i64, hour: i64, minute: i64, second: i64) -> Time { (20787 + day) * DAY + hour * HOUR + minute * M + second * S }
fn claimed(day: i32, took: &str, hours: f64, playtime: bool, resets: Option<Span>) -> RewardVisit { RewardVisit { opened: true, daily: true, day, playtime, played: Some(of_seconds(hours * 3600.0)), resets, took: reward_trip::NAMES.into_iter().filter(|n| took.split(',').any(|t| t == *n)).collect() } }
#[test] fn rewards_clock() {
    let at = rewards_at; let d = at(27, 4, 0, 0); let fresh = || { let mut r = Rewards::new(plain); r.set(true); r }; let kept = |line: &str| { let mut r = Rewards::new(plain); r.remember(line); r.set(true); r }; let unix = |t: Time| format!("<t:{0}:t> (<t:{0}:R>)", t / 1000); assert_eq!(at(27, 0, 0, 0) / 1000, 1798329600);
    let mut r = Rewards::new(plain); assert!(!r.due(d, true) && !r.on() && r.words(d).is_empty()); r.set(true); assert!(r.on() && r.due(d, true) && !r.due(d, false)); assert_eq!(r.words(d), "WAITING"); assert_eq!(r.memory(), ""); r.played(d); assert!(!r.due(d + 9 * S, true) && r.due(d + 11 * S, true));
    let s = r.done(d, Some(&claimed(1, "5 min,10 min", 0.75, false, None))).unwrap(); assert!(s.contains(&format!("**Daily:** Day 1\\n**Playtime:** 5 min, 10 min\\n**Next:** the other playtime rewards, {}\\n**New rewards:** {}", unix(at(27, 6, 16, 0)), unix(at(28, 0, 0, 0)))) && s.contains("🎁 Rewards Claimed") && !s.contains("<@"), "{s}");
    assert!(!r.due(d + 135 * M, true) && r.due(d + 136 * M, true)); assert_eq!((r.words(d), r.words(d + 75 * M + 30 * S), r.words(d + 3 * HOUR)), ("NEXT IN 2:16".into(), "NEXT IN 1:01".into(), "WAITING".into())); assert_eq!(r.memory(), "2026-12-27 daily next 2026-12-27T06:16:00Z"); let mut o = kept(&r.memory()); assert!(!o.due(d + 135 * M, true) && o.due(d + 136 * M, true)); assert_eq!(o.memory(), r.memory());
    r.set(false); assert!(r.words(d).is_empty() && !r.due(d + 3 * HOUR, true)); r.set(true); assert!(!r.due(d + 20 * M, true)); assert_eq!(r.words(d), "NEXT IN 2:16"); let s = r.done(d + 136 * M, Some(&claimed(0, "3 hours", 3.02, true, None))).unwrap(); assert!(s.contains("\"description\":\"**Playtime:** 3 hours\\n**New rewards:**"), "{s}"); assert_eq!(r.words(d + 137 * M), "ALL CLAIMED"); assert_eq!(r.memory(), "2026-12-27 daily playtime");
    for n in 3..20 { assert!(!r.due(d + n * HOUR, true)); } r.set(false); r.set(true); assert!(!r.due(d + 8 * HOUR, true)); let mut o = kept(&r.memory()); assert!(!o.due(d + 8 * HOUR, true)); assert_eq!(o.words(d + 8 * HOUR), "ALL CLAIMED"); assert!(!o.due(at(28, 0, 0, 5), true) && o.due(at(28, 0, 0, 21), true)); assert_eq!(o.words(at(28, 0, 0, 21)) + &o.memory(), "WAITING");
    assert!(o.done(at(28, 0, 1, 0), Some(&claimed(2, "", 0.01, false, None))).is_some()); assert_eq!(o.words(at(28, 0, 1, 0)), "NEXT IN 3:01"); assert!(!o.due(at(28, 3, 0, 0), true) && o.due(at(28, 3, 2, 0), true));
    // Not so long any more: the reset comes first.
    let mut r = fresh(); let s = r.done(at(27, 22, 30, 0), Some(&claimed(0, "5 min", 0.1, false, None))).unwrap(); assert!(!s.contains("**Next:**")); assert_eq!(r.words(at(27, 22, 30, 0)), "NEXT IN 1:31"); assert!(!r.due(at(27, 23, 59, 0), true) && r.due(at(28, 0, 1, 0), true)); let mut r = fresh(); assert_eq!(r.done(d, Some(&claimed(0, "", 2.99, false, None))), None); assert!(!r.due(d + 4 * M, true) && r.due(d + 5 * M, true));
    // The user comes back.
    let mut r = fresh(); r.later(d); assert!(!r.due(d + 59 * S, true) && r.due(d + M, true)); r.later(d); assert!(r.due(d + M, true)); r.later(d); assert!(!r.due(d + 29 * M, true) && r.due(d + 30 * M, true)); r.later(d); assert!(r.due(d + M, true)); r.later(d); r.later(d); r.set(false); r.set(true); assert!(r.due(d, true));
    // What cannot be read.
    for none in [None, Some(RewardVisit::default())] { let mut r = fresh(); let v = none.as_ref(); assert_eq!(r.done(d, v), None); assert_eq!(r.words(d), "CANNOT READ"); assert!(!r.due(d + 9 * M, true) && r.due(d + 10 * M, true)); r.done(d, v); assert!(r.due(d + 10 * M, true)); r.done(d, v); assert!(!r.due(d + 59 * M, true) && r.due(d + 60 * M, true)); r.done(d, v); assert!(!r.due(d + 59 * M, true) && r.due(at(28, 0, 1, 0), true)); assert_eq!(r.words(at(28, 0, 1, 0)), "WAITING"); }
    let mut r = fresh(); r.done(d, None); r.set(false); r.set(true); assert!(r.due(d, true)); assert_eq!(r.words(d), "WAITING"); let mut r = fresh(); let mut v = claimed(0, "5 min", 1.0, false, None); v.daily = false; assert!(r.done(d, Some(&v)).is_some() && r.due(d + 10 * M, true)); assert_eq!(r.memory(), ""); let mut v = claimed(1, "", 1.0, false, None); v.played = None; r.done(d, Some(&v)); assert!(r.due(d + 10 * M, true)); r.done(d, Some(&claimed(0, "", 4.0, false, None))); assert!(!r.due(d + 59 * M, true)); assert_eq!(r.memory(), "2026-12-27 daily");
    // The clock of this PC runs one minute ahead: there it is a new day already, in the game not yet.
    let early = at(28, 0, 0, 21); let mut r = kept("2026-12-27 daily playtime"); assert!(r.due(early, true)); assert_eq!(r.done(early, Some(&claimed(0, "", 24.0, true, Some(39 * S)))), None); assert_eq!(r.memory(), ""); assert!(!r.due(early + 60 * S, true) && r.due(early + 3 * M, true)); r.done(early + 3 * M, Some(&claimed(2, "", 0.0, false, Some(1437 * M)))); assert!(r.memory().starts_with("2026-12-28 daily next"));
    let mut r = fresh(); assert_eq!(r.done(early, Some(&claimed(0, "", 24.0, true, None))), None); assert_eq!(r.memory(), ""); assert!(r.due(early + 10 * M, true));
    // It runs behind: the game has a new day already. A misread time of the game is not believed.
    let mut r = fresh(); r.done(at(27, 23, 58, 0), Some(&claimed(2, "", 0.0, false, Some(23 * HOUR + 59 * M)))); assert!(r.memory().starts_with("2026-12-28 daily next 2026-12-28T02:59"), "{}", r.memory()); assert!(!r.due(at(28, 0, 1, 0), true) && r.due(at(28, 3, 0, 0), true)); let mut r = fresh(); r.done(d, Some(&claimed(1, "", 1.0, false, Some(10 * HOUR)))); assert!(r.memory().starts_with("2026-12-27 daily"));
    for line in ["", "x", "2026-12-27", "2026-13-40 daily", "2026-12-27 daily next", "2026-12-27 daily next soon", "2026-12-27 daily next 2027-05-01T00:00:00Z", "2026-12-27 daily\n", "2099-01-01 daily playtime", "2020-01-01 daily playtime"] { let mut r = kept(line); assert!(r.due(d, true), "{line}"); assert_eq!(r.memory(), "", "{line}"); }
    assert!(kept("2026-12-27 daily").due(d, true)); assert!(rewards::note(&RewardVisit { opened: true, daily: true, day: -1, ..Default::default() }, None, d).unwrap().contains("**Daily:** claimed\\n**New")); assert_eq!(rewards::note(&claimed(0, "", 4.0, true, None), None, d), None);
    // A PC that is an hour ahead of UTC: the day of the game begins at one o'clock there.
    let mut r = Rewards::new(|_| HOUR); r.remember("2026-12-27 daily playtime"); r.set(true); assert!(!r.due(at(28, 0, 30, 0), true) && r.due(at(28, 1, 0, 21), true));
}

// ---- The ways, in the painted games ----

const TOUR: &str = "list play journey character profile play"; const THERE: &str = "journey character bag misc bag alchemy bag pouch book pills play";
#[test] fn tours() {
    let mut m = Menus::new(1.0, false); let t = m.go().unwrap(); assert_eq!(m.way(), TOUR); assert_eq!(m.lost(), 0); let s = t.stats.unwrap(); assert_eq!((s.w, s.h), (650, 925)); let mut m = Menus::new(1.0, false); m.journey = false; m.page = 2; m.go(); assert_eq!(m.way(), "list play character profile play");
    // The performance bar of Roblox lies over the title of the list, or nothing of it can be read but its button: it is closed again.
    for (bar, blank) in [(true, false), (false, true)] { let mut m = Menus::new(1.0, false); m.bar = bar; m.blank = blank; m.go(); assert_eq!(m.way(), TOUR, "{bar} {blank}"); }
    for (at, way) in [("list", "play journey character profile play"), ("profile", "play list play")] { let mut m = Menus::at(at, false); assert!(m.go().unwrap().stats.is_some()); assert_eq!(m.way(), way); }
    let mut m = Menus::new(1.0, false); m.no_more = true; let t = m.go().unwrap(); assert!(t.boosts.is_none() && t.stats.is_some()); assert_eq!(m.way(), "journey character profile play"); let mut m = Menus::new(1.0, false); m.no_more = true; m.stuck = true; assert!(m.go().unwrap().stats.is_none()); assert_eq!(m.at, "play");
    for n in 1..6 { let mut m = Menus::new(1.0, false); m.stop = n; assert!(m.go().is_none(), "the user comes back at press {n}"); assert!(m.presses <= n + 1); }
    let black = Picture::new(1920, 1040, [0; 3]); assert!(trip::dots(&black).is_none() && trip::more(&black).is_none());
}
#[test] fn leftovers_are_closed() {
    for at in ["list", "journey", "character", "profile", "play"] { let mut m = Menus::at(at, false); assert!(m.tidy(), "{at}"); assert_eq!(m.at, "play", "{at}"); assert!(m.presses <= 3, "{at} {}", m.presses); } let mut m = Menus::at("list", false); m.stop = 0; assert!(!m.tidy()); assert_eq!(m.at, "list");
    for at in ["bag", "bag misc", "pouch", "book", "pills", "garden", "runs", "ask", "ask body", "ask fortune", "cauldron"] { let p = Pouch::new(1.0, false).with(|g| { g.at = at.into(); g.three = at == "ask fortune"; }); assert!(p.tidy(), "{at}"); assert_eq!(p.g().at, "play", "{at}"); assert_eq!(p.g().asked, 0, "{at}"); }
}
fn mine() -> Pouch { Pouch::new(1.0, false).add("Qi", 10.0, 37.5, 3).add("Physique", 10.0, 31.5, 2).add("Physique", 9.1, 45.0, 4).add("Physique", 9.1, 37.5, 4).add("Qi", 9.1, 37.5, 4).add("Physique", 9.1, 30.0, 6).add("Qi", 9.1, 30.0, 36).add("Qi", 7.75, 45.0, 3).grade("Qi", 12.0, 60.0, 5, "Primordial").grade("Qi", 3.0, 30.0, 5, "Heaven") }
/// One visit with a new plan: what was taken, and what came out of it.
fn once(p: &Pouch, kind: &str, w: PillWishes) -> (String, PillVisit) { let v = p.go(kind, &mut PillPlan::with(w)).expect("nobody came back"); (p.g().took.clone(), v) }
#[test] fn pouches() {
    let w = PillWishes::default(); let p = mine(); let mut plan = PillPlan::default(); let v = p.go("Qi", &mut plan).unwrap(); assert_eq!(p.g().took, "Q7.8 Q7.8 Q7.8 Q9.1 Q9.1 Q9.1 Q10.0"); assert_eq!((v.now.unwrap().left, v.took(), v.wait), (minutes(219.75), 7, Some(minutes(219.75)))); assert_eq!(p.way(), THERE); assert_eq!(p.lost(), 0);
    p.g().took.clear(); p.g().qi.left = 50 * M; let v = p.go("Qi", &mut plan).unwrap(); assert_eq!((p.g().took.as_str(), v.wait), ("", Some(50 * M))); p.g().qi = Running::default(); p.go("Qi", &mut plan); assert_eq!(p.g().took, "Q9.1 Q9.1 Q9.1 Q9.1 Q9.1 Q9.1 Q9.1 Q10.0");
    let p = mine().with(|g| g.qi = on(9.1, 230.0)); let mut plan = PillPlan::default(); let v = p.go("Qi", &mut plan).unwrap(); assert_eq!((p.g().took.as_str(), v.wait), ("", Some(5 * M + S))); p.g().qi.left = 200 * M; let v = p.go("Qi", &mut plan).unwrap(); assert_eq!((p.g().took.as_str(), v.wait), ("Q10.0", Some(minutes(217.5))));
    let (t, _) = once(&mine(), "Physique", w); assert!(!t.contains('Q') && t.starts_with("P9.1 P9.1"), "{t}"); let p = Pouch::new(1.0, false).grade("Qi", 12.0, 60.0, 5, "Primordial"); let (t, v) = once(&p, "Qi", w); assert!(t.is_empty() && v.wait.is_none() && !v.refused); assert_eq!(p.g().at, "play");
}
#[test] fn pouches_that_stop() {
    let w = PillWishes::default(); let p = mine().with(|g| g.deaf = true); let (t, v) = once(&p, "Qi", w); assert!(v.refused && t.is_empty()); assert_eq!(p.g().at, "play"); let (t, v) = once(&mine().with(|g| g.shop = true), "Qi", w); assert!(v.now.is_none() && t.is_empty()); let p = mine().with(|g| g.silent = true); let (_, v) = once(&p, "Qi", w); assert!(v.now.is_none()); assert_eq!(p.g().at, "play");
    for n in 1..20 { let p = mine().with(|g| g.stop = n); assert!(p.go("Qi", &mut PillPlan::default()).is_none(), "the user comes back at press {n}"); assert!(p.g().presses <= n + 1); }
}
#[test] fn other_pills_rest() {
    let w = PillWishes::default(); let two = |q, b| Pouch::new(1.0, false).with(|g| { g.qi = runs(7.75, 153.5, q); g.physique = runs(10.0, 17.0, b); });
    for (q, b, kind, want, way) in [(false, false, "Qi", (false, true, Some((10.0, 17.0))), "runs body play"), (false, false, "Physique", (true, false, Some((7.75, 153.5))), "runs paused play"), (true, false, "Qi", (false, true, Some((10.0, 17.0))), "paused ask runs body play"), (false, true, "Physique", (true, false, Some((7.75, 153.5))), "body ask body runs paused play"), (false, true, "Qi", (false, true, None), "")] {
        let p = two(q, b); let (_, v) = once(&p, kind, w); let g = p.g(); assert_eq!((g.qi.paused, g.physique.paused, v.rested.map(|r| (r.times, r.left as f64 / 60000.0))), want); assert_eq!(g.at, "play"); assert_eq!(g.way.join(" "), format!("{THERE} {way}").trim()); assert!(!v.now.unwrap().paused);
    }
    let p = two(false, false).with(|g| g.both = true); let (_, v) = once(&p, "Qi", w); assert!(!p.g().qi.paused && !p.g().physique.paused && v.rested.is_none()); let p = two(false, false).with(|g| g.physique = Running::default()); once(&p, "Qi", w); assert_eq!(p.way(), THERE); for n in 10..13 { let p = two(false, false).with(|g| g.stop = n); assert!(p.go("Qi", &mut PillPlan::default()).is_none()); assert!(p.g().presses <= n + 1); }
}
#[test] fn pouches_with_choices() {
    let (sleep, lower) = (wish(|w| w.sleep = true), wish(|w| w.lower = true)); let (t, v) = once(&mine().with(|g| g.qi = on(7.75, 202.0)), "Qi", sleep); assert_eq!((t.as_str(), v.rests), ("Q9.1", true)); let (t, v) = once(&Pouch::new(1.0, false).add("Qi", 10.0, 37.5, 3), "Qi", sleep); assert!(t.is_empty() && v.kept && !v.refused);
    let p = Pouch::new(1.0, false).add("Qi", 10.0, 37.5, 3).add("Qi", 9.1, 30.0, 1).grade("Qi", 5.85, 45.0, 2, "Heaven").grade("Qi", 3.0, 30.0, 2, "Heaven").grade("Qi", 12.0, 60.0, 5, "Primordial"); let (t, v) = once(&p, "Qi", lower); assert_eq!(t.replace("5.8", "5.9"), "Q3.0 Q3.0 Q5.9 Q5.9 Q9.1 Q10.0 Q10.0"); assert!(!v.refused && v.rests); let qi = p.g().qi; assert_eq!((qi.times, qi.left / M), (10.0, 163));
    let (t, v) = once(&Pouch::new(1.0, false).grade("Qi", 5.85, 45.0, 2, "Heaven").grade("Qi", 3.0, 30.0, 2, "Heaven"), "Qi", lower); assert!(t.is_empty() && v.wait.is_none());
    // A real pouch has many weak pills. One look at each kind of picture is enough, not one at each pill.
    let w = PillWishes::default(); let full = || { let mut p = Pouch::new(1.0, false).add("Qi", 10.0, 37.5, 3).add("Qi", 9.1, 30.0, 36).add("Qi", 7.25, 30.0, 3); for (t, a) in [(5.85, 34.5), (4.6, 40.5), (3.05, 12.0), (2.35, 12.0), (2.35, 10.0), (1.9, 10.0)] { p = p.grade("Qi", t, a, 1, "Heaven"); } p }; let round = "Q7.2 Q7.2 Q7.2 Q9.1 Q9.1 Q9.1 Q9.1 Q9.1 Q10.0";
    let p = full(); assert_eq!(once(&p, "Qi", w).0, round); assert!(p.g().lines <= 5, "{}", p.g().lines); let p = full().with(|g| g.bare = true); assert_eq!(once(&p, "Qi", w).0, round); assert!(p.g().lines >= 8); let p = full().with(|g| g.qi = on(7.75, 153.5)); let (t, v) = once(&p, "Qi", w); assert_eq!((t.as_str(), v.refused), ("Q9.1 Q9.1 Q9.1 Q10.0", false)); assert!(p.g().lines <= 3);
}
/// One look at which the grade cannot be read changes nothing. A grade that the app cannot read is left out, and the round goes on.
#[test] fn pouches_in_fog() {
    for lower in [false, true] { let w = wish(|w| w.lower = lower); let some = || Pouch::new(1.0, false).add("Physique", 9.1, 45.0, 3).grade("Physique", 5.85, 45.0, 2, "Heaven"); let p = some(); let clear = once(&p, "Physique", w).0; let reads = p.g().reads; assert!(reads > 10 && !clear.is_empty()); for k in 1..=reads { assert_eq!(once(&some().with(|g| g.fog = k), "Physique", w).0, clear, "look {k}"); }
        let known = once(&mine(), "Physique", w).0; let (t, v) = once(&mine().grade("Physique", 3.85, 15.0, 1, "?"), "Physique", w); assert_eq!((t, v.refused), (known, false)); }
    // The game does not react: the old time alone is no proof that it took the pill.
    let w = PillWishes::default(); let (_, v) = once(&Pouch::new(1.0, false).add("Physique", 10.0, 37.5, 2).with(|g| { g.physique = on(7.75, 225.0); g.deaf = true; }), "Physique", w); assert!(v.refused && v.took() == 0);
    let (_, v) = once(&Pouch::new(1.0, false).add("Physique", 9.1, 30.0, 2), "Physique", w); let card = notice::pills("Physique", &v, false, "").unwrap(); assert!(card.contains("Your pouch has no more of them.") && !card.contains("One of the strongest"), "{card}");
}
/// Now and then one look cannot be read. That must not end the visit, or leave a menu open.
#[test] fn pouches_with_a_blind_look() {
    let (mut k, mut all) = (1, 1); while k <= all { let p = Pouch::new(1.0, false).add("Qi", 7.75, 45.0, 1).add("Physique", 10.0, 30.0, 1).with(|g| { g.qi = runs(7.75, 170.0, true); g.physique = on(10.0, 17.0); g.blind = k; }); let t = once(&p, "Qi", PillWishes::default()).0; let g = p.g(); all = all.max(g.looks); assert_eq!((t.as_str(), g.qi.paused, g.physique.paused, g.at.as_str()), ("Q7.8", false, true, "play"), "look {k}"); k += 1; } assert!(all > 20);
}
#[test] fn gardens() {
    let page = |times: &[f64]| Some(GardenPage { growing: 10, ready: 0, times: times.iter().map(|t| minutes(*t)).collect() }); let p = Pouch::new(1.0, false); let g = p.weed(page(&[431.0, 432.0])).unwrap().page.unwrap(); assert!(g.growing == 10 && g.times.len() >= 2); assert_eq!(p.way(), "journey character bag misc bag alchemy bag pouch book garden play"); assert_eq!(p.lost(), 0);
    // Who stands at a cauldron gets the brewing screen in place of the pouch. Its button "Book" opens the same book.
    for (f, some, read) in [((|g| g.cauldron = true) as fn(&mut pretend::Game), true, true), (|g| { g.cauldron = true; g.no_book = true; }, false, false), (|g| g.slow = 11, true, true), (|g| g.stuck = true, false, false), (|_| {}, false, false)] { let p = Pouch::new(1.0, false).with(f); assert_eq!(p.weed(if some { page(&[431.0]) } else { None }).unwrap().page.is_some(), read); assert_eq!(p.g().at, "play", "{}", p.way()); }
    for n in 1..9 { let p = Pouch::new(1.0, false).with(|g| g.stop = n); assert!(p.weed(page(&[5.0])).is_none(), "the user comes back at press {n}"); assert!(p.g().presses <= n + 1); }
}

const ALL: &str = "5 min,10 min,15 min,30 min,45 min,1 hour,90 min,2 hours,3 hours";
fn sum(g: &mut Prizes) -> String { let Some(v) = g.go() else { return "null".into(); }; let t = |t: Option<Span>| t.map_or("?".into(), |t| format!("{:02}:{:02}", t / HOUR, t / M % 60)); format!("{}{} {} {}{} {} {} | {}", if v.opened { "opened" } else { "closed" }, if v.daily { " daily" } else { "" }, v.day, v.took.join(","), if v.playtime { " all" } else { "" }, t(v.played), t(v.resets), g.way.join(" ")) }
fn whole() -> String { format!("opened daily 1 {ALL} all 04:03 19:56 | journey daily playtime play") }
#[test] fn prizes() {
    for (size, percent) in [(1.0, 1.0), (1.25, 1.0), (1.0, 0.8), (1.0, 1.2)] {
        let new = || Prizes::new(size, percent); let what = format!("size {size}, {percent}"); let mut g = new(); assert_eq!(sum(&mut g), whole(), "{what}"); assert_eq!((g.lost(), g.pressed, g.asked, g.presses), (0, [1; 9], 1, 14), "{what}");
        let mut g = new().with(|g| { g.menu = "character"; g.ready = false; g.rows = lines("sssssssss"); g.first = "playtime"; g.down = 300.0; g.after = "journey"; }); assert_eq!(sum(&mut g), "opened daily 0  all 04:03 19:56 | character journey playtime daily playtime journey play", "{what}"); assert_eq!((g.asked, g.pressed), (0, [0; 9]));
        let mut g = new().with(|g| { g.played = "Played today: 1h 12m · Resets in 22h 48m"; g.rows = lines("ssrrrrddd"); }); assert_eq!(sum(&mut g), "opened daily 1 15 min,30 min,45 min,1 hour 01:12 22:48 | journey daily playtime play", "{what}");
    }
    for n in 1..15 { let mut g = Prizes::new(1.0, 1.0).with(|g| g.stop = n); assert_eq!(sum(&mut g), "null", "the user comes back at press {n}"); assert!(g.presses <= n + 1); }
}
#[test] fn prizes_in_odd_games() {
    let new = |f: fn(&mut Prizes)| Prizes::new(1.0, 1.0).with(f); let mut g = new(|g| g.stuck = true); assert_eq!((sum(&mut g).as_str(), g.presses), ("closed 0  ? ? | ", 1)); assert_eq!(sum(&mut new(|g| g.shut = true)), "closed 0  ? ? | journey play"); let mut g = new(|g| g.deaf = true); assert_eq!(sum(&mut g), "opened daily 1  04:03 19:56 | journey daily playtime play"); assert_eq!((g.pressed[0], g.pressed.iter().sum::<u32>()), (2, 2));
    let mut g = new(|g| g.deaf_daily = true); assert_eq!(sum(&mut g), format!("opened 0 {ALL} all 04:03 19:56 | journey daily playtime play")); assert_eq!(g.asked, 2); let mut g = new(|g| g.lag = 3); assert_eq!(sum(&mut g), whole()); assert_eq!((g.pressed, g.asked), ([1; 9], 1)); assert_eq!(sum(&mut new(|g| g.at = "daily".into())), whole().replace("journey daily ", "")); assert_eq!(sum(&mut new(|g| g.at = "journey".into())), whole().replace("journey ", ""));
    assert_eq!(sum(&mut new(|g| g.sparks = true)), whole()); let mut g = new(|g| g.blank = true); assert_eq!(sum(&mut g), "opened daily 1  04:03 19:56 | journey daily playtime play"); assert_eq!(g.pressed, [0; 9]);
    for c in ["p", "b", "d"] { let mut g = new(|g| { g.played = "Played today: 7m · Resets in 23h 52m"; g.day = 4; }); g.rows = lines(&format!("r{}", c.repeat(8))); assert_eq!(sum(&mut g), "opened daily 4 5 min 00:07 23:52 | journey daily playtime play", "{c}"); }
    assert_eq!(sum(&mut new(|g| { g.played = "Played today: 0m · Resets in 23h 59m"; g.rows = lines("ddddddddd"); g.day = 7; })), "opened daily 7  00:00 23:59 | journey daily playtime play"); assert_eq!(sum(&mut new(|g| { g.played = "Played today: 3h 0m · Resets in 20h 59m"; g.rows = lines("ssssssssr"); g.ready = false; })), "opened daily 0 3 hours all 03:00 20:59 | journey daily playtime play"); assert!(!new(|g| { g.rows = lines("ssssssssd"); g.ready = false; }).go().unwrap().playtime);
    // The list went up by one row after a press at its lower end, and a spark covered a button.
    let mut g = new(|g| { g.rows = lines("sssssssrr"); g.sparks = true; g.ready = false; }); assert_eq!(sum(&mut g), "opened daily 0 2 hours,3 hours all 04:03 19:56 | journey daily playtime play"); assert_eq!(g.pressed.iter().sum::<u32>(), 2); let mut g = new(|g| { g.rows = lines("sssssssrr"); g.cover = Some(7); g.ready = false; }); assert_eq!(sum(&mut g), "opened daily 0 3 hours 04:03 19:56 | journey daily playtime play"); assert_eq!(g.pressed[7], 0);
    for (jump, lag) in [(1, 0), (-1, 0), (2, 0), (1, 5)] { let mut g = new(|_| {}); g.jump = jump; g.lag = lag; assert_eq!(sum(&mut g), whole(), "{jump} {lag}"); assert_eq!(g.pressed, [1; 9]); } let mut g = new(|g| { g.rows = lines("ssssssssr"); g.deaf = true; g.ready = false; }); assert_eq!(sum(&mut g), "opened daily 0  04:03 19:56 | journey daily playtime play"); assert_eq!(g.pressed[8], 2);
    for n in 1..25 { let mut g = new(|g| g.rows = lines("sssssrrrr")); g.blind = n; assert_eq!(sum(&mut g), "opened daily 1 1 hour,90 min,2 hours,3 hours all 04:03 19:56 | journey daily playtime play", "look {n} shows nothing"); }
}

// ---- The profile, with made-up numbers ----

/// A page like the profile: numbers in the letters of the game below "Qi" and "Physique", and a reader that says this about each of them.
struct Said { qi: Vec<&'static str>, physique: Vec<&'static str>, words: bool }
impl Words for Said { fn words(&mut self, p: &Picture) -> Vec<Word> { let k = p.w as f64 / 650.0; let w = |t: &str, x: f64, y: f64| Word { text: t.into(), at: Rect::new((x * k) as i32, (y * k) as i32, 50, 18) }; if self.words { vec![w("Physique", 393.0, 290.0), w("Spirit", 153.0, 369.0), w("Stones", 209.0, 369.0), w("Physique", 393.0, 600.0)] } else { vec![w("Physique", 393.0, 290.0)] } } }
impl crate::gains::Eyes for Said { fn lines(&mut self, p: &Picture) -> Vec<String> { let all = if rgb(p, p.w - 30, 30).2 > 206 { &self.qi } else { &self.physique }; all.iter().map(|s| s.to_string()).collect() } }
fn numbers(qi: &str, physique: &str) -> Picture { let mut c = Canvas(Picture::new(650, 920, [212, 228, 236])); c.fill(380, 280, 560, 360, (236, 228, 200)); let mut p = c.0; for (t, x) in [(qi, 157.0), (physique, 397.0)] { boosts::write(&mut p, t, 27.0, x, 339.0); } p }
#[test] fn numbers_of_the_profile() {
    let read = |p: &Picture, qi: &[&'static str], physique: &[&'static str]| profile::read(&mut Said { qi: qi.to_vec(), physique: physique.to_vec(), words: true }, p); let p = numbers("56Oc", "3.4T");
    // The reader takes the capital O for a zero. The shapes tell that it is none.
    assert_eq!(read(&p, &["Qi", "560c"], &["Physique", "3.4T"]), (Some(56e27), Some(3.4e12))); assert_eq!(read(&p, &["Qi", "56Oc"], &["Physique", "3,4T"]), (Some(56e27), Some(3.4e12))); assert_eq!(read(&numbers("560Oc", "7Dc"), &["Qi", "5600c"], &["Physique", "7Dc"]), (Some(560e27), Some(7e33)));
    // What does not fit to the shapes, has no ending or stands below another word is not believed.
    for (qi, physique) in [(vec!["Qi", "5600c"], vec!["Physique", "34T"]), (vec!["Qi", "5.6Oc"], vec!["Physique", "3.4"]), (vec!["560c"], vec!["3.4T"]), (vec!["Luck", "560c"], vec!["Qi", "3.4T"]), (vec!["Qi", "56Dc"], vec!["Physique", "3.4Sx"]), (vec!["Qi"], vec![])] { assert_eq!(read(&p, &qi, &physique), (None, None), "{qi:?} {physique:?}"); }
    // Two that say something else each time, and a number whose beginning or end is hidden.
    assert_eq!(read(&numbers("12Oc", "3.4T"), &["Qi", "12Oc", "72Oc"], &["Physique", "3.4T"]), (None, Some(3.4e12))); for x in [150, 176, 190] { let mut c = Canvas(numbers("56Oc", "3.4T")); c.fill(x, 312, x + 20, 348, (236, 228, 212)); assert_eq!(read(&c.0, &["Qi", "560c"], &["Physique", "3.4T"]).0, None, "hidden at {x}"); }
    assert_eq!(profile::read(&mut Said { qi: vec!["Qi", "560c"], physique: vec![], words: false }, &p), (None, None)); for (w, h) in [(650, 920), (20, 20), (1, 1)] { assert_eq!(read(&Picture::new(w, h, [0; 3]), &["Qi", "560c"], &[]), (None, None)); }
}
