//! All that a theme has to know to draw what moves. The window fills it before each picture.
use super::color::{Color, BLACK};

/// What goes on in the open mode. Off: nothing. Seek: it looks for something. Run: gains come. Pause: it waits for the user. Stop: something is wrong.
/// Play and Tape: a macro is played or recorded. Done: all rounds are over.
#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)] pub enum Act { #[default] Off, Seek, Run, Pause, Stop, Play, Tape, Done }

#[derive(Clone, Debug)]
pub struct Scene {
    /// `mode`: 0 cultivation, 2 macros. `k`: the scale. `still`: Performance Mode, nothing moves.
    pub mode: usize, pub k: f32, pub still: bool, pub setup: bool, pub mini: bool, pub act: Act,
    /// Qi is trained and not Physique.
    pub cold: bool,
    /// Cultivation: 1 right after a gain, 0 when the alert goes out. While it is paused by the user, how much of the pause is left.
    pub level: f64,
    /// Cultivation: the seconds from a gain to the alert, for which `level` goes from 1 to 0.
    pub wait: i32,
    /// Seconds, for everything that moves by itself. It stands still in Performance Mode.
    pub turn: f64,
    /// 1 right after a gain or a round, and 0 a second later.
    pub flash: f64,
    /// Macros: how much of this round is over, 0 to 1. `round` of `rounds`; `rounds` is 0 when it repeats without an end. `ms`: how long the recording is.
    pub swept: f64, pub round: i32, pub rounds: i32, pub ms: i64,
    /// How many macros there are, and which one is chosen, from 0. -1: none.
    pub macros: i32, pub chosen: i32,
    /// The words: one large, one small, and sometimes a third. `color`: the color of the large one. `alarm`: the small one is part of an alarm.
    pub big: String, pub small: String, pub third: String, pub color: Color, pub alarm: bool,
    /// The color of what goes on.
    pub mood: Color,
}
impl Default for Scene {
    fn default() -> Self { Scene { mode: 0, k: 1.0, still: false, setup: false, mini: false, act: Act::Off, cold: false, level: 1.0, wait: 60, turn: 0.0, flash: 0.0, swept: 0.0, round: 0, rounds: 0, ms: 0, macros: 0, chosen: -1, big: String::new(), small: String::new(), third: String::new(), color: BLACK, alarm: false, mood: BLACK } }
}
impl Scene {
    /// A quiet beat between 0 and 1. `fast`: how quick, 1.6 is calm and 5 an alarm.
    pub fn beat(&self, fast: f64) -> f64 { if self.still || self.act == Act::Stop && self.mode != 0 { 0.6 } else { 0.5 + 0.5 * (self.turn * fast).sin() } }
}
