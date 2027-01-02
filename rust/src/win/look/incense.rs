//! A stick of incense burns down while no gain comes, and its smoke rises: gray for Physique, a pale blue spiral for Qi. A hanging coil stands for the macros.
use super::*;
use crate::{picture::Rect, win::art, window::{color::argb, dice::Dice}};
use std::{collections::HashMap, f64::consts::PI};

/// The middle of the stick and the coil. A new stick begins at `TOP` and ends in the ash.
const X: f32 = 372.0; const TOP: f32 = 243.0; const ASH: f32 = 419.0;
pub struct Incense { b: Base, smoke: RefCell<Smoke>, coil: RefCell<Coil>, told: RefCell<Option<(String, Pic)>>, column: RefCell<Option<(String, Pic)>> }
const WARM: Color = argb(190, 240, 108, 44); const RED: Color = argb(200, 232, 56, 30); const BLUE: Color = argb(130, 140, 205, 228);
/// The light, from the top to the bottom.
fn air(sky: &str) -> [Color; 3] { match sky { "warm" => [0x4a4743, 0x2f2d2b, 0x1b1a19], "qi" => [0x434c51, 0x2a3034, 0x171b1d], "stop" => [0x33292a, 0x231d1c, 0x141110], "macro" => [0x474645, 0x2d2d2c, 0x191919], _ => [0x403f3d, 0x2a2928, 0x191918] }.map(hex) }
/// The light with a little grain, so that it has no steps. Each row is worked out once, which is much quicker than a brush.
fn fill(g: &Graphics, s: &Scene, sky: &str) {
    let (w, h, c) = (px(440.0, s), px(738.0, s), air(sky)); let mut r = Dice::new(4); let mut dust = vec![0u8; w as usize * 2 + 64]; r.bytes(&mut dust); let b = Pic::new(w, h);
    b.dots(|d| for (y, row) in d.chunks_exact_mut(w as usize).enumerate() {
        let at = (y as f64 + 0.5) / h as f64; let (way, a, b) = if at < 0.42 { (at / 0.42, c[0], c[1]) } else { ((at - 0.42) / 0.58, c[1], c[2]) }; let m = |a: i32, b: i32| (256.0 * (a as f64 + (b - a) as f64 * way)) as i32; let (red, green, blue) = (m(a.r(), b.r()), m(a.g(), b.g()), m(a.b(), b.b())); let from = r.below(w + 60) as usize;
        for (to, n) in row.iter_mut().zip(&dust[from..]) { let n = (*n as i32 - 100) * 5 / 2; *to = 0xff000000 | (((red + n) >> 8) << 16 | ((green + n) >> 8) << 8 | (blue + n) >> 8) as u32; }
    }); g.stamp(&b, 0, 0, 1.0);
}
/// A soft light that ends without an edge.
const FALL: [f32; 6] = [0.0, 0.03, 0.12, 0.3, 0.62, 1.0];
fn soft_light(g: &Graphics, s: &Scene, c: Color, x: f32, y: f32, r: f32) { let d = px(2.0 * r, s); g.stamp(&Pic::halo(d, d, c, &FALL), px(x - r, s), px(y - r, s), 1.0); }
fn clamp(n: f64) -> f64 { n.clamp(0.0, 1.0) }
fn soft(n: f64) -> f64 { let n = clamp(n); n * n * (3.0 - 2.0 * n) }
/// A light that is kept, with its middle at this place.
fn glow(c: &Canvas, color: Color, x: f32, y: f32, r: f32, strong: f64) { let d = c.p(2.0 * r); let b = art::kept(&format!("glow{:x} {d}", color.0), || Pic::halo(d, d, color, &FALL)); c.put(&b, c.p(x) - d / 2, c.p(y) - d / 2, strong.min(1.0)); }
fn thing(c: &Canvas, file: &str, x: f32, y: f32, w: f32, h: f32) { c.put(&art::picture(&format!("incense-{file}.png"), c.p(w), c.p(h)), c.p(x), c.p(y), 1.0); }
/// Light that runs along the smoke into its spiral.
fn wave(t: f64, turns: f64, flash: f64) -> [i32; 256] { std::array::from_fn(|n| { let at = n as f64 / 255.0; (256.0 * (0.84 + 0.17 * (at * turns * 2.0 * PI - t * 1.25).sin() + flash * 0.55 * (-((at - (1.0 - flash) * 1.1) / 0.13).powi(2)).exp())) as i32 }) }
fn wood(s: &Scene) -> Rc<Pic> { let (w, h) = (px(5.4, s).max(3), px(ASH - TOP + 6.0, s)); art::made("wood", w, h, |g| g.fill_rect(&Brush::line(rc(-1.0, 0.0, w as f32 + 2.0, 9.0), hex(0x957f66), hex(0x352b23), 0.0).colors(&[0.0, 0.45, 1.0], &[hex(0x957f66), hex(0x6b5a48), hex(0x352b23)]), rc(0.0, 0.0, w as f32, h as f32))) }
/// The glowing end, and the ash that still hangs on it.
fn ember(c: &Canvas, s: &Scene, y: f32, strong: f64) {
    let b = art::made(&format!("ember{}", s.cold), c.p(24.0), c.p(40.0), |g| {
        g.scale(s.k, s.k).translate(6.0, 32.0); g.draw_bezier(&Pen::new(hex(if s.cold { 0xc3cfd4 } else { 0xc9c3ba }), 3.4).caps(Cap::Round, Cap::Round), 0.0, -5.0, -0.5, -13.0, 1.0, -19.0, 7.0, -25.0);
        g.fill_path(&Brush::solid(hex(0xff8a3d)), &Path::rounded(rc(-3.2, -6.0, 6.4, 11.0), 2.6)); g.fill_path(&Brush::solid(hex(0xffe8c4)), &Path::rounded(rc(-1.7, -4.0, 3.4, 7.0), 1.6));
    }); c.put(&b, c.p(X) - c.p(6.0), c.p(y) - c.p(32.0), strong);
}
/// A few are always there, and a gain throws up more of them.
fn sparks(c: &Canvas, s: &Scene, y: f32) {
    let own = hex(if s.cold { 0xc8ecfa } else { 0xffb067 });
    for n in 0..3 { let go = s.turn * 0.23 + n as f64 * 0.37; let (t, a) = (go % 1.0, n as f64 * 2.4 + go.floor()); c.g.dot(own.fade(0.85 * (1.0 - t) * clamp(t * 8.0)), X + ((a * 1.7).sin() * (4.0 + 20.0 * t)) as f32, y - 12.0 - (82.0 * t) as f32, 1.5 - t as f32 * 0.7); }
    if s.flash > 0.0 { for n in 0..9 { let n = n as f64; let (t, a) = (1.0 - s.flash, n * 137.5 % 100.0 / 100.0); let (far, way) = (26.0 + 60.0 * a, 1.0 - (1.0 - t).powf(2.2)); c.g.dot(own.fade(0.95 * s.flash), X + ((n - 4.0) * 6.4 * way + 3.0 * (n + t * 5.0).sin()) as f32, y - 8.0 - (far * way) as f32, 1.9 - t as f32); } }
}
impl Incense {
    pub fn new() -> Incense {
        let b = Base { small: "font-incense.ttf", large: "font-incense-large.ttf", size: 1.13, large_size: 1.2, corner: 13.0, knob: 38.0, title_size: 11.6, title_gap: 3.0, modes: [rc(22.0, 46.0, 104.0, 40.0), rc(128.0, 46.0, 84.0, 40.0), rc(214.0, 46.0, 78.0, 40.0)], mode_side: [0.0; 3], mode_size: 14.6,
            stage: rc(284.0, 44.0, 156.0, 433.0), words: rc(21.0, 118.0, 258.0, 116.0), word_side: 0.0, word_size: 56.0, note: rc(22.0, 254.0, 254.0, 84.0), note_side: 0.0, note_size: 17.0, tabs: 491.0, tab_size: 14.0, facts: [Spot::below(22.0, 384.0, 0.0, 80.0), Spot::below(105.0, 384.0, 0.0, 82.0), Spot::below(196.0, 384.0, 0.0, 86.0)], start: rc(22.0, 668.0, 236.0, 46.0), second: rc(270.0, 668.0, 148.0, 46.0), ..Base::new("Incense") };
        Incense { b, smoke: RefCell::default(), coil: RefCell::default(), told: RefCell::default(), column: RefCell::default() }
    }
    fn show(&self, c: &Canvas, thin: u32, thick: u32, strong: f64) { c.put(self.smoke.borrow_mut().colored(hex(thin), hex(thick), strong), c.p(self.b.stage.X), c.p(self.b.stage.Y), 1.0); }
    /// Smoke that rises from this place and spreads out. `wide`: also the veil beside the first one.
    fn rise(&self, s: &Scene, x: f32, y: f32, power: f64, wide: bool) {
        let (t, flash, foot, side) = (s.turn, s.flash, y - 44.0, (x - X) as f64);
        // Each veil goes its own way, further the higher it is. Lighter parts wander up with it.
        for n in 0..if wide { 2 } else { 1 } {
            let own = n as f64; self.smoke.borrow_mut().add(&format!("smoke{}", n + 1), 404.0, |r| 404.0 - foot + r, |r| { let up = (foot - r) as f64; let most = (up * 0.07).min(9.0); side + most * (up / 47.0 - t * if n == 0 { 0.75 } else { 0.55 } + own * 2.0).sin() + most * 0.4 * (up / 23.0 - t * 1.15 + own).sin() },
                |r| { let up = (foot - r) as f64; power * soft((r as f64 - 3.0) / 135.0) * clamp(up / 5.0) * (0.86 + 0.16 * (up / 31.0 - t * 1.3 + own * 1.4).sin() + flash * 0.5 * (-((up - (1.0 - flash) * 190.0) / 46.0).powi(2)).exp()) }, None);
        }
    }
    /// Qi: up and into a spiral. Its lower part gets longer while the stick burns down.
    fn spiral(&self, s: &Scene, y: f32) { let (foot, join, t) = (y - 44.0, 150.0f32, s.turn); self.smoke.borrow_mut().add("curl", 386.0, |r| if r <= join { r } else { join + (r - join) * (384.0 - join) / (foot - join).max(1.0) }, |r| 2.4 * (r as f64 / 38.0 - t * 0.8).sin() * clamp((foot - r) as f64 / 50.0), |r| if r > foot { 0.0 } else { 1.0 }, Some(&wave(t, 3.0, s.flash))); }
    /// Cultivation: what is left of the stick is the time until the alert.
    fn stick(&self, c: &Canvas, s: &Scene) {
        let (off, seek) = (s.act == Act::Off, s.act == Act::Seek); let y = if off || seek { TOP } else { (ASH as f64 - 3.0 - (ASH - 3.0 - TOP) as f64 * clamp(s.level)) as f32 };
        if s.act == Act::Stop {
            // It is burnt down, and only the ash glows.
            let beat = s.beat(5.0); self.rise(s, X, ASH - 2.0, 0.5, false); glow(c, RED, X, ASH, 66.0, 0.55 + 0.45 * beat); self.show(c, 0xcfc0b8, 0xefe2da, 0.55); thing(c, "hot", 312.0, 408.0, 120.0, 68.0); glow(c, argb(220, 255, 120, 70), X, ASH, 30.0, 0.2 + 0.6 * beat); return;
        }
        if !off {
            if seek { self.rise(s, X, y - 4.0, 0.4, false); } else if s.act == Act::Pause { self.rise(s, X, y - 15.0, 0.6, false); } else if s.cold { self.spiral(s, y - 5.0); } else { self.rise(s, X, y - 4.0, 0.98 - 0.3 * clamp(1.0 - s.level), true); }
            if s.act != Act::Pause { glow(c, if s.cold { BLUE } else { WARM }, X, y, 68.0, if seek { 0.35 + 0.35 * s.beat(2.2) } else { 0.62 + 0.08 * s.beat(1.1) } + 0.38 * s.flash); }
            if s.cold && s.act == Act::Run { glow(c, argb(70, 120, 190, 214), 346.0, 136.0, 62.0, 0.8 + 0.2 * s.flash); }
            if s.cold { self.show(c, 0xa9d2e2, 0xe2f5fc, 0.78); } else { self.show(c, 0xdcd6cd, 0xf6f1e8, 0.62); }
        }
        thing(c, "bowl", 312.0, 408.0, 120.0, 68.0); let wood = wood(s); let (top, foot) = (c.p(y), c.p(ASH)); if foot > top { c.part(&wood, c.p(X) - wood.w / 2, top, Rect::new(0, 0, wood.w, foot - top), 1.0); }
        if off { c.g.fill_ellipse(&Brush::solid(hex(0xc0aa8c)), rc(X - 2.7, y - 1.0, 5.4, 2.2)); return; } if s.act == Act::Pause { thing(c, "bell", X - 14.0, y - 20.0, 28.0, 36.0); return; }
        ember(c, s, y, if seek { 0.5 + 0.5 * s.beat(2.2) } else { 1.0 });
        if !seek { sparks(c, s, y); if y < ASH - 12.0 { self.left(c, s, y); } } else { for n in 0..14 { let a = s.turn * 2.6 + n as f64 * 0.11; c.g.dot(hex(0xffe2b8).fade(0.04 + 0.065 * n as f64), X + 17.0 * a.cos() as f32, y - 1.0 + 5.5 * a.sin() as f32, 0.7 + 0.07 * n as f32); } }
    }
    /// The seconds until the alert, beside the ember. They are kept until they change.
    fn left(&self, c: &Canvas, s: &Scene, y: f32) {
        let say = format!("{} s", (s.level * s.wait as f64 - 0.02).ceil() as i32); let key = format!("{say}{}{}", s.k, s.cold); let mut told = self.told.borrow_mut();
        if told.as_ref().is_none_or(|t| t.0 != key) { let b = Pic::new(c.p(48.0), c.p(22.0)); { let g = b.graphics(); g.smooth().scale(s.k, s.k); ink::say(&g, &say, 13.4, hex(if s.cold { 0xdff1f7 } else { 0xffe9d2 }), 1.0, 11.0, 0.0); g.flush(); } *told = Some((key, b)); }
        if let Some((_, b)) = &*told { c.put(b, c.p(X + 13.0), c.p(y) - c.p(11.0), 1.0); }
    }
    /// A round burns the coil from its low end up. While it records, the coil grows from the top.
    fn hang(&self, c: &Canvas, s: &Scene) {
        let (play, tape, broken, seek) = (s.act == Act::Play, s.act == Act::Tape, s.act == Act::Stop, s.act == Act::Seek); let left = if play { 1.0 - clamp(s.swept) } else if tape { ((s.ms % 60000) as f64 / 60000.0).max(0.012) } else if s.act == Act::Done { 0.0 } else { 1.0 }; let end = Coil::at(left);
        if play { self.rise(s, end.X, end.Y, 0.72, true); self.show(c, 0xd6d3ce, 0xf0ede7, 0.5); } else if s.act == Act::Done { self.rise(s, X, ASH - 2.0, 0.55, false); self.show(c, 0xd6d3ce, 0xf0ede7, 0.5); }
        if play { glow(c, WARM, end.X, end.Y, 56.0, 0.75 + 0.08 * s.beat(1.3) + 0.2 * s.flash); } else if tape || broken { glow(c, RED, end.X, end.Y, 50.0, 0.4 + 0.5 * s.beat(2.0)); } else if seek { glow(c, WARM, end.X, end.Y, 50.0, 0.2 + 0.5 * s.beat(2.2)); }
        thing(c, "bowl", 312.0, 408.0, 120.0, 68.0); c.put(self.coil.borrow_mut().cut(s.k, left), c.p(self.b.stage.X), c.p(self.b.stage.Y), if broken { 0.6 } else { 1.0 }); let g = &c.g;
        if play { for n in 0..5 { let t = (s.turn * 0.16 + n as f64 * 0.2) % 1.0; let y = end.Y + 8.0 + ((ASH - 10.0 - end.Y) as f64 * t) as f32; if y < ASH - 6.0 { g.slab(hex(0xc9c3ba).fade(0.75 * clamp((1.0 - t) * 4.0)), end.X + ((X - end.X) as f64 * t * 0.5 + 5.0 * (n as f64 * 2.1 + t * 7.0).sin()) as f32, y, 1.4 + (n % 3) as f32 * 0.6, 1.5); } } g.dot(hex(0xff8a3d), end.X, end.Y, 4.6); g.dot(hex(0xffe8c8), end.X, end.Y, 2.4); }
        if tape { let beat = s.beat(2.0); g.ring(hex(0xff6a45).fade(0.85 - 0.6 * beat), 1.3, end.X, end.Y, (7.5 + 4.0 * beat) as f32); g.dot(hex(0xff5a36), end.X, end.Y, 5.0); }
        if broken || seek { g.dot(if broken { ink().bad } else { hex(0xffb067).fade(0.4 + 0.6 * s.beat(2.2)) }, end.X, end.Y, 3.8); }
    }
    /// The large word always stands on the same line, whatever is below it.
    fn word(&self, c: &Canvas, s: &Scene, big: Color, small: Color) {
        let (one, mut two, mut three) = (ink::calm(&s.big, true), ink::calm(&s.small, false), ink::calm(&s.third, false)); if !two.is_empty() && !three.is_empty() && s.mode == 0 { two += &format!(", {three}"); three.clear(); }
        let w = self.b.words; let key = format!("{one}|{two}|{three}|{:x}|{:x}|{}", big.0, small.0, s.k); let mut kept = self.column.borrow_mut();
        if kept.as_ref().is_none_or(|t| t.0 != key) {
            let b = Pic::new((w.Width * s.k).ceil() as i32, (w.Height * s.k).ceil() as i32); { let g = b.graphics(); g.smooth().scale(s.k, s.k); let mut size = self.b.word_size; while size > 16.0 && ink::font(size, true).wide(&one) > w.Width - 6.0 { size -= 1.0; }
                ink::say_with(&g, &one, &ink::font(size, true), big, 0.0, 40.0, 0.0); ink::say(&g, &two, 14.8, small, 1.5, 84.0, 0.0); ink::say(&g, &three, 14.8, small, 1.5, 104.0, 0.0); g.flush(); } *kept = Some((key, b));
        } if let Some((_, b)) = &*kept { c.put(b, c.p(w.X), c.p(w.Y), 1.0); }
    }
}
impl Look for Incense {
    fn b(&self) -> &Base { &self.b }
    fn colors(&self) -> Ink { Ink { back: hex(0x252321), panel: hex(0x302d2a), line: hex(0x5a554f), text: hex(0xf1ece4), dim: hex(0xaaa299), jade: hex(0xe9b65e), violet: hex(0xe6dfd3), qi: hex(0x93b7c4), physique: hex(0xe07434), gold: hex(0xe9b65e), good: hex(0xa9c08a), bad: hex(0xff7a55), warn: hex(0xffa05c), paper: hex(0x1d1b1a) } }
    fn cult(&self, cold: bool) -> Color { hex(if cold { 0x9cc6d6 } else { 0xff8a3d }) }
    fn deep(&self, mode: usize) -> Color { hex(if mode == 2 { 0xdcd5c9 } else if ink::cold() { 0x3f6f80 } else { 0xc4571f }) }
    fn rest(&self) -> Color { hex(0x6d665f) }
    fn forget(&self) { self.smoke.take(); self.coil.take(); self.told.take(); self.column.take(); }

