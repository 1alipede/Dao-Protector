//! For the tests: pictures, two readers, and pretend games that fail when anything but the right button is pressed.
//!
//! The games come in two kinds. The painted ones need no pictures of the user: each word is a box whose color is its number, and `Reader` finds those boxes again, also in a part or a larger copy.
//! The real ones show the pictures of the original tests, read by Tesseract, because the reader of Windows does not run here. They are skipped with a note when something is missing.
use super::*;
use std::{cell::{RefCell, RefMut}, collections::HashMap, hash::{DefaultHasher, Hash, Hasher}, io::Write, path::Path, process::{Command, Stdio}, rc::Rc};

// ---- Pictures ----

pub fn load(path: &str) -> Picture {
    if path.ends_with(".png") { return crate::picture::tests::load(Path::new(path)); }
    let mut d = jpeg_decoder::Decoder::new(std::fs::File::open(path).unwrap_or_else(|e| panic!("{path}: {e}"))); let b = d.decode().unwrap(); let i = d.info().unwrap();
    Picture { w: i.width as i32, h: i.height as i32, data: b.chunks(b.len() / (i.width as usize * i.height as usize)).flat_map(|c| if c.len() < 3 { [c[0], c[0], c[0], 255] } else { [c[2], c[1], c[0], 255] }).collect() }
}
pub fn files(folder: &str) -> Vec<String> { let mut f: Vec<String> = std::fs::read_dir(folder).unwrap().map(|e| e.unwrap().path().to_string_lossy().into_owned()).collect(); f.sort(); f }
pub fn sized(p: &Picture, k: f64) -> Picture { p.resized((p.w as f64 * k).round() as i32, (p.h as f64 * k).round() as i32) }
/// True when these folders with pictures are here. Otherwise it says so, and the test is skipped.
pub fn pictures(folders: &[&str]) -> bool { let missing: Vec<&&str> = folders.iter().filter(|f| !Path::new("test").join(f).is_dir()).collect(); if !missing.is_empty() { println!("SKIPPED: no pictures in test/{missing:?}. They are not in the repository, because they show the user's game."); } missing.is_empty() }
/// The same, and Tesseract.
pub fn real(folders: &[&str]) -> bool { let ok = Command::new("tesseract").arg("--version").output().is_ok(); if !ok { println!("SKIPPED: Tesseract is not installed."); } ok && pictures(folders) }

// ---- Readers ----

