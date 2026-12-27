using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using Cultivation;

/// <summary>The totals of each day, the numbers read from the profile, and the card about a finished day. Sends nothing and touches no game.
/// "read [picture]" prints the two numbers of one picture, "card" prints an example, "many [how many]" takes minutes: more sizes, and random numbers written into the pictures.</summary>
class TotalsTest
{
    static int bad, good;
    static void Is(object got, object want, string what)
    {
        if (Equals(got, want)) { good++; return; }
        bad++; Console.WriteLine("FAIL " + what + ": got " + (got ?? "null") + ", want " + (want ?? "null"));
    }

    static readonly DateTime Noon = new DateTime(2026, 12, 27, 12, 0, 0), Midnight = new DateTime(2026, 12, 28);
    /// <summary>One look a second, for so many seconds.</summary>
    static DateTime Watch(Totals t, DateTime from, int seconds, string kind) { for (int n = 0; n <= seconds; n++) t.Look(from.AddSeconds(n), kind); return from.AddSeconds(seconds); }
    static string Say(Day d)
    {
        if (d == null) return "null";
        Func<double?, string> n = v => v == null ? "-" : v.Value.ToString("0.###E+0", CultureInfo.InvariantCulture);
        return d.Date.ToString("MM-dd", CultureInfo.InvariantCulture) + " q" + Math.Round(d.QiSeconds, 1).ToString(CultureInfo.InvariantCulture) + " p" + Math.Round(d.PhysiqueSeconds, 1).ToString(CultureInfo.InvariantCulture) + " w" + Math.Round(d.WatchSeconds, 1).ToString(CultureInfo.InvariantCulture)
            + " " + d.Stops + "/" + d.Restarts + "/" + d.Pills + "/" + d.Brews + "/" + d.Rewards + " " + n(d.QiFirst) + ">" + n(d.QiLast) + "=" + n(d.QiGained) + " " + n(d.PhysiqueFirst) + ">" + n(d.PhysiqueLast) + "=" + n(d.PhysiqueGained) + (d.Sent ? " sent" : "");
    }
    const string Nothing = " q0 p0 w0 0/0/0/0/0 ->-=- ->-=-";

