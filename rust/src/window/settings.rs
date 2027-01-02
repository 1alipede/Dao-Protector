//! What the user chose, in settings.txt next to the program: the same lines and the same names as in the original, so that both can read the file. A broken file counts as an empty one.
use super::keys::{self, Key};
use crate::{discord, rules::{AntiAfk, Pause}};
use std::path::{Path, PathBuf};

/// Locks the webhook link so that only this Windows user can read it, and opens it again. Windows does it in the app, the tests have their own.
#[derive(Clone, Copy)]
pub struct Seal { pub lock: fn(&[u8]) -> Option<Vec<u8>>, pub open: fn(&[u8]) -> Option<Vec<u8>> }

pub const THEMES: [&str; 6] = ["Moon", "Ink", "Blade", "Incense", "Talisman", "Lilies"];
/// Minutes between two status cards.
pub const OFTEN: (i32, i32, i32) = (5, 180, 30); pub const OFTEN_STEP: i32 = 5;
pub const LEAST_SECONDS: i32 = 15; pub const MOST_SECONDS: i32 = 300;
pub const MOST_ROUNDS: i32 = 100; pub const LEAST_SPEED: i32 = 50; pub const MOST_SPEED: i32 = 300;

pub struct Settings {
    /// The mode that was chosen last: 0 cultivation, 1 alchemy, 2 macros. Lite shows cultivation for 1, and leaves it in the file.
    pub mode: usize,
    /// `repeat`, `cards` and `log` belong to alchemy. Lite only keeps them for the large app.
    pub repeat: bool, pub cards: bool, pub log: bool,
    pub on_top: bool, pub afk: bool, pub alerts: bool,
    /// The status card, the pills of what is trained, the herb timer, the rewards, and the card about each finished day.
    pub stats: bool, pub pills: bool, pub herbs: bool, pub rewards: bool, pub daily: bool,
    /// Minutes of a pause, seconds without a gain before the alert, minutes between two clicks, and between two status cards.
    pub rest: i32, pub seconds: i32, pub minutes: i32, pub often: i32,
    /// What the user chose for Auto Pills: Sleep Mode, Lower Grades First, Wait for Boosts and Fortune Pill. Then the boosts that it waits for.
    pub wishes: [bool; 4], pub needs: [bool; 4],
    /// The webhook link of Discord, or "". Saved so that only this Windows user can read it.
    pub link: String,
    /// The Discord ID that an alert pings, or "".
    pub ping: String,
    /// The chosen macro, how often it plays, 0 until it is stopped, and how fast, in percent.
    pub chosen: String, pub rounds: i32, pub speed: i32,
    /// Performance Mode: no animations, so that the app uses as little power as possible.
    pub performance: bool,
    pub theme: usize,
    /// The window is the small bar.
    pub small: bool,
    /// The hotkeys: Start / Stop and Check View of alchemy, then Record and Play of the macros.
    pub hot: [Key; 4],
    /// Lines that this app does not know. They stay as they are.
    other: Vec<String>, file: PathBuf, seal: Seal,
}

const KEY_LINES: [&str; 4] = ["start key ", "check key ", "record key ", "play key "]; const MODE_LINES: [&str; 3] = ["mode cultivation", "mode alchemy", "mode macro"];
const WISH_LINES: [&str; 4] = ["pills sleep ", "pills lower ", "pills boosts ", "pills fortune "]; const NEED_LINES: [&str; 4] = ["pills need server ", "pills need blessing ", "pills need mandate ", "pills need territory "];
const KNOWN: [&str; 24] = ["mode ", "alert after ", "afk ", "click every ", "auto pills ", "herb timer ", "claim rewards ", "pause for ", "daily card ", "repeat ", "macro rounds ", "macro speed ", "top ", "alerts ", "cards ", "status card every ", "status card ", "log ", "performance ", "small ", "theme ", "macro name ", "discord id ", "discord link "];
fn on_off(b: bool) -> &'static str { if b { "on" } else { "off" } }
/// The part that a hotkey belongs to: 0 alchemy, 1 macro.
pub fn part(hot: usize) -> usize { if hot < 2 { 0 } else { 1 } }
pub fn is_id(s: &str) -> bool { (17..=20).contains(&s.len()) && s.bytes().all(|b| b.is_ascii_digit()) }

