using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Cultivation;
using View = Cultivation.View;

/// <summary>Which keys may be a hotkey, and what they are called.</summary>
public static class HotKey
{
    static readonly Dictionary<Keys, string> names = new Dictionary<Keys, string>
    {
        { Keys.Insert, "Insert" }, { Keys.Home, "Home" }, { Keys.End, "End" }, { Keys.PageUp, "Page Up" }, { Keys.PageDown, "Page Down" }, { Keys.Pause, "Pause" }, { Keys.Scroll, "Scroll Lock" },
        { Keys.Multiply, "Numpad *" }, { Keys.Add, "Numpad +" }, { Keys.Subtract, "Numpad -" }, { Keys.Decimal, "Numpad ." }, { Keys.Divide, "Numpad /" }
    };
    static bool In(Keys k, Keys first, Keys last) { return k >= first && k <= last; }

    public static string Name(Keys key)
    {
        Keys k = key & Keys.KeyCode; string s;
        if (!names.TryGetValue(k, out s)) s = In(k, Keys.D0, Keys.D9) ? ((char)k).ToString() : In(k, Keys.NumPad0, Keys.NumPad9) ? "Numpad " + (k - Keys.NumPad0) : k == Keys.Enter ? "Enter" : k.ToString();
        return ((key & Keys.Control) != 0 ? "Ctrl+" : "") + ((key & Keys.Alt) != 0 ? "Alt+" : "") + ((key & Keys.Shift) != 0 ? "Shift+" : "") + s;
    }

    /// <summary>Null when the key may be used, otherwise why not. A hotkey is taken away from every other program.</summary>
    public static string Refuse(Keys key)
    {
        Keys k = key & Keys.KeyCode; bool typed = In(k, Keys.A, Keys.Z) || In(k, Keys.D0, Keys.D9);
        if (k == Keys.W || k == Keys.A || k == Keys.S || k == Keys.D || In(k, Keys.Left, Keys.Down)) return "W, A, S, D and the arrows move you in the game.";
        if (k == Keys.Space || k == Keys.Enter || k == Keys.Tab || k == Keys.Escape) return Name(k) + " is needed in the game.";
        if (k == Keys.F12) return "Windows keeps F12 for itself.";
        if (key == (Keys.Alt | Keys.F4)) return "Alt+F4 closes windows.";
        if (typed && (key & (Keys.Control | Keys.Alt)) == 0) return Name(key) + " is needed for typing. Add Ctrl or Alt to it.";
        return typed || In(k, Keys.F1, Keys.F24) || In(k, Keys.NumPad0, Keys.NumPad9) || names.ContainsKey(k) ? null : "This key cannot be used. Try one like F8.";
    }
}

/// <summary>What the user chose, in settings.txt next to the program. A broken file counts as an empty one.</summary>
public class Settings
{
    /// <summary>`Alchemy`: this mode was chosen last. `Alerts`, `Cards`: what goes to Discord. `Log`: alchemy keeps a log.</summary>
    public bool Alchemy, Repeat, OnTop, Afk, Alerts = true, Cards = true, Log = true;
    /// <summary>Seconds without a gain before the alert, and minutes between two clicks against the idle kick.</summary>
    public int Seconds = 60, Minutes = AntiAfk.Usual;
    public const int LeastSeconds = 15, MostSeconds = 300;
    /// <summary>The webhook link of Discord, or "". Saved so that only this Windows user can read it.</summary>
    public string Link = "";
    /// <summary>The Discord ID that an alert pings, or "".</summary>
    public string Ping = "";
    /// <summary>The hotkeys: Start / Stop, and Check View.</summary>
    public readonly Keys[] Hot = { Keys.F6, Keys.F7 };
    static readonly string[] Lines = { "start key ", "check key " };
    const string LinkLine = "discord link ", PingLine = "discord id ", SecondsLine = "alert after ", MinutesLine = "click every ";
    readonly string file;
    public Settings(string file)
    {
        this.file = file;
        try
        {
            string[] l = File.ReadAllLines(file); Repeat = l.Contains("repeat on"); OnTop = l.Contains("top on");
            Alchemy = l.Contains("mode alchemy"); Afk = l.Contains("afk on"); Alerts = !l.Contains("alerts off"); Cards = !l.Contains("cards off"); Log = !l.Contains("log off");
            Seconds = Number(l, SecondsLine, LeastSeconds, MostSeconds, Seconds); Minutes = Number(l, MinutesLine, AntiAfk.Least, AntiAfk.Most, Minutes);
            string id = l.FirstOrDefault(s => s.StartsWith(PingLine)); if (id != null && IsId(id.Substring(PingLine.Length))) Ping = id.Substring(PingLine.Length);
            for (int n = 0; n < 2; n++)
            {
                string line = l.FirstOrDefault(s => s.StartsWith(Lines[n])); Keys k;
                if (line != null && Enum.TryParse(line.Substring(Lines[n].Length), out k) && HotKey.Refuse(k) == null) Hot[n] = k;
            }
            // Last, because it fails when another Windows user saved it. Then it has to be pasted again.
            string hidden = l.FirstOrDefault(s => s.StartsWith(LinkLine));
            if (hidden != null) { string link = Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(hidden.Substring(LinkLine.Length)), null, DataProtectionScope.CurrentUser)); if (Webhook.IsLink(link)) Link = link; }
        }
        catch (Exception) { /* Not there yet, or it cannot be read. */ }
        if (Hot[0] == Hot[1]) { Hot[0] = Keys.F6; Hot[1] = Keys.F7; }
    }
    static int Number(string[] all, string line, int least, int most, int usual)
    {
        string s = all.FirstOrDefault(a => a.StartsWith(line)); int n;
        return s != null && int.TryParse(s.Substring(line.Length), out n) ? Math.Max(least, Math.Min(most, n)) : usual;
    }
    public static bool IsId(string text) { return Regex.IsMatch(text, @"\A[0-9]{17,20}\z"); }

    public void Save()
    {
        List<string> l = new List<string> {
            Alchemy ? "mode alchemy" : "mode cultivation", SecondsLine + Seconds, Afk ? "afk on" : "afk off", MinutesLine + Minutes, Repeat ? "repeat on" : "repeat off", Lines[0] + Hot[0], Lines[1] + Hot[1],
            OnTop ? "top on" : "top off", Alerts ? "alerts on" : "alerts off", Cards ? "cards on" : "cards off", Log ? "log on" : "log off" };
        if (Ping != "") l.Add(PingLine + Ping);
        if (Link != "") l.Add(LinkLine + Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(Link), null, DataProtectionScope.CurrentUser)));
        File.WriteAllLines(file, l);
    }
}

/// <summary>
/// Tells if a brew is open, so that no click against the idle kick hurts it. The player does not look while Roblox is not in front, so its last step can be hours old:
/// after a minute away the brew is given up. It counts again when the game was in front for two seconds, because the click itself brings it there for a moment.
/// The watcher asks about once a second, from its own thread.
/// </summary>
class OpenBrew
{
    const double Away = 60, Back = 2, Silence = 10;
    readonly object gate = new object();
    /// <summary>When it was asked last, and since when the game is in front, or is not.</summary>
    double asked = double.NegativeInfinity, since;
    bool front, left;

