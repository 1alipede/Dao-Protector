//! Reads the list "Active Effects" of the game from its picture. A row has an icon in a golden ring, a name, a small line below it, and the time on the right.
use super::pill_reader::{long, Shape};
use super::{caps, corners, far, hit, like, re, swap, Running, Span, Word, Words, HOUR};
use crate::contract::PillWishes;
use crate::picture::{Picture, Rect};
use crate::rules::{MINUTE, SECOND};

/// One line of the boost list in the game.
#[derive(Clone, PartialEq, Debug, Default)]
pub struct Boost {
    /// As the game writes it, for example "Refined Qi Pill" and "7.75x Qi gain".
    pub name: String, pub about: String,
    /// The time left, or None when the list shows none or it could not be read.
    pub left: Option<Span>, pub paused: bool, pub ready: bool,
}
/// What can be asked about a whole list.
pub struct Boosts;
const SHRINE: &str = "Heaven's Blessing"; const MANDATE: &str = "Mandate of Heaven"; const LAND: &str = "Sect Territory";
/// A boost that the user wants for this kind: how to call it, and if a line of the list is that one. A letter or two may be misread.
type Wanted<'a> = (String, Box<dyn Fn(&Boost) -> bool + 'a>);
fn has(text: &str, word: &str) -> bool { text.split(|c: char| !c.is_ascii_alphabetic() && c != '\'').any(|s| s.len() > 1 && like(s, word)) }
fn wanted<'a>(kind: &'a str, w: PillWishes) -> Vec<Wanted<'a>> {
    let other = if kind == "Qi" { "Physique" } else { "Qi" }; let mut all: Vec<Wanted> = vec![];
    if w.server { all.push((format!("Server 2x {kind}"), Box::new(move |b| b.name.starts_with("Server ") && has(&b.name, kind)))); }
    // Its shrine gives one for Qi, one for Physique, one for both, and some for luck.
    if w.blessing { all.push((SHRINE.into(), Box::new(move |b| { let t = format!("{} {}", b.name, b.about); has(&b.name, "Blessing") && !["Luck", "Insight", "Fortune"].iter().any(|o| has(&t, o)) && (has(&t, kind) || !has(&t, other)) }))); }
    if w.mandate { all.push((MANDATE.into(), Box::new(|b| far(&b.name, MANDATE) < 4))); }
    if w.territory { all.push((LAND.into(), Box::new(|b| has(&b.name, "Territory")))); }
    all
}
impl Boosts {
    /// The names of those boosts that the user wants for this kind and that are not on the whole list.
    pub fn missing(all: &[Boost], kind: &str, w: PillWishes) -> Vec<String> { wanted(kind, w).into_iter().filter(|(_, so)| !all.iter().any(|b| !b.paused && so(b))).map(|(name, _)| name).collect() }
    /// When to look at the list again, because one of the boosts that are wanted runs out then.
    pub fn until(all: &[Boost], kind: &str, w: PillWishes) -> Span {
        // Another boost of the same name may last longer, so the longest one of each counts.
        const MOST: Span = 30 * MINUTE; let first = wanted(kind, w).iter().map(|(_, so)| all.iter().filter(|b| !b.paused && so(b)).map(|b| b.left.unwrap_or(MOST)).max().unwrap_or(MOST)).min().unwrap_or(MOST) + 20 * SECOND;
        first.clamp(MINUTE, MOST)
    }
    /// A pill of the list, or None when it is not there. A paused one shows no time.
    pub fn pill(all: &[Boost], name: &str) -> Option<Running> {
        let b = all.iter().find(|b| b.name == name && !b.ready)?; let times = caps(re!(r"\A([0-9.]+)x "), &b.about).and_then(|m| m[1].parse().ok()).filter(|t| *t > 0.0).unwrap_or(1.0);
        Some(Running { times, left: b.left.unwrap_or(0), paused: b.paused })
    }
    /// The boosts that the list shows now, or None when the list is not open or something covers it. Rows at its edge that are cut or faded are left out.
    /// The second value: there is one more clear row at the top or at the bottom whose ring was not found, as in a small window.
    pub fn read(reader: &mut dyn Words, game: &Picture) -> (Option<Vec<Boost>>, bool) {
        let Some((at, ring)) = panel(reader, game) else { return (None, false); }; if (at.w as f64) < 5.0 * ring || (at.h as f64) < 5.0 * ring { return (None, false); }
        // A question, such as "Resume this pill?", stands in front of the list and makes the paper darker. Between the title and the rows there is always paper.
        let above = (0.35 * ring) as i32; if bright(&game.cut(Rect::new(at.x + at.w / 5, at.y - above, at.w * 3 / 5, above))) < 208 { return (None, false); }
        let (all, overlooked) = rows(reader, game, at, ring); if all.as_ref().is_none_or(|a| !a.is_empty()) { return (all, overlooked); }
        // No row at all: the list is empty only when nothing in it looks like one.
        let text = reader.lines(&super::larger(game, at, (50.0 / ring).max(1.0))).join(" "); (if hit(re!(r"(?i)\d[:.]\d\d|\d+x|admin|abuse|server|paused|ready|(?-i:Pill)"), &text) { None } else { all }, overlooked)
    }
    /// One list from several screens of it, read while it was scrolled. Each boost comes once, in the order of the game, with its newest time.
    pub fn join(screens: &[Vec<Boost>]) -> Vec<Boost> {
        let (mut all, mut entries): (Vec<usize>, Vec<Entry>) = (vec![], vec![]);
        // Usually a name stands for one row, and another time under the same name was misread. But when one screen shows it twice, there are two.
        let twice = |name: &str| screens.iter().any(|s| s.iter().filter(|b| b.name == name).count() > 1);
        for screen in screens {
            let mut mine: Vec<Option<usize>> = vec![None; screen.len()];
            for (n, b) in screen.iter().enumerate() {
                let mut same: Vec<usize> = all.iter().copied().filter(|e| !mine.contains(&Some(*e)) && is_same(&entries[*e].name, &b.name)).collect(); same.sort_by_key(|e| entries[*e].name != b.name);
                mine[n] = same.iter().copied().find(|e| entries[*e].seen.iter().any(|o| fits(o, b))).or_else(|| if twice(&b.name) { None } else { same.first().copied() });
            }
            let mut at = 0; let place = |all: &[usize], e: usize| all.iter().position(|o| *o == e).unwrap_or(all.len());
            for (n, b) in screen.iter().enumerate() {
                let e = match mine[n] { Some(e) => e, None => {
                    // A new one stands below the row above it, or above the next row that is already known.
                    if n == 0 { at = mine.iter().flatten().next().map_or(all.len(), |e| place(&all, *e)); }
                    entries.push(Entry { name: b.name.clone(), about: String::new(), seen: vec![] }); let e = entries.len() - 1; mine[n] = Some(e); all.insert(at, e); e
                } };
                at = place(&all, e) + 1; let e = &mut entries[e]; e.seen.push(b.clone());
                // The multiplier was not clear before.
                if b.name != e.name && bare(&b.name) == e.name { e.name = b.name.clone(); }
                if !b.about.is_empty() { e.about = b.about.clone(); }
            }
        }
        all.iter().map(|e| newest(&entries[*e])).collect()
    }
}

