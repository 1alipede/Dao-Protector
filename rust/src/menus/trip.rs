//! Opens the list "Active Effects" and the profile in the game, reads and photographs them, and closes them again.
//! It knows where it is only by the words it reads, and presses nothing else than those. A press on a pill in the list would pause it, so it never presses there.
use super::{boosts, brown, corners, inside, larger, pieces, rgb, At, Boost, Boosts, Hands, Word, Words};
use crate::picture::{Picture, Rect};
use std::collections::HashSet;

/// What the status card needs.
pub struct Tour {
    /// The list, or None when it could not be read. `whole`: it was read down to its end.
    pub boosts: Option<Vec<Boost>>, pub whole: bool,
    /// The picture of the profile, for `profile::read` and for Discord, or None.
    pub stats: Option<Picture>,
}
/// The visit for the status card and the totals: reads the boosts and takes a picture of the profile. None when the user came back in the middle. What was open then is used the next time.
pub fn tour(hands: &mut dyn Hands, reader: &mut dyn Words) -> Option<Tour> { Trip::new(hands, reader).go().ok() }
/// One visit for windows that an earlier one has left open, and closes them. True when nothing is open any more.
pub fn close_leftovers(hands: &mut dyn Hands, reader: &mut dyn Words) -> bool { Trip::new(hands, reader).clear().unwrap_or(false) }

/// The user is back, or the game is not in front. Nothing is pressed after that.
#[derive(Debug)] pub(super) struct Back;
pub(super) type Way<T> = Result<T, Back>;

/// Where the words of a menu stand in a game of 1920 x 1040, each with its middle. A word is often misread, so a menu is known by several, and they also tell its size and place. `least`: so many of them have to fit.
pub(super) struct Plan { pub least: usize, pub words: &'static [(&'static str, f64, f64)] }
/// The size and the place of a menu.
#[derive(Clone, Copy, Debug)] pub(super) struct Fit { pub one: f64, pub x: f64, pub y: f64 }
impl Fit { pub fn at(&self, s: &Sight, x: f64, y: f64) -> At { s.at(self.x + self.one * x, self.y + self.one * y) } }
impl Plan {
    /// None when this menu is not open.
    pub fn on(&self, s: &Sight) -> Option<Fit> {
        let found: Vec<(&str, f64, f64, f64, f64)> = s.words.iter().filter_map(|w| { let t = w.text.trim_matches(['.', ',', ':', '\'', '|']); let p = self.words.iter().find(|p| p.0 == t)?; let (x, y) = w.mid(); Some((p.0, x, y, p.1, p.2)) }).collect();
        let (mut best, mut most) = (None, self.least - 1);
        for a in &found { for b in &found {
            let far = (b.3 - a.3).abs() + (b.4 - a.4).abs(); if far < 90.0 || a.3 > b.3 { continue; } let one = ((b.1 - a.1).abs() + (b.2 - a.2).abs()) / far; if !(0.3..=4.0).contains(&one) { continue; }
            let f = Fit { one, x: a.1 - one * a.3, y: a.2 - one * a.4 }; let count = found.iter().filter(|w| (f.x + one * w.3 - w.1).abs() < 10.0 * one && (f.y + one * w.4 - w.2).abs() < 8.0 * one).map(|w| w.0).collect::<HashSet<_>>().len(); if count > most { most = count; best = Some(f); }
        } }
        best
    }
}
pub(super) const MENU: Plan = Plan { least: 2, words: &[("Character", 764.0, 865.0), ("Journey", 894.0, 868.0), ("World", 1025.0, 865.0), ("Settings", 1156.0, 868.0)] };
pub(super) const HEXES: Plan = Plan { least: 3, words: &[("Inventory", 961.0, 419.0), ("Quests", 802.0, 508.0), ("Skills", 1118.0, 506.0), ("Profile", 802.0, 691.0), ("Paths", 1118.0, 689.0), ("Gear", 960.0, 781.0)] };
pub(super) const PAGE: Plan = Plan { least: 4, words: &[("STATS", 963.0, 348.0), ("Spirit", 822.0, 465.0), ("Stones", 881.0, 462.0), ("Jade", 1052.0, 464.0), ("Reputation", 964.0, 541.0), ("TALENT", 961.0, 634.0), ("Aptitude", 766.0, 671.0), ("Equipped", 769.0, 701.0), ("Level", 820.0, 728.0)] };

