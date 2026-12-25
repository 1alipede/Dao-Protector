using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Cultivation
{
    /// <summary>What one look at the game showed.</summary>
    public enum View { Gain, NoGain, Minimized, Closed }
    public enum Alert { None, Stopped, Minimized, Closed, Back }

    /// <summary>Decides when to send an alert. Knows nothing about windows or Discord.</summary>
    public class Watch
    {
        /// <summary>After the first alert, this often again, and at most this many times.</summary>
        public static readonly TimeSpan RemindEvery = TimeSpan.FromMinutes(5);
        public const int Reminders = 3;
        /// <summary>One look can misread something. Two within this time count.</summary>
        static readonly TimeSpan Together = TimeSpan.FromSeconds(10);

        /// <summary>A look can miss a gain that is there, and on a busy PC only a few looks fit into the time. So many without a gain in a row count.</summary>
        const int Empty = 5;

        readonly TimeSpan stopAfter;
        /// <summary>`since`: the time without a gain counts from here.</summary>
        DateTime lastGain, since;
        DateTime? hit;
        DateTime? alerted;
        int sent, empty;

        public Watch(DateTime start, TimeSpan stopAfter) { lastGain = since = start; this.stopAfter = stopAfter; }

        public DateTime LastGain { get { return lastGain; } }
        public DateTime Since { get { return since; } }
        public bool Alerted { get { return alerted != null; } }

        /// <summary>Instead of Look, while a missing gain means nothing. The time starts new, and an alert that was out is over without a word.</summary>
        public void Hold(DateTime now) { since = now; hit = null; alerted = null; sent = 0; empty = 0; }

        /// <summary>`known`: something else than the gains shows that nobody cultivates, such as a lost connection.</summary>
        public Alert Look(DateTime now, View view, bool known = false)
        {
            empty = view == View.NoGain ? empty + 1 : 0;
            if (view == View.Gain)
            {
                bool sure = hit != null && now - hit.Value <= Together;
                hit = now;
                if (sure)
                {
                    lastGain = since = now;
                    bool back = alerted != null;
                    alerted = null;
                    sent = 0;
                    return back ? Alert.Back : Alert.None;
                }
            }
            if (now - since < stopAfter) return Alert.None;
            if (alerted != null && (sent > Reminders || now - alerted.Value < RemindEvery)) return Alert.None;
            // A single look with a gain is not sure yet, so wait for the next one.
            if (view == View.Gain || view == View.NoGain && empty < Empty && !known) return Alert.None;
            alerted = now;
            sent++;
            return view == View.Closed ? Alert.Closed : view == View.Minimized ? Alert.Minimized : Alert.Stopped;
        }
    }

    /// <summary>While alchemy is on, nobody reads the gains. This looks now and then if Roblox says that the connection is gone.</summary>
    public class LossCheck
    {
        /// <summary>Reading the whole picture costs time that alchemy needs.</summary>
        static readonly TimeSpan Every = TimeSpan.FromSeconds(30), LongBrew = TimeSpan.FromMinutes(2);
        DateTime next = DateTime.MaxValue;
        int seen;
        /// <summary>A brew can wait for it, but not for ever: a lost connection can leave a brew on the screen.</summary>
        public bool Due(DateTime now, bool brews)
        {
            if (next == DateTime.MaxValue) next = now;
            if (now < next || brews && now - next < LongBrew) return false;
            next = now + Every; return true;
        }
        public void Saw(bool lost) { seen = lost ? seen + 1 : 0; }
        public bool Maybe { get { return seen > 0; } }
        /// <summary>One look can misread something, or a player wrote it in the chat. Two count.</summary>
        public bool Sure { get { return seen > 1; } }
    }

    /// <summary>When the next click is due. Roblox closes the game after 20 minutes without any.</summary>
    public class AntiAfk
    {
        public const int Least = 1, Most = 18, Usual = 10;
        /// <summary>Wait this long for a moment when nobody uses the mouse or the keyboard, then click anyway.</summary>
        public static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);
        bool on;
        int minutes = Usual, failed;
        DateTime next;

        public bool On { get { lock (this) return on; } }
        /// <summary>When the next click comes, or null when it is off.</summary>
        public DateTime? Next { get { lock (this) return on ? next : (DateTime?)null; } }
        public bool Fails { get { lock (this) return on && failed >= 3; } }

        public void Set(DateTime now, bool on, int minutes)
        {
            lock (this)
            {
                minutes = Math.Max(Least, Math.Min(Most, minutes));
                // Nobody knows how long the game was idle before, so the first click comes after a minute.
                if (on && !this.on) { next = now.AddMinutes(1); failed = 0; }
                else if (next > now.AddMinutes(minutes)) next = now.AddMinutes(minutes);
                this.on = on; this.minutes = minutes;
            }
        }
        /// <summary>The game was used, by the user or by a click from here.</summary>
        public void Used(DateTime now) { lock (this) { next = now.AddMinutes(minutes); failed = 0; } }
        /// <summary>Three quick tries, then one a minute: each try can open a minimized game.</summary>
        public void Failed(DateTime now) { lock (this) { failed++; next = now.AddSeconds(failed < 3 ? 10 : 60); } }
        /// <summary>A brew is open or just ended: not in the next ten seconds. After that it waits for a quiet moment again.</summary>
        public void Wait(DateTime now) { lock (this) if (next < now.AddSeconds(10)) next = now.AddSeconds(10); }
        public bool Due(DateTime now, bool quiet) { lock (this) return on && now >= next && (quiet || now - next >= Patience); }
    }

    /// <summary>Anti AFK brings the game to the front for its click. Until it is gone from there, a game in front does not mean that the user came back.</summary>
    public class Visit
    {
        /// <summary>A game that stays in front for longer after the click counts as in use.</summary>
        static readonly TimeSpan Most = TimeSpan.FromSeconds(3);
        IntPtr game;
        bool on, over, was;
        DateTime end;
        /// <summary>`front`: the window in front right before the click.</summary>
        public void Begin(IntPtr game, IntPtr front) { lock (this) { this.game = game; was = front == game; on = true; over = false; } }
        /// <summary>The click is over, whether it worked or not.</summary>
        public void End(DateTime now) { lock (this) { over = true; end = now; } }
        /// <summary>`front`: gives the window in front. A visit that is over once does not come back.</summary>
        public bool On(DateTime now, Func<IntPtr> front)
        {
            // Without the sign: the clock of the PC can be set back.
            lock (this) return on = on && (!over || !was && (now - end).Duration() < Most && front() == game);
        }
    }

    public static class Popups
    {
        // "+34.2Sx Qi" or "+104.6Sx Physique". The reader often mistakes a letter, so the number with its short ending is enough,
        // or a short ending and the word after a number. "+25% Physique" and "2x Physique" are boosts, not gains.
        const string Ending = "(?:k|m|b|t|q[adt]?|s[xyp]|o[ct]|no|n|dc?)", Word = "(?:q[il1|!]|p?hys|phy|ysiqu)";
        static readonly Regex Gain = new Regex(
            @"\+\s?\d[\d.,\s]*" + Ending + @"(?:(?![a-z])|(?=[^\w%]{0,3}" + Word + "))" +
            @"|\+\s?\d[\d.,\s]*[a-z]{2,3}[^\w%]{0,3}(?:" + Word + @"|[o0]i\b)" +
            // A T that was read as r or 1'.
            @"|\+\s?\d+\.\d+\s?(?:r|')\s?" + Word +
            @"|\d\s?" + Ending + @"[^\w%]{0,3}" + Word, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        /// <summary>The endings that the game uses, spelled its way.</summary>
        static readonly string[] Endings = { "K", "M", "B", "T", "Qa", "Qd", "Sx", "Sp", "Oc", "No", "Dc" };
        // The reader sometimes turns the dot into a space. A thin 4 becomes a 0 or is lost, so a number never starts with 0,
        // and with a gap after the plus only three digits are sure to be complete.
        // A 3 can look like a B: in "+1B.3T" the ending is not the end, so nothing but the word may follow it.
        static readonly Regex Clear = new Regex(@"\+(?=[1-9]|\s[1-9]\d\d)\s?(\d{1,3})(?:[.,\s](\d{1,2}))?[.,]?\s?(k|m|b|t|qa|qd|sx|sp|oc|no|dc)(?=[\W_]*(?:$|[qp]|[o0(]i\b))|\+(?=[1-9]|\s[1-9]\d\d)\s?(\d{1,3})(?:[.,\s](\d{1,2}))?[.,]?\s?(k|m|b|t|qa|qd|sx|sp|oc|no|dc)[^\w%]{0,3}(?=" + Word + ")", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        static readonly Regex Lost = new Regex(@"disconnected|reconnect|error code", RegexOptions.IgnoreCase);

        public static bool IsGain(string line) { return Gain.IsMatch(line); }
        /// <summary>The gain, such as "+137.8Sx Physique", or null when the number is not clear. `known`: Qi or Physique, for when only the number was read.</summary>
        public static string Exact(string line, string known)
        {
            // "+18 1.Sx" was +184Sx: with a dot behind it, the gap is no dot.
            if (Regex.IsMatch(line, @"\d\s+\d+\.")) return null;
            Match m = Clear.Match(line);
            string kind = Kind(line) ?? known;
            if (!m.Success || kind == null) return null;
            int at = m.Groups[1].Success ? 1 : 4;
            string end = Endings.First(e => string.Equals(e, m.Groups[at + 2].Value, StringComparison.OrdinalIgnoreCase));
            return "+" + m.Groups[at].Value + (m.Groups[at + 1].Success ? "." + m.Groups[at + 1].Value : "") + end + " " + kind;
        }
        /// <summary>How much of the first gain is left with the second one, such as 0.33, or null when nobody can say.</summary>
        public static double? Left(string from, string to)
        {
            double a, b; string first = Parts(from, out a), second = Parts(to, out b);
            if (first == second) return b / a;
            int x = Array.IndexOf(Endings, first), y = Array.IndexOf(Endings, second), odd = Array.IndexOf(Endings, "Qd");
            // Some games write the one after T as Qd, others the one after Qa. All others are 1000 times the one before.
            if (x < 0 || y < 0 || x == odd || y == odd) return null;
            return b / a * Math.Pow(1000, y - x);
        }
        /// <summary>From a gain as Exact gives it: the ending, and the number before it.</summary>
        static string Parts(string gain, out double number)
        {
            Match m = Regex.Match(gain, @"^\+([\d.]+)([A-Za-z]+)");
            double.TryParse(m.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out number);
            return m.Groups[2].Value;
        }
        /// <summary>A line from a cleaned row. The reader likes to put dots into the wide letters: "S.x".</summary>
        public static string Row(string line) { return Regex.Replace(line, @"s[\W_]*x", "Sx", RegexOptions.IgnoreCase); }
        /// <summary>Only the number of such a line, or null when it is not clear. A gap in it stands for a letter that was lost.</summary>
        public static string Number(string line)
        {
            string gain = Regex.IsMatch(line, @"\d\s+[\d.,]") ? null : Exact(line, "Qi");
            return gain == null ? null : gain.Split(' ')[0];
        }
        /// <summary>Qi, Physique, or null when only the number was read.</summary>
        public static string Kind(string line)
        {
            return Regex.IsMatch(line, "ph|hys|hss|siq", RegexOptions.IgnoreCase) ? "Physique" : Regex.IsMatch(line, @"q[il1|!]", RegexOptions.IgnoreCase) ? "Qi" : null;
        }
        public static bool IsDisconnected(string text) { return Lost.IsMatch(text); }
        /// <summary>The message of Roblox itself. It has at least two of these words, a line in the chat hardly ever.</summary>
        public static bool IsKicked(string text) { return Lost.Matches(text).Cast<Match>().Select(m => m.Value.ToLowerInvariant()).Distinct().Count() > 1; }
    }

    /// <summary>Shows a gain only after several looks read the same, so that a wrong digit, or a number that still grows, does not show.</summary>
    public class Steady
    {
        /// <summary>So many looks are close together. After the first gain, a different one needs half of them.</summary>
        const int Close = 8, First = 2, Change = 4;
        /// <summary>What the newest looks read, null where the number was not clear.</summary>
        readonly List<string> last = new List<string>();
        /// <summary>The last look, when it had the other word.</summary>
        string other;
        /// <summary>Qi or Physique, as last read.</summary>
        public string Kind { get; private set; }
        public string Gain { get; private set; }
        public void Add(string line)
        {
            string kind = Popups.Kind(line);
            if (kind != null && kind != Kind)
            {
                // One look can misread the word. Two mean that it went from Qi to Physique, or back, and the old number means nothing now.
                if (Kind != null && other == null) { other = line; return; }
                Kind = kind; Gain = null; last.Clear();
                if (other != null) last.Add(Popups.Exact(other, kind));
            }
            if (kind != null) other = null;
            last.Add(Popups.Exact(line, Kind));
            if (last.Count > Close) last.RemoveAt(0);
            IGrouping<string, string> most = last.Where(g => g != null).GroupBy(g => g).OrderByDescending(g => g.Count()).ThenByDescending(g => last.LastIndexOf(g.Key)).FirstOrDefault();
            if (most != null && most.Count() >= (Gain == null ? First : Change)) Gain = most.Key;
        }
    }

    /// <summary>The gain got smaller, for example from +41.2T to +13.7T.</summary>
    public class Drop { public string Kind, From, To; public double Left; }

    /// <summary>Finds out when the gain gets smaller and stays so, because then a boost or a pill has probably run out.</summary>
    public class DropCheck
    {
        /// <summary>A gain counts when it was there for so many seconds. Only the tests change it.</summary>
        public static double Time = 25;
        /// <summary>One that looks like the old gain with a wrong or lost letter needs this many times as long.</summary>
        const double Longer = 2.4;
        /// <summary>After a pause as long as this, the old gain means nothing any more.</summary>
        static readonly TimeSpan Forget = TimeSpan.FromMinutes(10);
        const int Looks = 15;

        class Reading { public double At; public string Gain; public bool Word; }
        /// <summary>Qi or Physique.</summary>
        class One
        {
            /// <summary>The gain that counts, or null.</summary>
            public string Usual;
            public DateTime Seen;
            /// <summary>Seconds of training. It stands still in a pause.</summary>
            public double Clock;
            public readonly List<Reading> Last = new List<Reading>();
        }
        readonly Dictionary<string, One> all = new Dictionary<string, One>();

        /// <summary>For each look that showed a gain. `kind`: Qi or Physique, for a line without the word. Gives a drop once, otherwise null.</summary>
        public Drop Look(DateTime now, string line, string kind)
        {
            string word = Popups.Kind(line);
            // Another word than so far: a mistake, or the change from Qi to Physique. The next look decides.
            if (kind == null || word != null && word != kind) return null;
            One one;
            if (!all.TryGetValue(kind, out one) || now - one.Seen > Forget) all[kind] = one = new One { Seen = now };
            one.Clock += Math.Max(0, Math.Min(5, (now - one.Seen).TotalSeconds)); one.Seen = now;
            one.Last.Add(new Reading { At = one.Clock, Gain = Popups.Exact(line, kind), Word = word != null });
            while (one.Last.Count > 3 * Looks && one.Clock - one.Last[1].At > Longer * Time) one.Last.RemoveAt(0);

            string gain = Stays(one, Time);
            if (gain == null || gain == one.Usual) return null;
            if (one.Usual != null && (Alike(one.Usual, gain) || Alike(gain, one.Usual)) && Stays(one, Longer * Time) != gain) return null;
            double? left = one.Usual == null ? null : Popups.Left(one.Usual, gain);
            if (left == null || left >= 1) { one.Usual = gain; return null; }
            // The usual gain stays, so that several small steps add up.
            if (left > .9) return null;
            Drop drop = new Drop { Kind = kind, From = one.Usual.Split(' ')[0], To = gain.Split(' ')[0], Left = left.Value };
            one.Usual = gain;
            return drop;
        }

        /// <summary>The gain that most of the looks in the last so many seconds agree on, or null.</summary>
        static string Stays(One one, double seconds)
        {
            // Slow looks: more seconds, but never fewer looks.
            int least = Math.Min(Looks, (int)(seconds * .6)), from = one.Last.Count - 1;
            while (from > 0 && (one.Last.Count - from < least || one.Clock - one.Last[from].At < seconds)) from--;
            List<Reading> last = one.Last.Skip(from).ToList();
            IGrouping<string, Reading> most = last.Where(l => l.Gain != null).GroupBy(l => l.Gain).OrderByDescending(g => g.Count()).FirstOrDefault();
            if (last.Count < least || most == null || most.Last().At - most.First().At < seconds * .85 || most.Count() < last.Count * .6) return null;
            // While the word is missing, the number can belong to the other one.
            if (most.Count(l => l.Word) * 2 < most.Count()) return null;
            // The usual gain is hardly ever read by mistake, so it is still there.
            return most.Key != one.Usual && last.Count(l => l.Gain != null && l.Gain == one.Usual) > 1 ? null : most.Key;
        }

        /// <summary>Only one letter is different, or some are lost: 41.2 and 11.2, or 41.2 and 1.2. The reader makes such mistakes, and over water it can make the same one for a while.</summary>
        static bool Alike(string a, string b)
        {
            if (a.Length == b.Length) return a.Where((c, n) => c != b[n]).Count() == 1;
            int at = 0; foreach (char c in a) if (at < b.Length && b[at] == c) at++;
            return at == b.Length;
        }
    }

    public static class Webhook
    {
        /// <summary>One rule for the whole program.</summary>
        public static bool IsLink(string text) { return global::Webhook.IsLink(text); }

        static string Quote(string s) { return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n") + "\""; }

        /// <summary>`ping`: a Discord user ID, or empty for no ping.</summary>
        public static string Body(string title, string text, int color, string ping)
        {
            return "{\"username\":\"Dao Protector\"," +
                (ping == "" ? "" : "\"content\":\"<@" + ping + ">\",") +
                "\"allowed_mentions\":{\"parse\":[]" + (ping == "" ? "" : ",\"users\":[\"" + ping + "\"]") + "}," +
                "\"embeds\":[{\"title\":" + Quote(title) + ",\"description\":" + Quote(text) + ",\"color\":" + color + "}]}";
        }

        /// <summary>The same message with the picture "game.jpg" in it. `foot`: a small line below, or null.</summary>
        public static string WithPicture(string body, string foot)
        {
            return body.Substring(0, body.Length - 3) + ",\"image\":{\"url\":\"attachment://game.jpg\"}" + (foot == null ? "" : ",\"footer\":{\"text\":" + Quote(foot) + "}") + "}]}";
        }
    }
}
