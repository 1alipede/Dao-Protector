//! Drawn Blade: a sword lies across the window, in thin rain. It is bare right after a gain, and its scabbard slides back over it until the alert goes out. Cold steel for Physique, a slim sword with stars for Qi.
//! For the macros a second sword in still water does what the first one did a moment ago.
use super::*;
use crate::{picture::Rect, win::art, window::{color::{rgb, BLACK}, dice::Dice}};
use std::{cell::Cell, f64::consts::PI, sync::LazyLock};

/// The swords rise to the right by 22 degrees. All parts are given along that line: `a` along it, `t` across it, and 0 is at x 220.
const ALONG: f32 = 0.927184; const UP: f32 = 0.374607; const SLOPE: f32 = 0.404026; const MID: f32 = 220.0;
/// The guard of the sword, and how far the scabbard slides.
const GUARD: f64 = 104.0; const WAY: f64 = 212.0;
pub struct Blade { b: Base, large: Cell<Hand>, little: Cell<Hand> }
/// How much of the first blade and of the second one is bare. They follow what happens softly. The small window has its own.
#[derive(Clone, Copy)] struct Hand { one: f64, two: f64, at: f64, mode: i32 }
const NEW: Hand = Hand { one: 0.0, two: 0.0, at: -99.0, mode: -1 };
fn step(x: f32, y: f32, wide: f32) -> Spot { Spot { name: (x, y), value: (x, y + 23.0), name_size: 12.6, value_size: 20.0, area: rc(x - 1.0, y - 11.0, wide, 49.0), ..Spot::PLAIN } }
/// Three colors of the sky from the top right to the blade, the ground below it, and the rain.
struct Tone { high: Color, low: Color, deep: Color, ground: Color, drop: Color }
fn tone(sky: &str) -> Tone {
    let m = |h, l, d, g, r| Tone { high: hex(h), low: hex(l), deep: hex(d), ground: hex(g), drop: hex(r) };
    match sky.split(' ').next().unwrap_or("") { "steel" => m(0x46535d, 0x27313a, 0x1a2128, 0x0b0e12, 0xcfdbe3), "qi" => m(0x2f6472, 0x1a3b47, 0x11242d, 0x080e12, 0xbfeaf4), "alarm" => m(0x6d2f2b, 0x3c1d1f, 0x201316, 0x0e0a0c, 0xf0c4ba), "rest" => m(0x39434b, 0x222a31, 0x171c21, 0x0a0d10, 0xcfdbe3), "idle" => m(0x272e34, 0x191e23, 0x12161a, 0x0a0c0f, 0xcfdbe3), _ => m(0x434851, 0x23272d, 0x14171b, 0x090a0d, 0xdfe6f0) }
}
fn middle(mode: usize) -> f32 { if mode == 0 { 266.0 } else { 244.0 } }
/// Where the edge of the sky is.
fn line(x: f32, cy: f32) -> f32 { cy - (x - MID) * SLOPE }
fn lengthwise(x: f32, y: f32, cy: f32) -> f64 { ((x - MID) * ALONG - (y - cy) * UP) as f64 }
fn across(x: f32, y: f32, cy: f32) -> f64 { ((x - MID) * UP + (y - cy) * ALONG) as f64 }
/// From 0 to 1 while `n` goes from about -2 to 2, softly.
fn fall(n: f64) -> f64 { 1.0 / (1.0 + (-1.7 * n).exp()) }
fn bell(n: f64) -> f64 { (-n * n / 2.0).exp() }
fn turned(g: &Graphics, cy: f32) { g.translate(MID, cy).rotate(-22.0); }
fn part(s: &Scene, name: &str, w: f32, h: f32) -> Rc<Pic> { art::picture(&format!("blade-{name}.png"), px(w, s), px(h, s)) }
#[allow(clippy::too_many_arguments)] fn place(g: &Graphics, s: &Scene, name: &str, x: f32, y: f32, w: f32, h: f32, cy: f32) { g.stamp(&part(s, name, w, h), px(MID + x, s), px(cy + y, s), 1.0); }
fn chance(n: &mut u32) -> f64 { *n = n.wrapping_mul(1_664_525).wrapping_add(1_013_904_223); (*n >> 8 & 1023) as f64 }
/// The sky and the dark below the blade, with a little noise, so that no steps can be seen in it.
fn air(g: &Graphics, s: &Scene, of: &Tone, cy: f32) {
    let (w, h, k, high) = (px(440.0, s), px(480.0, s), s.k, (cy + 89.0) as f64); let mut noise = 77u32; let b = Pic::new(w, h); let c: Vec<[f64; 3]> = [of.high, of.low, of.deep, of.ground, ink().back].iter().map(|c| [c.r() as f64, c.g() as f64, c.b() as f64]).collect();
    b.dots(|d| for (y, row) in d.chunks_exact_mut(w as usize).enumerate() {
        let py = (y as f32 + 0.5) / k; let dark = ((py as f64 - 360.0) / 110.0).clamp(0.0, 1.0); let dark = dark * dark * (3.0 - 2.0 * dark);
        for (x, to) in row.iter_mut().enumerate() {
            let fx = (x as f32 + 0.5) / k; let t = (((1.0 - fx as f64 / 440.0) * 0.7 + py as f64 / high) / 1.49).clamp(0.0, 1.0); let below = ((py - line(fx, cy)) as f64 * k as f64 + 0.5).clamp(0.0, 1.0); let grain = chance(&mut noise) / 1023.0; let mut all = 255u32;
            for n in 0..3 { let up = if t < 0.55 { c[0][n] + (c[1][n] - c[0][n]) * t / 0.55 } else { c[1][n] + (c[2][n] - c[1][n]) * (t - 0.55) / 0.45 }; let low = c[3][n] + (c[4][n] - c[3][n]) * dark; all = all << 8 | (up + (low - up) * below + grain) as u32; } *to = all;
        }
    }); g.stamp(&b, 0, 0, 1.0);
}
/// A light or a shadow in one color. `how`: how strong it is at each place.
fn glow(w: i32, h: i32, k: f32, c: Color, how: impl Fn(f32, f32) -> f64) -> Pic { let b = Pic::new(w, h); let mut noise = 5u32; let of: Vec<u32> = (0..256).map(|a| c.alpha(a as u8).flat()).collect(); b.dots(|d| for (y, row) in d.chunks_exact_mut(b.w as usize).enumerate() { for (x, to) in row.iter_mut().enumerate() { let n = chance(&mut noise) / 1024.0; *to = of[(255.0 * how((x as f32 + 0.5) / k, (y as f32 + 0.5) / k) + n).clamp(0.0, 255.0) as usize]; } }); b }
/// The same at its place in the window.
fn soft(g: &Graphics, s: &Scene, r: RectF, c: Color, how: impl Fn(f32, f32) -> f64) { g.stamp(&glow(px(r.Width, s), px(r.Height, s), s.k, c, |x, y| how(x + r.X, y + r.Y)), px(r.X, s), px(r.Y, s), 1.0); }
/// The same as a picture that is kept.
fn kept(key: &str, s: &Scene, w: f32, h: f32, c: Color, how: impl Fn(f32, f32) -> f64) -> Rc<Pic> { let (w, h) = (px(w, s), px(h, s)); art::kept(&format!("blade {key}{:x} {w}x{h}", c.0), || glow(w, h, s.k, c, how)) }

