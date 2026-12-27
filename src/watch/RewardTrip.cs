using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Text.RegularExpressions;

namespace Cultivation
{
    /// <summary>One visit to the window "Rewards" of the game.</summary>
    public class RewardVisit
    {
        /// <summary>The window was read.</summary>
        public bool Opened;
        /// <summary>The daily reward of today is claimed, now or before.</summary>
        public bool Daily;
        /// <summary>The number of the daily reward that this visit claimed. 0: none. -1: one, but its number was not clear.</summary>
        public int Day;
        /// <summary>The playtime rewards that this visit claimed, such as "5 min" and "3 hours".</summary>
        public List<string> Took = new List<string>();
        /// <summary>From the line at the top of the page Playtime, or null when it was not clear.</summary>
        public TimeSpan? Played, Resets;
        /// <summary>All nine playtime rewards are claimed: each of them had its red stamp.</summary>
        public bool Playtime;
    }
    /// <summary>Claims the rewards in the game with this window. Null when the user came back.</summary>
    public delegate RewardVisit Claimer(IntPtr game, Func<Bitmap> look, Reader reader, Func<bool> wanted);

    /// <summary>One line of the page Playtime.</summary>
    public class RewardRow
    {
        /// <summary>Its place among the nine, from 0.</summary>
        public int Number; public string Name { get { return RewardPage.Names[Number]; } }
        /// <summary>The red stamp of a claimed one.</summary>
        public bool Stamped;
        /// <summary>A light brown button is there, whatever it says.</summary>
        public bool Button;
        /// <summary>The button, only when it says "Claim".</summary>
        public PointF? Claim;
    }

    /// <summary>What one look at the open window "Rewards" shows.</summary>
    public class RewardPage
    {
        public static readonly string[] Names = { "5 min", "10 min", "15 min", "30 min", "45 min", "1 hour", "90 min", "2 hours", "3 hours" };
        /// <summary>Which of its two pages is open. Neither, when that is not clear.</summary>
        public bool Daily, Playtime;
        /// <summary>The button "Claim Day 1" and its number, or 0.</summary>
        public PointF? Claim; public int Day;
        /// <summary>Today's is claimed: the page says so, and the button is dark.</summary>
        public bool Claimed;
        public TimeSpan? Played, Resets;
        /// <summary>The lines that are wholly visible, or null when their names were not clear.</summary>
        public RewardRow[] Rows;
        /// <summary>Places in this picture: the names of the two pages, the middle of the list and the X on the tassel.</summary>
        public PointF ToDaily, ToPlaytime, Middle, X;
    }

    /// <summary>The way to the free rewards of the game: menu, Journey, Rewards. It presses only a light brown button that says "Claim", at its place in that window. In the menu, Shop and Cosmetics stand beside Rewards, so there it presses only when at least three names stand where they belong.</summary>
    public partial class Trip
    {
        static readonly Plan Journey = new Plan(3, "Aptitude 959 414 Shop 802 508 Roots 1118 505 Sect 1118 688 Cosmetics 803 690 Rewards 960 779"),
            Scroll = new Plan(3, "Rewards 960 228 Daily 878 297 Playtime 1042 297 Log 685 369 climb 869 366 starts 1177 367 claimed 795 365 Come 891 365 tomorrow 1061 367");
        /// <summary>The middle of the first line of the list, how far it is to the next one, and how far the list can be turned.</summary>
        const double FirstRow = 448.3, NextRow = 102.4, Deepest = 392;

        /// <summary>The visit in the real game. Null when the user came back or the game could not be used.</summary>
        public static RewardVisit Rewards(IntPtr game, Func<Bitmap> look, Reader reader, Func<bool> wanted)
        {
            RewardVisit v = null;
            Mouse.Stay(game, wanted, Again(look), hands => { v = new Trip(hands, reader).Claims(); return v != null; });
            return v;
        }

