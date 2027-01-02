//! The folder with the saved macros: one text file for each, named like the macro.
use super::{lock, safely, track::{Bad, Track}};
use crate::contract::MacroInfo;
use std::{cmp::Ordering, fs::{self, File}, io::{self, BufWriter}, path::{Path, PathBuf}, sync::{atomic::{AtomicBool, AtomicU64, Ordering::SeqCst}, Arc, Mutex}, thread, time::{Duration, Instant, SystemTime}};

/// What only Windows can do with files and names. The tests have pretend ones.
pub trait Ways: Send + Sync {
    /// What a key is called, by its place on the keyboard, or "".
    fn key_name(&self, code: i32) -> String;
    /// Which name comes first for a person: "Macro 2" before "Macro 10".
    fn order(&self, a: &str, b: &str) -> Ordering;
    /// Opens a file for reading. Nobody writes into it meanwhile.
    fn open(&self, path: &Path) -> io::Result<File>;
    /// Gives a file another name, and never replaces one.
    fn rename(&self, from: &Path, to: &Path) -> io::Result<()>;
    /// Puts a file into the Recycle Bin. Windows may ask the user something here.
    fn bin(&self, path: &Path) -> bool;
}

/// `size` None: it is read again the next time.
struct Entry { name: String, path: PathBuf, size: Option<u64>, time: Option<SystemTime>, info: Option<MacroInfo> }

const NAME_MOST: usize = 40;
const NONE: &str = "There is no macro with this name.";
const CANNOT_WRITE: &str = "The app cannot write into its folder \"macros\". Put the app into a folder of your own, such as Documents.";
const NOT_SAVED: &str = "The recording is not saved yet. Is the disk full, or the folder \"macros\" gone? The app tries again when you record and when it closes.";

pub struct Shelf { folder: PathBuf, ways: Arc<dyn Ways>, entries: Mutex<Vec<Entry>>, all: Mutex<Vec<MacroInfo>>, since: Instant, looked: AtomicU64, looking: AtomicBool }
impl Shelf {
    pub fn new(folder: PathBuf, ways: Arc<dyn Ways>) -> Arc<Self> {
        let s = Shelf { folder: std::path::absolute(&folder).unwrap_or(folder), ways, entries: Mutex::default(), all: Mutex::default(), since: Instant::now(), looked: AtomicU64::new(0), looking: AtomicBool::new(false) };
        s.look(&mut lock(&s.entries));
        Arc::new(s)
    }
    /// Returns at once. Files that the user put into the folder appear a moment later. Nothing looks into the folder while nobody asks.
    pub fn all(self: &Arc<Self>) -> Vec<MacroInfo> {
        if self.since.elapsed().as_millis() as u64 > self.looked.load(SeqCst) + 2000 && !self.looking.swap(true, SeqCst) {
            let s = self.clone();
            // The next look tries again.
            let work = move || { safely(|| s.look(&mut lock(&s.entries))); s.looking.store(false, SeqCst); };
            if thread::Builder::new().name("Macro files".into()).spawn(work).is_err() { self.looking.store(false, SeqCst); }
        }
        lock(&self.all).clone()
    }