/// The scabbard so far along the blade that its mouth is at `m`, and where it belongs. It goes in parts of a point, so it slides without a jump.
#[allow(clippy::too_many_arguments)] fn case(s: &Scene, name: &str, cy: f32, m: f64, x0: f32, y0: f32, w: f32, h: f32, strong: f32) -> (Rc<Pic>, i32, i32) {
    let k = s.k as f64; let x = ((MID as f64 + m * ALONG as f64 + x0 as f64) * k * 2.0).round_ties_even() / 2.0; let far = (x / k - x0 as f64 - MID as f64) * SLOPE as f64; let y = ((cy as f64 - far + y0 as f64) * k * 4.0).round_ties_even() / 4.0; let (ix, iy) = (x.floor(), y.floor()); let (fx, fy) = (((x - ix) * 2.0) as i32, ((y - iy) * 4.0) as i32); let (pw, ph) = (px(w, s) + 2, px(h, s) + 2);
    let b = art::kept(&format!("blade {name}{strong} {fx}{fy} {pw}x{ph}"), || { let b = art::load(&format!("blade-{name}.png")); b.laid(pw, ph, fx as f64 / 2.0, fy as f64 / 4.0, w as f64 * k, h as f64 * k, strong) }); (b, ix as i32, iy as i32)
}
fn scabbard(s: &Scene, kind: &str, cy: f32, m: f64) -> (Rc<Pic>, i32, i32) { case(s, &format!("scabbard-{kind}"), cy, m, -335.0, -22.0, 350.0, 178.0, 1.0) }
/// Where the tassel hangs.
fn knob(slim: bool, cy: f32) -> PointF { let d = if slim { 108.0 } else { 110.0 } + GUARD as f32; pt(MID + d * ALONG, cy - d * UP) }
/// The tassel in one of 17 places of its swing, -8 to 8. Its picture is 56 by 96, and it hangs at 28, 0.
fn tassel(s: &Scene, slim: bool, swing: i32) -> Rc<Pic> {
    art::made(&format!("blade tassel{slim}{swing}"), px(56.0, s), px(96.0, s), |g| {
        g.scale(s.k, s.k); let (a, b) = (swing as f32 * 0.3, swing as f32 * 0.95); let mut r = Dice::new(3); g.draw_bezier(&Pen::new(hex(0xa9b9c4), 1.6), 28.0, 4.0, 31.0 + a * 0.4, 16.0, 25.0 + a * 0.8, 22.0, 27.0 + a, 34.0);
        g.fill_poly(&Brush::solid(hex(0xc4d0d8)), &[pt(23.0 + a, 34.0), pt(31.0 + a, 34.0), pt(32.5 + a * 1.2, 41.0), pt(21.5 + a * 1.2, 41.0)]); let silk = Brush::line(rc(0.0, 40.0, 56.0, 50.0), hex(if slim { 0x8fdcea } else { 0x8da2b0 }), hex(if slim { 0x2c6675 } else { 0x3d4e5a }), 90.0); let p = Pen::of(&silk, 1.5);
        for n in 0..13 { let f = (n as f32 - 6.0) / 6.0; let (one, two) = (r.part() as f32 * 3.0 - 1.5, r.part() as f32 * 10.0 - 5.0); g.draw_bezier(&p, 27.0 + a * 1.2 + f * 4.0, 41.0, 27.0 + a * 1.4 + f * 6.0, 56.0, 26.0 + b * 0.75 + f * 7.0 + one, 68.0, 26.0 + b + f * 7.5, 82.0 + two); }
    })
}
fn hang(c: &Canvas, s: &Scene, slim: bool, cy: f32) { let t = knob(slim, cy); let swing = if s.still { 0 } else { (4.6 * (s.turn * 1.15).sin() + 2.6 * (s.turn * 0.53 + 1.0).sin()).round_ties_even() as i32 }; c.put(&tassel(s, slim, swing), c.p(t.X - 28.0), c.p(t.Y), 1.0); }
/// The sword in its scabbard, with the tassel, as one picture: it lies from 130 above its middle.
fn closed(s: &Scene) -> Rc<Pic> { art::made("blade closed", px(440.0, s), px(260.0, s), |g| { place(g, s, "sword-steel", -122.0, -120.0, 330.0, 200.0, 130.0); let (b, x, y) = scabbard(s, "steel", 130.0, 100.0); g.stamp(&b, x, y, 1.0); let t = knob(false, 130.0); g.stamp(&tassel(s, false, 0), px(t.X - 28.0, s), px(t.Y, s), 1.0); }) }
/// The second sword in the water. `put`: gets each part and its place.
fn echo(s: &Scene, bare: f64, strong: f32, put: impl Fn(&Pic, i32, i32, Rect)) {
    let cy = middle(2); let m = 100.0 - WAY * bare; let b = art::made(&format!("blade echo{strong}"), px(340.0, s), px(206.0, s), |g| g.stamp(&part(s, "echo-sword", 340.0, 206.0), 0, 0, strong as f64)); let left = px(MID - 142.0, s); let cut = (px((MID as f64 + (m - 40.0) * ALONG as f64 + 53.0 * UP as f64) as f32, s) - left).max(0);
    if cut < b.w { put(&b, left + cut, px(cy - 72.0, s), Rect::new(cut, 0, b.w - cut, b.h)); } let (b, x, y) = case(s, "echo-scabbard", cy, m, -400.0, 24.0, 394.0, 220.0, strong); put(&b, x, y, b.rect());
}
/// The light along the bare blade. It begins at the mouth of the scabbard and goes with it, and it ends below the guard.
fn shine(c: &Canvas, s: &Scene, slim: bool, cy: f32, m: f64, strong: f64) {
    const X: f32 = 16.0; const Y: f32 = 122.0; let b = kept(&format!("shine{slim}"), s, 236.0, 150.0, if slim { rgb(94, 212, 236) } else { WHITE }, |x, y| {
        let (a, t) = (((x - X) * ALONG - (y - Y) * UP) as f64, ((x - X) * UP + (y - Y) * ALONG) as f64); let from = ((a - 2.0) / 20.0).clamp(0.0, 1.0); if !slim { let e = t + 13.4; return from * if e > 0.0 { 0.0 } else { 0.5 * (e / 4.2).exp() }; }
        let e = t.abs(); let beside = (e - 8.4).clamp(0.0, 1.0); from * (0.1 * (1.0 - beside) + beside * 0.62 * (-(e - 9.4).max(0.0) / 6.5).exp())
    });
    let at = c.p((MID as f64 + m * ALONG as f64) as f32 - X); let wide = b.w.min(c.p(MID + (GUARD as f32 - 1.0) * ALONG) - at); if wide > 0 { c.part(&b, at, c.p((cy as f64 - m * UP as f64) as f32 - Y), Rect::new(0, 0, wide, b.h), strong); }
}
/// A gleam that lies on the edge, `a` along the sword.
#[allow(clippy::too_many_arguments)] fn gleam(c: &Canvas, s: &Scene, cy: f32, a: f64, t: f64, strong: f64, large: bool) {
    let (w, h) = if large { (150.0, 74.0) } else { (96.0, 52.0) }; let b = kept(&format!("gleam{large}"), s, w, h, WHITE, |x, y| { let (l, q) = (((x - w / 2.0) * ALONG - (y - h / 2.0) * UP) as f64, ((x - w / 2.0) * UP + (y - h / 2.0) * ALONG) as f64); (0.95 * bell(l / if large { 24.0 } else { 14.0 }) * bell(q / 1.5) + 0.4 * bell(l / if large { 20.0 } else { 12.0 }) * bell(q / 6.0)).min(1.0) });
    c.put(&b, c.p((MID as f64 + a * ALONG as f64 + t * UP as f64) as f32) - b.w / 2, c.p((cy as f64 - a * UP as f64 + t * ALONG as f64) as f32) - b.h / 2, strong);
}
/// A round light.
fn halo(c: &Canvas, s: &Scene, color: Color, x: f32, y: f32, r: f32, strong: f64) { let b = kept(&format!("halo{r}"), s, 2.0 * r, 2.0 * r, color, |a, b| 0.8 * (1.0 - (((a - r) * (a - r) + (b - r) * (b - r)) as f64).sqrt() / r as f64).max(0.0).powf(1.8)); c.put(&b, c.p(x - r), c.p(y - r), strong); }
/// What falls: where it begins, how fast it is, how long and how bright.
struct Fall { x: f32, phase: f32, speed: f32, long: i32, seen: f64 }
static DROPS: LazyLock<Vec<Fall>> = LazyLock::new(|| { let mut r = Dice::new(3); (0..96).map(|n| Fall { x: (n as f32 + r.part() as f32) / 96.0, phase: r.part() as f32 * 1000.0, speed: 0.8 + 0.5 * r.part() as f32, long: r.below(3), seen: 0.3 + 0.7 * r.part() }).collect() });
/// Thin rain that ends on the blade. `wild`: how much of an alarm it is.
fn rain(c: &Canvas, s: &Scene, color: Color, cy: f32, many: usize, seen: f64, wild: bool) {
    for n in 0..many {
        let d = &DROPS[n * 37 % DROPS.len()]; let l = if wild { 34.0 + 18.0 * d.long as f32 } else { 16.0 + 12.0 * d.long as f32 }; let (x0, fast) = (d.x * 470.0, if wild { 250.0 } else { 96.0 } * d.speed); let all = line(x0 - 30.0, cy) - 60.0 + l;
        let way = ((s.turn * fast as f64 + d.phase as f64) % (all + 30.0) as f64) as f32; let (bottom, x) = (60.0 + way, x0 - way * 0.2); let stop = line(x, cy) - 13.0; if bottom - l > stop { continue; } let strong = seen * d.seen * ((bottom as f64 - 92.0) / 46.0).clamp(0.0, 1.0); if strong < 0.02 { continue; }
        let b = art::made(&format!("blade drop{}{:x}", l as i32, color.0), px(l * 0.2 + 3.0, s), px(l, s), |g| { g.scale(s.k, s.k); let f = Brush::line(rc(0.0, -1.0, l, l + 2.0), color.fade(0.1), color, 90.0); g.draw_line(&Pen::of(&f, if wild { 1.1 } else { 0.85 }), l * 0.2 + 1.5, 0.0, 1.5, l); });
        let top = c.p(bottom - l); let high = (c.p(bottom.min(stop)) - top).min(b.h); if high > 0 { c.part(&b, c.p(x), top, Rect::new(0, 0, b.w, high), strong); }
    }
}
/// A shape that leans to the right, like everything here.
fn lean(r: RectF, by: f32) -> Path { let p = Path::new(); let (right, low) = (r.X + r.Width, r.Y + r.Height); p.polygon(&[pt(r.X + by, r.Y), pt(right, r.Y), pt(right - by, low), pt(r.X, low)]); p }
fn by(high: f32, k: f32) -> f32 { (11.0 * k).min(high * 0.2) }

