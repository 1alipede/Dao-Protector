using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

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
    public bool Repeat, OnTop, Send = true;
    /// <summary>The webhook link of Discord, or "". Saved so that only this Windows user can read it.</summary>
    public string Link = "";
    /// <summary>The hotkeys: Start / Stop, and Check View.</summary>
    public readonly Keys[] Hot = { Keys.F6, Keys.F7 };
    static readonly string[] Lines = { "start key ", "check key " };
    const string LinkLine = "discord link ";
    readonly string file;
    public Settings(string file)
    {
        this.file = file;
        try
        {
            string[] l = File.ReadAllLines(file); Repeat = l.Contains("repeat on"); OnTop = l.Contains("top on"); Send = !l.Contains("discord off");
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
    public void Save()
    {
        List<string> l = new List<string> { Repeat ? "repeat on" : "repeat off", OnTop ? "top on" : "top off", Lines[0] + Hot[0], Lines[1] + Hot[1], Send ? "discord on" : "discord off" };
        if (Link != "") l.Add(LinkLine + Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(Link), null, DataProtectionScope.CurrentUser)));
        File.WriteAllLines(file, l);
    }
}

/// <summary>The window. It only shows what the player says, and turns the player on and off.</summary>
public partial class App : Form
{
    enum Face { Idle, Stopped, NoEnglish, Waiting, Watching, Ring, Fire, Skip, Result }

    const int W = 440;
    internal const int High = 722;
    const int CheckSeconds = 15;
    static readonly PointF Core = new PointF(220, 184);
    static readonly string[] KeyWords = { "Start / Stop", "Check View" };

    readonly IPlayer player;
    readonly Settings settings;
    internal readonly GlowButton start = new GlowButton { Text = "Start", AccessibleName = "Start", Strong = true }, check = new GlowButton { Text = "Check View", AccessibleName = "Check View", Glow = Ink.Gold };
    internal readonly Choice game = new Choice { Text = "Minigame Only", AccessibleName = "Minigame Only: you start each brew" }, repeat = new Choice { Text = "Repeat", AccessibleName = "Repeat: refines again until the herbs run out" };
    internal readonly TabButton[] tabs = { new TabButton { Text = "Play" }, new TabButton { Text = "Pills" }, new TabButton { Text = "Discord" } };
    internal readonly TextBox link = new TextBox { UseSystemPasswordChar = true, AccessibleName = "Discord webhook link", BorderStyle = BorderStyle.None, BackColor = Ink.Panel, ForeColor = Ink.Text, MaxLength = 1000 };
    internal readonly Toggle send = new Toggle { Text = "Send Cards", AccessibleName = "Send Cards to Discord" };
    internal readonly GlowButton test = new GlowButton { Text = "Send a Test", AccessibleName = "Send a Test" };
    /// <summary>What is only there on one page: Play, Pills, Discord.</summary>
    readonly Control[][] pages;
    internal int page;
    readonly BarButton pin = new BarButton(0), hide = new BarButton(1) { AccessibleName = "Minimize" }, close = new BarButton(2) { AccessibleName = "Close" };
    readonly System.Windows.Forms.Timer clock = new System.Windows.Forms.Timer { Interval = 50 };
    readonly ToolTip tip = new ToolTip();
    readonly Sign sign = new Sign();
    internal readonly KeyChip[] chips = { new KeyChip(), new KeyChip() };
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
    /// <summary>The scale of the screen that the window is on.</summary>
    float k;
    Bitmap ground;
    readonly Dictionary<float, Bitmap> shades = new Dictionary<float, Bitmap>();
    bool gone;
    RegisteredWaitHandle listening;

    // What is shown now.
    Status now = new Status();
    Face face;
    internal string Big = "", Small = "", Note = "", Grades = "";
    /// <summary>What the window itself has to say while nothing runs.</summary>
    string said = "";
    string shown = "", facts = "";
    bool wasOn, wasInFront, sawGame, sawBrew;
    int[] counted = new int[3];
    char grade;
    double last, turn, gradeAt = -99, lookEnd;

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
    string testNote = "";
    bool testBad;
    /// <summary>The time in seconds. The test has its own.</summary>
    internal Func<double> Seconds;

