//! The list of the boosts, the rewards and the ways through the menus, with pictures of the real game and Tesseract in place of the reader of Windows. Skipped with a note when something is missing.
use super::{pretend::*, *};

fn time(b: &Boost) -> String { if b.paused { "Paused".into() } else if b.ready { "READY".into() } else { b.left.map_or("?".into(), |t| format!("{}:{:02}:{:02}", t / HOUR, t / MINUTE % 60, t / SECOND % 60)) } }
fn say(list: &[Boost]) -> String { list.iter().map(|b| format!("{} = {}", b.name, time(b))).collect::<Vec<_>>().join(" | ") }
fn reader() -> Reader { Reader { real: true } }
/// The rows of a picture that shows only the list, as the user cut it.
fn rows(p: &Picture, scale: f64) -> Vec<Boost> { boosts::rows(&mut reader(), p, p.bounds(), 50.0 * scale).0.unwrap_or_default() }
const TOP: &str = "Mandate of Heaven = 54:00:00 | Admin Abuse: 2.5x Awakening Luck = 11:39:56 | Admin Abuse: 2.5x Drops = 11:39:56 | Admin Abuse: 2.5x Gains = 11:39:56 | Admin Abuse: 2.5x Drop Luck = 11:39:56";
const MIDDLE: &str = "Admin Abuse: 2.5x Drop Luck = 11:39:04 | Heaven-Defying Pill = READY | Refined Qi Pill = 2:34:10 | Refined Body Pill = Paused"; const BOTTOM: &str = "Server 2x Physique = 0:29:46 | Server 2x Qi = 0:29:53";
#[test] fn the_list_of_boosts() {
    if !real(&["boosts"]) { return; } let mut screens = vec![];
    for (name, want) in [("top", TOP), ("middle", MIDDLE), ("bottom", BOTTOM)] { let b = load(&format!("test/boosts/{name}.png")); for scale in [1.0, 0.8, 1.25, 1.5, 2.0] { let got = rows(&sized(&b, scale), scale); assert_eq!(say(&got), want, "{name} x{scale}"); if scale == 1.0 { screens.push(got); } } }
    let all = Boosts::join(&screens); assert_eq!(say(&all), format!("{} | {} | {BOTTOM}", TOP.replace("Drop Luck = 11:39:56", "Drop Luck = 11:39:04"), &MIDDLE[MIDDLE.find("Heaven-").unwrap()..])); assert_eq!((all[6].about.as_str(), all[7].about.as_str()), ("7.75x Qi gain", "10x Physique gain"));
    let icon = load("test/boosts/icon.png"); assert!(rows(&icon, 1.0).is_empty()); for p in [icon, Picture::new(400, 300, [0; 3]), Picture::new(60, 60, [0; 3])] { assert!(Boosts::read(&mut reader(), &p).0.is_none()); }
    // The list scrolls, so its edge cuts through rows. A row counts whole or not at all: never half a digit.
    let b = load("test/boosts/middle.png"); let all: Vec<&str> = MIDDLE.split(" | ").collect(); let part = |from: usize, to: usize| all[from..to].join(" | ");
    // The name of the first row begins at 36, that of the second one at 102. The time of the third row ends at 195, that of the fourth one at 261.
    for top in (20..100).step_by(3) { let got = say(&rows(&b.cut(Rect::new(0, top, b.w, b.h)), 1.0)); assert!(top < 36 && got == MIDDLE || top >= 30 && got == part(1, 4), "cut at the top at {top} ({got})"); }
    for end in (190..b.h).step_by(3) { let got = say(&rows(&b.cut(Rect::new(0, 0, b.w, end)), 1.0)); assert!(end < 206 && got == part(0, 2) || (196..272).contains(&end) && got == part(0, 3) || end >= 262 && got == MIDDLE, "cut at the bottom at {end} ({got})"); }
}
fn bare(s: &str) -> String { swap(re!(r"\b[0-9.]+x "), s, "") }
fn clock(s: &str) -> String { if let Some(d) = caps(re!(r"\A([0-9]+)d ([0-9]+)h\z"), s) { return format!("{}:00:00", d[1].parse::<i64>().unwrap() * 24 + d[2].parse::<i64>().unwrap()); } if s.matches(':').count() == 1 { let (m, sec) = s.split_once(':').unwrap(); return format!("0:{m:0>2}:{sec}"); } s.trim_start_matches("0").to_string() }
/// A line of truth.txt: "file|name=time|name=time", with ~ before a row that is half faded and may be left out, or "file|null" when the list is not open. Pictures named "_" and a number at the end show only the list, in so many percent of the usual size.
fn truth(folder: &str) -> Vec<(String, Vec<(bool, String, String)>)> { std::fs::read_to_string(format!("test/boosts/{folder}/truth.txt")).unwrap().trim_start_matches('\u{feff}').lines().map(|l| { let mut p = l.split('|'); (p.next().unwrap().to_string(), p.filter(|o| *o != "null").map(|o| { let (n, t) = o.trim_start_matches('~').split_once('=').unwrap(); (o.starts_with('~'), n.to_string(), clock(t)) }).collect()) }).collect() }
#[test] fn panels() {
    if !real(&["boosts"]) { return; }
    for (folder, scale) in [("panel", 1.0), ("panel", 0.8), ("panel", 1.25), ("drawn", 1.0)] {
        let (mut all, mut unread, mut faded) = (0, 0, 0);
        for (file, want) in truth(folder) {
            let b = sized(&load(&format!("test/boosts/{folder}/{file}")), scale); let got = match file.trim_end_matches(".png").rsplit_once('_') { Some((_, n)) => Some(rows(&b, scale * n.parse::<f64>().unwrap() / 100.0)), None => Boosts::read(&mut reader(), &b).0 }; let Some(got) = got else { assert!(want.is_empty(), "{file} x{scale}: not read"); continue; }; let mut at = 0;
            for (may, name, t) in &want { if *may && got.get(at).is_none_or(|g| bare(&g.name) != bare(name)) { faded += 1; continue; } let g = got.get(at).unwrap_or_else(|| panic!("{file} x{scale}: no row {name}")); assert_eq!(&g.name, name, "{file} x{scale}"); all += 1; if time(g) == "?" { unread += 1; } else { assert_eq!(&time(g), t, "{file} x{scale}: {name}"); } at += 1; } assert_eq!(at, got.len(), "{file} x{scale}: too many rows: {}", say(&got));
        }
        println!("{folder} x{scale}: {all} rows, {unread} times not read, {faded} faded ones left out"); assert!(unread * 50 <= all);
    }
    // In a small window, 676 high, a time or a row may be missing, but nothing that is shown is wrong. In a tiny one there is no list at all.
    let (mut seen, mut all) = (0, 0); for (file, want) in truth("panel") { let b = load(&format!("test/boosts/panel/{file}")); all += want.len(); for g in Boosts::read(&mut reader(), &sized(&b, 0.65)).0.unwrap_or_default() { assert!(want.iter().any(|w| bare(&w.1) == bare(&g.name) && (w.2 == time(&g) || time(&g) == "?")), "{file} small: {} {}", g.name, time(&g)); seen += 1; } assert!(Boosts::read(&mut reader(), &sized(&b, 0.5)).0.is_none(), "{file} in a tiny window"); }
    println!("small: {seen} of {all} rows"); assert!(seen > all * 9 / 10);
}