impl Blade {
    pub fn new() -> Blade {
        let b = Base { small: "font-blade.ttf", large: "font-blade-large.ttf", size: 1.1, large_size: 1.1, corner: 3.0, knob: 42.0, edge: 22.0, title_size: 13.0, title_gap: 2.6, modes: [rc(22.0, 46.0, 94.0, 40.0), rc(120.0, 46.0, 80.0, 40.0), rc(204.0, 46.0, 70.0, 40.0)], mode_side: [0.0; 3], mode_size: 15.4,
            stage: rc(0.0, 88.0, 440.0, 320.0), words: rc(22.0, 110.0, 394.0, 102.0), word_side: 0.0, word_size: 57.0, note: rc(97.0, 415.0, 321.0, 52.0), note_side: 1.0, note_size: 16.4, tab_size: 14.6, facts: [step(22.0, 419.0, 88.0), step(180.0, 357.0, 130.0), step(328.0, 295.0, 110.0)], start: rc(22.0, 668.0, 197.0, 46.0), second: rc(221.0, 668.0, 197.0, 46.0), ..Base::new("Blade") };
        Blade { b, large: Cell::new(NEW), little: Cell::new(NEW) }
    }
}
fn follow(h: &Cell<Hand>, s: &Scene) -> Hand {
    let (mut one, mut two) = (0.0, 0.0); let back = s.flash * s.flash * (3.0 - 2.0 * s.flash); let mut n = h.get();
    if s.mode == 0 { one = match s.act { Act::Run => 0.045 + 0.955 * s.level, Act::Off | Act::Pause => 0.0, _ => 0.045 }; } else if matches!(s.act, Act::Done | Act::Tape) { (one, two) = (1.0, 1.0); } else if s.act == Act::Play { one = (0.03 + 0.97 * s.swept).max(back); two = (0.03 + 0.97 * (s.swept - 0.13).max(0.0)).max((1.6 * back).min(1.0)); }
    let past = s.turn - n.at; if s.still || n.mode != s.mode as i32 || !(0.0..=0.6).contains(&past) { n.one = one; n.two = two; } else { let part = 1.0 - (-9.0 * past).exp(); n.one += (one - n.one) * part; n.two += (two - n.two) * part; } n.at = s.turn; n.mode = s.mode as i32; h.set(n); n
}
impl Look for Blade {
    fn b(&self) -> &Base { &self.b }
    fn colors(&self) -> Ink { let (back, text) = (hex(0x0b0d11), hex(0xe4eaee)); Ink { back, panel: hex(0x171c21), line: hex(0x343f47), text, dim: hex(0x8c99a3), jade: hex(0xf0964e), violet: hex(0xb9c4d4), qi: hex(0x5fb4c8), physique: hex(0xb4bfc7), gold: hex(0xf2a763), good: hex(0x8fc7a2), bad: hex(0xff7d63), warn: hex(0xe39a6a), paper: mix(back, text, 0.035) } }
    fn cult(&self, cold: bool) -> Color { hex(if cold { 0x8fd3e2 } else { 0xdfe6ea }) }
    fn deep(&self, mode: usize) -> Color { hex(if mode == 2 { 0xb7c2d0 } else if ink::cold() { 0x8fd3e2 } else { 0xdfe6ea }) }
    /// To stop a recording.
    fn tape(&self) -> Color { hex(0xc8452f) }
    fn rest(&self) -> Color { hex(0xc3ccd2) }
    fn forget(&self) { self.large.set(NEW); self.little.set(NEW); }

