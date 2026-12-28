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
        /// <summary>Its middle in a window of the usual size, and how its button looks, so that a later look knows without reading that it says the same.</summary>
        internal double Y; internal byte[] Face, Label;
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
                ShutRewards(); return v;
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
        Sight Peek() { Sight s = Glance(); try { if (skim) Head(s); if (!skim || Unrolled(s) == null) Magnify(s); return s; } catch (Exception) { s.Dispose(); throw; } }
        /// <summary>Looks until this is so, but only so many times.</summary>
        bool Till(int looks, Func<Sight, bool> so) { for (int n = 0; n < looks; n++) { if (n > 0) Rest(250); using (Sight s = Peek()) if (so(s)) return true; } return false; }

        /// <summary>1: the game, 2: the menu on another page, 3: the menu on the page Journey, 4: the window "Rewards". `next`: the button that leads on, or null.</summary>
        static int Where(Sight s, out PointF? next)
        {
            next = null; if (Scroll.On(s) != null) return 4; Fit f = Journey.On(s); if (f != null) { next = f.At(s, 960, 750); return 3; }
            // The names in the bar are small. When they are not clear, the page Character still tells that the menu is open.
            f = Menu.On(s) ?? Hexes.On(s); next = f == null ? Dots(s.Game) : f.At(s, 894, 867); return f == null ? 1 : 2;
        }
        bool OpenRewards() { return Enter(Where); }
        /// <summary>What a look shows, from 1, the game, to 4, the window that is wanted. `next`: the button that leads on, or null.</summary>
        delegate int Stage(Sight s, out PointF? next);
        /// <summary>Goes on from what is open to the window. False when that does not work.</summary>
        bool Enter(Stage stage)
        {
            int[] tries = new int[4]; int what = 0, same = 0;
            for (int step = 0; step < 5; step++)
            {
                // While the menu still moves, or after a bad look, it seems to be something else, so a button of the menu takes two looks that agree.
                PointF? next = null; Func<Sight, bool> look = s => { int now = stage(s, out next); same = now == what ? same + 1 : 1; what = now; return what == 4 || next != null && same > (what == 1 ? 0 : 1); };
                if (!Till(7, look)) return false; if (what == 4) { Rest(400); return true; }
                // A second press on the button of the menu would close it again.
                int before = what; if (++tries[before] > (before == 1 ? 1 : 2)) return false;
                Press(next.Value); Rest(300);
                // The first menu after the game has loaded takes longer than three seconds.
                if (!Till(before == 1 ? 14 : 8, s => { look(s); return what > before; }) && before == 1) return false;
            }
            return false;
        }
        /// <summary>Closes the window with its X, and the menu when that is open. That nothing is open any more is believed only after two looks.</summary>
        void ShutRewards()
        {
            for (int n = 0, gone = 0; n < 4;)
            {
                PointF? at; bool window; using (Sight s = Peek()) { Fit f = Scroll.On(s); window = f != null; at = window ? f.At(s, 1276, 235) : (f = Journey.On(s)) != null ? f.At(s, 960, 553) : Middle(s); }
                if (at == null) { if (++gone > 1) return; Rest(200); continue; }
                gone = 0; n++;
                // The X hangs on a tassel. That starts to swing when the mouse arrives, and the game loses a press at that moment.
                if (window) { if (!hands.Turn(at.Value, 0)) throw new Back(); Rest(450); }
                Press(at.Value); Rest(400);
            }
        }

        /// <summary>The place of the window, from the last look that read it.</summary>
        Fit rolled;
        /// <summary>The window as soon as it can be read like this, or null.</summary>
        RewardPage Rolled(int looks, Func<RewardPage, bool> so)
        {
            for (int n = 0; n < looks; n++)
            {
                if (n > 0) Rest(250); RewardPage p; using (Sight s = Glance()) p = ReadRewards(reader, s.Game, peeks++, out rolled);
                if (p != null && p.Playtime && p.Played != null) times.Add(new[] { p.Played, p.Resets }); if (p != null && so(p)) return p;
            }
            return null;
        }
        /// <summary>Goes to one of the two pages. Null when that does not work.</summary>
        RewardPage ToPage(RewardVisit v, bool daily)
        {
            for (int n = 0; n < 3; n++)
            {
                RewardPage p = Rolled(5, q => q.Daily || q.Playtime); if (p == null) return null; v.Opened = true; if (daily ? p.Daily : p.Playtime) return p;
                Press(daily ? p.ToDaily : p.ToPlaytime); Rest(350);
            }
            return null;
        }

        void ClaimDaily(RewardVisit v)
        {
            RewardPage p = ToPage(v, true); if (p == null) return; int day = 0; Func<RewardPage, bool> clear = q => q.Daily && (q.Claimed || q.Claim != null); if (!clear(p) && (p = Rolled(5, clear)) == null) return;
            bool asked = false;
            for (int n = 0; !p.Claimed; n++)
            {
                if (n > 1) return; if (p.Day > 0) day = p.Day;
                Press(p.Claim.Value); asked = true; Rest(350); if ((p = Rolled(6, q => q.Claimed) ?? Rolled(5, clear)) == null) return;
            }
            v.Daily = true; v.Resets = p.Resets; if (asked) v.Day = day > 0 ? day : p.Day > 0 ? p.Day : -1;
        }

        void ClaimPlaytime(RewardVisit v)
        {
            RewardPage page = ToPage(v, false); if (page == null) return; PointF middle = page.Middle; Fit f = rolled;
            // The list stays where it was left, so first to its top.
            if (!hands.Turn(middle, 20)) throw new Back(); Rest(400); RewardRow[] rows = Lines(f, true);
            for (int n = 0; n < 5 && Most(times.Select(x => x[0])) == null; n++) using (Sight s = Glance()) Today(s.Game, f, n);
            if (rows == null) return;
            const int Open = 0, Stamped = 1, Left = 2; int[] state = new int[9], pressed = new int[9], none = new int[9]; int asked = -1, odd = 0, before = -1, same = 0;
            for (int step = 0; step < 60; step++)
            {
                foreach (RewardRow r in rows)
                {
                    if (r.Stamped) { if (r.Number == asked) { v.Took.Add(r.Name); asked = -1; odd = 0; } state[r.Number] = Stamped; }
                    // The rows stand in the order of their time. When one is not reached yet, the ones below are not either. That takes two looks, because something may lie over the button.
                    else if (!r.Button && r.Number != asked && ++none[r.Number] > 1) for (int n = r.Number; n < 9; n++) if (state[n] == Open && n != asked) state[n] = Left;
                }
                // First the one that was pressed: only its stamp tells that it is claimed.
                int next = asked >= 0 ? asked : Array.IndexOf(state, Open); if (next < 0) break;
                RewardRow row = rows.FirstOrDefault(r => r.Number == next);
                if (row == null)
                {
                    // Out of sight. The game moves the list by itself too: after a press at its lower end it went up by one row. One notch is about one row.
                    int first = rows[0].Number; same = first == before ? same + 1 : 0; before = first; if (same > 2) { state[next] = Left; asked = -1; same = 0; continue; }
                    double too = FirstRow + NextRow * (rows[0].Number - next) - rows[0].Y - 16; int notches = (int)Math.Ceiling(too / 100); if (notches == 0) notches = next < first ? 1 : -1;
                    if (!hands.Turn(middle, notches)) throw new Back(); Rest(400); if ((rows = Lines(f, false)) == null) return; continue;
                }
                same = 0; before = -1;
                if (row.Claim == null)
                {
                    // Sparks of the fight fly over the window and cover a word for a moment.
                    if (++odd > 4) { state[next] = Left; asked = -1; odd = 0; continue; }
                    Rest(200); if ((rows = Lines(f, false)) == null) return; continue;
                }
                // A game that does not answer to two presses does not answer to the next ones either.
                if (++pressed[next] > 2) break;
                Press(row.Claim.Value); asked = next; odd = 0;
                if (Stamp(rows, row, f, middle)) { v.Took.Add(row.Name); state[next] = Stamped; asked = -1; } else if ((rows = Lines(f, false)) == null) return;
            }
            v.Playtime = state.All(s => s == Stamped); v.Took = v.Took.OrderBy(name => Array.IndexOf(RewardPage.Names, name)).ToList();
        }
        /// <summary>The visible lines of the list, as soon as they can be read, or null.</summary>
        RewardRow[] Lines(Fit f, bool top)
        {
            for (int n = 0; n < 6; n++)
            {
                if (n > 0) Rest(250);
                // Only the list is read again, because that is much faster than the whole window. A window that is gone shows no names there.
                using (Sight s = Glance())
                {
                    if (top) Today(s.Game, f, n); RewardRow[] rows = Rows(reader, s, f, new double[0], peeks++); if (rows != null) return rows;
                }
            }
            return null;
        }
        /// <summary>Reads the line "Played today" alone.</summary>
        void Today(Bitmap game, Fit f, int look) { RewardPage p = new RewardPage(); if (Times(Line(reader, game, f, 670, 367, 1250, new[] { 1, 1.5, 2, 1.25 }[look % 4]), p)) times.Add(new[] { p.Played, p.Resets }); }
        /// <summary>After a press: waits up to three seconds for the red stamp. That is seen by its color, without reading. False when it does not come, or when the list moves: then the lines have to be read again.</summary>
        bool Stamp(RewardRow[] rows, RewardRow row, Fit f, PointF middle)
        {
            List<RewardRow> others = rows.Where(r => r != row).ToList(); int moved = 0;
            for (int n = 0; n < 14; n++)
            {
                Rest(200); using (Sight s = Glance())
                {
                    // The names of the others still stand where they were. A spark may cover one of them.
                    if (others.Count(r => Alike(r.Label, Dots(s.Game, f, 752, r.Y, 792))) < Math.Max(1, others.Count - 1)) { if (++moved > 1) return false; continue; }
                    moved = 0;
                    if (Share(s.Game, f, 1122, row.Y - 26, 1232, row.Y + 26, true) > .08 && Share(s.Game, f, 1122, row.Y - 26, 1232, row.Y + 26, false) < .4)
                    {
                        row.Stamped = true; row.Button = false; row.Claim = null; row.Label = Dots(s.Game, f, 752, row.Y, 792);
                        // A button that still looks the same still says "Claim". What looks different is read again.
                        foreach (RewardRow r in others.Where(r => r.Claim != null)) if (!Alike(r.Face, Dots(s.Game, f, 1140, r.Y, 1214))) r.Claim = null;
                        return true;
                    }
                }
                // A button below the mouse may look different.
                if (n == 8 && !hands.Turn(middle, 0)) throw new Back();
            }
            return false;
        }
        /// <summary>How light one line of the window is between two places, point by point.</summary>
        static byte[] Dots(Bitmap game, Fit f, double left, double y, double right)
        {
            List<byte> all = new List<byte>(); for (double v = y - 14; v < y + 14; v += 2) for (double u = left; u < right; u += 2) { int a = (int)(f.X + u * f.One), b = (int)(f.Y + v * f.One); Color c = a < 0 || b < 0 || a >= game.Width || b >= game.Height ? Color.Black : game.GetPixel(a, b); all.Add((byte)((c.R + c.G + c.B) / 3)); }
            return all.ToArray();
        }
        static bool Alike(byte[] a, byte[] b) { return a != null && a.Length == b.Length && a.Zip(b, (x, y) => Math.Abs(x - y)).Average() < 6; }

        /// <summary>Reads the open window "Rewards". Null when it is not open or not clear. `look`: each number reads at another size.</summary>
        public static RewardPage ReadRewards(Reader reader, Bitmap game, int look) { Fit f; return ReadRewards(reader, game, look, out f); }
        static RewardPage ReadRewards(Reader reader, Bitmap game, int look, out Fit place)
        {
            double h = game.Height / 1040.0, half = game.Width / 2.0; Sight s = new Sight { Game = game };
            s.Words = Larger(reader, game, new[] { 1.5, 1.9, 1.25 }[look % 3] / h, half - 460 * h, 60 * h, half + 460 * h, 1010 * h);
            Fit f = place = Scroll.On(s); if (f == null) return null; RewardPage p = new RewardPage { ToDaily = f.At(s, 878, 296), ToPlaytime = f.At(s, 1042, 296), Middle = f.At(s, 960, 650), X = f.At(s, 1276, 235) };
            // When a line is not clear, it alone is read once more.
            Func<double, double, double, List<Written>> again = (left, y, right) => Line(reader, game, f, left, y, right, new[] { 1.5, 1, 2 }[look % 3]);
            List<Written> words = Place(s.Words, f); Func<double, List<Written>> line = y => words.Where(w => Math.Abs(w.Y - y) < 14).ToList(); Func<List<Written>, string> text = l => string.Join(" ", l.Select(w => w.Text)); string top = text(line(367));
            p.Playtime = Regex.IsMatch(top, @"\bPlayed|\bResets"); p.Daily = !p.Playtime && Regex.IsMatch(top, @"\b(claimed|Come back|tomorrow|Log in|climb|starts over)\b");
            if (p.Daily)
            {
                double light = Share(game, f, 835, 842, 1085, 894, false); List<Written> low = line(868); if (!Regex.IsMatch(text(low), @"\bClaim Day \d\b|\bNext in \d+:\d\d:\d\d\b")) low = again(842, 868, 1078);
                string button = text(low); bool claim = low.Any(w => w.Text == "Claim" && Math.Abs(w.X - 920) < 15 && Math.Abs(w.Y - 867) < 12);
                Match day = Regex.Match(button, @"\bClaim Day (\d)\b"); if (!day.Success) day = Regex.Match(top, @"\bDay (\d) claimed"); if (day.Success) p.Day = int.Parse(day.Groups[1].Value);
                if (claim && light > .7 && Regex.IsMatch(button, @"\bClaim Day\b")) p.Claim = f.At(s, 960, 868);
                Match next = Regex.Match(button, @"\bNext in (\d+):(\d\d):(\d\d)\b"); if (next.Success) p.Resets = new TimeSpan(int.Parse(next.Groups[1].Value), int.Parse(next.Groups[2].Value), 0);
                p.Claimed = !claim && light < .7 && (Regex.IsMatch(top, @"\bclaimed\b") || Regex.IsMatch(button, @"\bNext in\b"));
            }
            if (p.Playtime)
            {
                if (!Times(line(367), p)) Times(again(670, 367, 1250), p);
                // Nobody has played longer than the day is old.
                if (p.Played != null && p.Resets != null && p.Played + p.Resets > TimeSpan.FromMinutes(24 * 60 + 3)) p.Played = p.Resets = null;
                p.Rows = Rows(reader, s, f, words.Where(w => w.Text == "Claim" && Math.Abs(w.X - 1177) < 20).Select(w => w.Y).ToArray(), look);
            }
            return p;
        }
        /// <summary>A word and its place in the window, as in a game of 1920 x 1040.</summary>
        class Written { public string Text; public double Left, Right, Y; public double X { get { return (Left + Right) / 2; } } }
        static List<Written> Place(IEnumerable<Word> all, Fit f) { return all.Select(w => new Written { Text = w.Text, Left = (w.At.X - f.X) / f.One, Right = (w.At.Right - f.X) / f.One, Y = (w.At.Y + w.At.Height / 2.0 - f.Y) / f.One }).Where(w => w.X > 610 && w.X < 1310 && w.Text.Any(char.IsLetterOrDigit)).OrderBy(w => w.X).ToList(); }
        static List<Written> Line(Reader reader, Bitmap game, Fit f, double left, double y, double right, double large) { return Place(Larger(reader, game, large / f.One, f.X + left * f.One, f.Y + (y - 23) * f.One, f.X + right * f.One, f.Y + (y + 23) * f.One), f); }
        /// <summary>The line "Played today: 4h 3m, Resets in 19h 56m". It stands in the middle, and its words close together. So a word that was overlooked leaves a gap, and then the line counts as not clear.</summary>
        static bool Times(List<Written> l, RewardPage p)
        {
            int today = l.FindIndex(w => w.Text.StartsWith("today")), resets = l.FindIndex(w => w.Text == "Resets"); if (today != 1 || l[0].Text != "Played" || resets < 3 || resets > 4 || l.Count < resets + 3 || l.Count > resets + 4 || l[resets + 1].Text != "in") return false;
            if (Math.Abs(l[0].Left + l[l.Count - 1].Right - 1920) > 24 || l[resets].Left - l[resets - 1].Right > 72) return false;
            for (int n = 1; n < l.Count; n++) if (n != resets && l[n].Left - l[n - 1].Right > 20) return false;
            p.Played = Span(l.Skip(2).Take(resets - 2)); p.Resets = Span(l.Skip(resets + 2)); return p.Played != null;
        }
        /// <summary>"4h 3m", "56m" or "3h" as a time, or null. In small letters an h is sometimes read as 11, and an m as 111 or rn. Of two words the first is hours and the second minutes, so that is no riddle.</summary>
        static TimeSpan? Span(IEnumerable<Written> words)
        {
            string[] all = words.Select(w => w.Text.Replace('O', '0').Replace('o', '0').Replace('l', '1').Replace('I', '1')).ToArray(); int hours = 0, minutes = 0; if (all.Length > 2) return null;
            Match h = Regex.Match(all[0], all.Length > 1 ? @"\A(\d{1,2}?)(h|11)\z" : @"\A(\d{1,2})h\z"), m = Regex.Match(all[all.Length - 1], all.Length > 1 ? @"\A(\d{1,2}?)(m|[rt]n|111)\z" : @"\A(\d{1,2})(m|[rt]n)\z"), s = Regex.Match(all[0], @"\A(\d{1,2})s\z");
            if (all.Length > 1 ? !h.Success || !m.Success : !h.Success && !m.Success && !s.Success) return null; if (h.Success) hours = int.Parse(h.Groups[1].Value); if (m.Success) minutes = int.Parse(m.Groups[1].Value);
            return hours > 24 || minutes > 59 ? (TimeSpan?)null : new TimeSpan(hours, minutes, 0);
        }

        /// <summary>The visible lines of the list. The nine names stand always in the same order and at the same distance, so two that are read tell where all of them are. `claims`: where the word Claim was read already.</summary>
        static RewardRow[] Rows(Reader reader, Sight s, Fit f, double[] claims, int look)
        {
            // The names and the buttons, each alone. The pictures between them would only disturb.
            Func<double, double, double, List<Written>> strip = (left, right, large) => Place(Larger(reader, s.Game, large / f.One, f.X + left * f.One, f.Y + 398 * f.One, f.X + right * f.One, f.Y + 908 * f.One), f);
            List<double> downs = new List<double>(); List<Written> names = strip(690, 862, new[] { 2.2, 1.5, 1.7 }[look % 3]); claims = claims.Concat(strip(1112, 1242, new[] { 1.5, 2, 1.25 }[look % 3]).Where(w => w.Text == "Claim" && Math.Abs(w.X - 1177) < 20).Select(w => w.Y)).ToArray();
            foreach (Written w in names)
            {
                Written unit = names.FirstOrDefault(o => o.Left > w.Right && o.Left - w.Right < 25 && Math.Abs(o.Y - w.Y) < 12); if (unit == null) continue;
                int number = Array.IndexOf(RewardPage.Names, w.Text.Replace('I', '1').Replace('l', '1').Replace("()", "0").Replace('O', '0') + (unit.Text.StartsWith("mi") || unit.Text.StartsWith("rn") ? " min" : !unit.Text.StartsWith("ho") ? "" : w.Text == "2" || w.Text == "3" ? " hours" : " hour")); if (number < 0) continue;
                double down = FirstRow + NextRow * number - unit.Y; if (down > -12 && down < Deepest + 12) downs.Add(down);
            }
            // Those that agree. A name that says something else was misread.
            List<double> most = downs.Select(d => downs.Where(o => Math.Abs(o - d) < 8).ToList()).OrderByDescending(l => l.Count).FirstOrDefault(); if (most == null || most.Count < 2 || most.Count * 2 <= downs.Count) return null;
            double at = most.Average(); List<RewardRow> rows = new List<RewardRow>();
            for (int n = 0; n < 9; n++)
            {
                double y = FirstRow + NextRow * n - at; if (y < 432 || y > 888) continue;
                RewardRow r = new RewardRow { Number = n, Y = y, Label = Dots(s.Game, f, 752, y, 792), Stamped = Share(s.Game, f, 1122, y - 26, 1232, y + 26, true) > .08, Button = Share(s.Game, f, 1122, y - 26, 1232, y + 26, false) > .6 };
                if (r.Button && !r.Stamped && claims.Any(c => Math.Abs(c - y) < 14)) { r.Claim = f.At(s, 1177, y); r.Face = Dots(s.Game, f, 1140, y, 1214); }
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