/// Where the words of the line "Click a pill to pause or resume it" stand in a game of 1920 x 1040.
const LOW: [(&str, f64); 7] = [("Click", 886.0), ("pill", 921.0), ("to", 939.0), ("pause", 963.0), ("or", 988.0), ("resume", 1017.0), ("it", 1044.0)];
/// The place of the title "Active Effects" when something covers it, such as the performance bar of Roblox: told by the line below the rows. None when that is not there.
pub(super) fn hidden(words: &[Word]) -> Option<Rect> {
    for first in words.iter().filter(|w| w.text == "Click" || w.text == "pill") {
        let y = first.mid().1; let mut line: Vec<(f64, f64)> = words.iter().filter(|w| (w.mid().1 - y).abs() < first.at.h as f64).filter_map(|w| Some((w.mid().0, LOW.iter().find(|l| l.0 == w.text)?.1))).collect(); line.sort_by(|a, b| a.0.total_cmp(&b.0)); if line.len() < 4 { continue; }
        let (a, b) = (line[0], line[line.len() - 1]); if b.1 - a.1 < 90.0 { continue; } let one = (b.0 - a.0) / (b.1 - a.1); if !(0.4..=4.0).contains(&one) || line.iter().filter(|w| (a.0 + (w.1 - a.1) * one - w.0).abs() < 5.0 * one).count() < 4 { continue; }
        // The letters grow and shrink a little less than the rest of the list.
        let (middle, high, wide, tall) = (a.0 + (961.0 - a.1) * one, 467.0 * one, 123.0 * one, 17.0 * one); return Some(Rect::new((middle - wide / 2.0) as i32, (y - high - tall / 2.0) as i32, wide as i32, tall as i32));
    }
    None
}
/// Where the rows are, and how wide the ring around an icon is. The panel always looks the same, so the place and the size of its title tell everything.
fn panel(reader: &mut dyn Words, game: &Picture) -> Option<(Rect, f64)> {
    let all = game.bounds(); let mut covered = None;
    let below = |t: Rect| { let ring = t.w as f64 / 2.4; let (x, y) = (t.x as f64 + t.w as f64 / 2.0, t.y as f64 + t.h as f64 / 2.0); (corners((x - 4.5 * ring) as i32, (y + 0.85 * ring) as i32, (x + 4.5 * ring) as i32, (y + 8.95 * ring) as i32).within(all), ring) };
    // The panel stands in the middle, and a part of the picture is read much quicker.
    for part in [Rect::new(game.w / 4, 0, game.w / 2, game.h * 6 / 10), all] {
        if part.w < 40 || part.h < 40 { break; } let words = reader.words(&game.cut(part)); if part == all { covered = hidden(&words); }
        for two in words.iter().filter(|w| like(&w.text, "Effects")) {
            let (right, bottom) = (|w: &Word| w.at.x + w.at.w, |w: &Word| w.at.y + w.at.h);
            let Some(one) = words.iter().find(|w| like(&w.text, "Active") && (bottom(w) - bottom(two)).abs() < two.at.h && w.at.x < two.at.x && two.at.x - right(w) < two.at.h) else { continue; };
            return Some(below(corners(part.x + one.at.x, part.y + two.at.y, part.x + right(two), part.y + bottom(two))));
        }
    }
    covered.map(below)
}

// ---- The picture ----

/// The smallest color. It is low for black, gray and red letters, and high for the paper.
fn low(p: &Picture, x: i32, y: i32) -> i32 { let i = 4 * (y * p.w + x) as usize; p.data[i].min(p.data[i + 1]).min(p.data[i + 2]) as i32 }
/// The letters in this part are red, not black.
fn red(p: &Picture, part: Rect) -> bool {
    let r = part.within(p.bounds()); let spots = || (r.y..r.y + r.h).flat_map(move |y| (r.x..r.x + r.w).map(move |x| (x, y))); let least = spots().map(|(x, y)| low(p, x, y)).min().unwrap_or(255); let (mut red, mut all) = (0, 0);
    for (x, y) in spots() { if low(p, x, y) < least + 30 { let i = 4 * (y * p.w + x) as usize; all += 1; if p.data[i + 2] as i32 - p.data[i + 1] as i32 > 30 { red += 1; } } }
    red * 2 > all
}
/// How bright the paper is. Behind a question of the game it is darker.
fn bright(p: &Picture) -> i32 { let mut all: Vec<i32> = (0..p.w * p.h).map(|i| low(p, i % p.w, i / p.w)).collect(); all.sort_unstable(); all.get(all.len() / 2).copied().unwrap_or(0) }
/// How golden this point is: 0 is the paper, 100 the ring around an icon.
fn gold(p: &Picture, x: i32, y: i32) -> i32 {
    if !super::inside(p, x, y) { return 0; } let (r, g, b) = super::rgb(p, x, y); if r - g < 75 && r > g && g > b { r - b } else { 0 }
}