    // ---- What does not move

    fn sky(&self, s: &Scene) -> String { if s.mode == 2 { return if matches!(s.act, Act::Off | Act::Stop) { "echo idle" } else { "echo" }.into(); } match s.act { Act::Off => "idle", Act::Pause => "rest", Act::Stop => "alarm", _ if s.cold => "qi", _ => "steel" }.into() }
    fn ground(&self, g: &Graphics, s: &Scene) {
        let sky = self.sky(s); let cy = middle(s.mode); air(g, s, &tone(&sky), cy);
        if s.mode == 2 {
            // Still water below the blade.
            soft(g, s, rc(0.0, 150.0, 440.0, 330.0), hex(0x59636f), |x, y| { let t = across(x, y, cy); 0.15 * fall((t - 26.0) / 7.0) * (1.0 - fall((t - 100.0) / 22.0)) }); let was = g.save(); turned(g, cy); g.line(hex(0xdfe6f0).fade(if sky == "echo" { 0.28 } else { 0.15 }), 0.9, -340.0, 25.0, 260.0, 25.0); g.restore(was);
        } else { soft(g, s, rc(0.0, 150.0, 440.0, 270.0), BLACK, |x, y| { let (a, t) = (lengthwise(x, y, cy), across(x, y, cy)); 0.72 * fall((t - 4.0) / 8.0) * (1.0 - fall((t - 31.0) / 9.0)) * (1.0 - fall((a - 205.0) / 14.0)) }); }
        if sky.ends_with("idle") { if s.mode == 2 { echo(s, 0.0, 0.34, |b, x, y, r| g.stamp_part(b, x, y, r, 1.0)); } g.stamp(&closed(s), 0, px(cy - 130.0, s), if s.mode == 2 { 0.75 } else { 0.72 }); return; }
        // During an alarm it lies in front of a light that beats.
        if sky == "alarm" { return; } place(g, s, if sky == "qi" { "sword-qi" } else { "sword-steel" }, -122.0, -120.0, 330.0, 200.0, cy); if sky != "rest" { return; }
        // Tied, and every drop hangs still.
        let (b, x, y) = scabbard(s, "steel", cy, 100.0); g.stamp(&b, x, y, 1.0); place(g, s, "cord", 5.0, -82.0, 150.0, 138.0, cy); let w = self.b.words;
        let mut r = Dice::new(3); for _ in 0..62 { let (x, y, seen) = (r.below(440) as f32, r.between(92, 340) as f32, 0.2 + r.part() * 0.2); if y < line(x, cy) - 26.0 { let over = x >= w.X && y >= w.Y && y < w.Y + w.Height && x < 230.0; g.fill_ellipse(&Brush::solid(hex(0xcfdbe3).fade(seen * if over { 0.5 } else { 1.0 })), rc(x - 1.0, y - 1.9, 2.0, 3.8)); } }
    }
    /// The settings: only the scabbard, nobody holds the sword.
    fn setup(&self, g: &Graphics, s: &Scene) {
        const CY: f32 = 776.0; const M: f32 = 190.0; soft(g, s, rc(0.0, 640.0, 440.0, 98.0), BLACK, |x, y| { let (a, t) = (lengthwise(x, y, CY), across(x, y, CY)); 0.6 * fall((t - 8.0) / 8.0) * (1.0 - fall((t - 34.0) / 9.0)) * (1.0 - fall((a - M as f64) / 8.0)) });
        let (b, x, y) = scabbard(s, "steel", CY, M as f64); g.stamp(&b, x, y, 0.4); let was = g.save(); turned(g, CY); let r = rc(M - 4.0, -18.0, 8.0, 36.0); g.fill_ellipse(&Brush::solid(hex(0x06080b)), r); g.draw_ellipse(&Pen::new(hex(0x67727b), 1.0), r); g.restore(was);
    }