        /// <summary>Claims all that is ready. Null when the user came back in the middle.</summary>
        public RewardVisit Claims()
        {
            RewardVisit v = new RewardVisit(); times = new List<TimeSpan?[]>();
            try
            {
                if (OpenRewards()) { ClaimDaily(v); ClaimPlaytime(v); v.Played = Most(times.Select(t => t[0])); v.Resets = Most(times.Select(t => t[1])) ?? v.Resets; }
                // In front of the menu, and then the menu itself.
                Shut(s => { Magnify(s); Fit f = Scroll.On(s); if (f != null) return f.At(s, 1276, 235); f = Journey.On(s); return f != null ? f.At(s, 960, 553) : Middle(s); });
                return v;
            }
            catch (Back) { return null; }
        }

        /// <summary>What the looks of this visit read in the line "Played today: 4h 3m, Resets in 19h 56m".</summary>
        List<TimeSpan?[]> times;
        /// <summary>One look can misread a digit, so at least two have to agree. A minute may pass between them.</summary>
        static TimeSpan? Most(IEnumerable<TimeSpan?> all)
        {
            List<TimeSpan> t = all.Where(x => x != null).Select(x => x.Value).ToList(); Func<TimeSpan, int> like = x => t.Count(o => (o - x).Duration() <= TimeSpan.FromMinutes(1));
            return t.Count == 0 || t.Max(like) < 2 ? (TimeSpan?)null : t.OrderByDescending(like).First();
        }

        /// <summary>Counts the looks, because each one reads at another size. What is misread at one size is mostly read well at the next.</summary>
        int peeks;
        /// <summary>Reads the middle of the game, where the menu and the window are, and adds the words. Large letters are read best, and nothing around them disturbs.</summary>
        void Magnify(Sight s)
        {
            double h = s.Game.Height / 1040.0, middle = s.Game.Width / 2.0;
            s.Words.AddRange(Larger(reader, s.Game, new[] { 1.5, 1.9, 1.25 }[peeks++ % 3] / h, middle - 460 * h, 60 * h, middle + 460 * h, 1010 * h));
        }
        /// <summary>The words in this part of the picture, read from a larger copy.</summary>
        static List<Word> Larger(Reader reader, Bitmap game, double large, double left, double top, double right, double bottom)
        {
            Rectangle part = Rectangle.Intersect(Rectangle.FromLTRB((int)left, (int)top, (int)right, (int)bottom), new Rectangle(Point.Empty, game.Size)); if (part.Width < 10 || part.Height < 10) return new List<Word>();
            using (Bitmap big = new Bitmap(Math.Max(1, (int)(part.Width * large)), Math.Max(1, (int)(part.Height * large)), PixelFormat.Format32bppRgb))
            {
                using (Graphics g = Graphics.FromImage(big)) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.DrawImage(game, new Rectangle(0, 0, big.Width, big.Height), part.X, part.Y, part.Width, part.Height, GraphicsUnit.Pixel); }
                return reader.Words(big).Select(w => new Word { Text = w.Text.Replace("vv", "w"), At = new Rectangle(part.X + (int)(w.At.X / large), part.Y + (int)(w.At.Y / large), Math.Max(1, (int)(w.At.Width / large)), Math.Max(1, (int)(w.At.Height / large))) }).ToList();
            }
        }
        Sight Peek() { Sight s = Glance(); try { Magnify(s); return s; } catch (Exception) { s.Dispose(); throw; } }
        /// <summary>Looks until this is so, but only so many times.</summary>
        bool Till(int looks, Func<Sight, bool> so) { for (int n = 0; n < looks; n++) { if (n > 0) Rest(250); using (Sight s = Peek()) if (so(s)) return true; } return false; }

