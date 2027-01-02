//! The text reader that Windows brings along. Nothing leaves this PC.
use super::{say, Res};
use crate::{gains::Eyes, picture::{Picture, Rect}};
use windows::{core::HSTRING, Globalization::Language, Graphics::Imaging::{BitmapPixelFormat, SoftwareBitmap}, Media::Ocr::{OcrEngine, OcrResult}, Storage::Streams::DataWriter};

pub use crate::menus::Word;
pub struct Reader { engine: OcrEngine }
impl Reader {
    pub fn new() -> Res<Reader> {
        OcrEngine::TryCreateFromUserProfileLanguages().or_else(|_| OcrEngine::TryCreateFromLanguage(&Language::CreateLanguage(&HSTRING::from("en-US"))?))
            .map(|engine| Reader { engine }).map_err(|_| "Windows has no text reader. Add English under Settings > Time & language > Language.".into())
    }
    fn read(&self, p: &Picture) -> windows::core::Result<OcrResult> {
        let to = DataWriter::new()?; to.WriteBytes(&p.data)?;
        let soft = SoftwareBitmap::CreateCopyFromBuffer(&to.DetachBuffer()?, BitmapPixelFormat::Bgra8, p.w, p.h)?;
        self.engine.RecognizeAsync(&soft)?.get()
    }
    /// Word by word, with the place of each.
    pub fn words(&self, p: &Picture) -> Res<Vec<Word>> {
        let run = || -> windows::core::Result<Vec<Word>> {
            let all = self.read(p)?; let tilt = all.TextAngle().and_then(|a| a.Value()).unwrap_or(0.0).to_radians(); let mut out = vec![];
            for l in all.Lines()? { for w in l.Words()? { let r = w.BoundingRect()?; out.push(Word { text: w.Text()?.to_string(), at: back(Rect::new(r.X.round() as i32, r.Y.round() as i32, r.Width.round() as i32, r.Height.round() as i32), tilt, p.w, p.h) }); } }
            Ok(out)
        };
        run().map_err(say)
    }
    pub fn text(&mut self, p: &Picture) -> String { self.lines(p).join(" ") }
}
impl Eyes for Reader {
    fn lines(&mut self, p: &Picture) -> Vec<String> {
        let run = || -> windows::core::Result<Vec<String>> { self.read(p)?.Lines()?.into_iter().map(|l| Ok(l.Text()?.to_string())).collect() };
        run().unwrap_or_default()
    }
}
/// One tilted text is enough for Windows to turn the whole picture before it reads, so the places are turned back around the middle.
fn back(r: Rect, tilt: f64, w: i32, h: i32) -> Rect {
    if tilt == 0.0 { return r; }
    let (hw, hh, rw, rh) = (w as f64 / 2.0, h as f64 / 2.0, r.w as f64 / 2.0, r.h as f64 / 2.0); let (x, y, c, s) = (r.x as f64 + rw - hw, r.y as f64 + rh - hh, tilt.cos(), tilt.sin());
    Rect { x: (hw + x * c - y * s - rw).round() as i32, y: (hh + x * s + y * c - rh).round() as i32, ..r }
}