/// The part of a row that is one text, as ink: 0 is paper, 255 is a letter. `contrast`: how much darker the letters are than the paper, 0 to 255.
#[derive(Clone, Default)] struct Ink { w: i32, h: i32, dark: Vec<i32>, soft: Vec<i32>, contrast: i32 }
struct Run { left: i32, right: i32, colon: bool }
impl Ink {
    fn of(p: &Picture, r: Rect) -> Ink {
        let r = r.within(p.bounds()); let dark: Vec<i32> = (0..r.w * r.h).map(|i| low(p, r.x + i % r.w, r.y + i / r.w)).collect(); if dark.is_empty() { return Ink { w: r.w, h: r.h, ..Default::default() }; }
        let mut all = dark.clone(); all.sort_unstable(); let (paper, letter) = (all[all.len() / 2], all[all.len() / 100]); let contrast = paper - letter; let (from, to) = (paper as f64 - 0.18 * contrast as f64, letter as f64 + 0.12 * contrast as f64);
        // The soft one keeps the thin letters of a small window whole.
        let soft = dark.iter().map(|v| if contrast < 20 { 0 } else { (255 * (paper - 4 - v) / contrast).clamp(0, 255) }).collect();
        Ink { w: r.w, h: r.h, contrast, soft, dark: dark.iter().map(|v| if contrast < 20 { 0 } else { (255.0 * (from - *v as f64) / (from - to)).clamp(0.0, 255.0) as i32 }).collect() }
    }
    fn any(&self, x: i32, dark: i32) -> bool { (0..self.h).any(|y| self.dark[(y * self.w + x) as usize] > dark) }
    /// Only the columns from `left` to `right`.
    fn part(&self, left: i32, right: i32) -> Ink {
        let w = right - left + 1; let cut = |from: &[i32]| (0..self.h).flat_map(|y| { let a = (y * self.w + left) as usize; from[a..a + w as usize].to_vec() }).collect();
        Ink { w, h: self.h, contrast: self.contrast, dark: cut(&self.dark), soft: cut(&self.soft) }
    }
    /// How high the letters are.
    fn tall(&self) -> i32 { let (mut top, mut bottom) = (self.h, 0); for (i, v) in self.dark.iter().enumerate() { if *v > 100 { let y = i as i32 / self.w; top = top.min(y); bottom = bottom.max(y); } } bottom - top + 1 }
    /// The shapes from left to right, with a gap between them. Two digits that touch are one.
    fn runs(&self, dark: i32) -> Vec<Run> {
        let (mut all, tall, mut x) = (vec![], self.tall() as f64, 0);
        while x < self.w {
            let left = x; while x < self.w && self.any(x, dark) { x += 1; } if x == left { x += 1; continue; }
            // A colon: two dots, one above the other, with nothing between them.
            let (mut dots, mut full, mut on) = (0, 0, false); for y in 0..self.h { let now = (left..x).any(|at| self.dark[(y * self.w + at) as usize] > dark); if now { full += 1; if !on { dots += 1; } } on = now; }
            all.push(Run { left, right: x - 1, colon: dots == 2 && ((x - left) as f64) < 0.35 * tall && (full as f64) < 0.65 * tall }); x += 1;
        }
        all
    }
    /// Black on white with a margin, `high` pixels high without it, side by side as often as `times`, with a word before it.
    fn page(&self, high: i32, times: i32, word: &str, soft: bool) -> Picture {
        let b = Picture { w: self.w, h: self.h, data: if soft { &self.soft } else { &self.dark }.iter().flat_map(|v| { let g = (255 - v) as u8; [g, g, g, 255] }).collect() };
        let wide = (self.w * high / self.h.max(1)).max(1); let gap = high; let start = if word.is_empty() { gap } else { 3 * high }; let mut page = Picture::new(start + times * (wide + gap), high + 2 * gap, [255; 3]);
        let big = b.resized(wide, high); for n in 0..times { page.put(&big, start + n * (wide + gap), gap); }
        if !word.is_empty() { let size = high as f64 * 0.8; write(&mut page, word, size, start as f64 - size * long(word) - high as f64 * 0.3, gap as f64 + high as f64 * 0.77); }
        page
    }
}
/// Black letters, in the writing of the game.
pub(super) fn write(p: &mut Picture, text: &str, size: f64, mut x: f64, line: f64) {
    for c in text.chars() {
        let s = Shape::of(c, size as f32, 0, 0); let (left, top) = (x.round() as i32 + s.x, line.round() as i32 + s.y);
        for v in 0..s.h { for u in 0..s.w { if super::inside(p, left + u, top + v) { let i = 4 * ((top + v) * p.w + left + u) as usize; for q in &mut p.data[i..i + 3] { *q = (*q as f32 * (1.0 - s.ink[(v * s.w + u) as usize].min(1.0))) as u8; } } } }
        x += size * super::pill_reader::wide(c);
    }
}

