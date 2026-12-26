using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Alchemy
{
    /// <summary>A picture in memory, 0xRRGGBB for each pixel. Its array is used again and only grows, so that looking makes no garbage.</summary>
    public class Pic
    {
        public int[] Px = new int[0];
        public int W, H;
        public void Size(int w, int h) { if (Px.Length < w * h) Px = new int[w * h]; W = w; H = h; }
    }

    /// <summary>One byte for each pixel: 1 or 0, or a grey picture for the text reader.</summary>
    public class Mask
    {
        public byte[] On = new byte[0];
        public int W, H;
        public void Size(int w, int h) { if (On.Length < w * h) On = new byte[w * h]; W = w; H = h; }
    }

    /// <summary>The gold rim of a target circle.</summary>
    public class Rim { public int X, Y; public double In, Out, Share; }

    /// <summary>The fire ball and the jade zone in its bar.</summary>
    public class Bar { public int X, Y; public double R; public int Top, Bottom; }

    /// <summary>Finds the rings and the fire bar in pictures. Sizes are shares of the height of the game (h). One Eye belongs to one thread.</summary>
    public class Eye
    {
        // Ring gold (OpenCV hue, saturation, value). Rim H 15-20 S 57-171 V 143-209. Daylight grass is H 26-41, the wooden table
        // H 5-12, the bronze cauldron V < 140.
        const int GoldH0 = 13, GoldH1 = 24, GoldS = 66, GoldV = 140;
        // Gold areas wider than this are scenery (sand, table, fire, cauldron) and are taken out: the rings are thin bands (rim 0.02, closing <= 0.032).
        const double Flood = .041;
        // The target's rim: its outer radius (videos: always 104-108 px at 1008 = 0.104) and its inner radius (86-88 px = 0.086).
        // Smaller gold circles (the burst after a press 55-77 px, props) are not targets.
        const double RimOut0 = .095, RimOut1 = .135, RimIn = .075;
        const double RimThick = .008;                   // at least this thick (video 20 px = 0.02)
        const double RimBand = .50, RimBest = .55;      // a radius is gold when this share of its circle is; the best one must reach RimBest
        const double CloseShare = .45;                  // the same for the closing ring
        const double CloseMax = 3.0;                    // it is searched up to this many target radii
        const int CloseGap = 4;                         // ... from this many pixels outside the rim

        // Fire ball: orange H 11-12 V ~220 while in the jade, red H 3-7 V 133-180 while outside it (day and night alike), S 177-197 always.
        // The S limits keep out the red pot (S 228+) and the wooden table (S 125-143).
        const int BallH = 22, BallS0 = 165, BallS1 = 215, BallV = 100;
        // Jade: H 65-77 (40-56 in the ball's glow), lit V 70-100 with the ball in it, dim V 33-36. Lit grass (V 106-182) is kept out.
        const int JadeH0 = 40, JadeH1 = 95, JadeS = 80, JadeV0 = 20, JadeV1 = 130;
        const int BallTries = 8;                        // the cauldron fire, the red pot and the flame column are bigger or have no jade in line
        const double BallR0 = .019, BallR1 = .030, BallR = .023;    // videos: 22-24 px at 1008
        const double BandHalf = .022;                   // jade is looked for this far left and right of the ball's middle
        const double ZoneRun = .06, Zone0 = .09, Zone1 = .20;       // jade runs that count, and how tall the zone must be (video 0.137)
        const double SideOff = .055;                    // this far left and right of the bar must NOT be jade (grass)
        const double BodySpan = .03;                    // just above or below the zone the bar must be dark or fire-red

        // The same whole-number tables as OpenCV, so that the measured limits stay exactly right.
        static readonly int[] divS = new int[256], divH = new int[256];
        static Eye()
        {
            for (int n = 1; n < 256; n++) { divS[n] = (int)Math.Round((255 << 12) / (double)n); divH[n] = (int)Math.Round((180 << 12) / (6.0 * n)); }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Hsv(int p, out int h, out int s, out int v)
        {
            int r = p >> 16 & 255, g = p >> 8 & 255, b = p & 255;
            v = Math.Max(r, Math.Max(g, b));
            int d = v - Math.Min(r, Math.Min(g, b));
            s = d * divS[v] + 2048 >> 12;
            h = (v == r ? g - b : v == g ? b - r + 2 * d : r - g + 4 * d) * divH[d] + 2048 >> 12;
            if (h < 0) h += 180;
        }

        // ---------------------------------------------------------------- gold
        byte[] wide = new byte[0]; int[] runY = new int[0], runN = new int[0], lastWide = new int[0];

        /// <summary>Where the picture has ring gold, without the wide gold areas.</summary>
        public void Gold(Pic p, double h, Mask gold)
        {
            int w = p.W, rows = p.H, k = (int)(Flood * h) | 1, half = k / 2;
            gold.Size(w, rows);
            if (runY.Length < w) { runY = new int[w]; runN = new int[w]; lastWide = new int[w]; }
            for (int x = 0; x < w; x++) runY[x] = -2;
            int[] px = p.Px; byte[] on = gold.On;
            int x0 = w, x1 = -1, y0 = rows, y1 = -1;    // where the middles of wide areas are
            for (int y = 0; y < rows; y++)
            {
                int at = y * w, from = -1;
                for (int x = 0; x <= w; x++)
                {
                    bool hit = false;
                    if (x < w)
                    {
                        int c = px[at + x], r = c >> 16 & 255;
                        if (r >= GoldV)
                        {
                            int g = c >> 8 & 255, b = c & 255;
                            if (g <= r && b < g)
                            {
                                int d = r - b, hue = (g - b) * divH[d] + 2048 >> 12;
                                hit = hue >= GoldH0 && hue <= GoldH1 && (d * divS[r] + 2048 >> 12) >= GoldS;
                            }
                        }
                        on[at + x] = hit ? (byte)1 : (byte)0;
                    }
                    if (hit) { if (from < 0) from = x; continue; }
                    if (from < 0) continue;
                    // A wide area has gold for half a window to all sides. What lies outside the picture counts as gold.
                    int a = from == 0 ? 0 : from + half, z = x == w ? w - 1 : x - 1 - half;
                    from = -1;
                    for (int c = a; c <= z; c++)
                    {
                        runN[c] = runY[c] == y - 1 ? runN[c] + 1 : y == 0 ? half + 1 : 1;
                        runY[c] = y;
                        if (runN[c] >= k) Mark(c, y - half, w, rows, ref x0, ref x1, ref y0, ref y1);
                    }
                }
            }
            for (int x = 0; x < w; x++)
                if (runY[x] == rows - 1)
                    for (int j = 1; j <= half; j++) if (runN[x] + j >= k && rows - 1 + j - half >= 0) Mark(x, rows - 1 + j - half, w, rows, ref x0, ref x1, ref y0, ref y1);
            if (x1 < 0) return;

            // Take out everything within half a window (and 2 px of soft edge) of those middles.
            int reach = half + 2;
            for (int x = x0; x <= x1; x++) lastWide[x] = int.MinValue / 2;
            for (int y = Math.Max(0, y0 - reach), next = y0; y <= Math.Min(rows - 1, y1 + reach); y++)
            {
                for (; next <= Math.Min(y1, y + reach); next++)
                    for (int x = x0, i = next * w + x0; x <= x1; x++, i++) if (wide[i] != 0) { lastWide[x] = next; wide[i] = 0; }
                int clear = Math.Max(0, x0 - reach);    // the first pixel of this row not looked at yet
                for (int x = x0; x <= x1; x++)
                    if (lastWide[x] >= y - reach)
                    {
                        int to = Math.Min(w - 1, x + reach);
                        for (int c = Math.Max(clear, x - reach); c <= to; c++) on[y * w + c] = 0;
                        clear = to + 1;
                    }
            }
        }
        void Mark(int x, int y, int w, int rows, ref int x0, ref int x1, ref int y0, ref int y1)
        {
            if (wide.Length < w * rows) wide = new byte[w * rows];
            wide[y * w + x] = 1;
            if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
        }

        /// <summary>The picture at half size.</summary>
        public void Half(Pic p, Pic to)
        {
            int w = p.W / 2, rows = p.H / 2;
            to.Size(w, rows);
            int[] a = p.Px, b = to.Px;
            for (int y = 0; y < rows; y++)
                for (int x = 0, i = 2 * y * p.W, j = i + p.W, o = y * w; x < w; x++, i += 2, j += 2, o++)
                {
                    int q = a[i], r = a[i + 1], s = a[j], t = a[j + 1];
                    int rb = (q & 0xFF00FF) + (r & 0xFF00FF) + (s & 0xFF00FF) + (t & 0xFF00FF) + 0x20002 >> 2 & 0xFF00FF;
                    int g = (q & 0xFF00) + (r & 0xFF00) + (s & 0xFF00) + (t & 0xFF00) + 0x200 >> 2 & 0xFF00;
                    b[o] = rb | g;
                }
        }
        /// <summary>The gold at half size: gold where any of the 4 pixels is.</summary>
        static void Half(Mask p, Mask to)
        {
            to.Size(p.W / 2, p.H / 2);
            for (int y = 0; y < to.H; y++)
                for (int x = 0, i = 2 * y * p.W, o = y * to.W; x < to.W; x++, i += 2, o++)
                    to.On[o] = (byte)(p.On[i] | p.On[i + 1] | p.On[i + p.W] | p.On[i + p.W + 1]);
        }

        // ---------------------------------------------------------------- circles
        /// <summary>Whole-pixel steps from a middle to the points of its circles.</summary>
        class Rays
        {
            public readonly int N; public int[] Dx = new int[0], Dy = new int[0];
            public Rays(int n) { N = n; }
            public void Need(int r)
            {
                if (Dx.Length >= (r + 1) * N) return;
                int[] dx = new int[(r + 64) * N], dy = new int[dx.Length];
                for (int n = 0; n < dx.Length; n++)
                {
                    double a = 2 * Math.PI * (n % N) / N;
                    dx[n] = (int)Math.Round(n / N * Math.Cos(a)); dy[n] = (int)Math.Round(n / N * Math.Sin(a));
                }
                Dx = dx; Dy = dy;
            }
        }
        readonly Rays few = new Rays(48), all = new Rays(120);
        double[] share = new double[0];

        /// <summary>How much of a circle is gold, 0 to 1. Zero when it does not fit into the picture.</summary>
        static double Share(Mask m, int cx, int cy, int r, Rays rays)
        {
            if (cx - r < 0 || cy - r < 0 || cx + r >= m.W || cy + r >= m.H) return 0;
            int hit = 0, w = m.W; byte[] on = m.On; int[] dx = rays.Dx, dy = rays.Dy;
            for (int n = r * rays.N, end = n + rays.N; n < end; n++) hit += on[(cy + dy[n]) * w + cx + dx[n]];
            return hit / (double)rays.N;
        }
        void Shares(Mask m, int cx, int cy, int r0, int r1)
        {
            all.Need(r1);
            if (share.Length < r1 - r0 + 1) share = new double[r1 - r0 + 64];
            for (int r = r0; r <= r1; r++) share[r - r0] = Share(m, cx, cy, r, all);
        }
        struct Run { public int A, B; public double Best; }
        /// <summary>The bands of radii that are gold. A gap of 1 px does not end a band.</summary>
        List<Run> Runs(int r0, int count, double min)
        {
            List<Run> runs = new List<Run>();
            for (int k = 0; k < count; k++)
            {
                if (share[k] < min) continue;
                int a = k; double best = share[k];
                while (k + 1 < count && (share[k + 1] >= min || k + 2 < count && share[k + 2] >= min)) { k++; best = Math.Max(best, share[k]); }
                runs.Add(new Run { A = r0 + a, B = r0 + k, Best = best });
            }
            return runs;
        }

        static int FirstR(double h) { return (int)(RimIn * h * .9); }
        static int LastR(double h) { return (int)(RimOut1 * h); }

        /// <summary>The rim band exactly round this middle, or null.</summary>
        public Rim RimAt(Mask m, int cx, int cy, double h)
        {
            int r0 = FirstR(h), r1 = LastR(h);
            if (cx - r1 < 0 || cy - r1 < 0 || cx + r1 >= m.W || cy + r1 >= m.H) return null;
            Shares(m, cx, cy, r0, r1);
            Rim best = null;
            foreach (Run r in Runs(r0, r1 - r0 + 1, RimBand))
            {
                if (r.Best < RimBest || r.B - r.A < RimThick * h || r.B < RimOut0 * h || r.B > RimOut1 * h || r.A < RimIn * h) continue;
                if (best == null || r.Best > best.Share || r.Best == best.Share && r.B - r.A > best.Out - best.In) best = new Rim { X = cx, Y = cy, In = r.A, Out = r.B, Share = r.Best };
            }
            return best;
        }

        /// <summary>How far the true middle of a rim lies beside this one, from where its gold begins in each direction. False when too little of it is seen.</summary>
        public bool Beside(Mask m, int cx, int cy, double rin, double rout, out double dx, out double dy)
        {
            int r0 = (int)(.88 * rin), r1 = (int)Math.Min(rout, 1.12 * rin), many = 0; double xx = 0, yy = 0, xy = 0, xr = 0, yr = 0, sx = 0, sy = 0, sr = 0; dx = dy = 0; all.Need(r1);
            if (cx - r1 < 0 || cy - r1 < 0 || cx + r1 >= m.W || cy + r1 >= m.H) return false;
            for (int n = 0; n < all.N; n++)
                for (int r = r0; r < r1; r++)
                {
                    int i = r * all.N + n, j = i + all.N;
                    if (m.On[(cy + all.Dy[i]) * m.W + cx + all.Dx[i]] == 0 || m.On[(cy + all.Dy[j]) * m.W + cx + all.Dx[j]] == 0) continue;
                    if (r == r0) break;                 // gold already further inside: something else is there
                    double a = 2 * Math.PI * n / all.N, c = Math.Cos(a), s = Math.Sin(a); many++; xx += c * c; yy += s * s; xy += c * s; xr += c * r; yr += s * r; sx += c; sy += s; sr += r; break;
                }
            if (many < .6 * all.N) return false;
            // The least squares of r = middle + dx cos + dy sin.
            xx -= sx * sx / many; yy -= sy * sy / many; xy -= sx * sy / many; xr -= sx * sr / many; yr -= sy * sr / many; double det = xx * yy - xy * xy; if (det < 1) return false;
            dx = (xr * yy - yr * xy) / det; dy = (yr * xx - xr * xy) / det; return Math.Abs(dx) + Math.Abs(dy) < .12 * rin;
        }

        /// <summary>The best rim with its middle up to about reach pixels from here: first a coarse look with few rays, then a fine one. Or null.</summary>
        public Rim BestRim(Mask m, int cx, int cy, double h, int reach)
        {
            int r0 = FirstR(h), r1 = LastR(h), edge = r1 + 4;
            few.Need(r1); all.Need(r1);
            double top = 0; int bx = 0, by = 0;
            for (int dx = -reach; dx <= reach; dx += 4)
                for (int dy = -reach; dy <= reach; dy += 4)
                {
                    int x = cx + dx, y = cy + dy;
                    if (x < edge || y < edge || x >= m.W - edge || y >= m.H - edge) continue;
                    for (int r = r0; r <= r1; r += 2) { double s = Share(m, x, y, r, few); if (s > top) { top = s; bx = x; by = y; } }
                }
            if (top < RimBest) return null;
            List<KeyValuePair<double, int>> fine = new List<KeyValuePair<double, int>>(25);
            for (int n = 0; n < 25; n++)
            {
                double s = 0;
                for (int r = r0; r <= r1; r++) s = Math.Max(s, Share(m, bx + n / 5 - 2, by + n % 5 - 2, r, all));
                fine.Add(new KeyValuePair<double, int>(s, n));
            }
            Rim best = null;
            foreach (KeyValuePair<double, int> f in fine.OrderByDescending(f => f.Key).Take(5))
            {
                Rim r = RimAt(m, bx + f.Value / 5 - 2, by + f.Value % 5 - 2, h);
                if (r != null && (best == null || r.Share > best.Share || r.Share == best.Share && r.Out - r.In > best.Out - best.In)) best = r;
            }
            return best;
        }

        /// <summary>How much gold there is inside a rim. A target has a dark disc there, a pattern in sand or cloth does not.</summary>
        double Inside(Mask m, Rim r)
        {
            double sum = 0; int n = 0;
            for (int q = (int)(.6 * r.In); q < .9 * r.In; q += 2, n++) sum += Share(m, r.X, r.Y, q, few);
            return sum / Math.Max(1, n);
        }
        const double InsideMax = .30;

        int[] steps = new int[0];
        /// <summary>All target circles in a half-size picture, wherever they are.</summary>
        public List<Rim> Circles(Mask m, double h)
        {
            const int rays = 16;
            int r0 = (int)(RimIn * h), r1 = LastR(h), count = (r1 - r0) / 2 + 1, w = m.W; byte[] on = m.On;
            if (steps.Length < count * rays) steps = new int[count * rays];
            for (int n = 0; n < count * rays; n++)
            {
                // Points far apart come first, so that empty places are left after a few steps.
                double a = 2 * Math.PI * (n % rays * 5 % rays) / rays, r = r0 + n / rays * 2;
                steps[n] = (int)Math.Round(r * Math.Sin(a)) * w + (int)Math.Round(r * Math.Cos(a));
            }
            List<KeyValuePair<int, int>> maybe = new List<KeyValuePair<int, int>>();
            for (int y = r1 + 1; y < m.H - r1 - 1; y += 4)
                for (int x = r1 + 1; x < w - r1 - 1; x += 4)
                {
                    int best = 0, mid = y * w + x;
                    for (int k = 0; k < count; k++)
                    {
                        int hit = 0, n = k * rays;
                        for (int end = n + 6; n < end; n++) hit += on[mid + steps[n]];
                        if (hit < 2) continue;
                        for (int end = n + rays - 6; n < end; n++) hit += on[mid + steps[n]];
                        if (hit > best) best = hit;
                    }
                    if (best >= rays / 2) maybe.Add(new KeyValuePair<int, int>(best, mid));
                }
            List<Rim> found = new List<Rim>(); List<int> tried = new List<int>();
            double apart = RimIn * h;
            foreach (KeyValuePair<int, int> c in maybe.OrderByDescending(c => c.Key))
            {
                int x = c.Value % w, y = c.Value / w;
                if (found.Any(o => Math.Abs(x - o.X) < apart && Math.Abs(y - o.Y) < apart) || tried.Any(t => Math.Abs(x - t % w) < 8 && Math.Abs(y - t / w) < 8)) continue;
                if (tried.Count >= 12) break;
                tried.Add(c.Value);
                Rim r = BestRim(m, x, y, h, 8);
                if (r != null && Inside(m, r) <= InsideMax && !found.Any(o => Math.Abs(r.X - o.X) < apart && Math.Abs(r.Y - o.Y) < apart)) found.Add(r);
            }
            return found;
        }

        readonly Mask small = new Mask();
        /// <summary>The same target after the camera moved a little, in a full-size look: near the old middle, then further away. Or null.</summary>
        public Rim Again(Mask m, int cx, int cy, double h, double rout)
        {
            Rim b = BestRim(m, cx, cy, h, 8);
            if (b == null)
            {
                Half(m, small);
                Rim s = BestRim(small, cx / 2, cy / 2, h / 2, 24);
                if (s != null && Math.Abs(2 * s.Out - rout) <= .2 * rout) b = BestRim(m, 2 * s.X, 2 * s.Y, h, 8);
            }
            return b != null && Math.Abs(b.Out - rout) <= .2 * rout ? b : null;
        }

        /// <summary>Outer radius of the closing ring round a target, or -1. last: its radius at the look before (or -1). Then the band nearest
        /// to it is taken (it only shrinks), not the strongest, so that a gold thing standing still beside the target is not followed.</summary>
        public double Closing(Mask m, int cx, int cy, double rin, double rout, double last)
        {
            int r0 = (int)(rout + CloseGap), r1 = (int)(rout * CloseMax) - 1;
            if (r1 < r0) return -1;
            Shares(m, cx, cy, r0, r1);
            double best = -1, share = -1;
            foreach (Run r in Runs(r0, r1 - r0 + 1, CloseShare))
            {
                if (r.B - r.A < 2) continue;
                if (last >= 0) { if (r.B <= last + .15 * rout) best = Math.Max(best, r.B); }    // also when its inside already touches the rim
                else if (r.A > r0 && r.Best > share) { best = r.B; share = r.Best; }            // touching the rim = maybe only its glow: not a start
            }
            return best;
        }

        // ---------------------------------------------------------------- fire
        static bool Jade(int p) { int h, s, v; Hsv(p, out h, out s, out v); return h >= JadeH0 && h <= JadeH1 && s >= JadeS && v >= JadeV0 && v <= JadeV1; }

        byte[] red = new byte[0], red2 = new byte[0]; int[] queue = new int[0]; float[] deep = new float[0];

        /// <summary>The fire bar, or null: the ball-sized red or orange thing with a jade zone in its column that looks like the bar.</summary>
        public Bar FindBar(Pic p, double h)
        {
            foreach (Bar b in Balls(p, h)) if (JadeZone(p, b, h) && LooksRight(p, b, h)) return b;
            return null;
        }

        List<Bar> Balls(Pic p, double h)
        {
            int w = p.W, rows = p.H, n = w * rows;
            if (red.Length < n) { red = new byte[n]; red2 = new byte[n]; queue = new int[n]; }
            int[] px = p.Px;
            for (int i = 0; i < n; i++)
            {
                int c = px[i], r = c >> 16 & 255, g = c >> 8 & 255, b = c & 255; bool hit = false;
                if (r >= BallV && r >= g && r >= b)
                {
                    int hue, s, v; Hsv(c, out hue, out s, out v);
                    hit = hue <= BallH && s >= BallS0 && s <= BallS1;
                }
                red[i] = hit ? (byte)1 : (byte)0;
            }
            Open(red, red2, w, rows);
            // Blobs, each a stretch of the queue.
            List<int[]> blobs = new List<int[]>();
            double r0 = BallR0 * h, r1 = BallR1 * h;
            for (int i = 0, end = 0; i < n; i++)
            {
                if (red[i] == 0) continue;
                int from = end, x0 = w, x1 = 0, y0 = rows, y1 = 0;
                queue[end++] = i; red[i] = 0;
                for (int q = from; q < end; q++)
                {
                    int x = queue[q] % w, y = queue[q] / w;
                    if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
                    for (int v = Math.Max(0, y - 1); v <= Math.Min(rows - 1, y + 1); v++)
                        for (int u = Math.Max(0, x - 1); u <= Math.Min(w - 1, x + 1); u++)
                            if (red[v * w + u] != 0) { red[v * w + u] = 0; queue[end++] = v * w + u; }
                }
                if (end - from >= 2.5 * r0 * r0) blobs.Add(new[] { from, end, x0, y0, x1, y1 });
            }
            List<Bar> balls = new List<Bar>();
            foreach (int[] b in blobs.OrderByDescending(b => b[1] - b[0]).Take(BallTries))
            {
                Bar ball = Deepest(b, w);
                if (ball.R < r0 || ball.R > r1) continue;
                // Cut by the edge of the look: its size is not known.
                if (ball.X - ball.R <= 2 || ball.Y - ball.R <= 2 || ball.X + ball.R >= w - 3 || ball.Y + ball.R >= rows - 3) continue;
                balls.Add(ball);
            }
            return balls.OrderBy(b => Math.Abs(b.R - BallR * h)).ToList();
        }
        /// <summary>Takes out specks and hairs: only what a square of 3x3 fits into stays.</summary>
        static void Open(byte[] a, byte[] b, int w, int rows)
        {
            for (int y = 0; y < rows; y++)
                for (int x = 0, i = y * w; x < w; x++, i++)
                {
                    byte keep = a[i];
                    if (keep != 0)
                        for (int v = Math.Max(0, y - 1); v <= Math.Min(rows - 1, y + 1) && keep != 0; v++)
                            for (int u = Math.Max(0, x - 1); u <= Math.Min(w - 1, x + 1); u++) keep &= a[v * w + u];
                    b[i] = keep;
                }
            Array.Clear(a, 0, w * rows);
            for (int y = 0; y < rows; y++)
                for (int x = 0, i = y * w; x < w; x++, i++)
                    if (b[i] != 0)
                        for (int v = Math.Max(0, y - 1); v <= Math.Min(rows - 1, y + 1); v++)
                            for (int u = Math.Max(0, x - 1); u <= Math.Min(w - 1, x + 1); u++) a[v * w + u] = 1;
        }
        /// <summary>The point of a blob furthest from its edge, and how far: OpenCV's 5x5 distances.</summary>
        Bar Deepest(int[] blob, int w)
        {
            int bw = blob[4] - blob[2] + 5, bh = blob[5] - blob[3] + 5, n = bw * bh;
            if (deep.Length < n) deep = new float[n];
            Array.Clear(deep, 0, n);
            for (int q = blob[0]; q < blob[1]; q++) deep[(queue[q] / w - blob[3] + 2) * bw + queue[q] % w - blob[2] + 2] = 1e6f;
            const float A = 1f, B = 1.4f, C = 2.1969f;
            float[] d = deep;
            for (int y = 2; y < bh - 2; y++) for (int x = 2, i = y * bw + 2; x < bw - 2; x++, i++)
            {
                if (d[i] == 0) continue;
                float m = Math.Min(Math.Min(d[i - 1], d[i - bw]) + A, Math.Min(d[i - bw - 1], d[i - bw + 1]) + B);
                m = Math.Min(m, Math.Min(Math.Min(d[i - 2 * bw - 1], d[i - 2 * bw + 1]), Math.Min(d[i - bw - 2], d[i - bw + 2])) + C);
                d[i] = Math.Min(d[i], m);
            }
            for (int y = bh - 3; y >= 2; y--) for (int x = bw - 3, i = y * bw + x; x >= 2; x--, i--)
            {
                if (d[i] == 0) continue;
                float m = Math.Min(Math.Min(d[i + 1], d[i + bw]) + A, Math.Min(d[i + bw + 1], d[i + bw - 1]) + B);
                m = Math.Min(m, Math.Min(Math.Min(d[i + 2 * bw + 1], d[i + 2 * bw - 1]), Math.Min(d[i + bw + 2], d[i + bw - 2])) + C);
                d[i] = Math.Min(d[i], m);
            }
            int best = 0;
            for (int i = 0; i < n; i++) if (d[i] > d[best]) best = i;
            return new Bar { X = blob[2] + best % bw - 2, Y = blob[3] + best / bw - 2, R = d[best] };
        }

        bool JadeZone(Pic p, Bar b, double h)
        {
            int half = Math.Max(3, (int)(BandHalf * h)), x0 = Math.Max(0, b.X - half), x1 = Math.Min(p.W - 1, b.X + half);
            bool[] jade = new bool[p.H];
            for (int y = 0; y < p.H; y++)
            {
                int hit = 0;
                for (int x = x0; x <= x1; x++) if (Jade(p.Px[y * p.W + x])) hit++;
                jade[y] = hit >= .30 * (x1 - x0 + 1);
            }
            int lo = (int)(b.Y - b.R - .012 * h), hi = (int)(b.Y + b.R + .012 * h);
            bool above = false, below = false;
            for (int y = Math.Max(0, lo - 6); y < Math.Max(0, lo); y++) above |= jade[y];
            for (int y = Math.Max(0, hi); y < Math.Min(p.H, hi + 6); y++) below |= jade[y];
            int top, bottom;
            bool found = Longest(jade, h, out top, out bottom);
            // The ball hides the middle of the zone. With jade on one side only it sits on the zone's end: over it (the end is
            // hidden) or just outside it (then the zone is tall enough without the ball).
            if (above && below || (above || below) && (!found || bottom - top < Zone0 * h))
            {
                for (int y = Math.Max(0, lo); y < Math.Min(p.H, hi); y++) jade[y] = true;
                found = Longest(jade, h, out top, out bottom);
            }
            b.Top = top; b.Bottom = bottom;
            return found;
        }
        static bool Longest(bool[] jade, double h, out int top, out int bottom)
        {
            top = bottom = 0; int from = -1, last = -9; bool found = false;
            for (int y = 0; y <= jade.Length; y++)
            {
                if (y < jade.Length && !jade[y]) continue;
                if (from >= 0 && (y == jade.Length || y > last + 3))
                {
                    if (last - from >= ZoneRun * h && (!found || last - from > bottom - top)) { top = from; bottom = last; found = true; }
                    from = -1;
                }
                if (from < 0) from = y;
                last = y;
            }
            return found;
        }

        /// <summary>Is this really the fire bar, and not an orange thing on a green field?</summary>
        static bool LooksRight(Pic p, Bar b, double h)
        {
            if (b.Bottom - b.Top < Zone0 * h || b.Bottom - b.Top > Zone1 * h) return false;
            int off = (int)(SideOff * h), half = Math.Max(2, (int)(.01 * h));
            foreach (int x in new[] { b.X - off, b.X + off })
            {
                if (x < 0 || x >= p.W) return false;      // cannot be checked: not taken
                int hit = 0, count = 0;
                for (int y = b.Top; y <= b.Bottom; y++) for (int u = Math.Max(0, x - 2); u <= Math.Min(p.W - 1, x + 2); u++) { count++; if (Jade(p.Px[y * p.W + u])) hit++; }
                if (hit > .5 * count) return false;
            }
            int span = Math.Max(3, (int)(BodySpan * h));
            foreach (int from in new[] { b.Top - span - 2, b.Bottom + 2 })
            {
                int y0 = Math.Max(0, from), y1 = Math.Min(p.H, from + span), hit = 0, count = 0;
                if (y1 - y0 < 3) continue;
                for (int y = y0; y < y1; y++) for (int x = Math.Max(0, b.X - half); x <= Math.Min(p.W - 1, b.X + half); x++)
                {
                    int hue, s, v; Hsv(p.Px[y * p.W + x], out hue, out s, out v);
                    count++;
                    if (v < 80 || (hue <= 22 || hue >= 170) && s >= 110 && v >= 60) hit++;
                }
                if (hit >= .5 * count) return true;       // the bar above or below the zone (the zone can sit at either end)
            }
            return false;
        }

        // ---------------------------------------------------------------- grey pictures for the text reader
        public Mask Gray(Pic p)
        {
            Mask m = new Mask(); m.Size(p.W, p.H);
            for (int n = 0; n < p.W * p.H; n++) { int c = p.Px[n]; m.On[n] = (byte)((c & 255) * 3735 + (c >> 8 & 255) * 19235 + (c >> 16 & 255) * 9798 + 16384 >> 15); }
            return m;
        }
        public Mask Brightest(Pic p)
        {
            Mask m = new Mask(); m.Size(p.W, p.H);
            for (int n = 0; n < p.W * p.H; n++) { int c = p.Px[n]; m.On[n] = (byte)Math.Max(c & 255, Math.Max(c >> 8 & 255, c >> 16 & 255)); }
            return m;
        }
        /// <summary>Dark letters on white, from how near each pixel is to the colors of the grade words: gold, green and red.</summary>
        public Mask GradeInk(Pic p)
        {
            Mask m = new Mask(); m.Size(p.W, p.H);
            for (int n = 0; n < p.W * p.H; n++)
            {
                int c = p.Px[n], r = c >> 16 & 255, g = c >> 8 & 255, b = c & 255;
                int away = Math.Min(Away(r, g, b, 248, 208, 100), Math.Min(Away(r, g, b, 156, 242, 153), Away(r, g, b, 240, 114, 110)));
                m.On[n] = (byte)Math.Min(255, 3 * away);
            }
            return m;
        }
        static int Away(int r, int g, int b, int r2, int g2, int b2) { return Math.Max(Math.Abs(r - r2), Math.Max(Math.Abs(g - g2), Math.Abs(b - b2))); }
        /// <summary>Twice as large, smooth. For small windows, where the letters are small.</summary>
        public static Mask Twice(Mask p)
        {
            Mask m = new Mask(); m.Size(2 * p.W, 2 * p.H);
            for (int y = 0; y < m.H; y++) for (int x = 0; x < m.W; x++)
            {
                int x0 = Math.Max(0, x - 1) / 2, y0 = Math.Max(0, y - 1) / 2, x1 = Math.Min(p.W - 1, (x + 1) / 2), y1 = Math.Min(p.H - 1, (y + 1) / 2);
                m.On[y * m.W + x] = (byte)((p.On[y0 * p.W + x0] + p.On[y0 * p.W + x1] + p.On[y1 * p.W + x0] + p.On[y1 * p.W + x1]) / 4);
            }
            return m;
        }
        /// <summary>Middle saturation and value of a part of the picture: is a button gold or grey?</summary>
        public static void Middle(Pic p, int x0, int y0, int x1, int y1, out double sat, out double val)
        {
            int[] s = new int[256], v = new int[256]; int count = 0;
            for (int y = Math.Max(0, y0); y < Math.Min(p.H, y1); y++) for (int x = Math.Max(0, x0); x < Math.Min(p.W, x1); x++)
            {
                int a, b, c; Hsv(p.Px[y * p.W + x], out a, out b, out c); s[b]++; v[c]++; count++;
            }
            sat = Median(s, count); val = Median(v, count);
        }
        static double Median(int[] of, int count)
        {
            int a = -1, b = -1;
            for (int n = 0, sum = 0; n < 256 && b < 0; n++) { sum += of[n]; if (a < 0 && 2 * sum >= count) a = n; if (sum > count / 2) b = n; }
            return (a + b) / 2.0;
        }
    }
}
