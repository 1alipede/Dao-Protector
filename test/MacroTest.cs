using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Alchemy;

// The themes have an Act of their own. Inside of a namespace the one of the macros comes first.
namespace MacroTests
{
using Macros;

/// <summary>A game window, a clock and a keyboard that only record. No real input is ever sent by these tests.</summary>
class FakeStage : IStage
{
    public struct Sent { public double T; public Act A; public bool There; }
    public double T = 1000, Late, Cost;
    public volatile bool InFront = true, IsOpen = true, RealTime, Refuse, RefuseUp, ThrowFront;
    public int ThrowAt = -1;
    public Box Game = new Box { X = 100, Y = 50, W = 1000, H = 800 };
    public Func<int, int, bool> Covered = (x, y) => false;
    public int PointerX = 600, PointerY = 450;
    public int[] Keys = new int[0];
    public readonly List<Sent> All = new List<Sent>();
    /// <summary>What is down in the pretend game, and what the engine did wrong.</summary>
    public readonly List<Act> Down = new List<Act>();
    public readonly List<string> Wrong = new List<string>();
    readonly List<KeyValuePair<double, Action>> plan = new List<KeyValuePair<double, Action>>();
    readonly Stopwatch watch = Stopwatch.StartNew();
    /// <summary>Only its waiting is used.</summary>
    readonly Desktop real = new Desktop("no such game");
    public bool Disposed;

    public double Clock() { return RealTime ? watch.Elapsed.TotalSeconds : T; }
    /// <summary>Something that happens at this time of the pretend clock.</summary>
    public void At(double t, Action what) { plan.Add(new KeyValuePair<double, Action>(t, what)); }
    public void Rest(double seconds, bool exact)
    {
        if (RealTime) { real.Rest(seconds, exact); return; }
        T += seconds + Late;
        foreach (KeyValuePair<double, Action> p in plan.Where(x => x.Key <= T).OrderBy(x => x.Key).ToArray()) { plan.Remove(p); p.Value(); }
    }
    public bool Front(out Box b) { if (ThrowFront) throw new InvalidOperationException("no window"); b = Game; return InFront && IsOpen; }
    public bool Open() { return IsOpen; }
    public bool Inside(int x, int y) { return x >= Game.X && y >= Game.Y && x < Game.X + Game.W && y < Game.Y + Game.H; }
    public bool Free(int x, int y) { return InFront && IsOpen && Inside(x, y) && !Covered(x, y); }
    public bool Cursor(out int x, out int y) { x = PointerX; y = PointerY; return true; }
    public int[] Held() { return Keys; }
    /// <summary>A window of an administrator is in front: Windows says yes to everything, and does nothing.</summary>
    public volatile bool Admin;
    /// <summary>Keys that the user holds down himself.</summary>
    public readonly List<int> User = new List<int>();
    public int Resent;
    public bool IsDown(Act a) { lock (All) return !Admin && (Down.Any(d => d.Same(a)) || User.Contains(a.Code)); }
    public bool Blocked() { return Admin; }
    public bool Send(Act a, bool there)
    {
        lock (All)
        {
            bool up = a.Do == Do.Up || a.Do == Do.Release;
            if (ThrowAt >= 0 && All.Count >= ThrowAt && !up) { ThrowAt = -1; Down.Add(a); throw new InvalidOperationException("no keyboard"); }
            if (Refuse || RefuseUp && up) return false;
            if (Admin) return true;
            if (up && User.Contains(a.Code) && !Down.Any(d => d.Same(a))) { Resent++; return true; }
            if (!up && !(InFront && IsOpen)) Wrong.Add(a.Do + " while the game is not in front");
            if (there || a.Do == Do.Move) { PointerX = a.X; PointerY = a.Y; }
            if (a.IsClick && !Free(PointerX, PointerY)) Wrong.Add("a click outside of the game");
            if (a.Do == Do.Turn && there) Wrong.Add("a turn has no place");
            if (a.Do == Do.Down || a.Do == Do.Press) { if (Down.Any(d => d.Same(a))) Wrong.Add("pressed twice"); Down.Add(a); }
            if (up && Down.RemoveAll(d => d.Same(a)) != 1) Wrong.Add("let go of what was not down");
            All.Add(new Sent { T = Clock(), A = a, There = there });
            T += Cost;
            return true;
        }
    }
    public void Dispose() { Disposed = true; real.Dispose(); }
    public Sent[] Of(Do what) { lock (All) return All.Where(s => s.A.Do == what).ToArray(); }
}

/// <summary>A keyboard and a mouse that the test plays itself.</summary>
class FakeEar : IListener
{
    Action<Heard> heard; Func<bool> tick;
    public Action Failed; public bool Started, Stopped;
    public void Start(Action<Heard> h, Func<bool> t, Action f) { heard = h; tick = t; Failed = f; Started = true; }
    public void Stop() { Stopped = true; }
    public void Hear(Heard h) { heard(h); }
    public bool Tick() { return tick(); }
}

/// <summary>A macro part with everything around it pretended, in a folder of its own.</summary>
class Rig : IDisposable
{
    public readonly FakeStage Stage = new FakeStage();
    public readonly string Folder = Path.Combine(Path.GetTempPath(), "macrotest " + Guid.NewGuid().ToString("N"));
    public readonly List<string> Binned = new List<string>();
    public readonly List<FakeEar> Ears = new List<FakeEar>();
    public FakeEar Ear;
    public readonly Macro M;
    public Rig()
    {
        M = new Macro(Stage, () => { Ear = new FakeEar(); Ears.Add(Ear); return Ear; }, Folder);
        M.ToBin = p => { Binned.Add(p); File.Delete(p); return true; };
    }
    public void Dispose() { M.Dispose(); try { Directory.Delete(Folder, true); } catch (IOException) { } }
    public string PathOf(string name) { return Path.Combine(Folder, name + ".txt"); }

    // ---- recording
    public void Go(double seconds) { if (!Ear.Stopped) Ear.Tick(); for (double end = Stage.T + seconds - 1e-9; Stage.T < end; ) { Stage.T += Math.Min(.01, end + 1e-9 - Stage.T); if (!Ear.Stopped) Ear.Tick(); } }
    public void Key(Keys vk, int code, bool down) { Ear.Hear(new Heard { Do = down ? Do.Down : Do.Up, Code = code, Vk = (int)vk }); }
    public void Tap(Keys vk, int code) { Key(vk, code, true); Go(.05); Key(vk, code, false); }
    public void Button(int b, bool down) { Ear.Hear(new Heard { Do = down ? Do.Press : Do.Release, Code = b }); }
    /// <summary>The mouse moves by this much, and the pointer too when the game does not hold it.</summary>
    public void Mouse(int dx, int dy, bool pointer = true) { if (pointer) { Stage.PointerX += dx; Stage.PointerY += dy; } Ear.Hear(new Heard { Do = Do.Turn, X = dx, Y = dy }); }
    public Track Done() { M.Stop(); return Saved(); }
    public Track Saved() { return M.Now.Name == "" ? new Track() : Track.Read(PathOf(M.Now.Name)); }

    // ---- playing
    public void Write(string name, int length, params string[] lines)
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(PathOf(name), "Dao Protector macro, version 1\r\nsize 1000 800\r\nlength " + length + "\r\n" + string.Join("\r\n", lines) + "\r\n");
    }
    /// <summary>Waits until it is idle again. False when that takes far too long.</summary>
    public bool Idle(int ms = 15000) { Stopwatch w = Stopwatch.StartNew(); while (M.Now.Mode != MacroMode.Idle) { if (w.ElapsedMilliseconds > ms) { M.Stop(); return false; } Thread.Sleep(1); } return true; }
    public string Play(string name, int rounds = 1, double speed = 1) { string why = M.Play(name, rounds, speed); if (why == null && !Idle()) return "it never ended"; return why; }
    /// <summary>Nothing is held and nothing went wrong.</summary>
    public bool Clean { get { lock (Stage.All) return Stage.Down.Count == 0 && Stage.Wrong.Count == 0; } }
    public string Info { get { lock (Stage.All) return string.Join("; ", Stage.Wrong.Take(3)) + (Stage.Down.Count > 0 ? " held: " + string.Join(",", Stage.Down.Select(d => d.Do + " " + d.Code)) : "") + " [" + M.Now.Text + "] [" + M.Now.StoppedWhy + "]"; } }
}

static class Tests
{
    static int good, bad;
    const int W = 0x11, A = 0x1E, R = 0x13, Ctrl = 0x1D, Shift = 0x2A, Alt = 0x38, F8 = 0x42;

