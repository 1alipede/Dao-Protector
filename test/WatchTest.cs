using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;
using System.Text;
using System.Windows.Forms;
using Cultivation;
using View = Cultivation.View;

/// <summary>A pretend game. It stays behind every other window and never takes the keyboard.</summary>
class FakeGame : Form
{
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint flags);
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x08000000; return p; } }
    public FakeGame(int gainFor, int quietFor, string lost, bool far, params string[] gains)
    {
        Text = "Pretend Game"; StartPosition = FormStartPosition.Manual; Bounds = new Rectangle(far ? -9000 : 100, 80, 1200, 700); BackColor = Color.DarkSlateGray; DoubleBuffered = true;
        Stopwatch t = Stopwatch.StartNew();
        int n = 0;
        var timer = new System.Windows.Forms.Timer { Interval = 300 };
        timer.Tick += (s, e) => { n++; if (t.Elapsed.TotalSeconds > gainFor * 2 + quietFor + 30 * (gains.Length - 1)) Close(); else Invalidate(); };
        Paint += (s, e) =>
        {
            double at = t.Elapsed.TotalSeconds;
            bool on = at < gainFor || at > gainFor + quietFor; string gain = gains[0];
            // Several gains: one after the other, each for the same time, and then nothing more.
            if (gains.Length > 1) { on = at < gainFor * gains.Length; if (on) gain = gains[(int)(at / gainFor)]; }
            using (Font f = new Font("Times New Roman", 20, FontStyle.Bold))
            {
                e.Graphics.DrawString("Demon Emperor " + n % 10, f, Brushes.Red, 500, 330);
                if (on) for (int k = 0; k < 3; k++) e.Graphics.DrawString(gain, f, Brushes.PaleTurquoise, 520, 90 + 45 * k);
                else if (lost != "") e.Graphics.DrawString(lost, f, Brushes.White, 480, 400);
            }
        };
        // Says in its title which click came.
        int clicks = 0; MouseUp += (s, e) => Text = "Clicked " + e.Button + " " + ++clicks;
        Shown += (s, e) => { SetWindowPos(Handle, (IntPtr)1, 0, 0, 0, 0, 0x13); timer.Start(); };
    }
}

class WatchTest
{
    static int bad, good;
    static void Is(object got, object want, string what)
    {
        if (Equals(got, want)) { good++; return; }
        bad++; Console.WriteLine("FAIL " + what + ": got " + got + ", want " + want);
    }

    static string Play(int stopAfter, params object[] steps)
    {
        DateTime t = new DateTime(2026, 1, 1); Watch w = new Watch(t, TimeSpan.FromSeconds(stopAfter)); List<string> all = new List<string>(); int at = 0;
        for (int i = 0; i < steps.Length; i += 2)
            for (int n = 0; n < (int)steps[i]; n++, at++) { if (steps[i + 1] is string) { w.Hold(t.AddSeconds(at)); continue; } Alert a = w.Look(t.AddSeconds(at), (View)steps[i + 1]); if (a != Alert.None) all.Add(at + a.ToString()); }
        return string.Join(" ", all);
    }

    static void Eyes()
    {
        Eye e = new Eye(); int blinks = 0, left = 0, right = 0; bool shut = false;
        for (int n = 0; n < 40; n++) e.Tick(.05, EyeMood.Asleep);
        Is(e.Open, 0, "asleep, the eye is closed"); Is(e.Tick(.2, EyeMood.Asleep), false, "asleep, nothing moves");
        for (int n = 0; n < 360; n++)
        {
            e.Tick(.05, EyeMood.Watching);
            if (n > 10) { if (e.Open == 0 && !shut) blinks++; shut = e.Open == 0; if (e.Look < 0) left++; if (e.Look > 0) right++; }
        }
        Is(blinks, 6, "three blinks in nine seconds"); Is(left > 10 && right > 10, true, "looks to both sides");
        int least = 9, light = 0; for (int n = 0; n < 200; n++) { e.Tick(.05, EyeMood.Alarm); if (n > 10) least = Math.Min(least, e.Open); if (e.Bright) light++; }
        Is(least, Eye.Steps, "alarm: wide open"); Is(light > 80 && light < 120, true, "alarm: flashes");
        for (int n = 0; n < 40; n++) e.Tick(.05, EyeMood.Blind); Is(e.Open, 3, "cannot see: half open");
        // The slow clock, while the game is in use, must still show a blink.
        Eye slow = new Eye(); int closed = 0; for (int n = 0; n < 400; n++) { slow.Tick(slow.Busy ? .05 : .2, EyeMood.Watching); if (n > 20 && slow.Open == 0) closed++; } Is(closed > 5, true, "blinks with the slow clock");
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();

    static void Afk()
    {
        DateTime t = new DateTime(2026, 1, 1); AntiAfk a = new AntiAfk();
        Is(a.Due(t.AddHours(1), true), false, "off: never"); Is(a.Next, null, "off: no next click");
        a.Set(t, true, 10);
        Is(a.Due(t.AddSeconds(59), true), false, "not at once"); Is(a.Due(t.AddSeconds(60), true), true, "first after a minute");
        a.Used(t.AddSeconds(60)); Is(a.Due(t.AddSeconds(659), true), false, "not before ten minutes"); Is(a.Due(t.AddSeconds(660), true), true, "after ten minutes");
        Is(a.Due(t.AddSeconds(661), false), false, "waits while the user types"); Is(a.Due(t.AddSeconds(679), false), false, "also after 19 seconds"); Is(a.Due(t.AddSeconds(680), false), true, "but not longer than 20 seconds"); Is(AntiAfk.Patience.TotalSeconds, 20.0, "the window can show the rest");
        a.Used(t.AddSeconds(660)); a.Set(t.AddSeconds(660), true, 3); Is(a.Due(t.AddSeconds(840), true), true, "shorter works at once");
        a.Used(t); a.Set(t, true, 15); a.Used(t); Is(a.Next, t.AddMinutes(15), "longer after the next click");
        a.Set(t, true, 99); a.Used(t); Is(a.Next, t.AddMinutes(18), "never longer than Roblox allows");
        for (int n = 0; n < 2; n++) a.Failed(t); Is(a.Next == t.AddSeconds(10), true, "tries again soon"); a.Failed(t); Is(a.Fails && a.Next == t.AddMinutes(1), true, "after three it rests a minute, so that the game does not keep opening"); a.Used(t); Is(a.Fails, false, "good again");
        a.Set(t, false, 10); Is(a.Due(t.AddHours(1), true), false, "off again");
        a.Set(t, true, 10); a.Used(t); a.Wait(t.AddSeconds(30)); Is(a.Next, t.AddMinutes(10), "a brew does not move a click that is far away");
        a.Wait(t.AddSeconds(900)); Is(a.Due(t.AddSeconds(909), true), false, "not in the ten seconds after a brew"); Is(a.Due(t.AddSeconds(910), true), true, "but then"); Is(a.Due(t.AddSeconds(929), false), false, "and it waits for a quiet moment as always"); Is(a.Due(t.AddSeconds(930), false), true, "for 20 seconds");
        Is(Mouse.Click(IntPtr.Zero, () => true), false, "no game, no click");
    }

    [StructLayout(LayoutKind.Sequential)] struct Placement { public int Size, Flags, Show; public Point Min, Max; public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] static extern bool GetWindowPlacement(IntPtr h, ref Placement p);
    [DllImport("user32.dll")] static extern bool SetWindowPlacement(IntPtr h, ref Placement p);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int process);

