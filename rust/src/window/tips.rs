//! The tips: what to do, and what to do when something does not work. One page for the whole app, and one for each part.

/// One tip: what to do or what is wrong, and one or two sentences about it. `fix`: it helps when something does not work.
pub struct Tip { pub fix: bool, pub head: &'static str, pub text: &'static str }
const fn todo(head: &'static str, text: &'static str) -> Tip { Tip { fix: false, head, text } }
const fn when(head: &'static str, text: &'static str) -> Tip { Tip { fix: true, head, text } }
pub const USE: &str = "Use it right"; pub const MEND: &str = "If something does not work";
pub const PAGES: [&str; 3] = ["General", "Cultivation", "Macro"];
/// The page on GitHub has the same ones.
pub const ALL: [&[Tip]; 3] = [
    &[
        todo("Rest the mouse on the small i", "It tells what each function does."),
        todo("Keep Roblox open, not minimized", "While you train it may lie behind other windows. The app cannot see a minimized game."),
        todo("Use UI Scale 100% in the game", "From 80% to 120% works too, but 100% is the safest."),
        when("The app reads nothing", "Windows needs English for that. Add it under Settings > Time & language > Language."),
        when("Everything comes twice", "Close Cultivation Watcher. This app does its work."),
        when("No message in Discord", "Press Send a Test on a Discord page. If it fails, copy the webhook link again."),
        when("A key does nothing", "Another program may use it. Choose another one in the settings."),
        when("The PC gets slow", "Turn on Performance Mode in the settings."),
    ],
    &[
        todo("Zoom in", "You should be able to read the gains yourself. From far away the app misses many."),
        todo("Keep Qi and Physique in your toolbar", "When your training stops, Anti AFK presses the one that you trained last."),
        todo("Leave the mouse alone", "Pills, herbs, rewards and cards begin only while you do not play. They stop when you move the mouse."),
        todo("Press Pause when you want to play", "Walking pauses it too. After that it goes back to your training if Anti AFK is on."),
        when("Alerts while you train", "Zoom in and close the menus of the game, or choose a longer time at Alert After."),
        when("Auto Pills takes nothing", "Read what stands beside its switch. It needs Supreme pills in your Medicine Pouch, and under Wait for Boosts only boosts that you really get."),
        when("The boosts cannot be read", "The game has a button for its list only while you have more than five."),
    ],
    &[
        todo("Start from the same place", "Use the same camera, zoom and window size as in the recording. A macro does not see the game."),
        todo("Take your time while you record", "Wait a moment after each click, so that a menu that opens slowly does no harm."),
        todo("Play it once before you repeat it", "Then you see at once whether it hits everything."),
        todo("Type no password while you record", "Everything that you type in Roblox is recorded, also in its chat."),
        when("It clicks beside the button", "Make the game as large as it was, or record again."),
        when("It only waits", "Roblox must be in front, and nothing may cover the place of the next click."),
        when("Clicks are missing", "Some touchpads cannot be recorded. Use a mouse."),
    ],
];
#[cfg(test)]
mod tests { use super::*; #[test] fn short() { for t in ALL.iter().flat_map(|p| p.iter()) { assert!(t.head.len() <= 42 && t.text.len() <= 150, "{}", t.head); for w in ["lchemy", "brew", "Cauldron", "pill is done"] { assert!(!t.text.contains(w) && !t.head.contains(w), "{}", t.head); } } } }
