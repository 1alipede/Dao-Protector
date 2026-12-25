using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Macros;

/// <summary>The macro part: starts and stops the recording and the playing, and tells the window about it.</summary>
public class Macro : IMacro
{
    const string OpenFirst = "Open Roblox first.", Broken = "Something went wrong, so the recording stopped.";

    readonly IStage stage; readonly Func<IListener> newListener; readonly Shelf shelf;
    /// <summary>For all fields below. Only `now` and `own` are read without it.</summary>
    readonly object gate = new object();
    readonly EventHandler leave;
    Recorder recorder; IListener listener; Performer performer;
    volatile MacroStatus now = new MacroStatus { Text = "Ready." };
    volatile Keys[] own = new Keys[0];
    volatile Func<bool> visited = No;
    /// <summary>A recording that could not be saved so far, or null, and whether it missed something.</summary>
    Track unsaved; bool missed;
    bool disposed;

    /// <summary>process: the name of the game's program, without ".exe".</summary>
    public Macro(string process) : this(new Desktop(process), () => new RawListener(), Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "macros")) { }
    internal Macro(IStage stage, Func<IListener> newListener, string folder)
    {
        this.stage = new Unvisited(stage, () => visited()); this.newListener = newListener; shelf = new Shelf(folder);
        leave = (s, e) => Stop();
        AppDomain.CurrentDomain.ProcessExit += leave;
        AppDomain.CurrentDomain.UnhandledException += Crash;
    }
    void Crash(object sender, UnhandledExceptionEventArgs e) { Stop(); }
    internal Func<string, bool> ToBin { get { return shelf.ToBin; } set { shelf.ToBin = value; } }

    public MacroStatus Now { get { return now; } }
    public MacroInfo[] All { get { return shelf.All; } }
    public Keys[] Own { get { return (Keys[])own.Clone(); } set { own = value == null ? new Keys[0] : (Keys[])value.Clone(); } }

    static bool No() { return false; }
    public Func<bool> Visited { get { return visited; } set { visited = value ?? No; } }

    /// <summary>Null, or why nothing can start now.</summary>
    string Busy()
    {
        return disposed ? "The app is closing." : recorder != null ? "Stop the recording first." : performer != null ? "Stop the macro first." : stage.Open() ? null : OpenFirst;
    }

    // ------------------------------------------------------------ recording
    public string Record()
    {
        lock (gate)
        {
            string why = Busy() ?? (unsaved != null ? Keep("") : null) ?? shelf.Ready();
            if (why != null) return why;
            Recorder r = recorder = new Recorder(stage, () => own);
            listener = newListener();
            now = new MacroStatus { Mode = MacroMode.Recording, Waiting = true, Text = "Recording starts when Roblox is in front." };
            listener.Start(h => During(r, () => r.Hear(h)), () => { During(r, () => { r.Tick(); Show(r); }); return !r.Waiting; },
                () => { lock (gate) if (recorder == r) Save("Windows did not let the app listen to the keyboard and the mouse."); });
            return null;
        }
    }
    /// <summary>On the thread of the listener. An old one that is still ending is ignored.</summary>
    void During(Recorder r, Action what)
    {
        lock (gate)
        {
            if (recorder != r) return;
            try { what(); } catch (Exception) { Save(Broken); return; }
            if (r.Closed) Save("Roblox was closed, so the recording stopped.");
            else if (r.TooLong) Save("The recording stopped at 30 minutes, the most that one macro can have.");
            else if (r.TooMany) Save("The recording stopped, because one macro cannot have more inputs.");
        }
    }
    void Show(Recorder r)
    {
        now = new MacroStatus
        {
            Mode = MacroMode.Recording, Waiting = r.Waiting, Milliseconds = r.Milliseconds, Length = r.Milliseconds, Inputs = r.Inputs, Missed = r.SawInjected,
            Text = r.Waiting ? "Waiting until Roblox is in front." : "Recording. " + r.Inputs + (r.Inputs == 1 ? " input." : " inputs.")
        };
    }
    /// <summary>Ends the recording and saves it. why: when it stops by itself.</summary>
    void Save(string why)
    {
        Recorder r = recorder;
        recorder = null; listener.Stop(); missed = r.SawInjected;
        try { unsaved = r.Finish(); } catch (Exception) { why = Broken; }
        if (unsaved != null) Keep(why);
        else now = new MacroStatus { Text = missed ? "Nothing was recorded. Input from another program or a touchpad does not count." : "Nothing was recorded.", StoppedWhy = why, Missed = missed };
    }
    /// <summary>Saves the recording that is not saved yet. When that fails, it stays for the next try. Null, or why not.</summary>
    string Keep(string why)
    {
        string name; Track t = unsaved; string failed = shelf.Save(t, out name);
        if (failed == null) unsaved = null;
        now = new MacroStatus
        {
            Name = name, StoppedWhy = failed ?? why, Inputs = t.Inputs, Milliseconds = t.Length, Length = t.Length, Missed = missed,
            Text = failed ?? "Saved as " + name + "." + (missed ? " Clicks of a touchpad or of another program were not recorded." : "")
        };
        return failed;
    }

    // ------------------------------------------------------------ playing
    public string Play(string name, int rounds, double speed)
    {
        lock (gate)
        {
            Track t; string real;
            string why = Busy();
            if (why != null && why != OpenFirst) return why;
            if (!(speed >= .5 && speed <= 3)) return "The speed can be 0.5 to 3.";
            if (rounds < 0) return "Choose 1 round or more, or 0 to play until you stop it.";
            why = shelf.Load(name, out t, out real) ?? why;
            if (why != null) return why;
            Performer p = performer = new Performer(stage, t, Combos.Without(t.Acts, own), rounds, speed);
            int inputs = t.Inputs;
            Func<int, string, MacroStatus> status = (round, waits) => new MacroStatus
            {
                Mode = MacroMode.Playing, Name = real, Round = round, Rounds = rounds, Length = t.Length, Inputs = inputs, Waiting = waits != null,
                Text = waits ?? (rounds == 1 ? "Playing." : rounds == 0 ? "Playing round " + round + "." : "Playing round " + round + " of " + rounds + ".")
            };
            p.Tell = (round, ms, waits) => { MacroStatus s = status(round, waits); s.Milliseconds = ms; lock (gate) if (performer == p) now = s; };
            now = status(1, null);
            new Thread(() =>
            {
                p.Run();
                lock (gate)
                    if (performer == p)
                    {
                        performer = null;
                        now = new MacroStatus { Name = real, Rounds = rounds, Round = now.Round, Length = t.Length, Inputs = inputs, Text = p.Why != "" ? "Stopped." : rounds == 1 ? "Finished." : "Finished. " + rounds + " rounds played.", StoppedWhy = p.Why };
                    }
                p.Finish();
            }) { IsBackground = true, Name = "Macro", Priority = ThreadPriority.Highest }.Start();
            return null;
        }
    }

    public void Stop()
    {
        lock (gate)
        {
            if (recorder != null) Save("");
            else if (performer == null && unsaved != null) Keep("");
            if (performer == null) return;
            performer.Stop(); performer = null;
            MacroStatus s = now;
            now = new MacroStatus { Name = s.Name, Rounds = s.Rounds, Round = s.Round, Length = s.Length, Inputs = s.Inputs, Text = "Stopped." };
        }
    }

    // ------------------------------------------------------------ the saved ones
    string InUse(string name) { return performer != null && string.Equals(now.Name, name, StringComparison.OrdinalIgnoreCase) ? "Stop the macro first." : null; }
    public string Rename(string from, string to)
    {
        lock (gate)
        {
            string real, why = InUse(from);
            if (why != null || (why = shelf.Rename(from, to, out real)) != null) return why;
            Renamed(from, real);
            return null;
        }
    }
    public string Delete(string name)
    {
        string why;
        lock (gate) why = InUse(name);
        // Windows may ask the user something here, and a macro that plays must not wait for that.
        why = why ?? shelf.Delete(name);
        if (why == null) lock (gate) Renamed(name, "");
        return why;
    }
    /// <summary>The status goes on to name a macro that exists.</summary>
    void Renamed(string from, string to)
    {
        MacroStatus s = now;
        if (s.Mode != MacroMode.Idle || !string.Equals(s.Name, from, StringComparison.OrdinalIgnoreCase)) return;
        now = new MacroStatus { Name = to, Text = to == "" ? "Deleted." : "Renamed to " + to + ".", StoppedWhy = s.StoppedWhy, Missed = s.Missed, Rounds = s.Rounds, Round = s.Round, Length = s.Length, Inputs = s.Inputs, Milliseconds = s.Milliseconds };
    }

    public void Dispose()
    {
        Stop();
        lock (gate) { if (disposed) return; disposed = true; if (unsaved != null) Keep(""); }
        AppDomain.CurrentDomain.ProcessExit -= leave;
        AppDomain.CurrentDomain.UnhandledException -= Crash;
        stage.Dispose();
    }
}