    /// <summary>One real click into the pretend game, which was maximized and then minimized. Takes the mouse and the focus for about a second, so watch.sh does it only when asked.</summary>
    static void RealClick()
    {
        using (Process game = Play(5, 0, ""))
        {
            Thread.Sleep(1500); IntPtr h = GameWindow.Find(Game);
            // 7: minimized without the focus. 2: it was maximized before.
            Placement p = new Placement { Size = 44 }; GetWindowPlacement(h, ref p); p.Show = 7; p.Flags = 2; SetWindowPlacement(h, ref p); Thread.Sleep(600);
            IntPtr front = GetForegroundWindow(); int id; GetWindowThreadProcessId(front, out id); string user = ""; try { user = Process.GetProcessById(id).ProcessName; } catch (Exception) { }
            if (user == "RobloxPlayerBeta" || user == "") { Is(false, true, "not done, because the user plays"); game.WaitForExit(); return; }
            Point mouse = Cursor.Position; bool large = false, end = false; Thread look = new Thread(() => { while (!end) { Placement q = new Placement { Size = 44 }; if (GetWindowPlacement(h, ref q) && q.Show == 3) large = true; Thread.Sleep(20); } }); look.Start();
            Stopwatch t = Stopwatch.StartNew(); bool done = Mouse.Click(h, () => true); long took = t.ElapsedMilliseconds;
            Point after = Cursor.Position; IntPtr now = GetForegroundWindow(); end = true; look.Join(); Thread.Sleep(200); game.Refresh();
            Console.WriteLine("click took " + took + " ms, mouse " + mouse + " then " + after);
            Is(done, true, "clicked"); Is(game.MainWindowTitle, "Clicked Right 1", "one right-click arrived"); Is(front != h && now == front, true, "the old window is in front again");
            GetWindowPlacement(h, ref p); Is(large + " " + IsIconic(h) + " " + (p.Flags & 2), "True True 2", "opened maximized, then minimized as before");
            game.WaitForExit();
        }
    }

    // What the reader made of the real game, look by look. The first two are over water, the third is on easy ground, the last goes from Physique to Qi.
    const string Water1 = "+13.7T Qi|+12.1T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13ZLQi|6) +18.7TQi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.5T Qi|+11.3T Qi|+42T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+1B.6TQi|+12.7T Qi|+9.3T Qi|" +
        "+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|-|+9.8T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+11.9T Qi";
    const string Water2 = "+8.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+12.5T Qi|+8.8T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.4T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|" +
        "+10.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+12.6T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi";
    const string Easy = "+41.2T|+41.2T Qi|+41.2T Qi|+41.2T Qi|+41.2T Qi|+41.2T Qi|+41.2T Qi|+41.2T Qi|+41.2T|+41.2T Qi", Change = "+92T Physique|+92T Physique|+92 T Physiqtr|+92T Physique|+92T|-|+33.3T|+41.2T Qi|+41.2T Qi|+41.2T Qi|+41.2T Qi";
    const string Video = "+18 1.Sx|-|+ 184Sx|+1801Sx|+181Sx|+ 184iSX Phys.pe|-|-|-|+3T Qi|+5.5T Qi|+5.5T|+5.5T Qi|-|+5.5T Qi|+5.5T Qi|+5.5T Qi|+5.5T Qi|+5.5T Qi|+4.7T Qi|+5.5T Qi|+5.5T Qi|+5.5T|+5.5T Qi|+5.5T Qi|+5.5T|-|+5.5T Qi|+5.5T Qi|+5.5T Qi|+5.5T Qi|+2.3T|+5.5T Qi|+5.5T Qi|+5.5T|+5.5T|+5.5T Qi|+5.5T|-|-|-|-|-|-|-|-";

    /// <summary>When the newest drop was told, in seconds.</summary>
    static double told;
    /// <summary>So many looks with such lines, one every `every` seconds. Several lines take turns, and "-" is a look without a gain.</summary>
    static string Paced(double every, params object[] steps)
    {
        DateTime t = new DateTime(2026, 1, 1); DropCheck d = new DropCheck(); Steady steady = new Steady(); List<string> all = new List<string>(); int at = 0;
        for (int i = 0; i < steps.Length; i += 2)
        {
            string[] lines = ((string)steps[i + 1]).Split('|');
            for (int n = 0; n < (int)steps[i]; n++, at++)
            {
                string line = lines[n % lines.Length]; if (line == "-") continue;
                steady.Add(line); Drop now = d.Look(t.AddSeconds(at * every), line, steady.Kind);
                if (now != null) { told = at * every; all.Add(now.Kind + " " + now.From + " " + now.To); }
            }
        }
        return string.Join(", ", all);
    }
    static string Fell(params object[] steps) { return Paced(1.2, steps); }

