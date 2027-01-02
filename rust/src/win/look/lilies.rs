//! Spider lilies at night, below the controls. Each of the six is a sixth of the time until the alert, and they lose their petals one after another from the right. They are red for Physique and pale blue for Qi.
//! For the macros violet lilies stand in dark water and open one after another.
use super::*;
use crate::{picture::Rect, win::art, window::{color::{rgb, BLACK}, dice::Dice}};
use std::{cell::Cell, f64::consts::PI};

const TOP: f32 = 512.0; const HIGH: f32 = 226.0; const SHORE: f32 = 644.0; const RAD: f64 = PI / 180.0;
pub struct Lilies { b: Base, /** How much of the time is seen as left. After a gain the flowers open one after another, and not all at once. */ seen: Cell<f64>, seen_at: Cell<f64>, row: RefCell<Option<Row>>, before: RefCell<Option<Row>>, changed: Cell<f64> }
/// The colors of a flower and of the night around it. `pet`: its petals. `sky`: from the top to the ground.
#[derive(Clone)] struct Hue { name: String, pet: [Color; 4], sky: [Color; 4], sta: Color, ant: Color, vein: Color, band: Color, foot: Color }
#[allow(clippy::too_many_arguments)] fn hue(name: &str, pet: [u32; 4], sta: u32, ant: u32, vein: u32, sky: [u32; 4], band: u32, foot: u32) -> Hue { Hue { name: name.into(), pet: pet.map(hex), sky: sky.map(hex), sta: hex(sta), ant: hex(ant), vein: hex(vein), band: hex(band), foot: hex(foot) } }
impl Hue {
    /// The same flower, a part of the way to another color.
    fn to(&self, name: &str, c: Color, way: f64) -> Hue { let m = |p| mix(p, c, way); Hue { name: self.name.clone() + name, pet: self.pet.map(m), sta: m(self.sta), ant: m(self.ant), vein: m(self.vein), ..self.clone() } }
    /// The same flower in another night.
    fn at(self, night: Hue) -> Hue { Hue { sky: night.sky, band: night.band, foot: night.foot, ..self } }
}
fn body() -> Hue { hue("body", [0xc81840, 0xe8284e, 0xa80f34, 0xf5415f], 0xff8ea0, 0xffd0c4, 0xff9aa6, [0x120d1c, 0x191127, 0x4b2f66, 0x1a1028], 0x8a68ac, 0x120b1c) }
fn qi() -> Hue { hue("qi", [0x9db4e6, 0xdbe6ff, 0x7f97d2, 0xf1f5ff], 0xc9d8ff, 0xffffff, 0xffffff, [0x0d101f, 0x121831, 0x33508a, 0x101a35], 0x6d92cf, 0x0b1022) }
fn violet() -> Hue { hue("violet", [0xa457cf, 0xc983ea, 0x7d3aa8, 0xe2aef8], 0xdcb0f2, 0xffffff, 0xf6dcff, [0x0e0b18, 0x151024, 0x3a2a5c, 0x0d0a18], 0x6f5a9e, 0x0b0814) }
fn dark() -> Hue { hue("dark", [0x5a4a6c, 0x6d5c80, 0x46385a, 0x7d6c90], 0x7c6d90, 0x94869f, 0x8f80a0, [0x0f0c16, 0x15111e, 0x2c2439, 0x120e1a], 0x5b4d70, 0x0e0b15) }
fn alarm() -> Hue { Hue { name: "alarm".into(), sky: [0x140b18, 0x1c0f1f, 0x5a1c3a, 0x1a0b18].map(hex), band: hex(0x8f3152), foot: hex(0x13080f), ..body() } }
fn faint() -> Hue { let v = violet(); v.to("faint", v.sky[2], 0.36) }
const NIGHT: Color = rgb(8, 6, 16); const STALK: Color = rgb(45, 64, 56); const FAR: Color = rgb(43, 36, 64);

// ---- The flowers. They are drawn once for each step and size, and then only copied.

