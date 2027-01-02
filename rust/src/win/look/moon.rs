//! Night: a moon, red for Physique and silver for Qi. It is full right after a gain, and a shadow covers it until the alert goes out. For the macros the sun behind it makes a ring.
use super::*;
use crate::{picture::Rect, win::art, window::color::rgb};
use std::f64::consts::PI;

pub struct Moon { b: Base, /** The shadow with its soft edge. It is the same for some seconds, so it is kept: for how much of the moon, and at which scale. */ veil: RefCell<Option<(i32, f32, Rc<Pic>, Rc<Pic>)>> }
const CORE: PointF = pt(220.0, 212.0); const R: f32 = 118.0; const FRONT_AT: f32 = 230.0;
/// Right after a gain the moon stays whole for a moment.
const WHOLE: f64 = 0.94;
fn round_(r: f32) -> RectF { rc(CORE.X - r, CORE.Y - r, 2.0 * r, 2.0 * r) }
/// What two circles share: the part of the moon that lies in the shadow.
fn shade(a: PointF, ra: f32, b: PointF, rb: f32) -> Path {
    let p = Path::new(); let (dx, dy, fa, fb) = ((b.X - a.X) as f64, (b.Y - a.Y) as f64, ra as f64, rb as f64); let d = (dx * dx + dy * dy).sqrt(); if d >= fa + fb { return p; }
    if d <= (fa - fb).abs() { let (r, m) = if ra < rb { (ra, a) } else { (rb, b) }; p.ellipse(rc(m.X - r, m.Y - r, 2.0 * r, 2.0 * r)); return p; }
    let way = dy.atan2(dx).to_degrees(); let x = (d * d + fa * fa - fb * fb) / (2.0 * d); let one = (x / fa).clamp(-1.0, 1.0).acos().to_degrees(); let two = ((d - x) / fb).clamp(-1.0, 1.0).acos().to_degrees();
    p.arc(a.X - ra, a.Y - ra, 2.0 * ra, 2.0 * ra, (way - one) as f32, (2.0 * one) as f32).arc(b.X - rb, b.Y - rb, 2.0 * rb, 2.0 * rb, (way + 180.0 - two) as f32, (2.0 * two) as f32).close(); p
}
/// Where the shadow stands. `full`: how much of the moon is left. A thin crescent stays.
fn shadow(full: f64) -> PointF { let far = 17.0 + 226.0 * (full / WHOLE).min(1.0).powf(0.8); pt((CORE.X as f64 + far * 0.87) as f32, (CORE.Y as f64 - far * 0.49) as f32) }
fn veiled(s: &Scene) -> bool { s.mode == 0 && !matches!(s.act, Act::Off | Act::Seek) && s.level < WHOLE }
impl Moon {
    pub fn new() -> Moon { Moon { b: Base { modes: [rc(22.0, 46.0, 112.0, 40.0), rc(136.0, 46.0, 80.0, 40.0), rc(136.0, 46.0, 80.0, 40.0)], mode_side: [0.0; 3], size: 1.06, large_size: 1.12, ..Base::new("Moon") }, veil: RefCell::default() } }
    /// The roof and who stands on it: the guard, or the guard and a shadow of him. Nobody while the watch is off.
    fn front(&self, s: &Scene) -> Rc<Pic> {
        let (gone, dark) = (s.mode == 0 && s.act == Act::Off, self.sky(s) == "dark"); let rim = mix(if dark { ink().dim } else { ink::own(s.mode) }, WHITE, 0.15).fade(if dark { 0.4 } else { 0.6 });
        art::made(&format!("front{}{gone}{:x}", s.mode, rim.0), px(440.0, s), px(170.0, s), |g| {
            g.scale(s.k, s.k).translate(0.0, -FRONT_AT); let black = rgb(6, 5, 6); let b = Brush::line(rc(0.0, 280.0, 440.0, 112.0), black, ink().back, 90.0).blend(&[0.0, 0.5, 1.0], &[0.0, 0.15, 1.0]); g.clip(rc(0.0, 281.0, 440.0, 110.0)); g.fill_path(&b, &art::shape(art::ROOF, 0.0, 0.0, 1.0)); g.unclip();
            g.draw_path(&Pen::new(rim, 0.9), &art::shape(art::RIM, 0.0, 0.0, 1.0)); if gone { return; }
            if s.mode == 2 { g.fill_path(&Brush::solid(rgb(43, 46, 51).alpha(217)), &art::shape(art::GUARD, 186.0, 333.0, 1.02).whole()); } g.fill_path(&Brush::solid(black), &art::shape(art::GUARD, 268.0, 331.0, 1.06).whole());
        })
    }
    /// The shadow as a picture, and the same as a mask in the size of the words.
    fn cover(&self, s: &Scene) -> (Rc<Pic>, Rc<Pic>) {
        let now = (s.level * 400.0) as i32; if let Some((at, k, p, m)) = &*self.veil.borrow() { if *at == now && *k == s.k { return (p.clone(), m.clone()); } }
        let dark = shadow(now as f64 / 400.0); let veil = Pic::new(px(246.0, s), px(246.0, s)); { let g = veil.graphics(); g.smooth().scale(s.k, s.k).translate(-97.0, -89.0); for (r, a) in [(125.0, 0.3), (122.0, 0.45), (119.0, 0.92)] { g.fill_path(&Brush::solid(rgb(9, 8, 9).fade(a)), &shade(CORE, R + 0.6, dark, r)); } g.flush(); }
        let w = self.b.words; let mask = Pic::new((w.Width * s.k).ceil() as i32, (w.Height * s.k).ceil() as i32); { let g = mask.graphics(); g.smooth().translate(-px(w.X, s) as f32, -px(w.Y, s) as f32).scale(s.k, s.k); g.fill_path(&Brush::solid(WHITE), &shade(CORE, R + 1.0, dark, 120.0)); g.flush(); }
        let (veil, mask) = (Rc::new(veil), Rc::new(mask)); *self.veil.borrow_mut() = Some((now, s.k, veil.clone(), mask.clone())); (veil, mask)
    }
    fn sky_picture(name: &str, w: i32, h: i32) -> Rc<Pic> { art::picture(&format!("{name}.jpg"), w, h) }
}
impl Look for Moon {
    fn b(&self) -> &Base { &self.b }
    fn colors(&self) -> Ink { let (back, text) = (hex(0x0a0a0b), hex(0xe9dfd0)); Ink { back, panel: hex(0x1a1718), line: hex(0x3e3536), text, dim: hex(0x9a8f85), jade: hex(0xdda94f), violet: hex(0xcfd3d8), qi: hex(0x93b6ba), physique: hex(0xc8412e), gold: hex(0xdda94f), good: hex(0x9dba72), bad: hex(0xe0604a), warn: hex(0xe08a5c), paper: mix(back, text, 0.035) } }
    fn cult(&self, cold: bool) -> Color { hex(if cold { 0x7fb0b4 } else { 0xc8412e }) }
    fn deep(&self, mode: usize) -> Color { hex(if mode == 2 { 0xd9d6ce } else if ink::cold() { 0x2f5a60 } else { 0x9c2a1e }) }

