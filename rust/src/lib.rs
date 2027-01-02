//! Dao Protector Lite. The rules know nothing about Windows, so they are tested anywhere.
pub mod contract;
pub mod discord;
pub mod engine;
pub mod gains;
pub mod macros;
pub mod menus;
pub mod picture;
pub mod popups;
pub mod rules;
pub mod toolbar;
pub mod watch;
pub mod window;
#[cfg(windows)]
pub mod win;
