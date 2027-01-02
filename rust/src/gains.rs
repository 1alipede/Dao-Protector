//! Finds the rows of the gains above the character and prepares them for the text reader: dark letters on white.
//! Each gain has a cream-colored icon on its left. Trees, ice and the icons themselves confuse the reader, so they stay out.
use crate::picture::{Picture, Rect};
use crate::popups;

/// Reads the lines of text in a picture. Windows does it in the app, the tests have their own.
pub trait Eyes { fn lines(&mut self, p: &Picture) -> Vec<String>; }

fn cream(c: &[u8], i: usize) -> bool { let i = 4 * i; c[i + 2] > 200 && c[i + 1] > 185 && c[i] > 160 && c[i + 2] >= c[i] }
fn level(many: &[i32; 256], count: i32) -> i32 { let (mut v, mut sum) = (0, many[0]); while sum < count && v < 255 { v += 1; sum += many[v]; } v as i32 }

/// The rows of the gains alone, the oldest first.
pub fn rows(game: &Picture, part: Rect) -> Vec<Picture> {
    const MOST: usize = 5;
    // The word of the last letters may stand outside of the part, the icon does not.
    let inside = part.w; let p = game.cut(Rect { w: part.w * 7 / 5, ..part }); let (w, h, c) = (p.w, p.h, &p.data);
    let (mut found, mut seen, mut next) = (vec![], vec![false; (w * h) as usize], vec![]);
    for i in 0..seen.len() {
        if seen[i] || i as i32 % w >= inside || !cream(c, i) { continue; }
        let (mut left, mut right, mut top, mut bottom, mut size) = (w, 0, h, 0, 0); seen[i] = true; next.push(i);
        while let Some(at) = next.pop() {
            let (x, y) = (at as i32 % w, at as i32 / w); size += 1;
            left = left.min(x); right = right.max(x); top = top.min(y); bottom = bottom.max(y);
            for (ok, to) in [(x > 0, at as i32 - 1), (x < w - 1, at as i32 + 1), (y > 0, at as i32 - w), (y < h - 1, at as i32 + w)] { if ok && !seen[to as usize] && cream(c, to as usize) { seen[to as usize] = true; next.push(to as usize); } }
        }
        let (wide, high) = (right - left + 1, bottom - top + 1);
        if high < 11 || high > h / 6 || wide < high / 2 || wide > high * 3 / 2 || size * 4 < wide * high { continue; }
        // The letters stand a little lower than the icon.
        let row = Rect::new(left + high * 11 / 10, top, high * 8, high * 31 / 20).within(p.bounds());
        if row.w > high * 2 && row.h > high / 2 && found.len() < MOST { found.push(row); }
    }
    found.into_iter().map(|r| ink(&p.cut(r))).collect()
}

