//! A field for text, drawn by the app itself: with a mark, the clipboard, and dots in place of the letters for the link, which then also cannot be copied out of it.
use super::{gfx::*, ink::{font, ink}};

#[derive(Default)]
pub struct Field { text: Vec<char>, /** Where the keyboard is, and where the mark began. */ at: usize, from: usize, /** So much of the text lies left of the field. */ off: f32, before: Option<Vec<char>>, pub hidden: bool, most: usize, wish: &'static str }
/// What a key did: nothing, it moved, or the text is another one.
#[derive(Clone, Copy, PartialEq, Eq, Debug)] pub enum Did { Nothing, Moved, Changed }
#[derive(Clone, Copy, PartialEq, Eq, Debug)] pub enum Step { Left, Right, WordLeft, WordRight, Home, End }
impl Field {
    /// `most`: so many letters. `wish`: quiet words while it is empty.
    pub fn new(hidden: bool, most: usize, wish: &'static str) -> Field { Field { hidden, most, wish, ..Default::default() } }
    pub fn text(&self) -> String { self.text.iter().collect() }
    /// Another text, without a mark. Nothing happens when it is the same one.
    pub fn set(&mut self, s: &str) { if self.text() != s { self.text = s.chars().collect(); self.at = self.text.len(); self.from = self.at; self.off = 0.0; self.before = None; } }
    pub fn all(&mut self) { self.from = 0; self.at = self.text.len(); }
    pub fn clear_mark(&mut self) { self.from = self.at; }
    fn span(&self) -> (usize, usize) { (self.at.min(self.from), self.at.max(self.from)) }
    pub fn marked(&self) -> bool { self.at != self.from }
    /// What is marked, for the clipboard. Nothing out of a hidden field.
    pub fn copy(&self) -> Option<String> { let (a, b) = self.span(); (a < b && !self.hidden).then(|| self.text[a..b].iter().collect()) }
    /// Puts this in place of what is marked. Line ends and other signs without a shape stay out.
    pub fn put(&mut self, s: &str) -> Did {
        let (a, b) = self.span(); let room = self.most - (self.text.len() - (b - a)).min(self.most); let new: Vec<char> = s.chars().take_while(|c| *c != '\r' && *c != '\n').filter(|c| !c.is_control()).take(room).collect(); if new.is_empty() && a == b { return Did::Nothing; }
        self.before = Some(self.text.clone()); let n = new.len(); self.text.splice(a..b, new); self.at = a + n; self.from = self.at; Did::Changed
    }
    /// Takes away what is marked, or one letter, or a whole word. `back`: the one before, otherwise the next one.
    pub fn erase(&mut self, back: bool, word: bool) -> Did { if !self.marked() { self.go(match (back, word) { (true, false) => Step::Left, (true, true) => Step::WordLeft, (false, false) => Step::Right, _ => Step::WordRight }, true); if !self.marked() { return Did::Nothing; } } self.put("") }
    /// Goes back to the text before, and with the next call forward again.
    pub fn undo(&mut self) -> Did { let Some(b) = self.before.take() else { return Did::Nothing; }; self.before = Some(std::mem::replace(&mut self.text, b)); self.at = self.text.len(); self.from = self.at; Did::Changed }
    /// `keep`: Shift is down, so the mark grows.
    pub fn go(&mut self, way: Step, keep: bool) {
        let (a, b) = self.span(); let n = self.text.len(); let word = |i: usize| !self.hidden && !self.text[i].is_whitespace();
        let to = match way {
            Step::Left if a != b && !keep => a, Step::Right if a != b && !keep => b, Step::Left => self.at.saturating_sub(1), Step::Right => (self.at + 1).min(n), Step::Home => 0, Step::End => n,
            // A hidden field does not tell where its words are.
            Step::WordLeft if self.hidden => 0, Step::WordRight if self.hidden => n,
            Step::WordLeft => { let mut i = self.at; while i > 0 && !word(i - 1) { i -= 1; } while i > 0 && word(i - 1) { i -= 1; } i } Step::WordRight => { let mut i = self.at; while i < n && word(i) { i += 1; } while i < n && !word(i) { i += 1; } i }
        }; self.at = to; if !keep { self.from = to; }
    }
    fn x(&self, n: usize, size: f32) -> f32 { if self.hidden { n as f32 * dot(size) } else { let s: String = self.text[..n].iter().collect(); font(size, false).wide(&s) } }
    /// The letter that begins nearest to this place. `keep`: the mark grows.
    pub fn point(&mut self, x: f32, size: f32, keep: bool) { let x = x + self.off; self.at = (0..=self.text.len()).min_by(|a, b| (self.x(*a, size) - x).abs().total_cmp(&(self.x(*b, size) - x).abs())).unwrap_or(0); if !keep { self.from = self.at; } }
    /// Draws it into a box of w by h, and tells where the line of the keyboard stands.
    pub fn draw(&mut self, g: &Graphics, w: f32, h: f32, size: f32, focus: bool) -> f32 {
        // The line of the keyboard is always seen, and hidden letters are never cut in half.
        let here = self.x(self.at, size); let room = if self.hidden { w - w % dot(size) } else { w } - 2.0; if here - self.off > room { self.off = here - room; } if here < self.off { self.off = here; } let end = self.x(self.text.len(), size); self.off = self.off.min((end - room).max(0.0)); if !focus { self.off = 0.0; }
        let (i, mid) = (ink(), h / 2.0); let was = g.save(); g.clip(rc(0.0, 0.0, if self.hidden { w - w % dot(size) } else { w }, h)); if self.text.is_empty() { super::ink::say(g, self.wish, size, i.dim, 1.0, mid, 0.0); }
        let (a, b) = self.span(); if focus && a < b { let (x1, x2) = (self.x(a, size) - self.off, self.x(b, size) - self.off); g.slab(super::ink::cult().fade(0.45), x1, 1.0, x2 - x1, h - 2.0); }
        if self.hidden { for n in 0..self.text.len() { let x = self.x(n, size) - self.off; if x > -size && x < w { g.dot(i.text, x + dot(size) / 2.0, mid + 0.5, size * 0.2); } } } else { super::ink::say(g, &self.text(), size, i.text, -self.off, mid, 0.0); } g.restore(was); (here - self.off).max(0.0)
    }
}
fn dot(size: f32) -> f32 { (size * 0.52).round().max(3.0) }

#[cfg(test)]
mod tests {
    use super::*;
    #[test] fn typing() {
        let mut f = Field::new(false, 10, ""); assert_eq!(f.put("Farm Loop\r\nsecond row"), Did::Changed); assert_eq!(f.text(), "Farm Loop"); f.go(Step::WordLeft, true); assert_eq!(f.copy().as_deref(), Some("Loop")); f.put("Hut and more"); assert_eq!(f.text(), "Farm Hut a", "never longer than it may be"); assert_eq!(f.put("x"), Did::Nothing); f.erase(true, false); f.erase(true, true); assert_eq!(f.text(), "Farm "); f.undo(); assert_eq!(f.text(), "Farm Hut "); f.undo(); assert_eq!(f.text(), "Farm ");
        f.go(Step::Home, false); f.erase(false, false); assert_eq!(f.text(), "arm "); f.all(); assert!(f.marked()); f.go(Step::Left, false); assert_eq!((f.at, f.marked()), (0, false)); assert_eq!(f.erase(true, false), Did::Nothing); f.all(); f.put("ä"); assert_eq!(f.text(), "ä");
        let mut f = Field::new(true, 1000, ""); f.put("secret one"); f.all(); assert_eq!(f.copy(), None, "a hidden text cannot be copied"); f.go(Step::End, false); f.go(Step::WordLeft, false); assert_eq!(f.at, 0, "nor tells it where its words are");
    }
}