    fn sky(&self, s: &Scene) -> String { match s.act { Act::Off => "idle", _ if s.mode == 2 => "macro", Act::Stop => "stop", Act::Pause => "pause", _ if s.cold => "qi", _ => "warm" }.into() }
    fn ground(&self, g: &Graphics, s: &Scene) { let sky = self.sky(s); fill(g, s, &sky); if sky == "stop" { soft_light(g, s, argb(110, 184, 44, 26), X, 444.0, 190.0); } }
    fn setup(&self, g: &Graphics, s: &Scene) { fill(g, s, "idle"); soft_light(g, s, ink::cult().fade(0.16), 220.0, 790.0, 300.0); }
    fn bar(&self, g: &Graphics, s: &Scene) { g.slab(air(&self.sky(s))[1], 0.0, 0.0, 340.0, 56.0); if s.act != Act::Off { soft_light(g, s, if s.act == Act::Stop { ink().bad } else { ink::own(s.mode) }.fade(0.3), 28.0, 30.0, 74.0); } }

    /// The smoke drifts slowly. A gain and an alarm are a little quicker.
    fn pace(&self, s: &Scene) -> i32 { match s.act { Act::Off => 0, Act::Stop => if s.mode == 0 { 60 } else { 100 }, a => if s.flash > 0.0 || a == Act::Seek { 50 } else { 100 } } }
    fn moves(&self, c: &Canvas, s: &Scene) { self.smoke.borrow_mut().begin(s.k); if s.mode == 0 { self.stick(c, s); } else { self.hang(c, s); } }
    /// The small word is warmer when more than half of the time is over.
    fn say(&self, c: &Canvas, s: &Scene) {
        let i = ink(); let big = if s.color == i.text { hex(if s.mode == 0 && s.cold { 0xf3fbff } else { 0xfffaf2 }) } else if s.color == i.dim { hex(0xe4ddd2) } else if s.color == i.gold { hex(0xffe3a4) } else if s.color == i.bad { hex(0xffd2c2) } else { s.color }; let runs = s.mode == 0 && s.act == Act::Run;
        self.word(c, s, big, if s.alarm { i.bad } else if runs && s.level < 0.5 { hex(0xffb07c) } else if runs && s.cold { hex(0xc6dde6) } else { hex(0xddd5ca) });
    }

