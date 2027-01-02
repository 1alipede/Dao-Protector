//! The way to the free rewards of the game: menu, Journey, Rewards. It presses only a light brown button that says "Claim", at its place in that window.
//! In the menu, Shop and Cosmetics stand beside Rewards, so there it presses only when at least three names stand where they belong.
use super::trip::{dots, middle, Fit, Plan, Sight, Trip, Way, HEXES, MENU};
use super::{back, brown, caps, corners, hit, inside, larger, re, rgb, At, Hands, Span, Word, Words, HOUR};
use crate::picture::Picture;
use crate::rules::MINUTE;

/// One visit to the window "Rewards" of the game.
#[derive(Clone, Debug, Default)]
pub struct RewardVisit {
    /// The window was read.
    pub opened: bool,
    /// The daily reward of today is claimed, now or before.
    pub daily: bool,
    /// The number of the daily reward that this visit claimed. 0: none. -1: one, but its number was not clear.
    pub day: i32,
    /// The playtime rewards that this visit claimed, such as "5 min" and "3 hours".
    pub took: Vec<&'static str>,
    /// From the line at the top of the page Playtime, or None when it was not clear.
    pub played: Option<Span>, pub resets: Option<Span>,
    /// All nine playtime rewards are claimed: each of them had its red stamp.
    pub playtime: bool,
}
impl RewardVisit { /** How many rewards this visit claimed, for the totals. */ pub fn count(&self) -> u32 { self.took.len() as u32 + (self.day != 0) as u32 } }
/// Claims all free rewards that are ready. None when the user came back in the middle.
pub fn claim_rewards(hands: &mut dyn Hands, reader: &mut dyn Words) -> Option<RewardVisit> { Trip::new(hands, reader).claims().ok() }

pub(super) const NAMES: [&str; 9] = ["5 min", "10 min", "15 min", "30 min", "45 min", "1 hour", "90 min", "2 hours", "3 hours"];
/// One line of the page Playtime.
#[derive(Clone, Debug)]
pub(super) struct RewardRow {
    /// Its place among the nine, from 0.
    pub number: usize,
    /// The red stamp of a claimed one.
    pub stamped: bool,
    /// A light brown button is there, whatever it says.
    pub button: bool,
    /// The button, only when it says "Claim".
    pub claim: Option<At>,
    /// Its middle in a window of the usual size, and how its button looks, so that a later look knows without reading that it says the same.
    y: f64, face: Vec<u8>, label: Vec<u8>,
}
/// What one look at the open window "Rewards" shows.
#[derive(Clone, Debug, Default)]
pub(super) struct RewardPage {
    /// Which of its two pages is open. Neither, when that is not clear.
    pub daily: bool, pub playtime: bool,
    /// The button "Claim Day 1" and its number, or 0.
    pub claim: Option<At>, pub day: i32,
    /// Today's is claimed: the page says so, and the button is dark.
    pub claimed: bool,
    pub played: Option<Span>, pub resets: Option<Span>,
    /// The lines that are wholly visible, or None when their names were not clear.
    pub rows: Option<Vec<RewardRow>>,
    /// Places in this picture: the names of the two pages, and the middle of the list.
    to_daily: At, to_playtime: At, middle: At,
}
pub(super) const JOURNEY: Plan = Plan { least: 3, words: &[("Aptitude", 959.0, 414.0), ("Shop", 802.0, 508.0), ("Roots", 1118.0, 505.0), ("Sect", 1118.0, 688.0), ("Cosmetics", 803.0, 690.0), ("Rewards", 960.0, 779.0)] };
pub(super) const SCROLL: Plan = Plan { least: 3, words: &[("Rewards", 960.0, 228.0), ("Daily", 878.0, 297.0), ("Playtime", 1042.0, 297.0), ("Log", 685.0, 369.0), ("climb", 869.0, 366.0), ("starts", 1177.0, 367.0), ("claimed", 795.0, 365.0), ("Come", 891.0, 365.0), ("tomorrow", 1061.0, 367.0)] };
/// The middle of the first line of the list, how far it is to the next one, and how far the list can be turned.
const FIRST: f64 = 448.3; const NEXT: f64 = 102.4; const DEEPEST: f64 = 392.0;
type Times = Vec<(Option<Span>, Option<Span>)>;
/// One look can misread a digit, so at least two have to agree. A minute may pass between them.
fn most(all: impl Iterator<Item = Option<Span>>) -> Option<Span> {
    let t: Vec<Span> = all.flatten().collect(); let like = |x: &Span| t.iter().filter(|o| (*o - x).abs() <= MINUTE).count(); let many = t.iter().map(like).max().unwrap_or(0); if many < 2 { None } else { t.iter().find(|x| like(x) == many).copied() }
}

