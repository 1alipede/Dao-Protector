using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Cultivation;

/// <summary>The free rewards: when to look, what the pictures say, and the whole way in a pretend game. Touches no real game and sends nothing.
/// Without a word it checks the clock. "pictures", "pictures65", "pictures80", "pictures125", "way", "size65", "size80", "size125", "scale80", "scale100", "scale120", "stops1", "stops2", "small65", "small80", "odd1" to "odd5" and "time" are the other parts. "show [folder]" saves pictures of the pretend game.</summary>
class RewardTest
{
    static int bad, good;
    static void Is(object got, object want, string what)
    {
        if (Equals(got, want)) { good++; return; }
        bad++; Console.WriteLine("FAIL " + what + ": got " + got + ", want " + want);
    }

    /// <summary>Reads each picture only once, for a test that shows the same ones over and over. `Spent`: how long the reader worked.</summary>
    class Quick : Reader
    {
        readonly Dictionary<string, List<Word>> known = new Dictionary<string, List<Word>>(); public bool Forget; public Stopwatch Spent = new Stopwatch(); public int Times;
        public override List<Word> Words(Bitmap b)
        {
            if (Forget) { Spent.Start(); List<Word> all = base.Words(b); Spent.Stop(); Times++; return all; }
            BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); byte[] c = new byte[4 * b.Width * b.Height]; Marshal.Copy(d.Scan0, c, 0, c.Length); b.UnlockBits(d);
            string key = b.Size.ToString(); using (MD5 sum = MD5.Create()) key += Convert.ToBase64String(sum.ComputeHash(c)); List<Word> w; if (!known.TryGetValue(key, out w)) known[key] = w = base.Words(b);
            return w.Select(x => new Word { Text = x.Text, At = x.At }).ToList();
        }
    }
    static readonly Quick R = new Quick();

    // The clock.
    static DateTime At(int day, int hour, int minute, int second = 0) { return new DateTime(2026, 12, day, hour, minute, second, DateTimeKind.Utc).ToLocalTime(); }
    static RewardVisit V(int day, string took, double played, bool playtime, TimeSpan? resets = null) { RewardVisit v = new RewardVisit { Opened = true, Daily = true, Day = day, Playtime = playtime, Played = TimeSpan.FromHours(played), Resets = resets }; if (took != "") v.Took.AddRange(took.Split(',')); return v; }
    static void Clock()
    {
        DateTime d = At(27, 4, 0); Rewards r = new Rewards(); Is(r.Due(d, true) || r.On || r.Words(d) != "", false, "off at first"); r.Set(true); Is(r.On && r.Due(d, true), true, "looks soon"); Is(r.Due(d, false), false, "not while someone types"); Is(r.Words(d), "WAITING", "waits"); Is(r.Memory, "", "nothing known yet");
        r.Played(d); Is(r.Due(d.AddSeconds(9), true), false, "not right after playing"); Is(r.Due(d.AddSeconds(11), true), true, "but a moment later");
        string s = r.Done(d, V(1, "5 min,10 min", .75, false)); long at = 1798329600 + 6 * 3600 + 16 * 60, reset = 1798329600 + 24 * 3600;
        Is(s != null && s.Contains("🎁 Rewards Claimed") && s.Contains("**Daily:** Day 1\\n**Playtime:** 5 min, 10 min\\n**Next:** the other playtime rewards, <t:" + at + ":t> (<t:" + at + ":R>)\\n**New rewards:** <t:" + reset + ":t> (<t:" + reset + ":R>)") && !s.Contains("<@"), true, "the message: " + s);
        Is(r.Due(d.AddMinutes(135), true), false, "not before three hours of play can be reached"); Is(r.Due(d.AddMinutes(136), true), true, "then again"); Is(r.Words(d), "NEXT IN 2:16", "how long"); Is(r.Words(d.AddMinutes(75.5)), "NEXT IN 1:01", "and later"); Is(r.Words(d.AddHours(3)), "WAITING", "then it waits for a quiet moment");
        Is(r.Memory, "2026-12-27 daily next 2026-12-27T06:16:00Z", "to remember"); Rewards o = new Rewards { Memory = r.Memory }; o.Set(true); Is(o.Due(d.AddMinutes(135), true), false, "remembered after a restart"); Is(o.Due(d.AddMinutes(136), true), true, "and when to look"); Is(o.Memory, r.Memory, "the same line");
        r.Set(false); Is(r.Words(d) + r.Due(d.AddHours(3), true), "False", "off"); r.Set(true); Is(r.Due(d.AddMinutes(20), true), false, "off and on forgets nothing"); Is(r.Words(d), "NEXT IN 2:16", "not even the time");
        s = r.Done(d.AddMinutes(136), V(0, "3 hours", 3.02, true)); Is(s != null && s.Contains("\"description\":\"**Playtime:** 3 hours\\n**New rewards:**"), true, "the last one: " + s); Is(r.Words(d.AddMinutes(137)), "ALL CLAIMED", "all"); Is(r.Memory, "2026-12-27 daily playtime", "to remember");
        for (int n = 3; n < 20; n++) Is(r.Due(d.AddHours(n), true), false, "nothing more that day, after " + n + " hours"); r.Set(false); r.Set(true); Is(r.Due(d.AddHours(8), true), false, "also after off and on"); o = new Rewards { Memory = r.Memory }; o.Set(true); Is(o.Due(d.AddHours(8), true) + o.Words(d.AddHours(8)), "FalseALL CLAIMED", "and after a restart");
        Is(o.Due(At(28, 0, 0, 5), true), false, "not in the very second of the reset"); Is(o.Due(At(28, 0, 0, 21), true), true, "but soon after it"); Is(o.Words(At(28, 0, 0, 21)) + o.Memory, "WAITING", "a new day");
        Is(o.Done(At(28, 0, 1), V(2, "", .01, false)) != null, true, "Day 2"); Is(o.Words(At(28, 0, 1)), "NEXT IN 3:01", "after three hours"); Is(o.Due(At(28, 3, 0), true) + " " + o.Due(At(28, 3, 2), true), "False True", "one visit then");
        // Not so long any more: the reset comes first.
        r = new Rewards(); r.Set(true); s = r.Done(At(27, 22, 30), V(0, "5 min", .1, false)); Is(s != null && !s.Contains("**Next:**"), true, "three hours are not reached today: " + s); Is(r.Words(At(27, 22, 30)), "NEXT IN 1:31", "so the reset is next"); Is(r.Due(At(27, 23, 59), true) + " " + r.Due(At(28, 0, 1), true), "False True", "and not before it");
        r = new Rewards(); r.Set(true); Is(r.Done(d, V(0, "", 2.99, false)), null, "nothing claimed, nothing said"); Is(r.Due(d.AddMinutes(4), true) + " " + r.Due(d.AddMinutes(5), true), "False True", "never sooner than five minutes");
        // The user comes back.
        r = new Rewards(); r.Set(true); r.Later(d); Is(r.Due(d.AddSeconds(59), true) + " " + r.Due(d.AddMinutes(1), true), "False True", "the user came back: in a minute"); r.Later(d); Is(r.Due(d.AddMinutes(1), true), true, "again"); r.Later(d); Is(r.Due(d.AddMinutes(29), true) + " " + r.Due(d.AddMinutes(30), true), "False True", "the third time in half an hour"); r.Later(d); Is(r.Due(d.AddMinutes(1), true), true, "and from the start"); r.Later(d); r.Later(d); r.Set(false); r.Set(true); Is(r.Due(d, true), true, "off and on looks at once");
        // What cannot be read.
        foreach (RewardVisit none in new[] { null, new RewardVisit() })
        {
            r = new Rewards(); r.Set(true); Is(r.Done(d, none), null, "not read"); Is(r.Words(d), "CANNOT READ", "says so"); Is(r.Due(d.AddMinutes(9), true) + " " + r.Due(d.AddMinutes(10), true), "False True", "again in ten minutes"); r.Done(d, none); Is(r.Due(d.AddMinutes(10), true), true, "twice"); r.Done(d, none); Is(r.Due(d.AddMinutes(59), true) + " " + r.Due(d.AddMinutes(60), true), "False True", "then every hour"); r.Done(d, none); Is(r.Due(d.AddMinutes(59), true), false, "from then on"); Is(r.Due(At(28, 0, 1), true), true, "a new day starts from the beginning"); Is(r.Words(At(28, 0, 1)), "WAITING", "with new hope");
        }
        r = new Rewards(); r.Set(true); r.Done(d, null); r.Set(false); r.Set(true); Is(r.Due(d, true) + r.Words(d), "TrueWAITING", "off and on after trouble looks at once");
        r = new Rewards(); r.Set(true); RewardVisit v = V(0, "5 min", 1, false); v.Daily = false; Is(r.Done(d, v) != null, true, "the daily could not be claimed, but another one"); Is(r.Due(d.AddMinutes(10), true), true, "again soon"); Is(r.Memory, "", "it is not remembered as claimed"); v = V(1, "", 1, false); v.Played = null; r.Done(d, v); Is(r.Due(d.AddMinutes(10), true), true, "nobody knows how long the user has played"); r.Done(d, V(0, "", 4, false)); Is(r.Due(d.AddMinutes(59), true), false, "one that cannot be claimed is not tried for ever"); Is(r.Memory, "2026-12-27 daily", "the daily is remembered");
        // The clock of this PC runs one minute ahead: there it is a new day already, in the game not yet.
        r = new Rewards { Memory = "2026-12-27 daily playtime" }; r.Set(true); DateTime early = At(28, 0, 0, 21); Is(r.Due(early, true), true, "early"); Is(r.Done(early, V(0, "", 24, true, TimeSpan.FromSeconds(39))), null, "all is claimed, but that is the old day"); Is(r.Memory, "", "so it is not remembered for the new one"); Is(r.Due(early.AddSeconds(60), true) + " " + r.Due(early.AddMinutes(3), true), "False True", "and looks again a little later"); r.Done(early.AddMinutes(3), V(2, "", 0, false, TimeSpan.FromMinutes(1437))); Is(r.Memory.StartsWith("2026-12-28 daily next"), true, "then the new one: " + r.Memory);
        r = new Rewards(); r.Set(true); v = V(0, "", 24, true); Is(r.Done(early, v) + r.Memory, "", "right after the reset, without the time of the game, nothing is believed"); Is(r.Due(early.AddMinutes(10), true), true, "but looked at again");
        // It runs behind: the game has a new day already.
        r = new Rewards(); r.Set(true); r.Done(At(27, 23, 58), V(2, "", 0, false, new TimeSpan(23, 59, 0))); Is(r.Memory.StartsWith("2026-12-28 daily next 2026-12-28T02:59"), true, "claimed for the next day: " + r.Memory); Is(r.Due(At(28, 0, 1), true), false, "the reset of the PC changes nothing then"); Is(r.Due(At(28, 3, 0), true), true, "only three hours of play do");
        // A misread time of the game is not believed.
        r = new Rewards(); r.Set(true); r.Done(d, V(1, "", 1, false, TimeSpan.FromHours(10))); Is(r.Memory.StartsWith("2026-12-27 daily"), true, "a misread time");
        foreach (string line in new[] { null, "", "x", "2026-12-27", "2026-13-40 daily", "2026-12-27 daily next", "2026-12-27 daily next soon", "2026-12-27 daily next 2027-05-01T00:00:00Z", "2026-12-27 daily\n", "2099-01-01 daily playtime", "2020-01-01 daily playtime" }) { r = new Rewards { Memory = line }; r.Set(true); Is(r.Due(d, true) + r.Memory, "True", "a line that is broken or of another day: " + line); }
        r = new Rewards { Memory = "2026-12-27 daily" }; r.Set(true); Is(r.Due(d, true), true, "only the daily is known: one look"); v = new RewardVisit { Opened = true, Daily = true, Day = -1 }; Is(RewardNote.Body(v, null, d).Contains("**Daily:** claimed\\n**New"), true, "a number that was not clear");
        Is(RewardNote.Body(V(0, "", 4, true), null, d), null, "no news, no message");
    }

    // The real pictures.
    static string Say(RewardPage p)
    {
        if (p == null) return "closed"; string s = p.Daily ? "daily" + (p.Claim != null ? " claim " + p.Day : "") + (p.Claimed ? " claimed " + p.Day : "") : p.Playtime ? "playtime" : "?";
        if (p.Playtime) s += " " + (p.Played == null ? "?" : p.Played.Value.ToString("hh\\:mm")) + " " + (p.Resets == null ? "?" : p.Resets.Value.ToString("hh\\:mm")) + (p.Rows == null ? " ?" : string.Concat(p.Rows.Select(r => ", " + r.Name + (r.Claim != null ? " claim" : r.Stamped ? " stamped" : r.Button ? " button" : " nothing")))); return s;
    }
    static Bitmap Sized(Bitmap from, double size) { Bitmap b = new Bitmap((int)(1920 * size), (int)(1040 * size), PixelFormat.Format32bppRgb); using (Graphics g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(from, new Rectangle(0, 0, b.Width, b.Height), 0, 0, from.Width, from.Height, GraphicsUnit.Pixel); } return b; }
    static void Pictures(double size)
    {
        string line = "playtime 04:03 19:56";
        Dictionary<string, string> want = new Dictionary<string, string> {
            { "journey-now", "closed" }, { "first", "daily claim 1" }, { "daily-ready", "daily claim 1" }, { "daily-claimed", "daily claimed 1" }, { "daily-claimed2", "daily claimed 1" },
            // A spark covers a word in some of them. Such a button is not pressed.
            { "play1", line + ", 5 min claim, 10 min claim, 15 min claim, 30 min *, 45 min *" }, { "claim1", line + ", 5 min claim, 10 min claim, 15 min claim, 30 min *, 45 min claim" }, { "claim2", line + ", 5 min stamped, 10 min claim, 15 min claim, 30 min *, 45 min claim" }, { "claim3", line + ", 5 min stamped, 10 min claim, 15 min claim, 30 min claim, 45 min claim" },
            { "scroll1", line + ", 15 min claim, 30 min claim, 45 min claim, 1 hour *, 90 min claim" }, { "scroll2", line + ", 45 min claim, 1 hour claim, 90 min claim, 2 hours claim, 3 hours claim" }, { "scroll3", line + ", 30 min claim, 45 min claim, 1 hour claim, 90 min claim, 2 hours claim" },
            // The first real visit. After the press on "3 hours" the list went up by one row.
            { "live/001-before", "closed" }, { "live/002-before", "closed" }, { "live/003-before", "closed" }, { "live/004-before", "playtime 04:30 19:29, 5 min stamped, 10 min claim, 15 min claim, 30 min claim, 45 min claim" }, { "live/005-before", "daily claimed 1" }, { "live/006-before", "playtime 04:30 19:28, 5 min stamped, 10 min claim, 15 min claim, 30 min claim, 45 min claim" },
            { "live/007-before", "playtime 04:30 19:28, 5 min stamped, 10 min stamped, 15 min claim, 30 min claim, 45 min claim" }, { "live/008-before", "playtime 04:30 19:28, 5 min stamped, 10 min stamped, 15 min stamped, 30 min claim, 45 min claim" }, { "live/009-before", "playtime 04:30 19:28, 5 min stamped, 10 min stamped, 15 min stamped, 30 min stamped, 45 min *" }, { "live/010-before", "playtime 04:31 19:28, 15 min stamped, 30 min stamped, 45 min stamped, 1 hour claim, 90 min claim" },
            { "live/011-before", "playtime 04:31 19:28, 15 min stamped, 30 min stamped, 45 min stamped, 1 hour stamped, 90 min claim" }, { "live/012-before", "playtime 04:31 19:28, 45 min stamped, 1 hour stamped, 90 min stamped, 2 hours *, 3 hours claim" }, { "live/013-before", "playtime 04:31 19:28, 30 min stamped, 45 min stamped, 1 hour stamped, 90 min stamped, 2 hours claim" }, { "live/014-end", "closed" } };
        foreach (string file in Directory.GetFiles("test/rewards", "*.jpg")) Is(want.ContainsKey(Path.GetFileNameWithoutExtension(file)), true, "a picture that is known: " + file);
        foreach (string name in want.Keys) using (Bitmap real = new Bitmap("test/rewards/" + name + ".jpg")) using (Bitmap b = Sized(real, size))
        {
            string wrong = ""; int full = 0; Func<string, string> flat = x => x.Replace("claimed", "CLAIMED"); string pattern = "\\A" + System.Text.RegularExpressions.Regex.Escape(want[name]).Replace("\\*", "(claim|button)") + "\\z";
            for (int look = 0; look < 3; look++)
            {
                RewardPage p = Trip.ReadRewards(R, b, look); string got = Say(p); if (System.Text.RegularExpressions.Regex.IsMatch(got, pattern)) full++; else wrong += "\n     " + look + ": " + got;
                if (p == null) continue; Is(Math.Abs(p.X.X * 1920 - 1276) < 6 && Math.Abs(p.X.Y * 1040 - 235) < 6, true, "the X in " + name + " x" + size + ": " + p.X.X * 1920 + "," + p.X.Y * 1040);
                if (p.Rows != null) foreach (RewardRow r in p.Rows.Where(r => r.Claim != null)) Is(Math.Abs(r.Claim.Value.X * 1920 - 1177) < 6, true, "the button " + r.Name + " in " + name);
            }
            // One look in three may fail, because the visit looks again. None may say something wrong.
            Is(full > 0, true, name + " x" + size + " is read" + wrong); if (wrong != "") Console.WriteLine("not whole: " + name + " x" + size + ", " + full + " of 3" + wrong);
        }
        if (size == 1) foreach (string file in Directory.GetFiles("test/menu", "*.jpg")) using (Bitmap b = new Bitmap(file)) Is(Say(Trip.ReadRewards(R, b, 0)), "closed", "no window of rewards in " + file);
    }

    /// <summary>A pretend game out of the real pictures. It fails when anything but an allowed button is pressed, above all Shop, Cosmetics and a reward that is not ready.</summary>
    class Prizes
    {
        public enum Row { Ready, Stamped, Dark, Pale, Bright }
        public string At = "play", Menu = "journey", First = "daily", After = "play"; public bool Ready = true, Stuck, Shut, Deaf, DeafDaily, Blank, Sparks; /// <summary>After each press the list goes so many rows up, or down when it is less than 0. The real one goes one row up only when it was at its lower end.</summary>
        public int Jump; public int Cover = -1, Lag, Blind = -9, Day = 1, Stop = 999; public string Played;
        public int Presses, Looks, Lost, Rested, Turns; public double Down; public Row[] Rows = Enumerable.Repeat(Row.Ready, 9).ToArray(); public List<string> Way = new List<string>(); public int[] Pressed = new int[9]; public int Asked;
        readonly double size, u, menu; readonly Dictionary<string, Bitmap> all = new Dictionary<string, Bitmap>(); int wait = -1, late = -1; PointF over;
        /// <summary>`percent`: the UI Scale of the game. The menu follows it, a window only up to its own limit.</summary>
        public Prizes(double size, int percent = 100) { this.size = size; menu = percent / 100.0; u = Math.Min(menu, 1.06); }
        static readonly Dictionary<string, Bitmap> files = new Dictionary<string, Bitmap>();
        static Bitmap File(string name) { Bitmap b; if (!files.TryGetValue(name, out b)) using (Bitmap f = new Bitmap("test/" + name + ".jpg")) files[name] = b = new Bitmap(f); return b; }
        static readonly Color Paper = Color.FromArgb(236, 232, 222);
        static readonly string[] From = { "claim1 448", "claim3 551", "claim3 653", "claim3 755", "scroll2 467", "scroll3 669", "scroll2 671", "scroll2 774", "scroll2 876" };
        static void Write(Graphics g, string text, float height, Color c, float x, float y) { using (Font f = new Font("Times New Roman", height, GraphicsUnit.Pixel)) using (Brush b = new SolidBrush(c)) using (StringFormat m = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) { g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; g.DrawString(text, f, b, x, y, m); } }
        void Line(Graphics g, int n, float y)
        {
            string[] from = RewardTest.Prizes.From[n].Split(' '); Rectangle there = new Rectangle(655, (int)y - 48, 607, 96); Row r = Rows[n];
            using (ImageAttributes gray = new ImageAttributes())
            {
                if (r != Row.Ready && r != Row.Bright) gray.SetColorMatrix(new ColorMatrix(new[] { new[] { .3f, .3f, .3f, 0, 0 }, new[] { .55f, .55f, .55f, 0, 0 }, new[] { .11f, .11f, .11f, 0, 0 }, new float[] { 0, 0, 0, 1, 0 }, new float[] { 0, 0, 0, 0, 1 } }));
                g.DrawImage(File("rewards/" + from[0]), there, 655, int.Parse(from[1]) - 48, 607, 96, GraphicsUnit.Pixel, gray);
            }
            if (r == Row.Ready) return; using (Brush b = new SolidBrush(Paper)) g.FillRectangle(b, 1112, y - 36, 132, 72);
            if (r == Row.Stamped) { g.DrawImage(File("rewards/claim2"), new RectangleF(1125, y - 42, 105, 86), new RectangleF(1125, 406, 105, 86), GraphicsUnit.Pixel); return; }
            // Nobody has seen how one looks whose time is not reached, so there are three guesses.
            if (r == Row.Dark || r == Row.Bright) using (Brush b = new SolidBrush(r == Row.Dark ? Color.FromArgb(70, 48, 26) : Color.FromArgb(150, 107, 55))) g.FillRectangle(b, 1118, y - 30, 120, 60);
            Write(g, "2h 10m", 24, r == Row.Pale ? Color.FromArgb(110, 104, 96) : Color.FromArgb(240, 230, 210), 1177, y);
        }
        Bitmap Window()
        {
            Bitmap b = new Bitmap(File("rewards/" + (At == "daily" ? Ready ? "daily-ready" : "daily-claimed2" : "claim3")));
            using (Graphics g = Graphics.FromImage(b)) using (Brush paper = new SolidBrush(Paper))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                if (At == "daily")
                {
                    if (Day != 1 && Ready) { using (Brush brown = new SolidBrush(Color.FromArgb(148, 104, 52))) g.FillRectangle(brown, 850, 844, 220, 48); Write(g, "Claim Day " + Day, 30, Color.FromArgb(245, 238, 225), 960, 868); }
                    if (Day != 1 && !Ready) { g.FillRectangle(paper, 660, 350, 600, 36); Write(g, "Day " + Day + " claimed. Come back tomorrow for Day " + (Day + 1) + ".", 26, Color.FromArgb(110, 104, 96), 960, 367); }
                    return b;
                }
                if (Played != null) { g.FillRectangle(paper, 670, 348, 580, 38); Write(g, Played, 27, Color.FromArgb(110, 104, 96), 960, 367); }
                g.SetClip(new Rectangle(650, 400, 625, 505)); g.FillRectangle(paper, 650, 396, 625, 514); if (!Blank) for (int n = 0; n < 9; n++) Line(g, n, (float)(448.3 + 102.4 * n - Down));
                foreach (int edge in new[] { 400, 885 }) using (LinearGradientBrush fade = new LinearGradientBrush(new Rectangle(650, edge - 1, 625, 22), Color.FromArgb(edge == 400 ? 220 : 0, Paper), Color.FromArgb(edge == 400 ? 0 : 150, Paper), 90f)) g.FillRectangle(fade, 650, edge, 625, 20);
                // A spark of the fight lies over the first word.
                int first = Cover >= 0 ? Cover : Array.IndexOf(Rows, Row.Ready); if ((Cover >= 0 || Sparks && Looks % 3 != 0) && first >= 0) using (Pen p = new Pen(Color.FromArgb(255, 190, 160), 14)) { float y = (float)(448.3 + 102.4 * first - Down); g.DrawLine(p, 1140, y - 16, 1165, y + 16); }
            }
            return b;
        }
        public Bitmap Look()
        {
            Looks++; if (Looks == Blind) return new Bitmap((int)(1920 * size), (int)(1040 * size));
            if (wait >= 0 && wait-- == 0) { Give(); }
            string key = At + " " + Ready + Day + " " + Down + string.Concat(Rows.Select(r => (int)r)) + (Sparks && At == "playtime" && Looks % 3 != 0); Bitmap b;
            if (!all.TryGetValue(key, out b))
            {
                bool window = At == "daily" || At == "playtime"; double k = window ? u : menu; Rectangle part = window ? new Rectangle(525, 80, 870, 945) : new Rectangle(690, 200, 545, 700);
                using (Bitmap one = At == "play" ? new Bitmap(File("menu/play")) : window ? Window() : new Bitmap(File(At == "journey" ? "rewards/journey-now" : "menu/" + At)))
                {
                    if (k != 1 && At != "play")
                    {
                        // Around the menu the game itself is seen. The window stays in the middle.
                        using (Bitmap cut = one.Clone(part, PixelFormat.Format32bppRgb)) using (Graphics g = Graphics.FromImage(one))
                        {
                            g.DrawImage(File("menu/play"), 0, 0, 1920, 1040); g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.DrawImage(cut, new RectangleF((float)(960 + (part.X - 960) * k), (float)(531 + (part.Y - 531) * k), (float)(part.Width * k), (float)(part.Height * k)), new RectangleF(0, 0, part.Width, part.Height), GraphicsUnit.Pixel);
                        }
                    }
                    b = Sized(one, size);
                }
                all[key] = b;
            }
            return new Bitmap(b);
        }
        void Give()
        {
            if (late < 0) { Ready = false; return; } Rows[late] = Row.Stamped; int up = Jump != 0 ? Jump : Down > 380 ? 1 : 0; Down = Math.Max(0, Math.Min(391.4, Down - 102.4 * up));
        }
        void Go(string to) { At = to; Way.Add(to); }
        /// <summary>The real X swings when the mouse arrives, and loses the press of that moment.</summary>
        bool Swings(PointF p) { if (Math.Abs(p.X - over.X) < .001 && Math.Abs(p.Y - over.Y) < .001) return false; over = p; Lost++; return true; }
        public bool Press(PointF p)
        {
            if (++Presses > Stop) return false; bool window = At == "daily" || At == "playtime"; double k = At == "play" ? 1 : window ? u : menu, x = (p.X * 1920 - 960) / k + 960, y = (p.Y * 1040 - 531) / k + 531;
            Func<double, double, double, double, bool> near = (a, b, wide, high) => Math.Abs(x - a) <= wide && Math.Abs(y - b) <= high; bool right = true;
            if (At == "play" && near(230, 57, 14, 14)) { if (!Stuck) Go(Menu); }
            else if (At == "character" && near(894, 867, 40, 14)) Go("journey");
            else if ((At == "journey" || At == "character") && near(960, 553, 22, 22)) Go("play");
            else if (At == "journey" && near(960, 750, 60, 50)) { if (!Shut) Go(First); }
            else if (window && near(1276, 235, 13, 13)) { if (!Swings(p)) Go(After); }
            else if (window && near(878, 296, 35, 14)) Go("daily"); else if (window && near(1042, 296, 55, 14)) Go("playtime");
            else if (At == "daily" && near(960, 868, 115, 26)) { Is(Ready || wait >= 0, true, "the daily is pressed only when it is there"); Is(++Asked < 3, true, "and at most twice"); if (!DeafDaily) { late = -1; if (Lag == 0) Give(); else wait = Lag; } }
            else if (At == "playtime" && near(1177, y, 50, 0) && y > 410 && y < 896)
            {
                int n = (int)Math.Round((y + Down - 448.3) / 102.4); right = n >= 0 && n < 9 && Math.Abs(y + Down - 448.3 - 102.4 * n) < 24 && Rows[n] == Row.Ready;
                if (right) { Is(++Pressed[n] < 3, true, "each button at most twice"); if (!Deaf) { late = n; if (Lag == 0) Give(); else wait = Lag; } }
            }
            else right = false;
            Is(right, true, "a press only on an allowed button: " + At + " " + x + "," + y); return true;
        }
        public bool Turn(PointF p, int n)
        {
            Turns++; if (n == 0) { over = p; return Presses < Stop; } double x = (p.X * 1920 - 960) / u + 960, y = (p.Y * 1040 - 531) / u + 531;
            Is(At == "playtime" && Math.Abs(x - 960) < 250 && Math.Abs(y - 650) < 200, true, "the wheel turns over the list: " + At); Down = Math.Max(0, Math.Min(391.4, Down - 100 * n)); return Presses < Stop;
        }
        public Hands Hands { get { return new Hands { Look = Look, Press = Press, Turn = Turn, Rest = ms => { Rested += ms; return Presses < Stop; } }; } }
        public RewardVisit Go() { return new Trip(Hands, R).Claims(); }
    }
    static string Sum(Prizes g, RewardVisit v) { return v == null ? "null" : (v.Opened ? "opened" : "closed") + (v.Daily ? " daily" : "") + " " + v.Day + " " + string.Join(",", v.Took) + (v.Playtime ? " all" : "") + " " + (v.Played == null ? "?" : v.Played.Value.ToString("hh\\:mm")) + " " + (v.Resets == null ? "?" : v.Resets.Value.ToString("hh\\:mm")) + " | " + string.Join(" ", g.Way); }
    static readonly string All = string.Join(",", RewardPage.Names), Whole = "opened daily 1 " + All + " all 04:03 19:56 | journey daily playtime play";
    static Prizes.Row[] States(string s) { return s.Select(c => c == 'r' ? Prizes.Row.Ready : c == 's' ? Prizes.Row.Stamped : c == 'd' ? Prizes.Row.Dark : c == 'p' ? Prizes.Row.Pale : Prizes.Row.Bright).ToArray(); }

    static void Way(double size, int percent)
    {
        string what = " at size " + size + ", " + percent + " percent"; Prizes g = new Prizes(size, percent); Is(Sum(g, g.Go()), Whole, "all is claimed" + what); Is(g.Lost, 0, "the X is pressed only after it swings" + what); Is(g.Pressed.All(n => n == 1) && g.Asked == 1, true, "one press for each" + what);
        g = new Prizes(size, percent) { Menu = "character", Ready = false, Rows = States("sssssssss"), First = "playtime", Down = 300, After = "journey" }; Is(Sum(g, g.Go()), "opened daily 0  all 04:03 19:56 | character journey playtime daily playtime journey play", "all is claimed already" + what); Is(g.Asked + g.Pressed.Sum(), 0, "nothing is pressed for it" + what);
        g = new Prizes(size, percent) { Played = "Played today: 1h 12m  ·  Resets in 22h 48m", Rows = States("ssrrrrddd") }; string got = Sum(g, g.Go());
        // In the smallest window the time until the reset is not clear in these painted letters. Then the one of the page Daily counts, which is a real picture of another moment.
        if (size * percent < 60) got = got.Replace(" 19:51 |", " 22:48 |"); Is(got, "opened daily 1 15 min,30 min,45 min,1 hour 01:12 22:48 | journey daily playtime play", "some are not reached" + what);
    }
    static void Stops(int from, int to)
    {
        // The visit has 14 presses: menu, Rewards, the daily, the page, nine rewards and the X.
        for (int n = from; n <= to; n++) { Prizes g = new Prizes(1) { Stop = n }; Is(Sum(g, g.Go()), "null", "the user comes back at press " + n); Is(g.Presses <= n + 1, true, "nothing is pressed after that"); }
        if (from == 1) { Prizes g = new Prizes(1); g.Go(); Is(g.Presses, 14, "so many presses are in a visit"); }
    }
    static void Odd(int part)
    {
        Prizes g;
        if (part == 1)
        {
            g = new Prizes(1) { Stuck = true }; Is(Sum(g, g.Go()), "closed 0  ? ? | ", "the menu does not open"); Is(g.Presses, 1, "one press, no more");
            g = new Prizes(1) { Shut = true }; Is(Sum(g, g.Go()), "closed 0  ? ? | journey play", "the window does not open: the menu is closed again");
            g = new Prizes(1) { Deaf = true }; Is(Sum(g, g.Go()), "opened daily 1  04:03 19:56 | journey daily playtime play", "a playtime reward cannot be claimed"); Is(g.Pressed[0] + " " + g.Pressed.Sum(), "2 2", "two presses, then no more");
            g = new Prizes(1) { DeafDaily = true }; Is(Sum(g, g.Go()), "opened 0 " + All + " all 04:03 19:56 | journey daily playtime play", "the daily cannot be claimed"); Is(g.Asked, 2, "two presses for it");
            g = new Prizes(1) { Lag = 3 }; Is(Sum(g, g.Go()), Whole, "a slow game"); Is(g.Pressed.All(n => n == 1) && g.Asked == 1, true, "waits for it");
            g = new Prizes(1) { At = "daily" }; Is(Sum(g, g.Go()), Whole.Replace("journey daily ", ""), "a window that is open is used"); g = new Prizes(1) { At = "journey" }; Is(Sum(g, g.Go()), Whole.Replace("journey ", ""), "a menu that is open is used");
            return;
        }
        if (part == 2)
        {
            g = new Prizes(1) { Sparks = true }; Is(Sum(g, g.Go()), Whole, "sparks fly over the buttons");
            g = new Prizes(1) { Blank = true }; Is(Sum(g, g.Go()), "opened daily 1  04:03 19:56 | journey daily playtime play", "a list that cannot be read: closed again"); Is(g.Pressed.Sum(), 0, "nothing is pressed there");
            foreach (string s in new[] { "pbd", "bpd" }) foreach (char c in s.Take(2)) { g = new Prizes(1) { Played = "Played today: 7m  ·  Resets in 23h 52m", Rows = States("r" + new string(c, 8)), Day = 4 }; Is(Sum(g, g.Go()), "opened daily 4 5 min 00:07 23:52 | journey daily playtime play", "right after the reset, not reached ones look like " + c); }
            g = new Prizes(1) { Played = "Played today: 0m  ·  Resets in 23h 59m", Rows = States("ddddddddd"), Day = 7 }; Is(Sum(g, g.Go()), "opened daily 7  00:00 23:59 | journey daily playtime play", "nothing is reached");
            g = new Prizes(1) { Played = "Played today: 3h 0m  ·  Resets in 20h 59m", Rows = States("ssssssssr"), Ready = false }; Is(Sum(g, g.Go()), "opened daily 0 3 hours all 03:00 20:59 | journey daily playtime play", "the second visit");
            g = new Prizes(1) { Played = "Played today: 3h 0m  ·  Resets in 20h 59m", Rows = States("sssssssss"), Ready = false }; g.Rows[8] = Prizes.Row.Dark; RewardVisit v = g.Go(); Is(v.Playtime, false, "one without a stamp is not claimed, whatever the time says");
            return;
        }
        if (part == 5)
        {
            // The first real visit: the list went up by one row after a press at its lower end, and a spark covered a button.
            g = new Prizes(1) { Rows = States("sssssssrr"), Sparks = true, Ready = false }; Is(Sum(g, g.Go()), "opened daily 0 2 hours,3 hours all 04:03 19:56 | journey daily playtime play", "the list moves by itself"); Is(g.Pressed.Sum(), 2, "one press for each");
            g = new Prizes(1) { Rows = States("sssssssrr"), Cover = 7, Ready = false }; Is(Sum(g, g.Go()), "opened daily 0 3 hours 04:03 19:56 | journey daily playtime play", "one button stays covered: the other one is claimed"); Is(g.Pressed[7], 0, "what cannot be read is not pressed");
            foreach (int jump in new[] { 1, -1, 2 }) { g = new Prizes(1) { Jump = jump }; Is(Sum(g, g.Go()), Whole, "after each press the list moves by " + jump); Is(g.Pressed.All(n => n == 1), true, "one press for each"); }
            g = new Prizes(1) { Jump = 1, Lag = 5 }; Is(Sum(g, g.Go()), Whole, "and that late"); Is(g.Pressed.All(n => n == 1), true, "one press for each");
            g = new Prizes(1) { Rows = States("ssssssssr"), Deaf = true, Ready = false }; Is(Sum(g, g.Go()), "opened daily 0  04:03 19:56 | journey daily playtime play", "the last one cannot be claimed"); Is(g.Pressed[8], 2, "two presses");
            return;
        }
        // At any one look nothing can be read.
        for (int n = part == 3 ? 1 : 13; n < (part == 3 ? 13 : 25); n++) { g = new Prizes(1) { Blind = n, Rows = States("sssssrrrr") }; Is(Sum(g, g.Go()), "opened daily 1 1 hour,90 min,2 hours,3 hours all 04:03 19:56 | journey daily playtime play", "look " + n + " shows nothing"); }
    }
    static void Time()
    {
        R.Forget = true; foreach (string s in new[] { "rrrrrrrrr", "sssssssss", "rdddddddd", "ssssssssr" })
        {
            R.Spent.Reset(); R.Times = 0; Prizes g = new Prizes(1) { Rows = States(s), Ready = s[0] == 'r' }; RewardVisit v = g.Go();
            // A press takes 0.28 seconds and a turn 0.16, with 0.015 for each notch. That is what the class Mouse rests.
            Console.WriteLine(s + ": " + g.Rested / 1000.0 + " s of rests, " + g.Looks + " looks with " + R.Times + " readings in " + R.Spent.ElapsedMilliseconds / 1000.0 + " s, " + g.Presses + " presses, " + g.Turns + " turns. About " + Math.Round(g.Rested / 1000.0 + R.Spent.ElapsedMilliseconds / 1000.0 + g.Presses * .28 + g.Turns * .2) + " s, without the time that a picture of the game takes. " + Sum(g, v));
        }
    }

    static int Main(string[] a)
    {
        string p = a.Length == 0 ? "" : a[0]; Stopwatch t = Stopwatch.StartNew();
        if (p == "") Clock(); else if (p.StartsWith("pictures")) Pictures(p == "pictures" ? 1 : int.Parse(p.Substring(8)) / 100.0); else if (p == "way") Way(1, 100); else if (p.StartsWith("size")) Way(int.Parse(p.Substring(4)) / 100.0, 100); else if (p.StartsWith("scale")) { Way(1, int.Parse(p.Substring(5))); }
        else if (p.StartsWith("small")) Way(int.Parse(p.Substring(5)) / 100.0, 80); else if (p == "stops1") Stops(1, 7); else if (p == "stops2") Stops(8, 14); else if (p.StartsWith("odd")) Odd(int.Parse(p.Substring(3))); else if (p == "time") Time();
        else if (p == "show") { Prizes g = new Prizes(1, 80) { At = "playtime", Down = 200, Rows = States("sssrrdpbr"), Played = "Played today: 1h 12m  ·  Resets in 22h 48m" }; using (Bitmap b = g.Look()) b.Save(Path.Combine(a[1], "a.png")); foreach (double size in new[] { .65, .8 }) foreach (int u in new[] { 80, 100 }) { g = new Prizes(size, u) { At = "playtime", Played = g.Played }; using (Bitmap b = g.Look()) b.Save(Path.Combine(a[1], "line " + size + " " + u + ".png")); } g = new Prizes(1, 120) { At = "journey" }; using (Bitmap b = g.Look()) b.Save(Path.Combine(a[1], "b.png")); }
        else { Console.WriteLine("no such part: " + p); return 1; }
        Console.WriteLine(good + " good, " + bad + " bad" + (p == "" ? "" : ", part " + p) + ", " + t.Elapsed.TotalSeconds.ToString("0") + " s"); return bad == 0 ? 0 : 1;
    }
}
