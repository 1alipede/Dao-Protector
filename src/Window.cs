using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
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

/// <summary>Which keys may be a skill for the boss. The app only presses them, so a letter alone is fine.</summary>
public static class SkillKey
{
    public static string Name(Keys key) { return key == Keys.None ? "None" : HotKey.Name(key); }
    /// <summary>Null when the key may be used, otherwise why not.</summary>
    public static string Refuse(Keys key)
    {
        Keys k = key & Keys.KeyCode;
        if (key != k) return "A skill is one key, without Ctrl, Alt or Shift.";
        if (k == Keys.W || k == Keys.A || k == Keys.S || k == Keys.D || k >= Keys.Left && k <= Keys.Down) return "W, A, S, D and the arrows move you in the game.";
        if (k == Keys.F) return "F is for the skill checks.";
        if (k == Keys.Space) return "Space jumps in the game.";
        return k >= Keys.A && k <= Keys.Z || k >= Keys.D0 && k <= Keys.D9 || k >= Keys.NumPad0 && k <= Keys.NumPad9 ? null : "Only a letter or a number can be a skill.";
    }
}

/// <summary>What the user chose, in settings.txt next to the program. A broken file counts as an empty one.</summary>
public class Settings
{
    /// <summary>The mode that was chosen last.</summary>
    public int Mode;
    /// <summary>`Alerts`, `Cards`, `Stats`: what goes to Discord, the last one is the status card. `Log`: alchemy keeps a log.</summary>
    public bool Repeat, OnTop, Afk, Alerts = true, Cards = true, Stats, Log = true;
    /// <summary>The watch takes the pills of what is trained.</summary>
    public bool Pills;
    /// <summary>The watch tells in Discord when the herbs of the garden are ready.</summary>
    public bool Herbs;
    /// <summary>The watch claims the Daily and Playtime Rewards.</summary>
    public bool Rewards;
    /// <summary>A card about each finished day.</summary>
    public bool Daily;
    /// <summary>Minutes of a pause.</summary>
    public int Break = Cultivation.Pause.Usual;
    /// <summary>Seconds without a gain before the alert, and minutes between two clicks against the idle kick.</summary>
    public int Seconds = 60, Minutes = AntiAfk.Usual;
    public const int LeastSeconds = 15, MostSeconds = 300;
    /// <summary>What the user chose for Auto Pills: Sleep Mode, Lower Grades First, Wait for Boosts and Fortune Pill. Then the boosts that it waits for.</summary>
    public readonly bool[] Wishes = new bool[4], Needs = { true, true, true, true };
    static readonly string[] WishLines = { "pills sleep ", "pills lower ", "pills boosts ", "pills fortune " }, NeedLines = { "pills need server ", "pills need blessing ", "pills need mandate ", "pills need territory " };
    /// <summary>Minutes between two status cards, in steps of 5.</summary>
    public int Often = Cultivation.Report.Usual;
    public const int OftenStep = 5;
    /// <summary>The webhook link of Discord, or "". Saved so that only this Windows user can read it.</summary>
    public string Link = "";
    /// <summary>The Discord ID that an alert pings, or "".</summary>
    public string Ping = "";
    /// <summary>The chosen macro, how often it plays, 0 until it is stopped, and how fast, in percent.</summary>
    public string Macro = "";
    public int Rounds = 1, Speed = 100;
    /// <summary>No animations, so that the app uses as little power as possible.</summary>
    public bool Performance;
    /// <summary>How the window looks: one of `Ink.Themes`.</summary>
    public int Theme;
    /// <summary>The window is the small bar.</summary>
    public bool Small;
    public const int MostRounds = 100, LeastSpeed = 50, MostSpeed = 300;
    /// <summary>What the user wants of the boss part: its skills, or None for an empty place, the lock, and how many tickets it may burn after each start.</summary>
    public readonly Keys[] Skills = { Keys.E, Keys.Q, Keys.None, Keys.None };
    public bool LockOn = true, Tickets; public int Most = 5;
    /// <summary>One of BossWishes.Difficulties, or "" for what is chosen in the game.</summary>
    public string Difficulty = "";
    /// <summary>A card in Discord after so many bosses, with the pity.</summary>
    public bool BossCards = true; public int CardEvery = 5;
    /// <summary>One more than the most stands for all tickets.</summary>
    public const int MostTickets = 50, AllTickets = MostTickets + 1, MostEvery = 50;
    public int Limit { get { return Most == AllTickets ? BossWishes.All : Most; } }
    /// <summary>The hotkeys: Start / Stop and Check View of alchemy, then Record and Play of the macros, then Start / Stop of the boss.</summary>
    public readonly Keys[] Hot = { Keys.F6, Keys.F7, Keys.F8, Keys.F9, Keys.F10 };
    static readonly string[] Lines = { "start key ", "check key ", "record key ", "play key ", "boss key " }, ModeLines = { "mode cultivation", "mode alchemy", "mode macro", "mode boss" };
    const string MacroLine = "macro name ", RoundsLine = "macro rounds ", SpeedLine = "macro speed ", LinkLine = "discord link ", PingLine = "discord id ", SecondsLine = "alert after ", MinutesLine = "click every ", StatsLine = "status card ", OftenLine = StatsLine + "every ", PillsLine = "auto pills ", HerbsLine = "herb timer ", RewardsLine = "claim rewards ", BreakLine = "pause for ", DailyLine = "daily card ", ThemeLine = "theme ", SkillsLine = "boss skills ", TicketsLine = "boss tickets ", MostLine = TicketsLine + "at most ", BossCardsLine = "boss cards ", EveryLine = BossCardsLine + "every ", DifficultyLine = "boss difficulty ";
    readonly string file;
    public Settings(string file)
    {
        this.file = file; bool[] saved = new bool[5];
        try
        {
            string[] l = File.ReadAllLines(file); Repeat = l.Contains("repeat on"); Performance = l.Contains("performance on"); Small = l.Contains("small on"); OnTop = l.Contains("top on");
            Theme = Math.Max(0, Array.FindIndex(Ink.Themes, s => l.Contains(ThemeLine + s.ToLowerInvariant()))); Mode = Math.Max(0, Array.FindIndex(ModeLines, l.Contains)); Afk = l.Contains("afk on"); Alerts = !l.Contains("alerts off"); Cards = !l.Contains("cards off"); Log = !l.Contains("log off");
            Seconds = Number(l, SecondsLine, LeastSeconds, MostSeconds, Seconds); Minutes = Number(l, MinutesLine, AntiAfk.Least, AntiAfk.Most, Minutes);
            for (int n = 0; n < 4; n++) { Wishes[n] = l.Contains(WishLines[n] + "on"); Needs[n] = !l.Contains(NeedLines[n] + "off"); }
            Pills = l.Contains(PillsLine + "on"); Herbs = l.Contains(HerbsLine + "on"); Rewards = l.Contains(RewardsLine + "on"); Daily = l.Contains(DailyLine + "on"); Break = Number(l, BreakLine, Cultivation.Pause.Least, Cultivation.Pause.Most, Break); Stats = l.Contains(StatsLine + "on"); Often = Number(l, OftenLine, Cultivation.Report.Least, Cultivation.Report.Most, Often) / OftenStep * OftenStep;
            Rounds = Number(l, RoundsLine, 0, MostRounds, Rounds); Speed = Number(l, SpeedLine, LeastSpeed, MostSpeed, Speed); Macro = (l.FirstOrDefault(s => s.StartsWith(MacroLine)) ?? MacroLine).Substring(MacroLine.Length);
            LockOn = !l.Contains("boss lock off"); Tickets = l.Contains(TicketsLine + "on"); Most = l.Contains(MostLine + "all") ? AllTickets : Number(l, MostLine, 1, MostTickets, Most); Difficulty = BossWishes.Difficulties.FirstOrDefault(d => l.Contains(DifficultyLine + d)) ?? ""; BossCards = !l.Contains(BossCardsLine + "off"); CardEvery = Number(l, EveryLine, 1, MostEvery, CardEvery);
            string id = l.FirstOrDefault(s => s.StartsWith(PingLine)); if (id != null && IsId(id.Substring(PingLine.Length))) Ping = id.Substring(PingLine.Length);
            for (int n = 0; n < Hot.Length; n++)
            {
                string line = l.FirstOrDefault(s => s.StartsWith(Lines[n])); Keys k;
                if (line != null && Enum.TryParse(line.Substring(Lines[n].Length), out k) && HotKey.Refuse(k) == null) { Hot[n] = k; saved[n] = true; }
            }
            string[] skill = (l.FirstOrDefault(s => s.StartsWith(SkillsLine)) ?? SkillsLine).Substring(SkillsLine.Length).Split(new[] { ", " }, StringSplitOptions.None);
            for (int n = 0; n < Skills.Length && skill.Length == Skills.Length; n++) { Keys k; if (skill[n] == "None") Skills[n] = Keys.None; else if (Enum.TryParse(skill[n], out k) && SkillKey.Refuse(k) == null) Skills[n] = k; }
            // Never the same key twice.
            for (int n = 1; n < Skills.Length; n++) if (Skills.Take(n).Contains(Skills[n])) Skills[n] = Keys.None;
            // Last, because it fails when another Windows user saved it. Then it has to be pasted again.
            string hidden = l.FirstOrDefault(s => s.StartsWith(LinkLine));
            if (hidden != null) { string link = Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(hidden.Substring(LinkLine.Length)), null, DataProtectionScope.CurrentUser)); if (Webhook.IsLink(link)) Link = link; }
        }
        catch (Exception) { /* Not there yet, or it cannot be read. */ }
        if (Hot[0] == Hot[1]) { Hot[0] = Keys.F6; Hot[1] = Keys.F7; }
        // The keys that the user chose for alchemy stay, and a macro or the boss gets another one than usual.
        // Two parts share a key only when the user chose that for both, and one part never has the same key twice.
        for (int n = 2; n < Hot.Length; n++) if (Hot.Take(n).Where((k, i) => Part(i) == Part(n) ? saved[i] : i < 2 && !saved[i]).Contains(Hot[n])) saved[n] = false;
        for (int n = 2; n < Hot.Length; n++) if (!saved[n]) { Keys[] others = Hot.Where((k, i) => i != n && (i < n || saved[i])).ToArray(); Hot[n] = new[] { n == 2 ? Keys.F8 : n == 3 ? Keys.F9 : Keys.F10, Keys.F10, n == 4 ? Keys.F9 : Keys.F7, n == 4 ? Keys.F8 : Keys.F7, Keys.F7, Keys.F6, Keys.F5 }.First(k => !others.Contains(k)); }
    }
    /// <summary>The part that a hotkey belongs to: alchemy, macro or boss.</summary>
    public static int Part(int hot) { return hot < 2 ? 0 : hot < 4 ? 1 : 2; }
    static int Number(string[] all, string line, int least, int most, int usual)
    {
        string s = all.FirstOrDefault(a => a.StartsWith(line)); int n;
        return s != null && int.TryParse(s.Substring(line.Length), out n) ? Math.Max(least, Math.Min(most, n)) : usual;
    }
    public static bool IsId(string text) { return Regex.IsMatch(text, @"\A[0-9]{17,20}\z"); }

    public void Save()
    {
        List<string> l = new List<string> {
            ModeLines[Mode], SecondsLine + Seconds, Afk ? "afk on" : "afk off", MinutesLine + Minutes, PillsLine + (Pills ? "on" : "off"), HerbsLine + (Herbs ? "on" : "off"), RewardsLine + (Rewards ? "on" : "off"), BreakLine + Break, DailyLine + (Daily ? "on" : "off"), Repeat ? "repeat on" : "repeat off", Lines[0] + Hot[0], Lines[1] + Hot[1], Lines[2] + Hot[2], Lines[3] + Hot[3], Lines[4] + Hot[4], SkillsLine + string.Join(", ", Skills), LockOn ? "boss lock on" : "boss lock off", TicketsLine + (Tickets ? "on" : "off"), MostLine + (Most == AllTickets ? "all" : Most.ToString()), BossCardsLine + (BossCards ? "on" : "off"), EveryLine + CardEvery, RoundsLine + Rounds, SpeedLine + Speed,
            OnTop ? "top on" : "top off", Alerts ? "alerts on" : "alerts off", Cards ? "cards on" : "cards off", StatsLine + (Stats ? "on" : "off"), OftenLine + Often, Log ? "log on" : "log off", Performance ? "performance on" : "performance off", Small ? "small on" : "small off", ThemeLine + Ink.Themes[Theme].ToLowerInvariant() };
        for (int n = 0; n < 4; n++) l.Add(WishLines[n] + (Wishes[n] ? "on" : "off")); for (int n = 0; n < 4; n++) l.Add(NeedLines[n] + (Needs[n] ? "on" : "off"));
        if (Difficulty != "") l.Add(DifficultyLine + Difficulty);
        if (Macro != "") l.Add(MacroLine + Macro);
        if (Ping != "") l.Add(PingLine + Ping);
        if (Link != "") l.Add(LinkLine + Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(Link), null, DataProtectionScope.CurrentUser)));
        File.WriteAllLines(file, l);
    }
}