/// What is open.
#[derive(Clone, Copy, PartialEq, PartialOrd)] enum Open { Nothing, Game, Menu, Journey, Window }
/// And the button that leads on, or None.
fn open(s: &Sight) -> (Open, Option<At>) {
    if SCROLL.on(s).is_some() { return (Open::Window, None); } if let Some(f) = JOURNEY.on(s) { return (Open::Journey, Some(f.at(s, 960.0, 750.0))); }
    // The names in the bar are small. When they are not clear, the page Character still tells that the menu is open.
    match MENU.on(s).or_else(|| HEXES.on(s)) { None => (Open::Game, dots(&s.game)), Some(f) => (Open::Menu, Some(f.at(s, 894.0, 867.0))) }
}
#[derive(Clone, Copy, PartialEq)] enum Is { Open, Stamped, Left }

impl Trip<'_> {
    pub fn claims(&mut self) -> Way<RewardVisit> {
        let (mut v, mut times) = (RewardVisit::default(), vec![]);
        if self.open_rewards()? { self.claim_daily(&mut v, &mut times)?; self.claim_playtime(&mut v, &mut times)?; v.played = most(times.iter().map(|t| t.0)); v.resets = most(times.iter().map(|t| t.1)).or(v.resets); }
        self.shut_rewards()?; Ok(v)
    }
    /// Reads the middle of the game, where the menu and the window are, and adds the words. Large letters are read best, and nothing around them disturbs.
    pub fn magnify(&mut self, s: &mut Sight) { let n = self.peeks; self.peeks += 1; let all = whole(self.reader, &s.game, n); s.words.extend(all); }
    fn peek(&mut self) -> Way<Sight> { let mut s = self.glance()?; self.magnify(&mut s); Ok(s) }
    /// Looks until this is so, but only so many times.
    fn till(&mut self, looks: u32, mut so: impl FnMut(&Sight) -> bool) -> Way<bool> { for n in 0..looks { if n > 0 { self.rest(250)?; } if so(&self.peek()?) { return Ok(true); } } Ok(false) }

    fn open_rewards(&mut self) -> Way<bool> {
        let (mut tries, mut what, mut same, mut next) = ([0; 4], Open::Nothing, 0, None);
        for _ in 0..5 {
            // While the menu still moves, or after a bad look, it seems to be something else, so a button of the menu takes two looks that agree.
            let mut look = |s: &Sight| { let (now, to) = open(s); next = to; same = if now == what { same + 1 } else { 1 }; what = now; now == Open::Window || to.is_some() && same > if now == Open::Game { 0 } else { 1 } };
            if !self.till(7, &mut look)? { return Ok(false); } if what == Open::Window { self.rest(400)?; return Ok(true); }
            // A second press on the button of the menu would close it again.
            let before = what; tries[before as usize] += 1; if tries[before as usize] > if before == Open::Game { 1 } else { 2 } { return Ok(false); }
            let Some(at) = next else { return Ok(false); }; self.press(at)?; self.rest(300)?;
            // The first menu after the game has loaded takes longer than three seconds.
            if !self.till(if before == Open::Game { 14 } else { 8 }, |s| { let (now, to) = open(s); next = to; same = if now == what { same + 1 } else { 1 }; what = now; now > before })? && before == Open::Game { return Ok(false); }
        }
        Ok(false)
    }
    /// Closes the window with its X, and the menu when that is open. That nothing is open any more is believed only after two looks.
    fn shut_rewards(&mut self) -> Way<()> {
        let (mut n, mut gone) = (0, 0);
        while n < 4 {
            let s = self.peek()?; let window = SCROLL.on(&s); let at = match window { Some(f) => Some(f.at(&s, 1276.0, 235.0)), None => JOURNEY.on(&s).map(|f| f.at(&s, 960.0, 553.0)).or_else(|| middle(&s)) };
            let Some(at) = at else { gone += 1; if gone > 1 { return Ok(()); } self.rest(200)?; continue; }; gone = 0; n += 1;
            // The X hangs on a tassel. That starts to swing when the mouse arrives, and the game loses a press at that moment.
            if window.is_some() { self.turn(at, 0)?; self.rest(450)?; } self.press(at)?; self.rest(400)?;
        }
        Ok(())
    }

    /// The window as soon as it can be read like this, with its place, or None.
    fn rolled(&mut self, times: &mut Times, looks: u32, so: impl Fn(&RewardPage) -> bool) -> Way<Option<(RewardPage, Fit)>> {
        for n in 0..looks {
            if n > 0 { self.rest(250)?; } let s = self.glance()?; let look = self.peeks; self.peeks += 1; let Some((p, f)) = read(self.reader, s.game, look) else { continue; };
            if p.playtime && p.played.is_some() { times.push((p.played, p.resets)); } if so(&p) { return Ok(Some((p, f))); }
        }
        Ok(None)
    }
    /// Goes to one of the two pages. None when that does not work.
    fn to_page(&mut self, v: &mut RewardVisit, times: &mut Times, daily: bool) -> Way<Option<(RewardPage, Fit)>> {
        for _ in 0..3 { let Some((p, f)) = self.rolled(times, 5, |q| q.daily || q.playtime)? else { return Ok(None); }; v.opened = true; if if daily { p.daily } else { p.playtime } { return Ok(Some((p, f))); } self.press(if daily { p.to_daily } else { p.to_playtime })?; self.rest(350)?; }
        Ok(None)
    }

    fn claim_daily(&mut self, v: &mut RewardVisit, times: &mut Times) -> Way<()> {
        let clear = |q: &RewardPage| q.daily && (q.claimed || q.claim.is_some()); let (mut day, mut asked) = (0, 0);
        let mut found = self.to_page(v, times, true)?; if found.as_ref().is_some_and(|(p, _)| !clear(p)) { found = self.rolled(times, 5, clear)?; }
        loop {
            let Some((p, _)) = found else { return Ok(()); }; if p.day > 0 && (day == 0 || !p.claimed) { day = p.day; }
            if p.claimed { v.daily = true; v.resets = p.resets; if asked > 0 { v.day = if day > 0 { day } else { -1 }; } return Ok(()); }
            let Some(at) = p.claim.filter(|_| asked < 2) else { return Ok(()); }; self.press(at)?; asked += 1; self.rest(350)?;
            found = self.rolled(times, 6, |q| q.claimed)?; if found.is_none() { found = self.rolled(times, 5, clear)?; }
        }
    }

    fn claim_playtime(&mut self, v: &mut RewardVisit, times: &mut Times) -> Way<()> {
        let Some((page, f)) = self.to_page(v, times, false)? else { return Ok(()); }; let mid = page.middle;
        // The list stays where it was left, so first to its top.
        self.turn(mid, 20)?; self.rest(400)?; let rows = self.lines(times, f, true)?;
        for n in 0..5 { if most(times.iter().map(|t| t.0)).is_some() { break; } let s = self.glance()?; self.today(times, &s.game, f, n); }
        let Some(mut rows) = rows else { return Ok(()); }; let (mut state, mut pressed, mut none) = ([Is::Open; 9], [0; 9], [0; 9]); let (mut asked, mut odd, mut before, mut same): (Option<usize>, u32, Option<usize>, u32) = (None, 0, None, 0);
        for _ in 0..60 {
            for r in &rows {
                if r.stamped { if asked == Some(r.number) { v.took.push(NAMES[r.number]); asked = None; odd = 0; } state[r.number] = Is::Stamped; }
                // The rows stand in the order of their time. When one is not reached yet, the ones below are not either. That takes two looks, because something may lie over the button.
                else if !r.button && asked != Some(r.number) { none[r.number] += 1; if none[r.number] > 1 { for n in r.number..9 { if state[n] == Is::Open && asked != Some(n) { state[n] = Is::Left; } } } }
            }
            // First the one that was pressed: only its stamp tells that it is claimed.
            let Some(next) = asked.or_else(|| state.iter().position(|s| *s == Is::Open)) else { break; };
            let Some(row) = rows.iter().position(|r| r.number == next) else {
                // Out of sight. The game moves the list by itself too: after a press at its lower end it went up by one row. One notch is about one row.
                let Some(first) = rows.first() else { return Ok(()); }; same = if before == Some(first.number) { same + 1 } else { 0 }; before = Some(first.number); if same > 2 { state[next] = Is::Left; asked = None; same = 0; continue; }
                let too = FIRST + NEXT * (first.number as f64 - next as f64) - first.y - 16.0; let mut notches = (too / 100.0).ceil() as i32; if notches == 0 { notches = if next < first.number { 1 } else { -1 }; }
                self.turn(mid, notches)?; self.rest(400)?; match self.lines(times, f, false)? { Some(r) => rows = r, None => return Ok(()) } continue;
            };
            same = 0; before = None;
            let Some(at) = rows[row].claim else {
                // Sparks of the fight fly over the window and cover a word for a moment.
                odd += 1; if odd > 4 { state[next] = Is::Left; asked = None; odd = 0; continue; } self.rest(200)?; match self.lines(times, f, false)? { Some(r) => rows = r, None => return Ok(()) } continue;
            };
            // A game that does not answer to two presses does not answer to the next ones either.
            pressed[next] += 1; if pressed[next] > 2 { break; } self.press(at)?; asked = Some(next); odd = 0;
            if self.stamp(&mut rows, row, f, mid)? { v.took.push(NAMES[next]); state[next] = Is::Stamped; asked = None; } else { match self.lines(times, f, false)? { Some(r) => rows = r, None => return Ok(()) } }
        }
        v.playtime = state.iter().all(|s| *s == Is::Stamped); v.took.sort_by_key(|n| NAMES.iter().position(|o| o == n)); Ok(())
    }
    /// The visible lines of the list, as soon as they can be read, or None.
    fn lines(&mut self, times: &mut Times, f: Fit, top: bool) -> Way<Option<Vec<RewardRow>>> {
        for n in 0..6 {
            if n > 0 { self.rest(250)?; }
            // Only the list is read again, because that is much faster than the whole window. A window that is gone shows no names there.
            let s = self.glance()?; if top { self.today(times, &s.game, f, n); } let look = self.peeks; self.peeks += 1; let found = rows(self.reader, &s, f, vec![], look); if found.is_some() { return Ok(found); }
        }
        Ok(None)
    }
    /// Reads the line "Played today" alone.
    fn today(&mut self, times: &mut Times, game: &Picture, f: Fit, look: usize) { if let Some(t) = played(&written(self.reader, game, f, 670.0, 367.0, 1250.0, [1.0, 1.5, 2.0, 1.25][look % 4])) { times.push((Some(t.0), t.1)); } }
    /// After a press: waits up to three seconds for the red stamp. That is seen by its color, without reading. False when it does not come, or when the list moves: then the lines have to be read again.
    fn stamp(&mut self, rows: &mut [RewardRow], row: usize, f: Fit, mid: At) -> Way<bool> {
        let (y, others, mut moved) = (rows[row].y, rows.len() - 1, 0);
        for n in 0..14 {
            self.rest(200)?; let s = self.glance()?;
            // The names of the others still stand where they were. A spark may cover one of them.
            if rows.iter().enumerate().filter(|(i, r)| *i != row && alike(&r.label, &shades(&s.game, f, 752.0, r.y, 792.0))).count() < others.saturating_sub(1).max(1) { moved += 1; if moved > 1 { return Ok(false); } continue; }
            moved = 0;
            if stamped(&s.game, f, y) && share(&s.game, f, [1122.0, y - 26.0, 1232.0, y + 26.0], brown) < 0.4 {
                let r = &mut rows[row]; r.stamped = true; r.button = false; r.claim = None; r.label = shades(&s.game, f, 752.0, y, 792.0);
                // A button that still looks the same still says "Claim". What looks different is read again.
                for (i, r) in rows.iter_mut().enumerate() { if i != row && r.claim.is_some() && !alike(&r.face, &shades(&s.game, f, 1140.0, r.y, 1214.0)) { r.claim = None; } }
                return Ok(true);
            }
            // A button below the mouse may look different.
            if n == 8 { self.turn(mid, 0)?; }
        }
        Ok(false)
    }
}
/// How light one line of the window is between two places, point by point.
fn shades(game: &Picture, f: Fit, left: f64, y: f64, right: f64) -> Vec<u8> {
    let mut all = vec![]; let mut v = y - 14.0; while v < y + 14.0 { let mut u = left; while u < right { let (a, b) = ((f.x + u * f.one) as i32, (f.y + v * f.one) as i32); all.push(if inside(game, a, b) { let c = rgb(game, a, b); ((c.0 + c.1 + c.2) / 3) as u8 } else { 0 }); u += 2.0; } v += 2.0; }
    all
}
fn alike(a: &[u8], b: &[u8]) -> bool { !a.is_empty() && a.len() == b.len() && a.iter().zip(b).map(|(x, y)| x.abs_diff(*y) as f64).sum::<f64>() / (a.len() as f64) < 6.0 }
/// How much of this part of the window has such a color, 0 to 1.
fn share(game: &Picture, f: Fit, [left, top, right, bottom]: [f64; 4], is: impl Fn((i32, i32, i32)) -> bool) -> f64 {
    let (mut all, mut some) = (0, 0); let mut y = top; while y < bottom { let mut x = left; while x < right { all += 1; let (u, v) = ((f.x + x * f.one) as i32, (f.y + y * f.one) as i32); if inside(game, u, v) && is(rgb(game, u, v)) { some += 1; } x += 2.0; } y += 2.0; }
    some as f64 / all as f64
}
/// The red stamp is at this place.
fn stamped(game: &Picture, f: Fit, y: f64) -> bool { share(game, f, [1122.0, y - 26.0, 1232.0, y + 26.0], |(r, g, b)| r > 140 && (g as f64) < r as f64 * 0.45 && (b as f64) < r as f64 * 0.45) > 0.08 }