/// Reads painted words, and with Tesseract also real ones.
#[derive(Default)] pub struct Reader { pub real: bool }
/// What Tesseract says, kept in target/ocr, because the tests show the same pictures over and over. Each word with the number of its line.
/// Black letters on a white page are read as they are. In the game the letters are also read much brighter and with more contrast, because Tesseract overlooks dim and pale ones that the reader of Windows sees.
fn tesseract(p: &Picture) -> Vec<(usize, Word)> {
    if p.w < 3 || p.h < 3 { return vec![]; } if [0, p.data.len() - 4].iter().all(|i| p.data[*i..*i + 3] == [255; 3]) { return pass(p, 1, "6", |v| v).into_iter().map(|w| (w.1, w.2)).collect(); }
    // Where two of them say something else, the one that Tesseract is surer of counts.
    let k = if p.w.max(p.h) <= 2100 { 2 } else { 1 }; let mut found: Vec<(f64, usize, Word)> = vec![]; for (i, (k, change)) in [(k, (|v| v) as fn(i32) -> i32), (k, |v| v * 17 / 10), (k + (k > 1) as i32, |v| (v - 110) * 2)].into_iter().enumerate() { found.extend(pass(p, k, "11", change).into_iter().map(|(sure, n, w)| (sure, i * 1000 + n, w))); }
    found.sort_by(|a, b| b.0.total_cmp(&a.0)); let mut all: Vec<(usize, Word)> = vec![]; for (_, n, w) in found { if w.at.h < 4 { continue; } let much = w.at.w * w.at.h; if !all.iter().any(|(_, o)| { let c = o.at.within(w.at); c.w * c.h * 4 > much.min(o.at.w * o.at.h) }) { all.push((n, w)); } }
    // It swallows the short word "Qi" behind "Refined": then the box is twice as wide as that word.
    for n in 0..all.len() { let (line, r) = (all[n].0, all[n].1.at); if all[n].1.text == "Refined" && r.w > 5 * r.h { all[n].1.at.w = r.w * 3 / 5; all.push((line, Word { text: "Qi".into(), at: Rect::new(r.x + r.w * 4 / 5, r.y, r.w / 6, r.h) })); } }
    // An ornament below a word makes its box too high. Another word that begins at the same height tells how high it is.
    let boxes: Vec<Rect> = all.iter().filter(|(_, w)| w.text.len() > 3 && w.text.chars().all(char::is_alphabetic)).map(|(_, w)| w.at).collect(); for (_, w) in &mut all { if w.text.len() > 3 { if let Some(h) = boxes.iter().filter(|o| (o.y - w.at.y).abs() < 4 && o.h * 6 < w.at.h * 5).map(|o| o.h).max() { w.at.h = h; } } }
    all.sort_by_key(|(n, w)| (*n, w.at.x)); all
}
fn pass(p: &Picture, k: i32, mode: &str, change: fn(i32) -> i32) -> Vec<(f64, usize, Word)> {
    let gray: Vec<u8> = p.data.chunks(4).map(|c| change((c[0] as i32 * 114 + c[1] as i32 * 587 + c[2] as i32 * 299) / 1000).clamp(0, 255) as u8).collect(); let mut h = DefaultHasher::new(); (p.w, p.h, &gray, k, mode).hash(&mut h); let file = format!("target/ocr/{:016x}", h.finish());
    let text = std::fs::read_to_string(&file).unwrap_or_else(|_| {
        let big = Picture { w: p.w, h: p.h, data: gray.iter().flat_map(|g| [*g, *g, *g, 255]).collect() }.resized(p.w * k, p.h * k); let mut page = format!("P5 {} {} 255\n", big.w, big.h).into_bytes(); page.extend(big.data.chunks(4).map(|c| c[0]));
        let mut c = Command::new("tesseract").args(["-", "-", "--psm", mode, "tsv"]).env("OMP_THREAD_LIMIT", "1").stdin(Stdio::piped()).stdout(Stdio::piped()).stderr(Stdio::null()).spawn().unwrap(); let mut to = c.stdin.take().unwrap(); let t = std::thread::spawn(move || { let _ = to.write_all(&page); });
        let out = String::from_utf8_lossy(&c.wait_with_output().unwrap().stdout).into_owned(); t.join().unwrap(); std::fs::create_dir_all("target/ocr").unwrap(); let fresh = format!("{file}.{:?}", std::thread::current().id()); std::fs::write(&fresh, &out).unwrap(); std::fs::rename(&fresh, &file).unwrap(); out
    });
    let mut lines: Vec<String> = vec![];
    text.lines().skip(1).filter_map(|l| { let c: Vec<&str> = l.split('\t').collect(); if c.len() < 12 || c[11].trim().is_empty() || c[10].parse::<f64>().ok()? < 5.0 { return None; } let sure = c[10].parse().unwrap(); let line = c[1..5].join(" "); if lines.last() != Some(&line) { lines.push(line); } let n = |i: usize| c[i].parse::<i32>().unwrap() / k; Some((sure, lines.len(), Word { text: c[11].replace('’', "'"), at: Rect::new(n(6), n(7), n(8).max(1), n(9).max(1)) })) }).collect()
}
thread_local! { static PAINTED: RefCell<Vec<String>> = const { RefCell::new(vec![]) }; }
fn painted(p: &Picture) -> Vec<Word> {
    let c = &p.data; let mut found = vec![];
    for (piece, r) in pieces(p.w, p.h, |i| c[4 * i + 2] == 1 && c[4 * i] % 10 == 5 && c[4 * i + 1] % 10 == 5) { if r.w < 4 || r.h < 4 || piece.len() * 10 < (r.w * r.h * 8) as usize { continue; } let i = 4 * piece[piece.len() / 2]; let id = c[i] as usize / 10 + 25 * (c[i + 1] as usize / 10); if let Some(t) = PAINTED.with_borrow(|all| all.get(id).cloned()) { found.push(Word { text: t, at: r }); } }
    found.sort_by_key(|w| (w.at.y / 8, w.at.x)); found
}
impl Words for Reader { fn words(&mut self, p: &Picture) -> Vec<Word> { let w = painted(p); if !w.is_empty() || !self.real { w } else { tesseract(p).into_iter().map(|w| w.1).collect() } } }
impl Eyes for Reader { fn lines(&mut self, p: &Picture) -> Vec<String> { let w = painted(p); if !w.is_empty() || !self.real { return w.into_iter().map(|w| w.text).collect(); } let mut all: Vec<(usize, String)> = vec![]; for (n, w) in tesseract(p) { match all.last_mut() { Some(l) if l.0 == n => l.1 += &format!(" {}", w.text), _ => all.push((n, w.text)) } } all.into_iter().map(|l| l.1).collect() } }

// ---- Painting ----

