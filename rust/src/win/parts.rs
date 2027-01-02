//! How each button, switch and list looks. They only draw what stands in a `Skin`; what it says decides the window. Every part has its own places, from its upper left corner, and its height gives its scale.
use super::{art, gfx::*, ink::{self, dots, field, ink, look, looks, own, say, say_top, wide}};
use crate::{contract::{Day, MacroInfo}, window::{brain::span, color::{mix, rgb, Color, BLACK, WHITE}, settings::THEMES, tips::{self, Tip}, week}};

/// What a part shows. When something of it changes, the part is drawn anew.
#[derive(Clone, PartialEq, Default, Debug)]
pub struct Skin {
    /// `more`: the hotkey of a button, or the quiet words at the end of a switch.
    pub text: String, pub more: String, pub glow: Color, /** The color of a full button, or none. */ pub fill: Option<Color>, pub strong: bool, pub sign: Sign, pub lit: bool,
    /// `number`: a count beside a name, or the value of a slider. `state`: what the light of a mode says.
    pub number: i32, pub wrong: bool, pub state: i32, pub bright: bool, pub quiet: bool, /** How much of it is there, from 0 to 1. */ pub shown: f32, pub enabled: bool, pub lamps: [Option<bool>; 4],
}
/// What a button of the small window shows instead of its word.
#[derive(Clone, Copy, PartialEq, Eq, Default, Debug)] pub enum Sign { #[default] None, Play, Dot, Stop }
/// A part as it is now. `hover`: the mouse is on it. `focus`: the keyboard is on it, `cues`: and the keyboard is in use.
pub struct Part<'a> { pub w: f32, pub h: f32, pub s: &'a Skin, pub hover: bool, pub down: bool, pub focus: bool, pub cues: bool }

pub fn brush() -> bool { look().b().name == "Ink" }

