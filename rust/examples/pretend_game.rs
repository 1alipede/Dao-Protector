//! The whole chain against a pretend game, without Windows: real pictures of gains and of the toolbar go through the real search, the real rules and the real watch.
//! Only the text reader is another one (Tesseract), and nothing is clicked or sent: both are only written down. Time runs as fast as the reader allows.
use dao::{gains::{Eyes, Finder}, picture::{Picture, Rect}, rules::*, watch::*};
use std::{collections::HashMap, io::Write, path::Path, process::{Command, Stdio}, sync::{Arc, Mutex}, time::Duration};

fn load(p: &Path) -> Picture {
    let mut d = png::Decoder::new(std::fs::File::open(p).unwrap()); d.set_transformations(png::Transformations::normalize_to_color8()); let mut r = d.read_info().unwrap(); let mut b = vec![0; r.output_buffer_size()]; let i = r.next_frame(&mut b).unwrap(); let n = i.color_type.samples();
    Picture { w: i.width as i32, h: i.height as i32, data: b[..i.buffer_size()].chunks(n).flat_map(|c| [c[2], c[1], c[0], 255]).collect() }
}
struct Tesseract { known: HashMap<Vec<u8>, Vec<String>> }
impl Eyes for Tesseract { fn lines(&mut self, p: &Picture) -> Vec<String> {
    if let Some(l) = self.known.get(&p.data) { return l.clone(); }
    let mut c = Command::new("tesseract").args(["-", "-", "--psm", "6"]).stdin(Stdio::piped()).stdout(Stdio::piped()).stderr(Stdio::null()).spawn().unwrap();
    let mut b = format!("P6\n{} {}\n255\n", p.w, p.h).into_bytes(); b.extend(p.data.chunks(4).flat_map(|q| [q[2], q[1], q[0]])); let mut to = c.stdin.take().unwrap(); let _ = to.write_all(&b); drop(to);
    let l: Vec<String> = String::from_utf8_lossy(&c.wait_with_output().unwrap().stdout).lines().map(|s| s.trim().to_string()).filter(|s| !s.is_empty()).collect(); self.known.insert(p.data.clone(), l.clone()); l
} }
/// From second to second: g gains, n no gains and an idle toolbar, m minimized, c closed.
struct Pretend { at: Time, script: Vec<char>, gains: Vec<Picture>, idle: Picture, finder: Finder, eyes: Tesseract, heals: bool, log: Vec<String>, read: (u32, u32) }
impl Pretend { fn c(&self) -> char { let c = self.script[((self.at / SECOND) as usize).min(self.script.len() - 1)]; if self.heals && c == 'n' { 'g' } else { c } } }
impl Game for Pretend {
    fn now(&self) -> Time { self.at } fn window(&mut self) -> isize { if self.c() == 'c' { 0 } else { 5 } } fn front(&self) -> isize { 6 }
    fn take(&mut self) -> Result<Result<Picture, View>, String> { Ok(match self.c() { 'c' => Err(View::Closed), 'm' => Err(View::Minimized), 'g' => Ok(self.gains[(self.at / SECOND) as usize % self.gains.len()].clone()), _ => Ok(self.idle.clone()) }) }
    fn gain(&mut self, p: &Picture) -> Option<String> { let g = self.finder.find(&mut self.eyes, p); if self.c() == 'g' { self.read.1 += 1; if g.is_some() { self.read.0 += 1; } } else if let Some(g) = &g { self.log.push(format!("WRONG: a gain where none is: {g}")); } g }
    fn text(&mut self, _: &Picture) -> String { String::new() }
    fn click(&mut self, wanted: &dyn Fn() -> bool) -> bool { if wanted() { self.log.push(format!("{:>4} s  right-click against the idle kick", self.at / SECOND)); true } else { false } }
    fn press(&mut self, at: (f64, f64), wanted: &dyn Fn() -> bool) -> bool { if !wanted() { return false; } self.log.push(format!("{:>4} s  pressed the toolbar at {:.0}, {:.0}", self.at / SECOND, at.0 * 1920.0, at.1 * 1040.0)); self.heals = true; true }
    fn quiet(&self) -> bool { true } fn playing(&mut self) -> bool { false } fn walks(&mut self) -> bool { false }
}
fn main() {
    let bar = load(Path::new("test/toolbar/idle idle 12.png")); let scene = |gain: Option<&Picture>| { let mut b = Picture::new(1920, 1040, [96, 72, 8]); if let Some(p) = gain { b.put(p, 1151 - p.w, 72); } b.put(&bar.cut(Rect::new(0, 0, 960, 198)), 480, 842); b };
    for (title, files, shown, afk, script) in [
        ("Qi over water, then it stops, without Anti AFK", ["water/+41.2T Qi 007", "water/+41.2T Qi 009", "water/+41.2T Qi 021"], "+41.2T Qi", false, [('g', 20), ('n', 45), ('g', 10)]),
        ("Qi on snow, minimized, then back", ["snow/+27.5T Qi 4124", "snow/+27.5T Qi 4142", "snow/+27.5T Qi 4111"], "+27.5T Qi", false, [('g', 20), ('m', 45), ('g', 10)]),
        ("Physique on snow, then it stops, with Anti AFK", ["snow/+306.6T Physique 002", "snow/+306.6T Physique 008", "snow/+306.6T Physique 004"], "+306.6T Physique", true, [('g', 20), ('n', 60), ('g', 20)]),
        ("Qi, then Roblox closes", ["water/+13.7T Qi 000", "water/+13.7T Qi 003", "water/+13.7T Qi 022"], "+13.7T Qi", false, [('g', 20), ('c', 45), ('c', 1)])] {
        let gains: Vec<Picture> = files.iter().map(|f| scene(Some(&load(Path::new(&format!("test/{f}.png")))))).collect();
        let mut game = Pretend { at: 0, script: script.iter().flat_map(|(c, n)| vec![*c; *n]).collect(), gains, idle: scene(None), finder: Finder::default(), eyes: Tesseract { known: HashMap::new() }, heals: false, log: vec![], read: (0, 0) };
        let (control, sent, said) = (Control::default(), Arc::new(Mutex::new(vec![])), Mutex::new(vec![])); control.afk.lock().unwrap().set(0, afk, 1); let s = sent.clone();
        let mail = Mail::new(Arc::new(move |_, body, shot| { s.lock().unwrap().push(format!("{}{}", body.split("\"title\":\"").nth(1).unwrap().split('"').next().unwrap(), if shot.is_some() { ", with a picture" } else { "" })); None }), control.stop.clone(), 5); mail.reach("pretend", "");
        let mut r: Runner<Pretend, NoErrands> = Runner::new(0, 30, control, mail, NoErrands); let end = game.script.len() as i64;
        for n in 0..end { game.at = n * SECOND; let at = n; r.look(&mut game, &|s| { let mut a = said.lock().unwrap(); let t = s.text.split(" seconds").next().unwrap().trim_end_matches(|c: char| c.is_ascii_digit()).to_string(); if a.last().is_none_or(|(_, o): &(i64, String)| *o != t) { a.push((at, t)); } }); }
        std::thread::sleep(Duration::from_millis(60)); println!("\n== {title}\n   looks at a gain that were read: {} of {}", game.read.0, game.read.1);
        let said = said.into_inner().unwrap(); for (n, t) in &said { println!("   {n:>4} s  {t}"); } for l in &game.log { println!("   {l}"); } for m in sent.lock().unwrap().iter() { println!("   Discord: {m}"); }
        let wrong: Vec<&String> = said.iter().map(|(_, t)| t).filter(|t| t.starts_with("Cultivating: ") && !t.starts_with(&format!("Cultivating: {shown}"))).collect(); println!("   {}", if wrong.is_empty() && said.iter().any(|(_, t)| t.ends_with(shown)) { "OK: only the right gain was shown".into() } else { format!("NOT RIGHT: {wrong:?}") });
    }
}