pub type Rgb = (u8, u8, u8);
pub const PAPER: Rgb = (236, 232, 222); const BROWN: Rgb = (148, 104, 52); const DARK: Rgb = (40, 36, 32); const RED: Rgb = (190, 32, 42);
pub struct Canvas(pub Picture);
impl Canvas {
    pub fn game() -> Self { let mut c = Canvas(Picture::new(1920, 1040, [90, 80, 120])); for (x, y) in [(0, 0), (12, 0), (-12, 0), (6, 10), (-6, 10), (6, -10), (-6, -10)] { c.middle(230 + x, 57 + y, 7, 7, (250, 250, 250)); } c }
    pub fn fill(&mut self, x: i32, y: i32, right: i32, bottom: i32, c: Rgb) { let r = corners(x, y, right, bottom).within(self.0.bounds()); if r.w > 0 && r.h > 0 { self.0.put(&Picture::new(r.w, r.h, [c.2, c.1, c.0]), r.x, r.y); } }
    pub fn middle(&mut self, x: i32, y: i32, w: i32, h: i32, c: Rgb) { self.fill(x - w / 2, y - h / 2, x - w / 2 + w, y - h / 2 + h, c); }
    /// A word as a box. Its color is its number.
    pub fn word(&mut self, text: &str, x: i32, y: i32, w: i32) { let id = PAINTED.with_borrow_mut(|all| all.iter().position(|t| t == text).unwrap_or_else(|| { all.push(text.into()); all.len() - 1 })); self.middle(x, y, w, 14, (1, (id / 25 * 10 + 5) as u8, (id % 25 * 10 + 5) as u8)); }
    /// Words that stand side by side, around this middle.
    pub fn text(&mut self, text: &str, x: i32, y: i32) { let wide = |w: &str| w.chars().count() as i32 * 8 + 4; let all: Vec<&str> = text.split(' ').collect(); let mut at = x - (all.iter().map(|w| wide(w)).sum::<i32>() + 8 * (all.len() as i32 - 1)) / 2; for w in all { let n = wide(w); if w != "·" { self.word(w, at + n / 2, y, n); } at += n + 8; } }
    fn plan(&mut self, p: &trip::Plan) { for w in p.words { self.word(w.0, w.1 as i32, w.2 as i32, 50); } }
}
/// A page of the menus in `Menus` and `Pouch`.
fn paint(name: &str) -> Picture {
    let mut c = Canvas::game(); let inventory = |c: &mut Canvas| { c.word("Inventory", 960, 271, 90); c.word("Essence", 730, 345, 60); c.word("Misc", 833, 345, 40); };
    match name {
        "play" => { for y in -16..=16i32 { let x = ((256 - y * y) as f64).sqrt() as i32; c.fill(438 - x, 988 + y, 438 + x + 1, 989 + y, (242, 234, 214)); } }
        "journey" => { c.plan(&trip::MENU); c.plan(&reward_trip::JOURNEY); } "character" => { c.plan(&trip::MENU); c.plan(&trip::HEXES); } "profile" => { c.fill(638, 86, 1288, 1011, PAPER); c.plan(&trip::PAGE); }
        "bag misc" => inventory(&mut c), "bag alchemy" => { inventory(&mut c); c.word("Alchemy", 940, 345, 60); } "bag" => { inventory(&mut c); c.word("Alchemy", 940, 345, 60); c.text("Open Alchemy", 1243, 742); }
        "pouch" => { c.text("Medicine Pouch", 741, 183); c.text("Recipe book", 803, 874); c.word("Shop", 1117, 876, 40); } "book" | "pills" | "garden" => c.plan(&pouch::BOOK), "cauldron" => { c.word("Leave", 177, 992, 50); c.word("Book", 1713, 992, 40); }
        _ => {
            c.fill(740, 240, 1180, 820, PAPER); c.word("Active", 926, 274, 52); c.word("Effects", 991, 274, 60); for (w, x, wide) in [("Click", 886, 28), ("pill", 921, 16), ("to", 939, 10), ("pause", 963, 30), ("or", 988, 10), ("resume", 1017, 36), ("it", 1044, 8)] { c.word(w, x, 741, wide); } if name != "blank" { c.fill(905, 757, 1016, 798, BROWN); c.word("Close", 960, 777, 30); }
            let mut line = |a: &str, b: &str, y: i32, paused: bool, both: Option<&str>| { c.word(a, 836, y, 50); c.word(b, 873, y, 18); c.word("Pill", 895, y, 20); if let Some(o) = both { c.word(o, 880, y + 20, 50); } c.middle(1135, y + 12, 50, 14, if paused { RED } else { DARK }); };
            let (qi, physique) = match name { "runs" | "both" => (false, false), "paused" => (true, false), "body" => (false, true), _ => (true, true) }; let both = name == "both";
            if let Some(n) = name.strip_prefix("ask") { c.text(&format!("Resume {}", match n { "" => "Refined Qi Pill?", " body" => "Refined Body Pill?", _ => "Fortune Pill?" }), 960, 499); c.middle(1055, 618, 100, 32, (170, 120, 60)); }
            else if !name.starts_with("list") && name != "blank" { line("Refined", "Qi", 640, qi, both.then_some("Physique")); line("Refined", "Body", 573, physique, both.then_some("Qi")); }
        }
    }
    c.0
}
/// Real pages come from `test/menu`. The profile is always painted: it could show private numbers, so its picture is not here.
fn screen(name: &str, real: bool) -> Picture { if real && name != "profile" { load(&format!("test/menu/{name}.jpg")) } else { paint(if real { name } else { name.trim_end_matches(|c: char| c.is_ascii_digit() || c == ' ') }) } }

fn near(x: f64, y: f64, at: (f64, f64), wide: f64, high: f64) -> bool { (x - at.0).abs() <= wide && (y - at.1).abs() <= high }
/// The real X swings when the mouse arrives, and loses the press of that moment.
#[derive(Default)] struct Tassel { over: At, lost: u32 }
impl Tassel { fn swings(&mut self, p: At) -> bool { if (p.0 - self.over.0).abs() < 0.001 && (p.1 - self.over.1).abs() < 0.001 { return false; } self.over = p; self.lost += 1; true } }

// ---- The trip to the list and the profile ----

