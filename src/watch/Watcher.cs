using System;
using System.Drawing;
using System.IO;

namespace Cultivation
{
    /// <summary>The watch as the window uses it. Each session has its own Runner, and what an old one still says is ignored.</summary>
    public class Watcher : IWatcher
    {
        readonly object gate = new object();
        readonly string process;
        readonly Func<string, string, Shot, string> post;
        readonly Func<IntPtr, Func<bool>, bool> click;
        readonly Func<IntPtr, PointF, Func<bool>, bool> press;
        Runner runner;
        /// <summary>One for all sessions, because a click can still go on for a moment after Stop.</summary>
        readonly Visit visit = new Visit();
        readonly Func<IntPtr, Func<Bitmap>, Reader, Func<bool>, Trip> trip;
        readonly Taker take; readonly Gardener garden; readonly Claimer claimer; readonly Func<IntPtr, Func<Bitmap>, Reader, Func<bool>, bool> clear;
        volatile State now;
        volatile Func<bool> alchemy, brewing;
        string link = "", ping = "";
        bool awake, gone;
        int minutes = AntiAfk.Usual;

        /// <summary>`process`: the game. Only the tests give the others. `post`: link, message and picture, and gives what went wrong or null.
        /// `click`: the window of the game, and if the click is still wanted, and gives if it clicked. `press`: the same for one place in the game. `trip`: reads the boosts and the profile. `take`: takes pills. `garden`: reads the garden. `claimer`: claims the rewards. `clear`: closes what is left open.</summary>
        public Watcher(string process, Func<string, string, Shot, string> post = null, Func<IntPtr, Func<bool>, bool> click = null, Func<IntPtr, PointF, Func<bool>, bool> press = null, Func<IntPtr, Func<Bitmap>, Reader, Func<bool>, Trip> trip = null, Taker take = null, Gardener garden = null, Claimer claimer = null, Func<IntPtr, Func<Bitmap>, Reader, Func<bool>, bool> clear = null)
        { this.clear = clear ?? Trip.Clear; this.claimer = claimer ?? Trip.Rewards; this.garden = garden ?? Trip.Garden; this.take = take ?? Trip.Pills; this.trip = trip ?? Trip.Take; this.process = process; this.post = post ?? Sender.Post; this.click = click ?? Mouse.Click; this.press = press ?? Mouse.Press; Seconds = 60; }

        public bool On
        {
            get { lock (gate) return runner != null; }
            set
            {
                lock (gate)
                {
                    if (value == (runner != null) || value && gone) return;
                    now = null;
                    if (!value) { runner.Stop(); runner = null; return; }
                    Runner mine = null;
                    mine = new Runner(process, Seconds, s => { lock (gate) if (runner == mine) now = s; }, post, click, press, visit, trip) { Alchemy = () => Ask(alchemy), Brewing = () => Ask(brewing), Pills = pills, Take = take, Garden = herbs, Look = garden, Signs = signs, Gifts = gifts, Claims = claimer, Clear = clear, Told = Kept, Sums = totals, Study = study, Daily = daily }; mine.Pause.Minutes = pause;
                    mine.Reach(link, ping);
                    mine.Afk.Set(DateTime.Now, awake, minutes); mine.Clock.Set(DateTime.Now, reports, every); mine.Goal = cards;
                    runner = mine;
                    mine.Start();
                }
            }
        }
        static bool Ask(Func<bool> what) { return what != null && what(); }

        public State Now { get { return now; } }
        public int Seconds { get; set; }
        public string Link { get { lock (gate) return link; } set { lock (gate) { link = value ?? ""; if (runner != null) runner.Reach(link, ping); } } }
        public string Ping { get { lock (gate) return ping; } set { lock (gate) { ping = value ?? ""; if (runner != null) runner.Reach(link, ping); } } }
        public Func<bool> Alchemy { get { return alchemy; } set { alchemy = value; } }
        public Func<bool> Brewing { get { return brewing; } set { brewing = value; } }