    fn sky(&self, s: &Scene) -> String {
        let own = if s.cold { "silver" } else { "red" }; if s.mode == 2 { return if s.act == Act::Off { "shadow idle".into() } else { "shadow".into() }; }
        match s.act { Act::Off => "dark".into(), Act::Pause => format!("{own} pause"), Act::Stop => format!("{own} stop"), _ => own.into() }
    }
    fn ground(&self, g: &Graphics, s: &Scene) {
        let sky = self.sky(s); let (name, more) = sky.split_once(' ').unwrap_or((&sky, "")); let b = Self::sky_picture(name, px(440.0, s), px(400.0, s)); g.to.copy(&b, 0, 0, b.rect());
        let dim = match more { "stop" => 0.42, "pause" => 0.5, "idle" => 0.45, _ => 0.0 }; if dim > 0.0 { g.slab(ink().back.fade(dim), 0.0, 0.0, 440.0, 400.0); g.flush(); }
        let f = self.front(s); g.stamp(&f, 0, px(FRONT_AT, s), 1.0); g.line(mix(ink().back, ink().line, 0.75), 1.0, 22.0, 473.5, 418.0, 473.5);
    }
    fn setup(&self, g: &Graphics, _s: &Scene) {
        // The last light behind a roof.
        g.fill_rect(&Brush::line(rc(0.0, 580.0, 440.0, 159.0), ink().back, mix(ink().back, ink::cult(), 0.34), 90.0).blend(&[0.0, 0.4, 1.0], &[0.0, 0.12, 1.0]), rc(0.0, 582.0, 440.0, 156.0)); g.fill_path(&Brush::solid(rgb(6, 5, 6)), &art::shape(art::ROOF, 0.0, 392.0, 1.0));
    }

