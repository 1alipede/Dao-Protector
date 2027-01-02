//! The boosts for the page Watch: what the last list "Active Effects" said, and what has run out since then.
use super::{Boost, Boosts, Running, Span, LONG_AGO};
use crate::contract::PillWishes;
use crate::rules::{Time, MINUTE};
use std::collections::HashMap;

#[derive(Default)] pub struct Signs { all: Option<(Time, Vec<Boost>)>, ends: HashMap<String, Time> }
impl Signs {
    /// Older news is no news. The status card can come as rarely as every three hours.
    const OLD: Span = (super::Report::MOST + 10) * MINUTE;
    /// A whole list was read.
    pub fn read(&mut self, now: Time, list: &[Boost]) { self.all = Some((now, list.to_vec())); for (kind, name) in [("Qi", "Refined Qi Pill"), ("Physique", "Refined Body Pill")] { self.took(now, kind, Boosts::pill(list, name)); } }
    /// What works of this kind now, or None for none.
    pub fn took(&mut self, now: Time, kind: &str, pill: Option<Running>) { let end = pill.filter(|p| !p.paused && p.times > 0.0).map_or(LONG_AGO, |p| now + p.left); self.ends.insert(kind.into(), end); }
    /// Server 2x, Blessing, Mandate and Territory for what is trained. None: nobody knows.
    pub fn on(&self, now: Time, kind: Option<&str>) -> [Option<bool>; 4] {
        let (Some((at, all)), Some(kind)) = (&self.all, kind) else { return [None; 4]; }; if (now - at).abs() > Self::OLD { return [None; 4]; }
        let left: Vec<Boost> = all.iter().filter(|b| b.left.is_none_or(|l| at + l > now)).cloned().collect();
        std::array::from_fn(|n| Some(Boosts::missing(&left, kind, PillWishes { server: n == 0, blessing: n == 1, mandate: n == 2, territory: n == 3, ..Default::default() }).is_empty()))
    }
    /// How long the pill of this kind still works, or None.
    pub fn pill(&self, now: Time, kind: Option<&str>) -> Option<Span> { self.ends.get(kind?).map(|end| end - now).filter(|t| *t > 0) }
}
