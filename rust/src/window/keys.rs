//! Which keys may be a hotkey, what they are called, and how they stand in settings.txt: as .NET writes them, so that both apps read the same file.

/// The code of Windows in the lower half, and Shift, Ctrl and Alt above it.
pub type Key = u32;
pub const SHIFT: Key = 0x10000; pub const CONTROL: Key = 0x20000; pub const ALT: Key = 0x40000;
pub const NONE: Key = 0;
pub const F1: Key = 0x70; pub const F4: Key = 0x73; pub const F5: Key = 0x74; pub const F6: Key = 0x75; pub const F7: Key = 0x76; pub const F8: Key = 0x77; pub const F9: Key = 0x78; pub const F10: Key = 0x79; pub const F12: Key = 0x7B; pub const F24: Key = 0x87;
pub const TAB: Key = 9; pub const ENTER: Key = 13; pub const ESCAPE: Key = 27; pub const SPACE: Key = 32; pub const PAGE_UP: Key = 33; pub const PAGE_DOWN: Key = 34; pub const END: Key = 35; pub const HOME: Key = 36; pub const LEFT: Key = 37; pub const UP: Key = 38; pub const RIGHT: Key = 39; pub const DOWN: Key = 40; pub const DELETE: Key = 46;
/// The key without Shift, Ctrl and Alt.
pub const fn code(k: Key) -> u32 { k & 0xffff }

const SPECIAL: [(u32, &str); 12] = [(45, "Insert"), (HOME, "Home"), (END, "End"), (PAGE_UP, "Page Up"), (PAGE_DOWN, "Page Down"), (19, "Pause"), (145, "Scroll Lock"), (106, "Numpad *"), (107, "Numpad +"), (109, "Numpad -"), (110, "Numpad ."), (111, "Numpad /")];
/// What a key is called in the window.
pub fn name(key: Key) -> String {
    let k = code(key); let s = match SPECIAL.iter().find(|s| s.0 == k) { Some(s) => s.1.to_string(), None => match k { 48..=57 => (k as u8 as char).to_string(), 96..=105 => format!("Numpad {}", k - 96), ENTER => "Enter".into(), _ => net_code(k) } };
    format!("{}{}{}{s}", if key & CONTROL != 0 { "Ctrl+" } else { "" }, if key & ALT != 0 { "Alt+" } else { "" }, if key & SHIFT != 0 { "Shift+" } else { "" })
}
/// None when the key may be used, otherwise why not. A hotkey is taken away from every other program.
pub fn refuse(key: Key) -> Option<String> {
    let k = code(key); let typed = matches!(k, 48..=57 | 65..=90); let no = |s: &str| Some(s.to_string());
    if matches!(k, 87 | 65 | 83 | 68 | LEFT..=DOWN) { return no("W, A, S, D and the arrows move you in the game."); }
    if matches!(k, SPACE | ENTER | TAB | ESCAPE) { return Some(name(k) + " is needed in the game."); }
    if k == F12 { return no("Windows keeps F12 for itself."); }
    if key == ALT | F4 { return no("Alt+F4 closes windows."); }
    if typed && key & (CONTROL | ALT) == 0 { return Some(name(key) + " is needed for typing. Add Ctrl or Alt to it."); }
    if typed || matches!(k, F1..=F24 | 96..=105) || SPECIAL.iter().any(|s| s.0 == k) { None } else { no("This key cannot be used. Try one like F8.") }
}

