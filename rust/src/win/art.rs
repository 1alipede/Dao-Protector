//! The pictures of the themes: the night skies with their moons, the strokes and stamps of Ink, and the rest of assets/theme. The gray ones say how much of a color is there, so each can have any color.
//! Each is made once for its size and its color, and then only copied.
use super::gfx::*;
use crate::{picture::Rect, window::{color::Color, dice::Dice}};
use std::{cell::RefCell, collections::HashMap, rc::Rc};

/// A file out of assets/theme. All of them are in the app.
pub fn file(name: &str) -> &'static [u8] {
    match name {
        "blade-cord.png" => include_bytes!("../../assets/theme/blade-cord.png"),
        "blade-echo-line.png" => include_bytes!("../../assets/theme/blade-echo-line.png"),
        "blade-echo-scabbard.png" => include_bytes!("../../assets/theme/blade-echo-scabbard.png"),
        "blade-echo-sword.png" => include_bytes!("../../assets/theme/blade-echo-sword.png"),
        "blade-guard-cold.png" => include_bytes!("../../assets/theme/blade-guard-cold.png"),
        "blade-guard-hot.png" => include_bytes!("../../assets/theme/blade-guard-hot.png"),
        "blade-guard-pill.png" => include_bytes!("../../assets/theme/blade-guard-pill.png"),
        "blade-scabbard-qi.png" => include_bytes!("../../assets/theme/blade-scabbard-qi.png"),
        "blade-scabbard-red.png" => include_bytes!("../../assets/theme/blade-scabbard-red.png"),
        "blade-scabbard-steel.png" => include_bytes!("../../assets/theme/blade-scabbard-steel.png"),
        "blade-sword-qi.png" => include_bytes!("../../assets/theme/blade-sword-qi.png"),
        "blade-sword-red.png" => include_bytes!("../../assets/theme/blade-sword-red.png"),
        "blade-sword-steel.png" => include_bytes!("../../assets/theme/blade-sword-steel.png"),
        "clouds.png" => include_bytes!("../../assets/theme/clouds.png"),
        "dark.jpg" => include_bytes!("../../assets/theme/dark.jpg"),
        "font-blade-large.ttf" => include_bytes!("../../assets/theme/font-blade-large.ttf"),
        "font-blade.ttf" => include_bytes!("../../assets/theme/font-blade.ttf"),
        "font-incense-large.ttf" => include_bytes!("../../assets/theme/font-incense-large.ttf"),
        "font-incense.ttf" => include_bytes!("../../assets/theme/font-incense.ttf"),
        "font-ink-large.ttf" => include_bytes!("../../assets/theme/font-ink-large.ttf"),
        "font-ink.ttf" => include_bytes!("../../assets/theme/font-ink.ttf"),
        "font-lilies-large.ttf" => include_bytes!("../../assets/theme/font-lilies-large.ttf"),
        "font-lilies.ttf" => include_bytes!("../../assets/theme/font-lilies.ttf"),
        "font-moon.ttf" => include_bytes!("../../assets/theme/font-moon.ttf"),
        "font-talisman-large.ttf" => include_bytes!("../../assets/theme/font-talisman-large.ttf"),
        "font-talisman.ttf" => include_bytes!("../../assets/theme/font-talisman.ttf"),
        "gold.jpg" => include_bytes!("../../assets/theme/gold.jpg"),
        "icon-blade-16.png" => include_bytes!("../../assets/theme/icon-blade-16.png"),
        "icon-blade-20.png" => include_bytes!("../../assets/theme/icon-blade-20.png"),
        "icon-blade-24.png" => include_bytes!("../../assets/theme/icon-blade-24.png"),
        "icon-blade-256.png" => include_bytes!("../../assets/theme/icon-blade-256.png"),
        "icon-blade-32.png" => include_bytes!("../../assets/theme/icon-blade-32.png"),
        "icon-blade-40.png" => include_bytes!("../../assets/theme/icon-blade-40.png"),
        "icon-blade-48.png" => include_bytes!("../../assets/theme/icon-blade-48.png"),
        "icon-incense-16.png" => include_bytes!("../../assets/theme/icon-incense-16.png"),
        "icon-incense-20.png" => include_bytes!("../../assets/theme/icon-incense-20.png"),
        "icon-incense-24.png" => include_bytes!("../../assets/theme/icon-incense-24.png"),
        "icon-incense-256.png" => include_bytes!("../../assets/theme/icon-incense-256.png"),
        "icon-incense-32.png" => include_bytes!("../../assets/theme/icon-incense-32.png"),
        "icon-incense-40.png" => include_bytes!("../../assets/theme/icon-incense-40.png"),
        "icon-incense-48.png" => include_bytes!("../../assets/theme/icon-incense-48.png"),
        "icon-ink-16.png" => include_bytes!("../../assets/theme/icon-ink-16.png"),
        "icon-ink-20.png" => include_bytes!("../../assets/theme/icon-ink-20.png"),
        "icon-ink-24.png" => include_bytes!("../../assets/theme/icon-ink-24.png"),
        "icon-ink-256.png" => include_bytes!("../../assets/theme/icon-ink-256.png"),
        "icon-ink-32.png" => include_bytes!("../../assets/theme/icon-ink-32.png"),
        "icon-ink-40.png" => include_bytes!("../../assets/theme/icon-ink-40.png"),
        "icon-ink-48.png" => include_bytes!("../../assets/theme/icon-ink-48.png"),
        "icon-lilies-16.png" => include_bytes!("../../assets/theme/icon-lilies-16.png"),
        "icon-lilies-20.png" => include_bytes!("../../assets/theme/icon-lilies-20.png"),
        "icon-lilies-24.png" => include_bytes!("../../assets/theme/icon-lilies-24.png"),
        "icon-lilies-256.png" => include_bytes!("../../assets/theme/icon-lilies-256.png"),
        "icon-lilies-32.png" => include_bytes!("../../assets/theme/icon-lilies-32.png"),
        "icon-lilies-40.png" => include_bytes!("../../assets/theme/icon-lilies-40.png"),
        "icon-lilies-48.png" => include_bytes!("../../assets/theme/icon-lilies-48.png"),
        "icon-moon-16.png" => include_bytes!("../../assets/theme/icon-moon-16.png"),
        "icon-moon-20.png" => include_bytes!("../../assets/theme/icon-moon-20.png"),
        "icon-moon-24.png" => include_bytes!("../../assets/theme/icon-moon-24.png"),
        "icon-moon-256.png" => include_bytes!("../../assets/theme/icon-moon-256.png"),
        "icon-moon-32.png" => include_bytes!("../../assets/theme/icon-moon-32.png"),
        "icon-moon-40.png" => include_bytes!("../../assets/theme/icon-moon-40.png"),
        "icon-moon-48.png" => include_bytes!("../../assets/theme/icon-moon-48.png"),
        "icon-talisman-16.png" => include_bytes!("../../assets/theme/icon-talisman-16.png"),
        "icon-talisman-20.png" => include_bytes!("../../assets/theme/icon-talisman-20.png"),
        "icon-talisman-24.png" => include_bytes!("../../assets/theme/icon-talisman-24.png"),
        "icon-talisman-256.png" => include_bytes!("../../assets/theme/icon-talisman-256.png"),
        "icon-talisman-32.png" => include_bytes!("../../assets/theme/icon-talisman-32.png"),
        "icon-talisman-40.png" => include_bytes!("../../assets/theme/icon-talisman-40.png"),
        "icon-talisman-48.png" => include_bytes!("../../assets/theme/icon-talisman-48.png"),
        "incense-bell.png" => include_bytes!("../../assets/theme/incense-bell.png"),
        "incense-bowl.png" => include_bytes!("../../assets/theme/incense-bowl.png"),
        "incense-coals.png" => include_bytes!("../../assets/theme/incense-coals.png"),
        "incense-curl.png" => include_bytes!("../../assets/theme/incense-curl.png"),
        "incense-flame.png" => include_bytes!("../../assets/theme/incense-flame.png"),
        "incense-halo.png" => include_bytes!("../../assets/theme/incense-halo.png"),
        "incense-hot.png" => include_bytes!("../../assets/theme/incense-hot.png"),
        "incense-pill.png" => include_bytes!("../../assets/theme/incense-pill.png"),
        "incense-pot.png" => include_bytes!("../../assets/theme/incense-pot.png"),
        "incense-smoke1.png" => include_bytes!("../../assets/theme/incense-smoke1.png"),
        "incense-smoke2.png" => include_bytes!("../../assets/theme/incense-smoke2.png"),
        "incense-stem.png" => include_bytes!("../../assets/theme/incense-stem.png"),
        "red.jpg" => include_bytes!("../../assets/theme/red.jpg"),
        "ring.png" => include_bytes!("../../assets/theme/ring.png"),
        "shadow.jpg" => include_bytes!("../../assets/theme/shadow.jpg"),
        "sheet.png" => include_bytes!("../../assets/theme/sheet.png"),
        "silver.jpg" => include_bytes!("../../assets/theme/silver.jpg"),
        "talisman-blue.jpg" => include_bytes!("../../assets/theme/talisman-blue.jpg"),
        "talisman-brush.png" => include_bytes!("../../assets/theme/talisman-brush.png"),
        "talisman-cord.png" => include_bytes!("../../assets/theme/talisman-cord.png"),
        "talisman-core.png" => include_bytes!("../../assets/theme/talisman-core.png"),
        "talisman-disc.jpg" => include_bytes!("../../assets/theme/talisman-disc.jpg"),
        "talisman-done.png" => include_bytes!("../../assets/theme/talisman-done.png"),
        "talisman-edge.png" => include_bytes!("../../assets/theme/talisman-edge.png"),
        "talisman-fire.png" => include_bytes!("../../assets/theme/talisman-fire.png"),
        "talisman-guard.png" => include_bytes!("../../assets/theme/talisman-guard.png"),
        "talisman-long.png" => include_bytes!("../../assets/theme/talisman-long.png"),
        "talisman-pill.png" => include_bytes!("../../assets/theme/talisman-pill.png"),
        "talisman-pillscript.png" => include_bytes!("../../assets/theme/talisman-pillscript.png"),
        "talisman-qi.png" => include_bytes!("../../assets/theme/talisman-qi.png"),
        "talisman-record.png" => include_bytes!("../../assets/theme/talisman-record.png"),
        "talisman-red.jpg" => include_bytes!("../../assets/theme/talisman-red.jpg"),
        "talisman-rest.png" => include_bytes!("../../assets/theme/talisman-rest.png"),
        "talisman-roll.png" => include_bytes!("../../assets/theme/talisman-roll.png"),
        "talisman-round.png" => include_bytes!("../../assets/theme/talisman-round.png"),
        "talisman-shadow.png" => include_bytes!("../../assets/theme/talisman-shadow.png"),
        "talisman-short.png" => include_bytes!("../../assets/theme/talisman-short.png"),
        "talisman-signs.png" => include_bytes!("../../assets/theme/talisman-signs.png"),
        "talisman-slim.png" => include_bytes!("../../assets/theme/talisman-slim.png"),
        "talisman-smoke.png" => include_bytes!("../../assets/theme/talisman-smoke.png"),
        "talisman-tassel.png" => include_bytes!("../../assets/theme/talisman-tassel.png"),
        "talisman-white.jpg" => include_bytes!("../../assets/theme/talisman-white.jpg"),
        "talisman-yellow.jpg" => include_bytes!("../../assets/theme/talisman-yellow.jpg"),
        "thin.png" => include_bytes!("../../assets/theme/thin.png"),
        _ => &[],
    }
}
/// Where the strokes and stamps lie on their sheet, which is twice as large.
fn place(name: &str) -> Rect {
    let r = Rect::new; let stamp = |x: i32, on: bool| r(x, if on { 70 } else { 140 }, 66, 66); let (word, on) = name.split_at(name.len().saturating_sub(1)); let on = on == "1";
    match word { "stop" => return stamp(4, on), "start" => return stamp(74, on), "pause" => return stamp(144, on), "resume" => return stamp(214, on), "look" => return stamp(284, on), "record" => return stamp(354, on), "test" => return stamp(424, on), _ => {} }
    match name { "mode0" => r(4, 4, 56, 56), "mode1" => r(64, 4, 56, 56), "mode2" => r(124, 4, 56, 56), "under" => r(4, 214, 120, 12), "line" => r(130, 214, 240, 10), "mark" => r(4, 232, 400, 30), "dot" => r(410, 232, 24, 24), "bar" => r(440, 214, 10, 66), _ => r(4, 268, 260, 84) }
}
#[derive(Default)] struct Kept { all: HashMap<String, Rc<Pic>>, sheet: Option<Rc<Pic>> }
thread_local! { static KEPT: RefCell<Kept> = RefCell::default(); }
pub fn drop_all() { KEPT.take(); }
fn keep(key: String, make: impl FnOnce() -> Pic) -> Rc<Pic> {
    if let Some(b) = KEPT.with_borrow(|k| k.all.get(&key).cloned()) { return b; } let b = Rc::new(make());
    // Nobody needs so many at once.
    KEPT.with_borrow_mut(|k| { if k.all.len() > 160 { k.all.clear(); } k.all.insert(key, b.clone()); }); b
}
pub fn load(name: &str) -> Pic { Pic::load(file(name)) }
/// A stroke or a stamp in this size and color.
pub fn stroke(name: &str, w: i32, h: i32, c: Color) -> Rc<Pic> {
    let (w, h) = (w.max(1), h.max(1)); keep(format!("{name}{w}x{h}#{:x}", c.0), || { let sheet = KEPT.with_borrow(|k| k.sheet.clone()).unwrap_or_else(|| { let s = Rc::new(load("sheet.png")); KEPT.with_borrow_mut(|k| k.sheet = Some(s.clone())); s }); let r = place(name); Pic::tint(&sheet.sized(Rect::new(2 * r.x, 2 * r.y, 2 * r.w, 2 * r.h), w, h).light(), w, h, c) })
}
/// A picture in this size, with its own colors and its clear parts.
pub fn picture(file: &str, w: i32, h: i32) -> Rc<Pic> { keep(format!("{file}{w}x{h}"), || { let b = load(file); b.sized(b.rect(), w, h) }) }
/// The same for a gray picture that says how much of the color is there.
pub fn tinted(file: &str, w: i32, h: i32, c: Color) -> Rc<Pic> { keep(format!("{file}{w}x{h}#{:x}", c.0), || { let b = load(file); let s = b.sized(b.rect(), w, h); Pic::tint(&s.light(), s.w, s.h, c) }) }
/// Something else that is made only once for its size.
pub fn made(key: &str, w: i32, h: i32, draw: impl FnOnce(&Graphics)) -> Rc<Pic> { keep(format!("~{key}{w}x{h}"), || { let b = Pic::new(w, h); { let g = b.graphics(); g.smooth(); draw(&g); g.flush(); } b }) }
pub fn kept(key: &str, make: impl FnOnce() -> Pic) -> Rc<Pic> { keep(format!("~{key}"), make) }