pub struct Menus { pub at: String, pub page: i32, pub presses: u32, pub stop: u32, pub journey: bool, pub no_more: bool, pub stuck: bool, pub hits: bool, pub sent: bool, pub bar: bool, pub blank: bool, pub real: bool, pub size: f64, pub way: Vec<String>, tassel: Tassel, all: HashMap<String, Picture> }
impl Menus {
    pub fn new(size: f64, real: bool) -> Self { Menus { at: "play".into(), page: 0, presses: 0, stop: 999, journey: true, no_more: false, stuck: false, hits: false, sent: false, bar: false, blank: false, real, size, way: vec![], tassel: Tassel::default(), all: HashMap::new() } }
    pub fn at(at: &str, real: bool) -> Self { Menus { at: at.into(), ..Self::new(1.0, real) } }
    pub fn lost(&self) -> u32 { self.tassel.lost }
    pub fn way(&self) -> String { self.way.join(" ") }
    pub fn go(&mut self) -> Option<Tour> { let mut r = Reader { real: self.real }; tour(self, &mut r) }
    pub fn tidy(&mut self) -> bool { let mut r = Reader { real: self.real }; close_leftovers(self, &mut r) }
}
impl Hands for Menus {
    fn look(&mut self) -> Option<Picture> {
        let list = self.at == "list"; let name = if list { if self.sent { "covered list".into() } else { format!("list {}", self.page + 1) } } else if self.hits && self.at == "character" { "tilted".into() } else { self.at.clone() }; let (real, size) = (self.real, self.size);
        let mut b = self.all.entry(name.clone()).or_insert_with(|| { let p = screen(&name, real); if size == 1.0 { p } else { sized(&p, size) } }).clone(); let (w, h) = (b.w as f64, b.h as f64); let mut fill = |x: f64, y: f64, wide: f64, high: f64, c: [u8; 3]| b.put(&Picture::new((w * wide) as i32, (h * high) as i32, c), (w * x) as i32, (h * y) as i32);
        if self.no_more && self.at == "play" { fill(0.0, 0.85, 0.3, 0.15, [128, 0, 0]); }
        // Neither the title nor the line above the button can be read.
        if self.bar && list { fill(0.0, 0.24, 1.0, 0.04, [105; 3]); } if self.blank && list { fill(0.4, 0.24, 0.2, 0.05, [220, 245, 245]); fill(0.4, 0.69, 0.2, 0.03, [220, 245, 245]); }
        Some(b)
    }
    fn press(&mut self, p: At) -> bool {
        self.presses += 1; if self.presses > self.stop { return false; } let (x, y) = (p.0 * 1920.0, p.1 * 1040.0); let n = |a: f64, b: f64, w: f64, h: f64| near(x, y, (a, b), w, h); if self.at == "profile" && n(1193.0, 230.0, 12.0, 12.0) && self.tassel.swings(p) { return true; }
        let at = self.at.as_str(); if self.stuck && at == "character" && n(802.0, 660.0, 70.0, 60.0) { return true; }
        let to = if matches!(at, "character" | "journey") && n(960.0, 553.0, 20.0, 20.0) { "play" } else if at == "play" && n(438.0, 988.0, 22.0, 22.0) { "list" } else if matches!(at, "play" | "profile") && n(230.0, 57.0, 14.0, 14.0) { if self.journey { "journey" } else { "character" } } else if at == "list" && if self.sent { n(960.0, 880.0, 110.0, 28.0) } else { n(960.0, 777.0, 60.0, 16.0) } { "play" }
            else if at == "journey" && n(764.0, 865.0, 40.0, 14.0) { "character" } else if at == "character" && n(802.0, 660.0, 70.0, 60.0) { "profile" } else if at == "profile" && n(1193.0, 230.0, 12.0, 12.0) { "play" } else { panic!("a press only on the right button: {at} {x},{y}") };
        self.at = to.into(); self.way.push(to.into()); true
    }
    fn turn(&mut self, p: At, n: i32) -> bool { if n == 0 { self.tassel.over = p; } else { assert!(self.at == "list" && near(p.0 * 1920.0, p.1 * 1040.0, (960.0, 530.0), 200.0, 180.0), "the wheel turns over the list: {} {p:?}", self.at); self.page = (self.page - n).clamp(0, 2); } self.presses < self.stop }
    fn rest(&mut self, _: u64) -> bool { self.presses < self.stop }
}

// ---- The pills ----