impl Settings {
    pub fn load(file: &Path, seal: Seal) -> Self {
        let mut s = Settings {
            mode: 0, repeat: false, cards: true, log: true, on_top: false, afk: false, alerts: true, stats: false, pills: false, herbs: false, rewards: false, daily: false, rest: Pause::USUAL as i32, seconds: 60, minutes: AntiAfk::USUAL as i32, often: OFTEN.2,
            wishes: [false; 4], needs: [true; 4], link: String::new(), ping: String::new(), chosen: String::new(), rounds: 1, speed: 100, performance: false, theme: 0, small: false, hot: [keys::F6, keys::F7, keys::F8, keys::F9], other: vec![], file: file.to_path_buf(), seal,
        };
        let mut saved = [false; 4];
        // Not there yet, or it cannot be read.
        let all = std::fs::read(file).unwrap_or_default(); let text = String::from_utf8_lossy(&all); let lines: Vec<&str> = text.trim_start_matches('\u{feff}').lines().collect();
        let has = |w: &str| lines.iter().any(|l| *l == w); let on = |w: &str| has(&format!("{w}on")); let rest = |w: &str| lines.iter().find_map(|l| l.strip_prefix(w));
        let number = |w: &str, least: i32, most: i32, usual: i32| rest(w).and_then(|r| r.trim().parse::<i32>().ok()).map_or(usual, |n| n.clamp(least, most));
        s.repeat = on("repeat "); s.performance = on("performance "); s.small = on("small "); s.on_top = on("top "); s.afk = on("afk "); s.alerts = !has("alerts off"); s.cards = !has("cards off"); s.log = !has("log off");
        s.theme = THEMES.iter().position(|t| has(&format!("theme {}", t.to_lowercase()))).unwrap_or(0); s.mode = MODE_LINES.iter().position(|m| has(m)).unwrap_or(0);
        s.seconds = number("alert after ", LEAST_SECONDS, MOST_SECONDS, s.seconds); s.minutes = number("click every ", AntiAfk::LEAST as i32, AntiAfk::MOST as i32, s.minutes);
        for n in 0..4 { s.wishes[n] = on(WISH_LINES[n]); s.needs[n] = !has(&format!("{}off", NEED_LINES[n])); }
        s.pills = on("auto pills "); s.herbs = on("herb timer "); s.rewards = on("claim rewards "); s.daily = on("daily card "); s.stats = on("status card ");
        s.rest = number("pause for ", Pause::LEAST as i32, Pause::MOST as i32, s.rest); s.often = number("status card every ", OFTEN.0, OFTEN.1, s.often) / OFTEN_STEP * OFTEN_STEP;
        s.rounds = number("macro rounds ", 0, MOST_ROUNDS, s.rounds); s.speed = number("macro speed ", LEAST_SPEED, MOST_SPEED, s.speed); s.chosen = rest("macro name ").unwrap_or("").to_string();
        if let Some(id) = rest("discord id ").filter(|i| is_id(i)) { s.ping = id.to_string(); }
        for n in 0..4 { if let Some(k) = rest(KEY_LINES[n]).and_then(keys::read).filter(|k| keys::refuse(*k).is_none()) { s.hot[n] = k; saved[n] = true; } }
        // It fails when another Windows user saved it. Then it has to be pasted again.
        if let Some(l) = rest("discord link ").and_then(unbase).and_then(|b| (seal.open)(&b)).and_then(|b| String::from_utf8(b).ok()).filter(|l| discord::is_link(l)) { s.link = l; }
        // Only clean text is kept: a broken file is not carried on.
        if !text.contains('\u{fffd}') { s.other = lines.iter().filter(|l| !l.trim().is_empty() && !KNOWN.iter().chain(&KEY_LINES).chain(&WISH_LINES).chain(&NEED_LINES).any(|k| l.starts_with(k))).map(|l| l.to_string()).collect(); }
        if s.hot[0] == s.hot[1] { s.hot[0] = keys::F6; s.hot[1] = keys::F7; }
        // The keys that the user chose for alchemy stay, and a macro gets another one than usual.
        // The two parts share a key only when the user chose that for both, and one part never has the same key twice.
        for n in 2..4 { if (0..n).any(|i| (if part(i) == part(n) { saved[i] } else { !saved[i] }) && s.hot[i] == s.hot[n]) { saved[n] = false; } }
        for n in 2..4 { if !saved[n] {
            let others: Vec<Key> = (0..4).filter(|i| *i != n && (*i < 3 || saved[*i])).map(|i| s.hot[i]).collect();
            s.hot[n] = [if n == 2 { keys::F8 } else { keys::F9 }, keys::F10, keys::F7, keys::F6, keys::F5].into_iter().find(|k| !others.contains(k)).unwrap_or(keys::F10);
        } }
        s
    }
    /// None when it is saved, otherwise why not.
    pub fn save(&self) -> Option<String> {
        let line = |w: &str, b: bool| format!("{w} {}", on_off(b));
        let mut l = vec![MODE_LINES[self.mode].to_string(), format!("alert after {}", self.seconds), line("afk", self.afk), format!("click every {}", self.minutes), line("auto pills", self.pills), line("herb timer", self.herbs), line("claim rewards", self.rewards), format!("pause for {}", self.rest), line("daily card", self.daily), line("repeat", self.repeat)];
        for n in 0..4 { l.push(KEY_LINES[n].to_string() + &keys::write(self.hot[n])); }
        l.extend([format!("macro rounds {}", self.rounds), format!("macro speed {}", self.speed), line("top", self.on_top), line("alerts", self.alerts), line("cards", self.cards), line("status card", self.stats), format!("status card every {}", self.often), line("log", self.log), line("performance", self.performance), line("small", self.small), format!("theme {}", THEMES[self.theme].to_lowercase())]);
        for n in 0..4 { l.push(WISH_LINES[n].to_string() + on_off(self.wishes[n])); } for n in 0..4 { l.push(NEED_LINES[n].to_string() + on_off(self.needs[n])); }
        if !self.chosen.is_empty() { l.push(format!("macro name {}", self.chosen)); }
        if !self.ping.is_empty() { l.push(format!("discord id {}", self.ping)); }
        if !self.link.is_empty() { match (self.seal.lock)(self.link.as_bytes()) { Some(b) => l.push(format!("discord link {}", base(&b))), None => return Some("Windows could not protect the webhook link.".into()) } }
        l.extend(self.other.iter().cloned());
        std::fs::write(&self.file, l.join("\r\n") + "\r\n").err().map(|e| e.to_string())
    }
}

