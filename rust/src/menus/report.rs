//! The status card for Discord: when the next one is due, how the training goes and which boosts are running.
use super::{caps, hit, re, stamp, swap, utc, Boost, Span, Zone, DAY, HOUR, LONG_AGO};
use crate::discord::quote;
use crate::rules::{Time, MINUTE, SECOND};

/// When the next status card is due.
pub struct ReportClock { on: bool, minutes: i64, broken: u32, next: Time, played: Time }
impl Default for ReportClock { fn default() -> Self { ReportClock { on: false, minutes: Report::USUAL, broken: 0, next: LONG_AGO, played: LONG_AGO } } }
impl ReportClock {
    /// Who plays is not disturbed until so long after it.
    const AWAY: Span = 10 * SECOND;
    pub fn next(&self) -> Option<Time> { self.on.then_some(self.next) }
    pub fn set(&mut self, now: Time, on: bool, minutes: i64) {
        let minutes = minutes.clamp(Report::LEAST, Report::MOST);
        // The first one comes soon, so that everybody sees that it works.
        self.next = if on && !self.on { now + MINUTE } else { self.next.min(now + minutes * MINUTE) }; self.on = on; self.minutes = minutes;
    }
    pub fn played(&mut self, now: Time) { self.played = now; }
    pub fn done(&mut self, now: Time) { self.next = now + self.minutes * MINUTE; self.broken = 0; }
    /// The user came back in the middle. Three quick tries, then it waits as long as after a card: each one brings the game to the front.
    pub fn later(&mut self, now: Time) { self.broken += 1; self.next = now + if self.broken < 3 { 1 } else { self.minutes } * MINUTE; if self.broken == 3 { self.broken = 0; } }
    /// It takes some seconds in front, so it always waits for a moment when nobody uses the mouse or the keyboard.
    pub fn due(&self, now: Time, quiet: bool) -> bool { self.on && quiet && now >= self.next && (now - self.played).abs() >= Self::AWAY }
}

/// What a status card says.
#[derive(Clone, Debug, Default)]
pub struct Report {
    /// Empty when the list is empty, None when it could not be read.
    pub boosts: Option<Vec<Boost>>,
    /// What the herb timer knows, or None when it is off.
    pub garden: Option<String>,
    /// How often the training stopped in this session, and how often the app started it again.
    pub stops: u32, pub restarts: u32,
    /// "Qi", "Physique" or "", the last clear gain such as "+13.7T Qi" or "", and if it trains right now.
    pub kind: String, pub gain: String, pub training: bool,
    pub session: Span,
}
impl Report { pub const LEAST: i64 = 5; pub const MOST: i64 = 180; pub const USUAL: i64 = 30; }