// ---- The rewards ----

fn say_page(p: &Option<(reward_trip::RewardPage, trip::Fit)>) -> String {
    let Some((p, _)) = p else { return "closed".into(); }; let t = |t: Option<Span>| t.map_or("?".into(), |t| format!("{:02}:{:02}", t / HOUR, t / MINUTE % 60)); if p.daily { return format!("daily{}{}", if p.claim.is_some() { format!(" claim {}", p.day) } else { String::new() }, if p.claimed { format!(" claimed {}", p.day) } else { String::new() }); } if !p.playtime { return "?".into(); }
    format!("playtime {} {}{}", t(p.played), t(p.resets), p.rows.as_ref().map_or(" ?".into(), |r| r.iter().map(|r| format!(", {} {}", reward_trip::NAMES[r.number], if r.claim.is_some() { "claim" } else if r.stamped { "stamped" } else if r.button { "button" } else { "nothing" })).collect::<String>()))
}
/// A spark covers a word in some of them: "*". Such a button may be seen without its word, and then it is not pressed.
const WINDOWS: [(&str, &str); 26] = [("journey-now", "closed"), ("first", "daily claim 1"), ("daily-ready", "daily claim 1"), ("daily-claimed", "daily claimed 1"), ("daily-claimed2", "daily claimed 1"), ("play1", "04:03 19:56, 5 min claim, 10 min claim, 15 min claim, 30 min *, 45 min *"), ("claim1", "04:03 19:56, 5 min claim, 10 min claim, 15 min claim, 30 min *, 45 min claim"), ("claim2", "04:03 19:56, 5 min stamped, 10 min claim, 15 min claim, 30 min *, 45 min claim"), ("claim3", "04:03 19:56, 5 min stamped, 10 min claim, 15 min claim, 30 min claim, 45 min claim"),
    ("scroll1", "04:03 19:56, 15 min claim, 30 min claim, 45 min claim, 1 hour *, 90 min claim"), ("scroll2", "04:03 19:56, 45 min claim, 1 hour claim, 90 min claim, 2 hours claim, 3 hours claim"), ("scroll3", "04:03 19:56, 30 min claim, 45 min claim, 1 hour claim, 90 min claim, 2 hours claim"), ("live/001-before", "closed"), ("live/002-before", "closed"), ("live/003-before", "closed"), ("live/004-before", "04:30 19:29, 5 min stamped, 10 min claim, 15 min claim, 30 min claim, 45 min claim"), ("live/005-before", "daily claimed 1"), ("live/006-before", "04:30 19:28, 5 min stamped, 10 min claim, 15 min claim, 30 min claim, 45 min claim"),
    ("live/007-before", "04:30 19:28, 5 min stamped, 10 min stamped, 15 min claim, 30 min claim, 45 min claim"), ("live/008-before", "04:30 19:28, 5 min stamped, 10 min stamped, 15 min stamped, 30 min claim, 45 min claim"), ("live/009-before", "04:30 19:28, 5 min stamped, 10 min stamped, 15 min stamped, 30 min stamped, 45 min *"), ("live/010-before", "04:31 19:28, 15 min stamped, 30 min stamped, 45 min stamped, 1 hour claim, 90 min claim"), ("live/011-before", "04:31 19:28, 15 min stamped, 30 min stamped, 45 min stamped, 1 hour stamped, 90 min claim"), ("live/012-before", "04:31 19:28, 45 min stamped, 1 hour stamped, 90 min stamped, 2 hours *, 3 hours claim"), ("live/013-before", "04:31 19:28, 30 min stamped, 45 min stamped, 1 hour stamped, 90 min stamped, 2 hours claim"), ("live/014-end", "closed")];