/// One row, dark letters on white. The letters are pale, the ground is not: its smallest color is low, whether sea, fire or stone.
fn ink(p: &Picture) -> Picture {
    let c = &p.data; let mut many = [0i32; 256];
    let mut pale: Vec<i32> = c.chunks_exact(4).map(|q| { let v = q[0].min(q[1]).min(q[2]); many[v as usize] += 1; v as i32 }).collect();
    let n = pale.len() as i32; let ground = level(&many, n / 2); let letter = (ground + 40).max(level(&many, n * 96 / 100));
    let (mut low, mut high) = (ground as f64 + 0.3 * (letter - ground) as f64, ground as f64 + 0.8 * (letter - ground) as f64);
    // On snow the ground is almost as pale as the letters, so their color has to tell them apart.
    if ground > 75 {
        if salmon(c, &mut pale) { (low, high) = (200.0, 800.0); }
        else { let sure = ground as f64 + 0.7 * (level(&many, n * 98 / 100) - ground) as f64; if snow(c, &mut pale, sure) { (low, high) = (300.0, 550.0); } }
    }
    for v in &mut pale { *v = (255.0 * (*v as f64 - low) / (high - low)).clamp(0.0, 255.0) as i32; }
    letters(&mut pale, p.w, p.h);
    Picture { w: p.w, h: p.h, data: pale.iter().flat_map(|v| { let g = (255 - v) as u8; [g, g, g, 255] }).collect() }
}
/// The letters of Physique are salmon, which is darker than snow. False when there is too little of it for a gain.
fn salmon(c: &[u8], pale: &mut [i32]) -> bool {
    let red: Vec<i32> = c.chunks_exact(4).map(|q| { let (b, g, v) = (q[0] as i32, q[1] as i32, q[2] as i32); ((v - 130) * 1000 / 90).min((v - g.max(b) - 15) * 1000 / 50).clamp(0, 1000) }).collect();
    if red.iter().filter(|v| **v > 700).count() * 100 < red.len() * 4 { return false; }
    pale.copy_from_slice(&red); true
}
/// How much the color goes from the ground, 0, to the letters, 1000. The bright line around the letters has the color of the ground, so the brightness counts less.
fn snow(c: &[u8], pale: &mut [i32], sure: f64) -> bool {
    let sure: Vec<bool> = pale.iter().map(|v| *v as f64 > sure).collect(); let count = sure.iter().filter(|s| **s).count() as i32;
    if count < 5 { return false; }
    let (mut from, mut to) = ([0f64; 3], [0f64; 3]);
    for k in 0..3 { let (mut many, mut best) = ([0i32; 256], [0i32; 256]); for (q, s) in c.chunks_exact(4).zip(&sure) { many[q[k] as usize] += 1; if *s { best[q[k] as usize] += 1; } } from[k] = level(&many, pale.len() as i32 / 2) as f64; to[k] = level(&best, count / 2) as f64 - from[k]; }
    const LIGHT: f64 = 0.3; let gray = to.iter().sum::<f64>() / 3.0; let all = 3.0 * LIGHT * gray * gray + to.iter().map(|v| (v - gray) * (v - gray)).sum::<f64>();
    if gray <= 0.0 || all < 600.0 { return false; }
    for (v, q) in pale.iter_mut().zip(c.chunks_exact(4)) { let d = [q[0] as f64 - from[0], q[1] as f64 - from[1], q[2] as f64 - from[2]]; let m = (d[0] + d[1] + d[2]) / 3.0; *v = (1000.0 * (3.0 * LIGHT * m * gray + (0..3).map(|k| (d[k] - m) * (to[k] - gray)).sum::<f64>()) / all) as i32; }
    true
}
/// Takes away what is no letter: what reaches in from outside, what is only a little pale, and the golden line below.
fn letters(ink: &mut [i32], w: i32, h: i32) {
    const SOLID: i32 = 90; let n = ink.len(); let (mut seen, mut keep, mut piece) = (vec![false; n], vec![false; n], Vec::<i32>::new());
    for i in 0..n {
        if seen[i] || ink[i] < SOLID { continue; }
        piece.clear(); piece.push(i as i32); seen[i] = true; let (mut most, mut left, mut right, mut top, mut bottom, mut k) = (0, w, 0, h, 0, 0);
        while k < piece.len() {
            let at = piece[k]; k += 1; let (x, y) = (at % w, at / w); most = most.max(ink[at as usize]);
            left = left.min(x); right = right.max(x); top = top.min(y); bottom = bottom.max(y);
            for (ok, to) in [(x > 0, at - 1), (x < w - 1, at + 1), (y > 0, at - w), (y < h - 1, at + w)] { if ok && !seen[to as usize] && ink[to as usize] >= SOLID { seen[to as usize] = true; piece.push(to); } }
        }
        let line = right - left > h / 2 && bottom - top < h / 4;
        if line || most < 170 || left == 0 || top == 0 || bottom == h - 1 { continue; }
        // With the soft edge around it.
        for at in &piece { for to in [*at, at - 1, at + 1, at - w, at + w] { if to >= 0 && (to as usize) < n { keep[to as usize] = true; } } }
    }
    for (v, k) in ink.iter_mut().zip(keep) { if !k { *v = 0; } }
}