fn bend(a: PointF, b: PointF, c: PointF, d: PointF, n: usize) -> Vec<PointF> { (0..=n).map(|i| { let t = i as f32 / n as f32; let u = 1.0 - t; let (p, q, r, s) = (u * u * u, 3.0 * u * u * t, 3.0 * u * t * t, t * t * t); pt(p * a.X + q * b.X + r * c.X + s * d.X, p * a.Y + q * b.Y + r * c.Y + s * d.Y) }).collect() }
/// A stroke along these points. `half`: half of its width at each part of the way.
fn stroke(g: &Graphics, b: &Brush, l: &[PointF], half: impl Fn(f64) -> f64) {
    let n = l.len() - 1; let mut all = vec![PointF::default(); 2 * n + 2];
    for i in 0..=n { let (a, c) = (l[i.saturating_sub(1)], l[n.min(i + 1)]); let (dx, dy) = ((c.X - a.X) as f64, (c.Y - a.Y) as f64); let d = (dx * dx + dy * dy).sqrt(); let w = half(i as f64 / n as f64) / if d == 0.0 { 1.0 } else { d }; let (x, y) = (l[i].X as f64, l[i].Y as f64); all[i] = at(x - dy * w, y + dx * w); all[2 * n + 1 - i] = at(x + dy * w, y - dx * w); }
    g.fill_whole(b, &all);
}
fn lean(a: PointF, b: PointF, way: f64) -> PointF { at(a.X as f64 + (b.X - a.X) as f64 * way, a.Y as f64 + (b.Y - a.Y) as f64 * way) }
fn at(x: f64, y: f64) -> PointF { pt(x as f32, y as f32) }
fn oval(g: &Graphics, c: Color, p: PointF, rx: f64, ry: f64, turn: f64) { let was = g.save(); g.translate(p.X, p.Y).rotate(turn as f32); g.fill_ellipse(&Brush::solid(c), rc(-rx as f32, -ry as f32, 2.0 * rx as f32, 2.0 * ry as f32)); g.restore(was); }
/// A lily from the side: seven small flowers on one stalk. `keep`: how many of them still have their petals, from the left. `open`: 0 is a bud.
#[allow(clippy::too_many_arguments)] fn side(g: &Graphics, cx: f32, cy: f32, r: f32, p: &Hue, keep: i32, seed: i32, open: f64) {
    let mut q = Dice::new(seed); let mut any = |a: f64, b: f64| a + (b - a) * q.part(); let (x, y, rr) = (cx as f64, cy as f64, r as f64); let wide = 31.0 * (0.26 + 0.74 * open); let (mut petals, mut threads) = (vec![], vec![]);
    for f in 0..7 {
        let way = (-90.0 + (f - 3) as f64 * wide + any(-4.0, 4.0) * open) * RAD; let s = at(x + way.cos() * rr * 0.17, y + way.sin() * rr * 0.17); let (sx, sy) = (s.X as f64, s.Y as f64);
        for j in 0..3 {
            let a = way + ((j - 1) as f64 * 13.0 + any(-4.0, 4.0)) * RAD; let l = rr * any(1.12, 1.32) * (0.55 + 0.45 * open); let side = a.cos().abs(); let e = at(x + a.cos() * l, y + a.sin() * l - rr * 0.24 * side); let m = at(x + a.cos() * l * 0.62, y + a.sin() * l * 0.62 + rr * 0.13 * side);
            if f < keep && open > 0.3 { threads.push(bend(s, lean(s, m, 0.5), m, e, 14)); }
        }
        for j in 0..4 {
            let a = way + ((j as f64 - 1.5) * 21.0 * (0.18 + 0.82 * open) + any(-5.0, 5.0) * open) * RAD; let l = rr * any(0.74, 0.9); let to = if a.cos() >= 0.0 { 1.0 } else { -1.0 }; let b = a + to * 62.0 * RAD; let one = at(sx + a.cos() * l * 0.55, sy + a.sin() * l * 0.55); let two = at(sx + a.cos() * l * 1.12, sy + a.sin() * l * 1.12);
            let e = at(two.X as f64 + (b + to * 0.9).cos() * l * 0.34 - a.cos() * l * 0.12, two.Y as f64 + (b + to * 0.9).sin() * l * 0.34); let shut = at(sx + way.cos() * l * 1.06, sy + way.sin() * l * 1.06); let order = any(0.0, 1.0); if f < keep { petals.push((order, j as usize, bend(s, one, lean(shut, two, open), lean(shut, e, open), 18))); }
        }
    }
    // The green stalks. Without petals they are longer and end in a seed.
    for f in 0..7 {
        let a = (-90.0 + (f - 3) as f64 * wide) * RAD; let l = rr * if f < keep { 0.2 } else if keep > 0 { 0.4 } else { 0.46 }; let e = at(x + a.cos() * l, y + a.sin() * l);
        let (c, w) = if f < keep { (rgb(74, 99, 80), r * 0.05) } else { (rgb(102, 128, 106), (r * 0.028).max(1.1)) }; g.draw_line(&Pen::new(c, w).caps(Cap::Round, Cap::Round), cx, cy + 2.0, e.X, e.Y); if f >= keep { oval(g, rgb(147, 169, 130), e, rr * 0.042, rr * 0.066, a / RAD + 90.0); }
    }
    let z = (0.45 + r / 80.0).min(1.0); let n = Pen::new(p.sta.fade(0.85), 0.9 * z); for l in &threads { g.draw_lines(&n, l); oval(g, p.ant, l[l.len() - 1], 1.7 * z as f64, 1.2 * z as f64, 0.0); }
    let w = 0.052 * (1.25 - 0.25 * open); petals.sort_by(|a, b| a.0.total_cmp(&b.0)); let vein = Pen::new(p.vein.fade(0.6), 0.5);
    for (_, kind, l) in &petals { stroke(g, &Brush::solid(p.pet[*kind]), l, |t| rr * w * (PI * (t * 0.93 + 0.07).min(1.0)).sin().max(0.0).powf(0.7) + 0.25); if r > 24.0 { g.draw_lines(&vein, &l[3..16]); } }
}
#[allow(clippy::too_many_arguments)] fn stem(g: &Graphics, cx: f32, cy: f32, bx: f32, by: f32, half: f32, c: Color) { stroke(g, &Brush::solid(c), &bend(pt(bx, by), pt(bx, by - (by - cy) * 0.4), pt(cx + (bx - cx) * 0.2, cy + (by - cy) * 0.45), pt(cx, cy), 18), |_| half as f64); }
/// A lily from the front: narrow petals that roll back at their ends, some to the left and some to the right.
fn front(g: &Graphics, cx: f32, cy: f32, r: f32, p: &Hue) {
    let mut q = Dice::new(11); const N: usize = 9; let (x, y, r) = (cx as f64, cy as f64, r as f64);
    for lay in 0..2 { for k in 0..N {
        let to = if (k + lay) % 2 == 0 { 1.0 } else { -1.0 }; let a = (-90.0 + (k as f64 + lay as f64 * 0.5) * 360.0 / N as f64 + (q.part() - 0.5) * 9.0) * RAD; let l = r * if lay == 0 { 0.8 } else { 0.66 } * (0.94 + 0.12 * q.part()); let roll = r * (0.105 + 0.03 * q.part()); let turn = (190.0 + 60.0 * q.part()) * RAD; let wave = q.part() * 6.0; let bow = -to * r * 0.05;
        let mut way = vec![]; let mut add = |f: f64, s: f64| way.push(at(x + a.cos() * f - a.sin() * s, y + a.sin() * f + a.cos() * s));
        for n in 0..=20 { let t = n as f64 / 20.0; add(r * 0.04 + (l - r * 0.04) * t, bow * (PI * t * 0.5).sin()); } for n in 1..=18 { let t = n as f64 / 18.0; let (h, m) = (turn * t, roll * (1.0 - 0.45 * t)); add(l + m * h.sin() * 1.15, bow + to * (roll - m * h.cos())); }
        let (w, own) = (r * 0.06, p.pet[if lay == 0 { if k % 3 == 1 { 0 } else { 2 } } else if k % 2 == 0 { 1 } else { 3 }]);
        stroke(g, &Brush::solid(own), &way, |t| w * (PI * (t.powf(0.62) * 0.97 + 0.03).min(1.0)).sin().max(0.0).powf(0.8) * (1.0 + 0.1 * (t * 34.0 + wave).sin()) + 0.3); stroke(g, &Brush::solid(p.pet[1 - lay].fade(0.5)), &way[2..24], |t| w * 0.2 * (PI * t).sin()); g.draw_lines(&Pen::new(p.vein.fade(0.6), 0.7), &way[4..28]);
    } }
}

// ---- Kept pictures