const LETTERS: &[u8; 64] = b"ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";
fn base(b: &[u8]) -> String { let mut s = String::new(); for c in b.chunks(3) { let n = (c[0] as u32) << 16 | (*c.get(1).unwrap_or(&0) as u32) << 8 | *c.get(2).unwrap_or(&0) as u32; for i in 0..4 { s.push(if i > c.len() { '=' } else { LETTERS[(n >> (18 - 6 * i) & 63) as usize] as char }); } } s }
fn unbase(s: &str) -> Option<Vec<u8>> {
    let s = s.trim(); if s.is_empty() || s.len() % 4 != 0 { return None; } let clean = s.trim_end_matches('='); if s.len() - clean.len() > 2 { return None; }
    let (mut all, mut n, mut bits) = (vec![], 0u32, 0); for c in clean.bytes() { n = n << 6 | LETTERS.iter().position(|l| *l == c)? as u32; bits += 6; if bits >= 8 { bits -= 8; all.push((n >> bits) as u8); } } Some(all)
}

#[cfg(test)]
pub mod tests {
    use super::*;
    /// A pretend lock: enough to see that the link is never written as it is.
    pub const PRETEND: Seal = Seal { lock: |b| Some(b.iter().map(|c| c ^ 0x5a).collect()), open: |b| Some(b.iter().map(|c| c ^ 0x5a).collect()) };
    pub const LINK: &str = "https://discord.com/api/webhooks/111/secret-One_1";
    pub fn place(name: &str) -> PathBuf { let d = std::env::temp_dir().join(format!("dao-window-test-{}-{name}", std::process::id())); let _ = std::fs::create_dir_all(&d); d.join("settings.txt") }
    fn of(name: &str, text: &str) -> Settings { let f = place(name); std::fs::write(&f, text).unwrap(); Settings::load(&f, PRETEND) }
    fn hot(s: &Settings) -> String { s.hot.map(keys::name).join(" ") }