#[test] fn reward_windows() {
    if !real(&["rewards", "menu"]) { return; }
    for size in [1.0, 1.25, 0.8] { for (name, want) in WINDOWS {
        let b = sized(&load(&format!("test/rewards/{name}.jpg")), size); let (mut full, mut wrong) = (0, String::new());
        for look in 0..3 {
            let got = reward_trip::read(&mut reader(), b.clone(), look); let text = say_page(&got); let text = text.strip_prefix("playtime ").unwrap_or(&text); let (a, c): (Vec<&str>, Vec<&str>) = (text.split(", ").collect(), want.split(", ").collect());
            if a.len() == c.len() && a.iter().zip(&c).all(|(a, c)| a == c || c.strip_suffix('*').is_some_and(|c| *a == format!("{c}claim") || *a == format!("{c}button"))) { full += 1; } else { wrong += &format!("\n     {look}: {text}"); } let Some((p, f)) = got else { continue; };
            // The places of Tesseract are a little rougher than those of Windows, where the limit was 6. So here it is the size of the button.
            // A look may miss something, because the visit looks again. None may say something wrong.
            assert!(((f.x + f.one * 1276.0) / b.w as f64 * 1920.0 - 1276.0).abs() < 13.0 && ((f.y + f.one * 235.0) / b.h as f64 * 1040.0 - 235.0).abs() < 13.0, "the X in {name} x{size}: {f:?}"); let mine: Vec<&str> = want.split(", ").collect();
            for r in p.rows.iter().flatten() { if let Some(at) = r.claim { assert!((at.0 * 1920.0 - 1177.0).abs() < 6.0); let n = reward_trip::NAMES[r.number]; assert!(mine.contains(&format!("{n} claim").as_str()) || mine.contains(&format!("{n} *").as_str()), "{name} x{size}: {n}"); } } assert!(p.claim.is_none() || want == "daily claim 1", "{name}");
        }
        assert!(full > 0, "{name} x{size} is read{wrong}"); if full < 3 { println!("not whole: {name} x{size}, {full} of 3{wrong}"); }
    } }
    for f in files("test/menu").into_iter().filter(|f| f.ends_with(".jpg")) { assert!(reward_trip::read(&mut reader(), load(&f), 0).is_none(), "no window of rewards in {f}"); }
}

