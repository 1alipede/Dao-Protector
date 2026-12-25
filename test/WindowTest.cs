using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Cultivation;
using View = Cultivation.View;

/// <summary>Stands in for Discord. Each new card gets the next number.</summary>
class Fake
{
    public static readonly List<string> Said = new List<string>();
    readonly List<string[]> got = new List<string[]>(); readonly List<double> at = new List<double>(); readonly Stopwatch w = Stopwatch.StartNew();
    int cards = 1000;
    public int Slow;
    /// <summary>Another answer than usual for this method and this number of the message, or null.</summary>
    public Func<string, int, Answer> Rule;
    public Courier New() { return new Courier(Send) { Pace = .02, Link = "https://discord.com/api/webhooks/111/secret-One_1" }; }
    public Answer Send(string method, string url, string body)
    {
        Func<string, int, Answer> rule; int n;
        lock (got) { got.Add(new[] { method, url, body }); at.Add(w.Elapsed.TotalMilliseconds); Said.Add(body); rule = Rule; n = got.Count; }
        if (Slow > 0) Thread.Sleep(Slow);
        Answer a = rule == null ? null : rule(method, n);
        return a ?? new Answer { Code = 200, Text = "{\"type\":0,\"author\":{\"id\":\"9\"},\"id\":\"" + (method == "POST" ? ++cards : cards) + "\"}" };
    }
    public int Count { get { lock (got) return got.Count; } }
    string[] One(int n) { lock (got) return n >= 0 && n < got.Count ? got[n] : new[] { "", "", "" }; }
    public string Url(int n) { return One(n)[1]; }
    public string Body(int n) { return One(n)[2]; }
    public double At(int n) { lock (got) return at[n]; }
    public string Kind(int n) { string u = Url(n); return One(n)[0] + " " + (u.EndsWith("?wait=true") ? "new" : u.Substring(u.LastIndexOf('/') + 1)); }
}

/// <summary>Stands in for the real player. It never touches the game.</summary>
class Pretend : IPlayer
{
    bool on;
    public Status See = new Status();
    public int Disposed, Cleared, Starts;
    public bool On { get { return on; } set { if (value && !on) { Starts++; See.StoppedWhy = ""; } on = value; } }
    public bool LookOnly { get; set; }
    public bool Repeat { get; set; }
    public Status Now { get { return See; } }
    public Action<LogKind, string> Log { get; set; }
    public void ClearCounts() { Cleared++; if (Keep) return; See = new Status { GameInFront = See.GameInFront, Pills = Late ? See.Pills : new Pill[0] }; }
    /// <summary>The real player clears its counts a moment later.</summary>
    public bool Late;
    /// <summary>For the film: a new run goes on with the old counts.</summary>
    public bool Keep;
    /// <summary>The pills after the real player has ended: the one it was still reading comes last.</summary>
    public Pill[] AtEnd;
    public void Dispose() { Disposed++; if (AtEnd != null) See = new Status { Pills = AtEnd }; }
    public void StopItself(string why) { on = false; Status s = See; See = new Status { StoppedWhy = why, GameInFront = true, Perfect = s.Perfect, Good = s.Good, Miss = s.Miss, Brews = s.Brews, FireIn = s.FireIn, FireOut = s.FireOut }; }
}

/// <summary>Stands in for the real watcher. It never looks at anything.</summary>
class Gaze : IWatcher
{
    bool on;
    public State See;
    public int Disposed, Starts, Tests, Begun;
    public string Answer = "", Awake = "";
    public DateTime? Next;
    public bool On { get { return on; } set { if (value && !on) { Starts++; Begun = Seconds; } if (value != on) See = null; on = value; } }
    public State Now { get { return See; } }
    public int Seconds { get; set; }
    public string Link { get; set; }
    public string Ping { get; set; }
    public void KeepAwake(bool on, int minutes) { Awake = on + " " + minutes; }
    public DateTime? NextClick { get { return on ? Next : null; } }
    public Func<bool> Alchemy { get; set; }
    public Func<bool> Brewing { get; set; }
    public string Test() { Tests++; return Answer; }
    public void Dispose() { Disposed++; on = false; }
}

/// <summary>The real window, but off the screen, without real hotkeys, and Windows can never give it the focus.</summary>
class Hidden : App
{
    public static readonly List<Keys> Taken = new List<Keys>();
    public static bool RealKeys, Holding;
    /// <summary>The hotkeys that it holds now, and what it did with them.</summary>
    Dictionary<int, Keys> held; List<string> did;
    public Dictionary<int, Keys> Held { get { return held ?? (held = new Dictionary<int, Keys>()); } }
    public List<string> Did { get { return did ?? (did = new List<string>()); } }
    /// <summary>What Copy has taken. The clipboard of the user is never touched.</summary>
    public string Copied = "";
    public string Keys0() { return HotKey.Name(keys[0]) + " " + HotKey.Name(keys[1]); }
    /// <summary>Windows never draws a window that is off the screen. This one is on it, but fully see-through, also for clicks.</summary>
    public static bool Ghost;
    public double Time = 100;
    /// <summary>Far away from every screen, and another place for each copy of the test that runs.</summary>
    public static readonly Point Far = new Point(-30000 + Process.GetCurrentProcess().Id / 4 % 12 * 1000, -30000 + Process.GetCurrentProcess().Id / 48 % 8 * 3000);
    /// <summary>`Drawn`: every picture, `Rings`: without the small ones of the emblem.</summary>
    public int Fronts, Drawn, Rings;
    public readonly Pretend P;
    public readonly Gaze G;
    public readonly Fake F;
    public static readonly DateTime Day = new DateTime(2026, 1, 5, 12, 0, 0);
    public Hidden(Pretend p, Gaze gaze, Fake f, string file, float scale) : base(p, gaze, file, scale, f.Send)
    {
        P = p; G = gaze; F = f; Today = () => Day.AddSeconds(Time); StartPosition = FormStartPosition.Manual; Location = Ghost ? Point.Empty : Far; if (Ghost) Opacity = 0;
        Seconds = () => Time; ToClipboard = text => Copied = text;
    }
    protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x8040000; if (Ghost) { p.ExStyle |= 0x80020; p.Style |= 0x8000000; } return p; } }
    protected override bool ShowWithoutActivation { get { return true; } }
    internal override bool TakeKey(int id, Keys key)
    {
        Did.Add("take " + HotKey.Name(key));
        if (RealKeys ? !base.TakeKey(id, key) : Taken.Contains(key)) return false;
        Held[id] = key; return true;
    }
    internal override void DropKey(int id) { if (Held.ContainsKey(id)) Did.Add("drop " + HotKey.Name(Held[id])); Held.Remove(id); if (RealKeys) base.DropKey(id); }
    internal override bool Down(Keys key) { return Holding; }
    internal override void Front() { Fronts++; }
    /// <summary>`TopCovered`: only the lower part can be seen.</summary>
    public bool Covered, TopCovered;
    internal override bool Seen(int top, int bottom) { return !Covered && !(TopCovered && bottom < 400); }
    public bool ReallySeen(int top, int bottom) { return base.Seen(top, bottom); }
    /// <summary>What was drawn last, at a scale of 1.</summary>
    public Rectangle Clip { get; private set; }
    /// <summary>How often the taskbar got another icon.</summary>
    public int Icons;
    protected override void OnPaint(PaintEventArgs e) { Drawn++; if (e.ClipRectangle.Bottom > 200) Rings++; Clip = e.ClipRectangle; base.OnPaint(e); }
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == 0x80) Icons++;
        // Windows allows no window larger than the screen. For a picture at 200 % it must.
        if (m.Msg == 0x24) { Marshal.WriteInt32(m.LParam, 32, 4000); Marshal.WriteInt32(m.LParam, 36, 4000); }
    }
    public void After(double seconds) { Time += seconds; Tick(); }
}