/// The words in this part of the picture, read from a larger copy.
fn enlarged(reader: &mut dyn Words, game: &Picture, large: f64, left: f64, top: f64, right: f64, bottom: f64) -> Vec<Word> {
    let part = corners(left as i32, top as i32, right as i32, bottom as i32).within(game.bounds()); if part.w < 10 || part.h < 10 { return vec![]; }
    let mut all = back(reader.words(&larger(game, part, large)), part, large); for w in &mut all { w.text = w.text.replace("vv", "w"); } all
}
/// The words in the middle of the game.
fn whole(reader: &mut dyn Words, game: &Picture, look: usize) -> Vec<Word> { let (h, mid) = (game.h as f64 / 1040.0, game.w as f64 / 2.0); enlarged(reader, game, [1.5, 1.9, 1.25][look % 3] / h, mid - 460.0 * h, 60.0 * h, mid + 460.0 * h, 1010.0 * h) }

/// A word and its place in the window, as in a game of 1920 x 1040.
struct Written { text: String, left: f64, right: f64, y: f64 }
impl Written { fn x(&self) -> f64 { (self.left + self.right) / 2.0 } }
fn place(all: &[Word], f: Fit) -> Vec<Written> {
    let mut found: Vec<Written> = all.iter().map(|w| Written { text: w.text.clone(), left: (w.at.x as f64 - f.x) / f.one, right: ((w.at.x + w.at.w) as f64 - f.x) / f.one, y: (w.mid().1 - f.y) / f.one }).filter(|w| w.x() > 610.0 && w.x() < 1310.0 && w.text.chars().any(char::is_alphanumeric)).collect(); found.sort_by(|a, b| a.x().total_cmp(&b.x())); found
}
/// One line of the window alone.
fn written(reader: &mut dyn Words, game: &Picture, f: Fit, left: f64, y: f64, right: f64, large: f64) -> Vec<Written> { place(&enlarged(reader, game, large / f.one, f.x + left * f.one, f.y + (y - 23.0) * f.one, f.x + right * f.one, f.y + (y + 23.0) * f.one), f) }
/// Reads the open window "Rewards", and where it is. None when it is not open or not clear. `look`: each number reads at another size.
pub(super) fn read(reader: &mut dyn Words, game: Picture, look: usize) -> Option<(RewardPage, Fit)> {
    let words = whole(reader, &game, look); let s = Sight { game, words }; let f = SCROLL.on(&s)?; let mut p = RewardPage { to_daily: f.at(&s, 878.0, 296.0), to_playtime: f.at(&s, 1042.0, 296.0), middle: f.at(&s, 960.0, 650.0), ..Default::default() };
    // When a line is not clear, it alone is read once more.
    let size = [1.5, 1.0, 2.0][look % 3]; let words = place(&s.words, f); let text = |l: &[&Written]| l.iter().map(|w| w.text.as_str()).collect::<Vec<_>>().join(" "); let line = |y: f64| words.iter().filter(|w| (w.y - y).abs() < 14.0).collect::<Vec<_>>(); let top = text(&line(367.0));
    p.playtime = hit(re!(r"\bPlayed|\bResets"), &top); p.daily = !p.playtime && hit(re!(r"\b(claimed|Come back|tomorrow|Log in|climb|starts over)\b"), &top);
    if p.daily {
        let light = share(&s.game, f, [835.0, 842.0, 1085.0, 894.0], brown); let again; let mut low = line(868.0); if !hit(re!(r"\bClaim Day \d\b|\bNext in \d+:\d\d:\d\d\b"), &text(&low)) { again = written(reader, &s.game, f, 842.0, 868.0, 1078.0, size); low = again.iter().collect(); }
        let button = text(&low); let claim = low.iter().any(|w| w.text == "Claim" && (w.x() - 920.0).abs() < 15.0 && (w.y - 867.0).abs() < 12.0);
        if let Some(d) = caps(re!(r"\bClaim Day ([0-9])\b"), &button).or_else(|| caps(re!(r"\bDay ([0-9]) claimed"), &top)) { p.day = d[1].parse().unwrap_or(0); }
        if claim && light > 0.7 && hit(re!(r"\bClaim Day\b"), &button) { p.claim = Some(f.at(&s, 960.0, 868.0)); }
        let next = caps(re!(r"\bNext in ([0-9]{1,3}):([0-9][0-9]):([0-9][0-9])\b"), &button); if let Some(n) = &next { let n = |i: usize| n[i].parse::<i64>().unwrap_or(0); p.resets = Some(n(1) * HOUR + n(2) * MINUTE); }
        p.claimed = !claim && light < 0.7 && (hit(re!(r"\bclaimed\b"), &top) || hit(re!(r"\bNext in\b"), &button));
    }
    if p.playtime {
        let own: Vec<Written> = line(367.0).into_iter().map(|w| Written { text: w.text.clone(), ..*w }).collect(); let t = played(&own).or_else(|| played(&written(reader, &s.game, f, 670.0, 367.0, 1250.0, size)));
        // Nobody has played longer than the day is old.
        if let Some(t) = t.filter(|t| t.1.is_none_or(|r| t.0 + r <= (24 * 60 + 3) * MINUTE)) { p.played = Some(t.0); p.resets = t.1; }
        let claims = words.iter().filter(|w| w.text == "Claim" && (w.x() - 1177.0).abs() < 20.0).map(|w| w.y).collect(); p.rows = rows(reader, &s, f, claims, look);
    }
    Some((p, f))
}
/// The line "Played today: 4h 3m, Resets in 19h 56m": both times. It stands in the middle, and its words close together. So a word that was overlooked leaves a gap, and then the line counts as not clear.
fn played(l: &[Written]) -> Option<(Span, Option<Span>)> {
    let (today, resets) = (l.iter().position(|w| w.text.starts_with("today"))?, l.iter().position(|w| w.text == "Resets")?); if today != 1 || l[0].text != "Played" || !(3..=4).contains(&resets) || l.len() < resets + 3 || l.len() > resets + 4 || l[resets + 1].text != "in" { return None; }
    if (l[0].left + l[l.len() - 1].right - 1920.0).abs() > 24.0 || l[resets].left - l[resets - 1].right > 72.0 { return None; }
    if (1..l.len()).any(|n| n != resets && l[n].left - l[n - 1].right > 20.0) { return None; }
    Some((span(&l[2..resets])?, span(&l[resets + 2..])))
}
/// "4h 3m", "56m" or "3h" as a time, or None. In small letters an h is sometimes read as 11, and an m as 111 or rn. Of two words the first is hours and the second minutes, so that is no riddle.
fn span(words: &[Written]) -> Option<Span> {
    let all: Vec<String> = words.iter().map(|w| w.text.replace(['O', 'o'], "0").replace(['l', 'I'], "1")).collect(); if all.is_empty() || all.len() > 2 { return None; } let two = all.len() > 1; let n = |m: Option<fancy_regex::Captures>| m.and_then(|m| m[1].parse::<i64>().ok());
    let (h, m) = if two { (n(caps(re!(r"\A([0-9]{1,2}?)(h|11)\z"), &all[0])), n(caps(re!(r"\A([0-9]{1,2}?)(m|[rt]n|111)\z"), &all[1]))) } else { (n(caps(re!(r"\A([0-9]{1,2})h\z"), &all[0])), n(caps(re!(r"\A([0-9]{1,2})(m|[rt]n)\z"), &all[0]))) };
    if if two { h.is_none() || m.is_none() } else { h.is_none() && m.is_none() && !hit(re!(r"\A[0-9]{1,2}s\z"), &all[0]) } { return None; } let (h, m) = (h.unwrap_or(0), m.unwrap_or(0)); (h <= 24 && m <= 59).then_some(h * HOUR + m * MINUTE)
}

