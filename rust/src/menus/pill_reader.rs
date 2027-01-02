//! Reads the pill page of the game (Alchemy, tab Pills) from its picture. The reader of Windows only finds the menu. It is too weak for the small numbers there,
//! so those are compared with the letters of the game itself: a number counts only when it fits well and no other digit fits nearly as well.
use super::{caps, corners, larger, re, At, PillPage, PillPlan, PillRow, Running, Span, Word, Words};
use crate::picture::{Picture, Rect};
use crate::rules::{MINUTE, SECOND};
use std::collections::{HashMap, HashSet};
use std::sync::{Arc, LazyLock, Mutex};

/// What the page shows, or None when it is not open or something covers it. Parts that are not clear are None or left out.
/// `list`: false without the lines of the list, which is quicker. `rows` is empty then.
pub fn read(reader: &mut dyn Words, game: &Picture, list: bool) -> Option<PillPage> {
    let (g, at) = open(reader, game, "Pills")?; let mut page = PillPage::default(); let (g, at) = (&g, &at);
    if !list { now(g, at, &mut page); right(g, at, &mut page); return Some(page); }
    // Two halves at the same time, and no more: the game needs the processor too.
    let found = std::thread::scope(|s| { let rows = s.spawn(move || rows(g, at)); now(g, at, &mut page); right(g, at, &mut page); rows.join() });
    page.rows = found.unwrap_or_default(); Some(page)
}

// ---- Where the menu is ----

/// None when this tab of the menu Alchemy is not open, or when something stands in front of it.
pub(super) fn open(reader: &mut dyn Words, game: &Picture, tab: &str) -> Option<(Game, Place)> {
    if game.w < 300 || game.h < 200 { return None; }
    let (g, at) = menu(reader, game, TABS.iter().position(|t| *t == tab)?)?;
    // A question of the game makes the paper darker.
    (g.paper(at.area(600.0, 325.0, 640.0, 335.0)) >= 215 && g.paper(at.area(1050.0, 640.0, 1420.0, 790.0)) >= 215).then_some((g, at))
}

/// The place and the size of the menu. Everything on it has its place, measured in a game of 1920 x 1040.
#[derive(Clone, Copy, Debug)] pub(super) struct Place { pub one: f64, pub left: f64, pub top: f64 }
impl Place {
    pub fn x(&self, x: f64) -> f64 { self.left + self.one * x }
    pub fn y(&self, y: f64) -> f64 { self.top + self.one * y }
    pub fn area(&self, x: f64, y: f64, right: f64, bottom: f64) -> Rect { corners(self.x(x).floor() as i32, self.y(y).floor() as i32, self.x(right).ceil() as i32, self.y(bottom).ceil() as i32) }
}
const TABS: [&str; 5] = ["Refine", "Pills", "Herbs", "Garden", "Shop"];
/// Where each of them begins, and where its middle is.
const BEGINS: [f64; 5] = [445.5, 543.5, 648.5, 743.5, 854.0]; const MIDDLES: [f64; 5] = [470.0, 564.0, 672.0, 772.0, 873.0];
const TAB_LINE: f64 = 315.0; const TAB_SIZE: f64 = 20.0;
/// The middle of its letters. Beside "Pills" stands how many there are, so its place is not exact.
fn center(tab: usize) -> f64 { BEGINS[tab] + TAB_SIZE * long(TABS[tab]) / 2.0 }

/// What is known from the looks before: where the menu was, in a game of this size, and the size of each text.
/// The game makes the window smaller or larger with its UI scale, but gives each text a size of its own: small letters stay larger than their window, and long lines are squeezed.
/// So each text has a factor here, found once and then known as long as the menu keeps its size.
#[derive(Default)] struct Memory { last: Option<(i32, i32, Place)>, factors: HashMap<String, f64>, of: f64 }
static KNOWN: LazyLock<Mutex<Memory>> = LazyLock::new(Mutex::default);
fn known<T>(f: impl FnOnce(&mut Memory) -> T) -> T { f(&mut KNOWN.lock().unwrap_or_else(|e| e.into_inner())) }
/// For the tests: like a new start.
#[cfg(test)] pub(super) fn forget() { known(|m| *m = Memory::default()); }
/// What it most likely is, measured in the real game at UI scales from 60 to 120 %. Many letters are as large in a small window as in a large one.
fn likely(name: &str, one: f64) -> f64 {
    match name { "tabs" | "count" | "take" | "herb" | "button" => 1.0 / one, "line" | "running" => if one > 0.87 { 1.0 / one } else { 1.13 }, "head" => if one > 0.85 { 1.0 / one } else { 1.28 }, "now Qi" => 1.08, "now Physique" | "have" => 0.95, _ => 1.0 }
}