        public void KeepAwake(bool on, int minutes)
        {
            lock (gate) { awake = on; this.minutes = minutes; if (runner != null) runner.Afk.Set(DateTime.Now, on, minutes); }
        }
        public DateTime? NextClick { get { lock (gate) return runner == null ? null : runner.Afk.Next; } }

        bool reports; int every = Cultivation.Report.Usual;
        public void Report(bool on, int minutes) { lock (gate) { reports = on; every = minutes; if (runner != null) runner.Clock.Set(DateTime.Now, on, minutes); } }
        /// <summary>One for all sessions, because a round of pills lasts for hours.</summary>
        readonly PillKeeper pills = new PillKeeper();
        public void Pills(bool on) { pills.Set(on); }
        public void Wish(PillWishes w) { pills.Wish(w); }
        public string PillWords { get { State s = now; return s == null ? "" : pills.Words(DateTime.Now, s.Kind); } }
        /// <summary>One for all sessions too: herbs grow for hours.</summary>
        readonly Herbs herbs = new Herbs();
        public void Herbs(bool on) { herbs.Set(on); }
        public string HerbWords { get { return herbs.Words(DateTime.Now); } }
        int pause = Cultivation.Pause.Usual;
        public int PauseFor { get { lock (gate) return pause; } set { lock (gate) { pause = value; if (runner != null) runner.Pause.Minutes = value; } } }
        public bool Paused { get { return PausedUntil != null; } set { lock (gate) if (runner != null) { if (value) runner.Pause.Start(DateTime.Now); else runner.Pause.End(); } } }
        public DateTime? PausedUntil { get { lock (gate) return runner == null ? null : runner.Pause.Until(DateTime.Now); } }
        /// <summary>One for all sessions, because the boosts go on.</summary>
        readonly Signs signs = new Signs();
        string Kind { get { State s = now; return s == null ? null : s.Kind; } }
        public bool?[] Boosts { get { return signs.On(DateTime.Now, Kind); } }
        public TimeSpan? Pill { get { return signs.Pill(DateTime.Now, Kind); } }
        /// <summary>One for all sessions: what is claimed stays claimed.</summary>
        readonly Rewards gifts = new Rewards();
        public void Claim(bool on) { gifts.Set(on); }
        public string ClaimWords { get { return gifts.Words(DateTime.Now); } }
        Totals totals = new Totals(null); readonly Study study = new Study(); bool daily; string memory;
        public Day[] Days { get { return totals.Last(DateTime.Now, 7); } }
        public void Daily(bool on) { lock (gate) { daily = on; study.Set(on); if (runner != null) runner.Daily = on; } }
        public void Brewed(int brews) { totals.Brewed(DateTime.Now, brews); }
        public void Keep(string folder)
        {
            if (folder == null) return; totals = new Totals(Path.Combine(folder, "totals.txt")); memory = Path.Combine(folder, "rewards.txt");
            try { if (File.Exists(memory)) gifts.Memory = File.ReadAllText(memory).Trim(); } catch (Exception) { /* Then it looks once more. */ }
        }
        void Kept() { if (memory != null) try { File.WriteAllText(memory, gifts.Memory); } catch (Exception) { /* Then it looks once more after the next start. */ } }
        string cards = "";
        public string Cards { get { lock (gate) return cards; } set { lock (gate) { cards = value ?? ""; if (runner != null) runner.Goal = cards; } } }
        public DateTime? NextReport { get { lock (gate) return runner == null || cards == "" ? null : runner.Clock.Next; } }

        public bool Visiting { get { return visit.On(DateTime.Now, Mouse.InFront); } }

        public string Test()
        {
            string to, who;
            lock (gate) { to = link; who = ping; }
            if (to == "") return "Paste your webhook link first.";
            return post(to, Webhook.Body("🔔 The Test Works", "Alerts from Dao Protector will come to this channel.", 0x4FD8FF, who), Shot.Now(process)) ?? "";
        }

        public void Dispose() { lock (gate) { On = false; gone = true; } totals.Save(); }
    }
}