// ---- What stands in front of the moon, as lines with places in the window. The guard stands on 0, 0.
pub const ROOF: &str = "M -10 430 L -10 352 C 30 354 74 342 104 312 C 108 308 116 307 120 312 C 113 317 111 322 113 327 C 170 336 236 336 292 331 C 330 331 368 326 398 306 C 396 300 393 296 388 292 C 395 288 403 290 407 295 C 418 318 434 330 452 332 L 452 430 Z";
pub const RIM: &str = "M 120 312 C 113 317 111 322 113 327 C 170 336 236 336 292 331 C 330 331 368 326 398 306";
pub const GUARD: &str = "M -15 -47 C -8 -51 -3 -57 0 -61 C 3 -57 8 -51 15 -47 C 6 -44.5 -6 -44.5 -15 -47 Z M -4 -46 L 4 -46 L 5 -40 L -5 -40 Z M -6 -41 C -11 -34 -12 -20 -13 -2 L -9 3 L -3 0 L 2 4 L 8 1 C 10 -8 9 -14 13 -18 C 20 -24 24 -20 30 -25 C 24 -28 18 -27 13 -30 C 11 -35 9 -39 6 -41 Z M -22 -8 L 17 -47 L 18.5 -45.5 L -20.5 -6.5 Z M 12 -45 L 18 -40 L 16.5 -38.5 L 10.5 -43.5 Z";
/// These lines as a shape.
pub fn shape(lines: &str, x: f32, y: f32, large: f32) -> Path { let p = Path::shape(lines); p.transform([large, 0.0, 0.0, large, x, y]); p }

