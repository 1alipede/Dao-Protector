//! A color, as Windows writes it: alpha, red, green and blue in one number.
#[derive(Clone, Copy, PartialEq, Eq, Hash, Debug, Default)]
pub struct Color(pub u32);
/// A solid color out of 0xRRGGBB.
pub const fn hex(c: u32) -> Color { Color(0xff00_0000 | c) }
pub const fn rgb(r: u8, g: u8, b: u8) -> Color { Color(0xff00_0000 | (r as u32) << 16 | (g as u32) << 8 | b as u32) }
pub const fn argb(a: u8, r: u8, g: u8, b: u8) -> Color { Color((a as u32) << 24 | (r as u32) << 16 | (g as u32) << 8 | b as u32) }
pub const WHITE: Color = hex(0xffffff);
pub const BLACK: Color = hex(0);
impl Color {
    pub const fn a(self) -> i32 { (self.0 >> 24) as i32 }
    pub const fn r(self) -> i32 { (self.0 >> 16 & 255) as i32 }
    pub const fn g(self) -> i32 { (self.0 >> 8 & 255) as i32 }
    pub const fn b(self) -> i32 { (self.0 & 255) as i32 }
    /// The same color with this alpha, 0 to 255.
    pub const fn alpha(self, a: u8) -> Color { Color((a as u32) << 24 | self.0 & 0xff_ffff) }
    /// The same color, and this much of it, 0 to 1.
    pub fn fade(self, a: f64) -> Color { self.alpha((255.0 * a).clamp(0.0, 255.0) as u8) }
    /// The point of a picture whose colors are already multiplied with their alpha.
    pub const fn flat(self) -> u32 { let a = self.0 >> 24; a << 24 | (self.0 >> 16 & 255) * a / 255 << 16 | (self.0 >> 8 & 255) * a / 255 << 8 | (self.0 & 255) * a / 255 }
    /// From 0 to 1, the middle between its strongest and its weakest part.
    pub fn brightness(self) -> f32 { let (r, g, b) = (self.r(), self.g(), self.b()); (r.max(g).max(b) + r.min(g).min(b)) as f32 / 510.0 }
}
/// A solid color between two others. 0 is the first one.
pub fn mix(a: Color, b: Color, way: f64) -> Color { let m = |a: i32, b: i32| (a as f64 + (b - a) as f64 * way) as i32 as u8; rgb(m(a.r(), b.r()), m(a.g(), b.g()), m(a.b(), b.b())) }

#[cfg(test)]
mod tests {
    use super::*;
    #[test] fn colors() { assert_eq!(hex(0x102030).fade(0.5), argb(127, 16, 32, 48)); assert_eq!(hex(1).fade(9.0).a(), 255); assert_eq!(mix(BLACK, WHITE, 0.5), rgb(127, 127, 127)); assert_eq!(mix(hex(0x0a0a0b), hex(0x3e3536), 0.75), rgb(49, 42, 43)); assert_eq!(argb(128, 255, 0, 255).flat(), 0x8080_0080); }
}