    static void DropRules()
    {
        const string Old = "+41.2T Qi", New = "+13.7T Qi", One = "Qi +41.2T +13.7T";
        Is(Popups.Left("+41.2T Qi", "+20.6T Qi"), .5, "half"); Is(Popups.Left("+1T Qi", "+500B Qi"), .5, "another ending"); Is(Popups.Left("+1Sx Qi", "+500Qa Qi"), .0005, "far apart");
        Is(Popups.Left("+1Sx Qi", "+500Qd Qi"), null, "nobody knows if Qd is the one before Sx"); Is(Popups.Left("+2Qd Qi", "+1Qd Qi"), .5, "the same ending is always fine");
        Is(Fell(100, Old, 100, New), One, "a boost ran out"); Is(told > 120 + 20 && told < 120 + 30, true, "told after 20 to 30 seconds: " + (told - 120));
        Is(Fell(100, "+92T Physique", 100, "+30.7T Physique"), "Physique +92T +30.7T", "the same for Physique"); Is(Fell(100, "+1.1Qa Qi", 100, "+367T Qi"), "Qi +1.1Qa +367T", "also with another ending");
        Is(Paced(4, 60, Old, 40, New), One, "slow looks"); Is(told > 240 + 40 && told < 240 + 70, true, "on a busy PC it takes longer: " + (told - 240));
        for (int n = 4; n < 30; n++) Is(Paced(n / 5.0, 200, Old, 200, New), One, "a look every " + n / 5.0 + " seconds");
        Is(Fell(100, Old, 100, New, 100, "+6.9T Qi"), One + ", Qi +13.7T +6.9T", "a further drop"); Is(Fell(100, Old, 3000, New), One, "told only once");
        Is(Fell(100, New, 100, Old, 100, New), One, "up without a word, then down"); Is(Fell(100, New, 100, Old), "", "up: nothing");
        Is(Fell(100, Old, 100, "+38T Qi"), "", "eight percent less is nothing"); Is(Fell(100, Old, 100, "+38T Qi", 100, "+35T Qi"), "Qi +41.2T +35T", "but small steps add up");
        Is(Fell(100, Old, 15, New, 100, Old), "", "back within the check"); Is(Fell(100, Old, 15, New, 5, Old, 15, New, 100, Old), "", "twice"); Is(Fell(10, Old, 100, New), "", "seen too short to be the normal gain");
        Is(Fell(100, Old, 100, "+41.2T Qi|+13.7T Qi"), "", "both take turns"); Is(Fell(100, Old, 200, "+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+13.7T Qi|+41.2T Qi"), "", "the old one still comes now and then");
        // Pauses.
        Is(Fell(100, Old, 300, "-", 100, Old), "", "a pause of six minutes"); Is(Fell(100, Old, 300, "-", 100, New), One, "it ran out during the pause"); Is(told > 480 + 20 && told < 480 + 30, true, "told when the training goes on: " + (told - 480));
        Is(Fell(100, Old, 5, New, 300, "-", 100, New), One, "or right before it"); Is(Fell(100, Old, 600, "-", 100, New), "", "after twelve minutes the old gain means nothing"); Is(Fell(100, Old, 5, New, 100, "-", 5, New), "", "a pause is no time in which the gain was seen");
        Is(Fell(100, Old, 200, "+13.7T Qi|-|-"), One, "only every third look sees it");
        // From Qi to Physique and back.
        Is(Fell(100, "+92T Physique", 100, Old, 100, "+92T Physique", 100, Old), "", "to and fro"); Is(Fell(100, "+92T Physique", 100, Old, 100, "+92T Physique", 100, New), One, "a drop in between"); Is(Fell(100, "+92T Physique", 300, "+41.2T"), "", "without the word nobody knows what the number is");
        Is(Fell(100, "+92T Physique", 100, "+92T Physique|+41.2T Qi"), "", "the word changes all the time");
        // The reader makes mistakes.
        Is(Fell(100, Old, 40, "+8.7T Qi|+12.1T Qi|+13.4T Qi|+1B Qi|+11.2T Qi", 100, Old), "", "many different wrong numbers"); Is(Fell(100, Old, 16, "+1.2T Qi", 100, Old), "", "the same wrong number for 19 seconds");
        Is(Fell(100, Old, 40, "+1.2T Qi", 100, Old), "", "a lost letter for 48 seconds"); Is(Fell(100, Old, 40, "+11.2T Qi", 100, Old), "", "a wrong letter for 48 seconds"); Is(Fell(100, "+30T Qi", 100, "+20T Qi"), "Qi +30T +20T", "but it can be true"); Is(told > 120 + 50 && told < 120 + 75, true, "that takes a minute: " + (told - 120));
        Is(Fell(100, Old, 200, "+01.2T Qi|+13.7T Qi"), "", "every second look is not clear"); Is(Fell(100, New, 12, "+42T Qi", 100, New), "", "wrong and larger for a while");
        Is(Fell(100, New, 40, "+18.7T Qi", 100, New), "", "a wrong letter that makes it larger, for 48 seconds"); Is(Fell(100, "+20T Qi", 100, "+30T Qi", 100, "+10T Qi"), "Qi +30T +10T", "but that can be true as well");
        // The readings of the real game.
        foreach (string s in new[] { Water1, Water2, Easy, Change, Video }) Is(Fell(1000, s), "", "recorded: " + s.Substring(0, 20));
        Is(Fell(100, Easy, 200, Water1), One, "recorded: a boost ran out over water"); Is(Fell(100, Easy, 200, Water2), One, "recorded: another"); Console.WriteLine("over water it takes " + (told - 120).ToString("0") + " seconds"); Is(Fell(200, Water1, 200, Easy, 200, Water2), One, "recorded: up and down"); Is(Fell(200, Water1, 200, Water2, 200, Water1), "", "recorded: one place after the other");
        // The same mistakes in every order, for 40 hours. And at their worst: more than half of all looks are wrong.
        Random dice = new Random(7); string[] seen = (Water1 + "|" + Water2).Split('|'), wrong = seen.Where(l => l != New).ToArray();
        Is(Fell(120000, string.Join("|", Enumerable.Range(0, 120000).Select(_ => seen[dice.Next(seen.Length)]))), "", "40 hours over water");
        Is(Fell(30000, string.Join("|", Enumerable.Range(0, 30000).Select(_ => dice.Next(100) < 45 ? New : wrong[dice.Next(wrong.Length)]))), "", "ten hours, most looks are wrong");
        // Bad stretches of up to 20 looks with one wrong number, and good ones between them.
        Is(Fell(30000, string.Join("|", Enumerable.Range(0, 1000).SelectMany(_ => { string bad = wrong[dice.Next(wrong.Length)]; return Enumerable.Repeat(New, 20).Concat(Enumerable.Repeat(bad, 1 + dice.Next(18))); }))), "", "a thousand bad stretches");
        // The message.
        Func<double, string> says = left => Sender.About(left); Is(says(.332), "about a third of before", "a third"); Is(says(.5), "about half of before", "half"); Is(says(.67) + says(.25) + says(.2) + says(.1), "about two thirds of beforeabout a quarter of beforeabout a fifth of beforeabout a tenth of before", "more words"); Is(says(.88), "about 88% of before", "in percent"); Is(says(.0003), "less than 1% of before", "nearly nothing");
        string m = Sender.Fell(new Drop { Kind = "Qi", From = "+41.2T", To = "+13.7T", Left = .3325 }, "42"); Is(m.Contains("<@42>") && m.Contains("\"title\":\"📉 Qi Gain Dropped\"") && m.Contains("\"description\":\"From **+41.2T** to **+13.7T**, about a third of before. A boost or pill may have run out.\""), true, "the message: " + m);
    }

    static void VisitRules()
    {
        IntPtr game = (IntPtr)5, other = (IntPtr)6, none = IntPtr.Zero, front = other; DateTime t = new DateTime(2026, 1, 1); Visit v = new Visit(); Func<double, bool> on = s => v.On(t.AddSeconds(s), () => front);
        Is(on(0), false, "no visit"); v.Begin(game, other); Is(on(0), true, "before the game is in front"); front = game; Is(on(60), true, "for as long as the click takes"); front = other; Is(on(60), true, "until it is over"); front = game;
        v.End(t.AddSeconds(60)); Is(on(60) && on(62.9), true, "the game is still in front"); front = other; Is(on(62.9), false, "it is not any more"); front = game; Is(on(62.95), false, "in front again: that is the user");
        v.Begin(game, other); v.End(t); Is(on(2.9), true, "it stays in front"); Is(on(3), false, "that counts for three seconds"); Is(on(1), false, "and never again");
        v.Begin(game, other); v.End(t); Is(on(-3600), false, "the clock was set back"); v.Begin(game, none); v.End(t); Is(on(1), true, "no window was in front before"); front = none; Is(on(1), false, "nor after it");
        front = game; v.Begin(game, game); Is(on(0), true, "in front before the click"); v.End(t); Is(on(0), false, "then it is over with the click");
        v.End(t); Is(on(0), false, "an end without a visit");
    }