/// A ring of one brush stroke that begins at the top. Any part of it can be there, and it ends in dry hairs.
pub struct BrushRing { name: &'static str, now: RefCell<Option<Ring>> }
struct Ring { size: i32, key: (i32, Color), light: Vec<u8>, way: Vec<u16>, picture: Rc<Pic> }
impl BrushRing {
    pub const fn new(name: &'static str) -> Self { BrushRing { name, now: RefCell::new(None) } }
    pub fn forget(&self) { self.now.take(); }
    /// The same picture each time, only drawn anew when something is different. `part`: 0 to 1.
    pub fn cut(&self, size: i32, c: Color, part: f64) -> Rc<Pic> {
        let mut now = self.now.borrow_mut(); if now.as_ref().is_none_or(|r| r.size != size) { *now = Some(Self::load(self.name, size)); } let Some(r) = now.as_mut() else { return Rc::new(Pic::new(1, 1)); };
        let end = (part.clamp(0.0, 1.0) * 1440.0) as i32; if r.key == (end, c) { return r.picture.clone(); } r.key = (end, c); let of: Vec<u32> = (0..256).map(|n| c.alpha(n as u8).flat()).collect();
        // From here on it fades out within some degrees. The whole ring has its own dry end.
        let last = if end >= 1440 { 1 << 20 } else { (end as f64 / 1440.0 * 65536.0) as i32 }; const SOFT: i32 = 900;
        r.picture.dots(|d| for ((d, l), w) in d.iter_mut().zip(&r.light).zip(&r.way) { let left = last - *w as i32; *d = if *l == 0 || left <= 0 { 0 } else if left >= SOFT { of[*l as usize] } else { of[(*l as i32 * left / SOFT) as usize] }; }); r.picture.clone()
    }
    fn load(name: &str, size: i32) -> Ring {
        let b = load(name); let light = b.sized(b.rect(), size, size).light(); let mut r = Dice::new(5);
        // Each hair of the brush ends somewhere else.
        let hair: Vec<i32> = (0..size).map(|_| r.below(3200)).collect(); let mid = (size - 1) as f64 / 2.0;
        let way = (0..size * size).map(|i| { let (dx, dy) = ((i % size) as f64 - mid, (i / size) as f64 - mid); let a = (dx.atan2(-dy) / std::f64::consts::TAU).rem_euclid(1.0); (a * 62300.0 + hair[((dx * dx + dy * dy).sqrt() as i32).min(size - 1) as usize] as f64).min(65535.0) as u16 }).collect();
        Ring { size, key: (-1, Color(0)), light, way, picture: Rc::new(Pic::new(size, size)) }
    }
}
