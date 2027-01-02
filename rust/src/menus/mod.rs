//! Everything that reads the menus of the game and decides about pills, boosts, herbs, rewards, stats and totals. Knows nothing about Windows.
//!
//! Each visit has one entry: `take_pills`, `look_at_garden`, `claim_rewards`, `tour` and `close_leftovers`. They need hands and a reader, see `Hands` and `Words`.
//! Times are `rules::Time`, local wall clock time. A length of time is a `Span`, in milliseconds too.
pub mod boosts;
pub mod garden;
pub mod notice;
pub mod pills;
pub mod pill_reader;
pub mod pouch;
pub mod profile;
pub mod report;
pub mod reward_trip;
pub mod rewards;
pub mod signs;
pub mod study;
pub mod totals;
pub mod totals_card;
pub mod trip;
#[cfg(test)] mod pages;
#[cfg(test)] mod shots;
#[cfg(test)] mod pretend;
#[cfg(test)] mod tests;




pub use boosts::{Boost, Boosts};
pub use garden::{GardenPage, GardenVisit, Herbs};
pub use pills::{PillKeeper, PillPage, PillPlan, PillRow, PillVisit, Running};
pub use pouch::{look_at_garden, take_pills};
pub use report::{Report, ReportClock};
pub use reward_trip::{claim_rewards, RewardVisit};
pub use rewards::Rewards;
pub use signs::Signs;
pub use study::Study;
pub use totals::Totals;
pub use trip::{close_leftovers, tour, Tour};

use crate::gains::Eyes;
use crate::picture::{Picture, Rect};
use crate::rules::{Time, MINUTE, SECOND};
pub use crate::contract::DAY;
use fancy_regex::{Captures, Regex};

/// A length of time in milliseconds.
pub type Span = i64;
pub const HOUR: Span = 60 * MINUTE;
/// Long before every other time.
pub(crate) const LONG_AGO: Time = i64::MIN / 4;
pub(crate) fn of_seconds(n: f64) -> Span { (n * 1000.0).round() as Span }
pub(crate) fn in_seconds(t: Span) -> f64 { t as f64 / SECOND as f64 }

/// How much the local clock is ahead of UTC at this local time, in milliseconds. Windows knows it in the app (`win::menus::zone`).
pub type Zone = fn(Time) -> Span;
pub(crate) fn utc(zone: Zone, at: Time) -> Time { at - zone(at) }
/// Discord shows it in the time of whoever reads it, and counts down by itself. `at`: in UTC.
pub(crate) fn clock(at: Time) -> String { let s = at.div_euclid(SECOND); format!("<t:{s}:t> (<t:{s}:R>)") }
/// Year, month and day of so many days since 1970-01-01.
pub fn date(days: i64) -> (i64, u32, u32) {
    let z = days + 719_468; let era = z.div_euclid(146_097); let of = z.rem_euclid(146_097); let year = (of - of / 1460 + of / 36524 - of / 146_096) / 365; let day = of - (365 * year + year / 4 - year / 100); let m = (5 * day + 2) / 153;
    let month = if m < 10 { m + 3 } else { m - 9 }; (year + era * 400 + (month <= 2) as i64, month as u32, (day - (153 * m + 2) / 5 + 1) as u32)
}
/// The other way round, or None when there is no such day.
pub fn days(year: i64, month: u32, day: u32) -> Option<i64> {
    let y = year - (month <= 2) as i64; let era = y.div_euclid(400); let of = y.rem_euclid(400); let m = (month as i64 + 9) % 12; let n = era * 146_097 + of * 365 + of / 4 - of / 100 + (153 * m + 2) / 5 + day as i64 - 1 - 719_468;
    (date(n) == (year, month, day)).then_some(n)
}
/// "2026-12-27" as days since 1970-01-01.
pub(crate) fn day_of(s: &str) -> Option<i64> { let b = s.as_bytes(); if b.len() != 10 || b[4] != b'-' || b[7] != b'-' || !b.iter().enumerate().all(|(n, c)| n == 4 || n == 7 || c.is_ascii_digit()) { return None; } days(s[..4].parse().ok()?, s[5..7].parse().ok()?, s[8..].parse().ok()?) }
pub(crate) fn day_text(days: i64) -> String { let (y, m, d) = date(days); format!("{y:04}-{m:02}-{d:02}") }
/// "2026-12-27T05:20:00Z" for a time in UTC.
pub(crate) fn stamp(at: Time) -> String { let s = at.rem_euclid(DAY) / SECOND; format!("{}T{:02}:{:02}:{:02}Z", day_text(at.div_euclid(DAY)), s / 3600, s / 60 % 60, s % 60) }

/// One word and where it stands in the picture.
#[derive(Clone, Debug, PartialEq)] pub struct Word { pub text: String, pub at: Rect }
impl Word {
    fn mid(&self) -> (f64, f64) { (self.at.x as f64 + self.at.w as f64 / 2.0, self.at.y as f64 + self.at.h as f64 / 2.0) }
}
/// Reads the words in a picture, line by line, each with its place. Nothing when it cannot.
pub trait Words: Eyes { fn words(&mut self, p: &Picture) -> Vec<Word>; }

