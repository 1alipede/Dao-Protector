//! Drawing with GDI+, the part of Windows that the original draws with through System.Drawing. Everything here is safe to use:
//! each thing frees itself, and when Windows has no memory for one, drawing with it does nothing.
//! Pictures are plain memory that GDI+ draws into. Copying and mixing them is done here, without a call into Windows for each one.
use crate::{picture::Rect, window::color::Color};
use std::{cell::{Cell, RefCell}, collections::HashMap, ptr::{null, null_mut}, rc::Rc};
use windows::{core::{HSTRING, PCWSTR}, Win32::{Graphics::GdiPlus::*, UI::{Shell::SHCreateMemStream, WindowsAndMessaging::HICON}}};

pub use windows::Win32::Graphics::GdiPlus::{PointF, RectF};
pub const fn pt(x: f32, y: f32) -> PointF { PointF { X: x, Y: y } }
pub const fn rc(x: f32, y: f32, w: f32, h: f32) -> RectF { RectF { X: x, Y: y, Width: w, Height: h } }
pub fn inflate(r: RectF, by: f32) -> RectF { rc(r.X - by, r.Y - by, r.Width + 2.0 * by, r.Height + 2.0 * by) }
/// To whole numbers, halves to the even one, as .NET does it.
pub fn round(n: f32) -> i32 { (n as f64).round_ties_even() as i32 }
/// 32 bits for each point, multiplied with their alpha.
const PARGB: i32 = 0xE200B;

/// Once for the program, before anything is drawn.
pub fn start() -> Result<(), String> {
    thread_local!(static ON: Cell<bool> = const { Cell::new(false) });
    if ON.get() { return Result::Ok(()); } let (mut token, input) = (0usize, GdiplusStartupInput { GdiplusVersion: 1, ..Default::default() }); let s = unsafe { GdiplusStartup(&mut token, &input, null_mut()) }; if s.0 != 0 { return Err(format!("Windows cannot draw (GDI+ {}).", s.0)); } ON.set(true); Result::Ok(())
}

// ---- Pictures