/// A large button. Always 46 high, times the scale of the window, or 34 with a sign.
pub fn button(g: &Graphics, p: &Part, right: bool) {
    let (s, i, w, h) = (p.s, ink(), p.w, p.h); let sign = s.sign != Sign::None; let left = if s.enabled { 1.0 } else { 0.36 }; let over = p.hover && s.enabled;
    if brush() {
        // A stamp with its name beside it. It goes down a little when it is pressed.
        let k = h / if sign { 34.0 } else { 64.0 }; let side = round(if sign { 34.0 } else { 62.0 } * k); let low = if p.down { (k as i32).max(1) } else { 0 }; let mut c = if s.strong { s.glow } else { i.text }; if over { c = mix(c, WHITE, 0.22); }
        let first = s.text.split(' ').next().unwrap_or("").to_lowercase(); let stamp = match s.sign { Sign::Stop => "stop", Sign::Dot => "record", Sign::Play => "start", Sign::None => match first.as_str() { "send" => "test", "stop" => "stop", "pause" => "pause", "resume" => "resume", "record" => "record", _ => "start" } };
        g.stamp(&art::stroke(&format!("{stamp}{}", s.strong as i32), side, side, c), 0, (h as i32 - side) / 2 + low, left); if sign { if p.focus { g.draw_rect(&Pen::new(i.text.fade(0.7), 1.2 * k), rc(k, k, w - 2.0 * k, h - 2.0 * k)); } return; }
        let (name, rest) = match s.text.strip_prefix("Resume ") { Some(r) => ("Resume", format!("{r} left")), None => (s.text.as_str(), match s.text.as_str() { _ if !s.more.is_empty() => format!("Key {}", s.more), "Stop" => "End it".into(), "Start" => "Begin".into(), "Pause" => "Take a break".into(), "Send a Test" => "To Discord".into(), _ => String::new() }) };
        let (x, low) = (75.0 * k, low as f32); say(g, name, if name.len() < 8 { 19.0 } else { 16.5 } * k, i.text.fade(left), x, h * 0.4 + low, 0.0); let mut fine = 12.0; while fine > 9.0 && wide(&rest, fine * k) > w - x - 2.0 * k { fine -= 0.5; }
        if wide(&rest, fine * k) <= w - x { say(g, &rest, fine * k, i.dim.fade(left), x, h * 0.7 + low, 0.0); } else { dots(g, &rest, fine * k, i.dim.fade(left), rc(x, h * 0.7 + low - 9.0 * k, w - x, 18.0 * k)); }
        if p.focus && p.cues { g.stamp(&art::stroke("under", (80.0 * k) as i32, (8.0 * k) as i32, i.text), x as i32, (h * 0.83) as i32, 1.0); } return;
    }
    let k = h / if sign { 34.0 } else { 46.0 }; let mut full = s.fill.unwrap_or(mix(s.glow, i.back, 0.35)); if over { full = mix(full, WHITE, if full.brightness() > 0.7 { 0.4 } else { 0.12 }); } if p.down { full = mix(full, BLACK, 0.18); }
    let all = rc(0.8 * k, 0.8 * k, w - 1.6 * k, h - 1.6 * k); let shape = |r: RectF| if sign { look().boxed(r, k) } else { look().button(r, k, right) }; let edge = shape(all);
    if s.strong { g.fill_path(&Brush::solid(full.fade(left)), &edge); } else { if over { g.fill_path(&Brush::solid(i.text.fade(0.08)), &edge); } g.draw_path(&Pen::new(if over { i.text } else { mix(i.line, i.dim, 0.35) }.fade(if p.hover { 0.7 * left } else { left }), 1.1 * k), &edge); }
    if p.focus && (s.strong || p.cues) { g.draw_path(&Pen::new(if s.strong { ink::on(full) } else { i.text }.fade(0.45), k), &shape(inflate(all, -2.8 * k))); }
    let word = if s.strong { ink::on(full) } else { i.text }; let (small, word) = (word.fade(0.62 * left), word.fade(left));
    if sign {
        let (x, y) = (w / 2.0, h / 2.0); let c = if s.sign == Sign::Dot && s.enabled && !s.strong { i.bad } else { word };
        match s.sign { Sign::Play => g.fill_poly(&Brush::solid(c), &[pt(x - 4.5 * k, y - 6.5 * k), pt(x + 7.0 * k, y), pt(x - 4.5 * k, y + 6.5 * k)]), Sign::Dot => g.dot(c, x, y, 5.5 * k), _ => g.slab(c, x - 5.0 * k, y - 5.0 * k, 10.0 * k, 10.0 * k) } return;
    }
    let (name, hot) = match s.text.strip_prefix("Resume ") { Some(r) => ("Resume", r), None => (s.text.as_str(), s.more.as_str()) };
    let (long, more, gap) = (wide(name, 16.5 * k), if hot.is_empty() { 0.0 } else { wide(hot, 11.5 * k) }, 7.0 * k); let beside = long + gap + more < w - look().b().edge * 2.0 * k;
    // A long key stands below the word.
    let x = (w - long - if more > 0.0 && beside { gap + more } else { 0.0 }) / 2.0; let y = h / 2.0 - if more > 0.0 && !beside { 7.0 * k } else { 0.0 }; say(g, name, 16.5 * k, word, x, y, 0.0);
    if more > 0.0 && beside { say(g, hot, 11.5 * k, small, x + long + gap, y + k, 0.0); } else if more > 0.0 { say(g, hot, 11.5 * k, small, w / 2.0, y + 17.0 * k, 0.5); }
}
/// A small button with quiet letters, for something on the side. Always 26 high, times the scale.
pub fn small(g: &Graphics, p: &Part) {
    let (s, i, k) = (p.s, ink(), p.h / 26.0); let e = look().boxed(rc(1.2 * k, 1.2 * k, p.w - 2.4 * k, p.h - 2.4 * k), k); if p.hover && s.enabled { g.fill_path(&Brush::solid(s.glow.fade(0.2)), &e); }
    g.draw_path(&Pen::new(if !s.enabled { i.line } else if p.hover || p.focus { i.text } else { mix(i.line, i.dim, 0.5) }, if p.focus { 1.8 } else { 1.2 } * k), &e); say(g, &s.text, 12.5 * k, if s.enabled { i.text } else { i.dim.fade(0.6) }, p.w / 2.0, p.h / 2.0, 0.5);
}
/// One of the signs at the top right. `kind`: 0 pin, 1 minimize, 2 close, 3 settings, 4 small window, 5 large window. Always 32 high, times the scale.
pub fn bar(g: &Graphics, p: &Part, kind: i32) {
    let (i, k) = (ink(), p.h / 32.0); let was = g.save(); g.scale(k, k); if p.hover || p.focus { g.slab(if kind == 2 && p.hover { i.bad.fade(0.8) } else { i.text.fade(0.1) }, 0.0, 0.0, p.w / k, 32.0); }
    g.translate(p.w / k / 2.0, 16.0); let c = if kind == 1 || kind == 2 { mix(i.dim, i.text, 0.7) } else if p.s.lit { p.s.glow } else if p.hover { i.text } else { mix(i.dim, i.text, 0.2) }; let pen = Pen::new(c, 1.5);
    match kind {
        1 => g.draw_line(&pen, -6.0, 1.0, 6.0, 1.0), 2 => { g.draw_line(&pen, -6.0, -6.0, 6.0, 6.0); g.draw_line(&pen, 6.0, -6.0, -6.0, 6.0); }
        // Two arrows on one slanted line: to the middle, or away from it.
        4 | 5 => for n in [1.0f32, -1.0] { let (tip, tail, back) = if kind == 4 { (2.0 * n, 7.0 * n, 4.5 * n) } else { (6.5 * n, 2.0 * n, -4.5 * n) }; g.draw_line(&pen, tail, -tail, tip, -tip); g.draw_lines(&pen, &[pt(tip, -tip - back), pt(tip, -tip), pt(tip + back, -tip)]); },
        // Eight teeth. The hole shows what is behind.
        3 => { let at = [-0.27f64, -0.17, 0.17, 0.27]; let edge: Vec<PointF> = (0..32).map(|n| { let a = ((n / 4) as f64 + at[n % 4]) * std::f64::consts::FRAC_PI_4; let r = if matches!(n % 4, 1 | 2) { 8.0 } else { 5.8 }; pt((r * a.cos()) as f32, (r * a.sin()) as f32) }).collect(); let w = Path::new(); w.polygon(&edge).ellipse(rc(-2.7, -2.7, 5.4, 5.4)); g.fill_path(&Brush::solid(c), &w); }
        _ => { g.rotate(if p.s.lit { 0.0 } else { 40.0 }); g.fill_poly(&Brush::solid(c), &[pt(-4.0, -8.0), pt(4.0, -8.0), pt(3.0, -2.0), pt(6.0, 2.0), pt(-6.0, 2.0), pt(-3.0, -2.0)]); g.draw_line(&pen, 0.0, 2.0, 0.0, 9.0); }
    } g.restore(was);
}
/// A box with a mark that is on or off, next to others. A little one belongs to a larger one above it. Always 30 high, times the scale, or 22 when it is little.
pub fn option(g: &Graphics, p: &Part, little: bool) {
    let (s, i, shown) = (p.s, ink(), p.s.shown as f64); if shown <= 0.0 { return; } let k = p.h / if little { 22.0 } else { 30.0 }; let y = p.h / 2.0; let was = g.save(); if shown < 1.0 { g.translate(0.0, (shown as f32 - 1.0) * 10.0 * k); }
    look().mark(g, 6.0 * k, y, if little { 4.6 } else { 5.4 } * k, if s.lit { 1.0 } else { 0.0 }, s.glow, i.dim, shown * if s.quiet { 0.5 } else { 1.0 }); let from = option_from(p.h, little);
    say(g, &s.text, option_size(little) * k, if p.hover { i.text } else if s.lit { if s.quiet { mix(i.dim, i.text, 0.3) } else { i.text } } else { i.dim }.fade(shown), from, y, 0.0); if p.focus && p.cues { g.line(i.text.fade(0.6 * shown), k, from, p.h - 2.0 * k, option_sign(p.h, little, &s.text), p.h - 2.0 * k); } g.restore(was);
}
fn option_size(little: bool) -> f32 { if little { 12.3 } else { 13.2 } }
fn option_from(h: f32, little: bool) -> f32 { if little { 16.0 * h / 22.0 } else { 20.0 * h / 30.0 } }
/// Where the sign "i" begins behind the name.
pub fn option_sign(h: f32, little: bool, text: &str) -> f32 { let k = h / if little { 22.0 } else { 30.0 }; option_from(h, little) + wide(text, option_size(little) * k) + k }
pub fn toggle_sign(h: f32, text: &str) -> f32 { let k = h / 36.0; wide(text, 14.0 * k) + k }
/// What is left in a switch between its name with the sign and the words at the right end. For the tests.
pub fn toggle_room(w: f32, h: f32, text: &str, words: &str) -> f32 { let k = h / 36.0; w - look().b().knob * k - toggle_sign(h, text) - 20.0 * k - if words.is_empty() { 0.0 } else { wide(&ink::calm(words, false), 12.5 * k) + 9.0 * k } }