/// <summary>
/// Tells if somebody left something open in the game and went away, so that it may no longer keep the click against the idle kick away: after a minute without the game in front.
/// The watcher asks about once a second, from its own thread, and the click itself brings the game to the front for a moment.
/// </summary>
class Away
{
    const double Long = 60, Silence = 10;
    readonly object gate = new object();
    /// <summary>When it was asked last, and since when the game is in front, or is not.</summary>
    double asked = double.NegativeInfinity, since;
    bool front, left;

    /// <summary>`back`: so many seconds in front count as a return. A click is shorter than 2.</summary>
    public bool Look(bool inFront, double t, double back)
    {
        lock (gate)
        {
            // Nobody asked for a while, so nobody knows where the game was: begin anew, on the careful side.
            if (t - asked > Silence) { left = false; front = inFront; since = t; }
            asked = t;
            if (front != inFront) { front = inFront; since = t; }
            if (front && t - since >= back) left = false;
            if (!front && t - since > Long) left = true;
            return left;
        }
    }
    public void Forget() { lock (gate) asked = double.NegativeInfinity; }
}

/// <summary>Tells if a brew is open, so that no click against the idle kick hurts it. The player does not look while Roblox is not in front, so its last step can be hours old.</summary>
class OpenBrew
{
    readonly Away away = new Away();
    public bool Look(Status s, double t)
    {
        // From the first ring until the pill is read.
        return !away.Look(s.GameInFront, t, 2) && (s.Step != Step.None || s.Text.StartsWith("Pill Tribulation") || s.Text == "Reading the pill.");
    }
}

/// <summary>Tells if a macro runs, so that the click does not land in it. While it only waits for the game it presses nothing there, and then Roblox would close the game for being idle.</summary>
class OpenMacro
{
    readonly Away away = new Away();
    public bool Look(MacroStatus s, double t)
    {
        if (s.Mode == MacroMode.Idle) { away.Forget(); return false; }
        // The macros know about the click and wait on during it, so they go on only when the user is back.
        return !away.Look(!s.Waiting, t, 0);
    }
    /// <summary>Another macro begins.</summary>
    public void Forget() { away.Forget(); }
}

/// <summary>The window. It only shows what the watcher, the player, the macros and the fighter say, and turns them on and off. This part holds what happens, Window.Draw.cs how it looks, and Window.Boss.cs what belongs to the boss.</summary>
public partial class App : Form, ILively, IGround
{
    enum Face { Idle, Stopped, NoEnglish, Waiting, Watching, Ring, Fire, Skip, Result }

    const int W = 440;
    internal const int High = 738;
    const int CheckSeconds = 15;
    static readonly string[] KeyWords = { "Alchemy", "Check View", "Record Macro", "Play Macro", "Boss" };
    /// <summary>The four modes, and the pages: Cultivation has Watch, Pills, Cards and Discord, Alchemy has Play, Pills, Log and Discord, Macro has Play and Macros, and Boss has Fight, Skills and Discord.</summary>
    internal const int Cultivate = 0, Refine = 1, Mimic = 2, Fight = 3, Play = 0, Pills = 1, Discord = 2, Watching = 3, Logbook = 4, Replay = 5, Shelf = 6, Messages = 7, Feeding = 8, Sums = 9, Arena = 10, Skills = 11;
    static readonly int[][] PagesOf = { new[] { Watching, Feeding, Messages, Sums, Discord }, new[] { Play, Pills, Logbook, Discord }, new[] { Replay, Shelf }, new[] { Arena, Skills, Discord } };

    readonly IPlayer player;
    readonly IWatcher watcher;
    readonly IMacro macro;
    readonly Settings settings;
    /// <summary>The mode that is shown, and the open page of each one.</summary>
    internal int mode;
    readonly int[] open = { Watching, Play, Replay, Arena };
    internal int page { get { return open[mode]; } }