/// The picture that is read, and where the menu is in it. None when this tab is not open.
fn menu(reader: &mut dyn Words, game: &Picture, tab: usize) -> Option<(Game, Place)> {
    // The reader of Windows needs longer than all the rest, so first a look at the place where the menu was, and where it stands in a large window.
    let usual = game.h as f64 / 1040.0; let mut places = vec![]; if let Some((w, h, at)) = known(|m| m.last) { if (w, h) == (game.w, game.h) { places.push(at); } } places.push(Place { one: usual, left: game.w as f64 / 2.0 - 960.0 * usual, top: 0.0 });
    let (mut g, mut small): (Option<Game>, f64) = (None, 0.0);
    for way in 0..places.len() + 3 {
        let sure = way < places.len(); let Some(at) = (if sure { Some(places[way]) } else { guess(&words(reader, game, way - places.len())) }) else { continue; };
        // A large picture shows nothing more, it only takes longer.
        let scale = if at.one > 1.12 { 1.0 / at.one } else { 1.0 }; if g.is_none() || (scale - small).abs() > 1e-9 { small = scale; g = Some(Game { p: if scale == 1.0 { game.clone() } else { larger(game, game.bounds(), scale) } }); }
        let here = g.as_ref()?; let mut at = Some(Place { one: at.one * scale, left: at.left * scale, top: at.top * scale });
        // The boxes of the reader are rough, the letters tell it exactly.
        let mut tabs = vec![]; for n in if sure { 1..2 } else { 0..2 } { if let Some(a) = at { tabs = titles(here, &a, if n == 0 { 7.0 } else { 2.0 }); at = exact(&tabs); } }
        let Some(at) = at else { continue; };
        known(|m| { if (at.one / m.of.max(0.01) - 1.0).abs() > 0.012 { m.factors.clear(); m.of = at.one; } m.last = Some((game.w, game.h, Place { one: at.one / scale, left: at.left / scale, top: at.top / scale })); });
        // The open one is golden, the others are gray, and black below the mouse.
        let golden = |f: &Option<Found>| f.as_ref().is_some_and(|f| here.gold(corners(f.left as i32, (f.line - 14.0 * at.one * f.k) as i32, f.right as i32 + 1, f.line as i32 + 1)) > 30.0);
        return if golden(&tabs[tab]) && (0..5).all(|n| n == tab || !golden(&tabs[n])) { Some((g?, at)) } else { None };
    }
    None
}
fn words(reader: &mut dyn Words, game: &Picture, way: usize) -> Vec<Word> {
    let part = Rect::new(game.w / 8, 0, game.w * 5 / 8, game.h / 2); let h = game.h as f64; let large = match way { 0 => (1100.0 / h).max(1.0), 1 => 1600.0 / h, _ => 2000.0 / h };
    let of = |n: i32| (n as f64 / large) as i32; reader.words(&larger(game, part, large)).into_iter().map(|w| Word { text: w.text, at: Rect::new(part.x + of(w.at.x), part.y + of(w.at.y), of(w.at.w), of(w.at.h)) }).collect()
}
/// The titles of the tabs stand in one line, and the distance between two of them tells the size.
fn guess(words: &[Word]) -> Option<Place> {
    struct Seen { n: usize, x: f64, bottom: f64, high: f64 }
    let seen: Vec<Seen> = words.iter().filter_map(|w| { let t: String = w.text.chars().filter(char::is_ascii_alphabetic).collect(); Some(Seen { n: TABS.iter().position(|o| *o == t)?, x: w.at.x as f64 + w.at.w as f64 / 2.0, bottom: (w.at.y + w.at.h) as f64, high: w.at.h as f64 }) }).collect();
    let (mut best, mut most) = (None, 1);
    for a in &seen { for b in &seen {
        if a.n >= b.n || (a.bottom - b.bottom).abs() > a.high { continue; }
        let one = (b.x - a.x) / (MIDDLES[b.n] - MIDDLES[a.n]); if !(0.3..=4.0).contains(&one) { continue; }
        let p = Place { one, left: a.x - one * MIDDLES[a.n], top: (a.bottom + b.bottom) / 2.0 - one * TAB_LINE };
        let count = seen.iter().filter(|w| (p.x(MIDDLES[w.n]) - w.x).abs() < 12.0 * one && (p.y(TAB_LINE) - w.bottom).abs() < 10.0 * one).map(|w| w.n).collect::<HashSet<_>>().len(); if count > most { most = count; best = Some(p); }
    } }
    best
}
fn titles(g: &Game, at: &Place, far: f64) -> Vec<Option<Found>> {
    let mut s = Strip::new(g, at.area(412.0, 285.0, 930.0, 332.0), at.one);
    (0..5).map(|n| { let much = if n == 1 { far + 8.0 } else { far }; let mid = |k: f64| at.x(center(n) - TAB_SIZE * k * long(TABS[n]) / 2.0); s.find("tabs", TAB_SIZE, at.y(TAB_LINE), far, &|k| mid(k) - much, &|k| mid(k) + much, &[TABS[n]]).filter(|f| f.fits > 0.6) }).collect()
}
fn exact(tabs: &[Option<Found>]) -> Option<Place> {
    let n: Vec<(f64, &Found)> = tabs.iter().enumerate().filter(|(i, _)| *i != 1).filter_map(|(i, f)| f.as_ref().map(|f| (center(i), f))).collect(); if n.len() < 3 { return None; }
    let (middle, many) = (|f: &Found| (f.left + f.right) / 2.0, n.len() as f64); let (mx, my) = (n.iter().map(|(c, _)| c).sum::<f64>() / many, n.iter().map(|(_, f)| middle(f)).sum::<f64>() / many);
    let one = n.iter().map(|(c, f)| (c - mx) * (middle(f) - my)).sum::<f64>() / n.iter().map(|(c, _)| (c - mx) * (c - mx)).sum::<f64>();
    let usual = |mut v: Vec<f64>| { v.sort_by(f64::total_cmp); v[v.len() / 2] }; let (base, large) = (usual(n.iter().map(|(_, f)| f.line).collect()), usual(n.iter().map(|(_, f)| f.k).collect()));
    // Larger letters keep their middle, so they stand a little lower.
    let p = Place { one, left: my - one * mx, top: base - one * (TAB_LINE + lower(TAB_SIZE, large)) };
    (one > 0.2 && n.iter().all(|(c, f)| (p.x(*c) - middle(f)).abs() < 2.5 * one.max(1.0) && (base - f.line).abs() < 2.0 * one.max(1.0))).then_some(p)
}
/// Larger letters keep their middle, so the line they stand on is that much lower.
fn lower(size: f64, k: f64) -> f64 { 0.33 * size * (k - 1.0) }

// ---- The three parts of the page ----

const FACTORS: [&str; 2] = ["x#.##", "x##.##"]; const KINDS: [&str; 2] = ["Qi", "Physique"]; const GAINS: [&str; 4] = ["x#.## Qi", "x##.## Qi", "x#.## Physique", "x##.## Physique"];
const LEAST: f64 = 0.8; const CLEAR: f64 = 0.3;
const TIMES: [&str; 3] = ["#:##", "##:##", "###:##"]; const FOR_TIMES: [&str; 6] = ["#:##", "##:##", "###:##", "for #:##", "for ##:##", "for ###:##"]; const DAYS: [&str; 2] = ["####:##", "#####:##"];
fn kind_of(s: &str) -> &'static str { if s == "Qi" { "Qi" } else { "Physique" } }
/// 1 to 20 with two decimals, or 0.
fn factor(f: &Option<Found>) -> f64 { f.as_ref().filter(|f| f.sure()).and_then(|f| f.text.split(' ').next()?.get(1..)?.parse().ok()).filter(|d| (1.0..=20.0).contains(d)).unwrap_or(0.0) }
/// "37:30": minutes and seconds, or None.
fn time(f: &Option<Found>, most: i64) -> Option<Span> {
    let f = f.as_ref().filter(|f| f.sure())?; let m = caps(re!(r"(\d+):(\d\d)\z"), &f.text)?; let (minutes, seconds): (i64, i64) = (m[1].parse().ok()?, m[2].parse().ok()?);
    let t = minutes * MINUTE + seconds * SECOND; (seconds < 60 && !(m[1].len() > 1 && m[1].starts_with('0')) && t <= most * MINUTE).then_some(t)
}