/// A place in the game: parts of its picture, 0 to 1 from the left and from the top.
pub type At = (f64, f64);
/// What a visit needs: a look at the game, and a hand that presses and turns the wheel there.
/// Each gives false or None when the user is back or the game is not in front. Then the visit ends at once.
pub trait Hands {
    fn look(&mut self) -> Option<Picture>;
    /// The left button.
    fn press(&mut self, at: At) -> bool;
    /// Positive: up. 0: only moves the mouse there.
    fn turn(&mut self, at: At, notches: i32) -> bool;
    fn rest(&mut self, ms: u64) -> bool;
}

// ---- Small tools ----

/// A fixed pattern, made once.
macro_rules! re { ($s:expr) => {{ static R: std::sync::LazyLock<fancy_regex::Regex> = std::sync::LazyLock::new(|| fancy_regex::Regex::new($s).expect("a fixed pattern")); &*R }}; }
pub(crate) use re;
pub(crate) fn hit(r: &Regex, s: &str) -> bool { r.is_match(s).unwrap_or(false) }
pub(crate) fn caps<'a>(r: &Regex, s: &'a str) -> Option<Captures<'a>> { r.captures(s).ok().flatten() }
pub(crate) fn swap(r: &Regex, s: &str, to: &str) -> String { r.replace_all(s, to).into_owned() }

/// Red, green and blue of one point. It must be inside.
pub(crate) fn rgb(p: &Picture, x: i32, y: i32) -> (i32, i32, i32) { let i = 4 * (y * p.w + x) as usize; (p.data[i + 2] as i32, p.data[i + 1] as i32, p.data[i] as i32) }
pub(crate) fn inside(p: &Picture, x: i32, y: i32) -> bool { x >= 0 && y >= 0 && x < p.w && y < p.h }
/// The brown of the buttons that can be pressed.
pub(crate) fn brown((r, g, b): (i32, i32, i32)) -> bool { let (r, g, b) = (r as f64, g as f64, b as f64); r > 80.0 && r > g * 1.2 && g > b * 1.2 }
/// From the corners. Empty when they are the wrong way round.
pub(crate) fn corners(left: i32, top: i32, right: i32, bottom: i32) -> Rect { Rect::new(left, top, (right - left).max(0), (bottom - top).max(0)) }
/// This part of the picture in another size.
pub(crate) fn larger(p: &Picture, part: Rect, scale: f64) -> Picture { let c = p.cut(part); c.resized((c.w as f64 * scale) as i32, (c.h as f64 * scale) as i32) }
/// Words that were read in a larger copy of `part`, at their places in the whole picture.
pub(crate) fn back(words: Vec<Word>, part: Rect, scale: f64) -> Vec<Word> {
    words.into_iter().map(|w| { let of = |n: i32| (n as f64 / scale) as i32; Word { text: w.text, at: Rect::new(part.x + of(w.at.x), part.y + of(w.at.y), of(w.at.w).max(1), of(w.at.h).max(1)) } }).collect()
}
/// How many letters differ, are missing or are too many.
pub(crate) fn far(a: &str, b: &str) -> usize {
    let b: Vec<char> = b.chars().collect(); let mut row: Vec<usize> = (0..=b.len()).collect();
    for (i, x) in a.chars().enumerate() { let mut corner = row[0]; row[0] = i + 1; for j in 1..=b.len() { let up = row[j]; row[j] = (up.min(row[j - 1]) + 1).min(corner + (x != b[j - 1]) as usize); corner = up; } }
    row[b.len()]
}
/// Two words are the same but for a letter or two that were misread.
pub(crate) fn like(read: &str, word: &str) -> bool { far(&read.to_lowercase(), &word.to_lowercase()) <= if word.chars().count() > 5 { 2 } else { 1 } }
/// The pieces of points that touch each other: the points, and the box around them.
pub(crate) fn pieces(w: i32, h: i32, is: impl Fn(usize) -> bool) -> Vec<(Vec<usize>, Rect)> {
    let (mut seen, mut all) = (vec![false; (w * h) as usize], vec![]);
    for i in 0..seen.len() {
        if seen[i] || !is(i) { continue; }
        let (mut piece, mut n, mut left, mut right, mut top, mut bottom) = (vec![i], 0, w, 0, h, 0); seen[i] = true;
        while n < piece.len() {
            let (x, y) = (piece[n] as i32 % w, piece[n] as i32 / w); n += 1; left = left.min(x); right = right.max(x); top = top.min(y); bottom = bottom.max(y);
            for (ok, tx, ty) in [(x > 0, x - 1, y), (x < w - 1, x + 1, y), (y > 0, x, y - 1), (y < h - 1, x, y + 1)] { if ok { let to = (ty * w + tx) as usize; if !seen[to] && is(to) { seen[to] = true; piece.push(to); } } }
        }
        all.push((piece, Rect::new(left, top, right - left + 1, bottom - top + 1)));
    }
    all
}