/// One page for the reader with rows below each other, or with one row twice side by side. `icon`: how high the icon would be.
fn page(rows: &[&Picture], icon: i32, twice: bool) -> Picture {
    const GAP: i32 = 24; let (high, wide) = (icon * 31 / 20, icon * 8 + 2 * GAP);
    let mut p = Picture::new(if twice { wide * 2 } else { wide }, rows.len() as i32 * (high + GAP) + GAP, [255; 3]);
    for (n, r) in rows.iter().enumerate() { let big = r.resized(r.w * high / r.h, high); let y = GAP + n as i32 * (high + GAP); p.put(&big, GAP, y); if twice { p.put(&big, GAP + wide * 6 / 10, y); } }
    p
}
fn most<T: PartialEq + Clone>(all: &[T]) -> Option<(T, usize)> {
    // The first of those that came equally often.
    let mut best: Option<(T, usize)> = None;
    for v in all { let n = all.iter().filter(|o| *o == v).count(); if best.as_ref().is_none_or(|b| n > b.1) { best = Some((v.clone(), n)); } } best
}
/// The gain in the rows, or None. One reading often misses a letter, and it is quick, so several vote, until two agree.
fn vote(eyes: &mut dyn Eyes, rows: &[Picture]) -> Option<String> {
    let (mut all, mut votes): (Vec<String>, Vec<String>) = (vec![], vec![]);
    for pass in 0..4 {
        let pages: Vec<Vec<&Picture>> = if pass == 0 { vec![rows.iter().collect()] } else { rows.iter().map(|r| vec![r]).collect() };
        for set in pages {
            let found: Vec<String> = eyes.lines(&page(&set, if pass == 0 || pass == 3 { 72 } else { 56 }, pass > 1)).iter().map(|l| popups::row(l)).collect();
            let mut clear: Vec<String> = found.iter().filter_map(|l| popups::number(l)).collect(); all.extend(found);
            // The same row stands there twice, so it has one vote.
            if pass > 1 { let mut once = vec![]; for c in clear { if !once.contains(&c) { once.push(c); } } clear = once; }
            votes.extend(clear);
        }
        if most(&votes).is_some_and(|m| m.1 > 1) { break; }
    }
    let kinds: Vec<&str> = all.iter().filter_map(|l| popups::kind(l)).collect(); let kind = most(&kinds).map(|k| format!(" {}", k.0)).unwrap_or_default();
    // The new gain at the bottom still grows, so the number of most rows counts, else the oldest one.
    most(&votes).map(|v| v.0 + &kind).or_else(|| all.into_iter().find(|l| popups::is_gain(l)))
}

/// One way to prepare a whole part: how much larger, and how much red, green and blue make a letter dark.
#[derive(Clone, Copy)] struct Way { scale: f64, look: Option<([f32; 3], f32)> }
const fn way(scale: f64, r: f32, g: f32, b: f32, start: f32) -> Way { Way { scale, look: Some(([r, g, b], start)) } }

/// Looks for a gain. Remembers which way worked last.
pub struct Finder { ways: Vec<Way>, misses: u32, turn: usize }
impl Default for Finder {
    fn default() -> Self {
        // Physique letters are orange, so red without blue shows them best. Qi letters are pale and thin. The last ones are for a camera far away.
        Finder { misses: 0, turn: 0, ways: vec![way(2.0, 1.0, 0.0, 0.0, 1.0), Way { scale: 1.0, look: None }, way(2.0, 2.2, 0.0, -1.3, 1.1), way(2.0, 2.2, 0.0, -2.2, 1.0), Way { scale: 2.0, look: None }, way(2.0, 0.0, 0.75, 0.75, 1.43), way(3.0, 2.2, 0.0, -1.3, 1.1), way(5.0, 3.5, 0.0, -3.5, 1.0), way(4.0, 2.2, 0.0, -1.3, 1.1), Way { scale: 3.0, look: None }] }
    }
}
impl Finder {
    /// So many looks without a gain use every way. Nobody trains then, most likely, so later looks share the ways between them, and all have had their turn after four looks.
    pub const EAGER: u32 = 15; const SHARE: usize = 3;
    /// The line with a gain above the character, or None.
    pub fn find(&mut self, eyes: &mut dyn Eyes, game: &Picture) -> Option<String> {
        let got = self.look(eyes, game); if got.is_some() { self.misses = 0; } else { self.misses = self.misses.saturating_add(1); } got
    }
    fn look(&mut self, eyes: &mut dyn Eyes, game: &Picture) -> Option<String> {
        let k = |n: i32, f: f64| (n as f64 * f) as i32; let part = Rect::new(k(game.w, 0.41), k(game.h, 0.07), k(game.w, 0.19), k(game.h, 0.42));
        // A smaller window has smaller letters.
        let fit = (1000.0 / game.h as f64).clamp(1.0, 2.0);
        // Who trains Physique lies down, and then the icon is further to the left.
        let left = k(game.w, 0.05); let rows = rows(game, Rect { x: part.x - left, w: part.w + left, ..part });
        if !rows.is_empty() { if let Some(g) = vote(eyes, &rows) { return Some(g); } }
        // No icon in sight, or none of the rows is clear: the whole part, in several ways, because each one misses some.
        let some: Vec<usize> = if self.misses < Self::EAGER { (0..self.ways.len()).collect() } else { let from = self.turn; self.turn = (from + Self::SHARE) % self.ways.len(); (0..Self::SHARE).map(|n| (from + n) % self.ways.len()).collect() };
        let cut = game.cut(part); let (mut unclear, mut more) = (None, 2);
        for n in some {
            let way = self.ways[n]; let mut b = cut.resized(k(cut.w, way.scale * fit), k(cut.h, way.scale * fit));
            if let Some((rgb, start)) = way.look { for q in b.data.chunks_exact_mut(4) { let v = start * 255.0 - rgb[0] * q[2] as f32 - rgb[1] * q[1] as f32 - rgb[2] * q[0] as f32; let v = v.clamp(0.0, 255.0) as u8; q[..3].fill(v); } }
            let found: Vec<String> = eyes.lines(&b).into_iter().filter(|l| popups::is_gain(l)).collect();
            let clear = found.iter().find(|l| popups::exact(l, None).is_some()).or_else(|| found.iter().find(|l| popups::exact(l, Some("Qi")).is_some()));
            if let Some(c) = clear { let w = self.ways.remove(n); self.ways.insert(0, w); return Some(c.clone()); }
            // A gain without a clear number is a gain, but two more ways may read the number.
            if unclear.is_none() { unclear = found.into_iter().next(); }
            if unclear.is_some() { if more == 0 { return unclear; } more -= 1; }
        }
        unclear
    }
}