    /// The clouds drift slowly, so few pictures are enough while nothing else moves. A gain shines a little quicker.
    fn pace(&self, s: &Scene) -> i32 {
        let quick = matches!(s.act, Act::Seek | Act::Play | Act::Tape); match s.act { Act::Off => 0, Act::Stop => 50, _ if s.mode == 0 && !quick && s.flash > 0.0 => 50, _ if s.act == Act::Seek || s.flash > 0.0 => 33, _ if quick => 50, _ => 100 }
    }
    fn moves(&self, c: &Canvas, s: &Scene) {
        let (alarm, sky, g) = (s.act == Act::Stop, self.sky(s), &c.g); if veiled(s) { c.put(&self.cover(s).0, c.p(97.0), c.p(89.0), 1.0); }
        // The light answers to each gain, and beats while something is wrong.
        let glow = (s.flash * 0.8).max(if alarm { 0.25 + 0.55 * s.beat(if s.mode == 0 { 5.0 } else { 1.6 }) } else { 0.0 });
        if glow > 0.0 { let own = if alarm { ink().bad } else { mix(if s.mode == 0 { ink::cult() } else { s.mood }, WHITE, 0.25) }; c.put(&art::made(&format!("halo{:x}", own.0), px(274.0, s), px(274.0, s), |g| { g.scale(s.k, s.k).translate(-83.0, -75.0); /* It ends before the upper edge of the stage, or it would be cut off in a straight line. */ for n in 0..5 { g.ring(own.fade(0.5 - 0.1 * n as f64), 1.6, CORE.X, CORE.Y, R + 0.7 + 1.1 * n as f32); } }), c.p(83.0), c.p(75.0), glow); }
        // A light that goes around the moon while it looks for something to do.
        if s.act == Act::Seek { let own = if s.mode == 0 { mix(ink::cult(), WHITE, 0.4) } else { WHITE }; for n in 0..7 { g.draw_arc(&Pen::new(own.fade(0.05 + 0.1 * n as f64), 2.6), round_(R + 1.5), (s.turn * 60.0 + n as f64 * 11.0) as f32 % 360.0, 11.4); } }
        if matches!(s.act, Act::Play | Act::Tape) {
            let tape = s.act == Act::Tape; let sweep = (360.0 * if tape { (s.ms % 60000) as f64 / 60000.0 } else { s.swept }) as f32; if tape && s.ms >= 60000 { g.ring(WHITE.fade(0.3), 3.0, CORE.X, CORE.Y, R); }
            if sweep > 1.0 { g.draw_arc(&Pen::new(WHITE.fade(0.2), 9.0), round_(R), -90.0, sweep); g.draw_arc(&Pen::new(rgb(246, 244, 238), 3.4), round_(R), -90.0, sweep); }
        } else if s.mode == 2 { let done = s.act == Act::Done; g.ring(if done { WHITE.fade(0.9) } else { ink().violet.fade(0.35) }, if done { 3.0 } else { 1.2 }, CORE.X, CORE.Y, R); }
        // The clouds drift by, very slowly, and begin again where they end.
        let b = art::tinted("clouds.png", c.p(880.0), c.p(190.0), ink().back); let (all, wide, y) = (b.w, c.p(440.0), c.p(138.0)); let from = ((s.turn * 4.5 * s.k as f64 + c.p(300.0) as f64) % all as f64) as i32; let strong = if sky.ends_with("pause") { 1.0 } else if sky == "dark" { 0.5 } else { 0.92 };
        let first = wide.min(all - from); c.part(&b, 0, y, Rect::new(from, 0, first, b.h), strong); if first < wide { c.part(&b, first, y, Rect::new(0, 0, wide - first, b.h), strong); } c.put(&self.front(s), 0, c.p(FRONT_AT), 1.0);
    }
    /// On a pale moon the words are dark, and in its shadow they are bright.
    fn say(&self, c: &Canvas, s: &Scene) {
        let (sky, i) = (self.sky(s), ink()); let (pale, red) = (sky == "silver", sky == "red"); let (night, day) = (rgb(13, 20, 23), rgb(255, 244, 230)); let (x, y, room) = (c.p(self.b.words.X), c.p(self.b.words.Y), 200.0);
        let big = if s.color == i.text { if red || pale { day } else { mix(i.text, WHITE, 0.4) } } else if s.color == i.dim { mix(i.dim, i.text, 0.8) } else { s.color }; let small = if s.alarm { i.bad } else if red { rgb(250, 220, 202) } else { mix(i.text, i.dim, 0.35) };
        if !pale { c.put(&self.b.said(s, 0, big, small, room), x, y, 1.0); if s.act == Act::Tape { c.g.dot(i.bad.fade(0.45 + 0.55 * s.beat(2.0)), CORE.X, CORE.Y - 42.0, 5.0); } return; }
        let soft = mix(night, rgb(130, 150, 156), 0.12); let dark = self.b.said(s, 0, night, soft, room); if !veiled(s) { c.put(&dark, x, y, 1.0); return; }
        // Twice, each only on its own side of the shadow.
        c.split(&self.b.said(s, 1, day, small, room), &self.cover(s).1, &dark, x, y);
    }

    // ---- The small window and the parts