    internal readonly ModeTab[] modes = { new ModeTab(0) { Text = "Cultivation" }, new ModeTab(1) { Text = "Alchemy" }, new ModeTab(2) { Text = "Macro" }, new ModeTab(3) { Text = "Boss" } };
    internal readonly TabButton[] tabs = { new TabButton { Text = "Play" }, new TabButton { Text = "Pills" }, new TabButton { Text = "Discord" }, new TabButton { Text = "Watch" }, new TabButton { Text = "Log" }, new TabButton { Text = "Play" }, new TabButton { Text = "Macros" }, new TabButton { Text = "Auto" }, new TabButton { Text = "Pills" }, new TabButton { Text = "Totals" }, new TabButton { Text = "Fight" }, new TabButton { Text = "Skills" } };
    internal readonly GlowButton start = new GlowButton { Text = "Start", AccessibleName = "Start", Strong = true }, check = new GlowButton { Text = "Check View", AccessibleName = "Check View" },
        trial = new GlowButton { Text = "Send a Test" }, rec = new GlowButton { Text = "Record", AccessibleName = "Record" };
    internal readonly Choice game = new Choice { Text = "Minigame Only", About = "Plays the rings and the fire of each brew", AccessibleName = "Minigame Only: you start each brew" }, repeat = new Choice { Text = "Repeat", About = "Also starts the next brew by itself", AccessibleName = "Repeat: refines again until the herbs run out" };
    internal readonly KeyChip[] chips = { new KeyChip(), new KeyChip(), new KeyChip(), new KeyChip(), new KeyChip() };
    /// <summary>The number after the last one of `rounds` means: until it is stopped.</summary>
    internal readonly Slider rounds = new Slider(1, Settings.MostRounds + 1, 1, "") { AccessibleName = "Repeat: how often the macro plays", Words = n => n > Settings.MostRounds ? "Until Stopped" : n == 1 ? "1 Time" : n + " Times" };
    internal readonly Slider speed = new Slider(Settings.LeastSpeed, Settings.MostSpeed, 25, "") { AccessibleName = "Speed of the macro", Words = n => (n / 100.0).ToString("0.##", CultureInfo.InvariantCulture) + "x" };
    internal readonly Picker picker = new Picker();
    internal readonly ShelfView shelf = new ShelfView { AccessibleName = "Saved Macros", About = m => Span(m.Milliseconds), Empty = "No macros yet." };
    internal readonly SmallButton rename = new SmallButton { Text = "Rename", AccessibleName = "Rename the Macro" }, remove = new SmallButton { Text = "Delete", AccessibleName = "Delete the Macro" };
    /// <summary>The field for a new name. It lies in the list, over the row of the macro.</summary>
    internal readonly TextBox title = Field("New Name of the Macro", 40);
    internal readonly Slider seconds = new Slider(Settings.LeastSeconds, Settings.MostSeconds, 5, " s") { AccessibleName = "Alert After: seconds without a gain", Words = n => n + " s" }, minutes = new Slider(AntiAfk.Least, AntiAfk.Most, 1, " min") { AccessibleName = "Right-Click Every: minutes between two clicks" };
    /// <summary>The status card: how many minutes lie between two, and its switch.</summary>
    internal readonly Slider often = new Slider(Cultivation.Report.Least, Cultivation.Report.Most, Settings.OftenStep, " min") { AccessibleName = "Status Card Every: minutes between two cards" };
    internal readonly Toggle stats = new Toggle { Text = "Status Card", AccessibleName = "Status Card to Discord, with your boosts, pills and stats" };
    internal readonly Toggle herbs = new Toggle { Text = "Herb Timer", AccessibleName = "Herb Timer: tells in Discord when the herbs are ready" };
    internal readonly Toggle claim = new Toggle { Text = "Claim Rewards", AccessibleName = "Claim Rewards: takes the free Daily and Playtime Rewards" };
    /// <summary>The page Totals: the last seven days, and the card about each one.</summary>
    internal readonly Toggle daily = new Toggle { Text = "Daily Card", AccessibleName = "Daily Card to Discord, with the totals of the day" };
    internal readonly WeekView week = new WeekView { AccessibleName = "Totals of the Last Seven Days" };
    /// <summary>Beside Start while cultivation is shown, and how long a pause is.</summary>
    internal readonly GlowButton pause = new GlowButton { Text = "Pause", AccessibleName = "Pause" };
    internal readonly Slider pauseFor = new Slider(Cultivation.Pause.Least, Cultivation.Pause.Most, 1, " min") { AccessibleName = "Pause For: minutes of a pause" };
    internal readonly Lamps lamps = new Lamps();
    internal readonly Toggle feed = new Toggle { Text = "Auto Pills", AccessibleName = "Auto Pills: takes the pills of what you train" };
    /// <summary>How Auto Pills works, in the order of the settings, and the boosts that `Wait for Boosts` waits for. These are only there while it is on.</summary>
    internal readonly Option[] wishes = { new Option { Text = "Sleep Mode", AccessibleName = "Sleep Mode: takes no 10x pills" }, new Option { Text = "Lower Grades First", AccessibleName = "Lower Grades First: weaker pills for the time, one or two strong ones on top" }, new Option { Text = "Wait for Boosts", AccessibleName = "Wait for Boosts: pills run only while your boosts are on" }, new Option { Text = "Fortune Pill", AccessibleName = "Fortune Pill: runs while no Qi or Body Pill does" } };
    internal readonly Option[] needs = { new Option { Little = true, Text = "Server 2x", AccessibleName = "Wait for Server 2x" }, new Option { Little = true, Text = "Blessing", AccessibleName = "Wait for Heaven's Blessing" }, new Option { Little = true, Text = "Mandate", AccessibleName = "Wait for the Mandate of Heaven" }, new Option { Little = true, Text = "Territory", AccessibleName = "Wait for the Sect Territory" } };
    internal readonly Toggle afk = new Toggle { Text = "Anti AFK", AccessibleName = "Anti AFK" }, alerts = new Toggle { Text = "Alerts", AccessibleName = "Alerts to Discord when the gains stop" }, cards = new Toggle { Text = "Pill Cards", AccessibleName = "Pill Cards to Discord, one for each run" };
    internal readonly TextBox link = Field("Discord webhook link", 1000), ping = Field("Discord ID to Ping", 40);
    /// <summary>A good link shows only a word and this button. `before`: the link when it was pressed.</summary>
    internal readonly SmallButton change = new SmallButton { Text = "Change", AccessibleName = "Change the Webhook Link" }, copy = new SmallButton { Text = "Copy", AccessibleName = "Copy the Log" };
    string before = "";
    bool field;
    internal readonly LogView story = new LogView { AccessibleName = "Log of Alchemy" };
    internal readonly Toggle record = new Toggle { AccessibleName = "Log", Bare = true };
    /// <summary>What is only there on one page, in the order of `tabs`, and on the page of the settings.</summary>
    readonly Control[][] pages;
    readonly Control[] rows;
    readonly BarButton pin = new BarButton(0), hide = new BarButton(1) { AccessibleName = "Minimize" }, close = new BarButton(2) { AccessibleName = "Close" };
    internal readonly BarButton gear = new BarButton(3) { AccessibleName = "Settings" };
    internal readonly SmallButton back = new SmallButton { Text = "Back", AccessibleName = "Back" };
    internal readonly Toggle calm = new Toggle { AccessibleName = "Performance Mode", Bare = true };
    internal readonly ThemePick themes = new ThemePick();
    /// <summary>The home of the app, and its maker in Discord: the name that people see there, and the username that finds the person. The only place where they stand.</summary>
    internal const string Home = "https://github.com/1alipede/Dao-Protector", Maker = "loaf", MakerId = "alipede";
    /// <summary>" Beta" for a test version, "" for a finished one.</summary>
    const string Stage = "";
    internal static string Release { get { return "Version " + typeof(App).Assembly.GetName().Version.ToString(3) + Stage; } }
    internal readonly MarkButton web = new MarkButton { Text = "GitHub", Mark = Glyph.GitHub, AccessibleName = "GitHub: open the page of the app" }, maker = new MarkButton { Text = Maker, Lift = "Add me on Discord", Copies = true, Mark = Glyph.Discord, AccessibleName = "Discord: " + Maker + ", copy the username " + MakerId };
    internal Action<string> Browse = url => { using (Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })) { } };
    double nameAt = -99, lostAt = -99;
    /// <summary>The page of the settings is open, over everything else.</summary>
    internal bool Setup { get; private set; }
    /// <summary>Milliseconds until the window looks again.</summary>
    internal int Pace { get { return clock.Interval; } }
    internal virtual bool Active { get { return ActiveForm == this; } }
    readonly System.Windows.Forms.Timer clock = new System.Windows.Forms.Timer { Interval = 50 };
    /// <summary>`about`: the bubbles of the signs. They come faster, and also while the game is in front.</summary>
    internal readonly Bubble tip = new Bubble(), about = new Bubble { InitialDelay = 120, ReshowDelay = 60, ShowAlways = true };
    internal readonly List<Info> Infos = new List<Info>();
    readonly Emblem emblem = new Emblem();
    readonly OpenBrew brew = new OpenBrew();
    readonly OpenMacro hold = new OpenMacro();
    bool gone;
    RegisteredWaitHandle listening;

    /// <summary>The hotkeys now, the numbers that Windows knows them by, and which ones another program has.</summary>
    internal readonly Keys[] keys;
    readonly int[] ids = new int[5];
    readonly bool[] taken = new bool[5];
    int lastId;
    /// <summary>While a macro or a fight runs: more combinations for the keys that end it, by the number that Windows knows them by.</summary>
    readonly Dictionary<int, Keys> spare = new Dictionary<int, Keys>();
    /// <summary>For which keys they were taken.</summary>
    int[] spareFor = new int[0];
    /// <summary>The chip that waits for a key, after those of the hotkeys come the skills, and the key that was just chosen and is still held down. -1: none.</summary>
    int waiting = -1, fresh = -1;
    /// <summary>A sentence about the keys, for a few seconds.</summary>
    string keyNote = "";
    bool keyBad;
    double keyUntil = -99;

    /// <summary>Why something was refused, for a few seconds, in the mode where it happened.</summary>
    string aside = "";
    int asideMode;
    double asideUntil = -99;

    // What is shown now, in any mode. `Third`: a small line below the other two.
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

    // Macros. `doing`: the newest moment, `saved`: all of them.
    MacroStatus doing = new MacroStatus();
    MacroInfo[] saved = new MacroInfo[0];
    /// <summary>What the window itself has to say while nothing runs.</summary>
    string answer = "";
    /// <summary>`halted`: the user stopped it. `done`: all rounds were played.</summary>
    bool halted, done;
    double roundAt = -99;
    /// <summary>The strip: how busy each half second of the recording was, or each finished round. From 0 to 1.</summary>
    internal readonly List<double> Wave = new List<double>();
    int waveAt, waveInputs, roundsSeen;
    /// <summary>How far the round is in the ring. It follows softly.</summary>
    internal double Swept { get; private set; }
    /// <summary>The macro that gets a new name, or null. The one that Delete asks about, or null, and since when.</summary>
    string naming, unsure;
    double askedAt;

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

    static TextBox Field(string name, int most) { return new TextBox { UseSystemPasswordChar = most > 100, AccessibleName = name, BorderStyle = BorderStyle.None, MaxLength = most }; }

    /// <summary>`file`, `scale` and `sender` are only for the test.</summary>
    public App(IPlayer player, IWatcher watcher, IMacro macro, IBoss boss, string file = null, float scale = 0, Func<string, string, string, Answer> sender = null)
    {
        this.sender = sender ?? Webhook.Send; courier = new Courier(this.sender); herald = new Courier(this.sender);
        pages = new[] { new Control[] { game, repeat }, new Control[0], new Control[] { link, change, ping, alerts, cards, trophies, every }, new Control[] { lamps, seconds, afk }, new Control[] { story, copy },
            new Control[] { picker, rounds, speed }, new Control[] { shelf, rename, remove }, new Control[] { claim, herbs, stats }, new Control[] { feed }.Concat(wishes).Concat(needs).ToArray(), new Control[] { week, daily }, new Control[] { grades, locks, burns, most }, skills };
        rows = new Control[] { back, calm, themes, record, minutes, often, pauseFor, chips[0], chips[1], chips[2], chips[3], chips[4], web, maker };
        this.player = player; this.watcher = watcher; this.macro = macro; this.boss = boss;
        settings = new Settings(file ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.txt"));
        keys = settings.Hot; mode = settings.Mode;
        Stopwatch w = Stopwatch.StartNew(); Seconds = () => w.Elapsed.TotalSeconds;
        Text = "Dao Protector"; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true; Ink.Use(settings.Theme);
        using (Stream s = typeof(App).Assembly.GetManifestResourceStream("icon.ico")) if (s != null) Icon = new Icon(s);
        Controls.AddRange(new Control[] { wheel, start, check, trial, rec, pause, reset, modes[0], modes[1], modes[2], modes[3], tabs[3], tabs[8], tabs[0], tabs[1], tabs[4], tabs[7], tabs[9], tabs[5], tabs[6], tabs[10], tabs[11], tabs[2] });
        title.Visible = false; shelf.Controls.Add(title);
        foreach (Control[] all in pages) Controls.AddRange(all);
        Controls.AddRange(rows); Controls.AddRange(new Control[] { gear, pin, shape, hide, close });
        Dress(); wheel.Picture = BarRing; Mini = settings.Small; ShowMode();
        given = scale > 0; full = given ? scale : Dpi(Handle) / 96f; k = Suit();
        Lay();
        (settings.Repeat ? repeat : game).Checked = true; player.Repeat = settings.Repeat;
        seconds.Number = settings.Seconds; minutes.Number = settings.Minutes; afk.Checked = settings.Afk; feed.Checked = settings.Pills; for (int n = 0; n < 4; n++) { wishes[n].Checked = settings.Wishes[n]; needs[n].Checked = settings.Needs[n]; } herbs.Checked = settings.Herbs; claim.Checked = settings.Rewards; daily.Checked = settings.Daily; pauseFor.Number = settings.Break; often.Number = settings.Often; stats.Checked = settings.Stats;
        link.Text = settings.Link; ping.Text = settings.Ping; alerts.Checked = settings.Alerts; cards.Checked = settings.Cards; record.Checked = settings.Log;
        calm.Checked = settings.Performance; Perform(); themes.Set(settings.Theme);
        rounds.Number = settings.Rounds == 0 ? Settings.MostRounds + 1 : settings.Rounds; speed.Number = settings.Speed;
        locks.Checked = settings.LockOn; burns.Checked = settings.Tickets; most.Number = settings.Most; trophies.Checked = settings.BossCards; every.Number = settings.CardEvery; Want();
        // The game comes to the front for the click too, and a macro or a fight must not take that for the user.
        macro.Visited = boss.Visited = () => watcher.Visiting;
        // Both are asked from the thread of the watcher.
        watcher.Alchemy = () => player.On || boss.On;
        watcher.Brewing = () => (player.On || player.LookOnly) && brew.Look(player.Now, Seconds()) || hold.Look(macro.Now, Seconds()) || arena.Look(boss.On, boss.Now, Seconds());
        watcher.Keep(Path.GetDirectoryName(Path.GetFullPath(file ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.txt"))));
        Reach(); Awake(); Prefer(); Feed(); Garden(); Regular(); Record(); watcher.Claim(settings.Rewards); watcher.Daily(settings.Daily); watcher.PauseFor = settings.Break;
        TopMost = pin.Lit = settings.OnTop; Cultivation.Mouse.Pinned = () => settings.OnTop; PinWords();
        tip.SetToolTip(hide, "Minimize"); tip.SetToolTip(close, "Close");
        tip.SetToolTip(gear, "Settings"); tip.SetToolTip(back, "Back to the app. Esc does the same.");
        Explain(calm, "Performance Mode", "Turns off all animations, so that the app uses as little power as possible.\nThe watch, alchemy and the macros work exactly the same.");
        Explain(themes, "Theme", "How the app looks. It works the same in each one.\nThe moon is red while you train Physique and silver while you train Qi. It gets darker while no gain comes, and the brush stroke gets shorter.");
        Hint(check, "Shows for 15 seconds what it sees. It presses nothing.");
        Explain(game, game.Text, "You start each brew. It plays the rings and the fire."); Explain(repeat, repeat.Text, "Refines again until the herbs run out.");
        Explain(chips[0], "Alchemy", "Starts and stops alchemy. It works in every window.\nTo change the key, click it, then press the new one. Alchemy, Macro and Boss can share a key: then it works for the one that is open."); Explain(chips[1], "Check View", "Shows for 15 seconds what alchemy sees. It presses nothing.\nIt works in every window. To change the key, click it, then press the new one.");
        Explain(chips[2], "Record Macro", "Starts and stops recording a macro. It works in every window.\nTo change the key, click it, then press the new one. Alchemy, Macro and Boss can share a key: then it works for the one that is open."); Explain(chips[3], "Play Macro", "Plays the chosen macro, and stops it. It works in every window.\nTo change the key, click it, then press the new one. Alchemy, Macro and Boss can share a key: then it works for the one that is open.");
        Explain(chips[4], "Boss", "Starts and stops the fight. It works in every window.\nTo change the key, click it, then press the new one. Alchemy, Macro and Boss can share a key: then it works for the one that is open.");
        Explain(link, "Webhook", "The channel that gets the messages.\nIn Discord: Server Settings, Integrations, Webhooks, New Webhook, Copy Webhook URL. Then paste it here.\nKeep it secret: whoever has it can write in that channel.");
        Explain(seconds, "Alert After", "So long without a gain, then the alert goes out. To change it, press Stop first.");
        Explain(minutes, "Anti AFK Clicks Every", "How often Anti AFK right-clicks in the game. Roblox closes it after 20 minutes without any input.");
        Explain(afk, afk.Text, "Right-clicks in the game before Roblox closes it for being idle. How often is in the settings.\nIt waits for a moment in which you leave the mouse and the keyboard alone. It does not click in the middle of a brew or a macro.\nWhen your training stops, it presses Qi or Physique in the toolbar again, whichever you trained last.\nA minimized Roblox is opened for the click and minimized again.");
        Explain(feed, feed.Text, "Takes the Supreme pills of what you train: Qi pills for Qi, Physique pills for Physique. It uses up the pills in your pouch.\nThe weakest ones come first. At 3 h 20 min it takes one of the strongest, lets all of it run out and begins again.\nThe pill of what you do not train is paused. Pills for both, like the Fortune Pill, are left alone, unless you turn that on below.\nFor it Roblox comes to the front, usually for less than a minute. It waits while you play, brew or run a macro.");
        Explain(wishes[0], wishes[0].Text, "For the night: it never takes a 10x pill and uses the next strongest instead.\nWhile a 10x pill runs, it adds nothing. It goes on when that pill is over.");
        Explain(wishes[1], wishes[1].Text, "Saves your strongest pills: it fills the time with weaker ones, also below Supreme.\nThen it puts only one or two of the strongest on top. The time gets shorter then: a stronger pill counts the time of weaker ones for less.\nIt takes lower grades only when you have a Supreme pill to go on top.");
        Explain(wishes[2], wishes[2].Text, "Pills are taken and run only while the boosts marked below are on.\nWhen one is missing, your pill is paused. It goes on when they are back.\nFor it the app looks at the boost list in the game every few minutes.");
        Explain(wishes[3], wishes[3].Text, "Lets a Fortune Pill that you already took run while no Qi or Body Pill runs, and pauses it again after that.\nIt never takes a new one.");
        Hint(needs[0], "The Server 2x of what you train, Qi or Physique."); Hint(needs[1], "Heaven's Blessing for what you train."); Hint(needs[2], "The Mandate of Heaven of your sect."); Hint(needs[3], "The boost of your Sect Territory. Any percentage is enough.");
        Explain(herbs, herbs.Text, "Looks at your garden in the game about once an hour and tells you in Discord when the herbs are ready to harvest.\nFor it Roblox comes to the front for some seconds. It waits while you play, brew or run a macro.");
        Explain(alerts, alerts.Text, "A message with a picture of the game when the gains stop."); Explain(cards, cards.Text, "One card for each run of alchemy, with its pills.");
        Explain(stats, stats.Text, "Every so many minutes a message with your boosts, the time left of your pills and a picture of your stats.\nFor it Roblox comes to the front for some seconds. The app opens the boost list and the stats, takes a picture and closes them again.\nIt waits while you play, while you are in a brew and while a macro records or plays.\nHow often it goes out is in the settings.");
        Explain(often, "Status Card Every", "How often the Status Card goes to Discord. Its switch is on the Auto page of Cultivation.");
        Explain(claim, claim.Text, "Claims the free Daily and Playtime Rewards in the game, and tells you in Discord what you got.\nWhat is claimed is not looked at again until the game resets, once a day.\nFor it Roblox comes to the front for some seconds. It waits while you play, brew or run a macro.");
        Explain(daily, daily.Text, "One message about the finished day, soon after midnight on this PC: how long you trained, what you gained, your pills and stops.\nTo know what you gained, the app opens your stats in the game when you begin, every three hours and before midnight.\nWithout it the hours still count, but not the gains.");
        Explain(pauseFor, "Pause For", "How long a pause lasts. The button Pause is beside Start.\nIt also begins by itself when you walk in the game, and then it counts from your last step.\nMeanwhile no alert goes out and nothing is pressed. After it the app goes back to training.");
        Explain(lamps, "Boosts and Pill", "The boosts for what you train, and how long your pill still works.\nBright: it is on. Red: it is missing. Gray: not known yet.\nIt comes from the last look at the boost list, which Wait for Boosts and the Status Card take.");
        Explain(ping, "ID to Ping", "The alerts ping this Discord user. Leave it empty for no ping."); Explain(record, "Log", "Keeps what alchemy and the boss part do until the app closes.\nIt is on the Log page of Alchemy."); Hint(copy, "Puts all lines on the clipboard.");
        Hint(rec, "Records your keys and your mouse, only while Roblox is in front.\nChat that you type in Roblox is recorded too.");
        Hint(picker, "The macro that Start plays. Click its name to see all of them."); Hint(shelf, "Click a macro to choose it.");
        Explain(rounds, "Repeat", "How often it plays. At the right end it plays until you stop it.\nThe arrow keys change it one by one."); Explain(speed, "Speed", "1x is as fast as you recorded it.");
        ExplainBoss();
        // The signs are new here. Without ShowPage those of all pages would be there at first.
        Signs(); ShowPage(); Hint(rename, "Gives the chosen macro another name."); Hint(remove, "Deletes the chosen macro. It asks once more.");
        start.Click += (s, e) => { if (mode == Refine) StartStop(); else if (mode == Mimic) PlayStop(); else if (mode == Fight) BossStop(); else Watch(!watcher.On); };
        rec.Click += (s, e) => Tape();
        picker.Moved += way => { int n = Array.IndexOf(saved, Chosen); if (n >= 0) Choose(saved[(n + way + saved.Length) % saved.Length].Name); };
        picker.Click += (s, e) => Turn(Shelf);
        shelf.Picked += name => { Named(true); Choose(name); }; shelf.Renaming += Name1; shelf.Removing += Remove;
        rename.Click += (s, e) => Name1(); remove.Click += (s, e) => Remove();
        title.KeyDown += (s, e) => { if (e.KeyCode != Keys.Enter && e.KeyCode != Keys.Escape) return; e.SuppressKeyPress = true; if (Named(e.KeyCode == Keys.Enter)) ActiveControl = shelf; Tick(); };
        rounds.Moved += () => { settings.Rounds = rounds.Number > Settings.MostRounds ? 0 : rounds.Number; Tick(); }; speed.Moved += () => { settings.Speed = speed.Number; Tick(); };
        rounds.Chosen += () => Save(); speed.Chosen += () => Save();
        check.Click += (s, e) => Check();
        trial.Click += (s, e) => TryOut();
        pause.Click += (s, e) => { watcher.Paused = !watcher.Paused; Tick(); };
        pauseFor.Moved += () => { settings.Break = pauseFor.Number; watcher.PauseFor = pauseFor.Number; Tick(); }; pauseFor.Chosen += () => Save();
        daily.CheckedChanged += (s, e) => { settings.Daily = daily.Checked; watcher.Daily(daily.Checked); testNote = ""; Save(); Tick(); };
        claim.CheckedChanged += (s, e) => { settings.Rewards = claim.Checked; watcher.Claim(claim.Checked); Save(); Tick(); };
        change.Click += (s, e) => { before = settings.Link; link.Visible = true; ActiveControl = link; link.SelectAll(); Tick(); };
        link.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; if (before != "") link.Text = before; Shut(); } };
        link.HandleCreated += (s, e) => Wish(link, "Paste the link here"); ping.HandleCreated += (s, e) => Wish(ping, "Optional: your Discord ID");
        record.CheckedChanged += (s, e) => { settings.Log = record.Checked; Record(); Save(); Tick(); };
        copy.Click += (s, e) => CopyLog();
        for (int i = 0; i < modes.Length; i++) { int n = i; modes[n].Click += (s, e) => Go(n); }
        for (int i = 0; i < chips.Length; i++)
        {
            int n = i;
            chips[n].Click += (s, e) => Ask(waiting == n ? -1 : n);
            chips[n].LostFocus += (s, e) => { if (waiting == n) Ask(-1); };
            chips[n].Pressed = Press;
        }
        HearBoss0(); HearTips();
        for (int i = 0; i < tabs.Length; i++) { int n = i; tabs[n].Click += (s, e) => Turn(n); }
        repeat.CheckedChanged += (s, e) => { player.Repeat = settings.Repeat = repeat.Checked; Save(); Tick(); };
        seconds.Moved += () => { settings.Seconds = seconds.Number; Tick(); };
        minutes.Moved += () => { settings.Minutes = minutes.Number; Awake(); Tick(); };
        often.Moved += () => { settings.Often = often.Number; Regular(); Tick(); };
        seconds.Chosen += () => Save(); minutes.Chosen += () => Save(); often.Chosen += () => Save();
        afk.CheckedChanged += (s, e) => { settings.Afk = afk.Checked; Awake(); Save(); Tick(); };
        link.TextChanged += (s, e) => { string text = link.Text.Trim(); Typed(ref settings.Link, Webhook.IsLink(text) ? text : ""); };
        ping.TextChanged += (s, e) => { string text = ping.Text.Trim(); Typed(ref settings.Ping, Settings.IsId(text) ? text : ""); };
        alerts.CheckedChanged += (s, e) => { settings.Alerts = alerts.Checked; Reach(); testNote = ""; Save(); Tick(); };
        cards.CheckedChanged += (s, e) => { settings.Cards = cards.Checked; Reach(); testNote = ""; Save(); Tick(); };
        feed.CheckedChanged += (s, e) => { settings.Pills = feed.Checked; Feed(); Save(); Tick(); };
        for (int i = 0; i < 4; i++)
        {
            int n = i;
            wishes[n].CheckedChanged += (s, e) => { settings.Wishes[n] = wishes[n].Checked; Prefer(); if (n == 2) Unfold(); Save(); Tick(); };
            needs[n].CheckedChanged += (s, e) => { settings.Needs[n] = needs[n].Checked; Prefer(); Save(); Tick(); };
        }
        herbs.CheckedChanged += (s, e) => { settings.Herbs = herbs.Checked; Garden(); testNote = ""; Save(); Tick(); };
        stats.CheckedChanged += (s, e) => { settings.Stats = stats.Checked; Regular(); testNote = ""; Save(); Tick(); };
        web.Click += (s, e) => Visit(); maker.Click += (s, e) => CopyName(); Hint(web, "Opens the page of the app in your browser."); Hint(maker, "Copies the username " + MakerId + ".");
        shape.Click += (s, e) => Shrink(!Mini); wheel.Click += (s, e) => Go((mode + 1) % modes.Length);
        gear.Click += (s, e) => Gear(!Setup); back.Click += (s, e) => Backward();
        calm.CheckedChanged += (s, e) => { settings.Performance = calm.Checked; if (Still) Clear(); Perform(); Save(); Tick(); };
        themes.Picked += Paint0;
        pin.Click += (s, e) => Pin();
        hide.Click += (s, e) => WindowState = FormWindowState.Minimized;
        close.Click += (s, e) => Close();
        clock.Tick += (s, e) => Tick();
        clock.Start();
        // To ask for the scale of the screen, the window had to exist before it had its size, and Windows put it in the middle then.
        if (IsHandleCreated) { Rectangle d = Screen.FromHandle(Handle).WorkingArea; StartPosition = FormStartPosition.Manual; Location = new Point(d.X + (d.Width - Width) / 2, d.Y + Math.Max(0, (d.Height - Height) / 2)); }
        ActiveControl = start;
    }

    // ---- The settings

    /// <summary>Opens the page of the settings over everything else, or closes it. What runs goes on.</summary>
    internal void Gear(bool on)
    {
        if (on == Setup) return;
        if (on) Reshape(false);                          // the page needs the large window now
        Blend(() => Gear0(on));
    }
    void Gear0(bool on)
    {
        Leave1(); if (waiting >= 0) Quiet();
        ActiveControl = null; Tips = false; Setup = gear.Lit = on; gear.Invalidate();
        ShowPage(); Invalidate(); ActiveControl = on ? (Control)back : start; Tick();
    }
    /// <summary>The user chose another theme. The old one fades away over it.</summary>
    internal void Paint0(int n) { if (n == settings.Theme) return; Blend(() => Dye(n)); Save(); }
    internal void Dye(int n) { settings.Theme = n; Ink.Use(n); Repaint(); }
    void Repaint() { Dress(); Lay(); themes.Set(settings.Theme); Array.Clear(drawn, 0, drawn.Length); sky = Sky; Edge(); Invalidate(true); Tick(); }
    /// <summary>The colors of the theme for everything that does not ask for them itself.</summary>
    void Dress()
    {
        BackColor = Ink.Back; foreach (Control c in Controls) Dress(c); foreach (TextBox b in new[] { link, ping, title }) { b.BackColor = Ink.Paper; b.ForeColor = Ink.Text; } change.BackColor = Ink.Paper;
        for (int n = 0; n < modes.Length; n++) modes[n].Glow = Ink.Own(n); check.Glow = record.Glow = chips[0].Glow = chips[1].Glow = copy.Glow = Ink.Jade; calm.Glow = Ink.Mix(Ink.Dim, Ink.Text, .5);
        minutes.Glow = often.Glow = pauseFor.Glow = Ink.Cult; foreach (GlowButton b in skills) b.Glow = Ink.Foe; grades.Glow = reset.Glow = chips[4].Glow = locks.Glow = burns.Glow = most.Glow = trophies.Glow = every.Glow = Ink.Foe; rec.Glow = chips[2].Glow = chips[3].Glow = rounds.Glow = speed.Glow = picker.Glow = rename.Glow = remove.Glow = shelf.Glow = Ink.Violet;
        web.Glow = Ink.Mix(Ink.Dim, Ink.Text, .7); maker.Glow = Color.FromArgb(139, 148, 236); foreach (Entry l in story.Lines) l.Rows = null;
    }
    static void Dress(Control c) { c.BackColor = Ink.Back; c.ForeColor = Ink.Text; foreach (Control i in c.Controls) Dress(i); }
    /// <summary>Performance Mode begins or ends. What moved stands still in its first position.</summary>
    void Perform()
    {
        turn = 0; tip.UseAnimation = tip.UseFading = about.UseAnimation = about.UseFading = !Still; calm.Text = Still ? "On" : "Off";
        Array.Clear(drawn, 0, drawn.Length); Invalidate(true);
    }
    protected override bool ProcessCmdKey(ref Message m, Keys key)
    {
        if (key == Keys.Escape && Setup) { Backward(); return true; }
        if (key == Keys.Escape && Mini) { Shrink(false); return true; }
        return base.ProcessCmdKey(ref m, key);
    }
    /// <summary>What the page of the settings has to say: about the keys, or that nothing can be saved.</summary>
    void DecideSetup(double t)
    {
        Note = ""; noteBad = false;
        if (taken.Contains(true)) { Note = string.Join(" and ", keys.Where((k, i) => taken[i]).Distinct().Select(HotKey.Name)) + (keys.Where((k, i) => taken[i]).Distinct().Count() == 1 ? " is" : " are") + " used by another program. Choose another key."; noteBad = true; }
        if (saveTold != "") { Note = saveTold; noteBad = true; }
        if (t < lostAt + 8) { Note = "The browser could not be opened. The page is " + Home.Substring(8); noteBad = true; }
        SayMore(t);
        if (maker.Say != "" && t > nameAt + 2) maker.Say = "";
    }
    void Visit() { lostAt = -99; try { Browse(Home); } catch (Exception) { lostAt = Seconds(); } Tick(); }
    void CopyName()
    {
        try { ToClipboard(MakerId); maker.Say = "Copied"; } catch (ExternalException) { maker.Say = "Try Again"; /* Another program holds the clipboard. */ }
        nameAt = Seconds();
    }

    // ---- The modes and the pages

    /// <summary>Shows this mode, also the next time.</summary>
    internal void Go(int n) { if (Setup || mode != n) Blend(() => Go0(n)); else Tick(); }
    void Go0(int n)
    {
        Gear(false);
        if (mode != n)
        {
            if (waiting >= 0) Quiet();
            if (ActiveControl == link) ActiveControl = start;
            Leave1();
            mode = n; settings.Mode = n; Save();
            if (n == Cultivate) level = 0;      // the ring fills up before the eyes of the user
            ShowMode(); PlaceMode();
        }
        Tick();
    }
    void ShowMode()
    {
        SuspendLayout();
        Hint(start, mode == Fight ? "Fights the boss while Roblox is in front: it presses your skills and plays the skill checks." : mode == Mimic ? "Plays the macro while Roblox is in front, and waits while it is not." : mode == Refine ? "While it is on, it moves the mouse and presses Space in the game." : "It only looks at the game. Only Anti AFK ever clicks in it.");
        Hint(shape, Mini ? "Makes the window large again. Esc does the same." : "Shrinks the window to a small bar"); shape.AccessibleName = Mini ? "Large Window" : "Small Window"; shape.Kind = Mini ? 5 : 4;
        Hint(trial, mode == Fight ? "Sends a small boss card to Discord." : mode == Refine ? "Sends a small pill card to Discord." : "Sends a test alert with a picture of the game."); trial.AccessibleName = mode != Cultivate ? "Send a Test Card" : "Send a Test Alert";
        ShowPage();
        ResumeLayout();
        Invalidate();
    }
    /// <summary>An explanation that shows when the mouse rests on it. A screen reader gets it too.</summary>
    void Hint(Control c, string text) { tip.SetToolTip(c, text); c.AccessibleDescription = text; }
    /// <summary>The same, but behind a small "i": on the switch itself, or beside the name of the function on the window.</summary>
    void Explain(Control c, string title, string text)
    {
        Info i = new Info(c, title); Infos.Add(i); c.AccessibleDescription = text; if (c is Option || c is Choice || c is Lamps || c is Toggle && !rows.Contains(c)) i.Join(c); else Controls.Add(i); about.SetToolTip(i, text);
    }
    internal void Turn(int n) { if (Setup || page != n) Blend(() => Turn0(n)); else Turn0(n); }
    void Turn0(int n)
    {
        Leave1(); Gear(false);
        open[mode] = n;
        if (ActiveControl == link) ActiveControl = start;
        if (waiting >= 0) Quiet();
        ShowPage(); Tick();
    }
    void ShowPage()
    {
        field = !Linked; if (!field) before = "";
        foreach (Control c in rows) c.Visible = Setup && (!Tips || c == back);
        hints.Visible = Setup && !Tips; guide.Visible = Tips; foreach (Control c in topics) c.Visible = Tips;
        bool full = !Setup && !Mini;
        foreach (Info i in Infos) if (i.Parent == this) i.Visible = Setup ? !Tips && rows.Contains(i.Of) : full && pages[page].Contains(i.Of) && (i.Of == link || Here(i.Of));
        foreach (Control c in modes) c.Visible = full;
        foreach (Control c in new Control[] { gear, pin, hide }) c.Visible = !Mini;
        // In the small window Record is on the left of Start, and Tab goes from left to right.
        wheel.Visible = Mini; start.TabIndex = Mini ? modes[0].TabIndex : wheel.TabIndex + 1;
        start.Visible = !Setup; for (int n = 0; n < tabs.Length; n++) tabs[n].Visible = full && PagesOf[mode].Contains(n);
        for (int i = 0; i < pages.Length; i++) foreach (Control c in pages[i]) c.Visible = full && i == page && Here(c);
        if (!unfolds) foreach (Option o in needs) o.Shown = 1;
        // The test belongs only to the page of Discord. On the others Pause is there, or Check View.
        trial.Visible = full && page == Discord; pause.Visible = full && mode == Cultivate && page != Discord; check.Visible = full && mode == Refine && page != Discord; rec.Visible = !Setup && mode == Mimic; reset.Visible = full && mode == Fight && page != Discord;
    }
    /// <summary>If this part of an open page is there now. Some belong to one mode, or to a switch.</summary>
    bool Here(Control c) { return c == link ? field : c == change ? !field : c == cards ? mode == Refine : c == ping || c == alerts ? mode != Fight : c == trophies ? mode == Fight : c == every ? mode == Fight && settings.BossCards : c == most ? settings.Tickets : !needs.Contains(c) || settings.Wishes[2]; }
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
    void Feed() { watcher.Pills(feed.Checked); }
    /// <summary>The watcher gets a new object each time, because it reads it from its own thread.</summary>
    void Prefer() { bool[] w = settings.Wishes, n = settings.Needs; watcher.Wish(new PillWishes { Sleep = w[0], Lower = w[1], Boosts = w[2], Fortune = w[3], Server = n[0], Blessing = n[1], Mandate = n[2], Territory = n[3] }); }
    void Garden() { watcher.Herbs(herbs.Checked); }
    void Regular() { watcher.Report(stats.Checked, often.Number); }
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
        if (!on) Say("IDLE", "", "Press Start when you begin to train.");
        else if (s == null) Say("LINKING", "FINDING THE GAME", "Looking for the game...");
        else if (watcher.PausedUntil != null) Say("PAUSED", Clock(watcher.PausedUntil.Value - Today()) + " LEFT", (s.Paused && s.Text.StartsWith("You are walking") ? "You are walking. " : "") + "No alert goes out and nothing is pressed.");
        else if (s.Alarm) { Say(s.View == View.Closed ? "NO GAME" : s.View == View.Minimized ? "NO VIEW" : "STOPPED", "FOR " + Long(quiet), s.Text); noteBad = true; }
        else if (s.Held) Say("PAUSED", boss.On ? "DURING THE FIGHT" : "DURING ALCHEMY", boss.On ? "Paused while the boss is on." : s.Text);
        else
        {
            Say(s.Gain != null ? s.Gain.Split(' ')[0] : s.Seen || s.Kind != null ? "TRAINING" : "WAITING", s.Kind != null ? s.Kind.ToUpperInvariant() : s.Seen ? "GAIN SEEN" : "FOR A GAIN", s.Text);
            // The ring says how much and of what.
            if (s.Gain != null && Note.StartsWith("Cultivating")) Note = "Cultivating.";
            if (s.Gain != null) Third = quiet < 3 ? "NOW" : Long(quiet) + " AGO";
            noteBad = s.Text.StartsWith("Could not");
        }
        bool alarm = on && s != null && s.Alarm;
        if (told != "" && (!on || t < toldUntil)) { Note = told; noteBad = toldBad; }
        // It works without Discord, but nobody should wait for a message that never comes.
        if (!alarm && Big != "PAUSED" && Note.Length < 60 && AlertGoal == "") Note += "\n" + (settings.Link == "" ? "There is no webhook link, so no alert is sent." : "Alerts are switched off, so no alert is sent.");
        if (testNote != "" && page != Discord) { Note = testNote; noteBad = testBad; }
        if (t < keyUntil) { Note = keyNote; noteBad = keyBad; }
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
        if (player.On || Occupied()) return;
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
        if (Occupied()) return;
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
        try { halted = true; macro.Stop(); } catch (Exception) { }
        try { boss.On = false; } catch (Exception) { }
        bossSaid = said = "Something went wrong, so it stopped: " + e.Message; answer = said; Tell("Something went wrong: " + e.Message, true); Put("Error", "Something went wrong: " + e.Message, LogKind.Error);
        Tick();
    }

    internal void Pin() { pin.Soft(); TopMost = settings.OnTop = pin.Lit = !pin.Lit; PinWords(); pin.Invalidate(); Save(); }
    void PinWords() { pin.AccessibleName = "Stay on Top: " + (pin.Lit ? "On" : "Off"); tip.SetToolTip(pin, pin.Lit ? "Stays on top. Click to stop that." : "Stay on top of other windows"); }
    bool Save()
    {
        try { settings.Save(); saveTold = ""; return true; }
        catch (Exception e) { string text = "Could not save your choice: " + e.Message; if (text != saveTold) Put("Error", saveTold = text, LogKind.Error); if (mode == Refine) said = text; else if (mode == Mimic || mode == Fight) Aside(text); else Tell(text, true); return false; }
    }

    // ---- Macros

    bool Busy { get { return macro.Now.Mode != MacroMode.Idle; } }
    /// <summary>Says for a few seconds why something does not happen.</summary>
    void Aside(string text) { aside = text; asideMode = mode; asideUntil = Seconds == null ? 0 : Seconds() + 7; }
    /// <summary>A macro or a fight runs, so alchemy may not. Both would press keys at the same time.</summary>
    bool Occupied()
    {
        MacroMode m = macro.Now.Mode; if (m == MacroMode.Idle && !boss.On) return false;
        Quiet(); Aside(boss.On ? "The boss is on. Stop it first, then start alchemy." : "A macro is " + (m == MacroMode.Playing ? "playing" : "being recorded") + ". Stop it first, then start alchemy."); Tick();
        return true;
    }
    /// <summary>The other way around, and the rest that has to be ready before a macro starts.</summary>
    bool Free(string then)
    {
        Quiet(); Leave1(); aside = "";
        if (player.On) { Aside("Alchemy is running. Stop it first, then " + then + "."); Tick(); return false; }
        if (boss.On) { Aside("The boss is on. Stop it first, then " + then + "."); Tick(); return false; }
        if (player.LookOnly) End();
        return true;
    }
    /// <summary>The macro that Start plays, or null when there is none.</summary>
    MacroInfo Chosen { get { return saved.FirstOrDefault(m => m.Name == settings.Macro) ?? saved.FirstOrDefault(); } }
    void Choose(string name) { unsure = null; if (name != settings.Macro) { settings.Macro = name; Save(); } Tick(); }

    /// <summary>Starts a recording, or ends it.</summary>
    internal void Tape()
    {
        MacroMode m = macro.Now.Mode;
        if (m == MacroMode.Recording) { Halt(); return; }
        if (m == MacroMode.Playing) { Aside("The macro is still playing. Stop it first, then record."); Tick(); return; }
        if (!Free("record")) return;
        if (!Refused(macro.Record())) Begun();
    }
    /// <summary>Plays the chosen macro, or ends that.</summary>
    internal void PlayStop()
    {
        MacroMode m = macro.Now.Mode;
        if (m == MacroMode.Playing) { Halt(); return; }
        if (m == MacroMode.Recording) { Aside("A macro is being recorded. Stop that first, then play."); Tick(); return; }
        if (!Free("play the macro")) return;
        saved = macro.All; MacroInfo i = Chosen;
        if (i == null) { Aside("Record a macro first."); Tick(); return; }
        if (!Refused(macro.Play(i.Name, settings.Rounds, settings.Speed / 100.0))) Begun();
    }
    bool Refused(string why) { if (why == null) return false; Aside(why); Tick(); return true; }
    void Begun() { answer = ""; halted = done = false; Wave.Clear(); waveAt = waveInputs = roundsSeen = 0; Swept = 0; hold.Forget(); Tick(); }
    void Halt() { Quiet(); halted = true; answer = "Stopped."; macro.Stop(); Tick(); }

    /// <summary>Takes in the newest moment of the macros.</summary>
    void Mind(double t, double past)
    {
        MacroStatus was = doing; doing = macro.Now; saved = macro.All; Spare(Enders);
        if (doing.Mode == MacroMode.Recording)
        {
            // A few inputs fill a bar. While it waits for the game the time stands still, and so does the strip.
            int now = doing.Milliseconds / 500, more = doing.Inputs - waveInputs;
            for (int n = Math.Min(100, now - waveAt); n > 0; n--) Wave.Add(Math.Min(1, more / 8.0 / Math.Min(100, now - waveAt)));
            if (now != waveAt) { waveAt = now; waveInputs = doing.Inputs; }
        }
        int finished = doing.Mode == MacroMode.Playing ? doing.Round - 1 : roundsSeen;
        if (was.Mode != MacroMode.Idle && doing.Mode == MacroMode.Idle)
        {
            if (was.Mode == MacroMode.Recording) Taped();
            else if (!halted && doing.StoppedWhy == "") { done = true; finished = was.Rounds; }
        }
        for (int n = Math.Min(100, finished - roundsSeen); n > 0; n--) Wave.Add(1);
        if (finished > roundsSeen) { roundsSeen = finished; roundAt = t; Swept = 0; }
        if (Wave.Count > 100) Wave.RemoveRange(0, Wave.Count - 100);

        double want = doing.Mode == MacroMode.Playing && doing.Length > 0 ? Math.Min(1, (double)doing.Milliseconds / doing.Length) : 0;
        Swept = Still || want < Swept ? want : Swept + (want - Swept) * (1 - Math.Exp(-14 * past));
        if (unsure != null && (t > askedAt + 5 || doing.Mode != MacroMode.Idle)) unsure = null;
        if (naming != null && ActiveControl != title) Named(true);
    }
    /// <summary>A recording has ended. It is chosen at once, so that Start plays it. Without a name nothing was saved.</summary>
    void Taped()
    {
        if (doing.Name != "") { settings.Macro = doing.Name; Save(); }
        // When it stopped by itself, the reason counts more.
        if (halted || doing.StoppedWhy == "") answer = doing.Text;
    }

    /// <summary>Opens the field for a new name, in the row of the chosen macro.</summary>
    void Name1()
    {
        MacroInfo m = Chosen; if (m == null || Busy) return;
        unsure = null; if (settings.Macro != m.Name) settings.Macro = m.Name; shelf.Reveal(); naming = m.Name; title.Text = m.Name;
        RectangleF r = shelf.Name0; title.Bounds = new Rectangle((int)r.X, (int)(r.Y + (r.Height - title.PreferredHeight) / 2), (int)r.Width, title.PreferredHeight);
        title.Visible = true; ActiveControl = title; title.SelectAll(); Tick();
    }
    /// <summary>The user is done with the field. False when the name was refused, and then it stays open.</summary>
    bool Named(bool keep)
    {
        if (naming == null) return true;
        string from = naming, to = title.Text.Trim(); naming = null; string[] names = saved.Select(m => m.Name).ToArray();
        string no = !keep || to == "" || to == from ? null : macro.Rename(from, to);
        if (no != null) Aside(no);
        if (no != null && ActiveControl == title) { naming = from; return false; }
        if (no == null && keep && to != "" && to != from) {
            // The engine may have cleaned the name, so it is looked up.
            saved = macro.All; MacroInfo now = saved.FirstOrDefault(m => !names.Contains(m.Name)); if (now != null && settings.Macro == from) settings.Macro = now.Name;
            Save();
        }
        if (ActiveControl == title) ActiveControl = shelf;
        title.Visible = false;
        return true;
    }
    /// <summary>The first press asks, the second one deletes. A double click is not an answer.</summary>
    void Remove()
    {
        MacroInfo m = Chosen; double t = Seconds(); if (m == null || Busy) return;
        Named(true);
        if (unsure != m.Name) { unsure = m.Name; askedAt = t; aside = ""; Tick(); return; }
        if (t < askedAt + .5) return;
        unsure = null; int at = Array.IndexOf(saved, m);
        if (Refused(macro.Delete(m.Name))) return;
        saved = macro.All; Choose(saved.Length == 0 ? "" : saved[Math.Min(at, saved.Length - 1)].Name);
    }
    /// <summary>Another page or mode: nothing is asked any more, and a new name counts.</summary>
    void Leave1() { unsure = null; if (naming == null) return; if (ActiveControl == title) ActiveControl = start; Named(true); }

    static string Inputs(int n) { return n == 1 ? "1 input" : n + " inputs"; }
    /// <summary>A short time with its tenths, because many macros are short.</summary>
    static string Span(double ms)
    {
        TimeSpan s = TimeSpan.FromMilliseconds(ms);
        return ms < 59950 ? (ms / 1000).ToString("0.0", CultureInfo.InvariantCulture) + " s" : s.TotalHours < 1 ? Clock(s) : (int)s.TotalHours + ":" + s.Minutes.ToString("00") + ":" + s.Seconds.ToString("00");
    }
    string RoundWords { get { return doing.Round + (doing.Rounds > 0 ? " / " + doing.Rounds : ""); } }
    /// <summary>It stopped by itself, and the user has not been told anything else since then.</summary>
    bool Broken { get { return doing.Mode == MacroMode.Idle && doing.StoppedWhy != "" && answer == ""; } }

    /// <summary>What the macros have to say.</summary>
    void DecideMacro(double t)
    {
        MacroStatus s = doing; MacroInfo m = Chosen; bool tape = s.Mode == MacroMode.Recording; string clock = Clock(TimeSpan.FromMilliseconds(s.Milliseconds)); Third = ""; noteBad = false;
        if (s.Mode == MacroMode.Idle)
        {
            if (Broken) { Say("STOPPED", "BY ITSELF", s.StoppedWhy + (s.Missed ? " " + s.Text : "")); noteBad = true; }
            else if (done) Say("DONE", roundsSeen + (roundsSeen == 1 ? " ROUND" : " ROUNDS"), "Start plays it again.");
            else if (m == null) Say("IDLE", "", answer != "" ? answer : "Press Record, then play in Roblox.");
            else Say("IDLE", "", answer != "" ? answer : "Press Start to play " + m.Name + ".");
            noteBad |= answer.StartsWith("Something") || s.Missed && answer == s.Text;
            if (answer == "" && !done && !Broken) TakenNote(2, 3);
        }
        else if (s.Waiting)
        {
            bool first = tape ? s.Inputs == 0 && s.Milliseconds == 0 : s.Round <= 1 && s.Milliseconds == 0; noteBad = true;
            // It can also wait because something covers the place of a click. Then only the engine knows what to say.
            if (s.Text.Contains("covers")) Say("WAITING", "GAME IS COVERED", s.Text);
            else Say("WAITING", "FOR THE GAME", first ? "Now click on Roblox. The " + (tape ? "recording" : "macro") + " starts there." : tape ? "Roblox is not in front. Click on it, and the recording goes on." : "Roblox is not in front. Click on it to go on.");
            if (!first) Third = tape ? "REC " + clock : "ROUND " + RoundWords;
        }
        else if (tape) Say(clock, "REC", "Recording. Stop saves it.");
        else Say(RoundWords, "ROUND", "Playing " + s.Name + ".");
        if (unsure != null) { Note = "Press again to move " + unsure + " to the Recycle Bin."; noteBad = true; }
        SayMore(t);
    }
    /// <summary>What counts more than the rest for some seconds: a key that is chosen, and something that was refused.</summary>
    void SayMore(double t)
    {
        if (waiting >= Hots) { Note = SkillNote(waiting - Hots); noteBad = false; }
        else if (waiting >= 0) { Note = "Press the new key for " + KeyWords[waiting] + ". Esc keeps " + HotKey.Name(keys[waiting]) + "."; noteBad = false; }
        else if (t < keyUntil) { Note = keyNote; noteBad = keyBad; }
        else if (t < asideUntil && aside != "" && asideMode == mode) { Note = aside; noteBad = true; }
    }
    /// <summary>`all`: the keys of this mode.</summary>
    void TakenNote(params int[] all)
    {
        string[] gone = all.Where(n => taken[n]).Select(n => HotKey.Name(keys[n])).ToArray();
        if (gone.Length > 0) Note = string.Join(" and ", gone) + (gone.Length == 1 ? " is" : " are") + " used by another program. Choose another one in the settings, or use the buttons.";
    }
    /// <summary>The length and the inputs of the macro, and how long all rounds take, or what is left of them.</summary>
    string[] MacroFacts()
    {
        MacroInfo m = Chosen; if (doing.Mode == MacroMode.Recording) return new[] { Span(doing.Milliseconds), doing.Inputs.ToString(), "–" };
        if (doing.Mode == MacroMode.Playing) m = saved.FirstOrDefault(i => i.Name == doing.Name) ?? m;
        if (m == null) return new[] { "–", "–", "–" };
        bool plays = doing.Mode == MacroMode.Playing; int all = plays ? doing.Rounds : settings.Rounds; double one = m.Milliseconds * 100.0 / settings.Speed;
        double left = one * all; if (plays && doing.Length > 0) left -= one * (Math.Max(1, doing.Round) - 1 + Math.Min(1, (double)doing.Milliseconds / doing.Length));
        return new[] { Span(m.Milliseconds), m.Inputs.ToString(), all == 0 ? "No end" : Span(Math.Max(0, left)) };
    }

    // ---- The log of alchemy

    void Record() { player.Log = settings.Log ? (Action<LogKind, string>)Hear : null; boss.Log = settings.Log ? (Action<LogKind, string>)HearBoss : null; record.Text = settings.Log ? "On" : "Off"; story.Empty = settings.Log ? "Nothing has happened yet." : "The log is off. Turn it on in the settings."; }
    /// <summary>From the thread of the player or of the fighter, in the middle of a ring, so it only leaves the line there.</summary>
    void Hear(LogKind kind, string text) { Hear(kind, kind.ToString(), text); }
    void HearBoss(LogKind kind, string text) { Hear(kind, kind == LogKind.Info ? "Boss" : kind.ToString(), text); }
    void Hear(LogKind kind, string word, string text) { if (settings.Log) lock (heard) { if (heard.Count == LogView.Most) heard.RemoveAt(0); heard.Add(new Entry { At = Today(), Kind = kind, Word = word, Text = text }); } }
    void Collect() { lock (heard) { foreach (Entry e in heard) Add(e); heard.Clear(); } }
    void Put(string word, string text, LogKind kind = LogKind.Info) { if (!settings.Log) return; Collect(); Add(new Entry { At = Today(), Kind = kind, Word = word, Text = text }); }
    /// <summary>The only way into the log. The text of an error can hold a folder or the link, and Copy takes it out of the app.</summary>
    void Add(Entry e) { e.Text = Webhook.Safe(e.Text, settings.Link); story.Add(e); }

    /// <summary>Writes down what changed since the last tick.</summary>
    void Follow(bool on, bool look, double t)
    {
        Collect();
        string trouble = courier.Trouble; if (trouble == "") trouble = herald.Trouble; if (trouble != discordTold) { discordTold = trouble; if (trouble != "") Put("Error", trouble, LogKind.Error); }
        if (!(on && now.On || look && now.LookOnly)) return;
        if (now.ReaderMissing && !englishTold) { englishTold = true; Put("Error", "Windows cannot read the game's text. English is missing.", LogKind.Error); }
        if (now.Foreign != "" && !englishTold) { englishTold = true; Put("Error", "Windows reads the game in " + now.Foreign + ", so words can be missed. Add English under Settings > Time & language > Language.", LogKind.Error); }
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
        if (more) { pillAt = t; watcher.Brewed(made.Length - pillsSeen); }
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
    void Reach() { courier.Link = CardGoal; herald.Link = BossGoal; Want(); watcher.Link = AlertGoal; watcher.Cards = settings.Link; watcher.Ping = settings.Ping; }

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
        bool alert = mode == Cultivate; string what = mode == Fight ? "boss cards" : "pill cards", to = settings.Link;
        if (to == "") { Tried(page == Discord ? "Paste a webhook link first." : "Paste a webhook link on the Discord page first.", true); return; }
        if (alert && !settings.Alerts) { Tried(page == Discord ? "Turn on Alerts first." : "Turn on Alerts on the Discord page first.", true); return; }
        testing = true; Tried("Sending a test...", false);
        ThreadPool.QueueUserWorkItem(_ =>
        {
            string wrong;
            try { if (alert) wrong = watcher.Test(); else { Answer a = sender("POST", to + "?wait=true", Webhook.Named(Webhook.Test(what))); wrong = a.Good ? "" : Webhook.Words(a.Code); } }
            catch (Exception) { wrong = "The test could not be sent."; }
            try { BeginInvoke((Action)(() => { testing = false; if (!alert && wrong != "") Put("Error", wrong, LogKind.Error); if (to == settings.Link) Tried(wrong == "" ? "Test sent. Look in Discord." : wrong, wrong != ""); })); }
            catch (InvalidOperationException) { /* The window is closing. */ }
        });
    }
    void Tried(string note, bool bad) { testNote = note; testBad = bad; testUntil = Seconds() + 20; Tick(); }

    /// <summary>One sentence about Discord, or "" while there is nothing to say. Never the link.</summary>
    internal string DiscordNote(out bool bad)
    {
        string trouble = mode == Fight ? settings.BossCards ? herald.Trouble : "" : settings.Cards ? courier.Trouble : ""; bad = true;
        if (testBad && testNote != "") return testNote;
        if (link.Text.Trim() != "" && settings.Link == "") return "This is not a Discord webhook link, so nothing is sent.";
        if (mode != Fight && ping.Text.Trim() != "" && settings.Ping == "") return "A Discord ID has only numbers, 17 to 20 of them. Nobody is pinged.";
        if (trouble != "") return trouble;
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
        if (waiting >= Hots) { PressSkill(k); return; }
        int[] runs = spareFor; Spare(new int[0]);         // one of these may be the new key
        int n = waiting, id = ++lastId, other = Enumerable.Range(0, Hots).Where(i => i != n && keys[i] == k && Settings.Part(i) == Settings.Part(n)).DefaultIfEmpty(-1).First(), share = Enumerable.Range(0, Hots).Where(i => i != n && keys[i] == k && !taken[i]).DefaultIfEmpty(-1).First(); string stays = " " + HotKey.Name(keys[n]) + " stays.";
        waiting = -1; keyBad = false;
        string no = HotKey.Refuse(k) ?? (other >= 0 ? HotKey.Name(k) + " is already the key for " + KeyWords[other] + "." : null);
        if (code == Keys.Escape || k == keys[n] && !taken[n]) keyNote = stays.Trim();
        else if (no != null) { keyNote = no + stays; keyBad = true; }
        else if (share < 0 && !TakeKey(id, k)) { keyNote = HotKey.Name(k) + " is used by another program." + stays; keyBad = true; Put("Error", keyNote, LogKind.Error); }
        else
        {
            // The new key is safe, so the old one can go.
            if (!taken[n] && ids.Count(i => i == ids[n]) == 1) DropKey(ids[n]);
            keys[n] = k; for (int i = 0; i < Hots; i++) if (keys[i] == k) { ids[i] = share < 0 ? id : ids[share]; taken[i] = false; }
            fresh = n; macro.Own = keys.ToArray();
            keyNote = HotKey.Name(k) + (keys.Count(q => q == k) == 1 ? " is now the key for " + KeyWords[n] + "." : " is now a key for " + KeyWords[n] + " too. It works for the part that is open.");
            if (!Save()) { said = ""; keyBad = true; keyNote += " It could not be saved, so it is gone after closing."; }
        }
        Spare(runs);
        keyUntil = Seconds() + 6;
        ShowKeys(); Tick();
    }

    /// <summary>Windows gives a hotkey only when exactly its Ctrl, Alt and Shift are down. A macro can hold one of them itself, and in a fight the user does, and then nobody could stop it.
    /// So while one runs, its keys work with all the others too. Alchemy presses only Space and does not need this. `now`: these keys, the one that ends it first.</summary>
    void Spare(int[] now)
    {
        if (now.SequenceEqual(spareFor)) return;
        foreach (int id in spare.Keys) DropKey(id);
        spare.Clear(); spareFor = now;
        // The key that stops it comes first, if both are the same but for these three.
        foreach (int n in now) for (int with = 0; with < 8 && !taken[n]; with++)
        {
            Keys k = keys[n] & Keys.KeyCode | ((with & 1) != 0 ? Keys.Shift : 0) | ((with & 2) != 0 ? Keys.Control : 0) | ((with & 4) != 0 ? Keys.Alt : 0);
            if (keys.Contains(k) || spare.ContainsValue(k) || HotKey.Refuse(k) != null) continue;
            if (TakeKey(++lastId, k)) spare[lastId] = k;
        }
    }
    /// <summary>The keys that end what runs now.</summary>
    int[] Enders { get { MacroMode m = doing.Mode; return m == MacroMode.Recording ? new[] { 2, 3 } : m == MacroMode.Playing ? new[] { 3, 2 } : boss.On ? new[] { 4 } : new int[0]; } }
    void ShowKeys() { for (int n = 0; n < Hots; n++) chips[n].Set(KeyWords[n], HotKey.Name(keys[n]), waiting == n, taken[n]); for (int n = 0; n < skills.Length; n++) skills[n].Set("Skill " + (n + 1), SkillKey.Name(settings.Skills[n]), waiting == Hots + n, false); }

    // ---- What happens now

    internal void Tick()
    {
        if (gone) return;
        double t = Seconds(), past = Math.Max(0, Math.Min(1, t - last)); last = t; turn += Still ? 0 : past;
        now = player.Now;
        if (fresh >= 0 && !Down(keys[fresh])) fresh = -1;
        bool on = player.On, look = !on && player.LookOnly, watch = watcher.On;
        if (look)
        {
            if (now.LookOnly) { sawGame |= now.GameInFront; sawBrew |= now.Step != Step.None; }
            if (t >= lookEnd)
            {
                player.LookOnly = look = false;
                said = sawBrew ? "Check done: it sees the brew. You can press Start." : sawGame ? "Check done: it sees the game, but saw no brew." : "Check done: the game was not in front, so it saw nothing.";
                Put("Check", sawBrew ? "It sees the brew." : sawGame ? "It sees the game, but saw no brew." : "The game was not in front, so it saw nothing.");
            }
        }
        // It stopped by itself, so its reason counts, and not an older sentence.
        if (wasOn && !on) said = "";
        wasOn = on;
        if (testNote != "" && !testing && t > testUntil) { testNote = ""; testBad = false; }
        if (!Setup && page == Discord && field == Linked) ShowPage();
        if (copy.Text != "Copy" && t > copiedAt + 2) copy.Text = "Copy";
        Count(t);
        Follow(on, look, t);
        Report(on, t);
        Learn(t);
        Mind(t, past); MindBoss(t, past);
        wasInFront |= (on || look) && now.GameInFront;
        Decide(on, look, t);
        if (mode == Cultivate) DecideWatch(watch, t); else if (mode == Mimic) DecideMacro(t); else if (mode == Fight) DecideBoss(t);
        if (Setup) DecideSetup(t);
        if (Mini) DecideLine(t);

        bool stuck = face == Face.Stopped || face == Face.NoEnglish, alarm = watch && state != null && state.Alarm;
        bool runs = doing.Mode != MacroMode.Idle, live = mode == Refine ? on || look || t - gradeAt < 1.2 : mode == Mimic ? runs || t - roundAt < 1 : mode == Fight ? boss.On || t - struckAt < 1.1 : watch;
        Spin(past, live && !(mode == Refine && stuck));
        Show(t, live, emblem.Tick(past, Ink.Look.Name, alarm || stuck || Broken || Downed ? IconMood.Look : watch || on || look || runs || boss.On ? IconMood.Runs : IconMood.Rest, Still),
            new[] { alarm ? Light.Look : watch ? Light.On : Light.Off, stuck ? Light.Look : on || look ? Light.On : Light.Off, Broken ? Light.Look : runs ? Light.On : Light.Off, Downed ? Light.Look : boss.On ? Light.On : Light.Off });
    }

    /// <summary>Brings the news to the window, the buttons and the taskbar. Only what changed is drawn, and nothing while nobody can see it.</summary>
    void Show(double t, bool live, bool sign, Light[] lights)
    {
        bool hidden = WindowState == FormWindowState.Minimized, active = Active;
        if (sign)
        {
            // On the taskbar too, also for a hidden window: 1 is the large icon, 0 the small one.
            SendMessage(Handle, 0x80, (IntPtr)1, emblem.ToIcon(SystemInformation.IconSize.Width));
            SendMessage(Handle, 0x80, IntPtr.Zero, emblem.ToIcon(SystemInformation.SmallIconSize.Width));
        }
        bool top = !hidden && (active || (Mini ? Seen(12, 44) : Seen(100, (int)Math.Max(340, Ink.Look.Stage.Bottom - 42)))), low = top || !hidden && !Mini && Seen(16, High - 16);

        bool on = mode == Refine ? player.On : mode == Mimic ? doing.Mode == MacroMode.Playing : mode == Fight ? boss.On : watcher.On, tape = doing.Mode == MacroMode.Recording, idle = doing.Mode == MacroMode.Idle, strong = mode != Mimic || on || idle && saved.Length > 0; string words = on ? "Stop" : "Start";
        // What is trained colors the moon. With the sky the light changes everywhere, so all of it fades over.
        bool cold = state != null ? state.Kind == null ? Ink.Cold : state.Kind == "Qi" : Ink.Cold; string other = null; if (cold != Ink.Cold || (other = Sky) != sky) Blend(() => { Ink.Cold = cold; sky = Sky; Dress(); Invalidate(true); });
        Color accent = Ink.Own(mode);
        if (start.Text != words) start.Text = words;
        start.Sign = !Mini ? Sign.None : on ? Sign.Stop : Sign.Play; rec.Sign = !Mini ? Sign.None : tape ? Sign.Stop : Sign.Dot;
        start.Key = mode == Refine ? KeyOf(0) : mode == Mimic ? KeyOf(3) : mode == Fight ? KeyOf(4) : ""; check.Key = KeyOf(1); rec.Key = KeyOf(2);
        foreach (GlowButton b in new[] { start, check, rec }) { string name = (b == rec && tape ? "Stop Recording" : b.Text) + (b.Key == "" ? "" : ", " + b.Key); if (b.AccessibleName != name) b.AccessibleName = name; }
        foreach (GlowButton b in new[] { start, rec }) Say1(b, Mini ? b.AccessibleName : b.AccessibleDescription);
        Say1(this, Mini ? Note : "");
        start.Glow = on ? Ink.Bad : accent; start.Fill = on || mode != Cultivate && (mode == Mimic || mode == Fight || face != Face.Idle) ? mode == Cultivate && state != null && state.Alarm ? Color.FromArgb(184, 44, 34) : Ink.Deep(mode) : Ink.Look.Rest; rec.Fill = tape ? Ink.Look.Tape : Ink.Deep(2); pause.Fill = Ink.Deep(0); check.Fill = Ink.Deep(1);
        if (start.Strong != strong) { start.Soft(); start.Strong = strong; start.Invalidate(); }
        bool can = mode != Mimic || !tape; if (start.Enabled != can) start.Enabled = can;
        ShowMacro(tape, idle);
        can = foe.Kills + foe.Checks > 0; if (reset.Enabled != can) reset.Enabled = can;
        if (check.Enabled == player.On) check.Enabled = !player.On;
        if (check.Strong != player.LookOnly) { check.Strong = player.LookOnly; check.Invalidate(); }
        DateTime? until = watcher.PausedUntil; words = until == null ? "Pause" : "Resume " + Clock(until.Value - Today());
        if (pause.Text != words) { pause.Text = words; pause.AccessibleName = until == null ? "Pause" : "Resume"; } if (pause.Strong != (until != null)) { pause.Soft(); pause.Strong = until != null; pause.Invalidate(); }
        if (pause.Enabled != watcher.On) pause.Enabled = watcher.On;
        if (mode == Cultivate) { TimeSpan? pill = watcher.On ? watcher.Pill : null; lamps.Set(watcher.On ? watcher.Boosts : new bool?[4], pill == null ? "" : (int)pill.Value.TotalHours + ":" + pill.Value.Minutes.ToString("00")); }
        if (mode == Cultivate && page == Sums && !Setup && !Mini) week.Set(watcher.Days);
        if (seconds.Enabled == watcher.On) seconds.Enabled = !watcher.On;
        foreach (TabButton b in tabs) b.Glow = accent;
        trial.Glow = change.Glow = pin.Glow = gear.Glow = back.Glow = hints.Glow = shape.Glow = accent;
        if (copy.Enabled != story.Lines.Count > 0) copy.Enabled = story.Lines.Count > 0;
        alerts.Glow = cards.Glow = stats.Glow = herbs.Glow = claim.Glow = daily.Glow = pause.Glow = feed.Glow = afk.Glow = seconds.Glow = accent;
        foreach (Option o in wishes.Concat(needs)) { o.Glow = accent; o.Quiet = !feed.Checked; }
        bool bad; string discord = DiscordNote(out bad);
        for (int n = 0; n < tabs.Length; n++) tabs[n].Set(page == n, n == Pills ? Made.Length : n == Shelf ? saved.Length : 0, n == Discord && bad);
        // A number makes a name wider.
        string count = Made.Length + " " + saved.Length; if (count != counted0) { counted0 = count; if (!Mini) PlaceMode(); }
        if (AccessibleDescription != Note) AccessibleDescription = Note;

        if (low)
        {
            bool bright = Still || t % 1 < .5;
            for (int n = 0; n < modes.Length; n++) modes[n].Set(mode == n, lights[n], lights[n] != Light.Look || bright, lights[n] == Light.Look ? "needs a look" : lights[n] == Light.On ? "running" : "off");
            Countdown();
            if (Setup) New(1, "settings" + Note + noteBad, SayArea);
        }
        if (low && !Setup && !Mini)
        {
            string[] facts = Facts();
            New(1, Note + noteBad, NoteArea);
            for (int n = 0; n < 3; n++) New(3 + n, mode + facts[n] + (n == 2 && on), FactArea(n));
            New(6, mode + " " + page + field + accent + discord + bad + Made.Length + (page == Replay ? rounds.Said + speed.Said + idle : page == Watching ? seconds.Said + on : page == Arena ? "" + settings.Tickets : ""), PageArea);
            if (page == Logbook && story.Old) story.Invalidate();
        }
        // What stopped by itself waits for the user, maybe for hours, so nothing moves then. The clock of Windows ticks in steps of 16, and 30 fits into two of them.
        int pace = Still || Setup || mode != Cultivate && scene.Act == Act.Stop && See().Act == Act.Stop ? 0 : Ink.Look.Pace(See()); if (pace > 0 && pace < 34) pace = 30; if (!Still && !Setup && pace == 0 && mode == Cultivate && Math.Abs(level - aim) > .004) pace = 33; bool moves = top && pace > 0;
        if (Mini) { moves = ShowBar(top, pace > 0 && pace < 90, lights); pace = 66; }
        else if (top && !Setup && (New(0, mode + Big + "|" + Small + "|" + Third + (Still || pace == 0 ? Now0() : ""), RingArea) || moves)) { Invalidate(RingArea); }
        if (top && !Setup && !Mini) New(2, mode + Big + "|" + Small + "|" + Third + BigColor.ToArgb(), WordArea);

        // As often as the theme needs it while something moves, and few looks while nobody sees it.
        int next = moves ? pace : 250;
        // Without animations one look a second is enough. Only a brew changes faster, and a new key waits until it is let go.
        if (Still && !(mode == Refine && live) && fresh < 0) next = 1000;
        if (clock.Interval != next) clock.Interval = next;
    }
    string counted0 = "0 0";
    /// <summary>The hotkey for a button, or "" while another program has it.</summary>
    string KeyOf(int n) { return taken[n] ? "" : HotKey.Name(keys[n]); }
    /// <summary>The controls of the macros. While one runs, nothing of it can be changed.</summary>
    void ShowMacro(bool tape, bool idle)
    {
        if (mode != Mimic) return;
        string words = tape ? "Stop" : "Record", ask = unsure != null ? "Sure?" : "Delete"; bool strong = tape || idle && saved.Length == 0, can = idle && saved.Length > 0;
        if (rec.Text != words) rec.Text = words;
        if (rec.Strong != strong) { rec.Soft(); rec.Strong = strong; rec.Invalidate(); }
        rec.Glow = tape ? Ink.Bad : Ink.Violet; if (rec.Enabled != (tape || idle)) rec.Enabled = tape || idle;
        MacroInfo m = doing.Mode == MacroMode.Playing ? saved.FirstOrDefault(i => i.Name == doing.Name) ?? Chosen : Chosen;
        picker.Set(m == null ? "No macros yet" : m.Name, m == null ? "" : Span(m.Milliseconds) + ", " + Inputs(m.Inputs), saved.Length > 1);
        shelf.EmptyMore = "Press Record, then play in Roblox."; shelf.Set(saved, m == null ? "" : m.Name);
        foreach (Control c in new Control[] { picker, rounds, speed, shelf }) if (c.Enabled != idle) c.Enabled = idle;
        foreach (Control c in new Control[] { rename, remove }) if (c.Enabled != can) c.Enabled = can;
        remove.Glow = unsure != null ? Ink.Bad : Ink.Violet; if (remove.Text != ask) { remove.Text = ask; remove.AccessibleName = unsure != null ? "Press again to delete " + unsure : "Delete the Macro"; }
    }

    /// <summary>What each part of the window showed when it was drawn last.</summary>
    readonly string[] drawn = new string[7];
    bool New(int part, string what, Rectangle where) { if (drawn[part] == what) return false; drawn[part] = what; Invalidate(where); return true; }

    void Countdown()
    {
        DateTime? next = watcher.NextClick; TimeSpan left = next == null ? TimeSpan.Zero : next.Value - Today();
        afk.Words = next == null || !afk.Checked ? "" : state != null && state.ClickFails ? "CANNOT CLICK" : left.Ticks > 0 ? "NEXT " + Clock(left) : "WAITING " + Clock(left + AntiAfk.Patience);
        feed.Words = feed.Checked && watcher.On ? watcher.PillWords ?? "" : "";
        herbs.Words = !herbs.Checked ? "" : settings.Link == "" ? "NO LINK" : watcher.On ? watcher.HerbWords ?? "" : "";
        daily.Words = daily.Checked && settings.Link == "" ? "NO LINK" : "";
        claim.Words = claim.Checked && watcher.On ? watcher.ClaimWords ?? "" : "";
        next = watcher.NextReport; left = next == null ? TimeSpan.Zero : next.Value - Today();
        stats.Words = !stats.Checked ? "" : settings.Link == "" ? "NO LINK" : next == null ? "" : left.Ticks > 0 ? "NEXT " + Clock(left) : "WAITING";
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
            case Face.Idle: Say("IDLE", "", said != "" ? said : "Open a brew in the game, then press Start."); break;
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
        if (!live && said == "" && face == Face.Idle) TakenNote(0, 1);
        noteBad = face == Face.Stopped || face == Face.NoEnglish || face == Face.Waiting || said.StartsWith("Could not") || said.StartsWith("Something");
        SayMore(t);
    }
    void Say(string big, string small, string note) { Big = big; Small = small; Note = note; }
    bool InJade { get { return now.Ball >= now.ZoneTop && now.Ball <= now.ZoneBottom; } }
    static string Share(int part, int rest) { return part + rest == 0 ? "–" : 100 * part / (part + rest) + "%"; }
    internal string[] Facts() { return mode == Cultivate ? WatchFacts() : mode == Mimic ? MacroFacts() : mode == Fight ? BossFacts() : new[] { now.Brews.ToString(), Share(now.Perfect, now.Good + now.Miss), Share(now.FireIn, now.FireOut) }; }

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
        Edge();
        macro.Own = keys.ToArray();
        for (int n = 0; n < Hots; n++)
        {
            int first = Array.IndexOf(keys, keys[n]); if (first < n) { ids[n] = ids[first]; taken[n] = taken[first]; continue; }
            if (taken[n] = !TakeKey(ids[n] = ++lastId, keys[n])) Put("Error", HotKey.Name(keys[n]) + " is used by another program.", LogKind.Error);
        }
        ShowKeys();
    }
    /// <summary>On Windows 11 the thin line follows the round corners, but only when Windows draws it. The large window keeps the usual one.</summary>
    void Edge() { if (IsHandleCreated) try { int color = Mini ? ColorTranslator.ToWin32(Ink.Line) : -1; DwmSetWindowAttribute(Handle, 34, ref color, 4); } catch (Exception) { } }
    protected override void OnHandleDestroyed(EventArgs e) { Spare(new int[0]); foreach (int id in ids.Where((i, n) => !taken[n]).Distinct().ToArray()) DropKey(id); base.OnHandleDestroyed(e); }
    /// <summary>What this key does now. A key that belongs to more than one part ends what runs, or else it works for the part that is open. -1: nothing.</summary>
    int Whose(int n)
    {
        int[] all = Enumerable.Range(0, Hots).Where(i => keys[i] == keys[n]).ToArray(); if (all.Length < 2) return n;
        int runs = macro.Now.Mode != MacroMode.Idle ? 1 : player.On ? 0 : boss.On ? 2 : -1;
        foreach (int part in new[] { runs, mode - 1 }) foreach (int i in all) if (Settings.Part(i) == part) return part != 1 || part != runs ? i : macro.Now.Mode == MacroMode.Recording ? 2 : 3;
        keyNote = HotKey.Name(keys[n]) + " works for " + string.Join(" and ", all.Select(i => new[] { "Alchemy", "Macro", "Boss" }[Settings.Part(i)])) + ". Open one of them first."; keyBad = false; keyUntil = Seconds() + 6; Tick(); return -1;
    }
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
            int n = Array.IndexOf(ids, (int)m.WParam); Keys more;
            if (n < 0 && spare.TryGetValue((int)m.WParam, out more))
            {
                if (waiting >= 0) { Press(more); return; }
                foreach (int i in spareFor) if (n < 0 && (keys[i] & Keys.KeyCode) == (more & Keys.KeyCode)) n = i;
            }
            // While a chip waits, a hotkey is only a key. And the press that chose a key does not count as its first use.
            if (n < 0 || waiting < 0 && fresh >= 0 && keys[fresh] == keys[n]) return;
            if (waiting >= 0) { Press(keys[n]); return; }
            n = Whose(n); if (n < 0) return;
            Go(n < 2 ? Refine : n < 4 ? Mimic : Fight);                  // each key shows what it belongs to
            if (n == 0) StartStop(); else if (n == 1) Check(); else if (n == 2) Tape(); else if (n == 3) PlayStop(); else BossStop();
            return;
        }
        if (m.Msg == 0x2E0)
        {
            // Moved to a screen with another scale. Windows says where the window should be.
            int x = Marshal.ReadInt32(m.LParam), y = Marshal.ReadInt32(m.LParam, 4);
            full = ((int)m.WParam & 0xFFFF) / 96f; given = false; k = Suit(); Ink.Drop();
            Location = new Point(x, y); Lay(); return;
        }
        base.WndProc(ref m);
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (waiting >= 0) Ask(-1);
        if (ActiveControl == link) Shut();
        Named(true); unsure = null;
        if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); }
        base.OnMouseDown(e);
    }
    /// <summary>The wheel turns the log or the list of the macros, wherever the mouse is on its page.</summary>
    protected override void OnMouseWheel(MouseEventArgs e) { if (Tips) { guide.Wheel(e.Delta); return; } if (Setup || Mini) { base.OnMouseWheel(e); return; } if (page == Logbook) story.Wheel(e.Delta); if (page == Shelf) { Leave1(); shelf.Wheel(e.Delta); } base.OnMouseWheel(e); }
    protected override void OnFormClosed(FormClosedEventArgs e) { Leave0(); base.OnFormClosed(e); }
    protected override void Dispose(bool all)
    {
        if (all) Leave0();
        base.Dispose(all);
        if (all) { emblem.Free(); canvas.Dispose(); small.Dispose(); face0.Dispose(); Clean(); }
    }
    /// <summary>However the window ends, the watcher, the macros and the player end too, and only once.</summary>
    void Leave0()
    {
        if (gone) return;
        gone = true; Clear(); clock.Dispose(); tip.Dispose(); about.Dispose();
        if (listening != null) listening.Unregister(null);
        watcher.Dispose();                               // first, so that the end of alchemy tells it nothing
        // A recording is saved, and a macro lets go of its keys. Whatever happens there, the player ends too.
        try { macro.Stop(); macro.Dispose(); } catch (Exception) { }
        // A fighter that ends may still have a card.
        try { boss.On = false; MindBoss(Seconds(), 0); boss.Dispose(); } catch (Exception) { }
        player.Dispose();
        now = player.Now;                                // with the pill that it was still reading
        if (!run) Report(false, Seconds());
        // The last card may take a moment. Nobody has to look at a window that does not answer.
        EndRun(now.StoppedWhy);
        if ((courier.Busy || herald.Busy) && IsHandleCreated) Hide();
        courier.Finish(3000); herald.Finish(3000);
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