/// The visible lines of the list. The nine names stand always in the same order and at the same distance, so two that are read tell where all of them are. `claims`: where the word Claim was read already.
fn rows(reader: &mut dyn Words, s: &Sight, f: Fit, mut claims: Vec<f64>, look: usize) -> Option<Vec<RewardRow>> {
    // The names and the buttons, each alone. The pictures between them would only disturb.
    let mut strip = |left: f64, right: f64, large: f64| place(&enlarged(reader, &s.game, large / f.one, f.x + left * f.one, f.y + 398.0 * f.one, f.x + right * f.one, f.y + 908.0 * f.one), f);
    let names = strip(690.0, 862.0, [2.2, 1.5, 1.7][look % 3]); claims.extend(strip(1112.0, 1242.0, [1.5, 2.0, 1.25][look % 3]).iter().filter(|w| w.text == "Claim" && (w.x() - 1177.0).abs() < 20.0).map(|w| w.y)); let mut downs = vec![];
    for w in &names {
        let Some(unit) = names.iter().find(|o| o.left > w.right && o.left - w.right < 25.0 && (o.y - w.y).abs() < 12.0) else { continue; }; let u = &unit.text;
        let name = w.text.replace(['I', 'l'], "1").replace("()", "0").replace('O', "0") + if u.starts_with("mi") || u.starts_with("rn") { " min" } else if !u.starts_with("ho") { "" } else if w.text == "2" || w.text == "3" { " hours" } else { " hour" };
        let Some(number) = NAMES.iter().position(|n| *n == name) else { continue; }; let down = FIRST + NEXT * number as f64 - unit.y; if down > -12.0 && down < DEEPEST + 12.0 { downs.push(down); }
    }
    // Those that agree. A name that says something else was misread.
    let near = |d: f64| downs.iter().copied().filter(|o| (o - d).abs() < 8.0).collect::<Vec<f64>>(); let mut most: Vec<f64> = vec![]; for d in &downs { let l = near(*d); if l.len() > most.len() { most = l; } } if most.len() < 2 || most.len() * 2 <= downs.len() { return None; }
    let at = most.iter().sum::<f64>() / most.len() as f64; let mut rows = vec![];
    for number in 0..9 {
        let y = FIRST + NEXT * number as f64 - at; if !(432.0..=888.0).contains(&y) { continue; }
        let mut r = RewardRow { number, y, label: shades(&s.game, f, 752.0, y, 792.0), stamped: stamped(&s.game, f, y), button: share(&s.game, f, [1122.0, y - 26.0, 1232.0, y + 26.0], brown) > 0.6, claim: None, face: vec![] };
        if r.button && !r.stamped && claims.iter().any(|c| (c - y).abs() < 14.0) { r.claim = Some(f.at(s, 1177.0, y)); r.face = shades(&s.game, f, 1140.0, y, 1214.0); } rows.push(r);
    }
    (!rows.is_empty()).then_some(rows)
}