/// One look and its words.
pub(super) struct Sight { pub game: Picture, pub words: Vec<Word> }
impl Sight {
    pub fn at(&self, x: f64, y: f64) -> At { (x / self.game.w as f64, y / self.game.h as f64) }
    /// The middle of the title "Active Effects", or None.
    pub fn title(&self) -> Option<(f64, f64)> { self.head().map(|r| ((r.x + r.w / 2) as f64, (r.y + r.h / 2) as f64)) }
    /// How large the list "Active Effects" is. 1: as in a game of 1040 points with a UI Scale of 100 percent. Its title grows and shrinks with it.
    pub fn one(&self) -> f64 { self.head().map_or(1.0, |r| r.w as f64 / 121.0) }
    fn head(&self) -> Option<Rect> {
        let word = |t: &str| self.words.iter().find(|w| w.text == t).map(|w| w.at);
        match (word("Active"), word("Effects")) { (Some(a), Some(b)) if (a.y - b.y).abs() <= a.h && b.x >= a.x + a.w => Some(corners(a.x, a.y, b.x + b.w, a.y + a.h)), _ => boosts::hidden(&self.words) }
    }
    fn brown(&self, x: i32, y: i32) -> bool { inside(&self.game, x, y) && brown(rgb(&self.game, x, y)) }
}
/// The brown button "Close" below the title of the list, or None.
pub(super) fn close(s: &Sight) -> Option<At> {
    let Some(title) = s.title() else { return button(s); }; let one = s.one(); let (half, x, mut first) = ((52.0 * one) as i32, title.0 as i32, -1); if x < half || x + half >= s.game.w { return None; }
    for y in title.1 as i32 + (208.0 * one) as i32..s.game.h {
        let all = half + 1; let brown = (0..all).filter(|k| s.brown(x - half + 2 * k, y)).count() as i32;
        if brown * 10 >= all * 6 { if first < 0 { first = y; } } else if first >= 0 { let high = (y - first) as f64; if high > 31.0 * one && high < 83.0 * one { return Some(s.at(x as f64, (first + y) as f64 / 2.0)); } first = -1; }
    }
    button(s)
}
/// That button without the title: the word "Close" in the middle of the game, on brown. None when it is not there. The one in the menu is black.
fn button(s: &Sight) -> Option<At> {
    let (w, h) = (s.game.w as f64, s.game.h as f64);
    s.words.iter().filter(|o| o.text == "Close" && (o.mid().0 - w / 2.0).abs() < 0.02 * w && o.at.y as f64 > 0.5 * h).find(|o| { let (x, y) = o.mid(); [-1.6, -1.3, -1.0, 1.0, 1.3, 1.6].iter().filter(|k| s.brown((x + **k * o.at.w as f64) as i32, (s.game.h - 1).min(y as i32))).count() > 4 }).map(|o| s.at(o.mid().0, o.mid().1))
}
/// "Close" in the middle of the menu, when its page Character is open.
pub(super) fn middle(s: &Sight) -> Option<At> { HEXES.on(s).map(|f| f.at(s, 960.0, 553.0)) }
/// The middle of the open list "Active Effects".
fn center(s: &Sight) -> Option<At> { let (title, close) = (s.title()?, close(s)?); Some((close.0, (title.1 / s.game.h as f64 + close.1) / 2.0)) }

pub(super) struct Trip<'a> {
    pub hands: &'a mut dyn Hands, pub reader: &'a mut dyn Words,
    /// The last list was read down to its end.
    pub whole: bool,
    /// Counts the looks, because each one reads at another size. What is misread at one size is mostly read well at the next.
    pub peeks: usize,
}
impl<'a> Trip<'a> {
    pub fn new(hands: &'a mut dyn Hands, reader: &'a mut dyn Words) -> Self { Trip { hands, reader, whole: false, peeks: 0 } }
    fn go(&mut self) -> Way<Tour> {
        let s = self.see()?; let mut stats = if PAGE.on(&s).is_some() { self.profile()? } else { None };
        let boosts = self.list()?; if stats.is_none() { stats = self.profile()?; } if stats.is_none() { self.shut(|_, s| middle(s))?; } Ok(Tour { boosts, whole: self.whole, stats })
    }

    // ---- Eyes and hands ----

