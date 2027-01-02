//! The short messages about pills and herbs. Each says what happened, what is next and, when needed, what to do.
use super::{clock, garden::Herbs, utc, PillKeeper, PillVisit, Running, Span, Zone, HOUR};
use crate::discord::body;
use crate::rules::{Time, MINUTE};

const GREEN: u32 = 0x3CE2A4; const RED: u32 = 0xED4245; const YELLOW: u32 = 0xFAA61A;
/// "7.75x", with two decimals at most.
fn times(t: f64) -> String { let s = format!("{t:.2}"); format!("{}x", s.trim_end_matches('0').trim_end_matches('.')) }
pub fn long(t: Span) -> String { if t < MINUTE { "under 1 min".into() } else if t < HOUR { format!("{} min", t / MINUTE) } else { format!("{} h {:02} min", t / HOUR, t % HOUR / MINUTE) } }

/// What to say after a visit to the pill page, or None. `told`: that there are none was already said.
pub fn pills(kind: &str, v: &PillVisit, told: bool, ping: &str) -> Option<String> {
    let mut groups: Vec<(f64, usize)> = vec![]; for t in &v.taken { match groups.iter_mut().find(|g| g.0 == *t) { Some(g) => g.1 += 1, None => groups.push((*t, 1)) } } let other = if kind == "Qi" { "Physique" } else { "Qi" };
    let taken = if groups.is_empty() { String::new() } else { format!("**Taken:** {}", groups.iter().map(|g| format!("{} of {}", g.1, times(g.0))).collect::<Vec<_>>().join(", ")) };
    let runs = v.now.filter(|n| n.times > 0.0); let line = |n: Running| format!("**Now active:** {} {kind}, {} left{}", times(n.times), long(n.left), if n.paused { " (paused)" } else { "" }); let mut now = runs.map(line).unwrap_or_default();
    let rests = v.rested.map(|r| format!("**Paused:** {} {other}, {} left", times(r.times), long(r.left))).unwrap_or_default(); let luck = v.fortune.map(|f| format!("**Fortune Pill:** {}", if f { "running" } else { "paused" })).unwrap_or_default();
    let all = |now: &str, next: &str| [&taken, &rests, now, &luck, next].into_iter().filter(|s| !s.is_empty()).collect::<Vec<&str>>().join("\n");
    if v.refused { return Some(body(&format!("⛔ Could Not Take a {kind} Pill"), &format!("I pressed Take, but the game did not take the pill, so I stopped.\n\n{}", all(&now, "**What to do:** Look at your pills. Turn Auto Pills off and on to try again.")), RED, ping)); }
    let is = v.now?; if v.glanced || v.unread { return None; }
    if !v.missing.is_empty() {
        let gone = format!("**Missing:** {}\n", v.missing.join(", ")); let then = format!("**Next:** I look every {} minutes. {} when {} back.", PillKeeper::AGAIN / MINUTE, if is.times > 0.0 { "Your pill goes on" } else { "I take pills again" }, if v.missing.len() == 1 { "it is" } else { "they are" });
        // A paused pill shows no time in that list.
        if is.left <= 0 || v.held { now.clear(); }
        if v.held { return Some(body(&format!("⏸️ Paused Your {kind} Pill"), &(gone + &all(&now, &then)), YELLOW, "")); }
        return if told && v.rested.is_none() && v.fortune.is_none() { None } else { Some(body("⏳ Waiting for Boosts", &(gone + &all(&now, &then)), YELLOW, "")) };
    }
    if v.taken.is_empty() {
        if v.kept && !told { return Some(body(&format!("📭 Only 10x {kind} Pills Left"), &format!("Sleep Mode keeps your 10x pills, so I take none.\n\n{}", all(&now, "**What to do:** Make weaker Supreme ones, or turn Sleep Mode off. I look again every hour.")), YELLOW, ping)); }
        if v.wait.is_none() && !told { return Some(body(&format!("📭 No Supreme {kind} Pills Left"), &format!("Your pouch has no Supreme {kind} pill that I can take.\n\n{}", all(&now, "**What to do:** Make some more. I look again every hour.")), YELLOW, ping)); }
        if v.back { return Some(body("▶️ Your Boosts Are Back", &all(&now, ""), GREEN, "")); }
        if v.rested.is_some() { return Some(body(&format!("⏸️ Paused Your {other} Pill"), &format!("You train {kind} now.\n\n{}", all(&now, "")), GREEN, "")); }
        let on = v.fortune?; let why = if on { format!("No {kind} pill runs now, so it helps until one does.") } else { format!("Your {kind} pill runs again.") };
        return Some(body(&format!("🍀 Fortune Pill {}", if on { "Running" } else { "Paused" }), &if now.is_empty() { why } else { format!("{why}\n\n{now}") }, GREEN, ""));
    }
    let then = match v.wait { Some(w) if !v.empty => if v.rests { "Nothing until it runs out. Then I start again.".into() } else { format!("One of the strongest, in {}.", long(w)) }, _ => "Your pouch has no more of them.".into() };
    Some(body(&format!("💊 Took {} {kind} {}", v.taken.len(), if v.taken.len() == 1 { "Pill" } else { "Pills" }), &all(&now, &format!("**Next:** {then}")), GREEN, ""))
}

pub fn planted(growing: usize, first: Time, last: Time, zone: Zone) -> String {
    let (one, at) = (if growing == 1 { "1 herb is growing.".into() } else { format!("{growing} herbs are growing.") }, |t| clock(utc(zone, t)));
    body("🌱 Herb Timer Started", &format!("{one}\n\n{}", if last - first < Herbs::TOGETHER { format!("**Ready:** {}", at(last)) } else { format!("**First ready:** {}\n**All ready:** {}", at(first), at(last)) }), GREEN, "")
}
/// `next`: when more are ready, or None when these were the last ones.
pub fn ripe(next: Option<Time>, zone: Zone, ping: &str) -> String {
    let text = match next { None => "All your herbs are ready.\n\n".into(), Some(n) => format!("Some of your herbs are ready.\n\n**More ready:** {}\n", clock(utc(zone, n))) };
    body("🌿 Herbs Ready to Harvest", &(text + "**What to do:** Open Alchemy, then Garden, and harvest them."), GREEN, ping)
}