    /// <summary>`file`, `scale` and `sender` are only for the test.</summary>
    public App(IPlayer player, string file = null, float scale = 0, Func<string, string, string, Answer> sender = null)
    {
        this.sender = sender ?? Webhook.Send; courier = new Courier(this.sender);
        pages = new[] { new Control[] { game, repeat, chips[0], chips[1] }, new Control[0], new Control[] { link, send, test } };
        this.player = player;
        settings = new Settings(file ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.txt"));
        keys = settings.Hot;
        Stopwatch w = Stopwatch.StartNew(); Seconds = () => w.Elapsed.TotalSeconds;
        Text = "Cauldron Keeper"; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.CenterScreen;
        BackColor = Ink.Back; DoubleBuffered = true;
        using (Stream s = typeof(App).Assembly.GetManifestResourceStream("icon.ico")) if (s != null) Icon = new Icon(s);
        Controls.AddRange(new Control[] { start, check, tabs[0], tabs[1], tabs[2], game, repeat, chips[0], chips[1], link, send, test, pin, hide, close });
        Turn(0);
        k = scale > 0 ? scale : Fit(Dpi(Handle) / 96f, Screen.FromHandle(Handle).WorkingArea.Height);
        Lay();
        (settings.Repeat ? repeat : game).Checked = true; player.Repeat = settings.Repeat;
        TopMost = pin.Lit = settings.OnTop; PinWords();
        tip.SetToolTip(hide, "Minimize"); tip.SetToolTip(close, "Close");
        tip.SetToolTip(check, "Shows for 15 seconds what it sees. It presses nothing.");
        repeat.CheckedChanged += (s, e) => { player.Repeat = settings.Repeat = repeat.Checked; Save(); Invalidate(); };
        start.Click += (s, e) => StartStop();
        check.Click += (s, e) => Check();
        for (int i = 0; i < 2; i++)
        {
            int n = i;
            chips[n].Click += (s, e) => Ask(waiting == n ? -1 : n);
            chips[n].LostFocus += (s, e) => { if (waiting == n) Ask(-1); };
            chips[n].Pressed = Press;
        }
        for (int i = 0; i < 3; i++) { int n = i; tabs[n].Click += (s, e) => Turn(n); }
        link.Text = settings.Link; send.Checked = settings.Send; courier.Link = Goal;
        link.TextChanged += (s, e) => LinkChanged();
        send.CheckedChanged += (s, e) => { settings.Send = send.Checked; courier.Link = Goal; testNote = ""; Save(); Tick(); };
        test.Click += (s, e) => TryOut();
        pin.Click += (s, e) => Pin();
        hide.Click += (s, e) => WindowState = FormWindowState.Minimized;
        close.Click += (s, e) => Close();
        clock.Tick += (s, e) => Tick();
        clock.Start();
        ActiveControl = start;
    }

    // ---- What the buttons and hotkeys do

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
        player.On = wasOn = true;
        Tick();
    }

    internal void End()
    {
        Quiet();
        if (player.LookOnly) { player.LookOnly = false; said = "Check stopped."; }
        if (player.On) { player.On = wasOn = false; byUser = true; said = "Stopped."; }
        Tick();
    }

    /// <summary>Looks at the game for a while without pressing anything.</summary>
    internal void Check()
    {
        if (player.On) return;
        if (player.LookOnly) { End(); return; }
        Quiet(); said = ""; sawGame = sawBrew = wasInFront = false; lookEnd = Seconds() + CheckSeconds;
        player.LookOnly = true;
        Tick();
    }

    /// <summary>After an error that nobody expected: stop, and say it.</summary>
    internal void Fail(Exception e)
    {
        try { player.On = player.LookOnly = wasOn = false; byUser = true; } catch (Exception) { }
        said = "Something went wrong, so it stopped: " + e.Message;
        Tick();
    }

    internal void Pin() { TopMost = settings.OnTop = pin.Lit = !pin.Lit; PinWords(); pin.Invalidate(); Save(); }
    void PinWords() { pin.AccessibleName = "Stay on Top: " + (pin.Lit ? "On" : "Off"); tip.SetToolTip(pin, pin.Lit ? "Stays on top. Click to stop that." : "Stay on top of other windows"); }
    bool Save() { try { settings.Save(); return true; } catch (Exception e) { said = "Could not save your choice: " + e.Message; return false; } }

    // ---- The pages, the pills and Discord

    internal void Turn(int n)
    {
        page = n;
        if (waiting >= 0) Quiet();
        for (int i = 0; i < pages.Length; i++) foreach (Control c in pages[i]) c.Visible = i == n;
        ShowTabs(); Invalidate();
    }
    void ShowTabs() { bool bad; DiscordNote(out bad); for (int n = 0; n < 3; n++) tabs[n].Set(page == n, n == 1 ? Made.Length : 0, n == 2 && bad); }

    /// <summary>The pills of this run, oldest first.</summary>
    internal Pill[] Made { get { return ReferenceEquals(now.Pills, old) ? new Pill[0] : now.Pills; } }