    fn bar(&self, g: &Graphics, s: &Scene) { let p = Path::new(); p.ellipse(rc(-92.0, -72.0, 240.0, 200.0)); g.fill_path(&Brush::glow(&p, mix(ink().back, if self.sky(s).starts_with("dark") { ink().dim } else { ink::own(s.mode) }, 0.3), ink().back), &p); }
    fn tiny(&self, c: &Canvas, s: &Scene) {
        const C: f32 = 24.0; const R0: f32 = 19.0; let ring = rc(C - R0, C - R0, 2.0 * R0, 2.0 * R0); let sky = self.sky(s); let sky = sky.split(' ').next().unwrap_or(""); let side = c.p(2.0 * R0); let g = &c.g;
        c.put(&art::made(&format!("small {sky}"), side, side, |to| { let b = Brush::picture(&Self::sky_picture(sky, side * 440 / 236, side * 400 / 236), -side as f32 * 102.0 / 236.0, -side as f32 * 94.0 / 236.0); to.fill_ellipse(&b, rc(0.5, 0.5, side as f32 - 1.0, side as f32 - 1.0)); }), c.p(C - R0), c.p(C - R0), 1.0);
        if veiled(s) { let far = (3.0 + 36.0 * s.level / WHOLE) as f32; g.fill_path(&Brush::solid(rgb(9, 8, 9).alpha(235)), &shade(pt(C, C), R0, pt(C + far * 0.87, C - far * 0.49), R0 + 0.4)); }
        let rim = if s.act == Act::Stop { ink().bad } else if s.mode == 0 { ink::cult() } else { s.mood }; let whole = match s.act { Act::Stop => 0.4 + 0.6 * s.beat(5.0), Act::Done => 1.0, _ => 0.0 }; if whole > 0.0 { g.draw_ellipse(&Pen::new(rim.fade(whole), 1.8), ring); }
        if matches!(s.act, Act::Play | Act::Tape) { let sweep = (360.0 * if s.act == Act::Tape { (s.ms % 60000) as f64 / 60000.0 } else { s.swept }) as f32; if sweep > 1.0 { g.draw_arc(&Pen::new(WHITE, 2.2), ring, -90.0, sweep); } } else if s.mode == 2 && whole == 0.0 { g.draw_ellipse(&Pen::new(ink().violet.fade(0.4), 1.0), ring); }
        if s.act == Act::Seek { for n in 0..5 { g.draw_arc(&Pen::new(WHITE.fade(0.1 + 0.18 * n as f64), 2.0), ring, (s.turn * 70.0 - 90.0 + n as f64 * 18.0) as f32 % 360.0, 19.0); } }
    }
    /// Half of each moon.
    fn sample(&self, g: &Graphics, x: f32, y: f32, r: f32) { let disc = rc(x - r, y - r, 2.0 * r, 2.0 * r); let large = inflate(disc, 1.0); g.fill_pie(&Brush::line(large, rgb(226, 105, 74), rgb(110, 28, 22), 60.0), disc, 105.0, 180.0); g.fill_pie(&Brush::line(large, rgb(233, 240, 236), rgb(94, 120, 130), 60.0), disc, 285.0, 180.0); }
    /// A full moon and a thin crescent.
    fn mark(&self, g: &Graphics, x: f32, y: f32, r: f32, on: f64, _c: Color, off: Color, seen: f64) {
        let c = ink().text; if on >= 1.0 { g.dot(c.fade(seen), x, y, r); return; }
        // What the shadow leaves of it.
        let (p, turn) = (Path::new(), -27.0f64); let d = r as f64 * (0.62 + 1.38 * on); let a = (d / 2.0 / r as f64).acos().to_degrees(); let (sx, sy) = (x + (d * (turn * PI / 180.0).cos()) as f32, y + (d * (turn * PI / 180.0).sin()) as f32);
        p.arc(x - r, y - r, 2.0 * r, 2.0 * r, (turn + a) as f32, (360.0 - 2.0 * a) as f32).arc(sx - r, sy - r, 2.0 * r, 2.0 * r, (turn + 180.0 + a) as f32, (-2.0 * a) as f32).close(); g.fill_path(&Brush::solid(mix(off, c, on).fade(seen)), &p);
    }
    fn under(&self, g: &Graphics, x: f32, wide: f32, y: f32, k: f32, c: Color, mode: bool) { let more = if mode { 2.0 * k } else { 0.0 }; let b = art::stroke("under", (wide + 2.0 * more) as i32, round(if mode { 6.5 } else { 4.6 } * k), c); g.stamp(&b, (x - more) as i32, (y - if mode { 0.0 } else { k }) as i32, 1.0); }
    fn forget(&self) { self.veil.take(); }
}
