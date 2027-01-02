//! What is read from pictures of the real game, also with other numbers written into them. Skipped with a note when the pictures are not here.
//! The pill page and the garden are read by the letters of the game, so those tests are as good as on Windows. For the list of the boosts and the rewards, Tesseract stands in for the reader of Windows.
use super::{pretend::*, *};
use std::{collections::HashMap, sync::Mutex};

const SIGNS: &str = ",().0123456789:BDEHIJMNOPQRSTYacdefghiklmnopqrstuvwxyz";
const WIDTHS: [i32; 54] = [36, 44, 44, 36, 61, 61, 61, 61, 61, 61, 61, 61, 61, 61, 36, 67, 82, 60, 86, 40, 37, 91, 78, 83, 59, 83, 69, 53, 71, 70, 54, 49, 63, 54, 41, 59, 63, 34, 60, 32, 99, 67, 62, 63, 62, 47, 43, 38, 59, 54, 85, 61, 54, 51];
const GRAY: Rgb = (94, 87, 77); const BLACK: Rgb = (20, 16, 14); const GREEN: Rgb = (42, 122, 72); const RED: Rgb = (190, 32, 42); const PALE: Rgb = (252, 240, 214); const BLANK: Rect = Rect { x: 1040, y: 600, w: 420, h: 60 };
/// Each picture is loaded once.
fn load(file: &str) -> Picture { static ALL: Mutex<Option<HashMap<String, Picture>>> = Mutex::new(None); let mut all = ALL.lock().unwrap_or_else(|e| e.into_inner()); all.get_or_insert_default().entry(file.into()).or_insert_with(|| pretend::load(&format!("test/{file}"))).clone() }
fn wide(text: &str, size: f64) -> f64 { text.chars().map(|c| if c == ' ' { 0.244 } else { WIDTHS[SIGNS.find(c).unwrap()] as f64 / 128.0 }).sum::<f64>() * size }
fn num(times: f64) -> String { format!("x{times:.2}") }
fn clock(t: Span) -> String { format!("{}:{:02}", t / MINUTE, t / SECOND % 60) }
fn middle(row: i32) -> i32 { 512 + 64 * row }
fn m(minutes: i64, seconds: i64) -> Span { minutes * MINUTE + seconds * SECOND }

