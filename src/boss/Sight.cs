using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Alchemy;

namespace Bosses
{
    /// <summary>Tells single letters of the game apart by comparing them with letters drawn from the fonts of Windows. The text reader of Windows needs whole words.</summary>
    public class Letters
    {
        /// <summary>No I: it looks like the 1, which is far more likely as a key.</summary>
        public const string All = "ABCDEFGHJKLMNOPQRSTUVWXYZ123456789";
        // The letters of the game have serifs and strong and thin lines. These fonts are the nearest that every Windows has.
        static readonly string[] Fonts = { "Times New Roman", "Georgia", "Cambria", "Palatino Linotype", "Constantia" };
        const int GridW = 10, GridH = 12;
        const double Slim = .1;                                 // the game's letters may be narrower than these fonts: the width counts little
        const double Soft = .12;                                // thin lines count nearly as much as thick ones
        class Shape { public char Key; public float[] Ink; public double Wide; public int Tall; }
        // A small letter is blurred: its thick lines get wider and its thin ones weaker. So the letters are drawn in these heights.
        static readonly int[] Heights = { 8, 10, 13, 18, 26 };
        readonly List<Shape> shapes = new List<Shape>();
        readonly float[] ink = new float[GridW * GridH];
        readonly double[] best = new double[128];

        public Letters()
        {
            foreach (string name in Fonts)
                foreach (FontStyle style in new[] { FontStyle.Regular, FontStyle.Bold })
                    using (Font f = new Font(name, 60, style, GraphicsUnit.Pixel))
                    {
                        if (f.Name != name) continue;       // not on this PC
                        foreach (char c in All) Draw(c, f);
                    }
        }
        void Draw(char c, Font f)
        {
            using (Bitmap b = new Bitmap(120, 110, PixelFormat.Format32bppRgb))
            using (Graphics g = Graphics.FromImage(b))
            {
                g.Clear(Color.Black); g.TextRenderingHint = TextRenderingHint.AntiAlias; g.DrawString(c.ToString(), f, Brushes.White, 20, 15);
                BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
                int[] px = new int[b.Width * b.Height]; Marshal.Copy(d.Scan0, px, 0, px.Length); b.UnlockBits(d);
                int w = b.Width, l = w, r = -1, t = b.Height, low = -1;
                for (int y = 0; y < b.Height; y++) for (int x = 0; x < w; x++) if ((px[y * w + x] & 255) >= 128) { l = Math.Min(l, x); r = Math.Max(r, x); t = Math.Min(t, y); low = Math.Max(low, y); }
                // The sums of all pixels to the left and above give the mean of any box at once.
                float[] sum = new float[(w + 1) * (b.Height + 1)];
                for (int y = 0; y < b.Height; y++) { float row = 0; for (int x = 0; x < w; x++) { row += (px[y * w + x] & 255) / 255f; sum[(y + 1) * (w + 1) + x + 1] = sum[y * (w + 1) + x + 1] + row; } }
                foreach (int tall in Heights)
                    foreach (double slim in new[] { 1, .78 })
                    {
                        double ky = (low - t + 1.0) / tall, kx = ky / slim; int nx = (int)((r - l + 1) / kx) + 4, ny = tall + 4; float[] v = new float[nx * ny];
                        for (int y = 0; y < ny; y++)
                            for (int x = 0; x < nx; x++)
                            {
                                int x0 = Clip(l + (x - 1.6) * kx, w), x1 = Clip(l + (x - .6) * kx, w), y0 = Clip(t + (y - 1.7) * ky, b.Height), y1 = Clip(t + (y - .7) * ky, b.Height);
                                if (x1 > x0 && y1 > y0) v[y * nx + x] = (sum[y1 * (w + 1) + x1] - sum[y0 * (w + 1) + x1] - sum[y1 * (w + 1) + x0] + sum[y0 * (w + 1) + x0]) / ((x1 - x0) * (y1 - y0));
                            }
                        float most = v.Max(); if (most > 0) for (int i = 0; i < v.Length; i++) v[i] /= most;
                        Shape s = new Shape { Key = c, Ink = new float[GridW * GridH], Tall = tall }; double high;
                        if (Fit(v, nx, 0, 0, nx, ny, s.Ink, out s.Wide, out high, .15)) shapes.Add(s);
                    }
            }
        }
        static int Clip(double v, int most) { return Math.Max(0, Math.Min(most, (int)(v + .5))); }

        /// <summary>Stretches the letter over the grid, whatever its size, and takes its mean away. False when there is no letter.</summary>
        static bool Fit(float[] v, int w, int x0, int y0, int x1, int y1, float[] to, out double wide, out double high, double cut)
        {
            wide = 1; high = 0;
            // Its edges to a part of a pixel: where the strongest pixel of a column or row reaches half.
            double l = Edge(v, w, x0, y0, x1, y1, true, false, cut), r = Edge(v, w, x0, y0, x1, y1, true, true, cut), t = Edge(v, w, x0, y0, x1, y1, false, false, cut), b = Edge(v, w, x0, y0, x1, y1, false, true, cut);
            if (l < 0 || t < 0 || r - l < 1.5 || b - t < 4) return false;
            high = b - t; wide = (r - l) / high;
            double sum = 0, sq = 0;
            for (int gy = 0; gy < GridH; gy++)
                for (int gx = 0; gx < GridW; gx++)
                {
                    double s = 0;
                    for (int k = 0; k < 9; k++) s += At(v, w, x0, y0, x1, y1, l + (gx + (k % 3 + .5) / 3) * (r - l) / GridW - .5, t + (gy + (k / 3 + .5) / 3) * (b - t) / GridH - .5);
                    s = s / 9; s = s * (1 + Soft) / (s + Soft); to[gy * GridW + gx] = (float)s; sum += s;
                }
            for (int i = 0; i < to.Length; i++) { to[i] -= (float)(sum / to.Length); sq += to[i] * to[i]; }
            if (sq < 1e-6) return false;
            float n = (float)(1 / Math.Sqrt(sq)); for (int i = 0; i < to.Length; i++) to[i] *= n;
            return true;
        }
        static double At(float[] v, int w, int x0, int y0, int x1, int y1, double x, double y)
        {
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y); double fx = x - ix, fy = y - iy, s = 0;
            for (int k = 0; k < 4; k++)
            {
                int px = ix + (k & 1), py = iy + (k >> 1);
                if (px >= x0 && px < x1 && py >= y0 && py < y1) s += v[py * w + px] * ((k & 1) == 0 ? 1 - fx : fx) * (k < 2 ? 1 - fy : fy);
            }
            return s;
        }
        /// <summary>The first (or last) column or row with ink, as a place between the pixels.</summary>
        static double Edge(float[] v, int w, int x0, int y0, int x1, int y1, bool column, bool last, double cut)
        {
            int n = column ? x1 - x0 : y1 - y0, m = column ? y1 - y0 : x1 - x0; double before = 0;
            for (int i = 0; i < n; i++)
            {
                int a = last ? n - 1 - i : i; double top = 0;
                for (int j = 0; j < m; j++) top = Math.Max(top, column ? v[(y0 + j) * w + x0 + a] : v[(y0 + a) * w + x0 + j]);
                if (top >= cut)
                {
                    double part = Math.Min(1, Math.Max(top, before));   // a soft pixel before the edge belongs to it in part
                    double at = i - Math.Min(1, before / part);
                    return last ? n - at + (column ? x0 : y0) : at + (column ? x0 : y0);
                }
                before = top;
            }
            return -1;
        }

