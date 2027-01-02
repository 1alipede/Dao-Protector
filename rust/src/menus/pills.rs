//! Which pill to take next, and when to visit the pill page.
use super::{in_seconds, of_seconds, At, Boost, Span, HOUR, LONG_AGO};
use crate::contract::PillWishes;
use crate::rules::{Time, MINUTE, SECOND};
use std::collections::HashMap;

/// One kind of pill that works right now, from the box "Running now" of the pill page.
#[derive(Clone, Copy, PartialEq, Debug, Default)]
pub struct Running { /** How many times the gain, 0 when no pill works. */ pub times: f64, pub left: Span, pub paused: bool }

/// One line of the list on the pill page.
#[derive(Clone, PartialEq, Debug)]
pub struct PillRow {
    /// "Qi" or "Physique".
    pub kind: &'static str, pub times: f64, pub adds: Span, pub count: i32,
    /// The middle of the line, as parts of the picture. A press there shows the pill on the right page.
    pub at: At,
    /// Its grade was seen, and it is not Supreme.
    pub lower: bool,
    /// The picture at the left of the line, which shows the pill and its grade: `ICON` lines of as many places, each red, green and blue. None when the line fades at the edge of the list, and for the right page.
    pub icon: Option<Vec<u8>>,
}
pub const ICON: usize = 19;
impl PillRow {
    pub fn new(kind: &'static str, times: f64, adds: Span, count: i32) -> Self { PillRow { kind, times, adds, count, at: (0.0, 0.0), lower: false, icon: None } }
    pub fn same(&self, o: &PillRow) -> bool { self.kind == o.kind && (self.times - o.times).abs() < 0.005 && self.adds == o.adds }
    /// Both have a picture, and both show the same pill of the same grade.
    pub fn alike(&self, o: &PillRow) -> bool { matches!((&self.icon, &o.icon), (Some(a), Some(b)) if a.len() == b.len() && unlike(a, b) < 10.5) }
}
/// How much the colors differ. One of the pictures may stand up to one place beside the other: what such a shift explains does not count.
pub(super) fn unlike(a: &[u8], b: &[u8]) -> f64 {
    const N: usize = ICON; const LINE: usize = 3 * N; let (mut xx, mut yy, mut xy, mut ex, mut ey, mut ee, mut many) = (1e-6, 1e-6, 0.0, 0.0, 0.0, 0.0, 0);
    let sum = |i: usize| a[i] as f64 + b[i] as f64;
    for y in 1..N - 1 { for i in y * LINE + 3..(y + 1) * LINE - 3 {
        let (e, x, z) = (a[i] as f64 - b[i] as f64, (sum(i + 3) - sum(i - 3)) / 4.0, (sum(i + LINE) - sum(i - LINE)) / 4.0);
        xx += x * x; yy += z * z; xy += x * z; ex += e * x; ey += e * z; ee += e * e; many += 1;
    } }
    let all = (xx * yy - xy * xy).max(1e-6); let (u, v) = (((ex * yy - ey * xy) / all).clamp(-1.0, 1.0), ((ey * xx - ex * xy) / all).clamp(-1.0, 1.0));
    ((ee - 2.0 * u * ex - 2.0 * v * ey + u * u * xx + 2.0 * u * v * xy + v * v * yy).max(0.0) / many as f64).sqrt()
}

/// What the pill page of the game shows (Alchemy, tab Pills).
#[derive(Clone, Debug, Default)]
pub struct PillPage {
    /// None when that part could not be read for sure.
    pub qi: Option<Running>, pub physique: Option<Running>,
    /// Only lines that are fully visible and read for sure.
    pub rows: Vec<PillRow>,
    /// The pill on the right page. `at` is not used there.
    pub chosen: Option<PillRow>,
    /// "Supreme" and so on, as it stands on the right page before "grade", "?" for one that is not known.
    pub grade: Option<String>,
    /// The middle of the button "Take (adds 37:30)" or "Take", or None when it is not there. Never the place of another button, such as "Buy".
    pub take: Option<At>,
}
impl PillPage { pub fn of(&self, kind: &str) -> Option<Running> { if kind == "Qi" { self.qi } else { self.physique } } }

#[derive(Clone, Copy, PartialEq, Debug, Default)] enum Step { #[default] Unknown, Fill, Top, Second, Rest }
/// Which pill to take next, the way the user does it: the weakest ones first until 3 hours and 20 minutes are together, then one of the best, and then nothing until all of it ran out.
/// The game keeps 4 hours at most, and refuses a pill that is weaker than the running one.
#[derive(Clone, Debug, Default)]
pub struct PillPlan {
    /// What the user chose, and if only the boosts are due and not the pills.
    pub wishes: PillWishes, pub glance: bool,
    step: Step,
    /// `saves`: this round began with weak pills, so it gets no more than two strong ones. `tops`: how many it got. `took`: this app took one in this round.
    topped: bool, saves: bool, before: bool, took: bool, tops: u32,
    /// Which time Auto Pills was switched on, so that a plan from before that does not come back.
    since: u32,
}
impl PillPlan {
    pub const FULL: Span = 4 * HOUR; pub const ENOUGH: Span = 200 * MINUTE;
    const TEN: f64 = 9.995;
    pub fn with(wishes: PillWishes) -> Self { PillPlan { wishes, ..Default::default() } }
    /// How much time is there after that pill. The time of a weaker one that runs is worth less then, by what each gives on top of 1x: 1:05:46 of 7.75x are 54:48 of 9.1x.
    pub fn after(now: Running, pill: &PillRow) -> Span { of_seconds(if now.times > 1.0 { in_seconds(now.left) * Self::worth(now, pill) } else { 0.0 } + in_seconds(pill.adds)) }
    fn worth(now: Running, pill: &PillRow) -> f64 { if pill.times > now.times && now.times > 1.0 { (now.times - 1.0) / (pill.times - 1.0) } else { 1.0 } }
    /// Nothing more to take for now, until it ran out.
    pub fn resting(&self) -> bool { self.step == Step::Rest }
    /// Sleep Mode never takes a pill of 10x.
    pub fn keeps(&self, p: &PillRow) -> bool { self.wishes.sleep && p.times > Self::TEN }