pub const LAMPS: [&str; 4] = ["Server 2x", "Blessing", "Mandate", "Territory"];
/// One line of small signs: the four boosts, and how long the pill still works. It is always 24 high, times the scale.
pub fn lamps(g: &Graphics, p: &Part, sign: f32) {
    let (s, i, k) = (p.s, ink(), p.h / 24.0); let y = p.h / 2.0; let pill = if s.more.is_empty() { "No Pill".to_string() } else { format!("Pill {}", s.more) }; let words = [LAMPS[0], LAMPS[1], LAMPS[2], LAMPS[3], &pill]; const MARK: f32 = 14.0;
    let gap = (p.w - sign - 3.0 * k - words.iter().enumerate().map(|(n, w)| if n < 4 { MARK * k } else { 0.0 } + wide(w, 12.3 * k)).sum::<f32>()) / 4.0; let mut x = 0.0;
    for (n, w) in words.iter().enumerate() {
        let on = s.lamps.get(n).copied().flatten(); let (lit, miss) = (if n < 4 { on == Some(true) } else { !s.more.is_empty() }, n < 4 && on == Some(false)); let long = wide(w, 12.3 * k); let from = x + if n < 4 { MARK * k } else { 0.0 };
        if n < 4 { look().mark(g, x + 5.0 * k, y, 4.8 * k, if lit { 1.0 } else { 0.0 }, i.good, if miss { i.bad } else { i.dim }, if on.is_none() { 0.6 } else { 1.0 }); } say(g, w, 12.3 * k, if n == 4 && lit { i.gold } else if lit { i.text } else if miss { i.bad } else { i.dim }, from, y, 0.0); if miss { look().missing(g, from, long, y, k); } x = from + long + gap;
    }
}
/// Shows a hotkey. After a click it waits for the new one. `lit`: it waits, `wrong`: another program has the key. Always 36 high, times the scale.
pub fn chip(g: &Graphics, p: &Part) {
    let (s, i, k) = (p.s, ink(), p.h / 36.0); let (waits, taken) = (s.lit, s.wrong); let glow = if waits { i.gold } else if taken { i.warn } else { s.glow };
    field(g, rc(0.0, 2.0 * k, p.w, p.h - 4.0 * k), k, if waits || taken || p.focus { glow } else if p.hover { i.dim } else { mix(i.line, i.dim, 0.2) }, if waits || p.focus { 1.7 } else { 1.1 }, if waits { 0.14 } else if p.hover { 0.05 } else { 0.0 }, if waits { glow } else { i.text });
    // A long name needs the whole chip, and smaller letters.
    let big = if waits { "Press a Key" } else { &s.text }; let n = big.len(); let all = n > 12; say(g, big, if !all { 14.5 } else if n < 20 { 14.0 } else if n < 27 { 12.2 } else { 11.0 } * k, if waits { i.gold } else { i.text }, 11.0 * k, p.h / 2.0, 0.0);
    if !all { say(g, if waits { "Esc" } else if taken { "Taken" } else { "Change" }, 11.5 * k, if taken && !waits { i.warn } else if p.hover || p.focus { i.text } else { i.dim }, p.w - 10.0 * k, p.h / 2.0, 1.0); }
}
/// The marks of GitHub (16 wide) and Discord (24 wide), as they give them out themselves.
pub const GITHUB: &str = "M 8 0 C 3.58 0 0 3.58 0 8 C 0 11.54 2.29 14.53 5.47 15.59 C 5.87 15.66 6.02 15.42 6.02 15.21 C 6.02 15.02 6.01 14.39 6.01 13.72 C 4 14.09 3.48 13.23 3.32 12.78 C 3.23 12.55 2.84 11.84 2.5 11.65 C 2.22 11.5 1.82 11.13 2.49 11.12 C 3.12 11.11 3.57 11.7 3.72 11.94 C 4.44 13.15 5.59 12.81 6.05 12.6 C 6.12 12.08 6.33 11.73 6.56 11.53 C 4.78 11.33 2.92 10.64 2.92 7.58 C 2.92 6.71 3.23 5.99 3.74 5.43 C 3.66 5.23 3.38 4.41 3.82 3.31 C 3.82 3.31 4.49 3.1 6.02 4.13 C 6.66 3.95 7.34 3.86 8.02 3.86 C 8.7 3.86 9.38 3.95 10.02 4.13 C 11.55 3.09 12.22 3.31 12.22 3.31 C 12.66 4.41 12.38 5.23 12.3 5.43 C 12.81 5.99 13.12 6.7 13.12 7.58 C 13.12 10.65 11.25 11.33 9.47 11.53 C 9.76 11.78 10.01 12.26 10.01 13.01 C 10.01 14.08 10 14.94 10 15.21 C 10 15.42 10.15 15.67 10.55 15.59 C 13.71 14.53 16 11.54 16 8 C 16 3.58 12.42 0 8 0 Z";
pub const DISCORD: &str = "M 20.317 4.37 L 15.432 2.855 L 15.353 2.892 C 15.142 3.267 14.909 3.756 14.745 4.141 C 12.9 3.865 11.065 3.865 9.258 4.141 C 9.095 3.748 8.852 3.267 8.641 2.892 L 8.562 2.855 L 3.677 4.37 L 3.645 4.397 C 0.533 9.046 -0.319 13.58 0.099 18.058 L 0.13 18.114 C 2.183 19.622 4.172 20.537 6.123 21.143 L 6.207 21.116 C 6.669 20.485 7.081 19.82 7.433 19.122 L 7.392 19.016 C 6.739 18.768 6.118 18.466 5.52 18.124 L 5.512 17.996 C 5.638 17.902 5.764 17.804 5.884 17.704 L 5.962 17.694 C 9.889 19.487 14.142 19.487 18.023 17.694 L 18.101 17.703 C 18.222 17.802 18.347 17.902 18.474 17.996 L 18.468 18.123 L 16.595 19.015 L 16.554 19.122 C 16.914 19.82 17.326 20.484 17.779 21.115 L 17.863 21.143 C 19.824 20.537 21.813 19.621 23.865 18.114 L 23.897 18.059 C 24.397 12.882 23.059 8.385 20.348 4.398 L 20.317 4.37 Z M 8.02 15.331 C 6.837 15.331 5.863 14.245 5.863 12.912 C 5.863 11.579 6.819 10.493 8.02 10.493 C 9.231 10.493 10.196 11.589 10.177 12.912 C 10.177 14.246 9.221 15.331 8.02 15.331 Z M 15.995 15.331 C 14.812 15.331 13.838 14.245 13.838 12.912 C 13.838 11.579 14.793 10.493 15.995 10.493 C 17.206 10.493 18.171 11.589 18.152 12.912 C 18.152 14.246 17.206 15.331 15.995 15.331 Z";
/// A sign and a word in a box, which leads out of the app. `more`: what just happened, instead of the word. `copies`: a click copies, so a small sign of that stands at the right end, and another word while the mouse is on it. Always 36 high, times the scale.
pub fn mark(g: &Graphics, p: &Part, mark: &str, copies: bool) {
    let (s, i, k) = (p.s, ink(), p.h / 36.0); let (lit, told, done) = (p.hover || p.focus && p.cues, !s.more.is_empty(), s.more == "Copied"); let c = if !told { s.glow } else if done { i.good } else { i.warn };
    field(g, rc(0.0, k, p.w, p.h - 2.0 * k), k, if lit || told { c } else { mix(i.line, i.dim, 0.2) }, if p.focus && lit { 1.7 } else { 1.1 }, if lit || told { 0.13 } else { 0.0 }, c);
    let sign = Path::shape(mark); let o = sign.bounds(); let side = 18.0 * k; let z = (side / o.Width).min(side / o.Height); sign.transform([z, 0.0, 0.0, z, 12.0 * k + side / 2.0 - (o.X + o.Width / 2.0) * z, 9.0 * k + side / 2.0 - (o.Y + o.Height / 2.0) * z]); g.fill_path(&Brush::solid(if told { c } else if lit { i.text } else { s.glow }), &sign);
    say(g, if told { &s.more } else if lit && copies { "Add me on Discord" } else { &s.text }, 12.2 * k, if told { c } else { i.text }, 38.0 * k, p.h / 2.0, 0.0); if !copies || !lit && !told || told && !done { return; }
    let (x, y) = (p.w - 25.0 * k, p.h / 2.0); let l = Pen::new(if done { c } else { i.text }, if done { 2.0 } else { 1.4 } * k).round(); if done { g.draw_lines(&l, &[pt(x, y), pt(x + 4.0 * k, y + 4.0 * k), pt(x + 12.0 * k, y - 5.0 * k)]); return; }
    g.draw_lines(&l, &[pt(x + 2.5 * k, y + 3.0 * k), pt(x, y + 3.0 * k), pt(x, y - 6.0 * k), pt(x + 8.0 * k, y - 6.0 * k), pt(x + 8.0 * k, y - 3.5 * k)]); g.draw_rect(&l, rc(x + 3.0 * k, y - 3.0 * k, 8.0 * k, 9.0 * k));
}
/// How wide the name of a page is with its number.
pub fn tab_wide(text: &str, number: i32, k: f32) -> f32 { let size = look().b().tab_size * k; if number > 0 { wide(&format!("{text} {number}"), size) } else { wide(text, size) } }
/// The name of a page. The open page is underlined. Always 30 high, times the scale.
pub fn tab(g: &Graphics, p: &Part) {
    let (s, i, k) = (p.s, ink(), p.h / 30.0); let size = look().b().tab_size * k; let long = tab_wide(&s.text, s.number, k); let x = (p.w - long) / 2.0; let c = if s.wrong { i.warn } else if s.lit || p.hover || p.focus { i.text } else { i.dim };
    say(g, &s.text, size, c, x, 13.0 * k, 0.0); if s.number > 0 { say(g, &s.number.to_string(), size, if s.wrong { c } else { i.dim }, x + long, 13.0 * k, 1.0); }
    if s.lit || p.focus && p.cues { look().under(g, x, long, 23.0 * k, k, if !s.lit { i.dim } else if s.wrong { i.warn } else { s.glow }, false); }
}
/// One of the large names at the top. What the mode does shows beside its name: a small light, which is red and beats when it needs a look.
pub fn mode(g: &Graphics, p: &Part, mode: usize) { let (s, l) = (p.s, look()); let lamp = if s.state == 2 { if s.bright { ink().bad } else { mix(ink().bad, ink().back, 0.65) } } else { s.glow }; l.mode(g, mode, &s.text, p.w, p.h / l.b().mode_high, s.lit, p.hover || p.focus, s.state, s.glow, lamp); }
/// An on and off switch with its name and a few words at the right end. `shown`: where the knob is. `quiet`: its name stands on the window, so here it only says "on" or "off". Always 36 high, times the scale.
pub fn toggle(g: &Graphics, p: &Part) {
    let (s, i, k) = (p.s, ink(), p.h / 36.0); let (y, knob) = (p.h / 2.0, look().b().knob * k); look().switch(g, p.w - k, y, k, s.shown as f64, s.glow, p.hover || p.focus, if s.enabled { 1.0 } else { 0.5 });
    if s.quiet { say(g, if s.lit { "on" } else { "off" }, 12.5 * k, i.dim, p.w - knob - 8.0 * k, y, 1.0); } else { say(g, &s.text, 14.0 * k, if s.lit || p.hover { i.text } else { mix(i.dim, i.text, 0.35) }, 0.0, y, 0.0); }
    say(g, &ink::calm(&s.more, false), 12.5 * k, i.dim, p.w - knob - 9.0 * k, y, 1.0); if p.focus && p.cues { g.line(i.text.fade(0.5), k, 0.0, p.h - 3.0 * k, p.w, p.h - 3.0 * k); }
}
/// Where the line of a slider begins and how long it is. `bare`: its number stands on the window, so the line is as long as the slider.
pub fn slider_line(w: f32, h: f32, bare: bool) -> (f32, f32) { let k = h / 36.0; (9.0 * k, w - if bare { 18.0 } else { 76.0 } * k) }
/// Chooses a number. Always 36 high, times the scale.
pub fn slider(g: &Graphics, p: &Part, least: i32, most: i32, bare: bool) {
    let (s, i, k, y) = (p.s, ink(), p.h / 36.0, p.h / 2.0); let (from, long) = slider_line(p.w, p.h, bare); let x = from + long * (s.number - least) as f32 / (most - least) as f32; look().slide(g, k, from + long + 8.0 * k, x, y, k, if s.enabled { s.glow } else { i.dim }, s.enabled, p.focus);
    if !bare { say(g, &s.text, 13.5 * k, if s.enabled { i.text } else { i.dim }, p.w - k, y, 1.0); }
}
/// The chosen macro. The two arrows go to the next one, and a click on the name shows all of them. `wrong`: there is none. `strong`: there is more than one, so the arrows are there. `part`: what is below the mouse, -1 and 1 the arrows. Always 36 high, times the scale.
pub fn picker(g: &Graphics, p: &Part, part: i32) {
    let (s, i, k, y) = (p.s, ink(), p.h / 36.0, p.h / 2.0); let on = p.hover && s.enabled; field(g, rc(0.0, 0.0, p.w, p.h), k, if p.focus { s.glow } else if on { i.dim } else { mix(i.line, i.dim, 0.2) }, if p.focus { 1.7 } else { 1.1 }, if on { 0.04 } else { 0.0 }, i.text);
    if s.strong { for way in [-1, 1] { let (w, x) = (way as f32 * 2.5 * k, if way < 0 { 17.0 * k } else { p.w - 17.0 * k }); g.draw_lines(&Pen::new(if !s.enabled { i.line } else if on && part == way { i.text } else { i.dim }, 1.6 * k).round(), &[pt(x - w, y - 5.5 * k), pt(x + w, y), pt(x - w, y + 5.5 * k)]); } }
    // In the middle, or from the left with dots at its end when it is too long.
    let left = if s.strong { 36.0 } else { 14.0 } * k; let room = p.w - 2.0 * left; let c = if s.wrong { i.dim } else { i.text }; if wide(&s.text, 15.0 * k) <= room { say(g, &s.text, 15.0 * k, c, p.w / 2.0, y, 0.5); } else { dots(g, &s.text, 15.0 * k, c, rc(left, y - 12.0 * k, room, 24.0 * k)); }
}
/// So many macros are seen at once.
pub const ROWS: usize = 4;
/// All saved macros. `first`: the first one that is seen. `under`: the one below the mouse. `s.text`: the name of the chosen one. Always 104 high, times the scale.
pub fn shelf(g: &Graphics, p: &Part, items: &[MacroInfo], first: usize, under: Option<usize>) {
    let (s, i, k) = (p.s, ink(), p.h / 104.0); let (high, bar) = (p.h / ROWS as f32, items.len() > ROWS); let wide = p.w - if bar { 10.0 * k } else { 0.0 };
    if items.is_empty() { say_top(g, "No macros yet.", 16.0 * k, i.text, p.w / 2.0, 26.0 * k, 0.5); say_top(g, "Press Record, then play in Roblox.", 13.0 * k, i.dim, p.w / 2.0, 54.0 * k, 0.5); return; }
    for (n, m) in items.iter().enumerate().skip(first).take(ROWS) {
        let on = m.name == s.text; let (y, c) = ((n - first) as f32 * high, if on || under == Some(n) { i.text } else { mix(i.dim, i.text, 0.25) }); let r = rc(0.0, y + 0.5 * k, wide, high - k);
        if on { look().chosen(g, r, k, s.glow); } else if under == Some(n) && s.enabled { g.fill_rect(&Brush::solid(s.glow.fade(0.06)), r); } if on && p.focus { g.draw_rect(&Pen::new(i.text.fade(0.35), k), rc(0.5 * k, y + k, wide - k, high - 2.0 * k)); }
        let mid = y + high / 2.0; say(g, &span(m.milliseconds as f64), 12.5 * k, if on { i.text } else { i.dim }, wide - 11.0 * k, mid, 1.0); dots(g, &m.name, 13.6 * k, c, rc(14.0 * k, mid - 11.0 * k, p.w - 134.0 * k, 22.0 * k));
    }
    if bar { let large = (12.0 * k).max(p.h * ROWS as f32 / items.len() as f32); g.slab(if p.focus { s.glow } else { i.line }, p.w - 3.0 * k, (p.h - large) * first as f32 / (items.len() - ROWS) as f32, 3.0 * k, large); }
}
/// Which theme lies at this place of the line, and where the first one has its middle.
pub fn theme_at(w: f32, h: f32, x: f32) -> Option<usize> { let k = h / 36.0; let n = ((x / k - theme_first(w, h) + STEP / 2.0) / STEP).floor(); (n >= 0.0 && n < THEMES.len() as f32).then_some(n as usize) }
const STEP: f32 = 31.0; fn theme_first(w: f32, h: f32) -> f32 { w / (h / 36.0) - 15.0 - STEP * (THEMES.len() - 1) as f32 }
/// Chooses the theme: a small picture for each, and the name of the one that is chosen or below the mouse. Always 36 high, times the scale.
pub fn themes(g: &Graphics, p: &Part, under: Option<usize>) {
    let (k, y, chosen, first) = (p.h / 36.0, p.h / 2.0, p.s.number as usize, theme_first(p.w, p.h)); for n in 0..THEMES.len() { let x = (first + STEP * n as f32) * k; looks()[n].sample(g, x, y, if under == Some(n) { 10.5 } else { 9.5 } * k); if n == chosen { g.ring(ink().text.fade(if p.focus { 1.0 } else { 0.7 }), 1.3 * k, x, y, 14.0 * k); } }
    say(g, THEMES[under.unwrap_or(chosen)], 13.4 * k, if under.is_some_and(|u| u != chosen) { ink().dim } else { ink().text }, (first - 19.0) * k, y, 1.0);
}
const DAY_FROM: f32 = 212.0; const DAY_STEP: f32 = 27.0;
/// Which of the seven days lies at this place.
pub fn day_at(h: f32, x: f32, many: usize) -> Option<usize> { let n = ((x / (h / 92.0) - DAY_FROM) / DAY_STEP).floor(); (n >= 0.0 && n < many as f32).then_some(n as usize) }
/// The totals: four numbers of one day on the left, and a bar for each of the last seven days on the right. The day below the mouse is the one that is shown, otherwise today. Always 92 high, times the scale.
pub fn days(g: &Graphics, p: &Part, days: &[Day], under: Option<usize>) {
    const WIDE: f32 = 14.0; const MOST: f32 = 66.0; let i = ink(); let Some(at) = under.filter(|u| *u < days.len()).or(days.len().checked_sub(1)) else { return; }; let day = &days[at]; let was = g.save(); let k = p.h / 92.0; g.scale(k, k);
    for (n, f) in week::facts(day).iter().enumerate() { let (x, y) = (if n % 2 == 0 { 0.0 } else { 104.0 }, if n < 2 { 0.0 } else { 47.0 }); let c = if f == "–" { i.dim } else if n == 1 { if week::physical(day) { i.physique } else { i.qi } } else { i.text }; say_top(g, week::NAMES[n], 12.0, i.dim, x, y - 1.0, 0.0); say_top(g, f, 19.0, c, x, y + 13.0, 0.0); }
    // The longest day fills the height, but a few minutes are not a full bar.
    let most = days.iter().map(|d| d.qi_seconds + d.physique_seconds).fold(3600.0, f64::max);
    for (n, d) in days.iter().enumerate() {
        let (x, mut low, lit) = (DAY_FROM + DAY_STEP * n as f32 + (DAY_STEP - 1.0 - WIDE) / 2.0, MOST, n == at); g.slab(i.line, x, MOST - 2.0, WIDE, 2.0);
        for (c, s) in [(i.physique, d.physique_seconds), (i.qi, d.qi_seconds)] { let h = ((MOST - 2.0) as f64 * s / most) as f32; if h >= 0.5 { g.slab(c.fade(if lit { 1.0 } else { 0.5 }), x, low - h, WIDE, h); low -= h; } } say_top(g, &week::name(d.date)[..2], 11.5, if lit { i.text } else { i.dim }, x + WIDE / 2.0, MOST + 7.0, 0.5);
    } g.restore(was);
}
/// The tips of one page, one below the other, moved up by `at`. Tells where they end. `draw`: otherwise they are only measured.
pub fn guide(g: Option<&Graphics>, w: f32, k: f32, all: &[Tip], glow: Color, at: f32) -> f32 {
    let (i, room, mut y, mut fix) = (ink(), w - 10.0 * k, -at, None); let put = |s: &str, size: f32, c: Color, mid: f32| if let Some(g) = g { say(g, s, size * k, c, 0.0, mid, 0.0); };
    for t in all {
        if fix != Some(t.fix) { if fix.is_some() { y += 6.0 * k; } fix = Some(t.fix); put(if t.fix { tips::MEND } else { tips::USE }, 12.5, if t.fix { i.dim } else { glow }, y + 10.0 * k); y += 26.0 * k; }
        for row in ink::cut(t.head, &ink::font(14.0 * k, false), room) { put(&row, 14.0, i.text, y + 10.0 * k); y += 20.0 * k; } for row in ink::cut(t.text, &ink::font(12.8 * k, false), room) { put(&row, 12.8, mix(i.dim, i.text, 0.25), y + 8.0 * k); y += 16.5 * k; } y += 11.0 * k;
    } y + at
}
/// A small "i" beside a function. Its bubble explains the function. It shows what is below it.
pub fn info(g: &Graphics, x: f32, y: f32, k: f32, over: bool) { let c = if over { ink().text } else { ink().dim.fade(0.8) }; if over { g.dot(ink().text.fade(0.16), x, y, 5.6 * k); } g.ring(c, k, x, y, 5.6 * k); g.dot(c, x, y - 2.75 * k, 0.95 * k); g.slab(c, x - 0.7 * k, y - 0.8 * k, 1.4 * k, 4.2 * k); }
/// The color of the button while an alert is out, and of the name of the maker.
pub const ALARM: Color = rgb(184, 44, 34); pub const MAKER: Color = rgb(139, 148, 236);
pub fn accent(mode: usize) -> Color { own(mode) }