pub struct Pic { pub w: i32, pub h: i32, mem: *mut u32, bmp: *mut GpBitmap }
impl Pic {
    /// A clear one.
    pub fn new(w: i32, h: i32) -> Pic {
        let (w, h) = (w.clamp(1, 16000), h.clamp(1, 16000)); let mem = Box::into_raw(vec![0u32; (w * h) as usize].into_boxed_slice()) as *mut u32; let mut bmp = null_mut();
        // SAFETY: the memory has w * h points and lives as long as the picture, which is freed first.
        unsafe { GdipCreateBitmapFromScan0(w, h, w * 4, PARGB, Some(mem as *const u8), &mut bmp); } Pic { w, h, mem, bmp }
    }
    pub fn rect(&self) -> Rect { Rect::new(0, 0, self.w, self.h) }
    /// Its points, row after row.
    pub fn dots<T>(&self, f: impl FnOnce(&mut [u32]) -> T) -> T {
        // SAFETY: nobody else holds these points: GDI+ uses them only inside of its calls, a picture stays on one thread, and nothing here borrows the same picture twice.
        f(unsafe { std::slice::from_raw_parts_mut(self.mem, (self.w * self.h) as usize) })
    }
    pub fn graphics(&self) -> Graphics<'_> { let mut g = null_mut(); unsafe { GdipGetImageGraphicsContext(self.bmp as *mut GpImage, &mut g); } Graphics { g, to: self, limit: Cell::new(self.rect()) } }
    /// A PNG or JPEG file that is in the app.
    pub fn load(file: &[u8]) -> Pic {
        unsafe {
            let (mut from, mut w, mut h) = (null_mut(), 0, 0); let Some(s) = SHCreateMemStream(Some(file)) else { return Pic::new(1, 1); }; if GdipCreateBitmapFromStream(&s, &mut from).0 != 0 { return Pic::new(1, 1); }
            GdipGetImageWidth(from as *mut GpImage, &mut w); GdipGetImageHeight(from as *mut GpImage, &mut h); let p = Pic::new(w as i32, h as i32); let g = p.graphics(); GdipSetCompositingMode(g.g, CompositingModeSourceCopy); GdipSetInterpolationMode(g.g, InterpolationModeNearestNeighbor); GdipDrawImageRectI(g.g, from as *mut GpImage, 0, 0, p.w, p.h); drop(g); GdipDisposeImage(from as *mut GpImage); p
        }
    }
    /// A part of it in another size, smooth.
    pub fn sized(&self, part: Rect, w: i32, h: i32) -> Pic { let (w, h) = (w.max(1), h.max(1)); let (sx, sy) = (part.w as f64 / w as f64, part.h as f64 / h as f64); self.resample(w, h, weights(part.x, part.w, w, sx, 0.0, true), weights(part.y, part.h, h, sy, 0.0, true), 1.0) }
    /// All of it, laid on a clear picture of w by h, so large and so far from its corner, in parts of a point. `strong`: how much of it, 0 to 1.
    pub fn laid(&self, w: i32, h: i32, x: f64, y: f64, wide: f64, high: f64, strong: f32) -> Pic { self.resample(w, h, weights(0, self.w, w, self.w as f64 / wide, x, false), weights(0, self.h, h, self.h as f64 / high, y, false), strong) }
    fn resample(&self, w: i32, h: i32, across: Vec<(usize, Vec<f32>)>, down: Vec<(usize, Vec<f32>)>, strong: f32) -> Pic {
        let p = Pic::new(w, h); let (w, sw) = (p.w as usize, self.w as usize);
        self.dots(|from| p.dots(|to| {
            // Only the rows that are needed.
            let (top, end) = (down.iter().filter(|d| !d.1.is_empty()).map(|d| d.0).min().unwrap_or(0), down.iter().map(|d| d.0 + d.1.len()).max().unwrap_or(0)); let mut mid = vec![[0f32; 4]; w * end.saturating_sub(top)];
            for y in top..end { let row = &from[y * sw..(y + 1) * sw]; for (x, (a, ws)) in across.iter().enumerate() { let mut s = [0f32; 4]; for (c, f) in row[*a..*a + ws.len()].iter().zip(ws) { for (n, v) in c.to_le_bytes().iter().enumerate() { s[n] += *v as f32 * f; } } mid[(y - top) * w + x] = s; } }
            for (y, (a, ws)) in down.iter().enumerate() { for x in 0..w { let mut s = [0f32; 4]; for (n, f) in ws.iter().enumerate() { let m = mid[(a - top + n) * w + x]; for i in 0..4 { s[i] += m[i] * f; } }
                let a = (s[3] * strong + 0.5).clamp(0.0, 255.0) as u8; let c = |n: usize| ((s[n] * strong + 0.5).clamp(0.0, 255.0) as u8).min(a); to[y * w + x] = u32::from_le_bytes([c(0), c(1), c(2), a]); } }
        })); p
    }
    /// How bright each point is, from 0 to 255, for a gray picture.
    pub fn light(&self) -> Vec<u8> { self.dots(|d| d.iter().map(|c| (c >> 8) as u8).collect()) }
    /// So much of the color at each point as the gray picture says.
    pub fn tint(light: &[u8], w: i32, h: i32, c: Color) -> Pic { let of: Vec<u32> = (0..256).map(|n| c.alpha((n * c.a() / 255) as u8).flat()).collect(); let p = Pic::new(w, h); p.dots(|d| for (d, l) in d.iter_mut().zip(light) { *d = of[*l as usize]; }); p }
    /// A round light without an edge. `how`: how much of the color is there, in even steps from the edge to the middle. It is worked out here and not by GDI+, so it is the same everywhere.
    pub fn halo(w: i32, h: i32, c: Color, how: &[f32]) -> Pic {
        let p = Pic::new(w, h); let (x0, y0, last, of) = (p.w as f32 / 2.0, p.h as f32 / 2.0, how.len() - 1, (0..256).map(|a| c.alpha(a as u8).flat()).collect::<Vec<u32>>());
        p.dots(|d| for (y, row) in d.chunks_exact_mut(p.w as usize).enumerate() { for (x, to) in row.iter_mut().enumerate() {
            let near = (1.0 - ((x as f32 + 0.5 - x0) / x0).hypot((y as f32 + 0.5 - y0) / y0)) * last as f32; if near <= 0.0 { continue; } let n = (near as usize).min(last - 1); *to = of[(c.a() as f32 * (how[n] + (how[n + 1] - how[n]) * (near - n as f32)) + 0.5) as usize];
        } }); p
    }
    /// Upside down.
    pub fn flipped(&self) -> Pic { let p = Pic::new(self.w, self.h); let w = self.w as usize; self.dots(|a| p.dots(|b| for (to, from) in b.chunks_exact_mut(w).zip(a.chunks_exact(w).rev()) { to.copy_from_slice(from); })); p }
    /// Copies a part of another picture over this one. Places outside of either are left out.
    pub fn copy(&self, from: &Pic, x: i32, y: i32, part: Rect) { if let Some((to, part)) = both(self.rect(), x, y, from.rect(), part) { let n = to.w as usize; self.rows(from, to, part, |a, b| a[..n].copy_from_slice(&b[..n])); } }
    /// Lays a part of another picture over this one, inside of `clip`. `strong`: 0 to 1.
    pub fn lay(&self, clip: Rect, from: &Pic, x: i32, y: i32, part: Rect, strong: f64) {
        let s = (256.0 * strong).clamp(0.0, 256.0) as u32; if s == 0 { return; }
        if let Some((to, part)) = both(clip.within(self.rect()), x, y, from.rect(), part) { self.rows(from, to, part, |a, b| if s == 256 { for (d, c) in a.iter_mut().zip(b) { *d = over(*d, *c); } } else { for (d, c) in a.iter_mut().zip(b) { *d = over(*d, less(*c, s)); } }); }
    }
    /// The same, stretched to `to` without being smooth.
    pub fn stretch(&self, clip: Rect, from: &Pic, to: Rect, part: Rect, strong: f64) {
        let (s, part, all) = ((256.0 * strong).clamp(0.0, 256.0) as u32, part.within(from.rect()), to.within(clip).within(self.rect())); if s == 0 || part.w < 1 || part.h < 1 { return; } let (w, fw) = (self.w, from.w);
        self.dots(|d| from.dots(|f| for y in all.y..all.y + all.h { let fy = part.y + (y - to.y) * part.h / to.h; for x in all.x..all.x + all.w { let fx = part.x + (x - to.x) * part.w / to.w; let at = &mut d[(y * w + x) as usize]; *at = over(*at, less(f[(fy * fw + fx) as usize], s)); } }));
    }
    fn rows(&self, from: &Pic, to: Rect, part: Rect, mut f: impl FnMut(&mut [u32], &[u32])) { let (w, fw, n) = (self.w, from.w, to.w as usize); self.dots(|d| from.dots(|s| for y in 0..to.h { let (a, b) = (((to.y + y) * w + to.x) as usize, ((part.y + y) * fw + part.x) as usize); f(&mut d[a..a + n], &s[b..b + n]); })); }
    /// As an icon of Windows. Who takes it has to destroy it.
    pub fn icon(&self) -> HICON { let mut h = HICON::default(); unsafe { GdipCreateHICONFromBitmap(self.bmp, &mut h); } h }
    /// For the files of the tests.
    pub fn picture(&self) -> crate::picture::Picture { crate::picture::Picture { w: self.w, h: self.h, data: self.dots(|d| d.iter().flat_map(|c| c.to_le_bytes()).collect()) } }
}
impl Drop for Pic { fn drop(&mut self) { unsafe { GdipDisposeImage(self.bmp as *mut GpImage); drop(Box::from_raw(std::ptr::slice_from_raw_parts_mut(self.mem, (self.w * self.h) as usize))); } } }
/// The part that both pictures have: where it goes, and where it comes from.
fn both(clip: Rect, x: i32, y: i32, from: Rect, part: Rect) -> Option<(Rect, Rect)> { let p = part.within(from); let (x, y) = (x + p.x - part.x, y + p.y - part.y); let to = Rect::new(x, y, p.w, p.h).within(clip); (to.w > 0 && to.h > 0).then(|| (to, Rect::new(p.x + to.x - x, p.y + to.y - y, to.w, to.h))) }
/// One point over another. Two of its four parts are worked out at once.
#[inline(always)] fn over(d: u32, s: u32) -> u32 { let k = 256 - ((s >> 24) + (s >> 31)); let a = (d & 0xff00ff) * k >> 8 & 0xff00ff; let b = (d >> 8 & 0xff00ff) * k & 0xff00ff00; s.wrapping_add(a | b) }
#[inline(always)] fn less(s: u32, k: u32) -> u32 { ((s & 0xff00ff) * k >> 8 & 0xff00ff) | ((s >> 8 & 0xff00ff) * k & 0xff00ff00) }
/// For each new point: the first old one that counts, and how much each counts. `step`: old points for one new one, `off`: where the old ones begin. `fill`: the edge goes on, otherwise nothing is there.
fn weights(from: i32, n: i32, to: i32, step: f64, off: f64, fill: bool) -> Vec<(usize, Vec<f32>)> {
    let wide = step.max(1.0); let cubic = |x: f64| { let x = x.abs(); if x < 1.0 { (1.5 * x - 2.5) * x * x + 1.0 } else if x < 2.0 { ((-0.5 * x + 2.5) * x - 4.0) * x + 2.0 } else { 0.0 } };
    (0..to).map(|i| {
        let mid = (i as f64 + 0.5 - off) * step - 0.5; let (a, b) = ((mid - 2.0 * wide).ceil() as i32, (mid + 2.0 * wide).floor() as i32); let all: f64 = (a..=b).map(|j| cubic((j as f64 - mid) / wide)).sum(); let (c, d) = (a.max(0), b.min(n - 1)); if c > d { return (from as usize, vec![]); }
        let mut ws: Vec<f32> = (c..=d).map(|j| (cubic((j as f64 - mid) / wide) / all) as f32).collect(); if fill { let s: f32 = ws.iter().sum(); if s.abs() > 1e-6 { for w in &mut ws { *w /= s; } } } ((from + c) as usize, ws)
    }).collect()
}