    // ---- The small window and the parts

    fn tiny(&self, c: &Canvas, s: &Scene) {
        let g = &c.g; const C: f32 = 24.0;
        if s.mode == 0 {
            let (off, seek) = (s.act == Act::Off, s.act == Act::Seek); let y = if off || seek { 13.0 } else { (36.0 - 23.0 * clamp(s.level)) as f32 };
            if s.act == Act::Stop { glow(c, RED, C, 35.0, 23.0, 0.5 + 0.5 * s.beat(5.0)); thing(c, "hot", 0.0, 27.0, 48.0, 27.2); return; }
            thing(c, "bowl", 0.0, 27.0, 48.0, 27.2); g.line(hex(0x957f66), 2.4, C, y, C, 32.0); if off { return; } if s.act == Act::Pause { c.put(&art::picture("incense-bell.png", c.p(14.0), c.p(18.0)), c.p(C - 7.0), c.p(y - 9.0), 1.0); return; }
            glow(c, if s.cold { BLUE } else { WARM }, C, y, 17.0, 0.8 + 0.2 * s.flash); let w = (2.2 * (s.turn * 1.1).sin()) as f32; for (wide, strong) in [(3.6, 0.16), (1.5, 0.42)] { g.draw_bezier(&Pen::new(hex(if s.cold { 0xd5effa } else { 0xf4efe6 }).fade(strong), wide).caps(Cap::Flat, Cap::Round), C, y - 4.0, C - 5.0 + w, y - 8.0, C + 5.0 + w, y - 11.0, C + 1.0 - w, (y - 18.0).max(1.5)); }
            g.draw_line(&Pen::new(hex(0xff8a3d), 3.4).caps(Cap::Round, Cap::Round), C, y - 1.6, C, y + 1.6); g.dot(hex(0xffe8c4), C, y, if seek { (0.4 + s.beat(2.2)) as f32 } else { 1.1 }); return;
        }
        // The coil: the front of each turn.
        let left = match s.act { Act::Play => 1.0 - clamp(s.swept), Act::Tape => ((s.ms % 60000) as f64 / 60000.0).max(0.03), Act::Done => 0.0, _ => 1.0 }; let (mut on, mut gone) = (vec![], vec![]);
        for n in 0..=64 { let q = n as f64 / 64.0; let a = 8.0 * PI * q; let at = pt(C + ((3.0 + 15.0 * q) * a.cos()) as f32, 6.0 + (34.0 * q + (0.8 + 3.4 * q) * a.sin()) as f32); if q <= left { on.push(at); } if q >= left { gone.push(at); } }
        let tip = on.last().or(gone.first()).copied().unwrap_or(pt(C, C)); g.draw_curve(&Pen::new(hex(0xc9c1b5).fade(0.28), 1.0), &gone); g.draw_curve(&Pen::new(hex(if s.act == Act::Off { 0x8f836f } else { 0xb5a88f }), 2.0), &on);
        if matches!(s.act, Act::Off | Act::Done) { return; } let red = matches!(s.act, Act::Tape | Act::Stop); glow(c, if red { RED } else { WARM }, tip.X, tip.Y, 13.0, if red { 0.4 + 0.6 * s.beat(2.0) } else { 0.9 }); g.dot(hex(if red { 0xff5a36 } else { 0xffa860 }), tip.X, tip.Y, 2.6);
    }
    /// An ember with its smoke.
    fn sample(&self, g: &Graphics, x: f32, y: f32, r: f32) {
        g.fill_ellipse(&Brush::line(rc(x - r - 1.0, y - r - 1.0, 2.0 * r + 2.0, 2.0 * r + 2.0), hex(0x77706a), hex(0x2f2d2b), 90.0), rc(x - r, y - r, 2.0 * r, 2.0 * r));
        g.draw_bezier(&Pen::new(argb(225, 240, 235, 226), r * 0.2).caps(Cap::Round, Cap::Round), x, y + r * 0.2, x - r * 0.75, y - r * 0.15, x + r * 0.6, y - r * 0.4, x + r * 0.02, y - r * 0.74); g.line(hex(0xc0a688), r * 0.2, x, y + r * 0.3, x, y + r * 0.92); g.dot(hex(0xff8a3d), x, y + r * 0.3, r * 0.25);
    }
    /// A button is as round as it is high.
    fn button(&self, r: RectF, _k: f32, _right: bool) -> Path { Path::rounded(r, r.Height / 2.0) }
    fn boxed(&self, r: RectF, k: f32) -> Path { Path::rounded(r, if (r.Width - r.Height).abs() < 1.0 { r.Height / 2.0 } else { (self.b.corner * k).min(r.Width.min(r.Height) / 2.0) }) }
    /// A bright dot and an empty one.
    fn mark(&self, g: &Graphics, x: f32, y: f32, r: f32, on: f64, c: Color, off: Color, seen: f64) { let i = ink(); if on < 1.0 { g.ring(off.fade(seen * (1.0 - on)), r * 0.3, x, y, r * 0.74); } if on > 0.0 { g.dot(if c == i.good { i.text } else { mix(c, i.text, 0.25) }.fade(seen * on), x, y, r * (0.5 + 0.32 * on) as f32); } }
    fn switch(&self, g: &Graphics, right: f32, y: f32, k: f32, at: f64, _c: Color, lit: bool, seen: f64) {
        let (w, h, text) = (36.0 * k, 19.0 * k, ink().text); let x = right - w + (9.5 + 17.0 * at) as f32 * k; let p = Path::rounded(rc(right - w, y - h / 2.0, w, h), h / 2.0); if at > 0.0 { g.fill_path(&Brush::solid(hex(0x8a8179).fade(at * seen)), &p); } if at < 1.0 || lit { g.draw_path(&Pen::new(if lit { text.fade(0.8) } else { hex(0x7a736b) }, 1.2 * k), &p); }
        g.dot(mix(hex(0x9d948a), text, at).fade(at * seen + (1.0 - at)), x, y, (5.6 + 1.6 * at) as f32 * k);
    }
    fn slide(&self, g: &Graphics, x0: f32, x1: f32, x: f32, y: f32, k: f32, c: Color, on: bool, focus: bool) { g.draw_line(&Pen::new(ink().line, 2.2 * k).caps(Cap::Round, Cap::Round), x0 + k, y, x1 - k, y); if x > x0 + 2.0 * k { g.draw_line(&Pen::new(if on { hex(0xd8d0c5) } else { ink().dim }, 2.2 * k).caps(Cap::Round, Cap::Flat), x0 + k, y, x, y); } self.handle(g, x, y, k, c, on, focus); }
    /// A dot below the middle of the name.
    fn under(&self, g: &Graphics, x: f32, wide: f32, y: f32, k: f32, c: Color, mode: bool) { g.dot(c, x + wide / 2.0, y + if mode { 4.0 } else { 2.6 } * k, 2.4 * k); }
    fn field(&self, g: &Graphics, r: RectF, k: f32, line: Color, thick: f32, fill: f64, with: Color) { let p = self.boxed(r, k); g.fill_path(&Brush::solid(if fill > 0.0 { mix(ink().paper, with, fill) } else { ink().paper }), &p); g.draw_path(&Pen::new(line, thick * k), &p); }
    fn chosen(&self, g: &Graphics, r: RectF, k: f32, _c: Color) { g.fill_path(&Brush::solid(ink().text.fade(0.13)), &Path::rounded(r, (16.0 * k).min(r.Height / 2.0))); }
}