    /// <summary>Tells Discord about new pills and about the end.</summary>
    void Report(bool on, double t)
    {
        Pill[] made = Made;
        bool more = made.Length > pillsSeen;
        if (more) pillAt = t;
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
        run = false; ended = why;
        if (Made.Length > 0) courier.Update(Card(true, why), true);
    }
    string Card(bool done, string why) { return Webhook.Card(Made, Share(now.Perfect, now.Good + now.Miss), TimeSpan.FromSeconds(Math.Max(0, runTo - runFrom)), done, why); }

    /// <summary>Where the cards go, or "" for nowhere.</summary>
    string Goal { get { return settings.Send ? settings.Link : ""; } }

    void LinkChanged()
    {
        string text = link.Text.Trim(), good = Webhook.IsLink(text) ? text : "";
        testNote = "";
        if (good != settings.Link) { settings.Link = good; courier.Link = Goal; Save(); }
        Tick();
    }

    void TryOut()
    {
        if (testing) return;
        if (settings.Link == "") { testNote = "Paste a webhook link first."; testBad = true; Tick(); return; }
        testing = true; testBad = false; testNote = "Sending a test...";
        string to = settings.Link;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            Answer a; try { a = sender("POST", to + "?wait=true", Webhook.Named(Webhook.Test())); } catch (Exception) { a = new Answer(); }
            try { BeginInvoke((Action)(() => { testing = false; if (to != settings.Link) return; testBad = !a.Good; testNote = a.Good ? "Test sent. Look in Discord." : Webhook.Words(a.Code); Tick(); })); }
            catch (InvalidOperationException) { /* The window is closing. */ }
        });
        Tick();
    }

    /// <summary>One sentence about Discord. Never the link.</summary>
    internal string DiscordNote(out bool bad)
    {
        string trouble = courier.Trouble; bad = true;
        if (testBad && testNote != "") return testNote;
        if (link.Text.Trim() != "" && settings.Link == "") return "This is not a Discord webhook link, so nothing is sent.";
        if (settings.Send && trouble != "") return trouble;
        bad = false;
        return testNote != "" ? testNote : settings.Link == "" ? "In Discord: Edit Channel > Integrations > Webhooks > Copy Webhook URL. Then paste it here." : !settings.Send ? "Switched off. Nothing is sent."
            : courier.Sent ? "The card of this run is in Discord." : "Each run gets one card. It changes after every pill.";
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
        else if (!TakeKey(id, k)) { keyNote = HotKey.Name(k) + " is used by another program." + stays; keyBad = true; }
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
        bool on = player.On, look = !on && player.LookOnly;
        if (look)
        {
            if (now.LookOnly) { sawGame |= now.GameInFront; sawBrew |= now.Step != Step.None; }
            if (t >= lookEnd)
            {
                player.LookOnly = look = false;
                said = sawBrew ? "Check done: it sees the brew. You can press " + StartWords + "." : sawGame ? "Check done: it sees the game, but saw no brew." : "Check done: the game was not in front, so it saw nothing.";
            }
        }
        // It stopped by itself, so its reason counts, and not an older sentence.
        if (wasOn && !on) said = "";
        wasOn = on;
        Count(t);
        Report(on, t);
        wasInFront |= (on || look) && now.GameInFront;
        Decide(on, look, t);

        bool hidden = WindowState == FormWindowState.Minimized, active = ActiveForm == this, live = on || look || t - gradeAt < 1.2;
        if (sign.Tick(hidden ? 0 : past, face == Face.Idle ? SignMood.Cold : face == Face.Stopped || face == Face.NoEnglish || face == Face.Waiting ? SignMood.Halted : face == Face.Ring ? SignMood.Gold : face == Face.Fire ? SignMood.Hot : SignMood.Warm))
        {
            // On the taskbar too: 1 is the large icon, 0 the small one.
            SendMessage(Handle, 0x80, (IntPtr)1, sign.ToIcon(SystemInformation.IconSize.Width));
            SendMessage(Handle, 0x80, IntPtr.Zero, sign.ToIcon(SystemInformation.SmallIconSize.Width));
            if (!hidden) Invalidate(Area(6, 4, 38, 38));
        }

        string words = on ? "Stop" : "Start";
        if (start.Text != words) { start.Text = start.AccessibleName = words; start.Glow = on ? Ink.Bad : Ink.Jade; }
        if (check.Enabled == on) check.Enabled = !on;
        if (check.Strong != look) { check.Strong = look; check.Invalidate(); }

        ShowTabs(); bool bad;
        string title = Big + "|" + Small, rest = Note + Grades + string.Join(" ", Facts()) + Made.Length + DiscordNote(out bad) + face + bad + (waiting >= 0);
        bool moves = !hidden && (active || live && Seen());
        if (!hidden && rest != facts) { facts = rest; AccessibleDescription = Note; Invalidate(Area(0, 321, W, High - 321)); }
        if (moves || !hidden && title != shown) { shown = title; Invalidate(Area(60, 50, 320, 270)); }

        // About 30 pictures a second while something happens, and few looks while nobody sees it.
        int next = !moves ? 250 : live ? 30 : 50;
        if (clock.Interval != next) clock.Interval = next;
    }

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
        bool live = on || look;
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
    }
    string StartWords { get { return taken[0] ? "Start" : "Start or " + HotKey.Name(keys[0]); } }
    void Say(string big, string small, string note) { Big = big; Small = small; Note = note; }
    bool InJade { get { return now.Ball >= now.ZoneTop && now.Ball <= now.ZoneBottom; } }
    static string Share(int part, int rest) { return part + rest == 0 ? "–" : 100 * part / (part + rest) + "%"; }
    internal string[] Facts() { return new[] { now.Brews.ToString(), Share(now.Perfect, now.Good + now.Miss), Share(now.FireIn, now.FireOut) }; }

    // ---- The window itself: no Windows frame, but it moves, minimizes and has a shadow like any other.

    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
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
        for (int n = 0; n < 2; n++) taken[n] = !TakeKey(ids[n] = ++lastId, keys[n]);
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
            if (waiting >= 0) Press(keys[n]); else if (n == 0) StartStop(); else Check();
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
        if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); }
        base.OnMouseDown(e);
    }
    protected override void OnFormClosed(FormClosedEventArgs e) { Leave0(); base.OnFormClosed(e); }
    protected override void Dispose(bool all)
    {
        if (all) Leave0();
        base.Dispose(all);
        if (all) { sign.Free(); if (ground != null) ground.Dispose(); NoShades(); }
    }
    /// <summary>However the window ends, the player ends too, and only once.</summary>
    void Leave0()
    {
        if (gone) return;
        gone = true; clock.Dispose(); tip.Dispose();
        if (listening != null) listening.Unregister(null);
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

    // ---- Drawing

    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, int kind);
    /// <summary>False when other windows cover the whole moving part, so nobody would see it move.</summary>
    internal virtual bool Seen()
    {
        for (int n = 0; n < 9; n++) if (GetAncestor(WindowFromPoint(PointToScreen(new Point(P(70 + 150 * (n % 3)), P(60 + 125 * (n / 3))))), 2) == Handle) return true;
        return false;
    }

    int P(float n) { return (int)Math.Round(n * k); }
    Rectangle Area(float x, float y, float w, float h) { return new Rectangle(P(x), P(y), P(w), P(h)); }

    void Lay()
    {
        ClientSize = new Size(P(W), P(High));
        pin.Bounds = Area(320, 6, 34, 32); hide.Bounds = Area(358, 6, 34, 32); close.Bounds = Area(396, 6, 34, 32);
        for (int n = 0; n < 3; n++) tabs[n].Bounds = Area(22 + 134 * n, 476, 128, 30);
        game.Bounds = Area(22, 516, 194, 38); repeat.Bounds = Area(224, 516, 194, 38);
        chips[0].Bounds = Area(22, 601, 194, 36); chips[1].Bounds = Area(224, 601, 194, 36);
        Font before = link.Font; link.Font = Ink.Font(15 * k); if (before != Font) before.Dispose();
        link.Bounds = Area(34, 540, 372, 20); send.Bounds = Area(22, 576, 194, 36); test.Bounds = Area(224, 576, 194, 36);
        start.Bounds = Area(22, 650, 226, 44); check.Bounds = Area(256, 650, 162, 44);
        if (ground != null) ground.Dispose(); ground = null; NoShades();
        // Room for one picture of the whole window, so that Windows does not make a new one each time.
        BufferedGraphicsManager.Current.MaximumBuffer = new Size(ClientSize.Width + 1, ClientSize.Height + 1);
        Invalidate(true);
    }

    /// <summary>What never changes, drawn only once.</summary>
    Bitmap Ground()
    {
        Bitmap b = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(b))
        {
            Ink.Smooth(g); g.Clear(Ink.Back); g.ScaleTransform(k, k);
            using (GraphicsPath p = new GraphicsPath())
            {
                g.SetClip(new RectangleF(0, 44, W, High));
                p.AddEllipse(Core.X - 260, Core.Y - 230, 520, 460);
                using (PathGradientBrush light = new PathGradientBrush(p) { CenterColor = Color.FromArgb(255, 22, 42, 40), SurroundColors = new[] { Ink.Back } }) g.FillPath(light, p);
                g.ResetClip();
            }
            using (Pen grid = new Pen(Ink.Fade(Ink.Dim, .05), 1)) { for (int x = 20; x < W; x += 20) g.DrawLine(grid, x, 44, x, 350); for (int y = 44; y < 350; y += 20) g.DrawLine(grid, 0, y, W, y); }
            using (Font f = new Font("Microsoft YaHei", 128, FontStyle.Bold, GraphicsUnit.Pixel)) using (SolidBrush c = new SolidBrush(Ink.Fade(Ink.Text, .05)))
            using (StringFormat mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString("丹", f, c, new RectangleF(Core.X - 110, Core.Y - 110, 220, 220), mid);
            using (Pen line = new Pen(Ink.Line, 1)) { g.DrawLine(line, 0, 44, W, 44); }
            using (Font f = Ink.Font(14, true)) Ink.Spaced(g, "CAULDRON KEEPER", f, Ink.Text, 46, 14, 2.6f, 0);
            using (Font f = Ink.Font(12)) Ink.Spaced(g, "While it is on, it moves the mouse and presses Space in the game.", f, Ink.Dim, Core.X, 701, .1f, .5f);
        }
        return b;
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        if (ground == null) ground = Ground();
        g.InterpolationMode = InterpolationMode.NearestNeighbor; g.CompositingMode = CompositingMode.SourceCopy;
        g.DrawImage(ground, e.ClipRectangle, e.ClipRectangle, GraphicsUnit.Pixel);
        g.CompositingMode = CompositingMode.SourceOver;
        Ink.Smooth(g); g.ScaleTransform(k, k);
        sign.Draw(g, new RectangleF(10, 7, 30, 30));
        if (e.ClipRectangle.IntersectsWith(Area(60, 50, 320, 270))) Ring(g);
        if (e.ClipRectangle.Bottom > P(321)) Lower(g);
    }

    void NoShades() { foreach (Bitmap b in shades.Values) b.Dispose(); shades.Clear(); }
    /// <summary>Slow to draw, so each size is drawn only once.</summary>
    Bitmap Shade(float room)
    {
        Bitmap b; if (shades.TryGetValue(room, out b)) return b;
        int half = P(room); b = new Bitmap(2 * half, 2 * half, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(b)) using (GraphicsPath p = new GraphicsPath())
        {
            Ink.Smooth(g); p.AddEllipse(0, 0, 2 * half, 2 * half);
            using (PathGradientBrush f = new PathGradientBrush(p) { CenterColor = Ink.Fade(Ink.Back, .85), SurroundColors = new[] { Ink.Fade(Ink.Back, 0) }, FocusScales = new PointF(.45f, .2f) }) g.FillPath(f, p);
        }
        return shades[room] = b;
    }

    static RectangleF Round(float r) { return new RectangleF(Core.X - r, Core.Y - r, 2 * r, 2 * r); }
    static Color Of(char c) { return c == 'P' ? Ink.Gold : c == 'G' ? Ink.Good : Ink.Bad; }
    static void Dot(Graphics g, Color c, float x, float y, float r) { using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r); }

    void Ring(Graphics g)
    {
        bool still = face == Face.Idle || face == Face.Stopped || face == Face.NoEnglish, brew = face == Face.Ring || face == Face.Fire;
        Color mood = face == Face.Idle ? Ink.Dim : face == Face.Ring || face == Face.Result ? Ink.Gold : still || face == Face.Waiting ? Ink.Warn : Ink.Jade;
        double flash = still ? 0 : Math.Max(0, 1 - (Seconds() - gradeAt) / 1.2), beat = .5 + .5 * Math.Sin(turn * 2);

        using (Pen large = new Pen(Ink.Fade(mood, .7), 2)) using (Pen small = new Pen(Ink.Fade(mood, .28), 1))
            for (int n = 0; n < 72; n++)
            {
                double a = n * Math.PI / 36 + turn * (still ? .03 : .12); float far = n % 6 == 0 ? 134 : 129, x = (float)Math.Cos(a), y = (float)Math.Sin(a);
                g.DrawLine(n % 6 == 0 ? large : small, Core.X + 124 * x, Core.Y + 124 * y, Core.X + far * x, Core.Y + far * y);
            }
        if (face != Face.Ring) using (Pen back = new Pen(Color.FromArgb(27, 38, 40), 11)) g.DrawEllipse(back, Round(108));
        if (face == Face.Ring) Land(g);
        else if (face == Face.Fire) Fire(g, beat);
        else
        {
            for (int n = 0; n < 3; n++) using (Pen p = new Pen(Ink.Fade(mood, still ? .25 : .5), 1.5f)) g.DrawArc(p, Round(94), (float)(-turn * 22 + n * 120), 62);
            if (face == Face.Result || face == Face.Stopped) using (Pen p = new Pen(Ink.Fade(mood, face == Face.Result ? .9 : .5), 11)) g.DrawEllipse(p, Round(108));
            // A light that goes around while it looks for something to do.
            else if (!still) for (int n = 0; n < 5; n++) using (Pen p = new Pen(Ink.Fade(mood, .12 + .2 * n), 11)) g.DrawArc(p, Round(108), (float)(turn * 70 + n * 16), 16.5f);
        }
        // Sparks that rise from the cauldron.
        if (!still && face != Face.Waiting && face != Face.Ring) for (int n = 0; n < 16; n++)
        {
            double way = (turn * (.2 + n % 3 * .05) + n * .618) % 1; float x = (float)((n * 37 % 120 - 60) * (1 - .3 * way) + 5 * Math.Sin(turn * 2 + n)), y = (float)(72 - 146 * way);
            Dot(g, Ink.Fade(n % 3 == 0 ? Ink.Gold : mood, .7 * Math.Sin(way * Math.PI)), Core.X + x, Core.Y + y, (float)(2.6 - 1.4 * way));
        }
        if (flash > 0)
        {
            using (Pen p = new Pen(Ink.Fade(Of(grade), flash * .9), 3)) g.DrawEllipse(p, Round((float)(112 + 22 * (1 - flash))));
            using (Pen p = new Pen(Ink.Fade(Of(grade), flash * .22), 16)) g.DrawEllipse(p, Round((float)(100 + 22 * (1 - flash))));
        }

        // A soft shade, so that the letters stand out from the sign and the sparks.
        float room = face == Face.Ring ? 60 : 88;
        Bitmap shade = Shade(room); GraphicsState was = g.Save();
        g.ScaleTransform(1 / k, 1 / k); g.DrawImage(shade, P(Core.X) - shade.Width / 2, P(Core.Y) - shade.Height / 2, shade.Width, shade.Height); g.Restore(was);
        bool hit = flash > 0;
        float fit = face == Face.Ring ? (Big.Length > 5 ? 25 : 32) : Big.Length > 8 ? 28 : Big.Length > 7 ? 32 : 35;
        using (Font f = Ink.Font(fit, true)) Ink.Spaced(g, Big, f, Small == "NEW PILL" ? Ink.Gold : hit ? Of(grade) : face == Face.Idle ? Ink.Dim : still ? mood : Ink.Text, Core.X, Core.Y - 14 - fit / 2, 0, .5f);
        using (Font f = Ink.Font(brew ? 11 : 12, true)) Ink.Spaced(g, Small, f, face == Face.Fire && Small.StartsWith("OUT") ? Ink.Warn : mood, Core.X, Core.Y + 10, brew ? 1.2f : 2.2f, .5f);
    }

    /// <summary>The circle in the middle is where the ring has to land.</summary>
    void Land(Graphics g)
    {
        bool any = now.Closing >= 0; double near = any ? 1 - Math.Min(1, now.Closing) : 0; float r = (float)(66 + 50 * (1 - near));
        using (Pen p = new Pen(Color.FromArgb(27, 38, 40), 50)) g.DrawEllipse(p, Round(92));
        using (Pen p = new Pen(Ink.Fade(Ink.Gold, .18 + .3 * near), 9)) g.DrawEllipse(p, Round(66));
        using (Pen p = new Pen(Ink.Text, 2)) g.DrawEllipse(p, Round(66));
        if (!any) return;
        foreach (int wide in new[] { 20, 13 }) using (Pen p = new Pen(Ink.Fade(Ink.Gold, .1 + .1 * near), wide)) g.DrawEllipse(p, Round(r));
        using (Pen p = new Pen(Ink.Gold, 5)) g.DrawEllipse(p, Round(r));
    }

    /// <summary>The bar of the game, laid over the ring: the same height means the same place.</summary>
    void Fire(Graphics g, double beat)
    {
        bool zone = now.ZoneTop >= 0 && now.ZoneBottom > now.ZoneTop, inside = zone && InJade;
        if (zone)
        {
            float top = Level(now.ZoneTop), bottom = Level(now.ZoneBottom), from = Turn(top), sweep = Turn(bottom) - from;
            GraphicsState old = g.Save();
            using (GraphicsPath p = new GraphicsPath()) { p.AddEllipse(Round(101)); g.SetClip(p, CombineMode.Intersect); }
            using (SolidBrush b = new SolidBrush(Ink.Fade(Ink.Jade, inside ? .2 + .06 * beat : .12))) g.FillRectangle(b, Core.X - 102, Core.Y + top, 204, bottom - top);
            using (Pen p = new Pen(Ink.Fade(Ink.Jade, .5), 1.2f)) { g.DrawLine(p, Core.X - 102, Core.Y + top, Core.X + 102, Core.Y + top); g.DrawLine(p, Core.X - 102, Core.Y + bottom, Core.X + 102, Core.Y + bottom); }
            g.Restore(old);
            foreach (int wide in new[] { 26, 19, 11 }) using (Pen p = new Pen(wide == 11 ? Ink.Jade : Ink.Fade(Ink.Jade, .12), wide)) { g.DrawArc(p, Round(108), from, sweep); g.DrawArc(p, Round(108), 180 - from - sweep, sweep); }
        }
        if (now.Ball < 0) return;
        float y = Level(now.Ball), x = (float)Math.Sqrt(108 * 108 - y * y); Color c = inside ? Ink.Gold : Ink.Warn;
        using (Pen p = new Pen(Ink.Fade(c, .45), 1.5f)) g.DrawLine(p, Core.X - x, Core.Y + y, Core.X + x, Core.Y + y);
        foreach (int side in new[] { -1, 1 })
        {
            Dot(g, Ink.Fade(c, .22), Core.X + side * x, Core.Y + y, 17); Dot(g, c, Core.X + side * x, Core.Y + y, 10); Dot(g, Color.FromArgb(255, 250, 232), Core.X + side * x, Core.Y + y, 5);
        }
    }
    static float Level(double at) { return (float)(-100 + 200 * Math.Max(0, Math.Min(1, at))); }
    static float Turn(float y) { return (float)(Math.Asin(y / 108) * 180 / Math.PI); }

    /// <summary>The note, the newest grades, the facts and the line under the choice.</summary>
    void Lower(Graphics g)
    {
        bool wrong = waiting >= 0 ? false : Seconds() < keyUntil ? keyBad : face == Face.Stopped || face == Face.NoEnglish || face == Face.Waiting || said.StartsWith("Could not") || said.StartsWith("Something");
        using (Font f = Ink.Font(14)) using (SolidBrush b = new SolidBrush(wrong ? Ink.Warn : Ink.Text))
        using (StringFormat mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisWord }) g.DrawString(Note, f, b, new RectangleF(22, 326, W - 44, 40), mid);

        // The newest grade is on the right.
        const int Bars = 66;
        for (int n = 0; n < Bars; n++)
        {
            int i = Grades.Length - Bars + n; char c = i < 0 ? ' ' : Grades[i]; float h = c == 'P' ? 22 : c == 'G' ? 14 : c == 'M' ? 8 : 4;
            using (SolidBrush b = new SolidBrush(c == ' ' ? Ink.Fade(Ink.Line, .6) : Ink.Fade(Of(c), .45 + .55 * n / Bars))) g.FillRectangle(b, 22 + n * 6, 396 - h, 4, h);
        }
        string[] name = { "BREWS", "PERFECT RINGS", "FIRE IN THE JADE" }, value = Facts();
        for (int n = 0; n < 3; n++)
        {
            RectangleF r = new RectangleF(22 + n * 134, 412, 128, 56);
            using (GraphicsPath p = Ink.Cut(r, 8)) using (SolidBrush f = new SolidBrush(Ink.Panel)) using (Pen l = new Pen(Ink.Line, 1)) { g.FillPath(f, p); g.DrawPath(l, p); }
            using (Font f = Ink.Font(10)) Ink.Spaced(g, name[n], f, Ink.Dim, r.X + 10, r.Y + 8, .6f, 0);
            using (Font f = Ink.Font(21, true)) Ink.Spaced(g, value[n], f, value[n] == "–" ? Ink.Dim : n == 1 ? Ink.Gold : n == 2 ? Ink.Jade : Ink.Text, r.X + 10, r.Y + 24, 0, 0);
        }
        if (page == 0) PlayPage(g); else if (page == 1) PillPage(g); else DiscordPage(g);
    }

    static void Label(Graphics g, string text, float x, float align = 0, float y = 516) { using (Font f = Ink.Font(11)) Ink.Spaced(g, text, f, Ink.Dim, x, y, 1.4f, align); }
    static void Box(Graphics g, float x, float y, float w, float h) { using (GraphicsPath p = Ink.Cut(new RectangleF(x, y, w, h), 8)) using (SolidBrush f = new SolidBrush(Ink.Panel)) using (Pen l = new Pen(Ink.Line, 1)) { g.FillPath(f, p); g.DrawPath(l, p); } }
    /// <summary>Text that ends in dots when it is too long.</summary>
    static void Fit(Graphics g, string text, float size, bool bold, Color c, RectangleF r, bool lines = false)
    {
        using (Font f = Ink.Font(size, bold)) using (SolidBrush b = new SolidBrush(c))
        using (StringFormat s = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = lines ? 0 : StringFormatFlags.NoWrap }) g.DrawString(text, f, b, r, s);
    }

    void PlayPage(Graphics g)
    {
        using (Font f = Ink.Font(12)) Ink.Spaced(g, repeat.Checked ? "Refines again until the herbs run out." : "You start each brew. It plays the rings and the fire.", f, Ink.Dim, 22, 560, .2f, 0);
        for (int n = 0; n < 2; n++) Label(g, KeyWords[n].ToUpperInvariant() + " KEY", 22 + 202 * n, 0, 585);
    }

    /// <summary>The newest pill on the left, and how many of each multiplier on the right.</summary>
    void PillPage(Graphics g)
    {
        Pill[] made = Made;
        Label(g, "NEWEST PILL", 22); Label(g, "HOW MANY OF EACH", 224); Label(g, made.Length.ToString(), W - 22, 1);
        Box(g, 22, 533, 194, 106);
        if (made.Length == 0) { Fit(g, "No pill yet.", 13, false, Ink.Dim, new RectangleF(30, 544, 180, 20)); Fit(g, "Nothing to count.", 13, false, Ink.Dim, new RectangleF(221, 536, 190, 20)); return; }
        Pill p = made[made.Length - 1];
        Fit(g, Webhook.Times(p.Times), p.Times > 0 ? 30 : 22, true, p.Times > 0 ? Ink.Gold : Ink.Dim, new RectangleF(28, 539, 184, 38));
        Fit(g, p.Name == "" ? "Unknown pill" : p.Name, 13, true, Ink.Text, new RectangleF(30, 577, 182, 19));
        Fit(g, string.Join(", ", new[] { p.Grade, p.Purity < 0 ? "" : p.Purity + "% pure" }.Where(s => s != "")), 12, false, Ink.Dim, new RectangleF(30, 596, 182, 18));
        if (p.Lasts != "") Fit(g, "Lasts " + p.Lasts, 12, false, Ink.Dim, new RectangleF(30, 614, 182, 18));

        KeyValuePair<int, int>[] all = Webhook.Tally(made); int show = all.Length > 6 ? 5 : all.Length; float most = all.Max(n => n.Value);
        for (int n = 0; n < show; n++)
        {
            float y = 533 + 18 * n; Color c = all[n].Key == 0 ? Ink.Dim : n == 0 ? Ink.Gold : Ink.Jade;
            using (Font f = Ink.Font(14, true)) { Ink.Spaced(g, Webhook.Times(all[n].Key), f, all[n].Key == 0 ? Ink.Dim : Ink.Text, 224, y, .2f, 0); Ink.Spaced(g, all[n].Value.ToString(), f, Ink.Text, W - 22, y, .2f, 1); }
            using (SolidBrush back = new SolidBrush(Ink.Line)) using (SolidBrush b = new SolidBrush(Ink.Fade(c, .8))) { g.FillRectangle(back, 288, y + 6, 92, 4); g.FillRectangle(b, 288, y + 6, Math.Max(3, 92 * all[n].Value / most), 4); }
        }
        if (show < all.Length) using (Font f = Ink.Font(12)) { Ink.Spaced(g, "+" + (all.Length - show) + " more", f, Ink.Dim, 224, 624, .2f, 0); Ink.Spaced(g, all.Skip(show).Sum(n => n.Value).ToString(), f, Ink.Dim, W - 22, 624, .2f, 1); }
    }

    void DiscordPage(Graphics g)
    {
        Label(g, "WEBHOOK LINK", 22); Box(g, 22, 532, 396, 36);
        bool bad; string note = DiscordNote(out bad);
        Fit(g, note, 12, false, bad ? Ink.Warn : Ink.Dim, new RectangleF(20, 615, 400, 32), true);
    }
}