// ---- Brushes, pens and shapes

pub struct Brush(*mut GpBrush);
impl Drop for Brush { fn drop(&mut self) { unsafe { GdipDeleteBrush(self.0); } } }
impl Brush {
    pub fn solid(c: Color) -> Brush { let mut b = null_mut(); unsafe { GdipCreateSolidFill(c.0, &mut b); } Brush(b as *mut GpBrush) }
    /// From one color to another over this box. `angle`: 0 to the right, 90 down.
    pub fn line(r: RectF, a: Color, b: Color, angle: f32) -> Brush { let mut p = null_mut(); unsafe { GdipCreateLineBrushFromRectWithAngle(&r, a.0, b.0, angle, false, WrapModeTile, &mut p); } Brush(p as *mut GpBrush) }
    /// How far the second color is there at each place between 0 and 1.
    pub fn blend(self, at: &[f32], how: &[f32]) -> Brush { unsafe { GdipSetLineBlend(self.0 as *mut GpLineGradient, how.as_ptr(), at.as_ptr(), at.len().min(how.len()) as i32); } self }
    /// Several colors, each at its place between 0 and 1.
    pub fn colors(self, at: &[f32], c: &[Color]) -> Brush { let c: Vec<u32> = c.iter().map(|c| c.0).collect(); unsafe { GdipSetLinePresetBlend(self.0 as *mut GpLineGradient, c.as_ptr(), at.as_ptr(), at.len().min(c.len()) as i32); } self }
    /// From the edge of a shape to its middle.
    pub fn glow(p: &Path, middle: Color, edge: Color) -> Brush { let mut b = null_mut(); unsafe { GdipCreatePathGradientFromPath(p.0, &mut b); GdipSetPathGradientCenterColor(b, middle.0); GdipSetPathGradientSurroundColorsWithCount(b, &edge.0, &mut 1); } Brush(b as *mut GpBrush) }
    /// A picture again and again, moved by x and y. It has a copy of the picture.
    pub fn picture(p: &Pic, x: f32, y: f32) -> Brush { let mut b = null_mut(); unsafe { GdipCreateTexture(p.bmp as *mut GpImage, WrapModeTile, &mut b); GdipTranslateTextureTransform(b, x, y, MatrixOrderPrepend); } Brush(b as *mut GpBrush) }
}
pub struct Pen(*mut GpPen);
impl Drop for Pen { fn drop(&mut self) { unsafe { GdipDeletePen(self.0); } } }
#[derive(Clone, Copy, PartialEq)] pub enum Cap { Flat, Round, Point }
impl Pen {
    pub fn new(c: Color, w: f32) -> Pen { let mut p = null_mut(); unsafe { GdipCreatePen1(c.0, w, UnitWorld, &mut p); } Pen(p) }
    pub fn of(b: &Brush, w: f32) -> Pen { let mut p = null_mut(); unsafe { GdipCreatePen2(b.0, w, UnitWorld, &mut p); } Pen(p) }
    pub fn caps(self, a: Cap, b: Cap) -> Pen { let c = |c| match c { Cap::Flat => LineCapFlat, Cap::Round => LineCapRound, Cap::Point => LineCapTriangle }; unsafe { GdipSetPenLineCap197819(self.0, c(a), c(b), DashCapFlat); } self }
    pub fn round(self) -> Pen { let p = self.caps(Cap::Round, Cap::Round); unsafe { GdipSetPenLineJoin(p.0, LineJoinRound); } p }
    pub fn joined(self) -> Pen { unsafe { GdipSetPenLineJoin(self.0, LineJoinRound); } self }
    pub fn dashes(self, d: &[f32]) -> Pen { unsafe { GdipSetPenDashArray(self.0, d.as_ptr(), d.len() as i32); } self }
}
pub struct Path(*mut GpPath);
impl Drop for Path { fn drop(&mut self) { unsafe { GdipDeletePath(self.0); } } }
impl Default for Path { fn default() -> Self { Path::new() } }
impl Path {
    pub fn new() -> Path { let mut p = null_mut(); unsafe { GdipCreatePath(FillModeAlternate, &mut p); } Path(p) }
    /// Where lines cross, it is filled too.
    pub fn whole(self) -> Path { unsafe { GdipSetPathFillMode(self.0, FillModeWinding); } self }
    pub fn arc(&self, x: f32, y: f32, w: f32, h: f32, from: f32, sweep: f32) -> &Path { unsafe { GdipAddPathArc(self.0, x, y, w, h, from, sweep); } self }
    pub fn line(&self, a: PointF, b: PointF) -> &Path { unsafe { GdipAddPathLine(self.0, a.X, a.Y, b.X, b.Y); } self }
    #[allow(clippy::too_many_arguments)] pub fn bezier(&self, x1: f32, y1: f32, x2: f32, y2: f32, x3: f32, y3: f32, x4: f32, y4: f32) -> &Path { unsafe { GdipAddPathBezier(self.0, x1, y1, x2, y2, x3, y3, x4, y4); } self }
    pub fn ellipse(&self, r: RectF) -> &Path { unsafe { GdipAddPathEllipse(self.0, r.X, r.Y, r.Width, r.Height); } self }
    pub fn rectangle(&self, r: RectF) -> &Path { unsafe { GdipAddPathRectangle(self.0, r.X, r.Y, r.Width, r.Height); } self }
    pub fn polygon(&self, p: &[PointF]) -> &Path { unsafe { GdipAddPathPolygon(self.0, p.as_ptr(), p.len() as i32); } self }
    pub fn close(&self) -> &Path { unsafe { GdipClosePathFigure(self.0); } self }
    pub fn begin(&self) -> &Path { unsafe { GdipStartPathFigure(self.0); } self }
    pub fn bounds(&self) -> RectF { let mut r = RectF::default(); unsafe { GdipGetPathWorldBounds(self.0, &mut r, null(), null()); } r }
    /// The numbers of the matrix in the order of .NET: m11, m12, m21, m22, dx, dy.
    pub fn transform(&self, m: [f32; 6]) { let mut x = null_mut(); unsafe { GdipCreateMatrix2(m[0], m[1], m[2], m[3], m[4], m[5], &mut x); GdipTransformPath(self.0, x); GdipDeleteMatrix(x); } }
    /// Its points, when all of it is made of short straight lines.
    pub fn points(&self, fine: f32) -> Vec<PointF> { unsafe { GdipFlattenPath(self.0, null_mut(), fine); let mut n = 0; GdipGetPointCount(self.0, &mut n); let mut p = vec![PointF::default(); n.max(0) as usize]; GdipGetPathPoints(self.0, p.as_mut_ptr(), n); p } }
    /// A shape out of lines such as "M 0 0 L 5 5 C 1 1 2 2 3 3 Z": M, L and C with places, and Z.
    pub fn shape(mark: &str) -> Path {
        let p = Path::new(); let mut t = mark.split(' '); let mut at = pt(0.0, 0.0);
        while let Some(kind) = t.next() {
            let mut next = || { let mut n = || t.next().and_then(|s| s.parse().ok()).unwrap_or(0.0); pt(n(), n()) };
            match kind { "Z" => { p.close(); } "M" => { p.begin(); at = next(); } "L" => { let to = next(); p.line(at, to); at = to; } _ => { let (a, b, to) = (next(), next(), next()); p.bezier(at.X, at.Y, a.X, a.Y, b.X, b.Y, to.X, to.Y); at = to; } }
        } p
    }
    /// A box with round corners.
    pub fn rounded(r: RectF, c: f32) -> Path { let p = Path::new(); let (d, right, low) = (2.0 * c, r.X + r.Width, r.Y + r.Height); p.arc(r.X, r.Y, d, d, 180.0, 90.0).arc(right - d, r.Y, d, d, 270.0, 90.0).arc(right - d, low - d, d, d, 0.0, 90.0).arc(r.X, low - d, d, d, 90.0, 90.0).close(); p }
}

