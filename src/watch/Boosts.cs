using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Cultivation
{
    /// <summary>Reads the list "Active Effects" of the game from its picture. A row has an icon in a golden ring, a name, a small line below it, and the time on the right.</summary>
    public static class Boosts
    {
        /// <summary>The boosts that the list shows now, or null when the list is not open or something covers it. Rows at its edge that are cut or faded are left out.</summary>
        public static Boost[] Read(Reader reader, Bitmap game) { bool overlooked; return Read(reader, game, out overlooked); }
        /// <summary>`overlooked`: there is one more clear row at the top or at the bottom whose ring was not found, as in a small window.</summary>
        public static Boost[] Read(Reader reader, Bitmap game, out bool overlooked)
        {
            overlooked = false; double ring; Rectangle at = Panel(reader, game, out ring);
            if (at.Width < 5 * ring || at.Height < 5 * ring) return null;
            // A question, such as "Resume this pill?", stands in front of the list and makes the paper darker. Between the title and the rows there is always paper.
            if (new Paper(game, new Rectangle(at.X + at.Width / 5, at.Y - (int)(.35 * ring), at.Width * 3 / 5, (int)(.35 * ring))).Bright < 208) return null;
            Boost[] all = Rows(reader, game, at, ring, out overlooked); if (all == null || all.Length > 0) return all;
            // No row at all: the list is empty only when nothing in it looks like one.
            using (Bitmap b = Larger(game, at, Math.Max(1, 50 / ring))) return Regex.IsMatch(string.Join(" ", reader.Lines(b)), @"\d[:.]\d\d|\d+x|admin|abuse|server|paused|ready|(?-i:Pill)", RegexOptions.IgnoreCase) ? null : all;
        }
        /// <summary>The boosts that the user wants for this kind: how to call each, and if a line of the list is that one. A letter or two may be misread.</summary>
        static List<KeyValuePair<string, Func<Boost, bool>>> Wanted(string kind, PillWishes w)
        {
            string other = kind == "Qi" ? "Physique" : "Qi"; var all = new List<KeyValuePair<string, Func<Boost, bool>>>(); Action<bool, string, Func<Boost, bool>> add = (on, name, so) => { if (on) all.Add(new KeyValuePair<string, Func<Boost, bool>>(name, b => b != null && !b.Paused && so(b))); };
            Func<string, string, bool> has = (text, word) => Regex.Split(text ?? "", @"[^A-Za-z']+").Any(s => s.Length > 1 && Like(s, word));
            add(w.Server, "Server 2x " + kind, b => (b.Name ?? "").StartsWith("Server ") && has(b.Name, kind));
            // Its shrine gives one for Qi, one for Physique, one for both, and some for luck.
            add(w.Blessing, "Heaven's Blessing", b => { string t = b.Name + " " + b.About; return has(b.Name, "Blessing") && !has(t, "Luck") && !has(t, "Insight") && !has(t, "Fortune") && (has(t, kind) || !has(t, other)); });
            add(w.Mandate, "Mandate of Heaven", b => Far(b.Name ?? "", "Mandate of Heaven") < 4);
            add(w.Territory, "Sect Territory", b => has(b.Name, "Territory"));
            return all;
        }
        /// <summary>The names of those boosts that the user wants for this kind and that are not on the whole list.</summary>
        public static List<string> Missing(Boost[] all, string kind, PillWishes w) { return Wanted(kind, w).Where(k => !all.Any(k.Value)).Select(k => k.Key).ToList(); }
        /// <summary>When to look at the list again, because one of the boosts that are wanted runs out then.</summary>
        public static TimeSpan Until(Boost[] all, string kind, PillWishes w)
        {
            // Another boost of the same name may last longer, so the longest one of each counts.
            TimeSpan most = TimeSpan.FromMinutes(30), least = TimeSpan.FromMinutes(1), first = Wanted(kind, w).Select(k => all.Where(k.Value).Select(b => b.Left ?? most).DefaultIfEmpty(most).Max()).DefaultIfEmpty(most).Min() + TimeSpan.FromSeconds(20);
            return first > most ? most : first < least ? least : first;
        }
        /// <summary>A pill of the list, or null when it is not there. A paused one shows no time.</summary>
        public static Running Pill(Boost[] all, string name)
        {
            Boost b = all.FirstOrDefault(x => x.Name == name && !x.Ready); if (b == null) return null; double times; Match m = Regex.Match(b.About ?? "", @"\A([0-9.]+)x ");
            return new Running { Times = m.Success && double.TryParse(m.Groups[1].Value, System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out times) && times > 0 ? times : 1, Left = b.Left ?? TimeSpan.Zero, Paused = b.Paused };
        }

        /// <summary>Where the words of the line "Click a pill to pause or resume it" stand in a game of 1920 x 1040.</summary>
        static readonly Dictionary<string, int> Low = new Dictionary<string, int> { { "Click", 886 }, { "pill", 921 }, { "to", 939 }, { "pause", 963 }, { "or", 988 }, { "resume", 1017 }, { "it", 1044 } };
        /// <summary>The place of the title "Active Effects" when something covers it, such as the performance bar of Roblox: told by the line below the rows. Null when that is not there.</summary>
        internal static Rectangle? Hidden(List<Word> words)
        {
            foreach (Word first in words.Where(w => w.Text == "Click" || w.Text == "pill"))
            {
                double y = first.At.Y + first.At.Height / 2.0; var line = words.Where(w => Low.ContainsKey(w.Text) && Math.Abs(w.At.Y + w.At.Height / 2.0 - y) < first.At.Height).Select(w => new { X = w.At.X + w.At.Width / 2.0, At = Low[w.Text] }).OrderBy(w => w.X).ToList(); if (line.Count < 4) continue;
                var a = line[0]; var b = line[line.Count - 1]; if (b.At - a.At < 90) continue; double one = (b.X - a.X) / (b.At - a.At); if (one < .4 || one > 4 || line.Count(w => Math.Abs(a.X + (w.At - a.At) * one - w.X) < 5 * one) < 4) continue;
                // The letters grow and shrink a little less than the rest of the list.
                double middle = a.X + (961 - a.At) * one, high = 467 * one, wide = 123 * one, tall = 17 * one; return new Rectangle((int)(middle - wide / 2), (int)(y - high - tall / 2), (int)wide, (int)tall);
            }
            return null;
        }

        static Bitmap Larger(Bitmap from, Rectangle part, double scale)
        {
            Bitmap b = new Bitmap((int)(part.Width * scale), (int)(part.Height * scale), PixelFormat.Format32bppRgb);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(from, new Rectangle(0, 0, b.Width, b.Height), part, GraphicsUnit.Pixel);
            }
            return b;
        }

        /// <summary>Where the rows are, or nothing. The panel always looks the same, so the place and the size of its title tell everything. `ring`: how wide the ring around an icon is.</summary>
        static Rectangle Panel(Reader reader, Bitmap game, out double ring)
        {
            ring = 1; Rectangle all = new Rectangle(0, 0, game.Width, game.Height); Rectangle? hidden = null;
            // The panel stands in the middle, and a part of the picture is read much quicker.
            foreach (Rectangle part in new[] { new Rectangle(game.Width / 4, 0, game.Width / 2, game.Height * 6 / 10), all })
            {
                if (part.Width < 40 || part.Height < 40) break;
                List<Word> words; using (Bitmap b = game.Clone(part, PixelFormat.Format32bppRgb)) words = reader.Words(b); if (part == all) hidden = Hidden(words);
                foreach (Word two in words.Where(w => Like(w.Text, "Effects")))
                {
                    Word one = words.FirstOrDefault(w => Like(w.Text, "Active") && Math.Abs(w.At.Bottom - two.At.Bottom) < two.At.Height && w.At.X < two.At.X && two.At.X - w.At.Right < two.At.Height); if (one == null) continue;
                    return Below(Rectangle.FromLTRB(part.X + one.At.X, part.Y + two.At.Y, part.X + two.At.Right, part.Y + two.At.Bottom), all, out ring);
                }
            }
            if (hidden != null) return Below(hidden.Value, all, out ring);
            return Rectangle.Empty;
        }

        static Rectangle Below(Rectangle title, Rectangle all, out double ring)
        {
            ring = title.Width / 2.4; double x = title.X + title.Width / 2.0, y = title.Y + title.Height / 2.0;
            return Rectangle.Intersect(Rectangle.FromLTRB((int)(x - 4.5 * ring), (int)(y + .85 * ring), (int)(x + 4.5 * ring), (int)(y + 8.95 * ring)), all);
        }

        /// <summary>A part of a picture as numbers.</summary>
        class Paper
        {
            public readonly int Width, Height; readonly byte[] c;
            public Paper(Bitmap from, Rectangle part)
            {
                Width = part.Width; Height = part.Height; c = new byte[4 * Width * Height];
                BitmapData d = from.LockBits(part, ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
                for (int y = 0; y < Height; y++) Marshal.Copy(IntPtr.Add(d.Scan0, y * d.Stride), c, 4 * Width * y, 4 * Width);
                from.UnlockBits(d);
            }
            /// <summary>The smallest color. It is low for black, gray and red letters, and high for the paper.</summary>
            public int Low(int x, int y) { int i = 4 * (y * Width + x); return Math.Min(c[i], Math.Min(c[i + 1], c[i + 2])); }
            /// <summary>The letters in this part are red, not black.</summary>
            public bool Red(Rectangle part)
            {
                part.Intersect(new Rectangle(0, 0, Width, Height)); int red = 0, all = 0, least = 255;
                for (int y = part.Top; y < part.Bottom; y++) for (int x = part.Left; x < part.Right; x++) least = Math.Min(least, Low(x, y));
                for (int y = part.Top; y < part.Bottom; y++) for (int x = part.Left; x < part.Right; x++) if (Low(x, y) < least + 30) { int i = 4 * (y * Width + x); all++; if (c[i + 2] - c[i + 1] > 30) red++; }
                return red * 2 > all;
            }
            /// <summary>How bright the paper is. Behind a question of the game it is darker.</summary>
            public int Bright { get { int[] all = Enumerable.Range(0, Width * Height).Select(i => Low(i % Width, i / Width)).ToArray(); Array.Sort(all); return all.Length == 0 ? 0 : all[all.Length / 2]; } }
            /// <summary>How golden this point is: 0 is the paper, 100 the ring around an icon.</summary>
            public int Gold(int x, int y)
            {
                if (x < 0 || y < 0 || x >= Width || y >= Height) return 0;
                int i = 4 * (y * Width + x), b = c[i], g = c[i + 1], r = c[i + 2]; return r - g < 75 && r > g && g > b ? r - b : 0;
            }
        }

        /// <summary>The part of a row that is one text, as ink: 0 is paper, 255 is a letter.</summary>
        class Ink
        {
            public int Width, Height; public int[] Dark, Soft;
            /// <summary>How much darker the letters are than the paper, 0 to 255.</summary>
            public int Contrast;
            public static Ink Of(Paper p, Rectangle r)
            {
                r = Rectangle.Intersect(r, new Rectangle(0, 0, p.Width, p.Height)); Ink ink = new Ink { Width = r.Width, Height = r.Height, Dark = new int[r.Width * r.Height], Soft = new int[r.Width * r.Height] };
                if (ink.Dark.Length == 0) return ink;
                for (int y = 0; y < r.Height; y++) for (int x = 0; x < r.Width; x++) ink.Dark[y * r.Width + x] = p.Low(r.X + x, r.Y + y);
                int[] all = (int[])ink.Dark.Clone(); Array.Sort(all); int paper = all[all.Length / 2], letter = all[all.Length / 100]; ink.Contrast = paper - letter;
                double from = paper - .18 * ink.Contrast, to = letter + .12 * ink.Contrast;
                // The soft one keeps the thin letters of a small window whole.
                for (int i = 0; i < all.Length; i++) ink.Soft[i] = ink.Contrast < 20 ? 0 : Math.Max(0, Math.Min(255, 255 * (paper - 4 - ink.Dark[i]) / ink.Contrast));
                for (int i = 0; i < all.Length; i++) ink.Dark[i] = ink.Contrast < 20 ? 0 : (int)Math.Max(0, Math.Min(255, 255 * (from - ink.Dark[i]) / (from - to)));
                return ink;
            }
            public bool Any(int x, int dark = 100) { for (int y = 0; y < Height; y++) if (Dark[y * Width + x] > dark) return true; return false; }
            /// <summary>Only the columns from `left` to `right`.</summary>
            public Ink Part(int left, int right)
            {
                Ink ink = new Ink { Width = right - left + 1, Height = Height, Contrast = Contrast, Dark = new int[(right - left + 1) * Height], Soft = new int[(right - left + 1) * Height] };
                for (int y = 0; y < Height; y++) { Array.Copy(Dark, y * Width + left, ink.Dark, y * ink.Width, ink.Width); Array.Copy(Soft, y * Width + left, ink.Soft, y * ink.Width, ink.Width); }
                return ink;
            }
            /// <summary>How high the letters are.</summary>
            public int Tall()
            {
                int top = Height, bottom = 0;
                for (int i = 0; i < Dark.Length; i++) if (Dark[i] > 100) { top = Math.Min(top, i / Width); bottom = Math.Max(bottom, i / Width); }
                return bottom - top + 1;
            }
            /// <summary>The shapes from left to right, with a gap between them. Two digits that touch are one.</summary>
            public List<Run> Runs(int dark)
            {
                List<Run> all = new List<Run>(); int tall = Tall();
                for (int x = 0; x < Width; x++)
                {
                    int left = x; while (x < Width && Any(x, dark)) x++;
                    if (x == left) continue;
                    // A colon: two dots, one above the other, with nothing between them.
                    int dots = 0, full = 0; bool on = false;
                    for (int y = 0; y < Height; y++) { bool now = false; for (int at = left; at < x; at++) now |= Dark[y * Width + at] > dark; if (now) full++; if (now && !on) dots++; on = now; }
                    all.Add(new Run { Left = left, Right = x - 1, Colon = dots == 2 && x - left < .35 * tall && full < .65 * tall });
                }
                return all;
            }
            /// <summary>Black on white with a margin, `high` pixels high without it, side by side as often as `times`, with a word before it.</summary>
            public Bitmap Page(int high, int times, string word, bool soft)
            {
                using (Bitmap b = new Bitmap(Width, Height, PixelFormat.Format32bppRgb))
                {
                    int[] from = soft ? Soft : Dark; byte[] to = new byte[4 * from.Length]; for (int i = 0; i < from.Length; i++) to[4 * i] = to[4 * i + 1] = to[4 * i + 2] = (byte)(255 - from[i]);
                    BitmapData d = b.LockBits(new Rectangle(0, 0, Width, Height), ImageLockMode.WriteOnly, b.PixelFormat); Marshal.Copy(to, 0, d.Scan0, to.Length); b.UnlockBits(d);
                    int wide = Math.Max(1, Width * high / Height), gap = high, start = word == "" ? gap : 3 * high; Bitmap page = new Bitmap(start + times * (wide + gap), high + 2 * gap, PixelFormat.Format32bppRgb);
                    using (Graphics g = Graphics.FromImage(page))
                    using (ImageAttributes edge = new ImageAttributes())
                    {
                        edge.SetWrapMode(WrapMode.TileFlipXY);
                        g.Clear(Color.White); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        for (int n = 0; n < times; n++) g.DrawImage(b, new Rectangle(start + n * (wide + gap), gap, wide, high), 0, 0, Width, Height, GraphicsUnit.Pixel, edge);
                        if (word != "") using (Font f = new Font("Times New Roman", high * .8f, FontStyle.Bold, GraphicsUnit.Pixel))
                        {
                            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit; SizeF size = g.MeasureString(word, f, 9999, StringFormat.GenericTypographic);
                            g.DrawString(word, f, Brushes.Black, start - size.Width - high * .3f, gap + high * .06f, StringFormat.GenericTypographic);
                        }
                    }
                    return page;
                }
            }
        }
        class Run { public int Left, Right; public bool Colon; }
        class Ring { public int X, Y; /* Nothing of it is cut off. */ public bool Whole; }

        /// <summary>The middle of each ring whose row can be read. A ring at the edge of the list may be cut or fade out, but not where the name or the time stand.</summary>
        static List<Ring> Rings(Paper p, double ring)
        {
            const int Clear = 50, Pale = 28;
            int w = p.Width, h = p.Height; bool[] seen = new bool[w * h]; List<int> piece = new List<int>(); List<Ring> found = new List<Ring>();
            for (int i = 0; i < seen.Length; i++)
            {
                if (seen[i] || p.Gold(i % w, i / w) < Clear) continue;
                piece.Clear(); piece.Add(i); seen[i] = true; int left = w, right = 0, top = h, bottom = 0;
                for (int n = 0; n < piece.Count; n++)
                {
                    int x = piece[n] % w, y = piece[n] / w; left = Math.Min(left, x); right = Math.Max(right, x); top = Math.Min(top, y); bottom = Math.Max(bottom, y);
                    for (int dy = -1; dy < 2; dy++) for (int dx = -1; dx < 2; dx++)
                        if (p.Gold(x + dx, y + dy) >= Clear && !seen[(y + dy) * w + x + dx]) { seen[(y + dy) * w + x + dx] = true; piece.Add((y + dy) * w + x + dx); }
                }
                double wide = right - left + 1, high = bottom - top + 1;
                if (wide < .88 * ring || wide > 1.12 * ring || high > 1.12 * ring || high < .5 * ring) continue;
                int cx = (left + right) / 2, best = -1; double most = 0;
                // A full ring, or one without its lower or upper part.
                foreach (int cy in new[] { (top + bottom) / 2, top + (int)(wide / 2), bottom - (int)(wide / 2) })
                {
                    bool[] on = Circle(p, cx, cy, wide / 2, Clear); int all = 0, gold = 0;
                    for (int n = 0; n < on.Length; n++) { double y = cy + Math.Sin(n * 2 * Math.PI / on.Length) * wide / 2; if (y < top - 1 || y > bottom + 1) continue; all++; if (on[n]) gold++; }
                    if (gold > most * all + .02 * all) { most = (double)gold / all; best = cy; }
                }
                if (most < .7) continue;
                // How far up and down it can be seen at all.
                bool[] pale = Circle(p, cx, best, wide / 2, Pale); int quarter = pale.Length / 4, up = 0, down = 0;
                while (up < quarter && pale[(4 * quarter - up) % pale.Length] && pale[2 * quarter + up]) up++;
                while (down < quarter && pale[down] && pale[2 * quarter - down]) down++;
                double above = Math.Sin(up * Math.PI / 2 / quarter), below = Math.Sin(down * Math.PI / 2 / quarter);
                if (above >= .84 && below >= .4) found.Add(new Ring { X = cx, Y = best, Whole = above > .96 && below > .96 });
            }
            // The rings stand below each other.
            if (found.Count > 1) { int usual = found.Select(f => f.X).OrderBy(x => x).ElementAt(found.Count / 2); found.RemoveAll(f => Math.Abs(f.X - usual) > .2 * ring); }
            return found.OrderBy(f => f.Y).ToList();
        }
        /// <summary>Where the circle is golden, in 48 steps that begin on the right and go down first.</summary>
        static bool[] Circle(Paper p, int cx, int cy, double radius, int least)
        {
            bool[] on = new bool[48];
            for (int n = 0; n < on.Length; n++)
            {
                double sin = Math.Sin(n * 2 * Math.PI / on.Length), cos = Math.Cos(n * 2 * Math.PI / on.Length);
                for (double r = radius - 3; r <= radius + 1.5 && !on[n]; r += .5) on[n] = p.Gold((int)Math.Round(cx + cos * r), (int)Math.Round(cy + sin * r)) >= least;
            }
            return on;
        }

        /// <summary>All rows in this part of the picture. `ring`: how wide the ring around an icon is.</summary>
        internal static Boost[] Rows(Reader reader, Bitmap game, Rectangle part, double ring) { bool overlooked; return Rows(reader, game, part, ring, out overlooked); }
        static Boost[] Rows(Reader reader, Bitmap game, Rectangle part, double ring, out bool overlooked)
        {
            overlooked = false;
            // In a small window the letters are too thin, and more looks must agree. In a tiny one a 3 and a 5 look the same.
            if (ring < 28) return null;
            double larger = 50 / ring; if (larger < 1.1) return Rows(reader, new Paper(game, part), ring, 3, out overlooked);
            using (Bitmap b = Larger(game, part, larger)) return Rows(reader, new Paper(b, new Rectangle(0, 0, b.Width, b.Height)), ring * larger, ring < 38 ? 5 : 3, out overlooked);
        }
        /// <summary>`votes`: how sure a time must be. A good look counts 2.</summary>
        static Boost[] Rows(Reader reader, Paper p, double ring, int votes, out bool overlooked)
        {
            overlooked = false;
            // Letters that are paler than this fade out at the edge of the list. The next screen shows them better.
            const int Pale = 60, Clear = 150; List<Row> rows = new List<Row>(); List<Ring> rings = Rings(p, ring);
            // Something stands in front of the rows between.
            for (int n = 1; n < rings.Count; n++) if (rings[n].Y - rings[n - 1].Y > 1.8 * ring) return null;
            // The distance between the rows tells the size best. It is always the same, 1.335 rings. The middle of a ring that is cut is not exact.
            List<Ring> whole = rings.Where(r => r.Whole).ToList(); if (whole.Count > 2) ring = (whole[whole.Count - 1].Y - whole[0].Y) / 1.335 / (whole.Count - 1);
            // In a small window a ring may not be found: the next place above and below has a clear name, but no ring.
            if (votes > 3 && rings.Count > 0) foreach (double y in new[] { rings[0].Y - 1.335 * ring, rings[rings.Count - 1].Y + 1.335 * ring })
                if (y > .5 * ring && y < 7.45 * ring && Ink.Of(p, Rectangle.FromLTRB(rings[0].X + (int)(.6 * ring), (int)(y - .42 * ring), rings[0].X + (int)(3 * ring), (int)(y - .02 * ring))).Contrast >= Clear) overlooked = true;
            foreach (Ring at in rings)
            {
                // Everything in a row has its place, measured in rings from the middle of the icon.
                Func<double, double, double, double, Rectangle> part = (x, y, right, bottom) => Rectangle.FromLTRB(at.X + (int)(x * ring), at.Y + (int)Math.Floor(y * ring), at.X + (int)(right * ring), at.Y + (int)Math.Ceiling(bottom * ring));
                Rectangle place = part(5.9, -.2, 7.86, .2); Ink time = Last(Ink.Of(p, place), ring), name = Ink.Of(p, part(.6, -.42, 6.2, -.02)), about = Ink.Of(p, part(.6, .06, 6.2, .42));
                if (name.Contrast < Pale || time != null && time.Contrast < Pale) continue;
                Row row = new Row { Clear = at.Whole && name.Contrast >= Clear && (time == null || time.Contrast >= Clear), Name = new Question(name, Fix) };
                if (about.Contrast >= Pale) row.About = new Question(about, Small);
                if (time != null) row.Time = Times(time, p.Red(place), 100); rows.Add(row);
            }
            string[] looks = { "30 Time", "40 Time", "~40 Time", "~30 Time", "40", "60 at", "~40", "60 Time", "30", "40 at" };
            foreach (Question q in rows.SelectMany(r => r.Time)) q.Need = votes;
            Ask(reader, rows.SelectMany(r => r.Time).ToList(), looks);
            List<Row> again = rows.Where(r => r.Time.Length == 1 && r.Time[0].Answer == null && !r.Time[0].Colon).ToList(); foreach (Row r in again) r.Time = Close(r.Time[0].Ink);
            foreach (Question q in again.SelectMany(r => r.Time)) q.Need = votes;
            Ask(reader, again.SelectMany(r => r.Time).ToList(), looks);
            rows.RemoveAll(r => !r.Clear && !r.Left(new Boost()));
            Ask(reader, rows.Select(r => r.Name).ToList(), "50", "40", "~50", "~40", "60", "~60", "30", "~70");
            Ask(reader, rows.Where(r => r.About != null).Select(r => r.About).ToList(), "50", "~50", "~40", "60", "~60", "~70");
            List<Boost> all = new List<Boost>();
            foreach (Row r in rows)
            {
                bool known; Boost b = new Boost { Name = r.Called(out known) }; if (b.Name == "" || !known && (!r.Clear || votes > 3 || Half(b.Name))) { overlooked |= votes > 3 && r.Clear; continue; }
                r.Left(b); if (r.About != null) b.About = r.About.Answer ?? ""; all.Add(b);
            }
            return all.ToArray();
        }

        class Row
        {
            public Question Name, About;
            /// <summary>One for the whole time, or two for a time with hours, minutes and seconds.</summary>
            public Question[] Time = new Question[0];
            /// <summary>Nothing of the row is cut off or pale.</summary>
            public bool Clear;

            /// <summary>Puts the time, ready or paused into the boost. False when it is not clear.</summary>
            public bool Left(Boost b)
            {
                if (Time.Length == 0 || Time.Any(t => t.Answer == null)) return false;
                string one = Time[0].Answer; if (one == "Paused") { b.Paused = true; return true; } if (one == "Ready") { b.Ready = true; return true; }
                if (Time.Length == 1 && !Time[0].Colon) { b.Left = TimeSpan.FromHours(int.Parse(one)); return true; }
                // "11:39" and "39:56": the middle must be the same in both.
                string two = Time[Time.Length - 1].Answer; if (Time.Length > 1 && one.Substring(3) != two.Substring(0, 2)) return false;
                int hours = Time.Length > 1 ? int.Parse(one.Substring(0, 2)) : 0, minutes = int.Parse(two.Substring(0, 2)), seconds = int.Parse(two.Substring(3)); if (minutes > 59 || seconds > 59) return false;
                b.Left = new TimeSpan(hours, minutes, seconds); return true;
            }
            /// <summary>The name. `known`: the game has such a boost, else it stays as it was read.</summary>
            public string Called(out bool known)
            {
                known = true; if (Name.Answer != null && Name.Answer[0] != '?') return Name.Answer;
                List<string> sure = Name.Said.Where(n => n[0] != '?').Select(Bare).ToList();
                // "Refined Pill" lost a word that the small line tells.
                if (sure.Count == 0 && About != null && About.Said.Any(a => Regex.IsMatch(a, "ph|hys|siq", RegexOptions.IgnoreCase))) sure = Name.Said.Where(n => Grades.Any(g => n == "?" + g + " Pill")).Select(n => n.Substring(1).Replace(" Pill", " Body Pill")).ToList();
                if (sure.Count == 0) { known = false; sure = Name.Said.Select(n => n.Substring(1)).ToList(); }
                string name = sure.GroupBy(n => n).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault() ?? "";
                if (!known || !name.StartsWith("Admin Abuse: ") && !name.StartsWith("Server ")) return name;
                // One look is enough for the words, but not for the multiplier. The small line below tells it too, and nothing may say another one.
                string[] times = Name.Said.Concat(About == null ? new List<string>() : About.Said).Select(n => Regex.Match(n, @"(?<![\w.])[0-9.]+x(?= )").Value).Where(n => n != "").ToArray();
                return times.Length > 1 && times.All(t => t == times[0]) ? Regex.Replace(name, @"\A(Admin Abuse:|Server) ", "$1 " + times[0] + " ") : name;
            }
        }

        /// <summary>A text in the picture that is looked at in several ways, until enough of them agree.</summary>
        class Question
        {
            public readonly Ink Ink; readonly Func<string, string> read; readonly Dictionary<string, int> votes = new Dictionary<string, int>();
            /// <summary>What each look made of it, and what they agreed on, or null.</summary>
            public readonly List<string> Said = new List<string>(); public string Answer;
            /// <summary>A time with a colon that was seen in the picture.</summary>
            public bool Colon;
            /// <summary>So many votes make an answer. A good look has two, one that is less sure has one.</summary>
            public int Need = 3;
            /// <summary>`read`: makes a value of the text, or null. A "!" or a "?" before it marks one that is less sure, a "~" one that lacks something.</summary>
            public Question(Ink ink, Func<string, string> read) { Ink = ink; this.read = read; }
            /// <summary>False when the text says nothing that makes sense.</summary>
            public bool Hear(string text)
            {
                string got = read(text); if (string.IsNullOrEmpty(got)) return false;
                int n, sure = got[0] == '!' || got[0] == '?' ? 1 : 2; bool part = got[0] == '~'; got = got.TrimStart('!', '~'); Said.Add(got); if (part) return true; votes.TryGetValue(got, out n); votes[got] = n + sure;
                KeyValuePair<string, int> best = votes.OrderByDescending(v => v.Value).First();
                if (best.Value >= Need && best.Value >= 3 * (votes.Values.Sum() - best.Value)) Answer = best.Key;
                return true;
            }
        }
        /// <summary>Shows the reader all texts at once on one page, below each other, and again in another way those that are not clear yet.
        /// A way is how high the letters stand there, a ~ for soft letters, and a word before each text. A lone number often is no text for the reader, but with a word before it, it is.</summary>
        static void Ask(Reader reader, List<Question> all, params string[] ways)
        {
            foreach (string way in ways)
            {
                List<Question> open = all.Where(q => q.Answer == null).ToList(); if (open.Count == 0) return;
                string[] w = way.TrimStart('~').Split(' '); int high = int.Parse(w[0]), times = w.Length > 1 || open[0].Ink.Width > 5 * open[0].Ink.Height ? 1 : 2; string word = w.Length > 1 ? w[1] : "";
                List<Bitmap> parts = open.Select(q => q.Ink.Page(high, times, word, way[0] == '~')).ToList(); int step = parts[0].Height; List<Word> words;
                using (Bitmap page = new Bitmap(parts.Max(b => b.Width), step * parts.Count, PixelFormat.Format32bppRgb))
                {
                    using (Graphics g = Graphics.FromImage(page)) { g.Clear(Color.White); for (int n = 0; n < parts.Count; n++) g.DrawImageUnscaled(parts[n], 0, n * step); }
                    foreach (Bitmap b in parts) b.Dispose();
                    words = reader.Words(page);
                }
                for (int n = 0; n < open.Count; n++)
                {
                    string said = string.Join(" ", words.Where(o => (o.At.Y + o.At.Height / 2) / step == n).OrderBy(o => o.At.X).Select(o => o.Text));
                    if (word != "") said = Regex.Replace(said, @"\A\s*(?:T\wme|at)\b|\b(?:T\wme|at)\s*\z", "");
                    if (times == 1) open[n].Hear(said); else foreach (string half in Halves(said)) if (open[n].Hear(half)) break;
                }
            }
        }

        /// <summary>What there is to ask about the time. `dark`: how dark a shape is at least. In a small window a digit and the colon touch, but only with a pale edge.</summary>
        static Question[] Times(Ink ink, bool red, int dark)
        {
            List<Run> runs = ink.Runs(dark); int[] signs = Enumerable.Range(0, runs.Count).Where(i => runs[i].Colon).ToArray(); double tall = ink.Tall();
            if (signs.Length == 0)
            {
                Question[] thin = dark < 170 ? Times(ink, red, 170) : new Question[0]; if (thin.Length > 0 && thin[0].Colon) return thin;
                return new[] { new Question(ink, s => Word(s, red) ?? Days(s, runs.Count, ink.Width / tall)) };
            }
            // How many digits stand before, between and after the colons. Two digits often touch, then they are one wide shape.
            if (signs.Length > 2 || signs[0] == 0 || signs[signs.Length - 1] == runs.Count - 1) return new Question[0];
            int[] many = new int[signs.Length + 1];
            for (int n = 0; n < many.Length; n++)
            {
                int from = n == 0 ? 0 : signs[n - 1] + 1, to = n == signs.Length ? runs.Count - 1 : signs[n] - 1; if (to < from || to - from > 1) return new Question[0];
                many[n] = to > from || runs[to].Right - runs[from].Left + 1 > .85 * tall ? 2 : 1; if (many[n] < 2 && n > 0) return new Question[0];
            }
            if (many.Length == 2) return new[] { new Question(ink, s => Digits(s, many[0])) { Colon = true } };
            // The reader overlooks most times with two colons, so it gets "11:39" and "39:56".
            return new[] { new Question(ink.Part(0, runs[signs[1] - 1].Right), s => Digits(s, many[0])) { Colon = true }, new Question(ink.Part(runs[signs[0] + 1].Left, ink.Width - 1), s => Digits(s, 2)) { Colon = true } };
        }
        /// <summary>"2d 6h" as "2d6h", for when the reader stops at the gap, or nothing.</summary>
        static Question[] Close(Ink ink)
        {
            List<Run> runs = ink.Runs(100); double tall = ink.Tall(); int[] gaps = Enumerable.Range(1, Math.Max(0, runs.Count - 1)).Where(n => runs[n].Left - runs[n - 1].Right > .3 * tall).ToArray(); if (gaps.Length != 1) return new Question[0];
            Ink left = ink.Part(0, runs[gaps[0] - 1].Right + 1), right = ink.Part(runs[gaps[0]].Left - 1, ink.Width - 1), both = new Ink { Width = left.Width + right.Width, Height = ink.Height, Contrast = ink.Contrast };
            Func<int[], int[], int[]> join = (a, b) => Enumerable.Range(0, both.Width * both.Height).Select(i => { int x = i % both.Width, y = i / both.Width; return x < left.Width ? a[y * left.Width + x] : b[y * right.Width + x - left.Width]; }).ToArray();
            both.Dark = join(left.Dark, right.Dark); both.Soft = join(left.Soft, right.Soft);
            return new[] { new Question(both, s => Days(s, runs.Count, both.Width / tall)) };
        }
        static string[] Halves(string s) { s = s.Trim(); return s.Length < 3 ? new[] { s } : new[] { s.Substring(0, s.Length / 2).Trim(), s.Substring((s.Length + 1) / 2).Trim() }; }
        static string Word(string s, bool red)
        {
            s = Regex.Replace(s, @"[^A-Za-z]", "").ToLowerInvariant(); if (s.Length < 4) return null;
            return red && Far(s, "paused") <= 3 ? "Paused" : !red && Far(s, "ready") <= 2 ? "Ready" : null;
        }
        /// <summary>The hours in "2d 6h", or null.</summary>
        static string Days(string s, int shapes, double wide)
        {
            s = Regex.Replace(s, @"[\s\p{C}]", ""); Match m = Regex.Match(s, @"\A([0-9OolI|]{1,3})d(?:([0-9OolI|]{1,2})[hb])?\z");
            // Letters may touch and look like one, but there are never more shapes than letters, and a text that is too wide has more letters. `wide`: measured in the height of a letter.
            if (!m.Success || shapes > s.Length || wide > .8 * s.Length) return null;
            int hours = m.Groups[2].Success ? int.Parse(Figures(m.Groups[2].Value)) : 0; return hours > 23 ? null : (24 * int.Parse(Figures(m.Groups[1].Value)) + hours).ToString();
        }
        /// <summary>"05:07" for "5:07", or null when the text is not two numbers with a colon between them. `first`: how many digits the first one has in the picture.</summary>
        static string Digits(string s, int first)
        {
            // O, l and I stand for a digit. The colon was seen in the picture, so it may be lost or look strange, but that look counts less.
            Match m = Regex.Match(Regex.Replace(s, @"[\s\p{C}]", ""), @"\A([0-9OolI|]{" + first + @"})([^0-9A-Za-z]{0,2})([0-9OolI|]{2})\z");
            return m.Success ? (m.Groups[2].Value == ":" ? "" : "!") + Figures(m.Groups[1].Value).PadLeft(2, '0') + ":" + Figures(m.Groups[3].Value) : null;
        }
        /// <summary>A name that lost a word, such as "Refined Pill" or "Admin Abuse: 2x", or was misread, such as "Perfect 1k)dy Pill". A missing row is better than a wrong one.</summary>
        static bool Half(string name) { return Regex.IsMatch(name, @"\A(?:Admin Abuse:|Server)\s*(?:[0-9.]+x)?\s*(?:\S{0,2}|drop)\z", RegexOptions.IgnoreCase) || Grades.Any(g => name == g + " Pill") || Regex.IsMatch(name, @"[()\[\]{}|\\]|\d[a-wyz]|[a-z]\d"); }
        static string Figures(string s) { return Regex.Replace(Regex.Replace(s, "[Oo]", "0"), "[lI|]", "1"); }

        static readonly string[] Kinds = { "Awakening Luck", "Drop Luck", "Drops", "Gains", "Spirit Stones" }, Grades = { "Refined", "Flawed", "Heaven-grace" }, Pills = { "Refined", "Flawed", "Heaven-grace", "Heaven-Defying", "Fortune", "Jade", "Qi", "Body" };
        /// <summary>The name as the game writes it, or with a "?" before it as it was read, when the game has no such boost as far as known.</summary>
        static string Fix(string said)
        {
            string s = Regex.Replace(Regex.Replace(Regex.Replace(said, @"\p{C}", ""), @"\s*-\s*", "-"), @"\s+", " ").Trim();
            if (s.Length < 2) return "";
            // "Heaven's Blessing: Qi" from the shrine. Its kind counts.
            Match holy = Regex.Match(s, @"\A(\S+ \S{7,9}?)[:;.,\s]\s*(\S+)\z"); if (holy.Success && Far(holy.Groups[1].Value, "Heaven's Blessing") < 4) { string what = holy.Groups[2].Value; if (Regex.IsMatch(what, @"\A[QO0][il1I|.,]{0,2}\z")) return "Heaven's Blessing: Qi"; if (Far(what.ToLowerInvariant(), "physique") < 4) return "Heaven's Blessing: Physique"; }
            if (Far(s, "Mandate of Heaven") < 4) return "Mandate of Heaven"; if (Far(s, "Heaven's Blessing") < 4) return "Heaven's Blessing"; if (Far(s, "Sect Territory") < 3) return "Sect Territory";
            string[] w = s.Split(' ');
            bool admin = Like(w[0], "Admin"), server = Like(w[0], "Server");
            if ((admin || server) && w.Length > 1)
            {
                Match m = Regex.Match(s, @"\s([0-9OolIS]{1,2}(?:[.,][0-9OolIS]{1,2})?)\s?[xX]\s?(?=\S)"); string times = m.Success ? Figures(m.Groups[1].Value).Replace('S', '5').Replace(',', '.') + "x " : "";
                string rest = m.Success ? s.Substring(m.Index + m.Length) : string.Join(" ", w.Skip(admin ? 2 : 1));
                var near = (admin ? Kinds : new[] { "Qi", "Physique" }).Select(k => new { Kind = k, Off = Far(rest.Replace(" ", "").ToLowerInvariant(), k.Replace(" ", "").ToLowerInvariant()) }).OrderBy(k => k.Off).ToArray();
                // "Drop" may have lost its "s" or the word "Luck".
                bool known = rest.Trim().ToLowerInvariant() != "drop" && near[0].Off <= Math.Max(1, near[0].Kind.Length * 2 / 5) && near[0].Off < near[1].Off;
                return (known ? times == "" ? "~" : "" : "?") + (admin ? "Admin Abuse: " : "Server ") + times + (known ? near[0].Kind : rest);
            }
            if (w.Length < 2 || !Like(w[w.Length - 1], "Pill")) return "?" + s;
            bool all = true; w[w.Length - 1] = "Pill";
            for (int n = 0; n < w.Length - 1; n++)
            {
                string one = w[n].ToLowerInvariant(), is1 = Regex.IsMatch(one, @"\Aheaven.{2,7}ing\z") ? "Heaven-Defying" : Pills.FirstOrDefault(p => (one.Length <= p.Length || !one.EndsWith(p.ToLowerInvariant())) && Far(one, p.ToLowerInvariant()) <= (p.Length > 9 ? 3 : p.Length > 5 ? 2 : 1));
                if (is1 != null) w[n] = is1; else all = false;
            }
            // "Refined Pill" has lost a word.
            if (w.Length == 2 && Grades.Contains(w[0])) all = false;
            return (all ? "" : "?") + string.Join(" ", w);
        }
        /// <summary>The small line below the name, without the word "Paused". "7.75x Qi gain" is spelled the way the game does, also when some letters were misread. Its number stays as it was read.</summary>
        static string Small(string said)
        {
            said = Regex.Replace(said, @"\p{C}", "").Trim(); int last = said.LastIndexOf(' ');
            if (last > 0 && Like(said.Substring(last + 1), "Paused")) said = Regex.Replace(said.Substring(0, last), @"[\s\W]+\z", "");
            Func<string, bool> qi = t => Regex.IsMatch(t, @"\A[QO0][il1I|.,]{0,2}\z"), physique = t => t.Length > 5 && t.Length < 11 && Far(t.ToLowerInvariant(), "physique") < 5, gain = t => t.Length > 2 && t.Length < 6 && Far(t.ToLowerInvariant(), "gain") < 3;
            Match m = Regex.Match(said, @"\A([0-9OolI]{1,2}(?:\.[0-9OolI]{1,2})?)\.?\s?[xX]\s+(\S.*)\z"); string[] w = (m.Success ? m.Groups[2].Value : said).Split(' ');
            string kind = !m.Success || w.Length < 2 ? "" : qi(w[0]) ? w.Length > 3 && physique(w[2]) && gain(w[3]) ? "Qi & Physique" : gain(w[1]) ? "Qi" : "" : physique(w[0]) && gain(w[1]) ? "Physique" : "";
            if (kind != "") return Figures(m.Groups[1].Value) + "x " + kind + " gain" + (w.Length > 5 ? " for everyone in this server" : "");
            // A gain without its number or its kind is no vote, not even against another look. But its number helps with the name.
            return !w.Take(5).Any(gain) ? said : m.Success ? "~" + Figures(m.Groups[1].Value) + "x " + m.Groups[2].Value : "";
        }

        /// <summary>The last text of a strip, up to a wide gap, or null.</summary>
        static Ink Last(Ink ink, double ring)
        {
            // The frame of the row, a line from the top to the bottom, is no text.
            Func<int, bool> line = x => { int n = 0; for (int y = 0; y < ink.Height; y++) if (ink.Dark[y * ink.Width + x] > 60) n++; return n > .8 * ink.Height; };
            int right = ink.Width - 1; for (int x = right; x > ink.Width - .2 * ring; x--) if (line(x)) right = x - 1;
            while (right >= 0 && !ink.Any(right)) right--;
            if (right < 0) return null;
            int left = right; for (int x = right, gap = 0; x >= 0 && gap < .3 * ring; x--) if (ink.Any(x)) { left = x; gap = 0; } else gap++;
            return ink.Part(left, right);
        }
        /// <summary>Two words are the same but for a letter or two that were misread.</summary>
        static bool Like(string read, string word) { return Far(read.ToLowerInvariant(), word.ToLowerInvariant()) <= (word.Length > 5 ? 2 : 1); }
        /// <summary>How many letters differ, are missing or are too many.</summary>
        static int Far(string a, string b)
        {
            int[] row = Enumerable.Range(0, b.Length + 1).ToArray();
            for (int i = 1; i <= a.Length; i++)
            {
                int corner = row[0]; row[0] = i;
                for (int j = 1; j <= b.Length; j++) { int up = row[j]; row[j] = Math.Min(Math.Min(up, row[j - 1]) + 1, corner + (a[i - 1] == b[j - 1] ? 0 : 1)); corner = up; }
            }
            return row[b.Length];
        }

        /// <summary>One boost of the whole list, with everything that the screens said about it, the oldest first.</summary>
        class Entry { public string Name, About = ""; public readonly List<Boost> Seen = new List<Boost>(); }

        /// <summary>One list from several screens of it, read while it was scrolled. Each boost comes once, in the order of the game, with its newest time. A screen that is null counts for nothing.</summary>
        public static Boost[] Join(IList<Boost[]> screens)
        {
            List<Entry> all = new List<Entry>();
            // Usually a name stands for one row, and another time under the same name was misread. But when one screen shows it twice, there are two.
            HashSet<string> twice = new HashSet<string>(screens.Where(s => s != null).SelectMany(s => s.GroupBy(b => b.Name).Where(g => g.Count() > 1).Select(g => g.Key)));
            foreach (Boost[] screen in screens)
            {
                if (screen == null) continue;
                Entry[] mine = new Entry[screen.Length];
                for (int n = 0; n < screen.Length; n++)
                {
                    Boost b = screen[n]; List<Entry> same = all.Where(e => !mine.Contains(e) && Same(e.Name, b.Name)).OrderBy(e => e.Name == b.Name ? 0 : 1).ToList();
                    mine[n] = same.FirstOrDefault(e => e.Seen.Any(o => Fits(o, b))) ?? (twice.Contains(b.Name) ? null : same.FirstOrDefault());
                }
                int at = 0;
                for (int n = 0; n < screen.Length; n++)
                {
                    Boost b = screen[n];
                    if (mine[n] == null)
                    {
                        // A new one stands below the row above it, or above the next row that is already known.
                        if (n == 0) { Entry next = mine.FirstOrDefault(e => e != null); at = next == null ? all.Count : all.IndexOf(next); }
                        mine[n] = new Entry { Name = b.Name }; all.Insert(at, mine[n]);
                    }
                    at = all.IndexOf(mine[n]) + 1; mine[n].Seen.Add(b);
                    // The multiplier was not clear before.
                    if (b.Name != mine[n].Name && Bare(b.Name) == mine[n].Name) mine[n].Name = b.Name;
                    if (b.About != "") mine[n].About = b.About;
                }
            }
            return all.Select(Newest).ToArray();
        }
        static Boost Newest(Entry e)
        {
            Boost b = new Boost { Name = e.Name, About = e.About }, last = e.Seen.LastOrDefault(o => o.Paused || o.Ready || o.Left != null);
            if (last == null) return b;
            b.Paused = last.Paused; b.Ready = last.Ready;
            if (last.Left == null) return b;
            // Times that do not fit together: what most screens say, or nothing.
            List<Boost> times = e.Seen.Where(o => o.Left != null).ToList(); var votes = times.Select(o => new { Boost = o, Count = times.Count(t => Fits(t, o)) }).ToList(); int most = votes.Max(v => v.Count);
            last = votes.Last(v => v.Count == most).Boost;
            if (votes.All(v => v.Count < most || Fits(v.Boost, last))) b.Left = last.Left;
            return b;
        }
        /// <summary>Both can be the same row, some seconds apart. From a day on, the game shows only hours.</summary>
        static bool Fits(Boost a, Boost b)
        {
            if (a.Left == null || b.Left == null) return true;
            return (a.Left.Value - b.Left.Value).Duration() <= (a.Left.Value.TotalDays >= 1 || b.Left.Value.TotalDays >= 1 ? TimeSpan.FromMinutes(62) : TimeSpan.FromMinutes(2));
        }
        static string Bare(string name) { return Regex.Replace(name, @"\b[0-9.]+x ", ""); }
        static bool Same(string a, string b)
        {
            if (a == b || Bare(a) == b || Bare(b) == a) return true;
            // An unknown name may be read a little differently, but another number is another boost.
            return Math.Min(a.Length, b.Length) > 9 && Far(a, b) <= Math.Min(a.Length, b.Length) / 10 && Regex.Replace(a, "[^0-9]", "") == Regex.Replace(b, "[^0-9]", "");
        }
    }
}