/// The lines of the list. Only those with their whole frame are fully visible.
fn rows(g: &Game, at: &Place) -> Vec<PillRow> {
    let mut all = vec![];
    // The space between the buttons and the box above them has the same height, so the first one is looked at when the letters are known.
    let mut frames = frames(g, at.area(512.0, 380.0, 738.0, 892.0), at.one, 28.5); if frames.len() > 1 { frames.rotate_left(1); }
    for y in frames {
        let top = (y - at.top) / at.one; let mut s = Strip::new(g, at.area(500.0, top + 2.0, 800.0, top + 26.0), at.one).gray(); let line = y + 18.0 * at.one;
        // Both together, because the time alone could look like a factor.
        let gain = s.find("line", 16.0, line, 1.6, &|_| at.x(545.0), &|_| at.x(655.0), &GAINS); let times = factor(&gain); let Some(gain) = gain.filter(|_| times > 0.0) else { continue; };
        let line = gain.line; let size = 16.0 * gain.k; let lasts = s.read(size, line, 0.5, gain.right, gain.right + 14.0 * at.one * gain.k, &FOR_TIMES); let Some(adds) = time(&lasts, 120).filter(|t| *t >= MINUTE) else { continue; }; let Some(lasts) = lasts else { continue; };
        // "Qi and Physique" or anything else that is not known.
        // Further right the label above comes down to the line, so only the lower half of the letters counts there.
        if !s.blank(line, size, gain.right, lasts.left) || !s.blank(line, size, lasts.right, at.x(740.0).min(lasts.right + 14.0 * at.one)) || !s.blank(line, size * 0.6, lasts.right, at.x(792.0)) { continue; }
        let count = count(g, at, top); if count == 0 { continue; }
        all.push(PillRow { at: g.part(at.x(662.0), y), icon: (!fades(g, at, y)).then(|| g.small(at.x(477.0), line - (18.0 + lower(16.0, gain.k)) * at.one, at.one)), ..PillRow::new(kind_of(gain.text.split(' ').nth(1).unwrap_or("")), times, adds, count) });
    }
    all.sort_by(|a, b| a.at.1.total_cmp(&b.at.1)); all
}
/// At the ends of the list the lines fade into the paper: then one of the two lines of the frame is much paler than the other. The upper one is always a little darker.
fn fades(g: &Game, at: &Place, y: f64) -> bool {
    let dark = |way: f64| { let ink = g.across(corners(at.x(512.0) as i32, (y + (way * 28.5 - 3.5) * at.one).floor() as i32, at.x(738.0) as i32, (y + (way * 28.5 + 3.5) * at.one).ceil() as i32)); ink.iter().fold(0.0, |a: f64, b| a.max(*b)) - ink.iter().fold(255.0, |a: f64, b| a.min(*b)) };
    let (upper, lower) = (dark(-1.0), dark(1.0));
    // Measured from 60 to 120 % UI Scale: at least .40 for a whole line, at most .27 for a fading one.
    upper < 0.5 * lower || lower < 0.34 * upper
}
/// The middle of each frame in this part of the picture that can be seen above and below. `half`: from its middle to its edge.
pub(super) fn frames(g: &Game, r: Rect, one: f64, half: f64) -> Vec<f64> {
    let ink = g.across(r); let n = ink.len(); let near = ((4.0 * one).round_ties_even() as usize).max(2); let mut found: Vec<(f64, f64)> = vec![];
    // Brighter on both sides of it. The golden frame of the chosen line shines over to the next one, so not only the points at that distance count.
    let edge: Vec<f64> = (0..n).map(|y| { let (mut above, mut below) = (ink[y], ink[y]); for d in 1..=near { above = above.min(ink[y.saturating_sub(d)]); below = below.min(ink[(y + d).min(n - 1)]); } ink[y] - above.max(below) }).collect();
    let best = |y: f64| { let (mut i, mut most) = ((y - 1.3 * one).ceil() as i64, 0.0f64); while i as f64 <= y + 1.3 * one { if i >= 0 && (i as usize) < n { most = most.max(edge[i as usize]); } i += 1; } most };
    let mut y = (half - 0.5) * one; while y < n as f64 { let fits = best(y - half * one).min(best(y + half * one)); if fits > 8.5 { found.push((y, fits)); } y += 0.5; }
    // Neighbors that are one line of the list.
    let (mut all, mut n) = (vec![], 0);
    while n < found.len() { let mut m = n; while m + 1 < found.len() && found[m + 1].0 - found[m].0 < 1.1 { m += 1; } let most = found[n..=m].iter().map(|f| f.1).fold(0.0, f64::max); let top: Vec<f64> = found[n..=m].iter().filter(|f| f.1 > most * 0.9).map(|f| f.0).collect(); all.push(r.y as f64 + 0.5 + (top[0] + top[top.len() - 1]) / 2.0); n = m + 1; }
    all
}
/// "x3" at the right end, or 0. The frame goes through its last digit, but only as a pale line from top to bottom.
fn count(g: &Game, at: &Place, top: f64) -> i32 {
    let mut s = Strip::with(g, at.area(832.0, top - 15.0, 888.0, top + 15.0), at.one, 0, true, false); let line = at.y(top + 6.0);
    let Some(f) = s.find("count", 18.0, line, 2.2, &|k| at.x(if k > 1.1 { 833.0 } else { 838.0 }), &|_| at.x(872.0), &["x#", "x##", "x###"]).filter(Found::sure) else { return 0; };
    if f.text.as_bytes()[1] == b'0' || (f.right - at.x(883.5)).abs() > 3.0 * at.one || !s.blank(f.line, 18.0 * f.k, at.x(833.0), f.left) { return 0; }
    f.text[1..].parse().unwrap_or(0)
}

/// No box "Running now" at all: the list is at its very top, and the buttons "All", "Qi" and "Physique" stand where the box would be. A list that is only scrolled down is not that.
fn gone(g: &Game, at: &Place) -> bool {
    // The bar beside the list shows how far it is scrolled. Without a bar there is nothing to scroll.
    let bar: Vec<bool> = (0..124).map(|n| g.tan(at.area(895.0, 387.0 + 4.0 * n as f64, 898.0, 389.0 + 4.0 * n as f64))).collect(); if !bar[1] && bar.contains(&true) { return false; }
    KINDS.iter().all(|name| {
        let qi = *name == "Qi"; let r = at.area(if qi { 610.0 } else { 762.0 }, 388.0, if qi { 728.0 } else { 878.0 }, 420.0); let (x, y) = (if qi { 661.5 } else { 793.5 } + 8.0 * long(name), at.y(409.0));
        // The chosen one has light letters on brown.
        [false, true].into_iter().any(|light| Strip::with(g, r, at.one, if light { 2 } else { 0 }, false, light).find("button", 16.0, y, 5.0, &|k| at.x(x - 8.0 * k * long(name) - 4.0), &|k| at.x(x - 8.0 * k * long(name) + 4.0), &[name]).is_some_and(|f| f.sure()))
    })
}

/// The box "Running now". It is above the list and goes away with it when that is scrolled.
fn now(g: &Game, at: &Place, page: &mut PillPage) {
    let mut s = Strip::new(g, at.area(446.0, 385.0, 890.0, 434.0), at.one); let title = s.find("running", 16.0, at.y(400.0), 5.0, &|_| at.x(449.0), &|_| at.x(455.0), &["Running now"]).filter(Found::sure);
    let Some(title) = title else { if gone(g, at) { page.qi = Some(Running::default()); page.physique = Some(Running::default()); } return; };
    let line = title.line + (23.0 - lower(16.0, title.k)) * at.one; let mut all: HashMap<&str, Option<Running>> = HashMap::new(); let mut parts: Vec<(f64, f64)> = vec![]; let mid = (line - at.top) / at.one; let mut s = Strip::new(g, at.area(446.0, mid - 17.0, 890.0, mid + 8.0), at.one);
    for name in KINDS {
        let Some(kind) = s.find(&format!("now {name}"), 18.0, line, 2.4, &|_| at.x(447.0), &|_| at.x(820.0), &[name]).filter(Found::sure) else { continue; };
        // The whole of it has one size, and the longer text tells it better.
        let (mut r, mut end) = (None, kind.right); let times = s.near(kind.k, 18.0, line, 2.4, &|_| kind.right, &|k| kind.right + 10.0 * k * at.one, &FACTORS); let much = times.as_ref().map_or(kind.k, |t| t.k); let size = 18.0 * much; let gain = factor(&times);
        if let Some(times) = times {
            // The Fortune Pill lasts for days. Such a long time is looked for only when no short one fits.
            for some in [&TIMES[..], &DAYS[..]] {
                if r.is_some() { break; } let base = times.line - lower(18.0, much) * at.one; let left = s.near(much, 18.0, base, 0.6, &|_| times.right, &|_| times.right + 18.0 * at.one * much, some); let Some(t) = time(&left, 99999) else { continue; }; let Some(left) = left else { continue; }; if gain == 0.0 || t > PillPlan::FULL && gain > 3.005 { continue; }
                // "153:30 paused" or "198:29 left".
                let word = s.near(much, 18.0, base, 0.6, &|_| left.right, &|_| left.right + 14.0 * at.one * much, &["paused", "left"]).filter(Found::sure); end = word.as_ref().map_or(left.right, |w| w.right); let stands = left.line;
                if let Some(word) = word { if s.blank(stands, size, kind.right, times.left) && s.blank(stands, size, times.right, left.left) && s.blank(stands, size, left.right, word.left) && s.blank(stands, size, word.right, at.x(889.0).min(word.right + 12.0 * at.one)) { r = Some(Running { times: gain, left: t, paused: word.text == "paused" }); } }
            }
        }
        all.insert(name, r); if r.is_some() { parts.push((kind.left, end)); }
    }
    // A kind that is not named has no pill, but only when all that stands there is known.
    parts.sort_by(|a, b| a.0.total_cmp(&b.0)); let (mut from, mut known) = (at.x(449.0), true); for p in parts { known &= s.blank(line, 18.0, from, p.0); from = p.1; } known &= s.blank(line, 18.0, from, at.x(887.0)) && all.values().all(|r| r.is_some());
    let none = known.then(Running::default); page.qi = all.get("Qi").copied().unwrap_or(none); page.physique = all.get("Physique").copied().unwrap_or(none);
}