    pub fn press(&mut self, at: At) -> Way<()> { if self.hands.press(at) { Ok(()) } else { Err(Back) } }
    pub fn rest(&mut self, ms: u64) -> Way<()> { if self.hands.rest(ms) { Ok(()) } else { Err(Back) } }
    pub fn turn(&mut self, at: At, notches: i32) -> Way<()> { if self.hands.turn(at, notches) { Ok(()) } else { Err(Back) } }
    /// A look without reading all words of the game.
    pub fn glance(&mut self) -> Way<Sight> { Ok(Sight { game: self.hands.look().ok_or(Back)?, words: vec![] }) }
    pub fn see(&mut self) -> Way<Sight> { let mut s = self.glance()?; s.words = self.read(&s.game); Ok(s) }
    /// The letters of a small window are too small to read, so that is enlarged first.
    fn read(&mut self, b: &Picture) -> Vec<Word> {
        if b.h >= 1000 { return self.reader.words(b); }
        let large = (1300.0 / b.h.max(1) as f64).min(2.5); let mut big = larger(b, b.bounds(), large); let mut all = self.reader.words(&big);
        // What is golden on paper shows best in blue.
        for q in big.data.chunks_exact_mut(4) { let blue = q[0]; q[..3].fill(blue); } all.extend(self.reader.words(&big)); super::back(all, Rect::default(), large)
    }
    /// When the letters are small or very large: reads this part of the picture once more, much larger, and adds the words. `one`: how large what is read there is.
    pub fn closer(&mut self, s: &mut Sight, one: f64, left: f64, top: f64, right: f64, bottom: f64) {
        // When it is much larger, the words of one line run together.
        if one > 0.96 && one < 1.06 { return; } let part = corners(left as i32, top as i32, right as i32, bottom as i32).within(s.game.bounds()); if part.w < 10 || part.h < 10 { return; }
        for height in [2300.0, 3100.0] { let large = (height / 1040.0 / one).min(3000.0 / part.w.max(part.h) as f64); s.words.extend(super::back(self.reader.words(&larger(&s.game, part, large)), part, large)); }
    }
    /// Looks until this is so, for about six seconds. The first menu after the game has loaded took longer than three.
    pub fn wait(&mut self, mut so: impl FnMut(&mut Self, &mut Sight) -> bool) -> Way<bool> { for _ in 0..14 { self.rest(250)?; let mut s = self.see()?; if so(self, &mut s) { return Ok(true); } } Ok(false) }
    /// Looks until this gives something, but only four times. Now and then one look cannot be read, and that must not end the way.
    pub fn sure<T>(&mut self, mut so: impl FnMut(&mut Self, &mut Sight) -> Option<T>) -> Way<Option<T>> { for n in 0..4 { if n > 0 { self.rest(250)?; } let mut s = self.see()?; let found = so(self, &mut s); if found.is_some() { return Ok(found); } } Ok(None) }
    /// `place`: the button that closes it, or None when it is not open. That is believed only after two looks.
    pub fn shut(&mut self, mut place: impl FnMut(&mut Self, &mut Sight) -> Option<At>) -> Way<()> {
        let (mut n, mut gone) = (0, 0);
        while n < 3 {
            let mut s = self.see()?; let Some(at) = place(self, &mut s) else { gone += 1; if gone > 1 { return Ok(()); } self.rest(200)?; continue; }; gone = 0; n += 1;
            // Most of them hang on a tassel. That starts to swing when the mouse arrives, and the game loses a press at that moment.
            self.turn(at, 0)?; self.rest(450)?; self.press(at)?; self.wait(|t, s| place(t, s).is_none_or(|now| (now.0 - at.0).abs() + (now.1 - at.1).abs() > 0.03))?;
        }
        Ok(())
    }

    // ---- The list "Active Effects" ----

