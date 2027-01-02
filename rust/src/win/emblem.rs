//! The icon of the window and of the taskbar: someone who cultivates, guarded by swords, in the style of the theme. A dot at its corner says what goes on.
//! The small ones are drawings of their own, with fewer and bolder parts.
use super::{art, gfx::*};
use crate::window::{color::{argb, rgb}, settings::THEMES};
use std::collections::HashMap;
use windows::Win32::UI::WindowsAndMessaging::{DestroyIcon, HICON};

/// Rest: nothing goes on. Runs: a mode does something. Look: something needs the user.
#[derive(Clone, Copy, PartialEq, Eq, Hash, Debug, Default)] pub enum Mood { #[default] Rest, Runs, Look }
const SIZES: [i32; 7] = [16, 20, 24, 32, 40, 48, 256];
pub struct Emblem { now: Option<(usize, Mood, bool)>, since: f64, icons: HashMap<(usize, Mood, bool, i32), HICON> }
impl Default for Emblem { fn default() -> Self { Emblem { now: None, since: 0.0, icons: HashMap::new() } } }
impl Emblem {
    /// True when it looks different now. `still`: it does not beat. `beat`: so many seconds from one red light to the next.
    pub fn tick(&mut self, t: f64, theme: usize, mood: Mood, still: bool, beat: f64) -> bool { if self.now.is_none_or(|n| n.1 != mood) { self.since = t; } let bright = still || mood != Mood::Look || (t - self.since) % beat < beat / 2.0; let now = Some((theme, mood, bright)); if now == self.now { return false; } self.now = now; true }
    /// It stays until `free`, because Windows does not copy it.
    pub fn icon(&mut self, size: i32) -> HICON { let (theme, mood, bright) = self.now.unwrap_or_default(); *self.icons.entry((theme, mood, bright, size)).or_insert_with(|| make(theme, mood, bright, size).icon()) }
    pub fn free(&mut self) { for (_, h) in self.icons.drain() { let _ = unsafe { DestroyIcon(h) }; } }
}
pub fn make(theme: usize, mood: Mood, bright: bool, size: i32) -> Pic {
    let from = SIZES.into_iter().find(|s| *s >= size).unwrap_or(256); let p = art::load(&format!("icon-{}-{from}.png", THEMES[theme].to_lowercase())); let b = if from == size { p } else { p.sized(p.rect(), size, size) }; if mood == Mood::Rest { return b; }
    // The dot, with a dark edge around it so that it can be seen on everything.
    let s = size as f32; let r = (s * 0.13).max(2.6); let x = s - r - s * 0.04; let c = match mood { Mood::Runs => rgb(120, 200, 120), _ if bright => rgb(255, 70, 50), _ => rgb(120, 34, 26) }; { let g = b.graphics(); g.smooth(); g.dot(argb(230, 12, 12, 14), x, x, r + s * 0.04); g.dot(c, x, x, r); g.flush(); } b
}