fn clip(n: f64) -> f64 { n.clamp(0.0, 1.0) }
fn wide(r: f32) -> f32 { 2.0 * (r * 1.52).ceil() }
/// One lily with its middle at `wide / 2`, `up`. `down`: how much of its stem is there. `step`: how far it is open, 0 to 8.
fn lily(s: &Scene, p: &Hue, r: f32, seed: i32, keep: i32, step: i32, down: f32) -> Rc<Pic> {
    let w = wide(r); let up = w / 2.0; let high = up + if down > 0.0 { down } else { r * 0.85 };
    art::made(&format!("lily{}{r} {seed} {keep} {step} {down}", p.name), px(w, s), px(high, s), |g| { g.scale(s.k, s.k); if down > 0.0 { stem(g, up, up, up + if seed % 2 == 0 { 3.0 } else { -3.0 }, up + down, r * 0.03 + 0.2, STALK); } side(g, up, up, r, p, keep, seed, step as f64 / 8.0); })
}
/// The same picture upside down, for the water.
fn low(key: &str, up: &Pic) -> Rc<Pic> { art::kept(&format!("low{key} {}x{}", up.w, up.h), || up.flipped()) }
/// A soft light, bright in the middle.
fn glow(s: &Scene, w: f32, h: f32, c: Color) -> Rc<Pic> { let (w, h) = (px(w, s), px(h, s)); art::kept(&format!("glow{:x} {w}x{h}", c.0), || Pic::halo(w, h, c, &[0.0, 0.06, 0.2, 0.42, 0.6])) }
/// The dark ground, from nothing at `from` to all of it at the lower edge.
fn foot(s: &Scene, p: &Hue, from: f32) -> Rc<Pic> { let (w, h) = (px(440.0, s), px(738.0, s) - px(from, s)); art::made(&format!("foot{:x}{from}", p.foot.0), w, h, |g| { let all = rc(0.0, 0.0, w as f32, h as f32); g.fill_rect(&Brush::line(inflate(all, 1.0), p.foot.alpha(0), p.foot, 90.0), all); }) }
fn feet(c: &Canvas, s: &Scene, p: &Hue, from: f32) { c.put(&foot(s, p, from), 0, c.p(from), 1.0); }
/// Something soft: it is drawn sharp and then blurred. The places are those of the window, and `sx`, `sy` say how far it is blurred.
fn soft(to: &Graphics, s: &Scene, r: RectF, sx: f32, sy: f32, strong: f64, draw: impl Fn(&Graphics)) {
    let b = Pic::new(px(r.Width, s), px(r.Height, s)); { let g = b.graphics(); g.smooth().scale(s.k, s.k).translate(-r.X, -r.Y); draw(&g); g.flush(); } let (w, h) = (b.w as usize, b.h as usize);
    b.dots(|d| { let mut one: Vec<u8> = d.iter().flat_map(|c| c.to_le_bytes()).collect(); let mut two = vec![0u8; one.len()]; for _ in 0..3 { blur(&one, &mut two, (h, w * 4), (w, 4), sx * s.k); blur(&two, &mut one, (w, 4), (h, w * 4), sy * s.k); } for (d, c) in d.iter_mut().zip(one.chunks_exact(4)) { *d = u32::from_le_bytes([c[0], c[1], c[2], c[3]]); } });
    to.stamp(&b, px(r.X, s), px(r.Y, s), strong);
}
/// Each point becomes the mean of its neighbours in the line. Three times this looks like a lens. `lines` and `line`: how many there are, and how far it is from one to the next.
fn blur(from: &[u8], to: &mut [u8], lines: (usize, usize), line: (usize, usize), far: f32) {
    let r = ((((4.0 * far * far + 1.0) as f64).sqrt() - 1.0) / 2.0).round_ties_even() as usize; let (all, (n, step)) = (2 * r as u32 + 1, line);
    for l in 0..lines.0 { for c in 0..4 { let at = l * lines.1 + c; let mut sum: u32 = (0..r.min(n)).map(|i| from[at + i * step] as u32).sum(); for i in 0..n { if i + r < n { sum += from[at + (i + r) * step] as u32; } if i > r { sum -= from[at + (i - r - 1) * step] as u32; } to[at + i * step] = (sum / all) as u8; } } }
}
/// Mist, twice as wide as the window, and its ends fit together. `thick`: the one that covers the flowers during a pause.
fn mist(s: &Scene, c: Color, thick: bool) -> Rc<Pic> {
    type Bank = [f32; 5]; const THICK: [Bank; 7] = [[-40.0, 566.0, 330.0, 20.0, 0.34], [150.0, 602.0, 340.0, 26.0, 0.5], [-40.0, 642.0, 380.0, 28.0, 0.5], [200.0, 684.0, 300.0, 18.0, 0.3], [470.0, 580.0, 280.0, 22.0, 0.4], [560.0, 624.0, 300.0, 26.0, 0.5], [420.0, 662.0, 300.0, 24.0, 0.45]];
    const THIN: [Bank; 4] = [[-30.0, 634.0, 260.0, 16.0, 0.34], [230.0, 652.0, 260.0, 14.0, 0.34], [470.0, 640.0, 210.0, 15.0, 0.3], [640.0, 656.0, 200.0, 13.0, 0.34]]; let (y, high, all): (f32, f32, &[Bank]) = if thick { (530.0, 196.0, &THICK) } else { (600.0, 96.0, &THIN) };
    art::made(&format!("mist{:x}{thick}", c.0), px(880.0, s), px(high, s), |g| soft(g, s, rc(-60.0, 0.0, 1000.0, high), 16.0, 7.0, 1.0, |to| for r in all { for n in [-880.0, 0.0, 880.0] { to.slab(c.fade(r[4] as f64), r[0] + n, r[1] - y, r[2], r[3]); } }))
}
fn drift(c: &Canvas, b: &Pic, y: f32, way: f64, strong: f64) { let (all, w, y) = (b.w, c.p(440.0), c.p(y)); let from = ((way * c.k as f64).floor() as i32).rem_euclid(all); let first = w.min(all - from); c.part(b, 0, y, Rect::new(from, 0, first, b.h), strong); if first < w { c.part(b, first, y, Rect::new(0, 0, w - first, b.h), strong); } }
/// One picture becomes the other. In between both are there, so that nothing shines through.
#[allow(clippy::too_many_arguments)] fn turn(c: &Canvas, a: &Pic, ax: i32, b: &Pic, bx: i32, y: i32, way: f64, strong: f64) { if way < 0.97 { c.put(a, ax, y, strong * (2.0 - 2.0 * way).min(1.0)); } if way > 0.03 { c.put(b, bx, y, strong * (2.0 * way).min(1.0)); } }
/// A picture between two pixels, so that it moves smoothly.
fn glide(c: &Canvas, b: &Pic, x: f32, y: f32, strong: f64) { let at = (x * c.k) as f64; let left = at.floor() as i32; turn(c, b, left, b, left + 1, c.p(y), at - left as f64, strong); }
/// A lily that is open by a part of the way, with its middle at x, y.
#[allow(clippy::too_many_arguments)] fn bloom(c: &Canvas, s: &Scene, p: &Hue, r: f32, seed: i32, open: f64, x: f32, y: f32) {
    let at = clip(open) * 8.0; let n = (at as i32).min(7); let way = at - n as f64; let (left, top) = (x - wide(r) / 2.0, y - wide(r) / 2.0); if way > 0.97 { glide(c, &lily(s, p, r, seed, 7, n + 1, 0.0), left, top, 1.0); return; } if way < 0.03 { glide(c, &lily(s, p, r, seed, 7, n, 0.0), left, top, 1.0); return; }
    let x = c.p(left); turn(c, &lily(s, p, r, seed, 7, n, 0.0), x, &lily(s, p, r, seed, 7, n + 1, 0.0), x, c.p(top), way, 1.0);
}