#[cfg(test)]
pub mod tests {
    use super::*;
    use crate::picture::tests::all;
    struct Blind(usize); impl Eyes for Blind { fn lines(&mut self, _: &Picture) -> Vec<String> { self.0 += 1; vec![] } }
    pub fn scene(p: &Picture) -> Picture { let mut b = Picture::new(1920, 1040, [96, 72, 8]); b.put(p, 1151 - p.w, 72); b }
    fn part() -> Rect { Rect::new(787 - 96, 72, 364 + 96, 436) }
    #[test] fn rows_on_hard_grounds() {
        for folder in ["water", "snow"] { for (name, p) in all(folder) {
            let found = rows(&scene(&p), part()); assert!(!found.is_empty() || name.starts_with("gain"), "no row in {name}");
            if let Ok(to) = std::env::var("ROWS") { if !found.is_empty() { let set: Vec<&Picture> = found.iter().collect(); save(&page(&set, 72, false), &format!("{to}/{folder} {name}.png")); } }
        } }
    }
    fn save(p: &Picture, path: &str) { let mut e = png::Encoder::new(std::fs::File::create(path).unwrap(), p.w as u32, p.h as u32); e.set_color(png::ColorType::Rgb); e.write_header().unwrap().write_image_data(&p.data.chunks(4).flat_map(|c| [c[2], c[1], c[0]]).collect::<Vec<_>>()).unwrap(); }
    /// Nobody trains: the first looks try everything, later ones cost a third of that, and every way still gets its turn.
    #[test] fn rests_when_nothing_is_there() {
        let (empty, mut f, mut e) = (Picture::new(1920, 1040, [0; 3]), Finder::default(), Blind(0));
        for _ in 0..Finder::EAGER { f.find(&mut e, &empty); } assert_eq!(e.0, 10 * Finder::EAGER as usize); e.0 = 0; for _ in 0..10 { f.find(&mut e, &empty); } assert_eq!(e.0, 30);
    }
    struct Says(&'static str); impl Eyes for Says { fn lines(&mut self, _: &Picture) -> Vec<String> { vec![self.0.into()] } }
    #[test] fn finds() { let empty = Picture::new(1920, 1040, [0; 3]); assert_eq!(Finder::default().find(&mut Says("+34.2Sx Qi"), &empty).as_deref(), Some("+34.2Sx Qi")); assert_eq!(Finder::default().find(&mut Says("+25% Physique"), &empty), None); }
}
