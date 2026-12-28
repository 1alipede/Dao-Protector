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
    /// <summary>How much life the boss has. It follows softly, and stays while the game hides the bar. -1: nobody knows.</summary>
    double blood = -1;

    /// <summary>It stopped by itself, and the user has not been told anything else since then.</summary>
    bool Downed { get { return !boss.On && foe.StoppedWhy != "" && bossSaid == ""; } }

    void BossStop() { if (boss.On) EndBoss("Stopped."); else BeginBoss(); }
    void EndBoss(string why) { Quiet(); boss.On = false; bossSaid = why; Tick(); }
    internal void BeginBoss()
    {
        const string Then = "Stop it first, then start the boss.";
        if (boss.On) return;
        Quiet(); aside = ""; MacroMode m = macro.Now.Mode;
        if (m != MacroMode.Idle) { Aside("A macro is " + (m == MacroMode.Playing ? "playing" : "being recorded") + ". " + Then); Tick(); return; }
        if (player.On) { Aside("Alchemy is running. " + Then); Tick(); return; }
        if (player.LookOnly) End();
        bossSaid = ""; blood = -1; struckAt = -99; arena.Forget(); boss.On = true; foe = boss.Now; strikes = foe.Kills + foe.Checks; Tick();
    }

    /// <summary>Takes in the newest moment of the fight.</summary>
    void MindBoss(double t, double past)
    {
        foe = boss.Now; int now = foe.Kills + foe.Checks; if (now > strikes) struckAt = t; strikes = now;
        bool fights = boss.On && (foe.Stage == BossStage.Fight || foe.Stage == BossStage.Check || foe.Stage == BossStage.Scene);
        if (!fights) blood = boss.On && foe.Stage == BossStage.Won ? 0 : -1;
        else if (foe.Health >= 0) blood = Still || blood < 0 || foe.Health > blood ? foe.Health : blood + (foe.Health - blood) * (1 - Math.Exp(-9 * past));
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
            else { Say("IDLE", "", bossSaid != "" ? bossSaid : "Go to the boss in the game, then press Start."); noteBad = bossSaid.StartsWith("Something"); }
        }
        else if (!s.On) Say("LOOKING", "FOR THE GAME", "Looking for the game...");
        else if (!s.GameInFront) { Say("WAITING", "FOR THE GAME", "Roblox is not in front. Click on it to go on."); noteBad = true; }
        else if (s.Stage == BossStage.Walk) Say("WALKING", "TO THE TICKET", s.Text);
        else if (s.Stage == BossStage.Summon) Say("CALLING", "TICKET " + Math.Min(s.Tickets + 1, boss.Wishes.Most) + " OF " + boss.Wishes.Most, s.Text);
        else if (s.Stage == BossStage.Scene) Say("WATCHING", "A SCENE OF THE GAME", s.Text);
        else if (s.Stage == BossStage.Check) Say(s.Key == 0 ? "CHECK" : s.Key.ToString(), s.Mash ? "SPAM IT" : "PRESS IT", s.Text);
        else if (s.Stage == BossStage.Fight) Say(s.Health < 0 ? "FIGHTING" : Life(s.Health), FoeName + (s.Grade == "" ? "" : ", " + s.Grade), s.Text);
        else if (s.Stage == BossStage.Won) Say("WON", s.Last > TimeSpan.Zero ? "IN " + Clock(s.Last) : "THE BOSS IS DEFEATED", s.Text);
        else Say("WAITING", "FOR THE BOSS", s.Text);
        SayMore(t);
    }
    /// <summary>Kills, skill checks, and the tickets that were burnt since Start.</summary>
    string[] BossFacts() { BossWishes w = boss.Wishes; return new[] { foe.Kills.ToString(), foe.Checks.ToString(), w.Tickets ? foe.Tickets + " / " + w.Most : "–" }; }

    /// <summary>What a theme gets of it.</summary>
    void SeeBoss(Scene s)
    {
        BossStatus b = foe; bool on = boss.On; s.Health = blood; s.Locked = on && b.Locked; s.Key = b.Key; s.Mash = b.Mash; s.Far = Math.Max(0, Math.Min(1, b.Far)); s.Flash = Flash(struckAt, 1.1);
        s.Act = !on ? Downed ? Act.Stop : Act.Off : !b.On || !b.GameInFront ? Act.Seek : b.Stage == BossStage.Summon ? Act.Summon : b.Stage == BossStage.Fight ? Act.Fight : b.Stage == BossStage.Check ? Act.Check : b.Stage == BossStage.Won ? Act.Done : Act.Seek;
    }
    Color BossMood { get { return Downed || boss.On && foe.On && !foe.GameInFront ? Ink.Warn : !boss.On ? Ink.Dim : foe.Stage == BossStage.Check || foe.Stage == BossStage.Won ? Ink.Gold : Ink.Foe; } }
    Color BossBig { get { return Downed ? BossMood : !boss.On ? Ink.Dim : foe.On && foe.GameInFront && (foe.Stage == BossStage.Check || foe.Stage == BossStage.Won) ? Ink.Gold : Ink.Text; } }
    /// <summary>All that its scene shows, for when nothing moves by itself.</summary>
    string BossNow() { return "" + boss.On + foe.On + foe.GameInFront + foe.Stage + Downed + foe.Locked + foe.Key + foe.Mash + foe.Far.ToString("0.00", CultureInfo.InvariantCulture) + blood.ToString("0.00", CultureInfo.InvariantCulture); }

    void LineBoss()
    {
        if (Downed) Put1(foe.StoppedWhy);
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