// ---- What does not move

fn own(s: &Scene) -> Hue { if s.cold { qi() } else { body() } }
/// A recording, also while it waits for the game. Only what plays has a round.
fn tape(s: &Scene) -> bool { s.act == Act::Tape || s.act == Act::Seek && s.round < 1 }
/// The flowers and the night of what goes on.
fn now_(s: &Scene) -> Hue { match (s.mode, s.act) { (0, Act::Stop) => own(s).at(alarm()), (_, Act::Stop) => violet().at(alarm()), (0, Act::Off) => dark(), (0, _) => own(s), _ if tape(s) => body().at(violet()), _ => violet() } }
fn night(g: &Graphics, p: &Hue, high: f32, k: f32) {
    let all = rc(0.0, 0.0, 440.0, high); g.fill_rect(&Brush::line(inflate(all, 1.0), p.sky[0], p.sky[3], 90.0).colors(&[0.0, 0.6, 0.84, 1.0], &p.sky), all);
    // A little grain, so that the dark colors have no steps.
    let b = Pic::new(128, 128); let mut r = Dice::new(4); b.dots(|d| for c in d { *c = WHITE.alpha(r.below(6) as u8).flat(); }); for y in (0..round(high * k)).step_by(128) { for x in (0..round(440.0 * k)).step_by(128) { g.stamp(&b, x, y, 1.0); } }
}
#[allow(clippy::too_many_arguments)] fn field_(g: &Graphics, s: &Scene, p: &Hue, y: f32, r: f32, strong: f64, keep: i32, open: f64) { soft(g, s, rc(-30.0, y - 50.0, 500.0, 150.0), 2.2, 2.2, strong, |to| { let mut q = Dice::new(21); for i in 0..9 { let x = (10 + i * 53 + q.between(-10, 11)) as f32; let at = y + q.between(-12, 15) as f32; stem(to, x, at, x + q.between(-5, 6) as f32, 760.0, 1.0, FAR); side(to, x, at, r, p, keep, 60 + i, open); } }); }

// ---- What moves

const BED: [[f32; 4]; 6] = [[44.0, 622.0, 47.0, 40.0], [115.0, 592.0, 53.0, 120.0], [187.0, 628.0, 46.0, 182.0], [255.0, 588.0, 50.0, 250.0], [326.0, 624.0, 47.0, 322.0], [396.0, 598.0, 50.0, 400.0]];
/// The first moments of quiet do not count, because a gain comes only every few seconds.
fn whole(left: f64) -> f64 { (left / 0.93).min(1.0) }
/// Small lights that rise slowly.
fn motes(c: &Canvas, s: &Scene, now: f64, color: Color, n: i32, from: f64, to: f64) { if s.still || s.act == Act::Off { return; } let b = glow(s, 7.0, 7.0, mix(color, WHITE, 0.3)); for i in 0..n { let go = now * (0.05 + 0.012 * (i % 4) as f64) + i as f64 * 0.377; let t = go - go.floor(); let x = 24.0 + ((i * 157) as f64 + 61.0 * go.floor()) % 392.0 + 9.0 * (now * 0.7 + i as f64 * 2.0).sin(); glide(c, &b, x as f32, (from + (to - from) * t) as f32, (PI * t).sin()); } }
/// A light that wanders over the flowers while it looks for something.
fn wisp(c: &Canvas, s: &Scene, color: Color, x: f64, y: f64) { let (x, y) = (x as f32, y as f32); c.put(&glow(s, 64.0, 64.0, color), c.p(x - 32.0), c.p(y - 32.0), 0.75); glide(c, &glow(s, 14.0, 14.0, WHITE), x - 7.0, y - 7.0, 1.0); }
const PETAL: &str = "M -11 2 C -5 -5 5 -5 11 -1 C 6 -1 -2 0 -11 2 Z";
fn fallen(s: &Scene, p: &Hue, turn: usize) -> Rc<Pic> { art::made(&format!("petal{}{turn}", p.name), px(28.0, s), px(28.0, s), |g| { g.scale(s.k, s.k).translate(14.0, 14.0).rotate(turn as f32 * 22.5).scale(1.1, 1.1 - 0.5 * ((turn % 4) as f32 / 3.0)); g.fill_path(&Brush::solid(p.pet[turn % 2]), &Path::shape(PETAL)); }) }
/// The petals of one flower on the ground.
fn floor(s: &Scene, p: &Hue, i: i32) -> Rc<Pic> {
    art::made(&format!("floor{}{i}", p.name), px(96.0, s), px(56.0, s), |g| { g.scale(s.k, s.k); let mut q = Dice::new(90 + i); let a = Path::shape(PETAL); for n in 0..7 { let deep = n as f32 / 6.0; let was = g.save(); g.translate(q.between(14, 82) as f32, 8.0 + 38.0 * deep).rotate(q.between(-24, 25) as f32); let z = 0.8 + 0.4 * deep; g.scale(z, z * 0.62); g.fill_path(&Brush::solid(mix(p.pet[n % 2], p.foot, 0.12)), &a); g.restore(was); } })
}
/// A petal that falls down from a flower and turns. `t`: 0 to 1.
fn fall(c: &Canvas, s: &Scene, p: &Hue, t: f64, x: f64, y: f64, n: i32) { let t = t - t.floor(); let turn = 3.0 + n as f64 * 5.0 + 9.0 * t; glide(c, &fallen(s, p, turn as usize % 16), (x - 14.0 + 16.0 * (t * 7.0 + n as f64).sin() + 12.0 * t) as f32, (y - 14.0 + (702.0 - y) * (t * 0.8 + t * t * 0.2)) as f32, (t * 6.0).min((1.0 - t) * 5.0).min(1.0)); }

// ---- The macros