        /// <summary>How sure the last letter was: the likeness of the best sign, and how far the next one was behind.</summary>
        public double Like, Lead;
        /// <summary>The letter in a part of a picture of ink (0 to 1), or '?' when it is not sure.</summary>
        public char Read(float[] v, int w, int x0, int y0, int x1, int y1, double cut = .2, double like = .72, double lead = .025)
        {
            Like = Lead = 0; double wide, high;
            if (!Fit(v, w, x0, y0, x1, y1, ink, out wide, out high, cut)) return '?';
            int tall = Heights[0]; foreach (int t in Heights) if (Math.Abs(Math.Log(t / high)) < Math.Abs(Math.Log(tall / high))) tall = t;
            Array.Clear(best, 0, best.Length);
            foreach (Shape s in shapes)
            {
                if (s.Tall != tall) continue;
                double c = 0; float[] a = s.Ink;
                for (int i = 0; i < a.Length; i++) c += a[i] * ink[i];
                c -= Slim * Math.Abs(Math.Log(wide / s.Wide));
                if (c > best[s.Key]) best[s.Key] = c;
            }
            char first = '?'; double one = 0, two = 0;
            foreach (char c in All) if (best[c] > one) { two = one; one = best[c]; first = c; } else if (best[c] > two) two = best[c];
            Like = one; Lead = one - two; Best = first;
            return one >= like && Lead >= lead ? first : '?';
        }
        public char Best;
    }

    /// <summary>Finds the signs of a boss fight in pictures of the game. Sizes are shares of the height of the game (h), measured at 1017 pixels: U is one of those.
    /// It remembers a little from the last picture (which prompt was read, where the ring was), only to be quicker: each picture is judged alone.</summary>
    public class Sight : ISight
    {
        const double Tall = 1017;
        readonly Reader reader; readonly Letters letters = new Letters();
        Pic p; int[] px; int w, h; double u, mid;               // the picture, one of 1017 parts of its height, its middle from left to right
        float[] ink = new float[0];

        public Sight() : this(new Reader()) { }
        public Sight(Reader reader) { this.reader = reader; }

        void Take(Pic game) { p = game; px = p.Px; w = p.W; h = p.H; u = h / Tall; mid = w / 2.0; }
        int Px(double x, double y)
        {
            int ix = (int)(x + .5), iy = (int)(y + .5);
            return ix < 0 || iy < 0 || ix >= w || iy >= h ? 0 : px[iy * w + ix];
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static int R(int c) { return c >> 16 & 255; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static int G(int c) { return c >> 8 & 255; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static int B(int c) { return c & 255; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static int Max(int c) { return Math.Max(R(c), Math.Max(G(c), B(c))); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static int Min(int c) { return Math.Min(R(c), Math.Min(G(c), B(c))); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static int Sum(int c) { return R(c) + G(c) + B(c); }
        static double Part(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }

        /// <summary>The next picture has nothing to do with the last one.</summary>
        public void Forget() { lastCheck = null; lastRing = null; ringNone = ringTurn = ticketWait = ticketTry = skipWait = skipTry = 0; signed = false; Array.Clear(votes, 0, votes.Length); light.Clear(); }

        public Seen Look(Pic game)
        {
            Take(game);
            Seen s = new Seen();
            if (w < 200 || h < 200) return s;
            s.Bar = Frame();
            if (s.Bar) s.Health = Red();
            s.Scene = !s.Bar && !Gauge() && !Panel();
            if (!s.Bar) s.Check = Disc();                       // its place is also that of the gauge, so it is looked for in every picture
            if (s.Check != null && lastCheck != null)
            {
                // The same check as in the last picture: a petal over the ring or a flash does not make another one of it.
                if (s.Check.Key == '?') s.Check.Key = lastCheck.Key;
                if (lastCheck.Mash && !s.Check.Mash) { s.Check.Mash = true; s.Check.Far = lastCheck.Far; }
            }
            lastCheck = s.Check;
            if (s.Scene && s.Check == null) s.Skip = SkipWord(); else skipWait = skipTry = 0;
            circle = 0;
            if (!s.Bar && !s.Scene) Prompt(s);
            if (s.Bar || s.Scene) s.Lock = Ring(); else lastRing = null;        // without a fight there is nothing to lock on
            return s;
        }

        // ---------------------------------------------------------------- the bars of the game
        // The bar of the boss: a gold frame with lines at 41 and 82, red between them. 0 % is 375.5 left of the middle, 100 % as far right.
        const double BarHalf = 375.5;
        static bool Gold(int c) { int r = R(c), g = G(c), b = B(c); return r >= 125 && r <= 235 && r - g >= 25 && r - g <= 90 && g - b >= 28; }
        bool Frame()
        {
            int top = 0, low = 0, dark = 0, n = 0;
            for (double x = -330; x <= 330; x += 15)
            {
                if (Math.Abs(x) < 95) continue;                 // an ornament hangs in the middle
                n++;
                bool a = false, b = false;
                for (double y = 39; y <= 43; y += .8) a |= Gold(Px(mid + x * u, y * u));
                for (double y = 79.5; y <= 84; y += .8) b |= Gold(Px(mid + x * u, y * u));
                int c = Px(mid + x * u, 60 * u);
                if (a) top++; if (b) low++;
                if (G(c) < 95 && B(c) < 100) dark++;
            }
            return top >= .85 * n && low >= .85 * n && dark >= .9 * n;
        }
        /// <summary>Red is strong in the part that is left. What was just lost stays as a pale red for a moment, and is not counted.</summary>
        double Red()
        {
            int from = (int)(mid - BarHalf * u), to = (int)(mid + BarHalf * u), last = from - 1, miss = 0;
            for (int x = from; x <= to; x++)
            {
                bool red = false;
                for (double y = 46; y <= 52 && !red; y += 1.5) { int c = Px(x, y * u); red = R(c) >= 146 && G(c) <= 32 && B(c) <= 34; }
                if (red) { last = x; miss = 0; }
                else if (x > from + 14 * u && ++miss > 6 * u) break;        // the left end is covered by the ornament
            }
            return last < from ? 0 : Part((last + 1 - from) / (2 * BarHalf * u));
        }
        /// <summary>The two scales with BREAK between them at the lower middle: light lines at 846 and 892, a brown one at 887.</summary>
        bool Gauge()
        {
            int n = 0, hit = 0;
            for (double x = 80; x <= 200; x += 10)
                for (int side = -1; side <= 1; side += 2)
                {
                    n++;
                    int one = 0, two = 0, low = 765;
                    for (double y = 844; y <= 848; y += .8) one = Math.Max(one, Min(Px(mid + side * x * u, y * u)));
                    for (double y = 885; y <= 889; y += .8) low = Math.Min(low, Max(Px(mid + side * x * u, y * u)));
                    for (double y = 889; y <= 894; y += .8) two = Math.Max(two, Min(Px(mid + side * x * u, y * u)));
                    if (one >= 165 && two >= 165 && low <= 105) hit++;
                }
            return hit >= .75 * n;
        }
        /// <summary>The bars of the player at the upper left: three frames of light lines. The chat can cover them, the gauge is there then.</summary>
        static readonly double[] Frames = { 107, 149, 154.5, 196, 201.5, 243.5 };
        bool Panel()
        {
            int n = 0, hit = 0, deep = 0;
            for (int i = 0; i < 6; i++)
                for (double x = 440; x <= 486; x += 6)
                {
                    int best = 0, c = 0; double y = Frames[i];
                    for (double d = -3; d <= 3; d += .8) { int q = Px(x * u, (y + d) * u); if (Min(q) > best) { best = Min(q); c = q; } }
                    n++;
                    if (best >= 150 && R(c) - B(c) >= 12 && R(c) - B(c) <= 80) hit++;
                    if (Min(Px(x * u, (y + (i % 2 == 0 ? 10 : -10)) * u)) < best - 70) deep++;      // the bar itself, red, blue or green
                }
            return hit >= .8 * n && deep >= .33 * n;
        }

        // ---------------------------------------------------------------- the skill check
        // The disc: middle at 854, radius 32 to 41, nearly black, with a light rim and a cream letter.
        const double DiscY = 854;
        double discX, discY, discR; Check lastCheck;
        Check Disc()
        {
            for (int k = 0; k < 49; k++)
            {
                // From the usual middle outwards.
                int a = Order[k]; double x = mid + (a % 7 - 3) * 6 * u, y = (DiscY + (a / 7 - 3) * 6) * u;
                bool dark = true;
                for (int i = 0; i < 12 && dark; i++) dark = Max(Px(x + 23 * u * Cos[i * 6], y + 23 * u * Sin[i * 6])) < 62;
                if (dark && Rim(x, y)) return Sign();
            }
            return null;
        }
        const int Turn = 72;
        static readonly double[] Cos = Enumerable.Range(0, Turn).Select(i => Math.Cos(i * 2 * Math.PI / Turn)).ToArray(), Sin = Enumerable.Range(0, Turn).Select(i => Math.Sin(i * 2 * Math.PI / Turn)).ToArray();
        static readonly int[] Order = Enumerable.Range(0, 49).OrderBy(a => (a % 7 - 3) * (a % 7 - 3) + (a / 7 - 3) * (a / 7 - 3)).ToArray();
        readonly double[] far = new double[Turn / 2];
        /// <summary>Goes out from the middle to the first light point in 36 directions: these must lie on one circle.</summary>
        bool Rim(double x, double y)
        {
            for (int round = 0; round < 3; round++)
            {
                double sx = 0, sy = 0, sum = 0; int n = far.Length, found = 0;
                for (int i = 0; i < n; i++)
                {
                    far[i] = 0;
                    for (double r = 22; r <= 50; r += .7)
                        if (Max(Px(x + r * u * Cos[2 * i], y + r * u * Sin[2 * i])) >= 135) { far[i] = r; break; }
                    if (far[i] == 0) continue;
                    found++; sum += far[i]; sx += far[i] * Cos[2 * i]; sy += far[i] * Sin[2 * i];
                }
                if (found < .9 * n) return false;
                double mean = sum / found; int near = 0;
                foreach (double r in far) if (Math.Abs(r - mean) <= 2.6) near++;
                if (near >= .9 * n && mean >= 29 && mean <= 43) { discX = x; discY = y; discR = mean; return true; }
                x += 2 * sx / n * u; y += 2 * sy / n * u;       // move to the middle of what was found
            }
            return false;
        }
        /// <summary>Is there a light sign in the disc, and nothing else? Then which.</summary>
        Check Sign()
        {
            double r = discR * u; int side = (int)Math.Ceiling(.62 * r), x0 = (int)(discX + .5) - side, y0 = (int)(discY + .5) - side, n = 2 * side + 1;
            int all = 0, dark = 0, light = 0, coloured = 0;
            if (ink.Length < n * n) ink = new float[n * n];
            Array.Clear(ink, 0, n * n);
            for (int y = (int)(discY - r); y <= discY + r; y++)
                for (int x = (int)(discX - r); x <= discX + r; x++)
                {
                    double d = Math.Sqrt((x - discX) * (x - discX) + (y - discY) * (y - discY)) / r;
                    if (d > .84) continue;
                    int c = Px(x, y), max = Max(c);
                    if (d > .6) { all++; if (max < 75) dark++; continue; }
                    int lx = x - x0, ly = y - y0;
                    if (lx >= 0 && ly >= 0 && lx < n && ly < n) ink[ly * n + lx] = (float)Part((max - 60) / 150.0);
                    if (max >= 170) { light++; if (Min(c) < .62 * max) coloured++; }       // after the press, or a miss, the letter turns red
                }
            double part = light / (Math.PI * .36 * r * r);
            if (dark < .97 * all || part < .04 || part > .5 || coloured > .25 * light) return null;
            Check c1 = new Check { Key = Dots(n, r) ? '.' : letters.Read(ink, n, 0, 0, n, n) };
            Closing(c1);
            return c1;
        }

        /// <summary>Three equal points in a row, "...": the check "Don't move". Nothing may be pressed.</summary>
        bool Dots(int n, double r)
        {
            int runs = 0, from = -1, y0 = n, y1 = -1; double first = 0, last = 0, middle = 0, wide0 = 99, wide1 = 0;
            for (int x = 0; x <= n; x++)
            {
                bool any = false;
                if (x < n) for (int y = 0; y < n; y++) if (ink[y * n + x] >= .5f) { any = true; y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
                if (any && from < 0) from = x;
                if (any || from < 0) continue;
                double wide = x - from, at = (x + from) / 2.0; from = -1; runs++;
                if (runs == 1) first = at; else if (runs == 2) middle = at; else last = at;
                wide0 = Math.Min(wide0, wide); wide1 = Math.Max(wide1, wide);
            }
            double high = y1 - y0 + 1;
            return runs == 3 && high <= .3 * r && wide1 <= .3 * r && wide1 <= wide0 + Math.Max(1, .06 * r) && Math.Abs(high - wide1) <= Math.Max(1.5, .08 * r) && Math.Abs(first + last - 2 * middle) <= .12 * r;
        }
        /// <summary>How far the check has come, and whether it is one of many presses.</summary>
        void Closing(Check c)
        {
            double arc; c.Mash = Track(out arc);
            if (c.Mash) { c.Far = arc; return; }
            double d = Petals();
            if (d > 0) c.Far = Part((PetalStart - d) / (PetalStart - PetalHome));
            else c.Far = Shrinking();
        }
        /// <summary>The check with many presses has a dark ring at 79 to 87 from its middle, and a light line that fills it from the top to the right.</summary>
        bool Track(out double arc)
        {
            int dark = 0, lit = 0, n = 0; arc = 0; bool on = true; int gap = 0;
            for (int i = 0; i < Turn; i++)
            {
                double cos = Sin[i], sin = -Cos[i];             // from the top, to the right
                int inside = Sum(Px(discX + 74.5 * u * cos, discY + 74.5 * u * sin)), outside = Sum(Px(discX + 92 * u * cos, discY + 92 * u * sin)), low = 765, high = 0, top = 0;
                for (double r = 80; r <= 87; r += .7)
                {
                    int q = Px(discX + r * u * cos, discY + r * u * sin); low = Math.Min(low, Sum(q));
                    if (Sum(q) > high) { high = Sum(q); top = q; }
                }
                // On something black the ring cannot be seen: only the places that would show it are asked.
                bool line = R(top) >= 150 && B(top) >= 90 && high - low >= 110 && high > outside + 40;
                if (line) lit++; else if (Math.Min(inside, outside) >= 105) { n++; if (low <= .74 * Math.Min(inside, outside)) dark++; }
                if (on) { if (line) { arc = i + 1; gap = 0; } else if (++gap > 1) on = false; }
            }
            int filled = (int)arc; arc /= Turn;
            if (lit > filled + 3) return false;                 // the light line is one piece
            return n >= .25 * Turn ? dark >= .82 * n : filled >= 4;
        }
        // Five petals come from far (165 from the middle) and turn by .67 degrees for each step nearer. They are home at 45.
        const double PetalStart = 165, PetalHome = 45;
        double Petals()
        {
            double best = 0, at = 0;
            for (double d = PetalHome; d <= 168; d += 4) Petal(d, 0, 45, ref best, ref at);
            double near = at;
            if (best > 6)
                for (double d = near - 3; d <= near + 3; d += 1.5)
                    for (int t = -1; t <= 1; t++) Petal(d, 5 * t, 20, ref best, ref at);
            petal = best;
            return best >= 14 ? at : 0;
        }
        void Petal(double d, double more, int step, ref double best, ref double at)
        {
            double turn = -18 + .67 * (d - PetalHome) + more, size = 28.5 + .075 * (d - PetalHome), sum = 0, least = 99; int seen = 0;
            for (int k = 0; k < 5; k++)
            {
                double a = (turn + 72 * k) * Math.PI / 180, x = discX + d * u * Math.Cos(a), y = discY + d * u * Math.Sin(a), s = 0; int n = 0, all = 0;
                for (int i = 0; i < Turn; i += step / 5)
                {
                    // The dark edge against the pink inside. What lies behind the disc or outside the picture is not counted.
                    double ox = x + size * u * Cos[i], oy = y + size * u * Sin[i], ex = ox - discX, ey = oy - discY; all++;
                    if (oy >= h - 1 || ox < 0 || ox >= w || ex * ex + ey * ey < 44 * 44 * u * u) continue;
                    int o = Px(ox, oy), c = Px(x + (size - 5) * u * Cos[i], y + (size - 5) * u * Sin[i]);
                    // Further inside it is pink too: the thin circles at home, which flash once, are empty.
                    int e = Px(x + (size - 12) * u * Cos[i], y + (size - 12) * u * Sin[i]);
                    if (R(c) > G(c) + 8 && R(e) > G(e) + 8 && Math.Abs(G(c) - G(e)) < 42) s += Math.Max(-20, Math.Min(60, G(c) - G(o)));
                    n++;
                }
                if (3 * n < all) continue;
                s /= n; sum += s; seen++; least = Math.Min(least, s);
            }
            if (seen < 3) return;
            double mean = seen > 3 ? (sum - least) / (seen - 1) : sum / seen;      // one of them may lie on something of the same colour
            if (mean > best) { best = mean; at = d; }
        }
        double petal;
        /// <summary>Other bosses may have a plain ring that closes in: the largest light or dark circle round the disc. 0 when there is none.</summary>
        double Shrinking()
        {
            for (double r = 160; r >= discR + 6; r -= 1)
            {
                int light = 0, dark = 0, n = 0;
                for (int i = 0; i < Turn; i += 2)
                {
                    double y = discY + r * u * Sin[i];
                    if (y + 5 * u >= h) continue;
                    n++;
                    int c = Sum(Px(discX + r * u * Cos[i], y)), a = Sum(Px(discX + (r - 5) * u * Cos[i], discY + (r - 5) * u * Sin[i])), b = Sum(Px(discX + (r + 5) * u * Cos[i], discY + (r + 5) * u * Sin[i]));
                    if (c > Math.Max(a, b) + 50) light++; else if (c < Math.Min(a, b) - 50) dark++;
                }
                if (n > 20 && Math.Max(light, dark) >= .8 * n) return Part((160 - r) / (160 - discR));
            }
            return 0;
        }

        // ---------------------------------------------------------------- the ring of the lock
        // A thin pale gold ring of radius 17.5. Its line gets thinner and thinner, then comes a gap. The whole ring turns slowly.
        const double LockR = 17.6;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static bool Pale(int c) { int r = R(c), g = G(c), b = B(c); return r >= 110 && r - g >= -4 && r - g <= 54 && g - b >= 4 && r - b >= 12 && r - b <= 115; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static int Yellow(int c) { return (R(c) + G(c) >> 1) - B(c); }
        /// <summary>A line of the ring: lighter than both sides, or (on white) more yellow than both.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)] 
        static bool Line(int c, int a, int b)
        {
            if (!Pale(c)) return false;
            int s = Sum(c), m = Math.Max(Sum(a), Sum(b));
            if (s >= m + 50) return true;
            return s >= m - 150 && Yellow(c) >= Math.Max(Yellow(a), Yellow(b)) + 12;
        }
        const int RingN = 36;
        readonly int[] ringAt = new int[RingN * 5]; int ringW, ringH;        // for each direction: inside, three points of the line, outside
        double ring; Point? lastRing; int ringOld, ringX, ringY, ringNone, ringTurn;
        const double Sure = .84, Near = .66;                    // a ring near the last place may be covered a little more
        void RingTable()
        {
            if (ringW == w && ringH == h) return;
            ringW = w; ringH = h; double[] r = { LockR - 4.5, LockR - 1, LockR, LockR + 1, LockR + 4.5 };
            for (int i = 0; i < RingN; i++)
                for (int k = 0; k < 5; k++) ringAt[5 * i + k] = (int)Math.Round(r[k] * u * Sin[2 * i]) * w + (int)Math.Round(r[k] * u * Cos[2 * i]);
        }
        Point? Ring()
        {
            RingTable();
            int edge = (int)(28 * u), x0 = Math.Max(edge, (int)(mid - .84 * h)), x1 = Math.Min(w - edge, (int)(mid + .84 * h)), y0 = (int)(.11 * h), y1 = (int)(.80 * h);
            Point? found = null;
            if (lastRing != null)
            {
                // Mostly it is near its last place.
                int reach = (int)(75 * u); Point l = lastRing.Value;
                found = RingIn(Math.Max(x0, l.X - reach), Math.Max(y0, l.Y - reach), Math.Min(x1, l.X + reach), Math.Min(y1, l.Y + reach), Near);
            }
            // The whole middle of the picture. When nothing was there for a while, every other look takes the rows between.
            if (found == null) { ringTurn++; found = RingIn(x0, y0, x1, y1, Sure, ringNone > 3); }
            ringNone = found == null ? ringNone + 1 : 0;
            if (found != null) lastRing = found;
            if (found != null && ring >= Sure) ringOld = 0; else if (++ringOld > 12) lastRing = null;
            return found;
        }
        /// <summary>The best ring with its middle in this part of the picture.</summary>
        Point? RingIn(int x0, int y0, int x1, int y1, double asked, bool sparse = false)
        {
            int side = Math.Max(2, (int)(4 * u + .5)), r = (int)(LockR * u + .5), step = Math.Max(1, (int)(4 * u)), next = u > .85 ? 2 : 1, aside = (int)(LockR * u * .134 + .5), half = (int)(LockR * u * .5 + .5) * w;
            double best = 0; int bx = 0, by = 0, reach = step / 2 + 1; int[] q = px;
            for (int y = sparse && ringTurn % 2 == 1 ? y0 + step : y0; y < y1; y += sparse ? 2 * step : step)
                for (int i = y * w + x0 - r, end = y * w + x1 + r; i < end; i += next)
                {
                    // The left or right end of the ring: a line that goes up and down, and bends to its middle above and below.
                    int c = q[i], red = c >> 16 & 255, green = c >> 8 & 255;
                    if (red < 110 || red - green > 54 || red - green < -4 || green - (c & 255) < 4) continue;
                    if (!Line(c, q[i - side], q[i + side])) continue;
                    for (int way = 1; way >= -1; way -= 2)
                    {
                        int k = i + way * aside - half, m = 0;
                        if (Line(q[k], q[k - side], q[k + side]) || Line(q[k + way], q[k + way - side], q[k + way + side])) m++;
                        k = i + way * aside + half;
                        if (Line(q[k], q[k - side], q[k + side]) || Line(q[k + way], q[k + way - side], q[k + way + side])) m++;
                        if (m == 0) continue;
                        // Its top and its end below, a quarter further.
                        int middle = i + way * r; bool more = false;
                        k = middle - r * w;
                        for (int d = -reach * w; d <= reach * w && !more; d += w) more = Line(q[k + d], q[k + d - side * w], q[k + d + side * w]);
                        k = middle + r * w;
                        for (int d = -reach * w; d <= reach * w && !more; d += w) more = Line(q[k + d], q[k + d - side * w], q[k + d + side * w]);
                        if (!more || Round(middle, .45) == 0) continue;
                        double fx = middle - y * w - circleX, fy = y - circleY;
                        if (fx * fx + fy * fy < circle * circle) continue;
                        for (int d = -reach; d <= reach; d++)
                            for (int e = -2; e <= 2; e++)
                            {
                                double s = Round(middle + d * w + e, Math.Max(.6, best));
                                if (s > best) { best = s; bx = middle - y * w + e; by = y + d; }
                            }
                    }
                }
            ring = best;
            ringX = bx; ringY = by;
            return best >= asked ? new Point(bx, by) : (Point?)null;
        }
        /// <summary>The share of a circle round this pixel that is a line of the ring, or 0 when it is less than asked for. Its gap turns round slowly: one gap is not counted.</summary>
        readonly bool[] miss = new bool[RingN];
        double Round(int at, double least)
        {
            const int Gap = 5;
            int[] q = px, o = ringAt; int bad = 0, most = (int)((1 - least) * (RingN - Gap)) + Gap;
            // In steps of 70 degrees, so that a wrong place is left early.
            for (int m = 0, i = 0; m < RingN; m++, i = (i + 7) % RingN)
            {
                int k = 5 * i, a = q[at + o[k]], b = q[at + o[k + 4]];
                miss[i] = !(Line(q[at + o[k + 2]], a, b) || Line(q[at + o[k + 1]], a, b) || Line(q[at + o[k + 3]], a, b));
                if (miss[i] && ++bad > most) return 0;
            }
            int gap = 0, now = 0;
            for (int i = 0; i < RingN + Gap; i++) { if (miss[i % RingN]) now++; if (i >= Gap && miss[i - Gap]) now--; gap = Math.Max(gap, now); }
            double s = 1 - (double)(bad - gap) / (RingN - Gap);
            if (s < least) return 0;
            // The black circle of a prompt has such an edge too, with cream to its right.
            int cx = at % w, cy = at / w;
            for (int far = 16; far <= 26; far += 5)
            {
                int cream = 0, black = 0;
                for (int i = -5; i <= 5; i++) if (Cream(Px(cx + far * u * Cos[(2 * i + Turn) % Turn], cy + far * u * Sin[(2 * i + Turn) % Turn]))) cream++;
                for (int i = 0; i < Turn; i += 6) if (Max(Px(cx + 8.5 * u * Cos[i], cy + 8.5 * u * Sin[i])) < 80) black++;
                if (cream >= 7 && black >= 11) return 0;
            }
            return s;
        }

        // ---------------------------------------------------------------- the prompt of the ticket
        // A cream box with a gold edge, 170 x 35 when the camera is far away, and larger when it is near: v is one of these 35 parts of its height.
        // Its black circle is 17 from the left, the line that fills is 31 below the top.
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static bool Cream(int c) { int r = R(c), g = G(c), b = B(c); return r >= 226 && g >= 210 && b >= 180 && r - b >= 4 && r - b <= 64 && r - g <= 32; }
        readonly float[] sign = new float[96 * 12], now = new float[96 * 12];
        bool signed; int ticketWait, ticketTry; readonly int[] votes = new int[128]; double circle, circleX, circleY;       // where a prompt was in this picture, so that its circle is not taken for the ring of the lock
        void Prompt(Seen s)
        {
            int step = Math.Max(1, (int)(2.6 * u)), least = (int)(120 * u), most = (int)(420 * u) + 1, skip = Math.Max(4, (int)(30 * u)), gap = Math.Max(1, (int)(3 * u));
            if (ticketWait > 0) ticketWait--;
            for (int y = (int)(.06 * h); y < (int)(.95 * h); y += step)
                for (int x = skip; x < w; x += skip)
                {
                    int at = y * w;
                    if (!Cream(px[at + x])) continue;
                    int l = x, r = x;
                    for (int n = l - 1; n >= 0 && n >= l - gap && r - l <= most; n--) if (Cream(px[at + n])) l = n;
                    for (int n = r + 1; n < w && n <= r + gap && r - l <= most; n++) if (Cream(px[at + n])) r = n;
                    x = r;
                    if (r - l + 1 < least || r - l + 1 > most) continue;
                    // From this row up and down at its right end, where nothing is written.
                    double v = (r - l + 1) / 163.0; int c = (int)(r - 3 * v), up = y, low = y;
                    while (up > 0 && y - up < 34 * v && Cream(px[(up - 1) * w + c])) up--;
                    // The thin line at its lower edge is no cream. When something lies on its top, this row may be the one below that line.
                    for (int n = low + 1; n < h && n - low <= 3 * v && low - up < 45 * v; n++) if (Cream(px[n * w + c])) low = n;
                    if (low - up < 6 * v) for (int n = up - 1; n >= 0 && up - n <= 3 * v && low - up < 45 * v; n--) if (Cream(px[n * w + c])) up = n;
                    // Its corners are round: its full width is in its middle.
                    int middle = (up + low) / 2 * w, wide = r + (int)(6 * v); while (r < w - 1 && r < wide && Cream(px[middle + r + 1])) r++;
                    wide = l - (int)(6 * v); while (l > 0 && l > wide && Cream(px[middle + l - 1])) l--;
                    v = (r - l + 1) / 166.0;
                    double high = (low - up + 1) / 33.0;
                    if (high > .85 * v && high < 1.15 * v && Box(l - 2 * v, r + 2 * v, up - v, Math.Max(high, v * .99), s)) return;
                }
        }
        bool Box(double l, double r, double t, double v, Seen s)
        {
            if (t + 36 * v >= h) return false;
            // Its circle: dark in the middle, cream around it.
            double cx = l + 17 * v, cy = t + 17.5 * v; int dark = 0, cream = 0;
            // Its real middle and size, out of its dark points: in a sharp picture one point more or less counts.
            double mx = 0, my = 0; int many = 0;
            for (int y = (int)(cy - 16 * v); y <= cy + 16 * v; y++) for (int x = (int)(cx - 15 * v); x <= cx + 17 * v; x++) if (Max(Px(x, y)) < 90) { mx += x; my += y; many++; }
            double wide = Math.Sqrt(many / Math.PI) / v; if (wide < 10 || wide > 16) return false;
            cx = mx / many; cy = my / many; double outside = Math.Min(16.2, wide + 1.7);
            for (int i = 0; i < Turn; i += 6)
            {
                if (Max(Px(cx + 8.5 * v * Cos[i], cy + 8.5 * v * Sin[i])) < 85) dark++;
                if (Min(Px(cx + outside * v * Cos[i], cy + outside * v * Sin[i])) > 150) cream++;
            }
            if (dark < 11 || cream < 5) return false;
            circle = 24 * v; circleX = cx; circleY = cy;
            // Between the circle and the words, and above the words, it is empty.
            int empty = 0, all = 0;
            for (double y = 5; y <= 28; y += 2) { all++; if (Math.Max(Min(Px(l + 32.7 * v, t + y * v)), Math.Max(Min(Px(l + 33.6 * v, t + y * v)), Min(Px(l + 34.5 * v, t + y * v)))) >= 165) empty++; }
            for (double x = l + 12 * v; x <= r - 8 * v; x += 8 * v) { all++; if (Min(Px(x, t + 3 * v)) >= 165) empty++; }
            if (empty < .85 * all) return false;
            if (!Words(l + 34 * v, t + 5 * v, r - 5 * v, t + 28.5 * v, 26 / (8 * v))) return false;
            s.Ticket = new Point((int)(cx + .5), (int)(cy + .5));
            int side = (int)(7.5 * v + .5), size = 2 * side + 1, ax = (int)(cx + .5) - side, ay = (int)(cy + .5) - side;
            if (ink.Length < size * size) ink = new float[size * size];
            int top = 43;
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) top = Math.Max(top, Max(Px(ax + x, ay + y)));
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) ink[y * size + x] = (float)Part((Max(Px(ax + x, ay + y)) - 42) / (top - 42.0));
            s.TicketKey = top < 120 ? '?' : letters.Read(ink, size, 0, 0, size, size, .12, .68, .025);
            // The same prompt has the same letter. While the camera moves one look can misread it: most votes count.
            if (s.TicketKey != '?') votes[s.TicketKey]++;
            int first = 0, cast = 0; char key = '?'; for (int i = 0; i < votes.Length; i++) { cast += votes[i]; if (votes[i] > first) { first = votes[i]; key = (char)i; } }
            s.TicketKey = first >= 2 && first >= .6 * cast ? key : '?';
            // The line below turns gold from the left.
            int from = (int)(l + 8 * v + .5), to = (int)(r - 9 * v), sum = 0, best = 0, end = from - 1, count = 0, gold = 0;
            for (int x = from; x <= to; x++)
            {
                // Some points can be spoiled: it ends where most points before are gold and most after it are not.
                if (Golden(x, t, v)) { count++; sum++; } else sum--;
                if (sum > best) { best = sum; end = x; gold = count; }
            }
            // The gold edge of the circle touches the line near its start.
            if (gold < .7 * (end + 1 - from)) end = from - 1;
            s.TicketFull = Part((end + 1.0 - from) / (to + 1 - from));
            return true;
        }
        /// <summary>Is the line gold here? Below it is cream: it is not the edge of the box.</summary>
        bool Golden(int x, double t, double v)
        {
            for (double y = 29.6; y <= 32.1; y += .7 / v)
            {
                int c = Px(x, t + y * v); if (R(c) - B(c) < 42 || R(c) < 130 || R(c) > 215) continue;
                if (Min(Px(x, t + y * v + 1)) >= 170 || Min(Px(x, t + y * v + Math.Max(1, 1.5 * v))) >= 170 || Min(Px(x, t + y * v + Math.Max(2, 2 * v))) >= 170) return true;
            }
            return false;
        }
        /// <summary>Do the words say that a ticket is burned? They are read once. After that it is enough that they look the same.</summary>
        bool Words(double x0, double y0, double x1, double y1, double times)
        {
            const int GridW = 96, GridH = 12; double sum = 0, sq = 0;
            for (int gy = 0; gy < GridH; gy++)
                for (int gx = 0; gx < GridW; gx++)
                {
                    double a = x0 + (gx + .25) * (x1 - x0) / GridW, b = y0 + (gy + .25) * (y1 - y0) / GridH, dx = .5 * (x1 - x0) / GridW, dy = .5 * (y1 - y0) / GridH;
                    float v = Sum(Px(a, b)) + Sum(Px(a + dx, b)) + Sum(Px(a, b + dy)) + Sum(Px(a + dx, b + dy));
                    now[gy * GridW + gx] = v; sum += v;
                }
            for (int i = 0; i < now.Length; i++) { now[i] -= (float)(sum / now.Length); sq += now[i] * now[i]; }
            if (sq < 1) return false;
            float norm = (float)(1 / Math.Sqrt(sq)); double like = 0;
            for (int i = 0; i < now.Length; i++) { now[i] *= norm; like += now[i] * sign[i]; }
            if (signed && like >= .62) { Array.Copy(now, sign, now.Length); return true; }       // it may turn and grow a little from look to look
            if (ticketWait > 0) return false;
            ticketWait = ticketTry < 4 ? 2 : ticketTry < 12 ? 6 : 20;                 // reading takes long: not in every picture
            // Small letters are read in one size and not in another: both lines in two sizes, then only the second one in two.
            int way = ticketTry++ % 4; Mask m = Large(x0, way < 2 ? y0 : y0 + .47 * (y1 - y0), x1, y1, times * (way == 1 ? 1 : way == 3 ? 1.54 : .77));
            for (int i = 0; i < m.W * m.H; i++) m.On[i] = (byte)(255 * Part((m.On[i] - 110) / 110.0));     // black on white
            string text = Say.Plain(string.Join(" ", Lines(m).Select(l => l.Text))).ToLowerInvariant();
            read = text;
            if (!Regex.IsMatch(text, "t[il1]c?k[ec]t|s[a-z]{2,5}on\\W+t[a-z ]{0,4}[kl][ec]t\\W*$|\\bb[uo]rn\\W.*\\bs[um]{2,4}on\\b")) return false;
            Array.Copy(now, sign, now.Length); ticketWait = ticketTry = 0; signed = true;
            return true;
        }
        string read = "";
        /// <summary>A reader that fails or takes too long has read nothing.</summary>
        List<Line> Lines(Mask m) { try { return reader.Lines(m); } catch (Exception) { return new List<Line>(); } }

        /// <summary>A part of the picture in grey and larger, for the text reader.</summary>
        readonly Mask large = new Mask();
        Mask Large(double x0, double y0, double x1, double y1, double times, bool least = false)
        {
            times = Math.Max(1, Math.Min(8, times));
            const int Edge = 12;
            int tw = (int)((x1 - x0) * times), th = (int)((y1 - y0) * times); large.Size(tw + 2 * Edge, th + 2 * Edge);
            int back = least ? 0 : Grey(x0, y0);
            for (int i = 0; i < large.W * large.H; i++) large.On[i] = (byte)back;
            for (int y = 0; y < th; y++)
                for (int x = 0; x < tw; x++) large.On[(y + Edge) * large.W + x + Edge] = (byte)Grey(x0 + (x + .5) / times - .5, y0 + (y + .5) / times - .5, least);
            return large;
        }
        /// <summary>least: the weakest of the three colours, which is high only in white and cream.</summary>
        int Grey(double x, double y, bool least = false)
        {
            x = Math.Max(0, Math.Min(w - 1.001, x)); y = Math.Max(0, Math.Min(h - 1.001, y));
            int ix = (int)x, iy = (int)y, at = iy * w + ix, right = ix < w - 1 ? 1 : 0, below = iy < h - 1 ? w : 0; double fx = x - ix, fy = y - iy;
            int a = px[at], b = px[at + right], c = px[at + below], d = px[at + below + right];
            if (least) return (int)((Min(a) * (1 - fx) + Min(b) * fx) * (1 - fy) + (Min(c) * (1 - fx) + Min(d) * fx) * fy);
            return (int)(((Sum(a) * (1 - fx) + Sum(b) * fx) * (1 - fy) + (Sum(c) * (1 - fx) + Sum(d) * fx) * fy) / 3);
        }

        // ---------------------------------------------------------------- the word Skip
        // It is 74 from the right and 898 from the top, light with a dark edge. Read once, then only its light and dark points are compared.
        int skipWait, skipTry; readonly List<Point> light = new List<Point>(), edge = new List<Point>(); int skipW, skipH; Point skipAt;
        Point? SkipWord()
        {
            if (light.Count > 0 && skipW == w && skipH == h)
            {
                double a = 0, b = 0; int hit = 0;
                foreach (Point q in edge) b += Sum(px[q.Y * w + q.X]);
                b /= edge.Count;
                foreach (Point q in light) { int v = Sum(px[q.Y * w + q.X]); a += v; if (v > b + 90) hit++; }
                if (hit >= .85 * light.Count && a / light.Count >= b + 150) return skipAt;
            }
            if (skipWait > 0) { skipWait--; return null; }
            int x0 = (int)(w - 128 * u), x1 = (int)(w - 24 * u), y0 = (int)(872 * u), y1 = (int)(924 * u), bright = 0;
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) if (Min(px[y * w + x]) >= 150) bright++;
            if (bright < 40 * u * u || bright > .5 * (x1 - x0) * (y1 - y0)) return null;
            skipWait = skipTry < 4 ? 2 : 8;
            double times = Math.Max(1, Math.Min(8, (skipTry++ % 2 == 0 ? 3 : 4.2) / u)); Mask m = Large(x0, y0, x1, y1, times, true);
            for (int i = 0; i < m.W * m.H; i++) m.On[i] = (byte)(255 - 255 * Part((m.On[i] - 110) / 70.0));        // the light word black, all else white
            foreach (Line l in Lines(m))
            {
                read = l.Text;
                if (!Regex.IsMatch(Say.Plain(l.Text), "^\\W*[S5]k[il1]p\\W*$", RegexOptions.IgnoreCase)) continue;
                int l0 = (int)(x0 + (l.X - 12) / times), t0 = (int)(y0 + (l.Y - 12) / times), l1 = (int)(x0 + (l.X + l.W - 12) / times), t1 = (int)(y0 + (l.Y + l.H - 12) / times);
                Learn(l0, t0, l1, t1);
                skipAt = new Point((l0 + l1) / 2, (t0 + t1) / 2); skipW = w; skipH = h;
                return skipAt;
            }
            return null;
        }
        void Learn(int x0, int y0, int x1, int y1)
        {
            light.Clear(); edge.Clear();
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int c = Sum(Px(x, y)), most = 0;
                    if (x < 2 || y < 2 || x >= w - 2 || y >= h - 2) continue;
                    if (c >= 510) { light.Add(new Point(x, y)); continue; }
                    for (int k = 0; k < 9; k++) most = Math.Max(most, Sum(px[(y + k / 3 - 1) * w + x + k % 3 - 1]));
                    if (most >= 480 && c <= 330) edge.Add(new Point(x, y));
                }
            if (light.Count < 12 || edge.Count < 12) { light.Clear(); edge.Clear(); }
        }

        // ---------------------------------------------------------------- the name of the boss
        public void Name(Pic game, out string name, out string grade)
        {
            name = grade = ""; Take(game);
            if (w < 200 || h < 200 || !Frame()) return;
            // Gold letters with a dark edge, on any sky: what is light and has a dark line all round it is a letter.
            double times = Math.Max(1, Math.Min(6, 3 / u)); Large(mid - 330 * u, 4 * u, mid + 330 * u, 37 * u, times);
            int lw = large.W, lh = large.H, n = lw * lh; byte[] on, grey = large.On;
            if (kind.Length < n) kind = new byte[n]; on = kind;
            if (queue.Length < n) queue = new int[n];
            int head = 0, tail = 0;
            for (int i = 0; i < n; i++)
            {
                int x = i % lw, y = i / lw; bool rim = x == 0 || y == 0 || x == lw - 1 || y == lh - 1;
                if (grey[i] < 72) on[i] = 2; else if (rim) { on[i] = 1; queue[tail++] = i; } else on[i] = 0;        // 2 dark, 1 outside, 0 not known yet
            }
            while (head < tail)
            {
                int i = queue[head++], x = i % lw, y = i / lw;
                if (x > 0 && on[i - 1] == 0) { on[i - 1] = 1; queue[tail++] = i - 1; }
                if (x < lw - 1 && on[i + 1] == 0) { on[i + 1] = 1; queue[tail++] = i + 1; }
                if (y > 0 && on[i - lw] == 0) { on[i - lw] = 1; queue[tail++] = i - lw; }
                if (y < lh - 1 && on[i + lw] == 0) { on[i + lw] = 1; queue[tail++] = i + lw; }
            }
            for (int i = 0; i < n; i++)
            {
                int x = i % lw, y = i / lw; bool letter = on[i] == 0;
                if (letter) { int c = Px(mid - 330 * u + (x - 12 + .5) / times - .5, 4 * u + (y - 12 + .5) / times - .5); if (R(c) - B(c) < 10) on[i] = 1; }     // the sky in the middle of an o
            }
            for (int i = 0; i < n; i++) grey[i] = on[i] == 1 ? (byte)255 : (byte)(255 - 255 * Part((grey[i] - 42) / 48.0));
            // The point between name and grade: a small spot with nothing on both sides.
            int split = -1, run = -1, empty = 0, size = (int)(16 * u * times), before = 0, from = -1;
            for (int x = 0; x < lw; x++)
            {
                bool any = false; for (int y = 0; y < lh && !any; y++) any = grey[y * lw + x] < 90;
                if (any) { if (run < 0) { run = x; before = empty; } empty = 0; if (from < 0) from = x; continue; }
                if (run >= 0) { if (x - run <= .45 * size && before >= .5 * size && run > from) split = run; run = -1; }
                empty++;
            }
            name = Part(0, split < 0 ? lw : split); grade = split < 0 ? "" : Part(split + (int)(.45 * size), lw);
        }
        readonly Mask part = new Mask();
        string Part(int x0, int x1)
        {
            if (x1 - x0 < 20) return "";
            part.Size(x1 - x0, large.H);
            for (int y = 0; y < large.H; y++) Buffer.BlockCopy(large.On, y * large.W + x0, part.On, y * part.W, part.W);
            string s = Regex.Replace(Say.Plain(string.Join(" ", Lines(part).OrderBy(l => l.X).Select(l => l.Text))), "\\s+", " ");
            s = s.Trim(' ', '-', '.', ',', '\'', '\u00B7', '\u2022');
            foreach (string k in Known) if (s.Length > 4 && Slips(k, s) <= k.Length / 5) return k;     // one or two wrong letters
            return s;
        }
        /// <summary>Names and grades that were seen in the game. Others stay as they are read.</summary>
        static readonly string[] Known = { "Han Bi-Ryeong, the Dawn Sky", "Dan Mu-Gyeol, the Ninth Bell", "Nightmare", "Heaven-Defying", "Extreme" };
        /// <summary>How many letters are wrong, missing or too many.</summary>
        static int Slips(string a, string b)
        {
            int[] row = Enumerable.Range(0, b.Length + 1).ToArray();
            for (int i = 1; i <= a.Length; i++)
            {
                int corner = row[0]; row[0] = i;
                for (int j = 1; j <= b.Length; j++) { int up = row[j]; row[j] = Math.Min(Math.Min(up, row[j - 1]) + 1, corner + (a[i - 1] == b[j - 1] ? 0 : 1)); corner = up; }
            }
            return row[b.Length];
        }

        // ---------------------------------------------------------------- the arena from above
        byte[] kind = new byte[0]; int[] queue = new int[0];
        /// <summary>Pink. In red light, as while the Heart Demon is in the world, some petals have no more blue than green, but then they are bright.</summary>
        static bool Petal(int c) { int r = R(c), g = G(c), b = B(c); return (r >= 150 && b - g >= 7 || r >= 165 && b - g >= -5) && r - g >= 30 && b >= 70 && b <= r + 6; }
        /// <summary>The bars, the chat and the buttons lie on the picture.</summary>
        bool Free(double x, double y)
        {
            double fx = Math.Abs(x - mid) / u, fy = y / u;
            return !(fy > 795 && fy < 930 && fx < 325 || fy > 930 && (fx < 440 || x < 500 * u) || x < 545 * u && fy < 365 || fy < 215 && fx < 360);
        }
        public Map Above(Pic game)
        {
            Take(game);
            if (w < 200 || h < 200 || !Gauge() && !Panel()) return null;      // a scene has flowers too
            // The large flower: the largest pink part of the picture that has its shape, looked at in steps of four.
            int k = Math.Max(1, (int)(4 * u + .5)), sw = w / k, sh = h / k, n = sw * sh;
            if (kind.Length < n) kind = new byte[n];
            if (queue.Length < n) queue = new int[n];
            for (int y = 0; y < sh; y++) for (int x = 0; x < sw; x++) kind[y * sw + x] = Petal(px[(y * k + k / 2) * w + x * k + k / 2]) ? (byte)1 : (byte)0;
            int most = 0; double lr = 0, lg = 0, lb = 0, cx = 0, cy = 0, r = 0, full = 0, wide = 0, round = 0;
            for (int i = 0; i < n; i++)
            {
                if (kind[i] != 1) continue;
                int head = 0, tail = 0, x0 = sw, x1 = 0, y0 = sh, y1 = 0; double sx = 0, sy = 0, a = 0, b = 0, c = 0, red = 0, green = 0, blue = 0;
                kind[i] = 2; queue[tail++] = i;
                while (head < tail)
                {
                    int q = queue[head++], x = q % sw, y = q / sw; sx += x; sy += y; a += (double)x * x; b += (double)y * y; c += (double)x * y;
                    int p1 = px[(y * k + k / 2) * w + x * k + k / 2]; red += R(p1); green += G(p1); blue += B(p1);
                    if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                        if (nx < 0 || ny < 0 || nx >= sw || ny >= sh || kind[ny * sw + nx] != 1) continue;
                        kind[ny * sw + nx] = 2; queue[tail++] = ny * sw + nx;
                    }
                }
                if (tail <= most) continue;
                // Seen from straight above it is round. Its petals reach 1.4 times as far as they lie from the middle on average.
                double mx = sx / tail, my = sy / tail, xx = a / tail - mx * mx, yy = b / tail - my * my, xy = c / tail - mx * my, root = Math.Sqrt((xx - yy) * (xx - yy) / 4 + xy * xy);
                double r1 = 1.42 * Math.Sqrt((xx + yy) * k * k), full1 = tail * k * k / (Math.PI * r1 * r1), wide1 = (x1 - x0 + 1.0) / (y1 - y0 + 1), round1 = Math.Sqrt(((xx + yy) / 2 - root) / Math.Max(1e-9, (xx + yy) / 2 + root));
                if (r1 < 60 * u || r1 > 330 * u || wide1 < .84 || wide1 > 1.19 || round1 < .9 || full1 < .5 || full1 > .95 || x0 <= 1 || y0 <= 1 || x1 >= sw - 2 || y1 >= sh - 2) continue;
                most = tail; lr = red / tail; lg = green / tail; lb = blue / tail; cx = mx; cy = my; r = r1; full = full1; wide = wide1; round = round1;
            }
            if (most == 0) return null;
            PointF middle = Heart((cx + .5) * k, (cy + .5) * k, r);
            // Red-brown stones lie round it. A large petal that flies past has none.
            int stone = 0; for (int i = 0; i < 2 * Turn; i++) { int c = Px(middle.X + (1.5 + .9 * (i / Turn)) * r * Cos[i % Turn], middle.Y + (1.5 + .9 * (i / Turn)) * r * Sin[i % Turn]); if (R(c) >= G(c) + 12 && R(c) >= B(c) + 8 && G(c) <= B(c) + 60) stone++; }
            if (stone < .6 * 2 * Turn) return null;
            // The gate stands at the edge of the arena, 3.5 flowers away. From above it is only a thin red-orange line, but round it lie the
            // only olive-green rocks. The light of the day colours everything: the petals tell what white looks like in it.
            lg *= 1.3; lb *= 1.12;
            int step = Math.Max(1, (int)(r / 50)), gx0 = Math.Max(0, (int)(middle.X - 4.7 * r)), gx1 = Math.Min(w - 1, (int)(middle.X + 4.7 * r)), gy0 = Math.Max(0, (int)(middle.Y - 4.7 * r)), gy1 = Math.Min(h - 1, (int)(middle.Y + 4.7 * r));
            Array.Clear(rocks, 0, Turn);
            for (int y = gy0; y <= gy1; y += step)
                for (int x = gx0; x <= gx1; x += step)
                {
                    double dx = x - middle.X, dy = y - middle.Y, d = (dx * dx + dy * dy) / (r * r);
                    if (d < 3.55 * 3.55 || d > 4.7 * 4.7 || !Olive(px[y * w + x], lr, lg, lb) || !Free(x, y)) continue;
                    rocks[(int)((Math.Atan2(dy, dx) / (2 * Math.PI) + 1) * Turn) % Turn]++;
                }
            int at = 0, peak = 0, next = 0;
            for (int i = 0; i < Turn; i++) { int s = Rocks(i); if (s > peak) { peak = s; at = i; } }
            for (int i = 0; i < Turn; i++) if (Math.Min((i - at + Turn) % Turn, (at - i + Turn) % Turn) > 8) next = Math.Max(next, Rocks(i));
            double share = peak * step * step / (r * r); read = "rocks " + share.ToString("0.00") + " " + (next * step * step / (r * r)).ToString("0.00") + " at " + at * 5 + " stone " + stone;
            if ((share < .55 || peak < 1.6 * next) && (share < .33 || peak < 3.5 * next)) return full >= .68 && full <= .9 && round >= .91 && wide <= 1.14 && wide >= .88 ? new Map { Middle = middle } : null;       // the gate or its rocks are hidden, often behind the bars
            double way = (at + .5) * 2 * Math.PI / Turn, sum = 0; int all = 0;
            for (int i = -4; i <= 4; i++) { int v = rocks[(at + i + Turn) % Turn]; sum += i * v; all += v; }
            way += sum / all * 2 * Math.PI / Turn;
            // The line of the gate itself, when it is there, is better still.
            double off = 0, reach = 0; int line = 0; double cos = Math.Cos(way), sin = Math.Sin(way);
            for (double a = -.7 * r; a <= .7 * r; a += step)
                for (double d = 3.2 * r; d <= 3.95 * r; d += step)
                {
                    double x = middle.X + d * cos - a * sin, y = middle.Y + d * sin + a * cos; int c = Px(x, y);
                    if (R(c) < 120 || G(c) * lr > .56 * R(c) * lg || B(c) * lr > .42 * R(c) * lb || !Free(x, y)) continue;
                    line++; off += a; reach += d;
                }
            double part = line * step * step / (r * r);
            if (part > .012 && part < .5) { off /= line; reach /= line; } else { off = 0; reach = 3.5 * r; }
            return new Map { Middle = middle, Gate = new PointF((float)(middle.X + reach * cos - off * sin), (float)(middle.Y + reach * sin + off * cos)) };
        }
        readonly int[] rocks = new int[Turn];
        /// <summary>How much of the rocks lies within 17 degrees of this direction.</summary>
        int Rocks(int at) { int s = 0; for (int i = -3; i <= 3; i++) s += rocks[(at + i + Turn) % Turn]; return s; }
        static bool Olive(int c, double lr, double lg, double lb) { double r = R(c) / lr, g = G(c) / lg, b = B(c) / lb; return R(c) >= 30 && g >= .8 * r && g >= 1.1 * b; }
        /// <summary>The white middle of the flower. When the player stands on it, or it cannot be told, the middle of the petals is taken.</summary>
        PointF Heart(double x, double y, double r)
        {
            double sx = 0, sy = 0; int n = 0, all = 0;
            for (int py = (int)(y - .38 * r); py <= y + .38 * r; py++)
                for (int px1 = (int)(x - .38 * r); px1 <= x + .38 * r; px1++)
                {
                    int c = Px(px1, py); all++;
                    if (Min(c) >= 125 && R(c) - G(c) <= 62 && R(c) - B(c) >= 0) { sx += px1; sy += py; n++; }
                }
            // It is a circle of .235 of the flower.
            double want = Math.PI * .235 * .235 * r * r;
            if (n < .75 * want || n > 1.35 * want) return new PointF((float)x, (float)y);
            return new PointF((float)(sx / n), (float)(sy / n));
        }
        /// <summary>For the tests: how sure the last letter, ring and petals were, and the last words that were read.</summary>
        public string Told { get { return letters.Best + " " + letters.Like.ToString("0.00") + " " + letters.Lead.ToString("0.00") + " ring " + ring.ToString("0.00") + " petal " + petal.ToString("0") + " " + read; } }
    }
}