    public bool Look(Status s, double t)
    {
        lock (gate)
        {
            // Nobody asked for a while, so nobody knows where the game was: begin anew, on the careful side.
            if (t - asked > Silence) { left = false; front = s.GameInFront; since = t; }
            asked = t;
            if (front != s.GameInFront) { front = s.GameInFront; since = t; }
            if (front && t - since >= Back) left = false;
            if (!front && t - since > Away) left = true;
            // From the first ring until the pill is read.
            return !left && (s.Step != Step.None || s.Text.StartsWith("Pill Tribulation") || s.Text == "Reading the pill.");
        }
    }
}

/// <summary>The window. It only shows what the watcher and the player say, and turns them on and off. This part holds what happens, Window.Draw.cs how it looks.</summary>
public partial class App : Form
{
    enum Face { Idle, Stopped, NoEnglish, Waiting, Watching, Ring, Fire, Skip, Result }

    const int W = 440;
    internal const int High = 738;
    const int CheckSeconds = 15;
    static readonly string[] KeyWords = { "Start / Stop", "Check View" };
    /// <summary>The two modes, and the pages: Alchemy has Play, Pills, Log and Discord, Cultivation has Watch and Discord.</summary>
    internal const int Cultivate = 0, Refine = 1, Play = 0, Pills = 1, Discord = 2, Watching = 3, Logbook = 4;
    static readonly int[][] PagesOf = { new[] { Watching, Discord }, new[] { Play, Pills, Logbook, Discord } };

    readonly IPlayer player;
    readonly IWatcher watcher;
    readonly Settings settings;
    /// <summary>The mode that is shown, and the open page of each one.</summary>
    internal int mode;
    readonly int[] open = { Watching, Play };
    internal int page { get { return open[mode]; } }

    internal readonly ModeTab[] modes = { new ModeTab(0) { Text = "Cultivation", Glow = Ink.Qi }, new ModeTab(1) { Text = "Alchemy" } };
    internal readonly TabButton[] tabs = { new TabButton { Text = "Play" }, new TabButton { Text = "Pills" }, new TabButton { Text = "Discord" }, new TabButton { Text = "Watch" }, new TabButton { Text = "Log" } };
    internal readonly GlowButton start = new GlowButton { Text = "Start", AccessibleName = "Start", Strong = true }, check = new GlowButton { Text = "Check View", AccessibleName = "Check View", Glow = Ink.Gold },
        trial = new GlowButton { Text = "Send a Test" };
    internal readonly Choice game = new Choice { Text = "Minigame Only", AccessibleName = "Minigame Only: you start each brew" }, repeat = new Choice { Text = "Repeat", AccessibleName = "Repeat: refines again until the herbs run out" };
    internal readonly KeyChip[] chips = { new KeyChip(), new KeyChip() };
    internal readonly Slider seconds = new Slider(Settings.LeastSeconds, Settings.MostSeconds, 5, " s") { AccessibleName = "Alert After: seconds without a gain" }, minutes = new Slider(AntiAfk.Least, AntiAfk.Most, 1, " min") { AccessibleName = "Right-Click Every: minutes between two clicks" };
    internal readonly Toggle afk = new Toggle { Text = "Off", AccessibleName = "Anti AFK" }, alerts = new Toggle { Text = "Alerts", AccessibleName = "Alerts to Discord when the gains stop" }, cards = new Toggle { Text = "Pill Cards", AccessibleName = "Pill Cards to Discord, one for each run" };
    internal readonly TextBox link = Field("Discord webhook link", 1000), ping = Field("Discord ID to Ping", 40);
    /// <summary>A good link shows only a word and this button. `before`: the link when it was pressed.</summary>
    internal readonly SmallButton change = new SmallButton { Text = "Change", AccessibleName = "Change the Webhook Link", BackColor = Ink.Panel }, copy = new SmallButton { Text = "Copy", AccessibleName = "Copy the Log" };
    string before = "";
    bool field;
    internal readonly LogView story = new LogView { AccessibleName = "Log of Alchemy" };
    internal readonly Toggle record = new Toggle { AccessibleName = "Log" };
    /// <summary>What is only there on one page, in the order of `tabs`.</summary>
    readonly Control[][] pages;
    readonly BarButton pin = new BarButton(0), hide = new BarButton(1) { AccessibleName = "Minimize" }, close = new BarButton(2) { AccessibleName = "Close" };
    readonly System.Windows.Forms.Timer clock = new System.Windows.Forms.Timer { Interval = 50 };
    readonly ToolTip tip = new ToolTip { AutoPopDelay = 25000 };
    readonly Emblem emblem = new Emblem();
    readonly OpenBrew brew = new OpenBrew();
    bool gone;
    RegisteredWaitHandle listening;

    /// <summary>The hotkeys now, the numbers that Windows knows them by, and which ones another program has.</summary>
    internal readonly Keys[] keys;
    readonly int[] ids = new int[2];
    readonly bool[] taken = new bool[2];
    int lastId;
    /// <summary>The chip that waits for a key, and the key that was just chosen and is still held down. -1: none.</summary>
    int waiting = -1, fresh = -1;
    /// <summary>A sentence about the keys, for a few seconds.</summary>
    string keyNote = "";
    bool keyBad;
    double keyUntil = -99;

    // What is shown now, in either mode. `Third`: a small line below the other two.
    internal string Big = "", Small = "", Third = "", Note = "";
    /// <summary>The note is a warning.</summary>
    bool noteBad;
    double last, turn;

    // Alchemy.
    Status now = new Status();
    Face face;
    internal string Grades = "";
    /// <summary>What the window itself has to say while alchemy is off.</summary>
    string said = "";
    bool wasOn, wasInFront, sawGame, sawBrew;
    int[] counted = new int[3];
    char grade;
    double gradeAt = -99, lookEnd;

    // The log. `heard`: what the player told since the last tick, from its own thread.
    readonly List<Entry> heard = new List<Entry>();
    internal Action<string> ToClipboard = text => Clipboard.SetText(text);
    /// <summary>What was said already, so that it is not said again: about Discord, saving and the language.</summary>
    string discordTold = "", saveTold = "";
    bool englishTold;
    /// <summary>If the game is in front, since when, and what the log says about it.</summary>
    bool inFront, frontTold;
    double frontAt, copiedAt = -99;
    /// <summary>The brew that goes on now, and the counts when it began.</summary>
    bool brewing;
    int brewsBefore, fireIn, fireOut;

    // Cultivation. `state`: the newest look, or null.
    State state;
    /// <summary>The newest looks, and if each one showed a gain. Only looks that could show one count.</summary>
    internal readonly List<bool> Looks = new List<bool>();
    int lookCount, seenCount, alertCount;
    /// <summary>When the session began, or -1 before its first look, and how long it is or was.</summary>
    double began = -1, session, gainAt = -99;
    /// <summary>How full the ring is. It follows the time without a gain softly.</summary>
    double level;
    /// <summary>What the window itself has to say about cultivation. While it is on, only for some seconds.</summary>
    string told = "";
    bool toldBad;
    double toldUntil = -99;

