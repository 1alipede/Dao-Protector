using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace Cultivation
{
    /// <summary>What happened on one day.</summary>
    public class Day
    {
        /// <summary>The day alone, without a time.</summary>
        public DateTime Date;
        /// <summary>How long it trained, and how long the watch looked at all.</summary>
        public double QiSeconds, PhysiqueSeconds, WatchSeconds;
        public int Stops, Restarts, Pills, Brews, Rewards;
        /// <summary>The totals of the profile, first and last seen that day. `Gained`: what came on top between the looks, or null before the second one. After a rebirth a total is smaller, so this is not always last less first.</summary>
        public double? QiFirst, QiLast, QiGained, PhysiqueFirst, PhysiqueLast, PhysiqueGained;
        /// <summary>Its card was sent, or it is too old for one.</summary>
        public bool Sent;

        /// <summary>Something to tell about. Some seconds after midnight are nothing.</summary>
        public bool Any { get { return Math.Max(WatchSeconds, QiSeconds + PhysiqueSeconds) >= 60 || Stops + Restarts + Pills + Brews + Rewards > 0 || QiGained > 0 || PhysiqueGained > 0; } }
        public Day Copy() { return (Day)MemberwiseClone(); }

        const string Dates = "yyyy-MM-dd";
        /// <summary>One line of the file: "2026-12-27 qi=3780 physique=18720 watch=25200 stops=3 restarts=3 pills=7 brews=2 rewards=1 qifirst=2.2E+28 ... sent".</summary>
        public string Line()
        {
            StringBuilder s = new StringBuilder(Date.ToString(Dates, CultureInfo.InvariantCulture));
            foreach (var n in new[] { new { Name = "qi", Of = QiSeconds }, new { Name = "physique", Of = PhysiqueSeconds }, new { Name = "watch", Of = WatchSeconds } }) s.Append(" " + n.Name + "=" + Math.Round(n.Of, 1).ToString("0.#", CultureInfo.InvariantCulture));
            foreach (var n in new[] { new { Name = "stops", Of = Stops }, new { Name = "restarts", Of = Restarts }, new { Name = "pills", Of = Pills }, new { Name = "brews", Of = Brews }, new { Name = "rewards", Of = Rewards } }) s.Append(" " + n.Name + "=" + n.Of.ToString(CultureInfo.InvariantCulture));
            foreach (var n in new[] { new { Name = "qifirst", Of = QiFirst }, new { Name = "qilast", Of = QiLast }, new { Name = "qigained", Of = QiGained }, new { Name = "physiquefirst", Of = PhysiqueFirst }, new { Name = "physiquelast", Of = PhysiqueLast }, new { Name = "physiquegained", Of = PhysiqueGained } })
                if (n.Of != null) s.Append(" " + n.Name + "=" + n.Of.Value.ToString("R", CultureInfo.InvariantCulture));
            return s + (Sent ? " sent" : "");
        }
        /// <summary>The day of such a line, or null when anything in it is broken or missing.</summary>
        public static Day From(string line)
        {
            string[] parts = (line ?? "").Trim().Split(' '); DateTime date;
            if (parts.Length < 9 || parts.Length > 40 || !DateTime.TryParseExact(parts[0], Dates, CultureInfo.InvariantCulture, DateTimeStyles.None, out date)) return null;
            Day d = new Day { Date = date }; Dictionary<string, double> all = new Dictionary<string, double>();
            foreach (string part in parts.Skip(1))
            {
                if (part == "sent") { d.Sent = true; continue; }
                int at = part.IndexOf('='); double n;
                if (at < 1 || !double.TryParse(part.Substring(at + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out n) || !Real(n)) return null;
                all[part.Substring(0, at)] = n;
            }
            // A day has 24 hours, or 25 when the clocks change.
            Func<string, double, double?> of = (name, most) => { double n; return all.TryGetValue(name, out n) && n <= most ? n : (double?)null; };
            double?[] times = new[] { "qi", "physique", "watch" }.Select(n => of(n, 90001)).ToArray(), counts = new[] { "stops", "restarts", "pills", "brews", "rewards" }.Select(n => of(n, 1e6)).ToArray();
            if (times.Concat(counts).Any(n => n == null)) return null;
            d.QiSeconds = times[0].Value; d.PhysiqueSeconds = times[1].Value; d.WatchSeconds = times[2].Value;
            d.Stops = (int)counts[0]; d.Restarts = (int)counts[1]; d.Pills = (int)counts[2]; d.Brews = (int)counts[3]; d.Rewards = (int)counts[4];
            d.QiFirst = of("qifirst", 1e99); d.QiLast = of("qilast", 1e99); d.QiGained = of("qigained", 1e99); d.PhysiqueFirst = of("physiquefirst", 1e99); d.PhysiqueLast = of("physiquelast", 1e99); d.PhysiqueGained = of("physiquegained", 1e99);
            return d;
        }
        internal static bool Real(double n) { return n >= 0 && !double.IsNaN(n) && !double.IsInfinity(n); }

        internal void Qi(double n) { if (QiFirst == null) QiFirst = n; else QiGained = (QiGained ?? 0) + Math.Max(0, n - QiLast.Value); QiLast = n; }
        internal void Physique(double n) { if (PhysiqueFirst == null) PhysiqueFirst = n; else PhysiqueGained = (PhysiqueGained ?? 0) + Math.Max(0, n - PhysiqueLast.Value); PhysiqueLast = n; }
        /// <summary>Puts the earlier part of the same day in front.</summary>
        internal void Before(Day d)
        {
            QiSeconds += d.QiSeconds; PhysiqueSeconds += d.PhysiqueSeconds; WatchSeconds += d.WatchSeconds; Stops += d.Stops; Restarts += d.Restarts; Pills += d.Pills; Brews += d.Brews; Rewards += d.Rewards; Sent |= d.Sent;
            if (d.QiLast != null) { double? first = QiFirst, last = QiLast, gained = QiGained; QiFirst = d.QiFirst; QiLast = d.QiLast; QiGained = d.QiGained; if (first != null) { Qi(first.Value); QiGained += gained ?? 0; QiLast = last; } }
            if (d.PhysiqueLast != null) { double? first = PhysiqueFirst, last = PhysiqueLast, gained = PhysiqueGained; PhysiqueFirst = d.PhysiqueFirst; PhysiqueLast = d.PhysiqueLast; PhysiqueGained = d.PhysiqueGained; if (first != null) { Physique(first.Value); PhysiqueGained += gained ?? 0; PhysiqueLast = last; } }
        }
    }

    /// <summary>The totals of each day by the clock of this PC, kept in a small text file.</summary>
    public class Totals
    {
        /// <summary>So many days are kept.</summary>
        public const int Most = 60;
        /// <summary>A longer time between two looks does not count: the PC slept, or the watch was off.</summary>
        static readonly TimeSpan Gap = TimeSpan.FromSeconds(10), Every = TimeSpan.FromSeconds(60);
        /// <summary>A card about an older day is not news any more.</summary>
        const int Old = 2;
        readonly string file;
        readonly SortedDictionary<DateTime, Day> days = new SortedDictionary<DateTime, Day>();
        /// <summary>`changed`: something is not in the file yet. `read`: what was in the file is known, so it may be written over.</summary>
        bool changed, read;
        DateTime looked = DateTime.MinValue, saved = DateTime.MinValue;

        /// <summary>`file`: null keeps everything only in memory.</summary>
        public Totals(string file)
        {
            this.file = string.IsNullOrEmpty(file) ? null : file;
            // Another program, such as one for backups, can hold it for a moment.
            for (int n = 0; n < 4 && !Load(); n++) Thread.Sleep(50);
        }

        /// <summary>About once a second while the watch runs. `kind`: "Qi", "Physique", or null when nothing is trained.</summary>
        public void Look(DateTime now, string kind)
        {
            lock (this)
            {
                DateTime from = looked; looked = now;
                if (from == DateTime.MinValue || now <= from || now - from > Gap) return;
                if (from.Date != now.Date) { Add(from, (now.Date - from).TotalSeconds, kind); from = now.Date; }
                if (now > from) Add(now, (now - from).TotalSeconds, kind);
                Changed(now, false);
            }
        }
        void Add(DateTime at, double seconds, string kind)
        {
            Day d = Get(at); d.WatchSeconds += seconds;
            if (kind == "Qi") d.QiSeconds += seconds; else if (kind == "Physique") d.PhysiqueSeconds += seconds;
        }

        public void Stopped(DateTime now) { lock (this) { Get(now).Stops++; Changed(now, true); } }
        public void Restarted(DateTime now) { lock (this) { Get(now).Restarts++; Changed(now, false); } }
        public void Took(DateTime now, int pills) { lock (this) if (pills > 0) { Get(now).Pills += pills; Changed(now, false); } }
        public void Brewed(DateTime now, int brews) { lock (this) if (brews > 0) { Get(now).Brews += brews; Changed(now, false); } }
        public void Claimed(DateTime now, int rewards) { lock (this) if (rewards > 0) { Get(now).Rewards += rewards; Changed(now, false); } }
        /// <summary>The totals that the profile shows, null for one that could not be read.</summary>
        public void Profile(DateTime now, double? qi, double? physique)
        {
            lock (this)
            {
                bool a = qi != null && Day.Real(qi.Value), b = physique != null && Day.Real(physique.Value); if (!a && !b) return;
                if (a) Get(now).Qi(qi.Value); if (b) Get(now).Physique(physique.Value); Changed(now, false);
            }
        }

        /// <summary>The day so far. A copy, never null.</summary>
        public Day Of(DateTime now) { lock (this) { Day d; return days.TryGetValue(now.Date, out d) ? d.Copy() : new Day { Date = now.Date }; } }
        /// <summary>So many days up to today, the oldest first, also those without anything.</summary>
        public Day[] Last(DateTime now, int count) { lock (this) return Enumerable.Range(0, Math.Max(0, count)).Select(n => Of(now.Date.AddDays(n + 1 - count))).ToArray(); }

        /// <summary>The newest day that is over, has something in it and was not sent yet, or null.</summary>
        public Day Finished(DateTime now)
        {
            lock (this)
            {
                foreach (Day d in days.Values) if (!d.Sent && (now.Date - d.Date).TotalDays > Old) d.Sent = changed = true;
                Day last = days.Values.LastOrDefault(d => !d.Sent && d.Date < now.Date && d.Any); return last == null ? null : last.Copy();
            }
        }
        /// <summary>Its card arrived, so it is not sent again.</summary>
        public void Sent(Day d) { lock (this) { Day mine; if (d == null || !days.TryGetValue(d.Date.Date, out mine) || mine.Sent) return; mine.Sent = changed = true; Write(); } }
        public void Save() { lock (this) Write(); }

        Day Get(DateTime at)
        {
            Day d; if (days.TryGetValue(at.Date, out d)) return d;
            days[at.Date] = d = new Day { Date = at.Date }; Trim(); return d;
        }
        /// <summary>By their number, not by today's date: a clock that is wrong once must not delete everything.</summary>
        void Trim() { while (days.Count > Most) days.Remove(days.Keys.First()); }

        void Changed(DateTime now, bool atOnce) { changed = true; if (atOnce || (now - saved).Duration() >= Every) { saved = now; Write(); } }

        /// <summary>False when the file is there but cannot be read now.</summary>
        bool Load()
        {
            if (read || file == null) return true;
            try
            {
                if (File.Exists(file)) foreach (Day d in File.ReadAllLines(file, Encoding.UTF8).Select(Day.From).Where(d => d != null).GroupBy(d => d.Date).Select(g => g.Last()))
                {
                    Day mine; if (days.TryGetValue(d.Date, out mine)) mine.Before(d); else days[d.Date] = d;
                }
                Trim(); return read = true;
            }
            catch (Exception) { return false; }
        }
        /// <summary>First a new file, then it takes the place of the old one, so that a crash never leaves half a file. When that fails, everything stays in memory until the next time.</summary>
        void Write()
        {
            if (file == null || !changed || !Load()) return;
            string fresh = file + ".new";
            try
            {
                string folder = Path.GetDirectoryName(Path.GetFullPath(file)); if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
                File.WriteAllLines(fresh, days.Values.Select(d => d.Line()), new UTF8Encoding(false));
                if (File.Exists(file)) File.Replace(fresh, file, null); else File.Move(fresh, file);
                changed = false;
            }
            catch (Exception) { try { File.Delete(fresh); } catch (Exception) { } }
        }
    }
}