// ---- The ways ----

const TOUR: &str = "list play journey character profile play"; const THERE: &str = "journey character bag misc bag alchemy bag pouch book pills play";
fn names(t: &Tour) -> String { t.boosts.as_ref().map_or("none".into(), |b| b.iter().map(|b| format!("{}{}", b.name, if b.paused { " paused" } else { "" })).collect::<Vec<_>>().join(", ")) }
#[test] fn real_tours() {
    if !real(&["menu"]) { return; }
    for size in [1.0, 0.65, 0.8, 1.3] { let mut m = Menus::new(size, true); let t = m.go().unwrap(); assert_eq!(m.way(), TOUR, "{size}"); assert_eq!(m.lost(), 0); println!("{size}, whole {}: {}", t.whole, names(&t)); assert!(t.boosts.as_ref().is_some_and(|b| b.len() >= 9), "{size}: {}", names(&t)); let s = t.stats.unwrap(); assert!((s.w as f64 - 650.0 * size).abs() < 20.0 && s.h as f64 > 850.0 * size); }
    let mut m = Menus::new(1.0, true); m.no_more = true; let t = m.go().unwrap(); assert!(t.boosts.is_none() && t.stats.is_some()); assert_eq!(m.way(), "journey character profile play"); let black = Picture::new(1920, 1040, [0; 3]); assert!(trip::dots(&black).is_none() && trip::more(&black).is_none());
}
/// The list when something covers its title, and the picture that a user sent: too pale to read all of it, but the list is closed again.
#[test] fn covered_lists() {
    if !real(&["menu"]) { return; }
    for size in [1.0, 0.8, 1.3] { let mut m = Menus::new(size, true); m.bar = true; let t = m.go().unwrap(); assert_eq!(m.way(), TOUR, "bar at {size}"); println!("bar {size}, whole {}: {}", t.whole, names(&t)); 
assert!(t.whole); assert_eq!(names(&t), names(&Menus::new(size, true).go().unwrap()), "{size}"); }
    for size in [1.0, 1.5] { let mut m = Menus::new(size, true); m.sent = true; m.go(); assert_eq!(m.way(), TOUR, "sent at {size}"); } let mut m = Menus::new(1.0, true); m.blank = true; let t = m.go().unwrap(); assert!(t.boosts.is_none()); assert_eq!(m.way(), TOUR);
}
#[test] fn real_leftovers() {
    if !real(&["menu"]) { return; }
    for (at, bar, sent) in [("list", false, false), ("journey", false, false), ("character", false, false), ("profile", false, false), ("play", false, false), ("list", true, false), ("list", false, true)] { let mut m = Menus::at(at, true); m.bar = bar; m.sent = sent; assert!(m.tidy(), "{at}"); assert_eq!(m.at, "play", "{at}"); assert!(m.presses <= 3, "{at}"); }
    for at in ["bag", "bag misc", "pouch", "book", "pills", "garden", "runs", "ask", "ask body", "cauldron"] { let p = Pouch::new(1.0, true).with(|g| g.at = at.into()); assert!(p.tidy(), "{at}: {}", p.way()); assert_eq!(p.g().at, "play", "{at}"); assert_eq!(p.g().asked, 0, "{at}"); }
}