    static void Rules()
    {
        Eyes(); Afk(); DropRules(); VisitRules();
        Is(Play(30, 600, View.Gain), "", "no alert while cultivating");
        Is(Play(30, 60, View.Gain, 29, View.NoGain, 60, View.Gain), "", "a short break is fine");
        Is(Play(30, 60, View.Gain, 60, View.NoGain, 10, View.Gain), "89Stopped 121Back", "stop and back");
        Is(Play(30, 60, View.Gain, 40, View.Closed), "89Closed", "game closed");
        Is(Play(30, 60, View.Gain, 40, View.Minimized), "89Minimized", "minimized");
        Is(Play(30, 60, View.NoGain), "30Stopped", "never started");
        Is(Play(30, 60, View.Gain, 3600, View.NoGain), "89Stopped 389Stopped 689Stopped 989Stopped", "three reminders, then quiet");
        Is(Play(30, 60, View.Gain, 60, View.NoGain, 1, View.Gain, 30, View.NoGain), "89Stopped", "one misread look does not count as back");
        Is(Play(30, 60, View.Gain, 20, View.NoGain, 1, View.Gain, 20, View.NoGain), "89Stopped", "one misread look long before does not hold the alert back");
        Is(Play(30, 60, View.Gain, 28, View.NoGain, 1, View.Gain, 20, View.NoGain), "93Stopped", "one misread look delays the alert only until five looks are empty"); Is(Play(30, 60, View.Gain, 30, View.NoGain, 1, View.Gain, 330, View.NoGain), "89Stopped 389Stopped", "after the alert it changes nothing");
        // Looks that take four seconds, as on a busy PC. Each letter is one look: g a gain, n none, m minimized, k no gain and the reason is known.
        Func<string, string> slow = looks => { DateTime t = new DateTime(2026, 1, 1); Watch w = new Watch(t, TimeSpan.FromSeconds(15)); string all = ""; for (int n = 0; n < looks.Length; n++) { Alert a = w.Look(t.AddSeconds(4 * n), looks[n] == 'g' ? View.Gain : looks[n] == 'm' ? View.Minimized : View.NoGain, looks[n] == 'k'); if (a != Alert.None) all += n + a.ToString() + " "; } return all.Trim(); };
        Is(slow("gggnnnnggnnnngg"), "", "four empty looks in a row never count, also after more than the time"); Is(slow("gggnnnnnnn"), "7Stopped", "the fifth does"); Is(slow("gggnnnngnnnnnn"), "12Stopped", "one gain in between starts the count again");
        Is(slow("gggmmmmm"), "6Minimized", "minimized: only the time counts"); Is(slow("gggkkkkk"), "6Stopped", "a lost connection: only the time counts"); Is(slow("gggnnnmnnnngg"), "6Minimized 12Back", "minimized in between");
        Is(Play(30, 60, View.Gain, 60, View.NoGain, 3600, "hold", 10, View.Gain), "89Stopped", "alchemy after an alert: no reminders, and no word that it is over");
        Is(Play(30, 60, View.Gain, 25, View.NoGain, 600, "hold", 29, View.NoGain, 5, View.Gain), "", "the time starts new after alchemy"); Is(Play(30, 60, View.Gain, 600, "hold", 40, View.NoGain), "689Stopped", "and then it counts");
        Is(Play(30, 60, View.Gain, 600, "hold", 40, View.Closed), "689Closed", "closed while alchemy is on"); Is(Play(30, 60, "hold", 1, View.Gain, 5, "hold", 1, View.Gain, 40, View.NoGain), "95Stopped", "a misread look before does not count after");
        Watch real = new Watch(new DateTime(2026, 1, 1), TimeSpan.FromSeconds(30)); real.Hold(new DateTime(2026, 1, 2)); Is(real.LastGain.Day + " " + real.Since.Day, "1 2", "the last real gain is still known");
        LossCheck loss = new LossCheck(); int looked = 0; for (int n = 0; n < 600; n++) if (loss.Due(new DateTime(2026, 1, 1).AddSeconds(n), false)) looked++; Is(looked, 20, "twice a minute");
        loss.Saw(true); Is(loss.Maybe && !loss.Sure, true, "one look is not sure"); loss.Saw(false); loss.Saw(true); Is(loss.Sure, false, "not twice in a row"); loss.Saw(true); Is(loss.Sure, true, "twice in a row");
        foreach (string s in new[] { "Disconnected Lost connection to the game server, please reconnect (Error Code: 277) Leave Reconnect", "DISCONNECTED Leave Reconnect" }) Is(Popups.IsKicked(s), true, s);
        foreach (string s in new[] { "Bob: i got disconnected", "disconnected, disconnected", "error code?", "" }) Is(Popups.IsKicked(s), false, s);

        foreach (string s in new[] { "+34.2Sx Qi", "+3A.2Sx Qi", "+34.2SX\u2022Qiv", "+34 2Sx-Qiv", "+34.2SXlOi", "+44.4SXAQi", "-i 2Sx.Qi", "+120K Physique", "+104.6Sx \u2022Physique", "+ 10416Sx 'Physique", "+125 5SX Rhysique", "+1.5Oc Physique", "+22.6Sx", "1.2T Qi", "+01.2T Qi", "+01.2r Qi", "+23.81' Qi" }) Is(Popups.IsGain(s), true, s);
        foreach (string s in new[] { "Drops +", "True Immortal 100%", "Returns in 15:25", "Summon now 149", "+1 Jade", "+2 Spirit Stone", "+1 Token", "+3 Demon Core", "Loose Immortal", "Project Soul", "231.3Oc/231.3Oc", "+1 Beast Core", "+25% Physique", "2x Physique", "a ay: x2 Physique", "Server 2x Physique", "1.5x Physique gain for everyone in this", "9.1 x Physique gain", "+25% Qi, +50% Physique, +15% Drop Luck", "+251, Qi. +50%, Physique. +1 l)rop IIICk..", "Physique x250M", "Qi Gain 100K", "" }) Is(Popups.IsGain(s), false, s);
        Is(Popups.Kind("+138SX Phvsiquc") + Popups.Kind("+34.2SX�Qiv") + Popups.Kind("+188Sx") + Popups.Kind("+ 135SX l'hssi("), "PhysiqueQiPhysique", "kind");
        foreach (string[] p in new[] {
            new[] { "6) +34.2Sx Qi t", "+34.2Sx Qi" }, new[] { "+5.5TQi", "+5.5T Qi" }, new[] { "S +5.5T Qi", "+5.5T Qi" }, new[] { "+1.48SX Phvsiquc.", "+1.48Sx Physique" }, new[] { "+ 138Sx Physique", "+138Sx Physique" },
            new[] { "+91.9SX Phy*que", "+91.9Sx Physique" }, new[] { "+551 9SX Physiqtr", "+551.9Sx Physique" }, new[] { "+92SxPhysique", "+92Sx Physique" }, new[] { "+92SX 'Physique", "+92Sx Physique" }, new[] { "+3A.2Sx Qi", null }, new[] { "+ 10416Sx 'Physique", null }, new[] { "+188,Sx", null },
            // A thin 4 that was read as 0, or not at all.
            new[] { "+41.2T Qi", "+41.2T Qi" }, new[] { "+01.2T Qi", null }, new[] { "+0.2T Qi", null }, new[] { "1.2T Qi", null }, new[] { ".2T Qi", null }, new[] { "+.2T Qi", null }, new[] { "+ 1.2T Qi", null }, new[] { "01.2TQi", null }, new[] { "+92 T Physiqr", "+92T Physique" }, new[] { "+100.5T Qi", "+100.5T Qi" }, new[] { "+ 137.8Sx Physique", "+137.8Sx Physique" } })
            Is(Popups.Exact(p[0], null), p[1], "exact: " + p[0]);
        Is(Popups.Exact("+188,Sx", "Physique"), "+188Sx Physique", "only the number, but it is known what");
        Steady steady = new Steady(); Is(steady.Gain, null, "nothing yet");
        steady.Add("+9ZSx Physiqtr"); Is(steady.Gain + steady.Kind, "Physique", "seen, but no clear number");
        foreach (string l in new[] { "+5.5TQi", "+5.5TQi", "+5.5To", "+53TQi" }) steady.Add(l);
        Is(steady.Gain, "+5.5T Qi", "one wrong digit does not show"); foreach (string l in new[] { "+6TQi", "+6TQi", "+6TQi", "+6TQi" }) steady.Add(l); Is(steady.Gain, "+6T Qi", "a new gain shows soon");
        steady.Add("+92SX Physique"); Is(steady.Gain + steady.Kind, "+6T QiQi", "one look with the other word does not count"); steady.Add("+92SX Physique"); Is(steady.Gain + steady.Kind, "+92Sx PhysiquePhysique", "from Qi to Physique");
        // Each letter is one look: r right, w wrong, z not clear, others are gains that still grow.
        Func<string, string> shown = looks => { Steady one = new Steady(); string all = ""; foreach (char c in looks) { one.Add(c == 'r' ? "+41.2T Qi" : c == 'w' ? "+112 T Qi" : c == 'z' ? "+01.2T Qi" : "+" + (c - 'a' + 20) + ".8T Qi"); all += one.Gain == null ? "-" : one.Gain == "+41.2T Qi" ? "r" : one.Gain == "+112T Qi" ? "W" : "?"; } return all; };
        Is(shown("rrwrzrwr"), "-rrrrrrr", "one wrong look among right ones is never shown"); Is(shown("wrr"), "--r", "also when it is the first"); Is(shown("rrzzzzwzzzzzzzzwzzzz"), "-" + new string('r', 19), "the last good one stays");
        Is(shown("rrrzzzzzzzzwwzzzwz"), "-" + new string('r', 17), "wrong twice in a row while nothing else is clear"); Is(shown("rrrwwrwr").Contains("W"), false, "not more often than the right one");
        Is(shown("wwrrrr"), "-WWWWr", "wrong from the start, but not for long"); Is(shown("wzzzzzzzzw"), "----------", "twice, but far apart"); Is(shown("abcrr"), "----r", "a gain that still grows is not shown"); Is(shown("rrarbrcr"), "-rrrrrrr", "nor later");
        Is(Cultivation.Webhook.IsLink("https://discord.com/api/webhooks/123/ab_c-D"), true, "link"); Is(Cultivation.Webhook.IsLink("https://discord.com.evil.test/api/webhooks/123/abc"), false, "other site");
        Is(Cultivation.Webhook.IsLink("https://discord.com/channels/1/2"), false, "channel link"); Is(Cultivation.Webhook.IsLink("https://discord.com/api/webhooks/123/abc\n"), false, "the same rule as for the pill cards");
        Is(Cultivation.Webhook.Body("a", "b", 1, ""), "{\"username\":\"Dao Protector\",\"allowed_mentions\":{\"parse\":[]},\"embeds\":[{\"title\":\"a\",\"description\":\"b\",\"color\":1}]}", "body");
        Is(Cultivation.Webhook.WithPicture(Cultivation.Webhook.Body("a", "b", 1, ""), "c"), "{\"username\":\"Dao Protector\",\"allowed_mentions\":{\"parse\":[]},\"embeds\":[{\"title\":\"a\",\"description\":\"b\",\"color\":1,\"image\":{\"url\":\"attachment://game.jpg\"},\"footer\":{\"text\":\"c\"}}]}", "body with a picture");
        using (Bitmap wide = new Bitmap(1920, 1040)) using (Bitmap b = new Bitmap(new MemoryStream(Shot.Of(wide, null).Jpeg))) Is(b.Size, new Size(1280, 693), "the picture is made smaller");
        using (Bitmap small = new Bitmap(800, 600)) using (Bitmap b = new Bitmap(new MemoryStream(Shot.Of(small, null).Jpeg))) Is(b.Size, new Size(800, 600), "a small one stays");
        Is(Shot.Now("NoSuchGame"), null, "no game, no picture");
    }

