using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;

/// <summary>Spider lilies at night, below the controls. Each of the six is a sixth of the time until the alert, and they lose their petals one after another from the right. They are red for Physique and pale blue for Qi.
/// Alchemy is one golden lily from the front, and for the macros violet lilies stand in dark water and open one after another.</summary>
class LiliesLook : Look
{
    const float Top = 512, High = 226, X = 220, Y = 625, Shore = 644, Ripe = 56;
    public LiliesLook() : base("Lilies")
    {
        Small = "font-lilies.ttf"; Large = "font-lilies-large.ttf"; Corner = 8; Knob = 38; TitleSize = 12.4f; TitleGap = 2.6f;
        Modes = new[] { new RectangleF(22, 46, 130, 40), new RectangleF(160, 46, 116, 40), new RectangleF(281, 46, 66, 40), new RectangleF(385, 46, 48, 40) }; ModeSide = new float[4]; ModeSize = 15.6f;
        Words = new RectangleF(22, 92, 212, 100); WordSide = 0; WordSize = 50; Note = new RectangleF(250, 102, 168, 80); NoteSide = 1; NoteSize = 15.5f;
        Facts = new[] { Spot.Below(22, 211, 0), Spot.Below(220, 211, .5f), Spot.Below(418, 211, 1) }; Tabs = 288; TabSize = 14.2f; Page = 308;
        Start = new RectangleF(22, 464, 190, 46); Second = new RectangleF(228, 464, 190, 46); Stage = new RectangleF(0, Top, 440, High);
    }

    // ---- Colors

    /// <summary>The colors of a flower and of the night around it. `Pet`: its petals. `Sky`: from the top to the ground.</summary>
    class Hue
    {
        public string Name; public Color[] Pet, Sky; public Color Sta, Ant, Vein, Band, Foot;
        public Hue(string name, int[] pet, int sta, int ant, int vein, int[] sky, int band, int foot) { Name = name; Pet = pet.Select(Hex).ToArray(); Sta = Hex(sta); Ant = Hex(ant); Vein = Hex(vein); Sky = sky.Select(Hex).ToArray(); Band = Hex(band); Foot = Hex(foot); }
        /// <summary>The same flower, a part of the way to another color.</summary>
        public Hue To(string name, Color c, double way) { Hue h = (Hue)MemberwiseClone(); h.Name = Name + name; h.Pet = Pet.Select(p => Ink.Mix(p, c, way)).ToArray(); h.Sta = Ink.Mix(Sta, c, way); h.Ant = Ink.Mix(Ant, c, way); h.Vein = Ink.Mix(Vein, c, way); return h; }
        /// <summary>The same flower in another night.</summary>
        public Hue In(Hue night) { Hue h = (Hue)MemberwiseClone(); h.Sky = night.Sky; h.Band = night.Band; h.Foot = night.Foot; return h; }
    }
    static readonly Hue
        body = new Hue("body", new[] { 0xc81840, 0xe8284e, 0xa80f34, 0xf5415f }, 0xff8ea0, 0xffd0c4, 0xff9aa6, new[] { 0x120d1c, 0x191127, 0x4b2f66, 0x1a1028 }, 0x8a68ac, 0x120b1c),
        qi = new Hue("qi", new[] { 0x9db4e6, 0xdbe6ff, 0x7f97d2, 0xf1f5ff }, 0xc9d8ff, 0xffffff, 0xffffff, new[] { 0x0d101f, 0x121831, 0x33508a, 0x101a35 }, 0x6d92cf, 0x0b1022),
        gold = new Hue("gold", new[] { 0xd98a1f, 0xf3b440, 0xb06a12, 0xffd274 }, 0xffd98c, 0xfff0c4, 0xfff0bf, new[] { 0x130d18, 0x1c1220, 0x5b3a3c, 0x1d1118 }, 0xa9764f, 0x140b12),
        violet = new Hue("violet", new[] { 0xa457cf, 0xc983ea, 0x7d3aa8, 0xe2aef8 }, 0xdcb0f2, 0xffffff, 0xf6dcff, new[] { 0x0e0b18, 0x151024, 0x3a2a5c, 0x0d0a18 }, 0x6f5a9e, 0x0b0814),
        dark = new Hue("dark", new[] { 0x5a4a6c, 0x6d5c80, 0x46385a, 0x7d6c90 }, 0x7c6d90, 0x94869f, 0x8f80a0, new[] { 0x0f0c16, 0x15111e, 0x2c2439, 0x120e1a }, 0x5b4d70, 0x0e0b15),
        alarm = new Hue("alarm", new[] { 0xc81840, 0xe8284e, 0xa80f34, 0xf5415f }, 0xff8ea0, 0xffd0c4, 0xff9aa6, new[] { 0x140b18, 0x1c0f1f, 0x5a1c3a, 0x1a0b18 }, 0x8f3152, 0x13080f),
        dusk = new Hue("dusk", new[] { 0x8f5518, 0xb0731f, 0x6f3f12, 0xc48a35 }, 0xffd98c, 0xfff0c4, 0xe0b060, new[] { 0x130d18, 0x1c1220, 0x5b3a3c, 0x1d1118 }, 0xa9764f, 0x140b12);
    static readonly Color night = Color.FromArgb(8, 6, 16), stalk = Color.FromArgb(45, 64, 56), jade = Color.FromArgb(88, 192, 144);

    public override void Colors()
    {
        Ink.Back = Hex(0x120e1b); Ink.Panel = Hex(0x1d1629); Ink.Line = Hex(0x3f3253); Ink.Text = Hex(0xf0e6f4); Ink.Dim = Hex(0xaa9cbd); Ink.Jade = Hex(0xf6bb52); Ink.Violet = Hex(0xd7a4f5); Ink.Foe = Hex(0x84e0b8);
        Ink.Qi = Hex(0xa9c4f5); Ink.Physique = Hex(0xf0466a); Ink.Gold = Hex(0xf6bb52); Ink.Good = Hex(0x9ed3a6); Ink.Bad = Hex(0xff6b88); Ink.Warn = Hex(0xffa98c); Ink.Paper = Hex(0x100e1c);
    }
    public override Color Cult(bool cold) { return Hex(cold ? 0xa8c4ff : 0xff5c7c); }
    public override Color Deep(int mode) { return Hex(mode == 3 ? 0x1f7a5c : mode == 2 ? 0x77399f : mode == 1 ? 0x9a5f12 : Ink.Cold ? 0x3f62ab : 0xb81c42); }
    public override Color Rest { get { return Hex(0x594a6d); } }

    // ---- The flowers. They are drawn once for each step and size, and then only copied.

