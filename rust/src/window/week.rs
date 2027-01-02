//! The numbers of one day on the page Totals.
use crate::contract::Day;

pub const NAMES: [&str; 4] = ["Trained", "Gained", "Pills", "Stops"];
pub fn physical(d: &Day) -> bool { d.physique_seconds > d.qi_seconds }
pub fn facts(d: &Day) -> [String; 4] {
    let all = d.qi_seconds + d.physique_seconds; let more = if physical(d) { d.physique_gained } else { d.qi_gained }; let none = || "–".to_string();
    [if all < 60.0 { none() } else { format!("{} h {:02}", (all / 3600.0) as i64, (all / 60.0) as i64 % 60) }, match more { Some(m) if m > 0.0 => format!("+{}", short(m)), _ => none() }, d.pills.to_string(), d.stops.to_string()]
}
/// The day of the week in English. Day 0 was a Thursday.
pub fn name(date: i64) -> &'static str { ["Thursday", "Friday", "Saturday", "Sunday", "Monday", "Tuesday", "Wednesday"][date.rem_euclid(7) as usize] }
/// A large number as the game writes it, for example 7.8Oc.
pub fn short(n: f64) -> String {
    const ENDINGS: [&str; 11] = ["K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc"]; if !n.is_finite() { return "?".into(); }
    let tenth = |v: f64| (v * 10.0).round() / 10.0; let (mut v, mut step) = (n.abs(), 0); while step < ENDINGS.len() && tenth(v) >= 1000.0 { v /= 1000.0; step += 1; }
    v = tenth(v); let mut s = format!("{v:.1}"); if s.ends_with(".0") { s.truncate(s.len() - 2); } format!("{}{s}{}", if n < 0.0 && v > 0.0 { "-" } else { "" }, if step == 0 { "" } else { ENDINGS[step - 1] })
}
#[cfg(test)]
mod tests {
    use super::*;
    #[test] fn days() {
        let d = Day { physique_seconds: 5.2 * 3600.0, qi_seconds: 1.05 * 3600.0, pills: 6, physique_gained: Some(7.8e27), qi_gained: Some(4e26), ..Default::default() }; assert_eq!(facts(&d).join(" | "), "6 h 15 | +7.8Oc | 6 | 0");
        let d = Day { qi_seconds: 2.1 * 3600.0, stops: 6, qi_gained: Some(4e26), ..Default::default() }; assert_eq!(facts(&d).join(" | "), "2 h 06 | +400Sp | 0 | 6"); assert_eq!(facts(&Day::default()).join(" | "), "– | – | 0 | 0");
        assert_eq!(name(0), "Thursday"); assert_eq!(name(20_458), "Monday"); for (n, s) in [(0.0, "0"), (999.0, "999"), (999.96, "1K"), (1234.0, "1.2K"), (-5e6, "-5M"), (1e36, "1000Dc"), (f64::NAN, "?")] { assert_eq!(short(n), s); }
    }
}