/// The lilies of the rounds that are over or still come, and the same upside down. `open`: the one that opens now.
struct Row { many: i32, open: i32, k: f32, up: Pic, low: Pic }
/// One lily for each round, up to ten. With more rounds each one is a tenth of all of them. Without an end each one is a round, and after ten they close and begin again.
fn many(s: &Scene) -> i32 { if s.rounds < 1 || s.rounds > 10 { 10 } else { s.rounds } }
fn ready(s: &Scene) -> f64 { let (over, now) = ((s.round - 1).max(0), clip(s.swept)); if s.rounds < 1 { (over % 10) as f64 + now } else if s.rounds > 10 { ((over as f64 + now) * 10.0 / s.rounds as f64).min(10.0) } else { (over as f64 + now).min(s.rounds as f64) } }
/// Its middle and how large it is.
fn place(n: i32, i: i32) -> (f32, f32, f32) { let gap = if n < 2 { 0.0 } else { (378.0 / (n - 1) as f32).min(78.0) }; let r = if n < 2 { 54.0 } else { (gap * 0.62).clamp(27.0, 42.0) }; (220.0 + (i as f32 - (n - 1) as f32 / 2.0) * gap, if n < 2 { 594.0 } else { (if i % 2 == 0 { 588.0 } else { 600.0 }) + (r - 27.0) * 0.2 }, r) }
fn tall(s: &Scene, p: &Hue, n: i32, i: i32, step: i32) -> Rc<Pic> { let (_, y, r) = place(n, i); lily(s, p, r, 7 + i, 7, step, SHORE - y + 1.0) }
fn lined(s: &Scene, n: i32, open: i32) -> Row {
    let high = px(SHORE, s) - px(TOP, s); let up = Pic::new(px(440.0, s), high); let (v, f) = (violet(), faint());
    { let g = up.graphics(); for i in (open + 1..n).chain(0..open.min(n)) { let b = tall(s, if i < open { &v } else { &f }, n, i, if i < open { 8 } else { 0 }); g.stamp(&b, px(place(n, i).0, s) - b.w / 2, high - b.h + 1, 1.0); } } let low = up.flipped(); Row { many: n, open, k: s.k, up, low }
}
/// What the water shows. It moves a little, more so at the lower edge.
fn mirror(c: &Canvas, low: &Pic, x: i32, now: f64, strong: f64) {
    let (top, part) = (c.p(SHORE) + 1, c.p(3.0).max(2)); let (high, k) = (low.h.min(c.p(738.0) - top), c.k as f64);
    for y in (0..high).step_by(part as usize) { let deep = y as f64 / k; let dx = (k * (0.6 + deep * 0.02) * ((deep * 0.33 + now * 1.7).sin() + 0.5 * (deep * 0.13 - now * 1.1).sin())).round_ties_even() as i32; c.part(low, x + dx, top + y, Rect::new(0, y, low.w, part.min(high - y)), strong); }
}
fn rings(c: &Canvas, s: &Scene, x: f32, wide: f32, color: Color, now: f64) { if s.act == Act::Off { return; } for n in 0..3 { let t = if s.still { (n + 1) as f64 / 4.0 } else { now * 0.3 + n as f64 / 3.0 }; let t = t - t.floor(); let w = 5.0 + wide * t as f32; c.g.draw_ellipse(&Pen::new(color.fade(0.75 * (1.0 - t)), 0.9), rc(x - w, SHORE + 2.0 - w * 0.13, 2.0 * w, w * 0.26)); } }

