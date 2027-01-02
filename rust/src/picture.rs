//! A picture in memory: four bytes for each point, blue, green, red and one that is not used.

#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)]
pub struct Rect { pub x: i32, pub y: i32, pub w: i32, pub h: i32 }
impl Rect {
    pub fn new(x: i32, y: i32, w: i32, h: i32) -> Self { Rect { x, y, w, h } }
    pub fn within(self, o: Rect) -> Rect {
        let (x, y) = (self.x.max(o.x), self.y.max(o.y));
        Rect { x, y, w: ((self.x + self.w).min(o.x + o.w) - x).max(0), h: ((self.y + self.h).min(o.y + o.h) - y).max(0) }
    }
}

#[derive(Clone)]
pub struct Picture { pub w: i32, pub h: i32, pub data: Vec<u8> }
impl Picture {
    pub fn new(w: i32, h: i32, bgr: [u8; 3]) -> Self { Picture { w, h, data: [bgr[0], bgr[1], bgr[2], 255].repeat((w * h) as usize) } }
    pub fn bounds(&self) -> Rect { Rect::new(0, 0, self.w, self.h) }
    pub fn cut(&self, part: Rect) -> Picture {
        let p = part.within(self.bounds()); let mut data = Vec::with_capacity((4 * p.w * p.h) as usize);
        for y in p.y..p.y + p.h { let at = 4 * (y * self.w + p.x) as usize; data.extend_from_slice(&self.data[at..at + 4 * p.w as usize]); }
        Picture { w: p.w, h: p.h, data }
    }
    pub fn put(&mut self, from: &Picture, x: i32, y: i32) {
        let to = Rect::new(x, y, from.w, from.h).within(self.bounds());
        for row in 0..to.h { let (a, b, n) = (4 * ((to.y + row) * self.w + to.x) as usize, 4 * ((to.y - y + row) * from.w + to.x - x) as usize, 4 * to.w as usize); self.data[a..a + n].copy_from_slice(&from.data[b..b + n]); }
    }
    /// A smooth copy of another size. Smaller ones take all points into account.
    pub fn resized(&self, w: i32, h: i32) -> Picture {
        let (w, h) = (w.max(1), h.max(1));
        if (w, h) == (self.w, self.h) { return self.clone(); }
        let (across, down) = (weights(self.w, w), weights(self.h, h));
        // Row by row, because that is several times faster than point by point. These copies are most of the work of a visit.
        let (from, wide) = (4 * self.w as usize, 3 * w as usize); let mut mid = vec![0f32; wide * self.h as usize];
        for (old, new) in self.data.chunks_exact(from).zip(mid.chunks_exact_mut(wide)) { for (q, (at, ws)) in new.chunks_exact_mut(3).zip(&across) {
            let mut sum = [0f32; 3]; for (c, f) in old[4 * at..].chunks_exact(4).zip(ws) { for k in 0..3 { sum[k] += f * c[k] as f32; } } q.copy_from_slice(&sum);
        } }
        let mut out = Picture::new(w, h, [0; 3]); let mut sum = vec![0f32; wide];
        for ((at, ws), new) in down.iter().zip(out.data.chunks_exact_mut(4 * w as usize)) {
            sum.fill(0.0); for (row, f) in mid[wide * at..].chunks_exact(wide).zip(ws) { for (s, v) in sum.iter_mut().zip(row) { *s += f * v; } }
            for (q, c) in new.chunks_exact_mut(4).zip(sum.chunks_exact(3)) { for k in 0..3 { q[k] = (c[k] + 0.5).clamp(0.0, 255.0) as u8; } }
        }
        out
    }
}
/// For each new point: the first old one that counts, and how much each counts.
fn weights(from: i32, to: i32) -> Vec<(usize, Vec<f32>)> {
    let step = from as f32 / to as f32; let wide = step.max(1.0);
    let cubic = |x: f32| { let x = x.abs(); if x < 1.0 { (1.5 * x - 2.5) * x * x + 1.0 } else if x < 2.0 { ((-0.5 * x + 2.5) * x - 4.0) * x + 2.0 } else { 0.0 } };
    (0..to).map(|n| {
        let mid = (n as f32 + 0.5) * step - 0.5;
        let (a, b) = (((mid - 2.0 * wide).ceil() as i32).clamp(0, from - 1), ((mid + 2.0 * wide).floor() as i32).clamp(0, from - 1));
        let mut ws: Vec<f32> = (a..=b).map(|i| cubic((i as f32 - mid) / wide)).collect();
        let sum: f32 = ws.iter().sum(); if sum.abs() < 1e-6 { let even = 1.0 / ws.len() as f32; ws.fill(even); } else { for w in &mut ws { *w /= sum; } }
        (a as usize, ws)
    }).collect()
}

#[cfg(test)]
pub mod tests {
    use super::*;
    pub fn load(path: &std::path::Path) -> Picture {
        let mut d = png::Decoder::new(std::fs::File::open(path).unwrap()); d.set_transformations(png::Transformations::normalize_to_color8());
        let mut r = d.read_info().unwrap(); let mut b = vec![0; r.output_buffer_size()]; let i = r.next_frame(&mut b).unwrap(); let n = i.color_type.samples();
        Picture { w: i.width as i32, h: i.height as i32, data: b[..i.buffer_size()].chunks(n).flat_map(|c| if n < 3 { [c[0], c[0], c[0], 255] } else { [c[2], c[1], c[0], 255] }).collect() }
    }
    pub fn all(folder: &str) -> Vec<(String, Picture)> {
        let mut f: Vec<_> = std::fs::read_dir(format!("test/{folder}")).unwrap().map(|e| e.unwrap().path()).filter(|p| p.extension().is_some_and(|e| e == "png")).collect(); f.sort();
        f.iter().map(|p| (p.file_stem().unwrap().to_string_lossy().into_owned(), load(p))).collect()
    }
    #[test] fn sizes() {
        let p = Picture::new(40, 20, [10, 20, 30]); for (w, h) in [(80, 40), (13, 7), (1, 1), (40, 20)] { let q = p.resized(w, h); assert_eq!((q.w, q.h), (w, h)); assert!(q.data.chunks(4).all(|c| c[..3] == [10, 20, 30])); }
        assert_eq!(p.cut(Rect::new(30, 10, 50, 50)).bounds(), Rect::new(0, 0, 10, 10));
    }
}
