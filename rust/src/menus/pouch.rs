//! The way to the pill page of the game: menu, Inventory, Open Alchemy, Recipe book, Pills. There it takes the pills of a PillPlan.
//! It presses Take only when the right page shows just that pill and calls it Supreme. The shop of the game has its buttons "Buy" in the same place, so without the word Take it never presses there.
use super::trip::{close, middle, more, Fit, Plan, Sight, Trip, Way, HEXES};
use super::{garden, inside, pill_reader, rgb, At, Boosts, GardenPage, GardenVisit, Hands, PillPage, PillPlan, PillRow, PillVisit, Running, Span, Words};
use crate::contract::PillWishes;
use crate::picture::Picture;
use crate::rules::{MINUTE, SECOND};

/// Auto Pills: looks at the boosts when the user wants that, takes what the plan says, and pauses or resumes the pills. `kind`: "Qi" or "Physique". None when the user came back in the middle.
pub fn take_pills(hands: &mut dyn Hands, reader: &mut dyn Words, kind: &str, plan: &mut PillPlan) -> Option<PillVisit> { Trip::new(hands, reader).visit(kind, plan, &mut |r, b| pill_reader::read(r, b, true)).ok() }
/// The herb timer: reads the times of all plots. It only turns the wheel there, because a press on a plot could harvest or plant. None when the user came back.
pub fn look_at_garden(hands: &mut dyn Hands, reader: &mut dyn Words) -> Option<GardenVisit> { Trip::new(hands, reader).herbs(&mut garden::read).ok() }

pub(super) type ReadPills<'r> = &'r mut dyn FnMut(&mut dyn Words, &Picture) -> Option<PillPage>;
pub(super) type ReadGarden<'r> = &'r mut dyn FnMut(&mut dyn Words, &Picture) -> Option<GardenPage>;

/// More than this many in one visit is no sign of a normal round.
const MOST_PILLS: usize = 14;
pub(super) const BOOK: Plan = Plan { least: 3, words: &[("Refine", 470.0, 308.0), ("Pills", 559.0, 308.0), ("Herbs", 671.0, 308.0), ("Garden", 772.0, 308.0), ("Shop", 873.0, 310.0)] };
const LUCK: &str = "Fortune Pill";
fn refined(kind: &str) -> &'static str { if kind == "Qi" { "Refined Qi Pill" } else { "Refined Body Pill" } }
fn other(kind: &str) -> &'static str { if kind == "Qi" { "Physique" } else { "Qi" } }