    #[test] fn empty_and_broken() {
        let s = Settings::load(Path::new("/no such folder/settings.txt"), PRETEND); assert!(!s.repeat && !s.on_top && s.alerts && s.cards && s.log && s.seconds == 60 && s.minutes == 10 && s.rest == 5 && s.often == 30 && s.speed == 100 && s.rounds == 1); assert!(s.save().is_some(), "a missing folder says so");
        let f = place("broken"); std::fs::write(&f, (0..4000).map(|n| (n * 7) as u8).collect::<Vec<u8>>()).unwrap(); let s = Settings::load(&f, PRETEND); assert!(s.seconds == 60 && s.other.is_empty());
        for (text, seconds, minutes) in [("alert after 9999\r\nclick every 9999", 300, 18), ("alert after -4\r\nclick every 0", 15, 1), ("alert after x\r\nclick every", 60, 10), ("alert after 99999999999999\r\nclick every 2.5", 60, 10)] { let s = of("strange", text); assert_eq!((s.seconds, s.minutes), (seconds, minutes), "{text}"); }
        for t in ["auto pills", "auto pills maybe", "auto pills on now", "Auto Pills", "auto pills off"] { assert!(!of("strange", t).pills, "{t}"); } assert!(of("strange", "auto pills on").pills); assert_eq!(of("strange", "pause for 99").rest, 15); assert_eq!(of("strange", "status card every 47").often, 45);
    }
    #[test] fn survives() {
        let mut s = of("survives", ""); s.mode = 2; s.seconds = 45; s.afk = true; s.minutes = 7; s.pills = true; s.herbs = true; s.rewards = true; s.daily = true; s.stats = true; s.often = 105; s.rest = 8; s.on_top = true; s.performance = true; s.small = true; s.theme = 3; s.wishes = [true, false, true, false]; s.needs[1] = false; s.alerts = false; s.chosen = "Farm Loop".into(); s.rounds = 0; s.speed = 150; s.ping = "12345678901234567".into(); s.link = LINK.into(); s.hot[2] = keys::SHIFT | keys::F8;
        assert_eq!(s.save(), None); let text = std::fs::read_to_string(&s.file).unwrap(); assert!(!text.contains("secret") && !text.contains("discord.com"), "the link is never written as it is"); assert!(text.contains("\r\n") && text.contains("theme incense") && text.contains("record key F8, Shift") && text.contains("status card on") && text.contains("status card every 105"));
        let t = Settings::load(&s.file, PRETEND); assert!(t.mode == 2 && t.seconds == 45 && t.afk && t.minutes == 7 && t.pills && t.herbs && t.rewards && t.daily && t.stats && t.often == 105 && t.rest == 8 && t.on_top && t.performance && t.small && t.theme == 3 && !t.alerts && t.rounds == 0 && t.speed == 150); assert_eq!((t.wishes, t.needs, t.hot), (s.wishes, s.needs, s.hot)); assert_eq!((t.chosen.as_str(), t.ping.as_str(), t.link.as_str()), ("Farm Loop", "12345678901234567", LINK));
    }
    /// Lite never loses what the large app has in the same file.
    #[test] fn alchemy_stays() {
        let s = of("alchemy", "mode alchemy\r\nrepeat on\r\nstart key F2\r\ncheck key F4\r\nrecord key F8\r\nplay key F9\r\ncards off\r\nlog off\r\nsomething new 7\r\n\r\n"); assert_eq!(s.save(), None); let text = std::fs::read_to_string(&s.file).unwrap();
        for l in ["mode alchemy", "repeat on", "start key F2", "check key F4", "cards off", "log off", "something new 7"] { assert_eq!(text.lines().filter(|t| *t == l).count(), 1, "{l}"); } Settings::load(&s.file, PRETEND).save(); assert_eq!(std::fs::read_to_string(&s.file).unwrap(), text, "and it does not grow");
    }
    #[test] fn keys_in_the_file() {
        for (text, want) in [("start key F8", "F8 F7 F10 F9"), ("start key F9\r\ncheck key F8", "F9 F8 F10 F7"), ("record key F9", "F6 F7 F9 F10"), ("record key F6\r\nplay key F6", "F6 F7 F8 F9"), ("record key W\r\nplay key ??", "F6 F7 F8 F9"), ("start key F9\r\ncheck key F9", "F6 F7 F8 F9"), ("play key F8", "F6 F7 F10 F8"), ("start key F3\r\ncheck key F7\r\nrecord key F8\r\nplay key F3", "F3 F7 F8 F3"), ("start key F3\r\ncheck key F7\r\nrecord key F3\r\nplay key F3", "F3 F7 F3 F9")] { assert_eq!(hot(&of("keys", text)), want, "{text}"); }
    }
    #[test] fn base64() { for n in 0..20u8 { let b: Vec<u8> = (0..n).map(|i| i.wrapping_mul(37) ^ 0xa5).collect(); if n > 0 { assert_eq!(unbase(&base(&b)), Some(b)); } } assert_eq!(base(b"Dao"), "RGFv"); assert_eq!(base(b"Da"), "RGE="); for s in ["", "abc", "a===", "ab!="] { assert_eq!(unbase(s), None); } }
}