    pub fn list(&mut self) -> Way<Option<Vec<Boost>>> {
        self.whole = false; let (mut button, mut open) = (None, false);
        for n in 0..3 { if open || button.is_some() { break; } if n > 0 { self.rest(400)?; } let s = self.see()?; open = close(&s).is_some(); if !open { button = more(&s.game); } }
        if !open { let Some(at) = button else { return Ok(None); }; self.press(at)?; if !self.wait(|_, s| close(s).is_some())? { self.clear()?; return Ok(None); } }
        let Some(mid) = self.center()? else { self.shut(|_, s| close(s))?; return Ok(None); };
        // The list stays where it was left, so first to its top.
        self.turn(mid, 20)?; let (mut pages, mut before, mut same, mut step, mut bad, mut left): (Vec<Vec<Boost>>, Option<String>, _, _, _, _) = (vec![], None, 0, 1, 0, false);
        for _ in 0..24 {
            if same >= 2 { break; } self.rest(300)?; let s = self.see()?; let (page, overlooked) = Boosts::read(self.reader, &s.game); left |= overlooked; let Some(page) = page else { bad += 1; if bad > 2 { break; } continue; };
            // Faster while nearly all of the page before is still there, because each page must share rows with the next one.
            if let Some(old) = pages.last() { let still = page.iter().filter(|b| old.iter().any(|o| o.name == b.name)).count(); step = if still + 1 >= page.len() { 4.min(step + 1) } else if still < 2 { 1.max(step - 1) } else { step }; }
            let now = page.iter().map(|b| b.name.as_str()).collect::<Vec<_>>().join("|"); same = if before.as_ref() == Some(&now) { same + 1 } else { 0 }; before = Some(now); pages.push(page); self.turn(mid, -step)?;
        }
        self.whole = same > 1 && !left;
        // In a small window its title may not be read at once.
        self.shut(|t, s| close(s).or_else(|| { let (x, y, h) = (mid.0 * s.game.w as f64, mid.1 * s.game.h as f64, s.game.h as f64 / 1040.0); t.closer(s, 0.6 * h, x - 110.0 * h, y - 260.0 * h, x + 110.0 * h, y - 90.0 * h); close(s) }))?;
        Ok((!pages.is_empty()).then(|| Boosts::join(&pages)))
    }
    pub fn center(&mut self) -> Way<Option<At>> { self.sure(|_, s| center(s)) }

    // ---- The menu and the profile ----

    /// Opens the menu and its page Character. The menu opens where it was closed.
    pub fn character(&mut self) -> Way<bool> {
        for step in 0..4 {
            // While the menu still moves, or after a bad look, it seems to be another page. So it takes two looks that agree.
            let (mut next, mut there, mut menu, mut same) = (None, false, false, 0);
            self.sure(|_, s| {
                if HEXES.on(s).is_some() { there = true; return Some(()); } let f = MENU.on(s); if f.is_some() != menu { menu = f.is_some(); same = 0; }
                next = match f { Some(f) => Some(f.at(s, 764.0, 865.0)), None => dots(&s.game) }; if next.is_none() { return None; } if step == 0 && !menu { return Some(()); } same += 1; (same > 1).then_some(())
            })?;
            if there { return Ok(true); } let Some(next) = next else { return Ok(false); };
            self.press(next)?; if !self.wait(|_, s| HEXES.on(s).is_some() || !menu && MENU.on(s).is_some())? { return Ok(false); } self.rest(400)?;
        }
        Ok(false)
    }
    fn profile(&mut self) -> Way<Option<Picture>> {
        let s = self.see()?;
        if PAGE.on(&s).is_none() { if !self.character()? { return Ok(None); } let Some(next) = self.sure(|_, s| HEXES.on(s).map(|f| f.at(s, 802.0, 670.0)))? else { return Ok(None); }; self.press(next)?; if !self.wait(|_, s| PAGE.on(s).is_some())? { return Ok(None); } }
        // Until it is unrolled.
        self.rest(700)?;
        let cut = self.sure(|_, s| { let f = PAGE.on(s)?; let r = Rect::new((f.x + 638.0 * f.one) as i32, (f.y + 86.0 * f.one) as i32, (650.0 * f.one) as i32, (925.0 * f.one) as i32).within(s.game.bounds()); Some((r.w > 50 && r.h > 50).then(|| s.game.cut(r))) })?;
        // The X on the tassel.
        self.shut(|_, s| PAGE.on(s).map(|f| f.at(s, 1193.0, 230.0)))?; Ok(cut.flatten())
    }

