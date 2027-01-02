//! The card for Discord about a day that is over.
use super::{date, profile::short, report::message, utc, Zone};
use crate::contract::Day;
use crate::rules::Time;

const JADE: u32 = 0x3CE2A4; const GOLD: u32 = 0xFFD262;
const MONTHS: [&str; 12] = ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];
/// The message without a picture. It ends with the card, so `discord::with_picture` can put one in. `now` goes to the bottom of the card, in the time of whoever reads it.
pub fn card(d: &Day, now: Time, zone: Zone) -> String {
    let mut lines = vec![format!("**Trained:** {}", trained(d))]; let mut add = |name: &str, text: String| lines.push(format!("**{name}:** {text}"));
    let gained: Vec<String> = [("Physique", d.physique_gained), ("Qi", d.qi_gained)].into_iter().filter_map(|(kind, n)| n.filter(|n| *n > 0.0).map(|n| format!("{kind} +{}", short(n)))).collect(); if !gained.is_empty() { add("Gained", gained.join(", ")); }
    add("Pills Taken", if d.pills < 1 { "none".into() } else { d.pills.to_string() });
    add("Stops", if d.stops < 1 { "none".into() } else { format!("{}{}", d.stops, match d.restarts { 0 => ", not started again".into(), 1 => ", started again 1 time".into(), n => format!(", started again {n} times") }) });
    if d.brews > 0 { add("Brews", d.brews.to_string()); } if d.rewards > 0 { add("Rewards Claimed", d.rewards.to_string()); }
    let (_, month, day) = date(d.date); message(&format!("📅 Your Day: {} {day}", MONTHS[month as usize - 1]), &lines.join("\n"), if d.qi_seconds + d.physique_seconds >= 60.0 { JADE } else { GOLD }, utc(zone, now), "")
}
/// "Physique 5 h 12 min, Qi 1 h 03 min", the longer one first. Less than a minute shows only when there is nothing else.
fn trained(d: &Day) -> String {
    let mut all: Vec<(&str, f64)> = [("Physique", d.physique_seconds), ("Qi", d.qi_seconds)].into_iter().filter(|k| k.1 >= 1.0).collect(); all.sort_by(|a, b| b.1.total_cmp(&a.1)); if all.len() > 1 && all[1].1 < 60.0 { all.pop(); }
    if !all.is_empty() { all.iter().map(|k| format!("{} {}", k.0, long(k.1))).collect::<Vec<_>>().join(", ") } else if d.watch_seconds >= 60.0 { format!("nothing in {}", long(d.watch_seconds)) } else { "nothing".into() }
}
fn long(seconds: f64) -> String { let m = (seconds / 60.0) as i64; if m < 1 { "under 1 min".into() } else if m < 60 { format!("{m} min") } else { format!("{} h {:02} min", m / 60, m % 60) } }
