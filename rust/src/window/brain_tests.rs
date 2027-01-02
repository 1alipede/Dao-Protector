use super::*;
use crate::{contract, rules::{self, SECOND}, window::settings::tests::{place, LINK, PRETEND}};
#[path = "../../examples/pretend/mod.rs"] mod pretend;
use pretend::{days, gain, state, tape, turn, Echo, Gaze, Hour};

/// Hands out hotkeys. `taken`: another program has these.
#[derive(Default)] struct Desk { held: Vec<(i32, Key)>, taken: Vec<Key>, holding: bool }
impl Host for Desk { fn take_key(&mut self, id: i32, k: Key) -> bool { if self.taken.contains(&k) { return false; } assert!(!self.held.iter().any(|h| h.1 == k), "no combination twice"); self.held.push((id, k)); true } fn drop_key(&mut self, id: i32) { self.held.retain(|h| h.0 != id); } fn down(&self, _: Key) -> bool { self.holding } }
struct Bench { b: Brain, g: Arc<Gaze>, m: Arc<Echo>, d: Desk, hour: Hour, file: std::path::PathBuf }
/// Monday, 2026-01-05, 12:00.
const DAY: Time = 20_458 * contract::DAY + 12 * 3600 * SECOND;
impl Bench {
    fn open(name: &str, text: &str, macros: &[&str]) -> Bench { Self::with(name, text, macros, &[]) }
    fn with(name: &str, text: &str, macros: &[&str], taken: &[Key]) -> Bench {
        let file = place(name); std::fs::write(&file, text).unwrap(); let hour = Hour::default(); hour.set(DAY + 100 * SECOND); let (g, m) = (Arc::new(Gaze { hour: hour.clone(), ..Default::default() }), Arc::new(Echo::default())); m.add(macros);
        let b = Brain::new(g.clone(), m.clone(), Settings::load(&file, PRETEND)); let mut a = Bench { b, g, m, d: Desk { taken: taken.to_vec(), ..Default::default() }, hour, file }; a.b.t = 100.0; a.b.now = a.hour.now(); a.b.take_keys(&mut a.d); a.tick(); a
    }
    fn again(&self) -> Settings { Settings::load(&self.file, PRETEND) }
    fn tick(&mut self) { self.b.tick(&mut self.d); }
    fn wait(&mut self, s: f64) { self.b.t += s; self.hour.set(DAY + (self.b.t * 1000.0).round() as i64); self.b.now = self.hour.now(); }
    fn after(&mut self, s: f64) { self.wait(s); self.tick(); }
    fn look(&mut self, s: State) { self.g.look(s); self.tick(); }
    fn doing(&mut self, s: MacroStatus) { self.m.with(|m| m.see = s); self.after(0.1); }
    fn words(&self) -> String { let b = &self.b; if b.third.is_empty() { format!("{}, {}", b.big, b.small) } else { format!("{}, {}, {}", b.big, b.small, b.third) } }
    fn bar(&self) -> String { format!("{} | {}{}", self.b.big, self.b.line, self.b.rest) }
    fn facts(&self) -> String { self.b.facts().join(" ") }
    fn start(&mut self) { if self.b.mode == MIMIC { self.b.play_stop(); } else { let on = self.g.on(); self.b.watch(!on); } self.tick(); }
    fn rec(&mut self) { self.b.tape(); self.tick(); }
    fn hit(&mut self, k: Key) { for id in self.d.held.iter().filter(|h| h.1 == k).map(|h| h.0).collect::<Vec<_>>() { self.b.hotkey(id, &mut self.d); self.tick(); } }
    fn choose(&mut self, n: usize, k: Key) { self.b.gear(true); self.b.ask(Some(n)); self.b.press(k, &mut self.d); self.b.gear(false); self.tick(); }
    fn keys(&self) -> String { format!("{} {}", keys::name(self.b.keys[2]), keys::name(self.b.keys[3])) }
    fn set(&mut self, s: Switch, on: bool) { self.b.set(s, on); self.tick(); }
}
fn alert(now: Time, ago: i64) -> State { State { alerted: true, alerts: 1, text: "Not cultivating. Alert sent.".into(), view: View::NoGain, seen: false, ..gain(now, "+104.6Sx Physique", ago) } }