// ---- Drawing

pub struct Graphics<'a> { g: *mut GpGraphics, /** The picture that it draws into. */ pub to: &'a Pic, limit: Cell<Rect> }
impl Drop for Graphics<'_> { fn drop(&mut self) { unsafe { GdipDeleteGraphics(self.g); } } }
impl Graphics<'_> {
    pub fn save(&self) -> u32 { let mut s = 0; unsafe { GdipSaveGraphics(self.g, &mut s); } s }
    pub fn restore(&self, s: u32) { unsafe { GdipRestoreGraphics(self.g, s); } }
    pub fn reset(&self) { unsafe { GdipResetWorldTransform(self.g); } }
    pub fn translate(&self, x: f32, y: f32) -> &Self { unsafe { GdipTranslateWorldTransform(self.g, x, y, MatrixOrderPrepend); } self }
    pub fn scale(&self, x: f32, y: f32) -> &Self { unsafe { GdipScaleWorldTransform(self.g, x, y, MatrixOrderPrepend); } self }
    pub fn rotate(&self, a: f32) -> &Self { unsafe { GdipRotateWorldTransform(self.g, a, MatrixOrderPrepend); } self }
    /// Everything round and soft, as all of the app is drawn.
    pub fn smooth(&self) -> &Self { unsafe { GdipSetSmoothingMode(self.g, SmoothingModeAntiAlias); GdipSetTextRenderingHint(self.g, TextRenderingHintAntiAlias); GdipSetPixelOffsetMode(self.g, PixelOffsetModeHighQuality); } self }
    /// For the tests.
    pub fn is_smooth(&self) -> bool { let (mut a, mut b) = (SmoothingMode(0), PixelOffsetMode(0)); unsafe { GdipGetSmoothingMode(self.g, &mut a); GdipGetPixelOffsetMode(self.g, &mut b); } a == SmoothingModeAntiAlias && b == PixelOffsetModeHighQuality }
    /// Whole points only, for thin straight edges.
    pub fn sharp(&self) -> &Self { unsafe { GdipSetSmoothingMode(self.g, SmoothingModeNone); GdipSetPixelOffsetMode(self.g, PixelOffsetModeNone); } self }
    pub fn clip(&self, r: RectF) { unsafe { GdipSetClipRect(self.g, r.X, r.Y, r.Width, r.Height, CombineModeIntersect); } }
    pub fn clip_path(&self, p: &Path) { unsafe { GdipSetClipPath(self.g, p.0, CombineModeIntersect); } }
    pub fn unclip(&self) { unsafe { GdipResetClip(self.g); } }
    /// Only this part of the picture changes from now on, in its own points.
    pub fn only(&self, r: Rect) { self.limit.set(r); let s = self.matrix(); self.reset(); self.unclip(); self.clip(rc(r.x as f32, r.y as f32, r.w as f32, r.h as f32)); self.translate(s[4], s[5]).scale(s[0], s[3]); }
    fn matrix(&self) -> [f32; 6] { let (mut m, mut x) = ([1.0, 0.0, 0.0, 1.0, 0.0, 0.0], null_mut()); unsafe { GdipCreateMatrix(&mut x); GdipGetWorldTransform(self.g, x); GdipGetMatrixElements(x, m.as_mut_ptr()); GdipDeleteMatrix(x); } m }
    /// Copies a picture to whole points, whatever the scale is, but with the place of this drawing. That is quick and stays sharp.
    pub fn stamp(&self, b: &Pic, x: i32, y: i32, strong: f64) { self.stamp_part(b, x, y, b.rect(), strong); }
    pub fn stamp_part(&self, b: &Pic, x: i32, y: i32, part: Rect, strong: f64) { self.flush(); let m = self.matrix(); self.to.lay(self.limit.get(), b, round(m[4]) + x, round(m[5]) + y, part, strong); }
    /// All that was drawn is in the picture now.
    pub fn flush(&self) { unsafe { GdipFlush(self.g, FlushIntentionSync); } }
    pub fn clear(&self, c: Color) { unsafe { GdipGraphicsClear(self.g, c.0); } }

    pub fn fill_ellipse(&self, b: &Brush, r: RectF) { unsafe { GdipFillEllipse(self.g, b.0, r.X, r.Y, r.Width, r.Height); } }
    pub fn fill_rect(&self, b: &Brush, r: RectF) { unsafe { GdipFillRectangle(self.g, b.0, r.X, r.Y, r.Width, r.Height); } }
    pub fn fill_path(&self, b: &Brush, p: &Path) { unsafe { GdipFillPath(self.g, b.0, p.0); } }
    pub fn fill_poly(&self, b: &Brush, p: &[PointF]) { unsafe { GdipFillPolygon(self.g, b.0, p.as_ptr(), p.len() as i32, FillModeAlternate); } }
    pub fn fill_whole(&self, b: &Brush, p: &[PointF]) { unsafe { GdipFillPolygon(self.g, b.0, p.as_ptr(), p.len() as i32, FillModeWinding); } }
    pub fn fill_pie(&self, b: &Brush, r: RectF, from: f32, sweep: f32) { unsafe { GdipFillPie(self.g, b.0, r.X, r.Y, r.Width, r.Height, from, sweep); } }
    pub fn fill_curve(&self, b: &Brush, p: &[PointF], tension: f32) { unsafe { GdipFillClosedCurve2(self.g, b.0, p.as_ptr(), p.len() as i32, tension, FillModeWinding); } }
    pub fn draw_line(&self, p: &Pen, x1: f32, y1: f32, x2: f32, y2: f32) { unsafe { GdipDrawLine(self.g, p.0, x1, y1, x2, y2); } }
    pub fn draw_lines(&self, p: &Pen, l: &[PointF]) { if l.len() > 1 { unsafe { GdipDrawLines(self.g, p.0, l.as_ptr(), l.len() as i32); } } }
    pub fn draw_curve(&self, p: &Pen, l: &[PointF]) { if l.len() > 1 { unsafe { GdipDrawCurve(self.g, p.0, l.as_ptr(), l.len() as i32); } } }
    pub fn draw_arc(&self, p: &Pen, r: RectF, from: f32, sweep: f32) { unsafe { GdipDrawArc(self.g, p.0, r.X, r.Y, r.Width, r.Height, from, sweep); } }
    pub fn draw_ellipse(&self, p: &Pen, r: RectF) { unsafe { GdipDrawEllipse(self.g, p.0, r.X, r.Y, r.Width, r.Height); } }
    pub fn draw_rect(&self, p: &Pen, r: RectF) { unsafe { GdipDrawRectangle(self.g, p.0, r.X, r.Y, r.Width, r.Height); } }
    pub fn draw_path(&self, p: &Pen, l: &Path) { unsafe { GdipDrawPath(self.g, p.0, l.0); } }
    #[allow(clippy::too_many_arguments)] pub fn draw_bezier(&self, p: &Pen, x1: f32, y1: f32, x2: f32, y2: f32, x3: f32, y3: f32, x4: f32, y4: f32) { unsafe { GdipDrawBezier(self.g, p.0, x1, y1, x2, y2, x3, y3, x4, y4); } }
    /// A filled circle, a ring, a full box and a line in one color, because there are so many of them.
    pub fn dot(&self, c: Color, x: f32, y: f32, r: f32) { self.fill_ellipse(&Brush::solid(c), rc(x - r, y - r, 2.0 * r, 2.0 * r)); }
    pub fn ring(&self, c: Color, w: f32, x: f32, y: f32, r: f32) { self.draw_ellipse(&Pen::new(c, w), rc(x - r, y - r, 2.0 * r, 2.0 * r)); }
    pub fn slab(&self, c: Color, x: f32, y: f32, w: f32, h: f32) { self.fill_rect(&Brush::solid(c), rc(x, y, w, h)); }
    pub fn line(&self, c: Color, w: f32, x1: f32, y1: f32, x2: f32, y2: f32) { self.draw_line(&Pen::new(c, w), x1, y1, x2, y2); }

    // ---- Text

    /// `x`, `y`: the upper left corner.
    pub fn text(&self, s: &str, f: &Font, c: Color, x: f32, y: f32) { self.text_in(s, f, c, rc(x, y, 0.0, 0.0), Shape::Line); }
    pub fn text_in(&self, s: &str, f: &Font, c: Color, r: RectF, how: Shape) { let b = Brush::solid(c); let s = HSTRING::from(s); unsafe { GdipDrawString(self.g, PCWSTR(s.as_ptr()), s.len() as i32, f.f, &r, format(how), b.0); } }
}
/// How a text is laid out. Line: one line as wide as it needs. Rows: as many rows as the box needs. Dots: one line that ends in dots when it is too long, in the middle of the height of the box. Loose: the same from the upper edge, with the small room that Windows leaves around words.
#[derive(Clone, Copy, PartialEq, Eq, Hash, Debug)] pub enum Shape { Line, Rows, Dots, Loose }