/// Two words that stand side by side, or None.
fn pair(s: &Sight, first: &str, second: &str) -> Option<At> {
    for a in s.words.iter().filter(|w| w.text == first) { for b in s.words.iter().filter(|w| w.text == second) {
        let (a, b) = (a.at, b.at); let high = a.h.max(b.h); if (a.y - b.y).abs() < high && b.x >= a.x + a.w - 2 && b.x - a.x - a.w < 2 * high { return Some(s.at((a.x + b.x + b.w) as f64 / 2.0, (2 * a.y + a.h) as f64 / 2.0)); }
    } }
    None
}
fn alchemy(s: &Sight) -> Option<At> { pair(s, "Open", "Alchemy") }
fn recipes(s: &Sight) -> Option<At> { pair(s, "Medicine", "Pouch").and_then(|_| pair(s, "Recipe", "book")) }
/// Who stands at a cauldron gets the brewing screen in place of the pouch. Its lowest line has "Leave" at the left and "Book" at the right. Gives the middle of that word, or None.
fn cauldron(s: &Sight, word: &str) -> Option<At> {
    let (w, h) = (s.game.w as f64, s.game.h as f64);
    for a in s.words.iter().filter(|o| o.text == "Leave" && o.at.y as f64 > 0.85 * h && (o.at.x as f64) < 0.3 * w) { for b in s.words.iter().filter(|o| o.text == "Book" && o.at.x as f64 > 0.6 * w) { if ((a.at.y - b.at.y).abs() as f64) < 1.5 * a.at.h.max(b.at.h) as f64 { let m = if word == "Leave" { a } else { b }.mid(); return Some(s.at(m.0, m.1)); } } }
    None
}
fn book(s: &Sight) -> Option<At> { recipes(s).or_else(|| cauldron(s, "Book")) }
/// The place of a question such as "Resume Refined Qi Pill?", or None.
fn ask(s: &Sight) -> Option<At> { pair(s, "Resume", "Refined").or_else(|| pair(s, "Pause", "Refined")).or_else(|| pair(s, "Resume", "Fortune")).or_else(|| pair(s, "Pause", "Fortune")) }
/// The button that says no to such a question. "Cancel" stands to the left of the middle.
pub(super) fn cancel(s: &Sight) -> Option<At> { let (ask, title, one) = (ask(s)?, s.title()?, s.one()); Some(s.at(title.0 - 95.0 * one, ask.1 * s.game.h as f64 + 119.0 * one)) }
/// The button "Resume" below the question for this very pill, or None. It is the golden one to the right of the middle.
fn yes(s: &Sight, pill: &str) -> Option<At> {
    let name: Vec<&str> = pill.split(' ').collect(); let (ask, title) = (pair(s, "Resume", name[0])?, s.title()?); if name.len() > 2 { pair(s, name[0], name[1])?; }
    let (one, y) = (s.one(), ask.1 * s.game.h as f64); let (mut x_sum, mut y_sum, mut gold) = (0.0, 0.0, 0);
    let mut v = (y + 80.0 * one) as i32; while (v as f64) < y + 160.0 * one && v < s.game.h { let mut u = (title.0 + 5.0 * one) as i32; while (u as f64) < title.0 + 190.0 * one && u < s.game.w { let (r, g, b) = rgb(&s.game, u, v); if r > 110 && r as f64 > g as f64 * 1.3 && g as f64 > b as f64 * 1.3 { gold += 1; x_sum += u as f64; y_sum += v as f64; } u += 1; } v += 1; }
    if (gold as f64) < 2500.0 * one * one { None } else { Some(s.at(x_sum / gold as f64, y_sum / gold as f64)) }
}
/// The middle of the line of this pill, and if it runs, which is when it is not paused. None when it is not there. A line of a refined pill that names the other kind too is left out.
fn line(s: &Sight, pill: &str) -> Option<(At, bool)> {
    let (close, title) = (close(s)?, s.title()?); if ask(s).is_some() { return None; } let one = s.one(); let name: Vec<&str> = pill.split(' ').collect();
    for a in s.words.iter().filter(|w| w.text == name[0]) {
        let end = a.at.x + a.at.w; if !s.words.iter().any(|w| w.text == name[1] && ((w.at.y - a.at.y).abs() as f64) < 8.0 * one && w.at.x >= end - 2 && ((w.at.x - end) as f64) < 20.0 * one) { continue; }
        // Lines at the edges of the list fade, and a press there can miss.
        let y = a.mid().1; if y < title.1 + 60.0 * one || y > close.1 * s.game.h as f64 - 75.0 * one { continue; }
        let (foot, wrong) = (a.at.y + a.at.h, if name[1] == "Qi" { "Physique" } else { "Qi" }); if name.len() > 2 && s.words.iter().any(|w| w.text == wrong && w.at.y > foot && (w.at.y as f64) < foot as f64 + 28.0 * one && w.at.x as f64 > title.0 - 160.0 * one && (w.at.x as f64) < title.0 + 130.0 * one) { continue; }
        // On the right stands the time in black, or "Paused" in red.
        let (mut red, mut dark) = (0.0, 0.0); let mut v = (y - 4.0 * one) as i32;
        while (v as f64) < y + 30.0 * one { let mut u = (title.0 + 130.0 * one) as i32; while (u as f64) < title.0 + 210.0 * one { if inside(&s.game, u, v) { let (r, g, b) = rgb(&s.game, u, v); let most = r as f64 * 0.65; if r > 100 && (g as f64) < most && (b as f64) < most { red += 1.0; } else if r < 90 && g < 90 && b < 90 { dark += 1.0; } } u += 1; } v += 1; }
        let least = 30.0 * one * one; if red > least && red > dark { return Some((s.at(title.0, y), false)); } if dark > least && dark > red * 3.0 { return Some((s.at(title.0, y), true)); }
    }
    None
}
/// The button that closes the alchemy menu, the pouch, the inventory, the brewing screen or the menu, or None.
pub(super) fn exit(s: &Sight) -> Option<At> {
    let (w, h) = (s.game.w as f64, s.game.h as f64); if let Some(f) = BOOK.on(s) { return Some(f.at(s, 1487.0, 338.0)); }
    // The X of the pouch stands to the right of its title, the one of the inventory on the tassel. How far, that is told by two things that are read: each window grows and shrinks in its own way.
    if let (Some(book), Some(at)) = (recipes(s), pair(s, "Medicine", "Pouch")) { let one = (book.1 - at.1) * h / 691.0; return Some((at.0 + 488.0 * one / w, at.1 + 8.0 * one / h)); }
    if let Some(at) = alchemy(s) { let one = (at.0 - 0.5) * w / 283.0; return Some((at.0 + 184.0 * one / w, at.1 - 414.0 * one / h)); }
    // The menu itself, when nothing in it opened.
    if let Some(at) = cauldron(s, "Leave").or_else(|| middle(s)) { return Some(at); }
    // The inventory on another page than Alchemy. Its title tells how large it is, and a name of a page below it that this is no hexagon of the menu.
    let title = s.words.iter().find(|o| o.text == "Inventory" && (o.mid().0 - w / 2.0).abs() < 0.02 * w)?; let center = h * 531.0 / 1040.0; let one = (center - title.mid().1) / 260.0; if !(0.3..=4.0).contains(&one) { return None; }
    s.words.iter().any(|o| ["Pills", "Essence", "Misc", "Rarity"].contains(&o.text.as_str()) && (o.mid().1 - center + 186.0 * one).abs() < 20.0 * one).then(|| s.at(w / 2.0 + 465.0 * one, center - 198.0 * one))
}

