using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

/// <summary>The part for a boss: what its buttons do and what it says. The fighter itself is behind IBoss.</summary>
public partial class App
{
    readonly IBoss boss;
    readonly OpenFight arena = new OpenFight();
    /// <summary>The newest moment of the fighter.</summary>
    BossStatus foe = new BossStatus();
    /// <summary>What the window itself has to say while it is off.</summary>
    string bossSaid = "";
    /// <summary>When a skill check was played or the boss was defeated last.</summary>
    double struckAt = -99;
    int strikes;
    /// <summary>The tickets that were burnt before this boss. The next one counts already while it is called, and still while the boss is on its way.</summary>
    int before0;
    /// <summary>How much life the boss has. It follows softly, and stays while the game hides the bar. -1: nobody knows.</summary>
    double blood = -1;

    internal double Blood { get { return blood; } }
    /// <summary>It runs, and its end is not in the log yet.</summary>
    bool fought;

    /// <summary>The page Fight, and the four keys of the page Skills.</summary>
    internal readonly Toggle locks = new Toggle { Text = "Lock On", AccessibleName = "Lock On: keeps the camera on the boss" }, burns = new Toggle { Text = "Use Tickets", AccessibleName = "Use Tickets: burns Boss Summon Tickets to call the boss" };
    internal readonly Slider most = new Slider(1, Settings.AllTickets, 1, "") { AccessibleName = "Tickets at Most: how many are burnt after each start", Words = n => n == 1 ? "1 Ticket" : n == Settings.AllTickets ? "All Tickets" : n + " Tickets", Beside = 93 };
    /// <summary>The difficulty that is chosen at the gate. The first choice leaves it as it is in the game.</summary>
    internal readonly Picker grades = new Picker { What = "Difficulty" };
    static readonly string[] Grades0 = new[] { "" }.Concat(BossWishes.Difficulties).ToArray();
    void ShowGrade() { grades.Set(settings.Difficulty == "" ? "As in the Game" : settings.Difficulty, "", true); }
    internal readonly KeyChip[] skills = { new KeyChip(), new KeyChip(), new KeyChip(), new KeyChip() };
    /// <summary>The page Discord: the cards about the bosses, and after how many of them one goes out.</summary>
    internal readonly Toggle trophies = new Toggle { Text = "Boss Cards", AccessibleName = "Boss Cards to Discord, with the bosses, the tickets and the pity" };
    internal readonly Slider every = new Slider(1, Settings.MostEvery, 1, "") { AccessibleName = "Card Every: bosses between two cards", Words = n => n == 1 ? "1 Boss" : n + " Bosses", Beside = 93 };
    /// <summary>It brings the cards. The one of alchemy belongs to its pills.</summary>
    internal readonly Courier herald;
    string BossGoal { get { return settings.BossCards ? settings.Link : ""; } }
    /// <summary>What goes on the card, how many cards were due, and how long all fights took that ended with a kill.</summary>
    BossRun trip = new BossRun(); int reported, slain, played, timed; TimeSpan fights0;
    /// <summary>Beside Start.</summary>
    internal readonly GlowButton reset = new GlowButton { Text = "Reset", AccessibleName = "Reset the Counts" };
    /// <summary>So many hotkeys there are. In `waiting` the skills come after them.</summary>
    const int Hots = 5;