pub struct Font { f: *mut GpFont, family: Rc<Family>, pub size: f32 }
impl Drop for Font { fn drop(&mut self) { unsafe { GdipDeleteFont(self.f); } } }
/// The collection stays as long as the program: the family is a part of it.
struct Family { f: *mut GpFontFamily, name: &'static str, up: Cell<Option<f32>> }

#[derive(Default)] struct Press { families: HashMap<&'static str, Rc<Family>>, fonts: HashMap<(&'static str, u32), Rc<Font>>, wide: HashMap<(&'static str, u32), HashMap<String, f32>>, count: usize, formats: HashMap<Shape, usize> }
thread_local! { static PRESS: RefCell<Press> = RefCell::default(); static PAPER: Pic = Pic::new(1, 1); }
fn format(how: Shape) -> *const GpStringFormat {
    PRESS.with_borrow_mut(|p| *p.formats.entry(how).or_insert_with(|| unsafe {
        let (mut usual, mut f) = (null_mut(), null_mut()); if how == Shape::Loose { GdipCreateStringFormat(0, 0, &mut f); } else { GdipStringFormatGetGenericTypographic(&mut usual); GdipCloneStringFormat(usual, &mut f); }
        const TRAILING: i32 = 0x800; const ONE_ROW: i32 = 0x1000; let mut flags = 0; GdipGetStringFormatFlags(f, &mut flags);
        match how { Shape::Line => { GdipSetStringFormatFlags(f, flags | TRAILING | ONE_ROW); } Shape::Rows => {} Shape::Dots | Shape::Loose => { GdipSetStringFormatFlags(f, ONE_ROW); GdipSetStringFormatTrimming(f, StringTrimmingEllipsisCharacter); if how == Shape::Dots { GdipSetStringFormatLineAlign(f, StringAlignmentCenter); } } }
        f as usize
    })) as *const GpStringFormat
}
impl Font {
    /// A font that is in the app, so that nobody has to install it. Each size is made once. `size`: in points of the screen.
    pub fn get(name: &'static str, file: &'static [u8], size: f32) -> Rc<Font> {
        PRESS.with_borrow_mut(|p| {
            if let Some(f) = p.fonts.get(&(name, size.to_bits())) { return f.clone(); } if p.fonts.len() > 120 { p.fonts.clear(); }
            let family = p.families.entry(name).or_insert_with(|| unsafe {
                let (mut all, mut one, mut n) = (null_mut(), [null_mut()], 0); GdipNewPrivateFontCollection(&mut all); GdipPrivateAddMemoryFont(all, file.as_ptr() as *const _, file.len() as i32); GdipGetFontCollectionFamilyList(all, &mut one, &mut n);
                if n < 1 { let s = HSTRING::from("Palatino Linotype"); if GdipCreateFontFamilyFromName(PCWSTR(s.as_ptr()), null_mut(), &mut one[0]).0 != 0 { GdipGetGenericFontFamilySerif(&mut one[0]); } } Rc::new(Family { f: one[0], name, up: Default::default() })
            }).clone();
            let mut f = null_mut(); unsafe { GdipCreateFont(family.f, size, 0, UnitPixel, &mut f); } let f = Rc::new(Font { f, family, size }); p.fonts.insert((name, size.to_bits()), f.clone()); f
        })
    }
    /// How wide one line is. Each is measured once, because that is slow.
    pub fn wide(&self, s: &str) -> f32 {
        if s.is_empty() { return 0.0; } let key = (self.family.name, self.size.to_bits()); if let Some(w) = PRESS.with_borrow(|p| p.wide.get(&key).and_then(|m| m.get(s).copied())) { return w; }
        let w = self.measure(s, 0.0, Shape::Line).0; PRESS.with_borrow_mut(|p| { p.count += 1; if p.count > 4000 { p.wide.clear(); p.count = 0; } p.wide.entry(key).or_default().insert(s.into(), w); }); w
    }
    /// How large a text is in a box that is so wide.
    pub fn measure(&self, s: &str, most: f32, how: Shape) -> (f32, f32) { let s = HSTRING::from(s); let (r, mut b) = (rc(0.0, 0.0, most, if most > 0.0 { 9999.0 } else { 0.0 }), RectF::default()); PAPER.with(|p| { let g = p.graphics(); g.smooth(); unsafe { GdipMeasureString(g.g, PCWSTR(s.as_ptr()), s.len() as i32, self.f, &r, format(how), &mut b, null_mut(), null_mut()); } }); (b.Width, b.Height) }
    /// How high one row is.
    pub fn high(&self) -> f32 { let mut h = 0.0; PAPER.with(|p| { let g = p.graphics(); unsafe { GdipGetFontHeight(self.f, g.g, &mut h); } }); h }
    /// Where a line has to begin so that capital letters have their middle at `mid`. Each font has its own room above the letters.
    pub fn middle(&self, mid: f32) -> f32 {
        let up = self.family.up.get().unwrap_or_else(|| { let p = Path::new(); let s = HSTRING::from("H"); let r = RectF::default(); unsafe { GdipAddPathString(p.0, PCWSTR(s.as_ptr()), 1, self.family.f, 0, 1000.0, &r, format(Shape::Line)); } let b = p.bounds(); let up = (b.Y + b.Height / 2.0) / 1000.0; self.family.up.set(Some(up)); up }); mid - self.size * up + 0.6
    }
}

/// What moves is put together here and then copied to the window at once.
pub struct Canvas<'a> { /** For lines and shapes, in the places of the window at 100 %. */ pub g: Graphics<'a>, /** The scale. */ pub k: f32, at: Rect }
impl<'a> Canvas<'a> {
    /// Begins a picture of this part of the window, with the ground in it. `zero`: which place of the window is 0, 0 for what is drawn now.
    pub fn begin(to: &'a Pic, part: Rect, k: f32, ground: &Pic, zero: (i32, i32)) -> Canvas<'a> { to.copy(ground, 0, 0, part); let g = to.graphics(); let at = Rect::new(part.x - zero.0, part.y - zero.1, part.w, part.h); g.smooth().translate(-at.x as f32, -at.y as f32).scale(k, k); Canvas { g, k, at } }
    pub fn p(&self, n: f32) -> i32 { round(n * self.k) }
    /// A picture whose colors are laid over what is there. The places are real points of the window: `c.p(x)`. `strong`: 0 to 1.
    pub fn put(&self, b: &Pic, x: i32, y: i32, strong: f64) { self.part(b, x, y, b.rect(), strong); }
    /// Only a part of the picture.
    pub fn part(&self, b: &Pic, x: i32, y: i32, part: Rect, strong: f64) { self.g.flush(); self.g.to.lay(self.g.to.rect(), b, x - self.at.x, y - self.at.y, part, strong); }
    /// A part in another size, which is not smooth.
    pub fn stretch(&self, b: &Pic, to: Rect, part: Rect, strong: f64) { self.g.flush(); self.g.to.stretch(self.g.to.rect(), b, Rect::new(to.x - self.at.x, to.y - self.at.y, to.w, to.h), part, strong); }
    /// One picture inside of a shape and another one outside of it, such as words that change their color where a shadow lies. `inside`: a mask as large as the pictures.
    pub fn split(&self, inside: &Pic, mask: &Pic, outside: &Pic, x: i32, y: i32) {
        let p = Pic::new(inside.w, inside.h); p.dots(|d| inside.dots(|a| outside.dots(|b| mask.dots(|m| for (((d, a), b), m) in d.iter_mut().zip(a).zip(b).zip(m) { let k = (*m >> 24) + (*m >> 31); *d = less(*a, k).wrapping_add(less(*b, 256 - k)); })))); self.put(&p, x, y, 1.0);
    }
}
