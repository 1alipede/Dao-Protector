using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Cultivation;

/// <summary>The boost list read from pictures, and the status card made of it. Sends nothing and touches no game.
/// "many [folder] [scale]" counts the mistakes over all pictures of a folder, "read [picture]" prints one, "card" prints an example.</summary>
class ReportTest
{
    static int bad, good;
    static void Is(object got, object want, string what)
    {
        if (Equals(got, want)) { good++; return; }
        bad++; Console.WriteLine("FAIL " + what + ": got " + got + ", want " + want);
    }

    static string Folder { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "boosts"); } }
    static TimeSpan T(int h, int m, int s) { return new TimeSpan(h, m, s); }
    static Boost B(string name, TimeSpan? left) { return new Boost { Name = name, Left = left }; }
    static Boost Paused(string name) { return new Boost { Name = name, Paused = true }; }
    static Boost Ready(string name) { return new Boost { Name = name, Ready = true }; }
    /// <summary>The time, or "?" when it could not be read.</summary>
    static string Time(Boost b) { return b.Paused ? "Paused" : b.Ready ? "READY" : b.Left == null ? "?" : b.Left.Value.ToString("c"); }
    static string Say(IEnumerable<Boost> list) { return list == null ? "null" : string.Join(" | ", list.Select(b => b.Name + " = " + Time(b))); }

    static Bitmap Sized(Image from, double scale)
    {
        Bitmap b = new Bitmap((int)Math.Round(from.Width * scale), (int)Math.Round(from.Height * scale), PixelFormat.Format32bppRgb);
        using (Graphics g = Graphics.FromImage(b))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(from, new Rectangle(0, 0, b.Width, b.Height), 0, 0, from.Width, from.Height, GraphicsUnit.Pixel);
        }
        return b;
    }
    /// <summary>The rows of a picture that shows only the list, as the user cut it.</summary>
    static Boost[] Rows(Reader reader, Bitmap b, double scale) { return Boosts.Rows(reader, b, new Rectangle(0, 0, b.Width, b.Height), 50 * scale); }

    const string Top = "Mandate of Heaven = 2.06:00:00 | Admin Abuse: 2.5x Awakening Luck = 11:39:56 | Admin Abuse: 2.5x Drops = 11:39:56 | Admin Abuse: 2.5x Gains = 11:39:56 | Admin Abuse: 2.5x Drop Luck = 11:39:56";
    const string Middle = "Admin Abuse: 2.5x Drop Luck = 11:39:04 | Heaven-Defying Pill = READY | Refined Qi Pill = 02:34:10 | Refined Body Pill = Paused";
    const string Bottom = "Server 2x Physique = 00:29:46 | Server 2x Qi = 00:29:53";

    static void Pictures(Reader reader)
    {
        List<Boost[]> screens = new List<Boost[]>();
        foreach (string[] one in new[] { new[] { "top", Top }, new[] { "middle", Middle }, new[] { "bottom", Bottom } })
            using (Bitmap b = new Bitmap(Path.Combine(Folder, one[0] + ".png")))
                foreach (double scale in new[] { 1, .8, 1.25, 1.5, 2 })
                    using (Bitmap sized = Sized(b, scale))
                    {
                        Boost[] got = Rows(reader, sized, scale); Is(Say(got), one[1], one[0] + " x" + scale);
                        if (scale == 1) screens.Add(got);
                    }
        Boost[] all = Boosts.Join(screens);
        Is(Say(all), (Top + " | " + Middle.Substring(Middle.IndexOf("Heaven-")) + " | " + Bottom).Replace("Drop Luck = 11:39:56", "Drop Luck = 11:39:04"), "the whole list of the user");
        Is(all.Length > 7 ? all[6].About : "", "7.75x Qi gain", "the small line"); Is(all.Length > 7 ? all[7].About : "", "10x Physique gain", "the small line, without the word Paused");
        using (Bitmap b = new Bitmap(Path.Combine(Folder, "icon.png"))) { Is(Rows(reader, b, 1).Length, 0, "an icon alone is no list"); Is(Boosts.Read(reader, b), null, "an icon is no panel"); }
        using (Bitmap b = new Bitmap(400, 300)) Is(Boosts.Read(reader, b), null, "a black picture"); using (Bitmap b = new Bitmap(60, 60)) Is(Boosts.Read(reader, b), null, "a tiny picture");
        // The list scrolls, so its edge cuts through rows. A row counts whole or not at all: never half a digit.
        using (Bitmap b = new Bitmap(Path.Combine(Folder, "middle.png")))
        {
            string[] rows = Middle.Split('|').Select(r => r.Trim()).ToArray();
            for (int top = 20; top < 100; top += 3) using (Bitmap cut = b.Clone(new Rectangle(0, top, b.Width, b.Height - top), PixelFormat.Format32bppRgb))
            {
                // The name of the first row begins at 36, that of the second one at 102.
                string got = Say(Rows(reader, cut, 1)), whole = string.Join(" | ", rows), without = string.Join(" | ", rows.Skip(1));
                Is(top < 30 ? got == whole : top < 36 ? got == whole || got == without : got == without, true, "cut at the top at " + top + " (" + got + ")");
            }
            for (int end = 190; end < b.Height; end += 3) using (Bitmap cut = b.Clone(new Rectangle(0, 0, b.Width, end), PixelFormat.Format32bppRgb))
            {
                // The time of the third row ends at 195, that of the fourth one at 261.
                string got = Say(Rows(reader, cut, 1)), two = string.Join(" | ", rows.Take(2)), three = string.Join(" | ", rows.Take(3)), four = string.Join(" | ", rows);
                Is(end < 196 ? got == two : end < 206 ? got == two || got == three : end < 262 ? got == three : end < 272 ? got == three || got == four : got == four, true, "cut at the bottom at " + end + " (" + got + ")");
            }
        }
    }

    /// <summary>The names of the shrine's boosts say what they are for, and that may not get lost.</summary>
    static void Names()
    {
        Func<string, string> fix = s => (string)typeof(Boosts).GetMethod("Fix", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { s });
        Is(fix("Heaven's Blessing"), "Heaven's Blessing", "without a kind");
        foreach (string s in new[] { "Heaven's Blessing: Qi", "Heaven's Blessing Qi", "Heavens Blessing: Qi", "Heaven's Blessing:Qi", "Heavcn's Blessing: 0i" }) Is(fix(s), "Heaven's Blessing: Qi", s);
        foreach (string s in new[] { "Heaven's Blessing: Physique", "Heaven's Blessing Physique", "Heaven's Blcssing: Physiquc" }) Is(fix(s), "Heaven's Blessing: Physique", s);
        Is(fix("Heaven's Blessing: Twofold").TrimStart('?'), "Heaven's Blessing: Twofold", "another one stays as it was read");
        Is(Say(Boosts.Join(new[] { new[] { B("Heaven's Blessing: Qi", T(0, 57, 0)), B("Heaven's Blessing: Physique", T(0, 56, 0)) }, new[] { B("Heaven's Blessing: Qi", T(0, 56, 58)), B("Heaven's Blessing: Physique", T(0, 55, 58)) } })), "Heaven's Blessing: Qi = 00:56:58 | Heaven's Blessing: Physique = 00:55:58", "two blessings at once");
    }

    static void Joining()
    {
        Is(Boosts.Join(new List<Boost[]>()).Length, 0, "no screens"); Is(Boosts.Join(new[] { new Boost[0], null, new Boost[0] }).Length, 0, "empty screens");
        Boost[] one = { B("A", T(1, 0, 0)), B("B", T(0, 30, 5)), Paused("C") }, two = { B("B", T(0, 30, 2)), Paused("C"), B("D", null) }, three = { B("D", T(5, 0, 0)), Ready("E") };
        Is(Say(Boosts.Join(new[] { one, two, null, three })), "A = 01:00:00 | B = 00:30:02 | C = Paused | D = 05:00:00 | E = READY", "each one once, the newest time");
        Is(Say(Boosts.Join(new[] { three, two, one })), "A = 01:00:00 | B = 00:30:05 | C = Paused | D = 05:00:00 | E = READY", "scrolled upward");
        Is(Say(Boosts.Join(new[] { one, one, one })), Say(one), "the same screen three times");
        Is(Say(Boosts.Join(new[] { new[] { B("A", T(54, 0, 0)) }, new[] { B("A", T(53, 0, 0)) } })), "A = 2.05:00:00", "an hour less, when only hours show");
        Is(Say(Boosts.Join(new[] { new[] { B("A", T(24, 0, 0)) }, new[] { B("A", T(23, 59, 58)) } })), "A = 23:59:58", "from hours to seconds");
        Is(Say(Boosts.Join(new[] { new[] { B("A", T(1, 0, 0)) }, new[] { B("A", T(3, 0, 0)) } })), "A = ?", "two times that cannot both be true");
        Is(Say(Boosts.Join(new[] { new[] { B("A", T(1, 0, 9)) }, new[] { B("A", T(7, 0, 5)) }, new[] { B("A", T(1, 0, 2)) } })), "A = 01:00:02", "two against one");
        Is(Say(Boosts.Join(new[] { new[] { Paused("A") }, new[] { B("A", T(0, 17, 31)) } })), "A = 00:17:31", "started again while it was read: the newest counts");
        Is(Say(Boosts.Join(new[] { new[] { B("A", T(1, 0, 0)), B("A", T(3, 0, 0)) }, new[] { B("A", T(2, 59, 58)), B("Z", null) } })), "A = 01:00:00 | A = 02:59:58 | Z = ?", "two rows with one name");
        Is(Say(Boosts.Join(new[] { new[] { B("Admin Abuse: 2.5x Drops", T(1, 0, 0)) }, new[] { B("Admin Abuse: 1.5x Drops", T(1, 0, 0)) } })), "Admin Abuse: 2.5x Drops = 01:00:00 | Admin Abuse: 1.5x Drops = 01:00:00", "another multiplier is another boost");
        Is(Say(Boosts.Join(new[] { new[] { B("Admin Abuse: 2.5x Drops", T(1, 0, 0)) }, new[] { B("Admin Abuse: Drops", T(0, 59, 58)) } })), "Admin Abuse: 2.5x Drops = 00:59:58", "a multiplier that was not clear in one screen");
        Is(Say(Boosts.Join(new[] { new[] { B("Moonlit Garden Blessing", T(1, 0, 0)) }, new[] { B("Moonlit Gardcn Blessing", T(0, 59, 58)) } })), "Moonlit Garden Blessing = 00:59:58", "an unknown name with one wrong letter");
        Is(Say(Boosts.Join(new[] { new[] { B("Refined Qi Pill", T(1, 0, 0)), B("Refined Body Pill", T(1, 0, 0)), B("Server 2x Qi", T(1, 0, 0)) } })), "Refined Qi Pill = 01:00:00 | Refined Body Pill = 01:00:00 | Server 2x Qi = 01:00:00", "names that are alike stay apart");
        Boost first = B("A", T(1, 0, 0)); Boosts.Join(new[] { new[] { first }, new[] { B("A", T(0, 59, 0)) } }); Is(first.Left, T(1, 0, 0), "what was read stays as it was");
    }

    static readonly DateTime Now = new DateTime(2026, 12, 26, 6, 30, 0, DateTimeKind.Utc);
    static Report Full(params Boost[] boosts) { return new Report { Boosts = boosts, Stops = 1, Restarts = 1, Kind = "Qi", Gain = "+13.7T Qi", Training = true, Session = T(3, 32, 10) }; }
    static Boost About(Boost b, string about) { b.About = about; return b; }
    static Boost[] Example()
    {
        return new[] { B("Mandate of Heaven", T(54, 0, 0)), B("Admin Abuse: 2.5x Awakening Luck", T(11, 39, 56)), B("Admin Abuse: 2.5x Drops", T(11, 39, 56)), B("Admin Abuse: 1.5x Gains", T(11, 39, 4)),
            Ready("Heaven-Defying Pill"), About(B("Refined Qi Pill", T(2, 34, 10)), "7.75x Qi gain"), About(Paused("Refined Body Pill"), "10x Physique gain"), B("Server 2x Physique", T(0, 29, 46)) };
    }
    /// <summary>The fields of the card, and the rules of Discord.</summary>
    static Dictionary<string, string> Card(Report r)
    {
        string body = ReportCard.Body(r, Now); IDictionary all = (IDictionary)new JavaScriptSerializer().DeserializeObject(body);
        object[] embeds = (object[])all["embeds"]; IDictionary card = (IDictionary)embeds[0]; object[] fields = (object[])card["fields"];
        Dictionary<string, string> found = new Dictionary<string, string>(); found["title"] = (string)card["title"]; found["about"] = (string)card["description"]; int sum = found["title"].Length + found["about"].Length; bool fits = embeds.Length == 1 && fields.Length <= 25 && !all.Contains("content");
        foreach (IDictionary f in fields)
        {
            string name = (string)f["name"], value = (string)f["value"]; sum += name.Length + value.Length; found[name] = value;
            if (name.Trim() == "" || name.Length > 256 || value.Trim() == "" || value.Length > 1024) fits = false;
        }
        // The small line below the picture comes on top.
        if (sum > 5700 || !fits) Is(sum + " letters, " + fields.Length + " fields", "less", "the limits of Discord");
        IDictionary pings = (IDictionary)all["allowed_mentions"]; if (((object[])pings["parse"]).Length > 0 || pings.Count > 1) Is("a ping", "none", "nobody is pinged");
        // With the picture it is still one message, and the picture is in the card.
        IDictionary with = (IDictionary)((object[])((IDictionary)new JavaScriptSerializer().DeserializeObject(Cultivation.Webhook.WithPicture(body, "Small line")))["embeds"])[0];
        if (!with.Contains("image") || !with.Contains("footer") || with.Count != card.Count + 2) Is("no picture", "a picture", "works with the picture");
        return found;
    }
    static string Of(Dictionary<string, string> card, string name) { string v; return card.TryGetValue(name, out v) ? v.Replace("\n", " / ") : "(no field)"; }

    static void Cards()
    {
        Boost[] list = Example(); Dictionary<string, string> c = Card(Full(list));
        Is(Of(c, "title"), "📈 Cultivating Qi", "what it trains"); Is(Of(c, "about"), "**Last gain:** +13.7T / **Watching for:** 3 h 32 min / **Training stopped:** 1 time, started again 1 time", "how it goes");
        Is(Of(c, "Pills"), "🟢 **Refined Qi Pill** (7.75x): 2 h 34 min left / ⏸️ **Refined Body Pill** (10x): paused / ✨ **Heaven-Defying Pill**: ready to use", "the pills");
        Is(Of(c, "Server Boosts"), "⚪ **2x Qi**: not active / 🟢 **2x Physique**: 29 min left", "the server boosts");
        Is(Of(c, "Admin Abuse"), "🟢 **11 h 39 min left** / 2.5x Awakening Luck, Drops / 1.5x Gains", "admin abuse with one time"); Is(Of(c, "Other Boosts"), "🟢 **Mandate of Heaven**: 2 d 6 h left", "other boosts");
        Is(string.Join(", ", c.Keys), "title, about, Pills, Server Boosts, Admin Abuse, Other Boosts", "the order");
        Is(Regex.IsMatch(ReportCard.Body(Full(list), Now), @"\A\{""username"":""Dao Protector"",.*\}\]\}\]\}\z"), true, "who it is from, and the card comes last");
        Is(ReportCard.Body(Full(list), Now).Contains("\"timestamp\":\"2026-12-26T06:30:00Z\""), true, "when it was");

        c = Card(Full(B("Admin Abuse: 2.5x Drops", T(11, 0, 0)), B("Admin Abuse: 2.5x Gains", T(1, 0, 0)), B("Admin Abuse: Drop Luck", null)));
        Is(Of(c, "Admin Abuse"), "🟢 **2.5x Drops**: 11 h 00 min left / 🟢 **2.5x Gains**: 1 h 00 min left / ❔ **Drop Luck**: time not read", "admin abuse with several times");
        c = Card(Full(B("Admin Abuse: 2.5x Drops", null), B("Refined Qi Pill", null), B("Server 2x Qi", T(0, 0, 40)), B("Server 2x Physique", T(0, 59, 59))));
        Is(Of(c, "Admin Abuse"), "❔ **Time not read** / 2.5x Drops", "admin abuse without a time"); Is(Of(c, "Pills"), "❔ **Refined Qi Pill**: time not read / ⚪ **Refined Body Pill**: not active", "a time that was not clear, and a pill that is not taken"); Is(Of(c, "Server Boosts"), "🟢 **2x Qi**: under 1 min left / 🟢 **2x Physique**: 59 min left", "almost over");

        Report r = Full(); c = Card(r); Is(Of(c, "Pills") + ", " + Of(c, "Admin Abuse"), "⚪ **Refined Qi Pill**: not active / ⚪ **Refined Body Pill**: not active, ⚪ Not active", "an empty list");
        r.Boosts = null; c = Card(r); Is(string.Join(", ", c.Keys), "title, about, Boosts", "a list that could not be read: nothing is said to be off"); Is(Of(c, "Boosts"), "❔ The boost list could not be read this time.", "says so");
        r.Training = false; r.Stops = 0; r.Restarts = 0; r.Session = T(0, 0, 5); c = Card(r); Is(Of(c, "title") + ", " + Of(c, "about"), "💤 Not Cultivating, **Watching for:** under 1 min / **Training stopped:** never", "not training");
        r.Training = true; r.Gain = ""; r.Stops = 3; r.Restarts = 2; c = Card(r); Is(Of(c, "title") + ", " + Of(c, "about"), "📈 Cultivating Qi, **Watching for:** under 1 min / **Training stopped:** 3 times, started again 2 times", "no clear gain"); r.Restarts = 0; Is(Of(Card(r), "about").EndsWith("3 times, not started again"), true, "never restarted");
        r.Kind = ""; Is(Of(Card(r), "title"), "📈 Cultivating", "trains something"); r.Gain = "+34.2Sx Physique"; Is(Of(Card(r), "title") + Of(Card(r), "about").Substring(0, 24).Trim(), "📈 Cultivating Physique**Last gain:** +34.2Sx /", "the kind stands in the gain");
        Is(Card(new Report()).Count, 3, "nothing known yet"); Card(new Report { Kind = null, Gain = null, Boosts = new[] { new Boost { Name = null, About = null }, null } });

        // What the reader makes of the picture may look like anything.
        string evil = "@everyone <@123> [x](https://evil.example/a) **b** `c` ||d|| ~~e~~ <#5> \\ \" \n# big\r\n> q _u_ \u202E\u200B discord.gg/abc <t:1:R> \uD83D\uDE00";
        foreach (string s in new[] { evil, "- item", "1. item", "-# small", "> quote", "+ item", "### head", "* star", "12) item" })
        {
            r = Full(B(s + " Pill", T(1, 0, 0)), B("Admin Abuse: " + s, T(1, 0, 0)), B("Admin Abuse: x " + s, null), B("Server 2x Qi " + s, T(1, 0, 0)), B(s, T(1, 0, 0))); r.Gain = s; r.Kind = s; Card(r);
            IDictionary card = (IDictionary)((object[])((IDictionary)new JavaScriptSerializer().DeserializeObject(ReportCard.Body(r, Now)))["embeds"])[0];
            string all = string.Join("\n", new[] { ((string)card["title"]).Substring(2), (string)card["description"] }.Concat(((object[])card["fields"]).Cast<IDictionary>().SelectMany(f => new[] { (string)f["name"], (string)f["value"] })));
            // The signs and the bold names are from the card itself. What is left came from the game.
            all = Regex.Replace(Regex.Replace(all, @"^(🟢|⏸️|✨|⚪|❔) ", "", RegexOptions.Multiline), @"^\*\*([^*\n]+)\*\*", "$1", RegexOptions.Multiline);
            Is(Regex.IsMatch(all, @"[@<>\[\]*`|~#\\_\u202E\u200B\uD800-\uDFFF]|//|gg/|^\s*(?:[-+>]|\d+[.)])\s", RegexOptions.Multiline), false, "no markup, no mention, no link: " + all.Replace("\n", " / "));
        }

        // As many and as long as they come.
        string w = new string('W', 400); List<Boost> many = new List<Boost>();
        for (int n = 0; n < 60; n++) { many.Add(B(n + w + " Pill", T(n, 0, 0))); many.Add(B("Admin Abuse: " + n + "x " + w, T(n, 0, 0))); many.Add(B("Admin Abuse: " + n + "x B" + w, T(5, 0, 0))); many.Add(B(n + w, null)); many.Add(B("Server 2x Qi " + n + w, null)); }
        Card(Full(many.ToArray())); Card(Full(many.Where(b => b.Name.StartsWith("Admin") && b.Name.Contains("B" + w)).ToArray()));
        c = Card(Full(Enumerable.Range(1, 60).Select(n => B("Kind " + n + " Pill", T(n, 0, 0))).ToArray())); Is(c.Values.Any(v => Regex.IsMatch(v, @"\+\d+ more\z")), true, "says how many are left out");
        // The same with other habits of writing numbers and dates.
        var usual = System.Threading.Thread.CurrentThread.CurrentCulture; string plain = ReportCard.Body(Full(list), Now);
        foreach (string name in new[] { "de-DE", "ar-SA", "th-TH" }) { System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo(name); Is(ReportCard.Body(Full(list), Now) == plain, true, "the same card in " + name); }
        System.Threading.Thread.CurrentThread.CurrentCulture = usual;
    }

    static string Bare(string name) { return Regex.Replace(name, @"\b[0-9.]+x ", ""); }
    static string Clock(string s)
    {
        if (s == "READY" || s == "Paused") return s;
        Match d = Regex.Match(s, @"\A(\d+)d (\d+)h\z"); if (d.Success) return new TimeSpan(int.Parse(d.Groups[1].Value), int.Parse(d.Groups[2].Value), 0, 0).ToString("c");
        int[] p = s.Split(':').Select(int.Parse).ToArray(); return (p.Length == 3 ? T(p[0], p[1], p[2]) : T(0, p[0], p[1])).ToString("c");
    }
    /// <summary>Counts over many pictures. A line of truth.txt: "file|name=time|name=time", with ~ before a row that is half faded and may be left out, or "file|null" when the list is not open.
    /// Pictures named "_" and a number at the end show only the list, in so many percent of the usual size. `scale`: makes the others smaller or larger first.</summary>
    static void Many(Reader reader, string folder, double scale, bool strict)
    {
        int rows = 0, right = 0, unread = 0, wrong = 0, names = 0, other = 0, pictures = 0, left = 0; long ms = 0; List<string> say = new List<string>();
        foreach (string line in File.ReadAllLines(Path.Combine(folder, "truth.txt")))
        {
            string[] want = line.Split('|'); Boost[] got; Match list = Regex.Match(want[0], @"_(\d+)\.png\z"); pictures++;
            using (Bitmap raw = new Bitmap(Path.Combine(folder, want[0]))) using (Bitmap b = Sized(raw, scale))
            {
                Stopwatch t = Stopwatch.StartNew(); got = list.Success ? Rows(reader, b, scale * int.Parse(list.Groups[1].Value) / 100) : Boosts.Read(reader, b); ms += t.ElapsedMilliseconds;
            }
            if (want[1] == "null" || got == null) { if (want[1] != "null" || got != null) { other++; say.Add(want[0] + ": got " + Say(got) + ", want " + line); } continue; }
            int at = 0;
            foreach (string one in want.Skip(1))
            {
                string[] w = one.TrimStart('~').Split('='); string should = Clock(w[1]);
                if (one[0] == '~' && (at == got.Length || Bare(got[at].Name) != Bare(w[0]))) { left++; continue; }
                rows++; if (at == got.Length) { other++; say.Add(want[0] + ": no row " + one); continue; }
                if (Bare(got[at].Name) != Bare(w[0]) && want.Skip(1).Any(o => Bare(o.TrimStart('~').Split('=')[0]) == Bare(got[at].Name))) { other++; say.Add(want[0] + ": no row " + one); continue; }
                string time = Time(got[at]); if (time == should) right++; else if (time == "?") { unread++; say.Add(want[0] + ": not read " + one); } else { wrong++; say.Add(want[0] + ": WRONG TIME " + time + ", is " + one); }
                if (got[at].Name == w[0]) names++; else say.Add(want[0] + ": name " + got[at].Name + ", is " + w[0]);
                at++;
            }
            if (at < got.Length) { other++; say.Add(want[0] + ": too many rows: " + Say(got)); }
        }
        Console.WriteLine(Path.GetFileName(folder) + " x" + scale + ": " + pictures + " pictures, " + rows + " rows (" + left + " faded ones left out); times " + right + " right, " + unread + " not read, " + wrong + " wrong; names " + names + " right; " + other + " other mistakes; " + ms / Math.Max(1, pictures) + " ms each");
        if (!strict || wrong + other > 0) foreach (string s in say) Console.WriteLine("   " + s);
        Is(wrong + other, 0, "no wrong time and no wrong row in " + folder + " x" + scale);
        if (strict) { Is(unread * 50 <= rows, true, "hardly any time that cannot be read (" + unread + " of " + rows + ")"); Is(names, rows, "all names"); }
    }

    /// <summary>In a small window, 676 high, a time or a row may be missing, but nothing that is shown is wrong. In a tiny one there is no list at all.</summary>
    static void Small(Reader reader)
    {
        int seen = 0, wrong = 0, all = 0;
        foreach (string line in File.ReadAllLines(Path.Combine(Folder, "panel", "truth.txt")))
        {
            string[] want = line.Split('|'); List<string> right = want.Skip(1).Where(w => w != "null").Select(w => w.TrimStart('~').Split('=')).Select(w => w[0] + " = " + Clock(w[1])).ToList(); all += right.Count;
            using (Bitmap raw = new Bitmap(Path.Combine(Folder, "panel", want[0])))
            {
                using (Bitmap b = Sized(raw, .65)) foreach (Boost g in Boosts.Read(reader, b) ?? new Boost[0]) if (right.Any(w => Bare(w) == Bare(g.Name + " = " + Time(g))) || g.Left == null && !g.Paused && !g.Ready && right.Any(w => w.StartsWith(g.Name + " = "))) seen++; else { wrong++; Console.WriteLine("   " + want[0] + " small: " + Say(new[] { g })); }
                using (Bitmap b = Sized(raw, .5)) Is(Boosts.Read(reader, b), null, want[0] + " in a tiny window");
            }
        }
        Is(wrong, 0, "nothing wrong in a small window"); Is(seen > all * 9 / 10, true, "most rows in a small window: " + seen + " of " + all); Console.WriteLine("small: " + seen + " of " + all + " rows, " + wrong + " wrong");
    }

    static int Main(string[] a)
    {
        Reader reader = new Reader();
        if (a.Length > 1 && a[0] == "many") Many(reader, a[1], a.Length > 2 ? double.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture) : 1, false);
        else if (a.Length > 1 && a[0] == "read") using (Bitmap b = new Bitmap(a[1])) Console.WriteLine(Say(Boosts.Read(reader, b)).Replace(" | ", "\n"));
        else if (a.Length > 0 && a[0] == "card") Console.WriteLine(ReportCard.Body(Full(Example()), Now));
        else
        {
            Joining(); Names(); Cards(); Pictures(reader);
            foreach (double scale in new[] { 1, .8, 1.25 }) Many(reader, Path.Combine(Folder, "panel"), scale, true);
            Many(reader, Path.Combine(Folder, "drawn"), 1, true); Small(reader);
        }
        Console.WriteLine(good + " good, " + bad + " bad");
        return bad == 0 ? 0 : 1;
    }
}