    void ExplainBoss()
    {
        Explain(grades, "Difficulty", "Chosen at the gate of the arena, before the app goes in. The game keeps it, also for tickets.\nInside of the arena it cannot be changed.");
        Explain(locks, locks.Text, "Keeps the camera on the boss: it clicks the middle mouse button whenever the boss is not locked.\nTurn it off if you want to turn the camera yourself.");
        Explain(burns, burns.Text, "Burns a Boss Summon Ticket when there is no boss, so that the next fight begins by itself.\nIt uses up your real tickets, but never more than you allow below.\nWithout it, the app waits until a boss is there.");
        Explain(most, "Tickets at Most", "After each Start it burns no more tickets than this.\nAll the way to the right it goes on until no ticket is left.");
        for (int n = 0; n < skills.Length; n++) Explain(skills[n], "Skill " + (n + 1), "This key is pressed again and again while you fight. Choose the one that your skill has in the game.\nTo change it, click it, then press a letter or a number. Backspace leaves the place empty.");
        Explain(trophies, trophies.Text, "A card about the bosses you defeated: how many, the tickets, the time, and your pity.\nFor the pity the app opens the Bestiary in the game after the last of these fights and closes it again.\nOne more card goes out at the end.");
        Explain(every, "Card Every", "After so many defeated bosses the next card goes out.");
        Hint(reset, "Sets the kills and the skill checks back to zero.");
    }
    void HearBoss0()
    {
        reset.Click += (s, e) => { boss.ClearCounts(); Tick(); };
        ShowGrade(); grades.Click += (s, e) => grades.Go(1);
        grades.Moved += way => { int n = Array.IndexOf(Grades0, settings.Difficulty); settings.Difficulty = Grades0[(n + way + Grades0.Length) % Grades0.Length]; ShowGrade(); Want(); Save(); Tick(); };
        locks.CheckedChanged += (s, e) => { settings.LockOn = locks.Checked; Want(); Save(); Tick(); };
        // The number comes and goes with its switch.
        burns.CheckedChanged += (s, e) => { settings.Tickets = burns.Checked; Want(); Save(); if (page == Arena && !Setup && !Mini) Blend(() => { ShowPage(); Tick(); }); else Tick(); };
        most.Moved += () => { settings.Most = most.Number; Want(); Tick(); }; most.Chosen += () => Save();
        trophies.CheckedChanged += (s, e) => { settings.BossCards = trophies.Checked; Reach(); testNote = ""; Save(); if (page == Discord && !Setup && !Mini) Blend(() => { ShowPage(); Tick(); }); else Tick(); };
        every.Moved += () => { settings.CardEvery = every.Number; Want(); Tick(); }; every.Chosen += () => Save();
        for (int i = 0; i < skills.Length; i++)
        {
            int n = i, at = Hots + i; skills[n].Pressed = Press;
            skills[n].Click += (s, e) => Ask(waiting == at ? -1 : at); skills[n].LostFocus += (s, e) => { if (waiting == at) Ask(-1); };
        }
    }
    /// <summary>The fighter gets a new object each time, because it reads it from its own thread.</summary>
    void Want() { boss.Wishes = new BossWishes { Skills = settings.Skills.ToArray(), Difficulty = settings.Difficulty, LockOn = settings.LockOn, Tickets = settings.Tickets, Most = settings.Limit, Cards = BossGoal != "", CardEvery = settings.CardEvery }; }

    void LayBoss()
    {
        grades.Bounds = Area(228, 527 + D, 190, 36); locks.Bounds = Area(22, 565 + D, 396, 34); burns.Bounds = Area(22, 601 + D, 396, 34); most.Bounds = Area(228, 636 + D, 190, 36); trophies.Bounds = Area(22, 577 + D, 396, 34); every.Bounds = Area(228, 615 + D, 190, 36);
        for (int n = 0; n < skills.Length; n++) skills[n].Bounds = Area(n % 2 == 0 ? 22 : 228, 554 + 70 * (n / 2) + D, 190, 36);
    }
    void BossPage(Graphics g)
    {
        if (page == Arena) using (Font f = Ink.Font(14)) { Ink.Spaced(g, "Difficulty", f, Ink.Text, 22, Ink.Middle(f, 545 + D), 0, 0); if (settings.Tickets) Ink.Spaced(g, "Tickets at Most", f, Ink.Text, 22, Ink.Middle(f, 654 + D), 0, 0); }
        if (page == Skills) for (int n = 0; n < skills.Length; n++) using (Font f = Ink.Font(14)) Ink.Spaced(g, "Skill " + (n + 1), f, Ink.Text, n % 2 == 0 ? 22 : 228, Ink.Middle(f, 543 + 70 * (n / 2) + D), 0, 0);
    }

    // ---- The keys of the skills

