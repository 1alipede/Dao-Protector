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
using Day = Cultivation.Day;
using View = Cultivation.View;

// As the real program, whose version stands in Main.cs.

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
    public bool Visit;
    public bool Visiting { get { return Visit; } }
    public void KeepAwake(bool on, int minutes) { Awake = on + " " + minutes; }
    public DateTime? NextClick { get { return on ? Next : null; } }
    public string Cards { get; set; }
    public string Taking = "", PillWords_ = "";
    public void Pills(bool on) { Taking = on.ToString(); }
    public PillWishes Wished = new PillWishes(); public void Wish(PillWishes w) { Wished = w; }
    public string PillWords { get { return on ? PillWords_ : ""; } }
    public string Herbal = "", HerbWords_ = "";
    public void Herbs(bool on) { Herbal = on.ToString(); }
    public string HerbWords { get { return on ? HerbWords_ : ""; } }
    public string Claims = "", ClaimWords_ = ""; public void Claim(bool on) { Claims = on.ToString(); } public string ClaimWords { get { return on ? ClaimWords_ : ""; } }
    public DateTime? Break; public int Breaks; public Func<DateTime> Clock = () => DateTime.Now;
    public bool Paused { get { return PausedUntil != null; } set { if (value) { Breaks++; Break = Clock().AddMinutes(PauseFor); } else Break = null; } }
    public int PauseFor { get; set; }
    public DateTime? PausedUntil { get { return on && Break > Clock() ? Break : null; } }
    public bool?[] Lit = new bool?[4]; public bool?[] Boosts { get { return Lit; } }
    public TimeSpan? Left; public TimeSpan? Pill { get { return Left; } }
    public Day[] Week = new Day[0]; public Day[] Days { get { return Week; } } public string Dailies = "", Kept_ = ""; public int Brews; public void Daily(bool on) { Dailies = on.ToString(); } public void Brewed(int brews) { Brews += brews; } public void Keep(string folder) { Kept_ = folder; }
    public string Reports = ""; public DateTime? Card;
    public void Report(bool on, int minutes) { Reports = on + " " + minutes; }
    public DateTime? NextReport { get { return on ? Card : null; } }
    public Func<bool> Alchemy { get; set; }
    public Func<bool> Brewing { get; set; }
    public string Test() { Tests++; return Answer; }
    public void Dispose() { Disposed++; on = false; }
}

/// <summary>Stands in for the part that records and plays macros. It never listens to a key and never presses one.</summary>
class Echo : IMacro
{
    public MacroStatus See = new MacroStatus();
    public List<MacroInfo> Kept = new List<MacroInfo>();
    /// <summary>What it was asked for, in order, and the sentence that refuses the next thing, or null.</summary>
    public readonly List<string> Asked = new List<string>();
    public string No;
    /// <summary>What the recording left out, in words.</summary>
    public string Left = "";
    public int Disposed;
    Keys[] own = new Keys[0];
    public MacroStatus Now { get { return See; } }
    public MacroInfo[] All { get { return Kept.OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToArray(); } }
    public Func<bool> Visited { get; set; }
    public Keys[] Own { get { return own; } set { own = value; } }
    string Do(string what) { if (No != null) return No; Asked.Add(what); return null; }
    public string Record() { string no = Do("record"); if (no == null) See = new MacroStatus { Mode = MacroMode.Recording, Waiting = true }; return no; }
    public string Play(string name, int rounds, double speed)
    {
        string no = Do("play " + name + " " + rounds + " " + speed.ToString(System.Globalization.CultureInfo.InvariantCulture)); MacroInfo m = Kept.First(k => k.Name == name);
        if (no == null) See = new MacroStatus { Mode = MacroMode.Playing, Waiting = true, Name = name, Round = 1, Rounds = rounds, Length = m.Milliseconds, Inputs = m.Inputs };
        return no;
    }
    public void Stop()
    {
        MacroStatus s = See; if (s.Mode == MacroMode.Idle) return;
        Asked.Add("stop"); End("");
    }
    /// <summary>It ends, by the user or by itself. A recording with inputs is kept.</summary>
    public void End(string why)
    {
        MacroStatus s = See; string name = s.Name;
        if (s.Mode == MacroMode.Recording && s.Inputs > 0) { int n = 1; while (Kept.Any(k => k.Name == "Macro " + n)) n++; Kept.Add(new MacroInfo { Name = name = "Macro " + n, Milliseconds = s.Milliseconds, Inputs = s.Inputs }); }
        See = new MacroStatus { StoppedWhy = why, Name = name, Missed = Left != "", Text = s.Mode == MacroMode.Playing ? "Stopped." : (name == "" ? "Nothing was recorded." : "Saved as " + name + ".") + Left };
    }
    public string Rename(string from, string to)
    {
        string no = Do("rename " + from + " to " + to); if (no != null) return no;
        MacroInfo m = Kept.First(k => k.Name == from); Kept.Remove(m); Kept.Add(new MacroInfo { Name = to.Replace("?", ""), Milliseconds = m.Milliseconds, Inputs = m.Inputs }); return null;
    }
    public string Delete(string name) { string no = Do("delete " + name); if (no == null) Kept.RemoveAll(k => k.Name == name); return no; }
    public void Dispose() { Disposed++; }
    public Echo With(params string[] names) { foreach (string n in names) Kept.Add(new MacroInfo { Name = n, Milliseconds = 24000 + 9000 * Kept.Count, Inputs = 57 + 31 * Kept.Count }); return this; }
}

/// <summary>Stands in for the part that fights a boss. It never presses anything.</summary>
class Foe : IBoss
{
    bool on;
    public BossStatus See = new BossStatus();
    public int Starts, Cleared, Disposed;
    public bool On { get { return on; } set { if (value && !on) { Starts++; See = new BossStatus { On = true, GameInFront = true, Stage = BossStage.Look, Text = "Waiting for a boss.", Kills = See.Kills, Checks = See.Checks }; } else if (!value && on) See = new BossStatus { Kills = See.Kills, Checks = See.Checks, Tickets = See.Tickets, Name = See.Name, Reports = See.Reports + AtEnd }; on = value; } }
    /// <summary>So many cards are due when it is stopped.</summary>
    public int AtEnd;
    public BossWishes Wishes { get; set; }
    public BossStatus Now { get { return See; } }
    public Action<LogKind, string> Log { get; set; }
    public Func<bool> Visited { get; set; }
    public void ClearCounts() { Cleared++; See.Kills = See.Checks = 0; }
    public void StopItself(string why) { on = false; See = new BossStatus { StoppedWhy = why, GameInFront = true, Kills = See.Kills, Checks = See.Checks, Tickets = See.Tickets }; }
    public void Dispose() { Disposed++; on = false; }
    public Foe() { Wishes = new BossWishes(); }
}

