//! A theme: its colors, its letters, where everything stands, and how it is drawn. All places are for a scale of 100 %, in a window of 440 by 738.
//! Whatever a theme does not say looks as it is written here: thin lines, round marks, full rectangles.
use super::{gfx::*, ink::{self, ink, Ink}};
use crate::window::{color::{hex, mix, Color, WHITE}, scene::{Act, Scene}};
use std::{cell::RefCell, rc::Rc};
mod blade;
mod brush;
mod incense;
mod lilies;
mod moon;
mod talisman;

pub fn all() -> [&'static dyn Look; 6] { fn keep<T: Look + 'static>(l: T) -> &'static dyn Look { Box::leak(Box::new(l)) } [keep(moon::Moon::new()), keep(brush::Brushed::new()), keep(blade::Blade::new()), keep(incense::Incense::new()), keep(talisman::Talisman::new()), keep(lilies::Lilies::new())] }

/// Where one of the three facts stands: its name and its value, and the part that is drawn anew when it changes. `side`: 0 begins there, 1 ends there.
#[derive(Clone, Copy)] pub struct Spot { pub area: RectF, pub name: (f32, f32), pub value: (f32, f32), pub name_side: f32, pub value_side: f32, pub name_size: f32, pub value_size: f32, /** The value follows its name in the same line. */ pub behind: bool }
impl Spot {
    const PLAIN: Spot = Spot { area: rc(0.0, 0.0, 0.0, 0.0), name: (0.0, 0.0), value: (0.0, 0.0), name_side: 0.0, value_side: 0.0, name_size: 12.2, value_size: 19.5, behind: false };
    /// The value below its name.
    pub fn below(x: f32, y: f32, side: f32, wide: f32) -> Spot { Spot { name: (x, y), value: (x, y + 22.0), name_side: side, value_side: side, area: rc(x - wide * side - 1.0, y - 12.0, wide + 2.0, 50.0), ..Self::PLAIN } }
    /// Name at the left, value at the right.
    pub fn row(x: f32, right: f32, y: f32) -> Spot { Spot { name: (x, y), value: (right, y), value_side: 1.0, value_size: 18.0, name_size: 13.4, area: rc(x - 1.0, y - 14.0, right - x + 2.0, 28.0), ..Self::PLAIN } }
}
type Words = [Option<(String, Rc<Pic>)>; 2];
pub struct Base {
    pub name: &'static str,
    /// The fonts, as files in assets/theme: the usual one, and one for a few large words. The factors make each font as large as the others look.
    pub small: &'static str, pub large: &'static str, pub size: f32, pub large_size: f32,
    /// Words with numbers in them, such as "+12.6Sx", are written with the usual font, because the large one is hard to read there.
    pub plain_numbers: bool,
    /// The name of the app.
    pub title: &'static str, pub title_x: f32, pub title_size: f32, pub title_gap: f32,
    /// The names of the modes. `mode_side`: 0 the name begins at the left edge of its place, .5 it is in the middle, 1 it ends at the right edge. `mode_high`: how high a mode is at 100 %, which gives its scale.
    pub modes: [RectF; 3], pub mode_side: [f32; 3], pub mode_size: f32, pub mode_high: f32,
    /// What moves. It is drawn anew for each picture, so it is not larger than it has to be.
    pub stage: RectF,
    /// The large word and the small ones below it. `word_size`: at most so large.
    pub words: RectF, pub word_side: f32, pub word_size: f32,
    /// One or two sentences.
    pub note: RectF, pub note_side: f32, pub note_size: f32, pub facts: [Spot; 3],
    /// The names of the pages: their middle, and the room between them, or 0 when they reach from edge to edge.
    pub tabs: f32, pub tab_gap: f32, pub tab_size: f32,
    /// Where the pages begin. They are 396 wide and 150 high, from x 22.
    pub page: f32, pub start: RectF, pub second: RectF,
    /// How round the corners are, how much of a large button stays free at each side of its words, and how wide a switch is.
    pub corner: f32, pub edge: f32, pub knob: f32, said: RefCell<Words>,
}
impl Base {
    pub fn new(name: &'static str) -> Base {
        Base { name, small: "font-moon.ttf", large: "font-moon.ttf", size: 1.0, large_size: 1.0, plain_numbers: false, title: "DAO PROTECTOR", title_x: 22.0, title_size: 12.0, title_gap: 3.0, modes: [rc(22.0, 46.0, 120.0, 40.0), rc(160.0, 46.0, 120.0, 40.0), rc(298.0, 46.0, 120.0, 40.0)], mode_side: [0.0, 0.5, 1.0], mode_size: 14.6, mode_high: 40.0,
            stage: rc(0.0, 88.0, 440.0, 272.0), words: rc(113.0, 162.0, 214.0, 100.0), word_side: 0.5, word_size: 42.0, note: rc(22.0, 363.0, 396.0, 46.0), note_side: 0.5, note_size: 15.5, facts: [Spot::below(22.0, 424.0, 0.0, 130.0), Spot::below(220.0, 424.0, 0.5, 130.0), Spot::below(418.0, 424.0, 1.0, 130.0)], tabs: 493.0, tab_gap: 0.0, tab_size: 13.7, page: 512.0, start: rc(22.0, 668.0, 190.0, 46.0), second: rc(228.0, 668.0, 190.0, 46.0), corner: 3.0, edge: 9.0, knob: 38.0, said: RefCell::default() }
    }
    pub fn forget(&self) { self.said.take(); }
    /// Macro stands at the right edge, or right after Cultivation where the names stand close together or one below the other.
    pub fn mode_at(&self, mode: usize) -> RectF { self.modes[if mode == 2 && (self.mode_side[2] != 1.0 || self.modes[0].X == self.modes[2].X) { 1 } else { mode }] }
    /// The words as a picture as large as `words`. `n`: 0, or 1 for words that are there in two ways at once.
    pub fn said(&self, s: &Scene, n: usize, big: Color, small: Color, room: f32) -> Rc<Pic> {
        let (one, mut two, mut three) = (ink::calm(&s.big, true), ink::calm(&s.small, false), ink::calm(&s.third, false)); if !two.is_empty() && !three.is_empty() && s.mode == 0 { two += &format!(", {three}"); three.clear(); }
        let key = format!("{one}|{two}|{three}|{room}|{:x}|{:x}|{}", big.0, small.0, s.k); if let Some((k, p)) = &self.said.borrow()[n] { if *k == key { return p.clone(); } }
        let b = Rc::new(Pic::new((self.words.Width * s.k).ceil() as i32, (self.words.Height * s.k).ceil() as i32)); { let g = b.graphics(); g.smooth().scale(s.k, s.k); self.write(&g, &one, &two, &three, big, small, room); g.flush(); } self.said.borrow_mut()[n] = Some((key, b.clone())); b
    }
    #[allow(clippy::too_many_arguments)] fn write(&self, g: &Graphics, one: &str, two: &str, three: &str, big: Color, small: Color, room: f32) {
        let heavy = !self.plain_numbers || !one.chars().any(|c| c.is_ascii_digit()); let (mut size, mid, x) = (self.word_size, self.words.Height / 2.0, self.words.Width * self.word_side + if self.word_side == 0.0 { 1.0 } else { 0.0 });
        while size > 13.0 && ink::font(size, heavy).wide(one) > room { size -= 1.0; }
        let (up, low) = (if two.is_empty() { 0.0 } else if !three.is_empty() { 17.0 } else { 12.0 }, if one.contains(['g', 'j', 'p', 'q', 'y', 'Q']) { size * 0.12 } else { 0.0 });
        ink::say_with(g, one, &ink::font(size, heavy), big, x, mid - up, self.word_side); ink::say(g, two, 13.8, small, x, mid - up + size * 0.36 + low + 16.0, self.word_side); ink::say(g, three, 12.6, small, x, mid - up + size * 0.36 + low + 35.0, self.word_side);
    }
}
/// The places of a scene in real points, for what is kept.
pub fn px(n: f32, s: &Scene) -> i32 { round(n * s.k) }

