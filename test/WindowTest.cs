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
    public void ClearCounts() { Cleared++; See = new Status { GameInFront = See.GameInFront, Pills = Late ? See.Pills : new Pill[0] }; }
    /// <summary>The real player clears its counts a moment later.</summary>
    public bool Late;
    /// <summary>The pills after the real player has ended: the one it was still reading comes last.</summary>
    public Pill[] AtEnd;
    public void Dispose() { Disposed++; if (AtEnd != null) See = new Status { Pills = AtEnd }; }
    public void StopItself(string why) { on = false; Status s = See; See = new Status { StoppedWhy = why, GameInFront = true, Perfect = s.Perfect, Good = s.Good, Miss = s.Miss, Brews = s.Brews, FireIn = s.FireIn, FireOut = s.FireOut }; }
}

/// <summary>The real window, but off the screen, without real hotkeys, and Windows can never give it the focus.</summary>
class Hidden : App
{
    public static readonly List<Keys> Taken = new List<Keys>();
    public static bool RealKeys, Holding;
    /// <summary>The hotkeys that it holds now, and what it did with them.</summary>
    Dictionary<int, Keys> held; List<string> log;
    public Dictionary<int, Keys> Held { get { return held ?? (held = new Dictionary<int, Keys>()); } }
    public List<string> Log { get { return log ?? (log = new List<string>()); } }
    public string Keys0() { return HotKey.Name(keys[0]) + " " + HotKey.Name(keys[1]); }
    /// <summary>Windows never draws a window that is off the screen. This one is on it, but fully see-through, also for clicks.</summary>
    public static bool Ghost;
    public double Time = 100;
    public int Fronts, Drawn;
    public readonly Pretend P;
    public readonly Fake F;
    public Hidden(Pretend p, Fake f, string file, float scale) : base(p, file, scale, f.Send)
    {
        P = p; F = f; StartPosition = FormStartPosition.Manual; Location = Ghost ? Point.Empty : new Point(-20000, -20000); if (Ghost) Opacity = 0;
        Seconds = () => Time;
    }
    protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x8040000; if (Ghost) p.ExStyle |= 0x80020; return p; } }
    protected override bool ShowWithoutActivation { get { return true; } }
    internal override bool TakeKey(int id, Keys key)
    {
        Log.Add("take " + HotKey.Name(key));
        if (RealKeys ? !base.TakeKey(id, key) : Taken.Contains(key)) return false;
        Held[id] = key; return true;
    }
    internal override void DropKey(int id) { if (Held.ContainsKey(id)) Log.Add("drop " + HotKey.Name(Held[id])); Held.Remove(id); if (RealKeys) base.DropKey(id); }
    internal override bool Down(Keys key) { return Holding; }
    internal override void Front() { Fronts++; }
    public bool Covered;
    internal override bool Seen() { return !Covered; }
    protected override void OnPaint(PaintEventArgs e) { Drawn++; base.OnPaint(e); }
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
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
        if (settings == null) { settings = file; File.Delete(file); }
        Hidden a = new Hidden(new Pretend(), new Fake(), settings, scale);
        a.Show(); Application.DoEvents(); a.Tick(); Look();
        return a;
    }

    [STAThread]
    static int Main(string[] args)
    {
        string root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".."));
        if (args.Length > 0 && args[0] == "icon") { Sign.SaveIcon(Path.Combine(root, @"src\icon.ico")); Console.WriteLine("icon.ico made"); return 0; }
        App.Aware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException += (s, e) => { errors++; Console.WriteLine(e.Exception); };
        dir = Path.Combine(root, @"test\pictures"); Directory.CreateDirectory(dir);
        file = Path.Combine(Path.GetTempPath(), "cauldron-keeper-test-" + Process.GetCurrentProcess().Id + ".txt");
        try
        {
            SettingsSurvive(); Buttons(); Allowed(); HotKeys(); Rebind(); CheckView(); Notes(); Counts(); Hidden.Ghost = true; Minimized(); Cost(); Hidden.Ghost = false; Closing(); OnlyOne(); Sizes(); Controls();
            Links(); Cards(); Sending(); Internet(); PillsInWindow();
            foreach (int size in new[] { 100, 150 }) Pictures(size);
            PictureOf(200, "fire-in", a => { Play(a); Fire(a, .45); });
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
        File.WriteAllText(file, "");
        using (Hidden a = Open(1, file)) { Is(!a.repeat.Checked, "an empty file is fine"); a.Close(); }

        File.WriteAllText(file, "repeat on\r\ntop off"); File.SetAttributes(file, FileAttributes.ReadOnly);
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
            File.WriteAllText(file, rare);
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
            File.WriteAllText(file, rare);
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
            a.Log.Clear(); Type(a, 0, Keys.F8); Same(a.Keys0(), "F8 F7", "a real key message changes the key"); Same(string.Join(", ", a.Log), "take F8, drop F6", "takes the new key before it lets go of the old one");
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

            Hidden.Taken.Add(Keys.F10); a.Log.Clear(); Choose(a, 0, Keys.F10); Same(a.Keys0(), "F9 F7", "a taken key keeps the old one"); Is(a.Note.Contains("F10 is used by another program") && a.Note.Contains("F9"), "says so: " + a.Note); Hit(a, Keys.F9); Is(a.P.On, "the old key still works"); a.End(); Hidden.Taken.Clear();

            Is(a.Keys0() == "F9 F7", "before closing"); a.chips[1].PerformClick(); a.Close();
        }
        using (Hidden a = Open(1, file)) { Same(a.Keys0(), "F9 F7", "the key survives"); Choose(a, 1, Keys.Control | Keys.Alt | Keys.Shift | Keys.PageDown); a.repeat.Checked = true; a.Close(); }
        using (Hidden a = Open(1, file)) { Same(a.Keys0(), "F9 Ctrl+Alt+Shift+Page Down", "a long one too"); Is(a.repeat.Checked, "next to the other choices"); a.Close(); }

        foreach (string s in new[] { "", "start key\r\ncheck key", "start key F12\r\ncheck key W", "start key ??\r\ncheck key 99999999999999", "start key G\r\ncheck key Space", "start key F9\r\ncheck key F9", "start key F7", "check key F6", "start key -1\r\ncheck key 0" })
        {
            File.WriteAllText(file, s);
            using (Hidden a = Open(1, file)) { Same(a.Keys0(), "F6 F7", "falls back: " + s.Replace("\r\n", " | ")); a.Close(); }
        }
        File.WriteAllText(file, "start key nonsense\r\ncheck key F9");
        using (Hidden a = Open(1, file)) { Same(a.Keys0(), "F6 F9", "one broken key does not spoil the other"); a.Close(); }
        File.WriteAllText(file, ""); File.SetAttributes(file, FileAttributes.ReadOnly);
        using (Hidden a = Open(1, file)) { Choose(a, 0, Keys.F8); Same(a.Keys0(), "F8 F7", "a read-only file: the key works"); Is(a.Note.Contains("not be saved"), "a read-only file: says so: " + a.Note); a.Close(); }
        File.SetAttributes(file, FileAttributes.Normal);
    }

    static void Allowed()
    {
        Keys c = Keys.Control, l = Keys.Alt, s = Keys.Shift;
        foreach (Keys k in new[] { Keys.F1, Keys.F6, Keys.F11, c | Keys.F5, Keys.F13, Keys.Insert, Keys.Home, Keys.End, Keys.PageUp, Keys.PageDown, Keys.Pause, Keys.NumPad0, Keys.NumPad9, Keys.Add, Keys.Divide, Keys.Decimal, s | Keys.Home, c | Keys.G, l | Keys.D1, c | s | Keys.P, c | l | Keys.Z })
        {
            Same(HotKey.Refuse(k), null, "allowed: " + HotKey.Name(k));
            File.WriteAllText(file, ""); Settings a = new Settings(file); a.Hot[0] = k; a.Save(); Same(new Settings(file).Hot[0], k, "survives: " + HotKey.Name(k));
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
            a.Drawn = 0; Pump(700); int live = a.Drawn; Is(live >= 17 && live <= 26, "moves smoothly beside the game, but not faster than needed: " + live + " pictures in 0.7 s");
            a.P.See = new Status { On = true }; Pump(100); a.Drawn = 0; Pump(700); live = a.Drawn; Is(live >= 17 && live <= 26, "also while it waits for the game: " + live + " in 0.7 s");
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
        Hidden a = Open(); a.start.PerformClick(); a.Close(); Same(a.P.Disposed, 1, "closing disposes the player"); a.Dispose(); Same(a.P.Disposed, 1, "only once");
        Hidden b = Open(); b.Dispose(); Same(b.P.Disposed, 1, "disposing the window disposes the player");
        Hidden c = Open(); c.check.PerformClick(); SendMessage(c.Handle, 0x10, IntPtr.Zero, IntPtr.Zero); Application.DoEvents(); Same(c.P.Disposed, 1, "Alt+F4 disposes the player"); c.Dispose();
    }

    static void OnlyOne()
    {
        string name = @"Local\Cauldron Keeper Test " + Process.GetCurrentProcess().Id;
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
        Is(App.Fit(1, 720) * App.High <= 720 && App.Fit(1, 720) >= .95, "fits on a screen of 768 at 100 %");
        Is(App.Fit(1.5f, 720) * App.High <= 720, "fits on a screen of 768 at 150 %");
        Same(App.Fit(1.5f, 1110), 1.5f, "150 % on a large screen"); Same(App.Fit(2, 2100), 2f, "200 % on a very large screen");
        using (Hidden a = Open(1))
        {
            int[] r = { -20000, -20000, -19000, -19000 }; IntPtr p = Marshal.AllocHGlobal(16); Marshal.Copy(r, 0, p, 4);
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
            for (int page = 0; page < 3; page++)
            {
                a.tabs[page].PerformClick(); Same(a.page, page, "a tab opens its page"); Control[] all = a.Controls.Cast<Control>().Where(c => c.Visible).ToArray();
                foreach (Control c in all)
                {
                    Is(!string.IsNullOrEmpty(c.AccessibleName), "has a name: " + c.GetType().Name + " " + c.Text);
                    Is(a.ClientRectangle.Contains(c.Bounds), "is inside the window: " + c.AccessibleName);
                    foreach (Control d in all) if (c != d) Is(!c.Bounds.IntersectsWith(d.Bounds), c.AccessibleName + " does not touch " + d.AccessibleName);
                }
                HashSet<Control> seen = new HashSet<Control>(); Control at = a.start;
                for (int n = 0; n < 20; n++) { if (at.Visible) seen.Add(at); at = a.GetNextControl(at, true) ?? a.GetNextControl(null, true); }
                Same(seen.Count, all.Length, "the keyboard reaches everything on page " + page);
            }
            a.Turn(0); a.chips[0].PerformClick(); a.Turn(1); Is(!a.chips[0].Waiting, "another page: no key is waited for");
            a.Close();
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

    static void PillsInWindow()
    {
        Fake f;
        using (Hidden a = Open())
        {
            f = a.F; a.courier.Pace = .02;
            a.Turn(2); a.link.Text = "  " + Link1 + " "; Is(Note(a).StartsWith("Each run"), "a pasted link is taken: " + Note(a));
            string saved = File.ReadAllText(file); Is(!saved.Contains("secret") && !saved.Contains("webhooks") && saved.Contains("discord link "), "it is not readable in the file"); Same(new Settings(file).Link, Link1, "but this user gets it back");
            Is(a.link.UseSystemPasswordChar, "and it is hidden in the window");
            a.start.PerformClick(); Give(a); Same(a.Made.Length + " " + f.Count, "0 0", "no pill, no card");
            Give(a, P(910)); Same(a.Big, "x9.10", "shows the new pill in the ring"); Is(a.tabs[1].AccessibleName.Contains("1"), "and on the tab"); Is(Until(() => f.Count == 1), "the first pill makes the card"); Pump(60);
            Give(a, P(910), P(1000)); a.After(70); Is(Until(() => f.Count == 2) && f.Kind(1) == "PATCH 1001", "the second changes it"); a.After(1); a.After(1); Pump(80); Same(f.Count, 2, "nothing new, nothing sent"); Is(Note(a).Contains("is in Discord"), "says so: " + Note(a));
            Pill[] before = a.P.See.Pills; a.P.On = false; a.P.See = new Status { GameInFront = true, Pills = before }; a.After(.1); Pump(60); Same(f.Count, 2, "stopped by itself: waits a moment for the reason");
            a.P.See = new Status { GameInFront = true, Pills = before, StoppedWhy = "Out of herbs" }; a.After(.1); Is(Until(() => f.Count == 3) && f.Body(2).Contains("Finished") && f.Body(2).Contains("Out of herbs") && f.Body(2).Contains("1 min"), "then it is finished, with the reason and the time");
            a.After(5); a.After(5); Pump(60); Same(f.Count, 3, "only once"); Same(a.Made.Length, 2, "the counts stay in the window");

            a.P.Late = true; a.start.PerformClick(); a.After(.1); Pump(60); Same(a.Made.Length + " " + f.Count, "0 3", "the pills of the old run do not count for the new one");
            Give(a, P(500)); Is(Until(() => f.Count == 4) && f.Kind(3) == "POST new", "a new run gets a new card"); a.start.PerformClick(); Is(Until(() => f.Count == 5) && f.Body(4).Contains("Finished") && !f.Body(4).Contains("Why It"), "Stop finishes it without a reason");
            a.start.PerformClick(); a.send.Checked = false; Give(a, P(500)); Pump(80); Same(f.Count, 5, "switched off, nothing sent"); Is(Note(a).Contains("Nothing is sent"), "says so"); a.send.Checked = true; Is(Until(() => f.Count == 6), "switched on again"); Pump(50);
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
        File.Delete(file); { Settings s = new Settings(file); s.Link = Link1; s.Send = true; s.Save(); }
        using (Hidden a = Open(1, file)) { Is(a.link.Text == Link1 && a.send.Checked, "the link survives"); a.send.Checked = false; a.Close(); Same(a.F.Count, 0, "a start without pills sends nothing"); }
        using (Hidden a = Open(1, file))
        {
            Is(!a.send.Checked, "so does the switch"); a.Turn(2); a.test.PerformClick(); Is(Until(() => Note(a).Contains("Test sent")), "the test: " + Note(a)); Is(a.F.Count == 1 && a.F.Body(0).Contains("\"Test\"") && a.F.Url(0) == Link1 + "?wait=true", "sends one message");
            a.F.Rule = (m, n) => new Answer(); a.test.PerformClick(); Is(Until(() => Note(a).Contains("cannot be reached")), "a test without internet: " + Note(a)); a.link.Text = ""; a.test.PerformClick(); Is(Note(a).Contains("Paste a webhook link first"), "a test without a link"); a.Close(); Same(a.F.Count, 2, "sends nothing");
        }
        foreach (string s in new[] { "discord link", "discord link ", "discord link abc", "discord link AAAA", "discord link !!!!" }) { File.WriteAllText(file, "repeat on\r\nstart key F9\r\n" + s); using (Hidden a = Open(1, file)) { Is(a.link.Text == "" && a.repeat.Checked && a.Keys0() == "F9 F7", "a broken link spoils nothing: " + s); a.Close(); } }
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
            if (size > 150) SetWindowPos(a.Handle, IntPtr.Zero, 0, 0, 440 * size / 100, App.High * size / 100, 0x16);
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

    static void Pictures(int size)
    {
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
        PictureOf(size, "discord-empty", a => a.Turn(2));
        PictureOf(size, "discord-ready", a => { a.Turn(2); a.link.Text = Link1; });
        PictureOf(size, "discord-off", a => { a.Turn(2); a.link.Text = Link1; a.send.Checked = false; });
        PictureOf(size, "discord-wrong-link", a => { a.Turn(2); a.link.Text = "https://example.com/hook"; });
        PictureOf(size, "discord-trouble", a => { a.Turn(0); a.link.Text = Link1; a.F.Rule = (m, n) => new Answer { Code = 404 }; Play(a); a.P.See.Pills = made; a.After(.1); Until(() => a.courier.Trouble != ""); a.After(5); });
        PictureOf(size, "discord-trouble-page", a => { a.Turn(2); a.link.Text = Link1; a.F.Rule = (m, n) => new Answer(); a.test.PerformClick(); Until(() => Note(a).Contains("reached")); a.Tick(); });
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
        using (Bitmap b = new Bitmap(5 * 80, 170))
        {
            using (Graphics g = Graphics.FromImage(b)) { g.Clear(Color.FromArgb(32, 32, 32)); for (int m = 0; m < 5; m++) { Sign.Draw(g, new RectangleF(m * 80 + 8, 8, 64, 64), (SignMood)m, 1); Sign.Draw(g, new RectangleF(m * 80 + 8, 90, 32, 32), (SignMood)m, 2); Sign.Draw(g, new RectangleF(m * 80 + 50, 98, 16, 16), (SignMood)m, 3); } }
            b.Save(Path.Combine(dir, "sign.png"), ImageFormat.Png);
        }
    }
}