impl Lilies {
    pub fn new() -> Lilies {
        let b = Base { small: "font-lilies.ttf", large: "font-lilies-large.ttf", corner: 8.0, knob: 38.0, title_size: 12.4, title_gap: 2.6, modes: [rc(22.0, 46.0, 108.0, 40.0), rc(132.0, 46.0, 80.0, 40.0), rc(132.0, 46.0, 80.0, 40.0)], mode_side: [0.0; 3], mode_size: 15.6,
            words: rc(22.0, 92.0, 212.0, 100.0), word_side: 0.0, word_size: 50.0, note: rc(250.0, 102.0, 168.0, 80.0), note_side: 1.0, note_size: 15.5, facts: [Spot::below(22.0, 211.0, 0.0, 130.0), Spot::below(220.0, 211.0, 0.5, 130.0), Spot::below(418.0, 211.0, 1.0, 130.0)], tabs: 288.0, tab_size: 14.2, page: 308.0, start: rc(22.0, 464.0, 190.0, 46.0), second: rc(228.0, 464.0, 190.0, 46.0), stage: rc(0.0, TOP, 440.0, HIGH), ..Base::new("Lilies") };
        Lilies { b, seen: Cell::new(-1.0), seen_at: Cell::new(0.0), row: RefCell::default(), before: RefCell::default(), changed: Cell::new(0.0) }
    }
    fn opens(&self, s: &Scene) -> bool { s.mode == 0 && !s.still && !matches!(s.act, Act::Off | Act::Seek) && (self.seen.get() - s.level).abs() > 0.004 }
    fn left(&self, s: &Scene) -> f64 { let (past, seen) = (s.turn - self.seen_at.replace(s.turn), self.seen.get()); let n = if seen < 0.0 || s.still || !(0.0..=1.0).contains(&past) || seen > s.level { s.level } else { s.level.min(seen + past * 1.3) }; self.seen.set(n); n }
    fn bed(&self, c: &Canvas, s: &Scene, now: f64) {
        let p = now_(s); let own = if s.act == Act::Pause { p.to("pale", mix(p.sky[2], rgb(160, 138, 191), 0.35), 0.42) } else { p.clone() }; let (stop, seek) = (s.act == Act::Stop, s.act == Act::Seek); let buds = seek || s.act == Act::Off; let left = if buds { 1.0 } else { whole(self.left(s)) };
        if stop { c.put(&glow(s, 440.0, 226.0, hex(0xd0264e)), 0, c.p(TOP), if s.still { 0.6 } else { 0.15 + 0.75 * s.beat(5.0) }); } else if s.flash > 0.0 { c.put(&glow(s, 440.0, 226.0, p.pet[3]), 0, c.p(TOP), 0.38 * s.flash * s.flash); }
        let band = mist(s, p.band, false); drift(c, &band, 600.0, now * 4.5 + 20.0, 1.0); let (wx, wy) = (220.0 + 200.0 * (now * 0.62).sin(), 556.0 + 20.0 * (now * 1.37).sin());
        for (i, [x, y, r, root]) in BED.into_iter().enumerate() {
            let (r, n) = (r * if buds { 0.86 } else { 1.0 }, i as f64); let half = wide(r) / 2.0; let dx = (if stop { 0.6 } else { 1.5 } * (now * 0.75 + n * 1.1).sin()) as f32; let seed = 7 + i as i32; let edge = x.min(root) - 5.0;
            glide(c, &art::made(&format!("stem{i}"), px((x - root).abs() + 10.0, s), px(740.0 - y, s), |g| { g.scale(s.k, s.k); stem(g, x - edge, 0.0, root - edge, 745.0 - y, 1.7, STALK); }), edge + dx, y, 1.0); if buds { bloom(c, s, &own, r, seed, if seek { 0.5 * clip(1.15 - (x as f64 - wx).abs() / 90.0) } else { 0.0 }, x + dx, y); continue; }
            // Seven small flowers in each, and the last one of them fades away now.
            let keep = clip(left * 6.0 - n) * 7.0; let few = (keep as i32).min(6); let way = keep - few as f64; if !(0.03..=0.97).contains(&way) { glide(c, &lily(s, &own, r, seed, if way > 0.5 { few + 1 } else { few }, 8, 0.0), x + dx - half, y - half, 1.0); continue; }
            let at = c.p(x + dx - half); turn(c, &lily(s, &own, r, seed, few, 8, 0.0), at, &lily(s, &own, r, seed, few + 1, 8, 0.0), at, c.p(y - half), way, 1.0);
        }
        feet(c, s, &p, 650.0); if !buds { for (i, b) in BED.iter().enumerate() { let gone = 1.0 - clip(left * 6.0 - i as f64); if gone > 0.0 { c.put(&floor(s, &own, i as i32), c.p(b[0] - 48.0 + if i == 0 { 8.0 } else if i == 5 { -8.0 } else { 0.0 }), c.p(680.0), gone * 0.92); } } }
        if s.act == Act::Run && left < 1.0 && !s.still { let i = ((left * 6.0) as usize).min(5); let a = (-90.0 + ((left * 6.0 - i as f64) * 7.0 - 3.0) * 31.0) * RAD; let b = BED[i].map(|n| n as f64); for n in 0..3 { fall(c, s, &own, now / 4.2 + n as f64 / 3.0, b[0] + b[2] * 0.7 * a.cos(), b[1] + b[2] * 0.6 * a.sin(), n); } }
        if stop { if s.still { c.put(&fallen(s, &own, 14), c.p(222.0), c.p(630.0), 1.0); } else { for n in 0..2 { fall(c, s, &own, now / 5.0 + n as f64 * 0.5, if n == 0 { 236.0 } else { 90.0 }, 590.0, n + 1); } } }
        drift(c, &band, 624.0, -now * 3.0 + 300.0, 0.55); if s.act == Act::Pause { drift(c, &mist(s, hex(0xa08abf), true), 530.0, now * 6.0, 1.0); } if seek { wisp(c, s, mix(p.pet[3], WHITE, 0.35), wx, wy); } else if !stop { motes(c, s, now, p.ant, 7, 690.0, 530.0); }
    }
    fn pond(&self, c: &Canvas, s: &Scene, now: f64) {
        let p = now_(s); feet(c, s, &p, 684.0); let tape = tape(s); let rows = !tape && matches!(s.act, Act::Play | Act::Seek); let (mut n, mut i) = (1, 0); let v = violet();
        let open = if rows {
            n = many(s); let ready = ready(s); i = n.min(ready as i32); let (mut row, mut before) = (self.row.borrow_mut(), self.before.borrow_mut());
            if row.as_ref().is_none_or(|r| (r.many, r.open, r.k) != (n, i, s.k)) {
                // They fade only when all of them close and begin again.
                *before = row.take().filter(|b| !(s.still || b.open < i || b.many != n || b.k != s.k)); *row = Some(lined(s, n, i)); self.changed.set(now);
            }
            let way = if before.is_none() { 1.0 } else { clip((now - self.changed.get()) / 0.6) }; if way >= 1.0 { *before = None; }
            if let Some(r) = &*row {
                if let Some(b) = &*before { mirror(c, &b.low, 0, now, 0.42 * (1.0 - way)); mirror(c, &r.low, 0, now, 0.42 * way); } else { mirror(c, &r.low, 0, now, 0.42); }
                if i < n { let (x, y, r) = place(n, i); let strong = if s.act == Act::Seek { 0.3 } else { 0.6 + 0.15 * s.beat(1.6) } * if s.still { 1.0 } else { clip((now - self.changed.get()) / 0.6) }; let light = (r * 4.0).min(200.0); c.put(&glow(s, light, light, v.pet[1]), c.p(x - light / 2.0), c.p((y - 14.0 - light / 2.0).max(TOP)), strong); }
                if let Some(b) = &*before { turn(c, &b.up, 0, &r.up, 0, c.p(TOP), way, 1.0); } else { c.put(&r.up, 0, c.p(TOP), 1.0); }
            } ready - i as f64
        } else if s.act == Act::Off { 0.0 } else if tape { 1.0 - (-s.ms as f64 / 30000.0).exp() } else { 1.0 };
        if !rows && s.act != Act::Off { let done = s.act == Act::Done; c.put(&glow(s, 180.0, 164.0, if done { v.pet[1] } else { body().pet[1] }), c.p(130.0), c.p(TOP), if done { 0.8 } else if s.still { 0.6 } else if s.act == Act::Seek { 0.25 } else if tape { 0.45 + 0.4 * s.beat(2.0) } else { 0.15 + 0.6 * s.beat(1.6) }); }
        if i < n {
            let at = clip(open) * 8.0; let step = (at as i32).min(7); let (at, stop) = (at - step as f64, s.act == Act::Stop); let own = if rows && step == 0 { faint() } else { p.clone() }; let (x, y, r) = place(n, i); let (one, two) = if stop { let b = lily(s, &p, r, 7, 0, 8, SHORE - y + 1.0); (b.clone(), b) } else { (tall(s, &own, n, i, step), tall(s, &p, n, i, step + 1)) };
            let (left, top) = (c.p(x) - one.w / 2, c.p(SHORE) + 1 - one.h); let name = format!("{}{n} {i} {stop}", own.name); let first = low(&format!("{name}{step}"), &one); if stop || at < 0.03 { mirror(c, &first, left, now, 0.42); } else { mirror(c, &first, left, now, 0.42 * (1.0 - at)); mirror(c, &low(&format!("{name}{}", step + 1), &two), left, now, 0.42 * at); }
            if stop { c.put(&one, left, top, 1.0); } else { turn(c, &one, left, &two, left, top, at, 1.0); } rings(c, s, x, (r * 0.95).max(22.0), p.ant, now);
        }
        drift(c, &mist(s, p.band, false), 600.0, now * 4.5 + 20.0, 0.5); if s.act == Act::Seek { wisp(c, s, p.pet[3], 220.0 + 190.0 * (now * 0.62).sin(), 566.0 + 16.0 * (now * 1.37).sin()); } else if s.act != Act::Stop { motes(c, s, now, p.ant, 6, 640.0, 526.0); }
    }
}
impl Look for Lilies {
    fn b(&self) -> &Base { &self.b }
    fn colors(&self) -> Ink { Ink { back: hex(0x120e1b), panel: hex(0x1d1629), line: hex(0x3f3253), text: hex(0xf0e6f4), dim: hex(0xaa9cbd), jade: hex(0xf6bb52), violet: hex(0xd7a4f5), qi: hex(0xa9c4f5), physique: hex(0xf0466a), gold: hex(0xf6bb52), good: hex(0x9ed3a6), bad: hex(0xff6b88), warn: hex(0xffa98c), paper: hex(0x100e1c) } }
    fn cult(&self, cold: bool) -> Color { hex(if cold { 0xa8c4ff } else { 0xff5c7c }) }
    fn deep(&self, mode: usize) -> Color { hex(if mode == 2 { 0x77399f } else if ink::cold() { 0x3f62ab } else { 0xb81c42 }) }
    fn rest(&self) -> Color { hex(0x594a6d) }
    fn forget(&self) { self.row.take(); self.before.take(); self.seen.set(-1.0); }