/// The boosts are read from the list, and the pills there are paused and resumed.
#[test] fn real_boosts_and_pills() {
    if !real(&["menu"]) { return; } type W = crate::contract::PillWishes; let heaven = W { boosts: true, server: false, blessing: false, territory: false, ..Default::default() }; let server = W { boosts: true, mandate: false, blessing: false, territory: false, ..Default::default() };
    let three = |qi: bool, body: bool, luck: bool| Pouch::new(1.0, true).add("Qi", 10.0, 37.5, 3).add("Qi", 7.75, 45.0, 3).with(|g| { g.three = true; g.qi = runs(7.75, 225.0, !qi); g.physique = runs(10.0, 225.0, !body); g.fortune.paused = !luck; });
    let go = |p: &Pouch, w: W, glance: bool| { let mut plan = PillPlan::with(w); plan.glance = glance; let v = p.go("Qi", &mut plan).expect("nobody came back"); let g = p.g(); let on = |r: Running| if r.paused { '-' } else { '+' }; (format!("{}{}{} {} {}/{}{}{}{}", on(g.qi), on(g.physique), on(g.fortune), g.at, g.took, v.missing.join(","), if v.held { " held" } else { "" }, if v.glanced { " glance" } else { "" }, v.fortune.map_or("".into(), |f| format!(" fortune {f}"))), v) };
    let p = three(true, false, false); let (s, v) = go(&p, heaven, true); assert_eq!((s.as_str(), p.way().as_str(), v.look), ("+-- play / glance", "three play", 30 * MINUTE)); assert_eq!(go(&three(true, false, false), server, true).0, "--- play /Server 2x Qi held"); let p = three(false, false, false); assert_eq!(go(&p, server, false).0, "--- play /Server 2x Qi"); assert_eq!(p.way(), "three play");
    let p = three(false, false, false).with(|g| g.qi.left = 170 * MINUTE); assert_eq!(go(&p, heaven, false).0, "+-- play Q7.8 Q10.0/"); assert_eq!(go(&three(false, true, false), heaven, false).0, "+-- play Q10.0/"); assert!(go(&three(true, false, false).with(|g| g.blind = 2), server, false).0.starts_with("--- play")); for n in 1..4 { let p = three(true, false, false).with(|g| g.stop = n); assert!(p.go("Qi", &mut PillPlan::with(server)).is_none()); assert!(p.g().presses <= n + 1); }
    let luck = W { fortune: true, ..Default::default() }; assert_eq!(go(&three(true, false, true), luck, false).0, "+-- play Q10.0/ fortune false"); assert_eq!(go(&three(true, false, false), luck, false).0, "+-- play Q10.0/"); assert_eq!(go(&three(true, false, false), W { fortune: true, ..server }, false).0, "--+ play /Server 2x Qi held fortune true");
    let p = Pouch::new(1.0, true).with(|g| { g.three = true; g.qi.paused = true; g.physique.paused = true; }); assert_eq!(go(&p, luck, false).0, "--+ play / fortune true"); let p = Pouch::new(1.0, true).with(|g| g.qi = runs(7.75, 200.0, false)); assert!(go(&p, luck, false).0.ends_with("play /"));
}
/// When the refined pill is over, the page says "Physique x3.00 3999:07 paused". That is the Fortune Pill, and a new round begins. Only the list tells what else runs.
#[test] fn behind_the_fortune_pill() {
    if !real(&["menu"]) { return; } type W = crate::contract::PillWishes; let (w, lower) = (W::default(), W { lower: true, ..Default::default() }); let mine = || Pouch::new(1.0, true).add("Physique", 10.0, 31.5, 2).add("Physique", 9.1, 45.0, 4).add("Physique", 9.1, 37.5, 4).add("Physique", 9.1, 30.0, 6).add("Qi", 9.1, 30.0, 36);
    let lucky = |p: Pouch, minutes: f64, paused: bool| p.with(|g| { g.lucky = true; g.three = true; g.qi = runs(7.75, 220.0, true); g.fortune = runs(3.0, minutes, paused); }); let go = |p: &Pouch, w: W| { let v = p.go("Physique", &mut PillPlan::with(w)).expect("nobody came back"); (p.g().took.clone(), v) }; let looks = |p: &Pouch| p.way().split(' ').filter(|w| *w == "three").count();
    let (round, was) = go(&mine(), w); assert!(round.starts_with("P9.1 P9.1"), "{round}"); for (minutes, paused) in [(3999.0, true), (3999.0, false), (130.0, true)] { let p = lucky(mine(), minutes, paused); let (t, v) = go(&p, w); assert_eq!((&t, v.now, v.refused), (&round, was.now, false)); assert_eq!(looks(&p), 1); let g = p.g(); assert_eq!((g.at.as_str(), g.fortune.paused), ("play", paused)); }
    let p = lucky(Pouch::new(1.0, true).add("Qi", 9.1, 30.0, 3), 3999.0, true); let (_, v) = go(&p, w); assert!(v.now.unwrap().times == 0.0 && v.wait.is_none() && !v.refused); let (t, v) = go(&lucky(mine(), 3999.0, true).with(|g| g.deaf = true), w); assert!(v.refused && t.is_empty()); let p = lucky(mine(), 3999.0, false).with(|g| { g.qi = Running::default(); g.physique = runs(10.0, 200.0, false); }); let (_, v) = go(&p, w); assert!(v.rested.is_none() && looks(&p) == 0);
    // The weak refined pill of 2.35x does not show on the page then. The number of pills tells that it was taken, and the list how long it lasts.
    let low = || mine().grade("Physique", 2.35, 10.0, 3, "Heaven").grade("Physique", 2.0, 10.0, 1, "Earth"); let all = go(&low(), lower).0; assert_eq!(all.split(' ').count(), go(&low(), lower).1.took()); assert!(all.starts_with("P2.0 P2.4 P2.4 P2.4 P9.1") || all.starts_with("P2.0 P2.3 P2.3 P2.3 P9.1"), "{all}"); let p = lucky(low(), 3999.0, true); let (t, v) = go(&p, lower); assert_eq!((&t, v.refused, looks(&p)), (&all, false, 1)); let (t, v) = go(&lucky(low(), 3999.0, true).with(|g| g.deaf = true), lower); assert!(v.refused && t.is_empty());
    let same = || mine().grade("Physique", 3.0, 12.5, 2, "Sovereign"); let equal = go(&same(), lower).0; assert!(equal.starts_with("P3.0 P3.0 P9.1"), "{equal}"); for minutes in [3999.0, 130.0] { let (t, v) = go(&lucky(same(), minutes, true), lower); assert_eq!((&t, v.refused), (&equal, false)); }
    let on = |p: Pouch| p.with(|g| g.physique = runs(2.35, 7.5, false)); let p = on(low()).with(|g| g.three = true); let (more, was) = go(&p, lower); let (t, v) = go(&on(lucky(low(), 3999.0, true)), lower); assert_eq!((&t, v.now), (&more, was.now));
    let p = on(lucky(low(), 3999.0, true)).with(|g| g.physique.paused = true); let mut plan = PillPlan::with(lower); let v = p.go("Physique", &mut plan).unwrap(); assert!(p.g().took.is_empty() && !v.refused && !p.g().physique.paused && v.wait.is_some_and(|w| w <= MINUTE)); p.go("Physique", &mut plan); assert_eq!(p.g().took, more);
    // An unknown grade does not make it a round with weak ones.
    let p = Pouch::new(1.0, true).add("Physique", 9.1, 30.0, 36).grade("Physique", 3.85, 15.0, 1, "?").with(|g| { g.three = true; g.lucky = true; g.fortune = runs(2.0, 60.0, true); g.physique = runs(2.35, 10.0, false); }); assert_eq!(go(&p, lower).0, "P9.1 P9.1 P9.1 P9.1 P9.1 P9.1 P9.1");
}
/// The way to the pills in windows of other sizes. Above 1 Tesseract overlooks words of the menu, so those sizes are not tried here.
#[test] fn real_pouches() {
    if !real(&["menu"]) { return; }
    for size in [1.0, 0.65, 0.8] { let p = Pouch::new(size, true).add("Qi", 9.1, 37.5, 4).add("Qi", 7.75, 45.0, 1).with(|g| { g.qi = runs(7.75, 120.0, true); g.physique = runs(10.0, 17.0, false); }); let v = p.go("Qi", &mut PillPlan::default()); let g = p.g(); assert_eq!(g.way.join(" "), format!("{THERE} paused ask runs body play"), "{size}"); assert!(v.is_some_and(|v| !v.now.unwrap().paused && !v.refused) && g.took.starts_with("Q7.8 Q9.1") && !g.qi.paused && g.physique.paused, "{size}"); }
    for cauldron in [false, true] { let p = Pouch::new(1.0, true).with(|g| g.cauldron = cauldron); assert!(p.weed(Some(GardenPage { growing: 10, ready: 0, times: vec![HOUR] })).unwrap().page.is_some()); assert_eq!(p.g().at, "play"); }
}