pub struct Pill { kind: &'static str, grade: &'static str, times: f64, adds: f64, count: i32 }
/// What the pill page says comes from here, so that every pouch can be tried. It fails above all when Use, Take in the pouch or Buy is pressed.
pub struct Game {
    pub at: String, pub took: String, pub pills: Vec<Pill>, pub qi: Running, pub physique: Running, pub fortune: Running, pub presses: u32, pub stop: u32, pub asked: u32, pub lines: u32, pub slow: u32, pub looks: u32, pub blind: u32, pub fog: u32, pub reads: u32,
    /// `bare`: the lines have no clear pictures. `deaf`: the game does not take a pill. `shop`: no button Take. `silent`: the pill page cannot be read. `three`: the long list that has to be scrolled. `lucky`: the Fortune Pill shows on the page.
    pub bare: bool, pub stuck: bool, pub both: bool, pub cauldron: bool, pub no_book: bool, pub deaf: bool, pub shop: bool, pub silent: bool, pub three: bool, pub lucky: bool, pub real: bool,
    pub way: Vec<String>, chosen: Option<usize>, told: Option<String>, down: bool, scroll: f64, only: Option<&'static str>, size: f64, tassel: Tassel, all: HashMap<String, Picture>, lower: bool,
}
#[derive(Clone)] pub struct Pouch(Rc<RefCell<Game>>);
pub fn runs(times: f64, minutes: f64, paused: bool) -> Running { Running { times, left: of_seconds(minutes * 60.0), paused } }
/// What the real game made of it: 1:05:48 of 7.75x and then a pill of 9.1x for 30 minutes gave 1:24:48 of 9.1x. The time of a weaker pill is worth less, by what each gives on top of 1x.
pub fn mixed(now: Running, times: f64, adds: Span) -> Span { let mut left = if now.times > 1.0 { in_seconds(now.left) } else { 0.0 }; if times > now.times && left > 0.0 { left *= (now.times - 1.0) / (times - 1.0); } of_seconds(left) + adds }
impl Pouch {
    pub fn new(size: f64, real: bool) -> Self {
        Pouch(Rc::new(RefCell::new(Game { at: "play".into(), took: String::new(), pills: vec![], qi: Running::default(), physique: Running::default(), fortune: runs(3.0, 60.0, true), presses: 0, stop: 999, asked: 0, lines: 0, slow: 0, looks: 0, blind: 0, fog: 0, reads: 0, bare: false, stuck: false, both: false, cauldron: false, no_book: false, deaf: false, shop: false, silent: false, three: false, lucky: false, real, way: vec![], chosen: None, told: None, down: false, scroll: 0.0, only: None, size, tassel: Tassel::default(), all: HashMap::new(), lower: false })))
    }
    pub fn add(self, kind: &'static str, times: f64, adds: f64, count: i32) -> Self { self.grade(kind, times, adds, count, "Supreme") }
    pub fn grade(self, kind: &'static str, times: f64, adds: f64, count: i32, grade: &'static str) -> Self { self.g().pills.push(Pill { kind, grade, times, adds, count }); self }
    pub fn with(self, f: impl FnOnce(&mut Game)) -> Self { f(&mut self.g()); self }
    pub fn g(&self) -> RefMut<'_, Game> { self.0.borrow_mut() }
    pub fn lost(&self) -> u32 { self.g().tassel.lost }
    pub fn way(&self) -> String { self.g().way.join(" ") }
    pub fn go(&self, kind: &str, plan: &mut PillPlan) -> Option<PillVisit> { let (mut hands, me) = (self.clone(), self.clone()); let mut r = Reader { real: self.g().real }; self.g().lower = plan.wishes.lower; trip::Trip::new(&mut hands, &mut r).visit(kind, plan, &mut |_, _| me.g().read()).ok() }
    pub fn weed(&self, page: Option<GardenPage>) -> Option<GardenVisit> { let (mut hands, me) = (self.clone(), self.clone()); let mut r = Reader { real: self.g().real }; trip::Trip::new(&mut hands, &mut r).herbs(&mut |_, _| page.clone().filter(|_| me.g().at == "garden")).ok() }
    pub fn tidy(&self) -> bool { let mut r = Reader { real: self.g().real }; close_leftovers(&mut self.clone(), &mut r) }
}
impl Hands for Pouch { fn look(&mut self) -> Option<Picture> { Some(self.g().look()) } fn press(&mut self, at: At) -> bool { self.g().press(at) } fn turn(&mut self, at: At, n: i32) -> bool { self.g().turn(at, n) } fn rest(&mut self, _: u64) -> bool { let g = self.g(); g.presses < g.stop } }
impl Game {
    /// A refined pill for Physique that is weaker than the Fortune Pill.
    fn thin(&self) -> bool { self.lucky && self.physique.left > 0 && self.physique.times < self.fortune.times }
    fn now(&self, kind: &str) -> Running { if kind == "Qi" { self.qi } else { self.physique } }
    /// The real game says "A stronger pill is running" then, and its button is pale.
    fn weak(&self, c: &Pill) -> bool { let now = self.now(c.kind); now.left > 0 && c.times < now.times }
    fn look(&mut self) -> Picture {
        self.looks += 1; let (size, real) = (self.size, self.real); if self.looks == self.blind { return Picture::new((1920.0 * size) as i32, (1040.0 * size) as i32, [0; 3]); }
        let on = |r: Running| !r.paused as u8; let name = if self.at == "journey" && self.slow > 0 { self.slow -= 1; "play".into() } else if self.at != "three" { self.at.clone() } else if !self.down { "three top".into() } else if self.lucky && self.physique.left <= 0 { "three free".into() } else if self.thin() { if self.physique.paused { "three thin paused" } else { "three thin" }.into() } else { format!("three {}{}{}", on(self.qi), on(self.physique), on(self.fortune)) };
        self.all.entry(name.clone()).or_insert_with(|| { let p = screen(&name, real); if size == 1.0 { p } else { sized(&p, size) } }).clone()
    }
    fn shown(&self) -> Vec<usize> { (0..self.pills.len()).filter(|i| self.pills[*i].count > 0 && self.only.is_none_or(|o| o == self.pills[*i].kind)).collect() }
    fn y(&self, place: usize) -> f64 { 512.0 + 64.0 * place as f64 - self.scroll }
    fn read(&mut self) -> Option<PillPage> {
        if self.at != "pills" || self.silent { return None; } let top = self.scroll < 20.0;
        // A small picture of a line: the same for the same pill and grade, and another one for each other.
        let art = |what: &str| { let mut h = DefaultHasher::new(); what.hash(&mut h); let mut n = h.finish() | 1; (0..3 * pills::ICON * pills::ICON).map(|_| { n = n.wrapping_mul(6364136223846793005).wrapping_add(1442695040888963407); (n >> 40) as u8 }).collect::<Vec<u8>>() };
        let row = |p: &Pill| PillRow { icon: (!self.bare).then(|| art(&format!("{}{}", p.kind, p.grade))), ..PillRow::new(p.kind, p.times, of_seconds(p.adds * 60.0), p.count) };
        // The game shows only the strongest pill of a kind, also when that one is paused. So the Fortune Pill hides a weak refined one.
        let shown = |x: Running| top.then(|| if self.lucky && (x.left <= 0 || x.times <= self.fortune.times) { self.fortune } else { x }); let c = self.chosen.map(|i| &self.pills[i]).filter(|c| c.count > 0); let grade = c.map(|c| if self.reads + 1 == self.fog { "?" } else { c.grade }.to_string());
        let rows = self.shown().iter().enumerate().filter(|(i, _)| self.y(*i) > 420.0 && self.y(*i) < 850.0).map(|(i, n)| PillRow { at: (660.0 / 1920.0, self.y(i) / 1040.0), ..row(&self.pills[*n]) }).collect();
        let page = PillPage { qi: shown(self.qi), physique: shown(self.physique), rows, chosen: c.map(row), take: c.filter(|c| !self.shop && !self.weak(c)).map(|_| (1247.0 / 1920.0, 849.0 / 1040.0)), grade: grade.clone() };
        if grade.is_some() { self.reads += 1; } self.told = grade; Some(page)
    }
    fn list(&self) -> String { if self.three { "three" } else if self.both { "both" } else { match (self.qi.paused, self.physique.paused) { (true, true) => "none", (true, false) => "paused", (false, true) => "body", _ => "runs" } }.into() }
    fn press(&mut self, p: At) -> bool {
        self.presses += 1; if self.presses > self.stop { return false; } let (x, y) = (p.0 * 1920.0, p.1 * 1040.0); let n = |a: f64, b: f64, w: f64, h: f64| near(x, y, (a, b), w, h); let at = self.at.clone(); let at = at.as_str(); let (bag, list) = (at.starts_with("bag"), matches!(at, "runs" | "paused" | "body" | "none" | "both")); let x_of = |a: f64, b: f64| n(a, b, 12.0, 12.0);
        if (x_of(1487.0, 338.0) || at == "pouch" && n(1229.0, 191.0, 22.0, 22.0) || bag && x_of(1425.0, 328.0)) && self.tassel.swings(p) { return true; }
        let to: String = if at == "play" && n(230.0, 57.0, 14.0, 14.0) { "journey".into() } else if at == "journey" && n(764.0, 865.0, 40.0, 14.0) { "character".into() } else if at == "character" && n(961.0, 400.0, 50.0, 40.0) { if self.stuck { return true; } "bag misc".into() } else if at == "character" && n(960.0, 553.0, 20.0, 20.0) || at == "journey" && n(960.0, 553.0, 20.0, 20.0) { "play".into() }
            else if at == "bag misc" && n(985.0, 347.0, 10.0, 10.0) { "bag alchemy".into() } else if at == "bag alchemy" && n(940.0, 345.0, 45.0, 12.0) { "bag".into() } else if at == "bag" && n(1241.0, 742.0, 80.0, 20.0) { if self.cauldron { "cauldron" } else { "pouch" }.into() } else if at == "cauldron" && n(1713.0, 992.0, 45.0, 18.0) { if self.no_book { return true; } "book".into() } else if at == "cauldron" && n(177.0, 992.0, 100.0, 18.0) || bag && x_of(1425.0, 328.0) { "play".into() }
            else if at == "pouch" && n(803.0, 875.0, 130.0, 22.0) { "book".into() } else if at == "pouch" && n(1229.0, 191.0, 22.0, 22.0) { "play".into() } else if at == "book" && n(571.0, 308.0, 40.0, 12.0) { "pills".into() } else if at == "book" && n(772.0, 308.0, 40.0, 12.0) { "garden".into() } else if matches!(at, "book" | "pills" | "garden") && x_of(1487.0, 338.0) { "play".into() }
            else if at == "play" && n(438.0, 988.0, 22.0, 22.0) { self.list() } else if (list || at == "three") && n(960.0, 777.0, 60.0, 16.0) { "play".into() }
            else if list && n(960.0, 640.0, 150.0, 18.0) { self.line("Qi") } else if list && n(960.0, 573.0, 150.0, 18.0) { assert!(!self.both, "a pill for both is not pressed"); self.line("Physique") }
            else if at == "three" && self.down && self.thin() && p.1 < 0.7 { assert!(n(960.0, 417.0, 150.0, 18.0), "the line of the weak pill: {y}"); self.line("Physique") } else if at == "three" && self.down && n(960.0, 434.0, 150.0, 18.0) { self.line("Qi") } else if at == "three" && self.down && n(960.0, 501.0, 150.0, 18.0) { self.line("Physique") } else if at == "three" && self.down && n(960.0, 567.0, 150.0, 18.0) { self.line("Fortune") }
            else if at.starts_with("ask") && n(867.0, 618.0, 45.0, 14.0) { self.list() } else if at.starts_with("ask") && n(1055.0, 618.0, 45.0, 14.0) { match at { "ask" => self.qi.paused = false, "ask body" => self.physique.paused = false, _ => self.fortune.paused = false } self.list() }
            else if at == "pills" && self.scroll < 20.0 && n(669.0, 461.0, 60.0, 14.0) { self.only = Some("Qi"); return true; } else if at == "pills" && self.scroll < 20.0 && n(820.0, 461.0, 60.0, 14.0) { self.only = Some("Physique"); return true; }
            else if at == "pills" && n(660.0, 660.0, 200.0, 260.0) { let s = self.shown(); let i = (0..s.len()).find(|i| (self.y(*i) - y).abs() < 26.0).expect("a press on a line"); self.chosen = Some(s[i]); self.lines += 1; return true; }
            else if at == "pills" && n(1247.0, 849.0, 200.0, 22.0) { self.take(); return true; } else { panic!("a press only on the right button: {at} {x},{y}") };
        if to == "three" && at != "play" { self.down = false; } self.at = to.clone(); self.way.push(to); true
    }
    /// One press on a pill that runs pauses it, and for one that is paused the game asks first. The list is sorted again after each press.
    fn line(&mut self, kind: &str) -> String { let (r, ask) = match kind { "Qi" => (&mut self.qi, "ask"), "Physique" => (&mut self.physique, "ask body"), _ => (&mut self.fortune, "ask fortune") }; if r.paused { self.asked += 1; return ask.into(); } r.paused = true; self.list() }
    fn take(&mut self) {
        let i = self.chosen.expect("Take with a pill on the page"); let c = &self.pills[i]; let best = self.pills.iter().filter(|x| x.grade == "Supreme" && x.kind == c.kind).map(|x| x.times).fold(0.0, f64::max);
        assert!(!self.shop && (c.grade == "Supreme" || self.lower && c.times < best), "Take only for a Supreme pill, or a weaker one when that is wanted"); assert!(self.told.as_deref() != Some("?"), "Take only what it can read"); assert!(!self.weak(c), "Take only when no stronger pill runs"); if self.deaf { return; }
        let (kind, times, adds, was) = (c.kind, c.times, of_seconds(c.adds * 60.0), self.now(c.kind)); let r = if kind == "Qi" { &mut self.qi } else { &mut self.physique }; r.left = mixed(was, times, adds).min(PillPlan::FULL); r.times = was.times.max(times); self.pills[i].count -= 1; if !self.took.is_empty() { self.took.push(' '); } self.took += &format!("{}{times:.1}", &kind[..1]);
    }
    fn turn(&mut self, p: At, n: i32) -> bool {
        let over = |x, y, h| near(p.0 * 1920.0, p.1 * 1040.0, (x, y), 200.0, h); if n == 0 { self.tassel.over = p; } else if self.at == "garden" { assert!(over(660.0, 700.0, 170.0), "the wheel turns over the garden"); } else if self.at == "pills" { assert!(over(660.0, 700.0, 170.0), "the wheel turns over the pills"); self.scroll = (self.scroll - 50.0 * n as f64).min((self.shown().len() as f64 * 64.0 - 300.0).max(0.0)).max(0.0); }
        else { assert!(matches!(self.at.as_str(), "runs" | "paused" | "body" | "none" | "both" | "three") && over(960.0, 530.0, 180.0), "the wheel turns over a list: {}", self.at); if self.at == "three" { self.down = n < 0; } }
        self.presses < self.stop
    }
}

// ---- The rewards ----

#[derive(Clone, Copy, PartialEq, Debug)] pub enum Line { Ready, Stamped, Dark, Pale, Bright }
pub fn lines(s: &str) -> [Line; 9] { let all: Vec<Line> = s.chars().map(|c| match c { 'r' => Line::Ready, 's' => Line::Stamped, 'd' => Line::Dark, 'p' => Line::Pale, _ => Line::Bright }).collect(); all.try_into().unwrap() }
/// It fails when anything but an allowed button is pressed, above all Shop, Cosmetics and a reward that is not ready.
pub struct Prizes {
    pub at: String, pub menu: &'static str, pub first: &'static str, pub after: &'static str, pub ready: bool, pub stuck: bool, pub shut: bool, pub deaf: bool, pub deaf_daily: bool, pub blank: bool, pub sparks: bool,
    /// After each press the list goes so many rows up, or down when it is less than 0. The real one goes one row up only when it was at its lower end.
    pub jump: i32, pub cover: Option<usize>, pub lag: i32, pub blind: u32, pub day: i32, pub stop: u32, pub played: &'static str, pub presses: u32, pub looks: u32, pub down: f64, pub rows: [Line; 9], pub way: Vec<String>, pub pressed: [u32; 9], pub asked: u32,
    percent: f64, u: f64, size: f64, wait: i32, late: Option<usize>, tassel: Tassel,
}
impl Prizes {
    /// `percent`: the UI Scale of the game. The menu follows it, a window only up to its own limit.
    pub fn new(size: f64, percent: f64) -> Self { Prizes { at: "play".into(), menu: "journey", first: "daily", after: "play", ready: true, stuck: false, shut: false, deaf: false, deaf_daily: false, blank: false, sparks: false, jump: 0, cover: None, lag: 0, blind: 0, day: 1, stop: 999, played: "Played today: 4h 3m · Resets in 19h 56m", presses: 0, looks: 0, down: 0.0, rows: [Line::Ready; 9], way: vec![], pressed: [0; 9], asked: 0, percent, u: percent.min(1.06), size, wait: -1, late: None, tassel: Tassel::default() } }
    pub fn with(mut self, f: impl FnOnce(&mut Self)) -> Self { f(&mut self); self }
    pub fn lost(&self) -> u32 { self.tassel.lost }
    fn window(&self) -> bool { matches!(self.at.as_str(), "daily" | "playtime") }
    fn paint(&self) -> Picture {
        let mut c = Canvas::game(); c.fill(600, 180, 1320, 940, PAPER); c.word("Rewards", 960, 228, 110); c.word("Daily", 878, 297, 50); c.word("Playtime", 1042, 297, 80);
        if self.at == "daily" {
            if self.ready { c.text("Log in each day to climb · it starts over", 960, 367); c.word("Log", 685, 367, 30); c.word("climb", 869, 367, 34); c.word("starts", 1177, 367, 40); c.fill(835, 842, 1086, 895, BROWN); for (w, x) in [("Claim", 920), ("Day", 970)] { c.word(w, x, 867, 40); } c.word(&self.day.to_string(), 1003, 867, 12); }
            else { for (w, x, wide) in [("Day".to_string(), 680, 30), (self.day.to_string(), 708, 10), ("claimed.".into(), 795, 60), ("Come".into(), 891, 40), ("back".into(), 950, 40), ("tomorrow".into(), 1061, 80)] { c.word(&w, x, 367, wide); } c.fill(835, 842, 1086, 895, (70, 60, 50)); c.text("Next in 19:56:07", 960, 867); }
            return c.0;
        }
        // Close together, and around the middle.
        let all: Vec<&str> = self.played.split(' ').collect(); let wide = |w: &str| if w == "·" { 20 } else { w.chars().count() as i32 * 9 }; let mut at = 960 - (all.iter().map(|w| wide(w)).sum::<i32>() + 10 * (all.len() as i32 - 1)) / 2; for w in all { if w != "·" { c.word(w, at + wide(w) / 2, 367, wide(w)); } at += wide(w) + 10; }
        if self.blank { return c.0; } let y = |n: usize| (448.3 + 102.4 * n as f64 - self.down).round() as i32;
        for n in 0..9 {
            let (y, name) = (y(n), reward_trip::NAMES[n].split_once(' ').unwrap()); if !(400..=905).contains(&y) { continue; } let shade = (20 + 25 * n) as u8; c.middle(758, y, 12, 28, (shade, shade, shade.max(3))); c.word(name.0, 774, y, 16); c.word(name.1, 808, y, 36);
            let button = |c: &mut Canvas, color| c.middle(1177, y, 120, 60, color);
            match self.rows[n] { Line::Ready => { button(&mut c, BROWN); c.word("Claim", 1177, y, 56); } Line::Stamped => { c.middle(1177, y, 90, 10, (200, 40, 40)); c.middle(1177, y, 10, 50, (200, 40, 40)); } other => { if other != Line::Pale { button(&mut c, if other == Line::Dark { (70, 48, 26) } else { (150, 107, 55) }); } c.text("2h 10m", 1177, y); } }
        }
        // A spark of the fight lies over the first word.
        let first = self.cover.or_else(|| self.rows.iter().position(|r| *r == Line::Ready).filter(|_| self.sparks && self.looks % 3 != 0)); if let Some(n) = first { c.middle(1177, y(n), 60, 16, (255, 190, 160)); }
        c.fill(600, 380, 1320, 399, PAPER); c.fill(600, 906, 1320, 940, PAPER); c.0
    }
    fn give(&mut self) { let Some(n) = self.late else { self.ready = false; return; }; self.rows[n] = Line::Stamped; let up = if self.jump != 0 { self.jump } else { (self.down > 380.0) as i32 }; self.down = (self.down - 102.4 * up as f64).clamp(0.0, 391.4); }
    fn pressed_one(&mut self, late: Option<usize>, deaf: bool) { if deaf { return; } self.late = late; if self.lag == 0 { self.give(); } else { self.wait = self.lag; } }
    pub fn go(&mut self) -> Option<RewardVisit> { claim_rewards(self, &mut Reader::default()) }
}
impl Hands for Prizes {
    fn look(&mut self) -> Option<Picture> {
        self.looks += 1; let size = self.size; let of = |n: f64| (n * size) as i32; if self.looks == self.blind { return Some(Picture::new(of(1920.0), of(1040.0), [0; 3])); } if self.wait >= 0 { self.wait -= 1; if self.wait < 0 { self.give(); } }
        let mut b = if self.window() { self.paint() } else { paint(&self.at) };
        // Around the menu the game itself is seen. The window stays in the middle.
        let k = if self.window() { self.u } else if self.at == "play" { 1.0 } else { self.percent }; if k != 1.0 { let part = Rect::new(525, 80, 870, 940); let cut = larger(&b, part, k); b = Canvas::game().0; b.put(&cut, (960.0 + (part.x - 960) as f64 * k) as i32, (531.0 + (part.y - 531) as f64 * k) as i32); }
        Some(if self.size == 1.0 { b } else { b.resized(of(1920.0), of(1040.0)) })
    }
    fn press(&mut self, p: At) -> bool {
        self.presses += 1; if self.presses > self.stop { return false; } let window = self.window(); let k = if self.at == "play" { 1.0 } else if window { self.u } else { self.percent }; let (x, y) = ((p.0 * 1920.0 - 960.0) / k + 960.0, (p.1 * 1040.0 - 531.0) / k + 531.0); let n = |a: f64, b: f64, w: f64, h: f64| near(x, y, (a, b), w, h); let at = self.at.clone(); let at = at.as_str();
        let to = if at == "play" && n(230.0, 57.0, 14.0, 14.0) { if self.stuck { return true; } self.menu } else if at == "character" && n(894.0, 867.0, 40.0, 14.0) { "journey" } else if matches!(at, "journey" | "character") && n(960.0, 553.0, 22.0, 22.0) { "play" } else if at == "journey" && n(960.0, 750.0, 60.0, 50.0) { if self.shut { return true; } self.first }
            else if window && n(1276.0, 235.0, 13.0, 13.0) { if self.tassel.swings(p) { return true; } self.after } else if window && n(878.0, 296.0, 35.0, 14.0) { "daily" } else if window && n(1042.0, 296.0, 55.0, 14.0) { "playtime" }
            else if at == "daily" && n(960.0, 868.0, 115.0, 26.0) { assert!(self.ready || self.wait >= 0, "the daily is pressed only when it is there"); self.asked += 1; assert!(self.asked < 3, "and at most twice"); self.pressed_one(None, self.deaf_daily); return true; }
            else if at == "playtime" && n(1177.0, y, 50.0, 0.0) && y > 410.0 && y < 896.0 { let i = (y + self.down - 448.3) / 102.4; let row = i.round() as usize; assert!(row < 9 && (i - row as f64).abs() * 102.4 < 24.0 && self.rows[row] == Line::Ready, "a press only on a reward that is ready: {y}"); self.pressed[row] += 1; assert!(self.pressed[row] < 3, "each button at most twice"); self.pressed_one(Some(row), self.deaf); return true; }
            else { panic!("a press only on an allowed button: {at} {x},{y}") };
        self.at = to.into(); self.way.push(to.into()); true
    }
    fn turn(&mut self, p: At, n: i32) -> bool { if n == 0 { self.tassel.over = p; } else { assert!(self.at == "playtime" && near((p.0 * 1920.0 - 960.0) / self.u, (p.1 * 1040.0 - 531.0) / self.u, (0.0, 119.0), 250.0, 200.0), "the wheel turns over the list: {}", self.at); self.down = (self.down - 100.0 * n as f64).clamp(0.0, 391.4); } self.presses < self.stop }
    fn rest(&mut self, _: u64) -> bool { self.presses < self.stop }
}