/// Discord takes 25 fields, 1024 letters in one and 6000 in all. The small line below the picture needs some of them.
const JADE: u32 = 0x3CE2A4; const GOLD: u32 = 0xFFD262; const IN_FIELD: usize = 700; const IN_NAME: usize = 60;
/// The message without a picture. It ends with the card, so `discord::with_picture` can put one in. `now` goes to the bottom of the card, in the time of whoever reads it.
pub fn card(r: &Report, now: Time, zone: Zone) -> String {
    let mut fields: Vec<(&str, String)> = vec![];
    match &r.boosts {
        None => fields.push(("Boosts", "❔ The boost list could not be read this time.".into())),
        Some(all) => {
            let mut rest: Vec<&Boost> = all.iter().collect(); let mut take = |which: &dyn Fn(&str) -> bool| { let (some, other) = rest.iter().partition(|b| which(&b.name)); rest = other; some };
            let (admin, qi, physique): (Vec<&Boost>, Vec<&Boost>, Vec<&Boost>) = (take(&|n| n.starts_with("Admin Abuse")), take(&|n| hit(re!(r"\AServer\b.*\bQi\b"), n)), take(&|n| hit(re!(r"\AServer\b.*\bPhysique\b"), n)));
            // The two pills for training always stand there, also when none is taken. Then what runs, what is paused, and what waits to be used.
            let mut pills: Vec<&Boost> = take(&|n| n.ends_with("Pill")); let mut lines = vec![];
            for name in ["Refined Qi Pill", "Refined Body Pill"] { let (mine, other): (Vec<&Boost>, Vec<&Boost>) = pills.iter().partition(|b| b.name == name); pills = other; if mine.is_empty() { lines.push(off(name)); } else { lines.extend(mine.into_iter().map(line)); } }
            pills.sort_by_key(|b| if b.ready { 2 } else if b.paused { 1 } else { 0 }); lines.extend(pills.into_iter().map(line)); fields.push(("Pills", fit(lines)));
            let server = |some: Vec<&Boost>, name: &str| if some.is_empty() { vec![off(name)] } else { some.into_iter().map(line).collect() }; fields.push(("Server Boosts", fit([server(qi, "2x Qi"), server(physique, "2x Physique")].concat())));
            fields.push(("Admin Abuse", admin_abuse(&admin))); if !rest.is_empty() { fields.push(("Other Boosts", fit(rest.into_iter().map(line).collect()))); }
        }
    }
    if let Some(g) = &r.garden { fields.push(("Garden", g.clone())); }
    let (gain, kind) = gain_and_kind(r); let count = |n: u32| if n == 1 { "1 time".into() } else { format!("{n} times") };
    let about = format!("{}**Watching for:** {}\n**Training stopped:** {}", if r.training && !gain.is_empty() { format!("**Last gain:** {gain}\n") } else { String::new() }, small(&long(r.session)),
        if r.stops < 1 { "never".into() } else { count(r.stops) + &if r.restarts < 1 { ", not started again".into() } else { format!(", started again {}", count(r.restarts)) } });
    let title = if r.training { format!("📈 Cultivating {kind}").trim().to_string() } else { "💤 Not Cultivating".into() };
    let fields: Vec<String> = fields.iter().map(|(name, value)| format!("{{\"name\":{},\"value\":{},\"inline\":false}}", quote(name), quote(value))).collect();
    message(&title, &about, if r.training { JADE } else { GOLD }, utc(zone, now), &format!(",\"fields\":[{}]", fields.join(",")))
}
/// A card that pings nobody. `at`: in UTC.
pub(super) fn message(title: &str, about: &str, color: u32, at: Time, more: &str) -> String {
    format!("{{\"username\":\"Dao Protector\",\"allowed_mentions\":{{\"parse\":[]}},\"embeds\":[{{\"title\":{},\"description\":{},\"color\":{color},\"timestamp\":\"{}\"{more}}}]}}", quote(title), quote(about), stamp(at))
}
/// "+13.7T Qi" without the kind, which stands in the title, and that kind.
fn gain_and_kind(r: &Report) -> (String, String) {
    let (gain, kind) = (clean(&r.gain, 40), clean(&r.kind, 20));
    match gain.rsplit_once(' ').filter(|(a, b)| !a.is_empty() && b.chars().all(char::is_alphabetic)) { Some((a, b)) => (a.into(), if kind.is_empty() { b.into() } else { kind }), None => (gain, kind) }
}
/// "2.5x Drops, Gains" and one time below, or each with its own time.
fn admin_abuse(all: &[&Boost]) -> String {
    let Some(a) = all.first() else { return "⚪ Not active".into(); }; let what = |b: &Boost| { let s = clean(&swap(re!(r"\AAdmin Abuse\W*"), &b.name, ""), IN_NAME); if s.is_empty() { "Active".into() } else { s } };
    // The list is read while it scrolls, so the same time is some seconds later in the next row.
    let times: Vec<Span> = all.iter().filter_map(|b| b.left).collect(); let apart = times.iter().max().unwrap_or(&0) - times.iter().min().unwrap_or(&0);
    if !all.iter().all(|b| b.paused == a.paused && b.ready == a.ready && b.left.is_some() == a.left.is_some()) || apart >= MINUTE { return fit(all.iter().map(|b| format!("{} **{}**: {}", mark(b), what(b), small(&left(b)))).collect()); }
    let mut groups: Vec<(String, Vec<String>)> = vec![]; let mut seen: Vec<String> = vec![];
    for b in all { let s = what(b); if seen.contains(&s) { continue; } seen.push(s.clone()); let key = caps(re!(r"\A[0-9.]+x (?=.)"), &s).map(|m| m[0].to_string()).unwrap_or_default(); let rest = s[key.len()..].to_string(); match groups.iter_mut().find(|g| g.0 == key) { Some(g) => g.1.push(rest), None => groups.push((key, vec![rest])) } }
    let first = all.iter().min_by_key(|b| b.left).unwrap_or(a); format!("{} **{}**\n{}", mark(first), left(first), fit(groups.into_iter().map(|(key, rest)| key + &rest.join(", ")).collect()))
}
/// A sign for a quick look, the name, how strong it is, and how long it lasts: "🟢 **Refined Qi Pill** (7.75x): 2 h 34 min left".
fn line(b: &Boost) -> String {
    let mut name = clean(&b.name, IN_NAME); if name.is_empty() { name = "Unknown Boost".into(); } if hit(re!(r"\AServer [0-9]"), &name) { name.drain(..7); }
    let strong = caps(re!(r"\A[0-9]{1,3}(\.[0-9]{1,2})?x(?= )"), &b.about).filter(|_| name.starts_with("Refined")).map(|m| format!(" ({})", &m[0])).unwrap_or_default();
    format!("{} **{name}**{strong}: {}", mark(b), small(&left(b)))
}
fn off(name: &str) -> String { format!("⚪ **{name}**: not active") }
fn mark(b: &Boost) -> &'static str { if b.paused { "⏸️" } else if b.ready { "✨" } else if b.left.is_none() { "❔" } else { "🟢" } }
fn left(b: &Boost) -> String { if b.paused { "Paused".into() } else if b.ready { "Ready to use".into() } else { b.left.map_or("Time not read".into(), |t| long(t) + " left") } }
fn small(s: &str) -> String { let mut c = s.chars(); c.next().map(|f| f.to_lowercase().collect::<String>() + c.as_str()).unwrap_or_default() }
fn long(t: Span) -> String { if t < MINUTE { "Under 1 min".into() } else if t < HOUR { format!("{} min", t / MINUTE) } else if t < DAY { format!("{} h {:02} min", t / HOUR, t % HOUR / MINUTE) } else { format!("{} d {} h", t / DAY, t % DAY / HOUR) } }
/// Discord counts the letters as Windows does.
fn letters(s: &str) -> usize { s.encode_utf16().count() }
fn cut(s: &str, most: usize) -> String { if letters(s) <= most { return s.into(); } let mut n = 0; let short: String = s.chars().take_while(|c| { n += c.len_utf16(); n <= most }).collect(); short.trim().to_string() + "..." }
/// As many lines as fit into one field. The last one tells how many are left out.
fn fit(all: Vec<String>) -> String {
    let mut s = String::new();
    for (n, line) in all.iter().enumerate() { let line = cut(line, IN_FIELD / 2); if letters(&s) + letters(&line) > IN_FIELD { return format!("{s}\n+{} more", all.len() - n); } if !s.is_empty() { s.push('\n'); } s += &line; }
    s
}
/// Text from the game may hold misread signs. Discord must not take them for a mention, a link, a list or bold letters.
fn clean(s: &str, most: usize) -> String {
    let s = swap(re!(r"[^\p{L}\p{Mn}\p{Nd} .,:;'!?%+&()/-]|(?<![0-9])/|/(?![0-9])"), s, " "); let s = swap(re!(r"\s+"), &s, " ").trim().to_string();
    // At the start of a line, "- " and "1. " would begin a list.
    let s = swap(re!(r"\A(?:(?:[^\w+(]|\+(?![0-9]))\s*)+"), &s, ""); cut(&swap(re!(r"\A([0-9]+)[.)](?=\s|\z)"), &s, "$1"), most)
}