/// A pretend game out of pictures that were taken at another UI Scale of the game. The windows grow and shrink around the middle, each up to its own limit, and the letters do not shrink as much.
struct Scaled { at: &'static str, page: i32, paused: bool, way: Vec<&'static str>, percent: i32, u: f64, over: At }
type Shared = std::rc::Rc<std::cell::RefCell<Scaled>>; struct Grip(Shared);
fn scaled(percent: i32, paused: bool) -> Shared { std::rc::Rc::new(std::cell::RefCell::new(Scaled { at: "play", page: 0, paused, way: vec![], percent, u: percent as f64 / 100.0, over: (0.0, 0.0) })) }
impl Scaled {
    /// The middle of the line with the violet icon.
    fn row(&self, b: &Picture) -> Option<i32> { let u = self.u; let rows: Vec<i32> = ((531.0 - 170.0 * u) as i32..(531.0 + 200.0 * u) as i32).filter(|y| ((960.0 - 198.0 * u) as i32..(960.0 - 172.0 * u) as i32).filter(|x| { let (r, g, c) = rgb(b, *x, *y); c > r + 8 && c > g + 30 }).count() as f64 > 8.0 * u).collect(); let first = *rows.first()?; let last = rows.iter().fold(first, |l, y| if y - l < 4 { *y } else { l }); Some((first + last) / 2) }
    fn picture(&self) -> Picture {
        // The profile could show private numbers, so its page is painted here.
        if self.at == "profile" { let m = Menus::at("profile", false).look().unwrap(); let part = Rect::new(638, 80, 652, 940); let k = self.u.min(1.068); let mut b = Picture::new(1920, 1040, [90, 80, 120]); b.put(&larger(&m, part, k), (960.0 - 322.0 * k) as i32, (531.0 - 451.0 * k) as i32); return b; }
        let list = self.at == "list"; let mut b = load(&format!("test/scale/{} {}.jpg", self.percent, if list { format!("list {}", self.page + 1) } else { self.at.into() }));
        // The pill for Qi runs now: its red word is black.
        if let (true, false, Some(row)) = (list, self.paused, self.row(&b)) { let u = self.u; for y in (row as f64 - 27.0 * u) as i32..(row as f64 + 27.0 * u) as i32 { for x in (960.0 - 160.0 * u) as i32..(960.0 + 215.0 * u) as i32 { let (r, g, c) = rgb(&b, x, y); let low = r.min(g).min(c) as u8; let i = 4 * (y * b.w + x) as usize; b.data[i..i + 3].fill(low); } } } b
    }
}
impl Hands for Grip {
    fn look(&mut self) -> Option<Picture> { Some(self.0.borrow().picture()) } fn rest(&mut self, _: u64) -> bool { true }
    fn press(&mut self, p: At) -> bool {
        let mut s = self.0.borrow_mut(); let (x, y, u) = (p.0 * 1920.0, p.1 * 1040.0, s.u); let n = |a: f64, b: f64, w: f64, h: f64, most: f64| { let k = u.min(most); ((x - 960.0) / k + 960.0 - a).abs() <= w && ((y - 531.0) / k + 531.0 - b).abs() <= h };
        let disc = match s.percent { 60 => (224.0, 1006.0, 16.0), 70 => (312.0, 1003.0, 19.0), 80 => (355.0, 998.0, 22.0), 90 => (393.0, 995.0, 25.0), 110 => (396.0, 983.0, 30.0), _ => (418.0, 979.0, 20.0f64) };
        let to = match s.at {
            "play" if (x - 230.0).abs() < 14.0 && (y - 57.0).abs() < 14.0 => "tabs", "play" if (x - disc.0).hypot(y - disc.1) < disc.2 => "list", "tabs" if n(764.0, 865.0, 40.0, 14.0, 9.0) => "menu", "menu" if n(961.0, 400.0, 50.0, 40.0, 9.0) => "bag", "menu" if n(802.0, 670.0, 60.0, 50.0, 9.0) => "profile", "menu" if n(960.0, 553.0, 20.0, 20.0, 9.0) => "play",
            "bag" if n(1243.0, 752.0, 80.0, 18.0, 1.058) => "pouch", "bag" if n(1425.0, 338.0, 13.0, 13.0, 1.058) => "play", "pouch" if n(803.0, 876.0, 120.0, 20.0, 1.045) => "book", "pouch" if n(1229.0, 191.0, 20.0, 20.0, 1.045) => "play", "book" if n(571.0, 308.0, 36.0, 12.0, 1.07) => "pills", "book" if n(772.0, 308.0, 36.0, 12.0, 1.07) => "garden", "book" | "pills" | "garden" if n(1487.0, 338.0, 13.0, 13.0, 1.07) => "play", "pills" if n(669.0, 461.0, 60.0, 14.0, 1.07) => "pills",
            "profile" if n(1193.0, 230.0, 13.0, 13.0, 1.068) => "play", "ask" if n(1055.0, 616.0, 45.0, 14.0, 9.0) => { s.paused = false; "list" } "list" if n(960.0, 777.0, 60.0, 16.0, 9.0) => "play", "list" if s.paused && s.row(&s.picture()).is_some_and(|r| (y - r as f64).abs() < 24.0 * u) && (x - 960.0).abs() < 170.0 * u => "ask", at => panic!("a press only on the right button: {u} {at} {x},{y}"),
        };
        // An X on a tassel swings when the mouse arrives, and the game loses the press of that moment.
        if to == "play" && s.at != "list" && s.at != "menu" && ((p.0 - s.over.0).abs() > 0.001 || (p.1 - s.over.1).abs() > 0.001) { s.over = p; return true; } s.at = to; s.way.push(to); true
    }
    fn turn(&mut self, p: At, n: i32) -> bool { let mut s = self.0.borrow_mut(); if n == 0 { s.over = p; return true; } let list = s.at == "list"; let k = if list { s.u } else { s.u.min(1.07) }; let (x, y) = ((p.0 * 1920.0 - 960.0) / k + 960.0, (p.1 * 1040.0 - 531.0) / k + 531.0); assert!(if list { (x - 960.0).abs() <= 200.0 && (y - 530.0).abs() <= 180.0 } else { matches!(s.at, "pills" | "garden") && (x - 660.0).abs() <= 200.0 && (y - 700.0).abs() <= 170.0 }, "the wheel turns over a list"); if list { s.page = (s.page - n).clamp(0, 2); } true }
}
#[test] fn ways_at_other_ui_scales() {
    if !real(&["scale"]) { return; } let _g = super::pages::one();
    for percent in [60, 70, 80, 90, 110, 120] {
        let s = scaled(percent, true); let t = tour(&mut Grip(s.clone()), &mut reader()).unwrap(); assert_eq!(s.borrow().way.join(" "), "list play tabs menu profile play", "{percent}"); let got = names(&t); println!("{percent}, whole {}: {got}", t.whole); assert!((t.stats.unwrap().w as f64 - 650.0 * s.borrow().u.min(1.068)).abs() < 20.0);
        // In a small list a line may be left out. Then Auto Pills must know that the list is not whole, and do nothing.
        let hidden = ["Mandate of Heaven", "Admin Abuse: 1.5x Gains", "Refined Body Pill paused", "Refined Qi Pill paused", "Fortune Pill paused", "Mystic Pill paused"].iter().filter(|n| !got.contains(**n)).count(); assert!(percent < 80 || hidden == 0, "{percent}: {got}"); assert!(hidden == 0 || !t.whole, "{percent}: a list that is not whole is known as such");
        // Tesseract overlooks the word "Open" in the pictures of 70 and 90 percent, so the ways through the inventory are tried at the other scales only.
        if [70, 90].contains(&percent) { continue; }
        // The way to the pills, and back to the list to let the pill go on.
        for paused in [true, false] { let s = scaled(percent, paused); let me = s.clone(); let mut r = reader(); let v = trip::Trip::new(&mut Grip(s.clone()), &mut r).visit("Qi", &mut PillPlan::default(), &mut |_, _| { let s = me.borrow(); (s.at == "pills").then(|| PillPage { qi: Some(runs(7.75, 220.0, s.paused)), ..Default::default() }) }).unwrap(); assert!(!v.now.unwrap().paused && !s.borrow().paused, "{percent}"); assert_eq!(s.borrow().way.join(" "), format!("tabs menu bag pouch book pills pills play{}", if paused { " list ask list play" } else { "" }), "{percent}"); }
        let s = scaled(percent, true); let v = look_at_garden(&mut Grip(s.clone()), &mut reader()).unwrap(); assert_eq!(v.page.map(|p| p.ready), Some(10), "{percent}"); assert_eq!(s.borrow().way.join(" "), "tabs menu bag pouch book garden play", "{percent}");
    }
}