    /// <summary>`want`: every picture in the folder shows a gain, or none does.</summary>
    static void Pictures(string folder, bool want)
    {
        Reader r = new Reader();
        string[] files = Directory.GetFiles(folder, "*.png");
        List<string> wrong = new List<string>();
        Stopwatch t = Stopwatch.StartNew();
        foreach (string f in files) using (Bitmap b = new Bitmap(f)) { string s = r.FindGain(b); if (s != null != want) wrong.Add(Path.GetFileName(f) + " " + s); }
        Console.WriteLine(Path.GetFileName(folder) + ": " + (files.Length - wrong.Count) + " of " + files.Length + " right, " + t.ElapsedMilliseconds / files.Length + " ms each. Wrong: " + string.Join(", ", wrong));
        Is(wrong.Count <= (want ? files.Length / (folder.EndsWith("far") ? 2 : 10) : 0), true, folder);
    }

    static readonly string Game = "PretendGame" + Process.GetCurrentProcess().Id;
    static string Copy()
    {
        string me = typeof(WatchTest).Assembly.Location, to = Path.Combine(Path.GetDirectoryName(me), Game + ".exe");
        File.Copy(me, to, true);
        return to;
    }

    /// <summary>`answer`: what the pretend Discord says to a message, as a status number. Gives the messages it took.</summary>
    /// <summary>All that came to the pretend Discord, byte by byte.</summary>
    static readonly List<byte[]> Got = new List<byte[]>();
    /// <summary>The picture in a message, or null.</summary>
    static Bitmap PictureIn(byte[] all)
    {
        string s = Encoding.GetEncoding(28591).GetString(all); int at = s.IndexOf("filename=\"game.jpg\""); if (at < 0) return null;
        at = s.IndexOf("\r\n\r\n", at) + 4; int end = s.LastIndexOf("\r\n--");
        return new Bitmap(new MemoryStream(all, at, end - at));
    }
    static string Whole(string lost, int gain, int quiet, int seconds, Func<string, int> answer, List<string> shown)
    {
        int port = 40000 + Process.GetCurrentProcess().Id % 9000;
        HttpListener web = new HttpListener(); web.Prefixes.Add("http://localhost:" + port + "/"); web.Start();
        List<string> got = new List<string>();
        ThreadPool.QueueUserWorkItem(_ => { try { while (true) { var c = web.GetContext(); using (var m = new MemoryStream()) { c.Request.InputStream.CopyTo(m); byte[] all = m.ToArray(); string b = Encoding.UTF8.GetString(all); lock (Got) Got.Add(all); int code = answer(b); c.Response.StatusCode = code; if (code == 204) lock (got) got.Add(b); } c.Response.Close(); } } catch (Exception) { } });
        using (Process game = Process.Start(new ProcessStartInfo(Copy(), "game " + gain + " " + quiet + " \"" + lost + "\"") { UseShellExecute = false, CreateNoWindow = true }))
        {
            Thread.Sleep(1500);
            using (Watcher w = new Watcher(Game) { Link = "http://localhost:" + port + "/", Ping = "42", Seconds = seconds })
            {
                State before = null; Action note = () => { State now = w.Now; if (now != null && now != before) { before = now; shown.Add(now.Text); } };
                w.On = true; Until(50, () => { note(); return game.HasExited; }); Until(seconds + 4, () => { note(); return false; });
            }
        }
        web.Stop();
        lock (got) return string.Join(" | ", got.Select(b => (b.Contains("<@42>") ? "ping " : "quiet ") + System.Text.RegularExpressions.Regex.Match(b, "\"title\":\"([^\"]*)\"").Groups[1].Value));
    }

    // ---- The watch as the window uses it, with a pretend Discord in memory

    static readonly List<string> Sent = new List<string>();
    /// <summary>What the pretend Discord says. Null: it took the message.</summary>
    static volatile string reply;
    static string Take(string link, string body, Shot shot)
    {
        lock (Sent) Sent.Add(link + " " + Short(body) + (shot == null ? " without a picture" : ""));
        return reply;
    }
    static string All { get { lock (Sent) return string.Join(" | ", Sent); } }
    static int Count { get { lock (Sent) return Sent.Count; } }
    static string Short(string body)
    {
        var ping = System.Text.RegularExpressions.Regex.Match(body, "<@(\\d+)>");
        return (ping.Success ? ping.Groups[1].Value : "quiet") + " " + System.Text.RegularExpressions.Regex.Match(body, "\"title\":\"([^\"]*)\"").Groups[1].Value;
    }
    static bool Until(double seconds, Func<bool> what)
    {
        for (Stopwatch t = Stopwatch.StartNew(); t.Elapsed.TotalSeconds < seconds; Thread.Sleep(50)) if (what()) return true;
        return false;
    }
    static Process Play(int gain, int quiet, string lost, bool far = false)
    {
        Process p = Process.Start(new ProcessStartInfo(Copy(), "game " + gain + " " + quiet + " \"" + lost + "\"" + (far ? " far" : "")) { UseShellExecute = false, CreateNoWindow = true });
        Until(10, () => GameWindow.Find(Game) != IntPtr.Zero);
        return p;
    }
    static double Ago(DateTime t) { return (DateTime.Now - t).TotalSeconds; }
    static State Now(Watcher w) { return w.Now ?? new State(); }
    static string Look(Watcher w) { State s = Now(w); return s.Text + " " + s.View + (s.Held ? " held" : "") + (s.Alarm ? " alarm" : ""); }

