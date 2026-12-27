using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Cultivation
{
    /// <summary>Reads how much Qi and Physique the profile of the game shows. A number that is not sure is null: a wrong one would spoil the day.
    /// The reader of Windows takes the capital O of the game for a zero, so 22 Oc looks like "220c". So the letters are also counted and measured in the picture, and both must fit.</summary>
    public static class ProfileReader
    {
        /// <summary>Each stands for a thousand times more than the one before it.</summary>
        static readonly string[] Endings = { "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };

        /// <summary>"1.3Oc", "459.9Sx", "12.5B".</summary>
        public static string Short(double n)
        {
            if (double.IsNaN(n) || double.IsInfinity(n)) return "?";
            double v = Math.Abs(n); int step = -1;
            while (step < Endings.Length - 1 && Tenth(v) >= 1000) { v /= 1000; step++; }
            v = Tenth(v); return (n < 0 && v > 0 ? "-" : "") + v.ToString("0.#", CultureInfo.InvariantCulture) + (step < 0 ? "" : Endings[step]);
        }
        static double Tenth(double v) { return Math.Round(v, 1, MidpointRounding.AwayFromZero); }

        /// <summary>`profile`: the profile, cut out of the game. True when both numbers are sure. Each one that is not is null.</summary>
        public static bool Read(Reader reader, Bitmap profile, out double? qi, out double? physique)
        {
            qi = physique = null; if (profile == null || profile.Width < 100 || profile.Height < 100) return false;
            foreach (double large in new[] { 1, 1.5, 2, 3 })
            {
                if (profile.Width * large > 2500 || profile.Height * large > 2500) break;
                List<Word> words; using (Bitmap b = Cut(profile, new RectangleF(0, 0, profile.Width, profile.Height), large, 0)) words = reader.Words(b);
                PointF a, c; double one; if (!Boxes(words, large, out a, out c, out one)) continue;
                qi = Number(reader, profile, a, one, @"\A[QO0q][il1I|!j]\z"); physique = Number(reader, profile, c, one, @"\APh?[a-z]{2,5}[uq]+e\z");
                break;
            }
            return qi != null && physique != null;
        }

        /// <summary>Where the words Qi and Physique begin, and how far apart they are. Qi is too short to be read each time, but it stands above "Spirit Stones" and left of "Physique".
        /// The multipliers further down have other neighbors.</summary>
        static bool Boxes(List<Word> words, double large, out PointF qi, out PointF physique, out double one)
        {
            qi = physique = PointF.Empty; one = 0;
            foreach (Word p in words.Where(w => Regex.IsMatch(w.Text, @"\APh?ys[a-z]{2,5}\z")).OrderBy(w => w.At.Y)) foreach (Word s in words.Where(w => w.Text == "Spirit"))
            {
                double wide = p.At.X - s.At.X, down = s.At.Y - p.At.Y; if (wide < 60 * large || down < wide * .28 || down > wide * .38) continue;
                if (!words.Any(w => w.Text == "Stones" && Near(w.At.X - s.At.X, wide * .235, wide * .04) && Near(w.At.Y, s.At.Y, wide * .04))) continue;
                physique = new PointF((float)(p.At.X / large), (float)(p.At.Y / large)); qi = new PointF((float)(s.At.X / large), physique.Y); one = wide / large; return true;
            }
            return false;
        }
        static bool Near(double a, double b, double off) { return Math.Abs(a - b) <= off; }

        /// <summary>The number below a word. `one`: how far the two boxes are apart, the measure for everything here. `word`: how the word may look.</summary>
        static double? Number(Reader reader, Bitmap profile, PointF at, double one, string word)
        {
            RectangleF number = new RectangleF((float)(at.X - .03 * one), (float)(at.Y + .1 * one), (float)(.6 * one), (float)(.135 * one)), box = new RectangleF(number.X, (float)(at.Y - .04 * one), number.Width, (float)(.275 * one));
            if (!new RectangleF(0, 0, profile.Width, profile.Height).Contains(box)) return null;
            List<Row> rows = Row.All(profile, number, 900 / one); if (rows.Count == 0) return null;
            // One look can misread a digit, so two must agree, and when another one says something else, four.
            Dictionary<string, int> votes = new Dictionary<string, int>(); bool named = false;
            foreach (int size in new[] { 600, 250, 400, 900, 500, 320, 750 }) foreach (bool whole in new[] { true, false })
            {
                List<string> lines; using (Bitmap b = Cut(profile, whole ? box : number, size / one, 20)) lines = reader.Lines(b).Select(l => Regex.Replace(l, @"\s", "")).ToList();
                if (whole && lines.Any(l => Regex.IsMatch(l, word))) named = true;
                foreach (string n in lines.Select(l => rows.Select(r => r.Fits(l)).FirstOrDefault(f => f != null)).Where(f => f != null).Distinct()) { int had; votes.TryGetValue(n, out had); votes[n] = had + 1; }
                string best = votes.OrderByDescending(v => v.Value).Select(v => v.Key).FirstOrDefault();
                if (named && best != null && votes[best] >= (votes.Count == 1 ? 2 : 4) && votes.All(v => v.Key == best || v.Value * 4 <= votes[best])) return double.Parse(best, NumberStyles.Float, CultureInfo.InvariantCulture);
            }
            return null;
        }

        static Bitmap Cut(Bitmap from, RectangleF part, double large, int edge)
        {
            Bitmap b = new Bitmap(Math.Max(1, (int)(part.Width * large)) + 2 * edge, Math.Max(1, (int)(part.Height * large)) + 2 * edge, PixelFormat.Format32bppRgb);
            using (Graphics g = Graphics.FromImage(b))
            {
                // The color of the boxes, so that no edge looks like a letter.
                g.Clear(Color.FromArgb(236, 228, 212)); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(from, new RectangleF(edge, edge, b.Width - 2 * edge, b.Height - 2 * edge), part, GraphicsUnit.Pixel);
            }
            return b;
        }

        /// <summary>The shapes of the letters in one number, from left to right.</summary>
        class Row
        {
            /// <summary>One letter, or one digit. `Round`: its corners are empty, as those of an O and not of a D.</summary>
            class Shape { public Rectangle At; public bool Dot, Round; }
            List<Shape> shapes; int high;

            /// <summary>In small pictures letters touch each other or fall apart, so there are several tries with more or less ink.</summary>
            public static List<Row> All(Bitmap from, RectangleF part, double large)
            {
                int w, h; byte[] c;
                using (Bitmap b = Cut(from, part, large, 0))
                {
                    w = b.Width; h = b.Height; c = new byte[4 * w * h]; BitmapData d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
                    Marshal.Copy(d.Scan0, c, 0, c.Length); b.UnlockBits(d);
                }
                int[] light = Enumerable.Range(0, w * h).Select(i => (c[4 * i] + c[4 * i + 1] + c[4 * i + 2]) / 3).ToArray(), sorted = light.OrderBy(v => v).ToArray();
                int ground = sorted[sorted.Length / 2], ink = sorted[sorted.Length / 100]; List<Row> all = new List<Row>(); if (ground - ink < 70) return all;
                foreach (double much in new[] { .6, .55, .65, .5 }) { Row r = Of(light, w, h, (int)(ink + (ground - ink) * much)); if (r != null) all.Add(r); }
                return all;
            }

            static Row Of(int[] light, int w, int h, int most)
            {
                bool[] seen = new bool[w * h]; Stack<int> next = new Stack<int>(); List<Rectangle> parts = new List<Rectangle>();
                for (int i = 0; i < seen.Length; i++)
                {
                    if (seen[i] || light[i] > most) continue;
                    int left = w, right = 0, top = h, bottom = 0, size = 0; seen[i] = true; next.Push(i);
                    while (next.Count > 0)
                    {
                        int at = next.Pop(), x = at % w, y = at / w; size++; left = Math.Min(left, x); right = Math.Max(right, x); top = Math.Min(top, y); bottom = Math.Max(bottom, y);
                        foreach (int to in new[] { x > 0 ? at - 1 : at, x < w - 1 ? at + 1 : at, y > 0 ? at - w : at, y < h - 1 ? at + w : at }) if (!seen[to] && light[to] <= most) { seen[to] = true; next.Push(to); }
                    }
                    if (size * 1500 > w * h) parts.Add(Rectangle.FromLTRB(left, top, right + 1, bottom + 1));
                }
                // The pieces of one letter stand above each other.
                List<Rectangle> letters = new List<Rectangle>();
                foreach (Rectangle p in parts.OrderBy(p => p.X))
                {
                    int n = letters.Count - 1;
                    if (n >= 0 && Math.Min(letters[n].Right, p.Right) - p.X > Math.Min(letters[n].Width, p.Width) / 2) letters[n] = Rectangle.Union(letters[n], p); else letters.Add(p);
                }
                if (letters.Count < 2 || letters.Count > 7) return null;
                // Whatever touches the edge is not a letter of this number, or it is cut.
                if (letters.Any(p => p.X == 0 || p.Y == 0 || p.Right == w || p.Bottom == h)) return null;
                // The number begins right below its word. Otherwise its first digits are hidden.
                if (letters[0].X > h / 2) return null;
                int high = letters[0].Height, foot = letters[0].Bottom; if (high < h * .4) return null;
                // The gaps are small. A larger one means that something between them is hidden.
                for (int n = 1; n < letters.Count; n++) if (letters[n].X - letters[n - 1].Right > high / 2) return null;
                return new Row
                {
                    high = high, shapes = letters.Select(p => new Shape
                    {
                        At = p, Dot = p.Height < high * .3 && p.Width < high * .3 && Math.Abs(p.Bottom - foot) < high * .12,
                        Round = new[] { p.X, p.Right - p.Width / 6 }.All(x => new[] { p.Y, p.Bottom - p.Height / 10 }.All(y => Enumerable.Range(0, p.Width / 6 * (p.Height / 10)).All(i => light[(y + i / Math.Max(1, p.Width / 6)) * w + x + i % Math.Max(1, p.Width / 6)] > most)))
                    }).ToList()
                };
            }

            /// <summary>What was read, as a number such as "8.1E27", or null when it does not fit to the shapes.</summary>
            public string Fits(string said)
            {
                said = Regex.Replace(said, "[,·•]", "."); string letters = said.Replace(".", ""); List<Shape> solid = shapes.Where(s => !s.Dot).ToList();
                if (letters.Length != solid.Count || said.Length != shapes.Count) return null;
                for (int n = 0; n < said.Length; n++) if (said[n] == '.' != shapes[n].Dot) return null;
                int step; int end = Ending(letters, solid, out step); if (end == 0) return null;
                // Two letters that touch would be too wide for a digit.
                if (solid.Take(solid.Count - end).Any(s => s.At.Width > high * .75 || !Near(s.At.Height, high, high * .15))) return null;
                string number = Regex.Replace(Regex.Replace(said.Substring(0, said.Length - end), "[Il|i]", "1"), "[Oo]", "0");
                return Regex.IsMatch(number, @"\A[1-9][0-9]{0,2}(\.[0-9]{1,2})?\z") ? number + "E" + 3 * (step + 1) : null;
            }

            /// <summary>How many letters the ending has, or 0 when it is not clear.</summary>
            int Ending(string letters, List<Shape> solid, out int step)
            {
                step = -1; if (letters.Length < 2) return 0;
                Shape first = solid[solid.Count - 2]; string two = letters.Substring(letters.Length - 2).ToLowerInvariant(); bool wide = first.At.Width > high * .75 && first.At.Width < high * 1.15;
                // Only a wide and round letter is an O. A zero is thin, and a D has corners.
                if (letters.Length > 2 && Regex.IsMatch(two, @"\A[o0q]c\z")) { if (wide && first.Round) step = Array.IndexOf(Endings, "Oc"); }
                else if (letters.Length > 2 && two == "dc") { if (wide && !first.Round) step = Array.IndexOf(Endings, "Dc"); }
                else if (letters.Length > 2 && Regex.IsMatch(two, @"\An[o0]\z")) step = Array.IndexOf(Endings, "No");
                else if (letters.Length > 2 && Regex.IsMatch(two, @"\A[s5]x\z")) step = Array.IndexOf(Endings, "Sx");
                else if (letters.Length > 2 && Regex.IsMatch(two, @"\A[s5]p\z")) step = Array.IndexOf(Endings, "Sp");
                else if (letters.Length > 2 && Regex.IsMatch(two, @"\A[qo0]a\z")) step = Array.IndexOf(Endings, "Qa");
                else if (letters.Length > 2 && Regex.IsMatch(two, @"\Aq[il1|!]\z")) step = Array.IndexOf(Endings, "Qi");
                else { step = "KMBT".IndexOf(letters[letters.Length - 1]); if (letters[letters.Length - 1] == 'k') step = 0; return step < 0 ? 0 : 1; }
                return step < 0 ? 0 : 2;
            }
        }
    }
}