    /// `have`: all pills of this kind that may be taken. Gives the place in it of the one to take now. If None, the second value says when to look again, or it is None too when there are no pills.
    pub fn next(&mut self, now: Running, have: &[PillRow]) -> (Option<usize>, Option<Span>) {
        let left = if now.times > 0.0 { now.left } else { 0 }; let p = |i: &usize| &have[*i];
        let mut all: Vec<usize> = (0..have.len()).filter(|i| p(i).count > 0 && p(i).times > 0.0 && p(i).adds > 0 && !self.keeps(p(i))).collect(); all.sort_by(|a, b| p(a).times.total_cmp(&p(b).times).then(p(a).adds.cmp(&p(b).adds)));
        // Of the lower grades only those count that are weaker than the best Supreme one, which goes on top of them.
        let top = all.iter().filter(|i| !p(i).lower).map(|i| p(i).times).fold(0.0, f64::max); all.retain(|i| !(p(i).lower && (!self.wishes.lower || p(i).times >= top)));
        if left <= 0 { self.step = Step::Fill; self.saves = false; self.took = false; self.tops = 0; } self.before = self.saves;
        // Nothing goes on top of a pill of 10x then.
        if self.wishes.sleep && left > 0 && now.times > Self::TEN { self.step = Step::Rest; }
        if self.step == Step::Rest { return (None, Some(left)); }
        if all.is_empty() { return (None, (left > 0).then_some(left)); }
        let (low, high) = (p(&all[0]).times, p(&all[all.len() - 1]).times);
        // The app was started in the middle: with the best one running already, that round is done. When all are the same, nobody can tell.
        if self.step == Step::Unknown { if now.times >= high && high > low { self.step = Step::Rest; return (None, Some(left)); } self.step = Step::Fill; }
        // The game takes no weaker pill while a stronger one runs, also when that is paused. Only weaker ones: they have to wait until it is over.
        let weak = low < high; if weak { self.saves = true; }
        if left > 0 { all.retain(|i| p(i).times > now.times - 0.005); }
        if all.is_empty() { self.step = Step::Rest; return (None, Some(left)); }
        let fits = |i: &usize| Self::after(now, p(i)) <= Self::FULL;
        if self.step == Step::Second {
            let more = all.iter().rev().find(|i| p(i).times == high && fits(i)).copied(); self.step = if more.is_some() { Step::Top } else { Step::Rest };
            return if more.is_some() { (more, None) } else { (None, Some(left)) };
        }
        if self.step == Step::Fill && self.wishes.lower && self.saves {
            // The weak ones leave room for one strong one, so that it goes on top at once and nobody has to wait for it.
            let strong = all.iter().find(|i| p(i).times == high).copied();
            let next = strong.and_then(|s| all.iter().find(|i| p(i).times < high && fits(i) && Self::after(Running { times: p(i).times, left: Self::after(now, p(i)), paused: false }, p(&s)) <= Self::FULL).copied()); if next.is_some() { return (next, None); }
            // For so little time a strong one is a pity, when the weak ones can be used again after it.
            if weak && !self.took && left > 0 && left < HOUR && all.iter().all(|i| p(i).times == high) { self.step = Step::Rest; return (None, Some(left)); }
            self.step = Step::Top;
        }
        if self.step == Step::Fill {
            let next = if left >= Self::ENOUGH { None } else { all.iter().find(|i| fits(i)).copied() };
            // Only the best one fits: then that is the one on top.
            if let Some(n) = next { if p(&n).times == high && p(&all[0]).times < high { self.step = Step::Top; } return (next, None); }
            self.step = Step::Top;
        }
        // The best one waits until it fits, so that no minute of it is lost.
        let best: Vec<usize> = all.iter().filter(|i| p(i).times == high).copied().collect(); if let Some(i) = best.iter().rev().find(|i| fits(i)) { return (Some(*i), None); }
        let first = p(&best[0]); let worth = if left > 0 { Self::worth(now, first) } else { 1.0 };
        (None, Some(if worth == 1.0 { left + first.adds - Self::FULL } else { left - of_seconds(in_seconds(Self::FULL - first.adds) / worth - 1.0) }))
    }
    /// That pill is being taken. The best one ends the round at once: should nobody see what became of the press, it is better to take too few than too many.
    pub fn pressed(&mut self) { if self.step == Step::Top { self.step = Step::Rest; self.topped = true; } }
    /// The game did not take it.
    pub fn missed(&mut self) { if self.topped { self.step = Step::Top; } self.topped = false; }
    /// Nobody knows what the one from the last `next` is, so it does not count.
    pub fn unknown(&mut self) { self.saves = self.before; }
    /// The game took it.
    pub fn taken(&mut self) { self.took = true; if self.topped && self.wishes.lower && self.saves { self.tops += 1; if self.tops < 2 { self.step = Step::Second; } } self.topped = false; }
}

/// What came out of one visit to the pill page.
#[derive(Clone, Debug, Default)]
pub struct PillVisit {
    /// What works after it, or None when the page could not be read.
    pub now: Option<Running>,
    /// The multipliers of what was taken, in this order.
    pub taken: Vec<f64>,
    /// The pouch has no more of them.
    pub empty: bool,
    /// The round is full, so nothing is taken until it runs out.
    pub rests: bool,
    /// When to look again, or None when there are no pills.
    pub wait: Option<Span>,
    /// What works of the other kind, or None when it was not seen.
    pub other: Option<Running>,
    /// The pill of the other kind that was paused in this visit.
    pub rested: Option<Running>,
    /// The button was pressed and nothing happened. Then it is not pressed again.
    pub refused: bool,
    /// The names of the boosts that are not there, so nothing is taken. `held`: the running pill was paused for that. `back`: they were missing before and are there again.
    pub missing: Vec<String>, pub held: bool, pub back: bool,
    /// The list of the boosts could not be read, so nothing was changed.
    pub unread: bool,
    /// The whole list of the boosts, when it was read in this visit.
    pub all: Option<Vec<Boost>>,
    /// Only the boosts were looked at, and all is as it should be.
    pub glanced: bool,
    /// When the boosts have to be looked at again.
    pub look: Span,
    /// The Fortune Pill was started (true) or paused (false) in this visit.
    pub fortune: Option<bool>,
    /// Only pills of 10x are left, and Sleep Mode keeps those.
    pub kept: bool,
}
impl PillVisit { pub fn took(&self) -> usize { self.taken.len() } }

#[derive(Clone)] struct Side { plan: PillPlan, due: Time, ends: Time, not: Time, look: Time, missing: bool, words: String, said: String, broken: u32, over: bool }
/// When to visit the pill page, for each kind on its own.
pub struct PillKeeper {
    sides: HashMap<String, Side>, on: bool, played: Time, wishes: PillWishes,
    /// `tidy`: the pills run and rest as this kind needs it. `seen`: what is trained, since `since`.
    tidy: Option<String>, seen: Option<String>, since: Time, round: u32,
}
impl Default for PillKeeper { fn default() -> Self { PillKeeper { sides: HashMap::new(), on: false, played: LONG_AGO, wishes: PillWishes::default(), tidy: None, seen: None, since: LONG_AGO, round: 0 } } }
impl PillKeeper {
    const AWAY: Span = 10 * SECOND;
    /// Who only looks at the other training for a moment does not get a visit for it.
    const SETTLED: Span = 20 * SECOND;
    /// How often it looks for a boost that is missing.
    pub const AGAIN: Span = 5 * MINUTE;
    fn of(&mut self, kind: &str) -> &mut Side { let since = self.round; self.sides.entry(kind.into()).or_insert_with(|| Side { plan: PillPlan { since, ..Default::default() }, due: LONG_AGO, ends: LONG_AGO, not: LONG_AGO, look: LONG_AGO, missing: false, words: String::new(), said: String::new(), broken: 0, over: false }) }
    fn elsewhere(&self, kind: &str) -> bool { self.tidy.as_deref().is_some_and(|t| t != kind) }
    pub fn on(&self) -> bool { self.on }
    /// A copy of the round of this kind, for a visit now. After the visit it must come back with `keep`, whatever came out of it.
    pub fn plan(&mut self, kind: &str, now: Time) -> PillPlan { let (wishes, tidy) = (self.wishes, self.tidy.as_deref() == Some(kind)); let s = self.of(kind); s.plan.wishes = wishes; s.plan.glance = wishes.boosts && !s.missing && now < s.due && tidy; s.plan.clone() }
    /// The round goes on with this plan. Not when it began anew meanwhile.
    pub fn keep(&mut self, kind: &str, plan: PillPlan) { let s = self.of(kind); if s.plan.since == plan.since { s.plan = plan; } }
    /// Switching it on begins anew, also after the game refused a pill.
    pub fn set(&mut self, on: bool) { if on && !self.on { self.sides.clear(); self.round += 1; self.tidy = None; self.seen = None; } self.on = on; }
    pub fn wishes(&self) -> PillWishes { self.wishes }
    /// Another choice counts at once, so the next visit is due.
    pub fn wish(&mut self, w: PillWishes) { if w != self.wishes { for s in self.sides.values_mut() { s.missing = false; s.broken = 0; s.due = LONG_AGO; s.look = LONG_AGO; s.not = LONG_AGO; } } self.wishes = w; }
    pub fn played(&mut self, now: Time) { self.played = now; }
    /// `kind`: what is trained now, or None. It takes some seconds in front, so it always waits for a moment when nobody uses the mouse or the keyboard.
    pub fn due(&mut self, now: Time, kind: Option<&str>, quiet: bool) -> bool {
        let (true, Some(kind)) = (self.on, kind) else { return false; }; if self.seen.as_deref() != Some(kind) { self.seen = Some(kind.into()); self.since = now; }
        let (away, boosts, other) = ((now - self.played).abs() >= Self::AWAY, self.wishes.boosts, self.elsewhere(kind) && now - self.since >= Self::SETTLED);
        let s = self.of(kind); quiet && away && !s.over && (!s.missing && now >= s.due || boosts && now >= s.look || other && now >= s.not)
    }
    /// The user came back in the middle. Three quick tries, then it rests: each one brings the game to the front.
    pub fn later(&mut self, now: Time, kind: &str) { let boosts = self.wishes.boosts; let s = self.of(kind); s.broken += 1; let next = now + if s.broken % 3 == 0 { 10 } else { 1 } * MINUTE; if now >= s.due || !boosts { s.due = next; } s.not = next; s.look = next; }
    /// After a visit. It also fills in `back`.
    pub fn done(&mut self, now: Time, kind: &str, v: &mut PillVisit) {
        let fortune = self.wishes.fortune; let s = self.of(kind);
        if v.refused { s.over = true; s.words = "CANNOT TAKE".into(); return; }
        if v.unread { s.broken += 1; s.look = now + 10 * MINUTE; s.not = s.look; if now < s.due { return; } s.due = s.look; s.words = "CANNOT READ".into(); s.ends = LONG_AGO; return; }
        if v.glanced { s.broken = 0; s.look = now + v.look; return; }
        if let Some(one) = v.missing.first() {
            s.broken = 0; s.missing = true; s.look = now + Self::AGAIN; s.ends = LONG_AGO;
            s.words = if v.missing.len() > 1 { format!("{} BOOSTS MISSING", v.missing.len()) } else if one.starts_with("Server") { "NO SERVER 2X".into() } else if one.starts_with("Mandate") { "NO MANDATE".into() } else if one.starts_with("Sect") { "NO TERRITORY".into() } else { "NO BLESSING".into() };
            self.tidy = Some(kind.into()); return;
        }
        let Some(is) = v.now else { s.look = now + 10 * MINUTE; s.broken += 1; s.words = "CANNOT TAKE".into(); s.ends = LONG_AGO; s.due = now + if s.broken < 3 { 10 } else { 60 } * MINUTE; s.not = s.due; return; };
        v.back = s.missing; s.missing = false; s.look = now + v.look; s.broken = 0; s.ends = if is.paused || is.times <= 0.0 { LONG_AGO } else { now + is.left }; s.words = if is.paused { "PAUSED" } else if v.wait.is_none() { "NO PILLS" } else { "" }.into();
        // Some seconds more, so that it really ran out. While it is paused nobody knows when.
        s.due = if is.paused { now + 30 * MINUTE } else { match v.wait { None => now + HOUR, Some(w) => now + w + 20 * SECOND } };
        // The Fortune Pill begins when the last one ends.
        if fortune && !is.paused && is.times > 0.0 && s.due > s.ends { s.due = s.ends + 20 * SECOND; }
        self.tidy = Some(kind.into());
    }
    /// If the user was told already what is the same as at the last visit: that there are no pills, or which boosts are missing. Asked once after each visit.
    pub fn known(&mut self, kind: &str, v: &PillVisit) -> bool {
        if v.glanced || v.unread || v.now.is_none() { return true; }
        let now = if !v.missing.is_empty() { v.missing.join(", ") } else if v.wait.is_none() && v.taken.is_empty() { "none".into() } else { String::new() }; let s = self.of(kind); let before = std::mem::replace(&mut s.said, now.clone()); !now.is_empty() && now == before
    }
    /// A few capital letters for the switch, or "".
    pub fn words(&mut self, now: Time, kind: Option<&str>) -> String {
        let (true, Some(kind)) = (self.on, kind) else { return String::new(); }; let other = self.elsewhere(kind); let s = self.of(kind);
        if !s.words.is_empty() { return s.words.clone(); } if now >= s.due || other { return "WAITING".into(); } if s.ends <= now { return String::new(); }
        let t = s.ends - now; format!("{}:{:02} LEFT", t / HOUR, t % HOUR / MINUTE)
    }
}
