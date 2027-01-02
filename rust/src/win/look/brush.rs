//! Ink on dark paper: one brush stroke makes a ring. It is whole right after a gain, and it gets shorter until the alert goes out. The modes and the large buttons are characters. In the app it is called Ink.
use super::*;
use crate::{picture::Rect, win::art::{self, BrushRing}, window::{color::{argb, rgb}, dice::Dice}};
use std::f32::consts::TAU;

pub struct Brushed { b: Base, stroke: BrushRing, hair: BrushRing, second: BrushRing }
const CORE: PointF = pt(246.0, 236.0);
fn fact(x: f32, wide: f32) -> Spot { Spot { name: (x, 439.0), value: (x, 439.0), behind: true, name_size: 12.4, value_size: 12.4, area: rc(x - 1.0, 429.0, wide, 20.0), ..Spot::PLAIN } }
impl Brushed {
    pub fn new() -> Brushed {
        let b = Base { small: "font-ink.ttf", large: "font-ink-large.ttf", size: 1.0, large_size: 1.05, plain_numbers: true, corner: 4.0, knob: 20.0, title: "Dao Protector", title_size: 14.5, title_gap: 0.0, modes: [rc(12.0, 88.0, 96.0, 80.0), rc(12.0, 178.0, 96.0, 80.0), rc(12.0, 268.0, 96.0, 80.0)], mode_high: 80.0,
            stage: rc(100.0, 90.0, 292.0, 292.0), words: rc(139.0, 186.0, 214.0, 100.0), word_size: 36.0, note: rc(22.0, 382.0, 396.0, 46.0), note_side: 0.0, note_size: 21.0, page: 494.0, tabs: 475.0, tab_gap: 24.0, tab_size: 14.5, facts: [fact(22.0, 122.0), fact(156.0, 132.0), fact(290.0, 130.0)], start: rc(22.0, 650.0, 190.0, 64.0), second: rc(228.0, 650.0, 190.0, 64.0), ..Base::new("Ink") };
        Brushed { b, stroke: BrushRing::new("ring.png"), hair: BrushRing::new("thin.png"), second: BrushRing::new("thin.png") }
    }
}
/// The fibres of dark paper: long and faint.
fn paper(g: &Graphics) { let (mut r, p) = (Dice::new(9), Pen::new(argb(7, 236, 228, 212), 1.0)); for _ in 0..1600 { let (x, y, w) = (r.between(-200, 440) as f32, r.below(738) as f32, r.between(60, 320) as f32); let (a, b, c) = (r.between(-2, 3) as f32, r.between(-2, 3) as f32, r.between(-1, 2) as f32); g.draw_bezier(&p, x, y, x + w / 3.0, y + a, x + 2.0 * w / 3.0, y + b, x + w, y + c); } }
fn brushed(c: &Canvas, r: &BrushRing, color: Color, part: f64, strong: f64, dx: f32, dy: f32) { if part <= 0.0 { return; } let side = 2 * c.p(144.0); c.put(&r.cut(side, color, part), c.p(CORE.X + dx) - side / 2, c.p(CORE.Y + dy) - side / 2, strong); }
/// Nearly a circle.
fn blot(x: f32, y: f32, r: f32) -> Vec<PointF> { const FAR: [f32; 18] = [1.0, 0.95, 1.03, 0.97, 1.04, 0.94, 1.0, 1.05, 0.96, 1.02, 0.95, 1.03, 0.98, 1.04, 0.95, 1.01, 0.97, 1.03]; FAR.iter().enumerate().map(|(n, f)| { let a = n as f32 * TAU / 18.0; pt(x + r * f * a.cos(), y + r * f * a.sin()) }).collect() }
fn minute(s: &Scene) -> f64 { (s.ms % 60000) as f64 / 60000.0 }
impl Look for Brushed {
    fn b(&self) -> &Base { &self.b }
    fn colors(&self) -> Ink { let back = hex(0x141311); Ink { back, panel: hex(0x201e1a), line: hex(0x4c463c), text: hex(0xece4d4), dim: hex(0x9c9486), jade: hex(0xc08a2e), violet: hex(0x7d8f9d), qi: hex(0xb9d3d3), physique: hex(0xb93226), gold: hex(0xd8a657), good: hex(0xa3b57c), bad: hex(0xdd5a46), warn: hex(0xe0925e), paper: back } }
    fn cult(&self, _cold: bool) -> Color { hex(0xb93226) }
    fn deep(&self, mode: usize) -> Color { hex(if mode == 2 { 0x7d8f9d } else { 0xb93226 }) }
    fn sky(&self, _s: &Scene) -> String { "ink".into() }
    fn ground(&self, g: &Graphics, _s: &Scene) { paper(g); }
    fn setup(&self, g: &Graphics, _s: &Scene) { paper(g); }
    fn bar(&self, g: &Graphics, _s: &Scene) { paper(g); }
    fn forget(&self) { self.stroke.forget(); self.hair.forget(); self.second.forget(); }

