using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Cultivation
{
    /// <summary>One kind of pill that works right now, from the box "Running now" of the pill page.</summary>
    public class Running
    {
        /// <summary>How many times the gain, 0 when no pill works.</summary>
        public double Times; public TimeSpan Left; public bool Paused;
    }

    /// <summary>One line of the list on the pill page.</summary>
    public class PillRow
    {
        /// <summary>"Qi" or "Physique".</summary>
        public string Kind; public double Times; public TimeSpan Adds; public int Count;
        /// <summary>The middle of the line, as parts of the picture. A press there shows the pill on the right page.</summary>
        public PointF At;
        /// <summary>Its grade was seen, and it is not Supreme.</summary>
        public bool Lower;
        public bool Same(PillRow o) { return o != null && Kind == o.Kind && Math.Abs(Times - o.Times) < .005 && Adds == o.Adds; }
        /// <summary>The picture at the left of the line, which shows the pill and its grade: `IconSide` lines of as many places, each red, green and blue. Null when the line fades at the edge of the list, and for the right page.</summary>
        public byte[] Icon; public const int IconSide = 19;
        /// <summary>Both have a picture, and both show the same pill of the same grade.</summary>
        public bool Alike(PillRow o) { return o != null && Icon != null && o.Icon != null && Icon.Length == o.Icon.Length && Unlike(o) < 10.5; }
        /// <summary>How much the colors differ. One of the pictures may stand up to one place beside the other: what such a shift explains does not count.</summary>
        internal double Unlike(PillRow o)
        {
            const int n = IconSide, line = 3 * n; double xx = 1e-6, yy = 1e-6, xy = 0, ex = 0, ey = 0, ee = 0; int many = 0;
            for (int y = 1; y < n - 1; y++) for (int i = y * line + 3; i < (y + 1) * line - 3; i++)
            {
                double e = Icon[i] - o.Icon[i], x = (Icon[i + 3] + o.Icon[i + 3] - Icon[i - 3] - o.Icon[i - 3]) / 4.0, z = (Icon[i + line] + o.Icon[i + line] - Icon[i - line] - o.Icon[i - line]) / 4.0;
                xx += x * x; yy += z * z; xy += x * z; ex += e * x; ey += e * z; ee += e * e; many++;
            }
            double all = Math.Max(1e-6, xx * yy - xy * xy), u = Math.Max(-1, Math.Min(1, (ex * yy - ey * xy) / all)), v = Math.Max(-1, Math.Min(1, (ey * xx - ex * xy) / all));
            return Math.Sqrt(Math.Max(0, ee - 2 * u * ex - 2 * v * ey + u * u * xx + 2 * u * v * xy + v * v * yy) / many);
        }
    }

    /// <summary>What the pill page of the game shows (Alchemy, tab Pills).</summary>
    public class PillPage
    {
        /// <summary>Null when that part could not be read for sure.</summary>
        public Running Qi, Physique;
        /// <summary>Only lines that are fully visible and read for sure.</summary>
        public PillRow[] Rows;
        /// <summary>The pill on the right page, or null. `At` is not used there.</summary>
        public PillRow Chosen;
        /// <summary>"Supreme" and so on, as it stands on the right page before "grade", "?" for one that is not known, or null.</summary>
        public string Grade;
        /// <summary>The middle of the button "Take (adds 37:30)" or "Take", or null when it is not there. Never the place of another button, such as "Buy".</summary>
        public PointF? Take;
        public Running Of(string kind) { return kind == "Qi" ? Qi : Physique; }
    }

    /// <summary>Which pill to take next, the way the user does it: the weakest ones first until 3 hours and 20 minutes are together, then one of the best, and then nothing until all of it ran out. The game keeps 4 hours at most, and refuses a pill that is weaker than the running one.</summary>
    public class PillPlan
    {
        public static readonly TimeSpan Full = TimeSpan.FromHours(4), Enough = new TimeSpan(3, 20, 0);
        /// <summary>What the user chose, and if only the boosts are due and not the pills.</summary>
        public PillWishes Wishes = new PillWishes(); public bool Glance;
        /// <summary>How much time is there after that pill. The time of a weaker one that runs is worth less then, by what each gives on top of 1x: 1:05:46 of 7.75x are 54:48 of 9.1x.</summary>
        public static TimeSpan After(Running now, PillRow pill) { return TimeSpan.FromSeconds((now.Times > 1 ? now.Left.TotalSeconds * Worth(now, pill) : 0) + pill.Adds.TotalSeconds); }
        static double Worth(Running now, PillRow pill) { return pill.Times > now.Times && now.Times > 1 ? (now.Times - 1) / (pill.Times - 1) : 1; }
        enum Step { Unknown, Fill, Top, Second, Rest }
        Step step;
        /// <summary>Nothing more to take for now, until it ran out.</summary>
        public bool Resting { get { return step == Step.Rest; } }

        /// <summary>`have`: all pills of this kind that may be taken. Gives the one to take now. If null, `wait` says when to look again, or it is null too when there are no pills.</summary>
        public PillRow Next(Running now, IList<PillRow> have, out TimeSpan? wait)
        {
            wait = null; TimeSpan left = now.Times > 0 ? now.Left : TimeSpan.Zero; List<PillRow> all = have.Where(p => p.Count > 0 && p.Times > 0 && p.Adds > TimeSpan.Zero && !Keeps(p)).OrderBy(p => p.Times).ThenBy(p => p.Adds).ToList();
            // Of the lower grades only those count that are weaker than the best Supreme one, which goes on top of them.
            double top = all.Where(p => !p.Lower).Select(p => p.Times).DefaultIfEmpty(0).Max(); all.RemoveAll(p => p.Lower && (!Wishes.Lower || p.Times >= top));
            if (left <= TimeSpan.Zero) { step = Step.Fill; saves = took = false; tops = 0; } before = saves;
            // Nothing goes on top of a pill of 10x then.
            if (Wishes.Sleep && left > TimeSpan.Zero && now.Times > Ten) step = Step.Rest;
            if (step == Step.Rest) { wait = left; return null; }
            if (all.Count == 0) { if (left > TimeSpan.Zero) wait = left; return null; }
            double low = all[0].Times, high = all[all.Count - 1].Times;
            // The app was started in the middle: with the best one running already, that round is done. When all are the same, nobody can tell.
            if (step == Step.Unknown) { if (now.Times >= high && high > low) { step = Step.Rest; wait = left; return null; } step = Step.Fill; }
            // The game takes no weaker pill while a stronger one runs, also when that is paused. Only weaker ones: they have to wait until it is over.
            bool weak = all[0].Times < high; if (weak) saves = true;
            if (left > TimeSpan.Zero) all = all.Where(p => p.Times > now.Times - .005).ToList();
            if (all.Count == 0) { step = Step.Rest; wait = left; return null; }
            if (step == Step.Second)
            {
                PillRow more = all.LastOrDefault(p => p.Times == high && After(now, p) <= Full); if (more == null) { step = Step.Rest; wait = left; return null; }
                step = Step.Top; return more;
            }
            if (step == Step.Fill && Wishes.Lower && saves)
            {
                // The weak ones leave room for one strong one, so that it goes on top at once and nobody has to wait for it.
                PillRow strong = all.First(p => p.Times == high), next = all.FirstOrDefault(p => p.Times < high && After(now, p) <= Full && After(new Running { Times = p.Times, Left = After(now, p) }, strong) <= Full); if (next != null) return next;
                // For so little time a strong one is a pity, when the weak ones can be used again after it.
                if (weak && !took && left > TimeSpan.Zero && left < TimeSpan.FromHours(1) && all.All(p => p.Times == high)) { step = Step.Rest; wait = left; return null; }
                step = Step.Top;
            }
            if (step == Step.Fill)
            {
                PillRow next = left >= Enough ? null : all.FirstOrDefault(p => After(now, p) <= Full);
                // Only the best one fits: then that is the one on top.
                if (next != null) { if (next.Times == high && all[0].Times < high) step = Step.Top; return next; }
                step = Step.Top;
            }
            // The best one waits until it fits, so that no minute of it is lost.
            List<PillRow> best = all.Where(p => p.Times == high).ToList(); PillRow fits = best.LastOrDefault(p => After(now, p) <= Full);
            if (fits != null) return fits;
            double worth = left > TimeSpan.Zero ? Worth(now, best[0]) : 1; wait = worth == 1 ? left + best[0].Adds - Full : left - TimeSpan.FromSeconds((Full - best[0].Adds).TotalSeconds / worth - 1); return null;
        }
        /// <summary>That pill is being taken. The best one ends the round at once: should nobody see what became of the press, it is better to take too few than too many.</summary>
        public void Pressed() { if (step == Step.Top) { step = Step.Rest; topped = true; } }
        /// <summary>The game did not take it.</summary>
        public void Missed() { if (topped) step = Step.Top; topped = false; }
        /// <summary>Nobody knows what the one from the last `Next` is, so it does not count.</summary>
        public void Unknown() { saves = before; }
        /// <summary>The game took it.</summary>
        public void Took() { took = true; if (topped && Wishes.Lower && saves && ++tops < 2) step = Step.Second; topped = false; }
        /// <summary>`saves`: this round began with weak pills, so it gets no more than two strong ones. `tops`: how many it got. `took`: this app took one in this round.</summary>
        bool topped, saves, before, took; int tops;
        const double Ten = 9.995;
        /// <summary>Sleep Mode never takes a pill of 10x.</summary>
        public bool Keeps(PillRow p) { return Wishes.Sleep && p.Times > Ten; }
    }

    /// <summary>What the user chose for Auto Pills.</summary>
    public class PillWishes
    {
        /// <summary>`Sleep`: never the pills of 10x. `Lower`: also pills below Supreme for the time, and only one or two strong ones on top. `Boosts`: only while the boosts below run, otherwise the pill is paused. `Fortune`: the Fortune Pill runs while no refined pill does.</summary>
        public bool Sleep, Lower, Boosts, Fortune;
        /// <summary>Which boosts count for `Boosts`: Server 2x, Heaven's Blessing, Mandate of Heaven and Sect Territory.</summary>
        public bool Server = true, Blessing = true, Mandate = true, Territory = true;
        public bool Same(PillWishes o) { return Sleep == o.Sleep && Lower == o.Lower && Boosts == o.Boosts && Fortune == o.Fortune && Server == o.Server && Blessing == o.Blessing && Mandate == o.Mandate && Territory == o.Territory; }
    }

    /// <summary>What came out of one visit to the pill page.</summary>
    public class PillVisit
    {
        /// <summary>What works after it, or null when the page could not be read.</summary>
        public Running Now;
        /// <summary>The multipliers of what was taken, in this order.</summary>
        public List<double> Taken = new List<double>();
        public int Took { get { return Taken.Count; } }
        /// <summary>The pouch has no more of them.</summary>
        public bool Empty;
        /// <summary>The round is full, so nothing is taken until it runs out.</summary>
        public bool Rests;
        /// <summary>When to look again, or null when there are no pills.</summary>
        public TimeSpan? Wait;
        /// <summary>What works of the other kind, or null when it was not seen.</summary>
        public Running Other;
        /// <summary>The pill of the other kind that was paused in this visit, or null.</summary>
        public Running Rested;
        /// <summary>The button was pressed and nothing happened. Then it is not pressed again.</summary>
        public bool Refused;
        /// <summary>The names of the boosts that are not there, so nothing is taken. `Held`: the running pill was paused for that. `Back`: they were missing before and are there again.</summary>
        public List<string> Missing = new List<string>(); public bool Held, Back;
        /// <summary>The list of the boosts could not be read, so nothing was changed.</summary>
        public bool Unread;
        /// <summary>The whole list of the boosts, when it was read in this visit, or null.</summary>
        public Boost[] All;
        /// <summary>Only the boosts were looked at, and all is as it should be.</summary>
        public bool Glanced;
        /// <summary>When the boosts have to be looked at again.</summary>
        public TimeSpan Look;
        /// <summary>The Fortune Pill was started (true) or paused (false) in this visit.</summary>
        public bool? Fortune;
        /// <summary>Only pills of 10x are left, and Sleep Mode keeps those.</summary>
        public bool Kept;
    }

    /// <summary>Takes pills in the game with this window. Null when the user came back.</summary>
    public delegate PillVisit Taker(IntPtr game, Func<System.Drawing.Bitmap> look, Reader reader, Func<bool> wanted, string kind, PillPlan plan);

    /// <summary>When to visit the pill page, for each kind on its own.</summary>
    public class PillKeeper
    {
        class Side { public PillPlan Plan = new PillPlan(); public DateTime Due, Ends, Not, Look; public string[] Missing; public string Words = "", Said = ""; public int Broken; public bool Over; }
        static readonly TimeSpan Away = TimeSpan.FromSeconds(10);
        readonly Dictionary<string, Side> sides = new Dictionary<string, Side>(); bool on; DateTime played;
        /// <summary>Who only looks at the other training for a moment does not get a visit for it.</summary>
        static readonly TimeSpan Settled = TimeSpan.FromSeconds(20);
        /// <summary>`tidy`: the pills run and rest as this kind needs it. `seen`: what is trained, since `since`.</summary>
        string tidy, seen; DateTime since;
        Side Of(string kind) { Side s; if (!sides.TryGetValue(kind, out s)) sides[kind] = s = new Side(); return s; }
        public bool On { get { lock (this) return on; } }
        /// <summary>The round of this kind, for a visit now.</summary>
        public PillPlan Plan(string kind, DateTime now) { lock (this) { Side s = Of(kind); s.Plan.Wishes = wishes; s.Plan.Glance = wishes.Boosts && s.Missing == null && now < s.Due && tidy == kind; return s.Plan; } }
        /// <summary>Switching it on begins anew, also after the game refused a pill.</summary>
        public void Set(bool on) { lock (this) { if (on && !this.on) { sides.Clear(); tidy = seen = null; } this.on = on; } }
        PillWishes wishes = new PillWishes();
        public PillWishes Wishes { get { lock (this) return wishes; } }
        /// <summary>Another choice counts at once, so the next visit is due.</summary>
        public void Wish(PillWishes w) { lock (this) { if (!w.Same(wishes)) foreach (Side s in sides.Values) { s.Missing = null; s.Broken = 0; s.Due = s.Look = s.Not = DateTime.MinValue; } wishes = w; } }
        public void Played(DateTime now) { lock (this) played = now; }
        /// <summary>`kind`: what is trained now, or null. It takes some seconds in front, so it always waits for a moment when nobody uses the mouse or the keyboard.</summary>
        public bool Due(DateTime now, string kind, bool quiet) 
        {
            lock (this)
            {
                if (!on || kind == null) return false; if (kind != seen) { seen = kind; since = now; }
                Side s = Of(kind); return quiet && (now - played).Duration() >= Away && !s.Over && (s.Missing == null && now >= s.Due || wishes.Boosts && now >= s.Look || tidy != null && tidy != kind && now >= s.Not && now - since >= Settled);
            }
        }
        /// <summary>The user came back in the middle. Three quick tries, then it rests: each one brings the game to the front.</summary>
        public void Later(DateTime now, string kind) { lock (this) { Side s = Of(kind); s.Broken++; DateTime next = now.AddMinutes(s.Broken % 3 == 0 ? 10 : 1); if (now >= s.Due || !wishes.Boosts) s.Due = next; s.Not = s.Look = next; } }
        public void Done(DateTime now, string kind, PillVisit v)
        {
            lock (this)
            {
                Side s = Of(kind);
                if (v.Refused) { s.Over = true; s.Words = "CANNOT TAKE"; return; }
                if (v.Unread)
                {
                    s.Broken++; s.Not = s.Look = now.AddMinutes(10); if (now < s.Due) return;
                    s.Due = s.Look; s.Words = "CANNOT READ"; s.Ends = DateTime.MinValue; return;
                }
                if (v.Glanced) { s.Broken = 0; s.Look = now + v.Look; return; }
                if (v.Missing.Count > 0)
                {
                    s.Broken = 0; tidy = kind; s.Missing = v.Missing.ToArray(); s.Look = now + Again; s.Ends = DateTime.MinValue; string one = v.Missing[0];
                    s.Words = v.Missing.Count > 1 ? v.Missing.Count + " BOOSTS MISSING" : one.StartsWith("Server") ? "NO SERVER 2X" : one.StartsWith("Mandate") ? "NO MANDATE" : one.StartsWith("Sect") ? "NO TERRITORY" : "NO BLESSING"; return;
                }
                if (v.Now == null) { s.Look = now.AddMinutes(10); s.Broken++; s.Words = "CANNOT TAKE"; s.Ends = DateTime.MinValue; s.Not = s.Due = now.AddMinutes(s.Broken < 3 ? 10 : 60); return; }
                v.Back = s.Missing != null; s.Missing = null; s.Look = now + v.Look; s.Broken = 0; tidy = kind; s.Ends = v.Now.Paused || v.Now.Times <= 0 ? DateTime.MinValue : now + v.Now.Left; s.Words = v.Now.Paused ? "PAUSED" : v.Wait == null ? "NO PILLS" : "";
                // Some seconds more, so that it really ran out. While it is paused nobody knows when.
                s.Due = v.Now.Paused ? now.AddMinutes(30) : v.Wait == null ? now.AddHours(1) : now + v.Wait.Value + TimeSpan.FromSeconds(20);
                // The Fortune Pill begins when the last one ends.
                if (wishes.Fortune && !v.Now.Paused && v.Now.Times > 0 && s.Due > s.Ends) s.Due = s.Ends + TimeSpan.FromSeconds(20);
            }
        }
        /// <summary>If the user was told already what is the same as at the last visit: that there are no pills, or which boosts are missing.</summary>
        public bool Known(string kind, PillVisit v)
        {
            lock (this)
            {
                Side s = Of(kind); if (v.Glanced || v.Unread || v.Now == null) return true;
                string now = v.Missing.Count > 0 ? string.Join(", ", v.Missing) : v.Wait == null && v.Taken.Count == 0 ? "none" : "", before = s.Said; s.Said = now; return now != "" && now == before;
            }
        }
        /// <summary>How often it looks for a boost that is missing.</summary>
        public static readonly TimeSpan Again = TimeSpan.FromMinutes(5);
        public string Words(DateTime now, string kind)
        {
            lock (this)
            {
                if (!on || kind == null) return ""; Side s = Of(kind); if (s.Words != "") return s.Words; if (now >= s.Due || tidy != null && tidy != kind) return "WAITING"; if (s.Ends <= now) return "";
                TimeSpan t = s.Ends - now; return (int)t.TotalHours + ":" + t.Minutes.ToString("00") + " LEFT";
            }
        }
    }
}
