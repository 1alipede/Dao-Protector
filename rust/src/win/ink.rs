//! The colors and the letters, shared by the window and everything in it. The user chooses a theme: a Look.
use super::{art, gfx::*, look::{self, Look}};
use crate::window::color::{hex, Color};
use std::{cell::{Cell, OnceCell}, rc::Rc};

/// `jade` and `violet` are the colors of alchemy and of the macros. `qi` and `physique` are what is trained. `paper` is the ground of a field.
#[derive(Clone, Copy, Default)] pub struct Ink { pub back: Color, pub panel: Color, pub paper: Color, pub line: Color, pub text: Color, pub dim: Color, pub jade: Color, pub violet: Color, pub qi: Color, pub physique: Color, pub gold: Color, pub good: Color, pub bad: Color, pub warn: Color }
thread_local! { static NOW: Cell<Ink> = Cell::default(); static THEME: Cell<usize> = const { Cell::new(0) }; static COLD: Cell<bool> = const { Cell::new(false) }; static LOOKS: OnceCell<[&'static dyn Look; 6]> = const { OnceCell::new() }; }
pub fn ink() -> Ink { NOW.get() }
pub fn looks() -> [&'static dyn Look; 6] { LOOKS.with(|l| *l.get_or_init(look::all)) }
/// The theme now.
pub fn look() -> &'static dyn Look { looks()[THEME.get()] }
pub fn theme() -> usize { THEME.get() }
/// Qi is trained, and not Physique. Most themes have another color then.
pub fn cold() -> bool { COLD.get() }
pub fn set_cold(on: bool) { COLD.set(on); }
pub fn choose(n: usize) { drop_all(); THEME.set(n); NOW.set(look().colors()); }
/// Another size of the window, or another theme: what was kept is made anew when it is needed.
pub fn drop_all() { art::drop_all(); for l in looks() { l.b().forget(); l.forget(); } }
/// The color of cultivation.
pub fn cult() -> Color { look().cult(cold()) }
/// The color of a mode: cultivation, alchemy, macros.
pub fn own(mode: usize) -> Color { match mode { 0 => cult(), 1 => ink().jade, _ => ink().violet } }
/// Letters that can be read on this color.
pub fn on(c: Color) -> Color { if c.r() * 3 + c.g() * 6 + c.b() > 1300 { hex(0x141416) } else { hex(0xfff0e2) } }
/// The letters of the theme. `size` is the same for all themes, and each one looks as large. `heavy`: only for a few strong words.
pub fn font(size: f32, heavy: bool) -> Rc<Font> { let b = look().b(); let (name, size) = if heavy { (b.large, size * b.large_size) } else { (b.small, size * b.size) }; Font::get(name, art::file(name), size) }
pub fn wide(text: &str, size: f32) -> f32 { font(size, false).wide(text) }

/// One line of text. `align`: 0 starts at x, .5 has its middle there, 1 ends there. `mid`: the middle of its capital letters.
pub fn say(g: &Graphics, text: &str, size: f32, c: Color, x: f32, mid: f32, align: f32) { say_with(g, text, &font(size, false), c, x, mid, align); }
pub fn say_with(g: &Graphics, text: &str, f: &Font, c: Color, x: f32, mid: f32, align: f32) { if text.is_empty() { return; } let x = if align != 0.0 { x - f.wide(text) * align } else { x }; g.text(text, f, c, x, f.middle(mid)); }
/// The same from its upper edge.
pub fn say_top(g: &Graphics, text: &str, size: f32, c: Color, x: f32, y: f32, align: f32) { let f = font(size, false); let x = if align != 0.0 { x - f.wide(text) * align } else { x }; g.text(text, &f, c, x, y); }
/// With space between the letters, for the name of the app only.
pub fn spaced(g: &Graphics, text: &str, size: f32, c: Color, mut x: f32, mid: f32, gap: f32) { let f = font(size, false); let y = f.middle(mid); if gap < 2.0 { g.text(text, &f, c, x, y); return; } for l in text.chars() { let l = l.to_string(); g.text(&l, &f, c, x, y); x += f.wide(&l) + gap; } }
/// One line that ends in dots when it is too long.
pub fn dots(g: &Graphics, text: &str, size: f32, c: Color, r: RectF) { g.text_in(text, &font(size, false), c, r, Shape::Dots); }
/// The ground of a field. `line`: its color.
pub fn field(g: &Graphics, r: RectF, k: f32, line: Color, thick: f32, fill: f64, with: Color) { look().field(g, inflate(r, -1.2 * k), k, line, thick, fill, with); }
/// A short text in rows, all about as long, so that no word is left alone in the last one.
pub fn rows(text: &str, f: &Font, wide: f32) -> Vec<String> {
    let best = cut(text, f, wide); if best.len() == 1 { return best; } let mut best = best; let mut w = wide - 4.0;
    while w > wide / 3.0 { let less = cut(text, f, w); if less.len() > best.len() || less.iter().any(|s| f.wide(s) > wide) { break; } best = less; w -= 4.0; } best
}
/// Each row as full as it can be.
pub fn cut(text: &str, f: &Font, most: f32) -> Vec<String> { let (mut all, mut row) = (vec![], String::new()); for w in text.split(' ') { let more = if row.is_empty() { w.to_string() } else { format!("{row} {w}") }; if !row.is_empty() && f.wide(&more) > most { all.push(std::mem::take(&mut row)); row = w.into(); } else { row = more; } } all.push(row); all }

/// The engines shout, such as "NEXT IN 2:15". Here it is said in a calm way. `first`: with a large first letter.
pub fn calm(s: &str, first: bool) -> String {
    const NAMES: [(&str, &str); 10] = [("QI", "Qi"), ("PHYSIQUE", "Physique"), ("AFK", "AFK"), ("ID", "ID"), ("ROBLOX", "Roblox"), ("DISCORD", "Discord"), ("WINDOWS", "Windows"), ("ENGLISH", "English"), ("SERVER", "Server"), ("REC", "Recording")];
    if s.chars().any(char::is_lowercase) { return s.into(); }
    let t: Vec<String> = s.split(' ').map(|w| NAMES.iter().find(|n| n.0 == w).map(|n| n.1.to_string()).unwrap_or_else(|| if w.len() > 1 && w.starts_with('F') && w[1..].bytes().all(|b| b.is_ascii_digit()) { w.into() } else { w.to_lowercase() })).collect(); let t = t.join(" ");
    let mut c = t.chars(); match c.next() { Some(f) if first => f.to_uppercase().collect::<String>() + c.as_str(), _ => t }
}
#[cfg(test)]
mod tests { use super::*; #[test] fn calm_words() { for (s, want) in [("NEXT IN 2:15", "next in 2:15"), ("NO SERVER 2X", "no Server 2x"), ("QI", "Qi"), ("+12.6Sx", "+12.6Sx"), ("", "")] { assert_eq!(calm(s, false), want); } assert_eq!(calm("STOPPED", true), "Stopped"); } }
