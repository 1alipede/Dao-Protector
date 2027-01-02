//! Looks at the game for a minute and says what it sees. It presses nothing, sends nothing and saves no picture.
#[cfg(not(windows))] fn main() {}
#[cfg(windows)]
fn main() {
    use dao::{popups::Steady, toolbar, watch::Game, win::game::Roblox};
    use std::{fmt::Write, io::Read, time::{Duration, Instant}};
    use windows::Win32::{Foundation::FILETIME, System::Threading::{GetCurrentProcess, GetProcessTimes}, UI::HiDpi::{SetProcessDpiAwarenessContext, DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2}};
    let _ = unsafe { SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2) };
    let busy = || { let mut t = [FILETIME::default(); 4]; let [a, b, c, d] = &mut t; let _ = unsafe { GetProcessTimes(GetCurrentProcess(), a, b, c, d) }; [t[2], t[3]].iter().map(|f| ((f.dwHighDateTime as u64) << 32 | f.dwLowDateTime as u64) as f64 / 1e7).sum::<f64>() };
    let mut log = String::new(); let mut say = |s: String| { println!("{s}"); let _ = writeln!(log, "{s}"); };
    say("Dao Protector, Rust look test. It only looks: no clicks, no keys, no messages.".into()); say("Open Tale of Cultivation and train. This takes one minute.\n".into());
    match Roblox::new() {
        Err(e) => say(format!("PROBLEM: {e}")),
        Ok(mut g) => {
            let (mut steady, mut seen, mut looks, mut took) = (Steady::default(), 0, 0, 0.0); let (start, before) = (Instant::now(), busy());
            while start.elapsed() < Duration::from_secs(60) {
                let t = Instant::now(); let line = match g.take() {
                    Err(e) => format!("PROBLEM: {e}"), Ok(Err(v)) => format!("No picture: {v:?}"),
                    Ok(Ok(p)) => { looks += 1; let got = g.gain(&p); if let Some(l) = &got { seen += 1; steady.add(l); } let s: Vec<String> = ["Physique", "Qi"].iter().map(|k| format!("{k} {:?}", toolbar::find(&p, k).is)).collect(); format!("{}x{}  read: {}  shown: {}  toolbar: {}", p.w, p.h, got.as_deref().unwrap_or("-"), steady.gain.as_deref().unwrap_or("-"), s.join(", ")) }
                };
                let ms = t.elapsed().as_secs_f64() * 1000.0; took += ms; say(format!("{:>3} s  {line}  ({ms:.0} ms)", start.elapsed().as_secs())); std::thread::sleep(Duration::from_millis(1000));
            }
            let all = start.elapsed().as_secs_f64(); say(format!("\nLooks with a picture: {looks}. With a gain: {seen}. Each look: {:.0} ms on average.\nProcessor: {:.1} percent of one core.", took / (looks.max(1)) as f64, 100.0 * (busy() - before) / all));
        }
    }
    let name = "look test result.txt"; println!("\n{}", if std::fs::write(name, log).is_ok() { format!("Saved as \"{name}\" beside this program. Press Enter to close.") } else { "Press Enter to close.".into() }); let _ = std::io::stdin().read(&mut [0u8]);
}
