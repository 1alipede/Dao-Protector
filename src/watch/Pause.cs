using System;
using System.Collections.Generic;
using System.Linq;

namespace Cultivation
{
    /// <summary>While the user plays: no alert, nothing is pressed and no visit. It begins with the button, or by itself when the user walks. After that the training goes on.</summary>
    public class Pause
    {
        public const int Least = 1, Most = 15, Usual = 5;
        /// <summary>One short press is no walk. Two looks that lie further apart than `Near` are not one long press.</summary>
        static readonly TimeSpan Long = TimeSpan.FromSeconds(.5), Near = TimeSpan.FromSeconds(1.2);
        DateTime until, down, last; bool pressed; int minutes = Usual;
        /// <summary>It began by itself.</summary>
        public bool Walked { get; private set; }
        /// <summary>How long it is.</summary>
        public int Minutes { get { lock (this) return minutes; } set { lock (this) minutes = Math.Max(Least, Math.Min(Most, value)); } }
        // It can never be longer than the longest one, also when somebody sets the clock back.
        bool Now(DateTime now) { return now < until && until - now <= TimeSpan.FromMinutes(Most); }
        public bool On(DateTime now) { lock (this) return Now(now); }
        public DateTime? Until(DateTime now) { lock (this) return Now(now) ? until : (DateTime?)null; }
        public void Start(DateTime now) { lock (this) { until = now.AddMinutes(minutes); Walked = false; } }
        public void End() { lock (this) { until = DateTime.MinValue; pressed = Walked = false; } }
        /// <summary>Asked some times a second. `keys`: W, A, S or D is down in the game. The pause counts from the last step.</summary>
        public void Walk(DateTime now, bool keys)
        {
            lock (this)
            {
                if (!keys) { pressed = false; return; }
                if (!pressed || (now - last).Duration() > Near) { pressed = true; down = now; }
                last = now; if (now - down < Long) return;
                DateTime end = now.AddMinutes(minutes); if (!Now(now)) Walked = true; if (!Now(now) || end > until) until = end;
            }
        }
    }

    /// <summary>A visit can end in the middle, when the user comes back or when something cannot be read. Then a window of the game may still be open and hide the gains. So when no gain comes after a visit, this tells when to look for that.</summary>
    public class Leftover
    {
        static readonly TimeSpan Gap = TimeSpan.FromSeconds(12), Away = TimeSpan.FromSeconds(15); const int Most = 3;
        bool on; int tries; DateTime from, next, played;
        public void Visited(DateTime now) { on = true; tries = 0; from = now; next = DateTime.MinValue; }
        public void Gained() { on = false; }
        /// <summary>Who plays may have opened something.</summary>
        public void Played(DateTime now) { played = now; }
        public bool Due(DateTime now, bool quiet) { return on && quiet && tries < Most && now >= next && now - from >= Gap && (now - played).Duration() >= Away; }
        /// <summary>`done`: nothing is open any more.</summary>
        public void Tried(DateTime now, bool done) { tries++; next = now.AddMinutes(1); if (done) on = false; }
    }

    /// <summary>The boosts for the page Watch: what the last list "Active Effects" said, and what has run out since then.</summary>
    public class Signs
    {
        /// <summary>Older news is no news. The status card can come as rarely as every three hours.</summary>
        static readonly TimeSpan Old = TimeSpan.FromMinutes(Report.Most + 10);
        static readonly PillWishes[] each = { One(0), One(1), One(2), One(3) };
        static PillWishes One(int n) { return new PillWishes { Server = n == 0, Blessing = n == 1, Mandate = n == 2, Territory = n == 3 }; }
        Boost[] all; DateTime at; readonly Dictionary<string, DateTime> ends = new Dictionary<string, DateTime>();

        /// <summary>A whole list was read.</summary>
        public void Read(DateTime now, Boost[] list)
        {
            lock (this) { all = list.Where(b => b != null).ToArray(); at = now; }
            foreach (string kind in new[] { "Qi", "Physique" }) Took(now, kind, Boosts.Pill(list.Where(b => b != null).ToArray(), kind == "Qi" ? "Refined Qi Pill" : "Refined Body Pill"));
        }
        /// <summary>What works of this kind now, or null for none.</summary>
        public void Took(DateTime now, string kind, Running pill) { lock (this) ends[kind] = pill == null || pill.Paused || pill.Times <= 0 ? DateTime.MinValue : now + pill.Left; }
        /// <summary>Server 2x, Blessing, Mandate and Territory for what is trained. Null: nobody knows.</summary>
        public bool?[] On(DateTime now, string kind)
        {
            lock (this)
            {
                if (all == null || kind == null || (now - at).Duration() > Old) return new bool?[4];
                Boost[] left = all.Where(b => b.Left == null || at + b.Left.Value > now).ToArray(); return each.Select(w => (bool?)(Boosts.Missing(left, kind, w).Count == 0)).ToArray();
            }
        }
        /// <summary>How long the pill of this kind still works, or null.</summary>
        public TimeSpan? Pill(DateTime now, string kind) { DateTime end; lock (this) return kind != null && ends.TryGetValue(kind, out end) && end > now ? end - now : (TimeSpan?)null; }
    }
}