/// The pill page of a real game, with other numbers written into it. `one`: the game itself has this size, and draws its letters that small.
struct Page { p: Picture, one: f64, sheet: Picture }
impl Page {
    fn of(file: &str) -> Page { Page { p: load(file), one: 1.0, sheet: load("pills/letters.png") } }
    fn new() -> Page { Self::of("menu/pills.jpg") }
    /// Copies a part of the page, again and again until `to` is full.
    fn tile(&mut self, from: Rect, to: Rect) { let c = self.p.cut(from); let all = self.p.clone(); let mut b = Picture::new(to.w, to.h, [0; 3]); let mut y = 0; while y < to.h { let mut x = 0; while x < to.w { b.put(&c, x, y); x += c.w; } y += c.h; } self.p = all; self.p.put(&b, to.x, to.y); }
    fn clean(&mut self, x: i32, y: i32, w: i32, h: i32) { self.tile(BLANK, Rect::new(x, y, w, h)); }
    fn mix(&mut self, x: i32, y: i32, much: f64, to: Rgb) { if much <= 0.0 || !inside(&self.p, x, y) { return; } let i = 4 * (y * self.p.w + x) as usize; for (k, v) in [(0, to.2), (1, to.1), (2, to.0)] { let a = self.p.data[i + k] as f64; self.p.data[i + k] = (a + (v as f64 - a) * much).round_ties_even() as u8; } }
    fn text(&mut self, text: &str, size: f64, x: f64, line: f64, color: Rgb) {
        const CELL: i32 = 148; const PAD: i32 = 16; const UP: i32 = 104; const MANY: i32 = 8; let (size, mut x, line) = (size * self.one, x * self.one, (line * self.one).round_ties_even() as i32); let k = 128.0 / size;
        for c in text.chars() {
            if c == ' ' { x += 0.244 * size; continue; } let n = SIGNS.find(c).unwrap() as i32; let left = (x * 2.0).round_ties_even() / 2.0; let part = left - left.floor();
            for j in (-UP as f64 / k) as i32 - 1..((CELL - UP) as f64 / k) as i32 + 2 { for i in (-PAD as f64 / k) as i32 - 1..((CELL - PAD) as f64 / k) as i32 + 2 {
                let mut sum = 0; for v in 0..MANY { for u in 0..MANY { let a = ((i as f64 - part + (u as f64 + 0.5) / MANY as f64) * k).floor() as i32 + PAD; let b = ((j as f64 + (v as f64 + 0.5) / MANY as f64) * k).floor() as i32 + UP; if (0..CELL).contains(&a) && (0..CELL).contains(&b) { sum += rgb(&self.sheet, n * CELL + a, b).2; } } }
                self.mix(left.floor() as i32 + i, line + j, sum as f64 / 255.0 / (MANY * MANY) as f64, color);
            } }
            x += WIDTHS[n as usize] as f64 / 128.0 * size;
        }
    }
    fn row(&mut self, row: i32, r: &PillRow, kind: &str) {
        let (y, lasts) = (middle(row) as f64, row > 1); let mut x = if lasts { 554.0 } else { 568.0 }; let text = num(r.times); self.text(&text, 16.0, x, y + 18.0, GRAY); x += wide(&(text + " "), 16.0); self.text(kind, 16.0, x, y + 18.0, GRAY); x += wide(&format!("{kind} "), 16.0) + if lasts { 0.0 } else { 4.0 };
        self.text(&format!("{}{}", if lasts { "for " } else { "" }, clock(r.adds)), 16.0, x, y + 18.0, GRAY); if r.count > 0 { let c = format!("x{}", r.count); self.text(&c, 18.0, 883.5 - wide(&c, 18.0), y + 6.0, BLACK); }
    }
    fn no_row(&mut self, row: i32) { let y = middle(row) + 4; if row < 2 { self.clean(562, y, 180, 21); } else { self.clean(550, y, 192, 21); } }
    fn no_count(&mut self, row: i32) { let y = middle(row); for j in 0..20 { let c = self.p.cut(Rect::new(862, y - 10 - j % 2, 26, 1)); self.p.put(&c, 862, y - 8 + j); } }
    fn no_running(&mut self) { self.tile(Rect::new(545, 391, 330, 17), Rect::new(450, 412, 437, 21)); }
    fn running(&mut self, kind: &str, mut x: f64, r: Running) { let end = if r.paused { "paused" } else { "left" }; for (t, c, gap) in [(kind.to_string(), BLACK, 4.5), (num(r.times), GREEN, 9.0), (clock(r.left), BLACK, 5.0), (end.into(), if r.paused { GRAY } else { BLACK }, 0.0)] { self.text(&t, 18.0, x, 427.0, c); x += wide(&t, 18.0) + gap; } }
    fn long(kind: &str, r: Running) -> f64 { wide(kind, 18.0) + wide(&num(r.times), 18.0) + wide(&clock(r.left), 18.0) + wide(if r.paused { "paused" } else { "left" }, 18.0) + 18.5 }
    fn no_chosen(&mut self) { self.clean(1020, 427, 330, 24); self.clean(1020, 454, 330, 32); self.clean(1020, 494, 330, 24); }
    fn chosen(&mut self, r: &PillRow, kind: &str, grade: &str) {
        self.text("Perfect", 16.0, 1023.0, 443.0, RED); let x = 1032.0 + wide("Perfect", 16.0); let g = format!("{grade} grade"); self.text(&g, 16.0, x, 443.0, GRAY); self.text(&format!("You have {}", r.count), 16.0, x + wide(&g, 16.0) + 12.0, 443.0, GRAY);
        self.text(&num(r.times), 25.5, 1023.0, 478.0, BLACK); self.text(kind, 25.5, 1023.0 + wide(&(num(r.times) + " "), 25.5), 478.0, BLACK); self.text(&format!("for {}", clock(r.adds)), 18.0, 1023.0, 509.0, GRAY);
    }
    /// Empties the button, then writes this on it.
    fn button(&mut self, text: &str) { self.tile(Rect::new(1100, 832, 50, 34), Rect::new(1150, 832, 200, 34)); self.text(text, 21.0, 1249.0 - wide(text, 21.0) / 2.0, 856.0, PALE); }
    /// The button "Qi" or "Physique" above the list is chosen instead of "All".
    fn choose(&mut self, name: &str) { let from = if name == "Qi" { 595 } else { 746 }; let (a, b) = (self.p.cut(Rect::new(from, 440, 147, 40)), self.p.cut(Rect::new(444, 440, 147, 40))); self.p.put(&b, from, 440); self.p.put(&a, 444, 440); self.tile(Rect::new(from + 20, 446, 30, 27), Rect::new(from + 50, 446, 46, 27)); self.text(name, 16.0, if name == "Qi" { 661.5 } else { 793.5 }, 465.0, PALE); }
    /// Moves a part of the page up and leaves the rest of it as it was.
    fn scroll(&mut self, r: Rect, up: i32) { let c = self.p.clone(); for y in r.y..r.y + r.h { let mut from = y + up; let end = r.y + r.h; if from >= end { from -= 64 * (1 + (from - end) / 64); } self.p.put(&c.cut(Rect::new(r.x, from, r.w, 1)), r.x, y); } }
    /// One of the lines of `lines.jpg`, which were cut out of the real game.
    fn real(&mut self, row: i32, line: i32) { let c = load("pills/lines.jpg").cut(Rect::new(0, 62 * line, 454, 62)); self.p.put(&c, 440, middle(row) - 31); }
    /// The list fades into the paper, from `from` until nothing is left at `to`.
    fn fade(&mut self, from: i32, to: i32) { for y in from.min(if to < from { to - 60 } else { to })..from.max(if to > from { to + 60 } else { to }) { for x in 440..893 { self.mix(x, y, ((y as f64 + 0.5 - from as f64) / (to - from) as f64).min(1.0), (236, 232, 222)); } } }
}
fn say(r: Option<Running>) -> String { r.map_or("null".into(), |r| format!("{:.2} {}{}", r.times, clock(r.left), if r.paused { " paused" } else { "" })) }
fn say_row(r: Option<&PillRow>) -> String { r.map_or("null".into(), |r| format!("{} {:.2} {} x{}", r.kind, r.times, clock(r.adds), r.count)) }
fn read(p: &Picture) -> Option<PillPage> { pill_reader::read(&mut Reader { real: true }, p, true) }
fn herbs(p: &Picture) -> String { garden::read(&mut Reader { real: true }, p).map_or("null".into(), |g| format!("{} growing, {} ready:{}", g.growing, g.ready, g.times.iter().map(|t| format!(" {}", if *t >= HOUR { format!("{}:{:02}:{:02}", t / HOUR, t / MINUTE % 60, t / SECOND % 60) } else { clock(*t) })).collect::<String>())) }
/// A line of the list is known by its place.
fn at(p: &PillPage, row: i32, up: i32) -> Option<&PillRow> { p.rows.iter().find(|r| (r.at.1 * 1040.0 - (middle(row) - up) as f64).abs() < 6.0) }
const SIZES: [f64; 4] = [0.65, 0.8, 1.0, 1.3]; const ROWS: [&str; 6] = ["Qi 10.00 37:30 x3", "Physique 10.00 31:30 x2", "Physique 9.10 45:00 x4", "Physique 9.10 37:30 x4", "Qi 9.10 37:30 x4", "Physique 9.10 30:00 x6"];
struct Dice(u64); impl Dice { fn next(&mut self, n: i64) -> i64 { self.0 = self.0.wrapping_mul(6364136223846793005).wrapping_add(1442695040888963407); (self.0 >> 33) as i64 % n } }
/// The readers share what they know of the last menu, so only one of these tests runs at a time.
static ONE: Mutex<()> = Mutex::new(()); pub fn one() -> std::sync::MutexGuard<'static, ()> { let g = ONE.lock().unwrap_or_else(|e| e.into_inner()); pill_reader::forget(); g }