        bool OpenRewards()
        {
            int[] tries = new int[4];
            for (int step = 0; step < 5; step++)
            {
                // 1: the game, 2: the menu on another page, 3: the menu on the page Journey. While the menu still moves, or after a bad look, it seems to be something else, so it takes two looks that agree.
                PointF? next = null; bool there = false; int what = 0, same = 0;
                Till(7, s =>
                {
                    if (Scroll.On(s) != null) return there = true;
                    Fit page = Journey.On(s), menu = page == null ? Menu.On(s) : null; int now = page != null ? 3 : menu != null ? 2 : 1; if (now != what) { what = now; same = 0; }
                    next = page != null ? page.At(s, 960, 750) : menu != null ? menu.At(s, 894, 867) : Dots(s.Game); return ++same > 1 && next != null;
                });
                if (there) { Rest(500); return true; }
                // A second press on the button of the menu would close it again.
                if (next == null || same < 2 || ++tries[what] > (what == 1 ? 1 : 2)) return false;
                Press(next.Value); Rest(300);
                // The first menu after the game has loaded takes longer than three seconds.
                if (!Till(what == 1 ? 14 : 8, s => Scroll.On(s) != null || what < 3 && Journey.On(s) != null || what < 2 && Menu.On(s) != null) && what == 1) return false;
            }
            return false;
        }

        /// <summary>The window as soon as it can be read like this, or null.</summary>
        RewardPage Rolled(int looks, Func<RewardPage, bool> so)
        {
            for (int n = 0; n < looks; n++)
            {
                if (n > 0) Rest(250); RewardPage p; using (Sight s = Glance()) p = ReadRewards(reader, s.Game, peeks++);
                if (p != null && (p.Played != null || p.Resets != null)) times.Add(new[] { p.Played, p.Resets }); if (p != null && so(p)) return p;
            }
            return null;
        }
        /// <summary>To one of the two pages.</summary>
        bool ToPage(RewardVisit v, bool daily)
        {
            for (int n = 0; n < 3; n++)
            {
                RewardPage p = Rolled(5, q => q.Daily || q.Playtime); if (p == null) return false; v.Opened = true; if (daily ? p.Daily : p.Playtime) return true;
                Press(daily ? p.ToDaily : p.ToPlaytime); Rest(350);
            }
            return false;
        }

        void ClaimDaily(RewardVisit v)
        {
            if (!ToPage(v, true)) return; int day = 0;
            for (int n = 0; ; n++)
            {
                RewardPage p = Rolled(5, q => q.Daily && (q.Claimed || q.Claim != null)); if (p == null) return;
                if (p.Claimed) { v.Daily = true; v.Resets = p.Resets; if (n > 0) v.Day = day > 0 ? day : p.Day > 0 ? p.Day : -1; return; }
                if (n > 1) return; if (p.Day > 0) day = p.Day;
                Press(p.Claim.Value); Rest(400); Rolled(6, q => q.Claimed);
            }
        }

        void ClaimPlaytime(RewardVisit v)
        {
            if (!ToPage(v, false)) return; RewardPage p = Rolled(4, q => q.Rows != null); if (p == null) return; PointF middle = p.Middle;
            // The list stays where it was left, so first to its top.
            if (!hands.Turn(middle, 20)) throw new Back(); int[] pressed = new int[9]; bool[] stamped = new bool[9]; int last = -1, still = 0;
            for (int turn = 0; turn < 12; turn++)
            {
                Rest(400); int covered = 0; p = Rolled(5, q => q.Rows != null); if (p == null) return;
                while (true)
                {
                    foreach (RewardRow r in p.Rows) stamped[r.Number] |= r.Stamped;
                    RewardRow row = p.Rows.FirstOrDefault(r => r.Claim != null);
                    if (row == null)
                    {
                        // Sparks of the fight fly over the window and cover a word for a moment.
                        if (!p.Rows.Any(r => r.Button) || ++covered > 3) break;
                        Rest(200); p = Rolled(5, q => q.Rows != null); if (p == null) return; continue;
                    }
                    // A game that does not answer to two presses does not answer to the next ones either.
                    if (++pressed[row.Number] > 2) return;
                    Press(row.Claim.Value); RewardRow now = null;
                    for (int n = 0; n < 6 && (now == null || !now.Stamped); n++)
                    {
                        Rest(n == 0 ? 300 : 250); p = Rolled(5, q => q.Rows != null); if (p == null) return; now = p.Rows.FirstOrDefault(r => r.Number == row.Number);
                        // A button below the mouse may look different.
                        if (n == 3 && !hands.Turn(middle, 0)) throw new Back();
                    }
                    if (now != null && now.Stamped) { v.Took.Add(row.Name); stamped[row.Number] = true; }
                    // Neither a button nor a stamp: nobody knows what this is.
                    else if (now == null || !now.Button) return;
                }
                v.Playtime = stamped.All(x => x); RewardRow lowest = p.Rows[p.Rows.Length - 1]; if (v.Playtime || lowest.Number == 8) return;
                // The rows stand in the order of their time. When this one is not reached yet, the ones below are not either.
                if (!lowest.Stamped && !lowest.Button) return;
                still = lowest.Number == last ? still + 1 : 0; last = lowest.Number; if (still > 1) return;
                if (!hands.Turn(middle, -2)) throw new Back();
            }
        }