    string SkillNote(int n) { Keys k = settings.Skills[n]; return "Press the new key for Skill " + (n + 1) + ". " + (k == Keys.None ? "Esc leaves it empty." : "Backspace empties it, Esc keeps " + SkillKey.Name(k) + "."); }
    /// <summary>A key came while a skill waits. It becomes the skill, or the old one stays and the note says why.</summary>
    void PressSkill(Keys k)
    {
        int n = waiting - Hots, hot = Array.IndexOf(keys, k), other = k == Keys.None ? -1 : Array.IndexOf(settings.Skills, k); Keys old = settings.Skills[n]; bool clear = k == Keys.Back || k == Keys.Delete;
        waiting = -1; keyBad = false; string stays = old == Keys.None ? "It stays empty." : SkillKey.Name(old) + " stays.";
        string no = clear ? null : hot >= 0 ? HotKey.Name(k) + " is already the key for " + KeyWords[hot] + "." : SkillKey.Refuse(k) ?? (other >= 0 && other != n ? SkillKey.Name(k) + " is already the key for Skill " + (other + 1) + "." : null);
        if (k == Keys.Escape || k == old) keyNote = stays;
        else if (no != null) { keyNote = no + " " + stays; keyBad = true; }
        else
        {
            settings.Skills[n] = clear ? Keys.None : k; Want(); keyNote = clear ? "Skill " + (n + 1) + " is empty now." : SkillKey.Name(k) + " is now the key for Skill " + (n + 1) + ".";
            if (!Save()) { aside = ""; keyBad = true; keyNote += " It could not be saved, so it is gone after closing."; }
        }
        keyUntil = Seconds() + 6; ShowKeys(); Tick();
    }

    // ---- Start and Stop

    /// <summary>It stopped by itself, and the user has not been told anything else since then.</summary>
    bool Downed { get { return !boss.On && foe.StoppedWhy != "" && bossSaid == "" && !Ready; } }
    /// <summary>It stopped because all tickets that it may use are gone. That is no trouble.</summary>
    bool Ready { get { return !boss.On && foe.Finished && bossSaid == ""; } }

