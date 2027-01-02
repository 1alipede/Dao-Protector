//! Talisman: a paper charm hangs at the left. It is whole right after a gain, and it burns upward until the alert goes out. Yellow paper is Physique, blue paper is Qi. The macros have white ones: one for each round.
use super::*;
use crate::{picture::Rect, win::art, window::{color::rgb, dice::Dice}};
use std::{cell::Cell, collections::HashMap, f64::consts::PI};

/// The picture of the wide paper stands at `LEFT`, 0. `WHOLE` and `LEAST`: where its edge burns right after a gain, and when the alert goes out.
const LEFT: f32 = 14.0; const WIDE: f32 = 134.0; const HIGH: f32 = 436.0; const MID: f32 = 81.0; const WHOLE: f32 = 392.0; const LEAST: f32 = 60.0;
const NIGHT: Color = rgb(12, 15, 23); const ASH: Color = rgb(98, 93, 92);
/// The colors of a burning edge: its glow, its line, and the heart of that line, and how wide they are.
struct Fire { glow: Color, line: Color, heart: Color, glow_wide: f64, glow_strong: f64, line_wide: f64, heart_wide: f64 }
const fn fire(glow: u32, line: u32, heart: u32, glow_wide: f64, glow_strong: f64, line_wide: f64, heart_wide: f64) -> Fire { Fire { glow: Color(0xff000000 | glow), line: Color(0xff000000 | line), heart: Color(0xff000000 | heart), glow_wide, glow_strong, line_wide, heart_wide } }
static FIRES: [Fire; 4] = [fire(0xff7a24, 0xff9a3c, 0xffe6b0, 9.0, 0.9, 2.4, 0.9), fire(0x3f86ff, 0x86b8ff, 0xf2f8ff, 9.0, 0.9, 2.4, 0.9), fire(0xe0401c, 0xff6a35, 0xffa070, 8.0, 0.85, 1.8, 0.4), fire(0, 0x7a6a5c, 0, 0.0, 0.0, 1.1, 0.0)];
const ORANGE: usize = 0; const BLUE: usize = 1; const EMBER: usize = 2; const COLD: usize = 3;
/// `open`: the mode that was seen last. A button that rests has its color.
pub struct Talisman { b: Base, open: Cell<usize>, charms: RefCell<HashMap<String, Rc<Charm>>>, script: RefCell<Script>, line: std::cell::OnceCell<Vec<(PointF, f64)>> }
/// What is written while it records, and the paper of the minute before.
#[derive(Default)] struct Script { written: Option<Pic>, before: Option<Pic>, minute: i64, to: f64, k: f32 }