pub trait Look {
    fn b(&self) -> &Base;
    // ---- Colors
    fn colors(&self) -> Ink;
    /// The color of cultivation, for Qi or for Physique.
    fn cult(&self, cold: bool) -> Color;
    /// The color of a full button of this mode.
    fn deep(&self, mode: usize) -> Color;
    /// The button that ends a recording, and a full button while nothing goes on.
    fn tape(&self) -> Color { self.deep(0) }
    fn rest(&self) -> Color { hex(0x6b6058) }
    // ---- The scene
    /// All that `ground` depends on. When it changes, the whole window fades over to the new one.
    fn sky(&self, s: &Scene) -> String;
    /// What does not move, for the whole window. `g` is in places of 100 %. The color of the back is there already. It is drawn once and kept, so it may be slow.
    fn ground(&self, g: &Graphics, s: &Scene);
    /// The same for the page of the settings, where names stand from y 90 to 640.
    fn setup(&self, _g: &Graphics, _s: &Scene) {}
    /// What moves, on the ground inside of the stage. This is drawn many times a second, so it has to be quick: `c.put` for pictures costs nearly nothing, large shapes with soft edges cost much.
    fn moves(&self, c: &Canvas, s: &Scene);
    /// So many milliseconds until the next picture, or 0 when nothing moves and a change of the scene is enough.
    fn pace(&self, s: &Scene) -> i32 { if s.act == Act::Seek || s.flash > 0.0 { 33 } else if matches!(s.act, Act::Play | Act::Tape) { 50 } else { 0 } }
    /// The words, after `moves`. They are kept as a picture as long as they stay the same.
    fn say(&self, c: &Canvas, s: &Scene);
    /// The picture of the small window, in 48 by 48.
    fn tiny(&self, c: &Canvas, s: &Scene);
    /// The ground of the small window, 340 by 56. A thin edge comes around it.
    fn bar(&self, _g: &Graphics, _s: &Scene) {}
    /// The sample in the settings, in a circle with this middle and radius.
    fn sample(&self, g: &Graphics, x: f32, y: f32, r: f32);
    /// What it keeps for one size of the window.
    fn forget(&self) {}
    // ---- The parts. `k` is the scale here, because each part has its own places.
    fn boxed(&self, r: RectF, k: f32) -> Path { let c = self.b().corner; if c <= 0.0 { let p = Path::new(); p.rectangle(r); p } else { Path::rounded(r, (c * k).min(r.Width.min(r.Height) / 2.0)) } }
    /// The shape of a large button. `right`: it is the second one.
    fn button(&self, r: RectF, k: f32, _right: bool) -> Path { self.boxed(r, k) }
    /// A mark that is on or off, or in between while it changes. `on`: 0 to 1. `seen`: how strong all of it is.
    #[allow(clippy::too_many_arguments)] fn mark(&self, g: &Graphics, x: f32, y: f32, r: f32, on: f64, c: Color, off: Color, seen: f64) { if on < 1.0 { g.ring(off.fade(seen * (1.0 - on)), r * 0.26, x, y, r * 0.8); } if on > 0.0 { g.dot(c.fade(seen * on), x, y, r * (0.6 + 0.4 * on as f32)); } }
    /// A switch that ends at `right`. `at`: 0 off, 1 on.
    #[allow(clippy::too_many_arguments)] fn switch(&self, g: &Graphics, right: f32, y: f32, k: f32, at: f64, c: Color, lit: bool, seen: f64) {
        let i = ink(); let (w, h, d) = (34.0 * k, 18.0 * k, 12.0 * k); let x = right - w + 3.0 * k + at as f32 * (w - d - 6.0 * k); let p = Path::rounded(rc(right - w, y - h / 2.0, w, h), h / 2.0);
        g.fill_path(&Brush::solid(mix(mix(i.back, i.line, 0.6), c, at * 0.9 * seen)), &p); if at < 1.0 || lit { g.draw_path(&Pen::new(if lit { i.dim } else { mix(i.line, i.dim, 0.3) }, k), &p); } g.dot(mix(i.dim, ink::on(c), at).fade(seen), x + d / 2.0, y, d / 2.0);
    }
    /// The line of a slider: from `x0` to `x1`, and the knob at `x`.
    #[allow(clippy::too_many_arguments)] fn slide(&self, g: &Graphics, x0: f32, x1: f32, x: f32, y: f32, k: f32, c: Color, on: bool, focus: bool) { g.line(ink().line, 2.0 * k, x0, y, x1, y); g.line(if on { c } else { ink().dim }, 2.0 * k, x0, y, x, y); self.handle(g, x, y, k, c, on, focus); }
    #[allow(clippy::too_many_arguments)] fn handle(&self, g: &Graphics, x: f32, y: f32, k: f32, c: Color, on: bool, focus: bool) { if focus { g.dot(c.fade(0.35), x, y, 11.0 * k); } g.dot(if on { ink().text } else { ink().dim }, x, y, 6.5 * k); }
    /// What shows below the open page or mode. `x`, `wide`: the name. `y`: just below its letters. `mode`: it is one of the modes.
    #[allow(clippy::too_many_arguments)] fn under(&self, g: &Graphics, x: f32, wide: f32, y: f32, k: f32, c: Color, mode: bool) { g.slab(c, x, y, wide, if mode { 2.0 } else { 1.6 } * k); }
    /// The name of a mode. `state`: 0 nothing runs there, 1 it runs, 2 it needs a look. `lamp`: the color of that.
    #[allow(clippy::too_many_arguments)] fn mode(&self, g: &Graphics, mode: usize, name: &str, wide: f32, k: f32, lit: bool, over: bool, state: i32, own: Color, lamp: Color) {
        let b = self.b(); let size = b.mode_size * k; let long = ink::wide(name, size); let x = (wide - long) * b.mode_side[mode]; ink::say(g, name, size, if lit || over { ink().text } else { ink().dim }, x, 17.0 * k, 0.0);
        if lit { self.under(g, x, long, 29.0 * k, k, own, true); } if state > 0 { light(g, if b.mode_side[mode] == 1.0 { x - 9.0 * k } else { x + long + 9.0 * k }, 17.5 * k, k, lamp); }
    }
    /// The ground of a field.
    #[allow(clippy::too_many_arguments)] fn field(&self, g: &Graphics, r: RectF, k: f32, line: Color, thick: f32, fill: f64, with: Color) { let p = self.boxed(r, k); g.fill_path(&Brush::solid(ink().text.fade(0.035)), &p); if fill > 0.0 { g.fill_path(&Brush::solid(with.fade(fill)), &p); } g.draw_path(&Pen::new(line, thick * k), &p); }
    /// The chosen row of a list.
    fn chosen(&self, g: &Graphics, r: RectF, k: f32, c: Color) { g.slab(ink().text.fade(0.12), r.X, r.Y, r.Width, r.Height); g.slab(c, r.X, r.Y, 2.0 * k, r.Height); }
    /// A boost that is missing, at its name.
    fn missing(&self, _g: &Graphics, _x: f32, _wide: f32, _y: f32, _k: f32) {}
}
pub fn light(g: &Graphics, x: f32, y: f32, k: f32, c: Color) { g.dot(c.fade(0.25), x, y, 5.0 * k); g.dot(c, x, y, 2.6 * k); }
/// The large word in the color of the scene, or whiter than the other text.
pub fn usual(s: &Scene) -> (Color, Color) { let i = ink(); (if s.color == i.text { mix(i.text, WHITE, 0.4) } else { s.color }, if s.alarm { i.bad } else { mix(i.text, i.dim, 0.35) }) }