/// <summary>The real window, but off the screen, without real hotkeys, and Windows can never give it the focus.</summary>
class Hidden : App
{
    public static readonly List<Keys> Taken = new List<Keys>();
    public static bool RealKeys, Holding;
    /// <summary>Where the pretend game is.</summary>
    public Rectangle Field; internal override Rectangle Field0() { return Field; }
    /// <summary>The hotkeys that it holds now, and what it did with them.</summary>
    Dictionary<int, Keys> held; List<string> did;
    public Dictionary<int, Keys> Held { get { return held ?? (held = new Dictionary<int, Keys>()); } }
    public List<string> Did { get { return did ?? (did = new List<string>()); } }
    /// <summary>What Copy has taken. The clipboard of the user is never touched.</summary>
    public string Copied = "";
    /// <summary>What it would have opened in the browser.</summary>
    public string Opened = "";
    public Keys[] Hot0() { return keys; }
    public string Keys0() { return HotKey.Name(keys[0]) + " " + HotKey.Name(keys[1]); }
    public string Keys4() { return string.Join(" ", keys.Take(4).Select(HotKey.Name)); }
    /// <summary>The key of the boss, and the four skills.</summary>
    public string KeysB() { return HotKey.Name(keys[4]) + ": " + string.Join(" ", skills.Select(s => s.Text)); }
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
    public readonly Echo M;
    public readonly Foe B;
    /// <summary>Where the app itself has put the window.</summary>
    public readonly Rectangle Born;
    public static readonly DateTime Day = new DateTime(2026, 1, 5, 12, 0, 0);
    public Hidden(Pretend p, Gaze gaze, Echo m, Foe b, Fake f, string file, float scale) : base(p, gaze, m, b, file, scale, f.Send)
    {
        Born = Bounds; P = p; G = gaze; M = m; B = b; F = f; Desk = Wide; Today = () => Day.AddSeconds(Time); gaze.Clock = () => Day.AddSeconds(Time); StartPosition = FormStartPosition.Manual; Location = Ghost ? Point.Empty : Far; if (Ghost) Opacity = 0;
        Seconds = () => Time; ToClipboard = text => Copied = text; Browse = url => Opened += url;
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
    /// <summary>The free part of a made-up screen around the place of the window.</summary>
    public Rectangle Desk { get; set; }
    public static readonly Rectangle Wide = new Rectangle(Far.X - 1000, Far.Y - 1000, 4000, 4000);
    /// <summary>Most tests want the new shape at once. `Seams`: how much of the window could be seen, step by step.</summary>
    public bool Smooth;
    public readonly List<int> Seams = new List<int>();
    internal override bool Glides { get { return Smooth && !settingsStill; } }
    bool settingsStill { get { return calm.Checked; } }
    /// <summary>For a real look at the fade.</summary>
    public bool Real;
    internal override void Veil(int alpha) { Seams.Add(alpha); if (Real) base.Veil(alpha); }
    internal override Rectangle Free(Rectangle near) { return Desk; }
    /// <summary>As if the user worked in this window. The real one never gets the focus here.</summary>
    public bool InFront;
    internal override bool Active { get { return InFront; } }
    /// <summary>`TopCovered`: only the lower part can be seen.</summary>
    public bool Covered, TopCovered;
    internal override bool Seen(int top, int bottom) { return !Covered && !(TopCovered && top >= 100); }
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
    /// <summary>The explanation of a part, and a key of the keyboard as the window gets it.</summary>
    public string Tip(Control c) { Info i = Infos.FirstOrDefault(x => x.Of == c); return i == null ? tip.GetToolTip(c) : about.GetToolTip(i); }
    public bool Command(Keys key) { Message m = new Message(); return ProcessCmdKey(ref m, key); }
    public void OnWheel(int by) { OnMouseWheel(new MouseEventArgs(MouseButtons.None, 0, 0, 0, by)); }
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

    /// <summary>The pictures show the keys that a new user has.</summary>
    static bool usual;
    /// <summary>All tests with the other theme: WindowTest.exe 1 only Buttons, with the number of the theme</summary>
    static int theme0;
    static Hidden Open(float scale = 1, string settings = null, Echo macros = null)
    {
        // F8 and F9 belong to the macros at first, and F10 to the boss. Here they are free, so that the tests of the other keys can choose them.
        if (settings == null) { settings = file; Write(usual ? "" : "record key F3\r\nplay key F4\r\nboss key F2"); }
        Hidden a = new Hidden(new Pretend(), new Gaze(), macros ?? new Echo(), new Foe(), new Fake(), settings, scale);
        a.Show(); if (theme0 != 0) a.Dye(theme0); Application.DoEvents(); a.Tick(); Look();
        return a;
    }

    /// <summary>A settings file that opens alchemy.</summary>
    static void Write(string s) { File.WriteAllText(file, "mode alchemy\r\n" + s); }
    /// <summary>A window that opens cultivation, as at the very first start.</summary>
    static Hidden OpenWatch(float scale = 1, string lines = "") { File.WriteAllText(file, lines); return Open(scale, file); }
    /// <summary>A window that opens the macros, with these ones saved.</summary>
    static Hidden OpenMacro(params string[] names) { File.WriteAllText(file, "mode macro\r\nboss key F2"); return Open(1, file, new Echo().With(names)); }

    [STAThread]
    static int Main(string[] args)
    {
        string root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".."));
        App.Aware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException += (s, e) => { errors++; Console.WriteLine(e.Exception); };
        if (args.Length > 0 && int.TryParse(args[0], out theme0)) args = args.Skip(1).ToArray();
        dir = Path.Combine(root, @"test\pictures"); Directory.CreateDirectory(dir);
        file = Path.Combine(Path.GetTempPath(), "dao-protector-test-" + Process.GetCurrentProcess().Id + ".txt");
        try
        {
            if (args.Length > 1 && args[0] == "film") { Film(Path.GetFullPath(args[1]), args.Length > 2 ? int.Parse(args[2]) : 130); return errors; }
            if (args.Length > 1 && args[0] == "art") { Art0(Path.GetFullPath(args[1]), 3); return errors; }
            // Single parts, because all of it can take the focus: test\WindowTest.exe only Story LinkRow
            if (args.Length > 1 && args[0] == "only")
            {
                foreach (string name in args.Skip(1)) { Hidden.Ghost = name == "Minimized" || name == "Parts" || name == "Cost" || name == "MacroCost" || name == "PerformanceCost" || name == "SmallCost"; typeof(WindowTest).GetMethod(name, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null); }
                Console.WriteLine(good + " good, " + bad + " bad"); return bad + errors;
            }
            if (args.Length > 3 && args[0] == "measure") { Measure(int.Parse(args[1]), args[2] == "runs", args[3] == "on", args.Length > 4); return errors; }
            if (args.Length > 1 && args[0] == "show") { Showreel(Path.GetFullPath(args[1])); return errors; }
            if (args.Length > 1 && args[0] == "fade") { FadeFilm(Path.GetFullPath(args[1])); return errors; }
            // Only the pictures.
            if (args.Length > 2 && args[0] == "theme") { usual = true; ThemePictures(int.Parse(args[1]), int.Parse(args[2])); return bad + errors; }
            if (args.Length > 0 && args[0] == "dots") { WholeDots(); Console.WriteLine(good + " good, " + bad + " bad"); return bad; }
            if (args.Length > 0 && args[0] == "pictures") { foreach (int size in args.Length > 1 ? args.Skip(1).Select(int.Parse) : new[] { 100, 150, 200 }) Pictures(size); Console.WriteLine(good + " good, " + bad + " bad"); return bad + errors; }
            SettingsSurvive(); Buttons(); Modes(); Badges(); Rows1(); Themes0(); Cultivate(); KeepAwake(); AutoPills(); PillChoices(); Unfolding(); TipsPage(); SharedKey(); BossMode(); BossWork(); BossTogether(); BossKeys(); BossGrade(); BossSettings(); BossRows(); BossSmall(); BossNames(); BossCards(); BossPost(); InfoSigns(); SignsStay(); StatusCard(); HerbTimer(); PauseButton(); BoostLamps(); ClaimSwitch(); TotalsPage(); Together(); Left(); Alerts(); LinkRow(); Story(); Allowed(); HotKeys(); Rebind(); Macros(); Recorder(); Rounds(); OneAtATime(); LongWait(); StopKeys(); MacroKeys(); MacroSettings(); Settings0(); Performance(); About(); Middles(); SmallShape(); SmallWords(); SmallKeys(); SmallPlace(); SmallFade(); Transitions(); Shelf(); CheckView(); Notes(); Counts(); Hidden.Ghost = true; Minimized(); Parts(); StoryCost(); Cost(); MacroCost(); SmallCost(); PerformanceCost(); Hidden.Ghost = false; Closing(); Covered(); OnlyOne(); Sizes(); Controls();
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
            Same(a.start.Key + " " + a.check.Key, "F6 F7", "the buttons name their keys");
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
        const string rare = "start key F8, Shift, Control, Alt\r\ncheck key F9, Shift, Control, Alt\r\nrecord key F6, Shift, Control, Alt\r\nplay key F5, Shift, Control, Alt\r\nboss key F4, Shift, Control";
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
    /// <summary>The keys are chosen on the page of the settings.</summary>
    static void Chip(Hidden a, int chip) { a.Gear(true); a.chips[chip].PerformClick(); }
    static void Choose(Hidden a, int chip, Keys k) { bool open = a.Setup; Chip(a, chip); a.Press(k); a.Gear(open); }
    /// <summary>A key for the chip itself, the way Windows brings it. It goes only to this window.</summary>
    static void Type(Hidden a, int chip, Keys k, bool again = false) { PostMessage(a.chips[chip].Handle, 0x100, (IntPtr)(int)k, (IntPtr)(again ? 0x40000001 : 1)); Application.DoEvents(); }

    static void Rebind()
    {
        using (Hidden a = Open())
        {
            Chip(a, 0); Is(a.chips[0].Waiting && !a.chips[1].Waiting, "a click waits for a key"); Is(a.Note.Contains("Press the new key for Alchemy") && a.Note.Contains("Esc"), "says what to do: " + a.Note);
            Is(a.chips[0].AccessibleName.Contains("Alchemy"), "says it to a screen reader too: " + a.chips[0].AccessibleName);
            a.Did.Clear(); Type(a, 0, Keys.F8); Same(a.Keys0(), "F8 F7", "a real key message changes the key"); Same(string.Join(", ", a.Did), "take F8, drop F6", "takes the new key before it lets go of the old one");
            Is(!a.chips[0].Waiting && a.chips[0].Text == "F8" && a.chips[0].AccessibleName.Contains("F8"), "the chip shows the new key"); Is(a.Note.Contains("F8"), "says so: " + a.Note);
            Hit(a, Keys.F6); Is(!a.P.On, "the old key does nothing"); Hit(a, Keys.F8); Is(a.P.On, "the new key works at once"); a.End();
            a.After(10); Same(a.Note, "Stopped.", "the sentence about the key goes away");

            Chip(a, 0); Hit(a, Keys.F7); Is(!a.P.LookOnly && !a.P.On, "the hotkeys do not fire while it waits"); Is(a.Note.Contains("already") && a.Note.Contains("Check View"), "never one key for both: " + a.Note); Same(a.Keys0(), "F8 F7", "both keep their key");
            Chip(a, 0); Hit(a, Keys.F8); Is(!a.P.On && a.Keys0() == "F8 F7" && !a.chips[0].Waiting, "its own key stays, and does not start");
            Chip(a, 1); Type(a, 1, Keys.Escape); Is(!a.chips[1].Waiting && a.Keys0() == "F8 F7", "Esc keeps the key");
            Chip(a, 1); Chip(a, 1); Is(!a.chips[1].Waiting, "a second click cancels");
            Chip(a, 1); Chip(a, 0); Is(a.chips[0].Waiting && !a.chips[1].Waiting, "only one chip waits"); SendMessage(a.Handle, 0x201, IntPtr.Zero, (IntPtr)(300 << 16 | 10)); Is(!a.chips[0].Waiting, "a click elsewhere cancels");
            Chip(a, 0); a.Gear(false); Is(!a.chips[0].Waiting, "closing the settings cancels too"); a.start.PerformClick(); Is(a.P.On, "and Start works"); a.End();
            Chip(a, 0); a.Press(Keys.ControlKey | Keys.Control); a.Press(Keys.Menu | Keys.Alt); a.Press(Keys.ShiftKey | Keys.Shift); Is(a.chips[0].Waiting, "Ctrl, Alt or Shift alone keeps waiting"); a.Press(Keys.Control | Keys.G); Same(a.Keys0(), "Ctrl+G F7", "Ctrl and a letter");
            a.ActiveControl = a.chips[0]; Type(a, 0, Keys.Enter); Is(a.chips[0].Waiting, "Enter on the chip waits for a key"); Type(a, 0, Keys.Enter, true); Is(a.chips[0].Waiting, "holding Enter is not the new key"); Type(a, 0, Keys.Space); Is(!a.chips[0].Waiting && a.Note.Contains("Space"), "Space is refused: " + a.Note);
            Type(a, 0, Keys.Enter); Type(a, 0, Keys.Tab); Is(!a.chips[0].Waiting && a.Note.Contains("Tab"), "Tab is refused and does not move on: " + a.Note);

            Hidden.Holding = true; Choose(a, 0, Keys.F9); a.After(.1); Hit(a, Keys.F9); Is(!a.P.On, "the press that chose the key does not start");
            Hidden.Holding = false; a.After(.1); Hit(a, Keys.F9); Is(a.P.On, "the next press does"); a.End();

            Hidden.Taken.Add(Keys.F10); a.Did.Clear(); Choose(a, 0, Keys.F10); Same(a.Keys0(), "F9 F7", "a taken key keeps the old one"); Is(a.Note.Contains("F10 is used by another program") && a.Note.Contains("F9"), "says so: " + a.Note); Hit(a, Keys.F9); Is(a.P.On, "the old key still works"); a.End(); Hidden.Taken.Clear();

            Is(a.Keys0() == "F9 F7", "before closing"); Chip(a, 1); a.Close();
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
        Write("record key F3\r\nplay key F4"); File.SetAttributes(file, FileAttributes.ReadOnly);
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
        foreach (string how in new[] { "record", "play" }) { Hidden d = OpenMacro("Farm Loop"); (how == "record" ? d.rec : d.start).PerformClick(); Is(d.M.See.Mode != MacroMode.Idle, "goes on: " + how); d.M.See = new MacroStatus { Mode = d.M.See.Mode, Inputs = 5, Milliseconds = 900 }; d.Close(); Same(d.M.Asked.Last() + " " + d.M.Disposed, "stop 1", "closing ends it first: " + how); d.Dispose(); Same(d.M.Disposed, 1, "only once"); }
        Hidden f = OpenMacro(); f.M.No = "x"; f.Fail(new Exception("test")); Is(f.Note.Contains("test"), "an error is shown there too: " + f.Note); f.Close(); f.Dispose();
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
        // Scale 0: as in the real app, which asks Windows for the scale of the screen.
        foreach (string mode in new[] { "cultivation", "alchemy", "macro", "boss" }) foreach (bool small in new[] { false, true })
            using (Hidden a = OpenWatch(0, "mode " + mode + (small ? "\r\nsmall on" : "")))
            {
                Rectangle d = Screen.FromRectangle(a.Born).WorkingArea; string name = mode + (small ? ", small" : ""); Is(d.Contains(a.Born), "opens wholly on the screen, " + name + ": " + a.Born);
                Is(Math.Abs(a.Born.X + a.Born.Width / 2 - d.X - d.Width / 2) < 3 && Math.Abs(a.Born.Y + a.Born.Height / 2 - d.Y - d.Height / 2) < 3, "and in its middle, " + name); a.Close();
            }
        using (Hidden a = Open(1))
        {
            int[] r = { Hidden.Far.X, Hidden.Far.Y, Hidden.Far.X + 1000, Hidden.Far.Y + 1000 }; IntPtr p = Marshal.AllocHGlobal(16); Marshal.Copy(r, 0, p, 4);
            SendMessage(a.Handle, 0x2E0, (IntPtr)(144 | 144 << 16), p); Marshal.FreeHGlobal(p); Pump(50);
            float want = App.Fit(1.5f, Screen.FromHandle(a.Handle).WorkingArea.Height);
            Same(a.ClientSize.Height, (int)Math.Round(App.High * want), "grows on a screen with another scale"); Is(a.start.Width > a.ClientSize.Width * .4, "its parts grow too");
            a.Close();
        }
    }

    static void Controls()
    {
        using (Hidden a = Open())
        {
            Same(a.ActiveControl, a.start, "the keyboard begins at Start");
            a.M.With("A", "B", "C"); a.wishes[2].Checked = true; a.burns.Checked = true;
            foreach (int mode in new[] { App.Refine, App.Cultivate, App.Mimic, App.Fight }) foreach (int page in mode == App.Refine ? new[] { App.Play, App.Pills, App.Logbook, App.Discord } : mode == App.Mimic ? new[] { App.Replay, App.Shelf } : mode == App.Fight ? new[] { App.Arena, App.Skills, App.Discord } : new[] { App.Watching, App.Feeding, App.Messages, App.Discord })
            {
                a.modes[mode].PerformClick(); a.tabs[page].PerformClick(); Same(a.mode + " " + a.page, mode + " " + page, "a tab opens its page"); Control[] all = a.Controls.Cast<Control>().Where(c => c.Visible).ToArray();
                Same(string.Join(" ", a.tabs.Where(c => c.Visible).OrderBy(c => c.Left).Select(c => c.Text)), mode == App.Refine ? "Play Pills Log Discord" : mode == App.Mimic ? "Play Macros" : mode == App.Fight ? "Fight Skills Discord" : "Watch Pills Auto Totals Discord", "the pages of this mode");
                foreach (Control c in all)
                {
                    Is(!string.IsNullOrEmpty(c.AccessibleName), "has a name: " + c.GetType().Name + " " + c.Text);
                    Is(a.ClientRectangle.Contains(c.Bounds), "is inside the window: " + c.AccessibleName);
                    foreach (Control d in all) if (c != d) Is(!c.Bounds.IntersectsWith(d.Bounds), c.AccessibleName + " does not touch " + d.AccessibleName);
                }
                HashSet<Control> seen = new HashSet<Control>(); Control at = a.start;
                for (int n = 0; n < 200; n++) { if (at.Visible && !(at is Info) && at != a.title) seen.Add(at); at = a.GetNextControl(at, true) ?? a.GetNextControl(null, true); }
                Same(seen.Count, all.Count(c => !(c is Info)), "the keyboard reaches everything on page " + page + " of mode " + mode);
            }
            a.Go(App.Refine); a.Turn(App.Play); Chip(a, 0); a.Turn(App.Pills); Is(!a.chips[0].Waiting, "another page: no key is waited for");
            a.Turn(App.Play); Chip(a, 0); a.Go(App.Cultivate); Is(!a.chips[0].Waiting, "another mode: no key is waited for either");
            a.Close();
        }
    }

    // ---- Macros

    static MacroStatus Tape(int ms, int inputs, bool waiting = false) { return new MacroStatus { Mode = MacroMode.Recording, Milliseconds = ms, Inputs = inputs, Waiting = waiting, Text = "Recording. " + inputs + " inputs." }; }
    static MacroStatus Turn(int round, int rounds, int ms, int length = 24000, bool waiting = false) { return new MacroStatus { Mode = MacroMode.Playing, Name = "Farm Loop", Round = round, Rounds = rounds, Milliseconds = ms, Length = length, Inputs = 57, Waiting = waiting, Text = "Playing Farm Loop." }; }
    static string Words(Hidden a) { return a.Big + ", " + a.Small + (a.Third == "" ? "" : ", " + a.Third); }
    static string Asked(Hidden a) { string s = string.Join(", ", a.M.Asked); a.M.Asked.Clear(); return s; }

    static void Macros()
    {
        using (Hidden a = Open())
        {
            a.modes[App.Mimic].PerformClick(); Same(a.mode + " " + a.page, App.Mimic + " " + App.Replay, "the third tab"); Is(a.rec.Visible && !a.check.Visible && !a.trial.Visible, "its own second button"); Is(a.picker.Visible && a.rounds.Visible && a.speed.Visible && !a.chips[2].Visible && !a.game.Visible, "its own page");
            Same(Words(a), "IDLE, ", "no macros"); Is(a.Note.Contains("Press Record") && a.rec.Key == "F3", "what to do first: " + a.Note); Same(string.Join(" ", a.Facts()), "– – –", "no facts"); Is(a.rec.Strong && !a.start.Strong, "Record is the button to press"); Is(!a.picker.More, "nothing to choose");
            a.start.PerformClick(); Is(a.M.Asked.Count == 0 && a.Note.Contains("Record a macro first"), "nothing to play: " + a.Note); a.After(10); Is(!a.Note.Contains("first"), "said for a while"); Is(!a.G.On && !a.P.On, "and nothing else starts");
            a.tabs[App.Shelf].PerformClick(); Is(a.shelf.Visible && !a.picker.Visible, "the other page"); Is(a.shelf.AccessibilityObject.Value.Contains("No macros yet"), "friendly when it is empty"); Is(!a.rename.Enabled && !a.remove.Enabled, "nothing to rename or delete");
            a.Go(App.Refine); Is(!a.rec.Visible && a.check.Visible && a.start.Strong, "alchemy has its own button again"); a.Go(App.Mimic); Same(a.page, App.Shelf, "it keeps its page"); a.Close();
        }
        using (Hidden a = OpenMacro("Herb Run", "Farm Loop", "Boss"))
        {
            Same(a.mode, App.Mimic, "the last mode is remembered"); Same(a.picker.Text, "Boss", "the first one, by name"); Same(string.Join(" ", a.Facts()), "42.0 s 119 42.0 s", "its facts"); Is(a.start.Strong && !a.rec.Strong, "Start is the button to press");
            a.picker.Go(1); Same(a.picker.Text, "Farm Loop", "the next one"); a.picker.Go(1); a.picker.Go(1); Same(a.picker.Text, "Boss", "around"); a.picker.Go(-1); Same(a.picker.Text, "Herb Run", "and back"); Key(a.picker, Keys.Left); Same(a.picker.Text, "Farm Loop", "with the arrow keys too"); Is(a.picker.AccessibleName.Contains("Farm Loop") && a.picker.AccessibleName.Contains("88"), "said in words: " + a.picker.AccessibleName);
            a.picker.PerformClick(); Same(a.page, App.Shelf, "a click on the name shows all of them"); a.Turn(App.Replay);
            Is(a.Note.Contains("Farm Loop") && a.start.Key == "F9", "says what Start plays: " + a.Note); a.rounds.Number = 10; a.speed.Number = 200; Same(string.Join(" ", a.Facts()), "33.0 s 88 2:45", "all rounds at this speed"); a.rounds.Number = 101; Same(a.Facts()[2], "No end", "until stopped"); Same(a.rounds.AccessibilityObject.Value, "Until Stopped", "in words"); a.rounds.Number = 1; Same(a.rounds.AccessibilityObject.Value, "1 Time", "one"); a.rounds.Number = 100; Same(a.rounds.AccessibilityObject.Value, "100 Times", "a hundred");
            foreach (int n in new[] { 50, 75, 100, 125, 300 }) { a.speed.Number = n; Same(a.speed.AccessibilityObject.Value, new[] { "0.5x", "0.75x", "1x", "1.25x", "3x" }[Array.IndexOf(new[] { 50, 75, 100, 125, 300 }, n)], "the speed in words"); } a.speed.Number = 5; Same(a.speed.Number, 50, "not slower"); a.speed.Number = 999; Same(a.speed.Number, 300, "not faster");
            Is(a.tabs[App.Shelf].AccessibleName.Contains("3"), "the tab counts them"); a.M.Kept.Clear(); a.Tick(); Same(a.picker.Text, "No macros yet", "all gone"); a.Close();
        }
    }

    static void Recorder()
    {
        using (Hidden a = OpenMacro("Farm Loop"))
        {
            a.rec.PerformClick(); Same(Asked(a), "record", "Record records"); Same(a.rec.Text + ", " + a.rec.AccessibleName, "Stop, Stop Recording, F8", "the button turns"); Is(!a.start.Enabled && a.rec.Enabled, "nothing plays now"); Is(!a.picker.Enabled && !a.rounds.Enabled && !a.speed.Enabled && !a.rename.Enabled && !a.remove.Enabled && !a.shelf.Enabled, "nothing to change now");
            Same(a.Big + ", " + a.Small, "WAITING, FOR THE GAME", "waits for the game"); Is(a.Note.Contains("click on Roblox"), "says so: " + a.Note); Same(a.modes[App.Mimic].Light, Light.On, "the sign is on");
            a.M.See = Tape(24300, 57); a.After(.1); Same(Words(a), "0:24, REC", "the time"); Same(a.Note, "Recording. Stop saves it.", "how it ends"); Same(string.Join(" ", a.Facts()), "24.3 s 57 –", "the facts");
            a.M.See = Tape(3725000, 2101, true); a.After(.1); Same(Words(a), "WAITING, FOR THE GAME, REC 62:05", "away from the game"); Is(a.Note.Contains("goes on"), "says how to go on: " + a.Note);
            a.rec.PerformClick(); Same(Asked(a), "stop", "again stops"); Same(a.rec.Text, "Record", "the button turns back"); Is(a.start.Enabled && a.picker.Enabled && a.rounds.Enabled, "all is back"); Same(a.picker.Text, "Macro 1", "the new one is chosen"); Same(a.Note, "Saved as Macro 1.", "says its name"); Same(new Settings(file).Macro, "Macro 1", "and remembers it"); a.start.PerformClick(); Same(Asked(a), "play Macro 1 1 1", "and Start plays it"); a.start.PerformClick(); Asked(a);
            a.rec.PerformClick(); a.rec.PerformClick(); a.After(.1); a.After(2); Is(a.Note.Contains("Nothing was recorded"), "an empty one: " + a.Note); Same(a.picker.Text, "Macro 1", "the choice stays"); Same(a.modes[App.Mimic].Light, Light.Off, "no warning");
            a.rec.PerformClick(); a.M.See = Tape(9000, 4); a.After(.1); a.M.End("Roblox was closed."); a.After(.1); Same(Words(a) + ", " + a.Note, "STOPPED, BY ITSELF, Roblox was closed.", "it stopped by itself"); Same(a.picker.Text, "Macro 2", "what was recorded is kept and chosen"); Same(a.modes[App.Mimic].Light, Light.Look, "the sign warns"); a.After(5); Same(a.Note, "Roblox was closed.", "the reason stays");
            Asked(a); a.M.No = "The disk is full."; a.rec.PerformClick(); Same(a.Note, "The disk is full.", "refused: says why"); Same(a.rec.Text, "Record", "and nothing records"); a.M.No = null; a.rec.PerformClick(); Same(a.modes[App.Mimic].Light, Light.On, "a new start ends the warning"); a.Close();
        }
        // Which one is new says the engine. A file that comes into the folder meanwhile is not it.
        using (Hidden a = OpenMacro("Farm Loop"))
        {
            a.rec.PerformClick(); a.M.See = Tape(9000, 4); a.M.With("A Gift"); a.rec.PerformClick(); a.After(.1); a.After(2); Same(a.picker.Text + ", " + a.Note, "Macro 1, Saved as Macro 1.", "the recording is chosen, not the other new file");
            a.rec.PerformClick(); a.After(.1); a.M.With("Another Gift"); a.rec.PerformClick(); a.After(.1); a.After(2); Same(a.picker.Text + ", " + a.Note, "Macro 1, Nothing was recorded.", "nothing was saved, so the choice stays");
            a.M.Left = " Clicks of a touchpad or of another program were not recorded."; a.rec.PerformClick(); a.M.See = Tape(9000, 4); a.rec.PerformClick(); a.After(.1); Same(a.Note, "Saved as Macro 2." + a.M.Left, "says what is missing"); Same(a.picker.Text, "Macro 2", "and chooses it");
            a.rec.PerformClick(); a.M.See = Tape(9000, 4); a.After(.1); a.M.End("Roblox was closed."); a.After(.1); Is(a.Note.StartsWith("Roblox was closed.") && a.Note.Contains("touchpad"), "also when it stopped by itself: " + a.Note); a.Close();
        }
        // The strip shows how busy each half second was.
        using (Hidden a = OpenMacro())
        {
            a.rec.PerformClick(); for (int n = 1; n <= 10; n++) { a.M.See = Tape(n * 500, n < 6 ? 0 : (n - 5) * 3); a.After(.5); } Same(a.Wave.Count, 10, "a bar for each half second"); Is(a.Wave[2] == a.Wave.Min() && a.Wave[9] > a.Wave[2], "high where many inputs are"); a.M.See = Tape(5000, 15, true); a.After(5); Same(a.Wave.Count, 10, "none while it waits");
            a.M.See = Tape(500 * 3000, 9000); a.After(.1); Is(a.Wave.Count <= 100, "it does not grow for ever"); a.Close();
        }
    }

    static void Rounds()
    {
        using (Hidden a = OpenMacro("Farm Loop"))
        {
            a.rounds.Number = 10; a.speed.Number = 150; a.start.PerformClick(); Same(Asked(a), "play Farm Loop 10 1.5", "Start plays the chosen one"); Same(a.start.Text, "Stop", "the button turns"); Same(a.start.Glow, Ink.Bad, "Stop is red"); Is(!a.rec.Enabled && !a.rounds.Enabled && !a.speed.Enabled && !a.picker.Enabled, "nothing else now"); Same(Words(a), "WAITING, FOR THE GAME", "waits for the game"); Is(a.Note.Contains("click on Roblox"), "says so: " + a.Note);
            a.M.See = Turn(3, 10, 12000); a.After(.1); Same(Words(a), "3 / 10, ROUND", "the round"); Same(a.Note, "Playing Farm Loop.", "which one"); Same(string.Join(" ", a.Facts()), "24.0 s 57 2:00", "what is left"); for (int n = 0; n < 40; n++) a.After(.03); Is(a.Swept > .48 && a.Swept < .52, "the ring shows how far the round is: " + a.Swept); a.M.See = Turn(4, 10, 100); a.After(.03); Is(a.Swept < .02, "a new round begins at the top: " + a.Swept); Same(a.Wave.Count, 3, "a bar for each finished round");
            a.M.See = Turn(4, 10, 100, 24000, true); a.After(.1); Same(Words(a), "WAITING, FOR THE GAME, ROUND 4 / 10", "away from the game"); string away = a.Note; a.M.See = Turn(4, 10, 100, 24000, true); a.M.See.Text = "Waiting. Something covers the game where the next click belongs."; a.After(.1); Is(a.Small == "GAME IS COVERED" && a.Note == a.M.See.Text, "or something covers it: " + a.Note); a.M.See = Turn(4, 10, 100, 24000, true); a.M.See.Text = "Waiting until Roblox is in front."; a.After(.1); Same(a.Note, away, "the words of the engine for the usual wait"); Is(a.Note.Contains("go on"), "says how to go on: " + a.Note); a.M.See = Turn(4, 10, 100, 0); a.After(.1); Is(a.Swept == 0, "an empty round is fine");
            a.start.PerformClick(); Same(Asked(a), "stop", "Stop stops"); Same(Words(a) + ", " + a.Note, "IDLE, , Stopped.", "idle"); Same(a.start.Text, "Start", "the button turns back");
            a.rounds.Number = 101; a.start.PerformClick(); Same(Asked(a), "play Farm Loop 0 1.5", "until stopped"); a.M.See = Turn(38, 0, 3000); a.After(.1); Same(Words(a), "38, ROUND", "no end"); Same(a.Facts()[2], "No end", "no time either"); a.start.PerformClick();
            a.rounds.Number = 3; a.start.PerformClick(); a.M.See = Turn(3, 3, 23900); a.After(.1); a.M.End(""); a.After(.1); Same(Words(a), "DONE, 3 ROUNDS", "all rounds are done"); Same(a.modes[App.Mimic].Light, Light.Off, "that is no warning"); Same(a.Wave.Count, 3, "each round is a bar"); a.start.PerformClick(); Same(a.Big, "WAITING", "and again");
            a.M.End("Roblox was closed."); a.After(.1); Same(Words(a) + ", " + a.Note, "STOPPED, BY ITSELF, Roblox was closed.", "it stopped by itself"); Same(a.modes[App.Mimic].Light, Light.Look, "the sign warns"); Is(a.modes[App.Mimic].AccessibleName.Contains("needs a look"), "said in words"); a.Go(App.Cultivate); Is(!a.Note.Contains("closed"), "the other tab keeps its own words");
            a.Close();
        }
    }

    /// <summary>Alchemy and a macro would press keys at the same time. So only one of them runs, however it is started.</summary>
    static void OneAtATime()
    {
        foreach (bool key in new[] { false, true }) foreach (bool tape in new[] { false, true }) using (Hidden a = OpenMacro("Farm Loop"))
        {
            string how = (key ? "by key" : "by button") + (tape ? ", recording" : ", playing"); Action macro = () => { if (key) Hit(a, tape ? Keys.F8 : Keys.F9); else { a.Go(App.Mimic); (tape ? a.rec : a.start).PerformClick(); } }, brew = () => { if (key) Hit(a, Keys.F6); else { a.Go(App.Refine); a.start.PerformClick(); } };
            brew(); Is(a.P.On, "alchemy runs"); macro(); Is(a.M.Asked.Count == 0 && a.M.See.Mode == MacroMode.Idle, "no macro next to alchemy, " + how); Is(a.mode == App.Mimic && a.Note.StartsWith("Alchemy is running."), "says why: " + a.Note); Is(a.P.On, "alchemy goes on"); a.After(9); Is(!a.Note.StartsWith("Alchemy"), "for a while"); brew(); Is(!a.P.On, "alchemy stops");
            macro(); Same(Asked(a), tape ? "record" : "play Farm Loop 1 1", "then it works, " + how); brew(); Is(!a.P.On && a.P.Starts == 1, "no alchemy next to a macro, " + how); Is(a.mode == App.Refine && a.Note.StartsWith("A macro is " + (tape ? "being recorded" : "playing")), "says why: " + a.Note); Is(a.M.See.Mode != MacroMode.Idle && Asked(a) == "", "the macro goes on");
            if (key) Hit(a, Keys.F7); else a.check.PerformClick(); Is(!a.P.LookOnly && a.Note.StartsWith("A macro"), "no Check View either: " + a.Note); macro(); Same(Asked(a), "stop", "the macro stops"); brew(); Is(a.P.On, "then alchemy works, " + how); a.Close();
        }
        using (Hidden a = OpenMacro("Farm Loop"))
        {
            Hit(a, Keys.F7); Is(a.P.LookOnly, "Check View looks"); Hit(a, Keys.F9); Is(!a.P.LookOnly && Asked(a) == "play Farm Loop 1 1", "a macro ends it"); Hit(a, Keys.F9); Asked(a);
            Hit(a, Keys.F8); Asked(a); Hit(a, Keys.F9); Is(Asked(a) == "" && a.Note.Contains("recorded"), "no playing while it records: " + a.Note); Hit(a, Keys.F8); Same(Asked(a), "stop", "the key ends the recording"); Hit(a, Keys.F9); Asked(a); Hit(a, Keys.F8); Is(Asked(a) == "" && a.Note.Contains("playing"), "no recording while it plays: " + a.Note); Hit(a, Keys.F9); Same(Asked(a), "stop", "the key ends the playing");
            // Cultivation may watch next to it, but its click would land in the macro.
            a.Go(App.Cultivate); a.start.PerformClick(); Is(a.G.On && !a.G.Brewing() && !a.G.Alchemy(), "the watch runs"); foreach (Keys k in new[] { Keys.F8, Keys.F9 }) { Hit(a, k); a.M.See = k == Keys.F8 ? Tape(900, 3) : Turn(1, 1, 900); Is(a.G.On && a.G.Brewing(), "next to a macro, and does not click"); Is(!a.G.Alchemy(), "and does not pause"); a.After(300); Is(a.G.Brewing(), "for as long as it takes"); Hit(a, k); Is(!a.G.Brewing(), "then it may click again"); }
            Hit(a, Keys.F9); a.Fail(new Exception("test")); Is(a.M.See.Mode == MacroMode.Idle && a.G.On, "an error ends the macro, not the watch"); a.Close();
        }
    }

    /// <summary>A macro can hold Shift, Ctrl or Alt itself, or the user does. Windows then no longer sees the plain key, so the other combinations are taken too while it runs.</summary>
    static void StopKeys()
    {
        Func<Hidden, string> extra = a => string.Join(" ", a.Held.Values.Where(k => (k & Keys.Modifiers) != 0).Select(HotKey.Name).OrderBy(n => n, StringComparer.Ordinal));
        const string all = "Alt+F8 Alt+F9 Alt+Shift+F8 Alt+Shift+F9 Ctrl+Alt+F8 Ctrl+Alt+F9 Ctrl+Alt+Shift+F8 Ctrl+Alt+Shift+F9 Ctrl+F8 Ctrl+F9 Ctrl+Shift+F8 Ctrl+Shift+F9 Shift+F8 Shift+F9";
        foreach (bool tape in new[] { false, true }) foreach (Keys with in new[] { Keys.Shift, Keys.Control, Keys.Alt, Keys.Shift | Keys.Control | Keys.Alt }) using (Hidden a = OpenMacro("Farm Loop"))
        {
            Same(extra(a), "", "only the five keys while nothing runs"); Hit(a, tape ? Keys.F8 : Keys.F9); Same(extra(a), all, "every combination while it runs"); a.M.See = tape ? Tape(900, 3) : Turn(1, 0, 900); a.After(1); Asked(a);
            Hit(a, with | (tape ? Keys.F8 : Keys.F9)); Same(Asked(a), "stop", "stops with " + HotKey.Name(with | Keys.F9)); Same(extra(a), "", "given back at once"); Same(a.Held.Count, 5, "the five keys stay"); a.Close();
        }
        // The macro ends by itself, in the middle of it another key is chosen, and the window closes.
        using (Hidden a = OpenMacro("Farm Loop"))
        {
            Hit(a, Keys.F9); a.M.See = Turn(1, 1, 900); a.After(1); a.M.End(""); a.After(1); Same(extra(a), "", "given back when it ends by itself"); Hit(a, Keys.F9); Choose(a, 3, Keys.Shift | Keys.F8); Same(a.Keys4(), "F6 F7 F8 Shift+F8", "a key that was only borrowed can be chosen");
            Same(string.Join(" ", a.Held.Values.Select(HotKey.Name).GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key)), "", "no combination twice"); a.M.See = Turn(1, 0, 900); a.After(1); Asked(a); Hit(a, Keys.Control | Keys.F8); Same(Asked(a), "stop", "one that fits both keys ends what runs"); Hit(a, Keys.Shift | Keys.F8); a.Close(); Same(a.Held.Count, 0, "all are free after closing");
        }
        // Another hotkey of the app keeps its meaning, and what another program has is left out.
        File.WriteAllText(file, "mode macro\r\nstart key F9, Shift\r\ncheck key F7"); Hidden.Taken.Add(Keys.F8 | Keys.Control);
        using (Hidden a = Open(1, file, new Echo().With("Farm Loop"))) { Hit(a, Keys.F9); Is(!extra(a).Contains("Ctrl+F8") && extra(a).Contains("Ctrl+F9"), "one that is taken is left out"); Same(a.Held.Values.Count(k => k == (Keys.F9 | Keys.Shift)), 1, "the key of alchemy stays"); a.M.See = Turn(1, 0, 900); a.After(.1); Hit(a, Keys.F9 | Keys.Shift); Is(a.M.See.Mode == MacroMode.Playing && !a.P.On && a.mode == App.Refine, "and does what it always does"); a.Close(); }
        Hidden.Taken.Clear();
        File.WriteAllText(file, "mode macro\r\nplay key F4"); using (Hidden a = Open(1, file, new Echo().With("Farm Loop"))) { Hit(a, Keys.F4); Is(!extra(a).Split(' ').Contains("Alt+F4") && extra(a).Split(' ').Contains("Shift+F4"), "Alt+F4 still closes windows: " + extra(a)); a.Close(); }
    }

    /// <summary>A macro that waits for the game presses nothing there, so after a minute Anti AFK may click again. Otherwise Roblox would close the game for being idle.</summary>
    static void LongWait()
    {
        foreach (bool tape in new[] { false, true }) using (Hidden a = OpenMacro("Farm Loop"))
        {
            string how = tape ? ", recording" : ", playing"; Action<bool> game = waits => a.M.See = tape ? Tape(900, 3, waits) : Turn(1, 0, 900, 24000, waits); Action key = () => Hit(a, tape ? Keys.F8 : Keys.F9);
            // The watcher asks about once a second.
            Func<int, string> wait = n => { int yes = 0, late = 0; for (int i = 0; i < n; i++) { a.Time += 1; if (a.G.Brewing()) yes++; else if (yes == 0) late++; } return yes + " after " + late; };
            // As in Mouse.Click: it asks, shows the game for a moment, and asks again right before the click. The engine knows about the visit and waits on.
            Is(!a.M.Visited(), "no visit now"); Func<bool> click = () => { if (a.G.Brewing()) return false; a.G.Visit = true; Is(a.M.Visited(), "the engine knows about the visit"); a.Time += .2; bool ok = !a.G.Brewing(); a.Time += .3; ok &= !a.G.Brewing(); a.G.Visit = false; return ok; };
            key(); game(false); Same(wait(200), "200 after 0", "while it runs, no click" + how); game(true); Same(wait(60), "60 after 0", "nor in the first minute of waiting" + how); Is(!click(), "really" + how); wait(2); Same(wait(300), "0 after 300", "then it may click" + how);
            for (int n = 0; n < 3; n++) { Is(click(), "the click works, although it shows the game" + how); Same(wait(600), "0 after 600", "and the macro does not hold it back after that" + how); }
            game(false); Same(wait(5), "5 after 0", "it goes on: no click any more" + how); game(true); Same(wait(20), "20 after 0", "a short wait changes nothing" + how); game(false); Same(wait(3), "3 after 0", "it goes on again" + how);
            // Cultivation was off for a while, so nobody asked.
            game(true); wait(70); a.Time += 3600; Is(a.G.Brewing(), "the first answer after a long time is careful" + how); wait(62); Is(!a.G.Brewing(), "but only for a minute" + how); key(); Is(!a.G.Brewing(), "stopped" + how); key(); game(true); Same(wait(50), "50 after 0", "a new start waits for its own minute" + how); a.Close();
        }
    }

    static void MacroKeys()
    {
        using (Hidden a = OpenMacro("Farm Loop"))
        {
            Same(a.Keys4(), "F6 F7 F8 F9", "the usual keys"); Same(string.Join(" ", a.M.Own.Select(HotKey.Name)), "F6 F7 F8 F9 F2", "the engine knows all of them"); Same(a.Held.Count, 5, "Windows gives them");
            a.Go(App.Cultivate); Hit(a, Keys.F9); Same(Asked(a) + a.mode, "play Farm Loop 1 1" + App.Mimic, "F9 plays and shows it"); Hit(a, Keys.F9); Same(Asked(a), "stop", "and stops"); a.Go(App.Refine); Hit(a, Keys.F8); Same(Asked(a) + a.mode, "record" + App.Mimic, "F8 records and shows it"); Hit(a, Keys.F8); Same(Asked(a), "stop", "and stops");
            Chip(a, 2); Is(a.chips[2].Waiting && a.Note.Contains("Record"), "waits for a key: " + a.Note); Type(a, 2, Keys.F10); Same(a.Keys4(), "F6 F7 F10 F9", "another key"); Same(string.Join(" ", a.M.Own.Select(HotKey.Name)), "F6 F7 F10 F9 F2", "the engine knows it at once"); Is(a.Note.Contains("F10 is now the key"), "says so: " + a.Note); Hit(a, Keys.F10); Same(Asked(a), "record", "it works"); Hit(a, Keys.F10);
            Choose(a, 3, Keys.F10); Is(a.Note.Contains("is already the key for") && a.Keys4() == "F6 F7 F10 F9", "never one key for two things in one part: " + a.Note); a.Go(App.Refine); Choose(a, 0, Keys.F7); Is(a.Note.Contains("F7 is already the key for Check View"), "nor in alchemy: " + a.Note); a.Close();
        }
        using (Hidden a = Open(1, file)) { Same(a.Keys4(), "F6 F7 F10 F9", "all four survive"); Same(string.Join(" ", a.M.Own.Select(HotKey.Name)), "F6 F7 F10 F9 F2", "and the engine gets them"); a.Close(); }
        Hidden.Taken.Add(Keys.F9); using (Hidden a = OpenMacro("Farm Loop")) { Is(a.Note.Contains("F9 is used by another program") && a.chips[3].Taken, "a key that is taken: " + a.Note); a.Go(App.Refine); Is(!a.Note.Contains("F9"), "alchemy does not mind"); a.Close(); } Hidden.Taken.Clear();
        foreach (string s in new[] { "start key F8|F8 F7 F10 F9", "start key F9\r\ncheck key F8|F9 F8 F10 F7", "record key F9|F6 F7 F9 F10", "record key F6\r\nplay key F6|F6 F7 F8 F9", "record key W\r\nplay key ??|F6 F7 F8 F9", "start key F9\r\ncheck key F9|F6 F7 F8 F9", "play key F8|F6 F7 F10 F8", "start key F3\r\ncheck key F7\r\nrecord key F8\r\nplay key F3|F3 F7 F8 F3", "start key F3\r\ncheck key F7\r\nrecord key F3\r\nplay key F3|F3 F7 F3 F9" })
        { File.WriteAllText(file, s.Split('|')[0]); Same(string.Join(" ", new Settings(file).Hot.Take(4).Select(HotKey.Name)), s.Split('|')[1], "keys in the file: " + s.Replace("\r\n", ", ")); }
    }

    // ---- The boss

    static Hidden OpenBoss(string lines = "", float scale = 1) { File.WriteAllText(file, "mode boss\r\n" + lines); return Open(scale, file, new Echo().With("Farm Loop")); }
    /// <summary>A moment comes while the boss part is on.</summary>
    static void Look(Hidden a, BossStage stage, Action<BossStatus> more = null) { BossStatus s = Foe0(stage); if (more != null) more(s); a.B.See = s; a.After(.1); }
    static string Wants(Hidden a) { BossWishes w = a.B.Wishes; return string.Join(" ", w.Skills.Select(k => k.ToString())) + (w.Difficulty == "" ? "" : ", " + w.Difficulty) + (w.LockOn ? ", lock" : "") + (w.Tickets ? ", tickets " + w.Most : "") + (w.Cards ? ", card every " + w.CardEvery : ""); }

    static void BossMode()
    {
        using (Hidden a = Open())
        {
            a.modes[App.Fight].PerformClick(); Same(a.mode + " " + a.page, App.Fight + " " + App.Arena, "the fourth tab"); Same(new Settings(file).Mode, App.Fight, "is kept"); Is(a.reset.Visible && !a.check.Visible && !a.trial.Visible && !a.rec.Visible && !a.pause.Visible, "its own second button");
            Is(a.locks.Visible && a.burns.Visible && !a.skills[0].Visible, "the page Fight"); Is(a.locks.Checked && !a.burns.Checked && !a.most.Visible && a.most.Number == 5, "Lock On is on and no ticket is used at first"); Same(Wants(a), "E Q None None, lock", "the engine knows it");
            Same(string.Join(" ", a.Infos.Where(i => i.Visible && i.Parent == a).Select(i => i.Title)), "Difficulty", "no sign without its slider"); a.burns.Checked = true; Is(a.most.Visible && a.Infos.First(i => i.Of == a.most).Visible, "with tickets there is a limit"); Same(Wants(a), "E Q None None, lock, tickets 5", "at once"); Same(a.Facts()[2], "0 / 5", "how many");
            a.most.Number = 11; Key(a.most, Keys.Right); Same(Wants(a), "E Q None None, lock, tickets 12", "another limit"); a.most.Number = 50; Same(a.most.Said, "50 Tickets", "the last number"); Key(a.most, Keys.Right); Same(a.most.Said + " " + (a.B.Wishes.Most == BossWishes.All), "All Tickets True", "and then all of them"); Same(a.Facts()[2], "0", "without a limit only how many"); Key(a.most, Keys.Right); Same(new Settings(file).Limit, BossWishes.All, "it is saved"); a.burns.Checked = false; Is(!a.most.Visible, "gone again"); a.locks.Checked = false; Same(Wants(a), "E Q None None", "without the lock"); Same(a.Facts()[2], "–", "no tickets, no number");
            a.tabs[App.Skills].PerformClick(); Is(a.skills.All(s => s.Visible) && !a.locks.Visible && a.reset.Visible, "the page Skills"); a.modes[App.Mimic].PerformClick(); Is(!a.skills[0].Visible && !a.reset.Visible && a.rec.Visible, "another mode"); a.modes[App.Fight].PerformClick(); Same(a.page, App.Skills, "the page is still open"); a.Close();
        }
        using (Hidden a = OpenBoss()) { Is(a.mode == App.Fight && a.locks.Visible, "opens there again"); a.Close(); }
    }

    /// <summary>What it says in each moment, and the two buttons.</summary>
    static void BossWork()
    {
        // The window must not lie on the middle of the game or on Skip.
        Rectangle full = new Rectangle(0, 0, 1920, 1040), w0 = new Rectangle(740, 151, 440, 738), none = Rectangle.Empty;
        Same(App.Room(w0, full, full), new Point(0, 151), "over the middle: to the left edge"); Same(App.Room(w0, none, full), w0.Location, "no game: it stays"); Same(App.Room(new Rectangle(60, 300, 440, 738), full, full), new Point(60, 300), "beside the middle: it stays");
        Same(App.Room(new Rectangle(1480, 0, 440, 738), full, full), new Point(1480, 0), "at the upper right: it stays"); Same(App.Room(new Rectangle(1480, 280, 440, 738), full, full), new Point(0, 280), "on Skip: to the left");
        Same(App.Room(w0, new Rectangle(100, 100, 1200, 700), full), new Point(1300, 151), "room at the right of a small game"); Same(App.Room(w0, new Rectangle(600, 100, 1300, 700), full), new Point(160, 151), "or at its left");
        Same(App.Room(new Rectangle(2600, 900, 440, 738), new Rectangle(1920, 0, 1920, 1040), new Rectangle(1920, 0, 1920, 1040)), new Point(1920, 302), "on a second screen, and all of it to be seen");
        using (Hidden a = OpenBoss("boss tickets on"))
        {
            a.Location = new Point(740, 151); a.Field = full; a.start.PerformClick(); for (int n = 0; n < 40; n++) a.After(.05); Same(a.Left, App.Room(new Rectangle(740, 151, a.Width, a.Height), full, Screen.FromHandle(a.Handle).WorkingArea).X, "Start moves it aside");
        }
        using (Hidden a = OpenBoss("boss tickets on"))
        {
            Same(Words(a), "IDLE, ", "off"); Is(a.Note.Contains("press Start") && a.start.Text == "Start" && !a.reset.Enabled, "says what to do: " + a.Note); Same(a.modes[App.Fight].Light, Light.Off, "no lamp");
            a.start.PerformClick(); Is(a.B.On && a.B.Starts == 1, "Start fights"); Same(Words(a), "WAITING, FOR THE BOSS", "no boss yet"); Same(a.start.Text + " " + a.modes[App.Fight].Light + " " + a.modes[App.Fight].AccessibleName, "Stop On Boss, running, open", "it runs"); Same(a.Note, "Waiting for a boss.", "the words of the engine"); Look(a, BossStage.Summon, s => s.Tickets = 0); Same(a.Small, "TICKET 1 OF 5", "the first ticket"); Look(a, BossStage.Summon); Same(a.Small, "TICKET 1 OF 5", "it is burnt, and the boss is on its way"); Look(a, BossStage.Scene); Look(a, BossStage.Summon); Same(a.Small, "TICKET 1 OF 5", "also after a scene"); Look(a, BossStage.Won);
            Look(a, BossStage.Gate); Same(Words(a), "ENTERING, AT THE GATE", "goes in"); Look(a, BossStage.Book); Same(Words(a), "READING, THE BESTIARY", "reads the pity");
            Look(a, BossStage.Walk, s => s.Text = "Waiting. Something covers the middle of the game."); Same(Words(a), "WAITING, GAME IS COVERED", "covered");
            a.most.Number = 51; Look(a, BossStage.Summon); Same(Words(a), "CALLING, TICKET 2", "all tickets: no limit to say"); a.most.Number = 5;
            Look(a, BossStage.Walk); Same(Words(a), "WALKING, TO THE TICKET", "walks"); Look(a, BossStage.Summon); Same(Words(a), "CALLING, TICKET 2 OF 5", "the second ticket"); Look(a, BossStage.Fight, s => s.Tickets = 5); Look(a, BossStage.Summon, s => s.Tickets = 5); Same(a.Small, "TICKET 5 OF 5", "never one more than there may be"); Look(a, BossStage.Scene); Same(a.Big, "WATCHING", "a scene");
            Look(a, BossStage.Fight); Same(Words(a), "62%, Han Bi-Ryeong, Nightmare", "a fight: the life, and a short name"); Same(string.Join(", ", a.Facts()), "1, 7, 1 / 5", "the counts"); Look(a, BossStage.Fight, s => { s.Health = .004; s.Name = "A Boss"; s.Grade = ""; }); Same(Words(a), "1%, A Boss", "a little life is not none"); Look(a, BossStage.Fight, s => { s.Health = -1; s.Name = s.Grade = ""; }); Same(Words(a), "FIGHTING, The boss", "nothing could be read");
            Look(a, BossStage.Check, s => { s.Key = 'F'; s.Far = .6; }); Same(Words(a), "F, PRESS IT", "a check"); Same(a.BigColor.ToArgb(), Ink.Gold.ToArgb(), "in gold"); Look(a, BossStage.Check, s => { s.Key = 'E'; s.Mash = true; }); Same(Words(a), "E, SPAM IT", "the other kind"); Look(a, BossStage.Check, s => s.Key = '?'); Same(Words(a), "?, TRYING F AND E", "a letter that could not be read"); Look(a, BossStage.Check, s => s.Key = '.'); Same(Words(a), "..., DO NOT MOVE", "three points: nothing may be pressed"); Look(a, BossStage.Won, s => s.Last = TimeSpan.FromSeconds(104)); Same(Words(a), "WON, IN 1:44", "won");
            Look(a, BossStage.Fight, s => s.GameInFront = false); Same(Words(a), "WAITING, FOR THE GAME", "the game is not in front"); Is(a.Note.Contains("not in front"), "says so: " + a.Note);
            a.start.PerformClick(); Is(!a.B.On, "Stop"); Same(Words(a) + a.Note, "IDLE, Stopped.", "stopped by the user"); Is(a.reset.Enabled && a.Facts()[0] == "1", "the counts stay"); a.reset.PerformClick(); Same(a.B.Cleared + " " + string.Join(", ", a.Facts().Take(2)) + " " + a.reset.Enabled, "1 0, 0 False", "until Reset");
            a.start.PerformClick(); a.After(.1); a.B.StopItself("No Boss Summon Tickets are left."); a.After(.1); Same(Words(a) + ", " + a.Note, "STOPPED, BY ITSELF, No Boss Summon Tickets are left.", "it stopped by itself"); Same(a.modes[App.Fight].Light, Light.Look, "the lamp warns"); a.start.PerformClick(); Is(a.B.On && a.modes[App.Fight].Light == Light.On, "a new start ends that");
            a.Fail(new Exception("test")); Is(!a.B.On && a.Note.Contains("test"), "an error ends it: " + a.Note); Hidden b = a; a.start.PerformClick(); a.Close(); Is(b.B.Disposed == 1 && !b.B.On, "closing ends it, once");
        }
        // The life goes down softly, but a new fight begins full.
        using (Hidden a = OpenBoss())
        {
            a.InFront = true; a.start.PerformClick(); Look(a, BossStage.Fight, s => s.Health = .9); Same(a.Blood.ToString("0.00"), "0.90", "the first look"); a.B.See.Health = .5; a.After(.03); Is(a.Blood < .9 && a.Blood > .5, "softly: " + a.Blood); a.After(1); Is(Math.Abs(a.Blood - .5) < .01, "soon there: " + a.Blood);
            Look(a, BossStage.Check, s => s.Health = -1); Is(a.Blood > .4, "a check hides the bar, and the life stays"); Look(a, BossStage.Won); Same(a.Blood, 0.0, "won"); Look(a, BossStage.Look); Same(a.Blood, -1.0, "nobody is there"); Look(a, BossStage.Fight, s => s.Health = 1); Same(a.Blood, 1.0, "the next one is full"); a.Close();
        }
        // The log.
        using (Hidden a = OpenBoss())
        {
            Func<string> end = () => { a.After(.1); Entry e = a.story.Lines.LastOrDefault(); return e == null ? "" : e.Word + ": " + e.Text; }; a.start.PerformClick(); Same(end(), "Boss: Started.", "the start"); a.B.Log(LogKind.Info, "Han Bi-Ryeong is defeated."); Same(end(), "Boss: Han Bi-Ryeong is defeated.", "what the engine tells"); a.B.Log(LogKind.Miss, "late"); Same(end(), "Miss: late", "and how it went");
            a.start.PerformClick(); Same(end(), "Boss: Stopped.", "the end"); a.start.PerformClick(); a.After(.1); a.B.StopItself("Roblox was closed."); Same(end(), "Boss: Stopped by itself. Roblox was closed.", "and why"); int so = a.story.Lines.Count; a.After(2); Same(a.story.Lines.Count, so, "once"); a.record.Checked = false; Is(a.B.Log == null, "no log, no words"); a.Close();
        }
    }

    /// <summary>All that press keys wait for each other, and cultivation holds still meanwhile.</summary>
    static void BossTogether()
    {
        using (Hidden a = OpenBoss())
        {
            Action boss = () => { a.Go(App.Fight); a.start.PerformClick(); }; a.Go(App.Refine); a.start.PerformClick(); boss(); Is(!a.B.On && a.P.On && a.mode == App.Fight && a.Note == "Alchemy is running. Stop it first, then start the boss.", "no boss next to alchemy: " + a.Note); a.End();
            Hit(a, Keys.F9); boss(); Is(!a.B.On && a.Note == "A macro is playing. Stop it first, then start the boss.", "nor next to a macro: " + a.Note); Hit(a, Keys.F9); Hit(a, Keys.F8); boss(); Is(!a.B.On && a.Note == "A macro is being recorded. Stop it first, then start the boss.", "nor to a recording: " + a.Note); Hit(a, Keys.F8); Asked(a);
            Hit(a, Keys.F7); Is(a.P.LookOnly, "Check View looks"); boss(); Is(a.B.On && !a.P.LookOnly, "the boss ends it");
            Hit(a, Keys.F6); Is(!a.P.On && a.mode == App.Refine && a.Note == "The boss is on. Stop it first, then start alchemy.", "no alchemy next to the boss: " + a.Note); Hit(a, Keys.F7); Is(!a.P.LookOnly, "no Check View"); Hit(a, Keys.F9); Is(Asked(a) == "" && a.Note == "The boss is on. Stop it first, then play the macro.", "no macro: " + a.Note); Hit(a, Keys.F8); Is(Asked(a) == "" && a.Note == "The boss is on. Stop it first, then record.", "no recording: " + a.Note);
            Hit(a, Keys.F10); Is(!a.B.On, "the key ends it"); Hit(a, Keys.F6); Is(a.P.On, "then alchemy works"); a.Close();
        }
        using (Hidden a = OpenBoss())
        {
            Func<string> ask = () => { string s = null; Thread t = new Thread(() => s = a.G.Alchemy() + " " + a.G.Brewing()); t.Start(); t.Join(); return s; };
            Same(ask(), "False False", "it is off"); a.start.PerformClick(); Same(ask(), "True False", "no boss yet: the watch rests, but Anti AFK may click"); foreach (BossStage s in new[] { BossStage.Walk, BossStage.Summon, BossStage.Scene, BossStage.Fight, BossStage.Check, BossStage.Won }) { Look(a, s); Same(ask(), "True True", "no click in the middle of it: " + s); }
            Func<int, int> wait = n => { int yes = 0; for (int i = 0; i < n; i++) { a.Time += 1; if (a.G.Brewing()) yes++; } return yes; }; Look(a, BossStage.Fight, s => s.GameInFront = false); Is(wait(55) == 55, "the user looks away for a moment"); wait(10); Same(wait(100), 0, "after a minute it may click again");
            Is(!a.B.Visited(), "no visit"); a.G.Visit = true; Is(a.B.Visited(), "the engine knows about the visit"); a.G.Visit = false;
            a.Go(App.Cultivate); a.start.PerformClick(); Look(a, new State { Held = true, LastGain = a.Today(), Text = "Paused while alchemy is on." }); Same(Words(a) + ", " + a.Note.Split('\n')[0], "PAUSED, DURING THE FIGHT, Paused while the boss is on.", "cultivation says why it rests"); Hit(a, Keys.F10); Same(ask(), "False False", "off again"); a.Close();
        }
    }

    static void BossKeys()
    {
        using (Hidden a = OpenBoss())
        {
            Same(a.KeysB(), "F10: E Q None None", "the usual keys"); Same(a.start.Key, "F10", "the button names its key"); a.Go(App.Cultivate); Hit(a, Keys.F10); Is(a.B.On && a.mode == App.Fight, "the key starts it and shows it"); Same(string.Join(" ", a.Held.Values.Where(k => k != Keys.F10 && (k & Keys.KeyCode) == Keys.F10).Select(HotKey.Name)), "Shift+F10 Ctrl+F10 Ctrl+Shift+F10 Alt+F10 Alt+Shift+F10 Ctrl+Alt+F10 Ctrl+Alt+Shift+F10", "also while Shift is held"); Hit(a, Keys.F10 | Keys.Shift); Is(!a.B.On, "and ends it"); Same(a.Held.Count, 5, "the others are given back");
            Choose(a, 4, Keys.F5); Same(a.KeysB() + " " + a.start.Key, "F5: E Q None None F5", "another key"); Is(a.M.Own.Contains(Keys.F5) && !a.M.Own.Contains(Keys.F10), "a macro never records it"); a.After(10);

            a.Go(App.Fight); a.Turn(App.Skills); Action<int, Keys> set = (n, k) => { a.skills[n].PerformClick(); a.Press(k); };
            a.skills[2].PerformClick(); Is(a.skills[2].Waiting && !a.skills[0].Waiting && !a.chips[2].Waiting, "a click waits for a key"); Same(a.Note, "Press the new key for Skill 3. Esc leaves it empty.", "says what to do"); Is(a.skills[2].AccessibleName.Contains("Skill 3"), "to a screen reader too: " + a.skills[2].AccessibleName);
            a.Press(Keys.R); Same(a.KeysB(), "F5: E Q R None", "a letter"); Same(Wants(a), "E Q R None, lock", "the engine knows it"); Same(a.Note, "R is now the key for Skill 3.", "says so"); a.skills[0].PerformClick(); Same(a.Note, "Press the new key for Skill 1. Backspace empties it, Esc keeps E.", "and how to empty it"); a.Press(Keys.Escape); a.ActiveControl = a.skills[3]; PostMessage(a.skills[3].Handle, 0x100, (IntPtr)13, (IntPtr)1); Application.DoEvents(); Is(a.skills[3].Waiting, "Enter on it waits too"); PostMessage(a.skills[3].Handle, 0x100, (IntPtr)(int)Keys.D4, (IntPtr)1); Application.DoEvents(); Same(a.KeysB(), "F5: E Q R 4", "a digit, the way Windows brings it");
            foreach (Keys k in new[] { Keys.W, Keys.A, Keys.S, Keys.D, Keys.Space, Keys.F, Keys.Up, Keys.Enter, Keys.Tab, Keys.F5, Keys.F6, Keys.F8, Keys.F11, Keys.OemPeriod, Keys.E | Keys.Control, Keys.F4 | Keys.Alt, Keys.E, Keys.Q, Keys.D4 }) { set(2, k); Same(a.KeysB(), "F5: E Q R 4", "refused: " + k); Is(a.Note.EndsWith("R stays."), "and says why: " + a.Note); Is(!a.skills[2].Waiting, "waits no longer"); }
            a.skills[2].PerformClick(); a.Press(Keys.Menu | Keys.Alt); a.Press(Keys.LWin); a.Press(Keys.ShiftKey | Keys.Shift); Is(a.skills[2].Waiting, "Alt, Windows or Shift alone keeps waiting"); a.Press(Keys.Escape); Same(a.KeysB() + a.Note, "F5: E Q R 4R stays.", "Esc keeps it"); set(2, Keys.R); Same(a.Note, "R stays.", "its own key"); a.skills[2].PerformClick(); a.skills[2].PerformClick(); Is(!a.skills[2].Waiting, "a second click cancels");
            a.skills[2].PerformClick(); Hit(a, Keys.F5); Is(!a.B.On && a.Note.StartsWith("F5 is already the key for Boss."), "a hotkey is only a key meanwhile: " + a.Note); a.skills[2].PerformClick(); a.Turn(App.Arena); Is(!a.skills[2].Waiting, "another page cancels"); a.Turn(App.Skills);
            set(0, Keys.Back); Same(a.KeysB() + ", " + a.Note, "F5: None Q R 4, Skill 1 is empty now.", "Backspace empties it"); set(1, Keys.Delete); set(0, Keys.Back); Same(a.KeysB(), "F5: None None R 4", "Delete too, and an empty one stays empty"); set(1, Keys.E); Same(Wants(a), "None E R D4, lock", "the engine knows all of it"); Is(a.skills[0].AccessibleName.Contains("None"), "said in words: " + a.skills[0].AccessibleName);
            set(3, Keys.Back); a.skills[3].PerformClick(); a.Press(Keys.W); Is(a.Note.EndsWith("It stays empty."), "nothing to keep: " + a.Note); set(3, Keys.NumPad4); Same(a.KeysB(), "F5: None E R Numpad 4", "the number block"); a.Close();
        }
        using (Hidden a = Open(1, file)) { Same(a.KeysB(), "F5: None E R Numpad 4", "all of it survives"); Same(Wants(a), "None E R NumPad4, lock", "and the engine gets it"); a.Close(); }
        Hidden.Taken.Add(Keys.F10); using (Hidden a = OpenBoss()) { Is(a.Note.Contains("F10 is used by another program") && a.chips[4].Taken && a.start.Key == "", "a key that is taken: " + a.Note); a.Close(); } Hidden.Taken.Clear();
    }

    /// <summary>The difficulty: a chooser like the one of the macros.</summary>
    static void BossGrade()
    {
        using (Hidden a = OpenBoss())
        {
            Same(a.grades.Text + "|" + a.B.Wishes.Difficulty + "|" + a.grades.AccessibleName, "As in the Game||Difficulty: As in the Game", "as in the game at first"); Is(a.grades.Visible && a.Tip(a.grades).Contains("gate of the arena") && !a.skills[0].Visible, "on the page Fight, with its words");
            List<string> all = new List<string>(); for (int n = 0; n < BossWishes.Difficulties.Length; n++) { a.grades.Go(1); Same(a.B.Wishes.Difficulty, a.grades.Text, "the engine knows it at once"); all.Add(a.grades.Text); } Same(string.Join(" ", all), "Easy Normal Hard Extreme Nightmare Heaven-Defying", "all of them, in order"); a.grades.Go(1); Same(a.B.Wishes.Difficulty, "", "and around"); a.grades.Go(-1); Same(a.grades.Text, "Heaven-Defying", "backwards too"); Key(a.grades, Keys.Left); Same(a.grades.Text, "Nightmare", "with the arrow keys"); a.grades.PerformClick(); Same(a.grades.Text, "Heaven-Defying", "a click on the name goes on"); a.grades.Go(-1);
            foreach (string s in BossWishes.Difficulties.Concat(new[] { "As in the Game" })) using (Graphics g = a.CreateGraphics()) using (Font f = Ink.Font(12.5f)) Is(Ink.Wide(g, s, f, 0) <= 118, "fits between the arrows: " + s); a.Turn(App.Skills); Is(!a.grades.Visible, "only there"); Is(a.Note.Contains("gate"), "where to go: " + a.Note); a.Close();
        }
        using (Hidden a = Open(1, file)) { Same(Wants(a) + "|" + a.grades.Text, "E Q None None, Nightmare, lock|Nightmare", "it survives"); a.grades.Go(1); a.grades.Go(1); a.Close(); } Same(new Settings(file).Difficulty, "", "and so does the first choice");
        foreach (string s in new[] { "boss difficulty", "boss difficulty ", "boss difficulty Impossible", "boss difficulty nightmare " }) { File.WriteAllText(file, s); Same(new Settings(file).Difficulty, "", "falls back: " + s); }
    }

    static void BossSettings()
    {
        using (Hidden a = OpenBoss()) { a.locks.Checked = false; a.burns.Checked = true; a.most.Number = 49; Key(a.most, Keys.Right); Key(a.most, Keys.Right); a.Close(); }
        using (Hidden a = Open(1, file)) { Is(!a.locks.Checked && a.burns.Checked && a.most.Number == 51 && a.most.Visible, "all of it survives"); Same(Wants(a), "E Q None None, tickets 2147483647", "and the engine gets it"); a.Close(); }
        Func<string, string> read = s => { File.WriteAllText(file, s); Settings b = new Settings(file); return string.Join(" ", b.Skills) + (b.LockOn ? ", lock" : "") + (b.Tickets ? ", tickets " : ", none ") + b.Most + (b.BossCards && b.CardEvery == 5 ? "" : b.BossCards ? ", cards " + b.CardEvery : ", no cards " + b.CardEvery); };
        foreach (string s in new[] { "|E Q None None, lock, none 5", "mode macro\r\nafk on|E Q None None, lock, none 5", "boss lock off\r\nboss tickets on\r\nboss tickets at most 7|E Q None None, tickets 7", "boss tickets at most 0|E Q None None, lock, none 1", "boss tickets at most 9999|E Q None None, lock, none 50", "boss tickets at most 51|E Q None None, lock, none 50", "boss tickets at most all|E Q None None, lock, none 51", "boss tickets at most x|E Q None None, lock, none 5", "boss cards off\r\nboss cards every 12|E Q None None, lock, none 5, no cards 12", "boss cards every 0|E Q None None, lock, none 5, cards 1", "boss cards every 800|E Q None None, lock, none 5, cards 50", "boss cards every ?|E Q None None, lock, none 5",
            "boss skills R, None, D1, None|R None D1 None, lock, none 5", "boss skills R|E Q None None, lock, none 5", "boss skills W, F, Space, Escape|E Q None None, lock, none 5", "boss skills ??, 99999999999, , -1|E Q None None, lock, none 5", "boss skills Z, Z, Z, X|Z None None X, lock, none 5", "boss skills Q, W, None, None|Q None None None, lock, none 5", "boss skills R, F5, T, None|R Q T None, lock, none 5" })
            Same(read(s.Split('|')[0]), s.Split('|')[1], "in the file: " + s.Split('|')[0].Replace("\r\n", ", "));
        // Old files, in which another key took F10 already.
        foreach (string s in new[] { "|F10", "record key F10|F8", "record key F10\r\nplay key F9|F8", "start key F10\r\ncheck key F9\r\nrecord key F8\r\nplay key F7|F6", "boss key F7|F10", "boss key W|F10", "boss key F5|F5" }) { File.WriteAllText(file, s.Split('|')[0]); Settings b = new Settings(file); Same(HotKey.Name(b.Hot[4]), s.Split('|')[1], "the key of the boss: " + s.Split('|')[0].Replace("\r\n", ", ")); Same(b.Hot.Distinct().Count(), 5, "five different keys"); }
        // A read-only file: it works until the app closes, and says that.
        File.WriteAllText(file, "mode boss"); File.SetAttributes(file, FileAttributes.ReadOnly); using (Hidden a = Open(1, file)) { a.burns.Checked = true; Is(a.Note.StartsWith("Could not save") && a.B.Wishes.Tickets, "says so: " + a.Note); a.Turn(App.Skills); a.skills[0].PerformClick(); a.Press(Keys.R); Is(a.Note.Contains("not be saved") && a.B.Wishes.Skills[0] == Keys.R, "a key too: " + a.Note); a.Close(); } File.SetAttributes(file, FileAttributes.Normal);
    }

    /// <summary>"Skill 3" is never torn apart, and the words about the link are never cut.</summary>
    static void BossRows()
    {
        using (Bitmap b = new Bitmap(9, 9)) using (Graphics g = Graphics.FromImage(b)) using (Font f = Ink.Font(15.5f)) for (float wide = 150; wide < 420; wide += 10) foreach (string s in new[] { "Press the new key for Skill 3. Esc leaves it empty.", "E is already the key for Skill 1. R stays." }) { List<string> rows = App.Rows0(g, s, f, wide); Same(string.Join(" ", rows), s, "all of it"); Is(!rows.Any(r => r.EndsWith("Skill")), "in one row: " + string.Join(" | ", rows)); }
        using (Hidden a = OpenBoss()) { bool bad; string s = a.DiscordNote(out bad); using (Graphics g = a.CreateGraphics()) using (Font f = Ink.Font(10)) Is(Ink.Wide(g, s, f, 0) <= 394, "room for: " + s); a.Close(); }
    }

    static void BossSmall()
    {
        using (Hidden a = OpenBoss())
        {
            a.Shrink(true); Same(Bar(a), "IDLE | Not started", "off"); Same(Shown(a), "Boss Start Large Window Close", "only one button"); Same(a.Tip(a.start), "Start, F10", "and its key"); a.start.PerformClick(); Same(Bar(a), "WAITING | For the boss", "waits"); Is(!a.LineBad, "that is fine");
            Look(a, BossStage.Fight); Same(Bar(a), "62% | Han Bi-Ryeong, Nightmare", "a fight"); Look(a, BossStage.Check, s => { s.Key = 'F'; }); Same(Bar(a), "F | Press it", "a check"); Look(a, BossStage.Fight, s => s.GameInFront = false); Same(Bar(a) + a.LineBad, "WAITING | Click on RobloxTrue", "the game is away");
            a.Go(App.Cultivate); Same(a.Other, Light.On, "it runs"); Is(a.Tip(a.wheel).Contains("Boss is running"), "said on the ring: " + a.Tip(a.wheel)); a.B.StopItself("Roblox was closed."); a.After(.1); Same(a.Other, Light.Look, "it stopped"); a.Go(App.Fight); Same(Bar(a) + a.LineBad, "STOPPED | Roblox was closed.True", "and why"); a.start.PerformClick(); a.start.PerformClick(); Same(Bar(a), "IDLE | Not started", "stopped by hand"); a.Close();
        }
    }

    static readonly Pity[] Pity3 = { new Pity { Boss = "Han Bi-Ryeong", Drop = "Immortal Inheritance", Now = 37, Most = 100 }, new Pity { Boss = "Han Bi-Ryeong", Drop = "Dawn Sky Robe", Now = 12, Most = 50 } };
    static BossRun Run5(params string[] names) { BossRun r = new BossRun { Checks = 34, Tickets = 5, Ran = TimeSpan.FromMinutes(23.5), Fight = TimeSpan.FromSeconds(104), Pity = Pity3, PityRead = true }; foreach (string s in names.Length > 0 ? names : Enumerable.Repeat("Han Bi-Ryeong, the Dawn Sky|Nightmare", 5)) r.Beat(s.Split('|')[0], s.Split('|')[1]); return r; }
    /// <summary>What the card in Discord says.</summary>
    static void BossCards()
    {
        string card = BossCard.Body(Run5(), false, "not yet"); Same(Card(card)["title"], "⚔️ 5 Bosses Defeated", "the title"); Same(Card(card)["description"], "**Han Bi-Ryeong, the Dawn Sky**\nNightmare", "who");
        Same(Fields(card), "Bosses Defeated=5 | Tickets Used=5 | Skill Checks=34 | Running Time=23 min | Average Fight=1:44 | Pity=**Immortal Inheritance** 37 / 100/**Dawn Sky Robe** 12 / 50", "all of it"); Is(card.Contains("\"parse\":[]") && !card.Contains("content"), "it pings nobody");
        BossRun r = Run5("A Boss|"); r.Tickets = -1; r.Fight = TimeSpan.Zero; r.PityRead = false; r.Checks = 0; string end = BossCard.Body(r, true, "Roblox was closed."); Same(Card(end)["title"], "✅ Finished: 1 Boss Defeated", "the last card"); Same(Card(end)["description"], "**A Boss**", "without a grade"); Same(Fields(end), "Bosses Defeated=1 | Skill Checks=0 | Running Time=23 min | Why It Stopped=Roblox was closed. | Pity=Could not be read", "no tickets, no average, and no old pity"); r.PityRead = true; r.Pity = new Pity[0]; Is(!BossCard.Body(r, true, "").Contains("\"Pity"), "nothing there has a pity: no field");
        Is(!BossCard.Body(r, true, "").Contains("Why It Stopped"), "no reason when the user stopped it"); Is(!BossCard.Body(r, true, @"Error in C:\Users\Somebody\x").Contains("Somebody"), "no path");
        Same(Card(BossCard.Body(Run5("A|Hard", "B|", "A|Hard", "|Hard"), false, ""))["description"], "**A**, Hard: 2\n**B**: 1\n**Unknown Boss**: 1", "more than one boss"); Same(Card(BossCard.Body(new BossRun(), true, ""))["description"], "**Unknown Boss**", "none at all is fine too");
        r = Run5(); r.Pity = Pity3.Concat(new[] { new Pity { Boss = "Old Demon", Drop = "Black Sword", Now = 3, Most = 40 } }).ToArray(); Is(Fields(BossCard.Body(r, false, "")).EndsWith("Pity: Han Bi-Ryeong=**Immortal Inheritance** 37 / 100/**Dawn Sky Robe** 12 / 50 | Pity: Old Demon=**Black Sword** 3 / 40"), "each boss has its own: " + Fields(BossCard.Body(r, false, "")));
        r.Pity = new[] { new Pity { Boss = "@everyone", Drop = "**x** `y` [a](http://b) <@1>\n", Now = 1, Most = 2 }, new Pity { Now = 0, Most = 9 } }; r.Beat("@everyone **q**", "<@1>"); string odd = BossCard.Body(r, false, ""); Is(!odd.Contains("@everyone") && !odd.Contains("<@") && !odd.Contains("](") && !odd.Contains("\\u003c@"), "misread signs do nothing: " + odd); Is(Fields(odd).Contains("**Unknown Drop** 0 / 9"), "a drop without a name");
        foreach (int bosses in new[] { 1, 3, 40 }) foreach (int drops in new[] { 1, 90 })
        {
            r = Run5(Enumerable.Range(0, 60).Select(n => new string((char)('a' + n % 26), 200) + n + "|" + new string('g', 200)).ToArray()); r.Pity = Enumerable.Range(0, bosses * drops).Select(n => new Pity { Boss = "Boss " + n % bosses + new string('z', 200), Drop = "Drop " + n + new string('y', 200), Now = n, Most = 1000000 }).ToArray(); string big = BossCard.Body(r, true, new string('x', 900));
            object[] f = (object[])Card(big)["fields"]; int all = Card(big)["title"].ToString().Length + Card(big)["description"].ToString().Length; bool fits = f.Length <= 25 && Card(big)["description"].ToString().Length <= 4096; foreach (Dictionary<string, object> o in f) { int a = o["name"].ToString().Length, b = o["value"].ToString().Length; all += a + b; fits &= a <= 256 && b <= 1024 && b > 0; }
            Is(fits && all <= 6000, "inside the limits of Discord: " + bosses + " bosses with " + drops + " drops, " + f.Length + " fields, " + all + " letters");
        }
        File.WriteAllText(Path.Combine(dir, "card-boss.json"), Webhook.Named(card));
    }

    /// <summary>The page Discord of the boss, and when a card goes out.</summary>
    static void BossPost()
    {
        using (Hidden a = OpenBoss())
        {
            a.herald.Pace = .02; a.tabs[App.Discord].PerformClick(); Is(a.link.Visible && a.trophies.Visible && a.every.Visible && a.trial.Visible && !a.reset.Visible && !a.ping.Visible && !a.alerts.Visible && !a.cards.Visible, "only what belongs to the boss"); Is(a.trophies.Checked && a.every.Number == 5 && a.every.Said == "5 Bosses", "on at first, every 5"); Is(!a.B.Wishes.Cards, "but not without a link");
            a.link.Text = Link1; Same(Wants(a), "E Q None None, lock, card every 5", "with a link the engine knows it"); a.every.Number = 2; Key(a.every, Keys.Left); Same(a.every.Said + ", " + a.B.Wishes.CardEvery, "1 Boss, 1", "one"); Same(new Settings(file).CardEvery, 1, "is saved"); a.trophies.Checked = false; Is(!a.every.Visible && !a.B.Wishes.Cards && !a.Infos.First(i => i.Of == a.every).Visible, "off: no number"); a.trophies.Checked = true; Is(a.every.Visible && a.B.Wishes.Cards, "on again");
            a.ping.Text = "x"; bool bad; a.DiscordNote(out bad); Is(!bad, "a wrong ID is nothing for the boss"); a.ping.Text = ""; a.trial.PerformClick(); Until(() => a.F.Count == 1 && a.Note.Contains("Test sent") || a.F.Count == 1); Is(a.F.Body(0).Contains("The boss cards of Dao Protector will come"), "the test: " + a.F.Body(0)); int at = a.F.Count;
            Action<int, int, int> now = (kills, checks, reports) => Look(a, BossStage.Won, s => { s.Kills = kills; s.Checks = checks; s.Reports = reports; s.Tickets = 0; s.Last = TimeSpan.FromSeconds(60 * kills); s.Runs = TimeSpan.FromMinutes(9); s.Pity = Pity3; s.PityRead = true; });
            a.B.See.Kills = 10; a.B.See.Checks = 50; a.After(.1); a.start.PerformClick(); now(11, 53, 0); Thread.Sleep(60); Same(a.F.Count, at, "a kill alone sends nothing"); now(12, 55, 1); Is(Until(() => a.F.Count == at + 1), "a card is due"); string body = a.F.Body(at); Same(a.F.Kind(at), "POST new", "a new message"); Same(Card(body)["title"], "⚔️ 2 Bosses Defeated", "only what happened since Start"); Same(Fields(body), "Bosses Defeated=2 | Skill Checks=5 | Running Time=9 min | Average Fight=11:30 | Pity=**Immortal Inheritance** 37 / 100/**Dawn Sky Robe** 12 / 50", "without tickets");
            a.After(.1); a.After(5); a.reset.PerformClick(); a.B.See = new BossStatus { On = true, GameInFront = true, Stage = BossStage.Look, Reports = 1 }; a.After(.1); a.burns.Checked = true; Look(a, BossStage.Won, s => { s.Kills = 1; s.Checks = 1; s.Reports = 2; s.Tickets = 3; }); Is(Until(() => a.F.Count == at + 2), "the next one"); Same(a.F.Kind(at + 1), "POST new", "is a message of its own"); Same(Card(a.F.Body(at + 1))["title"], "⚔️ 3 Bosses Defeated", "Reset changes only the window"); Is(Fields(a.F.Body(at + 1)).Contains("Tickets Used=3 | Skill Checks=6"), "with its tickets");
            a.B.StopItself("Roblox was closed."); a.B.See.Reports = 3; a.B.See.Kills = 1; a.After(.1); Is(Until(() => a.F.Count == at + 3), "the last one"); Is(a.F.Body(at + 2).Contains("Finished") && Fields(a.F.Body(at + 2)).Contains("Why It Stopped=Roblox was closed."), "says why"); a.After(1); Thread.Sleep(60); Same(a.F.Count, at + 3, "once");
            a.trophies.Checked = false; a.start.PerformClick(); now(5, 5, 1); Thread.Sleep(60); Same(a.F.Count, at + 3, "switched off: nothing"); a.trophies.Checked = true; a.cards.Checked = false; now(6, 5, 2); Is(Until(() => a.F.Count == at + 4), "the switch of the pill cards does not matter");
            a.F.Rule = (m, n) => new Answer { Code = 404 }; now(7, 6, 3); Until(() => a.herald.Trouble != ""); string note = a.DiscordNote(out bad); Is(bad && note.StartsWith("Discord does not know"), "trouble is told: " + note); a.Go(App.Refine); a.DiscordNote(out bad); Is(!bad, "only here"); a.Close();
        }
        // Closing in the middle of it: the fighter still tells about the last bosses.
        using (Hidden a = OpenBoss()) { a.herald.Pace = .02; a.link.Text = Link1; a.start.PerformClick(); Look(a, BossStage.Fight, s => { s.Kills = 1; }); a.B.AtEnd = 1; Fake f = a.F; a.Close(); Is(f.Count == 1 && f.Body(0).Contains("Finished: 1 Boss"), "the last card goes out before the app is gone: " + f.Count); }
        // All tickets are used: that is an end, and no trouble.
        using (Hidden a = OpenBoss()) { a.start.PerformClick(); a.B.See.Tickets = 5; a.B.StopItself("Done: 5 tickets used."); a.B.See.Finished = true; a.After(.1); Same(Words(a), "DONE, 5 TICKETS USED", "ready"); Same(a.modes[App.Fight].Light, Light.Off, "no warning"); a.Shrink(true); Same(Bar(a) + a.LineBad, "DONE | 5 tickets usedFalse", "the small window too"); a.Close(); }
    }

    /// <summary>The four names stand apart by the same room, and their lamps fit between them.</summary>
    static void BossNames()
    {
        foreach (float k in new[] { 1f, 1.25f, 1.5f, 2f }) using (Hidden a = OpenBoss("", k))
        {
            Look l = Ink.Look; float[] from = new float[4], to = new float[4]; bool below = l.Modes[1].Y > l.Modes[0].Y; foreach (int n in new[] { 0, 1, 2, 3 }) using (Graphics g = a.CreateGraphics()) using (Font f = Ink.Font(l.ModeSize * k)) { ModeTab t = a.modes[n]; float wide = Ink.Wide(g, t.Text, f, 0); from[n] = below ? t.Top : t.Left + (t.Width - wide) * l.ModeSide[n]; to[n] = below ? t.Bottom : from[n] + wide; if (!below) Is(wide <= t.Width, "all of the name fits: " + t.Text + " at " + k); }
            float[] room = { from[1] - to[0], from[2] - to[1], from[3] - to[2] }; Is(room.Max() - room.Min() <= 4 * k, "the same room between them at " + k + ": " + string.Join(" ", room)); Is(below || room.Min() >= 20 * k, "and enough for the lamps");
            foreach (ModeTab t in a.modes) { Is(a.ClientRectangle.Contains(t.Bounds), "inside: " + t.Text); foreach (Control c in a.Controls) if (c != t && c.Visible) Is(!t.Bounds.IntersectsWith(c.Bounds), t.Text + " does not touch " + c.AccessibleName + " at " + k); } a.Close();
        }
    }

    // ---- The settings page and Performance Mode

    /// <summary>The page with the tips: reached from the settings, one page for the app and one for each part, and everything can be read.</summary>
    static void TipsPage()
    {
        foreach (int mode in new[] { App.Cultivate, App.Refine, App.Mimic, App.Fight }) using (Hidden a = OpenMacro("Farm Loop"))
        {
            a.Go(mode); a.gear.PerformClick(); Is(a.hints.Visible && !a.Tips, "Tips is on the page of the settings"); a.hints.PerformClick(); Is(a.Tips && a.Setup && a.guide.Visible && !a.hints.Visible && !a.calm.Visible && a.back.Visible, "it opens the tips");
            Same(a.Topic, mode + 1, "for the part that was open"); Control[] all = a.Controls.Cast<Control>().Where(c => c.Visible).ToArray();
            foreach (Control c in all) { Is(a.ClientRectangle.Contains(c.Bounds), "is inside the window: " + c.AccessibleName); foreach (Control d in all) if (c != d) Is(!c.Bounds.IntersectsWith(d.Bounds), c.AccessibleName + " does not touch " + d.AccessibleName); }
            for (int n = 0; n < a.topics.Length; n++) { a.topics[n].PerformClick(); Is(a.Topic == n && a.topics[n].AccessibleName.Contains("open"), "page " + n); foreach (Tip t in Tip.All[n]) Is(a.guide.AccessibilityObject.Value.Contains(t.Text), "is on it: " + t.Head); a.guide.Still = true; a.guide.Roll(99999); Same(a.guide.At, a.guide.Limit, "down to its end"); a.guide.Roll(-99999); Same(a.guide.At, 0f, "and up again"); Is(a.guide.Limit < a.guide.Height * .35, "not much below: " + a.guide.Limit); }
            a.back.PerformClick(); Is(a.Setup && !a.Tips && a.calm.Visible && !a.guide.Visible, "Back goes to the settings"); a.hints.PerformClick(); PostMessage(a.back.Handle, 0x100, (IntPtr)27, (IntPtr)1); Application.DoEvents(); Is(a.Setup && !a.Tips, "so does Escape"); a.hints.PerformClick(); a.gear.PerformClick(); Is(!a.Setup && !a.Tips && a.start.Visible && a.mode == mode, "the gear closes everything");
            a.gear.PerformClick(); Is(!a.Tips, "the settings open without them"); a.hints.PerformClick(); Hit(a, Keys.F6); Is(!a.Tips && !a.Setup && a.mode == App.Refine && a.P.On, "a hotkey works"); a.Close();
        }
        // Short enough to be read, and the page on GitHub says the same.
        string page = System.IO.File.ReadAllText(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "README.md")).Replace("**", ""); foreach (Tip t in Tip.All.SelectMany(x => x)) { Is(t.Head.Length <= 42 && t.Text.Length <= 150, "short: " + t.Head); Is(page.Contains(t.Head) && page.Contains(t.Text), "is on GitHub: " + t.Head); }
        Same(Tip.All.Length, Tip.Pages.Length, "a page for each");
    }
    /// <summary>Alchemy, the macros and the boss can share one key. Then it works for the part that is open, and it always stops what runs.</summary>
    static void SharedKey()
    {
        using (Hidden a = OpenMacro("Farm Loop"))
        {
            a.Go(App.Refine); Choose(a, 0, Keys.F3); Choose(a, 3, Keys.F3); Choose(a, 4, Keys.F3); Same(string.Join(" ", a.Hot0().Select(HotKey.Name)), "F3 F7 F8 F3 F3", "one key for three parts"); Is(a.Note.Contains("F3") && a.Note.Contains("open"), "says how it works: " + a.Note);
            Same(a.Held.Count(h => h.Value == Keys.F3) + " " + a.Held.Count + " " + a.chips.Any(c => c.Taken), "1 3 False", "Windows gives it once"); a.After(10); Hit(a, Keys.F3); a.After(1);
            Choose(a, 2, Keys.F3); Is(a.Note.Contains("F3 is already the key for Play Macro"), "not twice in one part: " + a.Note); Choose(a, 1, Keys.F3); Is(a.Note.Contains("F3 is already the key for Alchemy"), "nor here: " + a.Note); a.After(10); if (a.P.On) a.start.PerformClick(); Asked(a);
            Func<string> on = () => (a.P.On ? "alchemy " : "") + (a.M.Now.Mode == MacroMode.Playing ? "macro " : "") + (a.B.On ? "boss " : "") + a.mode;
            a.Go(App.Refine); Hit(a, Keys.F3); a.After(.1); Same(on(), "alchemy " + App.Refine, "alchemy is open: only alchemy"); Hit(a, Keys.F3); a.After(.1); Same(on(), "" + App.Refine, "and off");
            a.Go(App.Mimic); Hit(a, Keys.F3); a.After(.1); Same(on(), "macro " + App.Mimic, "the macros are open: only the macro"); Hit(a, Keys.F3); a.After(.1); Same(on(), "" + App.Mimic, "and off");
            a.Go(App.Fight); Hit(a, Keys.F3); a.After(.1); Same(on(), "boss " + App.Fight, "the boss is open: only the boss"); a.Go(App.Refine); Hit(a, Keys.F3); a.After(.1); Same(on(), "" + App.Fight, "from another part it stops what runs, and starts nothing");
            a.Go(App.Cultivate); Hit(a, Keys.F3); a.After(.1); Same(on(), "" + App.Cultivate, "cultivation has no key: nothing starts and nothing opens"); Is(a.Note.Contains("F3"), "it says why: " + a.Note); a.After(10);
            a.Go(App.Cultivate); Hit(a, Keys.F8); a.After(.1); Is(a.M.Now.Mode == MacroMode.Recording && a.mode == App.Mimic, "a key of its own works from everywhere"); Hit(a, Keys.F3); a.After(.1); Is(a.M.Now.Mode == MacroMode.Idle && !a.P.On && !a.B.On, "the shared one ends the recording");
            Choose(a, 0, Keys.F6); Same(a.Held.Count(h => h.Value == Keys.F3), 1, "the others keep it"); a.After(10); a.Go(App.Fight); Hit(a, Keys.F3); a.After(.1); Is(a.B.On, "and it still works"); Hit(a, Keys.F3); Choose(a, 0, Keys.F3); a.Close();
        }
        using (Hidden a = Open(1, file)) { Same(string.Join(" ", a.Hot0().Select(HotKey.Name)), "F3 F7 F8 F3 F3", "it survives"); Same(a.Held.Count(h => h.Value == Keys.F3), 1, "once again"); a.Close(); Same(a.Held.Count, 0, "all are given back"); }
        Hidden.Taken.Add(Keys.F3); using (Hidden a = Open(1, file)) { a.Go(App.Fight); Is(a.chips[0].Taken && a.chips[4].Taken && a.Note.Contains("F3 is used by another program"), "taken for all: " + a.Note); a.Gear(true); a.Tick(); Is(a.Note.StartsWith("F3 is used"), "said once: " + a.Note); a.Close(); } Hidden.Taken.Clear();
    }
    static void Settings0()
    {
        foreach (int mode in new[] { App.Cultivate, App.Refine, App.Mimic, App.Fight }) using (Hidden a = OpenMacro("Farm Loop"))
        {
            a.Go(mode); a.gear.PerformClick(); Is(a.Setup, "the gear opens the settings");
            Control[] all = a.Controls.Cast<Control>().Where(c => c.Visible).ToArray(); string names = string.Join(", ", new Control[] { a.back, a.calm, a.chips[0], a.chips[1], a.chips[2], a.chips[3], a.chips[4], a.minutes, a.often, a.record, a.gear }.Where(c => !all.Contains(c)).Select(c => c.AccessibleName));
            Same(names, "", "everything of the page is there"); Same(all.Count(c => !(c is Info)), 20, "and nothing of the pages below: " + string.Join(", ", all.Select(c => c.AccessibleName)));
            foreach (Control c in all) { Is(a.ClientRectangle.Contains(c.Bounds), "is inside the window: " + c.AccessibleName); foreach (Control d in all) if (c != d) Is(!c.Bounds.IntersectsWith(d.Bounds), c.AccessibleName + " does not touch " + d.AccessibleName); }
            HashSet<Control> seen = new HashSet<Control>(); Control at = a.back; for (int n = 0; n < 200; n++) { if (at.Visible && !(at is Info) && at != a.title) seen.Add(at); at = a.GetNextControl(at, true) ?? a.GetNextControl(null, true); } Same(seen.Count, all.Count(c => !(c is Info)), "the keyboard reaches everything in the settings");
            a.back.PerformClick(); Is(!a.Setup && a.start.Visible && a.modes[2].Visible && !a.calm.Visible && a.mode == mode, "Back closes them, and the page before is there again");
            a.gear.PerformClick(); a.gear.PerformClick(); Is(!a.Setup, "so does the gear"); a.gear.PerformClick(); PostMessage(a.back.Handle, 0x100, (IntPtr)27, (IntPtr)1); Application.DoEvents(); Is(!a.Setup, "and Escape");
            a.gear.PerformClick(); a.chips[3].PerformClick(); Type(a, 3, Keys.Escape); Is(a.Setup && !a.chips[3].Waiting && a.Keys4() == "F6 F7 F8 F9", "Escape while a key is waited for only keeps the key"); a.chips[3].PerformClick(); Is(a.Note.Contains("Press the new key for Play Macro"), "says what to do, in every mode: " + a.Note); a.back.PerformClick(); Is(!a.chips[3].Waiting, "no key is waited for after closing");
            a.gear.PerformClick(); Hit(a, Keys.F6); Is(!a.Setup && a.mode == App.Refine && a.P.On, "a hotkey works, and shows what it starts"); a.gear.PerformClick(); a.Tick(); Is(a.P.On, "alchemy goes on below the settings"); a.Close();
        }
        // The keys stand on the buttons.
        using (Hidden a = OpenMacro("Farm Loop"))
        {
            Func<string> all = () => { a.Tick(); return a.start.Key + "," + (a.mode == App.Refine ? a.check.Key : a.rec.Key); };
            Same(all(), "F9,F8", "Macro: the buttons show their keys"); a.Go(App.Refine); Same(all(), "F6,F7", "Alchemy"); a.Go(App.Cultivate); Same(a.start.Key, "", "Cultivation has no key"); Choose(a, 0, Keys.F5); a.Go(App.Refine); Same(all(), "F5,F7", "a new key shows at once");
            a.start.PerformClick(); Same(all(), "F5,F7", "Stop has the same key"); a.Close();
        }
        Hidden.Taken.Add(Keys.F6); using (Hidden a = Open()) { a.Tick(); Same(a.start.Key + "," + a.check.Key, ",F7", "a key that is taken is not promised"); Is(a.Note.Contains("in the settings"), "says where to choose another one: " + a.Note); a.Close(); } Hidden.Taken.Clear();
        // Nothing got lost: what moved to the settings still works and is saved.
        using (Hidden a = OpenWatch()) { a.gear.PerformClick(); a.minutes.Number = 7; Key(a.minutes, Keys.Right); a.record.Checked = false; Settings s = new Settings(file); Is(s.Minutes == 8 && !s.Log && a.G.Awake == "False 8" && a.P.Log == null, "the clicks and the log are set here"); a.Close(); }
    }