    fn look(&self, entries: &mut Vec<Entry>) {
        let mut found = vec![];
        for f in fs::read_dir(&self.folder).into_iter().flatten().flatten() {
            let path = f.path();
            if !path.extension().is_some_and(|e| e.eq_ignore_ascii_case("txt")) { continue; }
            let Ok(m) = f.metadata() else { continue; };
            if m.is_dir() { continue; }
            let (size, time) = (Some(m.len()), m.modified().ok());
            if let Some(n) = entries.iter().position(|o| o.path == path && o.size == size && o.time == time) { found.push(entries.swap_remove(n)); continue; }
            let mut e = Entry { name: path.file_stem().unwrap_or_default().to_string_lossy().into_owned(), path, size, time, info: None };
            if let Ok(t) = self.read(&mut e) { e.info = Some(MacroInfo { name: e.name.clone(), milliseconds: t.length, inputs: t.inputs() }); }
            found.push(e);
        }
        found.sort_by(|a, b| self.ways.order(&a.name, &b.name));
        *lock(&self.all) = found.iter().filter_map(|e| e.info.clone()).collect();
        *entries = found; self.looked.store(self.since.elapsed().as_millis() as u64, SeqCst);
    }
    /// Or why it cannot be read. A bad file is asked again the next time, because it may only be open elsewhere.
    fn read(&self, e: &mut Entry) -> Result<Track, String> {
        match self.ways.open(&e.path).map_err(Bad::File).and_then(|f| Track::read(f, &e.path)) {
            Ok(t) => Ok(t),
            Err(Bad::Format(why)) => Err(why),
            Err(Bad::File(_)) => { e.size = None; Err(format!("\"{}\" cannot be opened right now.", e.name)) }
        }
    }
    /// By the names that really are in the folder, so a name can never lead to another place.
    fn find<'a>(&self, entries: &'a mut Vec<Entry>, name: &str) -> Option<&'a mut Entry> { self.look(entries); entries.iter_mut().find(|e| same(&e.name, name)) }

    /// The track and the name as it really is, or why not.
    pub fn load(&self, name: &str) -> Result<(Track, String), String> {
        let mut all = lock(&self.entries);
        let e = self.find(&mut all, name).ok_or(NONE)?;
        Ok((self.read(e)?, e.name.clone()))
    }

    /// A new name each time, because an antivirus program may still hold the last one.
    fn temp(&self) -> PathBuf {
        static COUNT: AtomicU64 = AtomicU64::new(0);
        let t = SystemTime::now().duration_since(SystemTime::UNIX_EPOCH).unwrap_or_default().as_nanos();
        self.folder.join(format!("~new macro {t:x}{:x}{:x}.tmp", std::process::id(), COUNT.fetch_add(1, SeqCst)))
    }
    /// None when a file can be saved. Asked before a recording, so that no work is lost.
    pub fn ready(&self) -> Option<String> {
        let _all = lock(&self.entries); let temp = self.temp();
        fs::create_dir_all(&self.folder).and_then(|_| fs::write(&temp, "x")).and_then(|_| fs::remove_file(&temp)).err().map(|_| CANNOT_WRITE.into())
    }

    /// Saves under the first free name and gives it, or why not. Trouble that lasts less than half a second is waited out.
    pub fn save(&self, t: &Track) -> Result<String, String> {
        for n in 1.. {
            if let Ok(name) = self.write(t) { return Ok(name); }
            if n == 5 { break; }
            thread::sleep(Duration::from_millis(100));
        }
        Err(NOT_SAVED.into())
    }
    fn write(&self, t: &Track) -> io::Result<String> {
        let mut all = lock(&self.entries); let temp = self.temp();
        let done = (|| {
            fs::create_dir_all(&self.folder)?;
            // Written completely before it gets its name, so half a macro never appears.
            let mut f = BufWriter::new(File::create_new(&temp)?);
            t.write(&mut f, &|c| self.ways.key_name(c))?;
            f.into_inner().map_err(|e| e.into_error())?.sync_all()?;
            let n = (1..).find(|n| fs::symlink_metadata(self.path_of(&format!("Macro {n}"))).is_err()).unwrap_or(0);
            let name = format!("Macro {n}");
            self.ways.rename(&temp, &self.path_of(&name))?;
            Ok(name)
        })();
        if done.is_err() { let _ = fs::remove_file(&temp); } else { self.look(&mut all); }
        done
    }
    fn path_of(&self, name: &str) -> PathBuf { self.folder.join(format!("{name}.txt")) }

    /// The name after the cleaning, or why not.
    pub fn rename(&self, from: &str, to: &str) -> Result<String, String> {
        let real = clean(to);
        if real.is_empty() { return Err("Type a name with letters or numbers.".into()); }
        if reserved(&real) { return Err(format!("Windows keeps the name \"{real}\" for itself. Choose another one.")); }
        let mut all = lock(&self.entries);
        let e = self.find(&mut all, from).ok_or(NONE)?;
        if e.name == real { return Ok(real); }
        // `same`: only large and small letters.
        let to = self.path_of(&real);
        if !same(&e.name, &real) && fs::symlink_metadata(&to).is_ok() { return Err(format!("There is already a file named \"{real}\".")); }
        if self.ways.rename(&e.path, &to).is_err() { return Err(format!("\"{}\" could not be renamed. Is it open in another program?", e.name)); }
        self.look(&mut all);
        Ok(real)
    }
    /// None, or why not.
    pub fn delete(&self, name: &str) -> Option<String> {
        let Some((name, path)) = self.find(&mut lock(&self.entries), name).map(|e| (e.name.clone(), e.path.clone())) else { return Some(NONE.into()); };
        let ok = self.ways.bin(&path);           // may ask the user something, so nothing else waits for it
        self.look(&mut lock(&self.entries));
        (!ok).then(|| format!("\"{name}\" was not deleted. Is it open in another program?"))
    }
}

/// The same name for Windows, which does not tell large letters from small ones.
pub fn same(a: &str, b: &str) -> bool {
    let large = |c: char| { let mut u = c.to_uppercase(); match (u.next(), u.next()) { (Some(u), None) => u, _ => c } };
    a.chars().map(large).eq(b.chars().map(large))
}
fn clean(s: &str) -> String {
    let mut b = String::new();
    for c in s.chars() {
        if c.is_whitespace() { if !b.is_empty() && !b.ends_with(' ') { b.push(' '); } continue; }
        // Signs that nobody sees, which can turn the direction of the letters around.
        let unseen = matches!(c, '\u{AD}' | '\u{600}'..='\u{605}' | '\u{61C}' | '\u{6DD}' | '\u{70F}' | '\u{890}' | '\u{891}' | '\u{8E2}' | '\u{180E}' | '\u{200B}'..='\u{200F}' | '\u{202A}'..='\u{202E}' | '\u{2060}'..='\u{206F}' | '\u{FEFF}' | '\u{FFF9}'..='\u{FFFB}');
        // Above FFFF: the C# app leaves these out as well.
        if !c.is_control() && !unseen && c <= '\u{FFFF}' && !"<>|:*?\\/\"".contains(c) { b.push(c); }
    }
    let ends = [' ', '.'];
    b.trim_matches(ends).chars().take(NAME_MOST).collect::<String>().trim_end_matches(ends).into()
}
/// Names of devices from the days of DOS. They count with any ending, too.
fn reserved(name: &str) -> bool {
    let s = name.split('.').next().unwrap_or("").trim().to_uppercase();
    if ["CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$", "CLOCK$"].contains(&&*s) { return true; }
    let Some(n) = s.strip_prefix("COM").or_else(|| s.strip_prefix("LPT")) else { return false; };
    let mut n = n.chars(); matches!((n.next(), n.next()), (Some('0'..='9' | '\u{b9}' | '\u{b2}' | '\u{b3}'), None))
}
