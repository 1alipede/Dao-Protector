//! Everything that touches Windows. It reads only the picture of the game and sends normal clicks and keys.
pub mod art;
pub mod capture;
pub mod game;
pub mod http;
pub mod macros;
pub mod emblem;
pub mod gfx;
pub mod ink;
pub mod layer;
pub mod look;
pub mod menus;
pub mod mouse;
pub mod parts;
pub mod reader;
pub mod run;
pub mod secret;
pub mod typing;
pub mod window;
use windows::Win32::Foundation::HWND;
pub fn hwnd(h: isize) -> HWND { HWND(h as *mut _) }
/// Any problem as one sentence.
pub type Res<T> = Result<T, String>;
pub fn say(e: windows::core::Error) -> String { format!("{} ({:#010x})", e.message(), e.code().0) }