    /// <summary>Alchemy goes on, off and on again while the gains are missing.</summary>
    static void Alchemy()
    {
        bool alchemy = false;
        using (Process game = Play(6, 26, "")) using (Watcher w = new Watcher(Game, Take) { Link = "L", Ping = "42", Seconds = 5, Alchemy = () => alchemy })
        {
            Stopwatch t = Stopwatch.StartNew(); w.On = true;
            Is(Until(24, () => Count == 1), true, "an alert before alchemy"); Until(3, () => Now(w).Alerted);
            alchemy = true; Is(Until(5, () => Now(w).Held), true, "held");
            for (; t.Elapsed.TotalSeconds < 18; Thread.Sleep(200)) if (Look(w) != "Paused while alchemy is on. NoGain held" || Ago(Now(w).LastGain) > 3) { Is(Look(w) + Ago(Now(w).LastGain), "", "paused the whole time"); break; }
            DateTime off = DateTime.Now; alchemy = false; Is(Until(8, () => w.Now != null && !w.Now.Held), true, "not held any more"); Is(Now(w).Text.StartsWith("No gain seen for"), true, "the time runs again: " + Now(w).Text);
            Thread.Sleep(500); Is(!Now(w).Alerted && Now(w).LastGain > off.AddSeconds(-3), true, "the time started new: " + Look(w)); alchemy = true;
            Until(40 - t.Elapsed.TotalSeconds, () => t.Elapsed.TotalSeconds > 33); alchemy = false;
            Is(Until(4, () => Now(w).Seen), true, "sees gains again"); alchemy = true;
            game.WaitForExit(); Is(Until(4, () => Now(w).View == View.Closed), true, "sees that it is closed"); Is(Now(w).Held, false, "closed: not held");
            Until(8, () => Count == 2); Is(All, "L 42 ⚠️ You Stopped Cultivating | L 42 ❌ Roblox Is Closed", "alchemy: what came");
            Until(3, () => Now(w).Text.EndsWith("Alert sent.")); Is(Look(w), "Roblox is not open. Alert sent. Closed alarm", "closed while alchemy is on");
        }
    }

    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int how);
    /// <summary>The game is minimized, then alchemy is no reason to keep quiet.</summary>
    static void Minimized()
    {
        using (Process game = Play(1, 22, "")) using (Watcher w = new Watcher(Game, Take) { Link = "L", Ping = "42", Seconds = 5, Alchemy = () => true })
        {
            w.On = true; Is(Until(8, () => Now(w).Held), true, "held from the start"); Thread.Sleep(7000); Is(Count, 0, "quiet while it is visible");
            // 7: minimized without giving the focus to anybody.
            ShowWindow(GameWindow.Find(Game), 7); Stopwatch t = Stopwatch.StartNew(); Is(Until(3, () => Now(w).View == View.Minimized), true, "sees that it is minimized"); Is(Now(w).Held, false, "minimized: not held");
            Until(9, () => Count == 1); Is(t.Elapsed.TotalSeconds > 3, true, "not at once"); Is(All, "L 42 🙈 I Cannot See the Game", "minimized: what came");
            w.On = false; game.WaitForExit();
        }
    }

    /// <summary>A minimized game is opened for the click. The click itself is refused at the last moment, so this takes neither the mouse nor the focus, and the game is far off the screen.</summary>
    static void Opens()
    {
        int tries = 0; bool front = false, open = false, end = false; Func<IntPtr, Func<bool>, bool> click = (h, wanted) => { tries++; int asked = 0; return Mouse.Click(h, () => ++asked < 2 && wanted()); };
        using (Process game = Play(20, 0, "", true)) using (Watcher w = new Watcher(Game, Take, click) { Link = "L", Ping = "42", Seconds = 5 })
        {
            IntPtr h = GameWindow.Find(Game); Is(Mouse.Click(h, () => false), false, "refused"); Is(IsIconic(h), false, "a game that is open stays open");
            ShowWindow(h, 7); w.KeepAwake(true, 10); w.On = true; Is(Until(8, () => Now(w).View == View.Minimized), true, "minimized");
            Thread look = new Thread(() => { while (!end) { if (GetForegroundWindow() == h) front = true; if (!IsIconic(h)) open = true; Thread.Sleep(5); } }); look.Start();
            string odd = ""; Action<double> watch = s => Until(s, () => { State n = Now(w); if (n.View != View.Minimized || n.Seen || n.Text.Contains("Cultivating")) odd = Look(w); return false; });
            Action due = () => Next(w, -61);
            due(); watch(4); Is(tries, 1, "a minimized game is clicked"); Is(open, true, "it was opened for that"); Is(IsIconic(h), true, "and is minimized again, also when the click fails");
            Is((w.NextClick.Value - DateTime.Now).TotalSeconds > 4, true, "a refused click comes later"); Is(Count <= 1, true, "no alert too much");
            watch(5); due(); watch(4); Is(tries, 2, "again"); Is(IsIconic(h), true, "minimized again"); end = true; look.Join();
            Is(front, false, "refused before it came to the front"); Is(odd, "", "the watch never took it for open"); Is(All, "L 42 🙈 I Cannot See the Game without a picture", "one alert as always, and no word that it is back");
            w.On = false; game.WaitForExit();
        }
    }
    /// <summary>As if the next click was due in so many seconds.</summary>
    static void Next(Watcher w, int seconds)
    {
        var own = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        typeof(AntiAfk).GetField("next", own).SetValue(((Runner)typeof(Watcher).GetField("runner", own).GetValue(w)).Afk, DateTime.Now.AddSeconds(seconds));
    }

    /// <summary>The connection is gone while alchemy is on. That is looked for twice a minute.</summary>
    static void Lost()
    {
        LossCheck c = new LossCheck(); DateTime at = new DateTime(2026, 1, 1); Func<int, bool, bool> due = (s, brews) => c.Due(at.AddSeconds(s), brews);
        Is(due(0, true) || due(100, true), false, "no reading of the whole picture during a brew"); Is(due(101, false), true, "right after it"); Is(due(130, false), false, "then every 30 seconds"); Is(due(131, false), true, "again");
        Is(due(200, true) || due(280, true), false, "the next brew"); Is(due(282, true), true, "but a brew that never ends can be a lost connection"); Is(due(290, true) || due(311, true), false, "and not at once again");
        using (Process game = Play(0, 48, "Disconnected (Error Code: 277) Reconnect")) using (Watcher w = new Watcher(Game, Take) { Link = "L", Ping = "42", Seconds = 5, Alchemy = () => true })
        {
            Stopwatch t = Stopwatch.StartNew(); w.On = true; Is(Until(8, () => Now(w).Held), true, "one look is not sure");
            string odd = ""; Until(42, () => { State s = Now(w); if (s.Hidden || !s.Held && !s.Text.StartsWith("Roblox lost")) odd = Look(w); return Count > 0; }); Is(odd, "", "nothing else on the way");
            Is(t.Elapsed.TotalSeconds > 29 && t.Elapsed.TotalSeconds < 38, true, "the second look decides, after " + t.Elapsed.TotalSeconds.ToString("0.0") + " seconds"); Is(All, "L 42 🔌 Roblox Disconnected", "disconnected: what came");
            Until(3, () => Now(w).Text.EndsWith("Alert sent.")); Is(Look(w), "Roblox lost its connection. Alert sent. NoGain alarm", "disconnected while alchemy is on");
            w.On = false; game.WaitForExit();
        }
    }

    /// <summary>The link and the ping change in the middle. After Stop nothing more is sent.</summary>
    static void Links()
    {
        using (Process game = Play(0, 42, "")) using (Watcher w = new Watcher(Game, Take) { Seconds = 3 })
        {
            Is(w.On || w.Now != null || w.NextClick != null || w.Link + w.Ping != "", false, "nothing before the start"); Is(w.Test(), "Paste your webhook link first.", "no test without a link");
            w.On = true; Is(Until(20, () => Now(w).Alerted), true, "alert without a link"); Is(Look(w), "Not cultivating. The alert shows only here, nothing is sent to Discord. NoGain alarm", "says that nothing is sent"); Is(Count, 0, "nothing is sent");
            w.Ping = "77"; w.Link = "L2"; Is(Until(2, () => Count == 1), true, "a new link gets the open alert at once"); Is(All, "L2 77 ⚠️ You Stopped Cultivating", "link and ping of now"); Until(8, () => Now(w).Text.EndsWith("sent.")); Is(Now(w).Text, "Not cultivating. Alert sent.", "sent");
            w.Link = "L3"; Thread.Sleep(1500); Is(Count, 1, "an alert that arrived is not sent again"); w.Ping = "";
            Is(w.Test(), "", "the test arrives"); Is(All.EndsWith("| L3 quiet 🔔 Test"), true, "the test: " + All); reply = "Bad link."; Is(w.Test(), "Bad link.", "the test says what is wrong");
            w.On = false; Is(w.On || w.Now != null, false, "off"); lock (Sent) Sent.Clear();
            w.On = true; Is(Until(20, () => Count == 1), true, "a new session has a new alert"); Until(8, () => Now(w).Text.EndsWith("link.")); Is(Now(w).Text, "Not cultivating. Bad link.", "says why it did not arrive");
            w.Link = "L4"; Is(Until(2, () => Count == 2), true, "a better link is tried at once"); w.Link = ""; Is(Until(8, () => Now(w).Text.Contains("shows only here")), true, "without a link again");
            w.Link = "L5"; Is(Until(2, () => Count == 3), true, "tried again"); w.On = false; Thread.Sleep(17000);
            Is(All, "L3 quiet ⚠️ You Stopped Cultivating | L4 quiet ⚠️ You Stopped Cultivating | L5 quiet ⚠️ You Stopped Cultivating", "after Stop nothing is tried again"); Is(w.Now, null, "after Stop nothing is shown");
            w.On = true; w.Dispose(); w.On = true; Is(w.On || w.Now != null, false, "nothing after the end");
            if (!game.HasExited) game.WaitForExit();
        }
    }

    /// <summary>The clicks are only counted here. The mouse is never touched.</summary>
    static void Brews()
    {
        bool brewing = true, opens = false; int clicks = 0, asked = 0;
        Func<IntPtr, Func<bool>, bool> click = (h, wanted) => { asked++; if (opens) brewing = true; if (!wanted()) return false; clicks++; return true; };
        using (Process game = Play(25, 0, "")) using (Watcher w = new Watcher(Game, Take, click) { Link = "L", Seconds = 60, Brewing = () => brewing })
        {
            // Due so long ago that it does not wait for a quiet moment any more.
            Action due = () => Next(w, -61);
            Func<double> left = () => w.NextClick == null ? -1 : (w.NextClick.Value - DateTime.Now).TotalSeconds;
            w.KeepAwake(true, 10); Is(w.NextClick, null, "no click before the start"); w.On = true; Is(left() > 55 && left() <= 60, true, "first click after a minute");
            Is(Until(8, () => w.Now != null), true, "looks"); due(); Thread.Sleep(5000); Is(asked, 0, "no click during a brew"); Is(left() > 7 && left() <= 10, true, "the click waits: " + left());
            brewing = false; Stopwatch t = Stopwatch.StartNew(); Until(9.9, () => asked > 0); Is(asked, 0, "none in the ten seconds after it"); due(); Is(Until(4, () => clicks == 1), true, "then it comes"); Is(Until(2, () => left() > 590), true, "the next one in ten minutes: " + left());
            opens = true; due(); Is(Until(4, () => asked == 2), true, "tries"); Until(2, () => left() > 0); Is(clicks, 1, "a brew that opens at the last moment stops it"); Is(left() > 7 && !Now(w).ClickFails, true, "and it waits");
            w.KeepAwake(false, 10); Is(w.NextClick, null, "switched off at once"); w.KeepAwake(true, 5); Is(left() > 55, true, "switched on in the middle"); w.On = false; Is(w.NextClick, null, "none after Stop");
            game.WaitForExit();
        }
    }

    /// <summary>The gain gets smaller, and soon after that nothing comes any more. Discord hangs on the small news, and the large one must still arrive at once.</summary>
    static void Dropping()
    {
        DropCheck.Time = 6; Runner.Again = 2000; int tries = 0; bool picture = false; ManualResetEvent go = new ManualResetEvent(false);
        Func<string, string, Shot, string> slow = (link, body, shot) => { if (body.Contains("Dropped") && ++tries == 1) { picture = shot != null; go.WaitOne(30000); return "Busy."; } return Take(link, body, shot); };
        using (Process game = Process.Start(new ProcessStartInfo(Copy(), "game 11 0 \"\" near \"+92.4T Qi\" \"+41.2T Qi\" \"+13.7T Qi\"") { UseShellExecute = false, CreateNoWindow = true }))
        using (Watcher w = new Watcher(Game, slow) { Link = "L", Ping = "42", Seconds = 5 })
        {
            Is(w.Drops, true, "on at first"); w.Drops = false; Until(10, () => GameWindow.Find(Game) != IntPtr.Zero); w.On = true;
            string odd = ""; Until(30, () => { if (Now(w).Dropped != null || Now(w).Alerts > 0) odd = Look(w); return Now(w).Gain == "+13.7T Qi"; }); Is(odd + tries, "0", "switched off: the first drop is not told"); w.Drops = true;
            Is(Until(12, () => Now(w).Dropped != null), true, "sees the second drop: " + Look(w)); State s = Now(w); Is(s.Dropped, "Qi gain dropped from +41.2T to +13.7T.", "what the window can show"); Is(s.Text, "Cultivating: +13.7T Qi. It was +41.2T before.", "the text"); Is(s.Good && !s.Alarm && s.Alerts == 1, true, "no alarm");
            Until(1, () => tries == 1); w.Drops = false; Is(Until(4, () => Now(w).Dropped == null), true, "switched off at once"); w.Drops = true;
            Is(Until(20, () => Count == 1), true, "the other alert does not wait"); Is(All, "L 42 ⚠️ You Stopped Cultivating", "what came first"); Is(tries, 1, "the small one still hangs"); Is(picture, true, "it has a picture");
            Until(3, () => Now(w).Text.EndsWith("Alert sent.")); Is(Look(w), "Not cultivating. Alert sent. NoGain alarm", "the window tells about the more important one");
            // Alchemy takes the large one back, and leaves the processor to the other tests.
            w.Alchemy = () => true; Is(Until(4, () => Now(w).Held), true, "alchemy goes on"); go.Set(); Is(Until(18, () => Count == 2), true, "and it comes later, at the second try"); Is(All, "L 42 ⚠️ You Stopped Cultivating | L 42 📉 Qi Gain Dropped", "both came");
            w.On = false; game.Kill(); game.WaitForExit();
        }
    }

    /// <summary>While Anti AFK is in the game, everybody can know that it is not the user. The click is only pretended, so the game is never in front.</summary>
    static void Visiting()
    {
        bool during = false, fails = false, hangs = false; int clicks = 0; Watcher w = null; ManualResetEvent go = new ManualResetEvent(false);
        Func<IntPtr, Func<bool>, bool> click = (h, wanted) => { during = w.Visiting; clicks++; if (hangs) go.WaitOne(10000); if (fails) throw new Exception("Bad luck."); return true; };
        using (Process game = Play(20, 0, "", true))
        {
            w = new Watcher(Game, Take, click) { Seconds = 60 }; w.KeepAwake(true, 10); Is(w.Visiting, false, "nothing before the start");
            Action start = () => { during = false; clicks = 0; go.Reset(); w.On = true; Until(8, () => w.Now != null); Is(w.Visiting, false, "a look is no visit"); Next(w, -61); Is(Until(5, () => clicks == 1), true, "clicks"); Is(during, true, "true during the click"); };
            start(); Is(Until(1, () => !w.Visiting), true, "over after the click"); w.On = false;
            hangs = true; start(); Is(w.Visiting, true, "as long as the click takes"); w.On = false; Is(w.Visiting, true, "Stop in the middle: the game is still in front"); go.Set(); Is(Until(1, () => !w.Visiting), true, "over with the click, also after Stop");
            hangs = false; fails = true; start(); Is(Until(1, () => !w.Visiting), true, "over after an error"); w.On = false;
            fails = false; hangs = true; start(); w.Dispose(); go.Set(); Is(Until(1, () => !w.Visiting), true, "over after the end");
            game.Kill(); game.WaitForExit();
        }
    }

    /// <summary>Hard grounds, cut out of the real game: bright water, ice and a tree at night, and red ground, where only the gain itself has to be seen.</summary>
    static void Water()
    {
        string[] files = Directory.GetFiles("test/water", "*.png"); Is(files.Length, 9, "pictures of hard grounds");
        foreach (string f in files) using (Bitmap p = new Bitmap(f)) using (Bitmap b = new Bitmap(1920, 1040, System.Drawing.Imaging.PixelFormat.Format32bppRgb))
        {
            using (Graphics g = Graphics.FromImage(b)) { g.Clear(Color.FromArgb(8, 72, 96)); g.DrawImage(p, new Rectangle(787, 72, p.Width, p.Height), 0, 0, p.Width, p.Height, GraphicsUnit.Pixel); }
            string name = Path.GetFileName(f), got = new Reader().FindGain(b);
            if (name[0] == '+') Is(got == null ? null : Popups.Exact(got, "Qi"), name.Substring(0, name.LastIndexOf(' ')), "the number in " + name);
            else Is(got != null && Popups.IsGain(got), true, "a gain in " + name + ": " + got);
        }
        using (Bitmap b = new Bitmap(1920, 1040)) Is(new Reader().FindGain(b), null, "nothing in an empty picture");
        foreach (string wrong in new[] { "+1B.3T_Qi", "+1 B FT Qi", "+1B.\"TQi", "6 +1t3.7TQi", "+18 1.Sx" }) Is(Popups.Exact(wrong, "Qi"), null, "not a clear number: " + wrong);
        Is(Popups.Exact("+41.2TQl", null), "+41.2T Qi", "Qi with an i like an l"); Is(Popups.Exact("+13.7TQ1", null), "+13.7T Qi", "Qi with an i like a 1");
        Is(Popups.Number(Popups.Row("+184S.x")), "+184Sx", "dots inside the ending"); Is(Popups.Number("+ 1 84Sx"), null, "a gap is a lost letter");
    }

    [STAThread]
    static int Main(string[] a)
    {
        if (a.Length > 0 && a[0] == "game") { Application.Run(new FakeGame(int.Parse(a[1]), int.Parse(a[2]), a[3], a.Length > 4 && a[4] == "far", a.Length > 5 ? a.Skip(5).ToArray() : new[] { "+34.2Sx Qi" })); return 0; }
        if (a.Length == 0) Rules();
        else if (a[0] == "drops") Dropping();
        else if (a[0] == "visit") Visiting();
        else if (a[0] == "click") RealClick();
        else if (a[0] == "alchemy") Alchemy();
        else if (a[0] == "minimized") Minimized();
        else if (a[0] == "opens") Opens();
        else if (a[0] == "lost") Lost();
        else if (a[0] == "links") Links();
        else if (a[0] == "water") Water();
        else if (a[0] == "brews") Brews();
        else if (a[0] == "refused")
        {
            List<string> shown = new List<string>();
            Whole("", 4, 18, 5, b => 404, shown);
            Is(shown.Any(t => t.Contains("Alert sent")), false, "does not claim an alert that Discord refused");
            Is(shown.Count(t => t.Contains("does not know this webhook")) > 8, true, "the reason stays on the screen");
        }
        else if (a[0] == "late")
        {
            // Discord is away until the gains are back. The old alert must not come after that.
            int tries = 0;
            string took = Whole("", 8, 20, 5, b => { if (b.Contains("Again") || b.Contains("Closed")) return 204; tries++; return 500; }, new List<string>());
            Console.WriteLine("late run: " + string.Join(" | ", Got.Select(g => System.Text.RegularExpressions.Regex.Match(Encoding.UTF8.GetString(g), "\"title\":\"([^\"]*)\"").Groups[1].Value)));
            Is(took, "quiet ✅ Cultivating Again | ping ❌ Roblox Is Closed", "no old alert afterwards");
            Is(tries, 1, "an old alert is not tried again");
        }
        else if (a[0] == "broken")
        {
            var tcp = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0); tcp.Start();
            ThreadPool.QueueUserWorkItem(_ => { try { while (true) tcp.AcceptTcpClient().Close(); } catch (Exception) { } });
            Is(Sender.Post("http://localhost:" + ((IPEndPoint)tcp.LocalEndpoint).Port + "/", new string('x', 5000000), null) != null, true, "a cut connection is no crash");
            Is(Sender.Post("not a link", "x", null) != null, true, "a bad link is no crash");
            tcp.Stop();
            // Discord does not take the picture: the message comes again without it.
            int port = 50000 + Process.GetCurrentProcess().Id % 9000; List<string> types = new List<string>(); string agent = "";
            HttpListener web = new HttpListener(); web.Prefixes.Add("http://localhost:" + port + "/"); web.Start();
            ThreadPool.QueueUserWorkItem(_ => { try { while (true) { var c = web.GetContext(); c.Request.InputStream.CopyTo(Stream.Null); types.Add(c.Request.ContentType.Split(';')[0]); agent = c.Request.UserAgent; c.Response.StatusCode = types.Count == 1 ? 413 : 204; c.Response.Close(); } } catch (Exception) { } });
            using (Bitmap b = new Bitmap(300, 200)) Is(Sender.Post("http://localhost:" + port + "/", Cultivation.Webhook.Body("a", "b", 1, ""), Shot.Of(b, null)), null, "arrives without the picture");
            Is(string.Join(" ", types), "multipart/form-data application/json", "first with, then without"); Is(agent, "DaoProtector/1.0", "says who it is"); web.Stop();
            // A graphics card that was reset: after an error, everything is made anew.
            GameWindow g = new GameWindow("Test"); var field = typeof(GameWindow).GetField("device", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field.SetValue(g, typeof(GameWindow).GetMethod("MakeDevice", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null));
            g.Dispose(); Is(field.GetValue(g), null, "a lost graphics device is not kept");
        }
        else if (a[0] != "whole") Pictures(a[0], !Path.GetFileName(a[0]).StartsWith("neg"));
        else
        {
        string whole = Whole("Disconnected", 5, 20, 5, b => 204, new List<string>());
        Console.WriteLine("whole run: " + whole);
        Is(whole, "ping 🔌 Roblox Disconnected | quiet ✅ Cultivating Again | ping ❌ Roblox Is Closed", "whole run behind other windows");
        List<Bitmap> shots = Got.Select(PictureIn).ToList();
        Is(shots.Count == 3 && shots.All(b => b != null && b.Width > 1000 && b.GetPixel(200, 600).G > 60), true, "each alert has a picture of the game");
        Is(string.Join(" ", Got.Select(g => Encoding.UTF8.GetString(g).Contains("The last picture I took"))), "False False True", "says when the picture is older");
        if (a.Length > 1) for (int n = 0; n < shots.Count; n++) shots[n].Save(Path.Combine(a[1], "alert" + n + ".png"));
        }
        Console.WriteLine(good + " good, " + bad + " bad");
        return bad == 0 ? 0 : 1;
    }
}
