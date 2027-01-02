//! Reads the gains that float above the character, such as "+34.2Sx Qi".
use fancy_regex::Regex;
use std::sync::LazyLock;

// The text reader often mistakes a letter, so the number with its short ending is enough, or a short ending
// and the word after a number. "+25% Physique" and "2x Physique" are boosts, not gains.
const ENDING: &str = r"(?:k|m|b|t|q[adt]?|s[xyp]|o[ct]|no|n|dc?)";
const WORD: &str = r"(?:q[il1|!]|p?hys|phy|ysiqu)";
const ENDINGS: [&str; 11] = ["K", "M", "B", "T", "Qa", "Qd", "Sx", "Sp", "Oc", "No", "Dc"];

fn regex(s: &str) -> Regex { Regex::new(s).expect("a fixed pattern") }
fn hit(r: &Regex, s: &str) -> bool { r.is_match(s).unwrap_or(false) }

static GAIN: LazyLock<Regex> = LazyLock::new(|| regex(&format!(
    r"(?i)\+\s?\d[\d.,\s]*{e}(?:(?![a-z])|(?=[^\w%]{{0,3}}{w}))|\+\s?\d[\d.,\s]*[a-z]{{2,3}}[^\w%]{{0,3}}(?:{w}|[o0]i\b)|\+\s?\d+\.\d+\s?(?:r|')\s?{w}|\d\s?{e}[^\w%]{{0,3}}{w}", e = ENDING, w = WORD)));
// A thin 4 becomes a 0 or is lost, so a number never starts with 0, and with a gap after the plus only three
// digits are sure to be complete. In "+1B.3T" the ending is not the end, so only the word may follow it.
static CLEAR: LazyLock<Regex> = LazyLock::new(|| {
    let number = r"\+(?=[1-9]|\s[1-9]\d\d)\s?(\d{1,3})(?:[.,\s](\d{1,2}))?[.,]?\s?(k|m|b|t|qa|qd|sx|sp|oc|no|dc)";
    regex(&format!(r"(?i){number}(?=[\W_]*(?:$|[qp]|[o0(]i\b))|{number}[^\w%]{{0,3}}(?={WORD})"))
});
static LOST: LazyLock<Regex> = LazyLock::new(|| regex(r"(?i)disconnected|reconnect|error code"));
static GAP_DOT: LazyLock<Regex> = LazyLock::new(|| regex(r"\d\s+\d+\."));
static GAP: LazyLock<Regex> = LazyLock::new(|| regex(r"\d\s+[\d.,]"));
static DOTS: LazyLock<Regex> = LazyLock::new(|| regex(r"(?i)s[\W_]*x"));
static PHYSIQUE: LazyLock<Regex> = LazyLock::new(|| regex(r"(?i)ph|hys|hss|siq"));
static QI: LazyLock<Regex> = LazyLock::new(|| regex(r"(?i)q[il1|!]"));

pub fn is_gain(line: &str) -> bool { hit(&GAIN, line) }

/// The gain, such as "+137.8Sx Physique", or None when the number is not clear. `known`: for when only the number was read.
pub fn exact(line: &str, known: Option<&str>) -> Option<String> {
    // "+18 1.Sx" was +184Sx: with a dot behind it, the gap is no dot.
    if hit(&GAP_DOT, line) { return None; }
    let kind = kind(line).or(known)?;
    let m = CLEAR.captures(line).ok()??;
    let at = if m.get(1).is_some() { 1 } else { 4 };
    let end = ENDINGS.iter().find(|e| e.eq_ignore_ascii_case(&m[at + 2]))?;
    let rest = m.get(at + 1).map(|d| format!(".{}", d.as_str())).unwrap_or_default();
    Some(format!("+{}{rest}{end} {kind}", &m[at]))
}
/// A line from a cleaned row. The reader likes to put dots into the wide letters: "S.x".
pub fn row(line: &str) -> String { DOTS.replace_all(line, "Sx").into_owned() }
/// Only the number of such a line. A gap in it stands for a letter that was lost.
pub fn number(line: &str) -> Option<String> {
    if hit(&GAP, line) { return None; }
    exact(line, Some("Qi")).and_then(|g| g.split(' ').next().map(str::to_string))
}
/// Qi, Physique, or None when only the number was read.
pub fn kind(line: &str) -> Option<&'static str> {
    if hit(&PHYSIQUE, line) { Some("Physique") } else if hit(&QI, line) { Some("Qi") } else { None }
}
pub fn is_disconnected(text: &str) -> bool { hit(&LOST, text) }
/// The message of Roblox itself has at least two of these words. A line in the chat hardly ever has.
pub fn is_kicked(text: &str) -> bool {
    let words: std::collections::HashSet<String> = LOST.find_iter(text).flatten().map(|m| m.as_str().to_lowercase()).collect();
    words.len() > 1
}