    static void Check(string name, bool ok, string info = "")
    {
        if (ok) good++; else bad++;
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name.PadRight(78) + " " + info);
    }
    static string Text(Track t) { return "[" + t.Length + ": " + string.Join(", ", t.Acts.Take(14).Select(a => a.At + " " + a.Do + " " + (a.IsKey || a.Do == Do.Press ? a.Code.ToString("X") : "") + (a.IsKey ? "" : " " + a.X + "," + a.Y))) + "]"; }
    static string F(double v) { return v.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture); }
    static void With(string name, Action<Rig> test)
    {
        using (Rig r = new Rig())
            try { test(r); } catch (Exception e) { Check(name + ": no exception", false, e.ToString()); }
    }
    static bool Is(Act a, int at, Do what, int code) { return a.At == at && a.Do == what && a.Code == code; }
    static Act[] Keys(Track t) { return t.Acts.Where(a => a.IsKey).ToArray(); }
    static Act[] Of(Track t, Do what) { return t.Acts.Where(a => a.Do == what).ToArray(); }
    static bool Sentence(string s) { return !string.IsNullOrEmpty(s) && char.IsUpper(s.TrimStart('"')[0]) | s[0] == '"' && (s.EndsWith(".") || s.EndsWith("?")) && s.Length < 160; }

    public static int Main(string[] args)
    {
        Stopwatch all = Stopwatch.StartNew();
        // The game is played on this PC: leave it the time it needs.
        Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal;
        if (args.Length > 0 && args[0] == "listen") Listen(true);
        else if (args.Length > 0 && args[0] == "bin") Bin();
        else
        {
            Record(); Focus(); OwnKeys(); MouseWays(); Ends();
            Timing(); Waits(); Lets(); Last(); Places(); Real(); Files(); Names(); Listen(false);
        }
        Console.WriteLine("\n" + good + " good, " + bad + " bad, " + F(all.Elapsed.TotalSeconds) + " s");
        return bad == 0 ? 0 : 1;
    }

    // ------------------------------------------------------------ recording
    static void Record()
    {
        Console.WriteLine("--- recording");
        With("keys", r =>
        {
            Check("starts", r.M.Record() == null && r.Ear.Started && r.M.Now.Mode == MacroMode.Recording);
            r.Go(.1); r.Key(System.Windows.Forms.Keys.W, W, true); r.Go(.5);
            Check("shows time and inputs while it runs", r.M.Now.Inputs == 1 && Math.Abs(r.M.Now.Milliseconds - 600) <= 20 && r.M.Now.Text == "Recording. 1 input.", r.M.Now.Milliseconds + " " + r.M.Now.Text);
            for (int n = 0; n < 5; n++) r.Key(System.Windows.Forms.Keys.W, W, true);          // Windows repeats a held key
            r.Key(System.Windows.Forms.Keys.W, W, false); r.Go(.4);
            Track t = r.Done(); Act[] k = Keys(t);
            Check("a held key is one press and one release, at their times", k.Length == 2 && Is(k[0], 100, Do.Down, W) && Is(k[1], 600, Do.Up, W), Text(t));
            Check("the length goes on until the stop", t.Length == 1000, t.Length + "");
            Check("saved as Macro 1, and listed", r.M.Now.Mode == MacroMode.Idle && r.M.Now.Name == "Macro 1" && r.M.All.Length == 1 && r.M.All[0].Name == "Macro 1" && r.M.All[0].Milliseconds == 1000 && r.M.All[0].Inputs == 1, r.M.Now.Text);
            Check("the listener is off", r.Ear.Stopped);
            Check("a stop by the user has no reason", r.M.Now.StoppedWhy == "" && Sentence(r.M.Now.Text));
            r.M.Stop();
            Check("a second stop does nothing", r.M.Now.Name == "Macro 1" && r.M.All.Length == 1);
            r.M.Record(); r.Go(.1); r.Tap(System.Windows.Forms.Keys.A, A); r.M.Stop();
            Check("the next one is Macro 2, with a listener of its own", r.M.Now.Name == "Macro 2" && r.M.All.Length == 2 && r.Ears.Count == 2);
        });
        With("kinds", r =>
        {
            r.M.Record(); r.Go(.1);
            r.Stage.PointerX = 400; r.Stage.PointerY = 250; r.Button(Act.Left, true); r.Go(.05); r.Button(Act.Left, false);
            r.Ear.Hear(new Heard { Do = Do.Wheel, Code = -120 });
            r.Key(System.Windows.Forms.Keys.Up, 0xE048, true); r.Go(.05); r.Key(System.Windows.Forms.Keys.Up, 0xE048, false);
            Track t = r.Done(); Act[] p = Of(t, Do.Press), q = Of(t, Do.Release), w = Of(t, Do.Wheel);
            Check("a click has its place inside of the game", p.Length == 1 && p[0].X == 300 && p[0].Y == 200 && p[0].Code == Act.Left && q.Length == 1, Text(t));
            Check("the wheel", w.Length == 1 && w[0].Code == -120 && w[0].X == 300);
            Check("an extended key keeps its flag", Keys(t).Length == 2 && Keys(t)[0].Code == 0xE048);
            Check("three inputs", t.Inputs == 3);
            Check("the place of the pointer at the start is known", t.Acts[0].Do == Do.Move && t.Acts[0].X == 500 && t.Acts[0].Y == 400, Text(t));
        });
        With("injected", r =>
        {
            r.M.Record(); r.Go(.1);
            r.Ear.Hear(new Heard { Do = Do.Down, Code = W, Vk = 'W', Injected = true });
            r.Ear.Hear(new Heard { Do = Do.Press, Code = 0, Injected = true });
            r.M.Stop();
            Check("input of programs is not recorded, and it says so", r.M.All.Length == 0 && r.M.Now.Text.Contains("program") && r.M.Now.Missed, r.M.Now.Text);
            r.M.Record(); r.Go(.1); r.Tap(System.Windows.Forms.Keys.A, A); r.Go(.1); bool before = r.M.Now.Missed;
            r.Ear.Hear(new Heard { Do = Do.Press, Code = 0, Injected = true }); r.Go(.1); bool during = r.M.Now.Missed; Track t = r.Done();
            Check("also when there was other input, with the name of the macro", !before && during && r.M.Now.Missed && r.M.Now.StoppedWhy == "" && r.M.Now.Text.StartsWith("Saved as Macro 1. ") && r.M.Now.Text.Contains("touchpad") && Sentence(r.M.Now.Text) && t.Inputs == 1, r.M.Now.Text);
            r.M.Record(); r.Go(.1); r.Tap(System.Windows.Forms.Keys.A, A); r.M.Stop();
            Check("the next recording starts without it", !r.M.Now.Missed && r.M.Now.Text == "Saved as Macro 2.", r.M.Now.Text);
        });
        With("odd", r =>
        {
            r.M.Record(); r.Go(.1);
            foreach (int code in new[] { 0xE037, 0xE05F, 0xE06C, 0, 0x54, 0x7F, 0xE12A }) r.Key(System.Windows.Forms.Keys.Sleep, code, true);
            r.Tap(System.Windows.Forms.Keys.A, A);
            Track t = r.Done();
            Check("Print Screen, power and mail keys are left out", Keys(t).Length == 2, Text(t));
        });
        With("refuses", r =>
        {
            r.Stage.IsOpen = false;
            string why = r.M.Record();
            Check("no recording without the game", Sentence(why) && r.M.Now.Mode == MacroMode.Idle && r.Ears.Count == 0, why);
            r.Stage.IsOpen = true; r.M.Record();
            Check("not twice at once", Sentence(r.M.Record()) && r.Ears.Count == 1, r.M.Record());
            r.Write("x", 100, "0 down 11");
            Check("no playing while it records", Sentence(r.M.Play("x", 1, 1)), r.M.Play("x", 1, 1));
        });
        With("no folder", r =>
        {
            File.WriteAllText(r.Folder, "a file is in the way");
            string why = r.M.Record();
            Check("a folder that cannot be written is told before the recording", Sentence(why) && r.Ears.Count == 0, why);
            File.Delete(r.Folder);
        });
    }

    static void Focus()
    {
        Console.WriteLine("--- another window in front");
        With("lost", r =>
        {
            r.M.Record(); r.Go(.1); r.Key(System.Windows.Forms.Keys.W, W, true); r.Button(Act.Left, true); r.Go(.2);
            r.Stage.InFront = false; r.Go(.02);
            Check("says that it waits, and does not listen then", r.M.Now.Waiting && Sentence(r.M.Now.Text) && !r.Ear.Tick(), r.M.Now.Text);
            foreach (char c in "SECRET") { r.Tap((System.Windows.Forms.Keys)c, 0x20 + c % 16); r.Go(.3); }
            r.Button(Act.Left, true); r.Button(Act.Left, false); r.Mouse(50, 50); r.Ear.Hear(new Heard { Do = Do.Wheel, Code = 120 });
            r.Key(System.Windows.Forms.Keys.W, W, false); r.Go(5);
            r.Stage.InFront = true; r.Go(.2);
            Check("goes on when the game is back", !r.M.Now.Waiting && r.Ear.Tick());
            r.Tap(System.Windows.Forms.Keys.A, A);
            Track t = r.Done(); Act[] k = Keys(t);
            Check("nothing of the other window is in the file", k.Length == 4 && k.All(a => a.Code == W || a.Code == A) && Of(t, Do.Press).Length == 1 && Of(t, Do.Wheel).Length == 0, Text(t));
            Check("held keys and buttons are let go when it leaves", k.Length > 1 && k[1].Do == Do.Up && k[1].Code == W && k[1].At >= 300 && k[1].At <= 320 && Of(t, Do.Release).Length == 1);
            Check("the time away is cut out", t.Length < 600, t.Length + "");
        });
        With("from outside", r =>
        {
            r.Stage.InFront = false; r.M.Record(); r.Go(3);
            Check("waits at the start", r.M.Now.Waiting && r.M.Now.Milliseconds == 0);
            // The last key in the other window closes it, and the game comes to the front before the key is looked at.
            r.Key(System.Windows.Forms.Keys.X, 0x2D, true);
            r.Stage.InFront = true;
            r.Key(System.Windows.Forms.Keys.Enter, 0x1C, true); r.Key(System.Windows.Forms.Keys.S, 0x1F, true);
            r.Go(.1);
            r.Ear.Hear(new Heard { Do = Do.Down, Code = 0x20, Vk = 'D', Age = .2 });            // it is older than the change of the window
            r.Go(1);
            r.Ear.Hear(new Heard { Do = Do.Down, Code = 0x21, Vk = 'F', Age = .4 });            // it waited so long that nobody knows where it belongs
            r.Key(System.Windows.Forms.Keys.Enter, 0x1C, false);
            r.Tap(System.Windows.Forms.Keys.A, A);
            Track t = r.Done();
            Check("keys from just before the change are not stored", Keys(t).Length == 2 && Keys(t)[0].Code == A, Text(t));
        });
        With("held before", r =>
        {
            r.Stage.InFront = false; r.M.Record(); r.Go(1);
            r.Stage.Keys = new[] { 0x12, 0x09, 'P', 1 };                  // Alt+Tab brings the game to the front, and the P of a password is still down
            r.Stage.InFront = true; r.Go(.2);
            r.Key(System.Windows.Forms.Keys.Menu, Alt, true); r.Key(System.Windows.Forms.Keys.Tab, 0x0F, true); r.Key(System.Windows.Forms.Keys.P, 0x19, true);
            r.Key(System.Windows.Forms.Keys.Menu, Alt, false); r.Key(System.Windows.Forms.Keys.Tab, 0x0F, false); r.Key(System.Windows.Forms.Keys.P, 0x19, true); r.Key(System.Windows.Forms.Keys.P, 0x19, false); r.Button(Act.Left, false);
            r.Go(.1); r.Tap(System.Windows.Forms.Keys.P, 0x19);
            Track t = r.Done();
            Check("what was already held is not stored until it is pressed anew", Keys(t).Length == 2 && Keys(t)[0].Code == 0x19 && Keys(t)[0].At >= 300 && Of(t, Do.Release).Length == 0, Text(t));
        });
        With("other window on top", r =>
        {
            r.M.Record(); r.Go(.1); r.Tap(System.Windows.Forms.Keys.A, A);
            r.Stage.Covered = (x, y) => x < 300;
            r.Stage.PointerX = 200; r.Stage.PointerY = 200;
            r.Button(Act.Left, true); r.Button(Act.Left, false); r.Ear.Hear(new Heard { Do = Do.Wheel, Code = 120 }); r.Mouse(5, 5); r.Go(.1);
            r.Stage.PointerX = 1500; r.Button(Act.Left, true); r.Button(Act.Left, false); r.Mouse(5, 5); r.Go(.1);
            Track t = r.Done();
            Check("clicks and moves on another window or outside are not stored", Of(t, Do.Press).Length == 0 && Of(t, Do.Release).Length == 0 && Of(t, Do.Wheel).Length == 0 && Of(t, Do.Move).Length == 1, Text(t));
        });
    }

    static void OwnKeys()
    {
        Console.WriteLine("--- the keys of the app");
        With("plain", r =>
        {
            r.M.Own = new[] { System.Windows.Forms.Keys.F8 };
            r.Stage.Keys = new[] { (int)System.Windows.Forms.Keys.F8 };
            r.M.Record(); r.Go(.1);
            r.Key(System.Windows.Forms.Keys.F8, F8, true); r.Key(System.Windows.Forms.Keys.F8, F8, false);                    // still down from the start
            r.Tap(System.Windows.Forms.Keys.A, A); r.Go(.1);
            r.Key(System.Windows.Forms.Keys.F8, F8, true); r.Key(System.Windows.Forms.Keys.F8, F8, true);                      // and the one that stops it
            Track t = r.Done();
            Check("a hotkey is not stored, neither at the start nor at the end", Keys(t).Length == 2 && Keys(t)[0].Code == A, Text(t));
        });
        With("combined", r =>
        {
            r.M.Own = new[] { System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.R };
            r.Stage.Keys = new[] { 0x11, 0x10, 'R' };
            r.M.Record(); r.Go(.02);
            // Ctrl goes up first, and the R repeats without it.
            r.Key(System.Windows.Forms.Keys.ControlKey, Ctrl, false); r.Key(System.Windows.Forms.Keys.R, R, true); r.Key(System.Windows.Forms.Keys.R, R, false); r.Key(System.Windows.Forms.Keys.ShiftKey, Shift, false);
            r.Go(.1); r.Tap(System.Windows.Forms.Keys.R, R); r.Go(.1);
            r.Key(System.Windows.Forms.Keys.ControlKey, Ctrl, true); r.Go(.05); r.Key(System.Windows.Forms.Keys.ShiftKey, Shift, true); r.Go(.05); r.Key(System.Windows.Forms.Keys.R, R, true);
            Track t = r.Done();
            Check("Ctrl+Shift+R leaves nothing, a plain R stays", Keys(t).Length == 2 && Keys(t)[0].Code == R && Keys(t)[1].Code == R, Text(t));
        });
        With("half pressed", r =>
        {
            r.M.Own = new[] { System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.R };
            r.M.Record(); r.Go(.1); r.Tap(System.Windows.Forms.Keys.A, A); r.Go(.1);
            r.Key(System.Windows.Forms.Keys.ControlKey, Ctrl, true); r.Go(.05);
            Track t = r.Done();                                  // Windows told the app about the hotkey before the R came in here
            Check("a half-pressed hotkey at the end leaves nothing", Keys(t).Length == 2 && Keys(t)[0].Code == A, Text(t));
        });
        With("used", r =>
        {
            r.M.Own = new[] { System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F8 };
            r.M.Record(); r.Go(.1);
            r.Key(System.Windows.Forms.Keys.ShiftKey, Shift, true); r.Go(.05); r.Key(System.Windows.Forms.Keys.W, W, true); r.Go(.5); r.Key(System.Windows.Forms.Keys.F8, F8, true); r.Key(System.Windows.Forms.Keys.F8, F8, false); r.Go(.1);
            r.Key(System.Windows.Forms.Keys.ShiftKey, Shift, true); r.Key(System.Windows.Forms.Keys.ShiftKey, Shift, false); r.Key(System.Windows.Forms.Keys.W, W, false);
            Track t = r.Done(); Act[] k = Keys(t);
            Check("a Shift that was used in the game stays, up to the hotkey", k.Length == 4 && Is(k[0], 100, Do.Down, Shift) && Is(k[2], 650, Do.Up, Shift) && k[1].Code == W && Is(k[3], 750, Do.Up, W), Text(t));
        });
        With("Win", r =>
        {
            r.M.Record(); r.Go(.1); r.Tap(System.Windows.Forms.Keys.A, A);
            r.Key(System.Windows.Forms.Keys.LWin, 0xE05B, true); r.Go(.02); r.Tap(System.Windows.Forms.Keys.D, 0x20);
            r.Key(System.Windows.Forms.Keys.ShiftKey, Shift, true); r.Tap(System.Windows.Forms.Keys.S, 0x1F); r.Key(System.Windows.Forms.Keys.S, 0x1F, true);
            r.Key(System.Windows.Forms.Keys.LWin, 0xE05B, false); r.Key(System.Windows.Forms.Keys.S, 0x1F, true); r.Key(System.Windows.Forms.Keys.S, 0x1F, false); r.Key(System.Windows.Forms.Keys.ShiftKey, Shift, false); r.Go(.1);
            r.Key(System.Windows.Forms.Keys.ShiftKey, Shift, true); r.Key(System.Windows.Forms.Keys.RWin, 0xE05C, true); r.Tap(System.Windows.Forms.Keys.S, 0x1F); r.Key(System.Windows.Forms.Keys.RWin, 0xE05C, false); r.Key(System.Windows.Forms.Keys.ShiftKey, Shift, false); r.Go(.1);
            r.Tap(System.Windows.Forms.Keys.R, R);
            Track t = r.Done();
            Check("Win+D and Win+Shift+S leave nothing, the keys around them stay", Keys(t).Length == 4 && Keys(t)[0].Code == A && Keys(t)[2].Code == R, Text(t));
        });
        With("Win before", r =>
        {
            r.Stage.InFront = false; r.M.Record(); r.Go(1); r.Stage.Keys = new[] { 0x5B }; r.Stage.InFront = true; r.Go(.1);
            r.Tap(System.Windows.Forms.Keys.D, 0x20); r.Key(System.Windows.Forms.Keys.LWin, 0xE05B, false); r.Go(.1); r.Tap(System.Windows.Forms.Keys.D, 0x20);
            Track t = r.Done();
            Check("also when the Windows key was down before the game came", Keys(t).Length == 2 && Keys(t)[0].At > 200, Text(t));
        });
        With("windows", r =>
        {
            r.M.Own = null;
            r.M.Record(); r.Go(.1); r.Tap(System.Windows.Forms.Keys.A, A);
            r.Key(System.Windows.Forms.Keys.Menu, Alt, true); r.Key(System.Windows.Forms.Keys.Tab, 0x0F, true); r.Go(.02); r.Stage.InFront = false; r.Go(1);
            Track t = r.Done();
            Check("Alt+Tab is not stored: played, it would leave the game", Keys(t).Length == 2 && Keys(t)[0].Code == A, Text(t));
            Check("Own is never null", r.M.Own != null);
        });
    }

    static void MouseWays()
    {
        Console.WriteLine("--- the mouse");
        With("thin", r =>
        {
            r.M.Record(); r.Go(.1); r.Tap(System.Windows.Forms.Keys.A, A);
            r.Stage.PointerX = 150; r.Stage.PointerY = 100;
            for (int n = 0; n < 2000; n++) { r.Mouse(n % 4 == 0 ? 1 : 0, n % 5 == 0 ? 1 : 0); r.Stage.T += .001; if (n % 10 == 0) r.Ear.Tick(); }
            r.Go(.05);
            Track t = r.Done(); Act[] m = Of(t, Do.Move);
            int gap = m.Skip(2).Zip(m.Skip(3), (a, b) => b.At - a.At).Max();
            Check("a mouse with 1000 reports a second gives at most 100 moves", m.Length <= 205 && m.Length >= 150, m.Length + "");
            Check("and they stay smooth", gap <= 21, gap + " ms");
            Check("the last one is exact", m[m.Length - 1].X == 550 && m[m.Length - 1].Y == 450, Text(new Track { Acts = m.Skip(m.Length - 1).ToList() }));
        });
        With("turn", r =>
        {
            r.M.Record(); r.Go(.1);
            r.Button(Act.Right, true); r.Go(.05);
            for (int n = 0; n < 500; n++) { r.Mouse(3, -1, false); r.Stage.T += .001; if (n % 10 == 0) r.Ear.Tick(); }
            r.Button(Act.Right, false); r.Go(.1); r.Mouse(10, 0); r.Go(.05);
            Track t = r.Done(); Act[] u = Of(t, Do.Turn);
            Check("with the right button held the way counts, and none of it is lost", u.Sum(a => a.X) == 1500 && u.Sum(a => a.Y) == -500 && u.Length <= 60, u.Length + " turns, " + u.Sum(a => a.X) + "," + u.Sum(a => a.Y));
            int down = t.Acts.FindIndex(a => a.Do == Do.Press), up = t.Acts.FindIndex(a => a.Do == Do.Release);
            Check("no places in between, and places again after it", t.Acts.Skip(down + 1).Take(up - down - 1).All(a => a.Do == Do.Turn) && t.Acts[t.Acts.Count - 1].Do == Do.Move, Text(t));
        });
        With("locked", r =>
        {
            r.M.Record(); r.Go(.1); r.Tap(System.Windows.Forms.Keys.A, A);
            for (int n = 0; n < 100; n++) { r.Mouse(5, 0, false); r.Go(.01); }
            Track t = r.Done();
            Check("a pointer that the game holds without a button gives turns too", Of(t, Do.Turn).Sum(a => a.X) == 500 && Of(t, Do.Move).Length == 1, Text(t));
        });
        With("drag", r =>
        {
            r.M.Record(); r.Go(.1); r.Stage.PointerX = 1090; r.Button(Act.Left, true); r.Go(.05); r.Mouse(300, 0); r.Go(.05); r.Button(Act.Left, false);
            Track t = r.Done();
            Check("a drag that leaves the game stays at its edge", Of(t, Do.Release).Length == 1 && Of(t, Do.Release)[0].X == 999 && t.Acts.All(a => a.X < 1000), Text(t));
        });
        With("moved", r =>
        {
            r.M.Record(); r.Go(.1); r.Stage.PointerX = 600; r.Stage.PointerY = 450; r.Button(Act.Left, true); r.Go(.05); r.Button(Act.Left, false);
            r.Stage.Game = new Box { X = 300, Y = 300, W = 2000, H = 1600 }; r.Go(.1);
            r.Stage.PointerX = 1300; r.Stage.PointerY = 1100; r.Button(Act.Left, true); r.Go(.05); r.Button(Act.Left, false);
            Track t = r.Done(); Act[] p = Of(t, Do.Press);
            Check("a window that moves and grows meanwhile gives the same place", p.Length == 2 && p[0].X == 500 && p[1].X == 500 && p[1].Y == 400 && t.W == 1000, Text(t));
        });
    }

    static void Ends()
    {
        Console.WriteLine("--- how a recording ends");
        With("empty", r =>
        {
            r.M.Record(); r.Go(1); r.Mouse(100, 0); r.Go(.1); r.M.Stop();
            Check("an empty one is not saved and says so", r.M.All.Length == 0 && r.M.Now.Name == "" && Sentence(r.M.Now.Text) && r.M.Now.Text.Contains("Nothing"), r.M.Now.Text);
            Check("no file is left", !Directory.Exists(r.Folder) || Directory.GetFiles(r.Folder).Length == 0);
        });
        With("held", r =>
        {
            r.M.Record(); r.Go(.1); r.Key(System.Windows.Forms.Keys.W, W, true); r.Go(.1); r.Button(Act.Right, true); r.Go(.1);
            Track t = r.Done();
            Check("what is still held is let go at the end", Keys(t).Length == 2 && Is(Keys(t)[1], 300, Do.Up, W) && Of(t, Do.Release).Length == 1, Text(t));
        });
        With("30 minutes", r =>
        {
            r.M.Record(); r.Go(.1); r.Tap(System.Windows.Forms.Keys.A, A);
            for (int n = 0; n < 1810 && !r.Ear.Stopped; n++) { r.Stage.T += 1; r.Ear.Tick(); }
            Check("stops at 30 minutes, saves, and tells why", r.M.Now.Mode == MacroMode.Idle && Sentence(r.M.Now.StoppedWhy) && r.M.Now.StoppedWhy.Contains("30 minutes") && r.Ear.Stopped && r.Saved().Length == 1800000, r.M.Now.StoppedWhy);
        });
        With("many", r =>
        {
            r.M.Record(); r.Go(.1); r.Key(System.Windows.Forms.Keys.W, W, true);
            for (int n = 0; n < 130000 && !r.Ear.Stopped; n++) { r.Stage.T += .002; r.Key(System.Windows.Forms.Keys.A, A, n % 2 == 0); }
            Track t = r.Saved(); long size = new FileInfo(r.PathOf(r.M.Now.Name)).Length;
            Check("stops at too many inputs, saves, and tells why", Sentence(r.M.Now.StoppedWhy) && t.Acts.Count >= Track.MaxActs && t.Acts[t.Acts.Count - 1].Do == Do.Up, r.M.Now.StoppedWhy + " " + size / 1024 + " KB");
            r.Stage.All.Clear();
            Check("and it can be played", r.Play("Macro 1") == null && r.Clean && r.Stage.Of(Do.Down).Length > 59000, r.Info);
        });
        With("closed", r =>
        {
            r.M.Record(); r.Go(.1); r.Key(System.Windows.Forms.Keys.W, W, true); r.Go(.1); r.Stage.IsOpen = false; r.Go(5);
            Check("a closed game ends it and saves", r.M.Now.Mode == MacroMode.Idle && Sentence(r.M.Now.StoppedWhy) && r.M.Now.Name == "Macro 1" && Keys(r.Saved()).Length == 2, r.M.Now.StoppedWhy);
        });
        With("deaf", r =>
        {
            r.M.Record(); r.Go(.1); r.Ear.Failed();
            Check("a listener that fails is told", r.M.Now.Mode == MacroMode.Idle && Sentence(r.M.Now.StoppedWhy), r.M.Now.StoppedWhy);
            r.M.Record(); FakeEar old = r.Ears[0]; r.Go(.1); r.Tap(System.Windows.Forms.Keys.A, A);
            old.Failed(); foreach (int c in new[] { W, A, R }) old.Hear(new Heard { Do = Do.Down, Code = c, Vk = c }); old.Tick();
            Check("an old listener has no say in a new recording", r.M.Now.Mode == MacroMode.Recording && r.M.Now.Inputs == 1);
            r.Stage.ThrowFront = true; r.Key(System.Windows.Forms.Keys.W, W, true); r.Stage.ThrowFront = false;
            Check("after an error it still saves what it has", r.M.Now.Mode == MacroMode.Idle && Sentence(r.M.Now.StoppedWhy) && r.M.All.Length == 1, r.M.Now.StoppedWhy);
        });
        With("dispose", r =>
        {
            r.M.Record(); r.Go(.1); r.Tap(System.Windows.Forms.Keys.A, A); r.M.Dispose();
            Check("closing the app saves the recording and lets go of the stage", File.Exists(r.PathOf("Macro 1")) && r.Ear.Stopped && r.Stage.Disposed);
            Check("nothing starts after that", Sentence(r.M.Record()) && Sentence(r.M.Play("Macro 1", 1, 1)));
        });
    }

    // ------------------------------------------------------------ playing
    static void Timing()
    {
        Console.WriteLine("--- timing");
        With("drift", r =>
        {
            r.Write("x", 1000, "100 down 11", "350 up 11", "600 press left 500 400", "650 release left 500 400");
            r.Stage.Late = .0007; r.Stage.Cost = .0003;           // every wait is a little too long, and every press costs time
            double t0 = r.Stage.T;
            Check("50 rounds are played", r.Play("x", 50) == null && r.Stage.Of(Do.Down).Length == 50 && r.Clean, r.Info);
            double worst = r.Stage.Of(Do.Down).Select((s, n) => Math.Abs(s.T - t0 - n - .1)).Max();
            Check("round 50 is as exact as round 1", worst < .003, F(worst * 1000) + " ms");
            Check("the end is told", r.M.Now.Mode == MacroMode.Idle && Sentence(r.M.Now.Text) && r.M.Now.StoppedWhy == "" && r.M.Now.Name == "x", r.M.Now.Text);
            Check("it ends with the full length", Math.Abs(r.Stage.T - t0 - 50) < .02, F(r.Stage.T - t0));
        });
        foreach (double speed in new[] { .5, 1, 3 })
            With("speed", r =>
            {
                r.Write("x", 3000, "300 down 11", "600 up 11", "2700 down 1E", "2900 up 1E");
                double t0 = r.Stage.T; string why = r.Play("x", 2, speed);
                double[] at = r.Stage.Of(Do.Down).Select(s => (s.T - t0) * speed).ToArray();
                Check("speed " + F(speed), why == null && at.Length == 4 && new[] { .3, 2.7, 3.3, 5.7 }.Zip(at, (a, b) => Math.Abs(a - b)).Max() < 1e-6, string.Join(" ", at.Select(F)));
            });
        With("status", r =>
        {
            r.Write("x", 2000, "100 down 11", "200 up 11", "300 down 1E", "400 up 1E");
            MacroStatus s = null, z = null;
            r.Stage.At(1003, () => s = r.M.Now); r.Stage.At(1041, () => { z = r.M.Now; r.M.Stop(); });
            string why = r.M.Play("x", 0, 1); r.Idle();
            Check("0 rounds: until it is stopped", why == null && z != null && z.Round == 21 && z.Rounds == 0 && r.M.Now.Mode == MacroMode.Idle && r.M.Now.StoppedWhy == "", z == null ? "" : z.Round + " " + r.M.Now.Text);
            Check("the status tells round, way, length and inputs", s != null && s.Mode == MacroMode.Playing && s.Round == 2 && Math.Abs(s.Milliseconds - 1000) < 40 && s.Length == 2000 && s.Inputs == 2 && s.Name == "x" && !s.Waiting && Sentence(s.Text), s == null ? "" : s.Text + " " + s.Milliseconds);
        });
        With("slept", r =>
        {
            r.Write("x", 20000, Enumerable.Range(0, 100).Select(n => n * 200 + (n % 2 == 0 ? " down 11" : " up 11")).ToArray());
            r.Stage.At(1005, () => r.Stage.T += 10);              // the PC stood still
            r.Play("x");
            Act[] a = r.Stage.All.Select(s => s.A).ToArray(); double least = r.Stage.All.Zip(r.Stage.All.Skip(1), (p, q) => q.T - p.T).Min();
            Check("after the PC stood still the inputs do not come all at once", a.Length == 100 && least > .19, F(least));
        });
        With("refused", r =>
        {
            r.Write("x", 100, "0 down 11", "50 up 11");
            foreach (double v in new[] { .49, 3.01, 0, -1, double.NaN, double.PositiveInfinity }) Check("speed " + F(v) + " is refused", Sentence(r.M.Play("x", 1, v)), r.M.Play("x", 1, v));
            Check("-1 rounds are refused", Sentence(r.M.Play("x", -1, 1)));
            foreach (string n in new[] { "y", "", null, @"..\x", r.PathOf("x"), "x.txt" }) Check("no macro named '" + (n == null ? "null" : n.Length > 20 ? "(whole path)" : n) + "'", Sentence(r.M.Play(n, 1, 1)), r.M.Play(n, 1, 1));
            r.Stage.IsOpen = false;
            Check("not without the game", Sentence(r.M.Play("x", 1, 1)), r.M.Play("x", 1, 1));
            r.Stage.IsOpen = true; r.Stage.InFront = false; r.M.Play("x", 0, 1);
            Check("not twice at once, and no recording meanwhile", Sentence(r.M.Play("x", 1, 1)) && Sentence(r.M.Record()), r.M.Record());
            Check("the one that plays keeps its name", Sentence(r.M.Rename("x", "z")) && Sentence(r.M.Delete("X")) && File.Exists(r.PathOf("x")), r.M.Delete("x"));
            r.M.Stop();
            Check("nothing was pressed", r.Stage.All.Count == 0);
        });
    }

    static void Waits()
    {
        Console.WriteLine("--- playing with another window in front");
        With("lost", r =>
        {
            r.Write("x", 4000, "500 down 11", "700 press left 300 200", "3000 release left 300 200", "3500 up 11");
            MacroStatus w = null; int held = -1, sent = -1; double back = 0;
            r.Stage.At(1002, () => r.Stage.InFront = false);
            r.Stage.At(1002.04, () => { w = r.M.Now; held = r.Stage.Down.Count; sent = r.Stage.All.Count; });
            r.Stage.At(1060, () => { back = r.Stage.T; if (r.Stage.All.Count != sent) r.Stage.Wrong.Add("it sent something while it waited"); r.Stage.InFront = true; });
            r.Play("x");
            Check("lets go of everything and says that it waits", w != null && held == 0 && w.Waiting && w.Mode == MacroMode.Playing && Sentence(w.Text), w == null ? "" : w.Text);
            FakeStage.Sent[] d = r.Stage.Of(Do.Down), p = r.Stage.Of(Do.Press), u = r.Stage.Of(Do.Up);
            Check("presses again what was held, a moment after the game is back", d.Length == 2 && p.Length == 2 && d[1].T >= back + .1 && d[1].T < back + .6 && p[1].There && p[1].A.X == 400, r.Info);
            Check("the time that was left goes on from there", u.Length == 2 && Math.Abs(u[1].T - d[1].T - 1.5) < .03, u.Length > 1 ? F(u[1].T - d[1].T) : "");
            Check("clean", r.Clean, r.Info);
        });
        With("visit", r =>
        {
            // Anti AFK brings the game to the front for its click. That is not the user coming back.
            bool visited = false; r.M.Visited = () => visited;
            r.Write("x", 4000, "500 down 11", "3500 up 11"); int sent = -1; double back = 0;
            r.Stage.At(1002, () => r.Stage.InFront = false); r.Stage.At(1003, () => sent = r.Stage.All.Count);
            r.Stage.At(1070, () => { visited = true; r.Stage.InFront = true; }); r.Stage.At(1074, () => r.Stage.InFront = false); r.Stage.At(1074.1, () => visited = false);
            r.Stage.At(1075, () => { if (r.Stage.All.Count != sent) r.Stage.Wrong.Add("it pressed during the visit"); });
            r.Stage.At(1080, () => { back = r.Stage.T; r.Stage.InFront = true; });
            r.Play("x"); FakeStage.Sent[] d = r.Stage.Of(Do.Down);
            Check("presses nothing while Anti AFK visits the game", d.Length == 2 && d[1].T >= back + .2 && r.Clean, r.Info);
            Check("and the user does not wait longer than usual after that", d.Length == 2 && d[1].T < back + .5, r.Info);
        });
        With("visit in front", r =>
        {
            bool visited = false; r.M.Visited = () => visited; int held = -1;
            r.Write("x", 4000, "500 down 11", "3500 up 11"); r.Stage.At(1001, () => visited = true); r.Stage.At(1001.1, () => held = r.Stage.Down.Count); r.Stage.At(1003, () => visited = false);
            r.Play("x");
            Check("a visit while it plays lets go of everything", held == 0 && r.Stage.Of(Do.Down).Length == 2 && r.Clean, r.Info);
            Check("Visited is never null", r.M.Visited != null); r.M.Visited = null; Check("not even after null, and then it is false", r.M.Visited != null && !r.M.Visited());
            r.M.Visited = () => { throw new InvalidOperationException(); }; r.Stage.All.Clear(); r.Play("x");
            Check("an error in it counts as false", r.Stage.All.Count == 2 && r.M.Now.StoppedWhy == "", r.Info);
        });
        With("visit recorded", r =>
        {
            bool visited = false; r.M.Visited = () => visited;
            r.M.Record(); r.Go(.1); r.Tap(System.Windows.Forms.Keys.A, A); r.Go(.1); r.Stage.InFront = false; r.Go(70);
            visited = true; r.Stage.InFront = true; r.Go(1);
            Check("the listener stays off during a visit", !r.Ear.Tick() && r.M.Now.Waiting);
            r.Tap(System.Windows.Forms.Keys.P, 0x19); r.Button(Act.Right, true); r.Button(Act.Right, false); r.Mouse(9, 9); r.Ear.Hear(new Heard { Do = Do.Press, Injected = true });
            r.Key(System.Windows.Forms.Keys.S, 0x1F, true); r.Stage.Keys = new[] { (int)'S' };
            visited = false; r.Go(1);                            // the user came to the game in that moment, with the S still down
            r.Key(System.Windows.Forms.Keys.S, 0x1F, true); r.Key(System.Windows.Forms.Keys.S, 0x1F, false); r.Go(.1); r.Tap(System.Windows.Forms.Keys.R, R);
            Track t = r.Done();
            Check("nothing from a visit is stored", Keys(t).Length == 4 && Keys(t)[0].Code == A && Keys(t)[2].Code == R && Of(t, Do.Press).Length == 0 && t.Length < 2000 && !r.M.Now.Missed, Text(t));
        });
        With("start", r =>
        {
            r.Write("x", 200, "0 down 11", "100 up 11"); r.Stage.InFront = false; r.Stage.At(1030, () => r.Stage.InFront = true);
            r.Play("x");
            Check("begins only when the game comes to the front", r.Stage.All.Count == 2 && r.Stage.All[0].T > 1030 && r.Clean, r.Info);
        });
        With("hotkey", r =>
        {
            r.Write("x", 200, "0 down 11", "100 up 11"); r.Stage.Keys = new[] { 0x11, 'P' }; r.Stage.At(1000.5, () => r.Stage.Keys = new int[0]);
            r.Play("x"); double first = r.Stage.All[0].T;
            r.Stage.Keys = new[] { 0x5B }; double t0 = r.Stage.T; r.Play("x");
            Check("waits until Ctrl, Alt, Shift and Win are let go, but not forever", first >= 1000.5 && first < 1000.6 && r.Stage.All.Count == 4 && r.Stage.All[2].T - t0 < 2.1, F(first) + " " + F(r.Stage.All[2].T - t0));
        });
        With("just before", r =>
        {
            // The focus goes in the last moment: the check right before each input has to see it.
            r.Write("x", 1000, "300 down 11", "310 down 1E", "400 up 11", "500 up 1E");
            r.Stage.At(1000.3, () => r.Stage.InFront = false); r.Stage.At(1005, () => r.Stage.InFront = true);
            r.Play("x");
            Check("the check comes right before the press", r.Stage.Of(Do.Down).Length == 2 && r.Stage.All[0].T > 1005 && r.Clean, r.Info);
        });
        With("covered", r =>
        {
            r.Write("x", 1000, "100 down 11", "200 move 250 150", "300 press left 300 200", "350 release left 300 200", "500 up 11");
            MacroStatus w = null; int held = -1;
            r.Stage.Covered = (x, y) => x < 500; r.Stage.At(1002, () => { w = r.M.Now; held = r.Stage.Down.Count; }); r.Stage.At(1010, () => r.Stage.Covered = (x, y) => false);
            r.Play("x"); FakeStage.Sent[] p = r.Stage.Of(Do.Press);
            Check("a click on a covered place waits", w != null && w.Waiting && held == 0 && Sentence(w.Text) && p.Length == 1 && p[0].T > 1010 && p[0].A.X == 400 && p[0].A.Y == 250, w == null ? "" : w.Text);
            Check("clean", r.Clean, r.Info);
        });
        With("covered wheel", r =>
        {
            r.Write("x", 1000, "300 wheel 120 300 200"); r.Stage.Covered = (x, y) => true; r.Stage.At(1005, () => r.M.Stop());
            r.M.Play("x", 1, 1); r.Idle();
            Check("so does the wheel, and it can be stopped there", r.Stage.All.Count == 0 && r.M.Now.StoppedWhy == "");
        });
        With("not taken", r =>
        {
            r.Write("x", 1000, "100 down 11", "500 up 11"); r.Stage.Refuse = true; r.Stage.At(1003, () => r.Stage.Refuse = false);
            r.Play("x");
            Check("a press that Windows does not take is tried again", r.Stage.All.Count == 2 && r.Stage.All[0].T > 1003 && r.Clean, r.Info);
        });
    }

    static void Lets()
    {
        Console.WriteLine("--- it always lets go");
        string[] held = { "100 down 11", "150 down E048", "200 press right 500 400", "250 press left 500 400", "9000 up 11" };
        With("stop", r => { r.Write("x", 10000, held); r.Stage.At(1002, () => { Check("  four things are held", r.Stage.Down.Count == 4); r.M.Stop(); Check("a stop lets go before it returns", r.Clean, r.Info); }); r.Play("x"); Check("and nothing comes after it", r.Stage.All.Count == 8 && r.Clean, r.Stage.All.Count + ""); });
        With("round", r => { r.Write("x", 10000, held); r.Play("x", 2); Check("the end of a round lets go of what the file forgot", r.Clean && r.Stage.Of(Do.Down).Length == 4, r.Info); });
        With("closed", r => { r.Write("x", 10000, held); r.Stage.At(1002, () => r.Stage.IsOpen = false); r.Play("x"); Check("a closed game ends it, with the reason", r.Clean && Sentence(r.M.Now.StoppedWhy) && r.Stage.T < 1006, r.Info); });
        With("error", r => { r.Write("x", 10000, held); r.Stage.ThrowAt = 3; r.Play("x"); Check("an error while pressing", r.Clean && Sentence(r.M.Now.StoppedWhy), r.Info); });
        With("error 2", r => { r.Write("x", 10000, held); r.Stage.At(1002, () => r.Stage.ThrowFront = true); r.Play("x"); Check("an error while looking for the window", r.Clean && Sentence(r.M.Now.StoppedWhy), r.Info); });
        With("dispose", r =>
        {
            r.Write("x", 10000, held); r.Stage.RealTime = true; r.M.Play("x", 0, 3); Thread.Sleep(300);
            int n = r.Stage.Down.Count; r.M.Dispose();
            Check("closing the app", n == 4 && r.Clean && r.Stage.Disposed, n + " " + r.Info);
        });
        With("late", r =>
        {
            // Windows takes no input while its lock screen is open.
            r.Write("x", 10000, held); r.Stage.RealTime = true; r.M.Play("x", 1, 3); Thread.Sleep(300);
            r.Stage.RefuseUp = true; r.M.Stop(); int n = r.Stage.Down.Count; Thread.Sleep(200); r.Stage.RefuseUp = false;
            for (int k = 0; k < 100 && r.Stage.Down.Count > 0; k++) Thread.Sleep(10);
            Check("a release that Windows does not take is sent again", n == 4 && r.Clean, n + " " + r.Info);
        });
        With("administrator", r =>
        {
            r.Write("x", 4000, held.Take(4).Concat(new[] { "3000 up 11" }).ToArray()); int n = -1, later = -1;
            r.Stage.At(1002, () => { r.Stage.InFront = false; r.Stage.Admin = true; }); r.Stage.At(1060, () => { n = r.Stage.Down.Count; r.Stage.Admin = false; }); r.Stage.At(1060.1, () => later = r.Stage.Down.Count);
            r.Stage.At(1062, () => r.Stage.InFront = true);
            r.Play("x");
            Check("Task Manager in front: lets go as soon as Windows takes it", n == 4 && later == 0 && r.Clean && r.Stage.Of(Do.Down).Length == 4, n + " " + later + " " + r.Info);
        });
        With("administrator, stopped", r =>
        {
            r.Write("x", 10000, held); r.Stage.RealTime = true; r.M.Play("x", 1, 3); Thread.Sleep(300);
            r.Stage.InFront = false; r.Stage.Admin = true; Thread.Sleep(100); r.M.Stop(); Thread.Sleep(200); int n = r.Stage.Down.Count; r.Stage.Admin = false;
            for (int k = 0; k < 100 && r.Stage.Down.Count > 0; k++) Thread.Sleep(10);
            Check("also when it was stopped there", n == 4 && r.Clean, n + " " + r.Info);
        });
        With("user holds", r =>
        {
            r.Write("x", 4000, "500 down 11", "3500 up 11"); r.Stage.At(1002, () => { r.Stage.InFront = false; r.Stage.User.Add(W); }); r.Stage.At(1030, () => { r.Stage.User.Clear(); r.Stage.InFront = true; });
            r.Play("x");
            Check("a key that the user holds in the other window is left to him", r.Stage.Resent <= 3 && r.Clean, r.Stage.Resent + " " + r.Info);
        });
    }

    /// <summary>The last look before each press, without everything else that also looks.</summary>
    static void Last()
    {
        FakeStage s = new FakeStage(); Fingers f = new Fingers(s); Act w = new Act { Do = Do.Down, Code = W }, click = new Act { Do = Do.Press, X = 200, Y = 200 };
        s.InFront = false; Check("nothing is pressed when the game went away in the last moment", !f.Make(w, false) && !f.Make(click, true) && s.All.Count == 0 && f.Empty);
        s.InFront = true; Check("pressed when it is there", f.Make(w, false) && f.Make(click, true) && s.Down.Count == 2 && !f.Empty);
        f.Close(); Check("nothing is pressed after the end", s.Down.Count == 0 && !f.Make(w, false) && !f.Make(click, true) && s.All.Count == 4 && f.Empty && s.Wrong.Count == 0);
        s.Dispose();
    }

    static void Places()
    {
        Console.WriteLine("--- where it clicks");
        foreach (Box b in new[] { new Box { X = 700, Y = 300, W = 1000, H = 800 }, new Box { X = -1500, Y = -200, W = 500, H = 400 }, new Box { X = 0, Y = 0, W = 3000, H = 1200 } })
            With("place", r =>
            {
                r.Write("x", 500, "0 move 0 0", "50 press left 500 200", "80 release left 500 200", "100 press middle 999 799", "150 release middle 999 799"); r.Stage.Game = b;
                r.Play("x"); FakeStage.Sent[] p = r.Stage.Of(Do.Press);
                bool same = b.W == 1000;
                Check("window at " + b.X + "," + b.Y + " with " + b.W + "x" + b.H, r.Clean && p.Length == 2 && Math.Abs(p[0].A.X - b.X - b.W / 2) <= (same ? 0 : 2) && Math.Abs(p[0].A.Y - b.Y - b.H / 4) <= (same ? 0 : 2) && r.Stage.Inside(p[1].A.X, p[1].A.Y) && p.All(s => s.There), p.Length == 2 ? p[0].A.X + "," + p[0].A.Y + " " + p[1].A.X + "," + p[1].A.Y : r.Info);
            });
        With("turn", r =>
        {
            r.Write("x", 1000, "100 press right 500 400", "200 turn 40 -7", "250 press left 500 400", "300 release left 500 400", "310 move 20 20", "400 turn 3 2", "500 release right 500 400", "600 move 10 10", "650 turn 5 5");
            r.Stage.Game = new Box { X = 0, Y = 0, W = 2000, H = 1600 };
            r.Play("x"); FakeStage.Sent[] u = r.Stage.Of(Do.Turn), m = r.Stage.Of(Do.Move), p = r.Stage.Of(Do.Press);
            Check("the way of a turn is played as it is, also in a larger window", u.Length == 3 && u[0].A.X == 40 && u[0].A.Y == -7, r.Info);
            Check("the pointer is not put anywhere while the right button is held", m.Length == 1 && m[0].T > 1000.55 && p.Length == 2 && p[0].There && !p[1].There && r.Stage.Of(Do.Release).All(s => !s.There) && r.Clean, r.Info);
        });
        With("own", r =>
        {
            r.M.Own = new[] { System.Windows.Forms.Keys.F8, System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.R };
            r.Write("x", 1000, "0 down 42", "50 up 42", "100 down 1D", "120 down 13", "140 up 13", "160 up 1D", "200 down 13", "250 up 13", "300 down 38", "310 down 3E", "320 up 3E", "330 up 38");
            r.Play("x"); int[] k = r.Stage.Of(Do.Down).Select(s => s.A.Code).ToArray();
            Check("a macro never presses the hotkeys of the app, nor Alt+F4", k.SequenceEqual(new[] { Ctrl, R, Alt }) && r.Clean, string.Join(" ", k.Select(c => c.ToString("X"))));
        });
    }

    static void Real()
    {
        Console.WriteLine("--- with the real clock");
        With("pause", r =>
        {
            r.Write("x", 600000, "50 down 11", "500000 up 11"); r.Stage.RealTime = true; r.M.Play("x", 1, 1); Thread.Sleep(400);
            int n = r.Stage.Down.Count; Stopwatch w = Stopwatch.StartNew();
            Thread t = new Thread(() => r.M.Stop()); t.Start(); t.Join();
            double ms = w.Elapsed.TotalMilliseconds;
            Check("a stop in a long pause works in less than 50 ms, from any thread", n == 1 && r.Clean && r.M.Now.Mode == MacroMode.Idle && ms < 50, F(ms) + " ms " + r.Info);
            Check("and the next one can start at once", r.M.Play("x", 1, 1) == null && r.M.Now.Mode == MacroMode.Playing); Thread.Sleep(200); r.M.Stop();
            Check("clean", r.Clean, r.Info);
        });
        With("exact", r =>
        {
            r.Write("x", 1500, Enumerable.Range(1, 60).Select(n => n * 23 + (n % 2 == 1 ? " down 11" : " up 11")).ToArray()); r.Stage.RealTime = true;
            double half = 99, worst = 99; Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.Normal;           // as in the app
            for (int k = 0; k < 4 && half >= 2; k++)             // a busy PC gets more tries: this asks what the engine can do
            {
                r.Stage.All.Clear(); r.Play("x");
                // Against the middle one, so that one late first press does not count 60 times.
                double[] at = r.Stage.All.Select((t, n) => t.T - n * .023).ToArray(); double middle = at.OrderBy(v => v).ElementAt(at.Length / 2);
                double[] off = at.Select(t => Math.Abs(t - middle) * 1000).OrderBy(v => v).ToArray(); half = off[off.Length / 2]; worst = off[off.Length - 1];
            }
            Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal;
            Check("real presses are exact to a millisecond or two", half < 2, "middle " + F(half) + " ms, worst " + F(worst) + " ms");
        });
        With("many stops", r =>
        {
            r.Write("x", 200, "0 down 11", "10 press left 5 5", "150 release left 5 5", "180 up 11"); r.Stage.RealTime = true;
            for (int n = 0; n < 30; n++) { r.M.Play("x", 0, 3); Thread.Sleep(n % 7 * 5); Thread[] t = { new Thread(r.M.Stop), new Thread(r.M.Stop) }; foreach (Thread x in t) x.Start(); foreach (Thread x in t) x.Join(); if (r.Stage.Down.Count > 0) break; }
            Check("30 quick starts and stops leave nothing held", r.Clean && r.M.Now.Mode == MacroMode.Idle, r.Info);
        });
        using (Desktop d = new Desktop("RobloxPlayerBeta"))
        {
            // Only looks. Nothing is sent.
            Box b; int x, y; double t = d.Clock(); d.Rest(.02, true); double took = d.Clock() - t;
            d.Front(out b); d.Open(); d.Cursor(out x, out y); d.Blocked();
            foreach (int code in new[] { W, 0x47, 0x4A, 0x53, 0xE048 }) d.IsDown(new Act { Do = Do.Down, Code = code });
            for (int n = 0; n < 5; n++) d.IsDown(new Act { Do = Do.Press, Code = n });
            Check("the real clock and window calls work", took >= .02 && took < .2 && !d.Free(-30000, -30000), F(took * 1000) + " ms");
        }
        using (Desktop d = new Desktop("no such game")) { Box b; Check("no window belongs to a game that does not exist", !d.Front(out b) && !d.Open() && !d.Free(b.X, b.Y)); }
    }

    // ------------------------------------------------------------ files
    static void Files()
    {
        Console.WriteLine("--- files");
        With("round trip", r =>
        {
            r.M.Record(); r.Go(.1); r.Tap(System.Windows.Forms.Keys.W, W); r.Tap(System.Windows.Forms.Keys.OemSemicolon, 0x27); r.Button(Act.Right, true); r.Mouse(-9, 4, false); r.Go(.05); r.Button(Act.Right, false); r.Mouse(9, 9); r.Go(.02);
            for (int b = 0; b < 5; b++) { r.Button(b, true); r.Go(.02); r.Button(b, false); }
            r.Ear.Hear(new Heard { Do = Do.Wheel, Code = 120 });
            Track t = r.Done(); string text = File.ReadAllText(r.PathOf("Macro 1"));
            StringWriter again = new StringWriter(); t.Write(again);
            Check("reading and writing gives the same file", text == again.ToString() && t.Acts.Count > 15 && t.Inputs == 9, t.Acts.Count + " lines, " + t.Inputs + " inputs");
            Check("a person can read it", text.Contains("down 11 ; W") && text.Contains("press right 500 400") && text.Contains("turn -9 4") && text.StartsWith("Dao Protector macro"), "");
            Check("only this one file is there", Directory.GetFiles(r.Folder).Length == 1);
        });
        With("damaged", r =>
        {
            string head = "Dao Protector macro, version 1\r\nsize 1000 800\r\nlength 1000\r\n", ok = "0 down 11\r\n10 up 11\r\n";
            Dictionary<string, string> all = new Dictionary<string, string>
            {
                { "nothing", "" }, { "other text", "my shopping list\r\nmilk" }, { "newer", head.Replace("version 1", "version 2") + ok }, { "no size", "Dao Protector macro, version 1\r\nlength 1000\r\n" + ok }, { "no length", "Dao Protector macro, version 1\r\nsize 1000 800\r\n" + ok },
                { "no inputs", head }, { "only moves", head + "0 move 1 1\r\n" }, { "word", head + "0 explode 11\r\n" }, { "back in time", head + "10 down 11\r\n5 up 11\r\n" }, { "after the end", head + "0 down 11\r\n1001 up 11\r\n" }, { "minus", head + "-5 down 11\r\n" },
                { "place outside", head + "0 press left 1000 5\r\n" }, { "place below 0", head + "0 press left -1 5\r\n" }, { "windows key", head + "0 down E05B\r\n" }, { "key 0", head + "0 down 0\r\n" }, { "large number", head + "0 down 99999999999\r\n" }, { "half a line", head + ok + "20 press le" }, { "too many words", head + "0 down 11 12\r\n" },
                { "button", head + "0 press nose 5 5\r\n" }, { "wheel", head + "0 wheel 99999 5 5\r\n" }, { "turn", head + "0 down 11\r\n0 turn 99999999 0\r\n" }, { "31 minutes", head.Replace("length 1000", "length 1860000") + ok }, { "length 0", head.Replace("length 1000", "length 0") + ok }, { "large window", head.Replace("1000 800", "99999 800") + ok },
                { "binary", "MZ\0\0\x1\x2\xff" }, { "zeros", head + "0 down 11\r\n" + new string('\0', 500) }
            };
            Directory.CreateDirectory(r.Folder);
            foreach (KeyValuePair<string, string> f in all) File.WriteAllText(r.PathOf(f.Key), f.Value);
            using (FileStream f = File.Create(r.PathOf("huge"))) f.SetLength(20 << 20);
            r.Write("good", 100, "0 down 11", "50 up 11"); File.WriteAllText(Path.Combine(r.Folder, "readme.md"), "x");
            r.M.Rename("good", "fine");
            Check("only the good one is listed", r.M.All.Length == 1 && r.M.All[0].Name == "fine", string.Join(",", r.M.All.Select(m => m.Name)));
            foreach (string n in all.Keys.Concat(new[] { "huge" })) { string why = r.M.Play(n, 1, 1); Check("damaged: " + n, Sentence(why), why); r.M.Stop(); }
            Check("nothing was pressed", r.Stage.All.Count == 0);
            using (File.Open(r.PathOf("fine"), FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { string why = r.M.Play("fine", 1, 1); Check("a file that is open elsewhere is refused", Sentence(why), why); why = r.M.Rename("fine", "other"); Check("and cannot be renamed", Sentence(why), why); }
            Check("a damaged one can still be deleted", r.M.Delete("zeros") == null && r.Binned.Count == 1);
        });
        With("full", r =>
        {
            r.M.Record(); r.Go(.1); r.Tap(System.Windows.Forms.Keys.A, A); Directory.Delete(r.Folder, true); File.WriteAllText(r.Folder, "in the way"); r.M.Stop();
            Check("a recording that cannot be saved is told", r.M.Now.Mode == MacroMode.Idle && Sentence(r.M.Now.StoppedWhy) && r.M.Now.Name == "", r.M.Now.StoppedWhy);
            Check("no new recording while the old one is not safe", Sentence(r.M.Record()) && r.Ears.Count == 1, r.M.Record());
            r.M.Stop(); Check("a stop that does not help keeps saying it", Sentence(r.M.Now.StoppedWhy));
            File.Delete(r.Folder); r.M.Stop();
            Check("the next stop saves it", r.M.Now.Name == "Macro 1" && r.M.Now.StoppedWhy == "" && r.M.Now.Text == "Saved as Macro 1." && Keys(r.Saved()).Length == 2 && r.M.All.Length == 1, r.M.Now.Text);
            r.M.Stop(); Check("only once", r.M.All.Length == 1);
        });
        With("full, then record", r =>
        {
            r.M.Record(); r.Go(.1); r.Tap(System.Windows.Forms.Keys.A, A); Directory.Delete(r.Folder, true); File.WriteAllText(r.Folder, "in the way"); r.M.Stop(); File.Delete(r.Folder);
            Check("the next recording saves the old one first", r.M.Record() == null && File.Exists(r.PathOf("Macro 1")) && r.M.Now.Mode == MacroMode.Recording);
            r.Go(.1); r.Tap(System.Windows.Forms.Keys.R, R); Directory.Delete(r.Folder, true); File.WriteAllText(r.Folder, "in the way"); r.M.Stop(); File.Delete(r.Folder); r.M.Dispose();
            Check("so does closing the app", Keys(Track.Read(r.PathOf("Macro 1")))[0].Code == R);
        });
        With("full, then play", r =>
        {
            r.M.Record(); r.Go(.1); r.Tap(System.Windows.Forms.Keys.A, A); Directory.Delete(r.Folder, true); File.WriteAllText(r.Folder, "in the way"); r.M.Stop(); File.Delete(r.Folder);
            r.Write("x", 60000, "0 down 11"); r.Stage.RealTime = true; string why = r.M.Play("x", 1, 1); r.M.Dispose();
            Check("closing the app while another macro plays saves it, too", why == null && File.Exists(r.PathOf("Macro 1")) && r.Clean, r.Info);
        });
        With("short trouble", r =>
        {
            r.M.Record(); r.Go(.1); r.Tap(System.Windows.Forms.Keys.A, A); Directory.Delete(r.Folder, true); File.WriteAllText(r.Folder, "in the way");
            new Thread(() => { Thread.Sleep(150); File.Delete(r.Folder); }).Start(); r.M.Stop();
            Check("trouble for a moment is waited out", r.M.Now.Name == "Macro 1" && r.M.Now.StoppedWhy == "", r.M.Now.Text);
            r.M.Record(); r.Go(.1); r.Tap(System.Windows.Forms.Keys.A, A);
            using (new FileStream(Path.Combine(r.Folder, "~new macro.tmp"), FileMode.Create, FileAccess.ReadWrite, FileShare.None)) r.M.Stop();
            Check("a temporary file that somebody holds is no trouble", r.M.Now.Name == "Macro 2", r.M.Now.Text);
        });
        With("hostile", r =>
        {
            // It took 49 seconds once. The limits leave room for a busy PC.
            foreach (string line in new[] { "60000 down 1D", "60000 down 11", "60000 press left 5 5" })
            {
                r.Write("x", 60000, Enumerable.Repeat(line, 120000).ToArray()); r.Stage.All.Clear();
                Stopwatch w = Stopwatch.StartNew(); string why = r.M.Play("x", 1, 1); double start = w.Elapsed.TotalSeconds; bool ended = why == null && r.Idle(); double all = w.Elapsed.TotalSeconds;
                Check("120,000 times '" + line + "' does not hold anything up", why == null && ended && start < 5 && all < 20 && r.Clean, F(start) + " s to start, " + F(all) + " s in all");
            }
            StringBuilder b = new StringBuilder(); for (int n = 0; n < 60000; n++) b.Append("60000 down " + (n % 100 + 1 == 0x54 ? 1 : n % 100 + 1).ToString("X") + "\r\n60000 down E01D\r\n");
            r.Write("y", 60000, b.ToString()); Stopwatch v = Stopwatch.StartNew(); r.M.Play("y", 1, 1); double s2 = v.Elapsed.TotalSeconds; r.Idle();
            Check("neither do all keys at once", s2 < 5 && r.Clean, F(s2) + " s to start");
        });
        With("dropped in", r =>
        {
            Check("no macros at first", r.M.All.Length == 0);
            r.Write("from a friend", 100, "0 down 11");
            for (int n = 0; n < 60 && r.M.All.Length == 0; n++) Thread.Sleep(100);
            Check("a file that is put into the folder appears by itself", r.M.All.Length == 1);
        });
    }

    static void Names()
    {
        Console.WriteLine("--- names");
        With("names", r =>
        {
            Directory.CreateDirectory(r.Folder); File.WriteAllText(r.PathOf("Macro 1"), "something of the user");
            r.M.Record(); r.Go(.1); r.Tap(System.Windows.Forms.Keys.A, A); r.M.Stop();
            Check("a new recording never replaces a file", r.M.Now.Name == "Macro 2" && File.ReadAllText(r.PathOf("Macro 1")) == "something of the user", r.M.Now.Name);
            Func<string, string, string, bool> to = (from, name, becomes) => { string why = r.M.Rename(from, name); return why == null && r.M.All.Length == 1 && r.M.All[0].Name == becomes && File.Exists(r.PathOf(becomes)); };
            Check("rename", to("macro 2", "Farm Qi", "Farm Qi"));
            Check("the status goes on to use the right name", r.M.Now.Name == "Farm Qi", r.M.Now.Text);
            Check("only large and small letters", to("Farm Qi", "FARM qi", "FARM qi"));
            Check("to itself", to("FARM qi", "FARM qi", "FARM qi"));
            Check("cleaned for the file system", to("FARM qi", "  a<b>:c\"/\\|?*\t  d. ", "abc d"), r.M.All[0].Name);
            Check("no way out of the folder", to("abc d", @"..\..\evil", "evil") && Directory.GetFiles(r.Folder).Length == 2, r.M.All[0].Name);
            Check("at most 40 letters", to("evil", new string('x', 60), new string('x', 40)));
            Check("letters that hide the end of a name are removed", to(new string('x', 40), "abc\u202Etxt\u200B", "abctxt"));
            Check("other languages are fine", to("abctxt", "\u4fee\u70bc \u00e4", "\u4fee\u70bc \u00e4"));
            Check("back", to("\u4fee\u70bc \u00e4", "x", "x"));
            foreach (string n in new[] { "", "   ", null, "...", "???", "con", "CON", "nul", "Com1", "lpt9", "con.txt", "aux ", "COM\u00b9", "conin$", "Macro 1", "MACRO 1" })
            { string why = r.M.Rename("x", n); Check("name '" + n + "' is refused", Sentence(why) && File.Exists(r.PathOf("x")), why); }
            Check("no such macro", Sentence(r.M.Rename("nope", "y")) && Sentence(r.M.Delete("nope")) && Sentence(r.M.Delete(@"..\x")) && Sentence(r.M.Delete(null)), r.M.Delete("nope"));
            r.M.ToBin = p => false;
            Check("a delete that does not work is told", Sentence(r.M.Delete("x")) && r.M.All.Length == 1, r.M.Delete("x"));
            r.M.ToBin = p => { r.Binned.Add(p); File.Delete(p); return true; };
            Check("delete goes to the Recycle Bin", r.M.Delete("X") == null && r.Binned.Single() == r.PathOf("x") && r.M.All.Length == 0);
        });
        With("sorted", r =>
        {
            foreach (string n in new[] { "Macro 10", "Macro 2", "a", "Zed" }) r.Write(n, 100, "0 down 11");
            r.M.Rename("Zed", "Zed 1");
            Check("sorted as a person would", string.Join(",", r.M.All.Select(m => m.Name)) == "a,Macro 2,Macro 10,Zed 1", string.Join(",", r.M.All.Select(m => m.Name)));
        });
    }

    // ------------------------------------------------------------ the real listener and the real Recycle Bin
    /// <summary>"listen": the real one registers for a moment. What it hears is thrown away here.</summary>
    static void Listen(bool on)
    {
        Console.WriteLine("--- the real listener" + (on ? "" : ", which hears nothing while the game is not in front"));
        for (int n = 0; n < 3; n++)
        {
            int ticks = 0, heard = 0, failed = 0;
            RawListener l = new RawListener();
            l.Start(h => heard++, () => { ticks++; return on; }, () => failed++);
            Thread.Sleep(200); bool registered = l.On; l.Stop(); Thread.Sleep(60); int then = ticks; Thread.Sleep(60);
            Check("starts, ticks and ends", ticks > 1 && failed == 0 && registered == on && !l.On && then == ticks && (on || heard == 0), ticks + " ticks, on " + registered);
        }
    }
    /// <summary>"bin": puts one real file into the Recycle Bin.</summary>
    static void Bin()
    {
        string p = Path.Combine(Path.GetTempPath(), "macro test, may be deleted.txt"); File.WriteAllText(p, "x");
        Check("the real Recycle Bin takes a file", Shelf.Bin(p) && !File.Exists(p)); Check("and says no to a missing one", !Shelf.Bin(p));
    }
}
}

static class MacroTest { static int Main(string[] args) { return MacroTests.Tests.Main(args); } }