    // The pills of this run, and their card in Discord.
    internal readonly Courier courier;
    readonly Func<string, string, string, Answer> sender;
    /// <summary>The pills of the run before. The player may still show them for a moment after Start.</summary>
    Pill[] old;
    /// <summary>`run`: this run is not finished in Discord yet. `byUser`: the user stopped it.</summary>
    bool run, byUser, testing;
    /// <summary>Why the last run ended, for a pill that comes after it.</summary>
    string ended = "";
    /// <summary>The player may still read the newest pill when it is stopped. After this many seconds a pill is not from that run.</summary>
    const double LatePill = 2;
    int pillsSeen;
    double runFrom, runTo, pillAt = -99;
    /// <summary>What came out of a test, for a while.</summary>
    string testNote = "";
    bool testBad;
    double testUntil;
    /// <summary>The time in seconds, and the time of day. The test has its own.</summary>
    internal Func<double> Seconds;
    internal Func<DateTime> Today = () => DateTime.Now;

    static TextBox Field(string name, int most) { return new TextBox { UseSystemPasswordChar = most > 100, AccessibleName = name, BorderStyle = BorderStyle.None, BackColor = Ink.Panel, ForeColor = Ink.Text, MaxLength = most }; }

    /// <summary>`file`, `scale` and `sender` are only for the test.</summary>
    public App(IPlayer player, IWatcher watcher, string file = null, float scale = 0, Func<string, string, string, Answer> sender = null)
    {
        this.sender = sender ?? Webhook.Send; courier = new Courier(this.sender);
        pages = new[] { new Control[] { game, repeat, chips[0], chips[1] }, new Control[0], new Control[] { link, change, ping, alerts, cards }, new Control[] { seconds, afk, minutes }, new Control[] { story, record, copy } };
        this.player = player; this.watcher = watcher;
        settings = new Settings(file ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.txt"));
        keys = settings.Hot; mode = settings.Alchemy ? Refine : Cultivate;
        Stopwatch w = Stopwatch.StartNew(); Seconds = () => w.Elapsed.TotalSeconds;
        Text = "Dao Protector"; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.CenterScreen;
        BackColor = Ink.Back; DoubleBuffered = true;
        using (Stream s = typeof(App).Assembly.GetManifestResourceStream("icon.ico")) if (s != null) Icon = new Icon(s);
        Controls.AddRange(new Control[] { start, check, trial, modes[0], modes[1], tabs[3], tabs[0], tabs[1], tabs[4], tabs[2] });
        foreach (Control[] all in pages) Controls.AddRange(all);
        Controls.AddRange(new Control[] { pin, hide, close });
        ShowMode();
        k = scale > 0 ? scale : Fit(Dpi(Handle) / 96f, Screen.FromHandle(Handle).WorkingArea.Height);
        Lay();
        (settings.Repeat ? repeat : game).Checked = true; player.Repeat = settings.Repeat;
        seconds.Number = settings.Seconds; minutes.Number = settings.Minutes; afk.Checked = settings.Afk;
        link.Text = settings.Link; ping.Text = settings.Ping; alerts.Checked = settings.Alerts; cards.Checked = settings.Cards; record.Checked = settings.Log;
        // Both are asked from the thread of the watcher.
        watcher.Alchemy = () => player.On;
        watcher.Brewing = () => (player.On || player.LookOnly) && brew.Look(player.Now, Seconds());
        Reach(); Awake(); Record();
        TopMost = pin.Lit = settings.OnTop; PinWords();
        tip.SetToolTip(hide, "Minimize"); tip.SetToolTip(close, "Close");
        Hint(check, "Shows for 15 seconds what it sees. It presses nothing.");
        Hint(game, "You start each brew. It plays the rings and the fire."); Hint(repeat, "Refines again until the herbs run out.");
        foreach (KeyChip c in chips) Hint(c, "Works in every window. Click it, then press the new key.");
        Hint(seconds, "So long without a gain, then the alert goes out. To change it, press Stop first.");
        Hint(minutes, "How often Anti AFK right-clicks in the game. Roblox closes it after 20 minutes without any input.");
        Hint(afk, "Right-clicks in the game before Roblox closes it for being idle.\nWhen a click is due, it waits until the mouse and the keyboard rest for 2 seconds, or until the time shown here is over.\nA minimized Roblox is opened for the click and minimized again.\nThe countdown starts over while you play, and it does not click while you are in a brew.");
        Hint(alerts, "A message with a picture of the game when the gains stop."); Hint(cards, "One card for each run of alchemy, with its pills.");
        Hint(ping, "The alerts ping this Discord user. Leave it empty for no ping."); Hint(record, "Keeps what alchemy does until the app closes."); Hint(copy, "Puts all lines on the clipboard.");
        start.Click += (s, e) => { if (mode == Refine) StartStop(); else Watch(!watcher.On); };
        check.Click += (s, e) => Check();
        trial.Click += (s, e) => TryOut();
        change.Click += (s, e) => { before = settings.Link; link.Visible = true; ActiveControl = link; link.SelectAll(); Tick(); };
        link.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; if (before != "") link.Text = before; Shut(); } };
        link.HandleCreated += (s, e) => Wish(link, "Paste the link here"); ping.HandleCreated += (s, e) => Wish(ping, "Optional: your Discord ID");
        record.CheckedChanged += (s, e) => { settings.Log = record.Checked; Record(); Save(); Tick(); };
        copy.Click += (s, e) => CopyLog();
        for (int i = 0; i < 2; i++)
        {
            int n = i;
            modes[n].Click += (s, e) => Go(n);
            chips[n].Click += (s, e) => Ask(waiting == n ? -1 : n);
            chips[n].LostFocus += (s, e) => { if (waiting == n) Ask(-1); };
            chips[n].Pressed = Press;
        }
        for (int i = 0; i < tabs.Length; i++) { int n = i; tabs[n].Click += (s, e) => Turn(n); }
        repeat.CheckedChanged += (s, e) => { player.Repeat = settings.Repeat = repeat.Checked; Save(); Tick(); };
        seconds.Moved += () => { settings.Seconds = seconds.Number; Tick(); };
        minutes.Moved += () => { settings.Minutes = minutes.Number; Awake(); Tick(); };
        seconds.Chosen += () => Save(); minutes.Chosen += () => Save();
        afk.CheckedChanged += (s, e) => { settings.Afk = afk.Checked; Awake(); Save(); Tick(); };
        link.TextChanged += (s, e) => { string text = link.Text.Trim(); Typed(ref settings.Link, Webhook.IsLink(text) ? text : ""); };
        ping.TextChanged += (s, e) => { string text = ping.Text.Trim(); Typed(ref settings.Ping, Settings.IsId(text) ? text : ""); };
        alerts.CheckedChanged += (s, e) => { settings.Alerts = alerts.Checked; Reach(); testNote = ""; Save(); Tick(); };
        cards.CheckedChanged += (s, e) => { settings.Cards = cards.Checked; Reach(); testNote = ""; Save(); Tick(); };
        pin.Click += (s, e) => Pin();
        hide.Click += (s, e) => WindowState = FormWindowState.Minimized;
        close.Click += (s, e) => Close();
        clock.Tick += (s, e) => Tick();
        clock.Start();
        ActiveControl = start;
    }

    // ---- The modes and the pages

    /// <summary>Shows this mode, also the next time.</summary>
    internal void Go(int n)
    {
        if (mode != n)
        {
            if (waiting >= 0) Quiet();
            if (ActiveControl == link) ActiveControl = start;
            mode = n; settings.Alchemy = n == Refine; Save();
            if (n == Cultivate) level = 0;      // the ring fills up before the eyes of the user
            ShowMode(); PlaceMode();
        }
        Tick();
    }
    void ShowMode()
    {
        SuspendLayout();
        for (int n = 0; n < tabs.Length; n++) tabs[n].Visible = PagesOf[mode].Contains(n);
        Hint(start, mode == Refine ? "While it is on, it moves the mouse and presses Space in the game." : "It only looks at the game. Only Anti AFK ever clicks in it.");
        Hint(trial, mode == Refine ? "Sends a small pill card to Discord." : "Sends a test alert with a picture of the game."); trial.AccessibleName = mode == Refine ? "Send a Test Card" : "Send a Test Alert";
        ShowPage();
        ResumeLayout();
        Invalidate();
    }
    /// <summary>An explanation that shows when the mouse rests on it. A screen reader gets it too.</summary>
    void Hint(Control c, string text) { tip.SetToolTip(c, text); c.AccessibleDescription = text; }
    internal void Turn(int n)
    {
        open[mode] = n;
        if (ActiveControl == link) ActiveControl = start;
        if (waiting >= 0) Quiet();
        ShowPage(); Tick();
    }
    void ShowPage()
    {
        field = !Linked; if (!field) before = "";
        for (int i = 0; i < pages.Length; i++) foreach (Control c in pages[i]) c.Visible = i == page && (c == link ? field : c == change ? !field : true);
        // In alchemy the test belongs only to the page of Discord.
        bool both = mode == Cultivate || page == Discord; trial.Visible = both; check.Visible = !both;
    }
    /// <summary>There is a good link, and nobody is about to change it.</summary>
    bool Linked { get { return settings.Link != "" && ActiveControl != link; } }
    /// <summary>The user is done with the field of the link. Without a good link it stays.</summary>
    void Shut() { if (settings.Link == "") return; change.Visible = true; ActiveControl = change; Tick(); }
    /// <summary>Quiet words in an empty field.</summary>
    static void Wish(TextBox b, string text) { SendMessage(b.Handle, 0x1501, (IntPtr)1, text); }

    // ---- Cultivation

    internal void Watch(bool on)
    {
        if (on == watcher.On) return;
        if (on)
        {
            Looks.Clear(); lookCount = seenCount = alertCount = 0; began = -1; session = 0; told = ""; level = 0;
            watcher.Seconds = seconds.Number;
        }
        else Tell("Stopped.", false);
        state = null;
        watcher.On = on;
        Tick();
    }
    void Awake() { watcher.KeepAwake(afk.Checked, minutes.Number); }
    void Tell(string text, bool bad) { told = text; toldBad = bad; toldUntil = Seconds == null ? 0 : Seconds() + 8; }

    /// <summary>Takes in a new look of the watcher. There is about one a second.</summary>
    void Learn(double t)
    {
        bool on = watcher.On; State s = on ? watcher.Now : null;
        if (began >= 0 && on) session = t - began;
        if (s == null || ReferenceEquals(s, state)) return;
        state = s; alertCount = s.Alerts;
        if (began < 0) began = t;
        // During alchemy nobody could see a gain, so these looks say nothing.
        if (s.Held) return;
        lookCount++; if (s.Seen) { seenCount++; gainAt = t; }
        Looks.Add(s.Seen); if (Looks.Count > 100) Looks.RemoveAt(0);
    }

    double QuietFor { get { return state == null ? 0 : Math.Max(0, (Today() - state.LastGain).TotalSeconds); } }
    static string Long(double s) { return s < 60 ? (int)s + " S" : s < 3600 ? (int)(s / 60) + " MIN" : (int)(s / 3600) + " H " + (int)(s / 60) % 60 + " MIN"; }

    /// <summary>What cultivation has to say.</summary>
    void DecideWatch(bool on, double t)
    {
        State s = state; double quiet = QuietFor; Third = ""; noteBad = false;
        if (!on) Say("IDLE", "NOT WATCHING", "Press Start when you begin to train.");
        else if (s == null) Say("LINKING", "FINDING THE GAME", "Looking for the game...");
        else if (s.Alarm) { Say(s.View == View.Closed ? "NO GAME" : s.View == View.Minimized ? "NO VIEW" : "STOPPED", "FOR " + Long(quiet), s.Text); noteBad = true; }
        else if (s.Held) Say("PAUSED", "DURING ALCHEMY", s.Text);
        else
        {
            Say(s.Gain != null ? s.Gain.Split(' ')[0] : s.Seen || s.Kind != null ? "TRAINING" : "WAITING", s.Kind != null ? s.Kind.ToUpperInvariant() : s.Seen ? "GAIN SEEN" : "FOR A GAIN", s.Text);
            if (s.Gain != null) Third = quiet < 3 ? "NOW" : Long(quiet) + " AGO";
            noteBad = s.Text.StartsWith("Could not");
        }
        bool alarm = on && s != null && s.Alarm;
        if (told != "" && (!on || t < toldUntil)) { Note = told; noteBad = toldBad; }
        // It works without Discord, but nobody should wait for a message that never comes.
        if (!alarm && Note.Length < 60 && AlertGoal == "") Note += "\n" + (settings.Link == "" ? "There is no webhook link, so no alert is sent." : "Alerts are switched off, so no alert is sent.");
        if (testNote != "" && page != Discord) { Note = testNote; noteBad = testBad; }
    }
    internal string[] WatchFacts()
    {
        TimeSpan ran = TimeSpan.FromSeconds(session);
        return new[] { (int)ran.TotalHours + ":" + ran.Minutes.ToString("00") + ":" + ran.Seconds.ToString("00"), Share(seenCount, lookCount - seenCount), alertCount.ToString() };
    }

    // ---- Alchemy: what the buttons and hotkeys do

    void StartStop() { if (player.On) End(); else Begin(); }

    internal void Begin()
    {
        if (player.On) return;
        Quiet();
        player.LookOnly = false;
        now = player.Now; Report(false, Seconds());      // a pill of the run before can have come since the last look
        EndRun(now.StoppedWhy);
        said = Grades = ""; wasInFront = false;
        old = player.Now.Pills;
        player.ClearCounts();
        courier.Begin(); run = true; byUser = false; runFrom = runTo = Seconds(); pillsSeen = 0; pillAt = -99;
        player.Repeat = repeat.Checked;
        brewing = false; inFront = frontTold = true; frontAt = Seconds(); englishTold = false;
        Put("Start", repeat.Checked ? "Repeat." : "Minigame Only.");
        player.On = wasOn = true;
        Tick();
    }

    internal void End()
    {
        Quiet();
        if (player.LookOnly) { player.LookOnly = false; said = "Check stopped."; Put("Check", "Stopped."); }
        if (player.On) { player.On = wasOn = false; byUser = true; said = "Stopped."; }
        Tick();
    }

    /// <summary>Looks at the game for a while without pressing anything.</summary>
    internal void Check()
    {
        if (player.On) return;
        if (player.LookOnly) { End(); return; }
        Quiet(); said = ""; sawGame = sawBrew = wasInFront = false; lookEnd = Seconds() + CheckSeconds;
        inFront = frontTold = true; frontAt = Seconds(); Put("Check", "Looks for " + CheckSeconds + " seconds and presses nothing.");
        player.LookOnly = true;
        Tick();
    }

    /// <summary>After an error that nobody expected: stop, and say it.</summary>
    internal void Fail(Exception e)
    {
        // The watcher goes on, because an alert too much is better than none.
        try { player.On = player.LookOnly = wasOn = false; byUser = true; } catch (Exception) { }
        said = "Something went wrong, so it stopped: " + e.Message; Tell("Something went wrong: " + e.Message, true); Put("Error", "Something went wrong: " + e.Message, LogKind.Error);
        Tick();
    }

    internal void Pin() { TopMost = settings.OnTop = pin.Lit = !pin.Lit; PinWords(); pin.Invalidate(); Save(); }
    void PinWords() { pin.AccessibleName = "Stay on Top: " + (pin.Lit ? "On" : "Off"); tip.SetToolTip(pin, pin.Lit ? "Stays on top. Click to stop that." : "Stay on top of other windows"); }
    bool Save()
    {
        try { settings.Save(); saveTold = ""; return true; }
        catch (Exception e) { string text = "Could not save your choice: " + e.Message; if (text != saveTold) Put("Error", saveTold = text, LogKind.Error); if (mode == Refine) said = text; else Tell(text, true); return false; }
    }

    // ---- The log of alchemy

    void Record() { player.Log = settings.Log ? (Action<LogKind, string>)Hear : null; record.Text = settings.Log ? "Log On" : "Log Off"; story.Empty = settings.Log ? "Nothing has happened yet." : "The log is off. Nothing is collected."; }
    /// <summary>From the thread of the player, in the middle of a ring, so it only leaves the line there.</summary>
    void Hear(LogKind kind, string text) { if (settings.Log) lock (heard) { if (heard.Count == LogView.Most) heard.RemoveAt(0); heard.Add(new Entry { At = Today(), Kind = kind, Word = kind.ToString(), Text = text }); } }
    void Collect() { lock (heard) { foreach (Entry e in heard) Add(e); heard.Clear(); } }
    void Put(string word, string text, LogKind kind = LogKind.Info) { if (!settings.Log) return; Collect(); Add(new Entry { At = Today(), Kind = kind, Word = word, Text = text }); }
    /// <summary>The only way into the log. The text of an error can hold a folder or the link, and Copy takes it out of the app.</summary>
    void Add(Entry e) { e.Text = Webhook.Safe(e.Text, settings.Link); story.Add(e); }

    /// <summary>Writes down what changed since the last tick.</summary>
    void Follow(bool on, bool look, double t)
    {
        Collect();
        string trouble = courier.Trouble; if (trouble != discordTold) { discordTold = trouble; if (trouble != "") Put("Error", trouble, LogKind.Error); }
        if (!(on && now.On || look && now.LookOnly)) return;
        if (now.ReaderMissing && !englishTold) { englishTold = true; Put("Error", "Windows cannot read the game's text. English is missing.", LogKind.Error); }
        if (now.GameInFront != inFront) { inFront = now.GameInFront; frontAt = t; }
        // The click of Anti AFK shows the game for a moment. That is not worth a line.
        if (inFront != frontTold && t - frontAt >= 1) { frontTold = inFront; Put("Game", inFront ? "Roblox is in front." : wasInFront ? "Roblox is not in front any more." : "Waiting for Roblox to be in front."); }
        if (!on) return;
        if (!brewing && (now.Step == Step.Ring || now.Step == Step.Fire)) { brewing = true; brewsBefore = now.Brews; fireIn = now.FireIn; fireOut = now.FireOut; Put("Brew", "Brew " + (now.Brews + 1) + " begins."); }
        else if (brewing && now.Brews != brewsBefore)
        {
            brewing = false; int good = now.FireIn - fireIn, bad = now.FireOut - fireOut;
            if (good >= 0 && bad >= 0 && good + bad > 0) Put("Fire", Share(good, bad) + " in the jade.");
        }
    }
    void PutPills(Pill[] made)
    {
        foreach (Pill p in made.Skip(pillsSeen)) Put("Pill", Webhook.Times(p.Times) + ", " + (p.Name == "" ? "Unknown pill" : p.Name) + (p.Purity < 0 ? "" : ", " + p.Purity + "% pure") + ".");
    }
    void CopyLog()
    {
        try { ToClipboard(string.Join("\r\n", story.Lines)); copy.Text = "Copied"; }
        catch (ExternalException) { copy.Text = "Busy"; /* Another program holds the clipboard. */ }
        copiedAt = Seconds();
    }

    // ---- The pills and Discord

    /// <summary>The pills of this run, oldest first.</summary>
    internal Pill[] Made { get { return ReferenceEquals(now.Pills, old) ? new Pill[0] : now.Pills; } }

    /// <summary>Tells Discord about new pills and about the end.</summary>
    void Report(bool on, double t)
    {
        Pill[] made = Made;
        bool more = made.Length > pillsSeen;
        if (more) pillAt = t;
        if (more && (run || !on && t - runTo <= LatePill)) PutPills(made);
        pillsSeen = made.Length;
        if (!run)
        {
            if (more && !on && t - runTo <= LatePill) courier.Update(Card(true, ended), true);
            return;
        }
        if (on) runTo = t;
        // When it stops by itself, the reason can come a moment later.
        if (!on && (byUser || now.StoppedWhy != "" || t - runTo > 1)) EndRun(byUser ? "" : now.StoppedWhy);
        else if (more) courier.Update(Card(false, ""), false);
    }
    void EndRun(string why)
    {
        if (!run) return;
        run = false; ended = why; Put("Stop", byUser ? "Stopped." : "By itself." + (why == "" ? "" : " " + why));
        if (Made.Length > 0) courier.Update(Card(true, why), true);
    }
    string Card(bool done, string why) { return Webhook.Card(Made, Share(now.Perfect, now.Good + now.Miss), TimeSpan.FromSeconds(Math.Max(0, runTo - runFrom)), done, why); }

    /// <summary>Where the pill cards and the alerts go, or "" for nowhere.</summary>
    string CardGoal { get { return settings.Cards ? settings.Link : ""; } }
    string AlertGoal { get { return settings.Alerts ? settings.Link : ""; } }
    void Reach() { courier.Link = CardGoal; watcher.Link = AlertGoal; watcher.Ping = settings.Ping; }

    /// <summary>The link or the ID was typed. "" when it is wrong, and then it is not used.</summary>
    void Typed(ref string saved, string good)
    {
        testNote = "";
        if (good != saved) { saved = good; Reach(); Save(); }
        Tick();
    }

    /// <summary>A test of what the open mode sends: an alert with a picture of the game, or a small pill card.</summary>
    void TryOut()
    {
        if (testing) return;
        bool alert = mode == Cultivate; string to = settings.Link;
        if (to == "") { Tried(page == Discord ? "Paste a webhook link first." : "Paste a webhook link on the Discord page first.", true); return; }
        if (alert && !settings.Alerts) { Tried(page == Discord ? "Turn on Alerts first." : "Turn on Alerts on the Discord page first.", true); return; }
        testing = true; Tried("Sending a test...", false);
        ThreadPool.QueueUserWorkItem(_ =>
        {
            string wrong;
            try { if (alert) wrong = watcher.Test(); else { Answer a = sender("POST", to + "?wait=true", Webhook.Named(Webhook.Test())); wrong = a.Good ? "" : Webhook.Words(a.Code); } }
            catch (Exception) { wrong = "The test could not be sent."; }
            try { BeginInvoke((Action)(() => { testing = false; if (!alert && wrong != "") Put("Error", wrong, LogKind.Error); if (to == settings.Link) Tried(wrong == "" ? "Test sent. Look in Discord." : wrong, wrong != ""); })); }
            catch (InvalidOperationException) { /* The window is closing. */ }
        });
    }
    void Tried(string note, bool bad) { testNote = note; testBad = bad; testUntil = Seconds() + 20; Tick(); }

    /// <summary>One sentence about Discord, or "" while there is nothing to say. Never the link.</summary>
    internal string DiscordNote(out bool bad)
    {
        string trouble = courier.Trouble; bad = true;
        if (testBad && testNote != "") return testNote;
        if (link.Text.Trim() != "" && settings.Link == "") return "This is not a Discord webhook link, so nothing is sent.";
        if (ping.Text.Trim() != "" && settings.Ping == "") return "A Discord ID has only numbers, 17 to 20 of them. Nobody is pinged.";
        if (settings.Cards && trouble != "") return trouble;
        bad = false;
        return testNote != "" ? testNote : settings.Link == "" ? "Discord: Edit Channel > Integrations > Webhooks > Copy Webhook URL" : "";
    }

    // ---- Choosing another hotkey

    /// <summary>Waits for the new key of this chip. -1: waits no longer.</summary>
    void Ask(int n) { waiting = n; keyUntil = -99; ShowKeys(); Tick(); }
    /// <summary>Something else happens, so the keys have nothing more to say.</summary>
    void Quiet() { waiting = -1; keyUntil = -99; ShowKeys(); }

    /// <summary>A key came while a chip waits. It becomes the hotkey, or the old one stays and the note says why.</summary>
    internal void Press(Keys k)
    {
        Keys code = k & Keys.KeyCode;
        if (waiting < 0 || code == Keys.ControlKey || code == Keys.ShiftKey || code == Keys.Menu || code == Keys.LWin || code == Keys.RWin) return;
        int n = waiting, id = lastId + 1; string stays = " " + HotKey.Name(keys[n]) + " stays.";
        waiting = -1; keyBad = false;
        string no = HotKey.Refuse(k) ?? (k == keys[1 - n] ? HotKey.Name(k) + " is already the key for " + KeyWords[1 - n] + "." : null);
        if (code == Keys.Escape || k == keys[n] && !taken[n]) keyNote = stays.Trim();
        else if (no != null) { keyNote = no + stays; keyBad = true; }
        else if (!TakeKey(id, k)) { keyNote = HotKey.Name(k) + " is used by another program." + stays; keyBad = true; Put("Error", keyNote, LogKind.Error); }
        else
        {
            // The new key is safe, so the old one can go.
            if (!taken[n]) DropKey(ids[n]);
            ids[n] = lastId = id; keys[n] = k; taken[n] = false; fresh = n;
            keyNote = HotKey.Name(k) + " is now the key for " + KeyWords[n] + ".";
            if (!Save()) { said = ""; keyBad = true; keyNote += " It could not be saved, so it is gone after closing."; }
        }
        keyUntil = Seconds() + 6;
        ShowKeys(); Tick();
    }

    void ShowKeys() { for (int n = 0; n < 2; n++) chips[n].Set(KeyWords[n], HotKey.Name(keys[n]), waiting == n, taken[n]); }

    // ---- What happens now

    internal void Tick()
    {
        if (gone) return;
        double t = Seconds(), past = Math.Max(0, Math.Min(1, t - last)); last = t; turn += past;
        now = player.Now;
        if (fresh >= 0 && !Down(keys[fresh])) fresh = -1;
        bool on = player.On, look = !on && player.LookOnly, watch = watcher.On;
        if (look)
        {
            if (now.LookOnly) { sawGame |= now.GameInFront; sawBrew |= now.Step != Step.None; }
            if (t >= lookEnd)
            {
                player.LookOnly = look = false;
                said = sawBrew ? "Check done: it sees the brew. You can press " + StartWords + "." : sawGame ? "Check done: it sees the game, but saw no brew." : "Check done: the game was not in front, so it saw nothing.";
                Put("Check", sawBrew ? "It sees the brew." : sawGame ? "It sees the game, but saw no brew." : "The game was not in front, so it saw nothing.");
            }
        }
        // It stopped by itself, so its reason counts, and not an older sentence.
        if (wasOn && !on) said = "";
        wasOn = on;
        if (testNote != "" && !testing && t > testUntil) { testNote = ""; testBad = false; }
        if (page == Discord && field == Linked) ShowPage();
        if (copy.Text != "Copy" && t > copiedAt + 2) copy.Text = "Copy";
        Count(t);
        Follow(on, look, t);
        Report(on, t);
        Learn(t);
        wasInFront |= (on || look) && now.GameInFront;
        Decide(on, look, t);
        if (mode == Cultivate) DecideWatch(watch, t);

        bool stuck = face == Face.Stopped || face == Face.NoEnglish, alarm = watch && state != null && state.Alarm;
        bool live = mode == Refine ? on || look || t - gradeAt < 1.2 : watch;
        Spin(past, live && !(mode == Refine && stuck));
        Show(t, live, emblem.Tick(past, alarm ? (state.View == View.Minimized ? EyeMood.Blind : EyeMood.Alarm) : watch ? EyeMood.Watching : EyeMood.Asleep,
            face == Face.Idle ? SignMood.Cold : stuck || face == Face.Waiting ? SignMood.Halted : face == Face.Ring ? SignMood.Gold : face == Face.Fire ? SignMood.Hot : SignMood.Warm),
            alarm ? Light.Look : watch ? Light.On : Light.Off, stuck ? Light.Look : on || look ? Light.On : Light.Off);
    }

    /// <summary>Brings the news to the window, the buttons and the taskbar. Only what changed is drawn, and nothing while nobody can see it.</summary>
    void Show(double t, bool live, bool blink, Light eye, Light pot)
    {
        bool hidden = WindowState == FormWindowState.Minimized, active = ActiveForm == this;
        if (blink)
        {
            // On the taskbar too, also for a hidden window: 1 is the large icon, 0 the small one.
            SendMessage(Handle, 0x80, (IntPtr)1, emblem.ToIcon(SystemInformation.IconSize.Width));
            SendMessage(Handle, 0x80, IntPtr.Zero, emblem.ToIcon(SystemInformation.SmallIconSize.Width));
            emblemOld = true;
        }
        bool top = !hidden && (active || Seen(100, 340)), low = top || !hidden && Seen(16, High - 16);

        bool on = mode == Refine ? player.On : watcher.On; string words = on ? "Stop" : "Start";
        Color accent = mode == Refine ? Ink.Jade : state != null && state.Kind == "Physique" ? Ink.Physique : Ink.Qi;
        if (start.Text != words) start.Text = start.AccessibleName = words;
        start.Glow = on ? Ink.Bad : accent;
        if (check.Enabled == player.On) check.Enabled = !player.On;
        if (check.Strong != player.LookOnly) { check.Strong = player.LookOnly; check.Invalidate(); }
        if (seconds.Enabled == watcher.On) seconds.Enabled = !watcher.On;
        foreach (TabButton b in tabs) b.Glow = accent;
        trial.Glow = change.Glow = pin.Glow = accent;
        if (copy.Enabled != story.Lines.Count > 0) copy.Enabled = story.Lines.Count > 0;
        alerts.Glow = cards.Glow = afk.Glow = seconds.Glow = minutes.Glow = accent;
        bool bad; string discord = DiscordNote(out bad);
        for (int n = 0; n < tabs.Length; n++) tabs[n].Set(page == n, n == Pills ? Made.Length : 0, n == Discord && bad);
        if (AccessibleDescription != Note) AccessibleDescription = Note;

        if (low)
        {
            bool bright = t % 1 < .5;
            modes[0].Set(mode == 0, eye, eye != Light.Look || bright, eye == Light.Look ? "needs a look" : eye == Light.On ? "running" : "off");
            modes[1].Set(mode == 1, pot, pot != Light.Look || bright, pot == Light.Look ? "needs a look" : pot == Light.On ? "running" : "off");
            Countdown();
            // At once, because Windows draws everything between two changed parts too.
            if (emblemOld) { emblemOld = false; Invalidate(Area(6, 4, 38, 38)); Update(); }
            string[] facts = Facts();
            New(1, Note + noteBad, NoteArea);
            New(2, mode + (mode == Refine ? Grades : lookCount + " " + accent), BarArea);
            for (int n = 0; n < 3; n++) New(3 + n, mode + facts[n], FactArea(n));
            New(6, mode + " " + page + field + accent + discord + bad + Made.Length, PageArea);
            if (page == Logbook && story.Old) story.Invalidate();
        }
        bool moves = top && (active || live);
        if (top && New(0, mode + Big + "|" + Small + "|" + Third, RingArea) || moves) Invalidate(RingArea);

        // About 30 pictures a second while something happens, and few looks while nobody sees it.
        int next = moves ? (live ? 30 : 50) : emblem.Busy ? 50 : 250;
        if (clock.Interval != next) clock.Interval = next;
    }
    /// <summary>What each part of the window showed when it was drawn last, and if the emblem has changed since then.</summary>
    readonly string[] drawn = new string[7];
    bool emblemOld;
    bool New(int part, string what, Rectangle where) { if (drawn[part] == what) return false; drawn[part] = what; Invalidate(where); return true; }

    void Countdown()
    {
        DateTime? next = watcher.NextClick; TimeSpan left = next == null ? TimeSpan.Zero : next.Value - Today();
        string words = afk.Checked ? "On" : "Off"; if (afk.Text != words) afk.Text = words;
        afk.Words = next == null || !afk.Checked ? "" : state != null && state.ClickFails ? "CANNOT CLICK" : left.Ticks > 0 ? "NEXT " + Clock(left) : "WAITING " + Clock(left + AntiAfk.Patience);
    }

    static string Clock(TimeSpan left) { if (left.Ticks < 0) left = TimeSpan.Zero; return (int)left.TotalMinutes + ":" + left.Seconds.ToString("00"); }

    /// <summary>Finds the new grades. The counts fall when a new round begins.</summary>
    void Count(double t)
    {
        int[] all = { now.Perfect, now.Good, now.Miss };
        if (all.Where((n, i) => n < counted[i]).Any()) counted = new int[3];
        string more = ""; int newest = now.LastGrade == "Miss" ? 2 : now.LastGrade == "Good" ? 1 : 0;
        foreach (int i in new[] { 0, 1, 2 }.OrderBy(i => i == newest)) more += new string("PGM"[i], Math.Min(100, all[i] - counted[i]));
        counted = all;
        if (more == "") return;
        Grades += more; if (Grades.Length > 100) Grades = Grades.Substring(Grades.Length - 100);
        grade = more[more.Length - 1]; gradeAt = t;
    }

    void Decide(bool on, bool look, double t)
    {
        bool live = on || look; Third = "";
        face = now.ReaderMissing && (said == "" || said == "Stopped.") ? Face.NoEnglish : !live ? (said == "" && now.StoppedWhy != "" ? Face.Stopped : Face.Idle) : !now.GameInFront ? Face.Waiting
            : now.Step == Step.Ring ? Face.Ring : now.Step == Step.Fire ? Face.Fire : now.Step == Step.Skip ? Face.Skip : now.Step == Step.Continue ? Face.Result : Face.Watching;
        switch (face)
        {
            case Face.Idle: Say("IDLE", "NOT PLAYING", said != "" ? said : "Open a brew in the game, then press " + StartWords + "."); break;
            case Face.Stopped: Say("STOPPED", "BY ITSELF", now.StoppedWhy); break;
            case Face.NoEnglish: Say("NO ENGLISH", "ADD IT TO WINDOWS", "Windows cannot read the game's text yet. Add English under Settings > Time & language > Language."); break;
            case Face.Waiting: Say("WAITING", "FOR THE GAME", wasInFront ? "The game is not in front. Click on it to go on." : "Now click on the game."); break;
            case Face.Ring: Say("RING", now.Closing < 0 ? "GET READY" : "CLOSING IN", now.Text); break;
            case Face.Fire: Say("FIRE", now.Ball < 0 || now.ZoneTop < 0 ? "GET READY" : InJade ? "IN THE JADE" : "OUT OF THE JADE", now.Text); break;
            case Face.Skip: Say("SKIP", "THE GAME ASKS", now.Text); break;
            case Face.Result: Say("RESULT", "CONTINUE", now.Text); break;
            default: if (look) Say("LOOKING", "FOR A BREW", now.Text); else Say("WATCHING", "FOR A BREW", now.Text); break;
        }
        if (live && t - gradeAt < 1.2) { Big = grade == 'P' ? "PERFECT" : grade == 'G' ? "GOOD" : "MISS"; }
        Pill[] made = Made;
        if (live && t - pillAt < 4 && face != Face.Ring && face != Face.Fire && face != Face.Waiting && made.Length > 0 && made[made.Length - 1].Times > 0) { Big = Webhook.Times(made[made.Length - 1].Times); Small = "NEW PILL"; }
        if (look && face != Face.NoEnglish) Note += "\nThis check presses nothing. " + Math.Ceiling(lookEnd - t) + " s left.";
        if (!live && said == "" && face == Face.Idle && (taken[0] || taken[1]))
            Note = (taken[0] && taken[1] ? HotKey.Name(keys[0]) + " and " + HotKey.Name(keys[1]) + " are" : HotKey.Name(keys[taken[0] ? 0 : 1]) + " is") + " used by another program. Choose another key below, or use the buttons.";
        if (waiting >= 0) Note = "Press the new key for " + KeyWords[waiting] + ". Esc keeps " + HotKey.Name(keys[waiting]) + ".";
        else if (t < keyUntil) Note = keyNote;
        noteBad = waiting < 0 && (t < keyUntil ? keyBad : face == Face.Stopped || face == Face.NoEnglish || face == Face.Waiting || said.StartsWith("Could not") || said.StartsWith("Something"));
    }
    string StartWords { get { return taken[0] ? "Start" : "Start or " + HotKey.Name(keys[0]); } }
    void Say(string big, string small, string note) { Big = big; Small = small; Note = note; }
    bool InJade { get { return now.Ball >= now.ZoneTop && now.Ball <= now.ZoneBottom; } }
    static string Share(int part, int rest) { return part + rest == 0 ? "–" : 100 * part / (part + rest) + "%"; }
    internal string[] Facts() { return mode == Cultivate ? WatchFacts() : new[] { now.Brews.ToString(), Share(now.Perfect, now.Good + now.Miss), Share(now.FireIn, now.FireOut) }; }

    // ---- The window itself: no Windows frame, but it moves, minimizes and has a shadow like any other.

    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, string l);
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, int mod, int key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern int GetDpiForWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr how);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int process);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int what, ref int value, int size);

    /// <summary>Real pixels on every screen. Before the first window.</summary>
    internal static void Aware()
    {
        try { if (SetProcessDpiAwarenessContext((IntPtr)(-4))) return; } catch (EntryPointNotFoundException) { /* An older Windows 10. */ }
        SetProcessDPIAware();
    }
    int Dpi(IntPtr h) { try { return GetDpiForWindow(h); } catch (EntryPointNotFoundException) { using (Graphics g = CreateGraphics()) return (int)g.DpiX; } }
    /// <summary>The scale of Windows, or less when the window would not fit on the screen.</summary>
    internal static float Fit(float scale, int room) { return Math.Min(scale, room / (High + 10f)); }

    protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.Style |= 0x20000 | 0x80000; p.ClassStyle |= 0x20000; return p; } }
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // Round corners, on Windows 11.
        try { int round = 2; DwmSetWindowAttribute(Handle, 33, ref round, 4); } catch (Exception) { }
        for (int n = 0; n < 2; n++) if (taken[n] = !TakeKey(ids[n] = ++lastId, keys[n])) Put("Error", HotKey.Name(keys[n]) + " is used by another program.", LogKind.Error);
        ShowKeys();
    }
    protected override void OnHandleDestroyed(EventArgs e) { for (int n = 0; n < 2; n++) if (!taken[n]) DropKey(ids[n]); base.OnHandleDestroyed(e); }
    /// <summary>A hotkey in every program. 0x4000: only once while it is held down.</summary>
    internal virtual bool TakeKey(int id, Keys key)
    {
        return RegisterHotKey(Handle, id, 0x4000 | ((key & Keys.Alt) != 0 ? 1 : 0) | ((key & Keys.Control) != 0 ? 2 : 0) | ((key & Keys.Shift) != 0 ? 4 : 0), (int)(key & Keys.KeyCode));
    }
    internal virtual void DropKey(int id) { UnregisterHotKey(Handle, id); }
    internal virtual bool Down(Keys key) { return GetAsyncKeyState((int)(key & Keys.KeyCode)) < 0; }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x312)
        {
            int n = Array.IndexOf(ids, (int)m.WParam);
            // While a chip waits, a hotkey is only a key. And the press that chose a key does not count as its first use.
            if (n < 0 || waiting < 0 && fresh == n) return;
            if (waiting >= 0) { Press(keys[n]); return; }
            Go(Refine);                                  // the keys belong to alchemy
            if (n == 0) StartStop(); else Check();
            return;
        }
        if (m.Msg == 0x2E0)
        {
            // Moved to a screen with another scale. Windows says where the window should be.
            int x = Marshal.ReadInt32(m.LParam), y = Marshal.ReadInt32(m.LParam, 4);
            k = Fit(((int)m.WParam & 0xFFFF) / 96f, Screen.FromHandle(Handle).WorkingArea.Height);
            Location = new Point(x, y); Lay(); return;
        }
        base.WndProc(ref m);
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (waiting >= 0) Ask(-1);
        if (ActiveControl == link) Shut();
        if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); }
        base.OnMouseDown(e);
    }
    /// <summary>The wheel turns the log, wherever the mouse is on its page.</summary>
    protected override void OnMouseWheel(MouseEventArgs e) { if (page == Logbook) story.Wheel(e.Delta); base.OnMouseWheel(e); }
    protected override void OnFormClosed(FormClosedEventArgs e) { Leave0(); base.OnFormClosed(e); }
    protected override void Dispose(bool all)
    {
        if (all) Leave0();
        base.Dispose(all);
        if (all) { emblem.Free(); swirl.Dispose(); Clean(); }
    }
    /// <summary>However the window ends, the watcher and the player end too, and only once.</summary>
    void Leave0()
    {
        if (gone) return;
        gone = true; clock.Dispose(); tip.Dispose();
        if (listening != null) listening.Unregister(null);
        watcher.Dispose();                               // first, so that the end of alchemy tells it nothing
        player.Dispose();
        now = player.Now;                                // with the pill that it was still reading
        if (!run) Report(false, Seconds());
        // The last card may take a moment. Nobody has to look at a window that does not answer.
        EndRun(now.StoppedWhy);
        if (courier.Busy && IsHandleCreated) Hide();
        courier.Finish(3000);
    }

    /// <summary>Null when another copy already runs. That one is asked to come to the front.</summary>
    internal static EventWaitHandle First(string name)
    {
        try
        {
            bool first; EventWaitHandle bell = new EventWaitHandle(false, EventResetMode.AutoReset, name, out first);
            if (first) return bell;
            AllowSetForegroundWindow(-1);
            using (bell) bell.Set();
        }
        catch (UnauthorizedAccessException) { /* The other copy runs as an administrator. */ }
        return null;
    }
    internal void Listen(EventWaitHandle bell)
    {
        listening = ThreadPool.RegisterWaitForSingleObject(bell, (s, late) => { try { BeginInvoke((Action)Front); } catch (InvalidOperationException) { /* The window is closing. */ } }, null, -1, false);
    }
    internal virtual void Front() { if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal; Activate(); }
}
