//! A whole macro, and how it looks as a text file. The same format as in the C# app, so its files go on to work.
use std::{fs::File, io::{self, Read, Write}, path::Path};

/// Key down and up, button down and up, the wheel, the pointer goes to a place, the mouse moves by some way while the game holds the pointer.
#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)] pub enum Do { #[default] Down, Up, Press, Release, Wheel, Move, Turn }
impl Do { fn word(self) -> &'static str { match self { Do::Down => "down", Do::Up => "up", Do::Press => "press", Do::Release => "release", Do::Wheel => "wheel", Do::Move => "move", Do::Turn => "turn" } } }

pub const LEFT: i32 = 0; pub const RIGHT: i32 = 1; pub const MIDDLE: i32 = 2;

/// One input of a macro.
#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)]
pub struct Act {
    /// Milliseconds after the start.
    pub at: i32, pub what: Do,
    /// Keys: the place of the key on the keyboard (scan code), with 0xE000 for the extended ones. Buttons: 0 left, 1 right, 2 middle, 3 and 4 the ones at the side. Wheel: how far, 120 is one notch.
    pub code: i32,
    /// A place in the game, or how far the mouse moved.
    pub x: i32, pub y: i32,
}
impl Act {
    pub fn new(what: Do, code: i32) -> Act { Act { what, code, ..Act::default() } }
    pub fn is_key(&self) -> bool { matches!(self.what, Do::Down | Do::Up) }
    /// It goes to the window under the pointer.
    pub fn is_click(&self) -> bool { matches!(self.what, Do::Press | Do::Wheel) }
    /// What the user calls an input: a key, a click or a turn of the wheel.
    pub fn counts(&self) -> bool { self.what == Do::Down || self.is_click() }
    /// The same key or the same button.
    pub fn same(&self, o: &Act) -> bool { self.is_key() == o.is_key() && self.code == o.code }
}

/// Why a file is no macro: one sentence for the user, or trouble with the file itself.
#[derive(Debug)] pub enum Bad { Format(String), File(io::Error) }
impl From<io::Error> for Bad { fn from(e: io::Error) -> Bad { Bad::File(e) } }

/// `length`: how long one round takes. `w`, `h`: the size of the game that the places belong to.
#[derive(Clone, PartialEq, Debug, Default)]
pub struct Track { pub length: i32, pub w: i32, pub h: i32, pub acts: Vec<Act> }

const TITLE: &str = "Dao Protector macro, version ";
const VERSION: &str = "1";
const MAX_BYTES: u64 = 8 << 20;
const BUTTONS: [&str; 5] = ["left", "right", "middle", "side1", "side2"];

impl Track {
    pub const MAX_MS: i32 = 30 * 60 * 1000; pub const MAX_ACTS: usize = 120_000; pub const MIN_MS: i32 = 50;
    pub fn inputs(&self) -> i32 { self.acts.iter().filter(|a| a.counts()).count() as i32 }

    /// The Windows keys, Print Screen and the special keys for mail, browser, sleep and power never belong to the game, and a macro from somebody else could do harm with them.
    pub fn key_allowed(code: i32) -> bool {
        if code >> 8 == 0 { return code > 0 && code < 0x7F && code != 0x54; }
        code >> 8 == 0xE0 && [0x1C, 0x1D, 0x35, 0x38, 0x47, 0x48, 0x49, 0x4B, 0x4D, 0x4F, 0x50, 0x51, 0x52, 0x53].contains(&(code & 0xFF))
    }

    /// `name`: what Windows calls a key, or "". Only for people who read the file.
    pub fn write(&self, to: &mut dyn Write, name: &dyn Fn(i32) -> String) -> io::Result<()> {
        write!(to, "{TITLE}{VERSION}\r\n")?;
        write!(to, "; Each line: milliseconds after the start, what happens, and where in the game (x and y).\r\n")?;
        write!(to, "; Keys are written as their place on the keyboard. Everything after a ; is only a note.\r\n")?;
        write!(to, "size {} {}\r\nlength {}\r\n", self.w, self.h, self.length)?;
        for a in &self.acts {
            write!(to, "{} {} ", a.at, a.what.word())?;
            if a.is_key() {
                let n = name(a.code);
                write!(to, "{:02X}{}{}\r\n", a.code, if n.is_empty() { "" } else { " ; " }, n)?;
                continue;
            }
            match a.what { Do::Press | Do::Release => write!(to, "{} ", BUTTONS[a.code as usize])?, Do::Wheel => write!(to, "{} ", a.code)?, _ => {} }
            write!(to, "{} {}\r\n", a.x, a.y)?;
        }
        Ok(())
    }