/// A picture in the size of the window. `way`: how far along the smoke each point is.
struct Veil { w: i32, h: i32, light: Vec<u8>, way: Vec<u8> }
/// Smoke out of a few gray pictures. For each moment its rows are moved a little to the side, so it drifts without being drawn anew. That is quick: some additions for each point.
#[derive(Default)] struct Smoke { k: f32, w: i32, h: i32, sum: Vec<i32>, picture: Option<Pic>, veils: HashMap<String, Veil>, palettes: HashMap<(u32, u32, u64), [u32; 256]>, rows: (i32, i32), old: (i32, i32) }
impl Smoke {
    /// Nothing is there yet.
    fn begin(&mut self, k: f32) {
        if self.picture.is_none() || self.k != k { let (w, h) = (round(156.0 * k), round(433.0 * k)); *self = Smoke { k, w, h, sum: vec![0; (w * h) as usize], picture: Some(Pic::new(w, h)), old: (0, h), ..Smoke::default() }; }
        else if self.rows.1 > self.rows.0 { let w = self.w; self.sum[(self.rows.0 * w) as usize..(self.rows.1 * w) as usize].fill(0); } self.rows = (self.h, 0);
    }
    fn veil(k: f32, w: i32, name: &str, high: f32) -> Veil { let b = art::picture(&format!("incense-{name}.png"), w, round(high * k)); let way = if name == "curl" { Self::along(k, b.w, b.h, 384.0, 62.0, 92.0, 50.0, 7.0, 1.72, 150) } else { vec![] }; Veil { w: b.w, h: b.h, light: b.light(), way } }
    /// The same line that the smoke was drawn along: up from the ember, and then around.
    #[allow(clippy::too_many_arguments)] fn along(k: f32, w: i32, h: i32, foot: f64, cx: f64, cy: f64, r0: f64, r1: f64, turns: f64, n: i32) -> Vec<u8> {
        let mut all = vec![]; for i in 0..=90 { let q = i as f64 / 90.0; let o = 1.0 - q; let (m1, m2, m3) = (3.0 * q * o * o, 3.0 * q * q * o, q * q * q); all.push(pt((88.0 * (o * o * o + m1) + (cx + r0) * (m2 + m3)) as f32, (foot * o * o * o + (foot - (foot - cy) * 0.45) * m1 + (cy + (foot - cy) * 0.5) * m2 + cy * m3) as f32)); }
        for i in 1..=n { let (a, r) = (2.0 * PI * turns * i as f64 / n as f64, r0 + (r1 - r0) * i as f64 / n as f64); all.push(pt((cx + r * a.cos()) as f32, (cy - r * a.sin()) as f32)); }
        let far = |a: PointF, b: PointF| ((a.X - b.X) as f64).hypot((a.Y - b.Y) as f64); let whole: f64 = all.windows(2).map(|p| far(p[0], p[1])).sum(); let mut gone = 0.0; let b = Pic::new(w, h);
        { let g = b.graphics(); g.sharp().scale(k, k); for p in all.windows(2) { gone += far(p[0], p[1]); let n = (255.0 * gone / whole) as u32; g.draw_line(&Pen::new(Color(0xff000000 | n << 16 | n << 8 | n), 30.0).caps(Cap::Round, Cap::Round), p[0].X, p[0].Y, p[1].X, p[1].Y); } g.flush(); } b.light()
    }
    /// One veil more. All for the row at this height, at 100 %: `from`: which row of the picture is there, `side`: how far it is moved, `power`: how strong it is. `wave`: the light along it, 256 as it is.
    fn add(&mut self, name: &str, high: f32, from: impl Fn(f32) -> f32, side: impl Fn(f32) -> f64, power: impl Fn(f32) -> f64, wave: Option<&[i32; 256]>) {
        let (k, w, h) = (self.k, self.w, self.h); if !self.veils.contains_key(name) { self.veils.insert(name.into(), Self::veil(k, w, name, high)); } let (v, sum) = (&self.veils[name], &mut self.sum);
        for y in 0..h {
            let r = (y as f32 + 0.5) / k; let row = (from(r) * k).floor() as i32; if row < 0 || row >= v.h { continue; } let p = (256.0 * power(r)) as i32; if p <= 0 { continue; } self.rows = (self.rows.0.min(y), self.rows.1.max(y + 1));
            let s = side(r) * k as f64; let whole = s.floor() as i32; let part = ((s - whole as f64) * 256.0) as i32; let (rest, a, b) = (256 - part, (whole + 1).max(0), w.min(whole + v.w)); if b <= a { continue; }
            let of = (row * v.w + a - whole) as usize; let n = (b - a) as usize; let to = &mut sum[(y * w + a) as usize..][..n]; let light = &v.light[of - 1..of + n];
            match wave { Some(wave) => for ((to, l), way) in to.iter_mut().zip(light.windows(2)).zip(&v.way[of..]) { let l = l[1] as i32 * rest + l[0] as i32 * part; if l != 0 { *to += (((l >> 8) * p) >> 8) * wave[*way as usize] >> 8; } }, None => for (to, l) in to.iter_mut().zip(light.windows(2)) { *to += ((l[1] as i32 * rest + l[0] as i32 * part) >> 8) * p >> 8; } }
        }
    }
    /// The whole picture in one color. `strong`: how much of it, 0 to 1.
    fn colored(&mut self, thin: Color, thick: Color, strong: f64) -> &Pic {
        let c = *self.palettes.entry((thin.0, thick.0, strong.to_bits())).or_insert_with(|| std::array::from_fn(|n| mix(thin, thick, n as f64 / 255.0).alpha((n as f64 * strong) as u8).flat()));
        let (a, b, w) = (self.rows.0.min(self.old.0), self.rows.1.max(self.old.1), self.w); self.old = self.rows; let p = self.picture.get_or_insert_with(|| Pic::new(1, 1)); if b > a { let (from, to) = ((a * w) as usize, (b * w) as usize); let sum = &self.sum; p.dots(|d| for (to, n) in d[from..to].iter_mut().zip(&sum[from..to]) { *to = c[(*n).min(255) as usize]; }); } p
    }
}

