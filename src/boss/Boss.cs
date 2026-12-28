using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Bosses
{
    // In here, so that the Act of the macros comes before the one of the themes.
    using Alchemy;
    using Macros;

    /// <summary>The boss part: starts and stops the fighter, and tells the window about it. It looks only while it is on.</summary>
    public class Boss : IBoss
    {
        [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code, uint what);
        readonly IStage stage; readonly Func<Box, Pic, bool> grab; readonly Func<ISight> eyes; readonly Func<Keys, int> scan; readonly Action done;
        readonly object gate = new object(); readonly EventHandler leave;
        /// <summary>Reads the pity of this boss in the Bestiary of the game, as long as the second part says yes. Null: it did not work.</summary>
        internal Func<string, Func<bool>, Pity[]> Book;
        static Pity[] Read(string process, string name, Func<bool> wanted)
        {
            IntPtr game = Cultivation.GameWindow.Find(process); if (game == IntPtr.Zero) return null; Cultivation.Reader reader = new Cultivation.Reader();
            using (Cultivation.GameWindow window = new Cultivation.GameWindow(process))
            {
                Func<System.Drawing.Bitmap> look = () => { Cultivation.View none; for (int n = 0; n < 10; n++) { System.Drawing.Bitmap b = window.Take(out none); if (b != null) return b; Thread.Sleep(150); } return null; };
                Cultivation.PityVisit v = Cultivation.Trip.Bestiary(game, look, reader, wanted, name); if (v != null && v.Unclear > 0 && wanted()) { Cultivation.PityVisit w = Cultivation.Trip.Bestiary(game, look, reader, wanted, name); if (w != null && w.Rows.Length > v.Rows.Length) v = w; } return v == null || !v.Opened || v.Boss == "" ? null : v.Rows;
            }
        }
        /// <summary>Makes what reads the gate, or null.</summary>
        internal Func<Func<Pic, Gate>> NewGates;
        Fighter fighter; int kills, checks, reports; bool disposed;
        volatile BossStatus now = new BossStatus { Text = "Go to the gate of a boss, then press Start." }; volatile BossWishes wishes = new BossWishes(); volatile Func<bool> visited = No;
        static bool No() { return false; }

        /// <summary>process: the name of the game's program, without ".exe".</summary>
        public Boss(string process) : this(new Desktop(process), null, () => new Sight(), k => (int)MapVirtualKey((uint)(k & Keys.KeyCode), 0)) { NewGates = () => new GateReader().Look; Book = (name, wanted) => Read(process, name, wanted); }
        /// <summary>grab null: the real screen.</summary>
        internal Boss(IStage stage, Func<Box, Pic, bool> grab, Func<ISight> eyes, Func<Keys, int> scan)
        {
            if (grab == null) { Desk desk = new Desk(); grab = (g, to) => desk.Grab(g, 0, 0, g.W, g.H, to); done = desk.Dispose; }
            this.stage = new Unvisited(stage, () => visited()); this.grab = grab; this.eyes = eyes; this.scan = scan;
            leave = (s, e) => Stop(""); AppDomain.CurrentDomain.ProcessExit += leave; AppDomain.CurrentDomain.UnhandledException += Crash;
        }
        void Crash(object sender, UnhandledExceptionEventArgs e) { Stop(""); }

        public BossStatus Now { get { return now; } }
        public BossWishes Wishes { get { return wishes; } set { wishes = value ?? new BossWishes(); } }
        public Action<LogKind, string> Log { get; set; }
        public Func<bool> Visited { get { return visited; } set { visited = value ?? No; } }
        public void ClearCounts()
        {
            lock (gate) { kills = checks = 0; if (fighter != null) { fighter.Kills = fighter.Checks = 0; fighter.carded = 0; } BossStatus s = Copy(now); s.Kills = s.Checks = 0; now = s; }
        }

        public bool On
        {
            get { return fighter != null; }
            set { if (value) Start(); else Stop(""); }
        }
        void Start()
        {
            lock (gate)
            {
                if (disposed || fighter != null) return;
                Fighter f = fighter = new Fighter(stage, grab, eyes(), scan) { Kills = kills, Checks = checks, Reports = reports, carded = kills };
                f.Wishes = () => wishes; if (NewGates != null) f.Gates = NewGates(); if (Book != null) f.Bestiary = n => Book(n, () => fighter == f); f.Log = (k, t) => { Action<LogKind, string> to = Log; if (to != null) to(k, t); };
                now = new BossStatus { On = true, GameInFront = true, Stage = BossStage.Look, Text = "Looking at the game.", Kills = kills, Checks = checks, Reports = reports };
                new Thread(() => Run(f)) { IsBackground = true, Name = "Boss", Priority = ThreadPriority.AboveNormal }.Start();
            }
        }
        void Run(Fighter f)
        {
            int errors = 0;
            while (fighter == f)
            {
                double t = stage.Clock();
                try { f.Next(); errors = 0; }
                catch (Exception e) { if (++errors > 20) { f.Why = "Something went wrong: " + e.Message; } Thread.Sleep(50); }
                lock (gate) if (fighter == f) { now = f.Now; kills = f.Kills; checks = f.Checks; }
                if (f.Why != "") { if (fighter == f) Stop(f.Why); break; }
                stage.Rest(Math.Max(.002, t + f.Pace - stage.Clock()), false);
            }
            // What Windows did not take is let go again, until it is.
            for (int n = 0; n < 100 && !f.Clean; n++) Thread.Sleep(50);
        }
        void Stop(string why)
        {
            lock (gate)
            {
                Fighter f = fighter; if (f == null) return; fighter = null; f.Close(); kills = f.Kills; checks = f.Checks; reports = f.Reports; bool late = wishes.Cards && f.Kills > f.carded; if (late) reports++;
                BossStatus s = Copy(f.Now); s.Kills = kills; s.Reports = reports; s.Finished = f.Finished; if (late) s.PityRead = false; s.On = false; s.Stage = BossStage.Off; s.Key = '\0'; s.Mash = s.Locked = false; s.Far = 0; s.Health = -1; s.Text = why == "" ? "Stopped." : why; s.StoppedWhy = why; now = s;
            }
        }
        static BossStatus Copy(BossStatus s)
        {
            return new BossStatus { On = s.On, GameInFront = s.GameInFront, Locked = s.Locked, Stage = s.Stage, Text = s.Text, StoppedWhy = s.StoppedWhy, Name = s.Name, Grade = s.Grade, Health = s.Health, Key = s.Key, Mash = s.Mash, Far = s.Far, Kills = s.Kills, Checks = s.Checks, Tickets = s.Tickets, Fight = s.Fight, Last = s.Last, Reports = s.Reports, Pity = s.Pity, PityRead = s.PityRead, Finished = s.Finished, Runs = s.Runs };
        }
        public void Dispose()
        {
            Stop(""); lock (gate) { if (disposed) return; disposed = true; }
            AppDomain.CurrentDomain.ProcessExit -= leave; AppDomain.CurrentDomain.UnhandledException -= Crash; stage.Dispose(); if (done != null) done();
        }
    }
}