#[test] fn cultivate() {
    let mut a = Bench::open("cultivate", "alert after 45\r\n", &[]); let now = |a: &Bench| a.b.now;
    assert!(a.b.note.contains("no webhook link") && a.b.note.contains("no alert is sent"), "says at once that nothing is sent: {}", a.b.note); a.start(); assert_eq!(a.g.with(|e| (e.on, e.begun)), (true, 45)); assert!(!a.b.free(Number::Seconds));
    assert_eq!(a.words(), "LINKING, FINDING THE GAME"); a.after(3.0); assert_eq!(a.b.facts()[0], "0:00:00", "the session has not begun");
    let n = now(&a); a.look(State { text: "No gain seen for 1 seconds.".into(), ..state(n) }); assert_eq!(a.words(), "WAITING, FOR A GAIN"); a.look(State { seen: true, text: "Cultivating.".into(), ..state(n) }); assert_eq!(a.words(), "TRAINING, GAIN SEEN"); a.look(State { seen: true, kind: Some("Qi"), text: "Cultivating.".into(), ..state(n) }); assert_eq!(a.words(), "TRAINING, QI");
    a.look(gain(n, "+137.8Sx Qi", 0)); assert_eq!(a.words(), "+137.8Sx, QI, NOW"); assert_eq!(a.b.looks, [false, true, true, true], "each look counts"); a.tick(); a.tick(); assert_eq!(a.b.looks.len(), 4, "the same look counts once");
    a.wait(9.0); let n = now(&a); a.look(gain(n, "+137.8Sx Qi", 9)); assert_eq!(a.b.third, "9 S AGO"); assert_eq!(a.facts(), "0:00:09 60% 0"); a.look(gain(n, "+104.6Sx Physique", 0)); assert_eq!(a.b.small, "PHYSIQUE");
    a.wait(70.0); let n = now(&a); a.look(alert(n, 70)); assert_eq!(a.words(), "STOPPED, FOR 1 MIN"); assert_eq!(a.b.note, "Not cultivating. Alert sent."); assert_eq!(a.b.facts()[2], "1"); assert_eq!(a.b.lights()[0], Light::Look);
    a.look(State { view: View::Closed, text: "Roblox is not open.".into(), ..state(n - 3_700_000) }); assert_eq!(a.words(), "NO GAME, FOR 1 H 1 MIN"); a.look(State { view: View::Minimized, text: "Roblox is minimized. Open its window.".into(), ..state(n) }); assert_eq!(a.b.big, "NO VIEW");
    a.start(); assert!(!a.g.on() && a.b.big == "IDLE" && a.b.note.starts_with("Stopped.") && a.b.free(Number::Seconds)); let end = a.b.facts()[0].clone(); a.after(50.0); assert_eq!((a.b.facts()[0].as_str(), end.as_str()), ("0:01:19", "0:01:19"), "the session stays as it ended"); a.start(); assert_eq!(a.facts(), "0:00:00 – 0"); assert!(a.b.looks.is_empty());
    for i in 0..300 { let n = a.b.now + i; a.look(gain(n, "+1 Qi", 0)); } assert!(a.b.looks.len() <= 100);
}
/// While an alert is out every look says the same. They still count, one a second.
#[test] fn equal_looks() { let mut a = Bench::open("equal", "", &[]); a.start(); let n = a.b.now; a.look(alert(n, 70)); for _ in 0..40 { a.after(0.25); } assert_eq!(a.b.looks.len(), 11); }
#[test] fn ring_follows() {
    let mut a = Bench::open("ring", "", &[]); assert_eq!(a.b.level, 0.0); a.start(); let n = a.b.now; a.look(gain(n, "+1 Qi", 0)); for _ in 0..40 { a.after(0.03); } assert!(a.b.level > 0.95 && a.b.level <= 1.0);
    let n = a.b.now; a.look(gain(n, "+1.0Sx Qi", 30)); let before = a.b.level; a.after(0.03); assert!(a.b.level < before && a.b.level > 0.7); for _ in 0..90 { a.after(0.03); } assert!(a.b.level > 0.4 && a.b.level < 0.5, "{}", a.b.level);
    let n = a.b.now; a.look(alert(n, 61)); for _ in 0..60 { a.after(0.03); } assert!(a.b.level < 0.02); a.b.set(Switch::Calm, true); let n = a.b.now; a.look(gain(n, "+1 Qi", 0)); assert_eq!(a.b.level, 1.0, "Performance Mode: at once"); assert_eq!(a.b.see(true).flash, 0.0);
}
#[test] fn anti_afk() {
    let mut a = Bench::open("afk", "", &[]); assert_eq!(a.g.with(|e| e.awake.clone()), "false 10"); a.set(Switch::Afk, true); assert_eq!(a.g.with(|e| e.awake.clone()), "true 10"); a.start(); a.b.set_number(Number::Minutes, 5); assert_eq!(a.g.with(|e| e.awake.clone()), "true 5");
    let n = a.b.now; a.g.with(|e| e.next = Some(n + 272 * SECOND)); let w = |a: &Bench| a.b.words(Switch::Afk); assert_eq!(w(&a), "NEXT 4:32"); a.after(273.0); assert_eq!(w(&a), "WAITING 0:19"); a.after(12.0); assert_eq!(w(&a), "WAITING 0:07"); a.after(30.0); assert_eq!(w(&a), "WAITING 0:00");
    let n = a.b.now; a.look(State { click_fails: true, ..state(n) }); assert_eq!(w(&a), "CANNOT CLICK"); a.set(Switch::Afk, false); assert_eq!(w(&a) + &a.g.with(|e| e.awake.clone()), "false 5"); a.set(Switch::Afk, true); a.start(); assert_eq!(w(&a), "", "no countdown while nothing is watched");
    a.b.set_number(Number::Minutes, 99); assert_eq!((a.b.settings.minutes, a.again().minutes), (18, 5), "saved only when the user lets go"); a.b.chosen(); assert_eq!(a.again().minutes, 18); a.b.set_number(Number::Seconds, 1); assert_eq!(a.b.said(Number::Seconds), "15 s");
}
#[test] fn switches() {
    let mut a = Bench::open("switches", "", &[]);
    a.g.with(|e| { e.pill_words = "3:52 LEFT".into(); e.herb_words = "READY IN 7:11".into(); e.claim_words = "NEXT IN 2:15".into(); }); let all = [Switch::Feed, Switch::Herbs, Switch::Claim, Switch::Stats, Switch::Daily]; let say = |a: &Bench| all.map(|s| a.b.words(s)).join("|");
    assert_eq!(say(&a), "||||"); for s in all { a.set(s, true); } assert!(a.g.with(|e| e.pills && e.herbs && e.claim && e.daily && e.reports == "true 30")); assert_eq!(say(&a), "|NO LINK||NO LINK|NO LINK"); a.start(); assert_eq!(say(&a), "3:52 LEFT|NO LINK|NEXT IN 2:15|NO LINK|NO LINK");
    a.b.type_link("https://example.com/x"); assert_eq!(a.b.words(Switch::Herbs), "NO LINK", "a wrong link is none"); a.b.type_link(LINK); let n = a.b.now; a.g.with(|e| e.card = Some(n + 725 * SECOND)); assert_eq!(say(&a), "3:52 LEFT|READY IN 7:11|NEXT IN 2:15|NEXT 12:05|"); a.after(726.0); assert_eq!(a.b.words(Switch::Stats), "WAITING"); a.set(Switch::Alerts, false); assert_eq!(a.b.words(Switch::Herbs), "READY IN 7:11", "it also works with the alerts off"); assert_eq!(a.g.with(|e| (e.link.clone(), e.cards.clone())), (String::new(), LINK.to_string()));
    a.start(); assert_eq!(say(&a), "||||"); let s = a.again(); assert!(s.pills && s.herbs && s.rewards && s.daily && s.stats && !s.alerts && s.link == LINK);
    for n in 0..4 { a.set(Switch::Wish(n), true); let w = a.g.with(|e| e.wishes); assert_eq!([w.sleep, w.lower, w.boosts, w.fortune], [0, 1, 2, 3].map(|i| i == n)); assert!(a.again().wishes[n]); a.set(Switch::Wish(n), false); a.set(Switch::Need(n), false); let w = a.g.with(|e| e.wishes); assert_eq!([w.server, w.blessing, w.mandate, w.territory], [0, 1, 2, 3].map(|i| i != n)); a.set(Switch::Need(n), true); }
}
#[test] fn pause_button() {
    let mut a = Bench::open("pause", "", &[]); assert_eq!(a.g.with(|e| e.rest_for), 5); a.start(); let n = a.b.now; a.look(gain(n, "+13.7T Qi", 0)); a.b.pause(); a.tick(); assert_eq!(a.words(), "PAUSED, 5:00 LEFT"); a.after(61.0); assert_eq!(a.b.small, "3:59 LEFT"); assert!(a.b.note.contains("No alert goes out and nothing is pressed") && !a.b.note.contains("webhook"));
    let n = a.b.now; a.look(State { text: "Roblox is not open.".into(), view: View::Closed, paused: true, ..state(n) }); assert_eq!(a.b.big, "PAUSED", "no alarm meanwhile"); a.b.shrink(true); a.tick(); assert_eq!(a.b.line, "3:59 left"); assert!(!a.b.line_bad); a.b.shrink(false); a.look(State { text: "You are walking, so it is paused.".into(), paused: true, ..state(n) }); assert!(a.b.note.starts_with("You are walking."));
    a.b.pause(); a.tick(); assert_eq!(a.g.with(|e| e.rest), None); a.b.pause(); a.after(301.0); assert!(a.g.paused_until().is_none(), "over by itself"); a.b.set_number(Number::Rest, 8); a.b.chosen(); assert_eq!((a.g.with(|e| e.rest_for), a.again().rest), (8, 8));
}
#[test] fn discord_page() {
    let id = "123456789012345678"; let mut a = Bench::open("discord", "", &[]); a.b.turn_to(Page::Discord); assert!(!a.b.try_out()); a.b.turn_to(Page::Watching); a.tick(); assert!(a.b.note.contains("Paste a webhook link")); a.b.turn_to(Page::Discord); a.after(30.0); assert!(a.b.discord_note().0.contains("Copy Webhook URL") && a.b.field());
    a.b.link_focused = true; a.b.type_link(LINK); assert_eq!(a.g.with(|e| e.link.clone()), LINK); assert!(a.b.field(), "the field stays while the user is in it"); a.b.shut(); assert!(!a.b.field()); a.b.type_ping(&format!(" {id} ")); assert_eq!(a.g.with(|e| e.ping.clone()), id);
    for s in ["1234", "12345678901234567890123", "somebody#1234", "<@1>", "１２３４５６７８９０１２３４５６７８"] { a.b.type_ping(s); let (n, bad) = a.b.discord_note(); assert!(bad && n.contains("17 to 20") && a.g.with(|e| e.ping.is_empty()), "{s}"); } a.b.type_ping(""); assert!(!a.b.discord_note().1);
    a.b.set(Switch::Alerts, false); assert!(!a.b.try_out()); a.b.turn_to(Page::Watching); a.tick(); assert!(a.b.note.contains("Turn on Alerts")); a.after(30.0); assert!(a.b.note.contains("Alerts are switched off, so no alert is sent")); a.b.set(Switch::Alerts, true);
    assert!(a.b.try_out()); assert!(!a.b.try_out(), "not twice at once"); a.b.tested("", LINK); a.tick(); assert!(a.b.note.contains("Test sent")); assert!(a.b.try_out()); a.b.tested("Discord does not know this webhook link.", LINK); a.tick(); assert!(a.b.note.contains("does not know") && a.b.bad); a.after(30.0); assert!(!a.b.note.contains("does not know")); assert!(a.b.try_out()); a.b.tested("x", "another link"); assert!(!a.b.discord_note().0.contains('x'), "the answer for an old link means nothing");
    // Change, and Escape brings the old one back.
    a.b.change_link(); assert!(a.b.field()); a.b.type_link("nonsense"); assert!(a.b.settings.link.is_empty() && a.b.discord_note().1); a.b.old_link(); assert_eq!((a.b.settings.link.as_str(), a.b.field()), (LINK, false)); assert!(!std::fs::read_to_string(&a.file).unwrap().contains("secret"), "the link is not readable in the file");
}
#[test] fn macros_page() {
    let mut a = Bench::open("macros", "", &[]); a.b.go(MIMIC); a.tick(); assert_eq!(a.words(), "IDLE, "); assert!(a.b.note.contains("Press Record")); assert_eq!(a.facts(), "– – –"); a.start(); assert!(a.m.asked().is_empty() && a.b.note.contains("Record a macro first")); a.after(10.0); assert!(!a.b.note.contains("first"));
    a.b.turn_to(Page::Shelf); a.b.go(CULTIVATE); a.b.go(MIMIC); assert_eq!(a.b.page(), Page::Shelf, "it keeps its page");
    let mut a = Bench::open("macros", "mode macro", &["Herb Run", "Farm Loop", "Boss"]); assert_eq!(a.b.mode, MIMIC); assert_eq!(a.b.picked().0, "Boss"); assert_eq!(a.facts(), "42.0 s 119 42.0 s"); let step = |a: &mut Bench, w| { a.b.step(w); a.b.picked().0 }; assert_eq!([1, 1, 1, -1].map(|w| step(&mut a, w)), ["Farm Loop", "Herb Run", "Boss", "Herb Run"]); a.b.step(-1); a.tick();
    assert!(a.b.note.contains("Farm Loop") && a.b.key_of(3) == "F9" && a.b.picked().1.contains("88")); a.b.set_number(Number::Rounds, 10); a.b.set_number(Number::Speed, 200); assert_eq!(a.facts(), "33.0 s 88 2:45"); a.b.set_number(Number::Rounds, 101); assert_eq!(a.b.facts()[2], "No end"); assert_eq!(a.b.said(Number::Rounds), "Until Stopped"); assert_eq!(a.b.settings.rounds, 0);
    assert_eq!([1, 100].map(rounds_words), ["1 Time", "100 Times"]); assert_eq!([50, 75, 100, 125, 300].map(speed_words), ["0.5x", "0.75x", "1x", "1.25x", "3x"]); a.m.with(|m| m.kept.clear()); a.tick(); assert_eq!(a.b.picked().0, "No macros yet");
}
#[test] fn recorder() {
    let mut a = Bench::open("recorder", "mode macro", &["Farm Loop"]); a.rec(); assert_eq!(a.m.asked(), "record"); assert_eq!(a.words(), "WAITING, FOR THE GAME"); assert!(a.b.note.contains("click on Roblox") && !a.b.free(Number::Speed)); assert_eq!(a.b.lights()[2], Light::On);
    a.doing(tape(24300, 57, false)); assert_eq!(a.words(), "0:24, REC"); assert_eq!(a.b.note, "Recording. Stop saves it."); assert_eq!(a.facts(), "24.3 s 57 –"); a.doing(tape(3_725_000, 2101, true)); assert_eq!(a.words(), "WAITING, FOR THE GAME, REC 62:05"); assert!(a.b.note.contains("goes on"));
    a.rec(); assert_eq!(a.m.asked(), "stop"); assert_eq!((a.b.picked().0.as_str(), a.b.note.as_str(), a.again().chosen.as_str()), ("Macro 1", "Saved as Macro 1.", "Macro 1")); a.start(); assert_eq!(a.m.asked(), "play Macro 1 1 1"); a.start(); a.m.asked();
    a.rec(); a.rec(); a.after(2.0); assert!(a.b.note.contains("Nothing was recorded")); assert_eq!(a.b.picked().0, "Macro 1"); assert_eq!(a.b.lights()[2], Light::Off);
    a.rec(); a.doing(tape(9000, 4, false)); a.m.end("Roblox was closed."); a.after(0.1); assert_eq!(format!("{}, {}", a.words(), a.b.note), "STOPPED, BY ITSELF, Roblox was closed."); assert_eq!(a.b.picked().0, "Macro 2"); assert_eq!(a.b.lights()[2], Light::Look); a.after(5.0); assert_eq!(a.b.note, "Roblox was closed.");
    a.m.with(|m| m.no = Some("The disk is full.".into())); a.rec(); assert_eq!(a.b.note, "The disk is full."); a.m.with(|m| m.no = None); a.rec(); assert_eq!(a.b.lights()[2], Light::On);
    // Which one is new says the engine. A file that comes into the folder meanwhile is not it.
    a.doing(tape(9000, 4, false)); a.m.add(&["A Gift"]); a.m.with(|m| m.left = " Clicks of a touchpad were not recorded.".into()); a.rec(); assert_eq!(a.b.picked().0, "Macro 3"); assert_eq!(a.b.note, "Saved as Macro 3. Clicks of a touchpad were not recorded."); assert!(a.b.bad);
}
#[test] fn rounds() {
    let mut a = Bench::open("rounds", "mode macro\r\nmacro rounds 10\r\nmacro speed 150", &["Farm Loop"]); a.start(); assert_eq!(a.m.asked(), "play Farm Loop 10 1.5"); assert_eq!(a.words(), "WAITING, FOR THE GAME"); a.doing(turn(3, 10, 12000, false)); assert_eq!(a.words(), "3 / 10, ROUND"); assert_eq!(a.b.note, "Playing Farm Loop."); assert_eq!(a.facts(), "24.0 s 57 2:00"); assert_eq!(a.b.fact_name(2), "Time left");
    for _ in 0..40 { a.after(0.03); } assert!(a.b.swept > 0.48 && a.b.swept < 0.52); a.m.with(|m| m.see = turn(4, 10, 100, false)); a.after(0.03); assert!(a.b.swept < 0.02, "a new round begins at the top"); a.doing(turn(4, 10, 100, true)); assert_eq!(a.words(), "WAITING, FOR THE GAME, ROUND 4 / 10"); assert!(a.b.note.contains("go on"));
    a.doing(MacroStatus { text: "Waiting. Something covers the game where the next click belongs.".into(), ..turn(4, 10, 100, true) }); assert_eq!(a.b.small, "GAME IS COVERED"); a.start(); assert_eq!(a.m.asked(), "stop"); assert_eq!(format!("{}{}", a.words(), a.b.note), "IDLE, Stopped.");
    a.b.set_number(Number::Rounds, 101); a.start(); assert_eq!(a.m.asked(), "play Farm Loop 0 1.5"); a.doing(turn(38, 0, 3000, false)); assert_eq!(a.words(), "38, ROUND"); assert_eq!(a.b.facts()[2], "No end"); a.start(); a.b.set_number(Number::Rounds, 3); a.start(); a.doing(turn(3, 3, 23900, false)); a.m.end(""); a.after(0.1); assert_eq!(a.words(), "DONE, 3 ROUNDS"); assert_eq!(a.b.lights()[2], Light::Off);
    a.start(); assert_eq!(a.b.big, "WAITING"); a.m.end("Roblox was closed."); a.after(0.1); assert_eq!(a.b.lights()[2], Light::Look); a.b.go(CULTIVATE); a.tick(); assert!(!a.b.note.contains("closed"), "the other tab keeps its own words");
}
#[test] fn shelf() {
    let mut a = Bench::open("shelf", "mode macro", &["Alpha", "Beta", "Gamma", "Delta"]); let chosen = |a: &Bench| a.b.picked().0; let name = |a: &mut Bench, to: &str, keep| { a.b.rename(); a.b.title = to.into(); a.b.named(keep); a.tick(); };
    a.b.choose("Beta"); assert_eq!(a.again().chosen, "Beta"); a.b.choose("Alpha"); name(&mut a, " First? ", true); assert_eq!(a.m.asked(), "rename Alpha to First?"); assert_eq!((chosen(&a), a.again().chosen), ("First".into(), "First".into())); name(&mut a, "Other", false); name(&mut a, "First", true); name(&mut a, "  ", true); assert_eq!(a.m.asked(), "", "Esc, the same name and no name do nothing");
    a.b.rename(); a.b.title = "Beta".into(); a.m.with(|m| m.no = Some("There is already a macro with this name.".into())); assert!(!a.b.named(true) && a.b.naming.is_some()); a.tick(); assert!(a.b.note.contains("already")); a.m.with(|m| m.no = None); a.b.title = "Better".into(); a.b.title_focused = false; a.tick(); assert!(a.b.naming.is_none() && chosen(&a) == "Better", "leaving the field is enough"); a.b.rename(); a.b.title = "Best".into(); a.b.turn_to(Page::Replay); assert_eq!(chosen(&a), "Best"); a.m.asked();
    a.b.remove(); a.tick(); assert!(a.m.asked().is_empty() && a.b.note.contains("Best") && a.b.unsure.is_some()); a.b.remove(); assert_eq!(a.m.asked(), "", "a double click deletes nothing"); a.after(1.0); a.b.remove(); a.tick(); assert_eq!(a.m.asked(), "delete Best"); assert_eq!(chosen(&a), "Beta"); a.b.remove(); a.after(6.0); assert!(a.b.unsure.is_none()); a.b.remove(); a.b.choose("Gamma"); assert!(a.b.unsure.is_none()); a.b.remove(); a.after(1.0); a.b.remove(); assert_eq!(chosen(&a), "Delta", "the last one: the one before it");
}
#[test] fn hotkeys() {
    let mut a = Bench::open("hotkeys", "", &["Farm Loop"]); assert_eq!(a.keys(), "F8 F9"); assert_eq!(a.m.with(|m| m.own.clone()), [keys::F8, keys::F9]); a.hit(keys::F9); assert_eq!((a.m.asked().as_str(), a.b.mode), ("play Farm Loop 1 1", MIMIC)); a.hit(keys::F8); assert!(a.m.asked().is_empty() && a.b.note.contains("playing")); a.hit(keys::F9); assert_eq!(a.m.asked(), "stop"); a.b.go(CULTIVATE); a.hit(keys::F8); assert_eq!((a.m.asked().as_str(), a.b.mode), ("record", MIMIC)); a.hit(keys::F9); assert!(a.b.note.contains("recorded")); a.hit(keys::F8); assert_eq!(a.m.asked(), "stop");
    a.b.ask(Some(2)); a.tick(); assert!(a.b.note.contains("Press the new key for Record. Esc keeps F8.")); a.d.holding = true; a.b.press(keys::F10, &mut a.d); a.tick(); assert_eq!(a.keys(), "F10 F9"); assert!(a.b.note.contains("F10 is now the key for Record")); a.hit(keys::F10); assert_eq!(a.m.asked(), "", "the press that chose it does not count"); a.d.holding = false; a.tick(); a.hit(keys::F10); assert_eq!(a.m.asked(), "record"); a.hit(keys::F10);
    a.choose(3, keys::F10); assert!(a.b.note.contains("F10 is already the key for Record.") && a.keys() == "F10 F9"); a.choose(3, keys::ESCAPE); assert_eq!(a.b.note, "F9 stays."); a.choose(3, 87); assert!(a.b.note.contains("move you in the game. F9 stays.")); a.d.taken.push(keys::F5); a.choose(3, keys::F5); assert!(a.b.note.contains("used by another program")); a.choose(3, keys::SHIFT | keys::F8); assert_eq!(a.again().hot[3], keys::SHIFT | keys::F8); assert_eq!(a.d.held.len(), 2); a.b.give_keys(&mut a.d); assert!(a.d.held.is_empty());
    let mut a = Bench::with("hotkeys", "mode macro", &["Farm Loop"], &[keys::F9]); assert!(a.b.note.contains("F9 is used by another program") && a.b.key_of(3).is_empty()); a.b.gear(true); a.tick(); assert!(a.b.note.starts_with("F9 is used"));
}
/// A macro can hold Shift, Ctrl or Alt itself. Windows then no longer sees the plain key, so the other combinations are taken too while it runs.
#[test] fn stop_keys() {
    let extra = |a: &Bench| { let mut k: Vec<String> = a.d.held.iter().filter(|h| h.1 > 0xffff).map(|h| keys::name(h.1)).collect(); k.sort(); k.join(" ") };
    let all = "Alt+F8 Alt+F9 Alt+Shift+F8 Alt+Shift+F9 Ctrl+Alt+F8 Ctrl+Alt+F9 Ctrl+Alt+Shift+F8 Ctrl+Alt+Shift+F9 Ctrl+F8 Ctrl+F9 Ctrl+Shift+F8 Ctrl+Shift+F9 Shift+F8 Shift+F9";
    for rec in [false, true] { for with in [keys::SHIFT, keys::CONTROL, keys::ALT, keys::SHIFT | keys::CONTROL | keys::ALT] {
        let mut a = Bench::open(&format!("stop{rec}{with}"), "mode macro", &["Farm Loop"]); assert_eq!(extra(&a), ""); let key = if rec { keys::F8 } else { keys::F9 }; a.hit(key); assert_eq!(extra(&a), all); a.doing(if rec { tape(900, 3, false) } else { turn(1, 0, 900, false) }); a.m.asked(); a.hit(with | key); assert_eq!(a.m.asked(), "stop"); assert_eq!(extra(&a), ""); assert_eq!(a.d.held.len(), 2);
    } }
    let mut a = Bench::open("stop", "mode macro", &["Farm Loop"]); a.hit(keys::F9); a.choose(3, keys::SHIFT | keys::F8); assert_eq!(a.keys(), "F8 Shift+F8", "a key that was only borrowed can be chosen"); a.doing(turn(1, 0, 900, false)); a.m.asked(); a.hit(keys::CONTROL | keys::F8); assert_eq!(a.m.asked(), "stop"); let mut a = Bench::open("stop", "mode macro\r\nplay key F4", &["Farm Loop"]); a.hit(keys::F4); assert!(!extra(&a).split(' ').any(|k| k == "Alt+F4") && extra(&a).contains("Shift+F4"), "Alt+F4 still closes windows");
}
/// A macro that waits for the game presses nothing there, so after a minute Anti AFK may click again.
#[test] fn long_wait() {
    let (mut o, mut t) = (OpenMacro::default(), 100.0); let (runs, waits) = (turn(1, 0, 900, false), turn(1, 0, 900, true)); let mut wait = |o: &mut OpenMacro, s: &MacroStatus, n: i32| { let (mut yes, mut late) = (0, 0); for _ in 0..n { t += 1.0; if o.look(s, t) { yes += 1; } else if yes == 0 { late += 1; } } (yes, late) };
    assert!(!o.look(&MacroStatus::default(), 99.0)); assert_eq!(wait(&mut o, &runs, 200), (200, 0)); assert_eq!(wait(&mut o, &waits, 60), (60, 0)); wait(&mut o, &waits, 2); assert_eq!(wait(&mut o, &waits, 300), (0, 300)); assert_eq!(wait(&mut o, &runs, 5), (5, 0)); assert_eq!(wait(&mut o, &waits, 20), (20, 0)); assert_eq!(wait(&mut o, &runs, 3), (3, 0)); o.forget(); assert_eq!(wait(&mut o, &waits, 50), (50, 0));
}
#[test] fn pages() {
    let mut a = Bench::open("pages", "mode alchemy\r\nstart key F2", &["Farm Loop"]); assert_eq!((a.b.mode, a.again().mode), (CULTIVATE, 1), "opens with Cultivation, and the file keeps its mode"); assert_eq!(a.d.held.iter().map(|h| h.1).collect::<Vec<_>>(), [keys::F8, keys::F9], "only its own keys are taken");
    a.b.gear(true); assert!(a.b.setup && a.b.focus == Some(Focus::Back)); let t = a.b.topic_of_mode(); a.b.advise(t); assert!(a.b.tips && a.b.topic == 1); a.b.backward(); assert!(a.b.setup && !a.b.tips); a.b.ask(Some(2)); a.b.backward(); assert!(!a.b.setup && a.b.waiting.is_none()); a.b.gear(true); a.hit(keys::F8); assert!(!a.b.setup && a.b.mode == MIMIC, "a hotkey works, and shows what it starts"); a.hit(keys::F8);
    a.b.gear(true); a.b.shrink(true); assert!(a.b.mini && !a.b.setup && a.again().small); a.b.gear(true); assert!(a.b.setup && !a.b.mini, "the settings need the large window"); a.b.gear(false); a.b.browser(false); a.b.gear(true); a.tick(); assert!(a.b.note.contains("github.com/1alipede")); a.b.name_copied(true); assert_eq!(a.b.maker_says(), "Copied"); a.after(3.0); assert_eq!(a.b.maker_says(), "");
    std::fs::remove_file(&a.file).unwrap(); std::fs::create_dir(&a.file).unwrap(); a.b.gear(false); a.b.pin(); a.tick(); assert!(a.b.note.starts_with("Could not save"), "{}", a.b.note); assert!(a.b.settings.on_top); std::fs::remove_dir(&a.file).unwrap();
}
#[test] fn small_words() {
    let mut a = Bench::open("small", "small on", &["Farm Loop"]); assert_eq!(a.bar(), "IDLE | Not watching"); a.start(); assert_eq!(a.bar(), "LINKING | Finding the game"); let n = a.b.now; a.look(gain(n, "+137.8Sx Qi", 0)); assert_eq!(a.bar(), "+137.8Sx | Qi, now"); a.look(gain(n, "+229.9Sx Physique", 12)); assert_eq!(a.bar(), "+229.9Sx | Physique, 12 s ago"); a.look(alert(n, 84)); assert_eq!(a.bar(), "STOPPED | Not cultivating. Alert sent."); assert!(a.b.line_bad);
    assert_eq!(a.b.other, Light::Off); a.b.go(MIMIC); a.tick(); assert_eq!(a.b.other, Light::Look, "the alert is seen in the other mode too"); assert_eq!(a.bar(), "IDLE | Farm Loop, 24.0 s"); a.start(); assert_eq!(a.bar(), "WAITING | Click on Roblox"); a.doing(turn(3, 10, 12000, false)); assert_eq!(a.bar(), "3 / 10 | Farm Loop, 3:00 left"); a.doing(turn(38, 0, 6000, false)); assert_eq!(a.bar(), "38 | Farm Loop, no end"); a.start();
    a.rec(); a.doing(tape(24300, 57, false)); assert_eq!(a.bar(), "0:24 | Recording"); a.rec(); assert_eq!(a.b.line, "Saved as Macro 1."); a.rec(); a.m.end("Roblox was closed."); a.after(0.1); assert_eq!(a.bar(), "STOPPED | Roblox was closed.");
}
/// Nothing goes on: then the window sleeps until something comes.
#[test] fn sleeps() {
    let mut a = Bench::open("sleeps", "", &["Farm Loop"]); a.after(10.0); assert!(!a.b.lives()); a.start(); assert!(a.b.lives()); a.start(); assert!(a.b.lives(), "the word Stopped goes away after a while"); for _ in 0..12 { a.after(1.0); } assert!(!a.b.lives()); a.b.go(MIMIC); a.start(); assert!(a.b.lives()); a.start(); for _ in 0..12 { a.after(1.0); } assert!(!a.b.lives()); a.b.pin(); a.tick(); assert!(!a.b.lives());
}
#[test] fn totals() { let a = Bench::open("totals", "", &[]); a.g.with(|e| e.week = days(20_458)); assert_eq!(a.b.days().len(), 7); assert_eq!(crate::window::week::name(a.b.days()[6].date), "Monday"); }