fn frac(n: f64) -> f64 { n - n.floor() }
fn height(level: f64) -> f32 { (LEAST as f64 + (WHOLE - LEAST) as f64 * level.clamp(0.0, 1.0)) as f32 }
fn at(c: &Canvas, b: &Pic, x: f32, y: f32, strong: f64) { c.put(b, c.p(x), c.p(y), strong); }
fn script(paper: &str) -> Color { hex(match paper { "yellow" => 0xb3261a, "blue" => 0xdce6f2, _ => 0x1d1a18 }) }
fn tinted(name: &str, w: i32, h: i32, c: Color) -> Rc<Pic> { art::tinted(&format!("talisman-{name}.png"), w, h, c) }
fn shade(g: &Graphics, shade: f64, w: i32, h: i32) { if shade > 0.0 { g.slab(NIGHT.fade(shade), 0.0, 0.0, w as f32, h as f32); g.flush(); } }
/// The name of the app in two lines, because the signs begin right beside it.
fn title(g: &Graphics) { ink::say(g, "Dao", 12.6, ink().text, 168.0, 15.0, 0.0); ink::say(g, "Protector", 12.6, ink().text, 168.0, 30.0, 0.0); }
fn pile(g: &Graphics) {
    let mut r = Dice::new(31); for n in 0..74 {
        // Higher in the middle.
        let side = r.part() + r.part() - 1.0; let x = (MID as f64 + side * 50.0) as f32; let y = (470.0 - r.part() * 17.0 * (1.0 - side.abs())) as f32; let z = 1.6 + 2.0 * r.part() as f32; let c = if n % 13 == 0 { rgb(230, 110, 50) } else { mix(ASH, NIGHT, 0.1 + 0.5 * r.part()) }; g.fill_poly(&Brush::solid(c), &flake(x, y, z, n % 3));
    }
}
fn flake(x: f32, y: f32, z: f32, kind: usize) -> [PointF; 4] {
    match kind { 0 => [pt(x, y), pt(x + z * 1.6, y - z * 0.7), pt(x + z * 2.3, y + z * 0.3), pt(x + z * 0.6, y + z * 0.9)], 1 => [pt(x, y - z * 0.5), pt(x + z, y - z * 0.8), pt(x + z * 1.5, y + z * 0.4), pt(x + z * 0.3, y + z * 0.6)], _ => [pt(x, y), pt(x + z * 0.9, y - z), pt(x + z * 1.7, y - z * 0.1), pt(x + z * 0.8, y + z * 0.7)] }
}
/// When the fire comes to this point of a paper: at its height, but never in a straight line, and always a little different on its way up.
fn way(x: f64, y: f64, wide: f64, from: f64) -> f64 {
    let t = (x - from) / wide; let (less, fine) = ((wide / 118.0).powf(0.7), (wide / 118.0).powf(0.4)); let edge = -9.0 * (t * 8.3 + 0.5 + y * 0.011).sin().abs().powf(0.7) + 9.0 * (t * 3.4 + 0.3 + y * 0.006).sin() + 14.0 * t * (y * 0.013).sin() + 3.2 * (t * 21.0 + y * 0.03).sin();
    y - less * edge - fine * (3.4 * (noise(x / 3.4, y / 8.0) - 0.5) + 1.6 * (noise(x / 1.5, y / 3.0) - 0.5))
}
/// A soft light. It ends before the edge of what is drawn anew.
#[allow(clippy::too_many_arguments)] fn glow(c: &Canvas, s: &Scene, own: Color, x: f32, y: f32, rx: f32, ry: f32, strong: f64) { let (w, h) = (px(2.0 * rx, s), px(2.0 * ry, s)); if strong <= 0.0 { return; } let b = art::kept(&format!("glow{:x} {w}x{h}", own.0), || Pic::halo(w, h, own.fade(0.62), &[0.0, 0.07, 0.24, 0.5, 0.79, 1.0])); c.put(&b, c.p(x) - w / 2, c.p(y) - h / 2, strong); }
fn piece(s: &Scene, kind: usize, c: Color, large: usize) -> Rc<Pic> { art::made(&format!("piece{kind}{:x}{large}", c.0), px(8.0, s), px(8.0, s), |g| { g.scale(s.k, s.k); g.fill_poly(&Brush::solid(c), &flake(1.6, 3.6, 0.9 + 0.55 * large as f32, kind)); }) }
/// Small burning pieces that come off the edge and go out while they fall. `most`: how far.
#[allow(clippy::too_many_arguments)] fn embers(c: &Canvas, s: &Scene, f: usize, many: usize, y: f32, x0: f32, x1: f32, most: f64) {
    const LOW: f32 = 470.0; for n in 0..many {
        let i = n as f64; let own = noise(i * 7.0 + 3.0, 1.0); let go = s.turn / (4.5 + 4.0 * own) + noise(i * 5.0 + 1.0, 9.0); let (at_, turn) = (frac(go), (go.floor() as i64 & 1023) as f64); let (place, way) = (noise(i * 3.0 + 1.0, turn + 20.0), most * (0.55 + 0.45 * own));
        let dy = (y as f64 - 6.0 + at_ * way) as f32; if dy > LOW { continue; } let hot = noise(i + 40.0, turn) < 0.62; let left = (at_ * 7.0).min(1.0) * (1.0 - at_) * ((LOW - dy) as f64 / 20.0).min(1.0);
        at(c, &piece(s, n % 3, if hot { FIRES[f].line } else { ASH }, 1 + n % 2), (x0 as f64 + (x1 - x0) as f64 * place + 7.0 * at_ + 3.0 * (s.turn * 1.1 + i * 2.0).sin()) as f32, dy, left * if hot { 0.75 + 0.25 * (s.turn * 3.0 + i).sin() } else { 0.8 });
    }
}
/// The script lights up from one end to the other while it looks for something.
fn seek(c: &Canvas, s: &Scene, light: &Pic, x: i32, y: i32) {
    const ROWS: i32 = 13; let high = c.p(9.0).max(1); let now = (frac(s.turn / 2.6) * (light.h + 2 * ROWS * high) as f64 - (ROWS * high) as f64) as i32;
    for n in 0..ROWS { let from = now + (n - ROWS / 2) * high; let (from, to) = (from.max(0), light.h.min(from + high)); if to > from { c.part(light, x, y + from, Rect::new(0, from, light.w, to - from), 0.5 + 0.5 * ((n - ROWS / 2) as f64 * PI / (ROWS / 2 + 1) as f64).cos()); } }
}
fn lit(s: &Scene, name: &str, c: Color) -> Rc<Pic> { tinted(name, px(WIDE, s), px(HIGH, s), c) }
/// It rises over the paper, very slowly.
fn smoke(c: &Canvas, s: &Scene, y: f32) { let b = tinted("smoke", c.p(90.0), c.p(190.0), rgb(170, 176, 189).alpha(120)); for n in 0..2 { let i = n as f64; let way = frac(s.turn / 9.0 + i * 0.5); at(c, &b, (MID as f64 - 47.0 + 16.0 * i + 5.0 * (s.turn * 0.6 + i * 2.0).sin()) as f32, (y as f64 - 162.0 - 46.0 * way) as f32, (way * PI).sin() * 0.9); } }
/// The paper of the small window hangs from its upper edge: which one, its sign, and how dark it is.
fn small(s: &Scene) -> (&'static str, i32, f64) { let dark = match s.act { Act::Off => 0.42, Act::Pause => 0.45, _ => 0.0 }; if s.mode == 0 { if s.cold { ("blue", 1, dark) } else { ("yellow", 0, dark) } } else { ("white", if s.act == Act::Tape { 4 } else { 3 }, dark) } }

impl Talisman {
    pub fn new() -> Talisman {
        let b = Base { small: "font-talisman.ttf", large: "font-talisman-large.ttf", corner: 0.0, knob: 41.0, title: "", modes: [rc(168.0, 52.0, 126.0, 27.0), rc(168.0, 79.0, 126.0, 27.0), rc(168.0, 106.0, 126.0, 27.0)], mode_high: 27.0, mode_side: [0.0; 3], mode_size: 16.0,
            stage: rc(0.0, 0.0, 166.0, 478.0), words: rc(167.0, 144.0, 252.0, 104.0), word_side: 0.0, word_size: 54.0, note: rc(168.0, 249.0, 250.0, 62.0), note_side: 0.0, note_size: 15.5, page: 512.0, tabs: 491.0, tab_size: 14.2, facts: [Spot::row(168.0, 418.0, 328.0), Spot::row(168.0, 418.0, 362.0), Spot::row(168.0, 418.0, 396.0)], ..Base::new("Talisman") };
        Talisman { b, open: Cell::new(0), charms: RefCell::default(), script: RefCell::default(), line: Default::default() }
    }
    fn keep(&self, key: String, make: impl FnOnce() -> Charm) -> Rc<Charm> { if let Some(c) = self.charms.borrow().get(&key) { return c.clone(); } let c = Rc::new(make()); self.charms.borrow_mut().insert(key, c.clone()); c }
    /// A wide paper with its script. `shown`: how strong the script is. `dark`: how dark all of it lies.
    fn wide(&self, s: &Scene, paper: &str, name: &str, shown: f64, dark: f64) -> Rc<Charm> {
        self.keep(format!("{paper}{name}{shown} {dark}"), || {
            let (w, h) = (px(WIDE, s), px(HIGH, s)); let b = Pic::new(w, h); { let g = b.graphics(); g.stamp(&art::picture(&format!("talisman-{paper}.jpg"), w, h), 0, 0, 1.0); g.stamp(&tinted(name, w, h, script(paper).fade(shown)), 0, 0, 1.0); shade(&g, dark, w, h); }
            trim(&b, &tinted("edge", w, h, WHITE), 0, 0, 0); Charm::new(b, s.k, 1.0, |x, y| way(x, y, 118.0, 8.0))
        })
    }
    /// A narrow one is cut out of the white paper. It keeps the lower end of that.
    fn narrow(&self, s: &Scene, name: &str, wide: f32, high: f32, dark: f64) -> Rc<Charm> {
        self.keep(format!("{name}{wide} {high} {dark}"), || {
            let (w, h, all, tall, off, end) = (px(wide, s), px(high, s), px(wide * WIDE / 118.0, s), px(HIGH, s), px(wide * 8.0 / 118.0, s), px(14.0, s)); let from = px(426.0, s) - end; let (b, paper) = (Pic::new(w, h), art::picture("talisman-white.jpg", all, tall));
            { let g = b.graphics(); g.stamp_part(&paper, -off, 0, Rect::new(0, 0, all, h - end), 1.0); g.stamp_part(&paper, -off, h - end, Rect::new(0, from, all, end), 1.0); g.stamp(&tinted(name, w, h, script("white")), 0, 0, 1.0); shade(&g, dark, w, h); }
            trim(&b, &tinted("edge", all, tall, WHITE), off, h - end, from - (h - end)); Charm::new(b, s.k, 0.42, |x, y| way(x, y, wide as f64, 0.0))
        })
    }
    /// The small one of the small window: one large character on a piece of paper.
    fn tiny_one(&self, s: &Scene, paper: &str, sign: i32, dark: f64) -> Rc<Charm> {
        self.keep(format!("tiny{paper}{sign}{dark}"), || {
            let (w, h, all, tall, off) = (px(36.0, s), px(52.0, s), px(36.0 * WIDE / 118.0, s), px(HIGH, s), px(36.0 * 8.0 / 118.0, s)); let (from, d, b) = (px(426.0, s) - h, px(30.0, s), Pic::new(w, h));
            { let g = b.graphics(); g.stamp_part(&art::picture(&format!("talisman-{paper}.jpg"), all, tall), -off, 0, Rect::new(0, from, all, h), 1.0); g.stamp_part(&tinted("signs", 5 * d, d, script(paper)), (w - d) / 2, px(11.0, s), Rect::new(sign * d, 0, d, d), 1.0); shade(&g, dark, w, h); }
            trim(&b, &tinted("edge", all, tall, WHITE), off, 0, from); Charm::new(b, s.k, 0.5, |x, y| way(x, y, 36.0, 0.0))
        })
    }
    fn watch(&self, c: &Canvas, s: &Scene) {
        let (paper, name, f, bright) = if s.cold { ("blue", "qi", BLUE, hex(0xffffff)) } else { ("yellow", "guard", ORANGE, hex(0xff3a1c)) }; let (x, y) = (c.p(LEFT), height(s.level));
        match s.act {
            Act::Off => { c.put(&self.wide(s, paper, name, 0.3, 0.42).all, x, 0, 1.0); return; }
            Act::Seek => { c.put(&self.wide(s, paper, name, 0.45, 0.2).all, x, 0, 1.0); seek(c, s, &lit(s, name, bright), x, 0); return; }
            // Its height is what is left of the pause. The fire is out, and a seal lies on it.
            Act::Pause => { let y = 176.0 + (WHOLE - 176.0) * s.level.clamp(0.0, 1.0) as f32; self.wide(s, paper, name, 1.0, 0.5).put(c, x, 0, y as f64, COLD, 0.0, 0); smoke(c, s, y); at(c, &art::picture("talisman-rest.png", c.p(96.0), c.p(96.0)), MID - 48.0, 56.0, 1.0); return; }
            Act::Stop => {
                glow(c, s, FIRES[EMBER].glow, MID, y, 85.0, 84.0, 0.5 + 0.5 * s.beat(5.0)); self.wide(s, paper, name, 1.0, 0.0).put(c, x, 0, y as f64, EMBER, s.turn, 0);
                for n in 0..26 {
                    let i = n as f64; let go = s.turn / (9.0 + 7.0 * noise(i * 7.0 + 3.0, 2.0)) + noise(i * 5.0 + 1.0, 3.0); let way = frac(go); let place = noise(i * 3.0 + 1.0, ((go.floor() as i64 & 1023) + 50) as f64); let hot = n % 5 == 0;
                    at(c, &piece(s, n % 3, if hot { FIRES[EMBER].line } else { ASH }, 1 + n % 3), (26.0 + 104.0 * place + 5.0 * (s.turn * 0.9 + i * 2.0).sin()) as f32, (y as f64 + 6.0 + (452.0 - y) as f64 * way) as f32, (way * 12.0).min(1.0) * ((1.0 - way) * 10.0).min(1.0) * if hot { 0.6 + 0.4 * (s.turn * 2.4 + i).sin() } else { 0.85 });
                } return;
            } _ => {}
        }
        glow(c, s, FIRES[f].glow, MID, y, 85.0, 84.0, 0.8 + 0.1 * (s.turn * 1.7).sin() + 0.06 * (s.turn * 4.1).sin() + 0.25 * s.flash); self.wide(s, paper, name, 1.0, 0.0).put(c, x, 0, y as f64, f, s.turn, 0);
        // The script answers to each gain.
        if s.flash > 0.0 { let b = lit(s, name, bright); c.part(&b, x, 0, Rect::new(0, 0, b.w, c.p(y - 34.0).max(1)), s.flash * 0.8); }
        embers(c, s, f, 14 + (12.0 * (1.0 - s.level)) as usize, y, 26.0, 126.0, 78.0 + 70.0 * (1.0 - s.level));
    }

    // ---- The macros

    fn shadow(&self, c: &Canvas, s: &Scene) {
        let x = c.p(LEFT); let warm = FIRES[ORANGE].glow; match s.act {
            Act::Off => { self.shelf(c, s); return; } Act::Tape => { self.tape_(c, s); return; }
            Act::Stop => { glow(c, s, FIRES[EMBER].glow, MID, 260.0, 85.0, 84.0, 0.35 + 0.4 * s.beat(1.6)); self.wide(s, "white", "shadow", 1.0, 0.3).put(c, x, 0, 260.0, EMBER, s.turn, 0); embers(c, s, EMBER, 10, 260.0, 26.0, 126.0, 100.0); return; }
            Act::Done => { c.put(&self.wide(s, "white", "shadow", 1.0, 0.1).all, x, 0, 1.0); let high = (26.0 * s.flash * s.flash) as f32; at(c, &art::picture("talisman-done.png", c.p(96.0), c.p(96.0)), MID - 48.0, 232.0 - high, (1.4 * (1.0 - s.flash) + 0.1).min(1.0)); return; } _ => {}
        }
        let (looks, slide) = (s.act == Act::Seek, s.flash.powi(3));
        // One paper for a macro without an end, or with one round. A new one comes down for each round.
        if s.rounds < 2 {
            if looks { c.put(&self.wide(s, "white", "shadow", 0.5, 0.25).all, x, 0, 1.0); seek(c, s, &lit(s, "shadow", hex(0xb3261a)), x, 0); return; }
            let up = (-c.p(HIGH) as f64 * slide) as i32; let y = height(1.0 - s.swept); let seen = y + up as f32 / s.k; glow(c, s, warm, MID, seen, 85.0, 84.0, 0.8 + 0.08 * (s.turn * 1.7).sin()); self.wide(s, "white", "shadow", 1.0, 0.0).put(c, x, up, y as f64, ORANGE, s.turn, 0); embers(c, s, ORANGE, 14, seen, 26.0, 126.0, 90.0); return;
        }
        // One for each round, but never more than ten. When more rounds are to come, the first one burns again and again, until only ten are left.
        let (left, many) = (s.rounds - s.round.max(1) + 1, s.rounds.min(10)); let (now, row, again) = ((many - left).max(0), many.min(5), left >= many && s.round > 1); let (wide, step) = if many > 4 { (20.0, 24.5) } else { (26.0, 31.0) }; let begin = MID - ((row - 1) as f32 * step + wide) / 2.0; let name = if many > 5 { "short" } else if many == 5 { "slim" } else { "long" }; let high = if many > 5 { 208.0f32 } else { 400.0 };
        if many > 5 { c.g.draw_bezier(&Pen::new(rgb(107, 102, 92), 1.5), 12.0, 226.0, 54.0, 230.0, 108.0, 230.0, 150.0, 226.0); }
        for n in 0..many {
            let (x, mut y) = (begin + (n % 5) as f32 * step, if n < 5 { 0.0 } else { 228.0f32 }); let (cx, mut cy) = (c.p(x), c.p(y));
            if n == now && !looks {
                let paper = self.narrow(s, name, wide, high, 0.0); let low = 24.0 + (high - 34.0) * (1.0 - s.swept) as f32; if again { cy -= (c.p(high) as f64 * slide) as i32; y -= (high as f64 * slide) as f32; }
                glow(c, s, warm, x + wide / 2.0, y + low, (165.0 - x - wide / 2.0).min(60.0), 60.0, 0.75 + 0.08 * (s.turn * 1.7).sin()); paper.put(c, cx, cy, low as f64, ORANGE, s.turn, 0); embers(c, s, ORANGE, 9, y + low, x + 1.0, x + wide - 5.0, 70.0);
            } else if n < now { self.narrow(s, name, wide, high, 0.4).put(c, cx, cy, (20 + 3 * (n % 3)) as f64, COLD, 0.0, 1 + n as usize % 3); } else { c.put(&self.narrow(s, name, wide, high, if looks { 0.4 } else { 0.16 }).all, cx, cy, 1.0); }
            if n > 4 { c.g.slab(hex(0x8a6b3a), x + wide / 2.0 - 3.5, 224.0, 7.0, 10.0); }
        }
        if looks { let b = tinted(name, c.p(wide), c.p(high), hex(0xb3261a)); for n in 0..row { seek(c, s, &b, c.p(begin + n as f32 * step), 0); } }
    }
    /// One charm for each macro. The chosen one hangs lower and is bright.
    fn shelf(&self, c: &Canvas, s: &Scene) {
        if s.macros == 0 { c.put(&self.wide(s, "white", "shadow", 0.2, 0.5).all, c.p(LEFT), 0, 1.0); return; } let many = s.macros.min(4); let first = (s.macros - many).min(s.chosen - 1).max(0); let begin = MID - ((many - 1) * 31 + 26) as f32 / 2.0;
        for n in first..first + many { let (on, x) = (n == s.chosen, begin + 31.0 * (n - first) as f32); if on { glow(c, s, hex(0xe6dec9), (x + 13.0).clamp(45.0, 117.0), 210.0, 44.0, 230.0, 0.3); } c.put(&self.narrow(s, "long", 26.0, if on { 400.0 } else { 366.0 - 24.0 * (n % 3) as f32 }, if on { 0.0 } else { 0.62 }).all, c.p(x), 0, 1.0); }
    }
    /// The script is written while it records: one paper for each minute.
    fn tape_(&self, c: &Canvas, s: &Scene) {
        let line = self.line.get_or_init(written_line); if line.len() < 2 { return; } let all = line.last().map_or(1.0, |l| l.1); let tip = |now: f64| { let n = line.iter().skip(1).position(|l| l.1 >= now).map_or(line.len() - 1, |n| n + 1); let (a, b) = (line[n - 1], line[n]); let part = ((now - a.1) / (b.1 - a.1).max(0.001)).clamp(0.0, 1.0) as f32; pt(a.0.X + (b.0.X - a.0.X) * part, a.0.Y + (b.0.Y - a.0.Y) * part) };
        let (minute, now, x) = (s.ms / 60000, (s.ms % 60000) as f64 / 60000.0 * all, c.p(LEFT)); let end = tip(now); let mut w = self.script.borrow_mut();
        if w.written.is_none() || w.k != s.k || minute != w.minute || now < w.to { let old = w.written.take(); w.before = if minute == w.minute + 1 && w.k == s.k { old } else { None }; w.written = Some(Pic::new(px(WIDE, s), px(HIGH, s))); w.minute = minute; w.to = 0.0; w.k = s.k; }
        if now > w.to { let from = w.to; let mut add = vec![tip(from)]; add.extend(line.iter().filter(|l| l.1 > from && l.1 < now).map(|l| l.0)); add.push(end); if let Some(p) = &w.written { let g = p.graphics(); g.smooth().scale(s.k, s.k); g.draw_lines(&Pen::new(script("white"), 4.2).round(), &add); g.flush(); } w.to = now; }
        c.put(&self.wide(s, "white", "record", 1.0, 0.0).all, x, 0, 1.0); let gone = 1.0 - (s.ms % 60000) as f64 / 900.0; if let (Some(b), true) = (&w.before, gone > 0.0) { c.put(b, x, 0, gone); } if let Some(b) = &w.written { c.put(b, x, 0, 1.0); }
        at(c, &art::picture("talisman-brush.png", c.p(74.0), c.p(170.0)), LEFT + end.X - 12.0, end.Y - 7.0, 1.0); c.g.dot(script("yellow").fade(0.35 + 0.65 * s.beat(2.0)), MID, 397.5, 4.5);
    }
}
const LINE: &str = "M 67 142 C 67 154 30 150 30 166 C 30 182 104 160 104 178 C 104 196 30 176 30 194 C 30 212 102 192 102 210 C 102 226 36 208 36 228 C 36 246 98 228 96 250 C 94 268 50 256 52 276 C 53 292 70 288 78 300";
/// The way of the brush, and how far it is to each of its points.
fn written_line() -> Vec<(PointF, f64)> { let (mut far, mut all) = (0.0, vec![]); for p in Path::shape(LINE).points(0.1) { if let Some((was, _)) = all.last().copied() { let was: PointF = was; far += ((p.X - was.X) as f64).hypot((p.Y - was.Y) as f64); } all.push((p, far)); } all }

impl Look for Talisman {
    fn b(&self) -> &Base { &self.b }
    fn colors(&self) -> Ink { let text = hex(0xf3ead2); Ink { back: NIGHT, panel: hex(0x131824), line: hex(0x30374a), text, dim: hex(0x8d93a3), jade: hex(0xf0b35c), violet: hex(0xe6dec9), qi: hex(0x6f9ee0), physique: hex(0xe8b33c), gold: hex(0xf0c060), good: hex(0xa9cf94), bad: hex(0xff7d55), warn: hex(0xff9a66), paper: mix(NIGHT, text, 0.035) } }
    fn cult(&self, cold: bool) -> Color { hex(if cold { 0x92b8f0 } else { 0xe8b33c }) }
    /// The button that ends a recording asks for the color of cultivation, but among the white papers it is white too.
    fn deep(&self, mode: usize) -> Color { hex(if mode == 2 || self.open.get() == 2 { 0xe1d8c2 } else if ink::cold() { 0x2b5291 } else { 0xe8b33c }) }
    fn rest(&self) -> Color { self.deep(self.open.get()) }
    fn forget(&self) { self.charms.take(); self.script.take(); }

    // ---- The ground: nothing but the name, two lines, and the ash when all is burnt

    fn sky(&self, s: &Scene) -> String {
        self.open.set(s.mode); let own = format!("{} {:?}{}", s.mode, s.act, if s.mode == 0 && s.cold { " cold" } else { "" }); if s.mode != 2 { return own; }
        match s.act { Act::Off => format!("{own} {} {}", s.macros, s.chosen), Act::Play | Act::Seek => format!("{own} {}", s.rounds), _ => own }
    }
    fn ground(&self, g: &Graphics, s: &Scene) { title(g); for y in [345.5, 379.5] { g.line(hex(0x232836), 1.0, 168.0, y, 418.0, y); } if s.mode == 0 && s.act == Act::Stop { pile(g); } }
    /// The charm is rolled up while the settings are open.
    fn setup(&self, g: &Graphics, s: &Scene) { title(g); g.stamp(&art::picture("talisman-roll.png", px(140.0, s), px(44.0, s)), px(11.0, s), 0, 1.0); }

    // ---- What moves

    /// The embers fall slowly, so few pictures are enough. A new paper needs more.
    fn pace(&self, s: &Scene) -> i32 {
        if s.act == Act::Off || s.act == Act::Done && s.flash <= 0.0 { return 0; }
        if s.mode == 0 { if s.act == Act::Stop { 66 } else if s.act == Act::Seek || s.flash > 0.0 { 50 } else { 70 } } else if s.act == Act::Seek { 50 } else if s.flash > 0.0 { 40 } else if matches!(s.act, Act::Play | Act::Tape) { 60 } else { 90 }
    }
    fn moves(&self, c: &Canvas, s: &Scene) { if s.mode == 0 { self.watch(c, s); } else { self.shadow(c, s); } }
    fn say(&self, c: &Canvas, s: &Scene) {
        let i = ink(); let plain = matches!(s.act, Act::Pause | Act::Off | Act::Seek); let big = if s.color == i.text { if plain { i.text } else { ink::own(s.mode) } } else if s.color == i.dim { i.text } else { s.color };
        c.put(&self.b.said(s, 0, big, if s.alarm { i.bad } else { mix(i.text, i.dim, 0.15) }, 250.0), c.p(self.b.words.X), c.p(self.b.words.Y), 1.0);
    }
    /// A name in the list. A small triangle stands before the open one.
    fn mode(&self, g: &Graphics, _mode: usize, name: &str, _wide: f32, k: f32, lit: bool, over: bool, state: i32, own: Color, lamp: Color) {
        let (x, y, size) = (if lit { 16.0 * k } else { 0.0 }, 13.5 * k, self.b.mode_size * k); if lit { g.fill_poly(&Brush::solid(own), &[pt(0.5 * k, y - 5.2 * k), pt(9.5 * k, y), pt(0.5 * k, y + 5.2 * k)]); }
        ink::say(g, name, size, if lit || over { ink().text } else { ink().dim }, x, y, 0.0); if state > 0 { light(g, x + ink::wide(name, size) + 10.0 * k, y + 0.5 * k, k, lamp); }
    }
    /// A small paper. When it is off, only the upper end of it hangs there.
    fn mark(&self, g: &Graphics, x: f32, y: f32, r: f32, on: f64, c: Color, off: Color, seen: f64) {
        let (w, h) = (r * 1.4, r * 2.7); let (left, top) = (x - w / 2.0, y - h / 2.0); if on >= 1.0 { g.slab(c.fade(seen), left, top, w, h); return; } let (end, rag) = (top + h * (0.38 + 0.62 * on) as f32, (1.0 - on) as f32 * r * 0.42);
        g.fill_poly(&Brush::solid(mix(off, c, on).fade(seen)), &[pt(left, top), pt(left + w, top), pt(left + w, end), pt(left + w * 0.7, end - rag), pt(left + w * 0.42, end + rag), pt(left, end - rag * 0.6)]);
    }
    fn switch(&self, g: &Graphics, right: f32, y: f32, k: f32, at: f64, c: Color, lit: bool, seen: f64) { let (w, h) = (36.0 * k, 18.5 * k); let x = right - w; g.draw_rect(&Pen::new(if lit { ink().dim } else { hex(0x4a5166) }, 1.1 * k), rc(x, y - h / 2.0, w - 0.6 * k, h)); g.slab(mix(hex(0x4a5166), c, at).fade(seen), x + (3.0 + 14.4 * at as f32) * k, y - h / 2.0 + 3.0 * k, 15.4 * k, h - 6.0 * k); }
    fn handle(&self, g: &Graphics, x: f32, y: f32, k: f32, c: Color, on: bool, focus: bool) { if focus { g.slab(c.fade(0.35), x - 7.0 * k, y - 12.0 * k, 14.0 * k, 24.0 * k); } g.slab(if on { ink().text } else { ink().dim }, x - 4.0 * k, y - 9.0 * k, 8.0 * k, 18.0 * k); }
    fn under(&self, g: &Graphics, x: f32, wide: f32, y: f32, k: f32, c: Color, _mode: bool) { g.slab(c, x, y, wide, 2.0 * k); }

    // ---- The small window

    fn bar(&self, g: &Graphics, s: &Scene) { let (paper, sign, dark) = small(s); let c = self.tiny_one(s, paper, sign, dark); g.stamp_part(&c.all, px(4.0, s) + px(6.0, s), 0, Rect::new(0, 0, c.all.w, px(4.0, s)), 1.0); }
    fn tiny(&self, c: &Canvas, s: &Scene) {
        let (paper, sign, dark) = small(s); let (x, y, own) = (c.p(6.0), -c.p(4.0), self.tiny_one(s, paper, sign, dark)); let left = if s.mode == 0 { s.level } else if s.act == Act::Play { 1.0 - s.swept } else { 1.0 }; let burns = if s.mode == 0 { matches!(s.act, Act::Run | Act::Pause | Act::Stop) } else { matches!(s.act, Act::Play | Act::Stop) };
        if !burns { c.put(&own.all, x, y, 1.0); } else {
            let f = match s.act { Act::Pause => COLD, Act::Stop => EMBER, _ if s.mode == 0 && s.cold => BLUE, _ => ORANGE }; let low = if s.act == Act::Stop { if s.mode == 0 { 25.0 } else { 34.0 } } else { 25.0 + 21.0 * left };
            if f != COLD { glow(c, s, FIRES[f].glow, 24.0, low as f32 - 4.0, 23.0, 22.0, if s.act == Act::Stop { 0.5 + 0.5 * s.beat(5.0) } else { 0.85 }); } own.put(c, x, y, low, f, s.turn, 0);
        }
        if s.act == Act::Seek { let h = c.p(14.0); let shine = hex(0xfff0d2); let b = art::made("shine", own.all.w - c.p(5.0), h, |g| g.fill_rect(&Brush::line(rc(0.0, -1.0, 9.0, h as f32 + 2.0), shine.alpha(0), shine.alpha(130), 90.0), rc(0.0, 0.0, own.all.w as f32, h as f32))); let way = frac(s.turn / 1.8); c.put(&b, x + c.p(2.5), (c.p(62.0) as f64 * way) as i32 - h, ((1.0 - way) * 4.0).min(1.0)); }
        if s.act == Act::Tape { c.g.dot(hex(0xd8361e).fade(0.5 + 0.5 * s.beat(2.0)), 37.5, 39.5, 3.5); } if s.act == Act::Done { c.put(&art::picture("talisman-done.png", c.p(38.0), c.p(38.0)), c.p(5.0), c.p(7.0), 1.0); }
    }
    /// Half of each paper, with the lower end burnt off.
    fn sample(&self, g: &Graphics, x: f32, y: f32, r: f32) {
        let (w, top, end) = (r * 0.62, y - r * 0.92, y + r * 0.62); let edge = [pt(x + w, end - r * 0.28), pt(x + w * 0.45, end + r * 0.06), pt(x, end - r * 0.16), pt(x - w * 0.5, end + r * 0.2), pt(x - w, end - r * 0.02)];
        g.fill_poly(&Brush::solid(hex(0xe8b33c)), &[pt(x - w, top), pt(x, top), edge[2], edge[3], edge[4]]); g.fill_poly(&Brush::solid(hex(0x3a69ad)), &[pt(x, top), pt(x + w, top), edge[0], edge[1], edge[2]]); g.draw_lines(&Pen::new(hex(0xff8a34), (r * 0.16).max(1.0)).joined(), &edge);
    }
}

// ---- The burning

/// A paper that burns. It knows for each point when the fire comes there, so the edge is never straight and changes on its way. Only a few rows around the edge are made anew, and the rest is one kept picture.
struct Charm { /** The whole paper. */ all: Pic, k: f32, fine: f64, least: f64, most: f64, way: Vec<f32>, steep: Vec<f32>, calm: Vec<f32>, chars: Vec<u8>, fires: RefCell<HashMap<usize, Rc<Vec<u32>>>>, edges: RefCell<[Option<Edge>; 4]> }
struct Edge { picture: Pic, at: i32, time: i32, top: i32, fire: usize }
/// So far does the edge reach over what is burnt, and the black into the paper. In places of 100 %, for a wide paper.
const OUT: f64 = 13.0; const DEEP: f64 = 27.0; const FINENESS: f64 = 8.0;
fn soft(n: f64) -> f64 { 1.0 / (1.0 + (-1.7 * n).exp()) }
impl Charm {
    /// `when`: at which height the fire comes to a point. `fine`: how thin the edge is.
    fn new(all: Pic, k: f32, fine: f64, when: impl Fn(f64, f64) -> f64) -> Charm {
        let (w, h, f) = (all.w as usize, all.h as usize, k as f64); let (mut least, mut most, mut way) = (0f64, 0f64, vec![0f32; w * h]); for y in 0..h { for x in 0..w { let v = when((x as f32 / k) as f64, (y as f32 / k) as f64); way[y * w + x] = v as f32; least = least.min(v - y as f64 / f); most = most.max(v - y as f64 / f); } }
        // The black part has no teeth: it is the same edge, made even over some points around.
        let wide = ((5.0 * f * fine.min(1.0)) as usize).max(1); let (mut sum, mut calm) = (vec![0f64; w.max(h) + 1], vec![0f32; w * h]);
        for y in 0..h { for x in 0..w { sum[x + 1] = sum[x] + way[y * w + x] as f64; } for x in 0..w { let (a, b) = (x.saturating_sub(wide), w.min(x + wide + 1)); calm[y * w + x] = ((sum[b] - sum[a]) / (b - a) as f64) as f32; } }
        for x in 0..w { for y in 0..h { sum[y + 1] = sum[y] + calm[y * w + x] as f64; } for y in 0..h { let reach = wide.min(y).min(h - 1 - y); let (a, b) = (y - reach, y + reach + 1); calm[y * w + x] = ((sum[b] - sum[a]) / (b - a) as f64) as f32; } }
        // How fast that changes says how far the edge really is.
        let steep = (0..w * h).map(|i| { let (x, y) = (i % w, i / w); let dx = (way[y * w + (x + 1).min(w - 1)] - way[y * w + x.saturating_sub(1)]) * k / 2.0; let dy = (way[(y + 1).min(h - 1) * w + x] - way[y.saturating_sub(1) * w + x]) * k / 2.0; 1.0 / dx.hypot(dy).clamp(1.0, 2.2) }).collect();
        let chars = (0..(DEEP * FINENESS) as usize + 2).map(|n| { let at = n as f64 / FINENESS; (255.0 * (1.0 - (1.0 - 0.55 * soft((20.0 - at) / 3.5)) * (1.0 - soft((7.5 - at) / 3.5)) * (1.0 - soft((3.0 - at) / 0.8))) * ((DEEP - at) / 4.0).min(1.0)) as u8 }).collect();
        Charm { all, k, fine, least, most, way, steep, calm, chars, fires: RefCell::default(), edges: RefCell::default() }
    }
    fn colors(&self, f: usize) -> Rc<Vec<u32>> {
        self.fires.borrow_mut().entry(f).or_insert_with(|| { let f = &FIRES[f]; Rc::new((0..(2.0 * OUT * FINENESS) as usize + 2).map(|n| {
            let far = (n as f64 / FINENESS - OUT).abs(); let mut a = f.glow_strong * (soft((f.glow_wide / 2.0 - far) / 3.5) - soft((-f.glow_wide / 2.0 - far) / 3.5)) * ((OUT - far) / 3.0).min(1.0); let of = |c: Color| [c.r() as f64, c.g() as f64, c.b() as f64]; let mut c = of(f.glow).map(|v| v * a);
            for (own, wide) in [(f.line, f.line_wide), (f.heart, f.heart_wide)] { let s = if wide <= 0.0 { 0.0 } else { ((wide / 2.0 - far) * self.k as f64 * self.fine + 0.5).clamp(0.0, 1.0) }; for (c, o) in c.iter_mut().zip(of(own)) { *c += (o - *c) * s; } a += (1.0 - a) * s; }
            ((255.0 * a) as i32 as u32) << 24 | (c[0] as i32 as u32 & 255) << 16 | (c[1] as i32 as u32 & 255) << 8 | (c[2] as i32 as u32 & 255)
        }).collect()) }).clone()
    }
    /// Puts what is left of it there. `at`: how far the fire has come. `time`: seconds, for the edge that glimmers. `which`: 0, or up to 3 when one paper is seen with more edges at once.
    #[allow(clippy::too_many_arguments)] fn put(&self, c: &Canvas, x: i32, y: i32, at: f64, f: usize, time: f64, which: usize) {
        let (w, h, k) = (self.all.w, self.all.h, self.k as f64); let mut edges = self.edges.borrow_mut(); let e = edges[which].get_or_insert_with(|| Edge { picture: Pic::new(w, h.min(((self.most - self.least + DEEP * self.fine + 2.2 * OUT * self.fine) * k).ceil() as i32 + 2)), at: i32::MIN, time: 0, top: 0, fire: 9 });
        let (now, beat) = ((at * k * 8.0).round_ties_even() as i32, if FIRES[f].glow_strong <= 0.0 { 0 } else { (time * 14.0) as i32 }); if (e.at, e.time, e.fire) != (now, beat, f) { (e.at, e.time, e.fire) = (now, beat, f); self.burn(e, now as f64 / 8.0 / k, beat as f64 / 14.0); }
        if e.top > 0 { c.part(&self.all, x, y, Rect::new(0, 0, w, e.top), 1.0); } c.put(&e.picture, x, y + e.top, 1.0);
    }
    fn burn(&self, e: &mut Edge, at: f64, time: f64) {
        let (w, h, k, fine) = (self.all.w as usize, self.all.h, self.k as f64, self.fine); e.top = (((at - DEEP * fine - self.most) * k).floor() as i32).clamp(0, h - 1); let of = self.colors(e.fire); let (reach, deep, unit, sharp, fire) = ((OUT * fine) as f32, (DEEP * fine) as f32, (FINENESS / fine) as f32, self.k * (0.6 / fine).max(1.0) as f32, at as f32);
        let flick: Vec<i32> = (0..w).map(|x| { let n = x as f64 / k / fine; (256.0 * (0.84 + 0.16 * (n * 0.23 + time * 2.3 + 1.7 * (n * 0.07 - time * 1.1).sin()).sin()).clamp(0.0, 1.0)) as i32 }).collect();
        self.all.dots(|paper| e.picture.dots(|d| for (y, row) in d.chunks_exact_mut(w).enumerate() {
            let from = (e.top as usize + y) * w; if from + w > paper.len() { row.fill(0); continue; }
            for (x, to) in row.iter_mut().enumerate() {
                let (i, p) = (from + x, paper[from + x]); if p == 0 { *to = 0; continue; } let (left, under) = (fire - self.way[i], fire - self.calm[i]); if left >= deep && under >= deep { *to = p; continue; } let near = left * self.steep[i]; if near <= -reach { *to = 0; continue; }
                let part = |c: u32, n: u32| (c >> n & 255) as i32; let solid = part(p, 24); let (mut a, mut r, mut g, mut b) = (0, 0, 0, 0); let seen = near * sharp + 0.5;
                if seen > 0.0 {
                    let keep = if seen >= 1.0 { 256 } else { (256.0 * seen) as i32 }; let black = if under >= deep { 0 } else { self.chars[(under * unit).max(0.0) as usize] as i32 }; let bright = keep * (255 - black) >> 8; a = solid * keep >> 8; r = part(p, 16) * bright >> 8; g = part(p, 8) * bright >> 8; b = part(p, 0) * bright >> 8;
                    // Yellow and white paper gets brown first, and not green.
                    if r > b { g = g * (1020 - black) / 1020; }
                }
                if near < reach { let s = of[((near + reach) * unit) as usize]; let m = flick[x] * solid >> 8; let sa = part(s, 24) * m >> 8; let rest = 255 - sa; let over = |n: u32, c: i32| (part(s, n) * m >> 8) + c * rest / 255; a = sa + a * rest / 255; r = over(16, r); g = over(8, g); b = over(0, b); }
                *to = (a << 24) as u32 | (a.min(r) << 16 | a.min(g) << 8 | a.min(b)) as u32;
            }
        }));
    }
}
/// Cuts a picture along the edge of the paper. `edge`: how much is there. It is read from `left`, and from row `after` on `more` rows further down.
fn trim(b: &Pic, edge: &Pic, left: i32, after: i32, more: i32) { b.dots(|d| edge.dots(|m| for (i, to) in d.iter_mut().enumerate() { let (x, y) = (i as i32 % b.w, i as i32 / b.w); let row = (if y >= after { y + more } else { y }).min(edge.h - 1); let s = if left + x < edge.w { m[(row * edge.w + left + x) as usize] >> 24 } else { 0 }; let p = *to; *to = if s == 0 { 0 } else { ((p >> 24) * s / 255) << 24 | ((p >> 16 & 255) * s / 255) << 16 | ((p >> 8 & 255) * s / 255) << 8 | (p & 255) * s / 255 }; })); }
/// A number between 0 and 1 for each place, that changes softly from one whole place to the next.
fn noise(x: f64, y: f64) -> f64 {
    let (a, b) = (x.floor() as i32, y.floor() as i32); let (u, v) = (x - a as f64, y - b as f64); let (u, v) = (u * u * (3.0 - 2.0 * u), v * v * (3.0 - 2.0 * v)); let chance = |x: i32, y: i32| { let n = x.wrapping_mul(374761393).wrapping_add(y.wrapping_mul(668265263)) as u32; let n = (n ^ n >> 13).wrapping_mul(1274126177); ((n ^ n >> 16) & 0xffff) as f64 / 65536.0 };
    (chance(a, b) * (1.0 - u) + chance(a + 1, b) * u) * (1.0 - v) + (chance(a, b + 1) * (1.0 - u) + chance(a + 1, b + 1) * u) * v
}