/// `whole`: nothing of it is cut off.
struct Ring { x: i32, y: i32, whole: bool }
/// The middle of each ring whose row can be read. A ring at the edge of the list may be cut or fade out, but not where the name or the time stand.
fn rings(p: &Picture, ring: f64) -> Vec<Ring> {
    const CLEAR: i32 = 50; const PALE: i32 = 28; let (w, h) = (p.w, p.h); let (mut seen, mut piece, mut found) = (vec![false; (w * h) as usize], Vec::<(i32, i32)>::new(), Vec::<Ring>::new());
    for i in 0..w * h {
        if seen[i as usize] || gold(p, i % w, i / w) < CLEAR { continue; }
        piece.clear(); piece.push((i % w, i / w)); seen[i as usize] = true; let (mut left, mut right, mut top, mut bottom, mut n) = (w, 0, h, 0, 0);
        while n < piece.len() {
            let (x, y) = piece[n]; n += 1; left = left.min(x); right = right.max(x); top = top.min(y); bottom = bottom.max(y);
            for dy in -1..2 { for dx in -1..2 { let (a, b) = (x + dx, y + dy); if gold(p, a, b) >= CLEAR && !seen[(b * w + a) as usize] { seen[(b * w + a) as usize] = true; piece.push((a, b)); } } }
        }
        let (wide, high) = ((right - left + 1) as f64, (bottom - top + 1) as f64); if wide < 0.88 * ring || wide > 1.12 * ring || high > 1.12 * ring || high < 0.5 * ring { continue; }
        let cx = (left + right) / 2; let (mut best, mut most) = (-1, 0.0);
        // A full ring, or one without its lower or upper part.
        for cy in [(top + bottom) / 2, top + (wide / 2.0) as i32, bottom - (wide / 2.0) as i32] {
            let on = circle(p, cx, cy, wide / 2.0, CLEAR); let (mut all, mut gold) = (0, 0);
            for (n, on) in on.iter().enumerate() { let y = cy as f64 + (n as f64 * std::f64::consts::TAU / 48.0).sin() * wide / 2.0; if y < (top - 1) as f64 || y > (bottom + 1) as f64 { continue; } all += 1; if *on { gold += 1; } }
            if gold as f64 > most * all as f64 + 0.02 * all as f64 { most = gold as f64 / all as f64; best = cy; }
        }
        if most < 0.7 { continue; }
        // How far up and down it can be seen at all.
        let pale = circle(p, cx, best, wide / 2.0, PALE); let (quarter, mut up, mut down) = (12, 0, 0);
        while up < quarter && pale[(4 * quarter - up) % 48] && pale[2 * quarter + up] { up += 1; }
        while down < quarter && pale[down] && pale[2 * quarter - down] { down += 1; }
        let sin = |n: usize| (n as f64 * std::f64::consts::FRAC_PI_2 / quarter as f64).sin(); let (above, below) = (sin(up), sin(down)); if above >= 0.84 && below >= 0.4 { found.push(Ring { x: cx, y: best, whole: above > 0.96 && below > 0.96 }); }
    }
    // The rings stand below each other.
    if found.len() > 1 { let mut xs: Vec<i32> = found.iter().map(|f| f.x).collect(); xs.sort_unstable(); let usual = xs[xs.len() / 2]; found.retain(|f| (f.x - usual).abs() as f64 <= 0.2 * ring); }
    found.sort_by_key(|f| f.y); found
}
/// Where the circle is golden, in 48 steps that begin on the right and go down first.
fn circle(p: &Picture, cx: i32, cy: i32, radius: f64, least: i32) -> [bool; 48] {
    std::array::from_fn(|n| { let (sin, cos) = (n as f64 * std::f64::consts::TAU / 48.0).sin_cos(); (0..10).map(|k| radius - 3.0 + 0.5 * k as f64).any(|r| gold(p, (cx as f64 + cos * r).round_ties_even() as i32, (cy as f64 + sin * r).round_ties_even() as i32) >= least) })
}

/// All rows in this part of the picture. `ring`: how wide the ring around an icon is. The second value as in `Boosts::read`.
pub(super) fn rows(reader: &mut dyn Words, game: &Picture, part: Rect, ring: f64) -> (Option<Vec<Boost>>, bool) {
    // In a small window the letters are too thin, and more looks must agree. In a tiny one a 3 and a 5 look the same.
    if ring < 28.0 { return (None, false); }
    let scale = 50.0 / ring; if scale < 1.1 { return rows_on(reader, &game.cut(part), ring, 3); }
    rows_on(reader, &super::larger(game, part, scale), ring * scale, if ring < 38.0 { 5 } else { 3 })
}
/// `votes`: how sure a time must be. A good look counts 2.
fn rows_on(reader: &mut dyn Words, p: &Picture, mut ring: f64, votes: i32) -> (Option<Vec<Boost>>, bool) {
    // Letters that are paler than this fade out at the edge of the list. The next screen shows them better.
    const PALE: i32 = 60; const CLEAR: i32 = 150; let (mut overlooked, mut rows, rings) = (false, Vec::<Row>::new(), rings(p, ring));
    // Something stands in front of the rows between.
    if rings.windows(2).any(|r| (r[1].y - r[0].y) as f64 > 1.8 * ring) { return (None, false); }
    // The distance between the rows tells the size best. It is always the same, 1.335 rings. The middle of a ring that is cut is not exact.
    let whole: Vec<&Ring> = rings.iter().filter(|r| r.whole).collect(); if whole.len() > 2 { ring = (whole[whole.len() - 1].y - whole[0].y) as f64 / 1.335 / (whole.len() - 1) as f64; }
    // In a small window a ring may not be found: the next place above and below has a clear name, but no ring.
    if let (true, Some(a), Some(b)) = (votes > 3, rings.first(), rings.last()) { for y in [a.y as f64 - 1.335 * ring, b.y as f64 + 1.335 * ring] {
        if y > 0.5 * ring && y < 7.45 * ring && Ink::of(p, corners(a.x + (0.6 * ring) as i32, (y - 0.42 * ring) as i32, a.x + (3.0 * ring) as i32, (y - 0.02 * ring) as i32)).contrast >= CLEAR { overlooked = true; }
    } }
    for at in &rings {
        // Everything in a row has its place, measured in rings from the middle of the icon.
        let part = |x: f64, y: f64, right: f64, bottom: f64| corners(at.x + (x * ring) as i32, at.y + (y * ring).floor() as i32, at.x + (right * ring) as i32, at.y + (bottom * ring).ceil() as i32);
        let place = part(5.9, -0.2, 7.86, 0.2); let (time, name, about) = (last(&Ink::of(p, place), ring), Ink::of(p, part(0.6, -0.42, 6.2, -0.02)), Ink::of(p, part(0.6, 0.06, 6.2, 0.42)));
        if name.contrast < PALE || time.as_ref().is_some_and(|t| t.contrast < PALE) { continue; }
        rows.push(Row { clear: at.whole && name.contrast >= CLEAR && time.as_ref().is_none_or(|t| t.contrast >= CLEAR), name: Question::new(name, fix), about: (about.contrast >= PALE).then(|| Question::new(about, small)), time: time.map(|t| times(&t, red(p, place), 100)).unwrap_or_default() });
    }
    const LOOKS: [&str; 10] = ["30 Time", "40 Time", "~40 Time", "~30 Time", "40", "60 at", "~40", "60 Time", "30", "40 at"];
    for q in rows.iter_mut().flat_map(|r| &mut r.time) { q.need = votes; }
    ask(reader, rows.iter_mut().flat_map(|r| &mut r.time).collect(), &LOOKS);
    let again: Vec<usize> = (0..rows.len()).filter(|n| { let t = &rows[*n].time; t.len() == 1 && t[0].answer.is_none() && !t[0].colon }).collect();
    for n in &again { let t = closed(&rows[*n].time[0].ink); rows[*n].time = t; for q in &mut rows[*n].time { q.need = votes; } }
    ask(reader, rows.iter_mut().enumerate().filter(|(n, _)| again.contains(n)).flat_map(|(_, r)| &mut r.time).collect(), &LOOKS);
    rows.retain(|r| r.clear || r.left(&mut Boost::default()));
    ask(reader, rows.iter_mut().map(|r| &mut r.name).collect(), &["50", "40", "~50", "~40", "60", "~60", "30", "~70"]);
    ask(reader, rows.iter_mut().filter_map(|r| r.about.as_mut()).collect(), &["50", "~50", "~40", "60", "~60", "~70"]);
    let mut all = vec![];
    for r in &rows {
        let (name, known) = r.called(); if name.is_empty() || !known && (!r.clear || votes > 3 || half(&name)) { overlooked |= votes > 3 && r.clear; continue; }
        let mut b = Boost { name, ..Default::default() }; r.left(&mut b); if let Some(a) = &r.about { b.about = a.answer.clone().unwrap_or_default(); } all.push(b);
    }
    (Some(all), overlooked)
}