static class WindowTest
{
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int how);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, int mod, int key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int high, int how);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint id);

    static int good, bad, errors, focus;
    static string dir, file;

    static void Is(bool ok) { Is(ok, "a step of the test before the next line"); }
    static void Is(bool ok, string what) { if (ok) good++; else { bad++; Console.WriteLine("FAILED: " + what); } }
    static void Same(object is0, object want, string what) { Is(Equals(is0, want), what + " (is \"" + is0 + "\", should be \"" + want + "\")"); }

    static void Pump(int ms)
    {
        Stopwatch w = Stopwatch.StartNew();
        while (w.ElapsedMilliseconds < ms) { Application.DoEvents(); Look(); Thread.Sleep(5); }
    }
    /// <summary>Counts how often one of our windows was in front of the game.</summary>
    static void Look() { uint id; GetWindowThreadProcessId(GetForegroundWindow(), out id); if (id != Process.GetCurrentProcess().Id) return; if (focus++ == 0) Console.WriteLine("took the focus after " + good + " checks, " + new StackTrace(true).GetFrame(2).GetMethod().Name); }

    static Hidden Open(float scale = 1, string settings = null)
    {
        if (settings == null) { settings = file; Write(""); }
        Hidden a = new Hidden(new Pretend(), new Gaze(), new Fake(), settings, scale);
        a.Show(); Application.DoEvents(); a.Tick(); Look();
        return a;
    }

    /// <summary>A settings file that opens alchemy.</summary>
    static void Write(string s) { File.WriteAllText(file, "mode alchemy\r\n" + s); }
    /// <summary>A window that opens cultivation, as at the very first start.</summary>
    static Hidden OpenWatch(float scale = 1, string lines = "") { File.WriteAllText(file, lines); return Open(scale, file); }

    [STAThread]
    static int Main(string[] args)
    {
        string root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".."));
        App.Aware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException += (s, e) => { errors++; Console.WriteLine(e.Exception); };
        dir = Path.Combine(root, @"test\pictures"); Directory.CreateDirectory(dir);
        file = Path.Combine(Path.GetTempPath(), "dao-protector-test-" + Process.GetCurrentProcess().Id + ".txt");
        try
        {
            if (args.Length > 1 && args[0] == "film") { Film(Path.GetFullPath(args[1]), args.Length > 2 ? int.Parse(args[2]) : 150); return errors; }
            // Single parts, because all of it can take the focus: test\WindowTest.exe only Story LinkRow
            if (args.Length > 1 && args[0] == "only")
            {
                foreach (string name in args.Skip(1)) { Hidden.Ghost = name == "Minimized" || name == "Parts" || name == "Cost"; typeof(WindowTest).GetMethod(name, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null); }
                Console.WriteLine(good + " good, " + bad + " bad"); return bad + errors;
            }
            // Only the pictures.
            if (args.Length > 0 && args[0] == "dots") { WholeDots(); Console.WriteLine(good + " good, " + bad + " bad"); return bad; }
            if (args.Length > 0 && args[0] == "pictures") { foreach (int size in args.Length > 1 ? args.Skip(1).Select(int.Parse) : new[] { 100, 150, 200 }) Pictures(size); Console.WriteLine(good + " good, " + bad + " bad"); return bad + errors; }
            SettingsSurvive(); Buttons(); Modes(); Badges(); Cultivate(); KeepAwake(); Together(); Left(); Alerts(); LinkRow(); Story(); Allowed(); HotKeys(); Rebind(); CheckView(); Notes(); Counts(); Hidden.Ghost = true; Minimized(); Parts(); StoryCost(); Cost(); Hidden.Ghost = false; Closing(); Covered(); OnlyOne(); Sizes(); Controls();
            Links(); Cards(); Sending(); Internet(); WholeDots(); PillsInWindow();
            foreach (int size in new[] { 100, 150, 200 }) Pictures(size);
        }
        finally { if (File.Exists(file)) { File.SetAttributes(file, FileAttributes.Normal); File.Delete(file); } }
        Same(errors, 0, "unhandled errors");
        Same(focus, 0, "times a test window took the focus");
        Console.WriteLine(good + " good, " + bad + " bad");
        return bad == 0 ? 0 : 1;
    }

    static void SettingsSurvive()
    {
        using (Hidden a = Open()) { Is(!a.repeat.Checked && a.game.Checked && !a.TopMost, "starts with Minigame Only, not on top"); a.repeat.Checked = true; a.Pin(); a.Close(); }
        using (Hidden a = Open(1, file)) { Is(a.repeat.Checked && a.TopMost, "repeat and on top survive"); Is(a.P.Repeat, "the player knows about repeat at once"); a.game.Checked = true; a.Pin(); a.Close(); }
        using (Hidden a = Open(1, file)) { Is(!a.repeat.Checked && !a.TopMost && !a.P.Repeat, "turning both off survives"); a.Close(); }

        File.WriteAllBytes(file, Enumerable.Range(0, 4000).Select(n => (byte)(n * 7)).ToArray());
        using (Hidden a = Open(1, file)) { Is(!a.repeat.Checked, "a broken file is fine"); a.Close(); }
        Write("alert after 9999\r\nclick every -5"); { Settings s = new Settings(file); Is(s.Seconds == Settings.MostSeconds && s.Minutes == AntiAfk.Least, "a number out of its range becomes the nearest one: " + s.Seconds + " " + s.Minutes); }
        File.WriteAllBytes(file, new byte[0]);
        using (Hidden a = Open(1, file)) { Is(!a.repeat.Checked, "an empty file is fine"); a.Close(); }

        Write("repeat on\r\ntop off"); File.SetAttributes(file, FileAttributes.ReadOnly);
        using (Hidden a = Open(1, file))
        {
            Is(a.repeat.Checked, "a read-only file can be read");
            a.game.Checked = true; a.Tick();
            Is(a.Note.StartsWith("Could not save"), "a read-only file: says so"); Is(!a.P.Repeat, "a read-only file: the choice still works"); a.Close();
        }
        File.SetAttributes(file, FileAttributes.Normal);
        using (FileStream lockd = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        using (Hidden a = Open(1, file)) { Is(!a.repeat.Checked, "a file that is in use is fine"); a.Close(); }
        using (Hidden a = Open(1, @"C:\no such folder\settings.txt")) { a.Pin(); a.Tick(); Is(a.Note.StartsWith("Could not save"), "a missing folder is fine"); a.Close(); }
    }

    static void Buttons()
    {
        using (Hidden a = Open())
        {
            Same(a.Big, "IDLE", "at first"); Same(a.start.Text, "Start", "at first the button says Start"); Is(!a.P.On && !a.P.LookOnly, "does nothing at first");
            a.start.PerformClick();
            Is(a.P.On, "Start starts"); Same(a.P.Cleared, 1, "Start clears the counts"); Same(a.start.Text, "Stop", "the button turns to Stop");
            Same(a.Note, "Now click on the game.", "first start"); Same(a.Big, "WAITING", "waits for the game"); Is(!a.check.Enabled, "no Check View while it plays");
            a.P.See = new Status { On = true, GameInFront = true, Text = "Watching. Start a brew." }; a.After(.1);
            Same(a.Big, "WATCHING", "game in front"); Same(a.Note, "Watching. Start a brew.", "shows the player's sentence");
            a.P.See = new Status { On = true, GameInFront = false }; a.After(.1);
            Is(a.Note.Contains("not in front"), "says that the game is not in front");
            a.repeat.Checked = true; Is(a.P.Repeat, "Repeat can change while it plays");
            a.start.PerformClick();
            Is(!a.P.On, "Stop stops"); Same(a.start.Text, "Start", "the button turns back"); Same(a.Big, "IDLE", "idle again"); Is(a.check.Enabled, "Check View is back");
            a.Close();
        }
    }

    static void HotKeys()
    {
        using (Hidden a = Open())
        {
            Same(a.Keys0(), "F6 F7", "the usual keys");
            Same(a.chips[0].Text + " " + a.chips[1].Text, "F6 F7", "the chips show them");
            Is(a.Note.Contains("F6"), "the note names the key: " + a.Note);
            Hit(a, Keys.F6); Is(a.P.On, "F6 starts"); Hit(a, Keys.F7); Is(a.P.On && !a.P.LookOnly, "F7 changes nothing while it plays");
            Hit(a, Keys.F6); Is(!a.P.On, "F6 again stops"); Same(a.P.Starts, 1, "one press, one start");
            Hit(a, Keys.F7); Is(a.P.LookOnly && !a.P.On, "F7 checks the view"); Hit(a, Keys.F7); Is(!a.P.LookOnly, "F7 again ends the check");
            Hit(a, Keys.F7); Hit(a, Keys.F6); Is(a.P.On && !a.P.LookOnly, "F6 during a check plays");
            SendMessage(a.Handle, 0x312, (IntPtr)99, IntPtr.Zero); Is(a.P.On, "a strange hotkey changes nothing");
            a.Close(); Same(a.Held.Count, 0, "gives the keys back when it closes");
        }
        Hidden.Taken.Add(Keys.F6);
        using (Hidden a = Open())
        {
            Is(a.Note.Contains("F6 is used by another program") && !a.Note.Contains("F7"), "names the key that is taken: " + a.Note); Is(a.chips[0].Taken && !a.chips[1].Taken, "marks the chip");
            a.start.PerformClick(); Is(a.P.On, "the button works without the key"); a.End();
            Choose(a, 0, Keys.F8); Is(!a.chips[0].Taken && a.Keys0() == "F8 F7", "another key repairs it"); Hit(a, Keys.F8); Is(a.P.On, "and works"); a.Close();
        }
        Hidden.Taken.Clear();

        // Once with real hotkeys, for a moment, and with keys that nobody else uses.
        const string rare = "start key F8, Shift, Control, Alt\r\ncheck key F9, Shift, Control, Alt";
        Hidden.RealKeys = true;
        try
        {
            Write(rare);
            using (Hidden a = Open(1, file))
            {
                Is(!a.chips[0].Taken && !a.chips[1].Taken, "Windows gives the two keys");
                using (Hidden b = Open(1, file)) { Is(b.chips[0].Taken && b.chips[1].Taken, "a key that is really taken"); b.Close(); }
                Choose(a, 0, Keys.F10 | Keys.Shift | Keys.Control | Keys.Alt);
                using (Hidden b = Open(1, file)) { b.Close(); }
                bool free = RegisterHotKey(IntPtr.Zero, 77, 0x4007, 0x77); if (free) UnregisterHotKey(IntPtr.Zero, 77); Is(free, "the old key is really given back");
                bool ours = !RegisterHotKey(IntPtr.Zero, 77, 0x4007, 0x79); if (!ours) UnregisterHotKey(IntPtr.Zero, 77); Is(ours, "the new key is really held");
                a.Close();
            }
            Write(rare);
            using (Hidden a = Open(1, file)) { Is(!a.chips[0].Taken && !a.chips[1].Taken, "free again after closing"); a.Close(); }
        }
        finally { Hidden.RealKeys = false; }
    }

    /// <summary>As if the hotkey were pressed somewhere in Windows. Nothing happens when the window does not hold it.</summary>
    static void Hit(Hidden a, Keys k) { foreach (int id in a.Held.Where(h => h.Value == k).Select(h => h.Key).ToArray()) SendMessage(a.Handle, 0x312, (IntPtr)id, IntPtr.Zero); }
    static void Choose(Hidden a, int chip, Keys k) { a.chips[chip].PerformClick(); a.Press(k); }
    /// <summary>A key for the chip itself, the way Windows brings it. It goes only to this window.</summary>
    static void Type(Hidden a, int chip, Keys k, bool again = false) { PostMessage(a.chips[chip].Handle, 0x100, (IntPtr)(int)k, (IntPtr)(again ? 0x40000001 : 1)); Application.DoEvents(); }

    static void Rebind()
    {
        using (Hidden a = Open())
        {
            a.chips[0].PerformClick(); Is(a.chips[0].Waiting && !a.chips[1].Waiting, "a click waits for a key"); Is(a.Note.Contains("Press the new key for Start / Stop") && a.Note.Contains("Esc"), "says what to do: " + a.Note);
            Is(a.chips[0].AccessibleName.Contains("Start / Stop"), "says it to a screen reader too: " + a.chips[0].AccessibleName);
            a.Did.Clear(); Type(a, 0, Keys.F8); Same(a.Keys0(), "F8 F7", "a real key message changes the key"); Same(string.Join(", ", a.Did), "take F8, drop F6", "takes the new key before it lets go of the old one");
            Is(!a.chips[0].Waiting && a.chips[0].Text == "F8" && a.chips[0].AccessibleName.Contains("F8"), "the chip shows the new key"); Is(a.Note.Contains("F8"), "says so: " + a.Note);
            Hit(a, Keys.F6); Is(!a.P.On, "the old key does nothing"); Hit(a, Keys.F8); Is(a.P.On, "the new key works at once"); a.End();
            a.After(10); Same(a.Note, "Stopped.", "the sentence about the key goes away");

            a.chips[0].PerformClick(); Hit(a, Keys.F7); Is(!a.P.LookOnly && !a.P.On, "the hotkeys do not fire while it waits"); Is(a.Note.Contains("already") && a.Note.Contains("Check View"), "never one key for both: " + a.Note); Same(a.Keys0(), "F8 F7", "both keep their key");
            a.chips[0].PerformClick(); Hit(a, Keys.F8); Is(!a.P.On && a.Keys0() == "F8 F7" && !a.chips[0].Waiting, "its own key stays, and does not start");
            a.chips[1].PerformClick(); Type(a, 1, Keys.Escape); Is(!a.chips[1].Waiting && a.Keys0() == "F8 F7", "Esc keeps the key");
            a.chips[1].PerformClick(); a.chips[1].PerformClick(); Is(!a.chips[1].Waiting, "a second click cancels");
            a.chips[1].PerformClick(); a.chips[0].PerformClick(); Is(a.chips[0].Waiting && !a.chips[1].Waiting, "only one chip waits"); SendMessage(a.Handle, 0x201, IntPtr.Zero, (IntPtr)(300 << 16 | 10)); Is(!a.chips[0].Waiting, "a click elsewhere cancels");
            a.chips[0].PerformClick(); a.start.PerformClick(); Is(!a.chips[0].Waiting && a.P.On, "Start cancels too, and starts"); a.End();
            a.chips[0].PerformClick(); a.Press(Keys.ControlKey | Keys.Control); a.Press(Keys.Menu | Keys.Alt); a.Press(Keys.ShiftKey | Keys.Shift); Is(a.chips[0].Waiting, "Ctrl, Alt or Shift alone keeps waiting"); a.Press(Keys.Control | Keys.G); Same(a.Keys0(), "Ctrl+G F7", "Ctrl and a letter");
            a.ActiveControl = a.chips[0]; Type(a, 0, Keys.Enter); Is(a.chips[0].Waiting, "Enter on the chip waits for a key"); Type(a, 0, Keys.Enter, true); Is(a.chips[0].Waiting, "holding Enter is not the new key"); Type(a, 0, Keys.Space); Is(!a.chips[0].Waiting && a.Note.Contains("Space"), "Space is refused: " + a.Note);
            Type(a, 0, Keys.Enter); Type(a, 0, Keys.Tab); Is(!a.chips[0].Waiting && a.Note.Contains("Tab"), "Tab is refused and does not move on: " + a.Note);

            Hidden.Holding = true; Choose(a, 0, Keys.F9); a.After(.1); Hit(a, Keys.F9); Is(!a.P.On, "the press that chose the key does not start");
            Hidden.Holding = false; a.After(.1); Hit(a, Keys.F9); Is(a.P.On, "the next press does"); a.End();

            Hidden.Taken.Add(Keys.F10); a.Did.Clear(); Choose(a, 0, Keys.F10); Same(a.Keys0(), "F9 F7", "a taken key keeps the old one"); Is(a.Note.Contains("F10 is used by another program") && a.Note.Contains("F9"), "says so: " + a.Note); Hit(a, Keys.F9); Is(a.P.On, "the old key still works"); a.End(); Hidden.Taken.Clear();

            Is(a.Keys0() == "F9 F7", "before closing"); a.chips[1].PerformClick(); a.Close();
        }
        using (Hidden a = Open(1, file)) { Same(a.Keys0(), "F9 F7", "the key survives"); Choose(a, 1, Keys.Control | Keys.Alt | Keys.Shift | Keys.PageDown); a.repeat.Checked = true; a.Close(); }
        using (Hidden a = Open(1, file)) { Same(a.Keys0(), "F9 Ctrl+Alt+Shift+Page Down", "a long one too"); Is(a.repeat.Checked, "next to the other choices"); a.Close(); }

        foreach (string s in new[] { "", "start key\r\ncheck key", "start key F12\r\ncheck key W", "start key ??\r\ncheck key 99999999999999", "start key G\r\ncheck key Space", "start key F9\r\ncheck key F9", "start key F7", "check key F6", "start key -1\r\ncheck key 0" })
        {
            Write(s);
            using (Hidden a = Open(1, file)) { Same(a.Keys0(), "F6 F7", "falls back: " + s.Replace("\r\n", " | ")); a.Close(); }
        }
        Write("start key nonsense\r\ncheck key F9");
        using (Hidden a = Open(1, file)) { Same(a.Keys0(), "F6 F9", "one broken key does not spoil the other"); a.Close(); }
        Write(""); File.SetAttributes(file, FileAttributes.ReadOnly);
        using (Hidden a = Open(1, file)) { Choose(a, 0, Keys.F8); Same(a.Keys0(), "F8 F7", "a read-only file: the key works"); Is(a.Note.Contains("not be saved"), "a read-only file: says so: " + a.Note); a.Close(); }
        File.SetAttributes(file, FileAttributes.Normal);
    }

    static void Allowed()
    {
        Keys c = Keys.Control, l = Keys.Alt, s = Keys.Shift;
        foreach (Keys k in new[] { Keys.F1, Keys.F6, Keys.F11, c | Keys.F5, Keys.F13, Keys.Insert, Keys.Home, Keys.End, Keys.PageUp, Keys.PageDown, Keys.Pause, Keys.NumPad0, Keys.NumPad9, Keys.Add, Keys.Divide, Keys.Decimal, s | Keys.Home, c | Keys.G, l | Keys.D1, c | s | Keys.P, c | l | Keys.Z })
        {
            Same(HotKey.Refuse(k), null, "allowed: " + HotKey.Name(k));
            Write(""); Settings a = new Settings(file); a.Hot[0] = k; a.Save(); Same(new Settings(file).Hot[0], k, "survives: " + HotKey.Name(k));
        }
        foreach (Keys k in new[] { Keys.F12, c | Keys.F12, l | Keys.F4, Keys.Space, c | Keys.Space, Keys.Enter, l | Keys.Enter, Keys.Tab, l | Keys.Tab, Keys.Escape, c | Keys.Escape, Keys.W, c | Keys.W, l | Keys.A, c | Keys.S, c | l | Keys.D, Keys.Up, c | Keys.Left, s | Keys.Right, Keys.Down, Keys.G, s | Keys.G, Keys.D1, s | Keys.D5, Keys.Back, Keys.Delete, Keys.OemPeriod, c | Keys.OemPeriod, Keys.LWin, Keys.VolumeUp, Keys.CapsLock, Keys.LButton, Keys.None, c })
            Is(!string.IsNullOrEmpty(HotKey.Refuse(k)), "refused: " + k);
        Same(HotKey.Name(c | s | Keys.D7) + ", " + HotKey.Name(Keys.PageUp) + ", " + HotKey.Name(Keys.NumPad3) + ", " + HotKey.Name(Keys.Add), "Ctrl+Shift+7, Page Up, Numpad 3, Numpad +", "readable names");
    }

    static void CheckView()
    {
        using (Hidden a = Open())
        {
            a.check.PerformClick();
            Is(a.P.LookOnly && !a.P.On, "Check View only looks"); Is(a.Note.Contains("presses nothing"), "says it presses nothing");
            a.P.See = new Status { LookOnly = true, GameInFront = true, Text = "I see the game." };
            a.After(14.9); Is(a.P.LookOnly, "still looks after 14.9 seconds"); Is(a.Note.Contains("1 s"), "counts down: " + a.Note);
            a.After(.2); Is(!a.P.LookOnly, "ends after 15 seconds"); Is(a.Note.Contains("no brew"), "says what it saw: " + a.Note); Same(a.Big, "IDLE", "idle after the check");
            a.check.PerformClick(); a.P.See = new Status { LookOnly = true, GameInFront = true, Step = Step.Ring, Closing = .5 }; a.After(1); Same(a.Big, "RING", "shows what it sees"); a.After(15);
            Is(a.Note.Contains("sees the brew"), "saw a brew: " + a.Note);
            a.P.See = new Status(); a.check.PerformClick(); a.After(16); Is(a.Note.Contains("not in front"), "saw no game: " + a.Note);
            a.check.PerformClick(); a.check.PerformClick(); Is(!a.P.LookOnly, "a second click ends the check");
            a.check.PerformClick(); a.start.PerformClick(); Is(a.P.On && !a.P.LookOnly, "Start ends the check and plays"); a.After(20); Is(a.P.On, "the old check does not stop the play");
            a.Close();
        }
    }

    static void Notes()
    {
        using (Hidden a = Open())
        {
            a.start.PerformClick(); a.P.StopItself("The herbs ran out."); a.After(.1);
            Same(a.Note, "The herbs ran out.", "shows why it stopped"); Same(a.Big, "STOPPED", "stopped by itself"); Same(a.start.Text, "Start", "can start again");
            a.start.PerformClick(); Is(!a.Note.Contains("herbs"), "a new start forgets the old reason");
            a.P.See = new Status { ReaderMissing = true }; a.After(.1); Is(a.Note.Contains("Settings > Time & language > Language"), "tells how to add English"); a.End(); Is(a.Note.Contains("English"), "still tells it after Stop"); a.Begin();
            a.Fail(new Exception("test")); Is(!a.P.On && a.Note.Contains("test"), "an error stops the play and is shown");
            a.Close();
        }
    }

    static void Counts()
    {
        using (Hidden a = Open())
        {
            a.start.PerformClick();
            a.P.See = new Status { On = true, GameInFront = true, Perfect = 1, LastGrade = "Perfect", Step = Step.Ring }; a.After(.1);
            Same(a.Grades, "P", "one grade"); Same(a.Big, "PERFECT", "flashes the grade"); a.After(3); Same(a.Big, "RING", "the flash ends");
            a.P.See = new Status { On = true, GameInFront = true, Perfect = 2, Good = 1, LastGrade = "Good", Step = Step.Ring }; a.After(.1); Same(a.Grades, "PPG", "two at once, the newest last");
            a.P.See = new Status { On = true, GameInFront = true, Perfect = 2, Good = 1, Miss = 1, LastGrade = "Miss", FireIn = 3, FireOut = 1, Brews = 4 }; a.After(.1); Same(a.Grades, "PPGM", "a miss"); Same(a.Big, "MISS", "flashes a miss");
            Same(string.Join(" ", a.Facts()), "4 50% 75%", "facts");
            a.start.PerformClick(); Same(a.Grades, "PPGM", "stays after Stop"); a.start.PerformClick(); a.After(.1); Same(a.Grades, "", "a new start is empty"); Same(string.Join(" ", a.Facts()), "0 – –", "no share without grades");
            a.P.See = new Status { On = true, GameInFront = true, Perfect = 1000, LastGrade = "Perfect" }; a.After(.1); Is(a.Grades.Length <= 100, "the strip does not grow for ever");
            a.Close();
        }
    }

    static void Minimized()
    {
        using (Hidden a = Open())
        {
            a.Seconds = () => Environment.TickCount / 1000.0;
            a.start.PerformClick(); a.P.See = new Status { On = true, GameInFront = true, Step = Step.Ring, Closing = .5 };
            a.Rings = 0; Pump(700); int live = a.Rings; Is(live >= 17 && live <= 26, "moves smoothly beside the game, but not faster than needed: " + live + " pictures in 0.7 s");
            a.P.See = new Status { On = true }; Pump(100); a.Rings = 0; Pump(700); live = a.Rings; Is(live >= 17 && live <= 26, "also while it waits for the game: " + live + " in 0.7 s");
            a.Covered = true; Pump(300); a.Drawn = 0; Pump(700); Same(a.Drawn, 0, "draws nothing while other windows cover it");
            a.Covered = false; Pump(300); a.Drawn = 0; Pump(700); Is(a.Drawn >= 17, "smooth again when it is seen: " + a.Drawn); a.P.See = new Status { On = true, GameInFront = true, Step = Step.Ring, Closing = .5 };
            ShowWindow(a.Handle, 7); Pump(100); Is(a.WindowState == FormWindowState.Minimized, "is minimized");
            a.Drawn = 0; int asked = 0; a.Invalidated += (s, e) => asked++; Pump(700); Same(a.Drawn + asked, 0, "draws nothing while minimized");
            a.P.StopItself("The herbs ran out."); Pump(600); Same(a.start.Text, "Start", "still notices the end while minimized");
            ShowWindow(a.Handle, 4); Pump(600); Is(a.Drawn > 0 && a.WindowState == FormWindowState.Normal, "draws again after that");
            Pump(300); a.Drawn = 0; Pump(700); Same(a.Drawn, 0, "draws nothing while idle behind another window");
            a.Close();
        }
    }

    static void Closing()
    {
        Hidden a = Open(); a.start.PerformClick(); a.Close(); Same(a.P.Disposed, 1, "closing disposes the player"); Same(a.G.Disposed, 1, "and the watcher"); a.Dispose(); Same(a.P.Disposed + " " + a.G.Disposed, "1 1", "only once");
        Hidden b = Open(); b.Dispose(); Same(b.P.Disposed + " " + b.G.Disposed, "1 1", "disposing the window disposes the player and the watcher");
        Hidden c = Open(); c.check.PerformClick(); SendMessage(c.Handle, 0x10, IntPtr.Zero, IntPtr.Zero); Application.DoEvents(); Same(c.P.Disposed, 1, "Alt+F4 disposes the player"); c.Dispose();
    }

    static void OnlyOne()
    {
        string name = @"Local\Dao Protector Test " + Process.GetCurrentProcess().Id;
        EventWaitHandle first = App.First(name); Is(first != null, "the first copy runs");
        using (first) using (Hidden a = Open())
        {
            a.Listen(first); Is(App.First(name) == null, "the second copy does not"); Pump(200); Same(a.Fronts, 1, "the first copy comes to the front");
            a.Close(); Is(App.First(name) == null, "a call while it closes is fine"); Pump(100);
        }
        using (EventWaitHandle again = App.First(name)) Is(again != null, "after that it can run again");
    }

    static void Sizes()
    {
        Is(App.Fit(1, 720) * App.High <= 720 && App.Fit(1, 720) >= .94, "fits on a screen of 768 at 100 %");
        Is(App.Fit(1.5f, 720) * App.High <= 720, "fits on a screen of 768 at 150 %");
        Same(App.Fit(1.5f, 1150), 1.5f, "150 % on a large screen"); Same(App.Fit(2, 2100), 2f, "200 % on a very large screen");
        using (Hidden a = Open(1))
        {
            int[] r = { Hidden.Far.X, Hidden.Far.Y, Hidden.Far.X + 1000, Hidden.Far.Y + 1000 }; IntPtr p = Marshal.AllocHGlobal(16); Marshal.Copy(r, 0, p, 4);
            SendMessage(a.Handle, 0x2E0, (IntPtr)(144 | 144 << 16), p); Marshal.FreeHGlobal(p); Pump(50);
            float want = App.Fit(1.5f, Screen.FromHandle(a.Handle).WorkingArea.Height);
            Same(a.ClientSize.Height, (int)Math.Round(App.High * want), "grows on a screen with another scale"); Is(a.start.Width > a.ClientSize.Width * .5, "its parts grow too");
            a.Close();
        }
    }

    static void Controls()
    {
        using (Hidden a = Open())
        {
            Same(a.ActiveControl, a.start, "the keyboard begins at Start");
            foreach (int mode in new[] { App.Refine, App.Cultivate }) foreach (int page in mode == App.Refine ? new[] { App.Play, App.Pills, App.Logbook, App.Discord } : new[] { App.Watching, App.Discord })
            {
                a.modes[mode].PerformClick(); a.tabs[page].PerformClick(); Same(a.mode + " " + a.page, mode + " " + page, "a tab opens its page"); Control[] all = a.Controls.Cast<Control>().Where(c => c.Visible).ToArray();
                Same(string.Join(" ", a.tabs.Where(c => c.Visible).OrderBy(c => c.Left).Select(c => c.Text)), mode == App.Refine ? "Play Pills Log Discord" : "Watch Discord", "the pages of this mode");
                foreach (Control c in all)
                {
                    Is(!string.IsNullOrEmpty(c.AccessibleName), "has a name: " + c.GetType().Name + " " + c.Text);
                    Is(a.ClientRectangle.Contains(c.Bounds), "is inside the window: " + c.AccessibleName);
                    foreach (Control d in all) if (c != d) Is(!c.Bounds.IntersectsWith(d.Bounds), c.AccessibleName + " does not touch " + d.AccessibleName);
                }
                HashSet<Control> seen = new HashSet<Control>(); Control at = a.start;
                for (int n = 0; n < 40; n++) { if (at.Visible) seen.Add(at); at = a.GetNextControl(at, true) ?? a.GetNextControl(null, true); }
                Same(seen.Count, all.Length, "the keyboard reaches everything on page " + page + " of mode " + mode);
            }
            a.Go(App.Refine); a.Turn(App.Play); a.chips[0].PerformClick(); a.Turn(App.Pills); Is(!a.chips[0].Waiting, "another page: no key is waited for");
            a.Turn(App.Play); a.chips[0].PerformClick(); a.Go(App.Cultivate); Is(!a.chips[0].Waiting, "another mode: no key is waited for either");
            a.Close();
        }
    }

    // ---- Cultivation

    /// <summary>A look with a gain. `ago`: seconds since the last one.</summary>
    static State Gain(Hidden a, string gain = "+137.8Sx Qi", bool seen = true, double ago = 0) { return new State { Seen = seen, Gain = gain, Kind = gain == null ? null : gain.Split(' ')[1], View = seen ? View.Gain : View.NoGain, LastGain = a.Today().AddSeconds(-ago), Text = "Cultivating: " + gain }; }
    static void Look(Hidden a, State s) { a.G.See = s; a.Tick(); }

    static void Modes()
    {
        using (Hidden a = OpenWatch())
        {
            Same(a.mode, App.Cultivate, "the first start shows cultivation"); Same(a.Big + ", " + a.Small, "IDLE, NOT WATCHING", "idle"); Is(a.trial.Visible && !a.check.Visible, "its own second button");
            Is(a.seconds.Visible && !a.game.Visible && !a.link.Visible, "its own page"); a.tabs[App.Discord].PerformClick(); Is(a.link.Visible && a.ping.Visible && !a.seconds.Visible, "the page of Discord");
            a.modes[1].PerformClick(); Is(a.mode == App.Refine && a.game.Visible && !a.link.Visible && a.check.Visible && !a.trial.Visible, "alchemy has its own page"); Is(a.Note.Contains("Open a brew"), "and its own words: " + a.Note);
            a.tabs[App.Discord].PerformClick(); Is(a.link.Visible && a.ping.Visible && a.alerts.Visible && a.cards.Visible, "the same page of Discord"); Is(a.trial.Visible && !a.check.Visible, "the test takes the place of Check View there"); a.tabs[App.Play].PerformClick(); Is(!a.trial.Visible && a.check.Visible, "only there"); a.tabs[App.Discord].PerformClick(); a.modes[0].PerformClick(); Same(a.page, App.Discord, "each mode keeps its page");
            a.modes[1].PerformClick(); a.Close();
        }
        using (Hidden a = Open(1, file)) { Same(a.mode, App.Refine, "the last mode is remembered"); a.Go(App.Cultivate); a.Close(); }
        using (Hidden a = Open(1, file))
        {
            Same(a.mode, App.Cultivate, "both ways");
            Hit(a, Keys.F6); Is(a.P.On && a.mode == App.Refine && a.start.Text == "Stop", "F6 starts alchemy and shows it"); Is(!a.G.On, "and not the watcher");
            a.Go(App.Cultivate); Same(a.start.Text, "Start", "the button belongs to the chosen mode"); Is(a.P.On, "alchemy goes on"); Hit(a, Keys.F6); Is(!a.P.On && a.mode == App.Refine, "F6 stops it from there too");
            a.Go(App.Cultivate); Hit(a, Keys.F7); Is(a.P.LookOnly && a.mode == App.Refine, "F7 too"); Hit(a, Keys.F7);

            // The lights.
            Is(a.modes[0].Light == Light.Off && a.modes[1].Light == Light.Off, "both lights are off"); Is(a.modes[1].AccessibleName == "Alchemy, off, open" && a.modes[0].AccessibleName == "Cultivation, off", "said in words: " + a.modes[1].AccessibleName);
            a.start.PerformClick(); a.Go(App.Cultivate); a.start.PerformClick(); Is(a.modes[0].Light == Light.On && a.modes[1].Light == Light.On, "both run at the same time"); Is(a.P.On && a.G.On && a.P.Starts == 2, "really");
            a.P.StopItself("The herbs ran out."); a.After(.1); Is(a.modes[1].Light == Light.Look && a.modes[0].Light == Light.On, "alchemy stopped by itself"); Is(a.modes[1].AccessibleName.Contains("needs a look"), "said in words");
            Is(!a.Note.Contains("herbs"), "but cultivation keeps its own words"); a.Go(App.Refine); Same(a.Note, "The herbs ran out.", "the reason is there");
            Look(a, new State { Alerted = true, LastGain = a.Today().AddSeconds(-70), Text = "Not cultivating. Alert sent.", Alerts = 1 }); Is(a.modes[0].Light == Light.Look, "an alert shows on the other mode"); Is(a.Big == "STOPPED" && a.Small == "BY ITSELF", "which keeps its ring");
            a.start.PerformClick(); Same(a.modes[1].Light, Light.On, "a new start ends the warning"); a.start.PerformClick(); a.Go(App.Cultivate); a.start.PerformClick(); Is(a.modes[0].Light == Light.Off && a.modes[1].Light == Light.Off, "all off again");
            a.Close();
        }
    }

    /// <summary>The middle of a badge: how strong its color is, how bright it is, and how much more red than blue it has. All 0 to 255.</summary>
    static double[] Badge(ModeTab t)
    {
        using (Bitmap b = new Bitmap(t.Width, t.Height))
        {
            t.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); double color = 0, light = 0, red = 0; int all = 0; float k = t.Height / 40f;
            for (int y = (int)(6 * k); y < 34 * k; y++) for (int x = (int)(14 * k); x < 38 * k; x++)
            {
                Color c = b.GetPixel(x, y); color += Math.Max(c.R, Math.Max(c.G, c.B)) - Math.Min(c.R, Math.Min(c.G, c.B)); light += .3 * c.R + .59 * c.G + .11 * c.B; red += c.R - Math.Max(c.G, c.B); all++;
            }
            return new[] { color / all, light / all, red / all };
        }
    }

    /// <summary>The badges of the two modes tell what the mode does, also to somebody who sees no colors.</summary>
    static void Badges()
    {
        foreach (float size in new[] { 1f, 1.5f, 2f }) for (int n = 0; n < 2; n++) using (Hidden a = Open(size))
        {
            ModeTab t = a.modes[n]; string at = t.Text + " at " + size + ": "; Same(t.Height, (int)Math.Round(40 * size), at + "the height");
            t.Set(false, Light.Off, true, "off"); double[] off = Badge(t); t.Set(false, Light.On, true, "running"); double[] on = Badge(t);
            t.Set(false, Light.Look, true, "needs a look"); double[] alarm = Badge(t); t.Set(false, Light.Look, false, "needs a look"); double[] beat = Badge(t);
            string all = string.Join(" | ", new[] { off, on, alarm, beat }.Select(v => string.Join(" ", v.Select(o => o.ToString("0"))))); Console.WriteLine(at + all);
            Is(off[0] < 14, at + "off is gray"); Is(on[0] > 40, at + "on has color"); Is(alarm[2] > 40 && beat[2] > 20 && on[2] < 25, at + "only an alarm is red");
            Is(off[1] < on[1] * .7, at + "off is dimmer than on"); Is(alarm[1] > on[1] * 1.2, at + "an alarm is the brightest"); Is(beat[1] < alarm[1] * .8 && beat[1] > off[1] * 1.2, at + "it beats, and is never as dim as off");
            int made = ModeTab.Made; for (int i = 0; i < 6; i++) { t.Set(false, i % 2 == 0 ? Light.Look : Light.On, i % 3 != 0, "x"); Badge(t); t.Set(false, Light.Look, false, "x"); Badge(t); } Same(ModeTab.Made, made, at + "each picture is made once"); a.Close();
        }
    }

    static void Cultivate()
    {
        using (Hidden a = OpenWatch(1, "alert after 45\r\n"))
        {
            Same(a.seconds.Number, 45, "the saved time"); Is(a.Note.Contains("no webhook link") && a.Note.Contains("no alert is sent"), "says at once that nothing is sent: " + a.Note);
            a.start.PerformClick(); Is(a.G.On && a.G.Begun == 45, "Start watches, without a link too, with the chosen time"); Same(a.start.Text, "Stop", "the button turns to Stop"); Is(!a.seconds.Enabled, "the time cannot change now"); Is(!a.P.On, "alchemy stays off");
            Same(a.Big + ", " + a.Small, "LINKING, FINDING THE GAME", "before the first look"); a.After(3); Same(a.Facts()[0], "0:00:00", "the session has not begun");
            Look(a, new State { LastGain = a.Today(), Text = "No gain seen for 1 seconds." }); Same(a.Big + ", " + a.Small, "WAITING, FOR A GAIN", "no gain yet");
            Look(a, new State { LastGain = a.Today(), Seen = true, Text = "Cultivating." }); Same(a.Big + ", " + a.Small, "TRAINING, GAIN SEEN", "a gain without a number");
            Look(a, new State { LastGain = a.Today(), Seen = true, Kind = "Qi", Text = "Cultivating." }); Same(a.Big + ", " + a.Small, "TRAINING, QI", "only the kind");
            Look(a, Gain(a)); Same(a.Big + ", " + a.Small + ", " + a.Third, "+137.8Sx, QI, NOW", "the gain"); Same(string.Concat(a.Looks.Select(n => n ? 'x' : '.')), ".xxx", "each look is a bar");
            a.Tick(); a.Tick(); Same(a.Looks.Count, 4, "the same look counts once"); a.Time += 9; Look(a, Gain(a, "+137.8Sx Qi", false, 9)); Same(a.Third, "9 S AGO", "how long ago"); Same(string.Join(" ", a.Facts()), "0:00:09 60% 0", "the facts");
            Look(a, Gain(a, "+104.6Sx Physique")); Same(a.Small, "PHYSIQUE", "the other kind"); Same(a.start.Glow, Ink.Bad, "Stop is red"); Same(a.trial.Glow, Ink.Physique, "the colour follows");

            a.Time += 70; Look(a, new State { Alerted = true, Alerts = 1, LastGain = a.Today().AddSeconds(-70), Gain = "+104.6Sx Physique", Kind = "Physique", Text = "Not cultivating. Alert sent." });
            Same(a.Big + ", " + a.Small + ", " + a.Third, "STOPPED, FOR 1 MIN, ", "the alert"); Same(a.Note, "Not cultivating. Alert sent.", "its words alone"); Same(a.Facts()[2], "1", "is counted"); Same(a.modes[0].Light, Light.Look, "the light warns");
            Look(a, new State { View = View.Closed, LastGain = a.Today().AddSeconds(-3700), Text = "Roblox is not open." }); Same(a.Big + ", " + a.Small, "NO GAME, FOR 1 H 1 MIN", "the game is closed, before the alert goes out"); Look(a, new State { View = View.Minimized, LastGain = a.Today(), Text = "Roblox is minimized. Open its window." }); Same(a.Big, "NO VIEW", "minimized");
            int bars = a.Looks.Count; string share = a.Facts()[1]; Look(a, new State { Held = true, LastGain = a.Today(), Text = "Paused while alchemy is on." }); Same(a.Big + ", " + a.Small, "PAUSED, DURING ALCHEMY", "alchemy is on"); Is(a.Looks.Count == bars && a.Facts()[1] == share, "looks during alchemy do not count"); Same(a.modes[0].Light, Light.On, "a pause is no warning");
            Is(a.G.On, "nothing of this stops it"); a.start.PerformClick(); Is(!a.G.On && a.Big == "IDLE" && a.Note.StartsWith("Stopped."), "Stop stops: " + a.Note); Is(a.seconds.Enabled, "the time can change again"); string end = a.Facts()[0]; a.After(50); Is(a.Facts()[0] == end && end == "0:01:19", "the session stays as it ended: " + end);
            a.start.PerformClick(); Same(string.Join(" ", a.Facts()) + a.Looks.Count, "0:00:00 – 00", "a new session is empty"); a.Fail(new Exception("test")); Is(a.G.On && a.Note.Contains("test"), "an error of the window is shown, and it watches on"); a.After(10); Is(!a.Note.Contains("test"), "for a while");
            for (int n = 0; n < 300; n++) Look(a, Gain(a)); Is(a.Looks.Count <= 100, "the bars do not grow for ever"); a.Close(); Is(!a.G.On && a.G.Disposed == 1, "closing ends it");
        }
        // The ring follows softly, and never beyond its ends.
        using (Hidden a = OpenWatch())
        {
            Same(a.Full, 0.0, "empty at first"); a.start.PerformClick(); Look(a, Gain(a)); for (int n = 0; n < 40; n++) a.After(.03); Is(a.Full > .95 && a.Full <= 1, "full after a gain: " + a.Full);
            Look(a, Gain(a, "+1.0Sx Qi", false, 30)); double before = a.Full; a.After(.03); Is(a.Full < before && a.Full > .7, "goes down softly: " + a.Full); for (int n = 0; n < 90; n++) a.After(.03); Is(a.Full > .4 && a.Full < .5, "half empty after half of the time: " + a.Full);
            Look(a, new State { Alerted = true, LastGain = a.Today().AddSeconds(-61) }); for (int n = 0; n < 60; n++) a.After(.03); Is(a.Full < .02, "empty at the alert: " + a.Full); a.Close();
        }
    }

    static void KeepAwake()
    {
        using (Hidden a = OpenWatch())
        {
            Same(a.G.Awake, "False 10", "off at first, ten minutes"); a.afk.Checked = true; Same(a.G.Awake, "True 10", "the switch works at once"); a.start.PerformClick(); a.minutes.Number = 5; Same(a.G.Awake, "True 5", "in the middle of a session too");
            a.G.Next = a.Today().AddSeconds(272); a.Tick(); Same(a.afk.Text + " " + a.afk.Words, "On NEXT 4:32", "the countdown"); a.After(273); Same(a.afk.Words, "WAITING 0:19", "due: how long it waits at most"); a.After(12); Same(a.afk.Words, "WAITING 0:07", "counts down"); a.After(30); Same(a.afk.Words, "WAITING 0:00", "never below nothing"); a.G.See = new State { ClickFails = true, LastGain = a.Today() }; a.Tick(); Same(a.afk.Words, "CANNOT CLICK", "it cannot click"); a.afk.Checked = false; Same(a.afk.Text + a.afk.Words + a.G.Awake, "OffFalse 5", "off");
            a.afk.Checked = true; a.start.PerformClick(); Same(a.afk.Words, "", "no countdown while nothing is watched");
            // The sliders, with the keyboard, the way Windows brings it.
            Is(new Settings(file).Minutes == 5 && new Settings(file).Afk, "saved"); Key(a.minutes, Keys.Right); Same(a.minutes.Number + " " + new Settings(file).Minutes, "6 6", "the arrow keys choose and save"); Key(a.minutes, Keys.Down); Same(a.minutes.Number, 5, "down is less");
            for (int n = 0; n < 9; n++) Key(a.minutes, Keys.Left); Same(a.minutes.Number, AntiAfk.Least, "not below the least"); Key(a.seconds, Keys.Right); Same(a.seconds.Number, 65, "steps of five"); Same(a.seconds.AccessibilityObject.Value, "65 s", "a screen reader hears the number");
            SendMessage(a.minutes.Handle, 0x201, (IntPtr)1, (IntPtr)(18 << 16 | 400)); int far = new Settings(file).Minutes; Is(a.minutes.Number == AntiAfk.Most && far == AntiAfk.Least, "the mouse moves it, and saves nothing yet"); SendMessage(a.minutes.Handle, 0x202, IntPtr.Zero, (IntPtr)(18 << 16 | 400)); Same(new Settings(file).Minutes, AntiAfk.Most, "letting go saves"); a.Close();
        }
        using (Hidden a = Open(1, file)) { Is(a.afk.Checked && a.minutes.Number == AntiAfk.Most && a.seconds.Number == 65 && a.G.Awake == "True 18", "all of it survives: " + a.G.Awake); a.Close(); }
        foreach (string s in new[] { "alert after 9999\r\nclick every 9999|300 18", "alert after -4\r\nclick every 0|15 1", "alert after x\r\nclick every|60 10", "alert after 99999999999999\r\nclick every 2.5|60 10" })
            using (Hidden a = OpenWatch(1, s.Split('|')[0])) { Same(a.seconds.Number + " " + a.minutes.Number, s.Split('|')[1], "a strange number in the file: " + s.Replace("\r\n", ", ")); a.Close(); }
    }
    static void Key(Control c, Keys k) { SendMessage(c.Handle, 0x100, (IntPtr)(int)k, (IntPtr)1); }

    /// <summary>What the watcher asks about alchemy, from its own thread.</summary>
    static void Together()
    {
        using (Hidden a = OpenWatch())
        {
            Func<string> ask = () => { string s = null; Thread t = new Thread(() => s = a.G.Alchemy() + " " + a.G.Brewing()); t.Start(); t.Join(); return s; };
            Same(ask(), "False False", "alchemy is off"); a.P.See = new Status { Step = Step.Ring }; Same(ask(), "False False", "an old step while it is off says nothing");
            Hit(a, Keys.F6); Same(ask(), "True False", "alchemy is on, no brew is open"); a.P.See = new Status { On = true, Text = "Watching. Start a brew." }; Same(ask(), "True False", "still none");
            foreach (Step step in new[] { Step.Ring, Step.Fire, Step.Skip, Step.Continue }) { a.P.See = new Status { On = true, Step = step }; Same(ask(), "True True", "a brew is open: " + step); }
            foreach (string s in new[] { "Reading the pill.", "Pill Tribulation. Watching." }) { a.P.See = new Status { On = true, Text = s }; Same(ask(), "True True", "a brew is open: " + s); }
            Hit(a, Keys.F6); a.P.See = new Status { LookOnly = true, Step = Step.Fire }; Hit(a, Keys.F7); Same(ask(), "False True", "Check View sees a brew"); a.Close();
        }
    }

    /// <summary>A brew that the user walked away from must not keep the click against the idle kick away for hours.</summary>
    static void Left()
    {
        using (Hidden a = OpenWatch())
        {
            Hit(a, Keys.F6);
            Action<Step, bool> game = (step, front) => a.P.See = new Status { On = true, Step = step, GameInFront = front };
            // The watcher asks about once a second, and the window can be too slow to help.
            Func<int, string> wait = n => { int yes = 0, late = 0; for (int i = 0; i < n; i++) { a.Time += 1; if (a.G.Brewing()) yes++; else if (yes == 0) late++; } return yes + " after " + late; };
            // The same order as in Mouse.Click: it asks, brings the game to the front, asks again, clicks and goes back.
            Func<bool> click = () => { if (a.G.Brewing()) return false; bool was = a.P.See.GameInFront; game(a.P.See.Step, true); a.Time += .15; bool ok = !a.G.Brewing(); a.Time += .15; game(a.P.See.Step, was); return ok; };
            foreach (Step step in new[] { Step.Ring, Step.Continue })
            {
                game(step, true); Same(wait(200), "200 after 0", "in front, a brew stays open: " + step); game(step, false); Same(wait(60), "60 after 0", "still open when the user looks at something else: " + step);
                Is(!click(), "so no click yet"); wait(2); Same(wait(300), "0 after 300", "given up after a minute: " + step);
                for (int n = 0; n < 3; n++) { Is(click(), "the click works, although it shows the game: " + step); Same(wait(600), "0 after 600", "and does not bring the brew back"); }
                game(step, true); Same(wait(5), "3 after 2", "the user is back: " + step); game(step, false); Same(wait(20), "20 after 0", "and a short look away changes nothing"); game(step, true); wait(3);
            }
            game(Step.Ring, false); wait(70); for (int n = 0; n < 5; n++) { game(Step.Ring, true); a.Time += 1; Is(!a.G.Brewing(), "in front"); a.Time += .9; Is(!a.G.Brewing(), "not yet 2 seconds"); game(Step.Ring, false); a.Time += .3; Is(!a.G.Brewing(), "a break starts it again"); }
            // Cultivation was off for a while, so nobody asked. The game can have been in front all the time.
            a.Time += 3600; game(Step.Fire, true); Is(a.G.Brewing(), "the first answer after a long time is careful"); a.Time += 3600; game(Step.Fire, false); Is(a.G.Brewing(), "also when the game is not in front"); wait(62); Is(!a.G.Brewing(), "but only for a minute");
            game(Step.None, true); wait(5); Is(!a.G.Brewing(), "no brew, nothing to wait for"); a.Close();
        }
    }

    /// <summary>The one page of Discord, for both modes.</summary>
    static void Alerts()
    {
        const string Id = "123456789012345678";
        using (Hidden a = OpenWatch())
        {
            a.trial.PerformClick(); Is(a.Note.Contains("Paste a webhook link") && a.G.Tests == 0, "a test without a link: " + a.Note); a.Turn(App.Discord);
            a.link.Text = Link1; Same(a.G.Link, Link1, "the watcher gets the link at once"); a.ping.Text = " " + Id + " "; Same(a.G.Ping, Id, "and the ID"); Is(!a.ping.UseSystemPasswordChar && a.link.UseSystemPasswordChar, "only the link is hidden");
            bool bad; foreach (string s in new[] { "1234", "12345678901234567890123", "somebody#1234", "<@" + Id + ">", "１２３４５６７８９０１２３４５６７８" }) { a.ping.Text = s; string n = a.DiscordNote(out bad); Is(bad && n.Contains("17 to 20") && a.G.Ping == "", "a wrong ID pings nobody: " + s); Is(a.tabs[App.Discord].AccessibleName.Contains("needs a look"), "and marks the tab"); }
            Same(a.G.Link, Link1, "but the alerts still go out"); a.ping.Text = ""; a.DiscordNote(out bad); Is(!bad, "no ID is fine"); a.ping.Text = Id;
            a.alerts.Checked = false; Same(a.G.Link, "", "Alerts off: the watcher has no link"); a.Turn(App.Watching); Is(a.Note.Contains("Alerts are switched off, so no alert is sent"), "said on the other page: " + a.Note); a.trial.PerformClick(); Is(a.G.Tests == 0 && a.Note.Contains("Turn on Alerts"), "nothing to test"); a.alerts.Checked = true; Same(a.G.Link, Link1, "on again");
            a.cards.Checked = false; Same(a.G.Link, Link1, "Pill Cards off: the alerts stay"); a.Turn(App.Discord); a.alerts.Checked = false; Same(a.DiscordNote(out bad), "", "both off: the switches say it"); a.alerts.Checked = a.cards.Checked = true;

            a.trial.PerformClick(); Is(Until(() => a.DiscordNote(out bad).Contains("Test sent")) && a.G.Tests == 1 && a.F.Count == 0, "the test of cultivation is an alert"); a.After(1); a.trial.PerformClick(); Is(Until(() => a.G.Tests == 2), "and again"); Until(() => a.DiscordNote(out bad).Contains("Test sent"));
            a.G.Answer = "Discord does not know this webhook link."; a.Turn(App.Watching); a.trial.PerformClick(); Is(Until(() => a.Note.Contains("does not know")), "what went wrong shows in the note: " + a.Note); a.After(30); Is(!a.Note.Contains("does not know"), "for a while");
            a.Go(App.Refine); a.Turn(App.Discord); a.trial.PerformClick(); Is(Until(() => a.F.Count == 1) && a.G.Tests == 3 && a.F.Body(0).Contains("Dao Protector") && !a.F.Body(0).Contains("Cauldron"), "the test of alchemy is a card"); Until(() => a.DiscordNote(out bad).Contains("Test sent"));
            Is(!File.ReadAllText(file).Contains("secret"), "the link is not readable in the file");
            a.link.Text = "https://evil.com/api/webhooks/1/a"; Same(a.G.Link, "", "a wrong link is not used"); a.Go(App.Cultivate); a.Turn(App.Watching); a.start.PerformClick(); Is(a.G.On && a.Note.Contains("no alert is sent"), "it watches without a link, and says so: " + a.Note); Hit(a, Keys.F6); Is(a.P.On, "alchemy plays without one too"); a.link.Text = Link1; a.alerts.Checked = false; a.Close();
        }
        using (Hidden a = Open(1, file)) { Is(a.link.Text == Link1 && a.ping.Text == Id && !a.alerts.Checked && a.cards.Checked, "all of it survives"); Is(a.G.Link == "" && a.G.Ping == Id, "the watcher knows it at once"); a.Close(); }
        foreach (string s in new[] { "discord id 12", "discord id", "discord id abc", "discord id <@" + Id + ">" }) using (Hidden a = OpenWatch(1, s)) { Is(a.ping.Text == "" && a.G.Ping == "", "a broken ID in the file: " + s); a.Close(); }
    }

    /// <summary>A good link is one word and a button. The field is there only while it is needed.</summary>
    static void LinkRow()
    {
        using (Hidden a = OpenWatch())
        {
            bool bad;
            foreach (int mode in new[] { App.Cultivate, App.Refine })
            {
                a.Go(mode); a.Turn(App.Discord); a.link.Text = ""; a.Tick(); Is(a.link.Visible && !a.change.Visible, "no link yet: the field"); Is(a.DiscordNote(out bad).Contains("Copy Webhook URL"), "says where to find it: " + a.DiscordNote(out bad)); Same(a.link.Left, a.ping.Left, "both fields begin at the same place");
                a.link.Text = "https://example.com/x"; a.Tick(); Is(a.link.Visible, "a wrong link: the field stays"); a.ActiveControl = a.link; a.link.Text = Link1; a.Tick(); Is(a.link.Visible, "while the user is in it, it stays too");
                a.ActiveControl = a.ping; a.Tick(); Is(!a.link.Visible && a.change.Visible, "then only the word and the button"); Same(a.DiscordNote(out bad), "", "and nothing below");
                a.change.PerformClick(); Is(a.link.Visible && !a.change.Visible && a.ActiveControl == a.link, "Change opens the field"); a.link.Text = Link2; Key(a.link, Keys.Escape); a.Tick(); Is(!a.link.Visible && a.change.Visible && a.ActiveControl == a.change, "Esc goes back"); Is(a.G.Link == Link1 && new Settings(file).Link == Link1, "to the link from before");
                a.change.PerformClick(); a.link.Text = Link2; a.ActiveControl = a.start; a.Tick(); Is(!a.link.Visible && a.G.Link == Link2, "leaving the field is enough"); a.change.PerformClick(); a.Turn(mode == App.Refine ? App.Play : App.Watching); Is(!a.link.Visible && !a.change.Visible, "another page"); a.Turn(App.Discord); Is(!a.link.Visible && a.change.Visible, "and back: closed again");
                a.change.PerformClick(); SendMessage(a.Handle, 0x201, IntPtr.Zero, (IntPtr)(300 << 16 | 10)); Is(!a.link.Visible && a.change.Visible, "a click beside it closes it too"); a.ActiveControl = a.start;
            }
            Is(a.trial.Visible && !a.check.Visible, "the test of alchemy is in the bottom row"); a.link.Text = ""; a.ActiveControl = a.link; a.link.Text = Link1; Key(a.link, Keys.Escape); a.Tick(); Same(a.G.Link, Link1, "Esc after the first link keeps it"); a.Close();
        }
    }

    /// <summary>The log of alchemy.</summary>
    static void Story()
    {
        Func<Hidden, string> all = a => string.Join("|", a.story.Lines.Select(l => l.Word + ": " + l.Text)), end = a => a.story.Lines.Count == 0 ? "" : a.story.Lines.Last().Word + ": " + a.story.Lines.Last().Text;
        using (Hidden a = Open())
        {
            Is(a.record.Checked && a.P.Log != null, "on at first"); Same(all(a), "", "and empty"); a.Turn(App.Logbook); Is(a.story.Visible && !a.copy.Enabled, "nothing to copy yet");
            a.start.PerformClick(); Same(end(a), "Start: Minigame Only.", "the start"); a.P.See = new Status { On = true }; a.After(.1); a.After(.5); Same(a.story.Lines.Count, 1, "a short moment without the game is not worth a line"); a.After(1); Same(end(a), "Game: Waiting for Roblox to be in front.", "the game is not there"); a.After(5); Same(a.story.Lines.Count, 2, "said once");
            a.P.See = new Status { On = true, GameInFront = true }; a.After(.1); a.After(1.1); Same(end(a), "Game: Roblox is in front.", "it is back"); int so = a.story.Lines.Count;
            a.P.See = new Status { On = true, GameInFront = true, Step = Step.Ring }; a.After(.1); a.After(3); Same(end(a), "Brew: Brew 1 begins.", "a brew"); Same(a.story.Lines.Count, so + 1, "once");
            string then = a.Today().ToString("HH:mm:ss"); Thread t = new Thread(() => { a.P.Log(LogKind.Perfect, "Space 114 ms before the circle (plan 114), speed 2.29"); a.P.Log(LogKind.Miss, "late"); a.P.Log(LogKind.Perfect, "same"); a.P.Log(LogKind.Perfect, "same"); }); t.Start(); t.Join(); Same(a.story.Lines.Count, so + 1, "the player only leaves it there"); a.After(.1);
            Is(all(a).EndsWith("Perfect: Space 114 ms before the circle (plan 114), speed 2.29|Miss: late|Perfect: same|Perfect: same"), "the lines of the player, all of them, in order: " + all(a)); Same(a.story.Lines.Last().Kind, LogKind.Perfect, "with their color"); Same(a.story.Lines.Last().ToString().Substring(0, 8), then, "and the time");
            a.P.See = new Status { On = true, GameInFront = true, Step = Step.Fire, FireIn = 9, FireOut = 1 }; a.After(.1); a.P.See = new Status { On = true, GameInFront = true, Step = Step.Continue, FireIn = 9, FireOut = 1, Brews = 1 }; a.After(.1); Same(end(a), "Fire: 90% in the jade.", "the fire of this brew"); a.After(1);
            a.P.See = new Status { On = true, GameInFront = true, Step = Step.Continue, FireIn = 9, FireOut = 1, Brews = 1, Pills = new[] { P(910) } }; a.After(.1); a.After(1); Same(end(a), "Pill: x9.10, Refined Lightning Pill, 99% pure.", "the pill");
            a.P.See = new Status { On = true, GameInFront = true, Step = Step.Ring, FireIn = 9, FireOut = 1, Brews = 1, Pills = a.P.See.Pills }; a.After(.1); a.P.See = new Status { On = true, GameInFront = true, FireIn = 10, FireOut = 4, Brews = 2, Pills = new[] { P(910), P(0, "", "", -1) } }; a.After(.1);
            Is(all(a).EndsWith("Brew: Brew 2 begins.|Fire: 25% in the jade.|Pill: Not read, Unknown pill."), "the second brew counts for itself: " + all(a));
            a.start.PerformClick(); Same(end(a), "Stop: Stopped.", "stopped by the user"); a.repeat.Checked = true; a.start.PerformClick(); Same(end(a), "Start: Repeat.", "the other way"); so = a.story.Lines.Count; a.P.StopItself("The herbs ran out."); a.After(.1); a.After(3); Same(end(a), "Stop: By itself. The herbs ran out.", "the reason"); Same(a.story.Lines.Count, so + 1, "once");
            Hit(a, Keys.F7); Same(end(a), "Check: Looks for 15 seconds and presses nothing.", "Check View"); a.P.See = new Status { LookOnly = true }; a.After(16); Is(end(a).StartsWith("Check: ") && end(a).Contains("not in front"), "and what it saw: " + end(a));
            a.Fail(new Exception("odd")); Same(end(a), "Error: Something went wrong: odd", "an error of the window"); Same(a.story.Lines.Last().Kind, LogKind.Error, "is red"); a.Turn(App.Play); Hidden.Taken.Add(Keys.F10); Choose(a, 0, Keys.F10); Hidden.Taken.Clear(); Same(end(a), "Error: F10 is used by another program. F6 stays.", "a hotkey");

            a.courier.Pace = .02; a.link.Text = Link1; a.F.Rule = (m, n) => new Answer { Code = 404 }; a.start.PerformClick(); Give(a, P(500)); Until(() => a.courier.Trouble != ""); a.After(.1); a.After(1); Same(a.story.Lines.Count(l => l.Kind == LogKind.Error && l.Text.StartsWith("Discord does not know")), 1, "trouble with Discord, once"); a.start.PerformClick();

            a.Turn(App.Logbook); Is(a.copy.Enabled, "now there is something to copy"); a.copy.PerformClick(); Is(a.Copied.Contains("Space 114 ms before the circle") && a.Copied.Split('\n').Length == a.story.Lines.Count, "Copy takes all lines as text"); Is(!a.Copied.Contains("secret") && !a.Copied.Contains("webhooks"), "never the link"); Same(a.copy.Text, "Copied", "says so"); a.After(3); Same(a.copy.Text, "Copy", "for a moment");
            a.ToClipboard = s => { throw new ExternalException(); }; a.copy.PerformClick(); Is(a.copy.Text != "Copied", "another program holds the clipboard");

            Action<LogKind, string> late = a.P.Log; a.record.Checked = false; Same(a.P.Log, null, "off: the player tells nothing"); so = a.story.Lines.Count; late(LogKind.Miss, "late"); a.start.PerformClick(); a.start.PerformClick(); Same(a.story.Lines.Count, so, "and the window neither"); a.Close();
        }
        using (Hidden a = Open(1, file))
        {
            Is(!a.record.Checked && a.P.Log == null, "the switch survives"); a.record.Checked = true; Is(a.P.Log != null && new Settings(file).Log, "on again"); a.Turn(App.Logbook);
            for (int n = 0; n < 700; n++) a.P.Log(LogKind.Good, "line " + n); a.After(.1); Same(a.story.Lines.Count, LogView.Most, "not more than 500"); Same(a.story.Lines.Last().Text, "line 699", "the newest stay");
            Same(a.story.Back, 0, "stays at the end"); SendMessage(a.story.Handle, 0x20A, (IntPtr)(120 << 16), IntPtr.Zero); Same(a.story.Back, 3, "the wheel goes back"); a.P.Log(LogKind.Good, "more"); a.After(.1); Same(a.story.Back, 4, "a new line does not move what is read"); SendMessage(a.story.Handle, 0x20A, (IntPtr)(-480 << 16), IntPtr.Zero); Same(a.story.Back, 0, "and to the end again");
            Key(a.story, Keys.Home); int top = a.story.Back; Is(top > 480 && top < 500, "Home shows the oldest, and a full page: " + top); Key(a.story, Keys.Up); Same(a.story.Back, top, "not further"); Key(a.story, Keys.End); Same(a.story.Back, 0, "End");
            SendMessage(a.Handle, 0x20A, (IntPtr)(120 << 16), IntPtr.Zero); Same(a.story.Back, 3, "the wheel anywhere on the page"); a.Close();
        }
        // An error can hold a folder with the name of the user, or the link.
        using (Hidden a = Open())
        {
            a.link.Text = Link1; a.Turn(App.Logbook); string[] odd = { @"Access to the path 'C:\Users\Somebody\Dao Protector\settings.txt' is denied.", @"Access to the path ""C:\Users\Some Somebody\x y.txt"" is denied.", @"Error in C:\Users\Some Somebody\x now", "Error in c:/Users/Somebody/x", @"\\server\Users\Somebody\x", @"Could not find 'C:\Users\Al O'Somebody\x'.", @"Error for DESKTOP\Somebody here", "file:///C:/Users/Somebody/x", "Hello " + Environment.UserName + "!",
                "Cannot reach " + Link1, "Cannot reach " + Link1 + ".", "'" + Link1 + "?wait=true' failed", "discord.com/api/webhooks/9/secret-x", "https%3A%2F%2Fdiscord.com%2Fapi%2Fwebhooks%2F111%2Fsecret-One_1", "HTTPS://DISCORD.COM/API/WEBHOOKS/9/SECRET-X", "webhooks/111/secret-y failed", "api webhooks 111 secret-One_1", "token secret-One_1" };
            foreach (string s in odd)
            {
                a.P.Log(LogKind.Error, s); a.After(.1); a.copy.PerformClick(); string seen = (all(a) + a.Copied + a.story.AccessibilityObject.Value).ToLowerInvariant();
                Is(!seen.Contains("somebody") && !seen.Contains("secret") && !seen.Contains(Environment.UserName.ToLowerInvariant()), "no name and no link: " + s + " became " + end(a)); a.Fail(new Exception(s)); Is(!all(a).ToLowerInvariant().Contains("somebody") && !all(a).ToLowerInvariant().Contains("secret"), "in the lines of the window too");
            }
            Is(all(a).Contains("Access to the path (hidden) is denied."), "the rest of the sentence stays: " + a.story.Lines[0].Text); a.P.Log(LogKind.Good, "Space 96 ms before the circle (plan 114), speed 2.30"); a.After(.1); Same(end(a), "Good: Space 96 ms before the circle (plan 114), speed 2.30", "a usual line stays as it is"); a.Close();
        }
        Write("log off"); using (Hidden a = Open(1, file)) { Is(!a.record.Checked, "log off in the file"); a.Close(); }
        Write(""); using (Hidden a = Open(1, file)) { Is(a.record.Checked, "without a word about it: on"); a.Close(); }
        Hidden.Taken.Add(Keys.F6); using (Hidden a = Open()) { Same(end(a), "Error: F6 is used by another program.", "a taken key at the start"); a.Close(); } Hidden.Taken.Clear();
        Write(""); File.SetAttributes(file, FileAttributes.ReadOnly); using (Hidden a = Open(1, file)) { a.Pin(); a.Pin(); a.Tick(); Same(a.story.Lines.Count(l => l.Text.StartsWith("Could not save")), 1, "saving fails, said once"); a.Close(); } File.SetAttributes(file, FileAttributes.Normal);
    }

    /// <summary>The log is drawn only when a line comes, and only for eyes.</summary>
    static void StoryCost()
    {
        bool was = Hidden.Ghost; Hidden.Ghost = true;
        using (Hidden a = Open())
        {
            int drawn = 0; a.story.Paint += (s, e) => drawn++;
            a.Seconds = () => Environment.TickCount / 1000.0; a.Turn(App.Logbook); a.start.PerformClick(); a.P.See = new Status { On = true, GameInFront = true, Step = Step.Ring, Closing = .5 }; Pump(400); drawn = 0; Pump(500); Same(drawn, 0, "no line, no drawing, while the ring moves");
            a.P.Log(LogKind.Good, "x"); Pump(200); Same(drawn, 1, "one line, one drawing"); a.Covered = true; Pump(100); drawn = 0; a.P.Log(LogKind.Good, "y"); Pump(500); Same(drawn, 0, "nothing while it is covered"); a.Covered = false; Pump(500); Same(drawn, 1, "it catches up");
            a.Turn(App.Play); drawn = 0; a.P.Log(LogKind.Good, "z"); Pump(300); Same(drawn, 0, "nothing on another page"); a.Close();
        }
        Hidden.Ghost = was;
    }

    /// <summary>What Windows itself says about windows that lie over each other, far away from every screen.</summary>
    static void Covered()
    {
        using (Hidden a = Open()) using (Hidden b = Open())
        {
            Action<int, int> at = (y, high) => { SetWindowPos(b.Handle, IntPtr.Zero, Hidden.Far.X, Hidden.Far.Y + y, 440, high, 0x10); Application.DoEvents(); };
            at(2000, App.High); Is(a.ReallySeen(100, 340) && a.ReallySeen(16, App.High - 16), "nothing lies over it"); at(0, App.High); Is(!a.ReallySeen(100, 340) && !a.ReallySeen(16, App.High - 16), "covered");
            at(0, 400); Is(!a.ReallySeen(100, 340) && a.ReallySeen(16, App.High - 16), "only the lower part can be seen"); at(400, App.High - 400); Is(a.ReallySeen(100, 340), "only the upper part"); b.Close(); a.Close();
        }
    }

    /// <summary>A new look draws only what it changes, nothing is drawn for nobody, and the taskbar still gets its icon.</summary>
    static void Parts()
    {
        using (Hidden a = OpenWatch())
        {
            a.Seconds = () => Environment.TickCount / 1000.0; a.Today = () => DateTime.Now;
            a.start.PerformClick(); Look(a, Gain(a)); Pump(100); a.Rings = 0; Pump(700); Is(a.Rings >= 17 && a.Rings <= 26, "cultivation moves as smoothly as alchemy: " + a.Rings + " pictures in 0.7 s"); Is(a.Clip.Bottom <= 363 && (a.Clip.Top >= 88 || a.Clip.Bottom <= 44), "and only the ring is drawn: " + a.Clip);
            a.TopCovered = true; Look(a, Gain(a)); Pump(1100); a.Drawn = 0; Pump(300); int calm = a.Drawn; a.Drawn = 0; Look(a, Gain(a, "+137.8Sx Qi", false)); Pump(200);
            Is(calm <= 1 && a.Drawn >= 1 && a.Drawn <= 2, "a new look draws once: " + calm + " before, " + a.Drawn + " after"); Is(a.Clip.Top >= 403 && a.Clip.Bottom <= 490, "only the bars and the facts: " + a.Clip);
            a.Covered = true; Pump(300); a.Drawn = 0; for (int n = 0; n < 5; n++) { Look(a, Gain(a, "+" + n + ".8Sx Qi")); Pump(150); } Same(a.Drawn, 0, "nothing for a covered window"); a.Covered = a.TopCovered = false; Pump(400); Is(a.Drawn > 0, "it catches up");
            a.Drawn = 0; a.Go(App.Refine); Pump(500); a.Drawn = 0; Pump(700); Is(a.Drawn <= 2, "while alchemy is shown and off, the running watch draws next to nothing: " + a.Drawn);
            a.Go(App.Cultivate); ShowWindow(a.Handle, 7); Pump(100); Is(a.WindowState == FormWindowState.Minimized, "is minimized"); a.G.See = new State { Alerted = true, LastGain = a.Today(), Text = "Not cultivating." }; Pump(500); a.Drawn = a.Icons = 0; Pump(2200); Is(a.Icons >= 4 && a.Drawn == 0, "the alarm still blinks on the taskbar: " + a.Icons + " icons"); a.start.PerformClick();
            ShowWindow(a.Handle, 4); Pump(600); a.Drawn = 0; a.Icons = 0; Pump(700); Same(a.Drawn + a.Icons, 0, "nothing at all while idle behind another window"); a.Close();
        }
    }

    static void Cost()
    {
        using (Hidden a = Open(1.5f))
        using (Bitmap b = new Bitmap(a.Width, a.Height))
        {
            a.start.PerformClick(); Fire(a, .4);
            Stopwatch w = Stopwatch.StartNew(); TimeSpan cpu = Process.GetCurrentProcess().TotalProcessorTime;
            double best = 1e9;
            for (int n = 0; n < 40; n++) { double from = w.Elapsed.TotalMilliseconds; a.After(.066); a.Update(); best = Math.Min(best, w.Elapsed.TotalMilliseconds - from); }
            Console.WriteLine("one picture of the fire at 150 %: " + (w.Elapsed.TotalMilliseconds / 40).ToString("0.0") + " ms, the quickest " + best.ToString("0.0") + " ms, processor " + ((Process.GetCurrentProcess().TotalProcessorTime - cpu).TotalMilliseconds / 40).ToString("0.0") + " ms");
            // The quickest one, because other programs slow the rest down.
            Is(best < 4, "a picture is quick to draw");
            a.Go(App.Cultivate); a.start.PerformClick(); w.Restart(); best = 1e9;
            for (int n = 0; n < 60; n++) { if (n % 30 == 0) a.G.See = Gain(a); double from = w.Elapsed.TotalMilliseconds; a.After(.033); a.Update(); best = Math.Min(best, w.Elapsed.TotalMilliseconds - from); }
            Console.WriteLine("one picture of cultivation at 150 %: " + (w.Elapsed.TotalMilliseconds / 60).ToString("0.0") + " ms, the quickest " + best.ToString("0.0") + " ms"); Is(best < 4, "a picture of cultivation too");
            a.Close();
        }
    }

    // ---- Pills and Discord. Nothing here ever reaches the real Discord.

    const string Link1 = "https://discord.com/api/webhooks/111/secret-One_1", Link2 = "https://canary.discord.com/api/webhooks/222/secret-Two_2";
    static Pill P(int times, string name = "Refined Lightning Pill", string grade = "Flawless", int purity = 99, string lasts = "6:30") { return new Pill { Times = times, Name = name, Grade = grade, Purity = purity, Lasts = lasts }; }
    static readonly string Body1 = Webhook.Card(new[] { P(910) }, "80%", TimeSpan.FromMinutes(5), false, "");
    static Dictionary<string, object> Card(string json) { return (Dictionary<string, object>)((object[])((Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(json))["embeds"])[0]; }
    static string Fields(string json) { return string.Join(" | ", ((object[])Card(json)["fields"]).Cast<Dictionary<string, object>>().Select(f => f["name"] + "=" + f["value"])).Replace("\n", "/").Replace("`", ""); }
    static bool Until(Func<bool> ok, int ms = 3000) { Stopwatch w = Stopwatch.StartNew(); while (w.ElapsedMilliseconds < ms) { if (ok()) return true; Application.DoEvents(); Thread.Sleep(5); } return ok(); }

    static void Links()
    {
        foreach (string s in new[] { Link1, Link2, "https://ptb.discord.com/api/webhooks/1/a", "https://discordapp.com/api/webhooks/1/a", "https://discord.com/api/v10/webhooks/1/a" }) Is(Webhook.IsLink(s), "a good link");
        foreach (string s in new[] { "", "hello", "http://discord.com/api/webhooks/1/a", "https://discord.com.evil.com/api/webhooks/1/a", "https://evil.com/discord.com/api/webhooks/1/a", "https://discord.com@evil.com/api/webhooks/1/a", "https://xdiscord.com/api/webhooks/1/a", "https://discord.com/api/webhooks/1", "https://discord.com/api/webhooks/a/a", "https://discord.com/api/webhooks/1/a/../b", "https://discord.com/api/webhooks/1/a?wait=true", "https://discord.com/api/webhooks/1/a\n", "https://discord.com:99/api/webhooks/1/a", "https://discord.com/channels/1/2", "https://discord.com/api/webhooks/1/" + new string('a', 400) })
            Is(!Webhook.IsLink(s), "refused: " + s);
    }

    static void Cards()
    {
        Pill[] some = { P(910), P(1000), P(910), P(0), P(910), P(1000), P(725) };
        Same(string.Join(" ", Webhook.Tally(some).Select(n => Webhook.Times(n.Key) + ":" + n.Value)), "x10.00:2 x9.10:3 x7.25:1 Not read:1", "counted, the highest first");
        string run = Webhook.Card(some, "77%", TimeSpan.FromMinutes(65.5), false, "not yet");
        Same(Fields(run), "Refined Lightning Pill (7)=/x10.00      2/x9.10       3/x7.25       1/Not read    1/ | Total Made=7 | Perfect Rings=77% | Running Time=1 h 05 min", "the fields");
        Same(Card(run)["title"], "x7.25  Refined Lightning Pill", "the newest pill is the title"); Same(Card(run)["description"], "Newest pill: Flawless, 99% pure, lasts 6:30", "and what it is");
        Is(run.Contains("\"allowed_mentions\":{\"parse\":[]}") && run.Contains("Refining") && !run.Contains("not yet"), "no pings, and still refining");
        string end = Webhook.Card(some, "77%", TimeSpan.FromMinutes(12), true, "Out of herbs: Spirit Grass 0/3"); Is(end.Contains("Finished") && Fields(end).EndsWith("Running Time=12 min | Why It Stopped=Out of herbs: Spirit Grass 0/3"), "finished, with the reason: " + Fields(end));
        Is(!Webhook.Card(some, "77%", TimeSpan.Zero, true, "").Contains("Why It Stopped"), "no reason when the user stopped it");
        Is(!Webhook.Card(some, "77%", TimeSpan.Zero, true, @"Error in C:\Users\Somebody\x").Contains("Somebody"), "no path, because it holds the name of the user");

        string two = Fields(Webhook.Card(new[] { P(910), P(500, "Calm Mind Pill"), P(910), P(0, "", "", -1, "") }, "–", TimeSpan.Zero, false, ""));
        Is(two.StartsWith("Refined Lightning Pill (2)=/x9.10       2/ | Calm Mind Pill (1)=/x5.00       1/ | Unknown Pill (1)=/Not read    1/ | Total Made=4"), "grouped by name: " + two);
        string none = Webhook.Card(new[] { P(0, "", "", -1, "") }, "–", TimeSpan.Zero, false, ""); Same(Card(none)["title"], "Unknown Pill", "a pill that was not read"); Is(Card(none)["description"].ToString().Contains("Multiplier not read"), "says so");

        string many = Webhook.Card(Enumerable.Range(0, 60).Select(n => P(500 + n * 7)).ToArray(), "50%", TimeSpan.Zero, true, ""); Is(Fields(many).Contains("+40 more values, 40 pills"), "over 25 different values: " + Fields(many));
        string big = Webhook.Card(Enumerable.Range(0, 4000).Select(n => P(500 + n % 97 * 7, new string((char)('a' + n % 26), 90))).ToArray(), "50%", TimeSpan.FromHours(100), true, new string('x', 900));
        foreach (string s in new[] { many, big })
        {
            object[] f = (object[])Card(s)["fields"]; int all = Card(s)["title"].ToString().Length + Card(s)["description"].ToString().Length + 20; bool fits = f.Length <= 25;
            foreach (Dictionary<string, object> x in f) { string a = x["name"].ToString(), b = x["value"].ToString(); all += a.Length + b.Length; fits &= a.Length > 0 && a.Length <= 256 && b.Length > 0 && b.Length <= 1024; }
            Is(fits && all <= 6000 && Card(s)["title"].ToString().Length <= 256, "inside the limits of Discord: " + f.Length + " fields, " + all + " letters");
        }
        string odd = Webhook.Card(new[] { P(910, "@everyone **Pill** `x` [a](http://b) <@1>\n\"q\"") }, "50%", TimeSpan.Zero, false, ""); string t = Card(odd)["title"].ToString();
        Is(t.IndexOfAny("@*`[]<>\n\"/".ToCharArray()) < 0, "misread signs do nothing in Discord: " + t);

        File.WriteAllText(Path.Combine(dir, "card-refining.json"), Webhook.Named(run)); File.WriteAllText(Path.Combine(dir, "card-finished.json"), Webhook.Card(some.Concat(new[] { P(500, "Calm Mind Pill", "Fine", 71, "12:00"), P(1000) }).ToArray(), "81%", TimeSpan.FromMinutes(71), true, "Refine again is grey. Out of herbs?"));
        File.WriteAllText(Path.Combine(dir, "card-many.json"), many);
    }

    static void Sending()
    {
        // The first makes a card, the next change it.
        Fake f = new Fake(); Courier c = f.New();
        c.Begin(); Is(f.Count == 0, "nothing before the first pill"); c.Update(Body1, false); Is(Until(() => f.Count == 1), "the first pill sends"); c.Update(Body1, false); Is(Until(() => f.Count == 2), "the second too");
        Same(f.Kind(0), "POST new", "first a new card"); Same(f.Kind(1), "PATCH 1001", "then a change of it"); Is(f.Body(0).Contains("username") && !f.Body(1).Contains("username"), "the name only on the new one"); Is(Until(() => c.Sent) && c.Trouble == "", "all is well");
        for (int n = 0; n < 30; n++) c.Update(Webhook.Card(new[] { P(1000 + n) }, "80%", TimeSpan.Zero, false, ""), false);
        Is(Until(() => f.Body(f.Count - 1).Contains("x10.29")), "the newest state arrives"); Is(f.Count <= 4, "30 pills at once make one or two changes: " + (f.Count - 2));
        c.Update(Body1, true); c.Begin(); c.Update(Body1, false); int at = f.Count; Is(Until(() => f.Count >= at + 2 || f.Kind(f.Count - 1) == "POST new")); Same(f.Kind(f.Count - 2) + ", " + f.Kind(f.Count - 1), "PATCH 1001, POST new", "a new run finishes the old card and makes a new one"); c.Finish(1000);

        // Deleted in Discord.
        f = new Fake(); c = f.New(); c.Begin(); c.Update(Body1, false); Until(() => c.Sent); f.Rule = (m, n) => m == "PATCH" && n < 3 ? new Answer { Code = 404, Text = "{\"message\":\"Unknown Message\",\"code\":10008}" } : null;
        c.Update(Body1, false); Is(Until(() => f.Count == 3), "a deleted card"); Same(f.Kind(1) + ", " + f.Kind(2), "PATCH 1001, POST new", "is made again"); c.Update(Body1, false); Is(Until(() => f.Count == 4)); Same(f.Kind(3), "PATCH 1002", "and the new one is changed after that"); c.Finish(1000);

        // Too fast.
        f = new Fake(); c = f.New(); f.Rule = (m, n) => n == 1 ? new Answer { Code = 429, Wait = 20 } : null; c.Begin(); c.Update(Body1, false); Is(Until(() => f.Count == 2), "tries again after 429");
        double gap = f.At(1) - f.At(0); Is(gap >= 390 && gap < 900, "waits as long as Discord says: " + gap.ToString("0") + " ms of 402"); c.Finish(1000);

        // No internet.
        f = new Fake(); c = f.New(); f.Rule = (m, n) => n <= 3 ? new Answer() : null; c.Begin(); c.Update(Body1, false); Is(Until(() => c.Trouble.Contains("cannot be reached")), "says that there is no internet"); Is(Until(() => f.Count == 4 && c.Sent && c.Trouble == "", 4000), "works again when it is back: " + f.Count + " " + c.Trouble); c.Finish(1000);
        f = new Fake(); c = f.New(); c.Pace = .002; f.Rule = (m, n) => new Answer { Code = 503 }; c.Begin(); c.Update(Body1, false); Until(() => f.Count == 6); Thread.Sleep(300); Same(f.Count, 6, "gives up after a few times"); f.Rule = null; c.Update(Body1, false); Is(Until(() => c.Sent), "the next pill tries again"); c.Finish(1000);
        f = new Fake(); c = f.New(); f.Rule = (m, n) => { if (n == 1) throw new InvalidOperationException("odd"); return null; }; c.Begin(); c.Update(Body1, false); Is(Until(() => c.Sent), "an unexpected error does not end it"); c.Finish(1000);
        f = new Fake(); c = f.New(); f.Rule = (m, n) => new Answer { Code = 200, Text = "<html>" }; c.Begin(); c.Update(Body1, false); Until(() => c.Trouble != ""); c.Update(Body1, false); c.Update(Body1, true); Thread.Sleep(150); Same(f.Count, 1, "an answer without a number makes no flood"); c.Finish(1000);

        // The link itself.
        f = new Fake(); c = f.New(); f.Rule = (m, n) => new Answer { Code = 404, Text = "{\"code\":10015}" }; c.Begin(); c.Update(Body1, false); Is(Until(() => c.Trouble.Contains("does not know")), "a link that is gone"); c.Update(Body1, false); Thread.Sleep(150); Same(f.Count, 1, "is not tried again");
        f.Rule = null; c.Link = Link2; Is(Until(() => c.Sent), "a new link gets the card at once"); Is(f.Url(f.Count - 1).StartsWith(Link2) && f.Kind(f.Count - 1) == "POST new" && c.Trouble == "", "there"); c.Finish(1000);
        f = new Fake(); c = f.New(); c.Link = ""; c.Begin(); c.Update(Body1, false); c.Update(Body1, true); Thread.Sleep(100); Same(f.Count, 0, "no link, nothing sent"); c.Link = Link1; Thread.Sleep(100); Same(f.Count, 0, "what ended before stays unsent"); c.Link = ""; c.Begin(); c.Update(Body1, false); c.Link = Link1; Is(Until(() => f.Count == 1), "switched on in the middle: sends"); c.Finish(1000);

        // The end, and never in the way.
        f = new Fake { Slow = 6000 }; c = f.New(); c.Begin(); Stopwatch w = Stopwatch.StartNew(); c.Update(Body1, false); c.Update(Body1, true); Is(w.ElapsedMilliseconds < 200, "nobody waits for the internet: " + w.ElapsedMilliseconds + " ms"); w.Restart(); c.Finish(3000); Is(w.ElapsedMilliseconds >= 2900 && w.ElapsedMilliseconds < 3500, "closing waits 3 seconds at most: " + w.ElapsedMilliseconds + " ms");
        f = new Fake(); c = f.New(); c.Pace = 1; c.Begin(); c.Update(Body1, false); Until(() => f.Count == 1); c.Update(Webhook.Card(new[] { P(910) }, "80%", TimeSpan.Zero, true, ""), true); w.Restart(); c.Finish(3000); Is(f.Count == 2 && f.Body(1).Contains("Finished") && w.ElapsedMilliseconds < 1000, "the last state goes out before closing, without the usual pause");
        w.Restart(); new Fake().New().Finish(3000); Is(w.ElapsedMilliseconds < 100, "nothing to send, nothing to wait for");
    }

    /// <summary>The real way over the internet, but to a small server on this PC.</summary>
    static void Internet()
    {
        TcpListener door = new TcpListener(System.Net.IPAddress.Loopback, 0); door.Start(); string home = "http://127.0.0.1:" + ((System.Net.IPEndPoint)door.LocalEndpoint).Port + "/";
        string[] answers = { "200 OK\r\n|{\"author\":{\"id\":\"5\"},\"id\":\"77\"}", "429 Slow\r\nRetry-After: 9\r\n|{\"retry_after\":1.25}", "429 Slow\r\nRetry-After: 7\r\n|busy", "404 No\r\n|{\"code\":10008}", "302 Away\r\nLocation: " + home + "other\r\n|", "500 Bad\r\n|", "cut" };
        List<string> asked = new List<string>();
        Thread server = new Thread(() =>
        {
            foreach (string answer in answers) using (TcpClient one = door.AcceptTcpClient()) using (NetworkStream s = one.GetStream())
            {
                StringBuilder all = new StringBuilder(); byte[] part = new byte[4096]; int n;
                while (!all.ToString().EndsWith("!end") && (n = s.Read(part, 0, part.Length)) > 0) all.Append(Encoding.UTF8.GetString(part, 0, n));
                lock (asked) asked.Add(all.ToString());
                if (answer == "cut") continue;
                string[] a = answer.Split('|'); byte[] data = Encoding.UTF8.GetBytes("HTTP/1.1 " + a[0] + "Content-Length: " + a[1].Length + "\r\nConnection: close\r\n\r\n" + a[1]); s.Write(data, 0, data.Length);
            }
        }) { IsBackground = true }; server.Start();
        Answer[] got = answers.Select((x, n) => Webhook.Send(n == 0 ? "PATCH" : "POST", home + "hook", "丹!end")).ToArray();
        server.Join(3000); door.Stop();
        Same(string.Join(" ", got.Select(a => a.Code)), "200 429 429 404 302 500 0", "the answers of a server"); Same(Webhook.Value(got[0].Text, "id"), "77", "finds the number of the card"); Same(got[1].Wait + " " + got[2].Wait, "1.25 7", "finds how long to wait");
        Is(asked[0].StartsWith("PATCH /hook") && asked[0].Contains("application/json") && asked[0].Contains("丹") && !asked[0].Contains(Environment.UserName), "sends the message, and nothing about this PC"); Same(asked.Count, answers.Length, "does not follow to another address");
        Same(Webhook.Send("POST", home + "hook", "x").Code, 0, "nobody there");
    }

    /// <summary>The hidden link shows only whole dots, at both edges of its field, wherever the caret is.</summary>
    static void WholeDots()
    {
        foreach (float size in new[] { 1f, 1.25f, 1.5f, 1.75f, 2f }) using (Hidden a = Open(size))
        {
            a.Turn(App.Discord); a.link.Text = Link1 + new string('x', 100); a.Tick(); a.change.PerformClick();
            foreach (int caret in new[] { a.link.TextLength, 0 })
            {
                a.link.Select(caret, 0); a.link.ScrollToCaret(); List<int> wide = new List<int>();
                using (Bitmap b = new Bitmap(a.link.Width, a.link.Height))
                {
                    a.link.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); int run = 0;
                    for (int x = 0; x <= b.Width; x++)
                    {
                        bool lit = false; if (x < b.Width) for (int y = 0; y < b.Height; y++) lit |= b.GetPixel(x, y).G > 100;
                        if (lit) run++; else if (run > 0) { wide.Add(run); run = 0; }
                    }
                }
                Is(wide.Count > 15 && wide.Max() - wide.Min() <= 1, "whole dots at " + size + ", caret at " + caret + ": " + string.Join(" ", wide));
            }
        }
    }

    static void PillsInWindow()
    {
        Fake f;
        using (Hidden a = Open())
        {
            f = a.F; a.courier.Pace = .02;
            a.Turn(2); a.link.Text = "  " + Link1 + " "; Same(Note(a), "", "a pasted link is taken, nothing more to say");
            string saved = File.ReadAllText(file); Is(!saved.Contains("secret") && !saved.Contains("webhooks") && saved.Contains("discord link "), "it is not readable in the file"); Same(new Settings(file).Link, Link1, "but this user gets it back");
            Is(a.link.UseSystemPasswordChar, "and it is hidden in the window");
            a.start.PerformClick(); Give(a); Same(a.Made.Length + " " + f.Count, "0 0", "no pill, no card");
            Give(a, P(910)); Same(a.Big, "x9.10", "shows the new pill in the ring"); Is(a.tabs[1].AccessibleName.Contains("1"), "and on the tab"); Is(Until(() => f.Count == 1), "the first pill makes the card"); Pump(60);
            Give(a, P(910), P(1000)); a.After(70); Is(Until(() => f.Count == 2) && f.Kind(1) == "PATCH 1001", "the second changes it"); a.After(1); a.After(1); Pump(80); Same(f.Count, 2, "nothing new, nothing sent"); Same(Note(a), "", "all is well, nothing to say");
            Pill[] before = a.P.See.Pills; a.P.On = false; a.P.See = new Status { GameInFront = true, Pills = before }; a.After(.1); Pump(60); Same(f.Count, 2, "stopped by itself: waits a moment for the reason");
            a.P.See = new Status { GameInFront = true, Pills = before, StoppedWhy = "Out of herbs" }; a.After(.1); Is(Until(() => f.Count == 3) && f.Body(2).Contains("Finished") && f.Body(2).Contains("Out of herbs") && f.Body(2).Contains("1 min"), "then it is finished, with the reason and the time");
            a.After(5); a.After(5); Pump(60); Same(f.Count, 3, "only once"); Same(a.Made.Length, 2, "the counts stay in the window");

            a.P.Late = true; a.start.PerformClick(); a.After(.1); Pump(60); Same(a.Made.Length + " " + f.Count, "0 3", "the pills of the old run do not count for the new one");
            Give(a, P(500)); Is(Until(() => f.Count == 4) && f.Kind(3) == "POST new", "a new run gets a new card"); a.start.PerformClick(); Is(Until(() => f.Count == 5) && f.Body(4).Contains("Finished") && !f.Body(4).Contains("Why It"), "Stop finishes it without a reason");
            a.start.PerformClick(); a.cards.Checked = false; Give(a, P(500)); Pump(80); Same(f.Count, 5, "switched off, nothing sent"); a.cards.Checked = true; Is(Until(() => f.Count == 6), "switched on again"); Pump(50);
            f.Rule = (m, n) => new Answer { Code = 404, Text = "{\"code\":10015}" }; Give(a, P(500), P(500)); Is(Until(() => a.courier.Trouble != "")); a.After(.1); Is(Note(a).Contains("does not know") && a.tabs[2].AccessibleName.Contains("needs a look"), "trouble shows on the page and on its tab");
            f.Rule = null; a.link.Text = Link2; Is(Until(() => f.Url(f.Count - 1).StartsWith(Link2)), "a new link works at once"); int all = f.Count;
            a.link.Text = "https://evil.com/api/webhooks/1/a"; Is(Note(a).Contains("not a Discord webhook link") && new Settings(file).Link == "", "a wrong link is refused"); Give(a, P(500), P(500), P(500)); Pump(80); Same(f.Count, all, "and nothing goes there");
            a.link.Text = Link1; Until(() => f.Count > all); a.Close(); Is(f.Body(f.Count - 1).Contains("Finished"), "closing sends the final state"); Same(a.P.Disposed, 1, "and ends the player");
        }
        // The user stops while the player still reads the newest pill (seen live: two pills made, one on the card).
        using (Hidden a = Open())
        {
            f = a.F; a.courier.Pace = .02; a.Turn(2); a.link.Text = Link1;
            a.start.PerformClick(); Give(a, P(235)); Until(() => f.Count == 1); Pump(60); a.start.PerformClick(); Is(Until(() => f.Count == 2) && f.Body(1).Contains("Finished"), "Stop finishes the card at once"); Pump(60);
            a.P.See = new Status { GameInFront = true, Pills = new[] { P(235), P(300) } }; a.After(.3);
            Is(Until(() => f.Count == 3) && f.Kind(2).StartsWith("PATCH") && f.Body(2).Contains("Finished") && f.Body(2).Contains("(2)") && f.Body(2).Contains("x3.00"), "a pill that was still being read at Stop comes onto the same card"); Pump(60);
            a.After(5); a.P.See = new Status { GameInFront = true, Pills = new[] { P(235), P(300), P(400) } }; a.After(.1); Pump(80); Same(f.Count, 3, "a pill that Check View sees later is not from this run");
            a.start.PerformClick(); a.After(.1); a.start.PerformClick(); a.After(.1); Pump(60); Same(f.Count, 3, "stopped before the first pill: no card yet");
            a.P.See = new Status { GameInFront = true, Pills = new[] { P(500) } }; a.After(.3); Is(Until(() => f.Count == 4) && f.Kind(3) == "POST new" && f.Body(3).Contains("Finished"), "then its pill makes the card"); Pump(60);
            a.start.PerformClick(); Give(a, P(500)); Until(() => f.Count == 5); Pump(60); a.start.PerformClick(); Until(() => f.Count == 6); Pump(60); a.P.See = new Status { GameInFront = true, Pills = new[] { P(500), P(700) } }; a.start.PerformClick();
            Is(Until(() => f.Count == 7) && f.Kind(6).StartsWith("PATCH") && f.Body(6).Contains("x7.00") && f.Body(6).Contains("Finished"), "started again at once: the late pill still comes onto the old card"); Pump(60); a.start.PerformClick(); a.After(5); int so = f.Count;
            a.start.PerformClick(); Give(a, P(500)); Until(() => f.Count == so + 1); a.P.AtEnd = new[] { P(500), P(600) }; a.Close(); Is(f.Body(f.Count - 1).Contains("Finished") && f.Body(f.Count - 1).Contains("x6.00"), "closing in the middle of the reading: the last pill counts too");
        }
        File.Delete(file); { Settings s = new Settings(file); s.Link = Link1; s.Cards = true; s.Alchemy = true; s.Save(); }
        using (Hidden a = Open(1, file)) { Is(a.link.Text == Link1 && a.cards.Checked, "the link survives"); a.cards.Checked = false; a.Close(); Same(a.F.Count, 0, "a start without pills sends nothing"); }
        using (Hidden a = Open(1, file))
        {
            Is(!a.cards.Checked, "so does the switch"); a.Turn(2); a.trial.PerformClick(); Is(Until(() => Note(a).Contains("Test sent")), "the test: " + Note(a)); Is(a.F.Count == 1 && a.F.Body(0).Contains("\"Test\"") && a.F.Url(0) == Link1 + "?wait=true", "sends one message");
            a.F.Rule = (m, n) => new Answer(); a.trial.PerformClick(); Is(Until(() => Note(a).Contains("cannot be reached")), "a test without internet: " + Note(a)); a.link.Text = ""; a.trial.PerformClick(); Is(Note(a).Contains("Paste a webhook link first"), "a test without a link"); a.Close(); Same(a.F.Count, 2, "sends nothing");
        }
        foreach (string s in new[] { "discord link", "discord link ", "discord link abc", "discord link AAAA", "discord link !!!!" }) { Write("repeat on\r\nstart key F9\r\n" + s); using (Hidden a = Open(1, file)) { Is(a.link.Text == "" && a.repeat.Checked && a.Keys0() == "F9 F7", "a broken link spoils nothing: " + s); a.Close(); } }
        Is(!Fake.Said.Any(s => s.Contains("secret") || s.Contains("webhooks/")), "the link is in no sentence, card or name");
    }
    static string Note(Hidden a) { bool bad; string s = a.DiscordNote(out bad); Fake.Said.Add(s + a.Note + a.AccessibleDescription + string.Join("", a.tabs.Select(t => t.AccessibleName))); return s; }
    /// <summary>These are the pills now.</summary>
    static void Give(Hidden a, params Pill[] pills) { a.P.See = new Status { On = true, GameInFront = true, Perfect = 8, Good = 2, Brews = pills.Length, Pills = pills }; a.After(.1); }

    // ---- Pictures of every state

    static Status Some(Step step) { return new Status { On = true, GameInFront = true, Step = step, Perfect = 41, Good = 9, Miss = 3, Rings = 53, Brews = 6, FireIn = 88, FireOut = 7, Text = step == Step.None ? "Watching. Start a brew." : step == Step.Ring ? "Pressing Space when the ring meets the circle." : step == Step.Fire ? "Keeping the fire in the jade zone." : "Going on." }; }
    static void Fire(Hidden a, double ball) { Status s = Some(Step.Fire); s.Ball = ball; s.ZoneTop = .32; s.ZoneBottom = .58; a.P.See = s; a.After(3); }

    static void PictureOf(int size, string name, Action<Hidden> show)
    {
        using (Hidden a = Open(size / 100f))
        {
            show(a);
            // Windows Forms itself also cuts a window to the size of the screen. This goes around it.
            if (size >= 150) SetWindowPos(a.Handle, IntPtr.Zero, 0, 0, 440 * size / 100, App.High * size / 100, 0x16);
            using (Bitmap b = new Bitmap(a.Width, a.Height)) { a.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); b.Save(Path.Combine(dir, name + "-" + size + ".png"), ImageFormat.Png); }
            Same(a.Width, (int)Math.Round(440 * size / 100f), "width of " + name); Same(a.ClientSize.Height, (int)Math.Round(App.High * size / 100f), "height of " + name + " at " + size);
            a.Close();
        }
    }

    /// <summary>As if it had played for a while.</summary>
    static void Play(Hidden a)
    {
        a.start.PerformClick(); a.P.See = new Status { On = true, GameInFront = true }; a.After(.1);
        Status s = new Status { On = true, GameInFront = true };
        for (int n = 0; n < 53; n++)
        {
            int kind = n % 17 == 11 ? 2 : n % 6 == 4 ? 1 : 0;
            s = new Status { On = true, GameInFront = true, Perfect = s.Perfect + (kind == 0 ? 1 : 0), Good = s.Good + (kind == 1 ? 1 : 0), Miss = s.Miss + (kind == 2 ? 1 : 0), LastGrade = kind == 0 ? "Perfect" : kind == 1 ? "Good" : "Miss" };
            a.P.See = s; a.After(.1);
        }
        a.P.See = Some(Step.None); a.After(3);
    }

    /// <summary>As if it had watched for a while. Then this look comes.</summary>
    static void Train(Hidden a, State end)
    {
        a.link.Text = Link1; a.start.PerformClick();
        for (int n = 0; n < 83; n++) { a.Time += n == 0 ? 4900 : 1; Look(a, n % 13 == 5 ? Gain(a, "+137.8Sx " + (end.Kind ?? "Qi"), false, 1) : Gain(a, "+137.8Sx " + (end.Kind ?? "Qi"))); if (n == 0) a.Time -= 4900; }
        a.Time += 4900;
        for (int n = 0; end.Alerted && n < 24; n++) { a.Time += 1; Look(a, Gain(a, null, false, n)); }
        end.LastGain += a.Today() - Hidden.Day; Look(a, end); for (int n = 0; n < 40; n++) a.After(.033);
    }
    static DateTime Ago(double seconds) { return Hidden.Day.AddSeconds(-seconds); }

    static void WatchPictures(int size)
    {
        Action<string, Action<Hidden>> of = (name, show) => PictureOf(size, "watch-" + name, a => { a.Go(App.Cultivate); show(a); });
        State qi = new State { Seen = true, View = View.Gain, Kind = "Qi", Gain = "+137.8Sx Qi", LastGain = Ago(0), Text = "Cultivating: +137.8Sx Qi" };
        of("idle", a => { });
        of("idle-ready", a => { a.link.Text = Link1; a.Tick(); });
        of("linking", a => { a.link.Text = Link1; a.start.PerformClick(); for (int n = 0; n < 30; n++) a.After(.033); });
        of("no-link", a => { a.start.PerformClick(); Look(a, new State { LastGain = a.Today(), Text = "No gain seen for 3 seconds." }); a.After(.1); });
        of("qi", a => Train(a, qi));
        of("physique", a => { a.afk.Checked = true; a.G.Next = Hidden.Day.AddSeconds(5400); Train(a, new State { Seen = true, View = View.Gain, Kind = "Physique", Gain = "+104.6Sx Physique", LastGain = Ago(0), Text = "Cultivating: +104.6Sx Physique" }); a.G.Next = a.Today().AddSeconds(512); a.Tick(); });
        of("draining", a => Train(a, new State { Kind = "Qi", Gain = "+137.8Sx Qi", LastGain = Ago(31), Text = "No gain seen for 31 seconds." }));
        of("training", a => Train(a, new State { Seen = true, Kind = "Physique", LastGain = Ago(0), Text = "Cultivating." }));
        of("paused", a => { Hit(a, Keys.F6); a.Go(App.Cultivate); Train(a, new State { Held = true, Kind = "Qi", Gain = "+137.8Sx Qi", LastGain = Ago(0), Text = "Paused while alchemy is on." }); });
        of("stopped", a => Train(a, new State { Alerted = true, Alerts = 1, Kind = "Qi", Gain = "+137.8Sx Qi", LastGain = Ago(84), Text = "Not cultivating. Alert sent." }));
        of("stopped-trouble", a => Train(a, new State { Alerted = true, Alerts = 14, Kind = "Qi", Gain = "+137.8Sx Qi", LastGain = Ago(4000), Text = "Roblox lost its connection. Discord cannot be reached. Check your internet." }));
        of("no-game", a => Train(a, new State { View = View.Closed, LastGain = Ago(20), Text = "Roblox is not open." }));
        of("no-view", a => { a.afk.Checked = true; Train(a, new State { View = View.Minimized, ClickFails = true, LastGain = Ago(312), Text = "Roblox is minimized. Open its window. Alert sent." }); a.G.Next = a.Today(); a.Tick(); });
        of("waiting", a => { a.afk.Checked = true; Train(a, qi); a.G.Next = a.Today().AddSeconds(-6); a.Tick(); });
        of("alchemy-stopped", a => { Hit(a, Keys.F6); a.P.StopItself("The herbs ran out."); a.Go(App.Cultivate); Train(a, qi); });
        of("discord-empty", a => a.Turn(App.Discord));
        of("discord-ready", a => { a.Turn(App.Discord); a.ping.Text = "12345678901234567890"; Train(a, qi); });
        of("discord-wrong-id", a => { a.Turn(App.Discord); a.link.Text = Link1; a.ping.Text = "somebody#1234"; });
        of("discord-off", a => { a.Turn(App.Discord); a.link.Text = Link1; a.alerts.Checked = a.cards.Checked = false; });
        of("tested", a => { a.link.Text = Link1; a.trial.PerformClick(); Until(() => a.Note.StartsWith("Test sent")); });
        PictureOf(size, "alchemy-alert", a => { Play(a); a.G.On = true; Look(a, new State { Alerted = true, LastGain = a.Today(), Text = "Roblox is not open." }); a.Time = Math.Floor(a.Time) + 5; a.Tick(); });
    }

    /// <summary>A brew for the log, with made-up numbers.</summary>
    static void Tale(Hidden a, bool trouble)
    {
        a.Time = 30000; a.start.PerformClick(); Status s = Some(Step.Ring); s.Brews = 0; s.FireIn = s.FireOut = 0; a.P.See = s; a.After(2);
        a.P.Log(LogKind.Perfect, "Space 114 ms before the circle (plan 114), speed 2.29"); a.After(3); a.P.Log(LogKind.Perfect, "Space 118 ms before the circle (plan 114), speed 2.31"); a.After(3); a.P.Log(LogKind.Good, "Space 96 ms before the circle (plan 114), speed 2.30"); a.After(4);
        s = Some(Step.Continue); s.Brews = 1; s.FireIn = 92; s.FireOut = 8; a.P.See = s; a.After(2); s = Some(Step.Continue); s.Brews = 1; s.FireIn = 92; s.FireOut = 8; s.Pills = new[] { P(910) }; a.P.See = s; a.After(6);
        if (!trouble) return;
        a.P.Log(LogKind.Miss, "Space came late, because a look took too long. Speed 3.04"); a.After(1); a.P.Log(LogKind.Error, "The picture of the screen could not be taken, because another program holds it. It is tried again in a moment."); a.After(1); a.P.StopItself("Refine again is grey. Out of herbs?"); a.After(2);
    }

    static void Pictures(int size)
    {
        WatchPictures(size);
        PictureOf(size, "idle", a => { });
        PictureOf(size, "click-the-game", a => a.start.PerformClick());
        PictureOf(size, "watching", a => { Play(a); a.After(1.3); });
        PictureOf(size, "repeat", a => { a.repeat.Checked = true; Play(a); a.After(1.9); });
        PictureOf(size, "ring-far", a => { Play(a); Status s = Some(Step.Ring); s.Closing = .8; a.P.See = s; a.After(3); });
        PictureOf(size, "ring-near", a => { Play(a); Status s = Some(Step.Ring); s.Closing = .12; a.P.See = s; a.After(3); });
        PictureOf(size, "ring-none", a => { Play(a); a.P.See = Some(Step.Ring); a.After(3); });
        PictureOf(size, "fire-in", a => { Play(a); Fire(a, .45); });
        PictureOf(size, "fire-out", a => { Play(a); Fire(a, .86); });
        foreach (string grade in new[] { "Perfect", "Good", "Miss" })
            PictureOf(size, "grade-" + grade.ToLower(), a =>
            {
                Play(a); Status s = Some(Step.Ring); s.LastGrade = grade; s.Closing = .6;
                if (grade == "Perfect") s.Perfect = 60; else if (grade == "Good") s.Good = 60; else s.Miss = 60;
                a.P.See = s; a.After(.1); a.After(.25);
            });
        PictureOf(size, "skip", a => { Play(a); a.P.See = Some(Step.Skip); a.After(3); });
        PictureOf(size, "result", a => { Play(a); a.P.See = Some(Step.Continue); a.After(3); });
        PictureOf(size, "check-view", a => { a.check.PerformClick(); a.P.See = new Status { LookOnly = true, GameInFront = true, Text = "I see the game. No brew is open." }; a.After(3.2); });
        PictureOf(size, "stopped", a => { Play(a); a.P.StopItself("The herbs ran out, so there is nothing left to refine."); a.After(3); });
        PictureOf(size, "no-english", a => { a.start.PerformClick(); a.P.See = new Status { On = true, ReaderMissing = true, GameInFront = true }; a.After(3); });
        PictureOf(size, "not-in-front", a => { Play(a); a.P.See.GameInFront = false; a.After(3); });
        Pill[] made = Enumerable.Range(0, 34).Select(n => P(n % 9 == 4 ? 1000 : n % 5 == 1 ? 875 : n % 11 == 6 ? 0 : n % 7 == 2 ? 640 : 910)).ToArray();
        PictureOf(size, "pills", a => { a.Turn(1); Play(a); a.P.See.Pills = made; a.After(1); a.After(10); });
        PictureOf(size, "pills-many", a => { a.Turn(1); Play(a); a.P.See.Pills = Enumerable.Range(0, 1204).Select(n => P(n % 3 == 0 ? 1000 : 500 + n % 40 * 11, "Nine Heavens Tribulation Lightning Pill", "Heavenly Flawless", 100, "1:06:30")).ToArray(); a.After(1); a.After(10); });
        PictureOf(size, "pills-not-read", a => { a.Turn(1); Play(a); a.P.See.Pills = new[] { P(0, "", "", -1, "") }; a.After(1); a.After(10); });
        PictureOf(size, "pills-none", a => a.Turn(1));
        PictureOf(size, "new-pill", a => { Play(a); Status s = Some(Step.Continue); s.Pills = made; a.P.See = s; a.After(.1); a.After(1); });
        PictureOf(size, "log-empty", a => a.Turn(App.Logbook));
        PictureOf(size, "log-off", a => { a.Turn(App.Logbook); a.record.Checked = false; a.story.Lines.Clear(); });
        PictureOf(size, "log", a => { a.Turn(App.Logbook); Tale(a, false); });
        PictureOf(size, "log-trouble", a => { a.Turn(App.Logbook); Tale(a, true); });
        PictureOf(size, "log-back", a => { a.Turn(App.Logbook); Tale(a, true); a.story.Roll(5); });
        PictureOf(size, "discord-change", a => { a.Turn(2); a.link.Text = Link1; a.Tick(); a.change.PerformClick(); a.Tick(); });
        PictureOf(size, "discord-empty", a => a.Turn(2));
        PictureOf(size, "discord-ready", a => { a.Turn(2); a.link.Text = Link1; });
        PictureOf(size, "discord-off", a => { a.Turn(2); a.link.Text = Link1; a.cards.Checked = false; });
        PictureOf(size, "discord-wrong-link", a => { a.Turn(2); a.link.Text = "https://example.com/hook"; });
        PictureOf(size, "discord-trouble", a => { a.Turn(0); a.link.Text = Link1; a.F.Rule = (m, n) => new Answer { Code = 404 }; Play(a); a.P.See.Pills = made; a.After(.1); Until(() => a.courier.Trouble != ""); a.After(5); });
        PictureOf(size, "discord-trouble-page", a => { a.Turn(2); a.link.Text = Link1; a.F.Rule = (m, n) => new Answer(); a.trial.PerformClick(); Until(() => Note(a).Contains("reached")); a.Tick(); });
        PictureOf(size, "key-waiting", a => a.chips[0].PerformClick());
        PictureOf(size, "key-changed", a => Choose(a, 0, Keys.F8));
        PictureOf(size, "key-refused", a => Choose(a, 0, Keys.G));
        PictureOf(size, "key-refused-moving", a => Choose(a, 1, Keys.Control | Keys.W));
        PictureOf(size, "key-long", a => { Choose(a, 0, Keys.Control | Keys.Alt | Keys.Shift | Keys.PageDown); Choose(a, 1, Keys.Control | Keys.NumPad5); a.After(10); });
        PictureOf(size, "key-longest", a => { Choose(a, 0, Keys.Control | Keys.Alt | Keys.Shift | Keys.Scroll); Choose(a, 1, Keys.Control | Keys.Insert); a.After(10); });
        PictureOf(size, "key-middle", a => { Choose(a, 0, Keys.Control | Keys.Shift | Keys.Home); Choose(a, 1, Keys.Scroll); a.After(10); });
        Hidden.Taken.Add(Keys.F8);
        PictureOf(size, "key-in-use", a => Choose(a, 0, Keys.F8));
        Hidden.Taken.Add(Keys.F6); PictureOf(size, "one-key-taken", a => { });
        Hidden.Taken.Add(Keys.F7); PictureOf(size, "keys-taken", a => { });
        Hidden.Taken.Clear();
    }

    // ---- The moving picture of the README: test\WindowTest.exe film <folder> [size]

    /// <summary>The parts of one round, in pictures. After a round everything looks the same again: the marks have turned by exactly two large ones, and that decides the time for one picture.</summary>
    const int Round = 301, OpenAt = 98, PlayAt = 112, OneRing = 34, FireAt = PlayAt + 2 * OneRing, ResultAt = FireAt + 58;
    const double Beat = Math.PI / 3 / (.12 * (Round - (PlayAt - OpenAt)) + .03 * (PlayAt - OpenAt));

    /// <summary>What the window sees at picture n of the round: some gains, then alchemy with two rings, the fire and a new pill. All of it is made up.</summary>
    static void Scene(Hidden a, int n, ref int gains)
    {
        Pill[] before = { P(640), P(910), P(1000), P(875), P(910) };
        if (n == 0) { a.P.On = false; if (a.mode == App.Refine) a.Turn(App.Play); a.Go(App.Cultivate); a.P.See = Played(41, 5, before); }
        if (n < OpenAt && n % 33 == 0 && n / 33 != 1) a.G.See = Gain(a, new[] { "+137.8Sx Qi", "+137.8Sx Qi", "+141.2Sx Qi", "+137.8Sx Qi" }[gains++ % 4]);
        else if (n == 33) a.G.See = new State { Gain = a.G.See.Gain, Kind = "Qi", LastGain = a.G.See.LastGain, Text = a.G.See.Text };
        if (n == OpenAt) { a.Go(App.Refine); }
        if (n == PlayAt) { a.story.Lines.Clear(); a.start.PerformClick(); a.G.See = new State { Held = true, Gain = a.G.See.Gain, Kind = "Qi", LastGain = a.Today(), Text = "Paused while alchemy is on." }; }
        if (n < PlayAt) return;
        int rings = Math.Min(2, (n - PlayAt) / OneRing);
        Status s = Some(n < FireAt ? Step.Ring : n < ResultAt ? Step.Fire : Step.Continue);
        Status all = Played(41 + rings, n < ResultAt ? 5 : 6, n < ResultAt ? before : before.Concat(new[] { P(1000) }).ToArray()); s.Perfect = all.Perfect; s.LastGrade = "Perfect"; s.Brews = all.Brews; s.Pills = all.Pills;
        if (s.Step == Step.Ring) s.Closing = Math.Max(0, 1 - (n - PlayAt) % OneRing / (OneRing - 4.0));
        if (s.Step == Step.Fire)
        {
            double t = (n - FireAt) / (double)(ResultAt - FireAt), drift = .09 * Math.Sin(t * 4.2 - .6);
            s.ZoneTop = .34 + drift; s.ZoneBottom = .60 + drift; s.Ball = .47 + drift * .8 + .35 * Math.Exp(-7 * t) * Math.Cos(6 * t) + .035 * Math.Sin(t * 13) * t;
        }
        if (s.Step == Step.Continue) { s.FireIn *= 2; s.FireOut *= 2; }
        a.P.See = s;
        // The log shows both rings, then the fire and the pill as they come.
        if (n == PlayAt + 2) a.story.Lines.RemoveAll(e => e.Word == "Pill");
        if (n == PlayAt + OneRing) a.P.Log(LogKind.Perfect, "Space 114 ms before the circle (plan 114), speed 2.29");
        if (n == FireAt) a.P.Log(LogKind.Perfect, "Space 118 ms before the circle (plan 114), speed 2.31");
        if (n == FireAt + 6) a.Turn(App.Logbook);
    }

    static Status Played(int perfect, int brews, Pill[] pills) { Status s = Some(Step.None); s.Perfect = perfect; s.Brews = brews; s.Pills = pills; return s; }

    /// <summary>Writes one round, picture by picture, from the first gain on. It is recorded from the middle of a ring, where nothing but the marks and the emblem turns, so that the end fits the beginning there too.</summary>
    static void Film(string folder, int size)
    {
        Directory.CreateDirectory(folder);
        foreach (string old in Directory.GetFiles(folder, "*.png")) File.Delete(old);
        const int From = PlayAt + OneRing + 14; int gains = 0;
        using (Hidden a = OpenWatch(size / 100f, "alert after 15")) using (Bitmap b = new Bitmap(a.Width, a.Height)) using (Bitmap first = new Bitmap(a.Width, a.Height))
        {
            a.P.Keep = true; a.link.Text = Link1; a.start.PerformClick();
            for (int n = 0; n < 83; n++) { a.Time += 1; Look(a, n % 13 == 5 ? Gain(a, "+137.8Sx Qi", false, 1) : Gain(a)); }
            int apart = 0;
            for (int n = 0; n <= Round + From + Round; n++)
            {
                int at = n % Round;
                Scene(a, at, ref gains); a.After(Beat);
                // The bars of the run before the first ring.
                if (at < PlayAt + 1) { a.Grades = "PPGPPPPGPPPPPGPPMPPPGPPPPPPGPPPPGPPPPPPPGPPPPMPPPPPGPPPPPPPGPPPPPGPPPP"; a.Tick(); }
                if (n < Round + From) continue;
                a.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height));
                if (n == Round + From) using (Graphics g = Graphics.FromImage(first)) g.DrawImageUnscaled(b, 0, 0);
                if (n < Round + From + Round) b.Save(Path.Combine(folder, at.ToString("000") + ".png"), ImageFormat.Png);
                else for (int x = 0; x < b.Width; x++) for (int y = 0; y < b.Height; y++) if (b.GetPixel(x, y) != first.GetPixel(x, y)) apart++;
            }
            a.Close();
            Console.WriteLine(Round + " pictures, one every " + (Beat * 1000).ToString("0.00") + " ms. The picture after the last one differs from the first one in " + apart + " pixels.");
        }
    }
}
