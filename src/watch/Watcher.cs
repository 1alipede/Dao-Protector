using System;

namespace Cultivation
{
    /// <summary>The watch as the window uses it. Each session has its own Runner, and what an old one still says is ignored.</summary>
    public class Watcher : IWatcher
    {
        readonly object gate = new object();
        readonly string process;
        readonly Func<string, string, Shot, string> post;
        readonly Func<IntPtr, Func<bool>, bool> click;
        Runner runner;
        /// <summary>One for all sessions, because a click can still go on for a moment after Stop.</summary>
        readonly Visit visit = new Visit();
        volatile State now;
        volatile Func<bool> alchemy, brewing;
        volatile bool drops = true;
        string link = "", ping = "";
        bool awake, gone;
        int minutes = AntiAfk.Usual;

        /// <summary>`process`: the game. Only the tests give the other two. `post`: link, message and picture, and gives what went wrong or null.
        /// `click`: the window of the game, and if the click is still wanted, and gives if it clicked.</summary>
        public Watcher(string process, Func<string, string, Shot, string> post = null, Func<IntPtr, Func<bool>, bool> click = null)
        { this.process = process; this.post = post ?? Sender.Post; this.click = click ?? Mouse.Click; Seconds = 60; }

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
                    mine = new Runner(process, Seconds, s => { lock (gate) if (runner == mine) now = s; }, post, click, visit) { Alchemy = () => Ask(alchemy), Brewing = () => Ask(brewing), Drops = () => drops };
                    mine.Reach(link, ping);
                    mine.Afk.Set(DateTime.Now, awake, minutes);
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
        public bool Drops { get { return drops; } set { drops = value; } }
        public Func<bool> Alchemy { get { return alchemy; } set { alchemy = value; } }
        public Func<bool> Brewing { get { return brewing; } set { brewing = value; } }

        public void KeepAwake(bool on, int minutes)
        {
            lock (gate) { awake = on; this.minutes = minutes; if (runner != null) runner.Afk.Set(DateTime.Now, on, minutes); }
        }
        public DateTime? NextClick { get { lock (gate) return runner == null ? null : runner.Afk.Next; } }

        public bool Visiting { get { return visit.On(DateTime.Now, Mouse.InFront); } }

        public string Test()
        {
            string to, who;
            lock (gate) { to = link; who = ping; }
            if (to == "") return "Paste your webhook link first.";
            return post(to, Webhook.Body("🔔 Test", "Alerts from Dao Protector come here.", 0x4FD8FF, who), Shot.Now(process)) ?? "";
        }

        public void Dispose() { lock (gate) { On = false; gone = true; } }
    }
}
