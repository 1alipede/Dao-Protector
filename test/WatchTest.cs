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
    public FakeGame(int gainFor, int quietFor, string lost, bool far)
    {
        Text = "Pretend Game"; StartPosition = FormStartPosition.Manual; Bounds = new Rectangle(far ? -9000 : 100, 80, 1200, 700); BackColor = Color.DarkSlateGray; DoubleBuffered = true;
        Stopwatch t = Stopwatch.StartNew();
        int n = 0;
        var timer = new System.Windows.Forms.Timer { Interval = 300 };
        timer.Tick += (s, e) => { n++; if (t.Elapsed.TotalSeconds > gainFor * 2 + quietFor) Close(); else Invalidate(); };
        Paint += (s, e) =>
        {
            double at = t.Elapsed.TotalSeconds;
            bool on = at < gainFor || at > gainFor + quietFor;
            using (Font f = new Font("Times New Roman", 20, FontStyle.Bold))
            {
                // The toolbar: Physique on the left, Qi in the middle, white when idle and golden when it is on.
                if (lost.StartsWith("bar")) for (int k = 0; k < 2; k++)
                {
                    int x = 530 + 144 * k, y = ClientSize.Height - 36; e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    using (Brush card = new SolidBrush(k == 1 && lost == "bar active" ? Color.FromArgb(251, 228, 178) : Color.FromArgb(241, 233, 226))) e.Graphics.FillRectangle(card, x - 30, y - 30, 60, 60);
                    using (Brush frame = new SolidBrush(Color.FromArgb(170, 145, 120))) e.Graphics.FillPolygon(frame, new[] { new Point(x - 24, y), new Point(x, y - 24), new Point(x + 24, y), new Point(x, y + 24) });
                    using (Brush disc = new SolidBrush(k == 0 ? Color.FromArgb(150, 30, 42) : Color.FromArgb(48, 100, 148))) e.Graphics.FillEllipse(disc, x - 10, y - 10, 20, 20);
                    e.Graphics.FillEllipse(Brushes.White, x - 5, y - 5, 10, 10);
                }
                e.Graphics.DrawString("Demon Emperor " + n % 10, f, Brushes.Red, 500, 330);
                if (on) for (int k = 0; k < 3; k++) e.Graphics.DrawString("+34.2Sx Qi", f, Brushes.PaleTurquoise, 520, 90 + 45 * k);
                else if (lost.StartsWith("bar")) { }
                else if (lost != "") e.Graphics.DrawString(lost, f, Brushes.White, 480, 400);
            }
        };
        // Says in its title which click came.
        int clicks = 0, wheel = 0; MouseWheel += (s, e) => { wheel += e.Delta / 120; Text = "Wheel " + wheel + " after " + clicks; };
        MouseUp += (s, e) => Text = "Clicked " + e.Button + " " + ++clicks + (e.Button == MouseButtons.Left ? " at " + e.X + " " + (ClientSize.Height - e.Y) : "");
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
        using (Process game = Play(12, 0, "bar idle"))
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
            // Now one left click on the square of Qi, found in a picture as always.
            ShowWindow(h, 4); Thread.Sleep(700); PointF at; View no;
            using (GameWindow see = new GameWindow(Game)) using (Bitmap b = see.Take(out no)) { Square s = Toolbar.Find(b, "Qi"); Is(s.Is, Training.Off, "finds the square"); at = new PointF((s.At.X + .5f) / b.Width, (s.At.Y + .5f) / b.Height); }
            mouse = Cursor.Position; done = Mouse.Press(h, at, () => true); after = Cursor.Position; Thread.Sleep(200); game.Refresh(); string[] got = game.MainWindowTitle.Split(' ');
            Is(done && got.Length == 6 && got[1] == "Left" && Math.Abs(int.Parse(got[4]) - 674) < 5 && Math.Abs(int.Parse(got[5]) - 36) < 5, true, "one left click on it: " + game.MainWindowTitle); Is(after, mouse, "the mouse is back");
            // Several presses and the wheel, as on the way through the menus.
            mouse = Cursor.Position; front = GetForegroundWindow(); bool pictures = false; View none; int before = int.Parse(got.Length > 2 ? got[2] : "0"); PointF free = new PointF(.4f, .6f);
            using (GameWindow see = new GameWindow(Game))
            {
                done = Mouse.Stay(h, () => true, () => see.Take(out none), k => { bool ok = k.Press(at) && k.Rest(120); using (Bitmap b = k.Look()) pictures = b != null; return ok && k.Press(free) && k.Turn(free, -3) && k.Turn(free, 1) && k.Rest(100); });
                after = Cursor.Position; Thread.Sleep(300); game.Refresh(); Is(done && pictures, true, "a whole way with pictures"); Is(game.MainWindowTitle, "Wheel -2 after " + (before + 2), "two clicks, and three notches down and one up"); Is(after == mouse && GetForegroundWindow() == front, true, "the mouse and the old window are back");
                bool second = true, third = true; done = Mouse.Stay(h, () => true, () => see.Take(out none), k => { k.Press(free); Cursor.Position = new Point(Cursor.Position.X + 40, Cursor.Position.Y); second = k.Press(free); third = k.Turn(free, 1); return second; });
                Thread.Sleep(300); game.Refresh(); Is(done || second || third, false, "somebody moves the mouse: it does nothing more"); Is(game.MainWindowTitle.Split(' ')[2], (before + 3).ToString(), "really nothing: " + game.MainWindowTitle);
            }
            // A window of this program that stays on top lies over the button.
            Form over = null; ManualResetEvent shown = new ManualResetEvent(false); Rectangle spot = Rectangle.Empty; { Point c = Cursor.Position; Mouse.Stay(h, () => true, () => null, k => { k.Turn(free, 0); spot = new Rectangle(Cursor.Position.X - 60, Cursor.Position.Y - 60, 120, 120); return true; }); }
            Thread ui = new Thread(() => { over = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, ShowInTaskbar = false, TopMost = true, Bounds = spot }; over.Shown += (s, e) => shown.Set(); Application.Run(over); }) { IsBackground = true }; ui.SetApartmentState(ApartmentState.STA); ui.Start(); shown.WaitOne(3000); Thread.Sleep(200);
            Func<bool> top = () => (bool)over.Invoke((Func<bool>)(() => (GetWindowLong(over.Handle, -20) & 8) != 0)); Is(top(), true, "it stays on top");
            done = Mouse.Press(h, free, () => true); Thread.Sleep(300); game.Refresh(); Is(done, true, "its own window covers the button: pressed"); Is(game.MainWindowTitle.Split(' ')[2], (before + 4).ToString(), "in the game: " + game.MainWindowTitle); Is(top(), true, "and on top again");
            Mouse.Pinned = () => false; done = Mouse.Stay(h, () => true, () => null, k => k.Press(free)); Thread.Sleep(300); Is(done, true, "the same for a whole way"); Is(top(), false, "the user took the pin off meanwhile"); Mouse.Pinned = () => true; over.Invoke((Action)over.Close);
            game.WaitForExit();
        }
    }
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int what);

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
        Eyes(); Afk(); VisitRules();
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
    /// <summary>Closes the pretend game, also when it closes by itself at that moment.</summary>
    static void End(Process game) { try { game.Kill(); } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { } game.WaitForExit(); }
    static State Now(Watcher w) { return w.Now ?? new State(); }
    static string Look(Watcher w) { State s = Now(w); return s.Text + " " + s.View + (s.Held ? " held" : "") + (s.Alarm ? " alarm" : ""); }

    /// <summary>Alchemy goes on, off and on again while the gains are missing.</summary>
    static void Alchemy()
    {
        bool alchemy = false;
        using (Process game = Play(6, 26, "")) using (Watcher w = new Watcher(Game, Take) { Link = "L", Ping = "42", Seconds = 5, Alchemy = () => alchemy })
        {
            Stopwatch t = Stopwatch.StartNew(); w.On = true;
            Is(Until(20, () => Count == 1), true, "an alert before alchemy"); Until(3, () => Now(w).Alerted);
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
            Is(w.Test(), "", "the test arrives"); Is(All.EndsWith("| L3 quiet 🔔 The Test Works"), true, "the test: " + All); reply = "Bad link."; Is(w.Test(), "Bad link.", "the test says what is wrong");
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
            End(game);
        }
    }

    /// <summary>The square with the arm or the yin-yang in the toolbar, cut out of the real game. The name says what Physique and Qi are: idle, active, busy or none.</summary>
    static void Squares()
    {
        string[] files = Directory.GetFiles("test/toolbar", "*.png"); Is(files.Length, 15, "pictures of the toolbar"); // "soul": in soul form only the sword is left, and one still trains.
        Point size = new Point(1920, 1008);
        foreach (string f in files) using (Bitmap p = new Bitmap(f)) foreach (double scale in new[] { 1, 1.34, .8, .62 })
            using (Bitmap b = new Bitmap((int)(size.X * scale), (int)(size.Y * scale), System.Drawing.Imaging.PixelFormat.Format32bppRgb))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.Clear(Color.FromArgb(90, 80, 120));
                    g.DrawImage(p, new Rectangle((int)(480 * scale), b.Height - (int)(198 * scale), (int)(960 * scale), (int)(198 * scale)), 0, 0, 960, 198, GraphicsUnit.Pixel);
                }
                string[] name = Path.GetFileNameWithoutExtension(f).Split(' '); bool five = name[2][0] == 'r';
                for (int n = 0; n < 2; n++)
                {
                    string kind = n == 0 ? "Physique" : "Qi", what = kind + " in " + Path.GetFileName(f) + " at " + scale; Square got = Toolbar.Find(b, kind);
                    Is(got.Is, name[n] == "idle" ? Training.Off : name[n] == "active" ? Training.On : Training.Unknown, what); if (got.Is == Training.Unknown) continue;
                    // Where it is: the first and second square, or the second and fifth.
                    int x = five ? (n == 0 ? 893 : 1094) : n == 0 ? 564 : 640, y = five ? 972 : 967;
                    Is(Math.Abs(got.At.X / scale - x) < 8 && Math.Abs(got.At.Y / scale - y) < 8, true, "where: " + what + ": " + got.At.X / scale + " " + got.At.Y / scale);
                }
            }
        using (Bitmap b = new Bitmap(1920, 1008)) Is(Toolbar.Find(b, "Qi").Is, Training.Unknown, "nothing in an empty picture");
        using (Bitmap b = new Bitmap(40, 20)) Is(Toolbar.Find(b, "Qi").Is, Training.Unknown, "a tiny picture is no crash");
    }

    /// <summary>When it goes back to training.</summary>
    static void Resumes()
    {
        DateTime t = new DateTime(2026, 1, 1); Func<double, DateTime> at = s => t.AddSeconds(s); Resume r = new Resume();
        Is(r.Due(at(5.9), t, true), false, "a short gap is no stop"); Is(r.Due(at(6), t, true), true, "after six seconds");
        Is(r.Due(at(6), t, false), false, "not while the user types"); Is(r.Due(at(25.9), t, false), false, "for up to 20 seconds"); Is(r.Due(at(26), t, false), true, "but not for ever");
        r.Played(at(10)); Is(r.Due(at(24.9), t, true), false, "the user is in the game, and may have stopped it"); Is(r.Due(at(25), t, true), true, "gone for 15 seconds");
        r.Tried(at(25)); Is(r.Tries, 1, "counts"); Is(r.Due(at(34.9), t, true), false, "the gains need a moment"); Is(r.Due(at(35), t, true), true, "again after ten seconds");
        r.Tried(at(35)); r.Tried(at(45)); Is(r.Due(at(104), t, true), false, "after three it rests a minute"); Is(r.Due(at(105), t, true), true, "then again");
        for (int n = 0; n < 5; n++) r.Tried(at(105 + 60 * n)); Is(r.Due(at(9999), t, true), false, "after eight it gives up"); Is(r.Over, true, "and says so");
        r.Gained(); Is(r.Tries + " " + r.Over, "0 False", "a gain starts it anew"); Is(r.Due(at(9999), at(9990), true), true, "the next stop");
    }

    /// <summary>The whole way with the pretend game: it trains, stops, and the square is pressed. The press is only counted here, the mouse is never touched.</summary>
    static void Returns(string part)
    {
        string pressed = ""; int clicks = 0; bool brewing = false; Func<IntPtr, Func<bool>, bool> click = (h, wanted) => { clicks++; return true; };
        Watcher w = null; bool during = false; Func<IntPtr, PointF, Func<bool>, bool> press = (h, p, wanted) => { during = w.Visiting; if (!wanted()) return false; pressed += " " + p.X.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "," + p.Y.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture); return true; };
        Func<int> gone = () => { var m = System.Text.RegularExpressions.Regex.Match(Now(w).Text, @"^No gain seen for (\d+)"); return m.Success ? int.Parse(m.Groups[1].Value) : 0; };
        if (part == "returns") using (Process game = Play(8, 30, "bar idle"))
        using (w = new Watcher(Game, Take, click, press) { Link = "L", Seconds = 60, Brewing = () => brewing })
        {
            w.KeepAwake(true, 10); w.On = true; Is(Until(8, () => Now(w).Kind == "Qi"), true, "trains Qi"); brewing = true;
            Until(25, () => gone() >= 9); Is(pressed, "", "not while a macro plays"); brewing = false;
            Is(Until(25, () => pressed != ""), true, "pressed"); string[] at = pressed.Trim().Split(' ')[0].Split(','); Is(Math.Abs(double.Parse(at[0], System.Globalization.CultureInfo.InvariantCulture) - .57) < .03, true, "the square of Qi, not of Physique:" + pressed); Is(during, true, "that is a visit, not the user");
            Is(Until(3, () => Now(w).Text.Contains("Pressed Qi in the toolbar.")), true, "says it: " + Now(w).Text); Is(w.NextClick > DateTime.Now.AddMinutes(9), true, "that press also counts against the idle kick"); Is(clicks, 0, "no right-click needed");
            End(game); w.On = false;
        }
        if (part == "stays") using (Process game = Play(8, 40, "bar active")) using (w = new Watcher(Game, Take, click, press) { Link = "L", Seconds = 60 })
        {
            w.KeepAwake(true, 10); w.On = true; Until(8, () => Now(w).Kind == "Qi"); Until(35, () => gone() >= 14); Is(gone() >= 14, true, "no gains: " + Now(w).Text); Is(Now(w).Text.Contains("toolbar"), false, "it can see it: " + Now(w).Text); Is(pressed, "", "a golden square is on already, a press would stop it");
            End(game); w.On = false;
        }
        if (part == "leaves") using (Process game = Play(8, 40, "bar idle")) using (w = new Watcher(Game, Take, click, press) { Link = "L", Seconds = 60 })
        {
            w.On = true; Until(8, () => Now(w).Kind == "Qi"); Until(35, () => gone() >= 14); Is(gone() >= 14, true, "no gains: " + Now(w).Text); Is(pressed, "", "Anti AFK is off");
            End(game); w.On = false;
        }
    }

    /// <summary>What the real game made of it: 1:05:48 of 7.75x and then a pill of 9.1x for 30 minutes gave 1:24:48 of 9.1x. The time of a weaker pill is worth less, by what each gives on top of 1x.</summary>
    static TimeSpan Mixed(Running now, double times, TimeSpan adds) { double left = now.Times > 1 ? now.Left.TotalSeconds : 0; if (times > now.Times && left > 0) left *= (now.Times - 1) / (times - 1); return TimeSpan.FromSeconds(left) + adds; }
    /// <summary>A game that takes pills as the real one says: "Another adds its time. A stronger one of its kind replaces a weaker."</summary>
    static string Take(PillPlan plan, Running now, List<PillRow> have, double hours)
    {
        List<string> took = new List<string>(); TimeSpan t = TimeSpan.Zero, end = TimeSpan.FromHours(hours);
        while (t < end)
        {
            TimeSpan? wait; PillRow p = plan.Next(now, have, out wait);
            if (p != null)
            {
                TimeSpan sum = Mixed(now, p.Times, p.Adds); if (sum > PillPlan.Full || now.Left > TimeSpan.Zero && p.Times < now.Times) took.Add("WASTE");
                took.Add(p.Times.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)); now.Times = Math.Max(now.Times, p.Times); now.Left = sum; p.Count--; plan.Pressed(); plan.Took(); if (took.Count > 200) return "too many"; continue;
            }
            if (wait == null) { took.Add("none"); break; }
            if (wait <= TimeSpan.Zero) return "waits for nothing";
            took.Add("[" + (int)now.Left.TotalMinutes + "]"); t += wait.Value; now.Left -= wait.Value; if (now.Left <= TimeSpan.Zero) { now.Left = TimeSpan.Zero; now.Times = 0; }
        }
        return string.Join(" ", took);
    }
    static void Plans()
    {
        Func<double, double, int, PillRow> pill = (times, minutes, count) => new PillRow { Kind = "Qi", Times = times, Adds = TimeSpan.FromMinutes(minutes), Count = count }; TimeSpan? w;
        Func<double, double, Running> runs = (times, minutes) => new Running { Times = times, Left = TimeSpan.FromMinutes(minutes) };
        Is(Take(new PillPlan(), runs(9.1, 199), new List<PillRow> { pill(9.1, 45, 3), pill(10, 37.5, 3) }, .5), "10.0 [216]", "only the strongest one fits: that is the one on top, and no second one"); Is(Take(new PillPlan { Wishes = new PillWishes { Lower = true } }, runs(0, 0), new List<PillRow> { new PillRow { Kind = "Qi", Times = 2, Adds = TimeSpan.FromMinutes(30), Count = 9, Lower = true }, pill(8.5, 10, 1), pill(9.1, 30, 5) }, .5), "2.0 2.0 2.0 2.0 2.0 2.0 2.0 2.0 8.5 9.1 9.1 [98]", "a strong one goes on top, though little time is left of the weak ones");
        Is((int)PillPlan.After(new Running { Times = 7.75, Left = new TimeSpan(1, 5, 46) }, pill(9.1, 30, 1)).TotalSeconds, 84 * 60 + 48, "what the real game made of 7.75x and 9.1x"); Is(PillPlan.After(runs(9.1, 60), pill(9.1, 30, 1)), TimeSpan.FromMinutes(90), "the same multiplier: the time is added"); Is(PillPlan.After(runs(0, 0), pill(9.1, 30, 1)), TimeSpan.FromMinutes(30), "nothing runs");
        Is(Take(new PillPlan(), runs(0, 0), new List<PillRow> { pill(10, 37.5, 3), pill(9.1, 30, 36), pill(7.75, 45, 3) }, 1), "7.8 7.8 7.8 9.1 9.1 9.1 10.0 [219]", "the weakest first until 3:20, then the best, then nothing");
        Is(Take(new PillPlan(), runs(7.75, 153.5), new List<PillRow> { pill(10, 37.5, 3), pill(9.1, 30, 36) }, .5), "9.1 9.1 9.1 10.0 [233]", "goes on with what is running, as in the user's game");
        Is(Take(new PillPlan(), runs(10, 90), new List<PillRow> { pill(10, 37.5, 3), pill(9.1, 30, 36) }, 1), "[90]", "the best one runs already: that ends first");
        Is(Take(new PillPlan(), runs(0, 0), new List<PillRow> { pill(10, 37.5, 50) }, 9), "10.0 10.0 10.0 10.0 10.0 10.0 [225] 10.0 [240] 10.0 10.0 10.0 10.0 10.0 10.0 [225] 10.0 [240] 10.0 10.0 10.0 10.0 10.0 10.0 [225]", "all the same: the same thing, again and again");
        Is(Take(new PillPlan(), runs(9.1, 100), new List<PillRow> { pill(9.1, 30, 3) }, .1), "9.1 9.1 9.1 [190]", "all the same, started in the middle, and then there are none");
        Is(Take(new PillPlan(), runs(0, 0), new List<PillRow>(), 5), "none", "no pills at all");
        Is(Take(new PillPlan(), runs(9.1, 231), new List<PillRow> { pill(10, 31.5, 1), pill(10, 37.5, 1) }, .5), "10.0 [239]", "of the best ones the first that fits");
        Is(Take(new PillPlan(), runs(7.75, 100), new List<PillRow> { pill(7.25, 30, 9), pill(7.75, 45, 1), pill(9.1, 30, 9) }, .5), "7.8 9.1 9.1 9.1 [210] 9.1 [240]", "weaker ones are left out while a stronger one runs");
        Is(Take(new PillPlan(), runs(12, 90), new List<PillRow> { pill(10, 37.5, 3), pill(9.1, 30, 36) }, 1), "[90]", "only weaker ones: the running one ends first"); PillPlan alone = new PillPlan(); PillRow weak = pill(7.25, 30, 9);
        Is(alone.Next(runs(9.1, 60), new List<PillRow> { weak }, out w), null, "one kind, too weak"); Is(w + " " + alone.Resting, "01:00:00 True", "it rests until the running one is over"); Is(alone.Next(runs(0, 0), new List<PillRow> { weak }, out w), weak, "then it is good again");
        PillPlan late = new PillPlan(); PillRow b = pill(10, 37.5, 2), a = pill(9.1, 30, 9); List<PillRow> two = new List<PillRow> { a, b };
        Is(late.Next(runs(9.1, 230), two, out w), null, "3:50: it does not fit yet"); Is(w, new TimeSpan(0, 5, 1), "wait until it does"); Is(PillPlan.After(new Running { Times = 9.1, Left = TimeSpan.FromMinutes(230) - w.Value }, b) <= PillPlan.Full, true, "then it does"); Is(late.Next(runs(9.1, 150), two, out w), b, "the user played for an hour: now the best one, not the weak ones again"); late.Pressed(); late.Missed(); Is(late.Next(runs(9.1, 150), two, out w), b, "the game did not take it: once more"); late.Pressed(); late.Took(); late.Missed(); Is(late.Resting, true, "then it rests");
        Is(late.Next(runs(10, 187), two, out w), null, "nothing while it rests"); Is(w, TimeSpan.FromMinutes(187), "until it ran out"); Is(late.Next(runs(10, 3), two, out w), null, "also shortly before"); Is(late.Next(runs(0, 0), two, out w), a, "it ran out: from the beginning");
        PillKeeper k = new PillKeeper(); DateTime d = new DateTime(2026, 1, 1); Is(k.Due(d, "Qi", true) || k.Words(d, "Qi") != "", false, "off at first"); k.Set(true); Is(k.Due(d, "Qi", true), true, "on: at once"); Is(k.Due(d, null, true), false, "not without training"); Is(k.Due(d, "Qi", false), false, "not while someone types"); Is(k.Words(d, "Qi"), "WAITING", "says so");
        k.Played(d); Is(k.Due(d.AddSeconds(9), "Qi", true), false, "not right after playing"); d = d.AddSeconds(10); Is(k.Due(d, "Qi", true), true, "ten seconds later");
        k.Done(d, "Qi", new PillVisit { Now = runs(10, 237.5), Taken = { 10 }, Wait = TimeSpan.FromMinutes(237.5) }); Is(k.Words(d, "Qi"), "3:57 LEFT", "how long it lasts"); Is(k.Words(d.AddMinutes(60), "Qi"), "2:57 LEFT", "it counts down"); Is(k.Due(d.AddMinutes(237), "Qi", true), false, "it dies out first"); Is(k.Due(d.AddMinutes(238), "Qi", true), true, "then again");
        Is(k.Due(d, "Physique", true), true, "the other kind has its own time"); k.Done(d, "Physique", new PillVisit { Now = runs(0, 0) }); Is(k.Words(d, "Physique"), "NO PILLS", "none left"); Is(k.Due(d.AddMinutes(59), "Physique", true), false, "looks again"); Is(k.Due(d.AddMinutes(61), "Physique", true), true, "after an hour");
        k.Done(d, "Physique", new PillVisit { Now = new Running { Times = 10, Left = TimeSpan.FromMinutes(17), Paused = true }, Wait = TimeSpan.FromMinutes(17) }); Is(k.Words(d, "Physique"), "PAUSED", "paused");
        k.Later(d, "Physique"); Is(k.Due(d.AddSeconds(61), "Physique", true), true, "the user came back: again in a minute"); k.Later(d, "Physique"); k.Later(d, "Physique"); Is(k.Due(d.AddMinutes(9), "Physique", true), false, "but not for ever");
        k.Done(d, "Physique", new PillVisit()); Is(k.Words(d, "Physique"), "CANNOT TAKE", "the page was not found"); Is(k.Due(d.AddMinutes(11), "Physique", true), false, "after so many tries once an hour"); k.Done(d, "Qi", new PillVisit { Refused = true, Now = runs(1, 1) }); Is(k.Due(d.AddDays(9), "Qi", true), false, "a pill was refused: never again"); k.Set(true); Is(k.Due(d.AddDays(9), "Qi", true), false, "still on"); k.Set(false); k.Set(true); Is(k.Due(d, "Qi", true), true, "off and on begins anew");
        // Going over to the other kind: a visit soon, so that the right pill runs and the other one rests.
        k = new PillKeeper(); k.Set(true); PillVisit full = new PillVisit { Now = runs(10, 200), Rests = true, Wait = TimeSpan.FromMinutes(200) }; k.Due(d, "Qi", true); k.Done(d, "Qi", full); k.Due(d, "Physique", true); k.Done(d, "Physique", full); d = d.AddMinutes(1);
        Is(k.Due(d, "Physique", true), false, "still the same training"); Is(k.Due(d, "Qi", true), false, "now Qi: it waits a little, the user may only look"); Is(k.Due(d.AddSeconds(19), "Qi", true), false, "still waits"); Is(k.Words(d.AddSeconds(19), "Qi"), "WAITING", "says so"); Is(k.Due(d.AddSeconds(21), "Qi", true), true, "then it goes there, though the round is full");
        k.Later(d.AddSeconds(21), "Qi"); Is(k.Due(d.AddSeconds(50), "Qi", true), false, "the user came back: not at once again"); Is(k.Due(d.AddSeconds(82), "Qi", true), true, "a minute later"); k.Done(d.AddSeconds(82), "Qi", new PillVisit()); Is(k.Due(d.AddSeconds(200), "Qi", true), false, "the page was not found: later"); Is(k.Due(d.AddMinutes(12), "Qi", true), true, "in ten minutes");
        k.Done(d.AddMinutes(12), "Qi", full); Is(k.Due(d.AddMinutes(13), "Qi", true), false, "done"); Is(k.Words(d.AddMinutes(13), "Qi"), "3:19 LEFT", "the time goes on"); Is(k.Due(d.AddMinutes(14), "Physique", true), false, "a short look at Physique"); Is(k.Due(d.AddMinutes(14).AddSeconds(5), "Qi", true) || k.Due(d.AddMinutes(15), "Qi", true), false, "and back again: nothing to do");
        // Whatever the pouch holds: never over 4 hours, never a pill while it rests, and the best one is always the last of a round.
        Random r = new Random(7); int wrong = 0;
        for (int n = 0; n < 3000; n++) { var have = Enumerable.Range(0, r.Next(1, 7)).Select(i => pill(Math.Round(2 + r.NextDouble() * 8, 2), new[] { 15, 30, 31.5, 37.5, 45 }[r.Next(5)], r.Next(1, 9))).ToList(); bool on = r.Next(2) == 1; string s = Take(new PillPlan(), runs(on ? 5 : 0, on ? 1 + r.Next(239) : 0), have, 30); if (s.Contains("WASTE") || s.Contains("too many") || s.Contains("nothing")) { if (wrong++ == 0) Console.WriteLine(s); } }
        Is(wrong, 0, "3000 other pouches");
        Choices(pill, runs);
    }
    /// <summary>The four choices for Auto Pills: what they take, when they look, and what they say.</summary>
    static void Choices(Func<double, double, int, PillRow> pill, Func<double, double, Running> runs)
    {
        Func<bool, bool, PillPlan> with = (sleep, lower) => new PillPlan { Wishes = new PillWishes { Sleep = sleep, Lower = lower } }; Func<double, double, int, PillRow> weak = (times, minutes, count) => { PillRow p = pill(times, minutes, count); p.Lower = true; return p; };
        Is(Take(with(true, false), runs(0, 0), new List<PillRow> { pill(10, 37.5, 9), pill(9.1, 30, 36), pill(7.75, 45, 3) }, 1), "7.8 7.8 7.8 9.1 9.1 9.1 9.1 [232]", "Sleep Mode: never 10x, the next strongest instead"); Is(Take(with(true, false), runs(10, 90), new List<PillRow> { pill(10, 37.5, 9), pill(9.1, 30, 36) }, 2), "[90] 9.1 9.1 9.1 9.1 9.1 9.1 9.1 9.1 [240]", "nothing on top of a running 10x");
        Is(Take(with(true, false), runs(0, 0), new List<PillRow> { pill(10, 37.5, 9) }, 2), "none", "only 10x ones left: none is taken");
        Is(Take(with(false, true), runs(0, 0), new List<PillRow> { pill(9.1, 30, 36), weak(5.85, 45, 2), weak(3, 30, 9) }, 1), "3.0 3.0 3.0 3.0 3.0 3.0 3.0 3.0 5.9 5.9 9.1 9.1 [173]", "Lower Grades First: weak ones for the time, two strong ones on top");
        Is(Take(with(false, true), runs(0, 0), new List<PillRow> { pill(9.1, 30, 36), weak(5.85, 45, 1), weak(3, 30, 2) }, 1), "3.0 3.0 5.9 9.1 9.1 [101]", "few weak ones: two strong ones, not more");
        Is(Take(with(false, true), runs(0, 0), new List<PillRow> { pill(9.1, 30, 9) }, 1), "9.1 9.1 9.1 9.1 9.1 9.1 9.1 9.1 [240]", "no weaker ones at all: the usual round"); Is(Take(with(false, true), runs(0, 0), new List<PillRow> { weak(5.85, 45, 2), weak(3, 30, 9) }, 1), "none", "no Supreme one to go on top: the weak ones stay");
        Is(Take(with(false, true), runs(9.1, 60), new List<PillRow> { pill(9.1, 30, 36), weak(3, 30, 9) }, 1.5), "[60] 3.0 3.0 3.0 3.0 3.0 3.0 3.0 3.0 9.1 9.1 [119]", "a strong one runs already: that ends first"); Is(Take(with(false, true), runs(5.85, 30), new List<PillRow> { pill(9.1, 30, 36), weak(3, 30, 9) }, .1), "[30]", "little time and too weak for it: that ends first too"); Is(Take(with(false, true), runs(5.85, 150), new List<PillRow> { pill(9.1, 30, 36), weak(3, 30, 9) }, .1), "9.1 9.1 [149]", "much time: the strong ones go on top");
        Is(Take(with(true, true), runs(0, 0), new List<PillRow> { pill(10, 37.5, 9), pill(9.1, 30, 36), pill(7.75, 45, 1), weak(3, 30, 4), weak(12, 60, 4) }, 1), "3.0 3.0 3.0 3.0 7.8 9.1 9.1 [127]", "both together, and a strange grade is never taken");
        Random r = new Random(11); int wrong = 0; for (int n = 0; n < 3000; n++)
        {
            var have = Enumerable.Range(0, r.Next(1, 9)).Select(i => { PillRow p = pill(r.Next(5) == 0 ? 10 : Math.Round(2 + r.NextDouble() * 7.5, 2), new[] { 10, 15, 30, 31.5, 37.5, 45 }[r.Next(6)], r.Next(1, 9)); p.Lower = p.Times < 7 && r.Next(3) > 0; return p; }).ToList(); bool on = r.Next(2) == 1, sleep = r.Next(2) == 1; var before = have.ToDictionary(p => p, p => p.Count);
            double most = have.Where(p => !p.Lower && !(sleep && p.Times == 10)).Select(p => p.Times).DefaultIfEmpty(0).Max(); string s = Take(with(sleep, true), runs(on ? 5 : 0, on ? 1 + r.Next(239) : 0), have, 3.9); Func<double, string> text = x => x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture); bool plain = have.Count(p => text(p.Times) == text(most)) == have.Count(p => p.Times == most);
            // In a round with weak pills there are no more than two strong ones.
            bool spent = plain && s.Split('[').Select(x => x.Split(' ').Where(y => y.Contains(".")).ToArray()).Any(x => x.Any(y => y != text(most)) && x.Count(y => y == text(most)) > 2);
            if (s.Contains("WASTE") || s.Contains("too many") || s.Contains("nothing") || sleep && have.Any(p => p.Times == 10 && p.Count < before[p]) || spent) { if (wrong++ == 0) Console.WriteLine(sleep + " " + on + " " + most + " " + s); }
        }
        Is(wrong, 0, "3000 pouches with weak pills");

        // Which boosts are missing. A name that was read a little wrong still counts.
        Func<string, string, double, Boost> b = (name, about, minutes) => new Boost { Name = name, About = about, Left = minutes < 0 ? (TimeSpan?)null : TimeSpan.FromMinutes(minutes) }; PillWishes all = new PillWishes { Boosts = true };
        Boost[] full = { b("Mandate of Heaven", "+100% Qi and Physique: your sect is 1st this...", 2700), b("Heaven's Blessing", "1.5x Qi and Physique", 12), b("Sect Territory", "+25% Qi and Physique", -1), b("Server 2x Qi", "2x Qi gain for everyone in this server", 25), b("Admin Abuse: 2.5x Gains", "", 100), b("Refined Qi Pill", "7.75x Qi gain", 200) };
        Func<Boost[], string, PillWishes, string> miss = (list, kind, wish) => string.Join(", ", Boosts.Missing(list, kind, wish)); Is(miss(full, "Qi", all), "", "all there"); Is(miss(full, "Physique", all), "Server 2x Physique", "the other kind needs its own"); Is(miss(new Boost[0], "Qi", all), "Server 2x Qi, Heaven's Blessing, Mandate of Heaven, Sect Territory", "nothing there");
        Is(miss(new Boost[0], "Qi", new PillWishes { Boosts = true, Server = false, Territory = false, Mandate = false }), "Heaven's Blessing", "only what is chosen"); Is(miss(new[] { b("Physique Blessing", "1.5x Physique gain", 9) }, "Qi", new PillWishes { Boosts = true, Server = false, Territory = false, Mandate = false }), "Heaven's Blessing", "a blessing for the other kind does not help"); Is(miss(new[] { b("Fortune Blessing", "1.5x Drop Luck", 9) }, "Qi", all).Contains("Heaven's Blessing"), true, "nor one for luck");
        Is(miss(new[] { b("Heavcn's Blcssing", "", 9), b("Sect Tcrritory (25%)", "", 9), b("Mandatc of Heavon", "", 9), b("Server Qi", "", 9) }, "Qi", all), "", "misread by a letter or two");
        // As the game wrote them on 2026-12-26. The one for Qi and the one for both are written alike.
        Boost[] seen = { b("Sect Territory", "", 14), b("Mandate of Heaven", "+100% Qi and Physique: your sect is 1st this...", 2640), b("Heaven's Blessing: Physique", "1.5x Physique gain for everyone in this server", 57) }; PillWishes three = new PillWishes { Boosts = true, Server = false };
        Is(miss(seen, "Physique", three) + "/" + miss(seen, "Qi", three), "/Heaven's Blessing", "a blessing for Physique"); seen[2] = b("Heaven's Blessing: Qi", "1.5x Qi gain for everyone in this server", 57); Is(miss(seen, "Physique", three) + "/" + miss(seen, "Qi", three), "Heaven's Blessing/", "a blessing for Qi");
        foreach (string both in new[] { "Twofold", "Qi & Physique", "Both" }) { seen[2] = b("Heaven's Blessing: " + both, both == "Both" ? "" : "1.5x Qi & Physique gain for everyone in this server", 27); Is(miss(seen, "Physique", three) + "/" + miss(seen, "Qi", three), "/", "a blessing for both: " + both); }
        Is(Boosts.Until(full, "Qi", all), new TimeSpan(0, 12, 20), "the first one that runs out"); Is(Boosts.Until(full, "Qi", new PillWishes { Boosts = true, Server = false, Blessing = false, Territory = false }), TimeSpan.FromMinutes(30), "but not later than in half an hour"); Is(Boosts.Until(new[] { b("Server 2x Qi", "", .1) }, "Qi", all), TimeSpan.FromMinutes(1), "and not at once");

        // When it goes there.
        DateTime d = new DateTime(2026, 1, 1); PillKeeper k = new PillKeeper(); k.Set(true); k.Wish(all); Is(k.Due(d, "Qi", true), true, "at once"); Is(k.Plan("Qi", d).Glance, false, "first the pills"); Is(k.Plan("Qi", d).Wishes == all, true, "with the choices");
        PillVisit good = new PillVisit { Now = runs(10, 200), Rests = true, Wait = TimeSpan.FromMinutes(200), Look = TimeSpan.FromMinutes(12) }, look = new PillVisit { Now = runs(10, 188), Glanced = true, Look = TimeSpan.FromMinutes(30) };
        k.Done(d, "Qi", good); Is(k.Due(d.AddMinutes(11), "Qi", true), false, "all boosts are there"); Is(k.Due(d.AddMinutes(12), "Qi", true), true, "one of them runs out"); Is(k.Plan("Qi", d.AddMinutes(12)).Glance, true, "only a look at the boosts"); k.Later(d.AddMinutes(12), "Qi"); Is(k.Due(d.AddMinutes(12.5), "Qi", true), false, "the user came back"); Is(k.Due(d.AddMinutes(13), "Qi", true) && k.Plan("Qi", d.AddMinutes(13)).Glance, true, "again a minute later, still only a look");
        k.Done(d.AddMinutes(13), "Qi", look); Is(k.Words(d.AddMinutes(13), "Qi"), "3:07 LEFT", "the time goes on"); Is(k.Due(d.AddMinutes(42), "Qi", true), false, "then half an hour"); PillVisit gone = new PillVisit { Now = new Running { Times = 10, Paused = true }, Missing = { "Heaven's Blessing" }, Held = true }; k.Done(d.AddMinutes(43), "Qi", gone); Is(k.Words(d.AddMinutes(43), "Qi"), "NO BLESSING", "says what is missing");
        Is(k.Due(d.AddMinutes(47), "Qi", true), false, "waits"); Is(k.Due(d.AddMinutes(48), "Qi", true), true, "looks every five minutes"); Is(k.Plan("Qi", d.AddMinutes(48)).Glance, false, "and then does all that is needed"); k.Done(d.AddMinutes(48), "Qi", new PillVisit { Now = new Running { Times = 10, Paused = true }, Missing = { "Heaven's Blessing", "Server 2x Qi" } }); Is(k.Words(d.AddMinutes(48), "Qi"), "2 BOOSTS MISSING", "more than one");
        good = new PillVisit { Now = runs(10, 157), Rests = true, Wait = TimeSpan.FromMinutes(157), Look = TimeSpan.FromMinutes(15) }; k.Done(d.AddMinutes(53), "Qi", good); Is(good.Back, true, "they are back"); Is(k.Words(d.AddMinutes(53), "Qi"), "2:37 LEFT", "the pill goes on"); k.Done(d.AddMinutes(68), "Qi", new PillVisit { Unread = true }); Is(k.Words(d.AddMinutes(68), "Qi"), "2:22 LEFT", "the list was not read: nothing changes"); Is(k.Due(d.AddMinutes(77), "Qi", true), false, "later"); Is(k.Due(d.AddMinutes(78), "Qi", true), true, "again in ten minutes");
        k.Done(d.AddMinutes(78), "Qi", gone); k.Wish(new PillWishes()); Is(k.Due(d.AddMinutes(79), "Qi", true), true, "the choice was switched off: the pill goes on at once"); k.Wish(new PillWishes()); k.Done(d.AddMinutes(79), "Qi", good); k.Wish(new PillWishes()); Is(k.Due(d.AddMinutes(80), "Qi", true), false, "the same choices again change nothing"); Is(k.Due(d.AddMinutes(79 + 20), "Qi", true), false, "and no more looks at the boosts");
        k = new PillKeeper(); k.Set(true); k.Wish(all); k.Done(d, "Qi", new PillVisit { Unread = true }); Is(k.Words(d, "Qi"), "CANNOT READ", "from the start"); Is(k.Due(d.AddMinutes(9), "Qi", true), false, "later"); Is(k.Due(d.AddMinutes(10), "Qi", true), true, "again");
        k = new PillKeeper(); k.Set(true); k.Wish(new PillWishes { Fortune = true }); k.Done(d, "Qi", new PillVisit { Now = runs(9.1, 20) }); Is(k.Due(d.AddMinutes(20), "Qi", true), false, "the last pill still runs"); Is(k.Due(d.AddMinutes(21), "Qi", true), true, "then it is time for the Fortune Pill");

        // What it says, and only once.
        Func<PillVisit, bool, string> say = (x, told) => Notice.Pills("Qi", x, told, "77") ?? ""; string got = say(gone, false); Is(got.Contains("⏸️ Paused Your Qi Pill") && got.Contains("**Missing:** Heaven's Blessing") && got.Contains("every 5 minutes") && !got.Contains("<@77>"), true, "a boost is gone: " + got);
        PillVisit wait = new PillVisit { Now = new Running { Times = 10, Paused = true }, Missing = { "Heaven's Blessing" } }; Is(say(wait, false).Contains("⏳ Waiting for Boosts"), true, "it was paused already: " + say(wait, false)); Is(say(wait, true), "", "said once"); Is(say(look, false) + say(new PillVisit { Unread = true }, false), "", "a look is no news");
        good.Taken.Clear(); good.Back = true; got = say(good, false); Is(got.Contains("▶️ Your Boosts Are Back") && got.Contains("**Now active:** 10x Qi, 2 h 37 min left"), true, "back: " + got); good.Back = false; good.Fortune = false; Is(say(good, false).Contains("🍀 Fortune Pill Paused"), true, "the Fortune Pill rests: " + say(good, false)); good.Fortune = null; Is(say(good, false), "", "nothing new");
        PillVisit luck = new PillVisit { Now = new Running(), Fortune = true }; Is(say(luck, true).Contains("🍀 Fortune Pill Running"), true, "no other pill: " + say(luck, true)); Is(say(luck, false).Contains("📭") && say(luck, false).Contains("**Fortune Pill:** running"), true, "both at once: " + say(luck, false)); gone.Fortune = true; Is(say(gone, false).Contains("**Fortune Pill:** running"), true, "also while boosts are missing"); Is(say(new PillVisit { Now = new Running(), Kept = true }, false).Contains("Sleep Mode"), true, "only 10x ones left");
        k = new PillKeeper(); k.Set(true); k.Wish(all); k.Done(d, "Qi", wait); Is(k.Known("Qi", wait), false, "the first time"); Is(k.Known("Qi", wait), true, "the same again"); wait.Missing.Add("Server 2x Qi"); Is(k.Known("Qi", wait), false, "one more is missing"); Is(k.Known("Qi", good), false, "all is well"); Is(k.Known("Qi", wait), false, "and missing again"); PillVisit none = new PillVisit { Now = new Running() }; Is(k.Known("Qi", none), false, "no pills"); Is(k.Known("Qi", none), true, "said already");
    }

    /// <summary>The status card: when it comes, what it takes with it, and what keeps it waiting.</summary>
    static void Cards()
    {
        ReportClock c = new ReportClock(); DateTime t = new DateTime(2026, 1, 1); Is(c.Next, null, "off at first"); Is(c.Due(t, true), false, "off: never");
        c.Set(t, true, 30); Is(c.Next, t.AddMinutes(1), "the first one soon"); Is(c.Due(t.AddSeconds(59), true), false, "not at once"); Is(c.Due(t.AddSeconds(60), true), true, "after a minute"); Is(c.Due(t.AddHours(5), false), false, "never while someone types");
        c.Played(t.AddSeconds(60)); Is(c.Due(t.AddSeconds(69), true), false, "not right after playing"); Is(c.Due(t.AddSeconds(70), true), true, "but ten seconds later");
        c.Done(t.AddSeconds(70)); Is(c.Next, t.AddSeconds(70 + 1800), "then every half an hour"); c.Set(t.AddSeconds(80), true, 5); Is(c.Next, t.AddSeconds(80 + 300), "a shorter time works at once"); c.Later(t.AddSeconds(400)); Is(c.Next, t.AddSeconds(460), "again soon when the user came back"); c.Later(t.AddSeconds(500)); Is(c.Next, t.AddSeconds(560), "and once more"); c.Later(t.AddSeconds(600)); Is(c.Next, t.AddSeconds(900), "but not every minute for ever"); c.Later(t.AddSeconds(900)); Is(c.Next, t.AddSeconds(960), "then from the beginning");
        c.Set(t, true, 1); c.Done(t); Is(c.Next, t.AddMinutes(5), "not more often than every five minutes"); c.Set(t, false, 5); Is(c.Next, null, "off again");

        List<string> sent = new List<string>(); int trips = 0; bool during = false, busy = true, brewing = false; Watcher w = null; Shot last = null; string fail = null;
        Func<string, string, Shot, string> post = (to, body, shot) => { lock (sent) { sent.Add(to + " " + body); last = shot; } return fail; };
        Func<IntPtr, Func<Bitmap>, Reader, Func<bool>, Trip> trip = (h, look, reader, wanted) => { during = w.Visiting; trips++; if (busy) return null; Menus m = new Menus(1); bool done; return m.Go(out done, reader); };
        using (Process game = Play(8, 0, "bar idle")) using (w = new Watcher(Game, post, (h, ok) => true, (h, p, ok) => true, trip) { Link = "", Seconds = 60, Brewing = () => brewing })
        {
            Is(w.NextReport, null, "nothing is watched"); w.Report(true, 30); w.On = true; Is(w.NextReport, null, "no link, no card"); w.Cards = "C"; Is(w.NextReport > DateTime.Now.AddSeconds(50), true, "the first card soon");
            // The clock of the test goes faster.
            Action due = () => { object r = typeof(Watcher).GetField("runner", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(w); ReportClock k = ((Runner)r).Clock; k.Set(DateTime.Now.AddMinutes(-2), false, 30); k.Set(DateTime.Now.AddMinutes(-2), true, 30); };
            Until(6, () => Now(w).Kind == "Qi"); brewing = true; due(); Thread.Sleep(2500); Is(trips, 0, "not while a macro plays or a brew is open"); brewing = false;
            bool quiet = Until(12, () => trips > 0); Is(quiet, true, "the trip begins (this waits until nobody uses the mouse for two seconds)"); if (quiet) {
            Is(during, true, "that is a visit"); Is(Until(3, () => w.NextReport > DateTime.Now.AddSeconds(40) && w.NextReport < DateTime.Now.AddSeconds(61)), true, "the user came back: again in a minute"); Is(sent.Count, 0, "and no card"); busy = false; due();
            Is(Until(25, () => sent.Count > 0), true, "the card is sent"); Is(w.NextReport > DateTime.Now.AddMinutes(29), true, "the next one in half an hour"); if (sent.Count > 0) { Is(sent[0].StartsWith("C {"), true, "to its own link"); Is(sent[0].Contains("Qi"), true, "says what is trained: " + sent[0]); Is(last != null && last.Jpeg.Length > 5000, true, "with the picture of the profile"); }
            Is(sent.Count, 1, "one card"); }
            End(game); w.On = false;
        }
    }

    /// <summary>Hard grounds, cut out of the real game: bright water, ice and a tree at night, red ground, and snow, where only the gain itself has to be seen.</summary>
    static void Water(string folder, int count)
    {
        string[] files = Directory.GetFiles("test/" + folder, "*.png"); Is(files.Length, count, "pictures of hard grounds: " + folder);
        foreach (string f in files) using (Bitmap p = new Bitmap(f)) using (Bitmap b = new Bitmap(1920, 1040, System.Drawing.Imaging.PixelFormat.Format32bppRgb))
        {
            using (Graphics g = Graphics.FromImage(b)) { g.Clear(Color.FromArgb(8, 72, 96)); g.DrawImage(p, new Rectangle(1151 - p.Width, 72, p.Width, p.Height), 0, 0, p.Width, p.Height, GraphicsUnit.Pixel); }
            string name = Path.GetFileName(f), got = new Reader().FindGain(b);
            if (name[0] == '+') Is(got == null ? null : Popups.Exact(got, "Qi"), name.Substring(0, name.LastIndexOf(' ')), "the number in " + name);
            else Is(got != null && Popups.IsGain(got), true, "a gain in " + name + ": " + got);
        }
        if (folder != "water") return;
        using (Bitmap b = new Bitmap(1920, 1040)) Is(new Reader().FindGain(b), null, "nothing in an empty picture");
        foreach (string wrong in new[] { "+1B.3T_Qi", "+1 B FT Qi", "+1B.\"TQi", "6 +1t3.7TQi", "+18 1.Sx" }) Is(Popups.Exact(wrong, "Qi"), null, "not a clear number: " + wrong);
        Is(Popups.Exact("+41.2TQl", null), "+41.2T Qi", "Qi with an i like an l"); Is(Popups.Exact("+13.7TQ1", null), "+13.7T Qi", "Qi with an i like a 1");
        Is(Popups.Number(Popups.Row("+184S.x")), "+184Sx", "dots inside the ending"); Is(Popups.Number("+ 1 84Sx"), null, "a gap is a lost letter");
    }

    /// <summary>A pretend game out of real pictures of the menus. It fails when the trip presses anywhere but on the right button.</summary>
    class Menus
    {
        public string At = "play"; public int Page, Presses, Looks, Stop = 999, Deaf; public bool Journey = true, NoMore, Stuck, Hits, Sent, Bar, Blank; public List<string> Way = new List<string>();
        readonly double size; readonly Dictionary<string, Bitmap> all = new Dictionary<string, Bitmap>();
        public Menus(double size) { this.size = size; }
        public Bitmap Look()
        {
            Looks++; string name = At == "list" ? Sent ? "covered list" : "list " + (Page + 1) : Hits && At == "character" ? "tilted" : At; Bitmap b;
            if (!all.TryGetValue(name, out b)) using (Bitmap f = new Bitmap("test/menu/" + name + ".jpg")) all[name] = b = new Bitmap(f, (int)(f.Width * size), (int)(f.Height * size));
            b = new Bitmap(b); if (NoMore && At == "play") using (Graphics g = Graphics.FromImage(b)) g.FillRectangle(Brushes.Navy, 0, b.Height * .85f, b.Width * .3f, b.Height);
            // Neither the title nor the line above the button can be read.
            if (Bar && At == "list") using (Graphics g = Graphics.FromImage(b)) g.FillRectangle(Brushes.DimGray, 0, b.Height * .24f, b.Width, b.Height * .04f);
            if (Blank && At == "list") using (Graphics g = Graphics.FromImage(b)) { g.FillRectangle(Brushes.Beige, b.Width * .4f, b.Height * .24f, b.Width * .2f, b.Height * .05f); g.FillRectangle(Brushes.Beige, b.Width * .4f, b.Height * .69f, b.Width * .2f, b.Height * .03f); }
            return b;
        }
        static bool Near(PointF p, double x, double y, double wide, double high) { return Math.Abs(p.X * 1920 - x) <= wide && Math.Abs(p.Y * 1040 - y) <= high; }
        /// <summary>The real X swings when the mouse arrives, and loses the press of that moment.</summary>
        PointF Over; public int Lost;
        bool Swings(PointF p) { if (Math.Abs(p.X - Over.X) < .001 && Math.Abs(p.Y - Over.Y) < .001) return false; Over = p; Lost++; return true; }
        public bool Press(PointF p)
        {
            if (++Presses > Stop) return false; if (At == "profile" && Near(p, 1193, 230, 12, 12) && Swings(p)) return true;
            if (Deaf > 0) { Deaf--; return true; } if (Stuck && At == "character" && Near(p, 802, 660, 70, 60)) return true;
            string to = At == "character" && Near(p, 960, 553, 20, 20) ? "play" : At == "play" && Near(p, 438, 988, 22, 22) ? "list" : (At == "play" || At == "profile") && Near(p, 230, 57, 14, 14) ? Journey ? "journey" : "character" : At == "list" && (Sent ? Near(p, 960, 880, 110, 28) : Near(p, 960, 777, 60, 16)) ? "play"
                : At == "journey" && Near(p, 960, 553, 20, 20) ? "play" : At == "journey" && Near(p, 764, 865, 40, 14) ? "character" : At == "character" && Near(p, 802, 660, 70, 60) ? "profile" : At == "profile" && Near(p, 1193, 230, 12, 12) ? "play" : null;
            Is(to != null, true, "a press only on the right button: " + At + " " + p.X * 1920 + "," + p.Y * 1040); if (to != null) { At = to; Way.Add(to); } return true;
        }
        public bool Turn(PointF p, int n) { if (n == 0) { Over = p; return Presses < Stop; } Is(At == "list" && Near(p, 960, 530, 200, 180), true, "the wheel turns over the list"); Page = Math.Max(0, Math.Min(2, Page - n)); return Presses < Stop; }
        public Trip Go(out bool done, Reader r) { Trip t = new Trip(new Hands { Look = Look, Press = Press, Turn = Turn, Rest = ms => Presses < Stop }, r); done = t.Go(); return t; }
        public bool Tidy(Reader r) { return new Trip(new Hands { Look = Look, Press = Press, Turn = Turn, Rest = ms => Presses <= Stop && Stop > 0 }, r).Clear(); }
    }
    /// <summary>A pretend game with pills, out of real pictures of the menus. What the pill page says comes from here, so that every pouch can be tried. It fails when anything but the right button is pressed, above all Use, Take in the pouch and Buy.</summary>
    class Pouch
    {
        public class Pill { public string Kind, Grade; public double Times, Adds; public int Count; }
        public string At = "play", Took = ""; public List<Pill> Pills = new List<Pill>(); public Running Qi = new Running(), Physique = new Running(); public int Presses, Stop = 999, Chosen = -1, Asked, Lines, Slow; public bool Bare, Stuck, Both; public bool Cauldron, NoBook, Deaf, Shop, Silent, Three, Lucky; public int Fog, Reads; string told; public Running Fortune = new Running { Times = 3, Left = TimeSpan.FromHours(1), Paused = true }; bool down; public int Looks, Blind = -9; public List<string> Way = new List<string>();
        double scroll; string only; readonly double size; readonly Dictionary<string, Bitmap> all = new Dictionary<string, Bitmap>(); public PillPlan Plan = new PillPlan();
        public Pouch(double size) { this.size = size; }
        public Pouch Add(string kind, double times, double adds, int count, string grade = "Supreme") { Pills.Add(new Pill { Kind = kind, Times = times, Adds = adds, Count = count, Grade = grade }); return this; }
        /// <summary>The real game says "A stronger pill is running" then, and its button is pale.</summary>
        bool Weak(Pill c) { Running now = c.Kind == "Qi" ? Qi : Physique; return now.Left > TimeSpan.Zero && c.Times < now.Times; }
        /// <summary>`Slow`: so many looks still show the game before the menu is there, as after the game has loaded.</summary>
        /// <summary>`Blind`: at this look nothing can be read.</summary>
        Bitmap Look() { Bitmap b; if (++Looks == Blind) return new Bitmap((int)(1920 * size), (int)(1040 * size)); if (At == "journey" && Slow > 0) { Slow--; using (Bitmap f = new Bitmap("test/menu/play.jpg")) return new Bitmap(f, (int)(f.Width * size), (int)(f.Height * size)); } string at = At == "three" ? down ? Lucky && Physique.Left <= TimeSpan.Zero ? "three free" : Thin ? Physique.Paused ? "three thin paused" : "three thin" : "three " + (Qi.Paused ? 0 : 1) + (Physique.Paused ? 0 : 1) + (Fortune.Paused ? 0 : 1) : "three top" : At; if (!all.TryGetValue(at, out b)) using (Bitmap f = new Bitmap("test/menu/" + at + ".jpg")) all[at] = b = new Bitmap(f, (int)(f.Width * size), (int)(f.Height * size)); return new Bitmap(b); }
        static bool Near(PointF p, double x, double y, double wide, double high) { return Math.Abs(p.X * 1920 - x) <= wide && Math.Abs(p.Y * 1040 - y) <= high; }
        List<int> Shown() { return Enumerable.Range(0, Pills.Count).Where(i => Pills[i].Count > 0 && (only == null || Pills[i].Kind == only)).ToList(); }
        /// <summary>A small picture of a line: the same for the same pill and grade, and another one for each other.</summary>
        static byte[] Art(string what) { byte[] b = new byte[3 * PillRow.IconSide * PillRow.IconSide]; new Random(what.Sum(c => c * 31) + what.Length).NextBytes(b); return b; }
        double Y(int place) { return 512 + 64 * place - scroll; }
        /// <summary>A refined pill for Physique that is weaker than the Fortune Pill.</summary>
        bool Thin { get { return Lucky && Physique.Left > TimeSpan.Zero && Physique.Times < Fortune.Times; } }
        PillPage Read(Bitmap b)
        {
            if (At != "pills" || Silent) return null; List<int> s = Shown(); bool top = scroll < 20; Pill c = Chosen < 0 || Pills[Chosen].Count == 0 ? null : Pills[Chosen]; Func<Running, Running> copy = r => top ? new Running { Times = r.Times, Left = r.Left, Paused = r.Paused } : null;
            Func<Pill, PillRow> row = p => new PillRow { Kind = p.Kind, Times = p.Times, Adds = TimeSpan.FromMinutes(p.Adds), Count = p.Count, Icon = Bare ? null : Art(p.Kind + p.Grade) };
            // The game shows only the strongest pill of a kind, also when that one is paused. So the Fortune Pill hides a weak refined one.
            Func<Running, Running> shown = x => Lucky && (x.Left <= TimeSpan.Zero || x.Times <= Fortune.Times) ? Fortune : x;
            return new PillPage { Qi = copy(shown(Qi)), Physique = copy(shown(Physique)), Chosen = c == null ? null : row(c), Grade = told = c == null ? null : ++Reads == Fog ? "?" : c.Grade, Take = c == null || Shop || Weak(c) ? (PointF?)null : new PointF(1247 / 1920f, 849 / 1040f),
                Rows = Enumerable.Range(0, s.Count).Where(i => Y(i) > 420 && Y(i) < 850).Select(i => { PillRow r = row(Pills[s[i]]); r.At = new PointF(660 / 1920f, (float)(Y(i) / 1040)); return r; }).ToArray() };
        }
        /// <summary>With `Three` the list is sorted again after each press: what runs comes first, so the line is somewhere else then.</summary>
        /// <summary>The list "Active Effects". One press on a pill that runs pauses it, and for one that is paused the game asks first.</summary>
        static readonly string[] Lists = { "runs", "paused", "body", "none", "both" };
        string List { get { return Three ? "three" : Both ? "both" : Qi.Paused ? Physique.Paused ? "none" : "paused" : Physique.Paused ? "body" : "runs"; } }
        /// <summary>The real X swings when the mouse arrives, and loses the press of that moment.</summary>
        PointF Over; public int Lost;
        bool Swings(PointF p) { if (Math.Abs(p.X - Over.X) < .001 && Math.Abs(p.Y - Over.Y) < .001) return false; Over = p; Lost++; return true; }
        bool Press(PointF p)
        {
            if (++Presses > Stop) return false; string to = null; if ((Near(p, 1487, 338, 12, 12) || At == "pouch" && Near(p, 1229, 191, 22, 22) || At.StartsWith("bag") && Near(p, 1425, 328, 12, 12)) && Swings(p)) return true;
            if (Near(p, 230, 57, 14, 14) && At == "play") to = "journey"; else if (At == "journey" && Near(p, 764, 865, 40, 14)) to = "character"; else if (At == "character" && Near(p, 961, 400, 50, 40)) { if (Stuck) return true; to = "bag misc"; } else if (At == "character" && Near(p, 960, 553, 20, 20)) to = "play";
            else if (At == "bag misc" && Near(p, 985, 347, 10, 10)) to = "bag alchemy"; else if (At == "bag alchemy" && Near(p, 940, 345, 45, 12)) to = "bag"; else if (At == "bag" && Near(p, 1241, 742, 80, 20)) to = Cauldron ? "cauldron" : "pouch"; else if (At == "cauldron" && Near(p, 1713, 992, 45, 18)) { if (NoBook) return true; to = "book"; } else if (At == "cauldron" && Near(p, 177, 992, 100, 18)) to = "play"; else if (At.StartsWith("bag") && Near(p, 1425, 328, 12, 12)) to = "play";
            else if (At == "pouch" && Near(p, 803, 875, 130, 22)) to = "book"; else if (At == "pouch" && Near(p, 1229, 191, 22, 22)) to = "play"; else if (At == "book" && Near(p, 571, 308, 40, 12)) to = "pills"; else if (At == "book" && Near(p, 772, 308, 40, 12)) to = "garden"; else if ((At == "book" || At == "pills" || At == "garden") && Near(p, 1487, 338, 12, 12)) to = "play";
            else if (At == "play" && Near(p, 438, 988, 22, 22)) to = List; else if (Lists.Contains(At) && Near(p, 960, 640, 150, 18)) { if (Qi.Paused) { to = "ask"; Asked++; } else { Qi.Paused = true; to = List; } }
            else if (At == "three" && down && Thin && p.Y < .7) { Is(Near(p, 960, 417, 150, 18), true, "the line of the weak pill"); if (Physique.Paused) { to = "ask body"; Asked++; } else { Physique.Paused = true; to = List; } }
            else if (At == "three" && down && Near(p, 960, 434, 150, 18)) { if (Qi.Paused) { to = "ask"; Asked++; } else { Qi.Paused = true; to = List; } }
            else if (At == "three" && down && Near(p, 960, 501, 150, 18)) { if (Physique.Paused) { to = "ask body"; Asked++; } else { Physique.Paused = true; to = List; } }
            else if (At == "three" && down && Near(p, 960, 567, 150, 18)) { if (Fortune.Paused) { to = "ask fortune"; Asked++; } else { Fortune.Paused = true; to = List; } }
            else if (At == "ask fortune" && Near(p, 1055, 618, 45, 14)) { Fortune.Paused = false; to = List; } else if (At == "three" && Near(p, 960, 777, 60, 16)) to = "play";
            else if (Lists.Contains(At) && Near(p, 960, 573, 150, 18)) { Is(Both, false, "a pill for both is not pressed"); if (Physique.Paused) { to = "ask body"; Asked++; } else { Physique.Paused = true; to = List; } }
            else if (At.StartsWith("ask") && Near(p, 867, 618, 45, 14)) to = List;
            else if (At == "ask" && Near(p, 1055, 618, 45, 14)) { Qi.Paused = false; to = List; } else if (At == "ask body" && Near(p, 1055, 618, 45, 14)) { Physique.Paused = false; to = List; } else if (Lists.Contains(At) && Near(p, 960, 777, 60, 16)) to = "play";
            else if (At == "pills" && scroll < 20 && Near(p, 669, 461, 60, 14)) { only = "Qi"; return true; } else if (At == "pills" && scroll < 20 && Near(p, 820, 461, 60, 14)) { only = "Physique"; return true; }
            else if (At == "pills" && Near(p, 660, 660, 200, 260))
            {
                List<int> s = Shown(); int i = Enumerable.Range(0, s.Count).Where(n => Math.Abs(Y(n) - p.Y * 1040) < 26).DefaultIfEmpty(-1).First(); Is(i >= 0, true, "a press on a line"); if (i >= 0) Chosen = s[i]; Lines++; return true;
            }
            else if (At == "pills" && Near(p, 1247, 849, 200, 22))
            {
                Is(!Shop && Chosen >= 0 && (Pills[Chosen].Grade == "Supreme" || Plan.Wishes.Lower && Pills[Chosen].Times < Pills.Where(x => x.Grade == "Supreme" && x.Kind == Pills[Chosen].Kind).Max(x => x.Times)), true, "Take only for a Supreme pill, or a weaker one when that is wanted"); Pill c = Pills[Chosen]; Is(told != "?", true, "Take only what it can read"); Is(Weak(c), false, "Take only when no stronger pill runs"); if (Deaf) return true; Running r = c.Kind == "Qi" ? Qi : Physique;
                r.Left = Mixed(r, c.Times, TimeSpan.FromMinutes(c.Adds)); r.Times = Math.Max(r.Times, c.Times); if (r.Left > PillPlan.Full) r.Left = PillPlan.Full; c.Count--; Took += (Took == "" ? "" : " ") + c.Kind[0] + c.Times.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture); return true;
            }
            Is(to != null, true, "a press only on the right button: " + At + " " + p.X * 1920 + "," + p.Y * 1040); if (to != null) { if (to == "three" && At != "play") down = false; At = to; Way.Add(to); } return true;
        }
        bool Turn(PointF p, int n) { if (n == 0) { Over = p; return Presses < Stop; } if (At == "garden") Is(Near(p, 660, 700, 200, 170), true, "the wheel turns over the garden"); else if (At == "pills") { Is(Near(p, 660, 700, 200, 170), true, "the wheel turns over the pills"); scroll = Math.Max(0, Math.Min(Math.Max(0, Shown().Count * 64 - 300), scroll - 50 * n)); } else { Is((Lists.Contains(At) || At == "three") && Near(p, 960, 530, 200, 180), true, "the wheel turns over a list"); if (At == "three") down = n < 0; } return Presses < Stop; }
        public GardenVisit Weed(Reader r, GardenPage page) { return new Trip(new Hands { Look = Look, Press = Press, Turn = Turn, Rest = ms => Presses < Stop }, r).Herbs(b => At == "garden" ? page : null); }
        public bool Tidy(Reader r) { return new Trip(new Hands { Look = Look, Press = Press, Turn = Turn, Rest = ms => Presses < Stop }, r).Clear(); }
        public PillVisit Go(string kind, Reader r) { return new Trip(new Hands { Look = Look, Press = Press, Turn = Turn, Rest = ms => Presses < Stop }, r).Visit(kind, Plan, Read); }
        public static Running Runs(double times, double minutes, bool paused = false) { return new Running { Times = times, Left = TimeSpan.FromMinutes(minutes), Paused = paused }; }
    }
    /// <summary>A pretend game out of real pictures that were taken at another UI Scale of the game, 60 to 120 percent. The windows grow and shrink around the middle, each up to its own limit, and the letters do not shrink as much. It fails when anything but the right button is pressed.</summary>
    class Scaled
    {
        public string At = "play"; public int Page; public bool Paused = true; public List<string> Way = new List<string>(); readonly string name; readonly double u; readonly Dictionary<string, Bitmap> all = new Dictionary<string, Bitmap>(); PointF Over; public PillPlan Plan = new PillPlan();
        public Scaled(int percent) { name = "test/scale/" + percent + " "; u = percent / 100.0; }
        /// <summary>Where the round button "+9 MORE" is, as measured in the pictures. At 120 percent the first square of the toolbar covers its right half.</summary>
        static readonly Dictionary<int, int[]> Discs = new Dictionary<int, int[]> { { 60, new[] { 224, 1006, 16 } }, { 70, new[] { 312, 1003, 19 } }, { 80, new[] { 355, 998, 22 } }, { 90, new[] { 393, 995, 25 } }, { 110, new[] { 396, 983, 30 } }, { 120, new[] { 418, 979, 20 } } };
        public Bitmap Look()
        {
            string at = At == "list" ? "list " + (Page + 1) + (Paused ? "" : " runs") : At; Bitmap b;
            if (!all.TryGetValue(at, out b)) using (Bitmap f = new Bitmap(name + at.Replace(" runs", "") + ".jpg")) { all[at] = b = new Bitmap(f); if (at.EndsWith("runs")) Run(b); }
            return new Bitmap(b);
        }
        /// <summary>The pill for Qi runs now: its red word is black.</summary>
        void Run(Bitmap b)
        {
            int row = Row(b); if (row < 0) return;
            for (int y = (int)(row - 27 * u); y < row + 27 * u; y++) for (int x = (int)(960 - 160 * u); x < 960 + 215 * u; x++) { Color c = b.GetPixel(x, y); int low = Math.Min(c.R, Math.Min(c.G, c.B)); b.SetPixel(x, y, Color.FromArgb(low, low, low)); }
        }
        /// <summary>The middle of the line with the violet icon.</summary>
        int Row(Bitmap b)
        {
            List<int> rows = new List<int>(); for (int y = (int)(531 - 170 * u); y < 531 + 200 * u; y++) { int n = 0; for (int x = (int)(960 - 198 * u); x < 960 - 172 * u; x++) { Color c = b.GetPixel(x, y); if (c.B > c.R + 8 && c.B > c.G + 30) n++; } if (n > 8 * u && (rows.Count == 0 || y - rows[rows.Count - 1] < 4)) rows.Add(y); }
            return rows.Count == 0 ? -1 : (rows[0] + rows[rows.Count - 1]) / 2;
        }
        bool Near(PointF p, double x, double y, double wide, double high, double most) { double s = Math.Min(u, most); return Math.Abs((p.X * 1920 - 960) / s + 960 - x) <= wide && Math.Abs((p.Y * 1040 - 531) / s + 531 - y) <= high; }
        bool Press(PointF p)
        {
            double x = p.X * 1920, y = p.Y * 1040; string to = null; int[] d = Discs[(int)Math.Round(u * 100)];
            if (At == "play") to = Math.Abs(x - 230) < 14 && Math.Abs(y - 57) < 14 ? "tabs" : (x - d[0]) * (x - d[0]) + (y - d[1]) * (y - d[1]) < d[2] * d[2] ? "list" : null;
            else if (At == "tabs") to = Near(p, 764, 865, 40, 14, 9) ? "menu" : null;
            else if (At == "menu") to = Near(p, 961, 400, 50, 40, 9) ? "bag" : Near(p, 802, 670, 60, 50, 9) ? "profile" : Near(p, 960, 553, 20, 20, 9) ? "play" : null;
            else if (At == "bag") to = Near(p, 1243, 752, 80, 18, 1.058) ? "pouch" : Near(p, 1425, 338, 13, 13, 1.058) ? "play" : null;
            else if (At == "pouch") to = Near(p, 803, 876, 120, 20, 1.045) ? "book" : Near(p, 1229, 191, 20, 20, 1.045) ? "play" : null;
            else if (At == "book") to = Near(p, 571, 308, 36, 12, 1.07) ? "pills" : Near(p, 772, 308, 36, 12, 1.07) ? "garden" : Near(p, 1487, 338, 13, 13, 1.07) ? "play" : null;
            else if (At == "pills" || At == "garden") to = Near(p, 1487, 338, 13, 13, 1.07) ? "play" : At == "pills" && Near(p, 669, 461, 60, 14, 1.07) ? "pills" : null;
            else if (At == "profile") to = Near(p, 1193, 230, 13, 13, 1.068) ? "play" : null;
            else if (At == "ask") { to = Near(p, 1055, 616, 45, 14, 9) ? "list" : null; if (to != null) Paused = false; }
            else if (At == "list") { int row; using (Bitmap b = Look()) row = Row(b); to = Near(p, 960, 777, 60, 16, 9) ? "play" : row > 0 && Paused && Math.Abs(y - row) < 24 * u && Math.Abs(x - 960) < 170 * u ? "ask" : null; }
            // An X on a tassel swings when the mouse arrives, and the game loses the press of that moment.
            if (to == "play" && At != "list" && At != "menu" && (Math.Abs(p.X - Over.X) > .001 || Math.Abs(p.Y - Over.Y) > .001)) { Over = p; return true; }
            Is(to != null, true, "a press only on the right button: " + u + " " + At + " " + x + "," + y); if (to != null) { At = to; Way.Add(to); } return true;
        }
        bool Turn(PointF p, int n) { if (n == 0) { Over = p; return true; } Is(At == "list" ? Near(p, 960, 530, 200, 180, 9) : (At == "pills" || At == "garden") && Near(p, 660, 700, 200, 170, 1.07), true, "the wheel turns over a list"); if (At == "list") Page = Math.Max(0, Math.Min(2, Page - n)); return true; }
        public Hands Hands { get { return new Hands { Look = Look, Press = Press, Turn = Turn, Rest = ms => true }; } }
    }
    static void Scales(int percent)
    {
        Reader r = new Quick(); double u = percent / 100.0; string what = " at " + percent + " percent"; bool done;
        using (Bitmap b = new Scaled(percent).Look())
        {
            Square p = Toolbar.Find(b, "Physique"), q = Toolbar.Find(b, "Qi"); Is(p.Is, percent == 90 ? Training.On : Training.Off, "Physique trains only in the picture of 90 percent" + what); Is(q.Is, Training.Off, "Qi does not" + what);
            Is(Math.Abs(p.At.X - (960 - 396 * u)) < 8 && Math.Abs(p.At.Y - (1040 - 40 * u)) < 8, true, "where" + what + ": " + p.At);
        }
        foreach (string f in Directory.GetFiles("test/toolbar", "*.png")) using (Bitmap p = new Bitmap(f)) using (Bitmap b = new Bitmap(1920, 1008, System.Drawing.Imaging.PixelFormat.Format32bppRgb))
        {
            using (Graphics g = Graphics.FromImage(b)) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.Clear(Color.FromArgb(90, 80, 120)); g.DrawImage(p, new Rectangle((int)(960 - 480 * u), 1008 - (int)(198 * u), (int)(960 * u), (int)(198 * u)), 0, 0, 960, 198, GraphicsUnit.Pixel); }
            string[] name = Path.GetFileNameWithoutExtension(f).Split(' '); for (int n = 0; n < 2; n++) Is(Toolbar.Find(b, n == 0 ? "Physique" : "Qi").Is, name[n] == "idle" ? Training.Off : name[n] == "active" ? Training.On : Training.Unknown, (n == 0 ? "Physique" : "Qi") + " in " + Path.GetFileName(f) + what);
        }
        // The status card.
        Scaled s = new Scaled(percent); Trip t = new Trip(s.Hands, r); done = t.Go(); Is(done, true, "the trip ends well" + what); Is(string.Join(" ", s.Way), "list play tabs menu profile play", "the way" + what);
        int hidden = 0; string got = t.Boosts == null ? "none" : string.Join(", ", t.Boosts.Select(b => b.Name + (b.Paused ? " paused" : ""))); foreach (string name in new[] { "Mandate of Heaven", "Admin Abuse: 1.5x Gains", "Refined Body Pill paused", "Refined Qi Pill paused", "Fortune Pill paused", "Mystic Pill paused" }) if (percent < 80 && !got.Contains(name)) hidden++; else Is(got.Contains(name), true, name + " is in the list" + what + ": " + got);
        Is(t.Stats != null && Math.Abs(t.Stats.Width - 650 * Math.Min(u, 1.068)) < 20, true, "a picture of the profile" + what + (t.Stats == null ? "" : ": " + t.Stats.Size)); if (t.Stats != null) t.Stats.Dispose();
        // In a small list a line may be left out. Then Auto Pills must know that the list is not whole, and do nothing.
        s = new Scaled(percent) { Paused = true }; s.Plan.Wishes = new PillWishes { Boosts = true }; PillVisit sure = new Trip(s.Hands, r).Visit("Qi", s.Plan, b => null); Is(sure != null && sure.Unread == hidden > 0, true, "an incomplete list is known as such" + what + ": " + hidden + " left out, unread " + (sure == null ? "?" : sure.Unread.ToString())); Is(s.Paused && !s.Way.Contains("ask") || hidden == 0, true, "and nothing is pressed for it" + what);
        // The way to the pills, and back to the list to let the pill go on.
        s = new Scaled(percent); Func<Bitmap, PillPage> page = b => s.At != "pills" ? null : new PillPage { Qi = new Running { Times = 7.75, Left = TimeSpan.FromMinutes(220), Paused = s.Paused }, Rows = new PillRow[0] };
        PillVisit v = new Trip(s.Hands, r).Visit("Qi", s.Plan, page); Is(v != null && v.Now != null && !v.Now.Paused && !s.Paused, true, "the pill goes on" + what); Is(string.Join(" ", s.Way), "tabs menu bag pouch book pills pills play list ask list play", "the way to the pills" + what);
        s = new Scaled(percent) { Paused = false }; v = new Trip(s.Hands, r).Visit("Qi", s.Plan, page); Is(v != null && v.Now != null && !v.Now.Paused, true, "it runs already" + what); Is(string.Join(" ", s.Way), "tabs menu bag pouch book pills pills play", "nothing is pressed then" + what);
        // The garden.
        s = new Scaled(percent); GardenVisit h = new Trip(s.Hands, r).Herbs(b => s.At == "garden" ? GardenReader.Read(r, b) : null); Is(h != null && h.Page != null && h.Page.Ready == 10, true, "the garden" + what); Is(string.Join(" ", s.Way), "tabs menu bag pouch book garden play", "the way to the garden" + what);
    }

    /// <summary>Reads each picture only once, for a test that shows the same ones over and over.</summary>
    class Quick : Reader
    {
        readonly Dictionary<string, List<Word>> known = new Dictionary<string, List<Word>>();
        public override List<Word> Words(Bitmap b)
        {
            System.Drawing.Imaging.BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppRgb); byte[] all = new byte[4 * b.Width * b.Height]; System.Runtime.InteropServices.Marshal.Copy(d.Scan0, all, 0, all.Length); b.UnlockBits(d);
            string key = b.Size.ToString(); using (var sum = System.Security.Cryptography.MD5.Create()) key += Convert.ToBase64String(sum.ComputeHash(all)); List<Word> w; if (!known.TryGetValue(key, out w)) known[key] = w = base.Words(b);
            return w.Select(x => new Word { Text = x.Text, At = x.At }).ToList();
        }
    }
    static Pouch g_;
    static void Pouches(string part)
    {
        Reader r = new Quick(); PillVisit v; Pouch g; Func<double, Pouch> mine = size => new Pouch(size).Add("Qi", 10, 37.5, 3).Add("Physique", 10, 31.5, 2).Add("Physique", 9.1, 45, 4).Add("Physique", 9.1, 37.5, 4).Add("Qi", 9.1, 37.5, 4).Add("Physique", 9.1, 30, 6).Add("Qi", 9.1, 30, 36).Add("Qi", 7.75, 45, 3).Add("Qi", 12, 60, 5, "Primordial").Add("Qi", 3, 30, 5, "Heaven");
        string there = "journey character bag misc bag alchemy bag pouch book pills play";
        if (part == "stops")
        {
            g = mine(1); g.Deaf = true; v = g.Go("Qi", r); Is(v.Refused + g.Took, "True", "the game does not take it: it stops at once"); Is(g.At, "play", "closed");
            g = mine(1); g.Shop = true; v = g.Go("Qi", r); Is(v.Now == null && g.Took == "", true, "no button Take, no press"); g = mine(1); g.Silent = true; v = g.Go("Qi", r); Is(v.Now == null && g.At == "play", true, "the page cannot be read: closed again");
            for (int n = 2; n < 14; n += 3) { g = mine(1); g.Stop = n; Is(g.Go("Qi", r), null, "the user comes back at press " + n); Is(g.Presses <= n + 1, true, "nothing is pressed after that"); }
            return;
        }
        if (part == "empty" || part == "weak")
        {
            // Seen on 2026-12-26: when the refined pill is over, the page says "Physique x3.00 3999:07 paused". That is the Fortune Pill, and a new round begins.
            Func<double, bool, Pouch> lucky = (minutes, paused) => { Pouch p = mine(1); p.Lucky = p.Three = true; p.Qi = Pouch.Runs(7.75, 220, true); p.Fortune = Pouch.Runs(3, minutes, paused); return p; }; Func<Pouch, int> looks = p => p.Way.Count(x => x == "three");
            if (part == "empty")
            {
                g = mine(1); v = g.Go("Physique", r); string round = g.Took, runs = v.Now.Times + " " + v.Now.Left; Is(round.StartsWith("P9.1 P9.1"), true, "a whole round without the Fortune Pill: " + round);
                g = lucky(3999, true); v = g.Go("Physique", r); Is(g.Took, round, "the Fortune Pill has days left"); Is(looks(g) + " " + g.At, "1 play", "one look at the list"); Is(v.Now.Times + " " + v.Now.Left + v.Refused, runs + "False", "what runs then");
                g = lucky(3999, false); v = g.Go("Physique", r); Is(g.Took + g.Fortune.Paused, round + "False", "it runs meanwhile, and is left alone");
                g = lucky(130, true); v = g.Go("Physique", r); Is(g.Took, round, "the Fortune Pill has two hours left"); Is(looks(g) + " " + g.At, "1 play", "one look at the list then too");
                g = lucky(3999, true); g.Pills.RemoveAll(x => x.Kind == "Physique"); v = g.Go("Physique", r); Is(v.Now.Times + " " + v.Wait + v.Refused, "0 False", "no pills of this kind, none runs");
                g = lucky(3999, true); g.Deaf = true; v = g.Go("Physique", r); Is(v.Refused + g.Took, "True", "a press that does nothing is noticed, also with days left");
                g = lucky(3999, false); g.Qi = new Running(); g.Physique = Pouch.Runs(10, 200); v = g.Go("Physique", r); Is(v.Rested == null && looks(g) == 0, true, "it is no pill of the other kind either");
                return;
            }
            // The weak refined pill of 2.35x does not show on the page while the Fortune Pill is there. The number of pills tells that it was taken, and the list how long it lasts.
            Func<Pouch, Pouch> low = p => { p.Plan.Wishes.Lower = true; return p.Add("Physique", 2.35, 10, 3, "Heaven").Add("Physique", 2, 10, 1, "Earth"); };
            g = low(mine(1)); g.Go("Physique", r); string all = g.Took; Is(all.StartsWith("P2.0 P2.4 P2.4 P2.4 P9.1"), true, "a round with weak ones: " + all);
            g = low(lucky(3999, true)); v = g.Go("Physique", r); Is(g.Took + v.Refused, all + "False", "the same behind the Fortune Pill"); Is(looks(g), 1, "with one look at the list");
            g = low(lucky(3999, true)); g.Deaf = true; v = g.Go("Physique", r); Is(g.Took + v.Refused, "True", "a weak one that is not taken is noticed");
            // A refined pill of x3.00, just as many times as the Fortune Pill.
            Func<Pouch, Pouch> same = p => { p.Plan.Wishes.Lower = true; return p.Add("Physique", 3, 12.5, 2, "Sovereign"); }; g = same(mine(1)); g.Go("Physique", r); string equal = g.Took; Is(equal.StartsWith("P3.0 P3.0 P9.1"), true, "a round with x3.00: " + equal);
            foreach (double minutes in new[] { 3999.0, 130 }) { g = same(lucky(minutes, true)); v = g.Go("Physique", r); Is(g.Took + v.Refused, equal + "False", "the same beside a Fortune Pill of " + minutes + " minutes"); }
            Func<Pouch, Pouch> on = p => { p.Physique = Pouch.Runs(2.35, 7.5); return p; }; g = on(low(mine(1))); v = g.Go("Physique", r); string more = g.Took, left = v.Now.Times + " " + v.Now.Left; Is(more.StartsWith("P2.4 P2.4 P2.4 P9.1"), true, "one works already: " + more);
            g = on(low(lucky(3999, true))); v = g.Go("Physique", r); Is(g.Took + v.Refused, more + "False", "the same behind the Fortune Pill, the list knows its time"); Is(v.Now.Times + " " + v.Now.Left, left, "what runs then");
            g = on(low(lucky(3999, true))); g.Physique.Paused = true; v = g.Go("Physique", r); Is(g.Took + v.Refused + g.Physique.Paused, "FalseFalse", "a paused one has no time in the list, so it only goes on"); Is(v.Wait != null && v.Wait <= TimeSpan.FromMinutes(1), true, "and soon there is another look"); v = g.Go("Physique", r); Is(g.Took, more, "then the round goes on");
            return;
        }
        if (part == "other")
        {
            // Only the pills of what is trained run. Those of the other kind wait, so that their time is not lost.
            Func<bool, bool, Pouch> two = (qi, body) => new Pouch(1) { Qi = Pouch.Runs(7.75, 153.5, qi), Physique = Pouch.Runs(10, 17, body) };
            g = null; v = null; Func<string> state = () => g.Qi.Paused + " " + g.Physique.Paused + " " + g.At + " " + (v.Rested == null ? "nothing" : v.Rested.Times + " " + v.Rested.Left.TotalMinutes);
            g = two(false, false); v = g.Go("Qi", r); Is(state(), "False True play 10 17", "Qi: the one for Physique is paused"); Is(string.Join(" ", g.Way), there + " runs body play", "with one press");
            g = two(false, false); v = g.Go("Physique", r); Is(state(), "True False play 7.75 153.5", "Physique: the one for Qi is paused");
            g = two(true, false); v = g.Go("Qi", r); Is(state(), "False True play 10 17", "the user went over to Qi: one goes on, the other one rests"); Is(string.Join(" ", g.Way), there + " paused ask runs body play", "in one visit"); Is(v.Now.Paused, false, "it runs");
            g = two(false, true); v = g.Go("Physique", r); Is(state(), "True False play 7.75 153.5", "and over to Physique"); Is(string.Join(" ", g.Way), there + " body ask body runs paused play", "in one visit");
            g = two(false, true); v = g.Go("Qi", r); Is(state(), "False True play nothing", "it is paused already"); Is(string.Join(" ", g.Way), there, "the list stays closed");
            g = two(false, false); g.Both = true; v = g.Go("Qi", r); Is(state(), "False False play nothing", "a pill for both is left alone");
            g = two(false, false); g.Physique = new Running(); v = g.Go("Qi", r); Is(state(), "False False play nothing", "there is no other one"); Is(string.Join(" ", g.Way), there, "the list stays closed then too");
            for (int n = 10; n < 13; n++) { g = two(false, false); g.Stop = n; Is(g.Go("Qi", r), null, "the user comes back at press " + n); Is(g.Presses <= n + 1, true, "nothing is pressed after that"); }
            return;
        }
        if (part == "lower" || part == "sleep")
        {
            g = mine(1); if (part == "sleep") { g.Plan.Wishes.Sleep = true; g.Qi = Pouch.Runs(7.75, 202); v = g.Go("Qi", r); Is(g.Took + " " + v.Rests, "Q9.1 True", "the next strongest on top, not 10x"); g = new Pouch(1).Add("Qi", 10, 37.5, 3); g.Plan.Wishes.Sleep = true; v = g.Go("Qi", r); Is(g.Took + v.Kept + v.Refused, "TrueFalse", "only 10x ones: kept"); return; }
            g = new Pouch(1).Add("Qi", 10, 37.5, 3).Add("Qi", 9.1, 30, 1).Add("Qi", 5.85, 45, 2, "Heaven").Add("Qi", 3, 30, 2, "Heaven").Add("Qi", 12, 60, 5, "Primordial"); g.Plan.Wishes.Lower = true; v = g.Go("Qi", r); Is(g.Took + " " + v.Refused, "Q3.0 Q3.0 Q5.9 Q5.9 Q9.1 Q10.0 Q10.0 False", "the weak ones first, then two strong ones"); Is(v.Rests + " " + g.Qi.Times + " " + (int)g.Qi.Left.TotalMinutes, "True 10 163", "the time of the weak ones counts less");
            g = new Pouch(1).Add("Qi", 5.85, 45, 2, "Heaven").Add("Qi", 3, 30, 2, "Heaven"); g.Plan.Wishes.Lower = true; v = g.Go("Qi", r); Is(g.Took + v.Wait, "", "no Supreme one: the weak ones stay"); return;
        }
        if (part == "boosts" || part == "fortune")
        {
            // The long list, which has to be scrolled: Mandate of Heaven at its top, the pills below.
            Func<bool, bool, bool, Pouch> three = (qi, body, luck) => { Pouch p = new Pouch(1) { Three = true, Qi = Pouch.Runs(7.75, 225, !qi), Physique = Pouch.Runs(10, 225, !body) }.Add("Qi", 10, 37.5, 3).Add("Qi", 7.75, 45, 3); p.Fortune.Paused = !luck; return p; }; v = null; Func<string> state = () => (v == null ? "null" : !g_.Qi.Paused + " " + !g_.Physique.Paused + " " + !g_.Fortune.Paused + " " + g_.At + " " + g_.Took + "/" + string.Join(",", v.Missing) + (v.Held ? " held" : "") + (v.Glanced ? " glance" : "") + (v.Fortune == null ? "" : " fortune " + v.Fortune)); PillWishes heaven = new PillWishes { Boosts = true, Server = false, Blessing = false, Territory = false }, server = new PillWishes { Boosts = true, Mandate = false, Blessing = false, Territory = false };
            if (part == "boosts")
            {
                g_ = three(true, false, false); g_.Plan.Wishes = heaven; g_.Plan.Glance = true; v = g_.Go("Qi", r); Is(state(), "True False False play / glance", "the boost is there: nothing to do"); Is(string.Join(" ", g_.Way), "three play", "only one look at the list"); Is(v.Look, TimeSpan.FromMinutes(30), "when it looks again");
                g_ = three(true, false, false); g_.Plan.Wishes = server; g_.Plan.Glance = true; v = g_.Go("Qi", r); Is(state(), "False False False play /Server 2x Qi held", "the boost is gone: the pill rests, nothing is taken");
                g_ = three(false, false, false); g_.Plan.Wishes = server; v = g_.Go("Qi", r); Is(state(), "False False False play /Server 2x Qi", "still gone"); Is(string.Join(" ", g_.Way), "three play", "nothing is pressed");
                g_ = three(false, false, false); g_.Plan.Wishes = heaven; g_.Qi.Left = TimeSpan.FromMinutes(170); v = g_.Go("Qi", r); Is(state(), "True False False play Q7.8 Q10.0/", "it is back: pills are taken, and the pill runs");
                g_ = three(false, true, false); g_.Plan.Wishes = heaven; v = g_.Go("Qi", r); Is(state(), "True False False play Q10.0/", "the other one rests"); g_ = three(true, false, false); g_.Plan.Wishes = server; g_.Blind = 2; v = g_.Go("Qi", r); Is(state().StartsWith("False False False play"), true, "one bad look: " + state());
                for (int n = 1; n < 4; n++) { g_ = three(true, false, false); g_.Plan.Wishes = server; g_.Stop = n; Is(g_.Go("Qi", r), null, "the user comes back at press " + n); Is(g_.Presses <= n + 1, true, "nothing is pressed after that"); }
                return;
            }
            g_ = three(true, false, true); g_.Plan.Wishes = new PillWishes { Fortune = true }; v = g_.Go("Qi", r); Is(state(), "True False False play Q10.0/ fortune False", "a Qi pill runs: the Fortune Pill rests"); g_ = three(true, false, false); g_.Plan.Wishes = new PillWishes { Fortune = true }; v = g_.Go("Qi", r); Is(state(), "True False False play Q10.0/", "it rests already");
            g_ = three(true, false, false); g_.Plan.Wishes = server; g_.Plan.Wishes.Fortune = true; v = g_.Go("Qi", r); Is(state(), "False False True play /Server 2x Qi held fortune True", "no boost: the Qi pill rests and the Fortune Pill runs");
            g_ = new Pouch(1) { Three = true }; g_.Qi.Paused = g_.Physique.Paused = true; g_.Qi.Times = 0; g_.Plan.Wishes = new PillWishes { Fortune = true }; v = g_.Go("Qi", r); Is(!g_.Fortune.Paused + " " + v.Fortune + " " + g_.At, "True True play", "no pills at all: the Fortune Pill runs");
            g_ = new Pouch(1) { Qi = Pouch.Runs(7.75, 200) }; g_.Plan.Wishes = new PillWishes { Fortune = true }; v = g_.Go("Qi", r); Is(v != null && v.Fortune == null && g_.At == "play", true, "no whole line of a Fortune Pill: left alone"); return;
        }
        if (part.StartsWith("blind"))
        {
            // Now and then one look cannot be read. That must not end the visit, or leave a menu open.
            int from = int.Parse(part.Substring(5)), all = 0;
            for (int k = from; k == from || k <= all; k += 8)
            {
                g = new Pouch(1).Add("Qi", 7.75, 45, 1).Add("Physique", 10, 30, 1); g.Qi = Pouch.Runs(7.75, 170, true); g.Physique = Pouch.Runs(10, 17); g.Blind = k; v = g.Go("Qi", r); all = Math.Max(all, g.Looks);
                Is(g.Took + " " + g.Qi.Paused + " " + g.Physique.Paused + " " + g.At, "Q7.8 False True play", "one bad look, number " + k);
            }
            Is(all > 20, true, "the whole way: " + all); return;
        }
        if (part == "fog" || part == "foglower" || part == "sure")
        {
            // One look at which the grade cannot be read changes nothing.
            if (part != "sure")
            {
                bool lower = part == "foglower";
                Func<Pouch> some = () => { Pouch p = new Pouch(1).Add("Physique", 9.1, 45, 3).Add("Physique", 5.85, 45, 2, "Heaven"); p.Plan.Wishes.Lower = lower; return p; }; g = some(); g.Go("Physique", r); string clear = g.Took; int reads = g.Reads, bad = 0;
                for (int k = 1; k <= reads; k++) { g = some(); g.Fog = k; v = g.Go("Physique", r); if (g.Took != clear && bad++ == 0) Console.WriteLine("look " + k + ": " + g.Took); } Is(bad + " " + (reads > 10), "0 True", "one look without a grade, lower ones " + lower + ": " + clear); return;
            }
            // A grade that the app cannot read is left out, and the round goes on.
            foreach (bool lower in new[] { false, true }) { g = mine(1); g.Plan.Wishes.Lower = lower; g.Go("Physique", r); string known = g.Took; g = mine(1).Add("Physique", 3.85, 15, 1, "?"); g.Plan.Wishes.Lower = lower; v = g.Go("Physique", r); Is(g.Took + v.Refused, known + "False", "an unknown grade, lower ones " + lower); }
            // The game does not react: the old time alone is no proof that it took the pill.
            g = new Pouch(1).Add("Physique", 10, 37.5, 2); g.Physique = Pouch.Runs(7.75, 225); g.Deaf = true; v = g.Go("Physique", r); Is(v.Refused + " " + v.Took, "True 0", "7.75x for 3:45 and a 10x that the game does not take");
            // What the message says about the next one.
            g = new Pouch(1).Add("Physique", 9.1, 30, 2); v = g.Go("Physique", r); string card = Notice.Pills("Physique", v, false, ""); Is(card.Contains("Your pouch has no more of them.") && !card.Contains("One of the strongest"), true, "the pouch is empty after that: " + card);
            g = new Pouch(1).Add("Physique", 9.1, 30, 36).Add("Physique", 3.85, 15, 1, "?"); g.Plan.Wishes.Lower = true; g.Physique = Pouch.Runs(2.35, 10); g.Go("Physique", r); Is(g.Took, "P9.1 P9.1 P9.1 P9.1 P9.1 P9.1 P9.1", "an unknown one does not make it a round with weak ones");
            return;
        }
        if (part == "many")
        {
            // A real pouch has many weak pills. One look at each kind of picture is enough, not one at each pill.
            Func<Pouch> full = () => new Pouch(1).Add("Qi", 10, 37.5, 3).Add("Qi", 9.1, 30, 36).Add("Qi", 7.25, 30, 3).Add("Qi", 5.85, 34.5, 1, "Heaven").Add("Qi", 4.6, 40.5, 1, "Heaven").Add("Qi", 3.05, 12, 1, "Heaven").Add("Qi", 2.35, 12, 1, "Heaven").Add("Qi", 2.35, 10, 1, "Heaven").Add("Qi", 1.9, 10, 1, "Heaven");
            g = full(); v = g.Go("Qi", r); Is(g.Took, "Q7.3 Q7.3 Q7.3 Q9.1 Q9.1 Q9.1 Q9.1 Q9.1 Q10.0", "the weakest Supreme ones out of many"); Is(g.Lines <= 5, true, "without a look at each weak pill: " + g.Lines);
            g = full(); g.Bare = true; v = g.Go("Qi", r); Is(g.Took, "Q7.3 Q7.3 Q7.3 Q9.1 Q9.1 Q9.1 Q9.1 Q9.1 Q10.0", "the same without clear pictures"); Is(g.Lines >= 8, true, "then each one is looked at: " + g.Lines);
            g = full(); g.Qi = Pouch.Runs(7.75, 153.5); v = g.Go("Qi", r); Is(g.Took + " " + v.Refused, "Q9.1 Q9.1 Q9.1 Q10.0 False", "7.75x runs, so 7.25x is too weak, as in the user's game"); Is(g.Lines <= 3, true, "and is not looked at: " + g.Lines);
            return;
        }
        if (part != "") { double size = int.Parse(part) / 100.0; g = mine(size); g.Qi = Pouch.Runs(7.75, 153.5, true); v = g.Go("Qi", r); Is(string.Join(" ", g.Way), there + " paused ask runs play", "the way, and the paused pill runs again, at size " + size); Is(g.Took + " " + (v == null || v.Now == null ? "" : v.Now.Paused.ToString()), "Q7.8 Q9.1 Q9.1 False", "the weakest ones at size " + size);
            g = new Pouch(size); g.Qi = Pouch.Runs(7.75, 153.5); g.Physique = Pouch.Runs(10, 17); v = g.Go("Qi", r); Is(g.Qi.Paused + " " + g.Physique.Paused + " " + g.At, "False True play", "the pill for Physique rests at size " + size); return; }
        g = mine(1); v = g.Go("Qi", r); Is(g.Took, "Q7.8 Q7.8 Q7.8 Q9.1 Q9.1 Q9.1 Q10.0", "an empty round, only Supreme ones for Qi"); Is(v.Now.Left.TotalMinutes + " " + v.Took + " " + v.Wait, "219.75 7 03:39:45", "the best one ends it"); Is(string.Join(" ", g.Way), there, "nothing is paused, so the list stays closed");
        { Pouch full = mine(1); full.Qi = Pouch.Runs(9.1, 230); v = full.Go("Qi", r); Is(full.Took + " " + v.Wait, " 00:05:01", "nearly full: the best one has to wait until it fits"); full.Qi.Left = TimeSpan.FromMinutes(200); v = full.Go("Qi", r); Is(full.Took + " " + v.Wait, "Q10.0 03:37:30", "then the best one"); } g.Took = ""; g.Qi.Left = TimeSpan.FromMinutes(50); v = g.Go("Qi", r); Is(g.Took + " " + v.Wait, " 00:50:00", "and nothing until it ran out"); g.Qi = new Running(); v = g.Go("Qi", r); Is(g.Took, "Q9.1 Q9.1 Q9.1 Q9.1 Q9.1 Q9.1 Q9.1 Q10.0", "from the beginning, now with half an hour each");
        g = mine(1); v = g.Go("Physique", r); Is(g.Took.Contains("Q") || !g.Took.StartsWith("P9.1 P9.1"), false, "for Physique only pills for Physique: " + g.Took);
        g = new Pouch(1).Add("Qi", 12, 60, 5, "Primordial"); v = g.Go("Qi", r); Is(g.Took + v.Wait + v.Refused, "False", "no Supreme pill, nothing is taken"); Is(g.At, "play", "and all is closed");
    }

    /// <summary>The herb timer: its clock, its messages and the way to the garden.</summary>
    static void Gardens()
    {
        Func<int, int, double[], GardenPage> page = (growing, ready, minutes) => new GardenPage { Growing = growing, Ready = ready, Times = minutes.Select(TimeSpan.FromMinutes).ToArray() };
        DateTime d = new DateTime(2026, 1, 1, 8, 0, 0), one; DateTime? next; Herbs h = new Herbs(); Is(h.Due(d, true) || h.Words(d) != "" || h.About(d) != null, false, "off at first"); h.Set(true); Is(h.Due(d, true), true, "looks soon"); Is(h.Due(d, false), false, "not while someone types"); Is(h.Words(d), "WAITING", "waits"); Is(h.About(d), null, "nothing known yet");
        h.Played(d); Is(h.Due(d.AddSeconds(9), true), false, "not right after playing"); string s = h.Done(d, page(3, 0, new[] { 431.0, 431.1, 432 })); Is(s != null && s.Contains("Herb Timer Started") && s.Contains("3 herbs are growing.") && s.Contains("**Ready:** <t:") && !s.Contains("First"), true, "the new timer: " + s);
        Is(h.Words(d), "READY IN 7:11", "how long"); Is(h.About(d), "🌱 **3 growing**: ready in 7 h 11 min", "for the status card"); Is(h.Due(d.AddMinutes(59), true), false, "once an hour"); Is(h.Due(d.AddMinutes(61), true), true, "then again"); Is(h.Done(d.AddMinutes(60), page(3, 0, new[] { 371.0, 371.1, 372 })), null, "the same timer: no new message");
        Is(h.Done(d.AddMinutes(60), page(3, 0, new[] { 300.0, 300.1, 301 })) != null, true, "dew made it faster: a new timer"); one = d.AddMinutes(60); Is(h.Ring(one.AddMinutes(300.5), out next), false, "waits for the ones that are ready within some minutes"); Is(h.Ring(one.AddMinutes(301), out next) && next == null, true, "all are ready"); Is(h.Ring(one.AddMinutes(302), out next), false, "said once"); Is(h.Words(one.AddMinutes(302)), "HARVEST NOW", "until they are harvested"); Is(h.Due(one.AddMinutes(312), true), true, "looks soon after it");
        Is(h.Done(one.AddMinutes(312), page(0, 3, new double[0])), null, "still there"); Is(h.Ring(one.AddMinutes(313), out next), false, "and not said twice"); Is(h.About(one), "🌿 **Ready to harvest**", "on the card"); h.Done(one.AddMinutes(400), page(0, 0, new double[0])); Is(h.Words(one), "NOTHING PLANTED", "harvested"); Is(h.About(one), "⚪ Nothing planted", "on the card");
        h.Done(d, page(2, 0, new[] { 10.0, 60 })); Is(h.About(d), "🌱 **2 growing**: the first in 10 min", "two times"); Is(h.Ring(d.AddMinutes(10), out next) && next == d.AddMinutes(60), true, "some are ready, and when the rest is"); Is(h.Ring(d.AddMinutes(60), out next) && next == null, true, "then the rest");
        h.Set(false); h.Set(true); Is(h.Done(d, page(0, 2, new double[0])), null, "ready already"); Is(h.Ring(d, out next), true, "says so at once"); h.Set(false); h.Set(true); h.Done(d, null); Is(h.Words(d), "CANNOT READ", "not read"); Is(h.Due(d.AddMinutes(11), true), true, "again soon"); h.Done(d, null); h.Done(d, null); Is(h.Due(d.AddMinutes(11), true), false, "but not for ever"); h.Set(false); h.Set(true); h.Done(d, page(2, 0, new double[0])); Is(h.Words(d), "CANNOT READ", "times that were not clear"); h.Later(d); Is(h.Due(d.AddMinutes(1), true), true, "the user came back: in a minute");

        // What the messages say.
        PillVisit v = new PillVisit { Now = Pouch.Runs(9.1, 225), Taken = { 7.75, 7.75, 9.1 }, Wait = TimeSpan.FromMinutes(22.5) }; Func<PillVisit, bool, string> say = (x, told) => Notice.Pills("Qi", x, told, "77") ?? "";
        Is(say(v, false).Contains("💊 Took 3 Qi Pills") && say(v, false).Contains("**Taken:** 2 of 7.75x, 1 of 9.1x\\n**Now active:** 9.1x Qi, 3 h 45 min left\\n**Next:** One of the strongest, in 22 min.") && !say(v, false).Contains("<@77>"), true, "taken: " + say(v, false));
        v.Rests = true; Is(say(v, false).Contains("**Next:** Nothing until it runs out. Then I start again."), true, "the round is full"); v = new PillVisit { Now = Pouch.Runs(9.1, 225), Wait = TimeSpan.FromMinutes(3) }; Is(say(v, false), "", "nothing taken, nothing said"); v.Wait = null; Is(say(v, false).Contains("📭 No Supreme Qi Pills Left") && say(v, false).Contains("<@77>"), true, "none left, with a ping"); Is(say(v, true), "", "said once");
        PillVisit o = new PillVisit { Now = Pouch.Runs(9.1, 225), Rested = Pouch.Runs(10, 17, true), Rests = true, Wait = TimeSpan.FromMinutes(225) }; Is(say(o, false).Contains("⏸️ Paused Your Physique Pill") && say(o, false).Contains("You train Qi now.\\n\\n**Paused:** 10x Physique, 17 min left\\n**Now active:** 9.1x Qi, 3 h 45 min left") && !say(o, false).Contains("<@77>"), true, "the other pill rests: " + say(o, false));
        o.Taken.Add(9.1); Is(say(o, false).Contains("💊 Took 1 Qi Pill") && say(o, false).Contains("**Paused:** 10x Physique, 17 min left"), true, "both in one message: " + say(o, false)); o.Taken.Clear(); o.Wait = null; Is(say(o, false).Contains("📭") && say(o, false).Contains("**Paused:** 10x Physique, 17 min left"), true, "and none left"); Is(say(o, true).Contains("⏸️"), true, "that was said, the pause was not");
        v.Refused = true; Is(say(v, true).Contains("⛔ Could Not Take a Qi Pill") && say(v, true).Contains("<@77>"), true, "refused"); Is(say(new PillVisit(), false), "", "a page that was not read is no news"); Is(Notice.Ripe(null, "77").Contains("All your herbs are ready.") && Notice.Ripe(null, "77").Contains("<@77>") && Notice.Ripe(d, "").Contains("**More ready:** <t:"), true, "ready to harvest");

        // The way there, in the pretend game. It fails when anything but the right button is pressed.
        Reader r = new Reader(); Pouch g = new Pouch(1); GardenVisit w = g.Weed(r, page(10, 0, new[] { 431.0, 432 })); Is(w != null && w.Page != null && w.Page.Growing == 10 && w.Page.Times.Length >= 2, true, "the garden is read"); Is(string.Join(" ", g.Way), "journey character bag misc bag alchemy bag pouch book garden play", "the way"); Is(g.Lost, 0, "the X is pressed only after it swings");
        // Who stands at a cauldron gets the brewing screen in place of the pouch. Its button "Book" opens the same book.
        g = new Pouch(1) { Cauldron = true }; w = g.Weed(r, page(10, 0, new[] { 431.0 })); Is(w != null && w.Page != null && g.At == "play", true, "at a cauldron: " + string.Join(" ", g.Way)); g = new Pouch(1) { Cauldron = true, NoBook = true }; w = g.Weed(r, null); Is(w != null && w.Page == null && g.At == "play", true, "the book does not open there: left again, " + string.Join(" ", g.Way));
        g = new Pouch(1) { Slow = 11 }; w = g.Weed(r, page(10, 0, new[] { 431.0 })); Is(w != null && w.Page != null && g.At == "play", true, "a menu that comes late"); g = new Pouch(1) { Stuck = true }; w = g.Weed(r, null); Is(w != null && w.Page == null, true, "the inventory does not open"); Is(g.At, "play", "then the menu is closed again");
        g = new Pouch(1); w = g.Weed(r, null); Is(w != null && w.Page == null && g.At == "play", true, "it cannot be read: closed again"); for (int n = 2; n < 9; n += 3) { g = new Pouch(1); g.Stop = n; Is(g.Weed(r, page(1, 0, new[] { 5.0 })), null, "the user comes back at press " + n); Is(g.Presses <= n + 1, true, "nothing is pressed after that"); }
    }

    /// <summary>The pause: by hand, and by walking.</summary>
    static void Pauses()
    {
        DateTime d = new DateTime(2026, 1, 1, 8, 0, 0); Pause p = new Pause(); Is(p.On(d), false, "off at first"); Is(p.Minutes, 5, "five minutes at first"); p.Start(d); Is(p.On(d.AddSeconds(299)), true, "on"); Is(p.Until(d), d.AddMinutes(5), "until when"); Is(p.On(d.AddMinutes(5)), false, "over by itself"); Is(p.Until(d.AddMinutes(5)), null, "then there is no end");
        p.Start(d); p.End(); Is(p.On(d), false, "ended by hand"); p.Minutes = 99; Is(p.Minutes, 15, "at most"); p.Minutes = 0; Is(p.Minutes, 1, "at least"); p.Minutes = 3;
        p.Walk(d, true); Is(p.On(d), false, "one short key is no walk"); p.Walk(d.AddSeconds(.25), true); Is(p.On(d.AddSeconds(.25)), false, "still short"); p.Walk(d.AddSeconds(.5), true); Is(p.On(d.AddSeconds(.5)), true, "half a second is a walk"); Is(p.Walked, true, "and it knows why");
        p.Walk(d.AddSeconds(60), true); p.Walk(d.AddSeconds(60.25), false); Is(p.Until(d.AddSeconds(61)), d.AddSeconds(180.5), "a short key does not make it longer"); p.Walk(d.AddSeconds(70), true); p.Walk(d.AddSeconds(70.5), true); p.Walk(d.AddSeconds(71), true); Is(p.Until(d.AddSeconds(71)), d.AddSeconds(251), "it counts from the last step");
        p.End(); p.Walk(d.AddSeconds(71.5), true); Is(p.On(d.AddSeconds(71.5)), false, "ended by hand while walking: not at once again"); p.Walk(d.AddSeconds(72), true); Is(p.On(d.AddSeconds(72)), true, "but when it goes on");
        p.End(); p.Walk(d.AddSeconds(80), false); p.Minutes = 15; p.Start(d.AddSeconds(80)); p.Minutes = 1; p.Walk(d.AddSeconds(90), true); p.Walk(d.AddSeconds(91), true); Is(p.Until(d.AddSeconds(91)), d.AddSeconds(980), "walking never makes a longer pause short"); p.End(); p.Start(d); Is(p.On(d.AddHours(-2)), false, "the clock was set back: not for hours"); Is(p.Walked, false, "started by hand");
        // Two looks more than a second apart are not one long step.
        p = new Pause(); p.Walk(d, true); p.Walk(d.AddSeconds(5), true); Is(p.On(d.AddSeconds(5)), false, "two short steps far apart");

        // The signs on the page Watch.
        Func<string, double?, Boost> b = (name, minutes) => new Boost { Name = name, About = "", Left = minutes == null ? (TimeSpan?)null : TimeSpan.FromMinutes(minutes.Value) }; Signs s = new Signs(); Func<DateTime, string, string> on = (at, kind) => string.Join(" ", s.On(at, kind).Select(x => x == null ? "?" : x.Value ? "on" : "off"));
        Is(on(d, "Qi"), "? ? ? ?", "nothing is known at first"); Is(s.Pill(d, "Qi"), null, "nor a pill"); s.Read(d, new[] { b("Server 2x Qi", 10), b("Mandate of Heaven", 600), b("Sect Territory", null), new Boost { Name = "Refined Qi Pill", About = "10x Qi gain", Left = TimeSpan.FromHours(2) }, new Boost { Name = "Refined Body Pill", About = "9x Physique gain", Paused = true } });
        Is(on(d, "Qi"), "on off on on", "what is on the list"); Is(on(d, "Physique"), "off off on on", "for the other training"); Is(on(d.AddMinutes(11), "Qi"), "off off on on", "one has run out since then"); Is(on(d, null), "? ? ? ?", "nobody knows what is trained"); Is(on(d.AddHours(4), "Qi"), "? ? ? ?", "too long ago");
        Is(s.Pill(d.AddMinutes(30), "Qi"), TimeSpan.FromMinutes(90), "the pill"); Is(s.Pill(d, "Physique"), null, "a paused one does not run"); Is(s.Pill(d.AddHours(2), "Qi"), null, "it has run out"); s.Took(d, "Qi", Pouch.Runs(10, 232)); Is(s.Pill(d.AddMinutes(2), "Qi"), TimeSpan.FromMinutes(230), "a new pill"); s.Took(d, "Qi", Pouch.Runs(10, 232, true)); Is(s.Pill(d, "Qi"), null, "paused"); s.Took(d, "Qi", new Running()); Is(s.Pill(d, "Qi"), null, "none");

        // The game holds the mouse at one point (Alt does that there), so no press would reach a button.
        int taps = 0, waits = 0; Rectangle free = new Rectangle(0, 0, 1920, 1080), one = new Rectangle(300, 300, 1, 1); Rectangle now = free; Func<bool, bool> loose = helps => Mouse.Loose(() => now, () => { taps++; if (helps) now = free; }, ms => waits += ms);
        Is(loose(true) && taps == 0, true, "a free mouse: no key"); now = one; Is(loose(true), true, "it lets go"); Is(taps, 1, "one press of Alt"); taps = 0; now = one; Is(loose(false), false, "it does not help"); Is(taps, 1, "and is not tried for ever"); Is(waits < 3000, true, "it does not take long");
        // It lets go only after a while, and one that comes late is seen too.
        taps = waits = 0; now = one; Is(Mouse.Loose(() => waits > 1000 ? free : one, () => taps++, ms => waits += ms) && taps == 1, true, "it lets go late"); taps = waits = 0; Is(Mouse.Loose(() => taps > 0 || waits < 150 ? free : one, () => taps++, ms => waits += ms) && taps == 1, true, "the lock comes late");
    }
    /// <summary>The watch in a pretend game while it is paused.</summary>
    static void Rests()
    {
        int alerts = 0, presses = 0; Watcher w = null;
        using (Process game = Play(6, 60, "bar idle")) using (w = new Watcher(Game, (to, body, shot) => { alerts++; return null; }, (h, ok) => true, (h, p, ok) => { presses++; return true; }) { Link = "x", Seconds = 6 })
        {
            w.KeepAwake(true, 10); w.PauseFor = 1; w.On = true; Until(6, () => Now(w).Kind == "Qi"); Is(w.PausedUntil, null, "not paused"); w.Paused = true; Is(w.PausedUntil != null, true, "paused"); Until(4, () => Now(w).Paused); Is(Now(w).Text, "Paused.", "says so"); Is(Now(w).Alarm, false, "no alarm");
            Thread.Sleep(14000); Is(alerts, 0, "no alert although the gains stopped"); Is(presses, 0, "and nothing is pressed"); w.Paused = false; Is(w.PausedUntil, null, "over"); Until(3, () => !Now(w).Paused); Is(Until(25, () => presses > 0), true, "then it goes back to training (this waits for a quiet moment)"); Is(alerts <= 1, true, "at most the usual alert");
            w.Paused = true; w.On = false; w.On = true; Is(w.PausedUntil, null, "a new session is not paused"); w.On = false; End(game);
        }
    }

    /// <summary>When something that a visit has left open in the game is closed.</summary>
    static void Sweeps()
    {
        DateTime d = new DateTime(2026, 1, 1, 8, 0, 0); Leftover o = new Leftover(); Is(o.Due(d, true), false, "no visit, nothing to close"); o.Visited(d); Is(o.Due(d.AddSeconds(11), true), false, "a gain may still come"); Is(o.Due(d.AddSeconds(13), true), true, "no gain since the visit"); Is(o.Due(d.AddSeconds(13), false), false, "not while someone types");
        o.Played(d.AddSeconds(13)); Is(o.Due(d.AddSeconds(27), true), false, "who plays may have opened it"); Is(o.Due(d.AddSeconds(29), true), true, "later"); o.Tried(d.AddSeconds(29), false); Is(o.Due(d.AddSeconds(80), true), false, "again after a minute"); Is(o.Due(d.AddSeconds(90), true), true, "then"); o.Tried(d.AddSeconds(90), true); Is(o.Due(d.AddHours(1), true), false, "nothing is open: done");
        o.Visited(d); o.Gained(); Is(o.Due(d.AddMinutes(1), true), false, "a gain is seen, so nothing covers it"); o.Visited(d); for (int n = 0; n < 3; n++) o.Tried(d, false); Is(o.Due(d.AddHours(1), true), false, "not for ever"); o.Visited(d.AddHours(1)); Is(o.Due(d.AddHours(1.1), true), true, "after the next visit again");

        // In the watch: a visit ends in the middle and the gains are gone.
        int sweeps = 0, visits = 0, alerts = 0; Watcher w = null; Stopwatch time = Stopwatch.StartNew(); Taker take = (h, look, reader, wanted, k, plan) => { visits++; Thread.Sleep(Math.Max(0, 16000 - (int)time.ElapsedMilliseconds)); return null; };
        using (Process game = Play(14, 60, "bar active")) using (w = new Watcher(Game, (to, body, shot) => { alerts++; return null; }, (h, ok) => true, (h, p, ok) => true, null, take, null, null, (h, look, reader, wanted) => { sweeps++; return true; }) { Link = "x", Seconds = 40 })
        {
            w.On = true; w.Pills(true); bool quiet = Until(13, () => visits > 0); if (!quiet) { Console.WriteLine("somebody used the mouse, so the rest is skipped"); End(game); return; }
            Is(sweeps, 0, "not while gains come"); Is(Until(40, () => sweeps > 0), true, "then it looks for what is open (this waits for a quiet moment)"); Is(alerts, 0, "before any alert"); int then = sweeps; Thread.Sleep(3000); Is(sweeps, then, "once"); w.On = false; End(game);
        }
    }

    /// <summary>When to look at the stats for the totals.</summary>
    static void Studies()
    {
        DateTime d = new DateTime(2026, 1, 1, 10, 0, 0); double? a, b; Study s = new Study(); Is(s.Due(d, true), false, "off at first"); s.Set(true); Is(s.Due(d, true), true, "soon after the start"); Is(s.Due(d, false), false, "not while someone types"); s.Played(d); Is(s.Due(d.AddSeconds(9), true), false, "not right after playing"); Is(s.Due(d.AddSeconds(10), true), true, "but then");
        s.Later(d); Is(s.Due(d.AddSeconds(59), true), false, "the user came back"); Is(s.Due(d.AddSeconds(61), true), true, "again after a minute"); s.Later(d); s.Later(d); Is(s.Due(d.AddMinutes(29), true), false, "the third time it rests"); Is(s.Due(d.AddMinutes(31), true), true, "for half an hour");
        s.Done(d, 5, null); Is(s.Due(d.AddMinutes(179), true), false, "every three hours"); Is(s.Due(d.AddMinutes(181), true), true, "then again"); d = d.Date.AddHours(23); s.Done(d, 5, 7); Is(s.Due(d.AddMinutes(54), true), false, "not yet"); Is(s.Due(d.AddMinutes(56), true), true, "shortly before midnight"); s.Done(d.AddMinutes(56), 6, 8); Is(s.Due(d.AddMinutes(58), true), false, "once"); Is(s.Carry(d.AddMinutes(59), out a, out b), false, "still the same day");
        Is(s.Carry(d.AddMinutes(61), out a, out b) && a == 6 && b == 8, true, "the new day begins with these numbers"); Is(s.Carry(d.AddMinutes(61), out a, out b), false, "once"); Is(s.Due(d.AddMinutes(61), true), false, "without another look"); s.Done(d, 6, 8); Is(s.Carry(d.AddMinutes(61), out a, out b), false, "too long ago"); Is(s.Due(d.AddMinutes(61), true), true, "so it looks");
        s = new Study(); s.Set(true); s.Done(d, null, null); Is(s.Due(d.AddMinutes(9), true), false, "it cannot be read"); Is(s.Due(d.AddMinutes(11), true), true, "again soon"); s.Done(d, null, null); s.Done(d, null, null); Is(s.Due(d.AddMinutes(50), true), false, "but not for ever");
    }
    /// <summary>The watch claims the rewards and sends the card about the day before.</summary>
    static void Prizes()
    {
        string folder = Path.Combine(Path.GetTempPath(), "dao-prizes-" + Process.GetCurrentProcess().Id); Directory.CreateDirectory(folder); List<string> posts = new List<string>(); int visits = 0, trips = 0; bool busy = true, brewing = false, during = false; Watcher w = null;
        Totals old = new Totals(Path.Combine(folder, "totals.txt")); DateTime was = DateTime.Now.Date.AddDays(-1).AddHours(10); for (int n = 0; n <= 100; n++) old.Look(was.AddSeconds(n), "Qi"); old.Save();
        Claimer claim = (h, look, reader, wanted) => { visits++; during = w.Visiting; return busy ? null : new RewardVisit { Opened = true, Daily = true, Day = 3, Playtime = true, Took = { "5 min", "3 hours" }, Played = TimeSpan.FromHours(4), Resets = null }; };
        try
        {
            using (Process game = Play(60, 0, "bar idle")) using (w = new Watcher(Game, (to, body, shot) => { lock (posts) posts.Add(body); return null; }, (h, ok) => true, (h, p, ok) => true, (h, look, reader, wanted) => { trips++; return null; }, null, null, claim) { Link = "", Seconds = 60, Brewing = () => brewing })
            {
                w.Keep(folder); Is(w.Days.Length == 7 && w.Days[5].QiSeconds == 100, true, "yesterday is known"); w.On = true; Until(6, () => Now(w).Kind == "Qi"); Thread.Sleep(1500); Is(visits + trips, 0, "all off at first"); brewing = true; w.Claim(true); Is(w.ClaimWords, "WAITING", "it says that it waits"); Thread.Sleep(2500); Is(visits, 0, "not in a brew"); brewing = false;
                Is(Until(14, () => visits > 0), true, "the visit begins (this waits until nobody uses the mouse for two seconds)"); Is(during, true, "a visit"); Is(w.Days[6].Rewards, 0, "the user came back"); busy = false; w.Claim(false); w.Claim(true); Is(Until(14, () => w.ClaimWords == "ALL CLAIMED"), true, "claimed: " + w.ClaimWords); int then = visits; Thread.Sleep(2500);
                Is(visits, then, "not looked at again"); Is(w.Days[6].Rewards, 3, "counted"); Is(posts.Count, 0, "no message without a link"); w.Daily(true); w.Cards = "x"; Is(Until(8, () => posts.Count > 0), true, "the card about yesterday"); Is(posts[0].Contains("Your Day: " + was.ToString("MMMM d", System.Globalization.CultureInfo.InvariantCulture)), true, "that day: " + posts[0]); Is(Until(14, () => trips > 0), true, "it looks at the stats"); Thread.Sleep(2500); Is(posts.Count, 1, "one card");
                Is(w.Days[6].QiSeconds > 5, true, "today counts too: " + w.Days[6].QiSeconds); w.On = false; End(game);
            }
            using (Watcher next = new Watcher(Game, (to, body, shot) => null)) { next.Keep(folder); next.Claim(true); Is(next.ClaimWords, "ALL CLAIMED", "still known after a new start"); Is(next.Days[6].Rewards, 3, "the totals too"); Is(new Totals(Path.Combine(folder, "totals.txt")).Finished(DateTime.Now), null, "yesterday was sent"); }
        }
        finally { foreach (string f in Directory.GetFiles(folder)) File.Delete(f); Directory.Delete(folder); }
    }

    /// <summary>The watch itself takes the pills, in a pretend window that shows Qi gains.</summary>
    static void Feeds()
    {
        string said = null; int visits = 0, cards = 0; bool during = false, busy = true, brewing = false; string kind = null; PillPlan first = null; Watcher w = null; PillVisit gives = new PillVisit { Now = Pouch.Runs(10, 232), Taken = { 7.75, 7.75, 9.1, 10 }, Rests = true, Wait = TimeSpan.FromMinutes(232) };
        Taker take = (h, look, reader, wanted, k, plan) => { visits++; during = w.Visiting; kind = k; if (said == null) said = Now(w).Text; if (first == null) first = plan; else Is(plan == first, true, "the same round goes on"); return busy ? null : gives; };
        using (Process game = Play(20, 0, "bar idle")) using (w = new Watcher(Game, (to, body, shot) => null, (h, ok) => true, (h, p, ok) => true, (h, look, reader, wanted) => { cards++; return null; }, take) { Link = "", Seconds = 60, Brewing = () => brewing })
        {
            Is(w.PillWords, "", "nothing yet"); w.On = true; Until(6, () => Now(w).Kind == "Qi"); Thread.Sleep(2500); Is(visits, 0, "off at first"); w.Wish(new PillWishes { Boosts = true }); brewing = true; w.Pills(true); Is(w.PillWords, "WAITING", "it says that it waits"); Thread.Sleep(2500); Is(visits, 0, "not while a macro plays or a brew is open"); brewing = false;
            bool quiet = Until(14, () => visits > 0); Is(quiet, true, "the visit begins (this waits until nobody uses the mouse for two seconds)");
            if (quiet)
            {
                Is(during && kind == "Qi", true, "a visit, for what is trained"); Is(said, "Looking at your boosts and pills.", "and it says so"); Thread.Sleep(3000); Is(visits, 1, "the user came back: not at once again"); busy = false; w.Pills(false); w.Wish(new PillWishes()); Is(w.PillWords, "", "off"); w.Pills(true); first = null;
                Is(Until(14, () => w.PillWords == "3:51 LEFT"), true, "how long it lasts: " + w.PillWords); Thread.Sleep(2500); Is(visits, 2, "and then it rests"); w.On = false; w.On = true; Until(6, () => Now(w).Kind == "Qi"); Thread.Sleep(3000); Is(visits + " " + w.PillWords, "2 3:51 LEFT", "Stop and Start do not begin a new round"); Is(cards, 0, "no card without a link");
            }
            End(game); w.On = false;
        }
    }

    /// <summary>The list "Active Effects" when something covers its title, and what is closed when a visit has ended in the middle.</summary>
    static void Covered(string part)
    {
        Reader r = new Reader(); bool done; Menus g; Trip only;
        // The Performance Stats of Roblox (a bar at the top) lie over the title of the list. The list was opened then and never closed.
        if (part.StartsWith("covered"))
        {
            double large = int.Parse(part.Substring(7)) / 100.0;             g = new Menus(large) { Bar = true }; only = g.Go(out done, r); string which = " below the performance bar at " + large; Is(string.Join(" ", g.Way), "list play journey character profile play", "the way" + which); Is(only.Whole, true, "read to its end" + which);
            Trip free = new Menus(large).Go(out done, r); Func<Trip, string> names = x => x.Boosts == null ? "none" : string.Join(", ", x.Boosts.Select(b => b.Name + (b.Paused ? " paused" : "") + (b.Left == null ? "" : " " + (int)b.Left.Value.TotalHours))); Is(names(only), names(free), "the same boosts as without it" + which); foreach (Trip x in new[] { only, free }) if (x.Stats != null) x.Stats.Dispose();
        }
        if (part == "sent")
        {
            // The picture that a user sent. It is too pale to read all of it, but the list is closed again.
            foreach (double large in new[] { 1, 1.5 }) { g = new Menus(large) { Sent = true }; only = g.Go(out done, r); Is(string.Join(" ", g.Way), "list play journey character profile play", "the way in the picture of a user at " + large); }
            g = new Menus(1) { Blank = true }; only = g.Go(out done, r); Is(only.Boosts, null, "a list that cannot be read"); Is(string.Join(" ", g.Way), "list play journey character profile play", "but it is closed again");
        }
        if (part == "tidy")
        {
            // What a visit has left open is closed.
            foreach (string at in new[] { "list", "journey", "character", "profile", "play" }) { g = new Menus(1) { At = at }; Is(g.Tidy(r), true, "nothing is open any more after " + at); Is(g.At, "play", "closed: " + at); Is(g.Presses <= 3, true, "without other presses: " + at + " " + g.Presses); }
            g = new Menus(1) { At = "list", Bar = true }; Is(g.Tidy(r) && g.At == "play", true, "also below the performance bar"); g = new Menus(1) { At = "list", Sent = true }; Is(g.Tidy(r) && g.At == "play", true, "also in the picture of a user"); g = new Menus(1) { At = "list", Stop = 0 }; Is(g.Tidy(r), false, "not when the user comes back"); Is(g.At, "list", "then it stays");
        }
        if (part == "tidypouch")
            foreach (string at in new[] { "bag", "bag misc", "pouch", "book", "pills", "garden", "runs", "ask", "ask body", "cauldron" }) { Pouch o = new Pouch(1) { At = at }; Is(o.Tidy(r), true, "nothing is open any more after " + at); Is(o.At, "play", "closed: " + at + ", " + string.Join(" ", o.Way)); Is(o.Asked, 0, "no pill was touched: " + at); }
    }

    /// <summary>`size`: how large the game is, or 0 for everything else about the trip.</summary>
    static void Trips(double size)
    {
        Reader r = new Reader(); bool done;
        if (size > 0)
        {
            Menus m = new Menus(size); Trip t = m.Go(out done, r); string what = " at size " + size;
            Is(done, true, "the trip ends well" + what); Is(string.Join(" ", m.Way), "list play journey character profile play", "the way" + what); Is(m.Lost, 0, "the X is pressed only after it swings" + what);
            Is(t.Boosts != null && t.Boosts.Length >= 9, true, "boosts from all pages" + what + ": " + (t.Boosts == null ? "none" : string.Join(", ", t.Boosts.Select(b => b.Name))));
            Is(t.Stats != null && Math.Abs(t.Stats.Width - 650 * size) < 20 && t.Stats.Height > 850 * size, true, "a picture of the profile" + what + (t.Stats == null ? "" : ": " + t.Stats.Size));
            if (t.Stats != null) t.Stats.Dispose();
            return;
        }
        Menus g = new Menus(1) { Journey = false, Page = 2 }; g.Go(out done, r); Is(string.Join(" ", g.Way), "list play character profile play", "the menu opens on the right page"); 
        g = new Menus(1) { At = "list" }; g.Go(out done, r); Is(string.Join(" ", g.Way), "play journey character profile play", "a list that is open is used");
        g = new Menus(1) { At = "profile" }; Trip only = g.Go(out done, r); Is(only.Stats != null, true, "a profile that is open is used"); Is(g.At, "play", "and closed");
        g = new Menus(1) { NoMore = true }; only = g.Go(out done, r); Is(only.Boosts, null, "no button, no list"); Is(only.Stats != null, true, "but the profile"); Is(string.Join(" ", g.Way), "journey character profile play", "nothing else is pressed");
        g = new Menus(1) { NoMore = true, Stuck = true }; only = g.Go(out done, r); Is(only.Stats == null && g.At == "play", true, "the profile does not open: the menu is closed again");
        // The counter "890 HITS" stands tilted. The reader of Windows then takes the whole picture for tilted.
        using (Bitmap b = new Bitmap("test/menu/tilted.jpg"))
        {
            List<Word> words = r.Words(b);
            foreach (string at in new[] { "Inventory 961 419", "Quests 802 508", "Skills 1118 506", "Character 764 865", "Settings 1156 868" })
            {
                string[] a = at.Split(' '); Word w = words.FirstOrDefault(o => o.Text == a[0]); string got = w == null ? "nowhere" : (w.At.X + w.At.Width / 2) + "," + (w.At.Y + w.At.Height / 2);
                Is(w != null && Math.Abs(w.At.X + w.At.Width / 2 - int.Parse(a[1])) < 9 && Math.Abs(w.At.Y + w.At.Height / 2 - int.Parse(a[2])) < 9, true, "the place of a word beside tilted letters: " + at + ", got " + got);
            }
        }
        g = new Menus(1) { Hits = true }; only = g.Go(out done, r); Is(string.Join(" ", g.Way), "list play journey character profile play", "the way beside tilted letters"); Is(only.Stats != null, true, "the profile beside tilted letters");
        for (int n = 1; n < 6; n++) { g = new Menus(1) { Stop = n }; only = g.Go(out done, r); Is(done, false, "the user comes back at press " + n); Is(only.Stats, null, "no picture then"); Is(g.Presses <= n + 1, true, "nothing is pressed after that"); }
        using (Bitmap b = new Bitmap(1920, 1040)) { Is(Trip.Dots(b), null, "no dots in an empty picture"); Is(Trip.More(b), null, "no button in an empty picture"); }
    }

    [STAThread]
    static int Main(string[] a)
    {
        if (a.Length > 0 && a[0] == "game") { Application.Run(new FakeGame(int.Parse(a[1]), int.Parse(a[2]), a[3], a.Length > 4)); return 0; }
        if (a.Length == 0) { Rules(); Resumes(); }
        else if (a[0] == "toolbar") Squares();
        else if (a[0] == "returns" || a[0] == "stays" || a[0] == "leaves") Returns(a[0]);
        else if (a[0] == "visit") Visiting();
        else if (a[0] == "click") RealClick();
        else if (a[0] == "alchemy") Alchemy();
        else if (a[0] == "minimized") Minimized();
        else if (a[0] == "opens") Opens();
        else if (a[0] == "lost") Lost();
        else if (a[0] == "links") Links();
        else if (a[0] == "water") Water(a[0], 9); else if (a[0] == "snow") Water(a[0], 17); else if (a[0] == "feeds") Feeds(); else if (a[0] == "gardens") Gardens(); else if (a[0] == "pauses") Pauses(); else if (a[0] == "rests") Rests(); else if (a[0] == "studies") Studies(); else if (a[0] == "sweeps") Sweeps(); else if (a[0].StartsWith("covered") || a[0] == "sent" || a[0].StartsWith("tidy")) Covered(a[0]); else if (a[0] == "prizes") Prizes(); else if (a[0].StartsWith("scale")) Scales(int.Parse(a[0].Substring(5))); else if (a[0].StartsWith("pouch")) Pouches(a[0].Substring(5)); else if (a[0].StartsWith("trips")) Trips(a[0] == "trips" ? 0 : int.Parse(a[0].Substring(5)) / 100.0); else if (a[0] == "cards") Cards(); else if (a[0] == "plans") Plans();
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