    static PointF[] Bend(PointF a, PointF b, PointF c, PointF d, int n)
    {
        PointF[] l = new PointF[n + 1]; for (int i = 0; i <= n; i++) { float t = i / (float)n, u = 1 - t, p = u * u * u, q = 3 * u * u * t, r = 3 * u * t * t, s = t * t * t; l[i] = new PointF(p * a.X + q * b.X + r * c.X + s * d.X, p * a.Y + q * b.Y + r * c.Y + s * d.Y); } return l;
    }
    /// <summary>A stroke along these points. `half`: half of its width at each part of the way.</summary>
    static void Stroke(Graphics g, Brush b, PointF[] l, Func<double, double> half)
    {
        int n = l.Length - 1; PointF[] all = new PointF[2 * n + 2];
        for (int i = 0; i <= n; i++) { PointF a = l[Math.Max(0, i - 1)], c = l[Math.Min(n, i + 1)]; double dx = c.X - a.X, dy = c.Y - a.Y, d = Math.Sqrt(dx * dx + dy * dy), w = half(i / (double)n) / (d == 0 ? 1 : d); all[i] = new PointF((float)(l[i].X - dy * w), (float)(l[i].Y + dx * w)); all[2 * n + 1 - i] = new PointF((float)(l[i].X + dy * w), (float)(l[i].Y - dx * w)); }
        g.FillPolygon(b, all, FillMode.Winding);
    }
    static PointF Lean(PointF a, PointF b, double way) { return new PointF((float)(a.X + (b.X - a.X) * way), (float)(a.Y + (b.Y - a.Y) * way)); }
    static PointF At(double x, double y) { return new PointF((float)x, (float)y); }
    static void Dot(Graphics g, Color c, float x, float y, float r) { using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r); }
    static void Oval(Graphics g, Color c, PointF at, double rx, double ry, double turn) { GraphicsState was = g.Save(); g.TranslateTransform(at.X, at.Y); g.RotateTransform((float)turn); using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, (float)-rx, (float)-ry, (float)(2 * rx), (float)(2 * ry)); g.Restore(was); }
    const double Rad = Math.PI / 180;

    class Petal { public PointF[] Way; public double Order; public int Kind; }
    /// <summary>A lily from the side: seven small flowers on one stalk. `keep`: how many of them still have their petals, from the left. `open`: 0 is a bud.</summary>
    static void Side(Graphics g, float cx, float cy, float r, Hue p, int keep, int seed, double open)
    {
        Random q = new Random(seed); Func<double, double, double> any = (a, b) => a + (b - a) * q.NextDouble(); double wide = 31 * (.26 + .74 * open); List<Petal> petals = new List<Petal>(); List<PointF[]> threads = new List<PointF[]>();
        for (int f = 0; f < 7; f++)
        {
            double way = (-90 + (f - 3) * wide + any(-4, 4) * open) * Rad; PointF s = At(cx + Math.Cos(way) * r * .17, cy + Math.Sin(way) * r * .17);
            for (int j = 0; j < 3; j++)
            {
                double a = way + ((j - 1) * 13 + any(-4, 4)) * Rad, l = r * any(1.12, 1.32) * (.55 + .45 * open), side = Math.Abs(Math.Cos(a)); PointF e = At(cx + Math.Cos(a) * l, cy + Math.Sin(a) * l - r * .24 * side), m = At(cx + Math.Cos(a) * l * .62, cy + Math.Sin(a) * l * .62 + r * .13 * side);
                if (f < keep && open > .3) threads.Add(Bend(s, Lean(s, m, .5), m, e, 14));
            }
            for (int j = 0; j < 4; j++)
            {
                double a = way + ((j - 1.5) * 21 * (.18 + .82 * open) + any(-5, 5) * open) * Rad, l = r * any(.74, .9), to = Math.Cos(a) >= 0 ? 1 : -1, b = a + to * 62 * Rad; PointF one = At(s.X + Math.Cos(a) * l * .55, s.Y + Math.Sin(a) * l * .55), two = At(s.X + Math.Cos(a) * l * 1.12, s.Y + Math.Sin(a) * l * 1.12);
                PointF e = At(two.X + Math.Cos(b + to * .9) * l * .34 - Math.Cos(a) * l * .12, two.Y + Math.Sin(b + to * .9) * l * .34), shut = At(s.X + Math.Cos(way) * l * 1.06, s.Y + Math.Sin(way) * l * 1.06); double order = q.NextDouble();
                if (f < keep) petals.Add(new Petal { Way = Bend(s, one, Lean(shut, two, open), Lean(shut, e, open), 18), Order = order, Kind = j });
            }
        }
        // The green stalks. Without petals they are longer and end in a seed.
        for (int f = 0; f < 7; f++)
        {
            double a = (-90 + (f - 3) * wide) * Rad, l = r * (f < keep ? .2 : keep > 0 ? .4 : .46); PointF e = At(cx + Math.Cos(a) * l, cy + Math.Sin(a) * l);
            using (Pen n = new Pen(f < keep ? Color.FromArgb(74, 99, 80) : Color.FromArgb(102, 128, 106), f < keep ? r * .05f : Math.Max(1.1f, r * .028f)) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(n, cx, cy + 2, e.X, e.Y); if (f >= keep) Oval(g, Color.FromArgb(147, 169, 130), e, r * .042, r * .066, a / Rad + 90);
        }
        float z = Math.Min(1, .45f + r / 80); using (Pen n = new Pen(Ink.Fade(p.Sta, .85), .9f * z)) foreach (PointF[] l in threads) { g.DrawLines(n, l); Oval(g, p.Ant, l[l.Length - 1], 1.7 * z, 1.2 * z, 0); }
        double w = .052 * (1.25 - .25 * open);
        foreach (Petal l in petals.OrderBy(l => l.Order)) { using (SolidBrush b = new SolidBrush(p.Pet[l.Kind])) Stroke(g, b, l.Way, t => r * w * Math.Pow(Math.Sin(Math.PI * Math.Min(1, t * .93 + .07)), .7) + .25); if (r > 24) using (Pen n = new Pen(Ink.Fade(p.Vein, .6), .5f)) g.DrawLines(n, l.Way.Skip(3).Take(13).ToArray()); }
    }
    static void Stem(Graphics g, float cx, float cy, float bx, float by, float half, Color c) { using (SolidBrush b = new SolidBrush(c)) Stroke(g, b, Bend(At(bx, by), At(bx, by - (by - cy) * .4), At(cx + (bx - cx) * .2, cy + (by - cy) * .45), At(cx, cy), 18), t => half); }

    /// <summary>The large lily from the front: narrow petals that roll back at their ends, some to the left and some to the right, and long threads between them. `open`: 0 is nearly closed. `curl`: they breathe with it, 0 to 1.</summary>
    static void Front(Graphics g, float cx, float cy, float r, Hue p, double open, double curl, bool threads)
    {
        Random q = new Random(11); const int N = 9;
        if (threads) for (int k = 0; k < 24; k++)
        {
            double a = (k * 15 + 7 + (q.NextDouble() - .5) * 7) * Rad, l = r * (.93 + .09 * q.NextDouble()), side = (k % 2 == 0 ? 1 : -1) * (.1 + .02 * curl); PointF[] way = Bend(At(cx, cy), At(cx + Math.Cos(a - side) * l * .4, cy + Math.Sin(a - side) * l * .4), At(cx + Math.Cos(a - side) * l * .8, cy + Math.Sin(a - side) * l * .8), At(cx + Math.Cos(a + side * .6) * l, cy + Math.Sin(a + side * .6) * l), 14);
            using (Pen n = new Pen(Ink.Fade(p.Sta, .75), 1)) g.DrawLines(n, way); Oval(g, p.Ant, way[14], 2.3, 1.3, a / Rad + 90);
        }
        for (int lay = 0; lay < 2; lay++) for (int k = 0; k < N; k++)
        {
            int to = (k + lay) % 2 == 0 ? 1 : -1; double a = (-90 + (k + lay * .5) * 360 / N + (q.NextDouble() - .5) * 9) * Rad, l = r * (lay == 0 ? .8 : .66) * (.94 + .12 * q.NextDouble()) * (.86 + .14 * open), roll = r * (.105 + .03 * q.NextDouble()) * (.4 + .6 * open), turn = (190 + 60 * q.NextDouble() + 26 * curl) * Rad * (.25 + .75 * open), wave = q.NextDouble() * 6, bow = -to * r * (.05 + .03 * curl);
            List<PointF> way = new List<PointF>(); Action<double, double> add = (f, s) => way.Add(At(cx + Math.Cos(a) * f - Math.Sin(a) * s, cy + Math.Sin(a) * f + Math.Cos(a) * s));
            for (int n = 0; n <= 20; n++) { double t = n / 20.0; add(r * .04 + (l - r * .04) * t, bow * Math.Sin(Math.PI * t * .5) ); }
            for (int n = 1; n <= 18; n++) { double t = n / 18.0, h = turn * t, m = roll * (1 - .45 * t); add(l + m * Math.Sin(h) * 1.15, bow + to * (roll - m * Math.Cos(h)) ); }
            PointF[] all = way.ToArray(); double w = r * .06 * (.75 + .25 * open);
            Color own = p.Pet[lay == 0 ? (k % 3 == 1 ? 0 : 2) : (k % 2 == 0 ? 1 : 3)];
            using (SolidBrush b = new SolidBrush(own)) Stroke(g, b, all, t => w * Math.Pow(Math.Sin(Math.PI * Math.Min(1, Math.Pow(t, .62) * .97 + .03)), .8) * (1 + .1 * Math.Sin(t * 34 + wave)) + .3);
            using (SolidBrush b = new SolidBrush(Ink.Fade(p.Pet[lay == 0 ? 1 : 0], .5))) Stroke(g, b, all.Skip(2).Take(22).ToArray(), t => w * .2 * Math.Sin(Math.PI * t)); using (Pen n = new Pen(Ink.Fade(p.Vein, .6), .7f)) g.DrawLines(n, all.Skip(4).Take(24).ToArray());
        }
    }
    /// <summary>Threads that end on one circle, with their heads along it.</summary>
    static void Threads(Graphics g, float cx, float cy, double from, double to, int n, Hue p, float wide, double strong, double large)
    {
        for (int k = 0; k < n; k++)
        {
            double a = (k * 360.0 / n - 90) * Rad; Func<double, double, PointF> u = (d, side) => At(cx + Math.Cos(a + side) * d, cy + Math.Sin(a + side) * d); PointF[] l = Bend(u(from, 0), u(from + (to - from) * .4, .09), u(from + (to - from) * .8, .06), u(to, 0), 10);
            using (Pen t = new Pen(Ink.Fade(p.Sta, .75 * strong), wide)) g.DrawLines(t, l); Oval(g, Ink.Fade(p.Ant, strong), l[10], 4.4 * large, 1.9 * large, a / Rad + 90);
        }
    }

    // ---- Kept pictures

    static int P(float n, Scene s) { return (int)Math.Round(n * s.K); }
    static double Clip(double n) { return Math.Max(0, Math.Min(1, n)); }
    /// <summary>One lily with its middle at `Wide / 2`, `Up`. `down`: how much of its stem is there. `step`: how far it is open, 0 to 8.</summary>
    static Bitmap Lily(Scene s, Hue p, float r, int seed, int keep, int step, float down = 0)
    {
        float w = Wide(r), up = w / 2, high = up + (down > 0 ? down : r * .85f);
        return Art.Made("lily" + p.Name + r + " " + seed + " " + keep + " " + step + " " + down, P(w, s), P(high, s), g => { g.ScaleTransform(s.K, s.K); if (down > 0) Stem(g, up, up, up + (seed % 2 == 0 ? 3 : -3), up + down, r * .03f + .2f, stalk); Side(g, up, up, r, p, keep, seed, step / 8.0); });
    }
    static float Wide(float r) { return 2 * (float)Math.Ceiling(r * 1.52f); }
    /// <summary>The same picture upside down, for the water.</summary>
    static Bitmap Low(string key, Bitmap up) { return Art.Made("low" + key, up.Width, up.Height, g => { using (Bitmap b = new Bitmap(up)) { b.RotateFlip(RotateFlipType.RotateNoneFlipY); Art.Put(g, b, 0, 0); } }); }
    /// <summary>A soft light, bright in the middle.</summary>
    static Bitmap Glow(Scene s, float w, float h, Color c)
    {
        return Art.Made("glow" + c.ToArgb() + w + "x" + h, P(w, s), P(h, s), g =>
        {
            RectangleF all = new RectangleF(0, 0, P(w, s), P(h, s)); using (GraphicsPath p = new GraphicsPath()) { p.AddEllipse(all); using (PathGradientBrush b = new PathGradientBrush(p) { InterpolationColors = new ColorBlend { Positions = new[] { 0, .25f, .5f, .75f, 1 }, Colors = new[] { Ink.Fade(c, 0), Ink.Fade(c, .06), Ink.Fade(c, .2), Ink.Fade(c, .42), Ink.Fade(c, .6) } } }) g.FillPath(b, p); }
        });
    }
    /// <summary>The dark ground, from nothing at `from` to all of it at the lower edge.</summary>
    static Bitmap Foot(Scene s, Hue p, float from)
    {
        return Art.Made("foot" + p.Foot.ToArgb() + from, P(440, s), P(738, s) - P(from, s), g => { RectangleF all = new RectangleF(0, 0, P(440, s), P(738, s) - P(from, s)), more = all; more.Inflate(1, 1); using (LinearGradientBrush b = new LinearGradientBrush(more, Ink.Fade(p.Foot, 0), p.Foot, 90f)) g.FillRectangle(b, all); });
    }
    static void Feet(Canvas c, Scene s, Hue p, float from) { c.Put(Foot(s, p, from), 0, c.P(from)); }

    /// <summary>Something soft: it is drawn sharp and then blurred. The places are those of the window, and `sx`, `sy` say how far it is blurred.</summary>
    static void Soft(Graphics to, Scene s, RectangleF r, float sx, float sy, float strong, Action<Graphics> draw)
    {
        using (Bitmap b = new Bitmap(P(r.Width, s), P(r.Height, s), PixelFormat.Format32bppPArgb))
        {
            using (Graphics g = Graphics.FromImage(b)) { Ink.Smooth(g); g.ScaleTransform(s.K, s.K); g.TranslateTransform(-r.X, -r.Y); draw(g); }
            int w = b.Width, h = b.Height; BitmapData d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb); byte[] one = new byte[d.Stride * h], two = new byte[one.Length]; Marshal.Copy(d.Scan0, one, 0, one.Length);
            for (int n = 0; n < 3; n++) { Blur(one, two, h, d.Stride, w, 4, sx * s.K); Blur(two, one, w, 4, h, d.Stride, sy * s.K); }
            Marshal.Copy(one, 0, d.Scan0, one.Length); b.UnlockBits(d); Art.Put(to, b, P(r.X, s), P(r.Y, s), strong);
        }
    }
    /// <summary>Each point becomes the mean of its neighbours in the line. Three times this looks like a lens.</summary>
    static void Blur(byte[] from, byte[] to, int lines, int next, int n, int step, float far)
    {
        int r = (int)Math.Round((Math.Sqrt(4 * far * far + 1) - 1) / 2), all = 2 * r + 1;
        for (int l = 0; l < lines; l++) for (int c = 0; c < 4; c++) { int at = l * next + c, sum = 0; for (int i = 0; i < Math.Min(r, n); i++) sum += from[at + i * step]; for (int i = 0; i < n; i++) { if (i + r < n) sum += from[at + (i + r) * step]; if (i - r - 1 >= 0) sum -= from[at + (i - r - 1) * step]; to[at + i * step] = (byte)(sum / all); } }
    }
    /// <summary>Mist, twice as wide as the window, and its ends fit together. `thick`: the one that covers the flowers during a pause.</summary>
    static Bitmap Mist(Scene s, Color c, bool thick)
    {
        float y = thick ? 530 : 600, high = thick ? 196 : 96; float[][] all = thick ? new[] { new[] { -40f, 566, 330, 20, .34f }, new[] { 150f, 602, 340, 26, .5f }, new[] { -40f, 642, 380, 28, .5f }, new[] { 200f, 684, 300, 18, .3f }, new[] { 470f, 580, 280, 22, .4f }, new[] { 560f, 624, 300, 26, .5f }, new[] { 420f, 662, 300, 24, .45f } } : new[] { new[] { -30f, 634, 260, 16, .34f }, new[] { 230f, 652, 260, 14, .34f }, new[] { 470f, 640, 210, 15, .3f }, new[] { 640f, 656, 200, 13, .34f } };
        return Art.Made("mist" + c.ToArgb() + thick, P(880, s), P(high, s), g => Soft(g, s, new RectangleF(-60, 0, 1000, high), 16, 7, 1, to => { foreach (float[] r in all) foreach (int n in new[] { -880, 0, 880 }) using (SolidBrush b = new SolidBrush(Ink.Fade(c, r[4]))) to.FillRectangle(b, r[0] + n, r[1] - y, r[2], r[3]); }));
    }
    static void Drift(Canvas c, Bitmap b, float y, double way, double strong)
    {
        int all = b.Width, wide = c.P(440), from = (int)Math.Floor(way * c.K) % all; if (from < 0) from += all; int first = Math.Min(wide, all - from);
        c.Put(b, new Rectangle(0, c.P(y), first, b.Height), new Rectangle(from, 0, first, b.Height), strong); if (first < wide) c.Put(b, new Rectangle(first, c.P(y), wide - first, b.Height), new Rectangle(0, 0, wide - first, b.Height), strong);
    }
    /// <summary>One picture becomes the other. In between both are there, so that nothing shines through.</summary>
    static void Turn(Canvas c, Bitmap a, int ax, Bitmap b, int bx, int y, double way, double strong = 1) { if (way < .97) c.Put(a, ax, y, strong * Math.Min(1, 2 - 2 * way)); if (way > .03) c.Put(b, bx, y, strong * Math.Min(1, 2 * way)); }
    /// <summary>A picture between two pixels, so that it moves smoothly.</summary>
    static void Glide(Canvas c, Bitmap b, float x, float y, double strong = 1) { double at = x * c.K; int left = (int)Math.Floor(at); Turn(c, b, left, b, left + 1, c.P(y), at - left, strong); }
    /// <summary>A lily that is open by a part of the way, with its middle at x, y.</summary>
    static void Bloom(Canvas c, Scene s, Hue p, float r, int seed, double open, float x, float y, float down = 0)
    {
        double at = Clip(open) * 8; int n = Math.Min(7, (int)at); float left = x - Wide(r) / 2, top = y - Wide(r) / 2; if (at - n > .97) { Glide(c, Lily(s, p, r, seed, 7, n + 1, down), left, top); return; } if (at - n < .03) { Glide(c, Lily(s, p, r, seed, 7, n, down), left, top); return; }
        int px = c.P(left); Turn(c, Lily(s, p, r, seed, 7, n, down), px, Lily(s, p, r, seed, 7, n + 1, down), px, c.P(top), at - n);
    }

    // ---- What does not move

    static Hue Own(Scene s) { return s.Cold ? qi : body; }
    static bool New0(Scene s) { return s.Small == "NEW PILL"; }
    /// <summary>A recording, also while it waits for the game. Only what plays has a round.</summary>
    static bool Tape(Scene s) { return s.Act == Act.Tape || s.Act == Act.Seek && s.Round < 1; }
    public override string Sky(Scene s)
    {
        if (s.Mode == 3) s = s.AsMacro(); Act a = s.Act; if (s.Mode == 0) return a == Act.Off ? "dark" : Own(s).Name + (a == Act.Stop ? " stop" : a == Act.Pause ? " pause" : a == Act.Seek ? " seek" : "");
        if (s.Mode == 1) return a == Act.Off ? "closed" : a == Act.Stop ? "closed stop" : a == Act.Fire ? "gold fire" : a == Act.Ring || a == Act.Pill && !New0(s) ? "gold ring" : a == Act.Pill ? "gold pill" : "gold seek";
        return "water " + (Tape(s) ? "tape" : a == Act.Stop ? "stop" : a == Act.Play || a == Act.Seek ? "row" : a == Act.Done ? "done" : "off");
    }
    /// <summary>The flowers and the night of what goes on.</summary>
    static Hue Now(Scene s)
    {
        if (s.Act == Act.Stop) return s.Mode == 0 ? Own(s).In(alarm) : s.Mode == 1 ? dark.In(alarm) : violet.In(alarm);
        return s.Mode == 0 ? s.Act == Act.Off ? dark : Own(s) : s.Mode == 1 ? s.Act == Act.Off ? dark : gold : Tape(s) ? body.In(violet) : violet;
    }
    static void Night(Graphics g, Hue p, float high)
    {
        RectangleF all = new RectangleF(0, 0, 440, high), more = all; more.Inflate(1, 1);
        using (LinearGradientBrush b = new LinearGradientBrush(more, p.Sky[0], p.Sky[3], 90f) { InterpolationColors = new ColorBlend { Positions = new[] { 0, .6f, .84f, 1 }, Colors = p.Sky } }) g.FillRectangle(b, all);
        // A little grain, so that the dark colors have no steps.
        using (Bitmap b = new Bitmap(128, 128, PixelFormat.Format32bppArgb)) { Random r = new Random(4); for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) b.SetPixel(x, y, Color.FromArgb(r.Next(6), 255, 255, 255)); using (TextureBrush t = new TextureBrush(b)) g.FillRectangle(t, all); }
    }
    static void Far(Graphics g, Scene s, Hue p, float y, float r, float strong, int keep, double open)
    {
        Random q = new Random(21); Soft(g, s, new RectangleF(-30, y - 50, 500, 150), 2.2f, 2.2f, strong, to => { for (int i = 0; i < 9; i++) { float x = 10 + i * 53 + q.Next(-10, 11), at = y + q.Next(-12, 15); Stem(to, x, at, x + q.Next(-5, 6), 760, 1, Color.FromArgb(43, 36, 64)); Side(to, x, at, r, p, keep, 60 + i, open); } });
    }
    static void Beside(Graphics g, Scene s, Hue p, int keep, double open)
    {
        float[][] all = { new[] { 28f, 634, 27 }, new[] { 84f, 664, 24 }, new[] { 362f, 660, 24 }, new[] { 412f, 630, 27 } }; int n = 60;
        Soft(g, s, new RectangleF(-30, 570, 500, 180), 2.2f, 2.2f, .4f, to => { foreach (float[] f in all) { Stem(to, f[0], f[1], f[0], 760, 1, Color.FromArgb(43, 36, 64)); Side(to, f[0], f[1], f[2], p, keep, n++, open); } });
    }
    static readonly float[][] low = { new[] { 36f, 694, 38 }, new[] { 110f, 684, 40 }, new[] { 184f, 698, 38 }, new[] { 258f, 688, 40 }, new[] { 332f, 698, 38 }, new[] { 404f, 684, 40 } };
    public override void Ground(Graphics g, Scene s)
    {
        if (s.Mode == 3) s = s.AsMacro(); string sky = Sky(s); Hue p = Now(s); Night(g, p, 738); Action<Bitmap, float, float> put = (b, x, y) => Art.Put(g, b, P(x, s), P(y, s));
        if (s.Mode == 0) { Far(g, s, p, 606, 21, .32f, s.Act == Act.Stop ? 0 : 7, s.Act == Act.Off || s.Act == Act.Seek ? 0 : 1); return; }
        if (s.Mode == 1)
        {
            if (sky == "gold fire") { Far(g, s, p, 640, 20, .3f, 7, 1); int n = 7; foreach (float[] f in low) { Stem(g, f[0], f[1], f[0], 745, 1.6f, stalk); Side(g, f[0], f[1], f[2], p, 7, n++, 1); } put(Foot(s, p, 670), 0, 670); return; }
            Beside(g, s, p, s.Act == Act.Stop ? 0 : 7, s.Act == Act.Off ? 0 : 1); if (s.Act == Act.Off || s.Act == Act.Stop) return;
            put(Glow(s, 300, 226, Ink.Mix(gold.Pet[1], gold.Band, .3)), X - 150, Top); if (sky != "gold ring") return;
            // The circle where the ring has to land, on the ends of the threads.
            Front(g, X, Y, 105, dusk, 1, 0, true); put(Foot(s, p, 690), 0, 690); Dot(g, Ink.Fade(p.Sky[0], .94), X, Y, Ripe); Threads(g, X, Y, 6, Ripe, 24, p, 1.1f, 1, 1); using (Pen n = new Pen(Ink.Gold, 2.4f)) g.DrawEllipse(n, Round(Ripe)); Dot(g, Color.FromArgb(147, 169, 130), X, Y, 6); return;
        }
        using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(0, Shore - 1, 440, 96), Color.Black, Color.Black, 90f) { InterpolationColors = new ColorBlend { Positions = new[] { 0, .25f, 1 }, Colors = s.Act == Act.Stop ? new[] { Hex(0x3a1530), Hex(0x1a0c1a), Hex(0x0b060c) } : new[] { Hex(0x2a1f45), Hex(0x130e22), Hex(0x080610) } } }) g.FillRectangle(b, 0, Shore, 440, 738 - Shore);
        if (sky != "water row")
        {
            // Others stand far away at the shore.
            Action<Graphics> far = to => { int i = 0; foreach (int x in new[] { 20, 66, 118, 322, 372, 420 }) { float y = Shore - 44 + i % 2 * 9; Stem(to, x, y, x, Shore, 1, Color.FromArgb(43, 36, 64)); Side(to, x, y, 19, violet, s.Act == Act.Stop ? 0 : 7, 60 + i++, 1); } };
            Soft(g, s, new RectangleF(-30, Shore - 90, 500, 90), 2.2f, 2.2f, .36f, far); Soft(g, s, new RectangleF(-30, Shore, 500, 90), 3, 1.6f, .2f, to => { to.TranslateTransform(0, 2 * Shore); to.ScaleTransform(1, -1); far(to); });
        }
        using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(-1, 0, 442, 1), Color.Black, Color.Black, 0f) { InterpolationColors = new ColorBlend { Positions = new[] { 0, .5f, 1 }, Colors = new[] { Ink.Fade(p.Band, .25), Ink.Fade(p.Band, .9), Ink.Fade(p.Band, .25) } } }) g.FillRectangle(b, 0, Shore - .5f, 440, 1);
    }
    public override void Setup(Graphics g, Scene s) { Night(g, dark, 738); Far(g, s, dark, 694, 23, .4f, 7, 1); Art.Put(g, Foot(s, dark, 664), 0, P(664, s)); }
    static RectangleF Round(float r) { return new RectangleF(X - r, Y - r, 2 * r, 2 * r); }

    // ---- What moves

    static readonly float[][] bed = { new[] { 44f, 622, 47, 40 }, new[] { 115f, 592, 53, 120 }, new[] { 187f, 628, 46, 182 }, new[] { 255f, 588, 50, 250 }, new[] { 326f, 624, 47, 322 }, new[] { 396f, 598, 50, 400 } };
    /// <summary>How much of the time is seen as left. After a gain the flowers open one after another, and not all at once.</summary>
    double seen = -1, seenAt; bool Opens(Scene s) { return s.Mode == 0 && !s.Still && s.Act != Act.Off && s.Act != Act.Seek && Math.Abs(seen - s.Level) > .004; }
    double Left(Scene s) { double past = s.Turn - seenAt; seenAt = s.Turn; if (seen < 0 || s.Still || past < 0 || past > 1 || seen > s.Level) return seen = s.Level; return seen = Math.Min(s.Level, seen + past * 1.3); }
    /// <summary>The first moments of quiet do not count, because a gain comes only every few seconds.</summary>
    static double Whole(double left) { return Math.Min(1, left / .93); }

    public override int Pace(Scene s)
    {
        if (s.Mode == 3) s = s.AsMacro(); if (s.Act == Act.Off || s.Act == Act.Done && s.Flash <= 0) return 0; if (Opens(s) || s.Act == Act.Ring || s.Act == Act.Fire) return 33; if (s.Act == Act.Stop) return s.Mode == 0 ? 50 : 100;
        return s.Act == Act.Seek ? 50 : s.Act == Act.Play || s.Act == Act.Tape ? 66 : s.Mode == 1 ? s.Flash > 0 ? 50 : 90 : s.Act == Act.Run && s.Level < .93 ? 60 : 100;
    }
    public override void Move(Canvas c, Scene s) { if (s.Mode == 3) s = s.AsMacro(); double now = s.Act == Act.Off || s.Act == Act.Done ? 0 : s.Turn; if (s.Mode == 0) Bed(c, s, now); else if (s.Mode == 1) Brew(c, s, now); else Pond(c, s, now); }

    /// <summary>Small lights that rise slowly.</summary>
    static void Motes(Canvas c, Scene s, double now, Color color, int n, float from, float to)
    {
        if (s.Still || s.Act == Act.Off) return; Bitmap b = Glow(s, 7, 7, Ink.Mix(color, Color.White, .3));
        for (int i = 0; i < n; i++) { double t = now * (.05 + .012 * (i % 4)) + i * .377; t -= Math.Floor(t); double x = 24 + (i * 157 + 61 * Math.Floor(now * (.05 + .012 * (i % 4)) + i * .377)) % 392 + 9 * Math.Sin(now * .7 + i * 2); Glide(c, b, (float)x, (float)(from + (to - from) * t), Math.Sin(Math.PI * t)); }
    }
    /// <summary>A light that wanders over the flowers while it looks for something.</summary>
    static void Wisp(Canvas c, Scene s, Color color, double x, double y) { c.Put(Glow(s, 64, 64, color), c.P((float)x - 32), c.P((float)y - 32), .75); Glide(c, Glow(s, 14, 14, Color.White), (float)x - 7, (float)y - 7); }

    static Bitmap Fallen(Scene s, Hue p, int turn)
    {
        return Art.Made("petal" + p.Name + turn, P(28, s), P(28, s), g => { g.ScaleTransform(s.K, s.K); g.TranslateTransform(14, 14); g.RotateTransform(turn * 22.5f); g.ScaleTransform(1.1f, 1.1f - .5f * (turn % 4 / 3f)); using (GraphicsPath a = Art.Shape("M -11 2 C -5 -5 5 -5 11 -1 C 6 -1 -2 0 -11 2 Z")) using (SolidBrush b = new SolidBrush(p.Pet[turn % 2])) g.FillPath(b, a); });
    }
    /// <summary>The petals of one flower on the ground.</summary>
    static Bitmap Floor(Scene s, Hue p, int i)
    {
        return Art.Made("floor" + p.Name + i, P(96, s), P(56, s), g =>
        {
            g.ScaleTransform(s.K, s.K); Random q = new Random(90 + i); using (GraphicsPath a = Art.Shape("M -11 2 C -5 -5 5 -5 11 -1 C 6 -1 -2 0 -11 2 Z")) for (int n = 0; n < 7; n++)
            { float deep = n / 6f; GraphicsState was = g.Save(); g.TranslateTransform(q.Next(14, 82), 8 + 38 * deep); g.RotateTransform(q.Next(-24, 25)); float z = .8f + .4f * deep; g.ScaleTransform(z, z * .62f); using (SolidBrush b = new SolidBrush(Ink.Mix(p.Pet[n % 2], p.Foot, .12))) g.FillPath(b, a); g.Restore(was); }
        });
    }
    /// <summary>A petal that falls down from a flower and turns. `t`: 0 to 1.</summary>
    static void Fall(Canvas c, Scene s, Hue p, double t, double x, double y, int n) { t -= Math.Floor(t); double turn = 3 + n * 5 + 9 * t; Glide(c, Fallen(s, p, ((int)turn % 16 + 16) % 16), (float)(x - 14 + 16 * Math.Sin(t * 7 + n) + 12 * t), (float)(y - 14 + (702 - y) * (t * .8 + t * t * .2)), Math.Min(1, Math.Min(t * 6, (1 - t) * 5))); }

    void Bed(Canvas c, Scene s, double now)
    {
        Hue p = Now(s), own = s.Act == Act.Pause ? p.To("pale", Ink.Mix(p.Sky[2], Color.FromArgb(160, 138, 191), .35), .42) : p; bool stop = s.Act == Act.Stop, seek = s.Act == Act.Seek, buds = seek || s.Act == Act.Off; double left = buds ? 1 : Whole(Left(s));
        if (stop) c.Put(Glow(s, 440, 226, Hex(0xd0264e)), 0, c.P(Top), s.Still ? .6 : .15 + .75 * s.Beat(5)); else if (s.Flash > 0) c.Put(Glow(s, 440, 226, p.Pet[3]), 0, c.P(Top), .38 * s.Flash * s.Flash);
        Drift(c, Mist(s, p.Band, false), 600, now * 4.5 + 20, 1); double wx = 220 + 200 * Math.Sin(now * .62), wy = 556 + 20 * Math.Sin(now * 1.37);
        for (int i = 0; i < 6; i++)
        {
            float x = bed[i][0], y = bed[i][1], r = bed[i][2] * (buds ? .86f : 1), root = bed[i][3], half = Wide(r) / 2, dx = (float)((stop ? .6 : 1.5) * Math.Sin(now * .75 + i * 1.1)); int seed = 7 + i;
            float edge = Math.Min(x, root) - 5; Glide(c, Art.Made("stem" + i, P(Math.Abs(x - root) + 10, s), P(740 - y, s), g => { g.ScaleTransform(s.K, s.K); Stem(g, x - edge, 0, root - edge, 745 - y, 1.7f, stalk); }), edge + dx, y);
            if (buds) { Bloom(c, s, own, r, seed, seek ? .5 * Clip(1.15 - Math.Abs(x - wx) / 90) : 0, x + dx, y); continue; }
            // Seven small flowers in each, and the last one of them fades away now.
            double keep = Clip(left * 6 - i) * 7; int n = Math.Min(6, (int)keep); double way = keep - n; if (way > .97 || way < .03) { Glide(c, Lily(s, own, r, seed, way > .5 ? n + 1 : n, 8), x + dx - half, y - half); continue; }
            int px = c.P(x + dx - half); Turn(c, Lily(s, own, r, seed, n, 8), px, Lily(s, own, r, seed, n + 1, 8), px, c.P(y - half), way);
        }
        Feet(c, s, p, 650); if (!buds) for (int i = 0; i < 6; i++) { double gone = 1 - Clip(left * 6 - i); if (gone > 0) c.Put(Floor(s, own, i), c.P(bed[i][0] - 48 + (i == 0 ? 8 : i == 5 ? -8 : 0)), c.P(680), gone * .92); }
        if (s.Act == Act.Run && left < 1 && !s.Still) { int i = Math.Min(5, (int)(left * 6)); double keep = (left * 6 - i) * 7, a = (-90 + (keep - 3) * 31) * Rad; for (int n = 0; n < 3; n++) Fall(c, s, own, now / 4.2 + n / 3.0, bed[i][0] + bed[i][2] * .7 * Math.Cos(a), bed[i][1] + bed[i][2] * .6 * Math.Sin(a), n); }
        if (stop) if (s.Still) c.Put(Fallen(s, own, 14), c.P(222), c.P(630)); else for (int n = 0; n < 2; n++) Fall(c, s, own, now / 5 + n * .5, n == 0 ? 236 : 90, 590, n + 1);
        Drift(c, Mist(s, p.Band, false), 624, -now * 3 + 300, .55); if (s.Act == Act.Pause) Drift(c, Mist(s, Hex(0xa08abf), true), 530, now * 6, 1);
        if (seek) Wisp(c, s, Ink.Mix(p.Pet[3], Color.White, .35), wx, wy); else if (!stop) Motes(c, s, now, p.Ant, 7, 690, 530);
    }

    // ---- Alchemy

    static float Level(double at) { return (float)(546 + 138 * Clip(at)); }
    static Bitmap Head(Scene s, Hue p, float r, double open, int curl, bool threads) { return Art.Made("front" + p.Name + r + " " + open + " " + curl + threads, P(228, s), P(High, s), g => { g.ScaleTransform(s.K, s.K); Front(g, 114, Y - Top, r, p, open, curl / 4.0, threads); }); }
    static Color Grade(Scene s) { return s.Grade == 'P' ? Color.FromArgb(255, 214, 120) : s.Grade == 'G' ? Ink.Good : Ink.Bad; }
    void Brew(Canvas c, Scene s, double now)
    {
        string sky = Sky(s); Hue p = Now(s); if (sky == "gold fire") { Fire(c, s, now); return; } if (sky == "gold ring") { Motes(c, s, now, p.Ant, 7, 700, 526); Land(c, s); return; }
        bool off = p == dark, stop = s.Act == Act.Stop, pill = sky == "gold pill"; Hue own = pill ? gold : off || stop ? dark : dusk;
        if (stop) c.Put(Glow(s, 300, 226, Hex(0xd0264e)), c.P(X - 150), c.P(Top), s.Still ? .6 : .2 + .7 * s.Beat(1.6)); else if (!off) c.Put(Glow(s, 300, 226, gold.Pet[3]), c.P(X - 150), c.P(Top), pill ? .35 + .2 * s.Beat(1.1) + .4 * s.Flash : .15 + .25 * s.Beat(1.6));
        Drift(c, Mist(s, p.Band, false), 612, now * 4.5 + 20, 1);
        // It breathes: its petals roll a little further, and back.
        double curl = off || stop ? 0 : 2 + 2 * Math.Sin(now * .9); int n = Math.Min(3, (int)curl), x = c.P(X - 114); float r = off || stop ? 90 : 105; double open = off || stop ? .5 : 1; Bitmap one = Head(s, own, r, open, n, !off && !stop); if (off || stop) c.Put(one, x, c.P(Top)); else Turn(c, one, x, Head(s, own, r, open, n + 1, true), x, c.P(Top), curl - n);
        Feet(c, s, p, 694); c.Put(Art.Made("heart" + sky, P(140, s), P(140, s), g =>
        {
            g.ScaleTransform(s.K, s.K); if (!pill) { Threads(g, 70, 70, 5, off || stop ? 34 : 56, off || stop ? 12 : 18, own, 1, .85, .7); Dot(g, Color.FromArgb(111, 127, 104), 70, 70, 5); return; }
            Threads(g, 70, 70, 14, 60, 18, p, 1.2f, 1, 1); using (GraphicsPath a = new GraphicsPath()) { a.AddEllipse(24, 24, 92, 92); using (PathGradientBrush b = new PathGradientBrush(a) { CenterColor = Color.FromArgb(215, 255, 170, 60), SurroundColors = new[] { Color.FromArgb(0, 255, 138, 42) } }) g.FillPath(b, a); }
            Dot(g, Color.FromArgb(90, 58, 29, 4), 70, 72, 21); using (GraphicsPath a = new GraphicsPath()) { a.AddEllipse(43, 41, 54, 54); using (PathGradientBrush b = new PathGradientBrush(a) { CenterPoint = At(63, 62), InterpolationColors = new ColorBlend { Positions = new[] { 0, .3f, .7f, 1 }, Colors = new[] { Hex(0x6d3c08), Hex(0xc47a18), Hex(0xffd884), Hex(0xfffbe6) } } }) g.FillEllipse(b, 51, 51, 38, 38); }
        }), c.P(X - 70), c.P(Y - 70));
        if (s.Act == Act.Seek) Wisp(c, s, gold.Pet[3], X + 84 * Math.Cos(now * 1.05), Y + 84 * Math.Sin(now * 1.05)); else if (!stop) Motes(c, s, now, gold.Ant, 9, 700, 526);
    }
    /// <summary>The white ring closes on the circle that is part of the ground.</summary>
    static void Land(Canvas c, Scene s)
    {
        Graphics g = c.G; if (s.Graded && s.Flash > 0 || s.Graded && s.Still) { Color own = Grade(s); c.Put(Art.Made("land" + own.ToArgb(), P(144, s), P(144, s), to => { to.ScaleTransform(s.K, s.K); for (int n = 0; n < 5; n++) using (Pen p = new Pen(Ink.Fade(own, .5 - .09 * n), 3)) to.DrawEllipse(p, 72 - Ripe - 2.6f * n, 72 - Ripe - 2.6f * n, 2 * (Ripe + 2.6f * n), 2 * (Ripe + 2.6f * n)); using (SolidBrush b = new SolidBrush(Ink.Fade(own, .16))) to.FillEllipse(b, 72 - Ripe, 72 - Ripe, 2 * Ripe, 2 * Ripe); }), c.P(X - 72), c.P(Y - 72), s.Still ? .8 : s.Flash); }
        if (s.Closing < 0) return; double near = 1 - Clip(s.Closing); float r = (float)(Ripe + 48 * (1 - near)); using (Pen p = new Pen(Ink.Fade(Color.White, .2 + .12 * near), 9)) g.DrawEllipse(p, Round(r)); using (Pen p = new Pen(Color.FromArgb(255, 250, 240), 4)) g.DrawEllipse(p, Round(r));
    }
    /// <summary>A flame over the lilies. It has to stay in the band of jade light.</summary>
    static void Fire(Canvas c, Scene s, double now)
    {
        int wide = c.P(440); if (s.Zone)
        {
            int a = c.P(Level(s.Top)), b = c.P(Level(s.Bottom)), soft = c.P(14); double strong = s.Inside ? .92 + .08 * s.Beat(1.6) : .6; Color line = Color.FromArgb(201, 255, 220);
            Bitmap band = Art.Made("band", wide, 64, g => { using (LinearGradientBrush f = new LinearGradientBrush(new Rectangle(0, -1, wide, 66), Color.Black, Color.Black, 90f) { InterpolationColors = new ColorBlend { Positions = new[] { 0, .5f, 1 }, Colors = new[] { Color.FromArgb(140, 127, 220, 166), Color.FromArgb(96, jade), Color.FromArgb(140, 127, 220, 166) } } }) g.FillRectangle(f, 0, 0, wide, 64); });
            Bitmap shine = Art.Made("shine", wide, 2 * soft, g => { using (LinearGradientBrush f = new LinearGradientBrush(new Rectangle(0, -1, wide, 2 * soft + 2), Color.Black, Color.Black, 90f) { InterpolationColors = new ColorBlend { Positions = new[] { 0, .5f, 1 }, Colors = new[] { Color.FromArgb(0, 95, 212, 154), Color.FromArgb(70, 95, 212, 154), Color.FromArgb(0, 95, 212, 154) } } }) g.FillRectangle(f, 0, 0, wide, 2 * soft); });
            c.Put(shine, new Rectangle(0, a - soft, wide, soft), new Rectangle(0, 0, wide, soft), strong); c.Put(shine, new Rectangle(0, b, wide, soft), new Rectangle(0, soft, wide, soft), strong); if (b > a) c.Put(band, new Rectangle(0, a, wide, b - a), new Rectangle(0, 0, wide, 64), strong);
            Bitmap thin = Art.Made("thin", wide, Math.Max(1, c.P(1.6f)), g => g.Clear(line)); c.Put(thin, 0, a - thin.Height / 2, strong); c.Put(thin, 0, b - thin.Height / 2, strong);
        }
        Drift(c, Mist(s, gold.Band, false), 640, now * 4.5 + 20, .8); Motes(c, s, now, gold.Ant, 6, 690, 540);
        if (s.Ball < 0) return; float y = Level(s.Ball); Color hot = s.Inside ? Color.FromArgb(255, 150, 45) : Color.FromArgb(255, 62, 70); c.Put(Glow(s, 96, 96, hot), c.P(X - 48), c.P(y - 48), s.Still ? .9 : .75 + .25 * Math.Sin(now * 9) * Math.Sin(now * 5.3)); double way = s.Still ? 4 : 4 + 2.6 * Math.Sin(now * 6.1) + 1.4 * Math.Sin(now * 9.7); int k = Math.Max(0, Math.Min(7, (int)way));
        Turn(c, Flame(s, hot, k), c.P(X - 24), Flame(s, hot, k + 1), c.P(X - 24), c.P(y - 34), way - k);
    }
    /// <summary>`lean`: 0 to the left, 4 straight, 8 to the right.</summary>
    static Bitmap Flame(Scene s, Color hot, int lean)
    {
        return Art.Made("flame" + hot.ToArgb() + lean, P(48, s), P(52, s), g =>
        {
            g.ScaleTransform(s.K, s.K); g.TranslateTransform(24, 34); float t = (lean - 4) * 1.3f; using (GraphicsPath p = new GraphicsPath()) using (SolidBrush b = new SolidBrush(hot))
            { p.AddBezier(t, -31, 4 + t * .5f, -20, 15, -14, 15, 0); p.AddArc(-15, -15, 30, 30, 0, 180); p.AddBezier(-15, 0, -15, -10, -5 + t * .5f, -16, t, -31); p.CloseFigure(); g.FillPath(b, p); }
            using (GraphicsPath p = new GraphicsPath()) using (SolidBrush b = new SolidBrush(Hex(0xfff3cf))) { p.AddBezier(t * .4f, -16, 2 + t * .2f, -10, 9.5f, -7, 9.5f, 1); p.AddArc(-9.5f, -8.5f, 19, 19, 0, 180); p.AddBezier(-9.5f, 1, -9.5f, -7, -2 + t * .2f, -10, t * .4f, -16); p.CloseFigure(); g.FillPath(b, p); }
        });
    }

    // ---- The macros

    /// <summary>The lilies of the rounds that are over or still come, and the same upside down.</summary>
    class Row { public string Key; public int Open; public Bitmap Up, Low; public void Drop() { Canvas.Forget(Up); Canvas.Forget(Low); Up = Low = null; Key = null; } }
    Row row, before; double changed;
    public override void Drop() { base.Drop(); foreach (Row r in new[] { row, before }) if (r != null) r.Drop(); row = before = null; seen = -1; }

    /// <summary>One lily for each round, up to ten. With more rounds each one is a tenth of all of them. Without an end each one is a round, and after ten they close and begin again.</summary>
    static int Many(Scene s) { return s.Rounds < 1 || s.Rounds > 10 ? 10 : s.Rounds; }
    static double Ready(Scene s) { int over = Math.Max(0, s.Round - 1); double now = Clip(s.Swept); return s.Rounds < 1 ? over % 10 + now : s.Rounds > 10 ? Math.Min(10, (over + now) * 10 / s.Rounds) : Math.Min(s.Rounds, over + now); }
    static void Place(int n, int i, out float x, out float y, out float r) { float gap = n < 2 ? 0 : Math.Min(78, 378f / (n - 1)); x = 220 + (i - (n - 1) / 2f) * gap; r = n < 2 ? 54 : Math.Max(27, Math.Min(42, gap * .62f)); y = n < 2 ? 594 : (i % 2 == 0 ? 588 : 600) + (r - 27) * .2f; }
    static readonly Hue faint = violet.To("faint", violet.Sky[2], .36);
    static Bitmap Tall(Scene s, Hue p, int n, int i, int step, out float x, out float y) { float r; Place(n, i, out x, out y, out r); return Lily(s, p, r, 7 + i, 7, step, Shore - y + 1); }
    static Row Lined(Scene s, int n, int open)
    {
        int high = P(Shore, s) - P(Top, s); Row w = new Row { Open = open, Key = n + " " + open + " " + s.K, Up = Canvas.New(P(440, s), high), Low = Canvas.New(P(440, s), high) };
        using (Graphics g = Graphics.FromImage(w.Up)) { g.SetClip(new Rectangle(0, 0, P(440, s), high)); foreach (int i in Enumerable.Range(0, n).Where(m => m != open).OrderBy(m => m < open)) { float x, y; Bitmap b = Tall(s, i < open ? violet : faint, n, i, i < open ? 8 : 0, out x, out y); Art.Put(g, b, P(x, s) - b.Width / 2, high - b.Height + 1); } }
        using (Graphics g = Graphics.FromImage(w.Low)) using (Bitmap b = new Bitmap(w.Up)) { b.RotateFlip(RotateFlipType.RotateNoneFlipY); Art.Put(g, b, 0, 0); } return w;
    }
    /// <summary>What the water shows. It moves a little, more so at the lower edge.</summary>
    static void Mirror(Canvas c, Bitmap low, int x, double now, double strong)
    {
        int top = c.P(Shore) + 1, part = Math.Max(2, c.P(3)), high = Math.Min(low.Height, c.P(738) - top);
        for (int y = 0; y < high; y += part) { double deep = y / c.K; int dx = (int)Math.Round(c.K * (.6 + deep * .02) * (Math.Sin(deep * .33 + now * 1.7) + .5 * Math.Sin(deep * .13 - now * 1.1))); c.Put(low, new Rectangle(x + dx, top + y, low.Width, Math.Min(part, high - y)), new Rectangle(0, y, low.Width, Math.Min(part, high - y)), strong); }
    }
    static void Rings(Canvas c, Scene s, float x, float wide, Color color, double now) { if (s.Act != Act.Off) for (int n = 0; n < 3; n++) { double t = s.Still ? (n + 1) / 4.0 : now * .3 + n / 3.0; t -= Math.Floor(t); float w = 5 + wide * (float)t; using (Pen p = new Pen(Ink.Fade(color, .75 * (1 - t)), .9f)) c.G.DrawEllipse(p, x - w, Shore + 2 - w * .13f, 2 * w, w * .26f); } }
    void Pond(Canvas c, Scene s, double now)
    {
        Hue p = Now(s); Feet(c, s, p, 684); bool tape = Tape(s), many = !tape && (s.Act == Act.Play || s.Act == Act.Seek); float x = 220, y = 594; int n = 1, i = 0; double open;
        if (many)
        {
            n = Many(s); double ready = Ready(s); i = Math.Min(n, (int)ready); open = ready - i; string key = n + " " + i + " " + s.K;
            if (row == null || row.Key != key) { if (before != null) before.Drop(); before = row;
                // They fade only when all of them close and begin again.
                if (before != null && (s.Still || before.Open < i || !before.Key.StartsWith(n + " ") || !before.Key.EndsWith(" " + s.K))) { before.Drop(); before = null; } row = Lined(s, n, i); changed = now; }
            double way = before == null ? 1 : Clip((now - changed) / .6); if (way >= 1 && before != null) { before.Drop(); before = null; }
            if (before != null) { Mirror(c, before.Low, 0, now, .42 * (1 - way)); Mirror(c, row.Low, 0, now, .42 * way); } else Mirror(c, row.Low, 0, now, .42);
            if (i < n) { float r; Place(n, i, out x, out y, out r); double strong = (s.Act == Act.Seek ? .3 : .6 + .15 * s.Beat(1.6)) * (s.Still ? 1 : Clip((now - changed) / .6)); float light = Math.Min(200, r * 4); c.Put(Glow(s, light, light, violet.Pet[1]), c.P(x - light / 2), c.P(Math.Max(Top, y - 14 - light / 2)), strong); }
            if (before != null) Turn(c, before.Up, 0, row.Up, 0, c.P(Top), way); else c.Put(row.Up, 0, c.P(Top));
        }
        else open = s.Act == Act.Off ? 0 : tape ? 1 - Math.Exp(-s.Ms / 30000.0) : 1;
        if (!many && s.Act != Act.Off) c.Put(Glow(s, 180, 164, s.Act == Act.Done ? violet.Pet[1] : body.Pet[1]), c.P(130), c.P(Top), s.Act == Act.Done ? .8 : s.Still ? .6 : s.Act == Act.Seek ? .25 : tape ? .45 + .4 * s.Beat(2) : .15 + .6 * s.Beat(1.6));
        if (i < n)
        {
            double at = Clip(open) * 8; int step = Math.Min(7, (int)at); at -= step; Hue own = many && step == 0 ? faint : p; bool stop = s.Act == Act.Stop; float r; Place(n, i, out x, out y, out r);
            Bitmap one = stop ? Lily(s, p, r, 7, 0, 8, Shore - y + 1) : Tall(s, own, n, i, step, out x, out y), two = stop ? one : Tall(s, p, n, i, step + 1, out x, out y); int left = c.P(x) - one.Width / 2, top = c.P(Shore) + 1 - one.Height; string name = own.Name + n + " " + i + " " + stop;
            if (stop || at < .03) Mirror(c, Low(name + step, one), left, now, .42); else { Mirror(c, Low(name + step, one), left, now, .42 * (1 - at)); Mirror(c, Low(name + (step + 1), two), left, now, .42 * at); }
            if (stop) c.Put(one, left, top); else Turn(c, one, left, two, left, top, at); Rings(c, s, x, Math.Max(22, r * .95f), p.Ant, now);
        }
        Drift(c, Mist(s, p.Band, false), 600, now * 4.5 + 20, .5); if (s.Act == Act.Seek) Wisp(c, s, p.Pet[3], 220 + 190 * Math.Sin(now * .62), 566 + 16 * Math.Sin(now * 1.37)); else if (s.Act != Act.Stop) Motes(c, s, now, p.Ant, 6, 640, 526);
    }

    // ---- The words, the small window and the parts

    public override void Say(Canvas c, Scene s) { Say(c, s, "", s.Color == Ink.Text ? Color.White : s.Color == Ink.Dim ? Ink.Mix(Ink.Dim, Color.White, .75) : s.Color, s.Alarm ? Ink.Bad : Hex(0xd6c8e2), Words.Width - 2); }

    public override void Bar(Graphics g, Scene s)
    {
        if (s.Mode == 3) s = s.AsMacro(); Hue p = Now(s); Night(g, p, 68); if (s.Mode != 2) return; using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(-1, 0, 92, 1), night, Ink.Fade(night, 0), 0f)) g.FillRectangle(b, 0, 42, 90, 14); using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(-1, 0, 92, 1), p.Band, Ink.Fade(p.Band, 0), 0f)) g.FillRectangle(b, 0, 41.5f, 90, 1);
    }
    public override void Tiny(Canvas c, Scene s)
    {
        if (s.Mode == 3) s = s.AsMacro(); string sky = Sky(s); Hue p = Now(s); Graphics g = c.G; const float C = 24; double now = s.Act == Act.Off ? 0 : s.Turn; if (s.Act == Act.Stop) c.Put(Glow(s, 48, 48, Hex(0xe02a54)), 0, 0, s.Still ? .7 : .2 + .8 * s.Beat(s.Mode == 0 ? 5 : 1.6)); else if (s.Flash > 0) c.Put(Glow(s, 48, 48, s.Graded ? Grade(s) : p.Pet[3]), 0, 0, .6 * s.Flash);
        if (s.Mode != 1)
        {
            bool water = s.Mode == 2, buds = s.Act == Act.Off || s.Act == Act.Seek; float r = water ? 14.5f : 15.5f, y = water ? 23 : 26, down = (water ? 38 : 48) - y, half = Wide(r) / 2; int x = c.P(C - half), top = c.P(y - half); Hue own = s.Act == Act.Pause ? p.To("pale", p.Sky[2], .4) : p; Bitmap one, two; double way; string low = "small" + own.Name;
            if (water || buds) { double open = 8 * (s.Act == Act.Off ? 0 : water && Tape(s) ? 1 - Math.Exp(-s.Ms / 30000.0) : s.Act == Act.Seek ? .25 + .25 * Math.Sin(now * 2.4) : s.Act == Act.Play ? Clip(s.Swept) : 1); int n = Math.Min(7, (int)open), keep = s.Act == Act.Stop ? 0 : 7; way = open - n; one = Lily(s, own, r, 8, keep, n, down); two = Lily(s, own, r, 8, keep, n + 1, down); low += keep + " " + (way < .5 ? n : n + 1); }
            else { double keep = s.Act == Act.Stop ? 0 : 7 * Whole(s.Level); int n = Math.Min(6, (int)keep); way = keep - n; one = Lily(s, own, r, 8, n, 8, down); two = Lily(s, own, r, 8, n + 1, 8, down); }
            if (water) c.Put(Low(low, way < .5 ? one : two), x, c.P(38), .4); Turn(c, one, x, two, x, top, way); return;
        }
        bool ring = sky == "gold ring", fire = sky == "gold fire", pill = sky == "gold pill", off = s.Act == Act.Off || s.Act == Act.Stop;
        if (fire)
        {
            if (s.Zone) { int a = c.P((float)(4 + 40 * s.Top)), b = c.P((float)(4 + 40 * s.Bottom)); using (SolidBrush f = new SolidBrush(Ink.Fade(jade, s.Inside ? .5 : .3))) using (Pen l = new Pen(Color.FromArgb(201, 255, 220), 1)) { g.FillRectangle(f, 1, a / s.K, 46, (b - a) / s.K); g.DrawLine(l, 1, a / s.K, 47, a / s.K); g.DrawLine(l, 1, b / s.K, 47, b / s.K); } }
            if (s.Ball >= 0) { float y = (float)(4 + 40 * s.Ball); Color hot = s.Inside ? Color.FromArgb(255, 150, 45) : Ink.Bad; Dot(g, Ink.Fade(hot, .3), C, y, 8); using (SolidBrush b = new SolidBrush(hot)) g.FillPolygon(b, new[] { At(C, y - 10), At(C + 4.2, y - 2), At(C - 4.2, y - 2) }); Dot(g, hot, C, y, 4.8f); Dot(g, Hex(0xfff3cf), C, y + .4f, 2.8f); } return;
        }
        c.Put(Art.Made("tiny" + sky, c.P(48), c.P(48), to =>
        {
            to.ScaleTransform(s.K, s.K); Front(to, C, C, off ? 20 : 22, off ? dark : pill ? gold : dusk, off ? .6 : 1, 0, false); if (ring) { Dot(to, gold.Sky[0], C, C, 10.5f); using (Pen l = new Pen(Ink.Gold, 1.5f)) to.DrawEllipse(l, C - 10.5f, C - 10.5f, 21, 21); }
            else if (pill) { Dot(to, Hex(0xc47a18), C, C, 6); Dot(to, Hex(0xffd884), C - .8f, C - .8f, 4.4f); Dot(to, Hex(0xfffbe6), C - 1.6f, C - 1.8f, 2); } else Dot(to, Color.FromArgb(111, 127, 104), C, C, 1.8f);
        }), 0, 0, s.Act == Act.Seek ? .6 + .4 * s.Beat(2) : 1);
        if (ring && s.Closing >= 0) using (Pen l = new Pen(Color.White, 1.8f)) { float r = (float)(10.5 + 10.5 * Clip(s.Closing)); g.DrawEllipse(l, C - r, C - r, 2 * r, 2 * r); }
    }
    public override void Sample(Graphics g, float x, float y, float r) { Front(g, x, y, r * 1.12f, body, 1, 0, false); }

    /// <summary>A small flower. When it is off, one petal is left, and another lies beside it.</summary>
    public override void Mark(Graphics g, float x, float y, float r, double on, Color c, Color off, double seen)
    {
        float k = r / 5.4f; c = Ink.Text;
        if (on < 1) using (Pen p = new Pen(Ink.Fade(off, seen * (1 - on)), 1.6f * k) { StartCap = LineCap.Round, EndCap = LineCap.Round }) { g.DrawLines(p, Leaf(x, y, 2, k)); Dot(g, Ink.Fade(off, seen * (1 - on)), x, y, 1.7f * k); g.DrawLine(p, x + 1.8f * k, y - 3.4f * k, x + 5 * k, y - 5.6f * k); }
        for (int n = 0; n < 5; n++) { double there = Clip(on * 5 - n); if (there > 0) using (Pen p = new Pen(Ink.Fade(c, seen * there), 2 * k) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLines(p, Leaf(x, y, n, k)); }
    }
    static PointF[] Leaf(float x, float y, int n, float k) { double a = n * 72 * Rad - Math.PI / 2; PointF m = At(x + 4 * k * Math.Cos(a - .36), y + 4 * k * Math.Sin(a - .36)), e = At(x + 5.6 * k * Math.Cos(a), y + 5.6 * k * Math.Sin(a)); return Bend(At(x, y), Lean(At(x, y), m, .67), Lean(e, m, .67), e, 6); }
    /// <summary>The color of a switch: that of what goes on, but quiet.</summary>
    static Color Quiet(Color c) { return c == Hex(0xff5c7c) ? Hex(0x7a3f8e) : c == Hex(0xa8c4ff) ? Hex(0x4a6cb4) : c == Ink.Jade ? Hex(0xa86c1c) : c == Ink.Violet ? Hex(0x77399f) : Hex(0x5f5075); }
    public override void Switch(Graphics g, float right, float y, float k, double at, Color c, bool lit, double seen)
    {
        float w = 37 * k, h = 19 * k, x = right - w + 9.5f * k + (float)at * (w - 19 * k), d = (6 + 1.3f * (float)at) * k; Color rim = lit ? Ink.Dim : Hex(0x67557f);
        using (GraphicsPath p = Ink.Box(new RectangleF(right - w, y - h / 2, w, h), h / 2)) using (SolidBrush b = new SolidBrush(Ink.Fade(Quiet(c), at * seen))) using (Pen l = new Pen(Ink.Mix(rim, Quiet(c), lit ? 0 : at), k)) { g.FillPath(b, p); g.DrawPath(l, p); } Dot(g, Ink.Fade(Ink.Mix(Hex(0x7d6a96), Ink.Text, at), seen), x, y, d);
    }
    public override void Slide(Graphics g, float x0, float x1, float x, float y, float k, Color c, bool on, bool focus)
    {
        using (Pen p = new Pen(Hex(0x3f3253), 2.4f * k) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(p, x0 + k, y, x1 - k, y); using (Pen p = new Pen(on ? c : Ink.Mix(Ink.Dim, Ink.Back, .3), 2.4f * k) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(p, x0 + k, y, x, y); Handle(g, x, y, k, c, on, focus);
    }
    /// <summary>A stroke that is thin at both ends, like a petal.</summary>
    public override void Under(Graphics g, float x, float wide, float y, float k, Color c, bool mode)
    {
        float m = y + 2.6f * k; using (GraphicsPath p = new GraphicsPath()) using (SolidBrush b = new SolidBrush(c)) { p.AddBezier(x, m, x + wide * .25f, m - 2.6f * k, x + wide * .75f, m - 2.6f * k, x + wide, m - .6f * k); p.AddBezier(x + wide, m - .6f * k, x + wide * .75f, m - .5f * k, x + wide * .25f, m, x, m + 1.5f * k); p.CloseFigure(); g.FillPath(b, p); }
    }
    /// <summary>The names reach from edge to edge, with the same room between them. The lamp stands behind each one.</summary>
    public override void Mode(Graphics g, int mode, string name, RectangleF r, float k, bool lit, bool over, int state, Color own, Color lamp)
    {
        float wide, x; using (Font f = Ink.Font(ModeSize * k)) { wide = Ink.Wide(g, name, f, 0); x = 0; Ink.Spaced(g, name, f, lit || over ? Ink.Text : Ink.Dim, x, Ink.Middle(f, 17 * k), 0, 0); }
        if (lit) Under(g, x, wide, 28.5f * k, k, own, true); if (state > 0) Lamp(g, x + wide + 8 * k, 17.5f * k, k, lamp);
    }
    /// <summary>It is filled, so that the letters of Windows stand on the same color.</summary>
    public override void Field(Graphics g, RectangleF r, float k, Color line, float thick, double fill, Color with)
    {
        using (GraphicsPath p = Box(r, k)) using (SolidBrush b = new SolidBrush(Ink.Paper)) using (SolidBrush more = new SolidBrush(Ink.Fade(with, fill))) using (Pen l = new Pen(line, thick * k)) { g.FillPath(b, p); if (fill > 0) g.FillPath(more, p); g.DrawPath(l, p); }
    }
    public override void Chosen(Graphics g, RectangleF r, float k, Color c, bool row)
    {
        if (row) { using (GraphicsPath p = Ink.Box(r, 6 * k)) using (SolidBrush b = new SolidBrush(Ink.Fade(c, .22))) g.FillPath(b, p); return; }
        using (GraphicsPath p = Box(r, k)) using (SolidBrush b = new SolidBrush(Ink.Fade(c, .1))) using (Pen l = new Pen(c, 1.2f * k)) { g.FillPath(b, p); g.DrawPath(l, p); }
    }
    public override GraphicsPath Button(RectangleF r, float k, bool right) { return Ink.Box(r, 10 * k); }
}