const GRADES: [&str; 13] = ["Mortal", "Earth", "Heaven", "Spirit", "Profound", "Immortal", "Divine", "Primordial", "Transcendent", "Sovereign", "Origin", "Dao", "Supreme"];
fn right(g: &Game, at: &Place, page: &mut PillPage) {
    let mut s = Strip::new(g, at.area(1019.0, 426.0, 1470.0, 450.0), at.one).gray(); let line = at.y(443.0); let mut count = 0; let mut have = s.find("have", 16.0, line, 2.8, &|_| at.x(1060.0), &|_| at.x(1370.0), &["grade_You have"]); let much = have.as_ref().map_or(1.0, |h| h.k); let size = 16.0 * much;
    if let Some(h) = have.clone().filter(Found::sure) { have = s.read(size, h.line, 0.5, h.left - 2.0 * at.one, h.left + 2.0 * at.one, &["grade_You have #", "grade_You have ##", "grade_You have ###"]); }
    if let Some(have) = have.filter(|h| h.sure() && h.text.as_bytes().get(15).is_some_and(|c| *c != b'0')) { if s.blank(line, size, have.right, at.x(1468.0).min(have.right + 14.0 * at.one)) {
        let line = have.line; count = have.text[15..].parse().unwrap_or(0); let mut word: Option<Found> = None;
        for w in GRADES {
            let from = have.left - (4.0 + 16.0 * long(w)) * much * at.one; let Some(f) = s.read(size, line, 1.0, from - 5.0 * at.one, from + 5.0 * at.one, &[w]).filter(Found::sure) else { continue; };
            if s.blank(line, size, f.left - 7.0 * at.one, f.left) && s.blank(line, size, f.right, have.left) && word.as_ref().is_none_or(|o| f.fits > o.fits) { word = Some(f); }
        }
        page.grade = match word { Some(w) => Some(w.text), None => (!s.blank(line, size, have.left - 40.0 * at.one, have.left)).then(|| "?".into()) };
    } }
    let mut s = Strip::new(g, at.area(1015.0, 452.0, 1330.0, 488.0), at.one); let times = s.find("times", 25.5, at.y(478.0), 3.5, &|_| at.x(1017.0), &|_| at.x(1028.0), &FACTORS); let gain = factor(&times);
    if let Some(times) = times.filter(|_| count > 0 && gain > 0.0) {
        let (line, size) = (times.line, 25.5 * times.k); let kind = s.read(size, line, 1.0, times.right, times.right + 14.0 * times.k * at.one, &KINDS).filter(Found::sure); let mut below = Strip::new(g, at.area(1015.0, 488.0, 1330.0, 519.0), at.one); let lasts = below.find("lasts", 18.0, at.y(507.5), 4.0, &|_| at.x(1018.0), &|_| at.x(1028.0), &["for #:##", "for ##:##", "for ###:##"]); let adds = time(&lasts, 120);
        if let (Some(kind), Some(adds), Some(lasts)) = (kind, adds, lasts) { if adds >= MINUTE && s.blank(line, size, times.right, kind.left) && s.blank(line, size, kind.right, at.x(1328.0)) && below.blank(lasts.line, 18.0 * lasts.k, lasts.right, at.x(1328.0)) { page.chosen = Some(PillRow::new(kind_of(&kind.text), gain, adds, count)); } }
    }
    if !g.brown(at.area(1060.0, 832.0, 1140.0, 866.0)) || !g.brown(at.area(1360.0, 832.0, 1440.0, 866.0)) { return; }
    // It stands in the middle, and the time behind it can be shorter or longer.
    let begins = |k: f64, text: &str| 1248.5 - 21.0 * k * long(text) / 2.0; let mut s = Strip::with(g, at.area(1110.0, 830.0, 1390.0, 868.0), at.one, 2, false, true);
    let mut so = s.find("take", 21.0, at.y(855.5), 2.8, &|k| at.x(begins(k, "Take (adds 000:00)") - 3.0), &|k| at.x(begins(k, "Take (adds 0:00)") + 6.0), &["Take (adds"]).is_some_and(|f| f.sure());
    // While no pill of this kind works, only the word stands there, in the middle.
    if !so { if let Some(t) = s.find("take", 21.0, at.y(855.5), 2.8, &|k| at.x(begins(k, "Take") - 4.0), &|k| at.x(begins(k, "Take") + 4.0), &["Take"]).filter(Found::sure) { so = s.blank(t.line, 21.0 * t.k, at.x(1130.0), t.left) && s.blank(t.line, 21.0 * t.k, t.right, at.x(1370.0)); } }
    if so { page.take = Some(g.part(at.x(1248.0), at.y(849.0))); }
}

// ---- The picture ----