    /// Closes what is open. True when nothing is open any more.
    pub fn clear(&mut self) -> Way<bool> {
        let (mut n, mut gone) = (0, 0);
        while n < 8 { let mut s = self.see()?; self.magnify(&mut s); let Some(at) = self.out(&s) else { gone += 1; if gone > 1 { return Ok(true); } self.rest(300)?; continue; }; gone = 0; n += 1; self.turn(at, 0)?; self.rest(450)?; self.press(at)?; self.rest(500)?; }
        Ok(false)
    }
    /// The button that closes what is in front, or None when nothing that it knows is open. Never one that does more than that.
    fn out(&self, s: &Sight) -> Option<At> {
        use super::{pouch::{cancel, exit}, reward_trip::{JOURNEY, SCROLL}};
        cancel(s).or_else(|| close(s)).or_else(|| SCROLL.on(s).map(|f| f.at(s, 1276.0, 235.0))).or_else(|| PAGE.on(s).map(|f| f.at(s, 1193.0, 230.0))).or_else(|| JOURNEY.on(s).map(|f| f.at(s, 960.0, 553.0))).or_else(|| exit(s))
            // On its other pages the menu has no such button at that place, so first to the page Character.
            .or_else(|| MENU.on(s).map(|f| f.at(s, 764.0, 865.0)))
    }
}

/// The round button "+9 MORE" at the end of the small icons at the bottom left. The game shows it when there are more than five. Its letters are often misread, so it is known by its shape: a pale disc.
pub(super) fn more(game: &Picture) -> Option<At> {
    let high = game.h as f64; let top = (high * 0.88) as i32; let part = game.cut(Rect::new(0, top, (game.w as f64 * 0.4) as i32, (high * 0.12) as i32)); let (w, c) = (part.w, &part.data);
    for (piece, r) in pieces(w, part.h, |i| c[4 * i + 2] > 225 && c[4 * i + 1] > 215 && c[4 * i] > 190 && c[4 * i + 2] as i32 - c[4 * i] as i32 > 5) {
        // The game shows it at sizes from 60 to 120 percent. Below, the white letters MORE can touch it, so its width counts.
        let wide = r.w as f64; if wide < high * 0.025 || wide > high * 0.075 || (r.h as f64) < wide * 0.7 { continue; }
        // At the largest size the toolbar covers its right part. Then what is left of it is pressed.
        let mut size = wide;
        while size < wide * 1.75 && size < high * 0.075 {
            let half = size / 2.0; let (mx, my) = (r.x as f64 + half, r.y as f64 + half);
            if size >= high * 0.028 {
                let inside = piece.iter().filter(|at| { let (x, y) = ((**at as i32 % w) as f64 + 0.5 - mx, (**at as i32 / w) as f64 + 0.5 - my); x * x + y * y <= half * half * 1.08 }).count() as f64;
                let room = if size > wide { (0..size.ceil() as i32).flat_map(|y| (0..r.w).map(move |x| (x as f64 + 0.5 - half, y as f64 + 0.5 - half))).filter(|(x, y)| x * x + y * y <= half * half).count() as f64 } else { (wide * wide * 0.785).floor() };
                // A square of the toolbar has corners.
                if inside > room * if size > wide { 0.6 } else { 0.51 } && inside > piece.len() as f64 * 0.93 { return Some(((r.x as f64 + wide / 2.0) / game.w as f64, (top as f64 + my) / high)); }
            }
            size += (wide * 0.05).max(1.0);
        }
    }
    None
}
/// The button of the menu in the bar at the top: six white dots around a seventh. None when it is not there.
pub(super) fn dots(game: &Picture) -> Option<At> {
    let part = game.cut(Rect::new(0, 0, 700, 160)); let (w, c) = (part.w, &part.data);
    let dots: Vec<(f64, f64)> = pieces(w, part.h, |i| c[4 * i] > 190 && c[4 * i + 1] > 190 && c[4 * i + 2] > 190).into_iter().filter(|(p, r)| (4..=24).contains(&r.w) && (r.w - r.h).abs() <= 2 && p.len() as f64 > (r.w * r.h) as f64 * 0.6)
        .map(|(p, _)| { let n = p.len() as f64; (p.iter().map(|i| (*i as i32 % w) as f64).sum::<f64>() / n, p.iter().map(|i| (*i as i32 / w) as f64).sum::<f64>() / n) }).collect();
    dots.iter().find(|m| { let mut far: Vec<f64> = dots.iter().map(|p| ((p.0 - m.0).powi(2) + (p.1 - m.1).powi(2)).sqrt()).filter(|d| *d > 0.0).collect(); far.sort_by(f64::total_cmp); far.len() >= 6 && far[0] > 5.0 && far[5] < 40.0 && far[5] < far[0] * 1.3 }).map(|m| ((m.0 + 0.5) / game.w as f64, (m.1 + 0.5) / game.h as f64))
}