/// `time`: one for the whole time, or two for a time with hours, minutes and seconds. `clear`: nothing of the row is cut off or pale.
struct Row { name: Question, about: Option<Question>, time: Vec<Question>, clear: bool }
fn mark(s: &str) -> bool { s.starts_with('?') }
impl Row {
    /// Puts the time, ready or paused into the boost. False when it is not clear.
    fn left(&self, b: &mut Boost) -> bool {
        let Some(all) = self.time.iter().map(|t| t.answer.as_deref()).collect::<Option<Vec<&str>>>() else { return false; }; let (Some(one), Some(two)) = (all.first(), all.last()) else { return false; };
        if *one == "Paused" { b.paused = true; return true; } if *one == "Ready" { b.ready = true; return true; }
        if all.len() == 1 && !self.time[0].colon { b.left = one.parse::<i64>().ok().map(|h| h * HOUR); return b.left.is_some(); }
        // "11:39" and "39:56": the middle must be the same in both.
        if all.len() > 1 && one[3..] != two[..2] { return false; } let of = |s: &str| s.parse::<i64>().unwrap_or(99);
        let (hours, minutes, seconds) = (if all.len() > 1 { of(&one[..2]) } else { 0 }, of(&two[..2]), of(&two[3..])); if minutes > 59 || seconds > 59 { return false; }
        b.left = Some(hours * HOUR + minutes * MINUTE + seconds * SECOND); true
    }
    /// The name, and if the game has such a boost. Else it stays as it was read.
    fn called(&self) -> (String, bool) {
        if let Some(a) = self.name.answer.as_ref().filter(|a| !mark(a)) { return (a.clone(), true); }
        let mut known = true; let mut sure: Vec<String> = self.name.said.iter().filter(|n| !mark(n)).map(|n| bare(n)).collect();
        // "Refined Pill" lost a word that the small line tells.
        if sure.is_empty() && self.about.as_ref().is_some_and(|a| a.said.iter().any(|s| hit(re!("(?i)ph|hys|siq"), s))) { sure = self.name.said.iter().filter(|n| GRADES.iter().any(|g| **n == format!("?{g} Pill"))).map(|n| n[1..].replace(" Pill", " Body Pill")).collect(); }
        if sure.is_empty() { known = false; sure = self.name.said.iter().map(|n| n[1..].to_string()).collect(); }
        let mut name = ""; let mut most = 0; for n in &sure { let count = sure.iter().filter(|o| *o == n).count(); if count > most { most = count; name = n; } }
        if !known || !name.starts_with("Admin Abuse: ") && !name.starts_with("Server ") { return (name.into(), known); }
        // One look is enough for the words, but not for the multiplier. The small line below tells it too, and nothing may say another one.
        let times: Vec<String> = self.name.said.iter().chain(self.about.iter().flat_map(|a| &a.said)).filter_map(|n| Some(caps(re!(r"(?<![\w.])[0-9.]+x(?= )"), n)?[0].to_string())).collect();
        (if times.len() > 1 && times.iter().all(|t| *t == times[0]) { swap(re!(r"\A(Admin Abuse:|Server) "), name, &format!("${{1}} {} ", times[0])) } else { name.into() }, known)
    }
}