/// What the list "Active Effects" says of the refined pill of this kind: `None`, nobody looked in this visit. `Some(None)`: there is none.
type Listed = Option<Option<Running>>;
impl Trip<'_> {
    pub fn visit(&mut self, kind: &str, plan: &mut PillPlan, read: ReadPills) -> Way<PillVisit> {
        let mut v = PillVisit::default(); let w = plan.wishes; let (mine, others) = (refined(kind), refined(other(kind))); let mut listed: Listed = None;
        if w.boosts {
            let Some(mut all) = self.list()?.filter(|_| self.whole) else { v.unread = true; return Ok(v); }; let mut own = Boosts::pill(&all, mine); v.missing = Boosts::missing(&all, kind, w);
            if !v.missing.is_empty() && own.is_some_and(|o| !o.paused) {
                // Before a pill is paused for it: one more look, because a line may have been overlooked.
                let Some(again) = self.list()?.filter(|_| self.whole) else { v.missing.clear(); v.unread = true; v.all = Some(all); return Ok(v); };
                all = again; let still = Boosts::missing(&all, kind, w); v.missing.retain(|m| still.contains(m)); own = Boosts::pill(&all, mine);
            }
            listed = Some(own); v.look = Boosts::until(&all, kind, w); v.other = Boosts::pill(&all, others); let luck = Boosts::pill(&all, LUCK); v.all = Some(all);
            if !v.missing.is_empty() { v.now = Some(own.unwrap_or_default()); self.tidy(kind, false, w, &mut v)?; return Ok(v); }
            let rests = |r: Option<Running>| r.is_none_or(|r| r.paused); if plan.glance && own.is_some_and(|o| !o.paused) && rests(v.other) && (!w.fortune || rests(luck)) { v.now = own; v.glanced = true; return Ok(v); }
        }
        if !self.to_pills(read)? { self.leave()?; return Ok(v); }
        if !self.swallow(kind, plan, read, &mut v, listed)? {
            // Only the list "Active Effects" tells which pill that is.
            self.leave()?; let Some(all) = self.list()?.filter(|_| self.whole) else { v.unread = true; return Ok(v); }; listed = Some(Boosts::pill(&all, mine)); v.all = Some(all);
            if !self.to_pills(read)? { self.leave()?; return Ok(v); } self.swallow(kind, plan, read, &mut v, listed)?;
        }
        self.leave()?; if v.now.is_some() { self.tidy(kind, true, w, &mut v)?; } Ok(v)
    }

    /// What is trained runs, unless `run` is false because a boost is missing. The other kind would only lose its time, so it rests. The Fortune Pill, when the user wants that, runs only while no other pill does.
    fn tidy(&mut self, kind: &str, run: bool, w: PillWishes, v: &mut PillVisit) -> Way<()> {
        let Some(mut now) = v.now else { return Ok(()); }; let turn = now.times > 0.0 && now.paused == run; let rest = v.other.filter(|o| o.times > 0.0 && !o.paused);
        if !turn && rest.is_none() && !w.fortune || !self.effects()? { return Ok(()); }
        if turn && self.switch(refined(kind), run)?.0 { now.paused = !run; v.held = !run; v.now = Some(now); }
        if let Some(mut o) = rest { if self.switch(refined(other(kind)), false)?.0 { o.paused = true; v.other = Some(o); v.rested = Some(o); } }
        if w.fortune { let luck = now.times <= 0.0 || now.paused; if self.switch(LUCK, luck)? == (true, true) { v.fortune = Some(luck); } }
        self.shut(|_, s| cancel(s))?; self.shut(|_, s| close(s))
    }

    fn to_pills(&mut self, read: ReadPills) -> Way<bool> { Ok(self.open_book()? && self.to_tab(571.0, &mut |r, b| read(r, b).is_some())?) }
    /// To a page of the alchemy menu, whose name stands at `x`.
    fn to_tab(&mut self, x: f64, there: &mut dyn FnMut(&mut dyn Words, &Picture) -> bool) -> Way<bool> {
        let Some(at) = self.sure(|t, s| if there(t.reader, &s.game) { Some(None) } else { BOOK.on(s).map(|f| Some(f.at(s, x, 308.0))) })? else { return Ok(false); };
        let Some(at) = at else { return Ok(true); }; self.press(at)?; self.wait(|t, s| there(t.reader, &s.game))
    }

    pub fn herbs(&mut self, read: ReadGarden) -> Way<GardenVisit> {
        let mut v = GardenVisit::default();
        if self.open_book()? && self.to_tab(772.0, &mut |r, b| read(r, b).is_some())? {
            let Some(mid) = self.sure(|_, s| BOOK.on(s).map(|f| f.at(s, 660.0, 700.0)))? else { self.leave()?; return Ok(v); }; self.turn(mid, 25)?; let (mut all, mut before): (Vec<Span>, Option<Vec<i64>>) = (vec![], None);
            for n in 0..8 {
                self.rest(350)?; let mut p = None; for k in 0..4 { if p.is_some() { break; } if k > 0 { self.rest(300)?; } let s = self.glance()?; p = read(self.reader, &s.game); }
                let Some(p) = p else { break; }; all.extend(&p.times);
                // Seconds pass from one look to the next.
                let now: Vec<i64> = p.times.iter().map(|t| t / MINUTE).collect(); if v.page.is_none() { v.page = Some(p); } if n > 1 && before.as_ref() == Some(&now) { break; } before = Some(now); self.turn(mid, -3)?;
            }
            if let Some(p) = &mut v.page { p.times = all; }
        }
        self.leave()?; Ok(v)
    }

    fn open_book(&mut self) -> Way<bool> {
        let s = self.see()?; if BOOK.on(&s).is_some() { return Ok(true); } let (mut next, mut open) = (book(&s), alchemy(&s));
        if next.is_none() {
            if open.is_none() {
                if !self.character()? { return Ok(false); } let Some(bag) = self.sure(|_, s| HEXES.on(s).map(|f| f.at(s, 961.0, 400.0)))? else { return Ok(false); };
                self.press(bag)?; open = self.bag()?;
            }
            let Some(at) = open else { return Ok(false); }; self.press(at)?; if !self.wait(|_, s| book(s).is_some() || BOOK.on(s).is_some())? { return Ok(false); } self.rest(300)?;
            match self.sure(|_, s| if BOOK.on(s).is_some() { Some(None) } else { book(s).map(Some) })? { Some(None) => return Ok(true), found => next = found.flatten() }
        }
        let Some(at) = next else { return Ok(false); }; self.press(at)?; if !self.wait(|_, s| BOOK.on(s).is_some())? { return Ok(false); } self.rest(300)?; Ok(true)
    }
    /// The inventory opens where it was closed. Its page Alchemy has the button "Open Alchemy" as soon as a pill or an herb is chosen. Gives that button.
    fn bag(&mut self) -> Way<Option<At>> {
        let mut there = false; self.rest(500)?;
        for _ in 0..12 {
            let mut s = self.see()?; let at = alchemy(&s); if at.is_some() { return Ok(at); } let (w, h) = (s.game.w as f64, s.game.h as f64);
            // The title tells how large the inventory is.
            let Some(title) = s.words.iter().find(|o| o.text == "Inventory" && o.at.y < s.game.h / 2).map(|o| o.mid().1) else { self.rest(300)?; continue; };
            let (center, mid) = (h * 531.0 / 1040.0, w / 2.0); let one = (center - title) / 260.0; let down = |y: f64| center + (y - 531.0) * one; if !(0.3..=4.0).contains(&one) { self.rest(300)?; continue; }
            self.closer(&mut s, one, mid - 330.0 * one, down(310.0), mid + 60.0 * one, down(375.0));
            // The names of the pages stand in one line that is pushed to the side with an arrow.
            let (left, right) = (mid - 330.0 * one, mid + 60.0 * one); let pages: Vec<_> = s.words.iter().filter(|o| { let (x, y) = (o.at.x as f64, o.at.y as f64); y > down(320.0) && y < down(365.0) && x > left && x < right }).collect();
            let next = if let Some(p) = pages.iter().find(|o| o.text.starts_with("Alchem")) { let at = if there { s.at(mid - 368.0 * one, down(460.0)) } else { s.at(p.mid().0, p.mid().1) }; there = true; at } else if pages.is_empty() { self.rest(300)?; continue; } else { there = false; s.at(mid + 25.0 * one, down(347.0)) };
            self.press(next)?; self.rest(450)?;
        }
        Ok(None)
    }

    /// Takes what the plan says. False, before anything was done, when nobody can tell if a refined pill works.
    fn swallow(&mut self, kind: &str, plan: &mut PillPlan, read: ReadPills, v: &mut PillVisit, listed: Listed) -> Way<bool> {
        let Some((mid, only)) = self.sure(|_, s| BOOK.on(s).map(|f: Fit| (f.at(s, 660.0, 700.0), f.at(s, if kind == "Qi" { 669.0 } else { 820.0 }, 461.0))))? else { return Ok(true); };
        let Some(page) = self.top(mid, kind, read)? else { return Ok(true); }; let first = page.of(kind).unwrap_or_default(); let mut strange = 0.0;
        // The page shows only the strongest pill of a kind, also when that one is paused. The other pills have no more than x3.00, but the Fortune Pill may last for days. So a refined pill may hide behind it, or there is none, and only the list tells.
        let mut back: Option<Running> = None;
        if first.times > 0.0 && (first.times < 3.005 || first.left > PillPlan::FULL) {
            let Some(mine) = listed else { return Ok(false); }; if mine.is_none_or(|m| m.times < first.times + 0.005) { back = Some(mine.unwrap_or_default()); } strange = first.times;
            // The list tells no time for a paused one. It goes on first, and the next look sees how long.
            if let Some(b) = back.filter(|b| b.times > 0.0 && b.left <= 0) { v.now = Some(b); v.wait = Some(30 * SECOND); return Ok(true); }
        }
        let own = |p: &PillPage, back: Option<Running>| p.of(kind).map(|x| back.filter(|_| (x.times - strange).abs() < 0.005).unwrap_or(x));
        // Only the pills of this kind.
        self.press(only)?; self.rest(400)?; let Some(mut page) = self.top(mid, kind, read)? else { return Ok(true); }; let (mut all, mut before): (Vec<PillRow>, Option<String>) = (vec![], None);
        for _ in 0..25 {
            for r in page.rows.iter().filter(|r| r.kind == kind) {
                // At the edge of the list a line has no clear picture yet.
                match all.iter_mut().find(|o| o.same(r)) { None => all.push(PillRow { icon: r.icon.clone(), ..PillRow::new(r.kind, r.times, r.adds, r.count) }), Some(old) => if old.icon.is_none() { old.icon = r.icon.clone(); } }
            }
            let now = page.rows.iter().map(|r| format!("{} {} {} {}", r.times, r.adds, r.count, (r.at.1 * 200.0) as i32)).collect::<Vec<_>>().join("|"); if before.as_ref() == Some(&now) { break; } before = Some(now);
            self.turn(mid, -2)?; self.rest(300)?; match self.page(read, |_| true)? { Some(p) => page = p, None => return Ok(true) }
        }
        match self.top(mid, kind, read)? { Some(p) => page = p, None => return Ok(true) } let mut sure: Vec<usize> = vec![];
        // The top of the list again. Without it the visit ends, and nobody knows what works.
        macro_rules! again { () => { match self.top(mid, kind, read)? { Some(p) => page = p, None => { v.now = None; return Ok(true); } } }; }
        for _ in 0..90 {
            let Some(now) = own(&page, back) else { return Ok(true); }; v.now = Some(now); if let Some(rest) = page.of(other(kind)) { v.other = Some(if rest.left > PillPlan::FULL { Running::default() } else { rest }); }
            // The best one sets the end of the round, so its grade has to be sure before the plan counts with it.
            let mut best: Option<usize> = None; for (n, p) in all.iter().enumerate() { if p.count > 0 && !p.lower && !plan.keeps(p) && best.is_none_or(|b| p.times >= all[b].times) { best = Some(n); } }
            let asks = best.filter(|b| !sure.iter().any(|p| p == b || all[*p].alike(&all[*b])) && (!plan.resting() || now.times <= 0.0)); let ask = asks.is_some();
            let (next, wait) = if ask { (asks, None) } else { plan.next(now, &all) }; v.wait = wait; v.rests = plan.resting(); v.empty = next.is_none() && best.is_none(); v.kept = next.is_none() && wait.is_none() && all.iter().any(|p| p.count > 0 && plan.keeps(p));
            let Some(n) = next else { return Ok(true); }; if !ask && v.took() >= if plan.wishes.lower { 2 * MOST_PILLS } else { MOST_PILLS } { v.wait = Some(10 * MINUTE); return Ok(true); }
            let shows = |p: &PillPage, pill: &PillRow| p.chosen.as_ref().is_some_and(|c| pill.same(c)); let clear = |p: &PillPage| p.grade.as_deref().is_some_and(|g| g != "?");
            if !shows(&page, &all[n]) || !clear(&page) { let pill = all[n].clone(); match self.choose(&pill, mid, read)? { Some(p) => page = p, None => { v.now = None; return Ok(true); } } }
            // Of a grade that nobody can read it takes nothing.
            if !clear(&page) { all[n].count = 0; plan.unknown(); again!(); continue; }
            // The small picture shows the grade too, so one look is enough for all with the same picture. What is taken is looked at once more below.
            let supreme = page.grade.as_deref() == Some("Supreme"); if supreme && all[n].lower { all[n].lower = false; continue; }
            if !supreme && !all[n].lower {
                let odd = sure.iter().any(|p| all[*p].alike(&all[n])); let low: Vec<usize> = (0..all.len()).filter(|p| *p == n || !odd && all[*p].alike(&all[n])).collect();
                // The weak ones are wanted only for the time below a Supreme one.
                for p in low { if plan.wishes.lower { all[p].lower = true; } else { all[p].count = 0; } } again!(); continue;
            }
            if supreme && !sure.contains(&n) { sure.push(n); if ask { again!(); continue; } }
            // One more look, right before the press.
            again!(); let (Some(take), Some(now)) = (page.take.filter(|_| shows(&page, &all[n]) && clear(&page) && (page.grade.as_deref() == Some("Supreme")) != all[n].lower), own(&page, back)) else { v.now = None; return Ok(true); };
            let pill = all[n].clone(); let want = (PillPlan::after(now, &pill) - 90 * SECOND).min(PillPlan::FULL - 3 * MINUTE); let had = page.chosen.as_ref().map_or(0, |c| c.count); let hides = back.is_some() && pill.times < strange + 0.005;
            plan.pressed(); self.press(take)?; let (mut done, mut gone) = (false, 0);
            for _ in 0..6 {
                if done { break; } self.rest(400)?; match self.page(read, |p| p.of(kind).is_some())? { Some(p) => page = p, None => { v.now = None; return Ok(true); } }
                if !hides { done = own(&page, back).is_some_and(|o| o.times >= pill.times - 0.005 && o.left >= want); continue; }
                // It does not show among those that work, but there is one less in the pouch. The last one leaves the right page.
                match &page.chosen { Some(c) if pill.same(c) => { gone = 0; done = c.count == had - 1; } chosen => { if chosen.is_none() && had == 1 { gone += 1; } done = had == 1 && (chosen.is_some() || gone > 1); } }
            }
            if !done { plan.missed(); v.now = own(&page, back); v.refused = true; return Ok(true); }
            if hides { let was = back.unwrap_or_default(); back = Some(Running { times: was.times.max(pill.times), left: PillPlan::after(was, &pill).min(PillPlan::FULL), paused: false }); }
            plan.taken(); all[n].count -= 1; v.taken.push(pill.times);
        }
        Ok(true)
    }
    /// The page from the top of the list.
    fn top(&mut self, mid: At, kind: &str, read: ReadPills) -> Way<Option<PillPage>> {
        self.turn(mid, 25)?; self.rest(350)?; let p = self.page(read, |p| p.of(kind).is_some() && p.grade.as_deref() != Some("?"))?; if p.is_some() { return Ok(p); } self.page(read, |p| p.of(kind).is_some())
    }
    /// The page as soon as it can be read, or None.
    fn page(&mut self, read: ReadPills, so: impl Fn(&PillPage) -> bool) -> Way<Option<PillPage>> { for n in 0..4 { if n > 0 { self.rest(300)?; } let s = self.glance()?; if let Some(p) = read(self.reader, &s.game).filter(|p| so(p)) { return Ok(Some(p)); } } Ok(None) }
    /// Presses the line of this pill. Gives the page that shows it on the right, with its grade, or None.
    fn choose(&mut self, pill: &PillRow, mid: At, read: ReadPills) -> Way<Option<PillPage>> {
        self.turn(mid, 25)?; self.rest(350)?; let shows = |p: &PillPage| p.chosen.as_ref().is_some_and(|c| pill.same(c));
        for _ in 0..25 {
            let Some(page) = self.page(read, |_| true)? else { return Ok(None); };
            if let Some(line) = page.rows.iter().find(|r| r.same(pill)) { self.press(line.at)?; let p = self.page(read, |p| shows(p) && p.grade.as_deref().is_some_and(|g| g != "?"))?; if p.is_some() { return Ok(p); } return self.page(read, |p| shows(p) && p.grade.is_some()); }
            self.turn(mid, -2)?; self.rest(300)?;
        }
        Ok(None)
    }

    /// Closes what is still open on this way.
    fn leave(&mut self) -> Way<()> { self.shut(|_, s| exit(s)) }

    // ---- The pills in the list "Active Effects" ----

    /// Opens the list.
    fn effects(&mut self) -> Way<bool> {
        let Some(at) = self.sure(|_, s| if close(s).is_some() { Some(None) } else { more(&s.game).map(Some) })? else { return Ok(false); }; let Some(at) = at else { return Ok(true); }; self.press(at)?; self.wait(|_, s| close(s).is_some())
    }
    /// Lets this pill run, or pauses it. `pill`: "Refined Qi Pill", "Refined Body Pill" or "Fortune Pill". A press on its line does the opposite of what it does now, so the line is pressed only when it says the opposite of `run`. Before a pill runs again, the game asks.
    /// The first value is true when the list shows it so, the second one when it was pressed for that and not already so.
    fn switch(&mut self, pill: &str, run: bool) -> Way<(bool, bool)> {
        let Some((at, runs)) = self.seek(pill)? else { return Ok((false, false)); }; if runs == run { return Ok((run, false)); } self.press(at)?;
        if run { if !self.wait(|t, s| { t.panel(s); yes(s, pill).is_some() })? { return Ok((false, false)); } let Some(y) = self.sure(|t, s| { t.panel(s); yes(s, pill) })? else { return Ok((false, false)); }; self.press(y)?; }
        // The game sorts the list again then: what runs comes first. So the line may be out of sight.
        let mut here = false; if !self.wait(|t, s| { t.panel(s); let seen = line(s, pill); here = seen.is_some_and(|l| l.1 == run); here || seen.is_none() && close(s).is_some() && ask(s).is_none() })? { return Ok((false, false)); }
        let so = here || self.seek(pill)?.is_some_and(|l| l.1 == run); Ok((so, so))
    }
    /// Looks for the line of this pill, from the top of the list to its end. None when it is not there.
    fn seek(&mut self, pill: &str) -> Way<Option<(At, bool)>> {
        let Some(mid) = self.center()? else { return Ok(None); }; self.turn(mid, 20)?; let (mut before, mut same): (Option<String>, i32) = (None, 0);
        for _ in 0..24 {
            self.rest(300)?; let mut s = self.see()?; self.panel(&mut s); let found = line(&s, pill); if found.is_some() { return Ok(found); } if close(&s).is_none() { continue; }
            // At the end of the list the same lines stand there again.
            let now = s.words.iter().filter(|w| w.at.h > 0 && w.text.chars().all(char::is_alphabetic)).map(|w| w.text.as_str()).collect::<Vec<_>>().join(" "); same = if before.as_ref() == Some(&now) { same + 1 } else { 0 }; before = Some(now); if same > 2 { return Ok(None); } self.turn(mid, -1)?;
        }
        Ok(None)
    }
    /// The list and the question in front of it are full of small letters.
    fn panel(&mut self, s: &mut Sight) { if let Some((x, y)) = s.title() { let one = s.one(); self.closer(s, one, x - 220.0 * one, y + 40.0 * one, x + 220.0 * one, y + 460.0 * one); } }
}