    // ---- What moves

    fn pace(&self, s: &Scene) -> i32 { match s.act { Act::Off => 0, _ if s.mini && !matches!(s.act, Act::Seek | Act::Stop) && s.flash <= 0.0 => 100, Act::Pause => 90, _ => 50 } }
    fn moves(&self, c: &Canvas, s: &Scene) {
        let sky = self.sky(s); let air = tone(&sky); let cy = middle(s.mode); let h = follow(&self.large, s); if s.act == Act::Off { return; } let (m, slim) = (100.0 - WAY * h.one, sky == "qi");
        if s.mode == 2 {
            if s.act == Act::Stop { halo(c, s, ink().warn, MID + 100.0 * ALONG, cy - 100.0 * UP, 80.0, 0.25 + 0.4 * s.beat(1.6)); return; } rain(c, s, air.drop, cy, 34, 0.26, false);
            if s.act == Act::Tape {
                // The one that is drawn now is not there yet: its outline gets brighter with each second of a minute.
                let l = part(s, "echo-line", 420.0, 244.0); let (x, y, cut) = (c.p(MID - 222.0), c.p(cy - 72.0), l.w - (l.w as f64 * ((s.ms % 60000) as f64 / 60000.0)) as i32); c.put(&l, x, y, 0.3 + 0.12 * s.beat(2.0)); c.part(&l, x + cut, y, Rect::new(cut, 0, l.w - cut, l.h), 0.9);
            } else { echo(s, h.two, 0.62, |b, x, y, r| c.part(b, x, y, r, 1.0)); }
        } else if s.act == Act::Stop {
            let beat = s.beat(5.0); let (x, y) = (MID + 95.0 * ALONG, cy - 95.0 * UP); rain(c, s, air.drop, cy, 90, 0.46, true); halo(c, s, hex(0xff4a2c), x, y, 128.0, 0.45 + 0.5 * beat); c.put(&part(s, "sword-red", 152.0, 130.0), c.p(MID + 56.0), c.p(cy - 120.0), 1.0);
            let (b, bx, by) = scabbard(s, "red", cy, m); c.put(&b, bx, by, 1.0); halo(c, s, hex(0xff6a4a), x, y, 34.0, 0.25 + 0.55 * beat); hang(c, s, false, cy); return;
        } else if s.act == Act::Pause {
            hang(c, s, false, cy); if s.level >= 0.999 { return; } let was = c.g.save(); turned(&c.g, cy);
            // What is left of the pause, as a line on the scabbard.
            c.g.line(ink().warn.fade(0.22), 1.6, -232.0, -17.0, -8.0, -17.0); c.g.line(ink().warn, 1.8, -232.0, -17.0, -232.0 + 224.0 * s.level as f32, -17.0); c.g.restore(was); return;
        } else { rain(c, s, air.drop, cy, 60, if slim { 0.32 } else { 0.3 }, false); }
        if h.one > 0.02 { shine(c, s, slim, cy, m, if slim { 0.72 } else { 0.6 } + 0.28 * s.flash); } let (b, x, y) = scabbard(s, if slim { "qi" } else { "steel" }, cy, m); c.put(&b, x, y, 1.0); hang(c, s, slim, cy); let edge = if slim { -9.5 } else { -12.5 };
        if s.act == Act::Seek { let way = s.turn * 0.5 % 1.0; gleam(c, s, cy, -250.0 + 335.0 * way, -16.5, 0.75 * (PI * way).sin(), true); }
        else if s.flash > 0.0 && s.act != Act::Tape { let (way, from) = (1.0 - s.flash, m + 8.0); if GUARD - from > 20.0 { gleam(c, s, cy, from + (GUARD - 12.0 - from) * way, edge, (PI * (way * 1.05 + 0.02).min(1.0)).sin() * 0.95, false); } }
        else if s.act == Act::Done { let way = s.turn * 0.22 % 1.0; gleam(c, s, cy, m + 8.0 + (GUARD - 20.0 - m) * way, edge, 0.8 * (PI * way).sin(), false); }
    }
    fn say(&self, c: &Canvas, s: &Scene) {
        let small = if s.alarm { hex(0xf7b3a4) } else if s.act == Act::Tape { ink().bad } else if self.sky(s) == "qi" { hex(0xbfe3ea) } else { hex(0xcbd6dd) };
        c.put(&self.b.said(s, 0, if s.act == Act::Off { mix(ink().text, ink().dim, 0.2) } else { WHITE }, small, if s.mode == 0 { 388.0 } else { 330.0 }), c.p(self.b.words.X), c.p(self.b.words.Y), 1.0);
    }

