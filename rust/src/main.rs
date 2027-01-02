//! Where the program begins. The only place that puts the real watch, the real macros and the window together.
#![windows_subsystem = "windows"]
#[cfg(not(windows))] fn main() { eprintln!("This program is for Windows."); }
#[cfg(windows)]
fn main() {
    use dao::{contract::Macros, macros::Macro, win::{game, macros, run}, window::brain::OpenMacro}; use std::{sync::{Arc, Mutex}, time::Instant};
    // The app in C# has the same name here: the two never run side by side, or everything would come twice.
    if !run::first() { return; }
    let folder = std::env::current_exe().ok().and_then(|f| f.parent().map(|p| p.to_path_buf())).unwrap_or_default();
    let (watcher, hands) = (Arc::new(game::engine(folder.clone())), Arc::new(Macro::new(game::PROCESS, macros::folder())));
    // No click and no visit lands in a running macro.
    let (m, open, from) = (hands.clone(), Mutex::new(OpenMacro::default()), Instant::now()); watcher.set_busy(move || { let now = m.now(); open.lock().unwrap_or_else(|e| e.into_inner()).look(&now, from.elapsed().as_secs_f64()) });
    if let Err(e) = run::run(watcher, hands, &folder) { run::sorry(&e); }
}
