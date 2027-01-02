//! The messages for Discord. Nothing here ever says the link.
use crate::picture::Picture;
use crate::rules::Alert;
use fancy_regex::Regex;
use std::sync::LazyLock;

static LINK: LazyLock<Regex> = LazyLock::new(|| Regex::new(r"\Ahttps://(?:(?:ptb\.|canary\.)?discord\.com|discordapp\.com)/api/(?:v[0-9]+/)?webhooks/[0-9]+/[A-Za-z0-9_-]+\z").expect("a fixed pattern"));
pub fn is_link(s: &str) -> bool { s.len() < 300 && LINK.is_match(s).unwrap_or(false) }

pub fn quote(s: &str) -> String {
    let mut o = String::from("\"");
    for c in s.chars() { match c { '\\' => o += "\\\\", '"' => o += "\\\"", '\n' => o += "\\n", c if (c as u32) < 32 => o += &format!("\\u{:04x}", c as u32), c => o.push(c) } }
    o + "\""
}
/// `ping`: a Discord user ID, or empty for no ping.
pub fn body(title: &str, text: &str, color: u32, ping: &str) -> String {
    let (who, users) = if ping.is_empty() { (String::new(), String::new()) } else { (format!("\"content\":\"<@{ping}>\","), format!(",\"users\":[\"{ping}\"]")) };
    format!("{{\"username\":\"Dao Protector\",{who}\"allowed_mentions\":{{\"parse\":[]{users}}},\"embeds\":[{{\"title\":{},\"description\":{},\"color\":{color}}}]}}", quote(title), quote(text))
}
/// The same message with the picture "game.jpg" in it. `foot`: a small line below.
pub fn with_picture(body: &str, foot: Option<&str>) -> String {
    let foot = foot.map(|f| format!(",\"footer\":{{\"text\":{}}}", quote(f))).unwrap_or_default();
    format!("{},\"image\":{{\"url\":\"attachment://game.jpg\"}}{foot}}}]}}", &body[..body.len() - 3])
}

/// A picture of the game for Discord: small enough to send fast.
#[derive(Clone)] pub struct Shot { pub jpeg: Vec<u8>, pub foot: Option<String> }
pub fn shot_size(w: i32, h: i32) -> (i32, i32) { let fit = (1280.0 / w as f64).min(1.0); (((w as f64 * fit) as i32).max(1), ((h as f64 * fit) as i32).max(1)) }
impl Shot {
    pub fn of(game: &Picture, foot: Option<String>) -> Option<Shot> {
        let (w, h) = shot_size(game.w, game.h); let p = game.resized(w, h); let mut jpeg = vec![];
        jpeg_encoder::Encoder::new(&mut jpeg, 82).encode(&p.data, w as u16, h as u16, jpeg_encoder::ColorType::Bgra).ok()?;
        Some(Shot { jpeg, foot })
    }
}
/// The message and its picture in one piece, the way a web form sends a file.
pub fn form(body: &str, shot: &Shot, mark: &str) -> Vec<u8> {
    let mut m = format!("--{mark}\r\nContent-Disposition: form-data; name=\"payload_json\"\r\nContent-Type: application/json\r\n\r\n{}\r\n--{mark}\r\nContent-Disposition: form-data; name=\"files[0]\"; filename=\"game.jpg\"\r\nContent-Type: image/jpeg\r\n\r\n", with_picture(body, shot.foot.as_deref())).into_bytes();
    m.extend_from_slice(&shot.jpeg); m.extend_from_slice(format!("\r\n--{mark}--\r\n").as_bytes()); m
}
/// What went wrong with an alert, in plain words. None: it arrived. Code 0: nobody answered.
pub fn trouble(code: u32) -> Option<String> {
    match code { 200..=299 => None, 0 => Some("Discord cannot be reached. Check your internet.".into()), 401 | 404 => Some("Discord does not know this webhook link.".into()), _ => Some(format!("Discord refused the message ({code}).")) }
}
/// When Discord does not want the picture, the alert itself must still arrive.
pub fn without_picture(code: u32) -> bool { matches!(code, 400 | 403 | 413 | 415) }