    fn sky(&self, s: &Scene) -> String {
        if s.mode == 0 { return match s.act { Act::Off => "dark".into(), a => own(s).name + match a { Act::Stop => " stop", Act::Pause => " pause", Act::Seek => " seek", _ => "" } }; }
        format!("water {}", if tape(s) { "tape" } else { match s.act { Act::Stop => "stop", Act::Play | Act::Seek => "row", Act::Done => "done", _ => "off" } })
    }
    fn ground(&self, g: &Graphics, s: &Scene) {
        let (p, stop) = (now_(s), s.act == Act::Stop); night(g, &p, 738.0, s.k); if s.mode == 0 { field_(g, s, &p, 606.0, 21.0, 0.32, if stop { 0 } else { 7 }, if matches!(s.act, Act::Off | Act::Seek) { 0.0 } else { 1.0 }); return; }
        let water = if stop { [0x3a1530, 0x1a0c1a, 0x0b060c] } else { [0x2a1f45, 0x130e22, 0x080610] }.map(hex); g.fill_rect(&Brush::line(rc(0.0, SHORE - 1.0, 440.0, 96.0), BLACK, BLACK, 90.0).colors(&[0.0, 0.25, 1.0], &water), rc(0.0, SHORE, 440.0, 738.0 - SHORE));
        if self.sky(s) != "water row" {
            // Others stand far away at the shore.
            let v = violet(); let far = |to: &Graphics| for (i, x) in [20.0, 66.0, 118.0, 322.0, 372.0, 420.0].into_iter().enumerate() { let y = SHORE - 44.0 + (i % 2 * 9) as f32; stem(to, x, y, x, SHORE, 1.0, FAR); side(to, x, y, 19.0, &v, if stop { 0 } else { 7 }, 60 + i as i32, 1.0); };
            soft(g, s, rc(-30.0, SHORE - 90.0, 500.0, 90.0), 2.2, 2.2, 0.36, far); soft(g, s, rc(-30.0, SHORE, 500.0, 90.0), 3.0, 1.6, 0.2, |to| { to.translate(0.0, 2.0 * SHORE).scale(1.0, -1.0); far(to); });
        }
        g.fill_rect(&Brush::line(rc(-1.0, 0.0, 442.0, 1.0), BLACK, BLACK, 0.0).colors(&[0.0, 0.5, 1.0], &[p.band.fade(0.25), p.band.fade(0.9), p.band.fade(0.25)]), rc(0.0, SHORE - 0.5, 440.0, 1.0));
    }
    fn setup(&self, g: &Graphics, s: &Scene) { let d = dark(); night(g, &d, 738.0, s.k); field_(g, s, &d, 694.0, 23.0, 0.4, 7, 1.0); g.stamp(&foot(s, &d, 664.0), 0, px(664.0, s), 1.0); }

    fn pace(&self, s: &Scene) -> i32 { match s.act { Act::Off => 0, Act::Done if s.flash <= 0.0 => 0, _ if self.opens(s) => 33, Act::Stop => if s.mode == 0 { 50 } else { 100 }, Act::Seek => 50, Act::Play | Act::Tape => 66, Act::Run if s.level < 0.93 => 60, _ => 100 } }
    fn moves(&self, c: &Canvas, s: &Scene) { let now = if matches!(s.act, Act::Off | Act::Done) { 0.0 } else { s.turn }; if s.mode == 0 { self.bed(c, s, now); } else { self.pond(c, s, now); } }

    // ---- The words, the small window and the parts

