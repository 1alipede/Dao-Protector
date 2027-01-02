//! Reads how much Qi and Physique the profile of the game shows. A number that is not sure is None: a wrong one would spoil the day.
//! The reader of Windows takes the capital O of the game for a zero, so 5 Oc looks like "50c". So the letters are also counted and measured in the picture, and both must fit.
use super::{caps, hit, pieces, re, swap, Word, Words};
use crate::picture::{Picture, Rect};
use fancy_regex::Regex;

/// Each stands for a thousand times more than the one before it.
pub(super) const ENDINGS: [&str; 11] = ["K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc"];
/// "1.3Oc", "459.9Sx", "12.5B".
pub fn short(n: f64) -> String {
    if !n.is_finite() { return "?".into(); } let tenth = |v: f64| (v * 10.0).round() / 10.0; let (mut v, mut step) = (n.abs(), 0); while step < ENDINGS.len() && tenth(v) >= 1000.0 { v /= 1000.0; step += 1; }
    v = tenth(v); format!("{}{v}{}", if n < 0.0 && v > 0.0 { "-" } else { "" }, if step == 0 { "" } else { ENDINGS[step - 1] })
}

/// `profile`: the profile, cut out of the game. Qi and Physique, each None when it is not sure.
pub fn read(reader: &mut dyn Words, profile: &Picture) -> (Option<f64>, Option<f64>) {
    if profile.w < 100 || profile.h < 100 { return (None, None); } let (w, h) = (profile.w as f64, profile.h as f64);
    for large in [1.0, 1.5, 2.0, 3.0] {
        if w * large > 2500.0 || h * large > 2500.0 { break; }
        let words = reader.words(&cut(profile, [0.0, 0.0, w, h], large, 0)); let Some((qi, physique, one)) = boxes(&words, large) else { continue; };
        return (number(reader, profile, qi, one, re!(r"\A[QO0q][il1I|!j]\z")), number(reader, profile, physique, one, re!(r"\APh?[a-z]{2,5}[uq]+e\z")));
    }
    (None, None)
}
/// Where the words Qi and Physique begin, and how far apart they are. Qi is too short to be read each time, but it stands above "Spirit Stones" and left of "Physique".
/// The multipliers further down have other neighbors.
fn boxes(words: &[Word], large: f64) -> Option<((f64, f64), (f64, f64), f64)> {
    let mut names: Vec<&Word> = words.iter().filter(|w| hit(re!(r"\APh?ys[a-z]{2,5}\z"), &w.text)).collect(); names.sort_by_key(|w| w.at.y); let near = |a: f64, b: f64, off: f64| (a - b).abs() <= off;
    for p in names { for s in words.iter().filter(|w| w.text == "Spirit") {
        let (wide, down) = ((p.at.x - s.at.x) as f64, (s.at.y - p.at.y) as f64); if wide < 60.0 * large || down < wide * 0.28 || down > wide * 0.38 { continue; }
        if !words.iter().any(|w| w.text == "Stones" && near((w.at.x - s.at.x) as f64, wide * 0.235, wide * 0.04) && near(w.at.y as f64, s.at.y as f64, wide * 0.04)) { continue; }
        let y = p.at.y as f64 / large; return Some(((s.at.x as f64 / large, y), (p.at.x as f64 / large, y), wide / large));
    } }
    None
}
/// The number below a word. `one`: how far the two boxes are apart, the measure for everything here. `word`: how the word may look.
fn number(reader: &mut dyn Words, profile: &Picture, at: (f64, f64), one: f64, word: &Regex) -> Option<f64> {
    let number = [at.0 - 0.03 * one, at.1 + 0.1 * one, 0.6 * one, 0.135 * one]; let whole = [number[0], at.1 - 0.04 * one, number[2], 0.275 * one];
    if whole[0] < 0.0 || whole[1] < 0.0 || whole[0] + whole[2] > profile.w as f64 || whole[1] + whole[3] > profile.h as f64 { return None; }
    let rows = Row::all(profile, number, 900.0 / one); if rows.is_empty() { return None; }
    // One look can misread a digit, so two must agree, and when another one says something else, four.
    let (mut votes, mut named): (Vec<(String, u32)>, bool) = (vec![], false);
    for size in [600.0, 250.0, 400.0, 900.0, 500.0, 320.0, 750.0] { for (all, part) in [(true, whole), (false, number)] {
        let lines: Vec<String> = reader.lines(&cut(profile, part, size / one, 20)).iter().map(|l| swap(re!(r"\s"), l, "")).collect(); if all && lines.iter().any(|l| hit(word, l)) { named = true; }
        let mut said: Vec<String> = vec![]; for l in &lines { if let Some(f) = rows.iter().find_map(|r| r.fits(l)) { if !said.contains(&f) { said.push(f); } } }
        for n in said { match votes.iter_mut().find(|v| v.0 == n) { Some(v) => v.1 += 1, None => votes.push((n, 1)) } }
        let most = votes.iter().map(|v| v.1).max().unwrap_or(0); let Some(best) = votes.iter().find(|v| v.1 == most) else { continue; };
        if named && most >= if votes.len() == 1 { 2 } else { 4 } && votes.iter().all(|v| v.0 == best.0 || v.1 * 4 <= most) { return best.0.parse().ok(); }
    } }
    None
}
/// A part of the picture in another size, with an edge in the color of the boxes, so that no edge looks like a letter.
fn cut(p: &Picture, part: [f64; 4], large: f64, edge: i32) -> Picture {
    let (w, h) = (((part[2] * large) as i32).max(1), ((part[3] * large) as i32).max(1)); let (x, y) = (part[0].floor(), part[1].floor()); let (right, bottom) = ((part[0] + part[2]).ceil(), (part[1] + part[3]).ceil()); let (kx, ky) = (w as f64 / part[2], h as f64 / part[3]);
    // First with all points that it touches, then without what is too much at the edges.
    let big = p.cut(Rect::new(x as i32, y as i32, (right - x) as i32, (bottom - y) as i32)).resized(((right - x) * kx).round() as i32, ((bottom - y) * ky).round() as i32);
    let fine = big.cut(Rect::new(((part[0] - x) * kx).round() as i32, ((part[1] - y) * ky).round() as i32, w, h)); let mut b = Picture::new(w + 2 * edge, h + 2 * edge, [212, 228, 236]); b.put(&fine, edge, edge); b
}

