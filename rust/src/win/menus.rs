//! The real eyes and hands for the visits in `crate::menus`, and the clock of Windows.
use super::{capture::Camera, mouse, reader::Reader};
use crate::menus::{self, At, GardenVisit, PillPlan, PillVisit, RewardVisit, Span, Tour, Word, Words};
use crate::{picture::Picture, rules::{Time, SECOND}};
use std::{thread::sleep, time::Duration};
use windows::Win32::{Foundation::SYSTEMTIME, System::Time::TzSpecificLocalTimeToSystemTime};

impl Words for Reader { fn words(&mut self, p: &Picture) -> Vec<Word> { Reader::words(self, p).unwrap_or_default() } }

struct Real<'a, 'b> { hands: &'a mut mouse::Hands<'b>, camera: &'a mut Camera }
impl menus::Hands for Real<'_, '_> {
    fn look(&mut self) -> Option<Picture> {
        // A picture sometimes comes only a moment later.
        for n in 0..10 { if n > 0 { sleep(Duration::from_millis(150)); } if !self.hands.alone() { return None; } if let Ok(Ok(p)) = self.camera.take() { return Some(p); } } None
    }
    fn press(&mut self, at: At) -> bool { self.hands.press(at) }
    fn turn(&mut self, at: At, notches: i32) -> bool { self.hands.turn(at, notches) }
    fn rest(&mut self, ms: u64) -> bool { self.hands.rest(ms) }
}
/// What every visit in the real game needs. `game`: its window. `wanted`: asked all the time, false ends the visit at once. `pinned`: if the window of this program stays on top.
pub struct Visit<'a> { pub game: isize, pub camera: &'a mut Camera, pub reader: &'a mut Reader, pub wanted: &'a dyn Fn() -> bool, pub pinned: &'a dyn Fn() -> bool }
impl Visit<'_> {
    /// Takes the game to the front, and puts all back afterwards.
    fn stay<T>(self, work: impl FnOnce(&mut dyn menus::Hands, &mut dyn Words) -> Option<T>) -> Option<T> {
        let Visit { game, camera, reader, wanted, pinned } = self; let mut out = None; mouse::stay(game, wanted, pinned, |hands| { out = work(&mut Real { hands, camera }, reader); out.is_some() }); out
    }
    /// Auto Pills. None when the user came back or the game could not be used.
    pub fn take_pills(self, kind: &str, plan: &mut PillPlan) -> Option<PillVisit> { self.stay(|h, r| menus::take_pills(h, r, kind, plan)) }
    /// The herb timer.
    pub fn look_at_garden(self) -> Option<GardenVisit> { self.stay(|h, r| menus::look_at_garden(h, r)) }
    /// The free rewards.
    pub fn claim_rewards(self) -> Option<RewardVisit> { self.stay(|h, r| menus::claim_rewards(h, r)) }
    /// The boosts and the picture of the profile, for the status card and the totals.
    pub fn tour(self) -> Option<Tour> { self.stay(|h, r| menus::tour(h, r)) }
    /// Closes what an earlier visit left open. True when nothing is open any more.
    pub fn close_leftovers(self) -> bool { self.stay(|h, r| Some(menus::close_leftovers(h, r))).unwrap_or(false) }
}

/// How much the local clock is ahead of UTC at this local time, as Windows knows it, with its summer time.
pub fn zone(at: Time) -> Span {
    let (y, m, d) = menus::date(at.div_euclid(menus::DAY)); let s = at.rem_euclid(menus::DAY) / SECOND; let local = SYSTEMTIME { wYear: y as u16, wMonth: m as u16, wDayOfWeek: 0, wDay: d as u16, wHour: (s / 3600) as u16, wMinute: (s / 60 % 60) as u16, wSecond: (s % 60) as u16, wMilliseconds: 0 }; let mut utc = SYSTEMTIME::default();
    if unsafe { TzSpecificLocalTimeToSystemTime(None, &local, &mut utc) }.is_err() { return 0; } let Some(days) = menus::days(utc.wYear as i64, utc.wMonth as u32, utc.wDay as u32) else { return 0; };
    at.div_euclid(SECOND) * SECOND - (days * menus::DAY + (utc.wHour as i64 * 3600 + utc.wMinute as i64 * 60 + utc.wSecond as i64) * SECOND)
}