    /// The stroke rests while nothing changes: it is drawn anew when a part of it goes.
    fn pace(&self, s: &Scene) -> i32 { match s.act { Act::Stop if s.mode == 0 => 66, Act::Seek => 33, Act::Play | Act::Tape => 50, Act::Done => 0, _ if s.mode == 0 => 0, _ if s.flash > 0.0 => 33, _ => 0 } }
    fn moves(&self, c: &Canvas, s: &Scene) {
        let (g, i) = (&c.g, ink()); let bone = i.text; let (pale, gray, wrong, blue) = (mix(i.back, bone, 0.28), mix(i.back, bone, 0.5), mix(i.bad, i.back, 0.35), mix(i.back, i.violet, 0.6));
        if s.mode == 0 {
            let stop = s.act == Act::Stop; if matches!(s.act, Act::Off | Act::Seek) { brushed(c, &self.hair, pale, 1.0, 1.0, 0.0, 0.0); } else if s.level < 0.98 || stop { g.draw_ellipse(&Pen::new(mix(i.back, if stop { i.bad } else { bone }, if stop { 0.45 } else { 0.24 }), 1.5).dashes(&[1.3, 4.6]), rc(CORE.X - 118.0, CORE.Y - 118.0, 236.0, 236.0)); }
            match s.act { Act::Stop => brushed(c, &self.stroke, i.bad, 0.2, if s.still { 1.0 } else { 0.62 + 0.38 * s.beat(5.0) }, 0.0, 0.0), Act::Run | Act::Pause => brushed(c, &self.stroke, if s.act == Act::Pause { gray } else if s.cold { i.qi } else { bone }, s.level, 1.0, 0.0, 0.0), _ => {} }
        } else if s.act == Act::Done { brushed(c, &self.stroke, bone, 1.0, 1.0, 0.0, 0.0); } else {
            brushed(c, &self.hair, match s.act { Act::Stop => wrong, Act::Off => pale, _ => blue }, 1.0, 1.0, 0.0, 0.0); if s.act == Act::Tape && s.ms >= 60000 { brushed(c, &self.second, blue, 1.0, 1.0, 6.0, 5.0); }
            match s.act { Act::Tape => brushed(c, &self.stroke, bone, minute(s), 1.0, 0.0, 0.0), Act::Play => brushed(c, &self.stroke, bone, s.swept, 1.0, 0.0, 0.0), _ => {} }
        }
        // A drop of ink that runs around while it looks for something to do.
        if s.act == Act::Seek { for n in 0..9 { let a = (s.turn * 60.0 + n as f64 * 7.0).to_radians(); g.dot(i.text.fade(0.1 + 0.1 * n as f64), CORE.X + 116.0 * a.cos() as f32, CORE.Y + 116.0 * a.sin() as f32, 1.4 + 0.42 * n as f32); } }
    }
    fn say(&self, c: &Canvas, s: &Scene) {
        let i = ink(); c.put(&self.b.said(s, 0, if s.color == i.text { rgb(255, 250, 240) } else { s.color }, if s.alarm { i.bad } else { mix(i.text, i.dim, 0.35) }, 178.0), c.p(self.b.words.X), c.p(self.b.words.Y), 1.0);
        if s.act == Act::Tape { c.g.dot(i.bad.fade(0.45 + 0.55 * s.beat(2.0)), CORE.X, CORE.Y - 42.0, 5.0); }
    }
    /// The character of the mode, and beside it the stroke that gets shorter.
    fn tiny(&self, c: &Canvas, s: &Scene) {
        let (i, on, stop) = (ink(), s.act != Act::Off, s.act == Act::Stop); let (side, high, top) = (c.p(42.0), c.p(44.0), c.p(2.0)); let part = match s.act { Act::Run | Act::Pause => s.level, Act::Play => s.swept, Act::Tape => minute(s), Act::Off | Act::Seek => 0.0, _ => 1.0 }; let left = (high as f64 * part) as i32;
        c.put(&art::stroke(&format!("mode{}", s.mode), side, side, if stop { i.bad } else if on { i.text } else { i.dim }), c.p(8.0), c.p(2.0), if stop { 0.55 + 0.45 * s.beat(5.0) } else { 1.0 }); let b = art::stroke("bar", c.p(6.0), high, if stop { i.bad } else if s.mode == 0 { ink::cult() } else if on { s.mood } else { i.dim });
        c.put(&art::stroke("bar", c.p(6.0), high, mix(i.back, i.text, 0.2)), c.p(1.0), top, 1.0); if left > 0 { c.part(&b, c.p(1.0), top + high - left, Rect::new(0, high - left, b.w, left), 1.0); } if s.act == Act::Seek { c.g.dot(i.text, 4.0, (24.0 + 19.0 * (s.turn * 2.4).sin()) as f32, 2.6); }
    }
    fn sample(&self, g: &Graphics, x: f32, y: f32, r: f32) { let r = r * 0.8; g.draw_arc(&Pen::new(rgb(236, 228, 212), r * 0.5).caps(Cap::Round, Cap::Point), rc(x - r * 0.8, y - r * 0.8, r * 1.6, r * 1.6), -110.0, 300.0); }