/// Shows a gain only after several looks read the same, so a wrong digit, or a number that still grows, does not show.
#[derive(Default)]
pub struct Steady {
    last: Vec<Option<String>>,
    /// The last look, when it had the other word.
    other: Option<String>,
    pub kind: Option<&'static str>,
    pub gain: Option<String>,
}
impl Steady {
    /// So many looks are close together. After the first gain, a different one needs half of them.
    const CLOSE: usize = 8;
    pub fn add(&mut self, line: &str) {
        let kind = kind(line);
        if kind.is_some() && kind != self.kind {
            // One look can misread the word. Two mean that it went from Qi to Physique, or back.
            if self.kind.is_some() && self.other.is_none() { self.other = Some(line.to_string()); return; }
            self.kind = kind; self.gain = None; self.last.clear();
            if let Some(o) = &self.other { self.last.push(exact(o, kind)); }
        }
        if kind.is_some() { self.other = None; }
        self.last.push(exact(line, self.kind));
        if self.last.len() > Self::CLOSE { self.last.remove(0); }
        let best = self.last.iter().enumerate().filter(|(_, g)| g.is_some())
            .map(|(i, g)| (self.last.iter().filter(|o| *o == g).count(), i, g.clone())).max_by_key(|(n, i, _)| (*n, *i));
        if let Some((n, _, g)) = best { if n >= if self.gain.is_none() { 2 } else { 4 } { self.gain = g; } }
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test] fn gains() {
        for s in ["+34.2Sx Qi", "+3A.2Sx Qi", "+34.2SX\u{2022}Qiv", "+34 2Sx-Qiv", "+34.2SXlOi", "+44.4SXAQi", "-i 2Sx.Qi", "+120K Physique", "+104.6Sx \u{2022}Physique", "+ 10416Sx 'Physique", "+125 5SX Rhysique", "+1.5Oc Physique", "+22.6Sx", "1.2T Qi", "+01.2T Qi", "+01.2r Qi", "+23.81' Qi"] { assert!(is_gain(s), "{s}"); }
        for s in ["Drops +", "True Immortal 100%", "Returns in 15:25", "Summon now 149", "+1 Jade", "+2 Spirit Stone", "+1 Token", "+3 Demon Core", "Loose Immortal", "Project Soul", "231.3Oc/231.3Oc", "+1 Beast Core", "+25% Physique", "2x Physique", "a ay: x2 Physique", "Server 2x Physique", "1.5x Physique gain for everyone in this", "9.1 x Physique gain", "+25% Qi, +50% Physique, +15% Drop Luck", "+251, Qi. +50%, Physique. +1 l)rop IIICk..", "Physique x250M", "Qi Gain 100K", ""] { assert!(!is_gain(s), "{s}"); }
    }
    #[test] fn kinds() { for (s, k) in [("+138SX Phvsiquc", Some("Physique")), ("+34.2SX\u{fffd}Qiv", Some("Qi")), ("+188Sx", None), ("+ 135SX l'hssi(", Some("Physique"))] { assert_eq!(kind(s), k, "{s}"); } }
    #[test] fn exact_numbers() {
        for (s, want) in [("6) +34.2Sx Qi t", Some("+34.2Sx Qi")), ("+5.5TQi", Some("+5.5T Qi")), ("S +5.5T Qi", Some("+5.5T Qi")), ("+1.48SX Phvsiquc.", Some("+1.48Sx Physique")), ("+ 138Sx Physique", Some("+138Sx Physique")), ("+91.9SX Phy*que", Some("+91.9Sx Physique")), ("+551 9SX Physiqtr", Some("+551.9Sx Physique")), ("+92SxPhysique", Some("+92Sx Physique")), ("+92SX 'Physique", Some("+92Sx Physique")), ("+3A.2Sx Qi", None), ("+ 10416Sx 'Physique", None), ("+188,Sx", None),
            ("+41.2T Qi", Some("+41.2T Qi")), ("+01.2T Qi", None), ("+0.2T Qi", None), ("1.2T Qi", None), (".2T Qi", None), ("+.2T Qi", None), ("+ 1.2T Qi", None), ("01.2TQi", None), ("+92 T Physiqr", Some("+92T Physique")), ("+100.5T Qi", Some("+100.5T Qi")), ("+ 137.8Sx Physique", Some("+137.8Sx Physique")), ("+41.2TQl", Some("+41.2T Qi")), ("+13.7TQ1", Some("+13.7T Qi"))] { assert_eq!(exact(s, None).as_deref(), want, "{s}"); }
        for s in ["+1B.3T_Qi", "+1 B FT Qi", "+1B.\"TQi", "6 +1t3.7TQi", "+18 1.Sx"] { assert_eq!(exact(s, Some("Qi")), None, "{s}"); }
        assert_eq!(exact("+188,Sx", Some("Physique")).as_deref(), Some("+188Sx Physique"));
        assert_eq!(number(&row("+184S.x")).as_deref(), Some("+184Sx")); assert_eq!(number("+ 1 84Sx"), None);
    }
    #[test] fn kicked() {
        for s in ["Disconnected Lost connection to the game server, please reconnect (Error Code: 277) Leave Reconnect", "DISCONNECTED Leave Reconnect"] { assert!(is_kicked(s), "{s}"); }
        for s in ["Bob: i got disconnected", "disconnected, disconnected", "error code?", ""] { assert!(!is_kicked(s), "{s}"); }
    }
    #[test] fn steady() {
        let mut s = Steady::default(); s.add("+9ZSx Physiqtr"); assert_eq!((s.gain.as_deref(), s.kind), (None, Some("Physique")));
        for l in ["+5.5TQi", "+5.5TQi", "+5.5To", "+53TQi"] { s.add(l); } assert_eq!(s.gain.as_deref(), Some("+5.5T Qi"));
        for _ in 0..4 { s.add("+6TQi"); } assert_eq!(s.gain.as_deref(), Some("+6T Qi"));
        s.add("+92SX Physique"); assert_eq!((s.gain.as_deref(), s.kind), (Some("+6T Qi"), Some("Qi"))); s.add("+92SX Physique"); assert_eq!((s.gain.as_deref(), s.kind), (Some("+92Sx Physique"), Some("Physique")));
    }
    /// Each letter is one look: r right, w wrong, z not clear, others are gains that still grow.
    fn shown(looks: &str) -> String {
        let mut s = Steady::default();
        looks.chars().map(|c| { s.add(&match c { 'r' => "+41.2T Qi".into(), 'w' => "+112 T Qi".into(), 'z' => "+01.2T Qi".into(), _ => format!("+{}.8T Qi", c as u32 - 'a' as u32 + 20) });
            match s.gain.as_deref() { None => '-', Some("+41.2T Qi") => 'r', Some("+112T Qi") => 'W', _ => '?' } }).collect()
    }
    #[test] fn steady_looks() {
        for (l, w) in [("rrwrzrwr", "-rrrrrrr".to_string()), ("wrr", "--r".into()), ("rrzzzzwzzzzzzzzwzzzz", format!("-{}", "r".repeat(19))), ("rrrzzzzzzzzwwzzzwz", format!("-{}", "r".repeat(17))), ("wwrrrr", "-WWWWr".into()), ("wzzzzzzzzw", "-".repeat(10)), ("abcrr", "----r".into()), ("rrarbrcr", "-rrrrrrr".into())] { assert_eq!(shown(l), w, "{l}"); }
        assert!(!shown("rrrwwrwr").contains('W'));
    }
}
