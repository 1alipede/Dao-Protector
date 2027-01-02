//! Finds the squares of Physique and Qi in the toolbar at the bottom of the game, wherever the user put them.
//! Each has a disc in its middle, red with an arm or blue with a yin-yang. The square is white when idle and golden while it trains.
use crate::picture::{Picture, Rect};

/// `Off`: a press starts it. `On`: a press would stop it. `Unknown`: hidden, blocked or not in the toolbar.
#[derive(Clone, Copy, PartialEq, Eq, Debug)] pub enum Training { Unknown, Off, On }
#[derive(Clone, Copy, PartialEq, Debug)] pub struct Square { pub is: Training, pub x: i32, pub y: i32 }
const NONE: Square = Square { is: Training::Unknown, x: 0, y: 0 };
/// How high above the bottom of the game the middle of a square can be, in widths of its disc.
const LOWEST: f64 = 2.8;

pub fn find(game: &Picture, kind: &str) -> Square {
    let top = game.h * 83 / 100; let part = game.cut(Rect::new(0, top, game.w, game.h - top));
    // The ornament cuts the disc into pieces, so pieces that are close together count as one. At a small UI Scale the frame is that close too.
    let far = (game.h / 250).max(2); let near = ((far as f64 * 0.6) as i32).max(1);
    let s = search(&part, top, kind == "Physique", far);
    if s.is == Training::Unknown && near < far { search(&part, top, kind == "Physique", near) } else { s }
}
fn at(p: &Picture, i: usize) -> (i32, i32, i32) { (p.data[4 * i] as i32, p.data[4 * i + 1] as i32, p.data[4 * i + 2] as i32) }
fn disc(p: &Picture, i: usize, red: bool) -> bool { let (b, g, r) = at(p, i); if red { r > 95 && g * 10 < r * 6 && b * 10 < r * 6 } else { b > 85 && b - r > 25 && g < b } }

fn search(p: &Picture, top0: i32, red: bool, gap: i32) -> Square {
    let (w, h) = (p.w, p.h); let mut seen = vec![false; (w * h) as usize]; let mut piece: Vec<usize> = vec![];
    for i in 0..seen.len() {
        if seen[i] || !disc(p, i, red) { continue; }
        piece.clear(); piece.push(i); seen[i] = true; let (mut left, mut right, mut top, mut bottom, mut n) = (w, 0, h, 0, 0);
        while n < piece.len() {
            let (x, y) = (piece[n] as i32 % w, piece[n] as i32 / w); n += 1;
            left = left.min(x); right = right.max(x); top = top.min(y); bottom = bottom.max(y);
            for ty in (y - gap).max(0)..=(y + gap).min(h - 1) { for tx in (x - gap).max(0)..=(x + gap).min(w - 1) { let to = (ty * w + tx) as usize; if !seen[to] && disc(p, to, red) { seen[to] = true; piece.push(to); } } }
        }
        let (wide, high) = (right - left + 1, bottom - top + 1); let size = wide.max(high) as f64; let my = (top + bottom) as f64 / 2.0;
        // The left half of the yin-yang is white, and the thin blue line around it can be lost.
        let mx = if red || wide >= high { (left + right) as f64 / 2.0 } else { right as f64 - (size - 1.0) / 2.0 };
        let strong = piece.iter().filter(|&&i| { let (b, _, r) = at(p, i); red || b - r > 45 && r < 150 }).count();
        if size < 8.0 || wide * if red { 4 } else { 5 } < high * 3 || high * 4 < wide * 3 || (strong as f64) * 100.0 < size * size * 18.0 || h as f64 - my > size * LOWEST { continue; }
        let is = paper(p, mx, my, size);
        if is != Training::Unknown { return Square { is, x: mx as i32, y: top0 + my as i32 }; }
    }
    NONE
}
/// The color of the square around the ornament of the disc.
fn paper(p: &Picture, mx: f64, my: f64, size: f64) -> Training {
    let (mut all, mut white, mut gold, mut ring, mut brown) = (0, 0, 0, 0, 0);
    for a in 0..32 { for b in 0..32 {
        let (dy, dx) = (-1.25 + 0.08 * a as f64, -1.25 + 0.08 * b as f64); let far = dx.abs() + dy.abs(); let frame = far < 1.1 && dx * dx + dy * dy > 0.4;
        if far < 1.6 && !frame { continue; }
        if frame { ring += 1 } else { all += 1 }
        let (x, y) = ((mx + dx * size).round_ties_even() as i32, (my + dy * size).round_ties_even() as i32);
        if x < 0 || y < 0 || x >= p.w || y >= p.h { continue; }
        let (b, g, r) = at(p, (y * p.w + x) as usize);
        if frame { if r < 215 && r - b > 15 && r >= g { brown += 1; } }
        else if r > 205 && g > 195 && b > 185 && r - b < 45 { white += 1; }
        else if r > 205 && g > 175 && r - b >= 45 && r - b < 140 && g > b { gold += 1; }
    } }
    // Without its brown ornament it is only something in front of a white wall.
    if brown * 100 < ring * 30 { Training::Unknown } else if white * 100 > all * 65 { Training::Off } else if gold * 100 > all * 65 { Training::On } else { Training::Unknown }
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::picture::tests::all;
    #[test] fn squares() {
        let files = all("toolbar"); assert_eq!(files.len(), 15); let mut bad = vec![];
        for (name, p) in &files { for scale in [1.0, 1.34, 0.8, 0.62] {
            let k = |n: f64| (n * scale) as i32; let mut b = Picture::new(k(1920.0), k(1008.0), [120, 80, 90]); let y = b.h - k(198.0); b.put(&p.cut(Rect::new(0, 0, 960, 198)).resized(k(960.0), k(198.0)), k(480.0), y);
            let words: Vec<&str> = name.split(' ').collect(); let five = words[2].starts_with('r');
            for (n, kind) in ["Physique", "Qi"].iter().enumerate() {
                let got = find(&b, kind); let want = match words[n] { "idle" => Training::Off, "active" => Training::On, _ => Training::Unknown };
                let (x, y) = if five { (if n == 0 { 893.0 } else { 1094.0 }, 972.0) } else { (if n == 0 { 564.0 } else { 640.0 }, 967.0) };
                if got.is != want || want != Training::Unknown && ((got.x as f64 / scale - x).abs() >= 8.0 || (got.y as f64 / scale - y).abs() >= 8.0) { bad.push(format!("{kind} in {name} at {scale}: {got:?}")); }
            }
        } }
        assert!(bad.is_empty(), "{bad:#?}");
        for (w, h) in [(1920, 1008), (40, 20)] { assert_eq!(find(&Picture::new(w, h, [0; 3]), "Qi").is, Training::Unknown); }
    }
}