    static void Days()
    {
        Totals t = new Totals(null); Is(Say(t.Of(Noon)), "12-27" + Nothing, "a day without anything"); Is(t.Of(Noon).Date, Noon.Date, "the day alone, without a time");
        DateTime at = Watch(t, Noon, 60, "Qi"); Is(Say(t.Of(at)), "12-27 q60 p0 w60 0/0/0/0/0 ->-=- ->-=-", "a minute of Qi");
        at = Watch(t, at, 30, "Physique"); at = Watch(t, at, 20, null); Is(Say(t.Of(at)), "12-27 q60 p30 w110 0/0/0/0/0 ->-=- ->-=-", "then Physique, then nothing");
        t.Look(at.AddSeconds(5), "Luck"); Is(Say(t.Of(at)), "12-27 q60 p30 w115 0/0/0/0/0 ->-=- ->-=-", "an unknown kind trains nothing");

        // Gaps: a slow PC counts, one that slept does not. A clock that is set back takes nothing away.
        t = new Totals(null); t.Look(Noon, "Qi"); Is(t.Of(Noon).WatchSeconds, 0.0, "the first look has no time before it");
        t.Look(Noon.AddSeconds(10), "Qi"); Is(t.Of(Noon).QiSeconds, 10.0, "ten seconds still count"); t.Look(Noon.AddSeconds(20.1), "Qi"); Is(t.Of(Noon).QiSeconds, 10.0, "a longer gap does not");
        t.Look(Noon.AddHours(3), "Qi"); t.Look(Noon.AddHours(3).AddSeconds(1), "Qi"); Is(t.Of(Noon).QiSeconds, 11.0, "after a long sleep it goes on");
        t.Look(Noon.AddHours(2), "Qi"); Is(t.Of(Noon).QiSeconds, 11.0, "a clock that goes back"); t.Look(Noon.AddHours(2).AddSeconds(2), "Qi"); Is(t.Of(Noon).QiSeconds, 13.0, "and goes on from there");

        // Over midnight.
        t = new Totals(null); t.Look(Midnight.AddSeconds(-3), "Physique"); t.Look(Midnight.AddSeconds(5), "Physique");
        Is(Say(t.Of(Noon)), "12-27 q0 p3 w3 0/0/0/0/0 ->-=- ->-=-", "before midnight"); Is(Say(t.Of(Midnight)), "12-28 q0 p5 w5 0/0/0/0/0 ->-=- ->-=-", "after midnight");
        t = new Totals(null); t.Look(Midnight.AddSeconds(-2), "Qi"); t.Look(Midnight, "Qi"); Is(t.Of(Noon).QiSeconds + "," + t.Of(Midnight).QiSeconds, "2,0", "a look at midnight itself");
        t = new Totals(null); t.Look(Midnight.AddSeconds(-6), "Qi"); t.Look(Midnight.AddSeconds(6), "Qi"); Is(t.Of(Noon).QiSeconds + "," + t.Of(Midnight).QiSeconds, "0,0", "a gap over midnight");
        t = new Totals(null); Watch(t, Midnight.AddSeconds(-100.5), 200, "Qi"); Is(t.Of(Noon).QiSeconds + "," + t.Of(Midnight).QiSeconds, "100.5,99.5", "no second is lost");

        // Counts.
        t = new Totals(null); t.Stopped(Noon); t.Stopped(Noon); t.Restarted(Noon); t.Took(Noon, 3); t.Took(Noon, 2); t.Took(Noon, 0); t.Took(Noon, -4); t.Brewed(Noon, 2); t.Brewed(Noon, -1); t.Claimed(Noon, 1); t.Claimed(Noon, 0); t.Stopped(Midnight);
        Is(Say(t.Of(Noon)), "12-27 q0 p0 w0 2/1/5/2/1 ->-=- ->-=-", "counts"); Is(Say(t.Of(Midnight)), "12-28 q0 p0 w0 1/0/0/0/0 ->-=- ->-=-", "counts of the next day");
        Day copy = t.Of(Noon); copy.Stops = 99; Is(t.Of(Noon).Stops, 2, "what is given out is a copy"); t.Last(Noon, 1)[0].Stops = 99; Is(t.Of(Noon).Stops, 2, "in the list as well");

        Is(string.Join(" ", t.Last(Midnight, 4).Select(d => d.Date.ToString("MM-dd") + ":" + d.Stops)), "12-25:0 12-26:0 12-27:2 12-28:1", "the last days, the oldest first, with the empty ones");
        Is(t.Last(Midnight, 0).Length + "," + t.Last(Midnight, -3).Length + "," + t.Last(Noon, 1).Length, "0,0,1", "no days, and one"); Is(t.Last(Noon.AddYears(1), 7).Sum(d => d.Stops), 0, "much later");
    }

    static void Values()
    {
        Totals t = new Totals(null); t.Profile(Noon, null, null); Is(Say(t.Of(Noon)), "12-27" + Nothing, "nothing was read");
        t.Profile(Noon, 22e27, 7.4e27); Is(Say(t.Of(Noon)), "12-27 q0 p0 w0 0/0/0/0/0 2.2E+28>2.2E+28=- 7.4E+27>7.4E+27=-", "seen once: the gain is not known");
        t.Profile(Noon, null, 7.6e27); t.Profile(Noon, 22e27, 8.1e27); Is(Say(t.Of(Noon)), "12-27 q0 p0 w0 0/0/0/0/0 2.2E+28>2.2E+28=0E+0 7.4E+27>8.1E+27=7E+26", "last less first");
        // A rebirth takes the value away. What came before and after it counts.
        t.Profile(Noon, 3e27, 8.1e27); t.Profile(Noon, 5e27, 8.2e27); Is(Say(t.Of(Noon)), "12-27 q0 p0 w0 0/0/0/0/0 2.2E+28>5E+27=2E+27 7.4E+27>8.2E+27=8E+26", "after a value fell");
        t = new Totals(null); foreach (double v in new[] { 100.0, 150, 0, 30, 10, 11 }) t.Profile(Noon, v, null); Is(t.Of(Noon).QiGained, 81.0, "falls twice"); Is(t.Of(Noon).PhysiqueGained, null, "the other is not known");
        t.Profile(Noon, double.NaN, double.PositiveInfinity); t.Profile(Noon, -5, -1); Is(t.Of(Noon).QiLast + "," + t.Of(Noon).PhysiqueLast, "11,", "no real numbers");
        t.Profile(Midnight, 20, null); Is(t.Of(Midnight).QiFirst + "," + t.Of(Midnight).QiGained, "20,", "a new day begins anew");
    }

