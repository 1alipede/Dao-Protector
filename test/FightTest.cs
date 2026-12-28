using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace FightTests
{
using Alchemy;
using Bosses;
using Macros;
using MacroTests;

/// <summary>A pretend boss: it has a life, it splits into copies, it asks for keys, and it is called with a ticket. It only looks at what the fighter sends to FakeStage. No real input is ever sent.</summary>
class Dummy : ISight
{
    public readonly FakeStage S = new FakeStage(); public Fighter F; public BossWishes W = new BossWishes();
    public string What = "none";                         // none, prompt, scene, fight, check
    public double Life = 1, Hit = .02, From; public string Named = "Han Bi-Ryeong, the Dawn Sky", Rank = "Nightmare";
    public bool Locked, Hidden; public Check Open; public double Lasts = 1.2; public int Solved, Missed, Names, Burnt, Left = 5; public readonly List<string> Log = new List<string>();
    /// <summary>In parts of the way from the flower to the gate, which lies at the right.</summary>
    public double X, Y; public bool Down, Lost; public double Reach = .3; int done, wheel, turned; public bool Early = true, CanSkip; public int Skips;
    public Dummy() { S.Game = new Box { X = 0, Y = 23, W = 1920, H = 1017 }; F = new Fighter(S, (g, p) => { p.Size(1920, 1017); return S.InFront; }, this, k => (int)k) { Wishes = () => W, Log = (k, t) => Log.Add(t) }; From = S.T; }
    public void Is(string what) { What = what; From = S.T; }
    public void Ask(char key, bool mash, double lasts) { Open = new Check { Key = key, Mash = mash }; Lasts = lasts; Is("check"); }
    double fill;
    /// <summary>What was sent since the last look works in the game.</summary>
    void Live()
    {
        double past = S.T - From;
        for (; done < S.All.Count; done++)
        {
            FakeStage.Sent e = S.All[done]; Act a = e.A;
            if (a.Do == Do.Press && a.Code == 2) Locked = !Locked;
            if (a.Do == Do.Press && a.Code == 0) { Skips++; if (What == "scene" && CanSkip && Math.Abs(a.X - S.Game.X - 1846) < 9 && Math.Abs(a.Y - S.Game.Y - 890) < 9) Is("fight"); }
            if (a.Do == Do.Turn) { turned += a.Y; Down = turned > 600; }
            if (a.Do == Do.Wheel) wheel += a.Code;
            if (a.Do == Do.Down && What == "fight" && W.Skills.Contains((Keys)a.Code)) { Life -= Hit; }
            if (a.Do == Do.Down && What == "check")
            {
                if (a.Code == Read) { if (Open.Mash) fill += .08; else if (Early || Math.Abs((e.T - From) / Lasts - 1) < .12) { Solved++; Is("fight"); } else { Missed++; Is("fight"); } }
            }
            if (a.Do == Do.Up && "WASD".IndexOf((char)a.Code) >= 0 && Down)
            {
                double long1 = e.T - S.All.Take(done).Last(b => b.A.Do == Do.Down && b.A.Code == a.Code).T, v = .6 * long1;
                if (a.Code == 'W') Y -= v; if (a.Code == 'S') Y += v; if (a.Code == 'A') X -= v; if (a.Code == 'D') X += v;
            }
        }
        if (What == "check" && Open.Mash && fill >= 1) { fill = 0; Solved++; Is("fight"); }
        if (What == "check" && S.T - From > Lasts * 1.15) { fill = 0; Missed++; Is("fight"); }
        if (What == "fight" && Life <= 0) { Is("dead"); Locked = false; }
        if (What == "dead" && S.T - From > 5) Is("prompt");
        FakeStage.Sent hold = S.All.LastOrDefault(b => b.A.Do == Do.Down && b.A.Code == 'E');
        if (What == "prompt" && Near && Left > 0 && S.Down.Any(d => d.Code == 'E') && S.T - hold.T > 1.3) { Left--; Burnt++; Life = 1; Is("coming"); }
        if (What == "coming" && S.T - From > 1) Is("scene");
        if (What == "scene" && S.T - From > 14) { Is("fight"); }
    }
    char Read { get { return Real == 0 ? Open.Key : Real; } } public char Real;
    bool Near { get { return Math.Sqrt((X + .39) * (X + .39) + Y * Y) < Reach; } }
    public Seen Look(Pic p)
    {
        Live(); Seen s = new Seen();
        if (What == "scene") { s.Scene = true; if (CanSkip) s.Skip = new Point(1846, 890); }
        if (What == "fight") { s.Bar = true; s.Health = Math.Max(0, Life); if (Locked && !Hidden) s.Lock = new Point(900, 400); }
        if (What == "check") { s.Scene = true; s.Check = new Check { Key = Open.Key, Mash = Open.Mash, Far = Open.Mash ? fill : Math.Min(1, (S.T - From) / Lasts) }; }
        if (What == "prompt" && Near) { s.Ticket = new Point(900, 450); s.TicketKey = 'E'; if (S.Down.Any(d => d.Code == 'E')) s.TicketFull = Math.Min(1, (S.T - S.All.Last(b => b.A.Do == Do.Down).T) / 1.3); }
        return s;
    }
    public void Name(Pic p, out string n, out string g) { Names++; n = Named; g = Rank; }
    /// <summary>From above the player stands in the middle of the picture.</summary>
    public Map Above(Pic p) { const float Far = 300; float mx = 960 - (float)X * Far, my = 503 - (float)Y * Far; return Down && !Lost ? new Map { Middle = new PointF(mx, my), Gate = new PointF(mx + Far, my) } : null; }
    public void Run(double seconds, Func<bool> until = null) { for (double end = S.T + seconds; S.T < end && F.Why == "" && (until == null || !until()); ) { F.Next(); S.Rest(Math.Max(.002, F.Pace), false); } Live(); }
    public int Taps(char k) { return S.All.Count(e => e.A.Do == Do.Down && e.A.Code == k); }
    public int Clicks { get { return S.All.Count(e => e.A.Do == Do.Press && e.A.Code == 2); } }
    /// <summary>The longest time that this key was down.</summary>
    public double Longest(char k) { double most = 0, at = -1; foreach (FakeStage.Sent e in S.All.Where(e => e.A.Code == k && e.A.IsKey)) if (e.A.Do == Do.Down) at = e.T; else most = Math.Max(most, e.T - at); return most; }
}

static class Tests
{
    static int good, bad;
    static void Is(bool ok, string what) { if (ok) good++; else { bad++; Console.WriteLine("BAD  " + what); } }
    static void Same<T>(T got, T want, string what) { Is(Equals(got, want), what + ": " + got + ", not " + want); }

    static void Skills()
    {
        Dummy d = new Dummy(); d.Hit = 0; d.Is("fight"); d.Run(5);
        Is(d.Taps('E') > 15 && d.Taps('Q') > 15 && Math.Abs(d.Taps('E') - d.Taps('Q')) < 2, "both skills in turn: " + d.Taps('E') + " " + d.Taps('Q'));
        Is(d.Longest('E') < .06 && d.Longest('Q') < .06, "only short taps: " + d.Longest('E')); Same(d.F.Now.Stage, BossStage.Fight, "stage"); Same(d.F.Now.Name, "Han Bi-Ryeong, the Dawn Sky", "name"); Same(d.F.Now.Text, "Fighting Han Bi-Ryeong.", "text"); Same(d.Names, 1, "the name is read once");
        d.W = new BossWishes { Skills = new[] { Keys.R, Keys.None, Keys.D1, Keys.G } }; int before = d.Taps('E'); d.Run(3); Same(d.Taps('E'), before, "E is no skill any more"); Is(d.Taps('R') > 5 && d.Taps('1') > 5 && d.Taps('G') > 5, "the new ones");
        d.W = new BossWishes { Skills = new Keys[] { 0, 0, 0, 0 } }; int all = d.S.Of(Do.Down).Length; d.Run(2); Same(d.S.Of(Do.Down).Length, all, "without skills nothing is tapped");
        foreach (string what in new[] { "none", "scene", "dead", "prompt" })
        {
            d = new Dummy(); d.X = -.39; d.Is(what); d.Run(4); Same(d.S.All.Count, 0, "nothing is pressed: " + what);
        }
        d = new Dummy(); d.Is("fight"); d.Hit = 0; d.Run(1); d.S.InFront = false; int n = d.S.All.Count; d.Run(3); Same(d.S.All.Count, n, "nothing while the game is not in front"); Same(d.F.Now.GameInFront, false, "it says so"); d.S.InFront = true; d.Run(1); Is(d.S.All.Count > n, "it goes on");
        d.F.Close(); n = d.S.All.Count; d.F.Next(); Same(d.S.All.Count, n, "closed: nothing"); Same(d.S.Down.Count, 0, "nothing stays down"); Same(string.Join(", ", d.S.Wrong), "", "no mistakes");
    }
    static void Lock()
    {
        Dummy d = new Dummy(); d.Hit = 0; d.Is("fight"); d.Run(3); Is(d.Locked, "locked"); Same(d.Clicks, 1, "with one click"); Is(d.F.Now.Locked, "it says so");
        d.Hidden = true; d.Run(.6); d.Hidden = false; d.Run(1); Same(d.Clicks, 1, "a flash hides the ring: no click");
        d.Locked = false; d.Run(2); Is(d.Locked, "locked again"); Same(d.Clicks, 2, "with one more click");
        d.Hidden = true; d.Run(1.2); d.Hidden = false; d.Run(4); Is(d.Locked, "after a long flash it is locked in the end");
        d = new Dummy(); d.W = new BossWishes { LockOn = false }; d.Hit = 0; d.Is("fight"); d.Run(5); Same(d.Clicks, 0, "without the wish it never clicks");
        d = new Dummy(); d.Hit = 0; d.S.PointerX = 5; d.Is("fight"); d.Run(3); Is(d.Locked && d.S.Wrong.Count == 0, "with the mouse outside it clicks in the game");
        d = new Dummy(); d.Hit = 0; d.S.Covered = (x, y) => true; d.Is("fight"); d.Run(3); Same(d.Clicks, 0, "covered: no click"); Is(d.Taps('E') > 5, "but skills");
    }
    static void Checks()
    {
        foreach (char k in "FEQR") { Dummy d = new Dummy(); d.Hit = 0; d.Is("fight"); d.Run(1); d.Ask(k, false, 1.2); d.Run(1.5); Same(d.Solved + "/" + d.Missed, "1/0", "timed " + k); Same(d.F.Checks, 1, "one check"); }
        foreach (char k in "EF") { Dummy d = new Dummy(); d.Hit = 0; d.Is("fight"); d.Run(1); d.Ask(k, true, 2.3); d.Run(2.4, () => d.Solved > 0); Same(d.Solved + "/" + d.Missed, "1/0", "mash " + k); }
        foreach (char k in "EF") { Dummy d = new Dummy { Real = k }; d.Hit = 0; d.Is("fight"); d.Run(1); d.Ask('?', false, 1.2); d.Run(1.3); Same(d.Solved + "/" + d.Missed, "1/0", "a letter that cannot be read, really " + k); d.F.Close(); }
        // Other bosses want the right moment.
        foreach (double lasts in new[] { .7, 1.2, 2.0 }) { Dummy d = new Dummy { Early = false, Named = "Dan Mu-Gyeol, the Ninth Bell" }; d.Hit = 0; d.Is("fight"); d.Run(1); d.Ask('F', false, lasts); d.Run(lasts + .4); Same(d.Solved + "/" + d.Missed, "1/0", "the right moment after " + lasts); }
        // A check can come in any scene, also in the first one and right one after the other.
        Dummy m = new Dummy(); m.Hit = 0; m.Is("scene"); m.Run(3); m.Ask('F', false, 1); m.Run(1.2); Same(m.Solved, 1, "a check in the first scene"); m.Ask('E', false, 1); m.Run(1.2); m.Ask('E', false, 1); m.Run(1.2); Same(m.Solved, 3, "one after the other"); Is(m.S.Wrong.Count == 0 && m.S.Down.Count == 0, "clean");
        Is(Fighter.AnyPress("Han Bi-Ryeong, the Dawn Sky") && Fighter.AnyPress("han bi ryeong") && !Fighter.AnyPress("Dan Mu-Gyeol, the Ninth Bell") && !Fighter.AnyPress(""), "only this boss takes any press");
    }
    static void Skip()
    {
        Dummy d = new Dummy { CanSkip = true, Hit = 0 }; d.S.PointerX = 700; d.S.PointerY = 300; d.Is("scene"); d.Run(1); Same(d.Skips + " " + d.What, "1 fight", "one click skips the scene"); Same(d.S.PointerX + " " + d.S.PointerY, "700 300", "the mouse is back");
        d.Run(1); d.Is("scene"); d.Run(3); Same(d.Skips, 2, "also in the middle of a fight"); Is(d.S.Wrong.Count == 0 && d.S.Down.Count == 0, "clean");
        d = new Dummy(); d.Is("scene"); d.Run(4); Same(d.Skips, 0, "no click without the word"); d = new Dummy { CanSkip = true }; d.S.Covered = (x, y) => true; d.Is("scene"); d.Run(3); Same(d.Skips, 0, "no click into another window");
    }
    static void Tickets()
    {
        Dummy d = new Dummy { X = -.39, Hit = .01 }; d.W = new BossWishes { Tickets = true, Most = 3 }; d.Is("prompt"); d.Run(400);
        Same(d.Burnt, 3, "three tickets, not one more"); Same(d.F.Kills, 3, "three kills"); Same(d.F.Tickets, 3, "it counts them"); Same(d.F.Why, "Done: 3 tickets used.", "it stops"); Is(d.S.Down.Count == 0 && d.S.Wrong.Count == 0, "clean " + string.Join(", ", d.S.Wrong));
        d = new Dummy { X = -.39, Left = 0 }; d.W = new BossWishes { Tickets = true }; d.Is("prompt"); d.Run(60); Is(d.F.Why.StartsWith("The ticket could not be used"), "no ticket left: " + d.F.Why); Same(d.Burnt, 0, "none is burnt");
        d = new Dummy { X = -.39 }; d.Is("prompt"); d.Run(60); Same(d.Burnt + " " + d.S.All.Count, "0 0", "without the wish no key is touched at the prompt");
        // A fight ends at the prompt: the skills have to rest at once.
        d = new Dummy { X = -.39, Hit = .05 }; d.Is("fight"); d.Run(30); Same(d.F.Kills, 1, "a kill"); Same(d.Burnt, 0, "no ticket by mistake"); Is(d.Longest('E') < .06, "E was never held");
        d = new Dummy { Life = .8, Hit = 0 }; d.Is("fight"); d.Run(2); d.Is("none"); d.Run(3); Same(d.F.Kills, 0, "a boss that goes away with 80 % is no kill"); Is(d.Log.Last().Contains("80% left"), d.Log.Last());
        d = new Dummy { X = -.39 }; d.W = new BossWishes { Tickets = true }; d.Is("prompt"); d.Run(3, () => d.Burnt > 0); d.Is("none"); d.Run(20); Same(d.F.Why, "A ticket was burnt, but no boss came.", "no boss came");
    }
    static void Walk()
    {
        foreach (double[] at in new[] { new[] { 0.0, 0 }, new[] { .5, .3 }, new[] { -.8, .5 }, new[] { .1, -.8 }, new[] { -.39, .7 } })
        {
            Dummy d = new Dummy { X = at[0], Y = at[1], Reach = .12 }; d.W = new BossWishes { Tickets = true, Most = 1 }; d.Is("prompt"); d.Run(60, () => d.Burnt > 0);
            Same(d.Burnt, 1, "it finds the place from " + at[0] + ", " + at[1] + ", now " + d.X.ToString("0.00") + ", " + d.Y.ToString("0.00") + " " + d.F.Why); Is(d.S.Wrong.Count == 0 && d.S.Down.Count == 0, "clean " + string.Join(", ", d.S.Wrong.Distinct()));
        }
        Dummy l = new Dummy { Lost = true, X = .5 }; l.W = new BossWishes { Tickets = true }; l.Is("prompt"); l.Run(200); Is(l.F.Why.StartsWith("I cannot find the place"), "lost: " + l.F.Why); Same(l.Burnt, 0, "no ticket"); Is(l.S.Of(Do.Down).Length == 0, "it does not walk blind");
        Same(string.Join("", Walker.Way(1, 0)), "D", "right"); Same(string.Join("", Walker.Way(-1, -1)), "AW", "up left"); Same(string.Join("", Walker.Way(0, -1)), "W", "up"); Same(string.Join("", Walker.Way(-1, .1)), "A", "left");
    }
    /// <summary>The whole part with its thread and a real clock.</summary>
    static void Part()
    {
        Dummy d = new Dummy(); d.S.RealTime = true; d.From = d.S.Clock(); d.Hit = 0; d.Is("fight"); Boss b = new Boss(d.S, (g, p) => { p.Size(1920, 1017); return true; }, () => d, k => (int)k);
        Same(b.On, false, "off at first"); Same(b.Now.On, false, "it says so"); b.On = true; Thread.Sleep(900); Is(b.On && b.Now.On && b.Now.Stage == BossStage.Fight, "it fights: " + b.Now.Text); b.On = false; int n = d.S.All.Count; Thread.Sleep(200);
        Same(d.S.All.Count, n, "nothing after the stop"); Same(d.S.Down.Count, 0, "nothing stays down"); Same(b.Now.Text, "Stopped.", "text"); Same(b.Now.Stage, BossStage.Off, "stage");
        b.Visited = () => true; b.On = true; Thread.Sleep(400); Same(d.S.All.Count, n, "nothing while Anti AFK visits"); b.Visited = null; Thread.Sleep(500); Is(d.S.All.Count > n, "then it goes on");
        b.Dispose(); n = d.S.All.Count; b.On = true; Thread.Sleep(200); Same(d.S.All.Count, n, "disposed"); Is(d.S.Disposed && d.S.Down.Count == 0, "all is let go");
    }
    public static int Main(string[] a)
    {
        Dictionary<string, Action> all = new Dictionary<string, Action> { { "Skills", Skills }, { "Lock", Lock }, { "Checks", Checks }, { "Skip", Skip }, { "Tickets", Tickets }, { "Walk", Walk }, { "Part", Part } };
        foreach (string n in a.Length > 0 ? a : all.Keys.ToArray()) { int g = good, b = bad; try { all[n](); } catch (Exception e) { bad++; Console.WriteLine(e); } Console.WriteLine(n + ": " + (good - g) + " good, " + (bad - b) + " bad"); }
        Console.WriteLine(good + " good, " + bad + " bad"); return bad;
    }
}
}

static class FightTest { static int Main(string[] args) { return FightTests.Tests.Main(args); } }
