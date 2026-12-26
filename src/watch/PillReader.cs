using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Cultivation
{
    /// <summary>Reads the pill page of the game (Alchemy, tab Pills) from its picture. The reader of Windows only finds the menu. It is too weak for the small numbers there,
    /// so those are compared with the letters of the game itself: a number counts only when it fits well and no other digit fits nearly as well.</summary>
    public static class PillReader
    {
        /// <summary>What the page shows, or null when it is not open or something covers it. Parts that are not clear are null or left out.</summary>
        /// <param name="list">False: without the lines of the list, which is quicker. Rows is empty then.</param>
        public static PillPage Read(Reader reader, Bitmap game, bool list = true)
        {
            Game g; Place at; if (!Open(reader, game, "Pills", out g, out at)) return null;
            PillPage page = new PillPage { Rows = new PillRow[0] }; if (!list) { Now(g, at, page); Right(g, at, page); return page; }
            // Two halves at the same time, and no more: the game needs the processor too.
            Task<PillRow[]> rows = Task.Factory.StartNew(() => Rows(g, at)); try { Now(g, at, page); Right(g, at, page); } finally { try { rows.Wait(); } catch (AggregateException) { } }
            page.Rows = rows.Result; return page;
        }

        // ---- Where the menu is ----

        /// <summary>False when this tab of the menu Alchemy is not open, or when something stands in front of it.</summary>
        internal static bool Open(Reader reader, Bitmap game, string tab, out Game g, out Place at)
        {
            g = null; at = null; if (game.Width < 300 || game.Height < 200) return false;
            g = Menu(reader, game, Array.IndexOf(Tabs, tab), out at); if (g == null) return false;
            // A question of the game makes the paper darker.
            return g.Paper(at.Box(600, 325, 640, 335)) >= 215 && g.Paper(at.Box(1050, 640, 1420, 790)) >= 215;
        }

        /// <summary>The place and the size of the menu. Everything on it has its place, measured in a game of 1920 x 1040.</summary>
        internal class Place
        {
            public double One, Left, Top;
            public double X(double x) { return Left + One * x; }
            public double Y(double y) { return Top + One * y; }
            public Rectangle Box(double x, double y, double right, double bottom) { return Rectangle.FromLTRB((int)Math.Floor(X(x)), (int)Math.Floor(Y(y)), (int)Math.Ceiling(X(right)), (int)Math.Ceiling(Y(bottom))); }
        }
        static readonly string[] Tabs = { "Refine", "Pills", "Herbs", "Garden", "Shop" };
        /// <summary>Where each of them begins, and where its middle is.</summary>
        static readonly double[] Begins = { 445.5, 543.5, 648.5, 743.5, 854 }, Middles = { 470, 564, 672, 772, 873 };
        /// <summary>The middle of its letters. Beside "Pills" stands how many there are, so its place is not exact.</summary>
        static double Center(int tab) { return Begins[tab] + TabSize * Shape.Wide(Tabs[tab]) / 2; }
        const double TabLine = 315, TabSize = 20;

        /// <summary>Where it was the last time, in a game of this size.</summary>
        class Memory { public int W, H; public Place At; }
        static volatile Memory last;
        /// <summary>The game makes the window smaller or larger with its UI scale, but gives each text a size of its own: small letters stay larger than their window, and long lines are squeezed.
        /// So each text has a factor here, found once and then known as long as the menu keeps its size.</summary>
        static readonly ConcurrentDictionary<string, double> factors = new ConcurrentDictionary<string, double>(); static double factorsOf;
        static void Sized(double one) { if (Math.Abs(one / Math.Max(.01, factorsOf) - 1) > .012) { factors.Clear(); factorsOf = one; } }
        /// <summary>What it most likely is, measured in the real game at UI scales from 60 to 120 %. Many letters are as large in a small window as in a large one.</summary>
        static double Likely(string name, double one)
        {
            switch (name) { case "tabs": case "count": case "take": case "herb": case "button": return 1 / one; case "line": case "running": return one > .87 ? 1 / one : 1.13; case "head": return one > .85 ? 1 / one : 1.28; case "now Qi": return 1.08; case "now Physique": case "have": return .95; default: return 1; }
        }
        /// <summary>For the tests: like a new start.</summary>
        internal static void Forget(bool really) { if (really) { last = null; factors.Clear(); factorsOf = 0; } }
        /// <summary>The picture that is read, and where the menu is in it. Null when this tab is not open.</summary>
        static Game Menu(Reader reader, Bitmap game, int tab, out Place at)
        {
            // The reader of Windows needs longer than all the rest, so first a look at the place where the menu was, and where it stands in a large window.
            Memory old = last; double usual = game.Height / 1040.0; List<Place> known = new List<Place>(); if (old != null && old.W == game.Width && old.H == game.Height) known.Add(old.At); known.Add(new Place { One = usual, Left = game.Width / 2.0 - 960 * usual });
            Game g = null; double small = 0;
            for (int way = -known.Count; way < 3; way++)
            {
                at = way < 0 ? known[way + known.Count] : Guess(Words(reader, game, way)); if (at == null) continue;
                // A large picture shows nothing more, it only takes longer.
                double scale = at.One > 1.12 ? 1 / at.One : 1; if (g == null || Math.Abs(scale - small) > 1e-9) { small = scale; if (scale == 1) g = new Game(game); else using (Bitmap b = Large(game, new Rectangle(0, 0, game.Width, game.Height), scale)) g = new Game(b); }
                at = new Place { One = at.One * scale, Left = at.Left * scale, Top = at.Top * scale };
                // The boxes of the reader are rough, the letters tell it exactly.
                Found[] tabs = null; for (int n = way < 0 ? 1 : 0; n < 2 && at != null; n++) { tabs = Titles(g, at, n == 0 ? 7 : 2); at = Exact(tabs); }
                if (at == null) continue; Sized(at.One);
                last = new Memory { W = game.Width, H = game.Height, At = new Place { One = at.One / scale, Left = at.Left / scale, Top = at.Top / scale } };
                // The open one is golden, the others are gray, and black below the mouse.
                Place here = at; return tabs[tab] != null && Golden(g, here, tabs[tab]) && Enumerable.Range(0, 5).All(n => n == tab || tabs[n] == null || !Golden(g, here, tabs[n])) ? g : null;
            }
            at = null; return null;
        }
        static List<Word> Words(Reader reader, Bitmap game, int way)
        {
            Rectangle part = new Rectangle(game.Width / 8, 0, game.Width * 5 / 8, game.Height / 2); double large = way == 0 ? Math.Max(1, 1100.0 / game.Height) : way == 1 ? 1600.0 / game.Height : 2000.0 / game.Height;
            using (Bitmap b = Large(game, part, large)) return reader.Words(b).Select(w => new Word { Text = w.Text, At = new Rectangle((int)(part.X + w.At.X / large), (int)(part.Y + w.At.Y / large), (int)(w.At.Width / large), (int)(w.At.Height / large)) }).ToList();
        }
        static Bitmap Large(Bitmap from, Rectangle part, double scale)
        {
            Bitmap b = new Bitmap((int)(part.Width * scale), (int)(part.Height * scale), PixelFormat.Format32bppRgb);
            using (Graphics g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(from, new Rectangle(0, 0, b.Width, b.Height), part.X, part.Y, part.Width, part.Height, GraphicsUnit.Pixel); }
            return b;
        }
        /// <summary>The titles of the tabs stand in one line, and the distance between two of them tells the size.</summary>
        static Place Guess(List<Word> words)
        {
            var seen = words.Select(w => new { N = Array.IndexOf(Tabs, Regex.Replace(w.Text, "[^A-Za-z]", "")), X = w.At.X + w.At.Width / 2.0, Bottom = (double)w.At.Bottom, w.At.Height }).Where(w => w.N >= 0).ToList(); Place best = null; int most = 1;
            foreach (var a in seen) foreach (var b in seen)
            {
                if (a.N >= b.N || Math.Abs(a.Bottom - b.Bottom) > a.Height) continue;
                double one = (b.X - a.X) / (Middles[b.N] - Middles[a.N]); if (one < .3 || one > 4) continue;
                Place p = new Place { One = one, Left = a.X - one * Middles[a.N], Top = (a.Bottom + b.Bottom) / 2 - one * TabLine };
                int count = seen.Where(w => Math.Abs(p.X(Middles[w.N]) - w.X) < 12 * one && Math.Abs(p.Y(TabLine) - w.Bottom) < 10 * one).Select(w => w.N).Distinct().Count(); if (count > most) { most = count; best = p; }
            }
            return best;
        }
        static Found[] Titles(Game g, Place at, double far)
        {
            Strip s = new Strip(g, at.Box(412, 285, 930, 332), at.One);
            return Enumerable.Range(0, 5).Select(n => { double much = n == 1 ? far + 8 : far; return s.Find("tabs", TabSize, at.Y(TabLine), far, k => at.X(Center(n) - TabSize * k * Shape.Wide(Tabs[n]) / 2 - much), k => at.X(Center(n) - TabSize * k * Shape.Wide(Tabs[n]) / 2 + much), Tabs[n]); }).Select(f => f != null && f.Fits > .6 ? f : null).ToArray();
        }
        static Place Exact(Found[] tabs)
        {
            int[] n = Enumerable.Range(0, 5).Where(i => tabs[i] != null && i != 1).ToArray(); if (n.Length < 3) return null; Func<int, double> middle = i => (tabs[i].Left + tabs[i].Right) / 2, line = i => tabs[i].Line;
            double mx = n.Average(i => Center(i)), my = n.Average(middle), one = n.Sum(i => (Center(i) - mx) * (middle(i) - my)) / n.Sum(i => (Center(i) - mx) * (Center(i) - mx)); double base1 = n.Select(line).OrderBy(y => y).ElementAt(n.Length / 2), large = n.Select(i => tabs[i].K).OrderBy(k => k).ElementAt(n.Length / 2);
            // Larger letters keep their middle, so they stand a little lower.
            Place p = new Place { One = one, Left = my - one * mx, Top = base1 - one * (TabLine + Lower(TabSize, large)) };
            return one > .2 && n.All(i => Math.Abs(p.X(Center(i)) - middle(i)) < 2.5 * Math.Max(1, one) && Math.Abs(base1 - tabs[i].Line) < 2 * Math.Max(1, one)) ? p : null;
        }
        static bool Golden(Game g, Place at, Found f) { return g.Gold(Rectangle.FromLTRB((int)f.Left, (int)(f.Line - 14 * at.One * f.K), (int)f.Right + 1, (int)f.Line + 1)) > 30; }

        /// <summary>Larger letters keep their middle, so the line they stand on is that much lower.</summary>
        static double Lower(double size, double k) { return .33 * size * (k - 1); }

        // ---- The three parts of the page ----

        static readonly string[] Factors = { "x#.##", "x##.##" }, Kinds = { "Qi", "Physique" }, Gains = { "x#.## Qi", "x##.## Qi", "x#.## Physique", "x##.## Physique" };
        const double Least = .8, Clear = .3;
        /// <summary>1 to 20 with two decimals, or 0.</summary>
        static double Factor(Found f) { double d; return f != null && f.Sure && double.TryParse(f.Text.Split(' ')[0].Substring(1), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out d) && d >= 1 && d <= 20 ? d : 0; }
        /// <summary>"37:30": minutes and seconds, or null.</summary>
        static TimeSpan? Time(Found f, int most)
        {
            if (f == null || !f.Sure) return null; Match m = Regex.Match(f.Text, @"(\d+):(\d\d)\z"); int minutes = int.Parse(m.Groups[1].Value), seconds = int.Parse(m.Groups[2].Value);
            return seconds > 59 || m.Groups[1].Length > 1 && m.Groups[1].Value[0] == '0' ? (TimeSpan?)null : new TimeSpan(0, minutes, seconds) <= TimeSpan.FromMinutes(most) ? new TimeSpan(0, minutes, seconds) : (TimeSpan?)null;
        }
        static readonly string[] Times = { "#:##", "##:##", "###:##" }, ForTimes = { "#:##", "##:##", "###:##", "for #:##", "for ##:##", "for ###:##" }, Days = { "####:##", "#####:##" };

        /// <summary>The lines of the list. Only those with their whole frame are fully visible.</summary>
        static PillRow[] Rows(Game g, Place at)
        {
            List<PillRow> all = new List<PillRow>();
            // The space between the buttons and the box above them has the same height, so the first one is looked at when the letters are known.
            List<double> frames = Frames(g, at.Box(512, 380, 738, 892), at.One, 28.5); if (frames.Count > 1) { frames.Add(frames[0]); frames.RemoveAt(0); }
            foreach (double y in frames)
            {
                double top = (y - at.Top) / at.One; Strip s = new Strip(g, at.Box(500, top + 2, 800, top + 26), at.One) { Gray = true }; double line = y + 18 * at.One;
                // Both together, because the time alone could look like a factor.
                Found gain = s.Find("line", 16, line, 1.6, k => at.X(545), k => at.X(655), Gains); double times = Factor(gain); if (times == 0) continue;
                line = gain.Line; double size = 16 * gain.K; Found lasts = s.Read(size, line, .5, gain.Right, gain.Right + 14 * at.One * gain.K, ForTimes); TimeSpan? adds = Time(lasts, 120); if (adds == null || adds < TimeSpan.FromMinutes(1)) continue;
                // "Qi and Physique" or anything else that is not known.
                // Further right the label above comes down to the line, so only the lower half of the letters counts there.
                if (!s.Blank(line, size, gain.Right, lasts.Left) || !s.Blank(line, size, lasts.Right, Math.Min(at.X(740), lasts.Right + 14 * at.One)) || !s.Blank(line, size * .6, lasts.Right, at.X(792))) continue;
                int count = Count(g, at, top); if (count == 0) continue;
                all.Add(new PillRow { Kind = gain.Text.Split(' ')[1], Times = times, Adds = adds.Value, Count = count, At = g.Part(at.X(662), y), Icon = Fades(g, at, y) ? null : g.Small(at.X(477), line - (18 + Lower(16, gain.K)) * at.One, at.One) });
            }
            return all.OrderBy(o => o.At.Y).ToArray();
        }
        /// <summary>At the ends of the list the lines fade into the paper: then one of the two lines of the frame is much paler than the other. The upper one is always a little darker.</summary>
        static bool Fades(Game g, Place at, double y)
        {
            double upper = 0, lower = 0; foreach (int way in new[] { -1, 1 })
            {
                double[] ink = g.Across(Rectangle.FromLTRB((int)at.X(512), (int)Math.Floor(y + (way * 28.5 - 3.5) * at.One), (int)at.X(738), (int)Math.Ceiling(y + (way * 28.5 + 3.5) * at.One))); double dark = ink.Max() - ink.Min(); if (way < 0) upper = dark; else lower = dark;
            }
            // Measured from 60 to 120 % UI Scale: at least .40 for a whole line, at most .27 for a fading one.
            return upper < .5 * lower || lower < .34 * upper;
        }
        /// <summary>The middle of each frame in this part of the picture that can be seen above and below. `half`: from its middle to its edge.</summary>
        internal static List<double> Frames(Game g, Rectangle r, double one, double half)
        {
            double[] ink = g.Across(r); List<KeyValuePair<double, double>> found = new List<KeyValuePair<double, double>>(); int near = Math.Max(2, (int)Math.Round(4 * one));
            // Brighter on both sides of it. The golden frame of the chosen line shines over to the next one, so not only the points at that distance count.
            double[] edge = Enumerable.Range(0, ink.Length).Select(y => { double above = ink[y], below = ink[y]; for (int d = 1; d <= near; d++) { above = Math.Min(above, ink[Math.Max(0, y - d)]); below = Math.Min(below, ink[Math.Min(ink.Length - 1, y + d)]); } return ink[y] - Math.Max(above, below); }).ToArray();
            Func<double, double> best = y => { double most = 0; for (int i = (int)Math.Ceiling(y - 1.3 * one); i <= y + 1.3 * one; i++) if (i >= 0 && i < edge.Length) most = Math.Max(most, edge[i]); return most; };
            for (double y = (half - .5) * one; y < ink.Length; y += .5) { double fits = Math.Min(best(y - half * one), best(y + half * one)); if (fits > 8.5) found.Add(new KeyValuePair<double, double>(y, fits)); }
            List<double> all = new List<double>();
            // Neighbors that are one line of the list.
            for (int n = 0; n < found.Count; ) { int m = n; while (m + 1 < found.Count && found[m + 1].Key - found[m].Key < 1.1) m++; double most = found.Skip(n).Take(m - n + 1).Max(f => f.Value); double[] top = found.Skip(n).Take(m - n + 1).Where(f => f.Value > most * .9).Select(f => f.Key).ToArray(); all.Add(r.Y + .5 + (top[0] + top[top.Length - 1]) / 2); n = m + 1; }
            return all;
        }
        /// <summary>"x3" at the right end, or 0. The frame goes through its last digit, but only as a pale line from top to bottom.</summary>
        static int Count(Game g, Place at, double top)
        {
            Strip s = new Strip(g, at.Box(832, top - 15, 888, top + 15), at.One, 0, true); double line = at.Y(top + 6);
            Found f = s.Find("count", 18, line, 2.2, k => at.X(k > 1.1 ? 833 : 838), k => at.X(872), "x#", "x##", "x###"); if (f == null || !f.Sure || f.Text[1] == '0' || Math.Abs(f.Right - at.X(883.5)) > 3 * at.One || !s.Blank(f.Line, 18 * f.K, at.X(833), f.Left)) return 0;
            return int.Parse(f.Text.Substring(1));
        }

        /// <summary>No box "Running now" at all: the list is at its very top, and the buttons "All", "Qi" and "Physique" stand where the box would be. A list that is only scrolled down is not that.</summary>
        static bool Gone(Game g, Place at)
        {
            // The bar beside the list shows how far it is scrolled. Without a bar there is nothing to scroll.
            bool[] bar = Enumerable.Range(0, 124).Select(n => g.Tan(at.Box(895, 387 + 4 * n, 898, 389 + 4 * n))).ToArray(); if (!bar[1] && bar.Any(b => b)) return false;
            foreach (string name in Kinds)
            {
                Found f = null; Rectangle r = at.Box(name == "Qi" ? 610 : 762, 388, name == "Qi" ? 728 : 878, 420); double x = (name == "Qi" ? 661.5 : 793.5) + 8 * Shape.Wide(name), y = at.Y(409);
                // The chosen one has light letters on brown.
                foreach (bool light in new[] { false, true }) { Found one = new Strip(g, r, at.One, light ? 2 : 0, false, light).Find("button", 16, y, 5, k => at.X(x - 8 * k * Shape.Wide(name) - 4), k => at.X(x - 8 * k * Shape.Wide(name) + 4), name); if (one != null && one.Sure) f = one; }
                if (f == null) return false;
            }
            return true;
        }

        /// <summary>The box "Running now". It is above the list and goes away with it when that is scrolled.</summary>
        static void Now(Game g, Place at, PillPage page)
        {
            Strip s = new Strip(g, at.Box(446, 385, 890, 434), at.One); Found title = s.Find("running", 16, at.Y(400), 5, k => at.X(449), k => at.X(455), "Running now");
            if (title == null || !title.Sure) { if (Gone(g, at)) { page.Qi = new Running(); page.Physique = new Running(); } return; }
            double line = title.Line + (23 - Lower(16, title.K)) * at.One; Dictionary<string, Running> all = new Dictionary<string, Running>(); List<double[]> parts = new List<double[]>(); s = new Strip(g, at.Box(446, (line - at.Top) / at.One - 17, 890, (line - at.Top) / at.One + 8), at.One);
            foreach (string name in Kinds)
            {
                Found kind = s.Find("now " + name, 18, line, 2.4, k => at.X(447), k => at.X(820), name); if (kind == null || !kind.Sure) continue;
                // The whole of it has one size, and the longer text tells it better.
                Running r = null; double end = kind.Right; Found times = s.Near(kind.K, 18, line, 2.4, k => end, k => end + 10 * k * at.One, Factors); double much = times == null ? kind.K : times.K, size = 18 * much;
                if (times != null)
                {
                    // The Fortune Pill lasts for days. Such a long time is looked for only when no short one fits.
                    foreach (string[] some in new[] { Times, Days })
                    {
                        if (r != null) break; Found left = s.Near(much, 18, times.Line - Lower(18, much) * at.One, .6, k => times.Right, k => times.Right + 18 * at.One * much, some); TimeSpan? time = Time(left, 99999); if (Factor(times) == 0 || time == null || time > PillPlan.Full && Factor(times) > 3.005) continue;
                        // "153:30 paused" or "198:29 left".
                        Found word = s.Near(much, 18, times.Line - Lower(18, much) * at.One, .6, k => left.Right, k => left.Right + 14 * at.One * much, "paused", "left"); bool sure = word != null && word.Sure, rests = sure && word.Text == "paused"; end = sure ? word.Right : left.Right;
                        double stands = left.Line; if (sure && s.Blank(stands, size, kind.Right, times.Left) && s.Blank(stands, size, times.Right, left.Left) && s.Blank(stands, size, left.Right, word.Left) && s.Blank(stands, size, word.Right, Math.Min(at.X(889), word.Right + 12 * at.One))) r = new Running { Times = Factor(times), Left = time.Value, Paused = rests };
                    }
                }
                all[name] = r; if (r != null) parts.Add(new[] { kind.Left, end });
            }
            // A kind that is not named has no pill, but only when all that stands there is known.
            double from = at.X(449); bool known = true; foreach (double[] p in parts.OrderBy(p => p[0])) { known &= s.Blank(line, 18, from, p[0]); from = p[1]; } known &= s.Blank(line, 18, from, at.X(887)) && all.Values.All(r => r != null);
            page.Qi = all.ContainsKey("Qi") ? all["Qi"] : known ? new Running() : null; page.Physique = all.ContainsKey("Physique") ? all["Physique"] : known ? new Running() : null;
        }

        static readonly string[] Grades = { "Mortal", "Earth", "Heaven", "Spirit", "Profound", "Immortal", "Divine", "Primordial", "Transcendent", "Sovereign", "Origin", "Dao", "Supreme" };
        static void Right(Game g, Place at, PillPage page)
        {
            Strip s = new Strip(g, at.Box(1019, 426, 1470, 450), at.One) { Gray = true }; double line = at.Y(443); int count = 0; Found have = s.Find("have", 16, line, 2.8, k => at.X(1060), k => at.X(1370), "grade_You have"); double much = have == null ? 1 : have.K, size = 16 * much; if (have != null && have.Sure) have = s.Read(size, have.Line, .5, have.Left - 2 * at.One, have.Left + 2 * at.One, "grade_You have #", "grade_You have ##", "grade_You have ###");
            if (have != null && have.Sure && have.Text[15] != '0' && s.Blank(line, size, have.Right, Math.Min(at.X(1468), have.Right + 14 * at.One)))
            {
                line = have.Line; count = int.Parse(have.Text.Substring(15));
                Found word = null;
                foreach (string w in Grades)
                {
                    double from = have.Left - (4 + 16 * Shape.Wide(w)) * much * at.One; Found f = s.Read(size, line, 1, from - 5 * at.One, from + 5 * at.One, w);
                    if (f != null && f.Sure && s.Blank(line, size, f.Left - 7 * at.One, f.Left) && s.Blank(line, size, f.Right, have.Left) && (word == null || f.Fits > word.Fits)) word = f;
                }
                page.Grade = word != null ? word.Text : s.Blank(line, size, have.Left - 40 * at.One, have.Left) ? null : "?";
            }
            s = new Strip(g, at.Box(1015, 452, 1330, 488), at.One); Found times = s.Find("times", 25.5, at.Y(478), 3.5, k => at.X(1017), k => at.X(1028), Factors);
            if (count > 0 && Factor(times) > 0)
            {
                line = times.Line; size = 25.5 * times.K; Found kind = s.Read(size, line, 1, times.Right, times.Right + 14 * times.K * at.One, Kinds); Strip below = new Strip(g, at.Box(1015, 488, 1330, 519), at.One); Found lasts = below.Find("lasts", 18, at.Y(507.5), 4, k => at.X(1018), k => at.X(1028), "for #:##", "for ##:##", "for ###:##"); TimeSpan? adds = Time(lasts, 120);
                if (kind != null && kind.Sure && adds != null && adds >= TimeSpan.FromMinutes(1) && s.Blank(line, size, times.Right, kind.Left) && s.Blank(line, size, kind.Right, at.X(1328)) && below.Blank(lasts.Line, 18 * lasts.K, lasts.Right, at.X(1328)))
                    page.Chosen = new PillRow { Kind = kind.Text, Times = Factor(times), Adds = adds.Value, Count = count };
            }
            if (!g.Brown(at.Box(1060, 832, 1140, 866)) || !g.Brown(at.Box(1360, 832, 1440, 866))) return;
            // It stands in the middle, and the time behind it can be shorter or longer.
            Func<double, string, double> begins = (k, text) => 1248.5 - 21 * k * Shape.Wide(text) / 2; s = new Strip(g, at.Box(1110, 830, 1390, 868), at.One, 2, false, true); Found take = s.Find("take", 21, at.Y(855.5), 2.8, k => at.X(begins(k, "Take (adds 000:00)") - 3), k => at.X(begins(k, "Take (adds 0:00)") + 6), "Take (adds"); bool so = take != null && take.Sure;
            // While no pill of this kind works, only the word stands there, in the middle.
            if (!so) { take = s.Find("take", 21, at.Y(855.5), 2.8, k => at.X(begins(k, "Take") - 4), k => at.X(begins(k, "Take") + 4), "Take"); so = take != null && take.Sure && s.Blank(take.Line, 21 * take.K, at.X(1130), take.Left) && s.Blank(take.Line, 21 * take.K, take.Right, at.X(1370)); }
            if (so) page.Take = g.Part(at.X(1248), at.Y(849));
        }

        // ---- The picture ----

        internal class Game
        {
            readonly int w, h; readonly byte[] c;
            public Game(Bitmap from)
            {
                w = from.Width; h = from.Height; c = new byte[4 * w * h]; BitmapData d = from.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
                for (int y = 0; y < h; y++) Marshal.Copy(IntPtr.Add(d.Scan0, y * d.Stride), c, 4 * w * y, 4 * w);
                from.UnlockBits(d);
            }
            public int High { get { return h; } }
            public PointF Part(double x, double y) { return new PointF((float)(x / w), (float)(y / h)); }
            /// <summary>How much red (0), green (1) or blue (2) there is. Outside of the picture it is the edge.</summary>
            public int Color(int x, int y, int which) { return c[4 * (Math.Max(0, Math.Min(h - 1, y)) * w + Math.Max(0, Math.Min(w - 1, x))) + 2 - which]; }
            /// <summary>0 for gray, more for a color.</summary>
            public int Colorful(int x, int y) { int a = Color(x, y, 0), b = Color(x, y, 1), c = Color(x, y, 2); return Math.Max(a, Math.Max(b, c)) - Math.Min(a, Math.Min(b, c)); }
            /// <summary>How often each red is there.</summary>
            int[] Reds(Rectangle r) { int[] many = new int[256]; for (int y = r.Y; y < r.Bottom; y++) for (int x = r.X; x < r.Right; x++) many[Color(x, y, 0)]++; return many; }
            /// <summary>The value that this part of all lies below.</summary>
            static int At(int[] many, double part) { int least = (int)(many.Sum() * part), so = 0, v = 0; while (v < 255 && (so += many[v]) <= least) v++; return v; }
            /// <summary>How bright it usually is there.</summary>
            public int Paper(Rectangle r) { return At(Reds(r), .5); }
            /// <summary>How much more red than blue the letters there have.</summary>
            public double Gold(Rectangle r)
            {
                double red = 0, blue = 0; int n = 0; int[] all = Reds(r); int paper = At(all, .75), letter = At(all, .02);
                for (int y = r.Y; y < r.Bottom; y++) for (int x = r.X; x < r.Right; x++) if (Color(x, y, 0) < letter + (paper - letter) / 3) { red += Color(x, y, 0); blue += Color(x, y, 2); n++; }
                return n == 0 ? 0 : (red - blue) / n;
            }
            /// <summary>The bar beside a list.</summary>
            public bool Tan(Rectangle r) { int tan = 0; for (int y = r.Y; y < r.Bottom; y++) for (int x = r.X; x < r.Right; x++) if (Color(x, y, 0) - Color(x, y, 2) > 28) tan++; return tan * 10 > r.Width * r.Height * 6; }
            /// <summary>A brown button.</summary>
            public bool Brown(Rectangle r) { int brown = 0; for (int y = r.Y; y < r.Bottom; y++) for (int x = r.X; x < r.Right; x++) { int red = Color(x, y, 0), green = Color(x, y, 1), blue = Color(x, y, 2); if (red > 80 && red > green * 1.2 && green > blue * 1.2) brown++; } return brown * 10 > r.Width * r.Height * 7; }
            /// <summary>The small picture with its middle there, 38 points wide in a game of 1920 x 1040, as `PillRow.IconSide` times as many colors.</summary>
            public byte[] Small(double x, double y, double one)
            {
                const int n = PillRow.IconSide, many = 5; byte[] all = new byte[3 * n * n]; double cell = 38 * one / n; int at = 0;
                for (int v = 0; v < n; v++) for (int u = 0; u < n; u++) for (int which = 0; which < 3; which++)
                {
                    // A little more than its own place, so that a shift by a part of a point changes little.
                    double sum = 0; for (int j = 0; j < many; j++) for (int i = 0; i < many; i++) sum += Between(x + (u + .5 - n / 2.0 + 1.6 * ((i + .5) / many - .5)) * cell - .5, y + (v + .5 - n / 2.0 + 1.6 * ((j + .5) / many - .5)) * cell - .5, which);
                    all[at++] = (byte)Math.Round(sum / many / many);
                }
                return all;
            }
            double Between(double x, double y, int which) { int a = (int)Math.Floor(x), b = (int)Math.Floor(y); double u = x - a, v = y - b; return (Color(a, b, which) * (1 - u) + Color(a + 1, b, which) * u) * (1 - v) + (Color(a, b + 1, which) * (1 - u) + Color(a + 1, b + 1, which) * u) * v; }
            /// <summary>For each line of the picture how dark three quarters of it are at least. Letters have gaps, a frame has none.</summary>
            public double[] Across(Rectangle r)
            {
                double[] all = new double[r.Height]; int[] many = new int[256];
                for (int y = 0; y < r.Height; y++) { Array.Clear(many, 0, 256); for (int x = 0; x < r.Width; x++) many[255 - Math.Min(Color(r.X + x, r.Y + y, 0), Math.Min(Color(r.X + x, r.Y + y, 1), Color(r.X + x, r.Y + y, 2)))]++; int so = 0, v = 0; while ((so += many[v]) <= r.Width / 4) v++; all[y] = v; }
                return all;
            }
        }

        /// <summary>A text that was found.</summary>
        internal class Found
        {
            public string Text; public double Left, Right, Line;
            /// <summary>How much larger or smaller than usual its letters are, beside the menu itself.</summary>
            public double K = 1;
            /// <summary>The way it was asked for, and the line and the letters in quarters of a pixel.</summary>
            public string Way; public int Row; public int[] Places;
            /// <summary>How much of all that is dark there the letters explain, 0 to 1. `Apart`: how much nearer it is to this digit than to the next one, 1 when it is just this one and 0 in the middle between both. `Weak`: how well the worst letter fits.</summary>
            public double Fits, Apart, Weak;
            public bool Sure { get { return Fits >= Least && Apart >= Clear && Weak >= .45; } }
            public override string ToString() { return Text + string.Format(CultureInfo.InvariantCulture, " [{0:0.0}-{1:0.0} at {2:0.00}, fits {3:0.00}, apart {4:0.00}, weak {5:0.00}]", Left, Right, Line, Fits, Apart, Weak); }
        }

        /// <summary>A part of the picture as ink: 0 is paper, 1 is black.</summary>
        internal class Strip
        {
            readonly int left, top, w, h; readonly float[] ink; float[] wide; readonly double one; readonly Game game; const float Dim = .55f; bool gray;
            /// <summary>The letters to read are gray. Words in a color stand beside them and are taken away.</summary>
            public bool Gray
            {
                get { return gray; }
                set { gray = value; for (int i = 0; value && i < ink.Length; i++) ink[i] = (float)(Math.Min(ink[i], 1.25f * Dim) * Math.Max(0, Math.Min(1, (60 - game.Colorful(left + i % w, top + i / w)) / 25.0))); }
            }
            /// <summary>`columns`: the paper of each column alone, for a line from top to bottom behind the letters. `light`: light letters.</summary>
            public Strip(Game g, Rectangle r, double one, int color = 0, bool columns = false, bool light = false)
            {
                left = r.X; top = r.Y; w = r.Width; h = r.Height; this.one = one; game = g; ink = new float[w * h]; int half = columns ? 0 : (int)(10 * one) + 1; int[] many = new int[256];
                byte[] own = new byte[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) own[y * w + x] = (byte)g.Color(left + x, top + y, color);
                Action<int, int> column = (x, add) => { if (x >= 0 && x < w) for (int y = 0; y < h; y++) many[own[y * w + x]] += add; };
                for (int x = 0; x < half; x++) column(x, 1);
                for (int x = 0; x < w; x++)
                {
                    column(x + half, 1); column(x - half - 1, -1); int n = h * (Math.Min(w - 1, x + half) - Math.Max(0, x - half) + 1);
                    // Letters cover less than half of it.
                    int paper = light ? 0 : 255, so = 0; if (light) while ((so += many[paper]) < n * .35) paper++; else while ((so += many[paper]) < n * .35) paper--;
                    for (int y = 0; y < h; y++) { float v = own[y * w + x]; ink[y * w + x] = light ? Math.Max(0, (v - paper) / (255 - paper)) : Math.Max(0, (paper - v) / Math.Max(1, paper)); }
                }
            }

            /// <summary>How well a letter fits at each place of a line, in quarters of a pixel. Filled when needed.</summary>
            class Map
            {
                readonly float[] ink; readonly Shape[] shapes; readonly float[] fits; readonly int row, line; readonly char c; readonly float size;
                public Map(Strip on, char c, float size, int line) { ink = on.Wide(); this.c = c; this.size = size; this.line = line; row = ((line >> 2) + Shape.Margin) * Shape.Line + Shape.Margin; shapes = new Shape[4]; fits = new float[4 * on.w]; for (int i = 0; i < fits.Length; i++) fits[i] = float.NaN; }
                public Shape Of(int x) { return shapes[x & 3] ?? (shapes[x & 3] = Shape.Of(c, size, x & 3, line & 3)); }
                public float Own(int x) { return Of(x).Own; }
                public float At(int x)
                {
                    if (x < 0 || x >= fits.Length) return -1000; if (!float.IsNaN(fits[x])) return fits[x];
                    Shape s = Of(x); float sum = 0; int from = row + (x >> 2); int[] places = s.Places; float[] dark = s.Dark; if (from + s.First < 0 || from + s.Last >= ink.Length) return fits[x] = -1000;
                    for (int i = 0; i < places.Length && i < dark.Length; i++) sum += ink[from + places[i]] * dark[i];
                    return fits[x] = sum;
                }
            }
            /// <summary>The same ink with an empty margin around it, and each line of it `Shape.Line` long, so that a letter is only a list of places.</summary>
            float[] Wide()
            {
                if (wide != null) return wide; wide = new float[(h + 2 * Shape.Margin) * Shape.Line];
                for (int y = 0; y < h; y++) Array.Copy(ink, y * w, wide, (y + Shape.Margin) * Shape.Line + Shape.Margin, Math.Min(w, Shape.Line - 2 * Shape.Margin)); return wide;
            }
            readonly Dictionary<Tuple<char, int, float>, Map> maps = new Dictionary<Tuple<char, int, float>, Map>();
            Map Of(char c, int line, float size) { Tuple<char, int, float> key = Tuple.Create(c, line, size); Map m; if (!maps.TryGetValue(key, out m)) maps[key] = m = new Map(this, c, size, line); return m; }

            /// <summary>The text that fits best, or null. In `ways` a # is any digit. `size`: of the letters in a game of 1920 x 1040, `line`: where they stand, give or take `far`, `from` and `to`: where the text may begin.</summary>
            public Found Read(double size, double line, double far, double from, double to, params string[] ways)
            {
                float s = Round(size * one); Found best = null; double most = 0; int middle = (int)Math.Round((line - top) * 4), reach = (int)Math.Ceiling(far * one * 4);
                int a = Math.Max(0, (int)Math.Floor((from - left) * 4)), b = Math.Min(4 * w - 1, (int)Math.Ceiling((to - left) * 4)); if (b < a) return null;
                double strong = Gray ? Dim : Strong(a, b + (int)(4 * s * ways.Max(way => Shape.Wide(way.Replace('#', '0')))), middle, s); if (strong < .08) return null;
                bool[] begins = Begins(a, b, middle, s, strong);
                // First roughly, in steps of half a pixel, then exactly near the best place.
                double gain; int first = middle - reach, last = middle + reach;
                for (int y = first; y <= last; y += 2) foreach (string way in ways) { Found f = Fit(s, y, a, begins, way, strong, most, 2, out gain); if (f != null) { most = gain; best = f; middle = y; } }
                if (best == null) return null;
                int near = Math.Max(0, best.Places[0] - 3 - a); begins = new bool[Math.Min(b - a, near + 6) - near + 1]; for (int i = 0; i < begins.Length; i++) begins[i] = true; string known = best.Way; most = 0; Found rough = best; best = null;
                for (int y = middle - 1; y <= middle + 1; y++) { Found f = Fit(s, y, a + near, begins, known, strong, most, 1, out gain); if (f != null) { most = gain; best = f; } }
                if (best == null) best = rough; Judge(best, s);
                return best;
            }
            /// <summary>Like Read, for a text whose size is only about known.</summary>
            public Found Near(double k, double size, double line, double far, Func<double, double> from, Func<double, double> to, params string[] ways) { return Near(k, size, line, far, from, to, ways, false); }
            /// <summary>`all`: takes the best size, not the first good one.</summary>
            Found Near(double k, double size, double line, double far, Func<double, double> from, Func<double, double> to, string[] ways, bool all)
            {
                Found best = null; foreach (double way in new[] { 0, -.025, .025, -.05, .05 }) { Found f = Sized(k + way, size, line, far, from, to, ways); if (f != null && (best == null || (f.Sure == best.Sure ? f.Fits > best.Fits + .004 : f.Sure))) best = f; if (!all && best != null && best.Sure && best.Fits > Fine) break; } return best;
            }
            const double Fine = .925;
            /// <summary>Like Read, for a text that has a size of its own. `name`: under which this size is remembered, `from` and `to`: where it may begin when it has that size.</summary>
            public Found Find(string name, double size, double line, double far, Func<double, double> from, Func<double, double> to, params string[] ways)
            {
                double k; bool known = factors.TryGetValue(name, out k); if (!known) k = 1; Found best = Sized(k, size, line, far, from, to, ways); if (best != null && best.Sure && best.Fits > (known ? .9 : Fine)) { factors[name] = k; return best; }
                // A text that is not there has no size. But the game squeezes a long one, then it fits a little.
                if (known) { best = Near(k, size, line, far, from, to, ways); if (best == null || best.Fits < .6 || best.Sure && best.Fits > .9) { if (best != null && best.Sure && best.Fits > .9) factors[name] = best.K; return best; } }
                else { Found f = Near(Math.Min(1.8, Likely(name, one)), size, line, far, from, to, ways, true); if (f != null && f.Sure && f.Fits > .9) { factors[name] = f.K; return f; } if (f != null && (best == null || f.Fits > best.Fits)) best = f; }
                // The letters are never much larger than in a large window. A text fits a little also when it is a tenth too small, so first in large steps.
                double most = Math.Max(1.15, 1.1 / one * Math.Max(1, game.High / 1040.0)); most = Math.Min(most, 1.85); for (double o = .85; o <= most; o += .1) { Found f = Sized(o, size, line, far, from, to, ways); if (f != null && (best == null || f.Fits > best.Fits)) best = f; }
                if (best == null) return null; k = best.K; foreach (double step in new[] { .05, .025, .0125 }) foreach (int way in new[] { -1, 1 }) { Found f = Sized(k + way * step, size, line, far, from, to, ways); if (f != null && f.Fits > best.Fits) best = f; if (way == 1) k = best.K; }
                if (best.Sure && best.Fits > .87) factors[name] = best.K; return best;
            }
            Found Sized(double k, double size, double line, double far, Func<double, double> from, Func<double, double> to, string[] ways) { Found f = Read(size * k, line + Lower(size, k) * one, far, from(k), to(k), ways); if (f != null) f.K = k; return f; }
            /// <summary>Two looks at the same window differ a little in size, but shall use the same letters.</summary>
            static float Round(double size) { return (float)(Math.Round(size * 20) / 20); }
            const string Digits = "0123456789";
            /// <summary>A gap between two words, or a wide one between two texts.</summary>
            static bool Empty(char c) { return c == ' ' || c == '_'; }
            /// <summary>Where a text may begin: a little before ink that has a gap on its left.</summary>
            bool[] Begins(int from, int to, int line, float size, double strong)
            {
                bool[] all = new bool[to - from + 1]; if (all.Length < 2 * size) { for (int i = 0; i < all.Length; i++) all[i] = true; return all; }
                int gap = Math.Max(1, (int)Math.Round(.12 * size)), clear = gap, first = Math.Max(0, (int)(line / 4 - .65 * size)), last = Math.Min(h - 1, line / 4);
                for (int x = Math.Max(0, from / 4 - gap); x < w && x <= to / 4 + .3 * size; x++)
                {
                    bool dark = false; for (int y = first; y <= last && !dark; y++) dark = ink[y * w + x] > .3 * strong;
                    if (!dark) { clear++; continue; }
                    if (clear >= gap) for (int i = Math.Max(from, (int)(4 * (x - 1 - .16 * size))); i <= Math.Min(to, (int)(4 * (x + .75 + .06 * size))); i++) all[i - from] = true;
                    clear = 0;
                }
                return all;
            }
            Found Fit(float size, int line, int from, bool[] begins, string way, double strong, double most, int step, out double gain)
            {
                gain = 0; int n = way.Length;
                int[] wide = way.Select(c => (int)Math.Round(4 * size / step * Shape.Wide(c == '#' ? '0' : c))).ToArray(), slack = way.Select(c => Math.Max(4 / step - 1, (int)Math.Round(4 * size / step * (c == '_' ? .25 : c == ' ' || c == 'Y' || c == 'T' ? .14 : .07)))).ToArray();
                int count = (begins.Length + step - 1) / step + wide.Sum() + slack.Sum() + 1; float[] now = new float[count], next; int[][] back = new int[n][]; char[][] which = new char[n][];
                for (int x = 0; x < count; x++) now[x] = x * step < begins.Length && begins[x * step] ? 0 : -1e9f;
                float a2 = (float)(2 * strong), aa = (float)(strong * strong);
                for (int i = 0; i < n; i++)
                {
                    next = new float[count]; int[] before = back[i] = new int[count]; char[] letter = which[i] = new char[count]; string any = way[i] == '#' ? Digits : way[i].ToString(); for (int x = 0; x < count; x++) next[x] = -1e9f;
                    Map[] maps = any.Select(c => Empty(c) ? null : Of(c, line, size)).ToArray(); float loose = aa * .004f * size * step / slack[i];
                    for (int x = 0; x < count; x++)
                    {
                        if (now[x] < -1e8) continue; float good = float.MinValue; char best = ' ';
                        for (int k = 0; k < maps.Length; k++) { float g = maps[k] == null ? 0 : a2 * maps[k].At(from + x * step) - aa * maps[k].Own(from + x * step); if (g > good) { good = g; best = any[k]; } }
                        for (int d = -slack[i]; d <= slack[i]; d++) { int at = x + wide[i] + d; if (at < 0 || at >= count) continue; float v = now[x] + good - loose * d * d; if (v > next[at]) { next[at] = v; before[at] = x; letter[at] = best; } }
                    }
                    now = next;
                }
                int end = 0; for (int x = 1; x < count; x++) if (now[x] > now[end]) end = x;
                gain = now[end]; if (gain <= most) return null;
                int[] place = new int[n + 1]; char[] said = new char[n]; place[n] = end; for (int i = n - 1; i >= 0; i--) { place[i] = back[i][place[i + 1]]; said[i] = which[i][place[i + 1]]; }
                return new Found { Text = new string(said), Way = way, Row = line, Places = place.Select(p => from + p * step).ToArray() };
            }
            /// <summary>How sure that text is.</summary>
            void Judge(Found f, float size)
            {
                // How strong the letters are there, now that they are known.
                int n = f.Text.Length, line = f.Row; int[] place = f.Places; string said = f.Text; double sum = 0, all = 0; for (int i = 0; i < n; i++) if (!Empty(said[i])) { Map m = Of(said[i], line, size); sum += m.At(place[i]); all += m.Own(place[i]); }
                double a = Math.Max(.001, sum / all); f.Left = left + place[0] / 4.0; f.Right = left + place[n] / 4.0; f.Line = top + line / 4.0; f.Apart = f.Weak = 9; f.Fits = sum <= 0 ? 0 : sum * sum / (all * Energy(place[0] / 4.0, place[n] / 4.0, line, size));
                for (int i = 0; i < n; i++)
                {
                    if (Empty(said[i])) continue; int x = place[i]; Map m = Of(said[i], line, size); double own = a * a * m.Own(x), mine = 2 * a * m.At(x) - own; f.Weak = Math.Min(f.Weak, mine / own);
                    if (f.Way[i] == '#') foreach (char c in Digits) if (c != said[i]) { Map o = Of(c, line, size); for (int d = -2; d < 3; d++) f.Apart = Math.Min(f.Apart, (mine - 2 * a * o.At(x + d) + a * a * o.Own(x + d)) / (a * a * Shape.Between(m.Of(x), o.Of(x + d), ((x + d) >> 2) - (x >> 2)))); }
                }
            }
            /// <summary>How dark the darkest letters are.</summary>
            double Strong(int from, int to, int line, float size)
            {
                List<float> all = new List<float>(); for (int y = Math.Max(0, (int)(line / 4 - .7 * size)); y <= Math.Min(h - 1, line / 4); y++) for (int x = Math.Max(0, from / 4); x <= Math.Min(w - 1, to / 4); x++) all.Add(ink[y * w + x]);
                if (all.Count == 0) return 0; all.Sort(); return all[(int)(all.Count * .97)];
            }
            double Energy(double from, double to, int line, float size)
            {
                double sum = 1e-6; for (int y = Math.Max(0, (int)(line / 4 - .75 * size)); y <= Math.Min(h - 1, line / 4 + .25 * size); y++) for (int x = Math.Max(0, (int)Math.Round(from)); x < Math.Min(w, (int)Math.Round(to)); x++) sum += ink[y * w + x] * ink[y * w + x];
                return sum;
            }
            /// <summary>Nothing stands between these two places.</summary>
            public bool Blank(double line, double size, double from, double to)
            {
                float s = Round(size * one); int y = (int)Math.Round((line - top) * 4); double least = .25 * Shape.Of('1', s, 0, 0).Own * .16, wide = .4 * s;
                for (double x = from - left + .8 * one; x < to - left - .8 * one; x += .5 * wide) if (Energy(x, Math.Min(to - left - .8 * one, x + wide), y, s) > least) return false;
                return true;
            }
        }

        /// <summary>One letter in one size, as it looks when it stands at `x` and `y` quarters of a pixel.</summary>
        class Shape
        {
            /// <summary>From where the letter stands to the upper left corner.</summary>
            public int X, Y, W, H; public float[] Ink; /* The sum of its squares. */ public float Own;

            /// <summary>A line of the ink with its margin, and that margin.</summary>
            public const int Line = 640, Margin = 40;
            /// <summary>Its dark points only: where they are from the place where it stands, and how dark.</summary>
            public int[] Places; public float[] Dark; public int First, Last;

            static readonly object door = new object(); static readonly Dictionary<long, Shape> made = new Dictionary<long, Shape>(); static byte[] sheet; static int sheetWide; static int[] begins;
            const int Em = 48, Up = 38, High = 52, Pad = 5;
            public static double Wide(char c) { return c == ' ' ? .244 : c == '_' ? .74 : Widths[Signs.IndexOf(c)] / 1000.0; }
            /// <summary>How different two of them are, the second one `right` pixels further.</summary>
            public static double Between(Shape a, Shape b, int right)
            {
                double both = 0; int dx = b.X + right - a.X, dy = b.Y - a.Y;
                for (int y = Math.Max(0, dy); y < a.H && y - dy < b.H; y++) for (int x = Math.Max(0, dx); x < a.W && x - dx < b.W; x++) both += a.Ink[y * a.W + x] * b.Ink[(y - dy) * b.W + x - dx];
                return Math.Max(1e-6, a.Own + b.Own - 2 * both);
            }
            public static double Wide(string text) { return text.Sum(c => Wide(c)); }
            static void Open()
            {
                begins = new int[Signs.Length + 1]; for (int i = 0; i < Signs.Length; i++) begins[i + 1] = begins[i] + (int)(Widths[i] * Em / 1000.0 + .99) + 2 * Pad;
                using (MemoryStream m = new MemoryStream(Convert.FromBase64String(Letters))) using (Bitmap b = new Bitmap(m)) { sheetWide = b.Width; sheet = new byte[sheetWide * High]; for (int y = 0; y < High; y++) for (int x = 0; x < sheetWide; x++) sheet[y * sheetWide + x] = b.GetPixel(x, y).G; }
            }
            /// <summary>Without its empty edge.</summary>
            Shape Trim()
            {
                int left = W, right = 0, upper = H, lower = 0; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) if (Ink[y * W + x] > .01) { left = Math.Min(left, x); right = Math.Max(right, x); upper = Math.Min(upper, y); lower = Math.Max(lower, y); }
                Shape s = new Shape { X = X + left, Y = Y + upper, W = right - left + 1, H = lower - upper + 1, Own = Own }; s.Ink = new float[s.W * s.H];
                for (int y = 0; y < s.H; y++) Array.Copy(Ink, (y + upper) * W + left, s.Ink, y * s.W, s.W);
                int[] on = Enumerable.Range(0, s.Ink.Length).Where(i => s.Ink[i] > .01).ToArray(); s.Dark = on.Select(i => s.Ink[i]).ToArray(); s.Places = on.Select(i => (s.Y + i / s.W) * Line + s.X + i % s.W).ToArray(); s.First = s.Places.Min(); s.Last = s.Places.Max(); return s;
            }
            public static Shape Of(char c, float size, int x, int y)
            {
                long key = ((long)Math.Round(size * 20) << 12) | (long)(Signs.IndexOf(c) << 4) | (long)(x << 2) | (long)y;
                lock (door)
                {
                    Shape s; if (made.TryGetValue(key, out s)) return s; if (sheet == null) Open(); if (made.Count > 20000) made.Clear();
                    int n = Signs.IndexOf(c), from = begins[n], wide = begins[n + 1] - from; double k = Em / (double)size; s = new Shape { X = (int)Math.Floor(-Pad / k), Y = (int)Math.Floor(-Up / k) }; s.W = (int)Math.Ceiling((wide - Pad) / k + 1) - s.X; s.H = (int)Math.Ceiling((High - Up) / k + 1) - s.Y; s.Ink = new float[s.W * s.H]; int many = (int)Math.Ceiling(k) + 1;
                    for (int j = 0; j < s.H; j++) for (int i = 0; i < s.W; i++)
                    {
                        int sum = 0; for (int v = 0; v < many; v++) for (int u = 0; u < many; u++) { int a = (int)Math.Floor((s.X + i - x / 4.0 + (u + .5) / many) * k) + Pad, b = (int)Math.Floor((s.Y + j - y / 4.0 + (v + .5) / many) * k) + Up; if (a >= 0 && b >= 0 && a < wide && b < High) sum += sheet[b * sheetWide + from + a]; }
                        float ink = sum / (255f * many * many); s.Ink[j * s.W + i] = ink; s.Own += ink * ink;
                    }
                    return made[key] = s.Trim();
                }
            }

            // The letters of the game, 48 pixels high in 16 grays, side by side. `Widths`: how far it is to the next letter, in thousandths of the height.
            const string Signs = "(),.0123456789:DEGHIMOPQRSTYabcdefghiklmnopqrstuvwxy";
            static readonly int[] Widths = { 346, 346, 279, 279, 474, 474, 474, 474, 474, 474, 474, 474, 474, 474, 279, 638, 471, 602, 672, 315, 711, 651, 458, 651, 542, 411, 555, 549, 424, 477, 385, 490, 424, 318, 464, 490, 268, 471, 253, 773, 521, 484, 490, 482, 365, 339, 294, 464, 422, 667, 474, 419 };
            const string Letters = "iVBORw0KGgoAAAANSUhEUgAABqoAAAA0BAMAAAAAgXTBAAAAMFBMVEUAAAAREREiIiIzMzNERERVVVVmZmZ3d3eIiIiZmZmqqqq7u7vMzMzd3d3u7u7///97EBgKAAAeLUlEQVR42u1deWBU1bn/3XtnSUiAERQVREasD9C2TAVFrTYjrVqlwrjvJLg+q88El8LzVRNb7aOKJvZptYpm7GLLUjMu7VOIztRWa2XijHXXLOMG" +
                "KiYzIpBklvu9P+5yzrlzZ4lCkcecPyBz77n3nvPd7/et5zsXqLRKq7RKq7RKq7RKq7RK+4q1qRUSVFqljagd7St+3vHIUIVIX5UmeQue8hS7znpSqpByx76nd0qAKpb1Vai0XdoFDV+210lJeqjAqb3fLSY5g5aX/sjuw9/lCJ3t3qpfLnpa7lAbKnjIa//D3lpLmZcoP6amsnoVpnf14AzK2PPOicnNhe95BYmo2utB2l1e" +
                "lPK8/sdTZcJK+uFTAcshl9jhnNW/5y0G6fK1N+fdpd7P/xp32GX3CappIT1WVJPduvaXHmFM0ScLGikHHnfppad7S87LcX3n+t8fu50k1eWda6/ZPp3OXv3UteavTUwNRMocSpjKQVWMiqCqNYRw2vbMFKLNBY3FMImoUoh2G1Q1G9Sc9Ep5F1y18ZycXwRmWADkjUSUZkek9v4kPWvVRRu5H/N6iYh4vq+iQcbtPUYz1Zur" +
                "56LDOtLcBQvf/PfksK1UkM55iejTzqT6O3ba3RNdu+q+VeuiPRy/zUg+POuEmHqn/nNU99pVq7vaAKX7xZWro69YjgJAbU9Pj8E2f+zpeYMjSEf2Z9cnX2cHarrXrlwd7RGQ7wjndVq3rrOrZ/1P+PHf8adZV9I/Tb58+1daW6MxbHX32lWru4IAvr5uVWfQjgDTy0LV9CKoclADZm6xPxXOQ9X8rIfdUxzR+bsNqkZtNf/s" +
                "CJR1gepD4zZBsYcFYu2XPv1cMhkBOOY3cJNq0RW1Ie5HksgixtpVhlsXGS1hjvQvgCP5IQNhxoNJ3CN5ndhD9Arg6CCGY/kcIvWWM844h9go9qHHADiSw0afs5KkXucFMLuD6C6f9SgAx7lEWwzGo42nMiR35PzAvvQq474riXKX3EDDKNbpCqLcdVcQtXHEHASk8CAjxdv3EWWWLNc7KVcSZU73AnDeQK/bO6Id5aAK4cKo" +
                "qiUvHH4UUFZWVPVRC3uyiCp5t0FVByN57dZyLmjfBowiBkDp3CSpvHLo8gH1lDVJuQFAK4XEu9zh4WUhEbELAFTR+7BBVYsJbA+ABWRyUfN7gBTL2SmrPZCkFgBKjEddh8YMC8xRyTEt4ljH/Idm0mXHGMoh/6hmN+kwGUUcRfAdehQA6qmF77oZUpgjg96pke/UQZuBRuKsrVgQwP4GGKvpVaCdIsDJBlQ6SA+VOrIFLPjW" +
                "slDVWhhVdWrhy0bnoYpTUM0WVGF3QVUV54XKA2VE3ZwUB2R6zwRR7K3zeK5D9XsaEoyXVN0EYCZ9JloOWwQMEandv+WtUtVnhypD3zUOaZwcMWHZBmAmBQu4DC0AMIm4mzZTHABGhRiPawqiioG7jj7XLTOezRfwbNRhyJP9iUEcjqTG4C5eNbVSHJjMDFtHMoO8To2UAFwcQt3kA1BlPH90zqNLKDmp03eyQRZXobBB85dF" +
                "VWt2JKhqJ//uiypZ++8szr9R73yo9HX7IgiokX1YWGraaqHD4QsBpBMwXhK1AUhY77KcB+pbl84a97XzOcy1DMa5V4GBrq6urq5E1rhLUwYAMphlABcRAG/jjGID/zAi5QVATHZRHs1prDfMZ1RI+E9rKYvbpgHgFD6EerBnQwoA0kGXJVD3Mdwes5NG+XTIZWH6dAjmZW7EAZigHrfBeLzaphNjI6DJg33u2FGs4h8RFi67" +
                "OfLVZvymHf+IJP+M2kwZwQ3yAmgkQZnwuuoPuuj7TDS/RW4UgPhNq+myPwncqKuo2i2mz74ZACTTFmskLwBZGEaersJkylh1lcPQVZMNBwlPc7pqs2HecbqqjhfOnYa500lMQiNmKIf9aYuoq6SkqRG4Tp+LugoL2JE6jaHXGYoyYFrTU3ymvtQe8gB2lK6izEh0lfDkr6Cuqg3tcF1VPYbzjDHkaCh5XYOaABBBwZ4rAQBx" +
                "MY3uhyDAXHP40z+wyH/cmRNQpUvlA7vNoUuaCjHuEUACgBqX/cVG/hHyppczZv8TdOp/XT4SIo4J4RQAkI/iJ+czmOkTVFu4KgF9iO7CnRCGYvzp00TKFYaCYxwxYCjuZu165awdbNXg/13Kb4fR6vRhwSCK31TqMoc3CwC9GjfZhj/sDjZBwMn0hcoDDAFHW123gO1apQATfA4te607NZJf+yOCokHMTBxWoW14ZkoDjJu/" +
                "PRIijg3BCQDOTZwFWIWMLibSkC04ThiKd2+kzU6KZdjEi5wGflD3sONbDFH0lmbTVK/BbtO89oeltnICCQ07HlUtm4SDbXuXRBVyAJDD+OL9PII34vZtiPNn74usWcSIccK1h4oTNxWH0OqDJte5PAAUfCoK0ziK6ioEcVCBM27QF7ILxnZoqHKFuYOLTD9IjVhxnDLAdwoMs0rNBzujXQrXFnDqzC7DcSwGcDUvtiaseVFk" +
                "HueaJ/lI1LQ1US5PL/0wuvYab8GcugPyAXt4uHNPWSSqc82LPOHPy1sKaLv6z/EyXJ0veIEJnf/gL3eH4LQMf07n+p9yPydGIC9fv5gf8Lkvdd8FN5viBR7XS4/zQzafcA+m7rGH/dJEyRywx7LYSILk4U7Dw/3ew3IecFoM3ylqqfUVtZoVX0VDhfwqIxLEm3z1HwnipToCzg9xEtGmq8FHwuzQ4TDVqkT0KIBqw19w6M+v" +
                "o1QxvwpTmH+k+VWyF3lnMBK/aqhai8DVBbi4XZjl1ZqZh9RKcQAdFDcGZddJ86vGsAMzSfXne0CiBFhAw5as+j6fLunjfcgmZx/xocZ91QuncQmCq+iu4/v4LPAdG6bOM9P4jhgRkSkUb0wf+h/023GHMr9KiRFPoINV0a+i/l7z1pxfJbVvVvqIPoQzKYxNCceVGBGfJvi2evOcvr8xkdGXkNqJVE7DX0X/uJ/eaDTpMoM8" +
                "HSxFeuNzUy/I6Pc7maVGnWp3NABM6Y++oHOp2tOTDFbRQDKh8WV/T28aHWpPL/nH0IAWJa6i/p7kIGpoQH8NSbWnlzx1NGByQC2JxkcNldKPetbPxaeX7FDVx9/JaVn2MN/Lo6qaiIge565VAeUMa5R/1OdcxjIXABakTViqBTKSIqpqWV5NQ1W1McZ6binHCFAlDSrawoUHwcIQEjGuX8CEj4YqI2ElcVkdrpOGqpkMcTVE" +
                "Q54SqKom8qGGE2KuZBMWMPo30+IOIm5Uct8/jQiPNr33gckcqvbLeYGwkd1zLCd12TLj5CRqg5wk842Pps0L346x5RvSj8mCqvHh7Kn50Qp3mDbXv9hH5Gt+kUf0PjGKN2+KcaOFm54FJpkBrEOIEscQEbHs6ij6K/ANRtL/IjqYzJtW5zwsEXFujNKrVhrYoyZAvtGIxshhol97cFDyQ4/xpPS3sGcf0YWQptNfdYwTDXsh" +
                "LchdqPXaK0mZb0E6in7BRKFoorqpVFRU1wcOPvFrgyqHcKj5zYsEnfsBeFSN0ZJRTezaYbj6KGfxNmaGOOlM2YAz2cKyyB4AGMtk/EE+G1RVs6SShqraBlOzbvkiqJK3oY8iAD7mUOVk2WpMYcJHQ1VSP+fk5juFxdg0VLWyGyhE9HoJVElJCgnLKtvTwBjWqZlWPHHgFcSw+03yA7XmC+ggH+BgnC3FtgBYYObUHXwMMKx6" +
                "gGbKRk1UbfsQch+9y96FBVUIB21igFOIBt9HFdGfX4GLWzVTT/TWh5DDfPQ05wEQS5uZRdqw8YA5fVyGsCPjARRzTYpMRH+/wKRw/RCA1gbzwSFOOjcBcJnzm6wxUrvOeVIfbQZQp73EAQ/4vHvjo+ylbQUgccaBak3xbi6BqnqNAIrOyIVQVcOz6UQi+piDb02LgKrJ2oKlYSZ7t2LFkhhZQhbNAV46Uzb8G24hjE9ElZPX" +
                "PSaq3MxM01DV2MAtfCiMqppCqFK2auabcwunm92c5B3DWKyV4oBipGyrOIuR69RICUAhbpFIcz6s8tapNNJW6WNeyG0GRvMWZgbAQsaFsQwAl/HTrdGKiYVR1AZgiglthUOVkzIApjDxNZrID8xk9D7GiqqqIbvIuhwm8gMdRH6gmXGLo49UHzCZsYNTU0p1phjqIPIBVUyduTVMx3h1FpJjxgQ7BgHsb4cqLefA5ufUuPpp" +
                "xuybAdRSFoBkTmMyqV7In3pYHmjIXNcgA4DfgqqcFl0rGoVI6b5yUQ/sdLA0r+M5ABO4taeLhXgg3h93+IMAXA1cQORvPz8SbtEaXcioMRgClDpz8mrKGqaoQpXN8IiPHs1YtmxFGwsq2SZSaqLRaDQafbXQLCVCCE7A1c35tjKX81YhecS1/emE0SnFhfw83AIr+TYMMv9wGYAZJZY9P4AqnnXdeNDSYQjA72AERVy+NIBM" +
                "Sh/ldC3CyKJJx6ENgNc2d+JCFkA/zyaZCPAOO/B36yX3LLUbs9qATARoQy4CtLPofbYFw3HgY3bDfbEeANbDWHSs9Rhqwff0A0egXZuBQbY3gJA652Z9Sj6XB9hgZ4RZ3fBMCgFAOoqFsx0AxkPxAE5Tsm6EFET1thSrI3BB5wF7VKksU1KyuLMYqqSWjIkc6f4pvSmgilk1l1q5ff1F0xOAEdUfBxVBDIUghPkdE7kfZ6cA" +
                "aYVpAejZM48RaodUulpMmTVrVoGIJRMynZ2dnZ2d4SKVad1wAnuGCpe7snFM90g/wwv5r1SQUKO7+hfTD9jlw/UAvl7c2x2E/HAz+zlOzPYB6AGQa8GpBuo2AaCzUwaTtkNY/dJCCUAJYpwd1UAAiM9hZQBk2QGr2TLqTPt49wDSAGI6ShnR4tYbLkJIS0C4zexEBgCWm/VHTVpahGFETSGO9A3GG5AfBbKJcmK6IQQAV5pN" +
                "zQmgIYUA4HrGBH4b5uDaq8yL0pACwF4hA1VKHjOlFGyPVuX9X2au/du4A/cMgoWIJ16Vf8FbM4C9YGQ+E9rbniBIybSwqCcFKCaHtmGaxsBJkxy5RAmh8Opxx82KW0/PW3vvsvvWmZ2Gli5dunTp0iuL6KoMZD8aQixkXri5+3ubcgtKdErfDwzxcvU3QQC/LHpNLoiTuVjuhjOsMjgOAK2G+J+r/X7KXHIVEnhS8Uk9PT2f" +
                "egvIEbIm1HIilCwcJT0xz37QBBWAqv8rccJmQMOFx0zYRbTHOD0CcoeN+cgBNZGnhFJ8jvCYcnNUIRwLuDoYqhwe4LwgAsAsRuEbUDX7eiZIcwk0GNlUGYAM62rkVKlEeqqg+uTbmbl6Jkm/nULu4hSrbPwvu9TQUIup83XidYvW6EHt3I8bTpgQAdyGFHwRVX7sCZ9pxgwuv7vU8DUrxNLWv3LZkkVrU+UKD4k0o+HkOAqy" +
                "FbvZy/OS/RenbHU9O/rRvXVaCsy83UUhoNpbdBzN4Ne/ZvLy8AmNRRRjnQs/XCc0nkyx9FRm6dKll5555ndssVAAIoXapIOKxr9UHaV5FDNRpXi1qD7FJb/QI5uSvMYMir7oEKQVgfJe6DNwAnNN/GQTCMAxMYS5QD3ngAArXwCfBz0WOD9hoCo/O5eSPKVQ5dHNnCK8J7U9lxIpnguYGHFOtzXRbjeNT911y4jWKLeyApNa" +
                "Tsp8LwhcbEAygqfOfBw+tizqukbYJr5FodbNZqWR4pPrgOduK18nEyiCgHIITw3eoBPJ9OShewZNbmKdZAh5tnfgEDCknpEAWooOYwA2BTBWFssa9PQJVFCsNpuC7OrVq1evXh23RYGtNC6IKunxcSUIWOBypjqNZ8Xhs1+nokAt+ozbAWVNeXugZOACFkY4QDbA1f0SnJBOEta5HdAoaDgXlEPAUEUj2zIHSBiooiKoGjU6" +
                "z9D5B3TJghlVy5Ytuw1YtswjTkgSx5ATPf0L4pxVMRRH7uKEaWnTiXD94VfwIVRqOUnCwiPmrPSHqwnEyweVREAQezkzPOFyXExERq6A0cZ12kPkijQsay2yR6Pw+rACbcbLNoCQ7N5wHk/KxdlOASAji3I30iqhZlF6DRAZOPPasiLrUaBtjQPKc2WiSvHy+AnhUOwVTMMJ5yjeVBL1UTdccG4qQrySxk9Cu1AqKh+ufS3v" +
                "PsMmGx07Z8mSJdcA05Z4RT4jcQximNG5L+e1+T4BkFsAh9FhaMKSuUHJX8IlVUAiZLJxc1aKnUVezj46YTiZI6sDxhSMviKo8rEApMCjuYgVQx+GSoZmraCKzLfTq3aoypOsRTcXS6ccHuBY+yVlNu3N8hbnlaHP8gV+qtAMrNcfCWCUv5xH5eII8A58F5xoCGageIV3PGhU35jLPX26MyaPfHM3zdiQiwphAFBurMufmqlW" +
                "75o9e/bsE4E/zY7bvnRDs4ukcnELFidoOulNTt5vujUCJ4ZRYtfOTN56WyOI+IWiNFIKSMN5SkgIQMV5VBUoouA7+S2SPyiGaQBcNcJ141UvT4sXZs9UHq4Kr+3Nu0WD1AK0qOXWKK1vwQnYTnuA5cu7MgXg0IwU8BDKDAK6Onjd5cR5KTWOABesANQEjuCFcwoNp4RMVNkRsMRI9ZCnUswGmPiazU3MbEKuq6ur60lgRZeF" +
                "dllRHYpj+Ro3q4BmpWUsQsCNaPGxNyBd4ExkpMqAoSoDtIUEgRTCgQwwnxZ8fVNZp27h1CPcllWn6jUsI9qdUnnjRyk75lTtTCk1H1XFIPxnXPHd82fenCh3LLej6stt62iOz2stffXoB6gkdd78NrBnmaiaNTcoWISzJwJBNNTzzkX1ZH4lLyiEU+ZHOFTl6SpKlbQ8UcqybpsP5DnYKStRUlb72bhjv6E4VK5LQzA/E22R" +
                "xxeihAQNcCWJsIQtFO8XRFUujhpxKu1mEE8KoJD9w3XyIyhaWZBNc+UyXZSNqNpv3n5ttg5KzpBavrz4Q9k5y0ydsuqC05rLHovFWBp5yxnj81o9Xp++fEQtrclfbyrTGOlG1Y1c0FKNYFk3EMKMc/lel/woJei+ECacxJzS/PF41BKPzWoZrfH2ZVSazjgsAUBebCVPqkSJSZRlCUTlBQDzEnZOYELIPKeLBxrc3nzYKabX" +
                "1/QFUYUQMqJZ9bEJGCcKbKUBfGIqJJe1UzrFBqNJWEqpIxnVQ2k7q940LyI4VFxO47FYI8UkzIzQ3PEndIwAFC2CsfQFUJWQfAAg+SxrVGVv1phBccQ8BuDeAvrMk6c0HAeLuuu7QeBTMVuq/PiOFkwHH5A3tn+RtTCb9Sm5UrMMKh4AFvkq3GbOfG3RkNi86eITOsiUaWkNVTLvkzgn2gR/PEL2r9rzZvGRT8NgHjR1EmYj" +
                "uPCLWvwhq5WXThi1im4MFRIlwwk5YHiJg2InCmGuyToeS7SyjOb2qHYxByeeMVDlFvjIUuuZLSZhHM/XREZGo9vh9n8pWAW15WgOsxbUnE/adEqKGZnSXADDCYKdV+m1RBgyEL2EEBAE0gAfrNh3A1bA5RfCts9wAdSIXMBKAHACu0x6gNVptCIAIJCL8FfxMXDpwROWLFnyn69ZUbXJEr61oKopEzK3j5EDABQ+0OSKCl6Q" +
                "NjSvEAq4hFjmWfrjYzx8tWTAQ7gvj+Qn6/835pW5l62rutEhvixqMNZaXY1Vhd1+1un+PD5yc1sTAJA9PSMYlRMScAobj8dw0VpMNSk6BYuF+loK4qIiiFVGuHH4IHDnl0LVg9pyNBc+FgWyyzBucvHC2z2YhePxnI0412xhlyjRBEW8CZkUkE0JSuSnjRhM8bPKQDhfZM26k6tfqeYWpbspAkjJz8FXMvJlWjX6NmOfWcoV" +
                "GsQHWcweJ/0FbFHwywBq+A1nZvJXj9LWKDvpXaH2ZCvfI8dv7RgCgEl8bZy+G4y0kRUwNOkbfjaVv3PZlCAAJ/ktVZpOvb+DMh5xNxhhwun8OgutEqSGzOLRcERbhd5UsCBUewF89HMsDULqY/Rv1yokYsOscuR9AFKDUReS1qoiWsw12KoPYIFIfoTVRJtW3vujYy27wchsobokrFlvAZo56nFVi9qF1bQNgJurT5ip0clc" +
                "cQ6HVl9ZZ66pH6u9gUZzI7o67dWHGZX6uAonKQcA4c/M537GFQtuBVDPv4F6sWLWqa2m7+Bx4hqCZdNGrT4GZdRXjeLqEkfzu92FtwJVwmtuJnpZ+GWDKpcYYt7Puj/3d7jiTyU5DKBuW4FNOSFrG8xOFggwnx/SGG5/6WrtUY4+foFSuzY8Vgk5X3szTu7CVqO8YX9SeXSwIpP6dwFIA9p73MxvEt/G7aMJ+2ITs9ND/Aay" +
                "W8Tiq45tADA5KxaEWstWZgqlOGNJPfYHq2nbhIhROfEugCpWAVFPdBNwcosp4B4FZKLn4+aBIQ8cbzGmYNN36C/3OfborSLZHHzdE4WA0Ww2Dq7+R+NoTR6M4vhaq77gNqNCo+oFpL5hNr8hAHJyK4TaG4kJRIkvbJYoAEjJNpOvh3FUwPhb9cO1Mcm93v1zFmUQB4AFfFVS/bsah3H81jgsCrmCtcDVnFyp4aupJqle4Snj" +
                "zyWinLnvgUy2qJosJPsPixGpF/Hb1yYfEhDSAinWJGQTBQhSEyCFPxCEypCoPY2bK+1EuUXS4TH1F4xWc4iyp02denjMHKQSozsBfMPUeNIRRPRTjz7Y54wdoY8gomv0ex+ezMwFcC8gzyPKncZgH8t4AVeS24P6JKLcaYLxpGidaAPrdKJOlT4ammsoryZAjv2Fu+w84VEApMP7iP7kE4yFIQeZRXxhSgNSK9v53klE6582" +
                "i7gaSb171nlhSvsZ6rLr+oxaYLmZ6AlO1GhNtzTGhyl3KuQLiJ7QFzpcRfSa3nsa0ZBPOoZoSDsgX8DO6Re2El0IuZnI+IrDnn16ZS19aIzPmXwF+Dpj4rFEfuAYrsK+mTJ+HGLyuXQFUfpUhqp/AqNMoe0kGsia4pnUdcm2JL3Fff7EEqttAoAxXP33kfSBB9J8omFG8v0/FxVcsNC+FXKMIUlJ8nqj9bU5Aw281dIf7Row" +
                "i+ScBqoMredcBACPeIXH9ndHe7ntxKXWjSLDZS+5ga9qcorSWQ5njh13A//1Asu2x9yAG/uj0V4iensRv1nuQHc0Gu1JckNw9al3z/p+0qyurFW7o13JEOCg/mhXcgt/VCOaS+3p1S2DmWp3tDcZ4G6WPv2EPq5Sc4raHe0SjWC4YpZOY9TuaFeyBfjOQO/HRrF87pbjOz7i9ZLaHe0VhKFL7Y92cR+8UYiyfrSbJkrP8bE3" +
                "L32QL60+mojUmziBQnRTPavkV2JEZG6K0Nwf7UomuKpCIjILi9v7o105jM6ZRFnQ392luweK2h3t3VKrdkd7tcHVDXR3DXzOLuxHY3+0K+ld0B/tSuqQ7uuO9qZRpXZHe81nHkx3n518nNPF6U3/vZx+zfMLUc9rJgvU9K9d3bWJc3NuOau3hf9GykNMfBNtQJKrC3WIygALPABQzbJV1WpPMoHanEDy0aJ13yd+06t+iN9d" +
                "n4nW8byUVVZ0Lx6Bt1mf8wDVRQvv5DvSoiXq/GP/n/lH1lgW+CnLk6rwfY1D6AOhw3jRpx43q3Q6Srm+d+CdW7bTR7yU23o/fbhkiddyotdKdHKuKONGlnbkUwHAbW4r9AHky9f9QXAXjljN/3bcunYRqjgKKbeu+2WBZ8obj79syf1EKv6FbcL9a6/mLdzEXvetXCRQ8ta1NxfcT16+fN1Kbg2Ya9XV/GZSD3uw/mph50qb" +
                "1ItUgn2miE+u3yZunMKD7MrtQ5Jmehby+iLD2ufWvjdLjHpmieCsK5n+137Tbjthjyi+45/SsD1vdlUQAPYl8u40qo2lBL74Vxp2SGsWua8mZ/1QEWu/3z5P/Cap9z5d7M1OvPfUUvf4fgnujGX92BVbX8l9Qr5ibT8dTWHyVFAFrnqn3H3WlXe3zxPlR+jtwI6dVPsn/l30i3w0vGsNOKw7+s05VFDF7wpk8Xre418yH6ib" +
                "HNhl3vV3sYs24QM9u0CTjRB443AFVaxVJ8r+ftVKVNqObk6y/0DkV9cR1HVV++YKqjjh2Fb2txYbKky/41srqYt3oeFKSU23KtSwM1GV+mqh6mth35f+LnClbcdWRURPnj7bt+s4gs8CwMLBnTiGOvq8wJeNgztlPLWU3Q7fsK+07djmEZHNFwq+qs1N6tWQzsvtxAErMcraSaG9ibbtlMDkTLL5nrbyvP7HU54Kk//r214/" +
                "X3WPf9cZ7vQ+Gkh+EtipOT6yi/HUEBGld8aIasQvg1qKoyqgqrQyXKvDLpm7Uwcw1QNpqs24pnow7oCdMqIDKlxRaZVWaZVWaZVWaZW2+7b/A3TP+/Kb7C3RAAAAAElFTkSuQmCC";
        }
    }
}