/// The text of an alert. `last`: the last gain and its time of day, `seconds`: how long there was none.
pub fn alert(alert: Alert, disconnected: bool, last: Option<(&str, &str)>, seconds: i64, ping: &str) -> String {
    let about = last.map(|(g, at)| format!("\n\n**Last gain:** {g} at {at}")).unwrap_or_default();
    let what = |todo: &str| format!("{about}{}**What to do:** {todo}", if about.is_empty() { "\n\n" } else { "\n" });
    let kind = match last { Some((g, _)) if g.ends_with(" Qi") => "Qi", Some((g, _)) if g.ends_with(" Physique") => "Physique", _ => "Qi or Physique" };
    match alert {
        Alert::Back => body("✅ Cultivating Again", &format!("Your {kind} is going up again. You do not need to do anything."), 0x3BA55D, ""),
        Alert::Closed => body("❌ Roblox Is Closed", &format!("The game is not open, so you are not cultivating.{}", what("Open the game and start cultivating again.")), 0xED4245, ping),
        Alert::Minimized => body("🙈 I Cannot See the Game", &format!("Roblox is minimized, so I cannot check your gains.{}", what("Open its window again. Other windows may cover it.")), 0xFAA61A, ping),
        _ if disconnected => body("🔌 Roblox Disconnected", &format!("The game lost its connection, so you are not cultivating.{}", what("Join the game again.")), 0xED4245, ping),
        _ => body("⚠️ You Stopped Cultivating", &format!("I saw no Qi or Physique gain for {seconds} seconds.{}", what("Look at the game and start cultivating again.")), 0xED4245, ping),
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test] fn links() {
        assert!(is_link("https://discord.com/api/webhooks/123/ab_c-D")); for s in ["https://discord.com.evil.test/api/webhooks/123/abc", "https://discord.com/channels/1/2", "https://discord.com/api/webhooks/123/abc\n", ""] { assert!(!is_link(s), "{s:?}"); }
    }
    #[test] fn messages() {
        assert_eq!(body("a", "b", 1, ""), r#"{"username":"Dao Protector","allowed_mentions":{"parse":[]},"embeds":[{"title":"a","description":"b","color":1}]}"#);
        assert_eq!(body("a", "b", 1, "42"), r#"{"username":"Dao Protector","content":"<@42>","allowed_mentions":{"parse":[],"users":["42"]},"embeds":[{"title":"a","description":"b","color":1}]}"#);
        assert_eq!(with_picture(&body("a", "b", 1, ""), Some("c")), r#"{"username":"Dao Protector","allowed_mentions":{"parse":[]},"embeds":[{"title":"a","description":"b","color":1,"image":{"url":"attachment://game.jpg"},"footer":{"text":"c"}}]}"#);
        assert!(alert(Alert::Stopped, false, Some(("+5.5T Qi", "3:04:05 PM")), 60, "").contains(r"for 60 seconds.\n\n**Last gain:** +5.5T Qi at 3:04:05 PM\n**What to do:** Look")); assert!(alert(Alert::Back, false, Some(("+5.5T Qi", "x")), 60, "42").contains("Your Qi is going up") && !alert(Alert::Back, false, None, 60, "42").contains("42"));
    }
    #[test] fn pictures() {
        assert_eq!(shot_size(1920, 1040), (1280, 693)); assert_eq!(shot_size(800, 600), (800, 600)); let s = Shot::of(&Picture::new(1920, 1040, [1, 2, 3]), None).unwrap(); assert_eq!(&s.jpeg[..2], [0xFF, 0xD8]);
        let f = form(&body("a", "b", 1, ""), &s, "M"); assert!(f.starts_with(b"--M\r\n") && f.ends_with(b"\r\n--M--\r\n"));
    }
}