        /// <summary>Reads the open window "Rewards". Null when it is not open or not clear. `look`: each number reads at another size.</summary>
        public static RewardPage ReadRewards(Reader reader, Bitmap game, int look)
        {
            double h = game.Height / 1040.0, half = game.Width / 2.0; Sight s = new Sight { Game = game };
            s.Words = Larger(reader, game, new[] { 1.5, 1.9, 1.25 }[look % 3] / h, half - 460 * h, 60 * h, half + 460 * h, 1010 * h);
            Fit f = Scroll.On(s); if (f == null) return null; RewardPage p = new RewardPage { ToDaily = f.At(s, 878, 296), ToPlaytime = f.At(s, 1042, 296), Middle = f.At(s, 960, 650), X = f.At(s, 1276, 235) };
            var words = s.Words.Select(w => new { w.Text, X = (w.At.X + w.At.Width / 2.0 - f.X) / f.One, Y = (w.At.Y + w.At.Height / 2.0 - f.Y) / f.One }).Where(w => w.X > 610 && w.X < 1310).OrderBy(w => w.X).ToList();
            Func<double, string> line = y => string.Join(" ", words.Where(w => Math.Abs(w.Y - y) < 14).Select(w => w.Text)); string top = line(367), button = line(868);
            p.Playtime = Regex.IsMatch(top, @"\bPlayed|\bResets"); p.Daily = !p.Playtime && Regex.IsMatch(top, @"\b(claimed|Come back|tomorrow|Log in|climb|starts over)\b");
            if (p.Daily)
            {
                double light = Share(game, f, 835, 842, 1085, 894, false); var claim = words.FirstOrDefault(w => w.Text == "Claim" && Math.Abs(w.X - 920) < 15 && Math.Abs(w.Y - 867) < 12);
                Match day = Regex.Match(button, @"\bClaim Day (\d)\b"); if (!day.Success) day = Regex.Match(top, @"\bDay (\d) claimed"); if (day.Success) p.Day = int.Parse(day.Groups[1].Value);
                if (claim != null && light > .7 && Regex.IsMatch(button, @"\bClaim Day\b")) p.Claim = f.At(s, 960, 868);
                Match next = Regex.Match(button, @"\bNext in (\d+):(\d\d):(\d\d)\b"); if (next.Success) p.Resets = new TimeSpan(int.Parse(next.Groups[1].Value), int.Parse(next.Groups[2].Value), 0);
                p.Claimed = claim == null && light < .7 && (Regex.IsMatch(top, @"\bclaimed\b") || Regex.IsMatch(button, @"\bNext in\b"));
            }
            if (p.Playtime)
            {
                Match both = Regex.Match(top, @"\APlayed today\W* (.+?)( \W+)? Resets in (.+)\z"); if (both.Success) { p.Played = Span(both.Groups[1].Value); p.Resets = Span(both.Groups[3].Value); }
                // Nobody has played longer than the day is old.
                if (p.Played != null && p.Resets != null && p.Played + p.Resets > TimeSpan.FromMinutes(24 * 60 + 3)) p.Played = p.Resets = null;
                p.Rows = Rows(reader, s, f, words.Where(w => w.Text == "Claim" && Math.Abs(w.X - 1177) < 20).Select(w => w.Y).ToArray());
            }
            return p;
        }
        /// <summary>"4h 3m", "56m" or "3h" as a time, or null.</summary>
        static TimeSpan? Span(string text)
        {
            Match m = Regex.Match(text.Replace('O', '0').Replace('o', '0').Replace('l', '1').Replace('I', '1').Trim(), @"\A(?:(\d{1,2}) ?h)? ?(?:(\d{1,2}) ?m)? ?(?:(\d{1,2}) ?s)?\z"); if (!m.Success || m.Value == "") return null;
            Func<int, int> n = g => m.Groups[g].Success ? int.Parse(m.Groups[g].Value) : 0; return n(1) > 24 || n(2) > 59 || n(3) > 59 ? (TimeSpan?)null : new TimeSpan(n(1), n(2), n(3));
        }