    // ---- The parts

    /// A drop of ink and a circle.
    fn mark(&self, g: &Graphics, x: f32, y: f32, r: f32, on: f64, c: Color, off: Color, seen: f64) { if on < 1.0 { g.ring(off.fade(seen * (1.0 - on)), r * 0.24, x, y, r * 0.86); } if on > 0.0 { g.fill_curve(&Brush::solid(c.fade(seen * on)), &blot(x, y, r * (0.6 + 0.4 * on as f32)), 0.5); } }
    fn switch(&self, g: &Graphics, right: f32, y: f32, k: f32, at: f64, c: Color, lit: bool, seen: f64) { self.mark(g, right - 9.0 * k, y, 8.4 * k, at, c, if lit { ink().text } else { ink().dim }, seen); }
    fn slide(&self, g: &Graphics, x0: f32, x1: f32, x: f32, y: f32, k: f32, _c: Color, on: bool, focus: bool) {
        g.draw_bezier(&Pen::new(ink().line, 1.5 * k), x0, y, x1 * 0.3, y - 1.3 * k, x1 * 0.7, y + 1.4 * k, x1, y); let own = if on { ink().text } else { ink().dim };
        let b = art::stroke("line", x1 as i32, round(9.0 * k), own); g.stamp_part(&b, 0, (y - 4.4 * k) as i32, Rect::new(0, 0, x as i32, b.h), 1.0); let d = round(if focus { 19.0 } else { 17.0 } * k); g.stamp(&art::stroke("dot", d, d, own), (x - d as f32 / 2.0) as i32, (y - d as f32 / 2.0) as i32, 1.0);
    }
    fn under(&self, g: &Graphics, x: f32, wide: f32, y: f32, k: f32, c: Color, _mode: bool) { let c = if c == ink().warn || c == ink().dim { c } else { ink().text }; g.stamp(&art::stroke("under", (wide + 6.0 * k) as i32, round(7.0 * k), c), (x - 3.0 * k) as i32, y as i32, 1.0); }
    /// Its character with its name below, and a stroke at the left of the open one.
    fn mode(&self, g: &Graphics, mode: usize, name: &str, _wide: f32, k: f32, lit: bool, over: bool, state: i32, own: Color, lamp: Color) {
        let (i, s) = (ink(), round(50.0 * k)); let sign = if state == 2 && lamp == i.bad { i.bad } else if lit || over { i.text } else if state == 1 { mix(own, i.back, 0.15) } else { mix(i.dim, i.back, 0.45) };
        g.stamp(&art::stroke(&format!("mode{mode}"), s, s, sign), (10.0 * k) as i32, (4.0 * k) as i32, 1.0); if lit { g.stamp(&art::stroke("bar", round(7.0 * k), (68.0 * k) as i32, own), 0, (5.0 * k) as i32, 1.0); }
        ink::say(g, name, 12.3 * k, if lit || over { i.text } else { i.dim }, 13.0 * k, 65.0 * k, 0.0); if state > 0 { self.mark(g, 13.0 * k + ink::wide(name, 12.3 * k) + 8.0 * k, 66.0 * k, 3.4 * k, 1.0, lamp, lamp, 1.0); }
    }
    /// Only a line below it.
    fn field(&self, g: &Graphics, r: RectF, k: f32, line: Color, thick: f32, fill: f64, with: Color) { if fill > 0.0 { g.fill_path(&Brush::solid(with.fade(fill)), &Path::rounded(r, 3.0 * k)); } let (right, low) = (r.X + r.Width, r.Y + r.Height); g.draw_bezier(&Pen::new(line, (thick + 0.4) * k), r.X, low, r.X + r.Width * 0.3, low - 1.4 * k, r.X + r.Width * 0.7, low + 1.2 * k, right, low - 0.5 * k); }
    fn chosen(&self, g: &Graphics, r: RectF, _k: f32, c: Color) { g.stamp(&art::stroke("mark", r.Width as i32, r.Height as i32, c.fade(0.55)), r.X as i32, round(r.Y), 1.0); }
    /// It is struck out.
    fn missing(&self, g: &Graphics, x: f32, wide: f32, y: f32, k: f32) { g.draw_bezier(&Pen::new(ink().bad.fade(0.6), 1.1 * k), x - 2.0 * k, y + 1.5 * k, x + wide * 0.3, y - 0.8 * k, x + wide * 0.7, y + 2.4 * k, x + wide + 2.0 * k, y); }
}