#[test] fn the_real_pill_page() {
    if !real(&["pills", "menu"]) { return; } let _g = one();
    for s in SIZES {
        let p = read(&sized(&load("menu/taken.jpg"), s)).unwrap_or_else(|| panic!("at {s}")); assert_eq!((say(p.qi).as_str(), say(p.physique).as_str(), say_row(p.chosen.as_ref()).as_str()), ("7.75 198:29", "10.00 17:27 paused", "Qi 7.75 45:00 x2"), "at {s}");
        let p = read(&sized(&load("menu/pills.jpg"), s)).unwrap(); assert_eq!((say(p.qi).as_str(), say(p.physique).as_str(), say_row(p.chosen.as_ref()).as_str(), p.grade.as_deref()), ("7.75 153:30 paused", "10.00 17:31 paused", "Qi 10.00 37:30 x3", Some("Supreme")), "at {s}");
        let t = p.take.unwrap(); assert!((t.0 * 1920.0 - 1248.0).abs() < 5.0 && (t.1 * 1040.0 - 849.0).abs() < 5.0); assert_eq!(p.rows.len(), 6); for n in 0..6 { let r = at(&p, n, 0); assert_eq!(say_row(r), ROWS[n as usize], "at {s}"); let x = r.unwrap().at.0 * 1920.0; assert!(x > 520.0 && x < 740.0); }
    }
}
#[test] fn other_pages_are_not_the_pill_page() {
    if !real(&["pills", "menu"]) { return; } let _g = one();
    for file in files("test/pills").into_iter().chain(files("test/menu")).filter(|f| f.ends_with(".jpg")) { let name = file.trim_start_matches("test/").to_string(); let short = name.rsplit('/').next().unwrap(); for s in [0.65, 1.0] { let p = sized(&load(&name), s); if !["pills.jpg", "taken.jpg"].contains(&short) { assert!(read(&p).is_none(), "{name} at {s}"); } if !short.starts_with("garden") { assert_eq!(herbs(&p), "null", "{name} at {s}"); } } }
    // Something in front of the page makes it darker.
    for (file, garden) in [("menu/pills.jpg", false), ("pills/garden 014725_9.jpg", true)] { for s in SIZES { let mut p = sized(&load(file), s); p.data.iter_mut().for_each(|v| *v /= 2); if garden { assert_eq!(herbs(&p), "null"); } else { assert!(read(&p).is_none()); } } } for (w, h) in [(200, 100), (1920, 1040)] { assert!(read(&Picture::new(w, h, [0; 3])).is_none()); }
}
#[test] fn the_real_garden() {
    if !real(&["pills"]) { return; } let _g = one(); let all = ["014602_7 0", "014653_7 1", "014658_1 2 7:12:00", "014706_7 4 7:11:51 7:11:54 7:11:59", "014713_1 7 7:11:16", "014715_3 7 7:11:53 7:11:56 7:11:59 7:11:16", "014721_7 9 7:11:46 7:11:49 7:11:52 7:11:59 7:11:55 7:11:09", "014722_7 10 7:11:44 7:11:47 7:11:50 7:11:57 7:11:53 7:11:07", "014725_9 10 7:11:30 7:11:33 7:11:38 7:11:41 7:11:44 7:11:47", "014735_6 10 7:11:44 7:11:40 7:10:54 7:11:46", "014737_0 10 7:11:45", "014739_2 10 7:11:16 7:11:19 7:11:24 7:11:27 7:11:30 7:11:33"];
    for s in SIZES {
        for line in all { let mut w = line.split(' '); let (f, n) = (w.next().unwrap(), w.next().unwrap()); assert_eq!(herbs(&sized(&load(&format!("pills/garden {f}.jpg")), s)), format!("{n} growing, 0 ready:{}", w.map(|t| format!(" {t}")).collect::<String>()), "{f} at {s}"); }
        // Other numbers. A plot that is ready shows no time, and what cannot be a time is left out.
        let mut r = Dice((s * 100.0) as u64); let (mut right, mut left) = (0, 0);
        for n in 0..8 {
            let mut p = Page::of("pills/garden 014739_2.jpg"); let (growing, ready) = (r.next(19), r.next(13)); p.clean(441, 359, 260, 22); p.text(&format!("{growing} growing, {ready} ready, Dew {} left", r.next(11)), 16.0, 444.0, 375.0, GRAY); let mut times = vec![];
            for i in 0..6 { let (x, y, kind) = (515 + 149 * (i % 3), 582 + 156 * (i / 3), r.next(8)); let (h, a, b) = (1 + r.next(23), r.next(60), r.next(60)); let text = if kind == 7 { "Ready".into() } else if kind == 6 { "7:75:10".into() } else if kind < 4 { format!("{h}:{a:02}:{b:02}") } else { format!("{a}:{b:02}") }; p.clean(x - 50, y - 14, 100, 20); p.text(&text, 18.0, x as f64 - wide(&text, 18.0) / 2.0, y as f64, BLACK); if kind < 6 { times.push(text); } }
            let got = herbs(&sized(&p.p, s)); if got == "null" { left += 6; continue; } let (head, rest) = got.split_once(':').unwrap(); assert_eq!(head, format!("{growing} growing, {ready} ready"), "page {n} at {s}"); let mut from = 0; for t in rest.split_whitespace() { let i = times[from..].iter().position(|o| o == t).unwrap_or_else(|| panic!("page {n} at {s}: {t} of {times:?}")); from += i + 1; right += 1; } left += times.len() as i32;
        }
        left -= right; println!("garden {s}: {right} times right, {left} left out"); assert!(right > 5 * left);
    }
}
/// The lines cut out of the real game: which pill and which grade their pictures show.
const CUT: [&str; 18] = ["Physique 10.00 31:30 x2 Supreme", "Physique 9.10 45:00 x4 Supreme", "Qi 10.00 37:30 x3 Supreme", "Qi 9.10 37:30 x4 Supreme", "Qi 9.10 30:00 x36 Supreme", "Qi 7.75 45:00 x3 Supreme", "Qi 7.25 30:00 x3 Supreme", "Qi 5.85 34:30 x1 two rings", "Qi 4.60 40:30 x1 two rings", "Qi 3.05 12:00 x1 one ring", "Qi 7.25 30:00 x3 Supreme", "Qi 5.85 34:30 x1 two rings", "Qi 4.60 40:30 x1 two rings", "Qi 3.05 12:00 x1 one ring", "Qi 2.35 12:00 x1 no ring", "Qi 2.35 10:00 x1 no ring", "Qi 1.90 10:00 x1 no ring", "Qi 10.00 37:30 x3 Supreme"];
#[test] fn pictures_of_the_pills() {
    if !real(&["pills", "menu"]) { return; } let _g = one(); let kind = |c: &str| { let w: Vec<&str> = c.split(' ').collect(); format!("{} {}", w[0], w[4..].join(" ")) }; let mut all: Vec<(String, PillRow)> = vec![];
    for s in SIZES {
        let (mut here, mut missed) = (vec![], 0); for n in 0..3 { let mut p = Page::new(); for i in 0..6 { p.real(i, 6 * n + i); } let got = read(&sized(&p.p, s)).unwrap(); for i in 0..6 { let line = CUT[(6 * n + i) as usize]; let Some(r) = at(&got, i, 0) else { assert!(s < 1.0, "{line} at {s}"); missed += 1; continue; }; assert!(line.starts_with(&(say_row(Some(r)) + " ")), "{line} at {s}: {}", say_row(Some(r))); assert!(r.icon.is_some()); here.push((kind(line), r.clone())); } }
        println!("real lines at {s}: {} right, {missed} left out", here.len()); assert!(missed < 3); let (mut none, mut still) = (0, 0);
        // A line that fades has no picture, or still the right one.
        for line in [0, 7, 14] { for at_y in (-20..=30).step_by(10) { for way in [-1, 1] { let mut p = Page::new(); p.real(3, line); p.fade(middle(3) + way * at_y, middle(3) + way * (at_y + 45)); let got = read(&sized(&p.p, s)); let Some(r) = got.as_ref().and_then(|g| at(g, 3, 0)).filter(|r| r.icon.is_some()) else { none += 1; continue; }; still += 1; for o in &here { assert_eq!(r.alike(&o.1), o.0 == kind(CUT[line as usize]), "a fading line {line}, {at_y} at {s}"); } } } } println!("fading at {s}: {none} without a picture, {still} with the right one"); all.extend(here);
    }
    for a in &all { for b in &all { assert_eq!(a.1.alike(&b.1), a.0 == b.0, "{} {} and {} {}", a.0, say_row(Some(&a.1)), b.0, say_row(Some(&b.1))); } } let no = PillRow::new("Qi", 1.0, 1, 1); assert!(!no.alike(&no) && !all[0].1.alike(&no) && !no.alike(&all[0].1));
}
/// Windows of another shape, where the menu is not at its usual place, one after the other.
#[test] fn menus_at_another_place() {
    if !real(&["pills", "menu"]) { return; } let _g = one();
    for s in SIZES { for r in [(60, 20, 1700, 1000), (0, 0, 1920, 1040), (200, 0, 1720, 1040), (0, 0, 1720, 1040), (0, 100, 1920, 940)] { for tab in ["menu/pills.jpg", "pills/garden 014725_9.jpg", "pills/shop.jpg"] {
        if tab.contains("shop") && s < 0.7 { continue; } let k = |n: i32| (n as f64 * s) as i32; let b = sized(&load(tab), s).cut(Rect::new(k(r.0), k(r.1), k(r.2), k(r.3))); let p = read(&b); let what = format!("{tab} in the part {r:?} at {s}"); assert_eq!(p.is_some(), tab.starts_with("menu"), "{what}"); let Some(p) = p else { continue; };
        let all = |p: &PillPage| format!("{}, {}, {}, {}", say(p.qi), say(p.physique), say_row(p.chosen.as_ref()), p.grade.clone().unwrap_or_default()); assert_eq!(all(&p), "7.75 153:30 paused, 10.00 17:31 paused, Qi 10.00 37:30 x3, Supreme", "{what}"); assert_eq!(p.rows.len(), 6, "{what}"); let q = pill_reader::read(&mut Reader { real: true }, &b, false).unwrap(); assert_eq!(all(&q), all(&p)); assert!(q.rows.is_empty() && q.take.is_some());
    } } }
}
#[test] fn drawn_pages() {
    if !real(&["pills", "menu"]) { return; } let _g = one();
    for s in SIZES {
        let look = |p: &Page| read(&sized(&p.p, s)).unwrap_or_else(|| panic!("no page at {s}")); let pill = |kind, times, adds, count| PillRow::new(kind, times, adds, count); let both = |p: &Page| { let r = look(p); say(r.qi) + ", " + &say(r.physique) }; let none = "0.00 0:00"; let run = |times, left, paused| Running { times, left, paused };
        let with = |list: &[(&str, Option<f64>, Running)]| { let mut p = Page::new(); p.no_running(); for (k, x, r) in list { p.running(k, x.unwrap_or(880.0 - Page::long(k, *r)), *r); } p }; let (left, right) = (Some(452.0), None);
        assert_eq!(both(&with(&[("Qi", left, run(3.25, m(240, 0), false))])), format!("3.25 240:00, {none}"), "at {s}"); assert_eq!(both(&with(&[("Physique", left, run(12.68, m(5, 7), true))])), format!("{none}, 12.68 5:07 paused"), "at {s}"); assert_eq!(both(&with(&[])), format!("{none}, {none}"), "at {s}");
        // The Fortune Pill stands there while no refined pill does, and it can last for days.
        assert_eq!(both(&with(&[("Qi", left, run(7.75, m(220, 41), true)), ("Physique", right, run(3.0, m(3999, 7), true))])), "7.75 220:41 paused, 3.00 3999:07 paused", "at {s}"); for n in [241, 999, 1000, 10080, 14399] { assert_eq!(say(look(&with(&[("Qi", left, run(3.0, m(n, 59), false))])).qi), format!("3.00 {n}:59"), "at {s}"); }
        for chosen in ["All", "Qi", "Physique"] { let mut p = Page::new(); if chosen != "All" { p.choose(chosen); } p.scroll(Rect::new(440, 384, 453, 500), 56); assert_eq!(both(&p), format!("{none}, {none}"), "no box, {chosen} at {s}"); // The same view, but the bar tells that it is only scrolled.
            p.tile(Rect::new(893, 700, 7, 100), Rect::new(893, 384, 7, 17)); assert_eq!(both(&p), "null, null", "box out of sight, {chosen} at {s}"); }
        // A pill for both kinds is no Qi pill, and what else runs is not known then.
        let r = look(&with(&[("Qi and Physique", left, run(5.3, m(30, 0), false))])); assert!(r.qi.is_none() && ["null", "5.30 30:00"].contains(&say(r.physique).as_str())); let mut p = Page::new(); p.no_row(3); p.row(3, &pill("Qi", 5.3, m(30, 0), 0), "Qi and Physique"); let r = look(&p); assert_eq!(say_row(at(&r, 3, 0)), "null"); assert_eq!(say_row(at(&r, 2, 0)), ROWS[2]); let mut p = Page::new(); p.no_chosen(); p.chosen(&pill("Qi", 5.3, m(30, 0), 4), "Qi and Physique", "Supreme"); assert!(look(&p).chosen.is_none());
        // Numbers that cannot be.
        let mut p = Page::new(); p.no_row(3); p.row(3, &pill("Qi", 45.5, m(30, 0), 0), "Qi"); p.no_row(4); p.row(4, &pill("Qi", 5.5, m(130, 0), 0), "Qi"); let r = look(&p); assert!(at(&r, 3, 0).is_none() && at(&r, 4, 0).is_none());
        // A grade that nobody knew is just not Supreme.
        for (grade, want) in [("Sovereign", "Sovereign"), ("Supreme", "Supreme"), ("Eternal", "?"), ("Mythic", "?")] { let mut p = Page::new(); p.no_chosen(); p.chosen(&pill("Physique", 3.85, m(15, 0), 1), "Physique", grade); assert_eq!(look(&p).grade.as_deref(), Some(want), "{grade} at {s}"); }
        // The button. While no pill of this kind works, there is no time on it.
        let mut p = Page::new(); p.clean(1020, 818, 456, 62); assert!(look(&p).take.is_none()); for t in ["Buy for 65 Jade", "", "Open", "Refine", "Buy", "Take all", "Take 10", "Taken", "Make", "Sell"] { let mut p = Page::new(); p.button(t); assert!(look(&p).take.is_none(), "button {t:?} at {s}"); } for t in ["Take", "Take (adds 1:02)"] { let mut p = Page::new(); p.button(t); assert!((look(&p).take.unwrap_or_else(|| panic!("button {t:?} at {s}")).0 * 1920.0 - 1248.0).abs() < 5.0); }
        // Both buttons of the shop, cut out of its page.
        let mut p = Page::new(); p.p.put(&load("pills/shop.jpg").cut(Rect::new(1018, 755, 460, 127)), 1018, 755); assert!(look(&p).take.is_none(), "the buttons of the shop at {s}");
        // The list is scrolled: first with everything above it, then alone. Below the sixth line it repeats them.
        for up in [8, 20, 32, 45, 58, 90] {
            let right = |r: &PillRow| { let n = (r.at.1 * 1040.0 + up as f64 - 512.0) / 64.0; assert!((n - n.round()).abs() < 0.1); let w: Vec<&str> = ROWS[(n.round() as usize).min(5)].split(' ').collect(); assert!(say_row(Some(r)).starts_with(&w[..3].join(" ")), "scrolled by {up} at {s}: {}", say_row(Some(r))); };
            let mut p = Page::new(); p.scroll(Rect::new(440, 384, 453, 500), up); if up > 12 { p.tile(Rect::new(893, 700, 7, 100), Rect::new(893, 384, 7, (up as f64 * 0.294) as i32)); } let r = look(&p); if up > 14 { assert!(r.qi.is_none() && r.physique.is_none(), "scrolled by {up} at {s}"); } r.rows.iter().for_each(right); assert!(r.rows.len() >= if s < 0.7 { 3 } else { 5 }, "{} lines, scrolled by {up} at {s}", r.rows.len());
            let mut p = Page::new(); p.scroll(Rect::new(440, 481, 454, 403), up); let r = look(&p); assert_eq!(say(r.qi), "7.75 153:30 paused"); if up > 14 { assert!(at(&r, 0, up).is_none(), "the cut line, scrolled by {up} at {s}"); } r.rows.iter().for_each(right);
        }
    }
}
/// Pages full of other numbers. What is read must be right, and most must be read. `small`: the game draws them that small itself.
#[test] fn pages_full_of_other_numbers() {
    if !real(&["pills", "menu"]) { return; } let _g = one(); const GRADES: [&str; 12] = ["Mortal", "Earth", "Heaven", "Spirit", "Profound", "Immortal", "Divine", "Primordial", "Transcendent", "Origin", "Dao", "Supreme"];
    for s in SIZES { for (small, pages) in [(false, 5), (true, 4)] {
        let mut d = Dice((s * 100.0) as u64 + small as u64 * 1000); let (mut right, mut left) = (0, 0);
        for n in 0..pages {
            let mut p = Page::new(); p.no_running(); p.no_chosen(); for i in 0..6 { p.no_row(i); p.no_count(i); } let time = |d: &mut Dice, most: i64| m(1 + d.next(most - 1), if d.next(3) == 0 { 30 * d.next(2) } else { d.next(60) }); let times = |d: &mut Dice| (100 + d.next(1901)) as f64 / 100.0; let any = |d: &mut Dice| { let k = if d.next(2) == 0 { "Qi" } else { "Physique" }; PillRow::new(k, times(d), time(d, 120), if d.next(4) == 0 { 10 + d.next(120) } else { 1 + d.next(9) } as i32) };
            let rows: Vec<PillRow> = (0..6).map(|_| any(&mut d)).collect(); let now: Vec<Running> = (0..2).map(|_| Running { times: times(&mut d), left: time(&mut d, 240), paused: d.next(2) == 0 }).collect(); let (grade, chosen) = (GRADES[d.next(12) as usize], any(&mut d));
            if small { p.p = sized(&p.p, s); p.one = s; } p.running("Qi", 452.0, now[0]); p.running("Physique", 883.0 - Page::long("Physique", now[1]), now[1]); p.chosen(&chosen, chosen.kind, grade); for (i, r) in rows.iter().enumerate() { p.row(i as i32, r, r.kind); }
            let Some(got) = read(&if small { p.p } else { sized(&p.p, s) }) else { left += 10; continue; }; let mut see = |got: String, want: String| if got == want { right += 1; } else { assert!(got == "null", "page {n} at {s}, small {small}: {got}, drawn {want}"); left += 1; };
            see(say(got.qi), say(Some(now[0]))); see(say(got.physique), say(Some(now[1]))); see(say_row(got.chosen.as_ref()), say_row(Some(&chosen))); see(got.grade.clone().unwrap_or("null".into()), grade.into()); for i in 0..6 { see(say_row(at(&got, i, 0)), say_row(Some(&rows[i as usize]))); }
        }
        println!("{s}{}: {right} right, {left} left out", if small { " small" } else { "" }); assert!(right > left);
    } }
}
/// The page while the game has another UI scale: pictures of the real game.
#[test] fn other_ui_scales() {
    if !real(&["pills", "scale"]) { return; } let _g = one(); let body = ["Physique 10.00 31:30 x1", "Physique 9.10 45:00 x4", "Physique 9.10 37:30 x4", "Physique 7.45 30:00 x1", "Physique 3.85 15:00 x1", "Physique 3.00 12:30 x1"]; let mixed = ["Qi 10.00 37:30 x3", "Physique 10.00 31:30 x1", "Physique 9.10 45:00 x4", "Physique 9.10 37:30 x4", "Qi 9.10 37:30 x4", "Qi 9.10 30:00 x36"];
    for scale in [60, 70, 80, 90, 110, 120] {
        // Three of the pictures were taken with the button Physique pressed.
        let one = (scale as f64 / 100.0).min(1.07); let rows = if [60, 80, 120].contains(&scale) { body } else { mixed }; let b = load(&format!("scale/{scale} pills.jpg")); pill_reader::forget();
        // The first look has to find all sizes, the next one knows them.
        for look in 0..2 {
            let p = read(&b).unwrap_or_else(|| panic!("{scale}")); assert_eq!((say(p.qi).as_str(), say(p.physique).as_str(), say_row(p.chosen.as_ref()).as_str(), p.grade.as_deref()), ("7.75 220:41 paused", "10.00 223:08 paused", if scale == 90 { "Qi 10.00 37:30 x3" } else { "Physique 10.00 31:30 x1" }, Some("Supreme")), "{scale}, look {look}"); let t = p.take.unwrap(); assert!((t.0 * 1920.0 - 960.0 - 288.0 * one).abs() < 6.0 && (t.1 * 1040.0 - 531.0 - 318.0 * one).abs() < 6.0); assert!(p.rows.len() >= 5);
            for n in 0..6 { let r = p.rows.iter().find(|o| (o.at.1 * 1040.0 - 531.0 - (middle(n) - 531) as f64 * one).abs() < 6.0); /* The last one fades. */ if n == 5 && r.is_none() { continue; } assert_eq!(say_row(r), rows[n as usize], "{scale}, look {look}"); if n < 5 { assert!(r.unwrap().icon.is_some(), "{scale} {n}"); } }
        }
        // Other numbers, in letters of that size. The game makes the window smaller around the point 960, 531, but gives each text a size of its own: small letters stay larger than their window.
        let (small, large) = match scale { 60 => (10.8, 15.7), 70 => (12.6, 17.7), 80 | 90 => (15.1, 18.0), _ => (15.9, 18.3) }; let mut d = Dice(scale as u64); let (mut right, mut left) = (0, 0); let x = |v: f64| 960.0 + (v - 960.0) * one; let y = |v: f64| 531.0 + (v - 531.0) * one; let n = |v: f64| v.round_ties_even() as i32;
        for page in 0..5 {
            let mut p = Page::of(&format!("scale/{scale} pills.jpg")); let paper = corners(n(x(1040.0)), n(y(600.0)), n(x(1420.0)), n(y(660.0))); let mut want = vec![];
            for i in 0..6 {
                let r = PillRow::new(if d.next(2) == 0 { "Qi" } else { "Physique" }, (100 + d.next(1901)) as f64 / 100.0, m(1 + d.next(119), d.next(2) * 30), if d.next(3) == 0 { 10 + d.next(120) } else { 1 + d.next(9) } as i32); let (row, begins) = (middle(i) as f64, if i > 1 { 560.0 } else { 575.0 });
                p.tile(paper, corners(n(x(begins - 2.0)), n(y(row + 4.0)), n(x(748.0)), n(y(row + 26.0)))); p.text(&format!("{} {}{}{}", num(r.times), r.kind, if i > 1 { " for " } else { "  " }, clock(r.adds)), small, x(begins), y(row + 18.0), GRAY);
                let (a, c, up, low) = (n(x(850.0)), n(x(887.0)), n(y(row - 14.0)), n(y(row + 14.0))); for j in up..low { let l = p.p.cut(Rect::new(a, up - 1 - (j - up) % 2, c - a, 1)); p.p.put(&l, a, j); } let text = format!("x{}", r.count); p.text(&text, large, x(883.5) - wide(&text, large), y(row + 6.0) + (large - 18.0 * one) * 0.3, BLACK); want.push(r);
            }
            let Some(got) = read(&p.p) else { panic!("page {page} at {scale}") }; for i in 0..6 { match got.rows.iter().find(|o| (o.at.1 * 1040.0 - 531.0 - (middle(i) - 531) as f64 * one).abs() < 6.0) { None => left += 1, r => { right += 1; assert_eq!(say_row(r), say_row(Some(&want[i as usize])), "page {page}, line {i} at {scale}"); } } }
        }
        println!("other numbers at {scale}: {right} right, {left} left out"); assert!(right > 2 * left);
        assert_eq!(herbs(&b), "null"); let g = load(&format!("scale/{scale} garden.jpg")); assert_eq!(herbs(&g), "0 growing, 10 ready:", "{scale}"); assert!(read(&g).is_none());
    }
}
/// How long a look takes. Only to see, not to judge: this PC is not the user's.
#[test] fn speed_of_a_look() {
    if !real(&["pills", "menu"]) { return; } let _g = one(); let (b, g, play) = (load("menu/pills.jpg"), load("pills/garden 014725_9.jpg"), load("menu/play.jpg")); let time = |f: &dyn Fn()| { f(); let t = std::time::Instant::now(); for _ in 0..5 { f(); } t.elapsed() / 5 };
    println!("pills {:?}, without the list {:?}, garden {:?}, no menu {:?}", time(&|| { read(&b); }), time(&|| { pill_reader::read(&mut Reader { real: true }, &b, false); }), time(&|| { herbs(&g); }), time(&|| { read(&play); }));
}