    /// Reads a file, which may come from somebody else, so nothing in it is taken on trust.
    pub fn read(file: File, path: &Path) -> Result<Track, Bad> {
        let name = format!("\"{}\"", path.file_stem().unwrap_or_default().to_string_lossy());
        let bad = |s: &str| Bad::Format(format!("{name} {s}"));
        let mut bytes = vec![];
        let size = file.metadata()?.len();
        if size <= MAX_BYTES { file.take(MAX_BYTES + 1).read_to_end(&mut bytes)?; }
        if size > MAX_BYTES || bytes.len() as u64 > MAX_BYTES { return Err(bad("is too large for a macro.")); }
        let text = text(&bytes); let mut lines = Lines(Some(&text));
        let first = lines.next().unwrap_or("");
        if !first.starts_with(TITLE) { return Err(bad("is not a macro of this app.")); }
        if first.trim().strip_prefix(TITLE) != Some(VERSION) { return Err(bad("was made by another version of this app.")); }
        let (mut t, mut last) = (Track::default(), 0);
        for (n, line) in lines.enumerate() {
            if t.take(line, &mut last).is_none() { return Err(bad(&format!("is damaged in line {}, so it was not opened.", n + 2))); }
        }
        if t.inputs() == 0 { return Err(bad("is damaged: it has no inputs.")); }
        Ok(t)
    }
    /// None: damaged.
    fn take(&mut self, line: &str, last: &mut i32) -> Option<()> {
        let w: Vec<&str> = line.split(';').next().unwrap_or("").split([' ', '\t']).filter(|s| !s.is_empty()).collect();
        match w[..] {
            [] => return Some(()),
            ["size", x, y] => { self.w = number(x, 200, 16384)?; self.h = number(y, 150, 16384)?; return Some(()); }
            ["length", n] => { self.length = number(n, Self::MIN_MS, Self::MAX_MS)?; return Some(()); }
            _ => {}
        }
        // 1000: what was held at the end is let go after the last input.
        if self.w == 0 || self.length == 0 || self.acts.len() > Self::MAX_ACTS + 1000 { return None; }
        let a = self.line(&w)?;
        if a.at < *last { return None; }
        *last = a.at; self.acts.push(a); Some(())
    }
    fn line(&self, w: &[&str]) -> Option<Act> {
        let (&at, &what, rest) = match w { [at, what, rest @ ..] => (at, what, rest), _ => return None };
        let mut a = Act { at: number(at, 0, self.length)?, ..Act::default() };
        a.what = [Do::Down, Do::Up, Do::Press, Do::Release, Do::Wheel, Do::Move, Do::Turn].into_iter().find(|d| d.word() == what)?;
        let place = match a.what {
            Do::Down | Do::Up => {
                let [key] = rest else { return None; };
                if key.starts_with('+') { return None; }
                a.code = u32::from_str_radix(key, 16).ok()? as i32;
                return Track::key_allowed(a.code).then_some(a);
            }
            Do::Press | Do::Release => { a.code = BUTTONS.iter().position(|b| Some(b) == rest.first())? as i32; &rest[1..] }
            Do::Wheel => { a.code = number(rest.first()?, -12000, 12000)?; &rest[1..] }
            _ => rest,
        };
        let [x, y] = place else { return None; };
        let turn = a.what == Do::Turn;
        a.x = number(x, if turn { -30000 } else { 0 }, if turn { 30000 } else { self.w - 1 })?;
        a.y = number(y, if turn { -30000 } else { 0 }, if turn { 30000 } else { self.h - 1 })?;
        Some(a)
    }
}
fn number(s: &str, least: i32, most: i32) -> Option<i32> { s.parse().ok().filter(|v| (least..=most).contains(v)) }

/// UTF-8, or what an editor made of it: the old Notepad can save a text in another way and says so in its first bytes.
fn text(b: &[u8]) -> String {
    let wide = |of: fn([u8; 2]) -> u16| String::from_utf16_lossy(&b[2..].chunks_exact(2).map(|c| of([c[0], c[1]])).collect::<Vec<_>>());
    match b { [0xFF, 0xFE, ..] => wide(u16::from_le_bytes), [0xFE, 0xFF, ..] => wide(u16::from_be_bytes), _ => String::from_utf8_lossy(b.strip_prefix(b"\xEF\xBB\xBF").unwrap_or(b)).into_owned() }
}
/// The lines of a text, whether they end with \r\n, \n or \r.
struct Lines<'a>(Option<&'a str>);
impl<'a> Iterator for Lines<'a> {
    type Item = &'a str;
    fn next(&mut self) -> Option<&'a str> {
        let all = self.0.filter(|s| !s.is_empty())?;
        let Some(n) = all.find(['\r', '\n']) else { self.0 = None; return Some(all); };
        self.0 = Some(all[n..].strip_prefix("\r\n").unwrap_or(&all[n + 1..]));
        Some(&all[..n])
    }
}