    static string folder;
    static string Fresh() { return Path.Combine(folder, Guid.NewGuid().ToString("N") + ".txt"); }

    static void Files()
    {
        string f = Fresh(); Totals t = new Totals(f); Is(Say(t.Of(Noon)), "12-27" + Nothing, "no file yet"); Is(File.Exists(f), false, "looking makes no file");
        DateTime at = Watch(t, Noon, 30, "Qi"); t.Took(at, 4); t.Brewed(at, 1); t.Claimed(at, 2); t.Profile(at, 22e27, 7.4e27); t.Profile(at, 22.123456789e27, 8.1e27); t.Stopped(at);
        string now = Say(t.Of(at)); Is(Say(new Totals(f).Of(at)), now, "a stop is saved at once"); Is(new Totals(f).Of(at).QiLast, 22.123456789e27, "no digit is lost");
        t.Restarted(at); Is(new Totals(f).Of(at).Restarts, 0, "other things wait"); t.Look(at.AddSeconds(5), "Qi"); Is(new Totals(f).Of(at).Restarts, 0, "still"); Watch(t, at.AddSeconds(5), 60, "Qi"); Is(new Totals(f).Of(at).Restarts, 1, "at most a minute");
        t.Took(at.AddSeconds(70), 1); Is(new Totals(f).Of(at).Pills, 4, "waits again"); t.Save(); Is(Say(new Totals(f).Of(at)), Say(t.Of(at)), "saved when asked");
        string[] lines = File.ReadAllLines(f); Is(lines.Count(l => l.StartsWith("2026-12-27 ")), 1, "one line for a day"); Is(Directory.GetFiles(folder).Length, 1, "nothing else is left lying around");
        DateTime wrote = File.GetLastWriteTimeUtc(f); Thread.Sleep(30); t.Save(); Is(File.GetLastWriteTimeUtc(f), wrote, "nothing new, nothing written");

        // How often it writes while it only watches.
        f = Fresh(); t = new Totals(f); int writes = 0; wrote = DateTime.MinValue;
        for (int n = 0; n < 600; n++) { t.Look(Noon.AddSeconds(n), "Qi"); if (File.Exists(f)) { DateTime w = new FileInfo(f).LastWriteTimeUtc; string s = File.ReadAllText(f); if (s != last) { writes++; last = s; } } }
        Is(writes >= 9 && writes <= 11, true, "ten minutes, about ten times: " + writes);

        // A folder that is not there yet, and one that cannot be.
        f = Path.Combine(folder, "new", "deep", "days.txt"); t = new Totals(f); t.Stopped(Noon); Is(new Totals(f).Of(Noon).Stops, 1, "makes its folder");
        t = new Totals(folder); t.Stopped(Noon); t.Save(); Is(t.Of(Noon).Stops, 1, "a folder in place of the file"); t = new Totals("Z:\\?*|<\0"); t.Stopped(Noon); t.Save(); Is(t.Of(Noon).Stops, 1, "a name that cannot be"); t = new Totals(""); t.Stopped(Noon); Is(t.Of(Noon).Stops, 1, "no name");

        // Broken lines are skipped, the others stay.
        f = Fresh(); t = new Totals(f); t.Stopped(Noon); t.Stopped(Noon.AddDays(-1)); t.Took(Noon, 7); t.Save(); string whole = File.ReadAllText(f), line = File.ReadAllLines(f).First(l => l.StartsWith("2026-12-27"));
        foreach (string evil in new[] { "garbage", "2026-12-26", "2026-13-45 qi=1", line.Replace("12-27", "12-25").Replace("stops=1", "stops=x"), line.Replace("12-27", "12-25").Replace("stops=1", "stops=-1"), line.Replace("12-27", "12-25").Replace("qi=0", "qi=NaN"), line.Replace("12-27", "12-25").Replace("qi=0", "qi=1E+99"), line.Replace("12-27", "12-25").Substring(0, 25), "\0\0\0\0", "", new string('x', 100000) })
        {
            File.WriteAllText(f, evil + "\r\n" + whole + evil); t = new Totals(f);
            Is(t.Of(Noon).Stops + "," + t.Of(Noon).Pills + "," + t.Of(Noon.AddDays(-1)).Stops + "," + Say(t.Of(Noon.AddDays(-2))), "1,7,1,12-25" + Nothing, "a broken line: " + (evil.Length > 40 ? evil.Substring(0, 40) : evil).Replace("\0", "0"));
        }
        byte[] noise = new byte[5000]; new Random(5).NextBytes(noise); File.WriteAllBytes(f, noise); t = new Totals(f); Is(Say(t.Of(Noon)), "12-27" + Nothing, "a broken file"); t.Stopped(Noon); Is(new Totals(f).Of(Noon).Stops, 1, "and it works again");
        File.WriteAllText(f, ""); Is(Say(new Totals(f).Of(Noon)), "12-27" + Nothing, "an empty file");
        // A program for backups can hold the file for a moment. What was in it must not get lost.
        f = Fresh(); t = new Totals(f); t.Stopped(Noon.AddDays(-1)); using (new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.None)) { t = new Totals(f); t.Stopped(Noon); Is(t.Of(Noon).Stops, 1, "a file that is held"); }
        t.Stopped(Noon); t = new Totals(f); Is(t.Of(Noon).Stops + "," + t.Of(Noon.AddDays(-1)).Stops, "2,1", "the old days are still there after it");
        f = Fresh(); t = new Totals(f); t.Took(Noon, 2); t.Profile(Noon, 5, null); t.Profile(Noon, 7, 3); t.Stopped(Noon); using (new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.None)) { t = new Totals(f); t.Profile(Noon, 8, null); t.Profile(Noon, 10, null); t.Stopped(Noon); }
        t.Stopped(Noon); Is(Say(new Totals(f).Of(Noon)), "12-27 q0 p0 w0 3/0/2/0/0 5E+0>1E+1=5E+0 3E+0>3E+0=-", "both parts of the same day");

        // Sixty days are kept.
        f = Fresh(); t = new Totals(f); for (int n = 0; n < 100; n++) t.Stopped(Noon.AddDays(n)); t = new Totals(f); Is(t.Last(Noon.AddDays(99), 100).Count(d => d.Stops > 0) + "," + t.Last(Noon.AddDays(99), 60).Count(d => d.Stops > 0), "60,60", "sixty days");
        // The same with other habits of writing numbers and dates.
        CultureInfo usual = Thread.CurrentThread.CurrentCulture;
        foreach (string name in new[] { "de-DE", "ar-SA", "th-TH", "fa-IR" })
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo(name); f = Fresh(); t = new Totals(f); t.Look(Noon, "Qi"); t.Look(Noon.AddSeconds(1.5), "Qi"); t.Profile(Noon, 1.5e27, 2.5e27); t.Stopped(Noon); string s = File.ReadAllText(f);
            Is(s.Contains("2026-12-27 qi=1.5 ") && s.Contains("1.5E+27"), true, "the same file in " + name); Is(Say(new Totals(f).Of(Noon)), Say(t.Of(Noon)), "read in " + name);
        }
        Thread.CurrentThread.CurrentCulture = usual;

        // Many threads at once.
        f = Fresh(); t = new Totals(f); Thread[] all = Enumerable.Range(0, 8).Select(k => new Thread(() => { for (int n = 0; n < 500; n++) { t.Took(Noon, 1); t.Of(Noon); if (n % 100 == 0) { t.Stopped(Noon); t.Last(Noon, 9); t.Finished(Noon); } } })).ToArray();
        foreach (Thread one in all) one.Start(); foreach (Thread one in all) one.Join(); t.Save(); Is(new Totals(f).Of(Noon).Pills + "," + new Totals(f).Of(Noon).Stops, "4000,40", "eight threads");
    }
    static string last;

    static void Finished()
    {
        string f = Fresh(); Totals t = new Totals(f); Is(t.Finished(Noon), null, "nothing at all"); Watch(t, Noon, 300, "Qi"); Is(t.Finished(Noon.AddHours(5)), null, "today is not finished"); t.Save();
        Is(Say(t.Finished(Midnight)), "12-27 q300 p0 w300 0/0/0/0/0 ->-=- ->-=-", "at midnight"); Is(t.Finished(Midnight.AddSeconds(1)) != null, true, "until it was sent");
        // The app was closed at midnight.
        t = new Totals(f); Day d = t.Finished(Midnight.AddHours(9)); Is(d != null, true, "after a restart"); t.Sent(d); Is(t.Finished(Midnight.AddHours(9)), null, "only once"); Is(new Totals(f).Finished(Midnight.AddHours(9)), null, "also after the next restart"); Is(new Totals(f).Of(Noon).Sent, true, "it knows that it was sent"); Is(d.Sent, false, "the copy stays as it was");
        t.Sent(null); t.Sent(new Day { Date = Noon.AddDays(-30) }); Is(t.Finished(Midnight), null, "nonsense does no harm");

        // How old it may be.
        foreach (int days in new[] { 1, 2, 3, 10 }) { t = new Totals(null); t.Stopped(Noon); Is(t.Finished(Noon.AddDays(days)) != null, days < 3, days + " days later"); Is(t.Of(Noon).Sent, days > 2, "marked, " + days + " days later"); }
        t = new Totals(null); t.Stopped(Noon.AddDays(-1)); t.Stopped(Noon); d = t.Finished(Midnight); Is(d.Date, Noon.Date, "the newest one first"); t.Sent(d); d = t.Finished(Midnight); Is(d == null ? (DateTime?)null : d.Date, Noon.Date.AddDays(-1), "then the one before");
        t = new Totals(null); t.Stopped(Noon.AddDays(3)); Is(t.Finished(Noon), null, "a day that is still to come, when the clock was wrong");
        // Some seconds after midnight are nothing to talk about.
        t = new Totals(null); Watch(t, Noon, 40, "Qi"); Is(t.Finished(Midnight), null, "less than a minute"); t = new Totals(null); Watch(t, Noon, 90, null); Is(t.Finished(Midnight) != null, true, "watched, but nothing was trained");
        t = new Totals(null); t.Profile(Noon, 5, 5); Is(t.Finished(Midnight), null, "a look at the profile alone"); t.Profile(Noon, 6, 5); Is(t.Finished(Midnight) != null, true, "a gain");
    }

    static void Shorts()
    {
        foreach (string[] one in new[] { new[] { "1.3e27", "1.3Oc" }, new[] { "459.9e21", "459.9Sx" }, new[] { "12.5e9", "12.5B" }, new[] { "4e27", "4Oc" }, new[] { "22e27", "22Oc" }, new[] { "220e27", "220Oc" }, new[] { "0", "0" }, new[] { "0.01", "0" }, new[] { "7", "7" }, new[] { "999", "999" }, new[] { "1000", "1K" }, new[] { "1049", "1K" }, new[] { "1050", "1.1K" },
            new[] { "999949", "999.9K" }, new[] { "999950", "1M" }, new[] { "3e12", "3T" }, new[] { "3.2e15", "3.2Qa" }, new[] { "3e18", "3Qi" }, new[] { "3e24", "3Sp" }, new[] { "3e30", "3No" }, new[] { "3e33", "3Dc" }, new[] { "5e36", "5000Dc" }, new[] { "-1.3e27", "-1.3Oc" } })
            Is(ProfileReader.Short(double.Parse(one[0], CultureInfo.InvariantCulture)), one[1], "short " + one[0]);
        Is(ProfileReader.Short(8.1e27 - 7.4e27), "700Sp", "a difference"); Is(ProfileReader.Short(double.NaN) + ProfileReader.Short(double.PositiveInfinity), "??", "no number");
        CultureInfo usual = Thread.CurrentThread.CurrentCulture; Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE"); Is(ProfileReader.Short(1.3e27), "1.3Oc", "in German"); Thread.CurrentThread.CurrentCulture = usual;
    }

    static string Folder { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "profile"); } }
    static string Short(double? n) { return n == null ? "null" : ProfileReader.Short(n.Value); }
    static string Read(Reader reader, Bitmap b) { double? qi, physique; bool both = ProfileReader.Read(reader, b, out qi, out physique); string s = Short(qi) + " " + Short(physique); return both == (qi != null && physique != null) ? s : s + " but says " + both; }
    static Bitmap Sized(Image from, double scale)
    {
        Bitmap b = new Bitmap((int)Math.Round(from.Width * scale), (int)Math.Round(from.Height * scale), PixelFormat.Format24bppRgb);
        using (Graphics g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(from, new Rectangle(0, 0, b.Width, b.Height), 0, 0, from.Width, from.Height, GraphicsUnit.Pixel); }
        return b;
    }
    /// <summary>The capital O of the game looks like a zero to the reader: "220c" is 22 Oc.</summary>
    static readonly string[] Truth = { "22Oc 8.1Oc", "22Oc 7.4Oc", "22Oc 7.4Oc", "22Oc 7.4Oc", "22Oc 7.4Oc", "22Oc 7.4Oc", "22Oc 7.6Oc", "22Oc 7.6Oc", "22Oc 7.6Oc" };

    static void Pictures(Reader reader, params double[] sizes)
    {
        if (!Directory.Exists(Folder)) { Is("no pictures", "pictures", "test/profile"); return; }
        long ms = 0;
        for (int n = 1; n <= Truth.Length; n++) using (Bitmap b = new Bitmap(Path.Combine(Folder, "profile" + n + ".jpg"))) { Stopwatch w = Stopwatch.StartNew(); string got = Read(reader, b); ms += w.ElapsedMilliseconds; Is(got, Truth[n - 1], "profile" + n); }
        Console.WriteLine("profile: " + ms / Truth.Length + " ms each");
        // Other sizes: a number may be missing in a small window, but never be wrong.
        int right = 0, missing = 0;
        foreach (double scale in sizes) for (int n = 1; n <= Truth.Length; n++) using (Bitmap raw = new Bitmap(Path.Combine(Folder, "profile" + n + ".jpg"))) using (Bitmap b = Sized(raw, scale))
        {
            string[] got = Read(reader, b).Split(' '), want = Truth[n - 1].Split(' ');
            for (int k = 0; k < 2; k++) if (got[k] == want[k]) right++; else if (got[k] == "null") { missing++; if (loud) Console.WriteLine("   not read: profile" + n + " x" + scale + " " + want[k]); } else Is(got[k], want[k], "profile" + n + " x" + scale);
        }
        Console.WriteLine("other sizes: " + right + " right, " + missing + " not read"); Is(right > 7 * missing, true, "most of them are read");
    }

    static readonly string[] Endings = { "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };
    /// <summary>What must come out for a written number. One without an ending is never believed: its letter may be lost.</summary>
    static string Shown(string number)
    {
        string end = new string(number.SkipWhile(c => !char.IsLetter(c)).ToArray()); if (end == "") return "null";
        return ProfileReader.Short(double.Parse(number.Substring(0, number.Length - end.Length) + "E" + 3 * (1 + Array.IndexOf(Endings, end)), CultureInfo.InvariantCulture));
    }
    /// <summary>Other numbers, written into a real picture. The letters are only like those of the game.</summary>
    static void Written(Reader reader, IList<string[]> pairs, Func<double> scale)
    {
        int right = 0, missing = 0;
        using (Bitmap raw = new Bitmap(Path.Combine(Folder, "profile1.jpg")))
            foreach (string[] pair in pairs) using (Bitmap b = Sized(raw, 1))
            {
                using (Graphics g = Graphics.FromImage(b)) using (Font font = new Font("Times New Roman", 27, FontStyle.Regular, GraphicsUnit.Pixel)) using (SolidBrush ground = new SolidBrush(b.GetPixel(290, 330)), ink = new SolidBrush(Color.FromArgb(20, 15, 10)))
                {
                    g.TextRenderingHint = TextRenderingHint.AntiAlias;
                    foreach (int k in new[] { 0, 1 }) { g.ResetTransform(); g.FillRectangle(ground, 156 + 237 * k, 315, 120, 30); g.TranslateTransform(160 + 237 * k, 314); g.ScaleTransform(.86f, 1); g.DrawString(pair[k], font, ink, 0, 0, StringFormat.GenericTypographic); }
                }
                double size = scale(); string[] got; using (Bitmap sized = Sized(b, size)) got = Read(reader, sized).Split(' ');
                foreach (int k in new[] { 0, 1 }) if (got[k] == Shown(pair[k])) right++; else if (got[k] == "null") { missing++; if (loud) Console.WriteLine("   not read: " + pair[k] + " x" + size); } else Is(got[k], pair[k], "written " + pair[k] + " x" + size);
            }
        Console.WriteLine("written: " + right + " right, " + missing + " not read"); Is(right > 3 * missing, true, "most of the written ones are read");
    }
    static void Written(Reader reader)
    {
        string[] n = { "1K", "950K", "12.5B", "125B", "1.2M", "105.1T", "220Oc", "2.2Oc", "74Oc", "100Oc", "10Oc", "8.1Dc", "22Dc", "3.3No", "459.9Sx", "55Sx", "88.8Sp", "1.1Qa", "6.7Qi", "999Oc", "1.25Oc", "30No", "5Sp", "9" };
        Written(reader, Enumerable.Range(0, n.Length / 2).Select(k => new[] { n[2 * k], n[2 * k + 1] }).ToArray(), () => 1);
    }
    static void Many(Reader reader, int count)
    {
        Pictures(reader, .6, .7, .75, .8, .9, 1.1, 1.25, 1.5, 1.75, 2); Random dice = new Random(count);
        Func<string> any = () => { int digits = dice.Next(3), first = dice.Next(1, 10); return (digits == 0 ? first + "" : digits == 1 ? first + "" + dice.Next(10) : first + "" + dice.Next(10) + dice.Next(10)) + (dice.Next(3) > 0 ? "." + dice.Next(1, 10) : "") + Endings[dice.Next(3) == 0 ? 8 : dice.Next(11)]; };
        Written(reader, Enumerable.Range(0, count).Select(k => new[] { any(), any() }).ToArray(), () => dice.Next(70, 160) / 100.0);
    }
    static bool loud;

    static void Unsure(Reader reader)
    {
        using (Bitmap b = new Bitmap(650, 920)) Is(Read(reader, b), "null null", "a black picture"); using (Bitmap b = new Bitmap(20, 20)) Is(Read(reader, b), "null null", "a tiny one"); using (Bitmap b = new Bitmap(1, 1)) Is(Read(reader, b), "null null", "one point"); Is(Read(reader, null), "null null", "no picture");
        using (Bitmap raw = new Bitmap(Path.Combine(Folder, "profile1.jpg")))
        {
            Func<Rectangle, string> without = r => { using (Bitmap b = Sized(raw, 1)) { using (Graphics g = Graphics.FromImage(b)) using (SolidBrush s = new SolidBrush(raw.GetPixel(290, 330))) g.FillRectangle(s, r); return Read(reader, b); } };
            Is(without(new Rectangle(100, 285, 200, 62)), "null 8.1Oc", "without the box of Qi: the multiplier is not taken"); Is(without(new Rectangle(156, 315, 120, 30)), "null 8.1Oc", "without the number of Qi");
            Is(without(new Rectangle(156, 288, 60, 25)), "null 8.1Oc", "a box that does not say Qi"); Is(without(new Rectangle(395, 315, 120, 30)), "22Oc null", "without the number of Physique"); Is(without(new Rectangle(100, 285, 445, 215)), "null null", "without any box");
            // Something lies over the end of the number, over its beginning or over the dot.
            foreach (int x in new[] { 186, 200, 206 }) Is(without(new Rectangle(x, 315, 60, 30)).Split(' ')[0], "null", "the end is hidden at " + x);
            string half = without(new Rectangle(395, 315, 20, 30)).Split(' ')[1]; Is(half, "null", "the beginning is hidden");
        }
    }

    static Day Full() { return new Day { Date = new DateTime(2026, 12, 27), PhysiqueSeconds = 5 * 3600 + 12 * 60 + 40, QiSeconds = 3780, WatchSeconds = 7 * 3600, Stops = 3, Restarts = 3, Pills = 7, Brews = 2, Rewards = 1, QiFirst = 18e27, QiLast = 22e27, QiGained = 4e27, PhysiqueFirst = 6.8e27, PhysiqueLast = 8.1e27, PhysiqueGained = 1.3e27 }; }
    static string Card(Day d) { IDictionary card = Whole(d); return (string)card["title"] + " / " + ((string)card["description"]).Replace("\n", " / "); }
    static IDictionary Whole(Day d)
    {
        string body = TotalsCard.Body(d, new DateTime(2026, 12, 28, 0, 0, 5, DateTimeKind.Utc)); IDictionary all = (IDictionary)new JavaScriptSerializer().DeserializeObject(body), pings = (IDictionary)all["allowed_mentions"];
        if (((object[])pings["parse"]).Length > 0 || pings.Count > 1 || all.Contains("content") || (string)all["username"] != "Dao Protector") Is("a ping", "none", "nobody is pinged");
        IDictionary with = (IDictionary)((object[])((IDictionary)new JavaScriptSerializer().DeserializeObject(Cultivation.Webhook.WithPicture(body, "Small line")))["embeds"])[0]; if (!with.Contains("image")) Is("no picture", "a picture", "works with a picture");
        object[] embeds = (object[])all["embeds"]; if (embeds.Length != 1) Is(embeds.Length, 1, "one card"); return (IDictionary)embeds[0];
    }

    static void Cards()
    {
        Is(Card(Full()), "📅 Your Day: December 27 / **Trained:** Physique 5 h 12 min, Qi 1 h 03 min / **Gained:** Physique +1.3Oc, Qi +4Oc / **Pills Taken:** 7 / **Stops:** 3, started again 3 times / **Brews:** 2 / **Rewards Claimed:** 1", "a whole day");
        Is(Whole(Full())["timestamp"], "2026-12-28T00:00:05Z", "when it was sent");
        Day d = Full(); d.Brews = d.Rewards = d.Pills = d.Stops = d.Restarts = 0; d.QiGained = d.PhysiqueGained = null; d.PhysiqueSeconds = 0; Is(Card(d), "📅 Your Day: December 27 / **Trained:** Qi 1 h 03 min / **Pills Taken:** none / **Stops:** none", "a quiet day");
        d.Stops = 1; Is(Card(d).EndsWith("**Stops:** 1, not started again"), true, "not started again"); d.Restarts = 1; Is(Card(d).EndsWith("**Stops:** 1, started again 1 time"), true, "one time");
        d = Full(); d.QiGained = 0; Is(Card(d).Contains("**Gained:** Physique +1.3Oc / "), true, "no gain is not told"); d.PhysiqueGained = 0; Is(Card(d).Contains("Gained"), false, "none at all"); d.QiSeconds = 7 * 3600; Is(Card(d).Contains("**Trained:** Qi 7 h 00 min, Physique 5 h 12 min"), true, "the longer one first");
        d.QiSeconds = d.PhysiqueSeconds = 0; Is(Card(d).Contains("**Trained:** nothing in 7 h 00 min"), true, "watched only"); d.WatchSeconds = 0; Is(Card(d).Contains("**Trained:** nothing / "), true, "not even that"); d.QiSeconds = 59; d.PhysiqueSeconds = 24 * 3600; Is(Card(d).Contains("**Trained:** Physique 24 h 00 min / "), true, "some seconds are not told"); d.PhysiqueSeconds = 0; Is(Card(d).Contains("**Trained:** Qi under 1 min / "), true, "unless there is nothing else");
        Is(Card(new Day { Date = new DateTime(2026, 1, 5) }).StartsWith("📅 Your Day: January 5 / "), true, "one digit"); Card(new Day());
        CultureInfo usual = Thread.CurrentThread.CurrentCulture; string plain = Card(Full()); foreach (string name in new[] { "de-DE", "ar-SA", "th-TH" }) { Thread.CurrentThread.CurrentCulture = new CultureInfo(name); Is(Card(Full()), plain, "the same card in " + name); } Thread.CurrentThread.CurrentCulture = usual;
    }

    static int Main(string[] a)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        if (a.Length > 1 && a[0] == "read") { using (Bitmap b = new Bitmap(a[1])) Console.WriteLine(Read(new Reader(), b)); return 0; }
        if (a.Length > 0 && a[0] == "card") { Console.WriteLine(TotalsCard.Body(Full(), DateTime.Now)); return 0; }
        if (a.Length > 0 && a[0] == "many") { loud = true; Many(new Reader(), a.Length > 1 ? int.Parse(a[1]) : 100); Console.WriteLine(good + " good, " + bad + " bad"); return bad == 0 ? 0 : 1; }
        folder = Path.Combine(Path.GetTempPath(), "TotalsTest" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(folder);
        try { Days(); Values(); Files(); Finished(); } finally { Directory.Delete(folder, true); }
        Shorts(); Cards(); Reader reader = new Reader(); Pictures(reader, .75); Written(reader); Unsure(reader);
        Console.WriteLine(good + " good, " + bad + " bad");
        return bad == 0 ? 0 : 1;
    }
}