    void BossStop() { if (boss.On) EndBoss("Stopped."); else BeginBoss(); }
    void EndBoss(string why) { Quiet(); boss.On = fought = false; bossSaid = why; Put("Boss", why); Tick(); }
    internal void BeginBoss()
    {
        const string Then = "Stop it first, then start the boss.";
        if (boss.On) return;
        Quiet(); aside = ""; MacroMode m = macro.Now.Mode;
        if (m != MacroMode.Idle) { Aside("A macro is " + (m == MacroMode.Playing ? "playing" : "being recorded") + ". " + Then); Tick(); return; }
        if (player.On) { Aside("Alchemy is running. " + Then); Tick(); return; }
        if (player.LookOnly) End();
        bossSaid = ""; before0 = 0; blood = -1; struckAt = -99; arena.Forget(); boss.On = true; foe = boss.Now; trip = new BossRun(); fights0 = TimeSpan.Zero; timed = 0; reported = foe.Reports; slain = foe.Kills; played = foe.Checks; strikes = foe.Kills + foe.Checks; fought = true; Put("Boss", "Started."); Rectangle ground = Field0(); goal0 = Room(Bounds, ground, ground.IsEmpty ? Bounds : Screen.FromRectangle(ground).WorkingArea); Tick();
    }
    /// <summary>Where the window slides to, so that it does not lie on the fight. Null: nowhere.</summary>
    Point? goal0;
    /// <summary>The window of the game on the screen, or empty while there is none.</summary>
    internal virtual Rectangle Field0()
    {
        IntPtr h = Cultivation.GameWindow.Find("RobloxPlayerBeta"); Edges r; if (h == IntPtr.Zero || IsIconic(h) || !GetWindowRect(h, out r)) return Rectangle.Empty;
        return Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
    }
    struct Edges { public int Left, Top, Right, Bottom; }
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Edges r);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    /// <summary>Where this window belongs during a fight: not on the middle of the game, where the camera turns and the checks are, and not on Skip at the lower right. Beside the game when there is room, or else at the left edge.</summary>
    internal static Point Room(Rectangle window, Rectangle game, Rectangle screen)
    {
        Rectangle middle = new Rectangle(game.X + game.Width * 3 / 10, game.Y, game.Width * 4 / 10, game.Height), skip = new Rectangle(game.X + game.Width * 9 / 10, game.Y + game.Height * 8 / 10, game.Width / 10, game.Height * 2 / 10);
        if (game.IsEmpty || !window.IntersectsWith(middle) && !window.IntersectsWith(skip)) return window.Location;
        int x = game.Right + window.Width <= screen.Right ? game.Right : game.Left - window.Width >= screen.Left ? game.Left - window.Width : screen.Left;
        return new Point(x, Math.Max(screen.Top, Math.Min(window.Y, screen.Bottom - window.Height)));
    }
    void Slide(double past)
    {
        if (goal0 == null) return; Point to = goal0.Value; double part = Still ? 1 : 1 - Math.Exp(-12 * past); int x = to.X - Left, y = to.Y - Top;
        if (Math.Abs(x) < 3 && Math.Abs(y) < 3 || part >= 1) { Location = to; goal0 = null; return; }
        Location = new Point(Left + (int)Math.Ceiling(Math.Abs(x) * part) * Math.Sign(x), Top + (int)Math.Ceiling(Math.Abs(y) * part) * Math.Sign(y));
    }

    /// <summary>Takes in the newest moment of the fight.</summary>
    void MindBoss(double t, double past)
    {
        Slide(past); foe = boss.Now; int now = foe.Kills + foe.Checks; if (now > strikes) struckAt = t; strikes = now; Tally();
        if (fought && !boss.On && foe.StoppedWhy != "") { fought = false; Put("Boss", (Ready ? "" : "Stopped by itself. ") + foe.StoppedWhy); }
        Spare(Enders); bool fights = boss.On && (foe.Stage == BossStage.Fight || foe.Stage == BossStage.Check || foe.Stage == BossStage.Scene);
        if (boss.On && (foe.Stage == BossStage.Fight || foe.Stage == BossStage.Check || foe.Stage == BossStage.Won)) before0 = foe.Tickets;
        if (!fights) blood = boss.On && foe.Stage == BossStage.Won ? 0 : -1;
        else if (foe.Health >= 0) blood = Still || blood < 0 || foe.Health > blood ? foe.Health : blood + (foe.Health - blood) * (1 - Math.Exp(-9 * past));
    }

    /// <summary>Counts for the card, and sends it when it is due.</summary>
    void Tally()
    {
        // Reset begins the counts of the window anew, but not the card.
        for (int n = slain; n < foe.Kills; n++) trip.Beat(foe.Name, foe.Grade);
        if (foe.Kills > slain && foe.Last > TimeSpan.Zero) { fights0 += foe.Last; timed++; trip.Fight = TimeSpan.FromTicks(fights0.Ticks / timed); }
        trip.Checks += Math.Max(0, foe.Checks - played); slain = foe.Kills; played = foe.Checks; bool due = foe.Reports > reported; reported = foe.Reports; if (!due || BossGoal == "") return;
        trip.Tickets = settings.Tickets || foe.Tickets > 0 ? foe.Tickets : -1; trip.Ran = foe.Runs; trip.Pity = foe.Pity ?? new Pity[0]; trip.PityRead = foe.PityRead;
        herald.Begin(); herald.Update(BossCard.Body(trip, !boss.On, foe.Finished ? "" : foe.StoppedWhy), true);
    }

    /// <summary>"Han Bi-Ryeong, the Dawn Sky" is long, and its first part is enough.</summary>
    string FoeName { get { string name = foe.Name.Split(',')[0].Trim(); return name == "" ? "The boss" : name; } }
    static string Life(double part) { return (part > 0 ? Math.Max(1, (int)Math.Round(100 * part)) : 0) + "%"; }

    /// <summary>What the boss part has to say.</summary>
    void DecideBoss(double t)
    {
        BossStatus s = foe; Third = ""; noteBad = false;
        if (!boss.On)
        {
            if (Downed) { Say("STOPPED", "BY ITSELF", s.StoppedWhy); noteBad = true; }
            else if (Ready) Say("DONE", foe.Tickets + (foe.Tickets == 1 ? " TICKET" : " TICKETS") + " USED", "Start calls the next bosses.");
            else { Say("IDLE", "", bossSaid != "" ? bossSaid : "Go to the gate of a boss, then press Start."); noteBad = bossSaid.StartsWith("Something"); if (bossSaid == "") TakenNote(4); }
        }
        else if (!s.On) Say("LOOKING", "FOR THE GAME", "Looking for the game...");
        else if (!s.GameInFront) { Say("WAITING", "FOR THE GAME", "Roblox is not in front. Click on it to go on."); noteBad = true; }
        else if (s.Stage == BossStage.Gate) Say("ENTERING", "AT THE GATE", s.Text);
        else if (s.Stage == BossStage.Book) Say("READING", "THE BESTIARY", s.Text);
        else if (s.Text.Contains("covers")) Say("WAITING", "GAME IS COVERED", s.Text);
        else if (s.Stage == BossStage.Walk) Say("WALKING", "TO THE TICKET", s.Text);
        else if (s.Stage == BossStage.Summon) Say("CALLING", "TICKET " + Math.Min(before0 + 1, boss.Wishes.Most) + (boss.Wishes.Most == BossWishes.All ? "" : " OF " + boss.Wishes.Most), s.Text);
        else if (s.Stage == BossStage.Scene) Say("WATCHING", "A SCENE OF THE GAME", s.Text);
        else if (s.Stage == BossStage.Check) Say(s.Key == 0 ? "CHECK" : s.Key == '.' ? "..." : s.Key.ToString(), s.Key == '.' ? "DO NOT MOVE" : s.Key == '?' ? "TRYING F AND E" : s.Mash ? "SPAM IT" : "PRESS IT", s.Text);
        else if (s.Stage == BossStage.Fight) Say(s.Health < 0 ? "FIGHTING" : Life(s.Health), FoeName + (s.Grade == "" ? "" : ", " + s.Grade), s.Text);
        else if (s.Stage == BossStage.Won) Say("WON", s.Last > TimeSpan.Zero ? "IN " + Clock(s.Last) : "THE BOSS IS DEFEATED", s.Text);
        else Say("WAITING", "FOR THE BOSS", s.Text);
        SayMore(t);
    }
    /// <summary>Kills, skill checks, and the tickets that were burnt since Start.</summary>
    string[] BossFacts() { BossWishes w = boss.Wishes; return new[] { foe.Kills.ToString(), foe.Checks.ToString(), w.Tickets ? foe.Tickets + (w.Most == BossWishes.All ? "" : " / " + w.Most) : "–" }; }

    /// <summary>What a theme gets of it.</summary>
    void SeeBoss(Scene s)
    {
        BossStatus b = foe; bool on = boss.On; s.Health = blood; s.Locked = on && b.Locked; s.Key = b.Key; s.Mash = b.Mash; s.Far = Math.Max(0, Math.Min(1, b.Far)); s.Flash = Flash(struckAt, 1.1);
        s.Act = !on ? Downed ? Act.Stop : Ready ? Act.Done : Act.Off : !b.On || !b.GameInFront ? Act.Seek : b.Stage == BossStage.Summon ? Act.Summon : b.Stage == BossStage.Fight ? Act.Fight : b.Stage == BossStage.Check ? Act.Check : b.Stage == BossStage.Won ? Act.Done : Act.Seek;
    }
    Color BossMood { get { return Downed || boss.On && foe.On && !foe.GameInFront ? Ink.Warn : !boss.On ? Ready ? Ink.Foe : Ink.Dim : foe.Stage == BossStage.Check || foe.Stage == BossStage.Won ? Ink.Gold : Ink.Foe; } }
    Color BossBig { get { return Downed ? BossMood : !boss.On ? Ready ? Ink.Text : Ink.Dim : foe.On && foe.GameInFront && (foe.Stage == BossStage.Check || foe.Stage == BossStage.Won) ? Ink.Gold : Ink.Text; } }
    /// <summary>All that its scene shows, for when nothing moves by itself.</summary>
    string BossNow() { return "" + boss.On + foe.On + foe.GameInFront + foe.Stage + Downed + Ready + foe.Locked + foe.Key + foe.Mash + foe.Far.ToString("0.00", CultureInfo.InvariantCulture) + blood.ToString("0.00", CultureInfo.InvariantCulture); }

    void LineBoss()
    {
        if (Downed) Put1(foe.StoppedWhy);
        else if (Ready) Put1(Calm(Small));
        else if (!boss.On) { Put1(bossSaid != "" && bossSaid != "Stopped." ? bossSaid : "Not started"); }
        else if (foe.On && !foe.GameInFront) Put1("Click on Roblox");
        else if (foe.On && foe.Stage == BossStage.Fight) Put1(Small);
        else Put1(Calm(Small));
    }
}

/// <summary>Tells if a boss is fought, so that no click against the idle kick lands in it. While it only waits for a boss it presses nothing, and then Roblox would close the game for being idle.</summary>
class OpenFight
{
    readonly Away away = new Away();
    public bool Look(bool on, BossStatus s, double t)
    {
        if (!on || !s.On || s.Stage == BossStage.Off || s.Stage == BossStage.Look) { away.Forget(); return false; }
        return !away.Look(s.GameInFront, t, 2);
    }
    /// <summary>Another fight begins.</summary>
    public void Forget() { away.Forget(); }
}