/// One letter, or one digit. `round`: its corners on the left are empty, as those of an O and not of a D.
struct Shape { at: Rect, dot: bool, round: bool }
/// The shapes of the letters in one number, from left to right.
struct Row { shapes: Vec<Shape>, high: f64 }
impl Row {
    /// In small pictures letters touch each other or fall apart, so there are several tries with more or less ink.
    fn all(from: &Picture, part: [f64; 4], large: f64) -> Vec<Row> {
        let b = cut(from, part, large, 0); let light: Vec<i32> = b.data.chunks_exact(4).map(|c| (c[0] as i32 + c[1] as i32 + c[2] as i32) / 3).collect(); let mut sorted = light.clone(); sorted.sort_unstable();
        let (ground, ink) = (sorted[sorted.len() / 2], sorted[sorted.len() / 100]); if ground - ink < 70 { return vec![]; }
        [0.6, 0.55, 0.65, 0.5].iter().filter_map(|much| Self::of(&light, b.w, b.h, (ink as f64 + (ground - ink) as f64 * much) as i32)).collect()
    }
    fn of(light: &[i32], w: i32, h: i32, most: i32) -> Option<Row> {
        let mut parts: Vec<Rect> = pieces(w, h, |i| light[i] <= most).into_iter().filter(|(p, _)| p.len() as i32 * 1500 > w * h).map(|p| p.1).collect(); parts.sort_by_key(|p| p.x);
        // The pieces of one letter stand above each other.
        let mut all: Vec<Rect> = vec![]; let right = |r: &Rect| r.x + r.w; let bottom = |r: &Rect| r.y + r.h;
        for p in parts { match all.last_mut() { Some(l) if right(l).min(right(&p)) - p.x > l.w.min(p.w) / 2 => { let (x, y) = (l.x.min(p.x), l.y.min(p.y)); *l = Rect::new(x, y, right(l).max(right(&p)) - x, bottom(l).max(bottom(&p)) - y); } _ => all.push(p) } }
        if all.len() < 2 || all.len() > 7 { return None; }
        // Whatever touches the edge is not a letter of this number, or it is cut.
        if all.iter().any(|p| p.x == 0 || p.y == 0 || right(p) == w || bottom(p) == h) { return None; }
        // The number begins right below its word. Otherwise its first digits are hidden.
        if all[0].x > h / 2 { return None; } let (high, foot) = (all[0].h, bottom(&all[0])); let tall = high as f64; if tall < h as f64 * 0.4 { return None; }
        // The gaps are small. A larger one means that something between them is hidden.
        if all.windows(2).any(|l| l[1].x - right(&l[0]) > high / 2) { return None; }
        let empty = |x: i32, y: i32| (y..y + high / 10).all(|v| (x..(x + high / 7).min(w)).all(|u| light[(v * w + u) as usize] > most));
        Some(Row { high: tall, shapes: all.iter().map(|p| Shape { at: *p, dot: (p.h as f64) < tall * 0.3 && (p.w as f64) < tall * 0.3 && ((bottom(p) - foot).abs() as f64) < tall * 0.12, round: empty(p.x, p.y) && empty(p.x, bottom(p) - high / 10) }).collect() })
    }
    /// What was read, as a number such as "8.1E27", or None when it does not fit to the shapes.
    fn fits(&self, said: &str) -> Option<String> {
        let said: Vec<char> = said.chars().map(|c| if matches!(c, ',' | '·' | '•') { '.' } else { c }).collect(); let (end, step) = ending(&said)?; let digits = said.len() - end; if digits < 1 || digits >= self.shapes.len() { return None; }
        // Two letters that touch would be too wide for a digit.
        for (c, s) in said[..digits].iter().zip(&self.shapes) { if (*c == '.') != s.dot || !s.dot && (s.at.w as f64 > self.high * 0.75 || (s.at.h as f64 - self.high).abs() > self.high * 0.15) { return None; } }
        let rest = &self.shapes[digits..]; if rest.iter().any(|s| s.dot) { return None; }
        if matches!(ENDINGS[step], "Oc" | "Dc") {
            // The thin O falls into two halves, or touches the c. But both together are always as wide, and with a zero before them they would be wider. A D has corners on its left.
            let last = rest[rest.len() - 1].at; let wide = (last.x + last.w - rest[0].at.x) as f64 / self.high; if rest.len() > 3 || !(1.3..=1.65).contains(&wide) || rest[0].round != (ENDINGS[step] == "Oc") { return None; }
        } else if rest.len() != end || rest.iter().any(|s| s.at.w as f64 > self.high * 1.3) { return None; }
        let number: String = said[..digits].iter().map(|c| match c { 'I' | 'l' | '|' | 'i' => '1', 'O' | 'o' => '0', c => *c }).collect(); hit(re!(r"\A[1-9][0-9]{0,2}(\.[0-9]{1,2})?\z"), &number).then(|| format!("{number}E{}", 3 * (step + 1)))
    }
}
/// How many letters the ending has, and which one it is. None when it is not clear.
fn ending(said: &[char]) -> Option<(usize, usize)> {
    let of = |name: &str| ENDINGS.iter().position(|e| *e == name); let text: String = said.iter().collect();
    if let Some(m) = caps(re!(r"(?i)(?:([o0q]c)|(dc)|(n[o0])|([s5]x)|([s5]p)|([qo0]a)|(q[il1|!]))\z"), &text) { let n = (1..8).find(|n| m.get(*n).is_some())?; return Some((2, of(["Oc", "Dc", "No", "Sx", "Sp", "Qa", "Qi"][n - 1])?)); }
    let last = said.last()?; Some((1, match last { 'K' | 'k' => 0, 'M' => 1, 'B' => 2, 'T' => 3, _ => return None }))
}