/// The names that .NET has for a key. Where one key has two, the first one here is the one that it writes.
const NET: &[(u32, &str)] = &[
    (0, "None"), (1, "LButton"), (2, "RButton"), (3, "Cancel"), (4, "MButton"), (5, "XButton1"), (6, "XButton2"), (8, "Back"), (9, "Tab"), (10, "LineFeed"), (12, "Clear"), (13, "Return"), (13, "Enter"), (16, "ShiftKey"), (17, "ControlKey"), (18, "Menu"), (19, "Pause"), (20, "Capital"), (20, "CapsLock"),
    (27, "Escape"), (32, "Space"), (33, "PageUp"), (33, "Prior"), (34, "Next"), (34, "PageDown"), (35, "End"), (36, "Home"), (37, "Left"), (38, "Up"), (39, "Right"), (40, "Down"), (41, "Select"), (42, "Print"), (43, "Execute"), (44, "PrintScreen"), (44, "Snapshot"), (45, "Insert"), (46, "Delete"), (47, "Help"),
    (91, "LWin"), (92, "RWin"), (93, "Apps"), (95, "Sleep"), (106, "Multiply"), (107, "Add"), (108, "Separator"), (109, "Subtract"), (110, "Decimal"), (111, "Divide"), (144, "NumLock"), (145, "Scroll"), (160, "LShiftKey"), (161, "RShiftKey"), (162, "LControlKey"), (163, "RControlKey"), (164, "LMenu"), (165, "RMenu"),
];
fn net_code(k: u32) -> String {
    match k { 48..=57 => format!("D{}", k - 48), 65..=90 => (k as u8 as char).to_string(), 96..=105 => format!("NumPad{}", k - 96), F1..=F24 => format!("F{}", k - F1 + 1), _ => NET.iter().find(|n| n.0 == k).map(|n| n.1.to_string()).unwrap_or_else(|| k.to_string()) }
}
/// A key as .NET writes it, for example "F8" or "F8, Shift, Control".
pub fn write(key: Key) -> String { let mut s = net_code(code(key)); for (bit, n) in [(SHIFT, "Shift"), (CONTROL, "Control"), (ALT, "Alt")] { if key & bit != 0 { s += ", "; s += n; } } s }
/// The same, back into a key. None when a part of it is no key.
pub fn read(s: &str) -> Option<Key> {
    let mut all = 0; if s.trim().is_empty() { return None; }
    for part in s.split(',') {
        let p = part.trim(); let after = |from: &str| p.strip_prefix(from).filter(|r| !r.is_empty() && r.len() < 3 && !r.starts_with('0') || *r == "0").and_then(|r| r.parse::<u32>().ok());
        all |= match p { "Shift" => SHIFT, "Control" => CONTROL, "Alt" => ALT, _ => {
            if let Some(n) = NET.iter().find(|n| n.1 == p) { n.0 } else if p.len() == 1 && p.as_bytes()[0].is_ascii_uppercase() { p.as_bytes()[0] as u32 }
            else if let Some(n) = after("F").filter(|n| (1..=24).contains(n)) { F1 + n - 1 } else if let Some(n) = after("D").filter(|n| *n < 10) { 48 + n } else if let Some(n) = after("NumPad").filter(|n| *n < 10) { 96 + n } else { p.parse::<u32>().ok()? }
        } };
    }
    Some(all)
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test] fn names() {
        for (k, want) in [(F8, "F8"), (CONTROL | ALT | SHIFT | PAGE_DOWN, "Ctrl+Alt+Shift+Page Down"), (CONTROL | 65, "Ctrl+A"), (ALT | 49, "Alt+1"), (99, "Numpad 3"), (145, "Scroll Lock"), (106, "Numpad *"), (ENTER, "Enter")] { assert_eq!(name(k), want); }
    }
    #[test] fn in_the_file() {
        for (k, s) in [(F8, "F8"), (SHIFT | F9, "F9, Shift"), (SHIFT | CONTROL | ALT | F5, "F5, Shift, Control, Alt"), (PAGE_DOWN, "Next"), (CONTROL | 49, "D1, Control"), (100, "NumPad4"), (19, "Pause"), (CONTROL | 66, "B, Control")] { assert_eq!(write(k), s); assert_eq!(read(s), Some(k)); }
        assert_eq!(read("PageDown, Control"), Some(CONTROL | PAGE_DOWN)); assert_eq!(read("119"), Some(F8)); for s in ["??", "", "F25", "F0", "f8", "F8 F9"] { assert_eq!(read(s), None, "{s}"); }
    }
    /// Which keys the original takes and which it refuses.
    #[test] fn allowed() {
        for k in [F1, F6, F8, F24, SHIFT | F4, CONTROL | 66, ALT | 49, 45, 100, 145, CONTROL | 72] { assert_eq!(refuse(k), None, "{}", name(k)); }
        for (k, why) in [(87, "move you"), (CONTROL | 65, "move you"), (LEFT, "move you"), (SPACE, "Space is needed"), (ENTER, "Enter is needed"), (F12, "F12"), (ALT | F4, "closes windows"), (66, "typing"), (SHIFT | 66, "typing"), (49, "typing"), (186, "cannot be used"), (8, "cannot be used")] { assert!(refuse(k).is_some_and(|s| s.contains(why)), "{}", name(k)); }
    }
}
