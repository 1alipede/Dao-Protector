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
    public double X, Y; public bool Down, Lost; public double Reach = .3; int done, wheel, turned; public bool Early = true, CanSkip, Flicker, Hides, Glimpse; int aside, glimpses; public int Skips; int looks;
    public Dummy() { S.Game = new Box { X = 0, Y = 23, W = 1920, H = 1017 }; F = new Fighter(S, (g, p) => { p.Size(1920, 1017); return S.InFront; }, this, k => (int)k) { Wishes = () => W, Log = (k, t) => Log.Add(t) }; From = S.T; }
    public void Is(string what) { What = what; From = S.T; }
    public void Ask(char key, bool mash, double lasts) { Open = new Check { Key = key, Mash = mash }; Lasts = lasts; Is("check"); }
    /// <summary>The prompt is on the screen only while the camera looks down.</summary>
    public bool High; bool high;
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
            if (a.Do == Do.Turn) { turned += a.Y; Down = turned > 600; if (Down && Math.Abs(a.X) > 1) aside++; }
            if (a.Do == Do.Wheel) wheel += a.Code;
            if (a.Do == Do.Down && What == "fight" && W.Skills.Contains((Keys)a.Code)) { Life -= Hit; }
            if (a.Do == Do.Down && What == "check")
            {
                if (a.Code == Read) { if (Open.Mash) fill += .08; else if (Early || Math.Abs((e.T - From) / Lasts - 1) < .12) { Solved++; Is("fight"); } else { Missed++; Is("fight"); } }
            }
            if (a.Do == Do.Down && a.Code == 'E') high = turned >= 1300;
            if (a.Do == Do.Up && a.Code == 'E' && What == "prompt" && Near && Left > 0 && (!High || high) && e.T - S.All.Take(done).Last(b => b.A.Do == Do.Down && b.A.Code == 'E').T > 1.3) { Left--; Burnt++; Life = 1; Is("coming"); }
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
        if (What == "check") { s.Scene = true; int k = looks++; s.Check = new Check { Key = Flicker && k % 4 < 2 ? '?' : Open.Key, Mash = Open.Mash && !(Flicker && k % 5 == 0), Far = Open.Mash ? fill : Math.Min(1, (S.T - From) / Lasts) }; }
        if (Glimpse && S.T - From > 3 && !Near) { if (glimpses++ < 9) { s.Ticket = new Point(900, 450); s.TicketKey = 'E'; } }
        if (What == "prompt" && Near && looks++ % 6 == 0) { s.Ticket = new Point(900, 450); s.TicketKey = 'E'; if (S.Down.Any(d => d.Code == 'E')) s.TicketFull = Math.Min(1, (S.T - S.All.Last(b => b.A.Do == Do.Down).T) / 1.3); }
        return s;
    }
    public void Name(Pic p, out string n, out string g) { Names++; n = Named; g = Rank; }
    /// <summary>From above the player stands in the middle of the picture.</summary>
    public Map Above(Pic p) { const float Far = 300; float mx = 960 - (float)X * Far, my = 503 - (float)Y * Far; return Down && !Lost ? new Map { Middle = new PointF(mx, my), Gate = Hides && aside == 0 ? PointF.Empty : new PointF(mx + Far, my) } : null; }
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
        string kn, kg; foreach (string[] c in new[] { new[] { "Elan theDawn Sky  Nightmare", "Han Bi-Ryeong, the Dawn Sky", "Nightmare" }, new[] { "Han Bi Ryeong the Dawn Sky Heaven Defying", "Han Bi-Ryeong, the Dawn Sky", "Heaven-Defying" }, new[] { "Sun Wukonq, the Midniqht Sky Hard", "Sun Wukong, the Midnight Sky", "Hard" }, new[] { "Dan Mu-Gyeol, the Ninth Bell", "Dan Mu-Gyeol, the Ninth Bell", "" }, new[] { "the Sky", "", "" }, new[] { "", "", "" } })
        { Names.Find(c[0], out kn, out kg); Same(kn + "|" + kg, c[1] + "|" + c[2], "known: " + c[0]); }
        Dummy odd = new Dummy { Hit = 0, Named = "xx", Rank = "" }; odd.Is("fight"); odd.Run(3); odd.Named = "Han Bi-Ryeong, the Dawn Sky"; odd.Run(3); Same(odd.F.Now.Name, "Han Bi-Ryeong, the Dawn Sky", "it reads again until it knows the name");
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
        { Dummy d = new Dummy { Flicker = true }; d.Hit = 0; d.Is("fight"); d.Run(1); d.Ask('E', true, 2.6); d.Run(2.7, () => d.Solved > 0); Same(d.Solved + "/" + d.F.Checks, "1/1", "a mash that is not always seen as one, with a letter that is not always read"); }
        { Dummy d = new Dummy(); d.Hit = 0; d.Is("fight"); d.Run(1); d.Ask('.', true, 2); int n = d.S.All.Count; d.Run(1.9); Same(d.S.All.Count, n, "do not move: nothing is pressed"); d.Is("fight"); d.Run(1); Is(d.S.All.Count > n, "then it goes on"); }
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
    static Line L(string text, int x, int y, int w = 120) { return new Line { Text = text, X = x, Y = y, W = w, H = 22 }; }
    static List<Line> Gated(string chosen, bool back)
    {
        List<Line> l = new List<Line> { L("Han Bi-Ryeong, the Dawn Sky", 782, 270, 356), L("Choose a difficulty. His health is the same for everyone: your stats decide.", 690, 310, 540), L(chosen, 963, 352), L("You are ready: about a minute", 963, 445, 220), L(back ? "Fight him on " + chosen : "Go in (" + chosen + ")", 1071, 732, 226) };
        for (int n = 0; n < 6; n++) { l.Add(L(BossWishes.Difficulties[n], 539, 360 + 73 * n)); l.Add(L("You are ready", 539, 385 + 73 * n)); } return l;
    }
    static void AtGate()
    {
        Gate g = Gate.Read(Gated("Nightmare", true), 1920, 1017); Is(g.Open && g.Chosen == "Nightmare" && g.Go.Value.X > 1100 && g.Rows.All(r => r != null), "the window"); Is(Gate.Read(Gated("Heaven-Defying", false), 1920, 1017).Chosen == "Heaven-Defying", "Go in");
        Is(Gate.Read(new List<Line> { L("The Blossom Stair", 1184, 555), L("Climb", 1184, 575, 44) }, 1920, 1017).Prompt, "the prompt"); List<Line> less = Gated("Hard", true); less.RemoveAll(l => l.Text == "Easy" || l.Text == "Extreme"); Gate few = Gate.Read(less, 1920, 1017); Is(few.Open && Math.Abs(few.Rows[0].Value.Y - 371) < 3 && Math.Abs(few.Rows[3].Value.Y - 590) < 3, "rows that were not read are where they belong"); Gate no = Gate.Read(new List<Line> { L("pokes has beaten Han Bi-Ryeong, the Dawn Sky on Nightmare!", 560, 90, 800), L("nightmare", 60, 270) }, 1920, 1017); Is(!no.Open && !no.Prompt && no.Go == null, "words of the chat are no gate");
        Same(Gate.Which("Nightmere 10No"), 4, "one wrong letter"); Same(Gate.Which("Hands"), -1, "no difficulty"); Same(Gate.Which("Heaven-Defying"), 5, "the long one");
        foreach (string want in new[] { "", "Easy", "Heaven-Defying" })
        {
            Dummy d = new Dummy { Hit = 0 }; d.W = new BossWishes { Difficulty = want }; d.Is("none"); string chosen = "Nightmare"; bool open = false; int went = 0, seen = 0;
            d.F.Gates = p =>
            {
                for (; seen < d.S.All.Count; seen++)
                {
                    Act a = d.S.All[seen].A; if (a.Do == Do.Down && a.Code == 'E') open = true; int x = a.X - d.S.Game.X, y = a.Y - d.S.Game.Y;
                    if (a.Do == Do.Press && open) { if (x > 1000 && y > 700) { open = false; went++; d.Is("fight"); } else if (x < 900) chosen = BossWishes.Difficulties[Math.Max(0, Math.Min(5, (y - 335) / 73))]; }
                }
                return went > 0 ? new Gate() : open ? Gate.Read(Gated(chosen, true), 1920, 1017) : new Gate { Prompt = true };
            };
            d.Run(15); Same(went + " " + chosen, "1 " + (want == "" ? "Nightmare" : want), "goes in on " + (want == "" ? "what is chosen" : want)); Is(d.S.Wrong.Count == 0 && d.S.Down.Count == 0, "clean"); Is(d.F.Now.Stage == BossStage.Fight, "then it fights");
        }
        // When the camera goes back, the prompt can be off the screen, and then E does nothing. So E comes first.
        Dummy up = new Dummy { X = .6, Y = .2, Hit = 0, High = true }; up.W = new BossWishes { Tickets = true }; up.Is("prompt"); up.Run(60, () => up.Burnt > 0); Same(up.Burnt + " " + up.F.Why, "1 ", "E is held while the camera still looks down"); up.Run(4); Is(up.S.All.Any(e => e.A.Do == Do.Turn && e.A.Y < -20), "and the camera goes back after it");
        // Another window lies over the middle of the game: the camera cannot turn there. It says so and waits, and goes on when the window is gone.
        Dummy v = new Dummy { X = .6, Y = .2, Hit = 0 }; v.W = new BossWishes { Tickets = true }; v.Is("prompt"); v.S.Covered = (x, y) => x > 700 && x < 1200; v.Run(60); Same(v.F.Why, "", "covered: it does not give up"); Is(v.F.Now.Text.Contains("covers"), "covered: says so: " + v.F.Now.Text); v.S.Covered = (x, y) => false; v.Run(40, () => v.Burnt > 0); Same(v.Burnt, 1, "uncovered: it goes on");
        // Put out of the arena, with the gate behind it.
        Dummy o = new Dummy { Lost = true, Hit = 0 }; o.W = new BossWishes { Tickets = true }; o.Is("none"); int turns = 0, from = 0, enter = 0; o.F.Gates = p => { for (; from < o.S.All.Count; from++) { Act a = o.S.All[from].A; if (a.Do == Do.Turn && a.X != 0) turns += a.X; if (a.Do == Do.Down && a.Code == 'E') { enter++; o.Is("fight"); } } return new Gate { Prompt = turns >= 520 && enter == 0 }; };
        o.Run(60, () => enter > 0); Same(enter, 1, "it turns around until it sees the gate: " + turns + " " + o.F.Why); o.Run(1); Is(o.F.Now.Stage == BossStage.Fight && o.S.Down.Count == 0, "and goes in");
        Dummy s = new Dummy(); s.Is("none"); s.F.Gates = p => new Gate { Prompt = true }; s.Run(60); Is(s.F.Why.StartsWith("I cannot get through the gate"), "a gate that does not open: " + s.F.Why);
    }
    static void Tickets()
    {
        Dummy d = new Dummy { X = -.39, Hit = .01 }; d.W = new BossWishes { Tickets = true, Most = 3 }; d.Is("prompt"); d.Run(400);
        Same(d.Burnt, 3, "three tickets, not one more"); Same(d.F.Kills, 3, "three kills"); Same(d.F.Tickets, 3, "it counts them"); Same(d.F.Why, "Done: 3 tickets used.", "it stops"); Is(d.S.Down.Count == 0 && d.S.Wrong.Count == 0, "clean " + string.Join(", ", d.S.Wrong));
        d = new Dummy { X = -.39, Left = 0 }; d.W = new BossWishes { Tickets = true }; d.Is("prompt"); d.Run(60); Is(d.F.Why.StartsWith("The ticket could not be used"), "no ticket left: " + d.F.Why); Same(d.Burnt, 0, "none is burnt");
        // All tickets: it goes on until none is taken any more, sends the last card with the pity, and is done.
        d = new Dummy { X = -.39, Hit = .01, Left = 7 }; d.W = new BossWishes { Tickets = true, Most = BossWishes.All, Cards = true, CardEvery = 5 }; int reads = 0; d.F.Bestiary = n => { reads++; return new Pity[0]; }; d.Is("prompt"); d.Run(900);
        Same(d.Burnt + " " + d.F.Kills + " " + d.F.Tickets, "7 7 7", "all tickets are used"); Is(d.F.Finished && d.F.Why.StartsWith("Done: 7 tickets used."), "then it is done: " + d.F.Why); Same(reads + " " + d.F.Reports, "2 2", "a card after five, and the last one, both with the pity"); Is(d.S.Down.Count == 0, "no key stays down");
        d = new Dummy { X = -.39, Left = 0 }; d.W = new BossWishes { Tickets = true, Most = BossWishes.All }; d.Is("prompt"); d.Run(60); Is(!d.F.Finished && d.F.Why.StartsWith("The ticket could not be used"), "none at all: that is said: " + d.F.Why);
        d = new Dummy { X = -.39 }; d.Is("prompt"); d.Run(60); Same(d.Burnt + " " + d.S.All.Count, "0 0", "without the wish no key is touched at the prompt");
        // A fight ends at the prompt: the skills have to rest at once.
        d = new Dummy { X = -.39, Hit = .05 }; d.Is("fight"); d.Run(30); Same(d.F.Kills, 1, "a kill"); Same(d.Burnt, 0, "no ticket by mistake"); Is(d.Longest('E') < .06, "E was never held");
        d = new Dummy { Life = .8, Hit = 0 }; d.Is("fight"); d.Run(2); d.Is("none"); d.Run(3); Same(d.F.Kills, 0, "a boss that goes away with 80 % is no kill"); Is(d.Log.Last().Contains("80% left"), d.Log.Last());
        d = new Dummy { X = -.39 }; d.W = new BossWishes { Tickets = true }; d.Is("prompt"); d.Run(4, () => d.Burnt > 0); d.Is("none"); d.Run(20); d.Run(200); Is(d.F.Why != "", "no boss came: " + d.F.Why); Same(d.F.Tickets, 0, "and it is not counted");
    }
    static void Card()
    {
        Dummy d = new Dummy { X = -.39, Hit = .02, Left = 99 }; d.W = new BossWishes { Tickets = true, Most = 7, Cards = true, CardEvery = 3 }; List<string> asked = new List<string>(); List<int> at = new List<int>();
        d.F.Bestiary = b => { asked.Add(b); at.Add(d.F.Kills); Is(d.S.Down.Count == 0 && d.What != "fight", "nothing is pressed and no fight goes on meanwhile"); return at.Count == 2 ? null : new[] { new Pity { Boss = b, Drop = "Robe", Now = d.F.Kills, Most = 300 } }; };
        d.Is("prompt"); d.Run(900); Same(string.Join(" ", at), "3 6 6 7", "the Bestiary is read after 3, after 6, once more when that did not work, and at the end"); Same(d.F.Reports, 3, "three cards"); Is(asked.All(a => a.StartsWith("Han Bi-Ryeong")), "with the name"); Is(d.F.Finished && d.F.Why.StartsWith("Done"), "done"); Same(d.F.Tickets, 7, "tickets");
        BossStatus s = d.F.Now; Is(s.PityRead && s.Pity.Length == 1 && s.Pity[0].Now == 7, "the newest pity"); Is(s.Runs.TotalSeconds > 100, "it runs " + s.Runs);
        int visits = 0; d = new Dummy { X = -.39, Hit = .02 }; d.W = new BossWishes { Tickets = true, Most = 2, Cards = true, CardEvery = 1 }; d.F.Bestiary = b => { visits++; return new Pity[visits == 2 ? 1 : 3].Select(x => new Pity { Boss = b, Drop = "Robe", Now = visits, Most = 300 }).ToArray(); }; d.Is("prompt"); d.Run(300); Same(visits + " " + d.F.Now.Pity.Length, "3 3", "fewer drops than before: it looks again");
        d = new Dummy { X = -.39, Hit = .02 }; d.W = new BossWishes { Tickets = true, Most = 2, CardEvery = 1 }; d.F.Bestiary = b => { bad++; return null; }; d.Is("prompt"); d.Run(300); Same(d.F.Reports, 0, "without cards the Bestiary stays closed");
    }
    static void Walk()
    {
        // Seen for a moment from the edge of its reach, and gone again.
        Dummy f = new Dummy { X = .1, Reach = .12 }; f.W = new BossWishes { Tickets = true, Most = 1 }; f.Is("prompt"); f.Glimpse = true; f.Run(60, () => f.Burnt > 0); Same(f.Burnt, 1, "a short glimpse does not stop it: " + f.F.Why);
        foreach (double[] at in new[] { new[] { 0.0, 0 }, new[] { .5, .3 }, new[] { -.8, .5 }, new[] { .1, -.8 }, new[] { -.39, .7 } })
        {
            Dummy d = new Dummy { X = at[0], Y = at[1], Reach = .12, Hides = at[1] != 0 }; d.W = new BossWishes { Tickets = true, Most = 1 }; d.Is("prompt"); d.Run(60, () => d.Burnt > 0);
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
        Dictionary<string, Action> all = new Dictionary<string, Action> { { "Skills", Skills }, { "Lock", Lock }, { "Checks", Checks }, { "Skip", Skip }, { "Gate", AtGate }, { "Tickets", Tickets }, { "Card", Card }, { "Walk", Walk }, { "Part", Part } };
        foreach (string n in a.Length > 0 ? a : all.Keys.ToArray()) { int g = good, b = bad; try { all[n](); } catch (Exception e) { bad++; Console.WriteLine(e); } Console.WriteLine(n + ": " + (good - g) + " good, " + (bad - b) + " bad"); }
        Console.WriteLine(good + " good, " + bad + " bad"); return bad;
    }
}
}

static class FightTest { static int Main(string[] args) { return FightTests.Tests.Main(args); } }
