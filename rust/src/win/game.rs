//! The real game for the watch, and what the app is made of.
use super::{capture::Camera, http, menus::{zone, Visit}, mouse, reader::Reader, run, Res};
use crate::{engine::{Engine, Menus, World}, gains::{Eyes, Finder}, menus::{profile, GardenVisit, PillPlan, PillVisit, RewardVisit, Tour}, picture::Picture, rules::{Time, View}, watch::Game};
use std::{path::PathBuf, sync::Arc};

pub const PROCESS: &str = "RobloxPlayerBeta";
pub struct Roblox { camera: Camera, reader: Reader, finder: Finder }
impl Roblox { pub fn new() -> Res<Roblox> { Ok(Roblox { camera: Camera::new(PROCESS), reader: Reader::new()?, finder: Finder::default() }) }
    fn visit<'a>(&'a mut self, wanted: &'a dyn Fn() -> bool) -> Visit<'a> { Visit { game: self.camera.window(), camera: &mut self.camera, reader: &mut self.reader, wanted, pinned: &run::pinned } } }
impl Game for Roblox {
    fn now(&self) -> Time { run::local_time() } fn window(&mut self) -> isize { self.camera.window() } fn front(&self) -> isize { mouse::in_front() }
    fn take(&mut self) -> Res<Result<Picture, View>> { self.camera.take() }
    fn gain(&mut self, p: &Picture) -> Option<String> { self.finder.find(&mut self.reader, p) }
    fn text(&mut self, p: &Picture) -> String { self.reader.lines(p).join(" ") }
    fn click(&mut self, wanted: &dyn Fn() -> bool) -> bool { let h = self.window(); mouse::click(h, wanted) }
    fn press(&mut self, at: (f64, f64), wanted: &dyn Fn() -> bool) -> bool { let h = self.window(); mouse::press(h, at, wanted, &run::pinned) }
    fn quiet(&self) -> bool { mouse::quiet() } fn playing(&mut self) -> bool { let h = self.window(); mouse::playing(h) } fn walks(&mut self) -> bool { let h = self.window(); mouse::walks(h) }
}
impl Menus for Roblox {
    fn take_pills(&mut self, kind: &str, plan: &mut PillPlan, wanted: &dyn Fn() -> bool) -> Option<PillVisit> { self.visit(wanted).take_pills(kind, plan) }
    fn garden(&mut self, wanted: &dyn Fn() -> bool) -> Option<GardenVisit> { self.visit(wanted).look_at_garden() } fn rewards(&mut self, wanted: &dyn Fn() -> bool) -> Option<RewardVisit> { self.visit(wanted).claim_rewards() }
    fn tour(&mut self, wanted: &dyn Fn() -> bool) -> Option<Tour> { self.visit(wanted).tour() } fn leftovers(&mut self, wanted: &dyn Fn() -> bool) -> bool { self.visit(wanted).close_leftovers() }
    fn stats(&mut self, p: &Picture) -> (Option<f64>, Option<f64>) { profile::read(&mut self.reader, p) }
}
/// The watch in the real game. `folder`: where the totals are kept.
pub fn engine(folder: PathBuf) -> Engine<Roblox> {
    Engine::new(World { make: Roblox::new, clock: run::local_time, front: mouse::in_front, zone, picture: || Camera::new(PROCESS).take().ok()?.ok(), post: Arc::new(http::post) }, Some(folder))
}