    fn say(&self, c: &Canvas, s: &Scene) { let i = ink(); let w = self.b.words; c.put(&self.b.said(s, 0, if s.color == i.text { WHITE } else if s.color == i.dim { mix(i.dim, WHITE, 0.75) } else { s.color }, if s.alarm { i.bad } else { hex(0xd6c8e2) }, w.Width - 2.0), c.p(w.X), c.p(w.Y), 1.0); }
    fn bar(&self, g: &Graphics, s: &Scene) { let p = now_(s); night(g, &p, 68.0, s.k); if s.mode != 2 { return; } let b = rc(-1.0, 0.0, 92.0, 1.0); g.fill_rect(&Brush::line(b, NIGHT, NIGHT.alpha(0), 0.0), rc(0.0, 42.0, 90.0, 14.0)); g.fill_rect(&Brush::line(b, p.band, p.band.alpha(0), 0.0), rc(0.0, 41.5, 90.0, 1.0)); }
    fn tiny(&self, c: &Canvas, s: &Scene) {
        let p = now_(s); let now = if s.act == Act::Off { 0.0 } else { s.turn }; let stop = s.act == Act::Stop; if stop { c.put(&glow(s, 48.0, 48.0, hex(0xe02a54)), 0, 0, if s.still { 0.7 } else { 0.2 + 0.8 * s.beat(if s.mode == 0 { 5.0 } else { 1.6 }) }); } else if s.flash > 0.0 { c.put(&glow(s, 48.0, 48.0, p.pet[3]), 0, 0, 0.6 * s.flash); }
        let (water, buds) = (s.mode == 2, matches!(s.act, Act::Off | Act::Seek)); let (r, y) = if water { (14.5, 23.0) } else { (15.5, 26.0) }; let down = if water { 38.0 } else { 48.0 } - y; let half = wide(r) / 2.0; let (x, top) = (c.p(24.0 - half), c.p(y - half)); let own = if s.act == Act::Pause { p.to("pale", p.sky[2], 0.4) } else { p };
        if water || buds {
            let open = 8.0 * match s.act { Act::Off => 0.0, _ if water && tape(s) => 1.0 - (-s.ms as f64 / 30000.0).exp(), Act::Seek => 0.25 + 0.25 * (now * 2.4).sin(), Act::Play => clip(s.swept), _ => 1.0 }; let (n, keep) = ((open as i32).min(7), if stop { 0 } else { 7 }); let way = open - n as f64; let (one, two) = (lily(s, &own, r, 8, keep, n, down), lily(s, &own, r, 8, keep, n + 1, down));
            if water { let b = if way < 0.5 { &one } else { &two }; c.put(&low(&format!("small{}{keep} {}", own.name, if way < 0.5 { n } else { n + 1 }), b), x, c.p(38.0), 0.4); } turn(c, &one, x, &two, x, top, way, 1.0);
        } else { let keep = if stop { 0.0 } else { 7.0 * whole(s.level) }; let n = (keep as i32).min(6); turn(c, &lily(s, &own, r, 8, n, 8, down), x, &lily(s, &own, r, 8, n + 1, 8, down), x, top, keep - n as f64, 1.0); }
    }
    fn sample(&self, g: &Graphics, x: f32, y: f32, r: f32) { front(g, x, y, r * 1.12, &body()); }
    /// A small flower. When it is off, one petal is left, and another lies beside it.
    fn mark(&self, g: &Graphics, x: f32, y: f32, r: f32, on: f64, _c: Color, off: Color, seen: f64) {
        let k = r / 5.4; if on < 1.0 { let c = off.fade(seen * (1.0 - on)); let p = Pen::new(c, 1.6 * k).caps(Cap::Round, Cap::Round); g.draw_lines(&p, &leaf(x, y, 2, k)); g.dot(c, x, y, 1.7 * k); g.draw_line(&p, x + 1.8 * k, y - 3.4 * k, x + 5.0 * k, y - 5.6 * k); }
        for n in 0..5 { let there = clip(on * 5.0 - n as f64); if there > 0.0 { g.draw_lines(&Pen::new(ink().text.fade(seen * there), 2.0 * k).caps(Cap::Round, Cap::Round), &leaf(x, y, n, k)); } }
    }
    fn switch(&self, g: &Graphics, right: f32, y: f32, k: f32, at: f64, c: Color, lit: bool, seen: f64) {
        let (w, h, a, own) = (37.0 * k, 19.0 * k, at as f32, quiet(c)); let p = Path::rounded(rc(right - w, y - h / 2.0, w, h), h / 2.0); g.fill_path(&Brush::solid(own.fade(at * seen)), &p); g.draw_path(&Pen::new(if lit { ink().dim } else { mix(hex(0x67557f), own, at) }, k), &p);
        g.dot(mix(hex(0x7d6a96), ink().text, at).fade(seen), right - w + 9.5 * k + a * (w - 19.0 * k), y, (6.0 + 1.3 * a) * k);
    }
    fn slide(&self, g: &Graphics, x0: f32, x1: f32, x: f32, y: f32, k: f32, c: Color, on: bool, focus: bool) { let pen = |c| Pen::new(c, 2.4 * k).caps(Cap::Round, Cap::Round); g.draw_line(&pen(hex(0x3f3253)), x0 + k, y, x1 - k, y); g.draw_line(&pen(if on { c } else { mix(ink().dim, ink().back, 0.3) }), x0 + k, y, x, y); self.handle(g, x, y, k, c, on, focus); }
    /// A stroke that is thin at both ends, like a petal.
    fn under(&self, g: &Graphics, x: f32, wide: f32, y: f32, k: f32, c: Color, _mode: bool) { let m = y + 2.6 * k; let p = Path::new(); p.bezier(x, m, x + wide * 0.25, m - 2.6 * k, x + wide * 0.75, m - 2.6 * k, x + wide, m - 0.6 * k).bezier(x + wide, m - 0.6 * k, x + wide * 0.75, m - 0.5 * k, x + wide * 0.25, m, x, m + 1.5 * k).close(); g.fill_path(&Brush::solid(c), &p); }
    /// The first name begins at the left edge, the last one ends at the right edge.
    fn mode(&self, g: &Graphics, mode: usize, name: &str, wide: f32, k: f32, lit: bool, over: bool, state: i32, own: Color, lamp: Color) {
        let size = self.b.mode_size * k; let long = ink::wide(name, size); let x = (wide - if mode == 2 { 14.0 * k } else { 0.0 } - long) * mode as f32 / 2.0; ink::say(g, name, size, if lit || over { ink().text } else { ink().dim }, x, 17.0 * k, 0.0); if lit { self.under(g, x, long, 28.5 * k, k, own, true); } if state > 0 { light(g, x + long + 8.0 * k, 17.5 * k, k, lamp); }
    }
    fn field(&self, g: &Graphics, r: RectF, k: f32, line: Color, thick: f32, fill: f64, with: Color) { let p = self.boxed(r, k); g.fill_path(&Brush::solid(ink().paper), &p); if fill > 0.0 { g.fill_path(&Brush::solid(with.fade(fill)), &p); } g.draw_path(&Pen::new(line, thick * k), &p); }
    fn chosen(&self, g: &Graphics, r: RectF, k: f32, c: Color) { g.fill_path(&Brush::solid(c.fade(0.22)), &Path::rounded(r, 6.0 * k)); }
    fn button(&self, r: RectF, k: f32, _right: bool) -> Path { Path::rounded(r, 10.0 * k) }
}
fn leaf(x: f32, y: f32, n: i32, k: f32) -> Vec<PointF> { let a = n as f64 * 72.0 * RAD - PI / 2.0; let (c, k) = (pt(x, y), k as f64); let of = |r: f64, a: f64| at(x as f64 + r * k * a.cos(), y as f64 + r * k * a.sin()); let (m, e) = (of(4.0, a - 0.36), of(5.6, a)); bend(c, lean(c, m, 0.67), lean(e, m, 0.67), e, 6) }
/// The color of a switch: that of what goes on, but quiet.
fn quiet(c: Color) -> Color { hex(if c == hex(0xff5c7c) { 0x7a3f8e } else if c == hex(0xa8c4ff) { 0x4a6cb4 } else if c == ink().jade { 0xa86c1c } else if c == ink().violet { 0x77399f } else { 0x5f5075 }) }