    /// <summary>The whole window as one number. The same number means the same picture.</summary>
    /// <summary>Where Tab goes from here. It passes the signs that explain.</summary>
    static Control Next(Hidden a, Control at) { do at = a.GetNextControl(at, true); while (at is Info); return at; }
    static string Print(Hidden a)
    {
        using (Bitmap b = new Bitmap(a.Width, a.Height)) using (MemoryStream m = new MemoryStream()) { a.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); b.Save(m, ImageFormat.Bmp); using (System.Security.Cryptography.SHA1 h = System.Security.Cryptography.SHA1.Create()) return BitConverter.ToString(h.ComputeHash(m.ToArray())); }
    }
    /// <summary>Each state of each mode, for Performance Mode. `moves`: without it, this state is never still.</summary>
    static void States(Action<string, bool, Action<Hidden>> of)
    {
        of("idle cultivation", false, a => a.Go(App.Cultivate)); of("idle alchemy", false, a => a.Go(App.Refine)); of("idle macros", false, a => a.Go(App.Mimic)); of("idle boss", false, a => a.Go(App.Fight));
        of("cultivation", true, a => { a.Go(App.Cultivate); a.start.PerformClick(); Look(a, Gain(a)); }); of("finding the game", true, a => { a.Go(App.Cultivate); a.start.PerformClick(); });
        of("the alarm", true, a => { a.Go(App.Cultivate); a.start.PerformClick(); Look(a, new State { Alerted = true, LastGain = a.Today(), Text = "Not cultivating." }); }); of("the pause", true, a => { a.Go(App.Cultivate); a.start.PerformClick(); Look(a, new State { Held = true, LastGain = a.Today(), Text = "Paused while alchemy is on." }); });
        of("looking for a brew", true, a => { a.Go(App.Refine); a.start.PerformClick(); a.P.See = Some(Step.None); a.After(3); }); of("the ring", true, a => { a.Go(App.Refine); a.start.PerformClick(); Status s = Some(Step.Ring); s.Closing = .4; a.P.See = s; a.After(3); }); of("the fire", true, a => { a.Go(App.Refine); a.start.PerformClick(); Fire(a, .45); });
        of("a recording", true, a => { a.Go(App.Mimic); a.rec.PerformClick(); a.M.See = Tape(24000, 40); a.Tick(); }); of("a macro", true, a => { a.Go(App.Mimic); a.start.PerformClick(); a.M.See = Turn(1, 3, 9000); a.Tick(); }); foreach (BossStage stage in new[] { BossStage.Look, BossStage.Summon, BossStage.Fight, BossStage.Check }) { BossStage now = stage; of("the boss, " + now, true, a => { a.Go(App.Fight); a.start.PerformClick(); a.B.See = Foe0(now); a.B.See.Key = 'E'; a.B.See.Mash = true; a.B.See.Far = .5; a.Tick(); }); }
        of("a macro that waits", true, a => { a.Go(App.Mimic); a.start.PerformClick(); a.M.See = Turn(1, 3, 9000, 24000, true); a.Tick(); });
    }

    static void Performance()
    {
        using (Hidden a = OpenWatch()) { Is(!a.calm.Checked && !new Settings(file).Performance, "off at first, and with an old file"); a.gear.PerformClick(); a.calm.Checked = true; Is(new Settings(file).Performance, "saved at once"); a.Close(); }
        using (Hidden a = Open(1, file)) { Is(a.calm.Checked && a.Pace == 1000, "survives, and works from the start: " + a.Pace); a.calm.Checked = false; Is(!new Settings(file).Performance && a.Pace < 1000, "off again, at once: " + a.Pace); a.Close(); }
        foreach (bool on in new[] { false, true }) States((name, moves, show) =>
        {
            File.WriteAllText(file, on ? "performance on" : ""); using (Hidden a = Open(1, file, new Echo().With("Farm Loop")))
            {
                a.InFront = true; a.Time = 1000; a.Tick(); show(a); a.After(0); if (!on) for (int n = 0; n < 60; n++) a.After(.033); a.Update(); Application.DoEvents(); a.Icons = 0;
                // Within one second, so that no clock in the window goes on.
                string first = Print(a), lights = ""; int other = 0; foreach (double step in new[] { .13, .21, .17, .29 }) { a.After(step); if (Print(a) != first) other++; }
                if (on) { Same(other, 0, "one still picture: " + name); for (int n = 0; n < 40; n++) { a.After(.31); lights += a.modes[0].Bright ? "" : "x"; } Same(a.Icons, 0, "no moving icon: " + name); Same(lights, "", "no light that beats: " + name); Same(a.Pace, name == "the ring" || name == "the fire" || name == "looking for a brew" ? 250 : 1000, "how often it looks: " + name); }
                else if (moves && !(theme0 == 1 && (name == "the ring" || name == "the fire" || name == "the boss, Check"))) Is(other > 0, "without it, it moves: " + name);
                a.Close();
            }
        });
        // No gliding: the new value is there with the next look.
        using (Hidden a = OpenWatch(1, "performance on"))
        {
            a.start.PerformClick(); Look(a, Gain(a)); Is(a.Full > .99, "the ring is full at once: " + a.Full); a.After(30); Is(Math.Abs(a.Full - .5) < .02, "and half empty after half the time: " + a.Full);
            a.M.With("Farm Loop"); a.Go(App.Mimic); a.start.PerformClick(); a.M.See = Turn(1, 2, 12000); a.After(1); Is(Math.Abs(a.Swept - .5) < .01, "the round does not glide: " + a.Swept); a.Close();
        }
        // In the middle of everything, without a new start.
        using (Hidden a = OpenWatch(1, "")) { a.InFront = true; a.start.PerformClick(); Look(a, Gain(a)); for (int n = 0; n < 20; n++) a.After(.033); a.calm.Checked = true; Is(a.G.On && a.Pace == 1000, "turned on while it watches"); string one = Print(a); a.After(.2); Same(Print(a), one, "it stands still at once"); a.calm.Checked = false; a.After(.2); Is(Print(a) != one && a.G.On && a.Pace <= 50, "and moves again"); a.Close(); }
        // What happens in the game is counted as before, only a little later.
        using (Hidden a = OpenWatch(1, "performance on\r\nmode alchemy"))
        {
            a.start.PerformClick(); Status s = Some(Step.Ring); s.Perfect = 3; s.Good = 1; s.Miss = 0; s.LastGrade = "Good"; a.P.See = s; a.After(.25); Same(a.Grades, "PPPG", "every grade"); Same(a.Big, "GOOD", "the grade shows"); a.After(1.3); Same(a.Big, "RING", "and goes"); a.Close();
        }
    }

    /// <summary>What one state costs in ten seconds, for a window that is seen and in front: test\WindowTest.exe measure <mode> <idle or runs> <on or off> [small]. On means Performance Mode.
    /// Each state needs its own start, because the memory of another one would count too.</summary>
    static void Measure(int mode, bool runs, bool on, bool small = false)
    {
        Hidden.Ghost = true; File.WriteAllText(file, (on ? "performance on\r\n" : "") + "discord link x"); Process me = Process.GetCurrentProcess(); Stopwatch w = Stopwatch.StartNew();
        using (Hidden a = Open(1, file, new Echo().With("Farm Loop")))
        {
            a.InFront = true; a.Seconds = () => w.Elapsed.TotalSeconds; a.Today = () => DateTime.Now; a.Go(mode); a.Shrink(small); int seen = -1;
            if (runs) a.start.PerformClick();
            // As often as the real parts have news.
            using (System.Threading.Timer news = new System.Threading.Timer(_ =>
            {
                if (!runs) return; int ms = (int)w.ElapsedMilliseconds;
                if (mode == App.Mimic) a.M.See = Turn(1 + ms / 24000, 0, ms % 24000);
                else if (mode == App.Fight) { BossStatus f = Foe0(ms / 1000 % 10 < 8 ? BossStage.Fight : BossStage.Check); f.Health = 1 - ms / 100 % 1000 / 1000.0; f.Key = 'F'; f.Far = ms % 1000 / 1000.0; a.B.See = f; }
                else if (mode == App.Cultivate) { if (ms / 1000 != seen) { seen = ms / 1000; a.G.See = Gain(a, "+13" + seen % 10 + ".8Sx Qi"); } }
                else if (ms / 5000 % 2 == 0) { Status s = Some(Step.Ring); s.Closing = 1 - ms % 1500 / 1500.0; a.P.See = s; }
                else { Status s = Some(Step.Fire); s.Ball = .45 + .2 * Math.Sin(ms / 400.0); s.ZoneTop = .32; s.ZoneBottom = .58; a.P.See = s; }
            }, null, 0, 33))
            using (System.Windows.Forms.Timer end = new System.Windows.Forms.Timer { Interval = 3000 })
            {
                TimeSpan from = TimeSpan.Zero; double at = 0; int drawn = 0;
                end.Tick += (s, e) =>
                {
                    me.Refresh();
                    if (at == 0) { at = w.Elapsed.TotalSeconds; from = me.TotalProcessorTime; drawn = a.Drawn; end.Interval = 10000; return; }
                    double cpu = (me.TotalProcessorTime - from).TotalSeconds / (w.Elapsed.TotalSeconds - at);
                    Console.WriteLine(a.modes[mode].Text + (small ? ", small" : "") + (runs ? ", runs" : ", idle") + ", Performance Mode " + (on ? "on" : "off") + ": " + (100 * cpu).ToString("0.00") + " % of one core, " + (a.Drawn - drawn) + " pictures, " + me.WorkingSet64 / 1048576 + " MB in use, " + me.PrivateMemorySize64 / 1048576 + " MB its own");
                    // One shrink and one growth, each with its fade. What runs meanwhile is part of it.
                    a.Smooth = !on; Application.DoEvents(); me.Refresh(); from = me.TotalProcessorTime; double begin = w.Elapsed.TotalSeconds; const int Times = 20;
                    for (int n = 0; n < Times; n++) { a.Shrink(!a.Mini); Stopwatch one = Stopwatch.StartNew(); while (one.ElapsedMilliseconds < 250) { Application.DoEvents(); Thread.Sleep(1); } }
                    me.Refresh(); Console.WriteLine("  one change of the shape: " + ((me.TotalProcessorTime - from).TotalMilliseconds / Times - 250 * cpu).ToString("0") + " ms of processor time");
                    Application.ExitThread();
                };
                end.Start(); Application.Run();
            }
            a.Close();
        }
    }

    /// <summary>How often it really draws, with the real clock.</summary>
    static void PerformanceCost()
    {
        File.WriteAllText(file, "performance on\r\nafk on"); using (Hidden a = Open(1, file, new Echo().With("Farm Loop")))
        {
            a.InFront = true; a.Seconds = () => Environment.TickCount / 1000.0; a.Today = () => DateTime.Now; a.Tick(); Pump(1200);
            Func<Action, int> count = each => { a.Drawn = 0; Stopwatch w = Stopwatch.StartNew(); while (w.ElapsedMilliseconds < 3000) { if (each != null) each(); Pump(40); } return a.Drawn; };
            Same(count(null), 0, "nothing while cultivation is idle"); a.Go(App.Refine); Pump(1200); Same(count(null), 0, "nothing while alchemy is idle"); a.Go(App.Mimic); Pump(1200); Same(count(null), 0, "nothing while the macros are idle");
            a.start.PerformClick(); Stopwatch v = Stopwatch.StartNew(); int drawn = count(() => a.M.See = Turn(1, 0, (int)v.ElapsedMilliseconds % 24000)); Is(drawn >= 2 && drawn <= 4, "a macro: about once a second: " + drawn); a.M.End(""); a.Tick();
            a.Go(App.Cultivate); a.start.PerformClick(); drawn = count(() => a.G.See = Gain(a)); Is(drawn >= 1 && drawn <= 4, "cultivation: about once a second: " + drawn); a.start.PerformClick();
            a.Go(App.Refine); a.start.PerformClick(); a.P.See = Some(Step.Ring); a.Tick(); drawn = count(() => { Status s = Some(Step.Ring); s.Closing = 1 - v.ElapsedMilliseconds % 1500 / 1500.0; a.P.See = s; }); Is(drawn >= 9 && drawn <= 14, "the ring: about four times a second: " + drawn);
            a.P.See = Some(Step.None); Pump(1500); Same(count(null), 0, "nothing while it only looks for a brew"); a.Close();
        }
    }

    // ---- The small window

    /// <summary>The names of what can be pressed now, in the order of Tab.</summary>
    static string Shown(Hidden a) { return string.Join(" ", a.Controls.Cast<Control>().Where(c => c.Visible && !(c is Info)).OrderBy(c => c.TabIndex).Select(c => (c.AccessibleName ?? c.Text).Split(',')[0])); }
    static string Bar(Hidden a) { return a.Big + " | " + a.Line; }

    /// <summary>The page on GitHub and the name of the maker. Nothing real is opened or copied here.</summary>
    static void About()
    {
        using (Hidden a = OpenWatch())
        {
            a.After(1); Is(!a.web.Visible && !a.maker.Visible, "not on the other pages"); a.Gear(true); Is(a.web.Visible && a.maker.Visible, "on the page of the settings"); Same(a.Opened + a.Copied, "", "nothing opens by itself");
            Same(a.web.Shown + ", " + a.maker.Shown, "GitHub, loaf", "at rest"); Is(a.web.Mark == Glyph.GitHub && a.maker.Mark == Glyph.Discord, "each with its sign"); Over(a.web, true); Same(a.web.Shown, "GitHub", "the same under the mouse"); Over(a.web, false);
            a.web.PerformClick(); Same(a.Opened, "https://github.com/1alipede/Dao-Protector", "the page"); Same(a.Note, "", "nothing to say");
            Is(a.Tip(a.maker).Contains("Copies the username alipede"), "says before what it copies"); Over(a.maker, true); Same(a.maker.Shown, "Add me on Discord", "under the mouse"); a.maker.PerformClick(); Same(a.Copied, "alipede", "exactly the username"); Same(a.maker.Shown, "Copied", "says it in the button");
            a.After(1); Same(a.maker.Shown, "Copied", "for a moment"); a.After(2); Same(a.maker.Shown, "Add me on Discord", "then as before, while the mouse is there"); Over(a.maker, false); Same(a.maker.Shown, "loaf", "and at rest again");
            Over(a.maker, true); a.maker.PerformClick(); Over(a.maker, false); Same(a.maker.Shown, "Copied", "also when the mouse leaves at once"); a.After(3); Same(a.maker.Shown, "loaf", "and not for ever");
            a.Browse = url => { throw new System.ComponentModel.Win32Exception(1155); }; a.web.PerformClick(); Same(a.Note, "The browser could not be opened. The page is github.com/1alipede/Dao-Protector", "without a browser"); a.After(9); Same(a.Note, "", "for some seconds");
            a.ToClipboard = text => { throw new ExternalException(); }; a.maker.PerformClick(); Same(a.maker.Shown, "Try Again", "another program holds the clipboard"); a.After(3); Same(a.maker.Shown, "loaf", "again");
            Is(a.web.AccessibleName.Contains("GitHub") && a.maker.AccessibleName.Contains("Discord") && a.maker.AccessibleName.Contains("loaf") && a.maker.AccessibleName.Contains("alipede"), "for a screen reader: " + a.web.AccessibleName + ", " + a.maker.AccessibleName); Same(App.Release, "Version 1.4.1", "the version");
            foreach (Control c in new Control[] { a.web, a.maker }) Is(c.TabStop && c.Bottom < a.Height - 60, "in the window, and Tab finds it");
            Is(a.web.Top == a.maker.Top && a.web.Right < a.maker.Left, "next to each other"); foreach (string text in new[] { "loaf", "Add me on Discord", "Copied", "Try Again" }) Is(a.maker.Room(text) >= 0, "there is room for " + text + ": " + a.maker.Room(text)); a.Close();
        }
    }
    /// <summary>Capital letters stand exactly in the middle of their box, next to a sign too.</summary>
    static void Middles()
    {
        foreach (bool bold in new[] { true, false }) foreach (float size in new[] { 10.5f, 12, 13, 13.5f, 14, 15, 21, 28, 30 })
            using (Bitmap b = new Bitmap(80, 80)) { using (Graphics g = Graphics.FromImage(b)) using (Font f = Ink.Font(size, bold)) { Ink.Smooth(g); g.Clear(Ink.Back); Ink.Spaced(g, "HE", f, Ink.Text, 10, Ink.Middle(f, 40), 0, 0); } float off = Inked(b, 0, 80) - 40; Is(Math.Abs(off) <= (theme0 == 1 ? 1.1f : Math.Max(.8f, size * .04f)), "letters of " + size + " in the middle: off by " + off); }
        foreach (float k in new[] { 1f, 1.5f, 2f }) using (Hidden a = OpenWatch(k))
        {
            a.Gear(true);
            foreach (Control c in new Control[] { a.web, a.chips[0], a.chips[3], a.record }) using (Bitmap b = new Bitmap(c.Width, c.Height))
            {
                c.DrawToBitmap(b, new Rectangle(0, 0, c.Width, c.Height)); float off = (Inked(b, (int)(c == a.record ? c.Width - (Ink.Look.Knob + 26) * k : c == a.web ? 37 * k : 12 * k), (int)(c == a.record ? c.Width - (Ink.Look.Knob + 7) * k : 100 * k)) - c.Height / 2f) / k; if (c == a.record) off -= 1.3f; /* small letters sit lower */ Is(Math.Abs(off) <= (theme0 == 3 ? 1.3f : .8f), c.AccessibleName + " in the middle at " + k + ": off by " + off);
            }
            Same(a.web.Width + " " + a.web.Height + " " + a.web.Left, a.maker.Width + " " + a.maker.Height + " " + (int)Math.Round(22 * k), "both buttons are the same"); Same(a.maker.Left + " " + a.maker.Right + " " + a.maker.Height, a.chips[0].Left + " " + a.chips[0].Right + " " + a.chips[0].Height, "under the boxes above"); a.Close();
        }
    }
    /// <summary>The middle of what is bright between these columns, without the edge of the box.</summary>
    static float Inked(Bitmap b, int from, int to)
    {
        int edge = b.Height / 7, top = -1, end = 0; for (int y = edge; y < b.Height - edge; y++) for (int x = from; x < Math.Min(to, b.Width); x++) if (b.GetPixel(x, y).G > 110) { if (top < 0) top = y; end = y; }
        return (top + end + 1) / 2f;
    }

    /// <summary>As if the mouse came or left.</summary>
    static void Over(Control c, bool on) { typeof(Control).GetMethod(on ? "OnMouseEnter" : "OnMouseLeave", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(c, new object[] { EventArgs.Empty }); }

    static void SmallShape()
    {
        using (Hidden a = OpenWatch())
        {
            Is(!a.Mini && !new Settings(file).Small, "large at first, and with an old file"); Size large = a.Size; a.Location = new Point(a.Desk.X + 1500, a.Desk.Y + 700); int right = a.Right, top = a.Top;
            Is(a.shape.Visible && a.shape.Left < a.Width - 80 && a.shape.Right <= a.Width - 80, "left of Minimize"); Same(a.shape.AccessibleName, "Small Window", "its name"); Is(a.Tip(a.shape).Contains("Shrinks the window to a small bar"), "its explanation: " + a.Tip(a.shape));
            a.shape.PerformClick(); Is(a.Mini && a.Height == 56 && a.Width >= 310 && a.Width <= 344, "a small bar: " + a.Size); Same(a.Right + " " + a.Top, right + " " + top, "the top right corner stays"); Is(new Settings(file).Small, "saved at once"); Is(!a.TopMost && !new Settings(file).OnTop, "not put on top by itself");
            Same(Shown(a), "Cultivation Start Large Window Close", "what is in it"); Is(a.Tip(a.shape).Contains("large again"), "the same button leads back: " + a.Tip(a.shape));
            a.shape.PerformClick(); Is(!a.Mini && a.Size == large, "large again: " + a.Size); Same(a.Right + " " + a.Top, right + " " + top, "the corner stays again"); Is(!new Settings(file).Small && a.start.Visible && a.seconds.Visible && a.modes[2].Visible && a.gear.Visible && !a.wheel.Visible, "all is back"); a.Close();
        }
        File.WriteAllText(file, "small on\r\ntop on\r\nmode macro"); using (Hidden a = Open(1, file, new Echo().With("Farm Loop"))) { Is(a.Mini && a.TopMost && a.Height == 56, "opens as it was closed"); Same(Shown(a), "Macro Record Start Large Window Close", "with the two buttons of the macros"); a.Shrink(false); Is(a.TopMost && a.Height == App.High, "on top stays as chosen"); a.Close(); }
        // Every mode and what runs in it goes on, in both directions.
        using (Hidden a = OpenWatch()) { a.M.With("Farm Loop"); a.start.PerformClick(); a.Go(App.Mimic); a.start.PerformClick(); a.M.See = Turn(3, 10, 9000); a.After(1); int clicks = a.M.Asked.Count; a.Shrink(true); a.After(1); a.Shrink(false); a.After(1); a.Shrink(true); Is(a.G.On && a.G.Starts == 1 && a.M.See.Mode == MacroMode.Playing && a.M.Asked.Count == clicks, "nothing stops and nothing starts"); Same(a.G.Disposed + a.M.Disposed + a.P.Disposed, 0, "the same engines"); a.Close(); }
        // What is open is closed first.
        using (Hidden a = OpenWatch()) { a.Gear(true); a.Shrink(true); Is(!a.Setup && a.Mini, "the settings close"); a.Shrink(false); Is(!a.Setup && a.seconds.Visible, "and stay closed"); Chip(a, 0); a.Shrink(true); Is(!a.chips[0].Waiting && !a.Setup, "no key is asked for any more"); Hit(a, Keys.F6); Is(a.P.On && a.Mini, "F6 is a hotkey again"); a.Gear(true); Is(a.Setup && !a.Mini, "the settings need the large window"); a.Close(); }
        using (Hidden a = OpenMacro("Farm Loop", "Herb Run")) { a.Turn(App.Shelf); a.rename.PerformClick(); a.title.Text = "Sect Run"; a.Shrink(true); Is(!a.title.Visible && a.M.Kept.Any(m => m.Name == "Sect Run"), "a new name counts"); a.Shrink(false); a.remove.PerformClick(); a.Shrink(true); a.After(1); Is(!a.Note.Contains("Recycle"), "Delete asks no more: " + a.Note); a.Close(); }
        // A file that cannot be written: it shrinks anyway.
        Write("top off"); File.SetAttributes(file, FileAttributes.ReadOnly); using (Hidden a = Open(1, file)) { a.Shrink(true); Is(a.Mini && a.Note.StartsWith("Could not save"), "a read-only file: shrinks and says it: " + a.Note); a.Close(); } File.SetAttributes(file, FileAttributes.Normal);
    }

    static void SmallWords()
    {
        using (Hidden a = OpenWatch())
        {
            a.Shrink(true); Same(Bar(a), "IDLE | Not watching", "cultivation, off"); a.start.PerformClick(); Same(Bar(a), "LINKING | Finding the game", "at first"); Look(a, Gain(a)); Same(a.Line, "Qi, now", "of what, and when"); Is(a.Big.StartsWith("+") && !a.LineBad, "how much: " + a.Big);
            a.G.See = new State { Kind = "Physique", Gain = "+229.9Sx Physique", LastGain = a.Today().AddSeconds(-12), Text = "No gain seen for 12 seconds." }; a.Tick(); Same(Bar(a), "+229.9Sx | Physique, 12 s ago", "without a gain");
            Look(a, new State { Alerted = true, Alerts = 1, Kind = "Qi", Gain = "+1 Qi", LastGain = a.Today().AddSeconds(-84), Text = "Not cultivating. Alert sent." }); Same(Bar(a), "STOPPED | Not cultivating. Alert sent.", "the alert"); Is(a.LineBad && a.Tip(a).Contains("Not cultivating. Alert sent."), "as a warning, and all of it as a tooltip: " + a.Tip(a)); Same(a.BigColor.ToArgb(), Ink.Bad.ToArgb(), "in red");
            Same(a.Other, Light.Off, "nothing else is to see"); a.Go(App.Mimic); Same(a.Other, Light.Look, "the alert is seen in the other modes too"); Is(a.Tip(a.wheel).Contains("Cultivation needs a look"), "and named: " + a.Tip(a.wheel)); a.Shrink(false); Same(a.Tip(a), "", "the large window has no tooltip"); a.Close();
        }
        using (Hidden a = OpenMacro("Farm Loop"))
        {
            a.Shrink(true); Same(Bar(a), "IDLE | Farm Loop, 24.0 s", "what Start would play, and how long"); a.start.PerformClick(); Same(Bar(a), "WAITING | Click on Roblox", "waits"); Is(a.LineBad && a.Tip(a).Contains("Now click on Roblox"), "the whole sentence");
            a.M.See = Turn(3, 10, 12000); a.rounds.Number = 10; a.After(1); Same(Bar(a), "3 / 10 | Farm Loop, 3:00 left", "a round"); a.M.See = Turn(38, 0, 6000); a.rounds.Number = 101; a.After(1); Same(Bar(a), "38 | Farm Loop, no end", "without an end"); a.start.PerformClick(); Same(a.Line, "Farm Loop, no end", "stopped by hand");
            a.rec.PerformClick(); a.M.See = Tape(24300, 57); a.After(1); Same(Bar(a), "0:24 | Recording", "a recording"); a.rec.PerformClick(); Same(a.Line, "Saved as Macro 1.", "its name"); a.rec.PerformClick(); a.M.End("Roblox was closed."); a.After(1); Same(Bar(a), "STOPPED | Roblox was closed.", "by itself"); Is(a.LineBad, "as a warning");
            a.M.See = new MacroStatus(); Hit(a, Keys.F6); Hit(a, a.keys[3]); Is(a.LineBad && a.Line.StartsWith("Alchemy is running."), "refused: says why: " + a.Line); a.Close();
        }
        using (Hidden a = OpenMacro()) { a.Shrink(true); Same(Bar(a), "IDLE | No macros yet", "without macros"); a.start.PerformClick(); Is(a.Line.StartsWith("Record a macro first"), "and Start says so: " + a.Line); a.Close(); }
        using (Hidden a = Open())
        {
            a.Shrink(true); Same(Bar(a), "IDLE | Minigame Only", "alchemy, off"); a.start.PerformClick(); Same(Bar(a), "WAITING | Click on Roblox", "waits"); a.P.See = Some(Step.None); a.After(3); a.After(2); Same(Bar(a), "WATCHING | For a brew", "watches"); Status s = Some(Step.Ring); s.Closing = .5; a.P.See = s; a.After(.1); a.After(2); Same(Bar(a), "RING | Closing in", "a ring");
            s = Some(Step.Ring); s.Perfect = 42; a.P.See = s; a.After(.1); Same(a.Big, "PERFECT", "the grade"); Same(a.BigColor.ToArgb(), Ink.Gold.ToArgb(), "in its color"); a.After(2); Fire(a, .9); a.After(2); Same(Bar(a), "FIRE | Out of the jade", "the fire"); Is(a.LineBad, "too hot"); Fire(a, .45); a.After(2); Same(Bar(a) + a.LineBad, "FIRE | In the jadeFalse", "good");
            s = Some(Step.Continue); s.Pills = new[] { P(910) }; a.P.See = s; a.After(.1); a.After(1.5); Same(Bar(a), "x9.10 | Refined Lightning Pill", "a pill"); a.P.StopItself("The herbs ran out."); a.After(1); Same(Bar(a), "STOPPED | The herbs ran out.", "by itself"); a.repeat.Checked = true; Hit(a, Keys.F6); Hit(a, Keys.F6); Same(Bar(a), "IDLE | Repeat", "what Start does"); a.Close();
        }
    }

    static void SmallKeys()
    {
        using (Hidden a = OpenMacro("Farm Loop"))
        {
            a.Shrink(true); Same(a.start.Sign + " " + a.rec.Sign, "Play Dot", "the signs"); Same(a.Tip(a.start) + " | " + a.Tip(a.rec), "Start, F9 | Record, F8", "what they do, and their keys"); Same(a.start.AccessibleName, "Start, F9", "for a screen reader too");
            a.start.PerformClick(); Same(a.start.Sign + " " + a.rec.Sign + " " + a.rec.Enabled, "Stop Dot False", "while it plays"); Same(a.Tip(a.start), "Stop, F9", "it stops"); a.start.PerformClick(); a.rec.PerformClick(); Same(a.start.Sign + " " + a.rec.Sign + " " + a.start.Enabled, "Play Stop False", "while it records"); Same(a.Tip(a.rec), "Stop Recording, F8", "it stops too"); a.rec.PerformClick();
            // The hotkeys show what they belong to, as always.
            Hit(a, Keys.F6); Is(a.Mini && a.mode == App.Refine && a.P.On, "F6 turns alchemy on, in the small window"); Same(Shown(a), "Alchemy Stop Large Window Close", "only one button for alchemy"); Hit(a, Keys.F6); Hit(a, Keys.F7); Is(a.P.LookOnly && a.Big != "IDLE", "F7 looks: " + Bar(a)); Hit(a, Keys.F7); Hit(a, a.keys[2]); Is(a.mode == App.Mimic && a.M.See.Mode == MacroMode.Recording, "Record"); Hit(a, a.keys[2]);
            Same(a.Tip(a.wheel).Split('\n').Last(), "Click for Boss.", "where the ring leads"); a.wheel.PerformClick(); Is(a.mode == App.Fight, "the boss"); Same(a.Tip(a.wheel).Split('\n').Last(), "Click for Cultivation.", "and around"); a.wheel.PerformClick(); Is(a.mode == App.Cultivate && a.wheel.AccessibleName.StartsWith("Cultivation"), "the next tab: " + a.wheel.AccessibleName); a.wheel.PerformClick(); a.wheel.PerformClick(); Is(a.mode == App.Mimic && a.Mini, "and on"); Same(new Settings(file).Mode, App.Mimic, "it is kept");
            // Keys inside of the bar.
            Is(a.Command(Keys.Escape) && !a.Mini && !a.IsDisposed, "Escape makes it large and closes nothing"); Is(!a.Command(Keys.Escape) && !a.IsDisposed, "and once more does nothing"); a.shape.PerformClick();
            Is(a.ActiveControl == a.shape, "the keyboard stays on the button"); Same(string.Join(" ", Steps(a, a.wheel, 5)), "Macro Record Start Large Window Close", "the way of Tab");
            foreach (Control c in new Control[] { a.wheel, a.rec, a.start, a.shape }) Is(c.TabStop && c.CanSelect, "Tab reaches " + c.AccessibleName);
            a.Shrink(false); Is(a.Tip(a.start).Contains("Plays the macro") && a.start.Sign == Sign.None && a.rec.Sign == Sign.None, "the large buttons have their words again: " + a.Tip(a.start)); a.Close();
        }
        using (Hidden a = OpenMacro()) { a.Shrink(true); a.OnWheel(120); a.OnWheel(-120); Is(a.Mini, "the mouse wheel does nothing"); a.Close(); }
    }
    static IEnumerable<string> Steps(Hidden a, Control c, int most) { while (c != null && most-- > 0) { yield return c.AccessibleName.Split(',')[0]; do c = a.GetNextControl(c, true); while (c != null && !(c.Visible && c.CanSelect)); } }

    static void SmallPlace()
    {
        using (Hidden a = OpenWatch())
        {
            Rectangle d = a.Desk; a.Shrink(true); a.Location = new Point(d.Left + 40, d.Bottom - 60); Point low = a.Location; a.Shrink(false); Is(d.Contains(a.Bounds), "large at the edge: all of it can be seen: " + a.Bounds + " in " + d); a.Shrink(true); Same(a.Location, low, "the bar goes back to where it was"); a.Shrink(false); a.Left += 700; int right = a.Right, top = a.Top; a.Shrink(true); Same(a.Right + " " + a.Top, right + " " + top, "unless the window was moved meanwhile"); a.Close();
        }
        foreach (Point corner in new[] { new Point(0, 0), new Point(1, 0), new Point(0, 1), new Point(1, 1) }) using (Hidden a = OpenWatch()) { Rectangle d = a.Desk; a.Shrink(true); a.Location = new Point(corner.X == 0 ? d.Left - 100 : d.Right - 100, corner.Y == 0 ? d.Top - 20 : d.Bottom - 20); a.Shrink(false); Is(d.Contains(a.Bounds), "from the corner " + corner); a.Shrink(true); Is(d.Contains(a.Bounds), "and back"); a.Close(); }
        // A screen that is too low for the large window: the top can be reached.
        using (Hidden a = OpenWatch()) { a.Shrink(true); a.Desk = new Rectangle(a.Left - 500, a.Top - 100, 1366, 500); a.Shrink(false); Same(a.Top, a.Desk.Top, "on a low screen the title bar is seen"); a.Close(); }
        // Another scale, while it is small. Then everything is as sharp as if it had been opened there.
        foreach (int dpi in new[] { 144, 192 }) using (Hidden a = OpenWatch())
        {
            a.Shrink(true); IntPtr r = Marshal.AllocHGlobal(16); foreach (int n in new[] { 0, 1, 2, 3 }) Marshal.WriteInt32(r, 4 * n, n % 2 == 0 ? a.Left : a.Top); SendMessage(a.Handle, 0x2E0, (IntPtr)(dpi | dpi << 16), r); Marshal.FreeHGlobal(r);
            using (Hidden b = OpenWatch(dpi / 96f, "small on")) { Same(a.Size, b.Size, "the size at " + dpi); a.Go(App.Refine); b.Go(App.Refine); a.Go(App.Cultivate); b.Go(App.Cultivate); a.ActiveControl = a.start; if (Print(a) != Print(b)) foreach (Hidden h in new[] { a, b }) using (Bitmap z = new Bitmap(h.Width, h.Height)) { h.DrawToBitmap(z, new Rectangle(0, 0, z.Width, z.Height)); z.Save("test/pictures/same-" + dpi + (h == a ? "a" : "b") + ".png"); } Same(Print(a), Print(b), "the same picture"); b.Close(); } a.Close();
        }
    }

    /// <summary>The short fade when the shape changes.</summary>
    static void SmallFade()
    {
        double now = 0; Func<double> real = Glide.Clock; Glide.Clock = () => now; Action<double> go = t => { now += t; Glide.Next(); };
        try
        {
            using (Hidden a = OpenWatch())
            {
                a.Smooth = true; a.start.PerformClick(); Look(a, Gain(a)); Size large = a.Size; Point corner = new Point(a.Right, a.Top); while (Glide.Count > 0) go(.1);
                a.shape.PerformClick(); Is(a.Mini && a.veil != null && a.veil.At.Size == large && a.veil.Alpha == 255, "the picture of the large window lies over the bar at first"); Same(a.Seams.Last(), 0, "and the bar cannot be seen yet");
                List<int> high = new List<int>(); bool right = true; for (int n = 0; n < 17; n++) { go(.02); if (a.veil == null) break; high.Add(a.veil.At.Height); right &= a.veil.At.Right == corner.X && a.veil.At.Top == corner.Y; }
                Is(right, "the corner stays where it is"); Is(high.Count == 17 && high.Zip(high.Skip(1), (x, y) => x >= y).All(x => x), "it only gets smaller: " + string.Join(" ", high)); Is(high.Distinct().Count() > 8, "in many steps"); Same(high.Last(), a.Height, "down to the bar");
                Is(a.veil != null && a.Seams.Last() == 255, "the bar is there before the picture goes"); go(.05); Is(a.veil == null && Glide.Count == 0, "then the picture is gone, and nothing goes on"); Is(a.G.On && a.G.Starts == 1, "what runs goes on");
                // The other way in the middle.
                a.Shrink(false); go(.06); Rectangle half = a.veil.At; Is(half.Height > 60 && half.Height < large.Height, "half way: " + half); a.Seams.Clear(); a.Shrink(true); Is(a.Mini && a.veil.At == half, "it turns around where it is"); Is(a.Seams.All(x => x == 0), "and the window behind the picture does not flash"); for (int n = 0; n < 30; n++) go(.02); Is(a.Mini && a.veil == null && a.Seams.Last() == 255, "changed his mind");
                a.Shrink(false); go(.03); Hit(a, Keys.F6); Is(a.P.On, "a hotkey works meanwhile"); Hit(a, Keys.F6); a.Shrink(true); a.Gear(true); Is(a.Setup && !a.Mini && a.Seams.Last() == 255, "the settings bring the large window back at once"); a.Gear(false); while (Glide.Count > 0) go(.1);
                a.Seams.Clear(); a.calm.Checked = true; a.Shrink(true); Is(a.Mini && a.Seams.Count == 0 && a.veil == null && Glide.Count == 0, "Performance Mode: at once, without a transition"); a.calm.Checked = false; a.Shrink(false); go(.03); a.Close(); go(.02); Is(a.veil == null && Glide.Count == 0, "closing in the middle"); Same(errors, 0, "no error");
            }
        }
        finally { Glide.Clock = real; }
    }

    /// <summary>Tabs, pages, the settings, switches and buttons change softly, and in Performance Mode at once.</summary>
    static void Transitions()
    {
        double now = 0; Func<double> real = Glide.Clock; Glide.Clock = () => now; Action<double> go = t => { now += t; Glide.Next(); }; Action rest = () => { for (int n = 0; n < 20; n++) go(.1); };
        try
        {
            using (Hidden a = OpenWatch())
            {
                Action<string, Action> soft = (name, change) =>
                {
                    rest(); Is(a.veil == null && Glide.Count == 0, name + ": quiet before"); change(); Is(a.veil != null && a.veil.Alpha == 255 && a.veil.At == a.Bounds, name + ": the old look lies over the new one");
                    List<int> seen = new List<int>(); while (a.veil != null && seen.Count < 50) { seen.Add(a.veil.Alpha); go(.02); }
                    Is(seen.Count >= 8 && seen.Count <= 14 && seen.Zip(seen.Skip(1), (x, y) => x >= y).All(x => x), name + ": it fades evenly: " + string.Join(" ", seen)); Is(Glide.Count == 0, name + ": then nothing goes on");
                };
                a.Smooth = true;
                soft("tab", () => a.modes[App.Refine].PerformClick()); Same(a.mode, App.Refine, "the tab"); soft("page", () => a.Turn(App.Discord)); soft("settings", () => a.gear.PerformClick()); Is(a.Setup, "the settings"); soft("back", () => a.back.PerformClick()); soft("macro", () => a.Go(App.Mimic));
                a.Go(App.Mimic); Is(a.veil == null, "the same tab again changes nothing");
                a.Go(App.Refine); go(.05); int left = a.veil.Alpha; a.Go(App.Cultivate); Is(left < 255 && a.veil.Alpha == 255 && a.mode == App.Cultivate, "one after the other"); Point was = a.Location; a.Location = new Point(was.X + 30, was.Y + 10); go(.02); Is(a.veil.At.Location == a.Location, "it moves with the window"); a.Location = was; rest();
                // Something fails in the middle: the picture still goes away.
                try { a.Blend(() => { throw new InvalidOperationException(); }); } catch (InvalidOperationException) { } rest(); Is(a.veil == null && Glide.Count == 0, "a failure does not leave the picture there");
                // The knob slides, and its colors with it.
                a.Gear(true); rest(); bool on = a.record.Checked; double from = on ? 1 : 0; a.record.Checked = !on; Same(a.record.At, from, "the knob begins where it was"); go(.05); Is(a.record.At > 0 && a.record.At < 1, "it slides: " + a.record.At); rest(); Same(a.record.At, 1 - from, "and gets there"); a.record.Checked = on; rest(); a.Gear(false); rest();
                // A button under the mouse.
                Bitmap dark = Shot(a.start); Mouse(a.start, "OnMouseEnter"); Is(Glide.Count == 1, "a button glows softly"); Bitmap first = Shot(a.start); go(.06); Bitmap half = Shot(a.start); rest(); Bitmap lit = Shot(a.start);
                Is(Far(dark, first) <= 2, "it begins with the old look: " + Far(dark, first)); Is(Far(dark, half) > 2 && Far(half, lit) > 2 && Far(half, lit) < Far(dark, lit), "half way it is between: " + Far(dark, half) + " " + Far(half, lit) + " " + Far(dark, lit)); Same(Glide.Count, 0, "then it rests"); Mouse(a.start, "OnMouseLeave"); rest(); Is(Far(dark, Shot(a.start)) == 0, "and is as before");
                // Performance Mode.
                a.calm.Checked = true; rest(); a.Go(App.Refine); a.Turn(App.Discord); a.Gear(true); a.record.Checked = !on; Mouse(a.back, "OnMouseEnter"); Is(a.veil == null && Glide.Count == 0 && a.record.At == 1 - from, "Performance Mode: everything at once"); a.record.Checked = on; a.Gear(false);
                a.calm.Checked = false; a.Go(App.Cultivate); Is(a.veil != null, "and it glides again after it"); go(.05); a.calm.Checked = true; Is(a.veil == null, "turning it on ends what glides"); a.calm.Checked = false; rest(); a.Close(); Same(errors, 0, "no error");
            }
        }
        finally { Glide.Clock = real; }
    }
    static Bitmap Shot(Control c) { Bitmap b = new Bitmap(c.Width, c.Height); c.DrawToBitmap(b, new Rectangle(Point.Empty, c.Size)); return b; }
    static void Mouse(Control c, string what) { typeof(Control).GetMethod(what, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(c, new object[] { EventArgs.Empty }); }
    /// <summary>The largest difference of one color of one pixel.</summary>
    static int Far(Bitmap a, Bitmap b) { int far = 0; for (int y = 0; y < a.Height; y++) for (int x = 0; x < a.Width; x++) { Color c = a.GetPixel(x, y), d = b.GetPixel(x, y); far = Math.Max(far, Math.Max(Math.Abs(c.R - d.R), Math.Max(Math.Abs(c.G - d.G), Math.Abs(c.B - d.B)))); } return far; }

    [DllImport("user32.dll")] static extern bool WaitMessage();

    /// <summary>The same step by step in front of a dark wall, for an even film of all transitions: test\WindowTest.exe show <folder>. 25 pictures a second, and nothing else of the screen is in them.</summary>
    static void Showreel(string folder)
    {
        Directory.CreateDirectory(folder); double now = 0; Func<double> real = Glide.Clock; Glide.Clock = () => now; Rectangle d = Screen.PrimaryScreen.WorkingArea; const int Edge = 20, Fast = 25; int count = 0;
        using (Form wall = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, ShowInTaskbar = false, BackColor = Color.FromArgb(24, 25, 28), Bounds = new Rectangle(d.Right - 440 - 2 * Edge, d.Bottom - App.High - 2 * Edge, 440 + 2 * Edge, App.High + 2 * Edge) })
        using (Hidden a = OpenWatch())
        {
            a.Desk = d; a.Location = new Point(wall.Left + Edge, wall.Top + Edge); SetWindowPos(a.Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x13); SetWindowPos(wall.Handle, a.Handle, 0, 0, 0, 0, 0x53); a.Smooth = a.Real = true; a.start.PerformClick(); Pump(300);
            int n = 0;
            Action<double> film = seconds =>
            {
                for (double end = now + seconds - .001; now < end;)
                {
                    now += 1.0 / Fast; a.Time = 100 + now; if (n++ % 25 == 0) Look(a, Gain(a)); Glide.Next(); a.Tick(); Application.DoEvents(); DwmFlush(); DwmFlush();
                    using (Bitmap b = new Bitmap(wall.Width, wall.Height)) { using (Graphics g = Graphics.FromImage(b)) g.CopyFromScreen(wall.Location, Point.Empty, wall.Size); b.Save(Path.Combine(folder, count++.ToString("000") + ".png"), ImageFormat.Png); }
                }
            };
            film(1); a.Go(App.Refine); film(1); a.Turn(App.Discord); film(.9); a.Turn(App.Play); film(.6); a.Go(App.Mimic); film(1); a.Gear(true); film(.8); a.record.Checked = !a.record.Checked; film(.7); a.record.Checked = !a.record.Checked; film(.6); a.Gear(false); film(.7); a.Go(App.Cultivate); film(.9); a.Shrink(true); film(1.4); a.Shrink(false); film(1);
            a.Close();
        }
        Glide.Clock = real; Console.WriteLine(count + " pictures");
    }
    [DllImport("dwmapi.dll")] static extern int DwmFlush();

    /// <summary>Films the real transitions from the screen, so that a flicker can be seen, and says how even they are: test\WindowTest.exe fade <folder>. It shows the window for a moment in the corner of the screen.</summary>
    static void FadeFilm(string folder)
    {
        Directory.CreateDirectory(folder); Stopwatch w = Stopwatch.StartNew(); List<Bitmap> all = new List<Bitmap>(); List<string> at = new List<string>();
        using (Hidden a = OpenWatch())
        {
            Rectangle d = Screen.PrimaryScreen.WorkingArea; a.Desk = d; a.Time = 0; a.Seconds = () => w.Elapsed.TotalSeconds; a.start.PerformClick(); Look(a, Gain(a)); a.Location = new Point(d.Right - a.Width, d.Bottom - a.Height); SetWindowPos(a.Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x13); a.Smooth = a.Real = true; Pump(400);
            KeyValuePair<string, Action>[] acts = { new KeyValuePair<string, Action>("tab", () => a.Go(App.Refine)), new KeyValuePair<string, Action>("page", () => a.Turn(App.Discord)), new KeyValuePair<string, Action>("settings", () => a.Gear(true)), new KeyValuePair<string, Action>("switch", () => a.record.Checked = !a.record.Checked), new KeyValuePair<string, Action>("back", () => a.Gear(false)), new KeyValuePair<string, Action>("small", () => a.Shrink(true)), new KeyValuePair<string, Action>("large", () => a.Shrink(false)) };
            foreach (bool film in new[] { false, true })
                foreach (KeyValuePair<string, Action> act in acts)
                {
                    Rectangle r = new Rectangle(d.Right - 440, d.Bottom - App.High, 440, App.High); double from = w.Elapsed.TotalMilliseconds, last = 0; List<double> gaps = new List<double>(); Glide.Run(() => { double t = w.Elapsed.TotalMilliseconds - from; if (last > 0) gaps.Add(t - last); last = t; return t < 260; });
                    TimeSpan busy = Process.GetCurrentProcess().TotalProcessorTime; act.Value(); double first = w.Elapsed.TotalMilliseconds - from;
                    if (!film) { using (System.Windows.Forms.Timer end = new System.Windows.Forms.Timer { Interval = 100, Enabled = true }) while (w.Elapsed.TotalMilliseconds < from + 400) { WaitMessage(); Application.DoEvents(); } Console.WriteLine(act.Key + ": begins after " + first.ToString("0") + " ms, " + gaps.Count + " steps, the longest wait " + gaps.Max().ToString("0") + " ms, work " + (Process.GetCurrentProcess().TotalProcessorTime - busy).TotalMilliseconds.ToString("0") + " ms"); continue; }
                    while (w.Elapsed.TotalMilliseconds < from + 330) { Application.DoEvents(); Bitmap b = new Bitmap(r.Width / 2, r.Height / 2); using (Bitmap one = new Bitmap(r.Width, r.Height)) using (Graphics g = Graphics.FromImage(one)) using (Graphics h = Graphics.FromImage(b)) { at.Add(act.Key + " " + (w.Elapsed.TotalMilliseconds - from).ToString("000")); g.CopyFromScreen(r.Location, Point.Empty, r.Size); h.DrawImage(one, 0, 0, b.Width, b.Height); } all.Add(b); }
                    Pump(150);
                }
            a.Close();
        }
        for (int n = 0; n < all.Count; n++) all[n].Save(Path.Combine(folder, n.ToString("000") + " " + at[n] + ".png"), ImageFormat.Png); Console.WriteLine(all.Count + " pictures, focus " + focus);
    }

    /// <summary>The small window draws less than the large one, and nothing at all while nothing happens.</summary>
    static void SmallCost()
    {
        foreach (bool still in new[] { false, true }) States((name, moves, show) =>
        {
            int[] looks = new int[2]; for (int n = 0; n < 2; n++)
            {
                File.WriteAllText(file, still ? "performance on" : ""); using (Hidden a = Open(1, file, new Echo().With("Farm Loop")))
                {
                    a.InFront = true; a.Time = 1000; a.Tick(); if (n == 1) a.Shrink(true); show(a); a.After(2);           // a grade shows a while
                    if (n == 1) { string one = Print(a); int other = 0; foreach (double step in new[] { .13, .21, .17, .29 }) { a.After(step); if (Print(a) != one) other++; } if (still) Same(other, 0, "small, one still picture: " + name); else Same(other > 0, moves, "small, it moves only when something runs: " + name); }
                    double until = a.Time + 10; while (a.Time < until) { a.After(a.Pace / 1000.0); looks[n]++; } a.Close();
                }
            }
            Is(looks[1] <= looks[0], name + (still ? ", Performance Mode" : "") + ": looks no more often than the large one: " + looks[1] + " and " + looks[0]); if (!still && moves) Is(looks[1] < looks[0] * .7, name + ": fewer pictures: " + looks[1] + " and " + looks[0]);
        });
    }

    static void MacroSettings()
    {
        // The file of version 1.0.0.
        using (Hidden a = OpenWatch(1, "mode alchemy\r\nalert after 45\r\nafk on\r\nclick every 7\r\nrepeat on\r\nstart key F5\r\ncheck key F7, Control\r\ntop off\r\nalerts off\r\ncards off\r\nlog off\r\ndiscord id 123456789012345678"))
        {
            Is(a.mode == App.Refine && a.seconds.Number == 45 && a.afk.Checked && a.minutes.Number == 7 && a.repeat.Checked && !a.alerts.Checked && !a.cards.Checked && !a.record.Checked && a.ping.Text == "123456789012345678", "an old file loads unchanged"); Same(a.Keys4(), "F5 Ctrl+F7 F8 F9", "with its keys"); Same(a.rounds.Number + " " + a.speed.Number, "1 100", "once, at normal speed");
            a.Go(App.Mimic); a.M.With("Farm Loop", "Herb Run"); a.Tick(); a.picker.Go(1); a.rounds.Number = 101; Key(a.speed, Keys.Right); Key(a.rounds, Keys.Right); a.Close();
        }
        Settings s = new Settings(file); Same(s.Mode + " " + s.Macro + " " + s.Rounds + " " + s.Speed, App.Mimic + " Herb Run 0 125", "the choice is saved"); Is(s.Seconds == 45 && s.Repeat && s.Hot[0] == Keys.F5, "next to the old ones");
        using (Hidden a = Open(1, file, new Echo().With("Farm Loop", "Herb Run"))) { Same(a.mode + " " + a.picker.Text + " " + a.rounds.Number + " " + a.speed.Number, App.Mimic + " Herb Run 101 125", "and comes back"); a.Close(); }
        using (Hidden a = Open(1, file, new Echo().With("Farm Loop"))) { Same(a.picker.Text, "Farm Loop", "a macro that is gone: another one"); a.Close(); }
        foreach (string line in new[] { "macro rounds 9999\r\nmacro speed 9999|100 300", "macro rounds -3\r\nmacro speed 1|0 50", "macro rounds x\r\nmacro speed|1 100" }) { File.WriteAllText(file, line.Split('|')[0]); s = new Settings(file); Same(s.Rounds + " " + s.Speed, line.Split('|')[1], "strange numbers: " + line.Replace("\r\n", ", ")); }
        File.WriteAllText(file, ""); using (Hidden a = Open(1, file)) { Same(a.mode, App.Cultivate, "the first start still shows cultivation"); a.Close(); }
    }

    static void Shelf()
    {
        using (Hidden a = OpenMacro("Alpha", "Beta", "Gamma", "Delta", "Epsilon", "Zeta", "Eta"))
        {
            Action<int> click = row => SendMessage(a.shelf.Handle, 0x201, (IntPtr)1, (IntPtr)((row * 26 + 13) << 16 | 60)); Action<string> type = text => { a.title.Text = text; };
            a.Turn(App.Shelf); Same(a.shelf.Chosen, "Alpha", "the chosen one"); click(1); Same(a.shelf.Chosen + " " + a.picker.Text + " " + new Settings(file).Macro, "Beta Beta Beta", "a click chooses"); Is(a.shelf.AccessibilityObject.Value.Contains("Beta"), "a screen reader hears it: " + a.shelf.AccessibilityObject.Value);
            Same(a.shelf.Top0, 0, "at the top"); SendMessage(a.Handle, 0x20A, (IntPtr)(-120 << 16), IntPtr.Zero); Same(a.shelf.Top0, 1, "the wheel anywhere on the page"); for (int n = 0; n < 9; n++) SendMessage(a.shelf.Handle, 0x20A, (IntPtr)(-120 << 16), IntPtr.Zero); Same(a.shelf.Top0, 3, "not beyond the last one"); click(3); Same(a.shelf.Chosen, "Zeta", "the last row"); SendMessage(a.shelf.Handle, 0x20A, (IntPtr)(1200 << 16), IntPtr.Zero); Same(a.shelf.Top0, 0, "and back"); click(9); Same(a.shelf.Chosen, "Zeta", "a click below it is nothing");
            Key(a.shelf, Keys.Down); Same(a.shelf.Chosen + a.shelf.Top0, "Zeta3", "the last one stays, and is shown"); Key(a.shelf, Keys.Up); Same(a.shelf.Chosen, "Gamma", "up"); Key(a.shelf, Keys.Home); Same(a.shelf.Chosen + a.shelf.Top0, "Alpha0", "the first"); Key(a.shelf, Keys.End); Same(a.shelf.Chosen + a.shelf.Top0, "Zeta3", "the last");

            // A new name, in the row itself.
            Asked(a); Key(a.shelf, Keys.Home); a.rename.PerformClick(); Is(a.title.Visible && a.title.Text == "Alpha" && a.ActiveControl == a.title, "Rename opens a field with the old name"); type(" First? "); Key(a.title, Keys.Enter); Same(Asked(a), "rename Alpha to First?", "Enter saves"); a.Tick(); Is(!a.title.Visible && a.shelf.Chosen == "First" && new Settings(file).Macro == "First", "and it stays chosen: " + a.shelf.Chosen);
            a.rename.PerformClick(); type("Other"); Key(a.title, Keys.Escape); a.Tick(); Is(!a.title.Visible && Asked(a) == "" && a.shelf.Chosen == "First", "Esc keeps the old name"); a.rename.PerformClick(); Key(a.title, Keys.Enter); Is(!a.title.Visible && Asked(a) == "", "the same name is nothing to do"); a.rename.PerformClick(); type("  "); Key(a.title, Keys.Enter); Is(!a.title.Visible && Asked(a) == "", "no name neither");
            a.rename.PerformClick(); type("Beta"); a.M.No = "There is already a macro with this name."; Key(a.title, Keys.Enter); Is(a.title.Visible && a.Note == a.M.No, "refused: the field stays, and says why: " + a.Note); a.M.No = null; type("Better"); a.ActiveControl = a.start; a.Tick(); Is(!a.title.Visible && Asked(a) == "rename First to Better" && a.shelf.Chosen == "Better", "leaving the field is enough"); a.rename.PerformClick(); type("Best"); a.Turn(App.Replay); Is(!a.title.Visible && a.picker.Text == "Best", "another page too"); a.Turn(App.Shelf); Key(a.shelf, Keys.F2); Is(a.title.Visible, "F2 too"); a.Go(App.Refine); Is(!a.title.Visible, "another tab closes it"); a.Go(App.Mimic); Asked(a);
            a.shelf.Roll(9); a.rename.PerformClick(); Is(a.title.Visible && a.shelf.Top0 == 0, "it scrolls to the row that it renames"); SendMessage(a.Handle, 0x20A, (IntPtr)(-120 << 16), IntPtr.Zero); Is(!a.title.Visible, "the wheel closes the field"); a.shelf.Roll(-9);

            // Delete asks once more, and a double click is not an answer.
            Asked(a); a.remove.PerformClick(); Is(Asked(a) == "" && a.remove.Text != "Delete" && a.Note.Contains("Best"), "the first press only asks: " + a.Note); a.remove.PerformClick(); Same(Asked(a), "", "a double click deletes nothing"); a.After(1); a.remove.PerformClick(); Same(Asked(a), "delete Best", "the second press deletes"); Same(a.shelf.Chosen + " " + a.remove.Text, "Beta Delete", "the next one is chosen"); Is(!a.Note.Contains("again"), "and the question is gone: " + a.Note);
            a.remove.PerformClick(); a.After(6); Same(a.remove.Text, "Delete", "the question ends by itself"); a.remove.PerformClick(); Same(Asked(a), "", "then it asks again"); a.After(1); click(1); a.Tick(); Same(a.remove.Text, "Delete", "another row: the question is gone"); a.remove.PerformClick(); a.After(1); a.Turn(App.Replay); a.Turn(App.Shelf); Same(a.remove.Text, "Delete", "another page: gone too");
            a.M.No = "The file is in use."; a.remove.PerformClick(); a.After(1); a.remove.PerformClick(); Same(a.Note, "The file is in use.", "refused: says why"); a.M.No = null; Key(a.shelf, Keys.End); a.remove.PerformClick(); a.After(1); a.remove.PerformClick(); Same(Asked(a) + ", " + a.shelf.Chosen, "delete Zeta, Gamma", "the last one: the one before it");
            Key(a.shelf, Keys.Delete); Is(a.remove.Text != "Delete", "the Delete key asks too"); a.Close();
        }
    }

    /// <summary>A macro runs next to the game, so the window draws little, and nothing for nobody.</summary>
    static void MacroCost()
    {
        using (Hidden a = OpenMacro("Farm Loop"))
        {
            a.Seconds = () => Environment.TickCount / 1000.0; a.Today = () => DateTime.Now; Stopwatch w = Stopwatch.StartNew();
            foreach (bool tape in new[] { false, true })
            {
                (tape ? a.rec : a.start).PerformClick(); Action<int> run = ms => { long end = w.ElapsedMilliseconds + ms; while (w.ElapsedMilliseconds < end) { a.M.See = tape ? Tape((int)w.ElapsedMilliseconds, 40) : Turn(1, 0, (int)w.ElapsedMilliseconds % 24000); Pump(20); } };
                run(300); a.Rings = 0; run(700); Is(a.Rings >= 15 && a.Rings <= 27, "moves smoothly: " + a.Rings + " pictures in 0.7 s"); a.Covered = true; run(300); a.Drawn = 0; run(700); Same(a.Drawn, 0, "nothing while it is covered");
                a.Covered = false; ShowWindow(a.Handle, 7); run(200); a.Drawn = 0; run(700); Same(a.Drawn, 0, "nothing while it is minimized"); ShowWindow(a.Handle, 4); run(300); a.Go(App.Refine); run(400); a.Drawn = 0; run(700); Is(a.Drawn <= 2, "next to nothing while alchemy is shown: " + a.Drawn); a.Go(App.Mimic); (tape ? a.rec : a.start).PerformClick(); a.M.End(""); Pump(1500);
            }
            a.Drawn = 0; Pump(700); Same(a.Drawn, 0, "nothing while idle behind another window"); a.Close();
        }
        using (Hidden a = Open(1.5f, null, new Echo().With("Farm Loop")))
        {
            a.Go(App.Mimic); a.start.PerformClick(); Stopwatch w = Stopwatch.StartNew(); double best = 1e9; for (int n = 0; n < 40; n++) { a.M.See = Turn(3, 10, 300 * n); double from = w.Elapsed.TotalMilliseconds; a.After(.033); a.Update(); best = Math.Min(best, w.Elapsed.TotalMilliseconds - from); }
            Console.WriteLine("one picture of a macro at 150 %: the quickest " + best.ToString("0.0") + " ms"); Is(best < 6, "a picture of a macro is quick: " + best.ToString("0.0")); a.Close();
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
            Same(a.mode, App.Cultivate, "the first start shows cultivation"); Same(a.Big + ", " + a.Small, "IDLE, ", "idle"); Is(a.pause.Visible && !a.check.Visible && !a.trial.Visible, "its own second button"); Is(!a.pause.Enabled, "nothing to pause yet");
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

    /// <summary>The dot at the name of a mode: how strong its color is, and how much more red than green and blue it has. Both 0 to 255.</summary>
    static double[] Badge(ModeTab t, bool sign)
    {
        double color = 0, red = 0; using (Bitmap b = Shot0(t)) for (int y = 0; y < b.Height * .8; y++) for (int x = sign ? 0 : Ink.Look.ModeSide[Array.IndexOf(((App)t.Parent).modes, t)] != .5f ? b.Width * 2 / 5 : b.Width / 2; x < b.Width; x++) { Color c = b.GetPixel(x, y); color = Math.Max(color, Math.Max(c.R, Math.Max(c.G, c.B)) - Math.Min(c.R, Math.Min(c.G, c.B))); red = Math.Max(red, c.R - Math.Max(c.G, c.B)); }
        return new[] { color, red };
    }
    /// <summary>What goes on in a mode shows at its name: nothing, a dot in its color, or a red one that beats.</summary>
    static void Badges()
    {
        foreach (float size in new[] { 1f, 1.5f, 2f }) for (int n = 0; n < 3; n++) using (Hidden a = Open(size))
        {
            ModeTab t = a.modes[n]; string at = t.Text + " at " + size + ": ";
            t.Set(false, Light.Off, true, "off"); double[] off = Badge(t, false); t.Set(false, Light.On, true, "running"); double[] on = Badge(t, false);
            t.Set(false, Light.Look, true, "needs a look"); double[] alarm = Badge(t, false); t.Set(false, Light.Look, false, "needs a look"); double[] beat = Badge(t, false);
            string all = string.Join(" | ", new[] { off, on, alarm, beat }.Select(v => string.Join(" ", v.Select(o => o.ToString("0")))));
            Is(off[0] < 40, at + "off has no dot: " + all); if (n == App.Refine) Is(on[0] > off[0] + 60, at + "on has its color: " + all); t.Set(false, Light.Off, true, "off"); using (Bitmap one = Shot0(t)) { t.Set(false, Light.On, true, "on"); using (Bitmap two = Shot0(t)) Is(Far(one, two) > 90, at + "on shows a light: " + Far(one, two)); } Is(alarm[1] > 90, at + "an alarm is red: " + all); Is(beat[1] < alarm[1] * .8, at + "it beats: " + all); a.Close();
        }
    }

    /// <summary>A sentence at the side has rows of about the same length, and all of its words.</summary>
    static void Rows1()
    {
        using (Bitmap b = new Bitmap(9, 9)) using (Graphics g = Graphics.FromImage(b)) using (Font f = Ink.Font(13.4f)) foreach (string s in new[] { "Keeping the fire in the jade zone.", "No gain seen for 31 seconds.", "Press Start to play Alchemy Walk.", "Cultivating.", "Not cultivating. Pressing Physique did not help. Alert sent.", "Averyveryveryverylongwordthatdoesnotfitanywhere at all" })
        {
            List<string> rows = App.Rows0(g, s, f, 180); Same(string.Join(" ", rows), s, "all words are there"); float[] wide = rows.Select(r => Ink.Wide(g, r, f, 0)).ToArray(); if (s.StartsWith("Avery")) continue;
            Is(wide.Max() <= 180 && wide.Last() > wide.Max() * .45, "even rows: " + string.Join(" | ", rows));
        }
    }
    /// <summary>The themes: chosen in the settings, kept, and every part takes the colors of the new one.</summary>
    static void Themes0()
    {
        int was = theme0; theme0 = 0;
        using (Hidden a = OpenWatch())
        {
            Same(Ink.Theme, 0, "Moon at first"); Same(new Settings(file).Theme, 0, "in the file"); a.gear.PerformClick(); Is(a.themes.Visible, "in the settings"); Same(a.themes.AccessibleName, "Theme: Moon", "its name"); Is(a.themes.Room >= 0, "room for its name: " + a.themes.Room);
            Click(a.themes, a.themes.Middle(1)); Same(Ink.Theme, 1, "a click changes it"); Same(new Settings(file).Theme, 1, "it is kept"); Same(a.themes.AccessibleName, "Theme: Ink", "and shown"); Is(a.Setup, "the page stays"); Same(a.BackColor, Ink.Back, "the ground"); Same(a.link.BackColor, Ink.Paper, "a field"); Same(a.chips[0].BackColor, Ink.Back, "each part");
            Click(a.themes, a.themes.Middle(1)); Same(Ink.Theme, 1, "a second click changes nothing"); Press(a.themes, Keys.Left); Same(Ink.Theme, 0, "the arrow keys too"); Press(a.themes, Keys.Left); Same(Ink.Theme, 0, "no further"); Press(a.themes, Keys.Right); a.back.PerformClick(); a.Shrink(true); Is(a.Mini, "the small window works"); a.Shrink(false); a.Close();
        }
        using (Hidden a = Open(1, file)) { Same(Ink.Theme, 1, "the next start has it"); a.Close(); }
        foreach (string s in new[] { "theme", "theme gold", "" }) using (Hidden a = OpenWatch(1, s)) { Same(Ink.Theme, 0, "a strange line: " + s); a.Close(); }
        // Windows can ask for the first picture before the first look at the game.
        foreach (string s in new[] { "", "theme ink" }) { File.WriteAllText(file, s); using (Hidden a = new Hidden(new Pretend(), new Gaze(), new Echo(), new Foe(), new Fake(), file, 1)) { int before = errors; a.Show(); using (Bitmap b = Shot0(a)) Same(errors, before, "drawn before the first look: " + s); a.Close(); } }
        // The moon has the color of what is trained, and keeps it until something else is trained.
        using (Hidden a = OpenWatch())
        {
            a.start.PerformClick(); Look(a, Gain(a, "+1Sx Qi")); Is(Ink.Cold, "silver for Qi"); Color silver = Ink.Cult; Look(a, Gain(a, "+1Sx Physique")); Is(!Ink.Cold && Ink.Cult != silver, "red for Physique"); Same(a.trial.Glow, Ink.Cult, "the other parts follow");
            Look(a, Gain(a, null, false, 3)); Is(!Ink.Cold, "it stays while no gain is seen"); a.Close();
        }
        theme0 = was;
    }
    static void Click(Control c, Point at) { typeof(Control).GetMethod("OnMouseDown", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(c, new object[] { new MouseEventArgs(MouseButtons.Left, 1, at.X, at.Y, 0) }); }
    static void Press(Control c, Keys key) { typeof(Control).GetMethod("OnKeyDown", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(c, new object[] { new KeyEventArgs(key) }); }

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
            Look(a, Gain(a, "+104.6Sx Physique")); Same(a.Small, "PHYSIQUE", "the other kind"); Same(a.start.Glow, Ink.Bad, "Stop is red"); Same(a.trial.Glow, Ink.Cult, "the colour follows");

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
            a.G.Next = a.Today().AddSeconds(272); a.Tick(); Same(a.afk.Text + " " + a.afk.Words, "Anti AFK NEXT 4:32", "the countdown"); a.After(273); Same(a.afk.Words, "WAITING 0:19", "due: how long it waits at most"); a.After(12); Same(a.afk.Words, "WAITING 0:07", "counts down"); a.After(30); Same(a.afk.Words, "WAITING 0:00", "never below nothing"); a.G.See = new State { ClickFails = true, LastGain = a.Today() }; a.Tick(); Same(a.afk.Words, "CANNOT CLICK", "it cannot click"); a.afk.Checked = false; Same(a.afk.Text + a.afk.Words + a.G.Awake, "Anti AFKFalse 5", "off");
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
    /// <summary>The switch that takes the pills of what is trained, with how it works, on its own page.</summary>
    static void AutoPills()
    {
        using (Hidden a = OpenWatch(1, "mode cultivation\r\nafk on\r\nclick every 7\r\nstatus card on\r\nstatus card every 45"))
        {
            Is(!a.feed.Checked && !new Settings(file).Pills, "an old file: off"); Same(a.G.Taking, "False", "the watcher knows it at the start"); Is(a.afk.Checked && a.minutes.Number == 7 && a.stats.Checked && a.often.Number == 45, "and the rest of an old file is as before");
            Is(!a.feed.Visible && a.afk.Visible && a.seconds.Visible, "not on the page of the watch"); a.Turn(App.Feeding); Is(a.feed.Visible && !a.afk.Visible && !a.seconds.Visible, "it has its own page"); a.Turn(App.Discord); Is(!a.feed.Visible, "not on the page of Discord"); a.Go(App.Refine); Is(!a.feed.Visible, "not in alchemy"); a.Go(App.Mimic); Is(!a.feed.Visible, "not with the macros"); a.Go(App.Cultivate); a.Turn(App.Feeding); a.Gear(true); Is(!a.feed.Visible, "not in the settings"); a.Gear(false); Is(a.feed.Visible, "back again");
            a.G.PillWords_ = "3:52 LEFT"; a.Tick(); Same(a.feed.Text + a.feed.Words, "Auto Pills", "off and not watching: no more words"); a.feed.Checked = true; Same(a.G.Taking, "True", "the switch works at once"); Is(new Settings(file).Pills && File.ReadAllLines(file).Contains("auto pills on"), "and is saved"); Same(a.feed.Words, "", "no words while nothing is watched");
            a.start.PerformClick(); Same(a.feed.Words, "3:52 LEFT", "the words of the watcher"); foreach (string words in new[] { "CANNOT TAKE", "NO PILLS", "PAUSED", "", null, "3:20 LEFT" }) { a.G.PillWords_ = words; a.Tick(); Same(a.feed.Words, words ?? "", "they follow it: " + words); }
            a.feed.Checked = false; Same(a.feed.Words + a.G.Taking, "False", "off while it watches"); Is(File.ReadAllLines(file).Contains("auto pills off"), "saved too"); a.feed.Checked = true; Same(a.feed.Words + a.G.Taking + a.G.Starts, "3:20 LEFTTrue1", "on again, and the session goes on"); a.start.PerformClick(); Same(a.feed.Words + a.G.Taking, "True", "Stop: no words, but the switch stays on");
            string tip = a.Tip(a.feed); foreach (string word in new[] { "Supreme", "Qi", "Physique", "weakest", "strongest", "3 h 20 min", "run out", "paused", "Fortune Pill", "to the front", "minute", "play", "brew", "macro", "uses up", "pouch" }) Is(tip.Contains(word), "the explanation speaks of " + word); Is(a.feed.AccessibleDescription == tip && a.feed.AccessibleName.Contains("Auto Pills"), "a screen reader gets it too");
            Is(Next(a, a.seconds) == a.afk && Next(a, a.feed) == a.wishes[0], "Tab goes from top to bottom"); a.Shrink(true); Is(!a.feed.Visible, "not in the small window"); a.Shrink(false); Is(a.feed.Visible, "large again");
            a.calm.Checked = true; a.feed.Checked = false; Same(a.feed.At, 0.0, "Performance Mode: the knob does not slide"); a.feed.Checked = true; Same(a.feed.At, 1.0, "both ways"); a.Close();
        }
        using (Hidden a = Open(1, file)) { Is(a.feed.Checked, "it survives"); Same(a.G.Taking, "True", "the watcher knows it at once"); a.Close(); }
        foreach (string s in new[] { "auto pills", "auto pills maybe", "auto pills on now", "auto pills off", "Auto Pills" }) using (Hidden a = OpenWatch(1, s)) { Same(a.feed.Checked + " " + a.G.Taking, "False False", "a strange line in the file: " + s); a.Close(); }
        foreach (float k in new[] { 1f, 1.5f, 2f }) using (Hidden a = OpenWatch(k))
        {
            Is(a.seconds.Bottom + 14 * k <= a.afk.Top && a.afk.Bottom + 14 * k <= a.start.Top, "the page of the watch has room around each part at " + k); a.Turn(App.Feeding);
            Same(a.feed.Left + " " + a.feed.Width + " " + a.feed.Height, a.afk.Left + " " + a.afk.Width + " " + a.afk.Height, "as wide and high as Anti AFK at " + k);
            foreach (string words in new[] { "3:52 LEFT", "CANNOT TAKE", "NO PILLS", "PAUSED", "NO SERVER 2X", "NO BLESSING", "NO TERRITORY", "4 BOOSTS MISSING", "CANNOT READ" }) { a.feed.Words = words; Is(a.feed.Room / k >= 8, "room between the name and " + words + " at " + k + ": " + a.feed.Room / k); } a.Close();
        }
    }
    static string Wished(Hidden a) { PillWishes w = a.G.Wished; return string.Concat(new[] { w.Sleep, w.Lower, w.Boosts, w.Fortune }.Select(b => b ? "1" : "0")) + " " + string.Concat(new[] { w.Server, w.Blessing, w.Mandate, w.Territory }.Select(b => b ? "1" : "0")); }
    /// <summary>The four choices for Auto Pills, and the boosts that it waits for.</summary>
    /// <summary>The small "i" beside each function, and its bubble.</summary>
    static void InfoSigns()
    {
        foreach (float k in new[] { 1f, 1.5f, 2f }) using (Hidden a = Open(k))
        {
            var pages = new[] { new { M = App.Cultivate, P = App.Watching, C = new Control[] { a.lamps, a.seconds, a.afk } }, new { M = App.Cultivate, P = App.Feeding, C = new Control[] { a.feed }.Concat(a.wishes).ToArray() }, new { M = App.Cultivate, P = App.Messages, C = new Control[] { a.claim, a.herbs, a.stats } }, new { M = App.Cultivate, P = App.Sums, C = new Control[] { a.daily } }, new { M = App.Cultivate, P = App.Discord, C = new Control[] { a.link, a.ping, a.alerts } },
                new { M = App.Refine, P = App.Play, C = new Control[] { a.game, a.repeat } }, new { M = App.Refine, P = App.Discord, C = new Control[] { a.link, a.ping, a.alerts, a.cards } }, new { M = App.Mimic, P = App.Replay, C = new Control[] { a.rounds, a.speed } }, new { M = App.Fight, P = App.Arena, C = new Control[] { a.grades, a.locks, a.burns, a.most } }, new { M = App.Fight, P = App.Skills, C = a.skills.Cast<Control>().ToArray() }, new { M = App.Fight, P = App.Discord, C = new Control[] { a.link, a.trophies, a.every } }, new { M = App.Mimic, P = -1, C = new Control[] { a.calm, a.themes, a.minutes, a.often, a.pauseFor, a.chips[0], a.chips[1], a.record, a.chips[2], a.chips[3], a.chips[4] } } }; a.burns.Checked = true;
            foreach (var p in pages)
            {
                a.Go(p.M); if (p.P < 0) a.gear.PerformClick(); else a.Turn(p.P); Info[] all = a.Infos.Where(i => i.Visible).ToArray(); Same(string.Join(" ", all.Select(i => Array.IndexOf(p.C, i.Of)).OrderBy(n => n)), string.Join(" ", Enumerable.Range(0, p.C.Length)), "one for each function, and no other, on page " + p.P + " of " + p.M);
                foreach (Info i in all)
                {
                    string name = i.Title + " at " + k; Is(i.Title != "" && a.about.GetToolTip(i).Length > 20, "explains " + name); Same(a.tip.GetToolTip(i.Of), "", "only there: " + name); Is(!i.TabStop && i.AccessibleName.Contains(i.Title), "the keyboard passes it: " + name);
                    Is(i.Width >= 13 * k && i.Height >= 13 * k && (i.Parent == a ? new Rectangle(0, 0, (int)(440 * k), (int)(738 * k)) : i.Parent.ClientRectangle).Contains(i.Bounds), "large enough and inside: " + name); Option o = i.Parent as Option; Toggle s = i.Parent as Toggle;
                    if (o != null) Is(o.Room / k >= 3, "behind the name of " + name + ": " + o.Room / k); if (s != null) Is(s.Room / k >= 8, "behind the name of " + name + ": " + s.Room / k);
                    using (Bitmap b = a.about.Picture(i)) Is(b.Width <= 340 * k && b.Height <= 330 * k && b.Width > 80 * k, "its bubble has a good size: " + name + " " + b.Size);
                }
            }
            if (k != 1.5f) { a.Close(); continue; }
            foreach (Control c in new Control[] { a.feed, a.afk, a.wishes[1], a.calm }) using (Bitmap b = a.about.Picture(a.Infos.First(i => i.Of == c))) b.Save("test/pictures/bubble-" + c.AccessibleName.Split(':')[0].Replace(' ', '-').ToLower() + ".png");
            a.gear.PerformClick(); a.Go(App.Cultivate); a.Turn(App.Feeding); a.Tick(); Info x = a.Infos.First(i => i.Of == a.wishes[0]), y = a.Infos.First(i => i.Of == a.feed);
            // Between its own lines it looks like what is below it.
            foreach (Info i in new[] { x, y }) foreach (bool on in new[] { true, false }) { ((CheckBox)i.Of).Checked = on; a.After(1); using (Bitmap whole = new Bitmap(i.Of.Width, i.Of.Height)) using (Bitmap own = new Bitmap(i.Width, i.Height)) { i.Of.DrawToBitmap(whole, i.Of.ClientRectangle); i.DrawToBitmap(own, i.ClientRectangle); Color e = whole.GetPixel(i.Left - 2, i.Top + i.Height / 2), c = own.GetPixel(1, i.Height / 2); Is(Math.Abs(e.R - c.R) + Math.Abs(e.G - c.G) + Math.Abs(e.B - c.B) < 16, "no edge around it: " + e + " " + c); } }
            bool was = a.wishes[0].Checked; SendMessage(x.Handle, 0x201, (IntPtr)1, (IntPtr)0x50005); SendMessage(x.Handle, 0x202, IntPtr.Zero, (IntPtr)0x50005); Same(a.wishes[0].Checked, was, "a click on it switches nothing");
            Is(!x.Lit, "quiet"); Over(x, true); Is(x.Lit, "it lights up under the mouse"); Over(x, false); Is(!x.Lit, "and goes out"); Is(a.about.InitialDelay < 200 && a.about.ShowAlways, "the bubble comes at once, also when the game is in front");
            a.calm.Checked = true; a.Tick(); Is(!a.about.UseFading && !a.about.UseAnimation, "Performance Mode: no fading"); a.calm.Checked = false; a.Tick(); Is(a.about.UseFading, "otherwise it fades");
            a.Shrink(true); Is(!a.Infos.Any(i => i.Visible), "none in the small window"); a.Close();
        }
    }

    /// <summary>In no picture of a transition, and not in a window that was just opened, a sign stands where no function is.</summary>
    static void SignsStay()
    {
        double now = 0; Func<double> real = Glide.Clock; bool ghost = Hidden.Ghost; Glide.Clock = () => now; Hidden.Ghost = true;
        try
        {
            // What the page on the window has. The other signs lie on their switches.
            Func<Hidden, string> has = a => string.Join(", ", a.Infos.Where(i => i.Parent == a && i.Visible).Select(i => i.Title));
            const string Rows = "Performance Mode, Theme, Alchemy, Check View, Record Macro, Play Macro, Boss, Anti AFK Clicks Every, Status Card Every, Pause For, Log";
            foreach (string mode in new[] { "cultivation", "alchemy", "macro", "boss" }) foreach (bool small in new[] { false, true })
                using (Hidden a = OpenWatch(1, "mode " + mode + (small ? "\r\nsmall on" : ""))) { Same(has(a), small || mode == "alchemy" ? "" : mode == "boss" ? "Difficulty" : mode == "macro" ? "Repeat, Speed" : "Alert After", "just opened, " + mode + (small ? ", small" : "")); a.Close(); }
            foreach (float k in new[] { 1f, 1.5f }) using (Hidden a = OpenWatch(k))
            {
                // Windows draws the window and the picture over it, but nobody sees them.
                int yes = 1, cloak; DwmSetWindowAttribute(a.Handle, 13, ref yes, 4);
                Action<string, string, Action> look = (name, want, change) =>
                {
                    name += " at " + k; Application.DoEvents(); List<Rectangle> places = new List<Rectangle>(); Action<int> note = wide => { foreach (Info i in a.Infos) if (i.Parent == a) places.Add(new Rectangle(i.Left - wide, i.Top, i.Width, i.Height)); };
                    using (Bitmap from = Shot(a))
                    {
                        note(from.Width); change(); Is(a.veil != null, name + ": it glides"); DwmGetWindowAttribute(a.veil.Handle, 14, out cloak, 4); Is(cloak != 0, name + ": nobody sees the test"); a.Tick();
                        using (Bitmap to = Shot(a))
                        {
                            note(to.Width); int frames = 0, wrong = 0; string where = "";
                            // The mix of a new shape is made in the first step.
                            now += .04; Glide.Next(); Application.DoEvents();
                            while (a.veil != null && frames < 40)
                            {
                                using (Bitmap b = Frame(a)) foreach (Rectangle r in places.Distinct()) if (Strange(b, from, to, r)) { wrong++; if (where.Length < 150) where += " " + now.ToString("0.00") + ":" + r; }
                                frames++; now += .04; Glide.Next(); Application.DoEvents();
                            }
                            Is(frames > 4, name + ": " + frames + " pictures"); Same(wrong, 0, name + ": no sign at a wrong place," + where); Same(has(a), want, name + ": the signs at the end");
                        }
                    }
                };
                a.Smooth = true;
                look("shrink", "", () => a.Shrink(true)); look("grow", "Alert After", () => a.Shrink(false)); look("page", "Webhook, ID to Ping", () => a.Turn(App.Discord)); look("page back", "Alert After", () => a.Turn(App.Watching));
                look("tab", "", () => a.Go(App.Refine)); look("macro", "Repeat, Speed", () => a.Go(App.Mimic)); look("settings", Rows, () => a.Gear(true)); look("back", "Repeat, Speed", () => a.Gear(false)); look("cultivation", "Alert After", () => a.Go(App.Cultivate));
                a.Close();
            }
            Same(errors, 0, "no error");
        }
        finally { Glide.Clock = real; Hidden.Ghost = ghost; }
    }
    /// <summary>What the user sees now in a transition. The top right corner is that of the window.</summary>
    static Bitmap Frame(App a)
    {
        const System.Reflection.BindingFlags Own = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic; Sheet mix = (Sheet)typeof(App).GetField("mix", Own).GetValue(a), s = mix ?? (Sheet)typeof(App).GetMethod("Seen", Own, null, System.Type.EmptyTypes, null).Invoke(a, null);
        Bitmap b = new Bitmap(s.Width, s.Height); using (Graphics g = Graphics.FromImage(b)) { IntPtr dc = g.GetHdc(); BitBlt(dc, 0, 0, s.Width, s.Height, s.Dc, 0, 0, 0xCC0020); g.ReleaseHdc(dc); } if (mix == null) s.Dispose(); return b;
    }
    /// <summary>Something in this part of the picture is in neither of the two looks. All places count from the right edge.</summary>
    static bool Strange(Bitmap b, Bitmap from, Bitmap to, Rectangle r)
    {
        int many = 0; Func<Bitmap, int, int, Color> at = (p, x, y) => p.Width + x >= 0 && y < p.Height ? p.GetPixel(p.Width + x, y) : Ink.Back;
        for (int y = Math.Max(0, r.Top); y < Math.Min(b.Height, r.Bottom); y++) for (int x = Math.Max(-b.Width, r.Left); x < Math.Min(0, r.Right); x++) { int c = at(b, x, y).G, d = at(from, x, y).G, e = at(to, x, y).G; if (c > Math.Max(d, e) + 14 || c < Math.Min(d, e) - 14) many++; }
        return many > 5;
    }
    [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr to, int x, int y, int w, int h, IntPtr from, int fx, int fy, int how);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int what, ref int to, int size);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int what, out int value, int size);

    static void PillChoices()
    {
        string[] names = { "Sleep Mode", "Lower Grades First", "Wait for Boosts", "Fortune Pill" }, boosts = { "Server 2x", "Blessing", "Mandate", "Territory" }, lines = { "pills sleep ", "pills lower ", "pills boosts ", "pills fortune " }, needs = { "pills need server ", "pills need blessing ", "pills need mandate ", "pills need territory " };
        using (Hidden a = OpenWatch(1, "mode cultivation\r\nafk on\r\nauto pills on"))
        {
            Same(Wished(a), "0000 1111", "an old file: nothing chosen, and all boosts count"); Is(a.feed.Checked && a.afk.Checked, "the rest of an old file is as before");
            Same(string.Join(", ", a.wishes.Concat(a.needs).Select(c => c.Text)), string.Join(", ", names.Concat(boosts)), "the names"); Is(a.wishes.Concat(a.needs).All(c => !c.Visible), "not on the page of the watch");
            a.Turn(App.Feeding); Is(a.wishes.All(c => c.Visible) && a.needs.All(c => !c.Visible), "the choices are there, the boosts are not");
            for (int n = 0; n < 4; n++)
            {
                PillWishes before = a.G.Wished; string want = "0000".Remove(n, 1).Insert(n, "1") + " 1111"; a.wishes[n].Checked = true; Same(Wished(a), want, names[n] + ": the watcher knows it at once"); Is(!ReferenceEquals(before, a.G.Wished), "in a new object");
                Is(File.ReadAllLines(file).Contains(lines[n] + "on") && new Settings(file).Wishes[n], "and it is saved"); Is(a.needs.All(c => c.Visible == (n == 2)), "the boosts are there only with Wait for Boosts: " + names[n]);
                a.wishes[n].Checked = false; Same(Wished(a), "0000 1111", "off again"); Is(File.ReadAllLines(file).Contains(lines[n] + "off") && a.needs.All(c => !c.Visible), "saved too, and no boosts");
            }
            a.wishes[2].Checked = true; Is(a.needs.All(c => c.Visible && c.Checked && c.Shown == 1), "all four are chosen at first");
            for (int n = 0; n < 4; n++) { a.needs[n].Checked = false; Same(Wished(a), "0010 " + "1111".Remove(n, 1).Insert(n, "0"), boosts[n] + " does not count"); Is(File.ReadAllLines(file).Contains(needs[n] + "off"), "saved"); a.needs[n].Checked = true; Is(File.ReadAllLines(file).Contains(needs[n] + "on"), "and back"); }
            // With Auto Pills off all of it can still be changed, and only looks calm.
            foreach (Option o in a.wishes.Concat(a.needs)) { Is(!o.Quiet, "it shines: " + o.Text); } Bitmap bright = Shot(a.wishes[2]), small = Shot(a.needs[0]); a.feed.Checked = false; Is(a.wishes.Concat(a.needs).All(c => c.Quiet && c.Enabled && c.Visible), "calm, but not locked"); Is(Far(bright, Shot(a.wishes[2])) > 40 && Far(small, Shot(a.needs[0])) > 40, "and that can be seen");
            a.wishes[0].Checked = true; Same(Wished(a), "1010 1111", "it can be changed"); bright = Shot(a.wishes[0]); a.wishes[0].Checked = false; Is(Far(bright, Shot(a.wishes[0])) > 40, "on and off also differ while it is calm"); a.feed.Checked = true; Is(a.wishes.All(c => !c.Quiet), "and it shines again");
            // Other pages, the settings, and the small window.
            foreach (int page in new[] { App.Watching, App.Messages, App.Discord }) { a.Turn(page); Is(a.wishes.Concat(a.needs).All(c => !c.Visible), "not on page " + page); a.Turn(App.Feeding); Is(a.wishes.Concat(a.needs).All(c => c.Visible), "back again"); }
            a.Gear(true); Is(a.wishes.Concat(a.needs).All(c => !c.Visible), "not in the settings"); a.Gear(false); a.Go(App.Refine); a.Turn(App.Pills); Is(a.wishes.Concat(a.needs).All(c => !c.Visible), "not on the page of the same name in alchemy"); a.Go(App.Cultivate); a.Shrink(true); Is(a.wishes.Concat(a.needs).All(c => !c.Visible), "not in the small window"); a.Shrink(false); Is(a.wishes.Concat(a.needs).All(c => c.Visible), "large again");
            // The keyboard and a screen reader.
            Control at = a.feed; foreach (Option o in a.wishes.Concat(a.needs)) { do at = a.GetNextControl(at, true); while (at is Info); Same(at.Text, o.Text, "Tab goes on to " + o.Text); }
            foreach (Option o in a.wishes.Concat(a.needs)) { bool was = o.Checked; Key(o, Keys.Space); SendMessage(o.Handle, 0x101, (IntPtr)32, IntPtr.Zero); Is(o.Checked != was, "Space changes " + o.Text); o.Checked = was; Is(a.Tip(o) != "" && o.AccessibleDescription == a.Tip(o) && o.AccessibleName.Length > 8 && o.AccessibilityObject.Role == AccessibleRole.CheckButton, "a screen reader gets it: " + o.AccessibleName); }
            foreach (string s in new[] { "0:never takes a 10x pill|next strongest|adds nothing", "1:weaker|below Supreme|one or two of the strongest|The time gets shorter|counts the time of weaker ones for less|Saves|only when you have a Supreme pill", "2:only while the boosts marked below are on|paused|goes on when they are back|boost list|every few minutes", "3:already took|no Qi or Body Pill runs|pauses it again|never takes a new one" }) foreach (string word in s.Substring(2).Split('|')) Is(a.Tip(a.wishes[s[0] - '0']).Contains(word), "the explanation of " + names[s[0] - '0'] + " says: " + word);
            Is(a.Tip(a.needs[3]).Contains("Any percentage is enough") && a.Tip(a.feed).Contains("unless you turn that on below"), "and the others"); a.start.PerformClick(); a.wishes[1].Checked = true; Is(a.G.On && a.G.Starts == 1 && Wished(a) == "0110 1111", "while it watches it works too, and the session goes on"); a.needs[1].Checked = false; a.Close();
        }
        using (Hidden a = Open(1, file)) { Same(Wished(a), "0110 1011", "all of it survives"); a.Turn(App.Feeding); Is(a.needs.All(c => c.Visible && c.Shown == 1), "the boosts are there at once"); a.Close(); }
        foreach (string s in new[] { "", "maybe", "on now", "ON" }) using (Hidden a = OpenWatch(1, string.Join("\r\n", lines.Concat(needs).Select(l => l + s)))) { Same(Wished(a), "0000 1111", "strange lines in the file: " + s); a.Close(); }
        // Even rows with room around them, and no name is cut off.
        foreach (float k in new[] { 1f, 1.25f, 1.5f, 2f }) using (Hidden a = OpenWatch(k, "pills boosts on"))
        {
            a.Turn(App.Feeding); Option[] w = a.wishes, b = a.needs; Same(w[0].Left + " " + w[1].Right, a.feed.Left + " " + a.feed.Right, "the edges at " + k); Same(b[0].Left + " " + b[3].Right, a.feed.Left + " " + a.feed.Right, "and of the boosts at " + k); Is(w[0].Bounds.Size == w[3].Bounds.Size && w[0].Top == w[1].Top && w[2].Top == w[3].Top && w[0].Left == w[2].Left, "two columns at " + k);
            int[] tops = { a.tabs[App.Feeding].Bottom, a.feed.Top, a.feed.Bottom, w[0].Top, w[0].Bottom, w[2].Top, w[2].Bottom, b[0].Top, b[0].Bottom, a.start.Top }; double[] gaps = Enumerable.Range(0, 5).Select(n => (tops[2 * n + 1] - tops[2 * n]) / (double)k).ToArray(); Is(gaps.Min() >= 6 && gaps.Max() <= 10, "even gaps at " + k + ": " + string.Join(" ", gaps));
            foreach (Option o in w.Concat(b)) Is(o.Room / k >= (o.Little ? 5 : 3), "room behind " + o.Text + " at " + k + ": " + o.Room / k); a.Close();
        }
    }
    /// <summary>The boosts come in softly, one after the other, and go the same way.</summary>
    static void Unfolding()
    {
        double now = 0; Func<double> real = Glide.Clock; Glide.Clock = () => now; Action<double> go = t => { now += t; Glide.Next(); }; Action rest = () => { for (int n = 0; n < 20; n++) go(.1); };
        try
        {
            using (Hidden a = OpenWatch(1, "auto pills on"))
            {
                Func<string> way = () => string.Join(" ", a.needs.Select(o => o.Shown.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture))); a.Smooth = true; a.Turn(App.Feeding); rest(); Rectangle[] was = a.wishes.Select(c => c.Bounds).ToArray();
                a.wishes[2].Checked = true; Is(a.needs.All(c => c.Visible && c.Shown == 0), "they begin unseen: " + way()); Bitmap none = Shot(a.needs[0]); Bitmap bare = new Bitmap(none.Width, none.Height); using (Graphics g = Graphics.FromImage(bare)) ((IGround)a).Under(g, a.needs[0].Bounds); Is(Far(none, bare) <= 1, "nothing of them is drawn: " + Far(none, bare));
                double[] last = new double[4]; int steps = 0; bool up = true; while (Glide.Count > 0 && steps < 60) { go(.016); steps++; up &= a.needs.Select((o, n) => o.Shown >= last[n]).All(x => x); last = a.needs.Select(o => o.Shown).ToArray(); if (steps == 6) { Is(last[0] > last[1] && last[1] > last[2] && last[2] > last[3] && last[0] < 1, "from left to right: " + way()); Is(Far(none, Shot(a.needs[0])) > 20, "half there"); } }
                Is(up && steps >= 14 && steps <= 28, "softly and only forward, in " + steps + " pictures"); Is(a.needs.All(c => c.Shown == 1 && c.Visible), "all there"); Is(a.wishes.Select(c => c.Bounds).SequenceEqual(was), "nothing else moved");
                a.wishes[2].Checked = false; Is(a.needs.All(c => c.Visible && c.Shown == 1), "they go from where they are"); go(.06); string half = way(); Is(a.needs[0].Shown < 1 && a.needs[0].Shown > 0, "softly: " + half); a.wishes[2].Checked = true; Same(way(), half, "on again in the middle: nothing jumps"); rest(); Is(a.needs.All(c => c.Shown == 1 && c.Visible) && Glide.Count == 0, "and all are there");
                a.wishes[2].Checked = false; rest(); Is(a.needs.All(c => !c.Visible) && Glide.Count == 0, "gone, and nothing goes on");
                // Something else happens in the middle.
                a.wishes[2].Checked = true; go(.05); a.Turn(App.Messages); Is(a.needs.All(c => !c.Visible), "another page in the middle"); rest(); Is(a.needs.All(c => !c.Visible) && Glide.Count == 0, "stays so"); a.Turn(App.Feeding); rest(); Is(a.needs.All(c => c.Visible && c.Shown == 1), "whole when it comes back");
                a.wishes[2].Checked = false; go(.05); a.Shrink(true); rest(); Is(a.needs.All(c => !c.Visible) && Glide.Count == 0, "the small window in the middle"); a.Shrink(false); rest(); Is(a.needs.All(c => !c.Visible), "and large again"); a.wishes[2].Checked = true; go(.05); a.calm.Checked = true; go(.016); Is(a.needs.All(c => c.Visible && c.Shown == 1), "Performance Mode in the middle ends it"); rest(); Same(Glide.Count, 0, "and nothing goes on");
                a.wishes[2].Checked = false; Is(a.needs.All(c => !c.Visible) && Glide.Count == 0, "Performance Mode: gone at once"); a.wishes[2].Checked = true; Is(a.needs.All(c => c.Visible && c.Shown == 1) && Glide.Count == 0, "and there at once"); a.wishes[0].Checked = true; Same(Glide.Count, 0, "a choice does not melt either"); a.calm.Checked = false;
                Bitmap off = Shot(a.wishes[1]); a.wishes[1].Checked = true; Is(Glide.Count > 0 && Far(off, Shot(a.wishes[1])) <= 3, "a choice melts from the old look: " + Far(off, Shot(a.wishes[1]))); rest(); Is(Far(off, Shot(a.wishes[1])) > 40, "into the new one"); a.feed.Checked = false; Is(Glide.Count > 0, "getting calm is soft too"); rest(); a.wishes[2].Checked = false; go(.05); a.Close(); Same(errors, 0, "closing in the middle is fine");
            }
        }
        finally { Glide.Clock = real; }
    }
    /// <summary>The switch that tells when the herbs of the garden are ready.</summary>
    static void PauseButton()
    {
        using (Hidden a = OpenWatch())
        {
            Same(a.G.PauseFor, 5, "five minutes at first"); a.pause.PerformClick(); Same(a.G.Breaks, 0, "not while nothing is watched"); a.Watch(true); a.Tick(); Is(a.pause.Enabled, "now it can be paused"); Look(a, Gain(a, "+13.7T Qi")); Same(a.pause.Text, "Pause", "what it does");
            a.pause.PerformClick(); Same(a.G.Breaks, 1, "paused"); Same(a.Big + ", " + a.Small, "PAUSED, 5:00 LEFT", "the ring"); Same(a.pause.Text, "Resume 5:00", "the button goes back"); a.After(61); Same(a.pause.Text, "Resume 3:59", "it counts down"); Is(a.Note.Contains("No alert goes out and nothing is pressed"), "what it means: " + a.Note); Is(!a.Note.Contains("webhook"), "and nothing else");
            Look(a, new State { Text = "Roblox is not open.", View = Cultivation.View.Closed, Paused = true, Held = true, LastGain = a.Today() }); Same(a.Big, "PAUSED", "no alarm meanwhile"); a.Shrink(true); Same(a.Line, "3:59 left", "in the small window"); Is(!a.LineBad, "that is no trouble"); a.Shrink(false);
            Look(a, new State { Text = "You are walking, so it is paused.", View = Cultivation.View.NoGain, Paused = true, Held = true, LastGain = a.Today() }); Is(a.Note.StartsWith("You are walking."), "why it began: " + a.Note);
            a.pause.PerformClick(); Is(a.G.Break == null && a.pause.Text == "Pause", "goes on"); a.pause.PerformClick(); a.After(301); Same(a.pause.Text, "Pause", "over by itself"); a.Turn(App.Discord); Is(!a.pause.Visible && a.trial.Visible, "the test is on the page of Discord"); a.Turn(App.Messages); Is(a.pause.Visible && !a.trial.Visible, "and only there");
            a.Gear(true); a.pauseFor.Number = 7; Key(a.pauseFor, Keys.Right); Same(a.G.PauseFor, 8, "how long"); Same(new Settings(file).Break, 8, "is kept"); a.Close();
        }
        using (Hidden a = OpenWatch(1, "pause for 99")) { Same(a.G.PauseFor, 15, "never longer than the longest one"); a.Close(); }
    }
    static void BoostLamps()
    {
        using (Hidden a = OpenWatch())
        {
            Is(a.lamps.Visible && a.lamps.AccessibleName == "Server 2x not known, Blessing not known, Mandate not known, Territory not known, no pill", "nothing is known: " + a.lamps.AccessibleName); a.G.Lit = new bool?[] { true, false, true, null }; a.G.Left = new TimeSpan(3, 12, 40); a.Tick(); Is(a.lamps.AccessibleName.Contains("Server 2x not known"), "nor while nothing is watched");
            a.Watch(true); a.Tick(); Same(a.lamps.AccessibleName, "Server 2x on, Blessing missing, Mandate on, Territory not known, pill 3:12 left", "what the list says"); Is(a.Tip(a.lamps).Contains("Red: it is missing"), "explained"); a.Turn(App.Discord); Is(!a.lamps.Visible, "only on Watch"); a.Close();
        }
        foreach (float k in new[] { 1, 1.25f, 1.5f, 2 }) using (Hidden a = OpenWatch(k)) { a.Watch(true); a.G.Left = new TimeSpan(3, 59, 0); a.Tick(); Is(a.lamps.Gap >= 5 * k, "room between the signs at " + k + ": " + a.lamps.Gap / k); a.Close(); }
    }
    static Day[] Days7()
    {
        Random r = new Random(4); double[] body = { 0, 3.2, 8.5, 11.2, 0, 6.4, 5.2 }, qi = { 2.1, 1, 0, .5, 0, 4, 1.05 };
        return Enumerable.Range(0, 7).Select(n => new Day { Date = Hidden.Day.Date.AddDays(n - 6), PhysiqueSeconds = body[n] * 3600, QiSeconds = qi[n] * 3600, Pills = n, Stops = 6 - n, PhysiqueGained = body[n] > 0 ? 1.3e27 * n : (double?)null, QiGained = 4e26 }).ToArray();
    }
    static void TotalsPage()
    {
        using (Hidden a = OpenWatch())
        {
            Is(a.G.Kept_ == Path.GetDirectoryName(file), "the totals lie beside the settings"); a.Turn(App.Sums); Is(a.week.Visible && a.daily.Visible, "its page"); Is(a.week.Shown == null, "nothing known yet"); a.G.Week = Days7(); a.Tick(); Same(a.week.Shown.Date, Hidden.Day.Date, "today at first");
            Same(string.Join(" | ", WeekView.Facts(a.week.Shown)), "6 h 15 | +7.8Oc | 6 | 0", "the numbers of today"); a.week.Point0(a.week.Middle(0)); Same(string.Join(" | ", WeekView.Facts(a.week.Shown)), "2 h 06 | +400Sp | 0 | 6", "the day below the mouse"); a.week.Point0(new Point(3, 3)); Same(a.week.Shown.Date, Hidden.Day.Date, "today again");
            Same(string.Join(" | ", WeekView.Facts(new Day { Date = Hidden.Day.Date })), "– | – | 0 | 0", "an empty day"); a.daily.Checked = true; Same(a.G.Dailies, "True", "the card"); Is(new Settings(file).Daily, "is kept"); Same(a.daily.Words, "NO LINK", "it needs a link"); a.link.Text = Link1; a.Tick(); Same(a.daily.Words, "", "there is one"); a.Turn(App.Watching); Is(!a.week.Visible, "only there"); a.Close();
        }
        using (Hidden a = Open()) { Give(a, P(910)); Give(a, P(910), P(500)); Same(a.G.Brews, 2, "the brews are counted"); a.Close(); }
    }
    static void ClaimSwitch()
    {
        using (Hidden a = OpenWatch())
        {
            Same(a.G.Claims, "False", "off at first"); a.Turn(App.Messages); Is(a.claim.Visible && a.herbs.Visible && a.stats.Visible, "its page"); a.claim.Checked = true; Same(a.G.Claims, "True", "on"); Is(new Settings(file).Rewards, "is kept"); a.G.ClaimWords_ = "NEXT IN 2:15"; a.Tick(); Same(a.claim.Words, "", "nothing to say while nothing is watched"); a.Watch(true); a.Tick(); Same(a.claim.Words, "NEXT IN 2:15", "when it goes again"); Is(a.claim.Room > 10, "there is room for it"); a.Close();
        }
        using (Hidden a = OpenWatch(1, "claim rewards on")) { Is(a.claim.Checked && a.G.Claims == "True", "on at the next start"); a.Close(); }
    }
    static void HerbTimer()
    {
        using (Hidden a = OpenWatch(1, "mode cultivation\r\nafk on\r\nauto pills on\r\nstatus card on\r\nstatus card every 45"))
        {
            Is(!a.herbs.Checked && !new Settings(file).Herbs, "an old file: off"); Same(a.G.Herbal, "False", "the watcher knows it at the start"); Is(a.afk.Checked && a.feed.Checked && a.stats.Checked && a.often.Number == 45, "and the rest of an old file is as before");
            Is(!a.herbs.Visible, "not on the page of the watch"); a.Turn(App.Messages); Is(a.herbs.Visible && a.stats.Visible && a.herbs.Bottom < a.stats.Top && a.herbs.Top > a.claim.Bottom, "between the rewards and the status card"); a.Turn(App.Discord); Is(!a.herbs.Visible, "not on the page of Discord"); a.Go(App.Refine); Is(!a.herbs.Visible, "not in alchemy"); a.Go(App.Mimic); Is(!a.herbs.Visible, "not with the macros"); a.Go(App.Cultivate); a.Turn(App.Messages); a.Gear(true); Is(!a.herbs.Visible, "not in the settings"); a.Gear(false); Is(a.herbs.Visible, "back again");
            a.G.HerbWords_ = "READY IN 7:11"; a.Tick(); Same(a.herbs.Text + a.herbs.Words, "Herb Timer", "off: no more words"); a.herbs.Checked = true; Same(a.G.Herbal, "True", "the switch works at once"); Is(new Settings(file).Herbs && File.ReadAllLines(file).Contains("herb timer on"), "and is saved"); Same(a.herbs.Words, "NO LINK", "without a link, as the status card"); Same(a.stats.Words, "NO LINK", "which says the same");
            a.start.PerformClick(); Same(a.herbs.Words, "NO LINK", "also while it watches"); a.link.Text = "https://example.com/x"; a.Tick(); Same(a.herbs.Words, "NO LINK", "a wrong link is none"); a.link.Text = Link1; a.Tick(); Same(a.herbs.Words, "READY IN 7:11", "the words of the watcher"); foreach (string words in new[] { "HARVEST NOW", "NOTHING PLANTED", "CANNOT READ", "WAITING", "", null, "READY IN 7:10" }) { a.G.HerbWords_ = words; a.Tick(); Same(a.herbs.Words, words ?? "", "they follow it: " + words); }
            a.alerts.Checked = false; Same(a.herbs.Words + a.G.Herbal + a.G.Cards, "READY IN 7:10True" + Link1, "it also works with the alerts off"); a.alerts.Checked = true;
            a.herbs.Checked = false; Same(a.herbs.Words + a.G.Herbal, "False", "off while it watches"); Is(File.ReadAllLines(file).Contains("herb timer off"), "saved too"); a.herbs.Checked = true; Same(a.herbs.Words + a.G.Herbal + a.G.Starts, "READY IN 7:10True1", "on again, and the session goes on"); a.start.PerformClick(); Same(a.herbs.Words + a.G.Herbal, "True", "Stop: no words, but the switch stays on");
            string tip = a.Tip(a.herbs); foreach (string word in new[] { "garden", "once an hour", "Discord", "ready to harvest", "to the front", "seconds", "waits while you play, brew or run a macro" }) Is(tip.Contains(word), "the explanation speaks of " + word); Is(a.herbs.AccessibleDescription == tip && a.herbs.AccessibleName.Contains("Herb Timer"), "a screen reader gets it too");
            a.Shrink(true); Is(!a.herbs.Visible, "not in the small window"); a.Shrink(false); Is(a.herbs.Visible, "large again"); a.calm.Checked = true; a.herbs.Checked = false; Same(a.herbs.At, 0.0, "Performance Mode: the knob does not slide"); a.herbs.Checked = true; Same(a.herbs.At, 1.0, "both ways"); a.Close();
        }
        using (Hidden a = Open(1, file)) { Is(a.herbs.Checked, "it survives"); Same(a.G.Herbal, "True", "the watcher knows it at once"); a.Close(); }
        foreach (string s in new[] { "herb timer", "herb timer maybe", "herb timer on now", "herb timer off", "Herb Timer" }) using (Hidden a = OpenWatch(1, s)) { Same(a.herbs.Checked + " " + a.G.Herbal, "False False", "a strange line in the file: " + s); a.Close(); }
        foreach (float k in new[] { 1f, 1.5f, 2f }) using (Hidden a = OpenWatch(k))
        {
            Same(a.herbs.Left + " " + a.herbs.Width + " " + a.herbs.Height, a.stats.Left + " " + a.stats.Width + " " + a.stats.Height, "as wide and high as the status card at " + k); Is(a.claim.Bottom + 6 * k <= a.herbs.Top && a.herbs.Bottom + 6 * k <= a.stats.Top && a.stats.Bottom + 14 * k <= a.start.Top, "each with room around it at " + k);
            foreach (string words in new[] { "READY IN 23:59", "HARVEST NOW", "NOTHING PLANTED", "CANNOT READ", "WAITING", "NO LINK" }) { a.herbs.Words = words; Is(a.herbs.Room / k >= 8, "room between the name and " + words + " at " + k + ": " + a.herbs.Room / k); } a.Close();
        }
    }
    /// <summary>The switch of the status card on the page of Discord, and how often it goes out, in the settings.</summary>
    static void StatusCard()
    {
        bool bad; const string Slow = "status card on\r\nstatus card every 45";
        using (Hidden a = OpenWatch(1, "mode cultivation\r\nafk on\r\nclick every 7\r\nalerts on\r\ncards off"))
        {
            Is(!a.stats.Checked && a.often.Number == 30, "an old file: off, half an hour"); Same(a.G.Reports, "False 30", "the watcher knows it at the start"); Is(a.afk.Checked && a.minutes.Number == 7 && !a.cards.Checked, "and the rest of an old file is as before");
            Is(!a.stats.Visible, "not on the page of the watch"); a.Turn(App.Discord); Is(!a.stats.Visible && a.alerts.Visible && !a.cards.Visible, "the page of Discord has the link and the alerts"); a.Turn(App.Messages); Is(a.stats.Visible && !a.alerts.Visible && !a.link.Visible, "it has its own page"); a.Go(App.Refine); a.Turn(App.Discord); Is(!a.stats.Visible && a.alerts.Visible && a.cards.Visible, "alchemy looks as before"); a.Go(App.Cultivate); a.Go(App.Mimic); Is(!a.stats.Visible, "not with the macros"); a.Go(App.Cultivate); Is(a.stats.Visible && !a.often.Visible, "back again");
            Same(a.stats.Text + a.stats.Words, "Status Card", "off: no more words");
            // Without a way to Discord the switch itself says that nothing goes out.
            a.stats.Checked = true; Same(a.G.Reports, "True 30", "the switch works at once"); Is(new Settings(file).Stats, "and is saved"); Same(a.stats.Words, "NO LINK", "without a link"); Is(a.DiscordNote(out bad).Contains("Copy Webhook URL"), "and the line below says where to find one");
            a.start.PerformClick(); a.G.Card = a.Today().AddSeconds(725); a.Tick(); Same(a.stats.Words, "NO LINK", "no countdown to a card that is never sent"); a.link.Text = "https://example.com/x"; a.Tick(); Same(a.stats.Words, "NO LINK", "a wrong link is none");
            a.link.Text = Link1; a.Tick(); Same(a.stats.Words, "NEXT 12:05", "a good link: the countdown"); a.After(6); Same(a.stats.Words, "NEXT 11:59", "it counts down"); a.alerts.Checked = false; Same(a.stats.Words, "NEXT 11:59", "the card also comes while the alerts are off"); Same(a.G.Link + "|" + a.G.Cards, "|" + Link1, "and has its own link"); a.alerts.Checked = true; Same(a.stats.Words, "NEXT 11:59", "on again");
            a.After(720); Same(a.stats.Words, "WAITING", "due, but the user plays"); a.G.Card = null; a.Tick(); Same(a.stats.Words, "", "no time known"); a.G.Card = a.Today().AddSeconds(10800); a.Tick(); Same(a.stats.Words, "NEXT 180:00", "the longest one");
            // How often, while the watch runs.
            a.often.Number = 60; Same(a.G.Reports, "True 60", "the slider works at once, in the middle of a session too"); Same(a.G.Starts, 1, "the session goes on"); a.Gear(true); Is(a.often.Visible && !a.stats.Visible, "the slider is in the settings"); a.Gear(false);
            a.stats.Checked = false; Same(a.stats.Words + a.G.Reports, "False 60", "off again"); a.stats.Checked = true; a.start.PerformClick(); Same(a.stats.Words, "", "no countdown while nothing is watched"); Same(a.G.Reports, "True 60", "but the switch stays on");
            Key(a.often, Keys.Right); Same(a.often.Number + " " + new Settings(file).Often + " " + a.G.Reports, "65 65 True 65", "the arrow keys go in steps of five and save"); Key(a.often, Keys.Down); Same(a.often.Number, 60, "down is less"); Same(a.often.AccessibilityObject.Value, "60 min", "a screen reader hears the number");
            for (int n = 0; n < 40; n++) Key(a.often, Keys.Left); Same(a.often.Number, 5, "not below the least"); for (int n = 0; n < 40; n++) Key(a.often, Keys.Right); Same(a.often.Number, 180, "not above the most");
            foreach (int x in new[] { 20, 50, 77, 101 }) { SendMessage(a.often.Handle, 0x201, (IntPtr)1, (IntPtr)(18 << 16 | x)); Is(a.often.Number % 5 == 0 && a.often.Number >= 5 && a.often.Number <= 180, "the mouse finds whole steps: " + a.often.Number); Same(new Settings(file).Often, 180, "and saves nothing yet"); } SendMessage(a.often.Handle, 0x202, IntPtr.Zero, (IntPtr)(18 << 16 | 101)); Same(new Settings(file).Often, a.often.Number, "letting go saves"); a.often.Number = 45; Key(a.often, Keys.Right); Key(a.often, Keys.Left);
            string tip = a.Tip(a.stats); foreach (string word in new[] { "to the front", "seconds", "boosts", "stats", "picture", "closes them", "play", "brew", "macro", "settings" }) Is(tip.Contains(word), "the explanation speaks of " + word); Is(a.stats.AccessibleDescription == tip && a.stats.AccessibleName.Contains("Status Card") && a.often.AccessibleName.Contains("Status Card"), "a screen reader gets it too"); Is(a.Tip(a.often) != "", "the slider has one as well");
            a.Turn(App.Messages); Is(Next(a, a.claim) == a.herbs && Next(a, a.herbs) == a.stats, "Tab goes from top to bottom"); Is(Next(a, a.minutes) == a.often, "and from top to bottom in the settings"); a.Shrink(true); Is(!a.stats.Visible && !a.often.Visible, "neither is in the small window"); a.Shrink(false); Is(a.stats.Visible, "large again"); a.Close();
        }
        using (Hidden a = Open(1, file)) { Is(a.stats.Checked && a.often.Number == 45, "both survive"); Same(a.G.Reports, "True 45", "the watcher knows it at once"); a.Close(); }
        foreach (string s in new[] { "status card every 9999|180", "status card every 0|5", "status card every -20|5", "status card every 37|35", "status card every x|30", "status card every|30", "status card every 2.5|30", "status card every 99999999999999|30", "status card maybe|30" })
            using (Hidden a = OpenWatch(1, s.Split('|')[0])) { Same(a.often.Number + " " + a.stats.Checked + " " + a.G.Reports, s.Split('|')[1] + " False False " + s.Split('|')[1], "a strange line in the file: " + s); a.Close(); }
        // The words stand between the name and the edge, at every size.
        foreach (float k in new[] { 1f, 1.5f, 2f }) using (Hidden a = OpenWatch(k, Slow))
        {
            a.Turn(App.Messages); a.link.Text = Link1; a.start.PerformClick(); Same(a.stats.Left + " " + a.stats.Width + " " + a.stats.Height, a.afk.Left + " " + a.afk.Width + " " + a.afk.Height, "as wide and high as Anti AFK at " + k);
            foreach (string words in new[] { "NEXT 180:00", "WAITING", "NO LINK" }) { a.stats.Words = words; float room = a.stats.Room / k; Is(room >= 8, "room between the name and " + words + " at " + k + ": " + room); } Is(a.alerts.Room / k >= 8, "and after the name of the alerts at " + k + ": " + a.alerts.Room / k); a.Close();
        }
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
            a.Turn(App.Discord); a.trial.PerformClick(); a.Turn(App.Watching); Is(a.Note.Contains("Paste a webhook link") && a.G.Tests == 0, "a test without a link: " + a.Note); a.Turn(App.Discord);
            a.link.Text = Link1; Same(a.G.Link, Link1, "the watcher gets the link at once"); a.ping.Text = " " + Id + " "; Same(a.G.Ping, Id, "and the ID"); Is(!a.ping.UseSystemPasswordChar && a.link.UseSystemPasswordChar, "only the link is hidden");
            bool bad; foreach (string s in new[] { "1234", "12345678901234567890123", "somebody#1234", "<@" + Id + ">", "１２３４５６７８９０１２３４５６７８" }) { a.ping.Text = s; string n = a.DiscordNote(out bad); Is(bad && n.Contains("17 to 20") && a.G.Ping == "", "a wrong ID pings nobody: " + s); Is(a.tabs[App.Discord].AccessibleName.Contains("needs a look"), "and marks the tab"); }
            Same(a.G.Link, Link1, "but the alerts still go out"); a.ping.Text = ""; a.DiscordNote(out bad); Is(!bad, "no ID is fine"); a.ping.Text = Id;
            a.alerts.Checked = false; Same(a.G.Link, "", "Alerts off: the watcher has no link"); a.Turn(App.Watching); Is(a.Note.Contains("Alerts are switched off, so no alert is sent"), "said on the other page: " + a.Note); a.Turn(App.Discord); a.trial.PerformClick(); a.Turn(App.Watching); Is(a.G.Tests == 0 && a.Note.Contains("Turn on Alerts"), "nothing to test"); a.alerts.Checked = true; Same(a.G.Link, Link1, "on again");
            a.cards.Checked = false; Same(a.G.Link, Link1, "Pill Cards off: the alerts stay"); a.Turn(App.Discord); a.alerts.Checked = false; Same(a.DiscordNote(out bad), "", "both off: the switches say it"); a.alerts.Checked = a.cards.Checked = true;

            a.trial.PerformClick(); Is(Until(() => a.DiscordNote(out bad).Contains("Test sent")) && a.G.Tests == 1 && a.F.Count == 0, "the test of cultivation is an alert"); a.After(1); a.trial.PerformClick(); Is(Until(() => a.G.Tests == 2), "and again"); Until(() => a.DiscordNote(out bad).Contains("Test sent"));
            a.G.Answer = "Discord does not know this webhook link."; a.Turn(App.Discord); a.trial.PerformClick(); a.Turn(App.Watching); Is(Until(() => a.Note.Contains("does not know")), "what went wrong shows in the note: " + a.Note); a.After(30); Is(!a.Note.Contains("does not know"), "for a while");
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
            a.start.PerformClick(); a.P.See = new Status { On = true, Foreign = "pt-BR" }; a.After(.1); a.After(3);
            Same(a.story.Lines.Count(l => l.Kind == LogKind.Error && l.Text == "Windows reads the game in pt-BR, so words can be missed. Add English under Settings > Time & language > Language."), 1, "a Windows without English is told once: " + all(a));
        }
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
            a.start.PerformClick(); Look(a, Gain(a)); Pump(100); a.Rings = 0; Pump(700); RectangleF stage = Ink.Look.Stage; stage.Inflate(1, 1); int most = theme0 == 1 ? 6 : 16; Is(a.Rings <= most && (theme0 == 1 || a.Rings >= 4), "cultivation moves as often as the theme needs it: " + a.Rings + " pictures in 0.7 s"); Is(theme0 == 1 || stage.Contains(a.Clip), "and only the scene is drawn: " + a.Clip);
            a.TopCovered = true; Look(a, Gain(a)); Pump(1100); a.Drawn = 0; Pump(300); int calm = a.Drawn; a.Drawn = 0; Look(a, Gain(a, "+137.8Sx Qi", false)); Pump(200);
            Is(calm <= 1 && a.Drawn >= 1 && a.Drawn <= 2, "a new look draws once: " + calm + " before, " + a.Drawn + " after"); Is(!a.Clip.IntersectsWith(Rectangle.Round(Ink.Look.Stage)) || Ink.Look.Facts.Any(p => a.Clip.IntersectsWith(Rectangle.Round(p.Area))), "not the scene: " + a.Clip);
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
        Same(Fields(run), "Refined Lightning Pill (7)=/x10.00      2 pills/x9.10       3 pills/x7.25       1 pill/Not read    1 pill/ | Perfect Rings=77% | Running Time=1 h 05 min", "the fields");
        Same(Card(run)["title"], "⚗️ Refining: 7 Pills Made", "the title says how many"); Same(Card(run)["description"], "**Newest pill:** x7.25 Refined Lightning Pill\nFlawless, 99% pure, lasts 6:30", "the newest pill and what it is");
        Is(run.Contains("\"allowed_mentions\":{\"parse\":[]}") && run.Contains("Refining") && !run.Contains("not yet"), "no pings, and still refining");
        string end = Webhook.Card(some, "77%", TimeSpan.FromMinutes(12), true, "Out of herbs: Spirit Grass 0/3"); Is(end.Contains("Finished") && Fields(end).EndsWith("Running Time=12 min | Why It Stopped=Out of herbs: Spirit Grass 0/3"), "finished, with the reason: " + Fields(end));
        Is(!Webhook.Card(some, "77%", TimeSpan.Zero, true, "").Contains("Why It Stopped"), "no reason when the user stopped it");
        Is(!Webhook.Card(some, "77%", TimeSpan.Zero, true, @"Error in C:\Users\Somebody\x").Contains("Somebody"), "no path, because it holds the name of the user");

        string two = Fields(Webhook.Card(new[] { P(910), P(500, "Calm Mind Pill"), P(910), P(0, "", "", -1, "") }, "–", TimeSpan.Zero, false, ""));
        Is(two.StartsWith("Refined Lightning Pill (2)=/x9.10       2 pills/ | Calm Mind Pill (1)=/x5.00       1 pill/ | Unknown Pill (1)=/Not read    1 pill/ | Perfect Rings="), "grouped by name: " + two);
        string none = Webhook.Card(new[] { P(0, "", "", -1, "") }, "–", TimeSpan.Zero, false, ""); Same(Card(none)["title"], "⚗️ Refining: 1 Pill Made", "one pill"); Is(Card(none)["description"].ToString().StartsWith("**Newest pill:** Unknown Pill\n") && Card(none)["description"].ToString().Contains("Multiplier not read"), "says so");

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
        File.Delete(file); { Settings s = new Settings(file); s.Link = Link1; s.Cards = true; s.Mode = App.Refine; s.Save(); }
        using (Hidden a = Open(1, file)) { Is(a.link.Text == Link1 && a.cards.Checked, "the link survives"); a.cards.Checked = false; a.Close(); Same(a.F.Count, 0, "a start without pills sends nothing"); }
        using (Hidden a = Open(1, file))
        {
            Is(!a.cards.Checked, "so does the switch"); a.Turn(2); a.trial.PerformClick(); Is(Until(() => Note(a).Contains("Test sent")), "the test: " + Note(a)); Is(a.F.Count == 1 && a.F.Body(0).Contains("The Test Works") && a.F.Url(0) == Link1 + "?wait=true", "sends one message");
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

    /// <summary>A picture of the window. Windows takes one color (13, 11, 12) for "nothing was drawn here" while it copies, so the picture begins with it.</summary>
    static Bitmap Shot0(Control c) { Bitmap b = new Bitmap(c.Width, c.Height, PixelFormat.Format24bppRgb); using (Graphics g = Graphics.FromImage(b)) g.Clear(Color.FromArgb(13, 11, 12)); c.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); return b; }
    static void PictureOf(int size, string name, Action<Hidden> show, bool both = true)
    {
        using (Hidden a = Open(size / 100f))
        {
            show(a); if (!both) { using (Bitmap b = Shot0(a)) { b.Save(Path.Combine(dir, name + "-" + size + ".png"), ImageFormat.Png); } a.Close(); return; }
            // Windows Forms itself also cuts a window to the size of the screen. This goes around it.
            if (size >= 150) SetWindowPos(a.Handle, IntPtr.Zero, 0, 0, 440 * size / 100, App.High * size / 100, 0x16);
            using (Bitmap b = Shot0(a)) { b.Save(Path.Combine(dir, name + "-" + size + ".png"), ImageFormat.Png); }
            Same(a.Width, (int)Math.Round(440 * size / 100f), "width of " + name); Same(a.ClientSize.Height, (int)Math.Round(App.High * size / 100f), "height of " + name + " at " + size);
            // The same moment in the small window. No word may come near a button.
            a.Shrink(true); int wide = (int)Math.Round(App.BarWide * size / 100f), high = (int)Math.Round(App.BarHigh * size / 100f); Same(a.Size, new Size(wide, high), "size of small " + name + " at " + size);
            using (Bitmap b = Shot0(a))
            {
                b.Save(Path.Combine(dir, "small-" + name + "-" + size + ".png"), ImageFormat.Png);
                int from = (int)((a.TextEnd + 2) * size / 100), to = (a.mode == App.Mimic ? a.rec : a.start).Left - 1, most = 0; for (int x = from; x < to; x++) for (int y = 5 * size / 100; y < 50 * size / 100; y++) most = Math.Max(most, b.GetPixel(x, y).G);
                Is(most < 70, "free room before the buttons, small " + name + " at " + size + ": " + most);
            }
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

    /// <summary>Every page in one theme: WindowTest.exe theme 1 100</summary>
    static void ThemePictures(int theme, int size)
    {
        State body = new State { Seen = true, View = View.Gain, Kind = "Physique", Gain = "+12.6Sx Physique", LastGain = Ago(0), Text = "Cultivating: +12.6Sx Physique" }, qi = new State { Seen = true, View = View.Gain, Kind = "Qi", Gain = "+35.2Sx Qi", LastGain = Ago(0), Text = "Cultivating: +35.2Sx Qi" };
        int n = 0; Action<string, Action<Hidden>> of = (name, show) => PictureOf(size, "theme" + theme + "-" + (++n).ToString("00") + "-" + name, a => { a.Paint0(theme); show(a); for (int i = 0; i < 40; i++) a.After(.033); a.Tick(); }, !name.StartsWith("small-"));
        Action<Hidden, State> train = (a, s) => { a.Go(App.Cultivate); a.G.Lit = new bool?[] { true, false, true, true }; a.G.Left = new TimeSpan(3, 12, 0); a.link.Text = Link1; a.afk.Checked = true; Train(a, s); };
        of("watch", a => train(a, body)); of("pills", a => { a.feed.Checked = a.wishes[0].Checked = a.wishes[2].Checked = a.wishes[3].Checked = true; a.G.PillWords_ = "NO SERVER 2X"; train(a, qi); a.Turn(App.Feeding); });
        of("auto", a => { a.claim.Checked = a.herbs.Checked = a.stats.Checked = true; a.G.ClaimWords_ = "NEXT IN 2:15"; a.G.HerbWords_ = "READY IN 7:11"; a.G.Card = a.Today().AddMinutes(107); train(a, body); a.Turn(App.Messages); });
        of("totals", a => { a.G.Week = Days7(); a.daily.Checked = true; train(a, body); a.Turn(App.Sums); }); of("discord", a => { train(a, qi); a.Turn(App.Discord); });
        of("waning", a => train(a, new State { Kind = theme == 0 ? "Qi" : "Physique", Gain = theme == 0 ? "+35.2Sx Qi" : "+12.6Sx Physique", LastGain = Ago(31), Text = "No gain seen for 31 seconds." })); of("almost", a => train(a, new State { Kind = theme == 0 ? "Physique" : "Qi", Gain = "+12.6Sx Physique", LastGain = Ago(50), Text = "No gain seen for 50 seconds." })); of("stopped", a => train(a, new State { Alerted = true, Alerts = 1, Kind = "Physique", Gain = "+12.6Sx Physique", LastGain = Ago(75), Text = "Not cultivating. Alert sent." }));
        of("paused", a => { train(a, body); a.pause.PerformClick(); a.After(28); }); of("idle", a => a.Go(App.Cultivate)); of("linking", a => { a.Go(App.Cultivate); a.start.PerformClick(); });
        of("ring", a => { Play(a); Status s = Some(Step.Ring); s.Closing = .4; a.P.See = s; }); of("fire", a => { Play(a); Fire(a, .45); }); of("tally", a => { Play(a); Give(a, P(910), P(1000), P(640), P(910), P(875), P(910)); a.Turn(App.Pills); });
        of("log", a => { Tale(a, false); a.Turn(App.Logbook); }); of("alchemy-idle", a => { a.link.Text = Link1; a.Turn(App.Discord); }); of("alchemy-stopped", a => { Play(a); a.P.See = new Status { On = false, StoppedWhy = "Refine again is grey: the herbs are used up." }; a.P.On = false; });
        of("macro", a => { a.M.With("Farm Loop", "Boss Rotation", "Daily Quests"); a.Go(App.Mimic); a.rounds.Number = 10; a.Tick(); a.start.PerformClick(); a.M.See = Turn(3, 10, 9000); }); of("macros", a => { a.M.With("Alchemy Walk", "Boss Rotation", "Daily Quests", "Farm Loop", "Night Run"); a.Go(App.Mimic); a.Turn(App.Shelf); }); of("record", a => { a.Go(App.Mimic); a.rec.PerformClick(); a.M.See = new MacroStatus { Mode = MacroMode.Recording, Milliseconds = 23000, Inputs = 41 }; });
        Action<Hidden, BossStage, Action<BossStatus>> fight = (a, stage, more) => { a.Go(App.Fight); a.burns.Checked = true; a.start.PerformClick(); BossStatus s = Foe0(stage); if (more != null) more(s); a.B.See = s; };
        of("boss-idle", a => a.Go(App.Fight)); of("boss-fight", a => fight(a, BossStage.Fight, null)); of("boss-low", a => fight(a, BossStage.Fight, s => { s.Health = .12; s.Fight = TimeSpan.FromSeconds(97); }));
        of("boss-check", a => fight(a, BossStage.Check, s => { s.Key = 'F'; s.Far = .6; s.Text = "Skill check: press F."; })); of("boss-mash", a => fight(a, BossStage.Check, s => { s.Key = 'E'; s.Mash = true; s.Far = .55; s.Text = "Skill check: press E many times."; }));
        of("boss-summon", a => fight(a, BossStage.Summon, s => { s.Health = -1; s.Locked = false; s.Name = s.Grade = ""; s.Text = "Burning a Boss Summon Ticket."; })); of("boss-won", a => fight(a, BossStage.Won, s => { s.Health = -1; s.Locked = false; s.Kills = 2; s.Last = TimeSpan.FromSeconds(104); s.Text = "Han Bi-Ryeong is defeated."; }));
        of("boss-stopped", a => { fight(a, BossStage.Look, null); a.After(.1); a.B.StopItself("No Boss Summon Tickets are left."); });
        of("boss-all", a => { fight(a, BossStage.Summon, s => s.Tickets = 23); a.most.Number = 51; a.Tick(); }); of("boss-skills", a => { fight(a, BossStage.Fight, null); a.Turn(App.Skills); }); of("boss-discord", a => { a.link.Text = Link1; fight(a, BossStage.Won, s => { s.Health = -1; s.Kills = 5; s.Last = TimeSpan.FromSeconds(104); s.Text = "Han Bi-Ryeong is defeated."; }); a.Turn(App.Discord); }); of("boss-still", a => fight(a, BossStage.Check, s => { s.Key = '.'; s.Far = .4; s.Text = "Skill check: do not move."; })); of("boss-hard", a => { a.Go(App.Fight); a.burns.Checked = true; a.most.Number = 50; a.grades.Go(-1); }); of("boss-no-link", a => { a.Go(App.Fight); a.Turn(App.Discord); a.every.Number = 50; }); of("boss-done", a => { fight(a, BossStage.Look, null); a.After(.1); a.B.See.Tickets = 5; a.B.StopItself("Done: 5 tickets used."); a.B.See.Finished = true; }); of("boss-key", a => { a.Go(App.Fight); a.Turn(App.Skills); a.skills[2].PerformClick(); });
        of("settings", a => { a.Go(App.Cultivate); a.Gear(true); });
        for (int i = 0; i < Tip.Pages.Length; i++) { int page = i; of("tips" + page, a => { a.Go(App.Cultivate); a.Gear(true); a.hints.PerformClick(); a.topics[page].PerformClick(); }); }
        of("small-boss", a => { fight(a, BossStage.Fight, null); a.Shrink(true); }); of("small-watch", a => { train(a, body); a.Shrink(true); }); of("small-qi", a => { train(a, qi); a.Shrink(true); for (int i = 0; i < 900; i++) a.After(.033); }); of("small-ring", a => { Play(a); Status s = Some(Step.Ring); s.Closing = .4; a.P.See = s; a.Shrink(true); }); of("small-macro", a => { a.M.With("Farm Loop"); a.Go(App.Mimic); a.start.PerformClick(); a.M.See = Turn(3, 10, 9000); a.Shrink(true); }); of("small-idle", a => { a.Go(App.Cultivate); a.Shrink(true); });
    }
    /// <summary>One moment of a fight, with made-up numbers.</summary>
    static BossStatus Foe0(BossStage stage) { return new BossStatus { On = true, GameInFront = true, Locked = true, Stage = stage, Text = "Fighting Han Bi-Ryeong.", Name = "Han Bi-Ryeong, the Dawn Sky", Grade = "Nightmare", Health = .62, Kills = 1, Checks = 7, Tickets = 1, Fight = TimeSpan.FromSeconds(41) }; }
    /// <summary>What is new, and nothing else: WindowTest.exe only Peek</summary>
    static void Peek()
    {
        foreach (int size in new[] { 100 })
        {
            Action<Hidden> train = a => { a.G.Lit = new bool?[] { true, false, true, true }; a.G.Left = new TimeSpan(3, 12, 0); a.Go(App.Cultivate); Train(a, new State { Seen = true, View = View.Gain, Kind = "Qi", Gain = "+137.8Sx Qi", LastGain = Ago(0), Text = "Cultivating: +137.8Sx Qi" }); a.Tick(); };
            PictureOf(size, "new-idle", a => { a.Go(App.Cultivate); a.Tick(); });
            PictureOf(size, "new-watch", a => { a.link.Text = Link1; train(a); });
            PictureOf(size, "new-paused", a => { a.link.Text = Link1; train(a); a.pause.PerformClick(); a.After(28); });
            PictureOf(size, "new-auto", a => { a.link.Text = Link1; a.claim.Checked = a.herbs.Checked = a.stats.Checked = true; a.G.ClaimWords_ = "NEXT IN 2:15"; a.G.HerbWords_ = "READY IN 7:11"; train(a); a.Turn(App.Messages); a.Tick(); });
            PictureOf(size, "new-totals", a => { a.link.Text = Link1; a.G.Week = Days7(); a.daily.Checked = true; train(a); a.Turn(App.Sums); a.Tick(); });
            PictureOf(size, "new-settings", a => { a.Go(App.Cultivate); a.Gear(true); a.Tick(); });
        }
    }
    static void WatchPictures(int size)
    {
        Action<string, Action<Hidden>> of = (name, show) => PictureOf(size, "watch-" + name, a => { a.Go(App.Cultivate); show(a); });
        State qi = new State { Seen = true, View = View.Gain, Kind = "Qi", Gain = "+137.8Sx Qi", LastGain = Ago(0), Text = "Cultivating: +137.8Sx Qi" };
        of("totals", a => { a.link.Text = Link1; a.G.Week = Days7(); a.daily.Checked = true; Train(a, qi); a.Turn(App.Sums); a.Tick(); });
        of("auto", a => { a.link.Text = Link1; a.claim.Checked = a.herbs.Checked = a.stats.Checked = true; a.G.ClaimWords_ = "NEXT IN 2:15"; a.G.HerbWords_ = "READY IN 7:11"; a.G.Card = a.Today().AddMinutes(107); Train(a, qi); a.Turn(App.Messages); a.Tick(); });
        of("signs", a => { a.link.Text = Link1; a.G.Lit = new bool?[] { true, false, true, true }; a.G.Left = new TimeSpan(3, 12, 0); Train(a, qi); });
        of("idle", a => { });
        of("idle-ready", a => { a.link.Text = Link1; a.Tick(); });
        of("linking", a => { a.link.Text = Link1; a.start.PerformClick(); for (int n = 0; n < 30; n++) a.After(.033); });
        of("no-link", a => { a.start.PerformClick(); Look(a, new State { LastGain = a.Today(), Text = "No gain seen for 3 seconds." }); a.After(.1); });
        of("qi", a => Train(a, qi));
        of("physique", a => { a.afk.Checked = true; a.G.Next = Hidden.Day.AddSeconds(5400); Train(a, new State { Seen = true, View = View.Gain, Kind = "Physique", Gain = "+104.6Sx Physique", LastGain = Ago(0), Text = "Cultivating: +104.6Sx Physique" }); a.G.Next = a.Today().AddSeconds(512); a.Tick(); });
        of("long-gain", a => Train(a, new State { Seen = true, View = View.Gain, Kind = "Physique", Gain = "+1,234.56NoSpDc Physique", LastGain = Ago(0), Text = "Cultivating: +1,234.56NoSpDc Physique" }));
        of("draining", a => Train(a, new State { Kind = "Qi", Gain = "+137.8Sx Qi", LastGain = Ago(31), Text = "No gain seen for 31 seconds." }));
        of("no-help", a => Train(a, new State { Alerted = true, Alerts = 1, Kind = "Physique", Gain = "+137.8Sx Physique", LastGain = Ago(312), Text = "Not cultivating. Pressing Physique did not help. Alert sent." }));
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
        of("clicks", a => { a.afk.Checked = true; Train(a, qi); a.G.Next = a.Today().AddSeconds(272); a.Tick(); });
        of("pills-page", a => { a.Turn(App.Feeding); a.feed.Checked = true; a.wishes[0].Checked = true; Train(a, qi); a.G.PillWords_ = "3:52 LEFT"; a.Tick(); });
        of("pills-boosts", a => { a.Turn(App.Feeding); a.feed.Checked = true; foreach (int n in new[] { 0, 1, 2, 3 }) a.wishes[n].Checked = true; a.needs[1].Checked = false; Train(a, qi); a.G.PillWords_ = "NO SERVER 2X"; a.Tick(); });
        of("pills-off", a => { a.Turn(App.Feeding); a.wishes[2].Checked = a.wishes[3].Checked = true; a.needs[3].Checked = false; a.Tick(); });
        of("pills-body", a => { a.Turn(App.Feeding); a.feed.Checked = a.wishes[1].Checked = a.wishes[2].Checked = true; Train(a, new State { Seen = true, View = View.Gain, Kind = "Physique", Gain = "+306.6T Physique", LastGain = Ago(0), Text = "Cultivating: +306.6T Physique" }); a.G.PillWords_ = "PAUSED"; a.Tick(); });
        of("pills", a => { a.Turn(App.Feeding); a.afk.Checked = a.feed.Checked = true; Train(a, qi); a.G.Next = a.Today().AddSeconds(272); a.G.PillWords_ = "3:52 LEFT"; a.Tick(); });
        of("pills-trouble", a => { a.Turn(App.Feeding); a.feed.Checked = true; Train(a, qi); a.G.PillWords_ = "CANNOT TAKE"; a.Tick(); });
        of("pills-idle", a => { a.Turn(App.Feeding); a.link.Text = Link1; a.feed.Checked = true; a.Tick(); });
        of("discord-card", a => { a.Turn(App.Messages); a.stats.Checked = true; Train(a, qi); a.G.Card = a.Today().AddSeconds(725); a.Tick(); });
        of("discord-card-long", a => { a.Turn(App.Messages); a.stats.Checked = true; Train(a, qi); a.G.Card = a.Today().AddSeconds(10800); a.Tick(); });
        of("discord-card-no-link", a => { a.Turn(App.Messages); a.stats.Checked = true; a.Tick(); });
        of("discord-card-no-alerts", a => { a.Turn(App.Messages); a.link.Text = Link1; a.stats.Checked = true; a.alerts.Checked = false; });
        of("herbs", a => { a.Turn(App.Messages); a.stats.Checked = a.herbs.Checked = true; Train(a, qi); a.G.Card = a.Today().AddSeconds(725); a.G.HerbWords_ = "READY IN 7:11"; a.Tick(); });
        of("herbs-ready", a => { a.Turn(App.Messages); a.herbs.Checked = true; Train(a, qi); a.G.HerbWords_ = "HARVEST NOW"; a.Tick(); });
        of("herbs-empty", a => { a.Turn(App.Messages); a.herbs.Checked = true; Train(a, qi); a.G.HerbWords_ = "NOTHING PLANTED"; a.Tick(); });
        of("herbs-no-link", a => { a.Turn(App.Messages); a.herbs.Checked = true; a.Tick(); });
        of("settings", a => { a.stats.Checked = true; a.often.Number = 180; a.Gear(true); });
        of("tested", a => { a.link.Text = Link1; a.Turn(App.Discord); a.trial.PerformClick(); a.Turn(App.Watching); Until(() => a.Note.StartsWith("Test sent")); });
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

    static readonly string[] Names = { "Farm Loop", "Herb Run", "Boss Rotation", "Sell All", "Daily Quests", "Macro 1", "Macro 2", "A Very Long Name That Does Not Fit In Its Row" };
    static void MacroPictures(int size)
    {
        Action<string, Action<Hidden>, int> of = (name, show, saved) => PictureOf(size, "macro-" + name, a => { a.M.With(Names.Take(saved).ToArray()); a.Go(App.Mimic); a.Tick(); if (saved > 0) a.picker.Go(1); show(a); a.Tick(); });
        Action<Hidden, MacroStatus> run = (a, s) => { a.M.See = s; for (int n = 0; n < 40; n++) a.After(.033); };
        // A made-up recording: some busy moments and some quiet ones.
        Action<Hidden, int> tape = (a, ms) => { a.rec.PerformClick(); int inputs = 0; for (int at = 500; at <= ms; at += 500) { inputs += Math.Max(0, (int)(5 + 5 * Math.Sin(at / 900.0) + 3 * Math.Sin(at / 370.0))); a.M.See = Tape(at, inputs); a.After(.5); } run(a, a.M.See); };
        of("empty", a => { }, 0); of("empty-list", a => a.Turn(App.Shelf), 0); of("idle", a => { }, 1); of("idle-many", a => { a.rounds.Number = 10; a.speed.Number = 150; }, 7); of("until-stopped", a => a.rounds.Number = 101, 3); of("long-name", a => { a.picker.Go(-1); a.rounds.Number = 100; a.speed.Number = 75; }, 8);
        of("rec-hour", a => { a.rec.PerformClick(); run(a, Tape(4512000, 20311)); }, 0); of("rec-waiting", a => { a.rec.PerformClick(); run(a, a.M.See); }, 3); of("rec", a => tape(a, 24500), 3); of("rec-long", a => tape(a, 95000), 0); of("rec-away", a => { tape(a, 24500); MacroStatus s = a.M.See; run(a, Tape(s.Milliseconds, s.Inputs, true)); }, 3); of("rec-saved", a => { tape(a, 24500); a.rec.PerformClick(); a.After(.1); }, 3); of("rec-list", a => { a.Turn(App.Shelf); tape(a, 9000); }, 3);
        of("play", a => { a.rounds.Number = 10; a.start.PerformClick(); run(a, Turn(3, 10, 15000)); }, 3); of("play-endless", a => { a.rounds.Number = 101; a.start.PerformClick(); run(a, Turn(38, 0, 6000)); }, 3); of("play-hundred", a => { a.rounds.Number = 100; a.start.PerformClick(); run(a, Turn(100, 100, 21000)); }, 3); of("play-waiting", a => { a.start.PerformClick(); run(a, a.M.See); }, 3); of("play-away", a => { a.rounds.Number = 10; a.start.PerformClick(); run(a, Turn(3, 10, 15000, 24000, true)); }, 3); of("play-list", a => { a.Turn(App.Shelf); a.start.PerformClick(); run(a, Turn(1, 1, 9000)); }, 6);
        of("done", a => { a.rounds.Number = 10; a.start.PerformClick(); run(a, Turn(10, 10, 23900)); a.M.End(""); a.After(.1); a.After(2); }, 3); of("stopped", a => { a.start.PerformClick(); a.M.End("Roblox was closed, so the macro stopped."); a.After(.1); a.Time = Math.Floor(a.Time) + 2; }, 3); of("refused", a => { a.P.On = true; a.start.PerformClick(); }, 3);
        of("list-few", a => a.Turn(App.Shelf), 3); of("list", a => a.Turn(App.Shelf), 8); of("list-end", a => { a.Turn(App.Shelf); Key(a.shelf, Keys.End); }, 8); of("covered", a => { a.start.PerformClick(); MacroStatus s = Turn(1, 1, 9000, 24000, true); s.Text = "Waiting. Something covers the game where the next click belongs."; run(a, s); }, 3); of("rename", a => { a.Turn(App.Shelf); a.rename.PerformClick(); }, 5); of("delete", a => { a.Turn(App.Shelf); a.remove.PerformClick(); }, 5);
        of("key-waiting", a => Chip(a, 3), 3); of("key-long", a => { Choose(a, 2, Keys.Control | Keys.Shift | Keys.F5); Choose(a, 3, Keys.Control | Keys.Alt | Keys.Shift | Keys.PageDown); a.After(10); }, 3); of("key-middle", a => { Choose(a, 2, Keys.Scroll); Choose(a, 3, Keys.PageDown); a.After(10); }, 3);
        Hidden.Taken.Add(Keys.F4); of("key-taken", a => { }, 3); Hidden.Taken.Clear();
    }

    /// <summary>The three signs in their states: off, running, stopped by itself, and the dark half of that. In real size, and six times as large.</summary>
    static void Signs(int size)
    {
        float k = size / 100f; int high = (int)(40 * k), wide = (int)(152 * k);
        using (Hidden a = Open(k)) using (Bitmap all = new Bitmap(4 * (wide + 12) + 12, 3 * (high + 12) + 12)) using (Bitmap large = new Bitmap(4 * 6 * (int)(48 * k), 3 * 6 * high))
        {
            using (Graphics g = Graphics.FromImage(all)) using (Graphics h = Graphics.FromImage(large))
            {
                g.Clear(Ink.Back); h.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor; h.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                for (int n = 0; n < 3; n++) for (int i = 0; i < 4; i++)
                {
                    ModeTab t = a.modes[n]; t.Set(false, i == 0 ? Light.Off : i == 1 ? Light.On : Light.Look, i != 3, "x");
                    using (Bitmap b = new Bitmap(t.Width, t.Height)) { t.DrawToBitmap(b, new Rectangle(Point.Empty, b.Size)); g.DrawImageUnscaled(b, 12 + i * (wide + 12), 12 + n * (high + 12)); h.DrawImage(b, new Rectangle(i * 6 * (int)(48 * k), n * 6 * high, 6 * (int)(48 * k), 6 * high), 0, 0, (int)(48 * k), high, GraphicsUnit.Pixel); }
                }
            }
            all.Save(Path.Combine(dir, "signs-" + size + ".png"), ImageFormat.Png); large.Save(Path.Combine(dir, "signs-large-" + size + ".png"), ImageFormat.Png); a.Close();
        }
    }

    static void Pictures(int size)
    {
        usual = true;
        Signs(size); MacroPictures(size); WatchPictures(size);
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
        PictureOf(size, "still-qi", a => { a.calm.Checked = true; a.Go(App.Cultivate); Train(a, new State { Seen = true, View = View.Gain, Kind = "Qi", Gain = "+137.8Sx Qi", LastGain = Ago(0), Text = "Cultivating: +137.8Sx Qi" }); });
        PictureOf(size, "still-watching", a => { a.calm.Checked = true; Play(a); a.After(1.3); }); PictureOf(size, "still-fire", a => { a.calm.Checked = true; Play(a); Fire(a, .45); });
        PictureOf(size, "still-macro", a => { a.calm.Checked = true; a.M.With("Farm Loop"); a.Go(App.Mimic); a.rounds.Number = 10; a.start.PerformClick(); a.M.See = Turn(3, 10, 15000); a.After(1); });
        PictureOf(size, "settings-key", a => { a.Gear(true); a.chips[2].PerformClick(); });
        PictureOf(size, "settings", a => a.Gear(true)); PictureOf(size, "settings-add", a => { a.Gear(true); Over(a.maker, true); }); PictureOf(size, "settings-copied", a => { a.Gear(true); Over(a.maker, true); a.maker.PerformClick(); }); PictureOf(size, "settings-calm", a => { a.Gear(true); a.calm.Checked = true; });
        PictureOf(size, "key-waiting", a => Chip(a, 0));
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


    // ---- For docs/make.py: test\WindowTest.exe film <folder> [size], and test\WindowTest.exe art <folder>

    /// <summary>Some moments of each theme, picture by picture: 0-00.png and so on. All of it is made up. docs/make.py lets one theme fade into the next.</summary>
    static void Film(string folder, int size)
    {
        const int Long = 34; const double Beat = .066;
        Directory.CreateDirectory(folder); foreach (string old in Directory.GetFiles(folder, "*.png")) File.Delete(old);
        for (int theme = 0; theme < Ink.Looks.Length; theme++) using (Hidden a = OpenWatch(size / 100f))
        {
            a.Paint0(theme); a.link.Text = Link1; a.G.Lit = new bool?[] { true, true, true, true }; a.G.Left = new TimeSpan(3, 12, 0);
            bool ring = theme == 2, fire = theme == 3, qi = theme == 1 || theme == 5;
            if (ring || fire) { a.Go(App.Refine); Play(a); } else { a.Go(App.Cultivate); a.afk.Checked = true; Train(a, new State { Seen = true, View = View.Gain, Kind = qi ? "Qi" : "Physique", Gain = qi ? "+35.2Sx Qi" : "+12.6Sx Physique", LastGain = Ago(0), Text = qi ? "Cultivating: +35.2Sx Qi" : "Cultivating: +12.6Sx Physique" }); }
            for (int n = -30; n < Long; n++)
            {
                double t = Math.Max(0, n) / (double)Long;
                if (ring) { Status s = Some(Step.Ring); s.Closing = Math.Max(0, 1 - Math.Max(0, n) % 17 / 14.0); a.P.See = s; }
                if (fire) { Status s = Some(Step.Fire); double drift = .09 * Math.Sin(t * 4.2 - .6); s.ZoneTop = .34 + drift; s.ZoneBottom = .60 + drift; s.Ball = .47 + drift * .8 + .05 * Math.Sin(t * 11); a.P.See = s; }
                if (!ring && !fire) { State s = a.G.See; a.G.See = new State { Seen = true, View = View.Gain, Kind = s.Kind, Gain = s.Gain, Text = s.Text, LastGain = a.Today() }; }
                a.After(Beat / 2); a.After(Beat / 2); if (n < 0) continue;
                using (Bitmap b = Shot0(a)) b.Save(Path.Combine(folder, theme + "-" + n.ToString("00") + ".png"), ImageFormat.Png);
            }
            a.Close();
        }
    }
    /// <summary>Only the picture of each theme, without a word or a button: art0-red.png and art0-blue.png and so on.</summary>
    static void Art0(string folder, float k)
    {
        Directory.CreateDirectory(folder); Rectangle all = new Rectangle(0, 0, (int)(440 * k), (int)(App.High * k));
        for (int theme = 0; theme < Ink.Looks.Length; theme++) foreach (bool cold in new[] { false, true })
        {
            Ink.Use(theme); Ink.Cold = cold; Ink.Look.Colors(); Scene s = new Scene { Mode = App.Cultivate, K = k, Act = Act.Run, Cold = cold, Level = 1, Turn = 4, Wait = 60, Big = "", Small = "", Third = "", Color = Ink.Text, Mood = Ink.Cult };
            using (Bitmap b = new Bitmap(all.Width, all.Height, PixelFormat.Format32bppRgb)) using (Canvas c = new Canvas())
            {
                Bitmap ground = Canvas.New(all.Width, all.Height); using (Graphics g = Graphics.FromImage(ground)) { g.Clear(Ink.Back); Ink.Smooth(g); g.ScaleTransform(k, k); Ink.Look.Ground(g, s); }
                c.Begin(all, k, ground); Ink.Look.Move(c, s); using (Graphics g = Graphics.FromImage(b)) c.End(g); Canvas.Forget(ground);
                b.Save(Path.Combine(folder, "art" + theme + (cold ? "-blue" : "-red") + ".png"), ImageFormat.Png);
            }
            Ink.Look.Drop();
        }
    }

    /// <summary>The boss scenes of Blade and Incense in every state, without a window: WindowTest.exe 2 only BladeAndIncenseFights. One sheet for each size, with the small signs in the last row.</summary>
    static void BladeAndIncenseFights()
    {
        if (theme0 != 2 && theme0 != 3) return;
        Func<Act, double, Scene> at = (act, life) => new Scene { Mode = App.Fight, Act = act, Health = life, Locked = act == Act.Fight || act == Act.Check, Turn = 6.2, Color = act == Act.Check || act == Act.Done ? Ink.Gold : act == Act.Off ? Ink.Dim : act == Act.Stop ? Ink.Warn : Ink.Text, Mood = Ink.Foe };
        Func<Scene, string, string, Scene> says = (s, big, small) => { s.Big = big; s.Small = small; return s; }; List<Scene> all = new List<Scene>(); Ink.Use(theme0);
        all.Add(says(at(Act.Off, -1), "IDLE", "")); all.Add(says(at(Act.Seek, -1), "WAITING", "FOR THE BOSS")); all.Add(says(at(Act.Stop, -1), "STOPPED", "BY ITSELF"));
        foreach (double burnt in new[] { .1, .5, .75, .95 }) { Scene s = says(at(Act.Summon, -1), "CALLING", "TICKET 2 OF 5"); s.Turn = 4.2 * (3 + burnt); all.Add(s); }
        foreach (double life in new[] { 1, .62, .33, .12, .02 }) all.Add(says(at(Act.Fight, life), (int)(100 * life) + "%", "Han Bi-Ryeong, Heaven-Defying"));
        foreach (double turn in new[] { .5, .75, .8, .9 }) { Scene s = says(at(Act.Fight, .8), "80%", "Han Bi-Ryeong, Nightmare"); s.Turn = 2.5 * (4 + turn); s.Locked = turn > .75; all.Add(s); }
        foreach (double far in new[] { 0, .3, .6, 1 }) foreach (bool mash in new[] { false, true }) { Scene s = says(at(Act.Check, .5), mash ? "E" : "F", mash ? "SPAM IT" : "PRESS IT"); s.Mash = mash; s.Far = far; all.Add(s); }
        foreach (double flash in new[] { .9, .5, .2, 0 }) { Scene s = says(at(Act.Done, 0), "WON", "IN 1:44"); s.Flash = flash; all.Add(s); } { Scene s = says(at(Act.Fight, .5), "50%", "The boss"); s.Flash = .6; all.Add(s); }
        foreach (Act act in new[] { Act.Seek, Act.Summon, Act.Fight }) { Scene s = says(at(act, .75), "STILL", "PERFORMANCE MODE"); s.Turn = 0; s.Still = true; all.Add(s); }
        foreach (int size in new[] { 100, 150, 200 })
        {
            Ink.Use(theme0); float k = size / 100f; int w = (int)(440 * k), h = (int)(480 * k), t = (int)(48 * k), wide = 7, rows = (all.Count + wide - 1) / wide; Look l = Ink.Look; Dictionary<string, Bitmap> grounds = new Dictionary<string, Bitmap>(); Rectangle whole = new Rectangle(0, 0, w, h), stage = Rectangle.Round(new RectangleF(l.Stage.X * k, l.Stage.Y * k, l.Stage.Width * k, l.Stage.Height * k));
            using (Bitmap sheet = new Bitmap(w * wide, h * rows + 2 * t + 8, PixelFormat.Format24bppRgb)) using (Graphics to = Graphics.FromImage(sheet)) using (Canvas c = new Canvas()) using (Canvas tiny = new Canvas())
            {
                double slow = 0, macro;
                {
                    // A macro is the measure for the power that a fight may take.
                    Scene s = new Scene { Mode = App.Mimic, Act = Act.Play, K = k, Turn = 6, Swept = .4, Round = 3, Rounds = 10, Macros = 1, Chosen = 0, Color = Ink.Text, Mood = Ink.Violet }; Bitmap ground = Canvas.New(w, (int)(738 * k)); using (Graphics g = Graphics.FromImage(ground)) { Ink.Smooth(g); g.ScaleTransform(k, k); l.Ground(g, s); }
                    Action draw = () => { c.Begin(stage, k, ground); l.Move(c, s); }; draw(); macro = Quickest(s, draw); Canvas.Forget(ground);
                }
                for (int n = 0; n < all.Count; n++)
                {
                    Scene s = all[n]; s.K = k; s.Mini = false; string sky = l.Sky(s); Bitmap ground; if (!grounds.TryGetValue(sky, out ground)) { grounds[sky] = ground = Canvas.New(w, (int)(738 * k)); using (Graphics g = Graphics.FromImage(ground)) { g.Clear(Ink.Back); Ink.Smooth(g); g.ScaleTransform(k, k); l.Ground(g, s); using (Font f = Ink.Font(l.ModeSize)) Ink.Spaced(g, "Boss", f, Ink.Text, l.Modes[3].X, Ink.Middle(f, 63), 0, 0); for (int i = 0; i < 3; i++) using (Font f = Ink.Font(l.Facts[i].NameSize)) Ink.Spaced(g, new[] { "Kills", "Skill checks", "Tickets" }[i], f, Ink.Dim, l.Facts[i].NameX, Ink.Middle(f, l.Facts[i].NameY), 0, 0); } }
                    Point place = new Point(w * (n % wide), h * (n / wide)); Art.Put(to, ground, new Rectangle(place, new Size(w, h)), whole); Action draw = () => { c.Begin(stage, k, ground); l.Move(c, s); }; draw(); double each = Quickest(s, draw); slow = Math.Max(slow, each); if (size == 100) Console.WriteLine(s.Act + " " + s.Health + ": " + each.ToString("0.00") + " ms"); bool apart = !l.Stage.Contains(l.Words); if (!apart) l.Say(c, s); c.End(to, place); if (apart) { RectangleF q = l.Words; tiny.Begin(Rectangle.Round(new RectangleF(q.X * k, q.Y * k, q.Width * k, q.Height * k)), k, ground); l.Say(tiny, s); tiny.End(to, place); }
                    if (l.Pace(s) == 0) { byte[] one = Points(c, stage, k, ground, l, s, 6), two = Points(c, stage, k, ground, l, s, 9.7); Is(one.SequenceEqual(two), s.Act + " stands still"); }
                    s.Mini = true; Bitmap bar = Canvas.New((int)(340 * k), (int)(56 * k)); using (Graphics g = Graphics.FromImage(bar)) { g.Clear(Ink.Back); Ink.Smooth(g); g.ScaleTransform(k, k); l.Bar(g, s); } tiny.Begin(new Rectangle(0, 0, t, t), k, bar); l.Tiny(tiny, s); tiny.End(to, new Point((t + 4) * (n % (w * wide / (t + 4))), h * rows + 4)); s.Mini = false; Canvas.Forget(bar);
                }
                foreach (Bitmap b in grounds.Values) Canvas.Forget(b); sheet.Save(Path.Combine(dir, "fights" + theme0 + "-" + size + ".png"), ImageFormat.Png); Is(slow < 5 * macro + 2, "each picture is quick at " + size + ": " + slow.ToString("0.0") + " ms at most, and a macro takes " + macro.ToString("0.0")); Console.WriteLine(size + ": " + slow.ToString("0.00") + " ms at most, a macro " + macro.ToString("0.00"));
            }
        }
    }
    /// <summary>The shortest time of many, because something else may run on this PC.</summary>
    static double Quickest(Scene s, Action draw) { double best = 1e9; for (int i = 0; i < 14; i++) { s.Turn += .001; Stopwatch time = Stopwatch.StartNew(); draw(); best = Math.Min(best, time.Elapsed.TotalMilliseconds); } return best; }
    /// <summary>What it draws at this time.</summary>
    static byte[] Points(Canvas c, Rectangle stage, float k, Bitmap ground, Look l, Scene s, double turn)
    {
        s.Turn = turn; using (Bitmap b = new Bitmap(stage.Width, stage.Height, PixelFormat.Format24bppRgb)) using (MemoryStream m = new MemoryStream()) { using (Graphics g = Graphics.FromImage(b)) { c.Begin(stage, k, ground); l.Move(c, s); c.End(g, new Point(-stage.X, -stage.Y)); } b.Save(m, ImageFormat.Bmp); return m.ToArray(); }
    }

    // ---- The boss: every moment of its scene on one sheet, in the theme that was chosen. WindowTest.exe 4 only BossScenes

    static Bitmap BossScene(Scene s)
    {
        float k = s.K; Rectangle all = new Rectangle(0, 0, (int)Math.Round(440 * k), (int)Math.Round(App.High * k)); Bitmap b = new Bitmap(all.Width, all.Height, PixelFormat.Format32bppRgb), ground = Canvas.New(all.Width, all.Height);
        using (Canvas c = new Canvas()) { using (Graphics g = Graphics.FromImage(ground)) { g.Clear(Ink.Back); Ink.Smooth(g); g.ScaleTransform(k, k); Ink.Look.Ground(g, s); } c.Begin(all, k, ground); Ink.Look.Move(c, s); using (Graphics g = Graphics.FromImage(b)) c.End(g); Canvas.Forget(ground); }
        return b;
    }
    static Bitmap BossTiny(Scene s)
    {
        float k = s.K; Rectangle all = new Rectangle(0, 0, (int)Math.Round(340 * k), (int)Math.Round(56 * k)); int at = (int)Math.Round(4 * k), d = (int)Math.Round(48 * k); Bitmap b = new Bitmap(all.Width, all.Height, PixelFormat.Format32bppRgb), ground = Canvas.New(all.Width, all.Height);
        using (Canvas c = new Canvas()) { using (Graphics g = Graphics.FromImage(ground)) { g.Clear(Ink.Back); Ink.Smooth(g); g.ScaleTransform(k, k); Ink.Look.Bar(g, s); } c.Begin(new Rectangle(at, at, d, d), k, ground, new Point(at, at)); Ink.Look.Tiny(c, s); using (Graphics g = Graphics.FromImage(b)) { Art.Put(g, ground, 0, 0); c.End(g, new Point(at, at)); } Canvas.Forget(ground); }
        return b;
    }
    /// <summary>How long one picture of a scene takes, in milliseconds. The quickest of many rows counts, so that another program does not matter. WindowTest.exe 5 only BossCost</summary>
    static void BossCost()
    {
        Ink.Use(theme0); Look l = Ink.Look; Func<int, Act, Scene> of = (mode, act) => new Scene { Mode = mode, K = 1, Act = act, Locked = true, Key = 'F', Color = Ink.Text, Mood = Ink.Foe, Round = 3, Rounds = 1, Macros = 1, Chosen = 0, Small = "" }; Rectangle part = Rectangle.Round(l.Stage); Bitmap ground = Canvas.New(440, App.High);
        using (Canvas c = new Canvas()) foreach (Scene s in new[] { of(App.Cultivate, Act.Run), of(App.Mimic, Act.Play), of(App.Fight, Act.Fight), of(App.Fight, Act.Check), of(App.Fight, Act.Summon) })
        {
            double least = 1e9; int pace = Math.Max(1, l.Pace(s)); for (int row = 0; row < 40; row++) { Stopwatch w = Stopwatch.StartNew(); for (int n = 0; n < 10; n++) { s.Turn = 4 + (row * 10 + n) * pace / 1000.0; s.Swept = .3 + n * .0005; s.Health = .7 - row * .002; s.Level = .7; s.Far = n / 10.0; c.Begin(part, 1, ground); l.Move(c, s); } least = Math.Min(least, w.Elapsed.TotalMilliseconds / 10); }
            Console.WriteLine("  " + l.Name + ", " + s.Mode + " " + s.Act + ": " + least.ToString("0.00") + " ms for a picture, each " + pace + " ms: " + (100 * least / pace).ToString("0.0") + " %");
        }
        Canvas.Forget(ground); Ink.Use(0);
    }
    static long Sum(Bitmap b) { long n = 17; for (int y = 0; y < b.Height; y += 2) for (int x = 0; x < b.Width; x += 2) n = unchecked(n * 31 + b.GetPixel(x, y).ToArgb()); return n; }
    static void BossScenes()
    {
        Ink.Use(theme0); Look l = Ink.Look; Func<Act, double, Scene> of = (act, health) => new Scene { Mode = App.Fight, K = 1, Act = act, Health = health, Locked = act == Act.Fight || act == Act.Check, Turn = 4, Key = act == Act.Check ? 'F' : (char)0, Color = Ink.Text, Mood = Ink.Foe };
        Func<double, bool, double, Scene> check = (far, mash, health) => { Scene s = of(Act.Check, health); s.Far = far; s.Mash = mash; return s; }; Func<Scene, double, Scene> flash = (s, n) => { s.Flash = n; return s; }; Func<Scene, double, Scene> at = (s, n) => { s.Turn = n; return s; }; Func<Scene, Scene> free = s => { s.Locked = false; return s; }, calm = s => { s.Still = true; return s; };
        Scene[] all = { of(Act.Off, -1), of(Act.Seek, -1), of(Act.Summon, -1), at(of(Act.Summon, -1), 6.5), of(Act.Fight, 1), of(Act.Fight, .62), free(of(Act.Fight, .62)), of(Act.Fight, .3), of(Act.Fight, .12), of(Act.Fight, -1), flash(of(Act.Fight, .5), .8), check(0, false, .62), check(.3, false, .62), check(.6, false, .62), check(1, false, .62), check(0, true, .3), check(.3, true, .3), check(.6, true, .3), check(1, true, .3), flash(of(Act.Done, 0), 1), flash(of(Act.Done, 0), .7), flash(of(Act.Done, 0), .4), of(Act.Done, 0), of(Act.Stop, -1), calm(of(Act.Fight, .62)), calm(check(.6, false, .62)), calm(of(Act.Summon, -1)), calm(of(Act.Done, 0)) };
        foreach (float k in new[] { 1, 2f })
        {
            RectangleF stage = l.Stage; int w = (int)(stage.Width * k), h = (int)(stage.Height * k), row = theme0 == 5 ? 4 : 12, high = h + (int)(62 * k), wide = Math.Max(w, (int)(62 * k)) + 6;
            using (Bitmap sheet = new Bitmap(wide * row, high * ((all.Length + row - 1) / row))) using (Graphics g = Graphics.FromImage(sheet))
            {
                g.Clear(Color.DimGray); for (int n = 0; n < all.Length; n++) { all[n].K = k; int x = n % row * wide, y = n / row * high; using (Bitmap b = BossScene(all[n])) g.DrawImage(b, new Rectangle(x, y, w, h), stage.X * k, stage.Y * k, w, h, GraphicsUnit.Pixel); using (Bitmap b = BossTiny(all[n])) g.DrawImage(b, new Rectangle(x, y + h + 2, (int)(60 * k), (int)(56 * k)), 0, 0, (int)(60 * k), (int)(56 * k), GraphicsUnit.Pixel); }
                sheet.Save(Path.Combine(dir, "boss" + theme0 + "-" + (int)(100 * k) + ".png"), ImageFormat.Png);
            }
            Ink.Drop();
        }
        Func<Scene, long> sum = s => { s.K = 1; using (Bitmap b = BossScene(s)) return Sum(b); };
        foreach (Act act in new[] { Act.Off, Act.Stop, Act.Done }) { Same(l.Pace(of(act, -1)), 0, act + " needs no pictures"); Same(sum(at(of(act, -1), 9)), sum(of(act, -1)), act + " stands still"); }
        Is(l.Pace(of(Act.Fight, .5)) >= 60 && l.Pace(check(.5, false, .5)) <= 34, "a skill check is quick, the fight is slow"); Same(l.Sky(of(Act.Fight, .5)), l.Sky(check(.5, false, .5)), "the window does not fade when a skill check comes");
        Is(sum(of(Act.Fight, .6)) != sum(of(Act.Fight, .4)), "its life is seen"); Is(sum(of(Act.Fight, .6)) != sum(free(of(Act.Fight, .6))), "the lock is seen"); Is(sum(check(.3, false, .5)) != sum(check(.6, false, .5)), "how far a skill check is"); Is(sum(check(.3, true, .5)) != sum(check(.6, true, .5)), "how full it is"); using (Bitmap b = new Bitmap(8, 8)) using (Graphics g = Graphics.FromImage(b)) using (Font f = Ink.Font(13.8f)) { float wide = Ink.Wide(g, "Han Bi-Ryeong, Heaven-Defying", f, 0); Is(wide <= l.Words.Width, "the longest name fits: " + wide + " of " + l.Words.Width); } Ink.Use(0);
    }
}