pub(super) struct Game { p: Picture }
/// The value that this part of all lies below.
fn below(many: &[i32; 256], part: f64) -> i32 { let least = (many.iter().sum::<i32>() as f64 * part) as i32; let (mut so, mut v) = (0, 0); while v < 255 { so += many[v]; if so > least { break; } v += 1; } v as i32 }
impl Game {
    pub fn part(&self, x: f64, y: f64) -> At { (x / self.p.w as f64, y / self.p.h as f64) }
    /// How much red (0), green (1) or blue (2) there is. Outside of the picture it is the edge.
    fn color(&self, x: i32, y: i32, which: usize) -> i32 { self.p.data[4 * (y.clamp(0, self.p.h - 1) * self.p.w + x.clamp(0, self.p.w - 1)) as usize + 2 - which] as i32 }
    /// 0 for gray, more for a color.
    fn colorful(&self, x: i32, y: i32) -> i32 { let (a, b, c) = (self.color(x, y, 0), self.color(x, y, 1), self.color(x, y, 2)); a.max(b).max(c) - a.min(b).min(c) }
    fn all(r: Rect) -> impl Iterator<Item = (i32, i32)> { (r.y..r.y + r.h).flat_map(move |y| (r.x..r.x + r.w).map(move |x| (x, y))) }
    /// How often each red is there.
    fn reds(&self, r: Rect) -> [i32; 256] { let mut many = [0; 256]; for (x, y) in Self::all(r) { many[self.color(x, y, 0) as usize] += 1; } many }
    /// How bright it usually is there.
    pub fn paper(&self, r: Rect) -> i32 { below(&self.reds(r), 0.5) }
    /// How much more red than blue the letters there have.
    fn gold(&self, r: Rect) -> f64 {
        let all = self.reds(r); let (paper, letter) = (below(&all, 0.75), below(&all, 0.02)); let (mut sum, mut n) = (0, 0);
        for (x, y) in Self::all(r) { let red = self.color(x, y, 0); if red < letter + (paper - letter) / 3 { sum += red - self.color(x, y, 2); n += 1; } }
        if n == 0 { 0.0 } else { sum as f64 / n as f64 }
    }
    fn share(&self, r: Rect, is: impl Fn(i32, i32, i32) -> bool) -> i32 { Self::all(r).filter(|(x, y)| is(self.color(*x, *y, 0), self.color(*x, *y, 1), self.color(*x, *y, 2))).count() as i32 }
    /// The bar beside a list.
    fn tan(&self, r: Rect) -> bool { self.share(r, |red, _, blue| red - blue > 28) * 10 > r.w * r.h * 6 }
    /// A brown button.
    fn brown(&self, r: Rect) -> bool { self.share(r, |a, b, c| super::brown((a, b, c))) * 10 > r.w * r.h * 7 }
    /// The small picture with its middle there, 38 points wide in a game of 1920 x 1040, as `ICON` times as many colors.
    fn small(&self, x: f64, y: f64, one: f64) -> Vec<u8> {
        const N: usize = super::pills::ICON; const MANY: usize = 5; let cell = 38.0 * one / N as f64; let mut all = Vec::with_capacity(3 * N * N);
        // A little more than its own place, so that a shift by a part of a point changes little.
        let spot = |u: usize, i: usize| (u as f64 + 0.5 - N as f64 / 2.0 + 1.6 * ((i as f64 + 0.5) / MANY as f64 - 0.5)) * cell - 0.5;
        for v in 0..N { for u in 0..N { for which in 0..3 { let mut sum = 0.0; for j in 0..MANY { for i in 0..MANY { sum += self.between(x + spot(u, i), y + spot(v, j), which); } } all.push((sum / (MANY * MANY) as f64).round_ties_even() as u8); } } }
        all
    }
    fn between(&self, x: f64, y: f64, which: usize) -> f64 { let (a, b) = (x.floor() as i32, y.floor() as i32); let (u, v) = (x - a as f64, y - b as f64); let c = |x, y| self.color(x, y, which) as f64; (c(a, b) * (1.0 - u) + c(a + 1, b) * u) * (1.0 - v) + (c(a, b + 1) * (1.0 - u) + c(a + 1, b + 1) * u) * v }
    /// For each line of the picture how dark three quarters of it are at least. Letters have gaps, a frame has none.
    fn across(&self, r: Rect) -> Vec<f64> {
        (0..r.h).map(|y| { let mut many = [0; 256]; for x in 0..r.w { let c = |n| self.color(r.x + x, r.y + y, n); many[255 - c(0).min(c(1)).min(c(2)) as usize] += 1; } let (mut so, mut v) = (many[0], 0); while so <= r.w / 4 && v < 255 { v += 1; so += many[v]; } v as f64 }).collect()
    }
}

/// A text that was found.
#[derive(Clone, Debug)]
pub(super) struct Found {
    pub text: String, pub left: f64, pub right: f64, pub line: f64,
    /// How much larger or smaller than usual its letters are, beside the menu itself.
    pub k: f64,
    /// The way it was asked for, and the line and the letters in quarters of a pixel.
    way: String, row: i32, places: Vec<i32>,
    /// How much of all that is dark there the letters explain, 0 to 1. `apart`: how much nearer it is to this digit than to the next one, 1 when it is just this one and 0 in the middle between both. `weak`: how well the worst letter fits.
    fits: f64, apart: f64, weak: f64,
}
impl Found { pub fn sure(&self) -> bool { self.fits >= LEAST && self.apart >= CLEAR && self.weak >= 0.45 } }