/// A text in the picture that is looked at in several ways, until enough of them agree.
struct Question {
    ink: Ink,
    /// Makes a value of the text, or None. A "!" or a "?" before it marks one that is less sure, a "~" one that lacks something.
    read: Box<dyn Fn(&str) -> Option<String>>, votes: Vec<(String, i32)>,
    /// What each look made of it, and what they agreed on, or None.
    said: Vec<String>, answer: Option<String>,
    /// A time with a colon that was seen in the picture.
    colon: bool,
    /// So many votes make an answer. A good look has two, one that is less sure has one.
    need: i32,
}
impl Question {
    fn new(ink: Ink, read: impl Fn(&str) -> Option<String> + 'static) -> Self { Question { ink, read: Box::new(read), votes: vec![], said: vec![], answer: None, colon: false, need: 3 } }
    fn with_colon(self) -> Self { Question { colon: true, ..self } }
    /// False when the text says nothing that makes sense.
    fn hear(&mut self, text: &str) -> bool {
        let Some(got) = (self.read)(text).filter(|g| !g.is_empty()) else { return false; }; let sure = if got.starts_with(['!', '?']) { 1 } else { 2 }; let part = got.starts_with('~'); let got = got.trim_start_matches(['!', '~']).to_string(); self.said.push(got.clone()); if part { return true; }
        match self.votes.iter_mut().find(|v| v.0 == got) { Some(v) => v.1 += sure, None => self.votes.push((got, sure)) }
        let all: i32 = self.votes.iter().map(|v| v.1).sum(); let most = self.votes.iter().map(|v| v.1).max().unwrap_or(0); if most >= self.need && most >= 3 * (all - most) { self.answer = self.votes.iter().find(|v| v.1 == most).map(|v| v.0.clone()); }
        true
    }
}
/// Shows the reader all texts at once on one page, below each other, and again in another way those that are not clear yet.
/// A way is how high the letters stand there, a ~ for soft letters, and a word before each text. A lone number often is no text for the reader, but with a word before it, it is.
fn ask(reader: &mut dyn Words, mut all: Vec<&mut Question>, ways: &[&str]) {
    for way in ways {
        all.retain(|q| q.answer.is_none() && q.ink.w > 0 && q.ink.h > 0); if all.is_empty() { return; }
        let soft = way.starts_with('~'); let mut w = way.trim_start_matches('~').split(' '); let high: i32 = w.next().and_then(|h| h.parse().ok()).unwrap_or(40); let word = w.next().unwrap_or(""); let times = if !word.is_empty() || all[0].ink.w > 5 * all[0].ink.h { 1 } else { 2 };
        let parts: Vec<Picture> = all.iter().map(|q| q.ink.page(high, times, word, soft)).collect(); let step = parts[0].h; let mut page = Picture::new(parts.iter().map(|b| b.w).max().unwrap_or(1), step * parts.len() as i32, [255; 3]); for (n, b) in parts.iter().enumerate() { page.put(b, 0, n as i32 * step); }
        let words = reader.words(&page);
        for (n, q) in all.iter_mut().enumerate() {
            let mut row: Vec<&Word> = words.iter().filter(|o| (o.at.y + o.at.h / 2) / step == n as i32).collect(); row.sort_by_key(|o| o.at.x); let mut said = row.iter().map(|o| o.text.as_str()).collect::<Vec<_>>().join(" ");
            if !word.is_empty() { said = swap(re!(r"\A\s*(?:T\wme|at)\b|\b(?:T\wme|at)\s*\z"), &said, ""); }
            if times == 1 { q.hear(&said); } else { for half in halves(&said) { if q.hear(&half) { break; } } }
        }
    }
}

// ---- What a text can be ----

/// What there is to ask about the time. `dark`: how dark a shape is at least. In a small window a digit and the colon touch, but only with a pale edge.
fn times(ink: &Ink, red: bool, dark: i32) -> Vec<Question> {
    let runs = ink.runs(dark); let signs: Vec<usize> = (0..runs.len()).filter(|i| runs[*i].colon).collect(); let tall = ink.tall() as f64;
    if signs.is_empty() {
        if dark < 170 { let thin = times(ink, red, 170); if thin.first().is_some_and(|t| t.colon) { return thin; } }
        let (many, wide) = (runs.len(), ink.w as f64 / tall); return vec![Question::new(ink.clone(), move |s| word(s, red).or_else(|| hours(s, many, wide)))];
    }
    // How many digits stand before, between and after the colons. Two digits often touch, then they are one wide shape.
    if signs.len() > 2 || signs[0] == 0 || signs[signs.len() - 1] == runs.len() - 1 { return vec![]; }
    let mut many = vec![0; signs.len() + 1];
    for n in 0..many.len() {
        let (from, to) = (if n == 0 { 0 } else { signs[n - 1] + 1 }, if n == signs.len() { runs.len() - 1 } else { signs[n] - 1 }); if to < from || to - from > 1 { return vec![]; }
        many[n] = if to > from || (runs[to].right - runs[from].left + 1) as f64 > 0.85 * tall { 2 } else { 1 }; if many[n] < 2 && n > 0 { return vec![]; }
    }
    let first = many[0]; if many.len() == 2 { return vec![Question::new(ink.clone(), move |s| digits(s, first)).with_colon()]; }
    // The reader overlooks most times with two colons, so it gets "11:39" and "39:56".
    vec![Question::new(ink.part(0, runs[signs[1] - 1].right), move |s| digits(s, first)).with_colon(), Question::new(ink.part(runs[signs[0] + 1].left, ink.w - 1), |s| digits(s, 2)).with_colon()]
}
/// "2d 6h" as "2d6h", for when the reader stops at the gap, or nothing.
fn closed(ink: &Ink) -> Vec<Question> {
    let (runs, tall) = (ink.runs(100), ink.tall() as f64); let gaps: Vec<usize> = (1..runs.len()).filter(|n| (runs[*n].left - runs[*n - 1].right) as f64 > 0.3 * tall).collect(); if gaps.len() != 1 { return vec![]; }
    let (left, right) = (ink.part(0, runs[gaps[0] - 1].right + 1), ink.part(runs[gaps[0]].left - 1, ink.w - 1)); let w = left.w + right.w;
    let join = |a: &[i32], b: &[i32]| (0..w * ink.h).map(|i| { let (x, y) = (i % w, i / w); if x < left.w { a[(y * left.w + x) as usize] } else { b[(y * right.w + x - left.w) as usize] } }).collect();
    let both = Ink { w, h: ink.h, contrast: ink.contrast, dark: join(&left.dark, &right.dark), soft: join(&left.soft, &right.soft) }; let (many, wide) = (runs.len(), w as f64 / tall); vec![Question::new(both, move |s| hours(s, many, wide))]
}
fn halves(s: &str) -> Vec<String> { let c: Vec<char> = s.trim().chars().collect(); let of = |c: &[char]| c.iter().collect::<String>().trim().to_string(); if c.len() < 3 { vec![of(&c)] } else { vec![of(&c[..c.len() / 2]), of(&c[c.len().div_ceil(2)..])] } }
fn word(s: &str, red: bool) -> Option<String> {
    let s: String = s.chars().filter(char::is_ascii_alphabetic).collect::<String>().to_lowercase(); if s.len() < 4 { return None; }
    if red && far(&s, "paused") <= 3 { Some("Paused".into()) } else if !red && far(&s, "ready") <= 2 { Some("Ready".into()) } else { None }
}
fn tight(s: &str) -> String { swap(re!(r"[\s\p{C}]"), s, "") }
/// The hours in "2d 6h", or None.
fn hours(s: &str, shapes: usize, wide: f64) -> Option<String> {
    let s = tight(s); let m = caps(re!(r"\A([0-9OolI|]{1,3})d(?:([0-9OolI|]{1,2})[hb])?\z"), &s)?;
    // Letters may touch and look like one, but there are never more shapes than letters, and a text that is too wide has more letters. `wide`: measured in the height of a letter.
    if shapes > s.len() || wide > 0.8 * s.len() as f64 { return None; }
    let hours: i64 = m.get(2).map_or(Some(0), |h| figures(h.as_str()).parse().ok())?; if hours > 23 { None } else { Some((24 * figures(&m[1]).parse::<i64>().ok()? + hours).to_string()) }
}
/// "05:07" for "5:07", or None when the text is not two numbers with a colon between them. `first`: how many digits the first one has in the picture.
fn digits(s: &str, first: usize) -> Option<String> {
    // O, l and I stand for a digit. The colon was seen in the picture, so it may be lost or look strange, but that look counts less.
    let s = tight(s); let m = caps(if first == 1 { re!(r"\A([0-9OolI|]{1})([^0-9A-Za-z]{0,2})([0-9OolI|]{2})\z") } else { re!(r"\A([0-9OolI|]{2})([^0-9A-Za-z]{0,2})([0-9OolI|]{2})\z") }, &s)?;
    Some(format!("{}{:0>2}:{}", if &m[2] == ":" { "" } else { "!" }, figures(&m[1]), figures(&m[3])))
}
/// A name that lost a word, such as "Refined Pill" or "Admin Abuse: 2x", or was misread, such as "Perfect 1k)dy Pill". A missing row is better than a wrong one.
fn half(name: &str) -> bool { hit(re!(r"(?i)\A(?:Admin Abuse:|Server)\s*(?:[0-9.]+x)?\s*(?:\S{0,2}|drop)\z"), name) || GRADES.iter().any(|g| name == format!("{g} Pill")) || hit(re!(r"[()\[\]{}|\\]|\d[a-wyz]|[a-z]\d"), name) }
fn figures(s: &str) -> String { s.chars().map(|c| match c { 'O' | 'o' => '0', 'l' | 'I' | '|' => '1', c => c }).collect() }

const KINDS: [&str; 5] = ["Awakening Luck", "Drop Luck", "Drops", "Gains", "Spirit Stones"]; const GRADES: [&str; 3] = ["Refined", "Flawed", "Heaven-grace"]; const PILLS: [&str; 8] = ["Refined", "Flawed", "Heaven-grace", "Heaven-Defying", "Fortune", "Jade", "Qi", "Body"];
/// The name as the game writes it, or with a "?" before it as it was read, when the game has no such boost as far as known.
pub(super) fn fix(said: &str) -> Option<String> {
    let s = swap(re!(r"\s+"), &swap(re!(r"\s*-\s*"), &swap(re!(r"\p{C}"), said, ""), "-"), " ").trim().to_string(); if s.chars().count() < 2 { return None; }
    // "Heaven's Blessing: Qi" from the shrine. Its kind counts.
    if let Some(holy) = caps(re!(r"\A(\S+ \S{7,9}?)[:;.,\s]\s*(\S+)\z"), &s).filter(|h| far(&h[1], SHRINE) < 4) { if hit(re!(r"\A[QO0][il1I|.,]{0,2}\z"), &holy[2]) { return Some("Heaven's Blessing: Qi".into()); } if far(&holy[2].to_lowercase(), "physique") < 4 { return Some("Heaven's Blessing: Physique".into()); } }
    for (name, most) in [(MANDATE, 4), (SHRINE, 4), (LAND, 3)] { if far(&s, name) < most { return Some(name.into()); } }
    let mut w: Vec<String> = s.split(' ').map(str::to_string).collect(); let (admin, server) = (like(&w[0], "Admin"), like(&w[0], "Server"));
    if (admin || server) && w.len() > 1 {
        let m = caps(re!(r"\s([0-9OolIS]{1,2}(?:[.,][0-9OolIS]{1,2})?)\s?[xX]\s?(?=\S)"), &s); let times = m.as_ref().map(|m| figures(&m[1]).replace('S', "5").replace(',', ".") + "x ").unwrap_or_default();
        let rest = match m.as_ref().and_then(|m| m.get(0)) { Some(m) => s[m.end()..].to_string(), None => w[w.len().min(if admin { 2 } else { 1 })..].join(" ") };
        let plain = |t: &str| t.replace(' ', "").to_lowercase(); let mut near: Vec<(usize, &str)> = if admin { &KINDS[..] } else { &["Qi", "Physique"] }.iter().map(|k| (far(&plain(&rest), &plain(k)), *k)).collect(); near.sort_by_key(|n| n.0);
        // "Drop" may have lost its "s" or the word "Luck".
        let known = rest.trim().to_lowercase() != "drop" && near[0].0 <= (near[0].1.len() * 2 / 5).max(1) && near[0].0 < near[1].0;
        return Some(format!("{}{}{times}{}", if !known { "?" } else if times.is_empty() { "~" } else { "" }, if admin { "Admin Abuse: " } else { "Server " }, if known { near[0].1 } else { &rest }));
    }
    let n = w.len(); if n < 2 || !like(&w[n - 1], "Pill") { return Some(format!("?{s}")); } let mut all = true; w[n - 1] = "Pill".into();
    for one in &mut w[..n - 1] {
        let low = one.to_lowercase(); let long = low.chars().count(); let is = if hit(re!(r"\Aheaven.{2,7}ing\z"), &low) { Some("Heaven-Defying") } else { PILLS.into_iter().find(|p| { let q = p.to_lowercase(); (long <= p.len() || !low.ends_with(&q)) && far(&low, &q) <= if p.len() > 9 { 3 } else if p.len() > 5 { 2 } else { 1 } }) };
        match is { Some(i) => *one = i.into(), None => all = false }
    }
    // "Refined Pill" has lost a word.
    if n == 2 && GRADES.contains(&w[0].as_str()) { all = false; }
    Some(if all { "" } else { "?" }.to_string() + &w.join(" "))
}
/// The small line below the name, without the word "Paused". "7.75x Qi gain" is spelled the way the game does, also when some letters were misread. Its number stays as it was read.
pub(super) fn small(said: &str) -> Option<String> {
    let mut said = swap(re!(r"\p{C}"), said, "").trim().to_string(); if let Some(last) = said.rfind(' ').filter(|l| *l > 0) { if like(&said[last + 1..], "Paused") { said = swap(re!(r"[\s\W]+\z"), &said[..last], ""); } }
    let qi = |t: &str| hit(re!(r"\A[QO0][il1I|.,]{0,2}\z"), t); let physique = |t: &str| (6..11).contains(&t.chars().count()) && far(&t.to_lowercase(), "physique") < 5; let gain = |t: &str| (3..6).contains(&t.chars().count()) && far(&t.to_lowercase(), "gain") < 3;
    let m = caps(re!(r"\A([0-9OolI]{1,2}(?:\.[0-9OolI]{1,2})?)\.?\s?[xX]\s+(\S.*)\z"), &said).map(|m| (figures(&m[1]), m[2].to_string())); let text = m.as_ref().map_or(said.as_str(), |m| &m.1); let w: Vec<&str> = text.split(' ').collect();
    let kind = if m.is_none() || w.len() < 2 { "" } else if qi(w[0]) { if w.len() > 3 && physique(w[2]) && gain(w[3]) { "Qi & Physique" } else if gain(w[1]) { "Qi" } else { "" } } else if physique(w[0]) && gain(w[1]) { "Physique" } else { "" };
    if let (Some(m), false) = (&m, kind.is_empty()) { return Some(format!("{}x {kind} gain{}", m.0, if w.len() > 5 { " for everyone in this server" } else { "" })); }
    // A gain without its number or its kind is no vote, not even against another look. But its number helps with the name.
    if !w.iter().take(5).any(|t| gain(t)) { Some(said) } else { m.map(|m| format!("~{}x {}", m.0, m.1)) }
}
/// The last text of a strip, up to a wide gap, or None.
fn last(ink: &Ink, ring: f64) -> Option<Ink> {
    // The frame of the row, a line from the top to the bottom, is no text.
    let line = |x: i32| (0..ink.h).filter(|y| ink.dark[(y * ink.w + x) as usize] > 60).count() as f64 > 0.8 * ink.h as f64;
    let mut right = ink.w - 1; let mut x = right; while x >= 0 && x as f64 > ink.w as f64 - 0.2 * ring { if line(x) { right = x - 1; } x -= 1; }
    while right >= 0 && !ink.any(right, 100) { right -= 1; } if right < 0 { return None; }
    let (mut left, mut x, mut gap) = (right, right, 0); while x >= 0 && (gap as f64) < 0.3 * ring { if ink.any(x, 100) { left = x; gap = 0; } else { gap += 1; } x -= 1; }
    Some(ink.part(left, right))
}

// ---- The whole list ----

/// One boost of the whole list, with everything that the screens said about it, the oldest first.
struct Entry { name: String, about: String, seen: Vec<Boost> }
fn newest(e: &Entry) -> Boost {
    let mut b = Boost { name: e.name.clone(), about: e.about.clone(), ..Default::default() }; let Some(last) = e.seen.iter().rev().find(|o| o.paused || o.ready || o.left.is_some()) else { return b; }; b.paused = last.paused; b.ready = last.ready; if last.left.is_none() { return b; }
    // Times that do not fit together: what most screens say, or nothing.
    let times: Vec<&Boost> = e.seen.iter().filter(|o| o.left.is_some()).collect(); let votes: Vec<(&Boost, usize)> = times.iter().map(|o| (*o, times.iter().filter(|t| fits(t, o)).count())).collect(); let most = votes.iter().map(|v| v.1).max().unwrap_or(0);
    if let Some((last, _)) = votes.iter().rev().find(|v| v.1 == most) { if votes.iter().all(|v| v.1 < most || fits(v.0, last)) { b.left = last.left; } }
    b
}
/// Both can be the same row, some seconds apart. From a day on, the game shows only hours.
fn fits(a: &Boost, b: &Boost) -> bool { match (a.left, b.left) { (Some(a), Some(b)) => (a - b).abs() <= if a.max(b) >= 24 * HOUR { 62 * MINUTE } else { 2 * MINUTE }, _ => true } }
fn bare(name: &str) -> String { swap(re!(r"\b[0-9.]+x "), name, "") }
fn is_same(a: &str, b: &str) -> bool {
    if a == b || bare(a) == b || bare(b) == a { return true; }
    // An unknown name may be read a little differently, but another number is another boost.
    let (n, number) = (a.chars().count().min(b.chars().count()), |s: &str| s.chars().filter(char::is_ascii_digit).collect::<String>()); n > 9 && far(a, b) <= n / 10 && number(a) == number(b)
}
