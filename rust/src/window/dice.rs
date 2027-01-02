//! The same row of chance numbers as `new Random(seed)` in .NET, so that the rain, the petals and the paper look as they always did.
pub struct Dice { seeds: [i32; 56], next: usize, nextp: usize }
impl Dice {
    pub fn new(seed: i32) -> Self {
        let mut s = [0i32; 56]; let mut mj = 161_803_398 - seed.saturating_abs(); s[55] = mj; let mut mk = 1i32;
        for i in 1..55 { let ii = 21 * i % 55; s[ii] = mk; mk = mj.wrapping_sub(mk); if mk < 0 { mk = mk.wrapping_add(i32::MAX); } mj = s[ii]; }
        for _ in 1..5 { for i in 1..56 { s[i] = s[i].wrapping_sub(s[1 + (i + 30) % 55]); if s[i] < 0 { s[i] = s[i].wrapping_add(i32::MAX); } } }
        Dice { seeds: s, next: 0, nextp: 21 }
    }
    fn raw(&mut self) -> i32 {
        self.next = if self.next + 1 >= 56 { 1 } else { self.next + 1 }; self.nextp = if self.nextp + 1 >= 56 { 1 } else { self.nextp + 1 };
        let mut v = self.seeds[self.next].wrapping_sub(self.seeds[self.nextp]); if v == i32::MAX { v -= 1; } if v < 0 { v = v.wrapping_add(i32::MAX); } self.seeds[self.next] = v; v
    }
    /// From 0 up to 1, but never 1.
    pub fn part(&mut self) -> f64 { self.raw() as f64 * (1.0 / i32::MAX as f64) }
    /// From 0 up to `most`, but never `most`.
    pub fn below(&mut self, most: i32) -> i32 { (self.part() * most as f64) as i32 }
    pub fn between(&mut self, least: i32, most: i32) -> i32 { (self.part() * (most - least) as f64) as i32 + least }
    pub fn bytes(&mut self, to: &mut [u8]) { for b in to { *b = (self.raw() % 256) as u8; } }
}
#[cfg(test)]
mod tests {
    use super::*;
    /// Numbers that .NET gives for these seeds.
    #[test] fn same_as_net() {
        let mut d = Dice::new(0); assert_eq!([d.raw(), d.raw(), d.raw()], [1559595546, 1755192844, 1649316166]);
        let mut d = Dice::new(1); assert_eq!(d.raw(), 534011718); let mut d = Dice::new(42); assert_eq!((d.raw(), d.raw()), (1434747710, 302596119));
    }
}
