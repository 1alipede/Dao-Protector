using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Cultivation
{
    /// <summary>The status card for Discord: how the training goes and which boosts are running.</summary>
    public static class ReportCard
    {
        /// <summary>Discord takes 25 fields, 1024 letters in one and 6000 in all. The small line below the picture needs some of them.</summary>
        const int Jade = 0x3CE2A4, Gold = 0xFFD262, InField = 700, InName = 60;

        /// <summary>The message without a picture. It ends with the card, so Webhook.WithPicture can put one in. `now`: goes to the bottom of the card, in the time of whoever reads it.</summary>
        public static string Body(Report r, DateTime now)
        {
            List<object> fields = new List<object>();
            Action<string, string> add = (name, value) => fields.Add(new Dictionary<string, object> { { "name", name }, { "value", value }, { "inline", false } });
            if (r.Boosts == null) add("Boosts", "❔ The boost list could not be read this time.");
            else
            {
                List<Boost> rest = r.Boosts.Where(b => b != null).ToList();
                Func<Func<string, bool>, List<Boost>> take = which => { List<Boost> some = rest.Where(b => which(b.Name ?? "")).ToList(); rest = rest.Except(some).ToList(); return some; };
                List<Boost> admin = take(n => n.StartsWith("Admin Abuse")), qi = take(n => Regex.IsMatch(n, @"\AServer\b.*\bQi\b")), body = take(n => Regex.IsMatch(n, @"\AServer\b.*\bPhysique\b"));
                // The two pills for training always stand there, also when none is taken. Then what runs, what is paused, and what waits to be used.
                List<Boost> pills = take(n => n.EndsWith("Pill")); List<string> lines = new List<string>();
                foreach (string name in new[] { "Refined Qi Pill", "Refined Body Pill" })
                {
                    Boost[] mine = pills.Where(b => b.Name == name).ToArray(); pills = pills.Except(mine).ToList();
                    if (mine.Length == 0) lines.Add(Off(name)); else lines.AddRange(mine.Select(Line));
                }
                add("Pills", Lines(lines.Concat(pills.OrderBy(b => b.Ready ? 2 : b.Paused ? 1 : 0).Select(Line))));
                add("Server Boosts", Lines((qi.Count == 0 ? new[] { Off("2x Qi") } : qi.Select(Line)).Concat(body.Count == 0 ? new[] { Off("2x Physique") } : body.Select(Line))));
                add("Admin Abuse", Admin(admin));
                if (rest.Count > 0) add("Other Boosts", Lines(rest.Select(Line)));
            }
            if (r.Garden != null) add("Garden", r.Garden);
            string about = (r.Training && Gain(r) != "" ? "**Last gain:** " + Gain(r) + "\n" : "") + "**Watching for:** " + Small(Long(r.Session)) + "\n**Training stopped:** "
                + (r.Stops < 1 ? "never" : Count(r.Stops) + (r.Restarts < 1 ? ", not started again" : ", started again " + Count(r.Restarts)));
            Dictionary<string, object> card = new Dictionary<string, object> { { "title", r.Training ? ("📈 Cultivating " + Kind(r)).Trim() : "💤 Not Cultivating" }, { "description", about }, { "color", r.Training ? Jade : Gold },
                { "timestamp", now.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture) }, { "fields", fields } };
            return new JavaScriptSerializer().Serialize(new Dictionary<string, object> { { "username", "Dao Protector" },
                { "allowed_mentions", new Dictionary<string, object> { { "parse", new string[0] } } }, { "embeds", new[] { card } } });
        }

        static string Count(int n) { return n == 1 ? "1 time" : n + " times"; }
        /// <summary>"+13.7T Qi" without the kind, which stands in the title.</summary>
        static string Gain(Report r) { string gain = Clean(r.Gain, 40); int gap = Gap(gain); return gap > 0 ? gain.Substring(0, gap) : gain; }
        static string Kind(Report r) { string gain = Clean(r.Gain, 40), kind = Clean(r.Kind, 20); int gap = Gap(gain); return kind == "" && gap > 0 ? gain.Substring(gap + 1) : kind; }
        static int Gap(string gain) { int gap = gain.LastIndexOf(' '); return gap > 0 && gain.Substring(gap + 1).All(char.IsLetter) ? gap : -1; }

        /// <summary>"2.5x Drops, Gains" and one time below, or each with its own time.</summary>
        static string Admin(List<Boost> all)
        {
            if (all.Count == 0) return "⚪ Not active";
            Func<Boost, string> what = b => { string s = Clean(Regex.Replace(b.Name, @"\AAdmin Abuse\W*", ""), InName); return s == "" ? "Active" : s; };
            // The list is read while it scrolls, so the same time is some seconds later in the next row.
            bool same = all.All(b => b.Paused == all[0].Paused && b.Ready == all[0].Ready && b.Left.HasValue == all[0].Left.HasValue)
                && (!all[0].Left.HasValue || all.Max(b => b.Left.Value) - all.Min(b => b.Left.Value) < TimeSpan.FromMinutes(1));
            if (!same) return Lines(all.Select(b => Mark(b) + " **" + what(b) + "**: " + Small(Left(b))));
            List<string> lines = new List<string>();
            foreach (IGrouping<string, string> g in all.Select(what).Distinct().GroupBy(s => Regex.Match(s, @"\A[0-9.]+x (?=.)").Value))
                lines.Add(g.Key + string.Join(", ", g.Select(s => s.Substring(g.Key.Length))));
            Boost first = all.OrderBy(b => b.Left).First(); return Mark(first) + " **" + Left(first) + "**\n" + Lines(lines);
        }

        static string Name(Boost b) { string s = Clean(b.Name, InName); return s == "" ? "Unknown Boost" : s; }
        /// <summary>A sign for a quick look, the name, how strong it is, and how long it lasts: "🟢 **Refined Qi Pill** (7.75x): 2 h 34 min left".</summary>
        static string Line(Boost b)
        {
            string name = Name(b), strong = Regex.Match(b.About ?? "", @"\A[0-9]{1,3}(\.[0-9]{1,2})?x(?= )").Value; if (Regex.IsMatch(name, @"\AServer [0-9]")) name = name.Substring(7);
            return Mark(b) + " **" + name + "**" + (strong == "" || !name.StartsWith("Refined") ? "" : " (" + strong + ")") + ": " + Small(Left(b));
        }
        static string Off(string name) { return "⚪ **" + name + "**: not active"; }
        static string Mark(Boost b) { return b.Paused ? "⏸️" : b.Ready ? "✨" : b.Left == null ? "❔" : "🟢"; }
        static string Left(Boost b) { return b.Paused ? "Paused" : b.Ready ? "Ready to use" : b.Left == null ? "Time not read" : Long(b.Left.Value) + " left"; }
        static string Small(string s) { return s.Substring(0, 1).ToLowerInvariant() + s.Substring(1); }
        static string Long(TimeSpan t)
        {
            return t.TotalMinutes < 1 ? "Under 1 min" : t.TotalHours < 1 ? t.Minutes + " min" : t.TotalDays < 1 ? t.Hours + " h " + t.Minutes.ToString("00") + " min" : (int)t.TotalDays + " d " + t.Hours + " h";
        }

        /// <summary>As many lines as fit into one field. The last one tells how many are left out.</summary>
        static string Lines(IEnumerable<string> lines)
        {
            List<string> all = lines.ToList(); StringBuilder s = new StringBuilder(); int n = 0;
            for (; n < all.Count; n++)
            {
                string line = all[n].Length > InField / 2 ? all[n].Substring(0, InField / 2).Trim() + "..." : all[n];
                if (s.Length + line.Length > InField) break;
                s.Append(s.Length == 0 ? "" : "\n").Append(line);
            }
            return n == all.Count ? s.ToString() : s + "\n+" + (all.Count - n) + " more";
        }

        /// <summary>Text from the game may hold misread signs. Discord must not take them for a mention, a link, a list or bold letters.</summary>
        static string Clean(string s, int most)
        {
            s = Regex.Replace(Regex.Replace(s ?? "", @"[^\w .,:;'!?%+&()/-]|_|(?<![0-9])/|/(?![0-9])", " "), @"\s+", " ").Trim();
            // At the start of a line, "- " and "1. " would begin a list.
            s = Regex.Replace(s, @"\A(?:(?:[^\w+(]|\+(?![0-9]))\s*)+", ""); s = Regex.Replace(s, @"\A([0-9]+)[.)](?=\s|\z)", "$1");
            return s.Length > most ? s.Substring(0, most).Trim() + "..." : s;
        }
    }
}