/// A coil of incense that hangs on a thread. It is drawn once, with a second one of dashes for what is burnt, and each point knows how far along the coil it is.
#[derive(Default)] struct Coil { picture: Option<Pic>, k: f32, now: i32, whole: Vec<u32>, burnt: Vec<u32>, order: Vec<i32> }
const TURNS: i32 = 8; const PARTS: i32 = TURNS * 48; const HIGH: f32 = 104.0;
impl Coil {
    /// `part`: 0 at the thread, 1 at the low end.
    fn at(part: f64) -> PointF { let (a, r) = (2.0 * PI * TURNS as f64 * part, 6.0 + 40.0 * part.max(0.0).powf(0.85)); pt(X + (r * a.cos()) as f32, HIGH + (280.0 * part + r * 0.25 * a.sin()) as f32) }
    fn behind(part: f64) -> bool { (2.0 * PI * TURNS as f64 * part).sin() < -0.02 }
    fn cut(&mut self, k: f32, part: f64) -> &Pic {
        if self.picture.is_none() || self.k != k { self.make(k); } let to = (part * PARTS as f64) as i32 + 1; let p = self.picture.get_or_insert_with(|| Pic::new(1, 1)); if to == self.now { return p; } self.now = to;
        p.dots(|d| for (((d, o), w), b) in d.iter_mut().zip(&self.order).zip(&self.whole).zip(&self.burnt) { *d = if *o <= to { *w } else { *b }; }); p
    }
    fn make(&mut self, k: f32) {
        let (w, h) = (round(156.0 * k), round(433.0 * k)); let drawn = |smooth: bool, draw: &dyn Fn(&Graphics)| { let b = Pic::new(w, h); { let g = b.graphics(); if smooth { g.smooth(); } else { g.sharp(); } g.scale(k, k).translate(-284.0, -44.0); draw(&g); g.flush(); } b.dots(|d| d.to_vec()) };
        self.whole = drawn(true, &|g| {
            g.line(argb(90, 201, 193, 181), 1.0, X, 46.0, X, HIGH - 4.0); g.draw_line(&Pen::new(argb(255, 185, 174, 156), 2.0).caps(Cap::Round, Cap::Round), X, HIGH - 4.0, X + 6.0, HIGH);
            for behind in [true, false] { Self::strands(behind, |l| { g.draw_lines(&Pen::new(if behind { argb(255, 91, 83, 71) } else { argb(255, 143, 131, 111) }, if behind { 3.4 } else { 4.4 }).round(), l); if !behind { g.draw_lines(&Pen::new(argb(215, 211, 200, 180), 1.2).joined(), &l.iter().map(|a| pt(a.X, a.Y - 1.3)).collect::<Vec<_>>()); } }); }
        });
        self.burnt = drawn(true, &|g| g.draw_lines(&Pen::new(argb(70, 201, 193, 181), 1.0).dashes(&[5.0, 5.0]), &(0..=PARTS).map(|n| Self::at(n as f64 / PARTS as f64)).collect::<Vec<_>>()));
        self.order = drawn(false, &|g| {
            g.line(argb(255, 0, 0, 1), 6.0, X, 44.0, X, HIGH); let all = PARTS as f64;
            for behind in [true, false] { for n in 0..PARTS { if Self::behind((n as f64 + 0.5) / all) == behind { let (a, b) = (Self::at(n as f64 / all), Self::at((n as f64 + 1.0) / all)); g.draw_line(&Pen::new(Color(0xff000000 | (n as u32 + 2)), 8.0).caps(Cap::Round, Cap::Round), a.X, a.Y, b.X, b.Y); } } }
        }).iter().map(|c| if c & 0xffff == 0 { i32::MAX } else { (c & 0xffff) as i32 }).collect(); self.picture = Some(Pic::new(w, h)); self.k = k; self.now = -1;
    }
    /// Each half of a turn in one piece.
    fn strands(behind: bool, draw: impl Fn(&[PointF])) { let (mut l, all) = (vec![], PARTS as f64); for n in 0..=PARTS { let q = n as f64 / all; if n < PARTS && Self::behind(q + 0.5 / all) == behind { if l.is_empty() { l.push(Self::at(q)); } l.push(Self::at((n as f64 + 1.0) / all)); } else { if l.len() > 1 { draw(&l); } l.clear(); } } }
}