    // ---- The small window

    /// A piece of the sky, cut off along a slanted line.
    fn bar(&self, g: &Graphics, s: &Scene) { let sky = self.sky(s); let of = tone(&sky); g.fill_poly(&Brush::line(rc(-1.0, -1.0, 62.0, 58.0), of.high, of.deep, 125.0), &[pt(0.0, 0.0), pt(58.0, 0.0), pt(45.0, 56.0), pt(0.0, 56.0)]); g.line(if sky == "alarm" { ink().bad } else if sky.starts_with("idle") { ink().dim } else { ink::own(s.mode) }.fade(0.75), 1.2, 58.0, 0.0, 45.0, 56.0); }
    fn tiny(&self, c: &Canvas, s: &Scene) {
        let (g, sky, i) = (&c.g, self.sky(s), ink()); let h = follow(&self.little, s); let was = g.save(); g.translate(22.0, 25.0).rotate(-48.0); let seen = if s.act == Act::Off { 0.62 } else { 1.0 }; let (slim, red) = (sky == "qi", sky == "alarm"); let (hilt, wide) = (8.0f32, if slim { 2.6 } else { 3.3 }); let m = (hilt as f64 - 1.5 - 28.0 * h.one) as f32; let metal = hex(if red { 0xd9b1a6 } else if slim { 0x9fd2dc } else { 0xb4c0c8 }).fade(seen);
        if s.mode == 2 { let tape = s.act == Act::Tape; let p = Pen::new(if tape { i.bad.fade(0.5 + 0.4 * s.beat(2.0)) } else { i.text.fade(0.28) }, 1.3); let p = if tape { p.dashes(&[2.4, 1.6]) } else { p }; g.draw_line(&p, -26.0, 9.0, 20.0, 9.0); g.draw_line(&p, 6.0, 5.5, 6.0, 12.5); }
        if m < hilt { g.slab(hex(if red { 0xff9a7c } else if slim { 0xa5e3ef } else { 0xe2e9ee }), m, -wide, hilt - m, wide); g.slab(hex(if red { 0xc8442c } else if slim { 0x2f6e80 } else { 0x66747f }), m, 0.0, hilt - m, wide); }
        let dark = hex(0x0c1013); g.slab(dark, -29.0, -4.4, m + 29.0, 8.8); g.line(hex(if slim { 0x79b3c0 } else { 0x8a98a3 }).fade(seen), 0.9, -29.0, -4.2, m, -4.2); g.slab(metal, m - 4.4, -5.0, 4.6, 10.0); g.slab(metal, hilt, -8.4, 3.2, 16.8);
        g.slab(dark, hilt + 3.2, -2.5, 12.0, 5.0); for n in 0..4 { let x = hilt + 5.0 + 3.0 * n as f32; g.line(hex(if slim { 0x4d8492 } else { 0x64727d }).fade(seen), 1.0, x, -2.5, x + 1.4, 2.5); } if slim { g.draw_ellipse(&Pen::new(metal, 1.7), rc(hilt + 15.4, -2.7, 5.4, 5.4)); } else { g.dot(metal, hilt + 17.0, 0.0, 3.2); }
        if s.act == Act::Pause { g.line(i.warn, 1.5, 1.0, -5.0, 4.0, 5.0); g.line(i.warn, 1.5, 4.0, -5.0, 1.0, 5.0); }
        if s.act == Act::Seek { let way = s.turn * 0.6 % 1.0; g.dot(WHITE.fade(0.85 * (PI * way).sin()), (-27.0 + 32.0 * way) as f32, -4.2, 1.8); } else if s.flash > 0.0 && hilt - m > 6.0 { g.dot(WHITE.fade(0.9 * s.flash), m + (hilt - m) * (1.0 - s.flash) as f32, -wide, 2.0); } g.restore(was);
        if s.act == Act::Stop { halo(c, s, hex(0xff5a3c), 22.0 + (m + 1.0) * 0.669, 25.0 - (m + 1.0) * 0.743, 17.0, 0.3 + 0.7 * s.beat(if red { 5.0 } else { 1.6 })); }
    }
    /// Half steel and half Qi, with the edge of a blade between them.
    fn sample(&self, g: &Graphics, x: f32, y: f32, r: f32) { let d = rc(x - r, y - r, 2.0 * r, 2.0 * r); g.fill_pie(&Brush::solid(hex(0x4a5862)), d, 135.0, 180.0); g.fill_pie(&Brush::solid(hex(0x2a6675)), d, 315.0, 180.0); let n = r * 0.7071; g.fill_poly(&Brush::solid(WHITE), &[pt(x - n, y + n), pt(x + n * 0.72, y - n), pt(x + n, y - n), pt(x + n, y - n * 0.72)]); }