/// How well a letter fits at each place of a line, in quarters of a pixel. Filled when needed.
struct Map { shapes: [Option<Arc<Shape>>; 4], fits: Vec<f32>, row: i32, line: i32, c: char, size: f32 }
impl Map {
    fn of(&mut self, x: i32) -> Arc<Shape> { let (c, size, line) = (self.c, self.size, self.line); self.shapes[(x & 3) as usize].get_or_insert_with(|| Shape::of(c, size, x & 3, line & 3)).clone() }
    fn own(&mut self, x: i32) -> f32 { self.of(x).own }
    fn at(&mut self, ink: &[f32], x: i32) -> f32 {
        if x < 0 || x as usize >= self.fits.len() { return -1000.0; } let known = self.fits[x as usize]; if !known.is_nan() { return known; }
        let s = self.of(x); let from = self.row + (x >> 2);
        let v = if from + s.first < 0 || from + s.last >= ink.len() as i32 { -1000.0 } else { s.places.iter().zip(&s.dark).map(|(p, d)| ink[(from + p) as usize] * d).sum() };
        self.fits[x as usize] = v; v
    }
}
/// A part of the picture as ink: 0 is paper, 1 is black.
pub(super) struct Strip<'a> { left: i32, top: i32, w: i32, h: i32, ink: Vec<f32>, /** The same ink with an empty margin around it, and each line of it `LINE` long, so that a letter is only a list of places. */ wide: Vec<f32>, one: f64, game: &'a Game, gray: bool, maps: Vec<Map>, index: HashMap<(char, i32, u32), usize> }
type Begin<'b> = &'b dyn Fn(f64) -> f64;
impl<'a> Strip<'a> {
    const DIM: f32 = 0.55; const FINE: f64 = 0.925;
    pub fn new(g: &'a Game, r: Rect, one: f64) -> Self { Self::with(g, r, one, 0, false, false) }
    /// `columns`: the paper of each column alone, for a line from top to bottom behind the letters. `light`: light letters.
    fn with(game: &'a Game, r: Rect, one: f64, color: usize, columns: bool, light: bool) -> Self {
        let (w, h) = (r.w, r.h); let mut ink = vec![0f32; (w * h) as usize]; let half = if columns { 0 } else { (10.0 * one) as i32 + 1 }; let mut many = [0i32; 256];
        let own: Vec<u8> = Game::all(r).map(|(x, y)| game.color(x, y, color) as u8).collect();
        let column = |many: &mut [i32; 256], x: i32, add: i32| if x >= 0 && x < w { for y in 0..h { many[own[(y * w + x) as usize] as usize] += add; } };
        for x in 0..half { column(&mut many, x, 1); }
        for x in 0..w {
            column(&mut many, x + half, 1); column(&mut many, x - half - 1, -1); let n = h * ((w - 1).min(x + half) - (x - half).max(0) + 1); let least = n as f64 * 0.35;
            // Letters cover less than half of it.
            let (mut paper, mut so) = (if light { 0 } else { 255usize }, 0); loop { so += many[paper]; if so as f64 >= least || paper == if light { 255 } else { 0 } { break; } if light { paper += 1; } else { paper -= 1; } }
            let paper = paper as f32; for y in 0..h { let i = (y * w + x) as usize; let v = own[i] as f32; ink[i] = if light { (v - paper) / (255.0 - paper).max(1.0) } else { (paper - v) / paper.max(1.0) }.max(0.0); }
        }
        Strip { left: r.x, top: r.y, w, h, ink, wide: vec![], one, game, gray: false, maps: vec![], index: HashMap::new() }
    }
    /// The letters to read are gray. Words in a color stand beside them and are taken away.
    pub fn gray(mut self) -> Self { self.gray = true; for i in 0..self.ink.len() { let (x, y) = (self.left + i as i32 % self.w, self.top + i as i32 / self.w); self.ink[i] = self.ink[i].min(1.25 * Self::DIM) * ((60 - self.game.colorful(x, y)) as f32 / 25.0).clamp(0.0, 1.0); } self }
    fn widen(&mut self) {
        if !self.wide.is_empty() { return; } self.wide = vec![0.0; ((self.h + 2 * MARGIN) * LINE) as usize]; let n = self.w.min(LINE - 2 * MARGIN) as usize;
        for y in 0..self.h { let (a, b) = (((y + MARGIN) * LINE + MARGIN) as usize, (y * self.w) as usize); self.wide[a..a + n].copy_from_slice(&self.ink[b..b + n]); }
    }
    fn map(&mut self, c: char, line: i32, size: f32) -> usize {
        self.widen(); let (maps, w) = (&mut self.maps, self.w); *self.index.entry((c, line, size.to_bits())).or_insert_with(|| { maps.push(Map { shapes: Default::default(), fits: vec![f32::NAN; 4 * w as usize], row: ((line >> 2) + MARGIN) * LINE + MARGIN, line, c, size }); maps.len() - 1 })
    }

    /// The text that fits best, or None. In `ways` a # is any digit. `size`: of the letters in a game of 1920 x 1040, `line`: where they stand, give or take `far`, `from` and `to`: where the text may begin.
    pub fn read(&mut self, size: f64, line: f64, far: f64, from: f64, to: f64, ways: &[&str]) -> Option<Found> {
        let s = round(size * self.one); let mut best: Option<Found> = None; let mut most = 0.0; let (mut middle, reach) = (((line - self.top as f64) * 4.0).round_ties_even() as i32, (far * self.one * 4.0).ceil() as i32);
        let (a, b) = ((((from - self.left as f64) * 4.0).floor() as i32).max(0), (((to - self.left as f64) * 4.0).ceil() as i32).min(4 * self.w - 1)); if b < a { return None; }
        let strong = if self.gray { Self::DIM as f64 } else { self.strong(a, b + (4.0 * s as f64 * ways.iter().map(|w| long(&w.replace('#', "0"))).fold(0.0, f64::max)) as i32, middle, s) }; if strong < 0.08 { return None; }
        // First roughly, in steps of half a pixel, then exactly near the best place.
        let begins = self.begins(a, b, middle, s, strong); let (first, last) = (middle - reach, middle + reach); let mut y = first;
        while y <= last { for way in ways { if let Some((f, gain)) = self.fit(s, y, a, &begins, way, strong, most, 2) { most = gain; best = Some(f); middle = y; } } y += 2; }
        let rough = best?; let near = (rough.places[0] - 3 - a).max(0); let begins = vec![true; ((b - a).min(near + 6) - near + 1).max(0) as usize]; most = 0.0; let mut best = None;
        for y in middle - 1..=middle + 1 { if let Some((f, gain)) = self.fit(s, y, a + near, &begins, &rough.way, strong, most, 1) { most = gain; best = Some(f); } }
        let mut best = best.unwrap_or(rough); self.judge(&mut best, s); Some(best)
    }
    /// Like `read`, for a text whose size is only about known.
    pub fn near(&mut self, k: f64, size: f64, line: f64, far: f64, from: Begin, to: Begin, ways: &[&str]) -> Option<Found> { self.around(k, size, line, far, from, to, ways, false) }
    /// `all`: takes the best size, not the first good one.
    #[allow(clippy::too_many_arguments)]
    fn around(&mut self, k: f64, size: f64, line: f64, far: f64, from: Begin, to: Begin, ways: &[&str], all: bool) -> Option<Found> {
        let mut best: Option<Found> = None;
        for way in [0.0, -0.025, 0.025, -0.05, 0.05] { if let Some(f) = self.sized(k + way, size, line, far, from, to, ways) { if best.as_ref().is_none_or(|b| if f.sure() == b.sure() { f.fits > b.fits + 0.004 } else { f.sure() }) { best = Some(f); } } if !all && best.as_ref().is_some_and(|b| b.sure() && b.fits > Self::FINE) { break; } }
        best
    }
    /// Like `read`, for a text that has a size of its own. `name`: under which this size is remembered, `from` and `to`: where it may begin when it has that size.
    #[allow(clippy::too_many_arguments)]
    pub fn find(&mut self, name: &str, size: f64, line: f64, far: f64, from: Begin, to: Begin, ways: &[&str]) -> Option<Found> {
        let had = known(|m| m.factors.get(name).copied()); let keep = |k: f64| known(|m| { m.factors.insert(name.into(), k); }); let k = had.unwrap_or(1.0); let better = |f: &Found, b: &Option<Found>| b.as_ref().is_none_or(|b| f.fits > b.fits);
        let mut best = self.sized(k, size, line, far, from, to, ways); if best.as_ref().is_some_and(|b| b.sure() && b.fits > if had.is_some() { 0.9 } else { Self::FINE }) { keep(k); return best; }
        if had.is_some() {
            // A text that is not there has no size. But the game squeezes a long one, then it fits a little.
            best = self.near(k, size, line, far, from, to, ways); let b = best.as_ref()?; let fine = b.sure() && b.fits > 0.9; if b.fits < 0.6 || fine { if fine { keep(b.k); } return best; }
        } else if let Some(f) = self.around(likely(name, self.one).min(1.8), size, line, far, from, to, ways, true) { if f.sure() && f.fits > 0.9 { keep(f.k); return Some(f); } if better(&f, &best) { best = Some(f); } }
        // The letters are never much larger than in a large window. A text fits a little also when it is a tenth too small, so first in large steps.
        let most = (1.1 / self.one * (self.game.p.h as f64 / 1040.0).max(1.0)).clamp(1.15, 1.85); let mut o = 0.85; while o <= most { if let Some(f) = self.sized(o, size, line, far, from, to, ways) { if better(&f, &best) { best = Some(f); } } o += 0.1; }
        let mut k = best.as_ref()?.k; for step in [0.05, 0.025, 0.0125] { for way in [-1.0, 1.0] { if let Some(f) = self.sized(k + way * step, size, line, far, from, to, ways) { if better(&f, &best) { best = Some(f); } } } k = best.as_ref()?.k; }
        if let Some(b) = best.as_ref().filter(|b| b.sure() && b.fits > 0.87) { keep(b.k); } best
    }
    #[allow(clippy::too_many_arguments)]
    fn sized(&mut self, k: f64, size: f64, line: f64, far: f64, from: Begin, to: Begin, ways: &[&str]) -> Option<Found> { let mut f = self.read(size * k, line + lower(size, k) * self.one, far, from(k), to(k), ways)?; f.k = k; Some(f) }
    /// Where a text may begin: a little before ink that has a gap on its left.
    fn begins(&self, from: i32, to: i32, line: i32, size: f32, strong: f64) -> Vec<bool> {
        let (n, s) = ((to - from + 1) as usize, size as f64); if (n as f64) < 2.0 * s { return vec![true; n]; } let mut all = vec![false; n];
        let gap = ((0.12 * s).round_ties_even() as i32).max(1); let (mut clear, first, last) = (gap, ((line / 4) as f64 - 0.65 * s).max(0.0) as i32, (self.h - 1).min(line / 4)); let mut x = (from / 4 - gap).max(0);
        while x < self.w && x as f64 <= (to / 4) as f64 + 0.3 * s {
            if !(first..=last).any(|y| self.ink[(y * self.w + x) as usize] as f64 > 0.3 * strong) { clear += 1; }
            else { if clear >= gap { for i in from.max((4.0 * ((x - 1) as f64 - 0.16 * s)) as i32)..=to.min((4.0 * (x as f64 + 0.75 + 0.06 * s)) as i32) { all[(i - from) as usize] = true; } } clear = 0; }
            x += 1;
        }
        all
    }
    #[allow(clippy::too_many_arguments)]
    fn fit(&mut self, size: f32, line: i32, from: i32, begins: &[bool], way: &str, strong: f64, most: f64, step: i32) -> Option<(Found, f64)> {
        const NO: f32 = -1e9; let signs: Vec<char> = way.chars().collect(); let n = signs.len(); let unit = 4.0 * size as f64 / step as f64;
        let wide: Vec<i32> = signs.iter().map(|c| (unit * wide(if *c == '#' { '0' } else { *c })).round_ties_even() as i32).collect(); let slack: Vec<i32> = signs.iter().map(|c| (4 / step - 1).max((unit * match c { '_' => 0.25, ' ' | 'Y' | 'T' => 0.14, _ => 0.07 }).round_ties_even() as i32)).collect();
        let count = (begins.len() as i32 + step - 1) / step + wide.iter().sum::<i32>() + slack.iter().sum::<i32>() + 1; let mut now: Vec<f32> = (0..count).map(|x| if begins.get((x * step) as usize) == Some(&true) { 0.0 } else { NO }).collect(); let (mut back, mut which) = (Vec::with_capacity(n), Vec::with_capacity(n));
        let (a2, aa) = ((2.0 * strong) as f32, (strong * strong) as f32);
        for i in 0..n {
            let (mut next, mut before, mut letter) = (vec![NO; count as usize], vec![0i32; count as usize], vec!['\0'; count as usize]); let loose = aa * 0.004 * size * step as f32 / slack[i] as f32;
            let any: Vec<(char, Option<usize>)> = if signs[i] == '#' { ('0'..='9').map(|c| (c, Some(self.map(c, line, size)))).collect() } else if empty(signs[i]) { vec![(signs[i], None)] } else { vec![(signs[i], Some(self.map(signs[i], line, size)))] };
            for x in 0..count {
                let so = now[x as usize]; if so < -1e8 { continue; } let (mut good, mut best, at) = (f32::MIN, ' ', from + x * step);
                for (c, m) in &any { let g = match m { None => 0.0, Some(m) => { let m = &mut self.maps[*m]; a2 * m.at(&self.wide, at) - aa * m.own(at) } }; if g > good { good = g; best = *c; } }
                for d in -slack[i]..=slack[i] { let to = x + wide[i] + d; if to < 0 || to >= count { continue; } let v = so + good - loose * (d * d) as f32; if v > next[to as usize] { next[to as usize] = v; before[to as usize] = x; letter[to as usize] = best; } }
            }
            now = next; back.push(before); which.push(letter);
        }
        let mut end = 0; for x in 1..now.len() { if now[x] > now[end] { end = x; } } let gain = now[end] as f64; if gain <= most { return None; }
        let (mut place, mut said) = (vec![0i32; n + 1], vec![' '; n]); place[n] = end as i32; for i in (0..n).rev() { let p = place[i + 1] as usize; place[i] = back[i][p]; said[i] = which[i][p]; }
        Some((Found { text: said.into_iter().collect(), left: 0.0, right: 0.0, line: 0.0, k: 1.0, way: way.into(), row: line, places: place.iter().map(|p| from + p * step).collect(), fits: 0.0, apart: 0.0, weak: 0.0 }, gain))
    }
    /// How sure that text is.
    fn judge(&mut self, f: &mut Found, size: f32) {
        // How strong the letters are there, now that they are known.
        let (said, way, line, place): (Vec<char>, Vec<char>, i32, Vec<i32>) = (f.text.chars().collect(), f.way.chars().collect(), f.row, f.places.clone()); let n = said.len(); let (mut sum, mut all) = (0f64, 0f64);
        for i in 0..n { if !empty(said[i]) { let m = self.map(said[i], line, size); sum += self.maps[m].at(&self.wide, place[i]) as f64; all += self.maps[m].own(place[i]) as f64; } }
        let a = (sum / all).max(0.001); let at = |i: usize| place[i] as f64 / 4.0; f.left = self.left as f64 + at(0); f.right = self.left as f64 + at(n); f.line = self.top as f64 + line as f64 / 4.0; f.apart = 9.0; f.weak = 9.0; f.fits = if sum <= 0.0 { 0.0 } else { sum * sum / (all * self.energy(at(0), at(n), line, size)) };
        for i in 0..n {
            if empty(said[i]) { continue; } let x = place[i]; let m = self.map(said[i], line, size); let (shape, fit) = (self.maps[m].of(x), self.maps[m].at(&self.wide, x) as f64); let own = a * a * shape.own as f64; let mine = 2.0 * a * fit - own; f.weak = f.weak.min(mine / own);
            if way[i] != '#' { continue; }
            for c in ('0'..='9').filter(|c| *c != said[i]) { let o = self.map(c, line, size); for d in -2..3 { let other = self.maps[o].of(x + d); let its = self.maps[o].at(&self.wide, x + d) as f64; f.apart = f.apart.min((mine - 2.0 * a * its + a * a * other.own as f64) / (a * a * Shape::between(&shape, &other, ((x + d) >> 2) - (x >> 2)))); } }
        }
    }
    /// How dark the darkest letters are.
    fn strong(&self, from: i32, to: i32, line: i32, size: f32) -> f64 {
        let mut all = vec![]; for y in ((line / 4) as f64 - 0.7 * size as f64).max(0.0) as i32..=(self.h - 1).min(line / 4) { for x in (from / 4).max(0)..=(self.w - 1).min(to / 4) { all.push(self.ink[(y * self.w + x) as usize]); } }
        if all.is_empty() { return 0.0; } all.sort_by(f32::total_cmp); all[(all.len() as f64 * 0.97) as usize] as f64
    }
    fn energy(&self, from: f64, to: f64, line: i32, size: f32) -> f64 {
        let (mut sum, mid, s) = (1e-6, (line / 4) as f64, size as f64); let mut y = (mid - 0.75 * s).max(0.0) as i32; let (a, b) = ((from.round_ties_even() as i32).max(0), self.w.min(to.round_ties_even() as i32));
        while y < self.h && y as f64 <= mid + 0.25 * s { for x in a..b { let v = self.ink[(y * self.w + x) as usize]; sum += (v * v) as f64; } y += 1; }
        sum
    }
    /// Nothing stands between these two places.
    pub fn blank(&self, line: f64, size: f64, from: f64, to: f64) -> bool {
        let s = round(size * self.one); let y = ((line - self.top as f64) * 4.0).round_ties_even() as i32; let (least, wide) = (0.25 * Shape::of('1', s, 0, 0).own as f64 * 0.16, 0.4 * s as f64);
        let (mut x, end) = (from - self.left as f64 + 0.8 * self.one, to - self.left as f64 - 0.8 * self.one); while x < end { if self.energy(x, end.min(x + wide), y, s) > least { return false; } x += 0.5 * wide; } true
    }
}
/// Two looks at the same window differ a little in size, but shall use the same letters.
fn round(size: f64) -> f32 { ((size * 20.0).round_ties_even() / 20.0) as f32 }
/// A gap between two words, or a wide one between two texts.
fn empty(c: char) -> bool { c == ' ' || c == '_' }

/// A line of the ink with its margin, and that margin.
const LINE: i32 = 640; const MARGIN: i32 = 40;
/// One letter in one size, as it looks when it stands at so many quarters of a pixel.
pub(super) struct Shape {
    /// From where the letter stands to the upper left corner.
    pub x: i32, pub y: i32, pub w: i32, pub h: i32, pub ink: Vec<f32>, /** The sum of its squares. */ own: f32,
    /// Its dark points only: where they are from the place where it stands, and how dark.
    places: Vec<i32>, dark: Vec<f32>, first: i32, last: i32,
}
const EM: i32 = 48; const UP: i32 = 38; const HIGH: i32 = 52; const PAD: i32 = 5;
/// The letters of the game, 48 pixels high in 16 grays, side by side. `WIDTHS`: how far it is to the next letter, in thousandths of the height.
const SIGNS: &str = "(),.0123456789:DEGHIMOPQRSTYabcdefghiklmnopqrstuvwxy";
const WIDTHS: [i32; 52] = [346, 346, 279, 279, 474, 474, 474, 474, 474, 474, 474, 474, 474, 474, 279, 638, 471, 602, 672, 315, 711, 651, 458, 651, 542, 411, 555, 549, 424, 477, 385, 490, 424, 318, 464, 490, 268, 471, 253, 773, 521, 484, 490, 482, 365, 339, 294, 464, 422, 667, 474, 419];
/// A plain picture, 1706 x 52, two points in a byte, the left one in the upper half. 0 is paper, 15 is black.
static SHEET: &[u8] = include_bytes!("letters.bin"); const SHEET_WIDE: i32 = 1706;
fn ink_at(x: i32, y: i32) -> i32 { let i = y * SHEET_WIDE + x; let two = SHEET[(i / 2) as usize] as i32; if i % 2 == 0 { two >> 4 } else { two & 15 } }
static STARTS: LazyLock<Vec<i32>> = LazyLock::new(|| { let mut all = vec![0]; for w in WIDTHS { all.push(all[all.len() - 1] + (w as f64 * EM as f64 / 1000.0 + 0.99) as i32 + 2 * PAD); } all });
type Made = HashMap<(char, i32, i32, i32), Arc<Shape>>; static MADE: LazyLock<Mutex<Made>> = LazyLock::new(Mutex::default);
fn sign(c: char) -> usize { SIGNS.find(c).expect("only the letters of the sheet are asked for") }
pub(super) fn wide(c: char) -> f64 { match c { ' ' => 0.244, '_' => 0.74, c => WIDTHS[sign(c)] as f64 / 1000.0 } }
/// How wide a text is, in heights of its letters.
pub(super) fn long(text: &str) -> f64 { text.chars().map(wide).sum() }
impl Shape {
    /// How different two of them are, the second one `right` pixels further.
    fn between(a: &Shape, b: &Shape, right: i32) -> f64 {
        let (mut both, dx, dy) = (0f64, b.x + right - a.x, b.y - a.y);
        for y in dy.max(0)..a.h.min(b.h + dy) { for x in dx.max(0)..a.w.min(b.w + dx) { both += (a.ink[(y * a.w + x) as usize] * b.ink[((y - dy) * b.w + x - dx) as usize]) as f64; } }
        (a.own as f64 + b.own as f64 - 2.0 * both).max(1e-6)
    }
    pub fn of(c: char, size: f32, x: i32, y: i32) -> Arc<Shape> {
        let key = (c, (size as f64 * 20.0).round_ties_even() as i32, x, y); let mut made = MADE.lock().unwrap_or_else(|e| e.into_inner()); if let Some(s) = made.get(&key) { return s.clone(); } if made.len() > 20000 { made.clear(); }
        let s = Arc::new(Self::make(c, size, x, y)); made.insert(key, s.clone()); s
    }
    fn make(c: char, size: f32, x: i32, y: i32) -> Shape {
        let n = sign(c); let (from, wide, k) = (STARTS[n], STARTS[n + 1] - STARTS[n], EM as f64 / size as f64); let (left, top) = ((-PAD as f64 / k).floor() as i32, (-UP as f64 / k).floor() as i32);
        let (w, h, many) = (((wide - PAD) as f64 / k + 1.0).ceil() as i32 - left, ((HIGH - UP) as f64 / k + 1.0).ceil() as i32 - top, k.ceil() as i32 + 1); let mut ink = vec![0f32; (w * h) as usize];
        for j in 0..h { for i in 0..w {
            let mut sum = 0; for v in 0..many { for u in 0..many { let spot = |at: i32, q: i32, n: i32| ((at as f64 - q as f64 / 4.0 + (n as f64 + 0.5) / many as f64) * k).floor() as i32; let (a, b) = (spot(left + i, x, u) + PAD, spot(top + j, y, v) + UP); if a >= 0 && b >= 0 && a < wide && b < HIGH { sum += ink_at(from + a, b); } } }
            ink[(j * w + i) as usize] = sum as f32 / (15 * many * many) as f32;
        } }
        // Without its empty edge.
        let own = ink.iter().map(|v| v * v).sum(); let on: Vec<(i32, i32)> = (0..ink.len()).filter(|i| ink[*i] > 0.01).map(|i| (i as i32 % w, i as i32 / w)).collect();
        let (x0, x1, y0, y1) = on.iter().fold((w, 0, h, 0), |b, p| (b.0.min(p.0), b.1.max(p.0), b.2.min(p.1), b.3.max(p.1))); let (nw, nh) = (x1 - x0 + 1, y1 - y0 + 1); let (x, y) = (left + x0, top + y0);
        let cut: Vec<f32> = (0..nw * nh).map(|i| ink[((i / nw + y0) * w + i % nw + x0) as usize]).collect(); let dots: Vec<i32> = (0..nw * nh).filter(|i| cut[*i as usize] > 0.01).collect(); let places: Vec<i32> = dots.iter().map(|i| (y + i / nw) * LINE + x + i % nw).collect();
        Shape { x, y, w: nw, h: nh, own, dark: dots.iter().map(|i| cut[*i as usize]).collect(), first: places.iter().copied().min().unwrap_or(0), last: places.iter().copied().max().unwrap_or(0), places, ink: cut }
    }
}