        /// <summary>The visible lines of the list. The nine names stand always in the same order and at the same distance, so two that are read tell where all of them are.</summary>
        static RewardRow[] Rows(Reader reader, Sight s, Fit f, double[] claims)
        {
            List<double> downs = new List<double>(); List<Word> names = Larger(reader, s.Game, 2.2 / f.One, f.X + 690 * f.One, f.Y + 398 * f.One, f.X + 862 * f.One, f.Y + 908 * f.One);
            foreach (Word w in names)
            {
                Word unit = names.FirstOrDefault(o => o.At.X > w.At.Right && o.At.X - w.At.Right < 25 * f.One && Math.Abs(o.At.Y + o.At.Height / 2.0 - w.At.Y - w.At.Height / 2.0) < 12 * f.One); if (unit == null) continue;
                int number = Array.IndexOf(RewardPage.Names, w.Text.Replace('I', '1').Replace('l', '1') + (unit.Text.StartsWith("mi") ? " min" : !unit.Text.StartsWith("ho") ? "" : w.Text == "2" || w.Text == "3" ? " hours" : " hour")); if (number < 0) continue;
                double down = FirstRow + NextRow * number - (unit.At.Y + unit.At.Height / 2.0 - f.Y) / f.One; if (down > -12 && down < Deepest + 12) downs.Add(down);
            }
            // Those that agree. A name that says something else was misread.
            List<double> most = downs.Select(d => downs.Where(o => Math.Abs(o - d) < 8).ToList()).OrderByDescending(l => l.Count).FirstOrDefault(); if (most == null || most.Count < 2 || most.Count * 2 <= downs.Count) return null;
            double at = most.Average(); List<RewardRow> rows = new List<RewardRow>();
            for (int n = 0; n < 9; n++)
            {
                double y = FirstRow + NextRow * n - at; if (y < 432 || y > 888) continue;
                RewardRow r = new RewardRow { Number = n, Stamped = Share(s.Game, f, 1122, y - 26, 1232, y + 26, true) > .08, Button = Share(s.Game, f, 1122, y - 26, 1232, y + 26, false) > .7 };
                if (r.Button && !r.Stamped && claims.Any(c => Math.Abs(c - y) < 14)) r.Claim = f.At(s, 1177, y);
                rows.Add(r);
            }
            return rows.Count == 0 ? null : rows.ToArray();
        }
        /// <summary>How much of this part of the window is red as a stamp, or brown as a button that can be pressed, 0 to 1.</summary>
        static double Share(Bitmap game, Fit f, double left, double top, double right, double bottom, bool red)
        {
            int all = 0, some = 0;
            for (double y = top; y < bottom; y += 2) for (double x = left; x < right; x += 2)
            {
                int u = (int)(f.X + x * f.One), v = (int)(f.Y + y * f.One); all++; if (u < 0 || v < 0 || u >= game.Width || v >= game.Height) continue; Color c = game.GetPixel(u, v);
                if (red ? c.R > 140 && c.G < c.R * .45 && c.B < c.R * .45 : c.R > 80 && c.R > c.G * 1.2 && c.G > c.B * 1.2) some++;
            }
            return some / (double)all;
        }
    }
}