    // ---- The parts

    fn boxed(&self, r: RectF, k: f32) -> Path { lean(r, by(r.Height, k)) }
    /// Two halves that a cut has parted.
    fn button(&self, r: RectF, _k: f32, right: bool) -> Path { let (by, p, x2, y2) = (r.Height * 0.36, Path::new(), r.X + r.Width, r.Y + r.Height); if right { p.polygon(&[pt(r.X + by, r.Y), pt(x2, r.Y), pt(x2, y2), pt(r.X, y2)]); } else { p.polygon(&[pt(r.X, r.Y), pt(x2, r.Y), pt(x2 - by, y2), pt(r.X, y2)]); } p }
    /// A slash, and a broken one while it is off.
    fn mark(&self, g: &Graphics, x: f32, y: f32, r: f32, on: f64, _c: Color, off: Color, seen: f64) {
        let (w, h) = (r * 0.86, r * 1.25); if on < 1.0 { let p = Pen::new(off.fade(seen * (1.0 - on)), r * 0.38); g.draw_line(&p, x - w, y + h, x - w * 0.2, y + h * 0.23); g.draw_line(&p, x + w * 0.22, y - h * 0.23, x + w, y - h); } if on > 0.0 { let l = 0.5 + 0.5 * on as f32; g.line(ink().text.fade(seen * on), r * 0.56, x - w * l, y + h * l, x + w * l, y - h * l); }
    }
    fn switch(&self, g: &Graphics, right: f32, y: f32, k: f32, at: f64, c: Color, lit: bool, seen: f64) {
        let all = rc(right - 38.0 * k, y - 8.5 * k, 38.0 * k, 17.0 * k); let half = 21.0 * k; let p = lean(all, 4.0 * k); g.fill_path(&Brush::solid(ink().text.fade(0.04)), &p); g.draw_path(&Pen::new(if lit { ink().dim } else { mix(ink().line, ink().dim, 0.55) }, k), &p);
        g.fill_path(&Brush::solid(mix(hex(0x46525b), c, at).fade(seen)), &lean(rc(all.X + at as f32 * (38.0 * k - half), all.Y, half, all.Height), 4.0 * k));
    }
    fn handle(&self, g: &Graphics, x: f32, y: f32, k: f32, c: Color, on: bool, focus: bool) { if focus { g.fill_path(&Brush::solid(c.fade(0.25)), &lean(rc(x - 10.5 * k, y - 12.0 * k, 21.0 * k, 24.0 * k), 7.5 * k)); } g.fill_path(&Brush::solid(if on { WHITE } else { ink().dim }), &lean(rc(x - 6.5 * k, y - 9.0 * k, 13.0 * k, 18.0 * k), 7.0 * k)); }
    /// A cut that rises a little.
    fn under(&self, g: &Graphics, x: f32, wide: f32, y: f32, k: f32, c: Color, mode: bool) { let (low, up, thick) = if mode { (5.4 * k, k, 1.7 * k) } else { (4.2 * k, 0.6 * k, 1.5 * k) }; g.fill_poly(&Brush::solid(c), &[pt(x, y + low), pt(x + wide, y + up), pt(x + wide, y + up + thick), pt(x, y + low + thick * 0.8)]); }
    /// The chosen one has a slash at its left end.
    fn chosen(&self, g: &Graphics, r: RectF, k: f32, c: Color) { let by = by(r.Height, k); g.fill_path(&Brush::solid(c.fade(0.16)), &lean(r, by)); g.fill_path(&Brush::solid(c), &lean(rc(r.X, r.Y, by + 3.4 * k, r.Height), by)); }
}
