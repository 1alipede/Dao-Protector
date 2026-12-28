using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

/// <summary>Drawn Blade: a sword lies across the window, in thin rain. It is bare right after a gain, and its scabbard slides back over it until the alert goes out. Cold steel for Physique, a slim sword with stars for Qi.
/// For alchemy a raw blade glows in the forge, and its round guard is the circle that the ring has to meet. For the macros a second sword in still water does what the first one did a moment ago.</summary>
class BladeLook : Look
{
    /// <summary>The swords rise to the right by 22 degrees. All parts are given along that line: `a` along it, `t` across it, and 0 is at x 220.</summary>
    const float Along = .927184f, Up = .374607f, Slope = .404026f, Mid = 220;
    /// <summary>The guard of the sword, and how far the scabbard slides. `Edge`: half of the blade.</summary>
    const float Guard = 104, Way = 212, Disc = 46;
    public BladeLook() : base("Blade")
    {
        Small = "font-blade.ttf"; Large = "font-blade-large.ttf"; Size = 1.1f; LargeSize = 1.1f; Corner = 3; Knob = 42;
        Edge = 22; TitleSize = 13; TitleGap = 2.6f; Modes = new[] { new RectangleF(22, 46, 94, 40), new RectangleF(120, 46, 80, 40), new RectangleF(204, 46, 70, 40), new RectangleF(274, 46, 60, 40) }; ModeSide = new float[4]; ModeSize = 15.4f;
        Stage = new RectangleF(0, 88, 440, 320); Words = new RectangleF(22, 110, 394, 102); WordSide = 0; WordSize = 57;
        Note = new RectangleF(97, 415, 321, 52); NoteSide = 1; NoteSize = 16.4f; TabSize = 14.6f;
        Facts = new[] { Step(22, 419, 88), Step(180, 357, 130), Step(328, 295, 110) };
        Start = new RectangleF(22, 668, 197, 46); Second = new RectangleF(221, 668, 197, 46);
    }
    static Spot Step(float x, float y, float wide) { return new Spot { NameX = x, ValueX = x, NameY = y, ValueY = y + 23, NameSize = 12.6f, ValueSize = 20, Area = new RectangleF(x - 1, y - 11, wide, 49) }; }

    public override void Colors()
    {
        Ink.Back = Hex(0x0b0d11); Ink.Panel = Hex(0x171c21); Ink.Line = Hex(0x343f47); Ink.Text = Hex(0xe4eaee); Ink.Dim = Hex(0x8c99a3); Ink.Jade = Hex(0xf0964e); Ink.Violet = Hex(0xb9c4d4); Ink.Foe = Hex(0xb8a4f2);
        Ink.Qi = Hex(0x5fb4c8); Ink.Physique = Hex(0xb4bfc7); Ink.Gold = Hex(0xf2a763); Ink.Good = Hex(0x8fc7a2); Ink.Bad = Hex(0xff7d63); Ink.Warn = Hex(0xe39a6a); Ink.Paper = Ink.Mix(Ink.Back, Ink.Text, .035);
    }
    public override Color Cult(bool cold) { return Hex(cold ? 0x8fd3e2 : 0xdfe6ea); }
    public override Color Deep(int mode) { return Hex(mode == 3 ? 0xa793e6 : mode == 2 ? 0xb7c2d0 : mode == 1 ? 0xe58a45 : Ink.Cold ? 0x8fd3e2 : 0xdfe6ea); }
    /// <summary>To stop a recording.</summary>
    public override Color Tape { get { return Hex(0xc8452f); } }
    public override Color Rest { get { return Hex(0xc3ccd2); } }

    // ---- What does not move

    /// <summary>Three colors of the sky from the top right to the blade, the ground below it, and the rain or the sparks.</summary>
    class Tone { public Color High, Low, Deep, Ground, Drop; }
    static Tone Of(string sky)
    {
        switch (sky.Split(' ')[0])
        {
            case "steel": return Make(0x46535d, 0x27313a, 0x1a2128, 0x0b0e12, 0xcfdbe3); case "qi": return Make(0x2f6472, 0x1a3b47, 0x11242d, 0x080e12, 0xbfeaf4); case "alarm": return Make(0x6d2f2b, 0x3c1d1f, 0x201316, 0x0e0a0c, 0xf0c4ba);
            case "rest": return Make(0x39434b, 0x222a31, 0x171c21, 0x0a0d10, 0xcfdbe3); case "idle": return Make(0x272e34, 0x191e23, 0x12161a, 0x0a0c0f, 0xcfdbe3); case "forge": return Make(0x6b3a20, 0x352016, 0x1a120f, 0x0d0a09, 0xffb46a);
            case "cold": return Make(0x302a27, 0x1e1b19, 0x141211, 0x0b0a09, 0xffb46a); default: return Make(0x434851, 0x23272d, 0x14171b, 0x090a0d, 0xdfe6f0);
        }
    }
    static Tone Make(int high, int low, int deep, int ground, int drop) { return new Tone { High = Hex(high), Low = Hex(low), Deep = Hex(deep), Ground = Hex(ground), Drop = Hex(drop) }; }
    public override string Sky(Scene s)
    {
        if (s.Mode == 3) s = s.AsMacro(); if (s.Mode == 0) return s.Act == Act.Off ? "idle" : s.Act == Act.Pause ? "rest" : s.Act == Act.Stop ? "alarm" : s.Cold ? "qi" : "steel";
        if (s.Mode == 1) return s.Act == Act.Off || s.Act == Act.Stop ? "cold" : s.Act == Act.Fire ? "forge fire" : s.Act == Act.Pill ? "forge pill" : "forge";
        return s.Act == Act.Off || s.Act == Act.Stop ? "echo idle" : "echo";
    }
    static float Middle(int mode) { return mode == 0 ? 266 : 244; }
    static string Kind(string sky) { return sky == "qi" ? "qi" : sky == "alarm" ? "red" : "steel"; }
    static int P(float n, Scene s) { return (int)Math.Round(n * s.K); }

    public override void Ground(Graphics g, Scene s)
    {
        if (s.Mode == 3) s = s.AsMacro(); string sky = Sky(s); float cy = Middle(s.Mode); Air(g, s, Of(sky), cy);
        if (s.Mode == 1) { Forge(g, s, sky); return; }
        if (s.Mode == 2)
        {
            // Still water below the blade.
            Soft(g, s, new RectangleF(0, 150, 440, 330), Hex(0x59636f), (x, y) => { float t = Across(x, y, cy); return .15 * Fall((t - 26) / 7) * (1 - Fall((t - 100) / 22)); });
            GraphicsState was = g.Save(); Turned(g, cy); using (Pen p = new Pen(Ink.Fade(Hex(0xdfe6f0), sky == "echo" ? .28 : .15), .9f)) g.DrawLine(p, -340, 25, 260, 25); g.Restore(was);
        }
        else Soft(g, s, new RectangleF(0, 150, 440, 270), Color.Black, (x, y) => { float a = Lengthwise(x, y, cy), t = Across(x, y, cy); return .72 * Fall((t - 4) / 8) * (1 - Fall((t - 31) / 9)) * (1 - Fall((a - 205) / 14)); });
        if (sky == "idle" || sky == "echo idle") { bool two = s.Mode == 2; if (two) { Echo(s, 0, .34f, (b, to, from) => Art.Put(g, b, to, from)); } Art.Put(g, Closed(s), 0, P(cy - 130, s), two ? .75f : .72f); return; }
        if (sky == "alarm") return;      // it lies in front of a light that beats
        Place(g, s, "sword-" + Kind(sky), -122, -120, 330, 200, cy);
        if (sky != "rest") return;
        // Tied, and every drop hangs still.
        Art.Put(g, Case(s, "steel", cy, 100, "scabbard-", -335, -22, 350, 178), casedAt.X, casedAt.Y); Place(g, s, "cord", 5, -82, 150, 138, cy);
        Random r = new Random(3); for (int n = 0; n < 62; n++) { float x = r.Next(440), y = r.Next(92, 340); double seen = .2 + r.NextDouble() * .2; if (y < Line(x, cy) - 26) using (SolidBrush b = new SolidBrush(Ink.Fade(Hex(0xcfdbe3), seen * (Words.Contains(x, y) && x < 230 ? .5 : 1)))) g.FillEllipse(b, x - 1, y - 1.9f, 2, 3.8f); }
    }
    /// <summary>Where the edge of the sky is.</summary>
    static float Line(float x, float cy) { return cy - (x - Mid) * Slope; }
    static float Lengthwise(float x, float y, float cy) { return (x - Mid) * Along - (y - cy) * Up; }
    static float Across(float x, float y, float cy) { return (x - Mid) * Up + (y - cy) * Along; }
    /// <summary>From 0 to 1 while `n` goes from about -2 to 2, softly.</summary>
    static double Fall(double n) { return 1 / (1 + Math.Exp(-1.7 * n)); }
    static double Bell(double n) { return Math.Exp(-n * n / 2); }
    static void Turned(Graphics g, float cy) { g.TranslateTransform(Mid, cy); g.RotateTransform(-22); }
    static Bitmap Part(Scene s, string name, float w, float h) { return Art.Picture("blade-" + name + ".png", P(w, s), P(h, s)); }
    static void Place(Graphics g, Scene s, string name, float x, float y, float w, float h, float cy, float strong = 1) { Art.Put(g, Part(s, name, w, h), P(Mid + x, s), P(cy + y, s), strong); }

    /// <summary>The sky and the dark below the blade, with a little noise, so that no steps can be seen in it.</summary>
    static void Air(Graphics g, Scene s, Tone of, float cy)
    {
        int w = P(440, s), h = P(480, s); float k = s.K, high = cy + 89; int[] row = new int[w]; uint noise = 77;
        double[][] c = { Rgb(of.High), Rgb(of.Low), Rgb(of.Deep), Rgb(of.Ground), Rgb(Ink.Back) };
        using (Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppRgb))
        {
            BitmapData d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
            for (int y = 0; y < h; y++)
            {
                float py = (y + .5f) / k; double dark = Math.Max(0, Math.Min(1, (py - 360) / 110)); dark = dark * dark * (3 - 2 * dark);
                for (int x = 0; x < w; x++)
                {
                    float px = (x + .5f) / k; double t = Math.Max(0, Math.Min(1, ((1 - px / 440) * .7 + py / high) / 1.49)), below = Math.Max(0, Math.Min(1, (py - Line(px, cy)) * k + .5)); int all = 0;
                    noise = noise * 1664525 + 1013904223; double grain = (noise >> 8 & 1023) / 1023.0;
                    for (int n = 0; n < 3; n++)
                    {
                        double up = t < .55 ? c[0][n] + (c[1][n] - c[0][n]) * t / .55 : c[1][n] + (c[2][n] - c[1][n]) * (t - .55) / .45, low = c[3][n] + (c[4][n] - c[3][n]) * dark;
                        all = all << 8 | (int)(up + (low - up) * below + grain);
                    }
                    row[x] = all;
                }
                Marshal.Copy(row, 0, d.Scan0 + y * d.Stride, w);
            }
            b.UnlockBits(d); Art.Put(g, b, 0, 0);
        }
    }
    static double[] Rgb(Color c) { return new double[] { c.R, c.G, c.B }; }
    /// <summary>A light or a shadow in one color. `how`: how strong it is at each place of the window.</summary>
    static void Soft(Graphics g, Scene s, RectangleF r, Color c, Func<float, float, double> how) { using (Bitmap b = Glow(P(r.Width, s), P(r.Height, s), s.K, c, (x, y) => how(x + r.X, y + r.Y))) Art.Put(g, b, P(r.X, s), P(r.Y, s)); }
    static Bitmap Glow(int w, int h, float k, Color c, Func<float, float, double> how)
    {
        Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppPArgb); BitmapData d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb); int[] row = new int[w]; uint noise = 5;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++) { noise = noise * 1664525 + 1013904223; int a = (int)Math.Max(0, Math.Min(255, 255 * how((x + .5f) / k, (y + .5f) / k) + (noise >> 8 & 1023) / 1024.0)); row[x] = a << 24 | c.R * a / 255 << 16 | c.G * a / 255 << 8 | c.B * a / 255; }
            Marshal.Copy(row, 0, d.Scan0 + y * d.Stride, w);
        }
        b.UnlockBits(d); return b;
    }
    /// <summary>The same as a picture that is kept.</summary>
    static Bitmap Kept(string key, Scene s, float w, float h, Color c, Func<float, float, double> how) { return Art.Made("blade " + key + c.ToArgb(), P(w, s), P(h, s), g => { using (Bitmap b = Glow(P(w, s), P(h, s), s.K, c, how)) Art.Put(g, b, 0, 0); }); }

    /// <summary>The raw blade over the whole width: it glows, it has the fire on it, or it is cold. The round guard lies on it.</summary>
    static void Forge(Graphics g, Scene s, string sky)
    {
        float cy = Middle(1); bool cold = sky == "cold", fire = sky == "forge fire"; PointF at = Core;
        if (!cold) Soft(g, s, new RectangleF(0, 100, 440, 330), Hex(0xe8641f), (x, y) => { float a = Lengthwise(x, y, cy), t = Across(x, y, cy); double under = (fire ? .26 : .46) * Fall((t + 2) / 9) * (1 - Fall((t - 30) / 10)) * (1 - Fall((a - 205) / 12)), far = Math.Sqrt((x - at.X) * (x - at.X) + (y - at.Y) * (y - at.Y) * 1.5) / 160; return Math.Max(under, fire ? 0 : under * .6 + .42 * Math.Pow(Math.Max(0, 1 - far), 1.7)); });
        Soft(g, s, new RectangleF(0, 130, 440, 290), Color.Black, (x, y) => { float a = Lengthwise(x, y, cy), t = Across(x, y, cy); return .7 * Fall((t - 14) / 7) * (1 - Fall((t - 34) / 9)) * (1 - Fall((a - 190) / 14)); });
        GraphicsState was = g.Save(); Turned(g, cy);
        foreach (bool low in new[] { false, true }) using (GraphicsPath p = Glyph.Shape(low ? "M -330 0 L 216 3 C 196 9 176 15 150 15 L -330 15 Z" : "M -330 -15 L 150 -15 C 176 -14 200 -8 216 3 L -330 0 Z")) using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(-331, -20, 548, 40), Color.Black, Color.Black, 0f))
        {
            int[] c = cold ? low ? new[] { 0x1a1a1b, 0x312f2d, 0x242221 } : new[] { 0x2f2f30, 0x5b5956, 0x454341 } : fire ? low ? new[] { 0x20272c, 0x3a444b, 0x262b2f, 0x48190f, 0x8a2b12 } : new[] { 0x59636b, 0x7b868e, 0x4e555b, 0x7a3524, 0xd4501f } : low ? new[] { 0x1a1412, 0x43160f, 0x9c3214, 0xe8812c, 0xcc5a1e, 0x8a2b12 } : new[] { 0x2c211d, 0x6b2417, 0xd4501f, 0xffb04e, 0xff8a35, 0xc8431c };
            b.InterpolationColors = new ColorBlend { Colors = Array.ConvertAll(c, Hex), Positions = cold ? new[] { 0, .5f, 1 } : fire ? new[] { 0, .4f, .62f, .86f, 1 } : new[] { 0, .3f, .52f, .72f, .86f, 1 } }; g.FillPath(b, p);
        }
        using (GraphicsPath p = Glyph.Shape("M -330 -15 L 150 -15 C 176 -14 200 -8 216 3")) using (Pen l = new Pen(Ink.Fade(Hex(cold ? 0x77726d : fire ? 0xaab4ba : 0xffd9a0), cold ? .6 : .9), 1.4f)) g.DrawPath(l, p);
        g.Restore(was); if (!fire) Place(g, s, cold ? "guard-cold" : sky == "forge pill" ? "guard-pill" : "guard-hot", 16, -113, 152, 152, cy);
    }
    /// <summary>The middle of the round guard.</summary>
    static readonly PointF Core = new PointF(Mid + 92, 244 - 37);

    /// <summary>The settings: only the scabbard, nobody holds the sword.</summary>
    public override void Setup(Graphics g, Scene s)
    {
        const float cy = 776, m = 190; Soft(g, s, new RectangleF(0, 640, 440, 98), Color.Black, (x, y) => { float a = Lengthwise(x, y, cy), t = Across(x, y, cy); return .6 * Fall((t - 8) / 8) * (1 - Fall((t - 34) / 9)) * (1 - Fall((a - m) / 8)); });
        Art.Put(g, Case(s, "steel", cy, m, "scabbard-", -335, -22, 350, 178), casedAt.X, casedAt.Y, .4f);
        GraphicsState was = g.Save(); Turned(g, cy); using (SolidBrush b = new SolidBrush(Hex(0x06080b))) using (Pen p = new Pen(Hex(0x67727b), 1)) { g.FillEllipse(b, m - 4, -18, 8, 36); g.DrawEllipse(p, m - 4, -18, 8, 36); } g.Restore(was);
    }

    // ---- The parts that slide

    /// <summary>The scabbard so far along the blade that its mouth is at `m`. It goes in parts of a pixel, so it slides without a jump. `casedAt`: where it belongs.</summary>
    Point casedAt;
    Bitmap Case(Scene s, string kind, float cy, double m, string name, float x0, float y0, float w, float h, float strong = 1)
    {
        double x = Math.Round((Mid + m * Along + x0) * s.K * 2) / 2, far = (x / s.K - x0 - Mid) * Slope, y = Math.Round((cy - far + y0) * s.K * 4) / 4;
        int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y), fx = (int)((x - ix) * 2), fy = (int)((y - iy) * 4); casedAt = new Point(ix, iy);
        return Art.Made("blade " + name + kind + strong + " " + fx + fy, P(w, s) + 2, P(h, s) + 2, g => { Bitmap b = Art.Picture("blade-" + name + kind + ".png", (int)(2 * w), (int)(2 * h)); g.InterpolationMode = InterpolationMode.HighQualityBicubic; using (ImageAttributes all = new ImageAttributes()) { all.SetColorMatrix(new ColorMatrix { Matrix33 = strong }); float l = fx / 2f, t = fy / 4f; g.DrawImage(b, new[] { new PointF(l, t), new PointF(l + w * s.K, t), new PointF(l, t + h * s.K) }, new RectangleF(0, 0, b.Width, b.Height), GraphicsUnit.Pixel, all); } });
    }
    /// <summary>The sword in its scabbard, with the tassel, as one picture: it lies from 130 above its middle.</summary>
    Bitmap Closed(Scene s)
    {
        return Art.Made("blade closed", P(440, s), P(260, s), g => { Place(g, s, "sword-steel", -122, -120, 330, 200, 130); Art.Put(g, Case(s, "steel", 130, 100, "scabbard-", -335, -22, 350, 178), casedAt.X, casedAt.Y); PointF t = Knob0(false, 130); Art.Put(g, Tassel(s, false, 0), P(t.X - 28, s), P(t.Y, s)); });
    }
    /// <summary>The second sword in the water. `put`: gets each part and its place.</summary>
    void Echo(Scene s, double bare, float strong, Action<Bitmap, Rectangle, Rectangle> put)
    {
        float cy = Middle(2); double m = 100 - Way * bare; Bitmap b = Art.Made("blade echo" + strong, P(340, s), P(206, s), g => Art.Put(g, Part(s, "echo-sword", 340, 206), 0, 0, strong)); int left = P(Mid - 142, s), cut = Math.Max(0, P((float)(Mid + (m - 40) * Along + 53 * Up), s) - left);
        if (cut < b.Width) put(b, new Rectangle(left + cut, P(cy - 72, s), b.Width - cut, b.Height), new Rectangle(cut, 0, b.Width - cut, b.Height)); b = Case(s, "", cy, m, "echo-scabbard", -400, 24, 394, 220, strong); put(b, new Rectangle(casedAt, b.Size), new Rectangle(Point.Empty, b.Size));
    }
    /// <summary>Where the tassel hangs.</summary>
    static PointF Knob0(bool slim, float cy) { float d = slim ? 108 : 110; d += Guard; return new PointF(Mid + d * Along, cy - d * Up); }
    /// <summary>The tassel in one of 17 places of its swing, -8 to 8. Its picture is 56 by 96, and it hangs at 28, 0.</summary>
    static Bitmap Tassel(Scene s, bool slim, int swing)
    {
        return Art.Made("blade tassel" + slim + swing, P(56, s), P(96, s), g =>
        {
            g.ScaleTransform(s.K, s.K); float a = swing * .3f, b = swing * .95f; Random r = new Random(3); using (Pen p = new Pen(Hex(0xa9b9c4), 1.6f)) g.DrawBezier(p, 28, 4, 31 + a * .4f, 16, 25 + a * .8f, 22, 27 + a, 34);
            using (SolidBrush k = new SolidBrush(Hex(0xc4d0d8))) g.FillPolygon(k, new[] { new PointF(23 + a, 34), new PointF(31 + a, 34), new PointF(32.5f + a * 1.2f, 41), new PointF(21.5f + a * 1.2f, 41) });
            using (LinearGradientBrush silk = new LinearGradientBrush(new RectangleF(0, 40, 56, 50), Hex(slim ? 0x8fdcea : 0x8da2b0), Hex(slim ? 0x2c6675 : 0x3d4e5a), 90f)) using (Pen p = new Pen(silk, 1.5f))
                for (int n = 0; n < 13; n++) { float f = (n - 6) / 6f, one = (float)r.NextDouble() * 3 - 1.5f, two = (float)r.NextDouble() * 10 - 5; g.DrawBezier(p, 27 + a * 1.2f + f * 4, 41, 27 + a * 1.4f + f * 6, 56, 26 + b * .75f + f * 7 + one, 68, 26 + b + f * 7.5f, 82 + two); }
        });
    }
    static void Hang(Canvas c, Scene s, bool slim, float cy) { PointF t = Knob0(slim, cy); int swing = s.Still ? 0 : (int)Math.Round(4.6 * Math.Sin(s.Turn * 1.15) + 2.6 * Math.Sin(s.Turn * .53 + 1)); c.Put(Tassel(s, slim, swing), c.P(t.X - 28), c.P(t.Y)); }

    /// <summary>The light along the bare blade. It begins at the mouth of the scabbard and goes with it, and it ends below the guard.</summary>
    static void Shine(Canvas c, Scene s, bool slim, float cy, double m, double strong)
    {
        const float W = 236, H = 150, X = 16, Y = 122; Color color = slim ? Color.FromArgb(94, 212, 236) : Color.White;
        Bitmap b = Kept("shine" + slim, s, W, H, color, (x, y) =>
        {
            float a = (x - X) * Along - (y - Y) * Up, t = (x - X) * Up + (y - Y) * Along; double from = Math.Max(0, Math.Min(1, (a - 2) / 20)), edge;
            if (!slim) { edge = t + 13.4; return from * (edge > 0 ? .0 : .5 * Math.Exp(edge / 4.2)); }
            edge = Math.Abs(t); double beside = Math.Max(0, Math.Min(1, edge - 8.4)); return from * (.1 * (1 - beside) + beside * .62 * Math.Exp(-Math.Max(0, edge - 9.4) / 6.5));
        });
        int at = c.P((float)(Mid + m * Along - X)), wide = Math.Min(b.Width, c.P(Mid + (Guard - 1) * Along) - at); if (wide > 0) c.Put(b, new Rectangle(at, c.P((float)(cy - m * Up - Y)), wide, b.Height), new Rectangle(0, 0, wide, b.Height), strong);
    }
    /// <summary>A gleam that lies on the edge, `a` along the sword.</summary>
    static void Gleam(Canvas c, Scene s, Color color, float cy, double a, double t, double strong, bool large = false)
    {
        float w = large ? 150 : 96, h = large ? 74 : 52; Bitmap b = Kept("gleam" + large, s, w, h, color, (x, y) => { float l = (x - w / 2) * Along - (y - h / 2) * Up, q = (x - w / 2) * Up + (y - h / 2) * Along; return Math.Min(1, .95 * Bell(l / (large ? 24 : 14)) * Bell(q / 1.5) + .4 * Bell(l / (large ? 20 : 12)) * Bell(q / 6)); });
        c.Put(b, c.P((float)(Mid + a * Along + t * Up)) - b.Width / 2, c.P((float)(cy - a * Up + t * Along)) - b.Height / 2, strong);
    }
    /// <summary>A round light.</summary>
    static void Halo(Canvas c, Scene s, Color color, float x, float y, float r, double strong) { Bitmap b = Kept("halo" + r, s, 2 * r, 2 * r, color, (px, py) => .8 * Math.Pow(Math.Max(0, 1 - Math.Sqrt((px - r) * (px - r) + (py - r) * (py - r)) / r), 1.8)); c.Put(b, c.P(x - r), c.P(y - r), strong); }

    /// <summary>What falls or flies: where it begins, how fast it is, how long and how bright.</summary>
    struct Drop0 { public float X, Phase, Speed; public int Long; public double Seen; }
    static readonly Drop0[] drops = Some(3, 96), sparks = Some(8, 40);
    static Drop0[] Some(int seed, int many) { Random r = new Random(seed); Drop0[] all = new Drop0[many]; for (int n = 0; n < many; n++) all[n] = new Drop0 { X = (n + (float)r.NextDouble()) / many, Phase = (float)r.NextDouble() * 1000, Speed = .8f + .5f * (float)r.NextDouble(), Long = r.Next(3), Seen = .3 + .7 * r.NextDouble() }; return all; }
    /// <summary>Thin rain that ends on the blade. `wild`: how much of an alarm it is.</summary>
    static void Rain(Canvas c, Scene s, Color color, float cy, int many, double seen, bool wild)
    {
        for (int n = 0; n < many; n++)
        {
            Drop0 d = drops[n * 37 % drops.Length]; float l = (wild ? 34 : 16) + (wild ? 18 : 12) * d.Long, x0 = d.X * 470, fast = (wild ? 250 : 96) * d.Speed, end = Line(x0 - 30, cy), all = end - 60 + l;
            float way = (float)((s.Turn * fast + d.Phase) % (all + 30)), bottom = 60 + way, x = x0 - way * .2f, stop = Line(x, cy) - 13; if (bottom - l > stop) continue;
            double strong = seen * d.Seen * Math.Max(0, Math.Min(1, (bottom - 92) / 46)); if (strong < .02) continue;
            Bitmap b = Art.Made("blade drop" + (int)l + color.ToArgb(), P(l * .2f + 3, s), P(l, s), g => { g.ScaleTransform(s.K, s.K); using (LinearGradientBrush fade = new LinearGradientBrush(new RectangleF(0, -1, l, l + 2), Ink.Fade(color, .1), color, 90f)) using (Pen p = new Pen(fade, wild ? 1.1f : .85f)) g.DrawLine(p, l * .2f + 1.5f, 0, 1.5f, l); });
            int high = c.P(Math.Min(bottom, stop)) - c.P(bottom - l); high = Math.Min(high, b.Height); if (high > 0) c.Put(b, new Rectangle(c.P(x), c.P(bottom - l), b.Width, high), new Rectangle(0, 0, b.Width, high), strong);
        }
    }
    static readonly Color[] hot = { Hex(0xffd08a), Hex(0xff9a4a), Hex(0xff7a30) };
    /// <summary>Sparks that rise from the blade and die.</summary>
    static void Sparks(Canvas c, Scene s, float cy, int many, double seen)
    {
        for (int n = 0; n < many; n++)
        {
            Drop0 d = sparks[n * 11 % sparks.Length]; float far = 70 + 60 * d.Long + 20 * d.Speed, way = (float)((s.Turn * 34 * d.Speed + d.Phase) % far), h = way / far, x = 95 + 335 * d.X + way * .42f + 3 * (float)Math.Sin(s.Turn * 1.7 + n), y = Line(95 + 335 * d.X, cy) - 17 - way;
            double strong = seen * (1 - h) * Math.Min(1, h * 9) * Math.Max(0, Math.Min(1, (y - 90) / 24)) * (x < 240 && y < 215 ? Math.Max(0, 1 - (215 - y) / 16) : 1); if (strong < .03) continue; int long0 = n % 3; float l = 4 + 3 * long0;
            c.Put(Art.Made("blade spark" + n % 3, P(l * .45f + 4, s), P(l + 3, s), g => { g.ScaleTransform(s.K, s.K); using (Pen p = new Pen(hot[long0], 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(p, 1.5f, l + 1.5f, l * .45f + 1.5f, 1.5f); }), c.P(x), c.P(y - l), strong);
        }
    }

    // ---- What moves

    /// <summary>How much of the first blade and of the second one is bare. They follow what happens softly. The small window has its own.</summary>
    class Hand { public double One, Two, At = -99; public int Mode = -1; }
    readonly Hand large = new Hand(), little = new Hand();
    static void Follow(Hand h, Scene s)
    {
        double one = 0, two = 0; double back = s.Flash * s.Flash * (3 - 2 * s.Flash);
        if (s.Mode == 0) one = s.Act == Act.Run ? .045 + .955 * s.Level : s.Act == Act.Off || s.Act == Act.Pause ? 0 : .045;
        else if (s.Act == Act.Done || s.Act == Act.Tape) one = two = 1; else if (s.Act == Act.Play) { one = Math.Max(.03 + .97 * s.Swept, back); two = Math.Max(.03 + .97 * Math.Max(0, s.Swept - .13), Math.Min(1, 1.6 * back)); }
        double past = s.Turn - h.At; if (s.Still || h.Mode != s.Mode || past < 0 || past > .6) { h.One = one; h.Two = two; } else { double part = 1 - Math.Exp(-9 * past); h.One += (one - h.One) * part; h.Two += (two - h.Two) * part; } h.At = s.Turn; h.Mode = s.Mode;
    }
    public override void Drop() { base.Drop(); large.Mode = little.Mode = -1; }
    public override int Pace(Scene s) { if (s.Mode == 3) s = s.AsMacro(); return s.Act == Act.Off ? 0 : s.Act == Act.Ring || s.Act == Act.Fire ? 33 : s.Mini && s.Act != Act.Seek && s.Act != Act.Stop && s.Flash <= 0 ? 100 : s.Act == Act.Pause ? 90 : 50; }

    public override void Move(Canvas c, Scene s)
    {
        if (s.Mode == 3) s = s.AsMacro(); string sky = Sky(s); Tone air = Of(sky); float cy = Middle(s.Mode); Follow(large, s); if (s.Mode == 1) { Brew(c, s, sky); return; }
        if (s.Act == Act.Off) return; double m = 100 - Way * large.One; bool slim = sky == "qi";
        if (s.Mode == 2)
        {
            if (s.Act == Act.Stop) { Halo(c, s, Ink.Warn, Mid + 100 * Along, cy - 100 * Up, 80, .25 + .4 * s.Beat(1.6)); return; }
            Rain(c, s, air.Drop, cy, 34, .26, false);
            if (s.Act == Act.Tape)
            {
                // The one that is drawn now is not there yet: its outline gets brighter with each second of a minute.
                Bitmap line = Part(s, "echo-line", 420, 244); double part = s.Ms % 60000 / 60000.0; int x = c.P(Mid - 222), y = c.P(cy - 72), cut = line.Width - (int)(line.Width * part); c.Put(line, x, y, .3 + .12 * s.Beat(2)); c.Put(line, new Rectangle(x + cut, y, line.Width - cut, line.Height), new Rectangle(cut, 0, line.Width - cut, line.Height), .9);
            }
            else Echo(s, large.Two, .62f, (part, to, from) => c.Put(part, to, from));
        }
        else if (s.Act == Act.Stop)
        {
            double beat = s.Beat(5); float x = Mid + 95 * Along, y = cy - 95 * Up; Rain(c, s, air.Drop, cy, 90, .46, true); Halo(c, s, Hex(0xff4a2c), x, y, 128, .45 + .5 * beat); c.Put(Part(s, "sword-red", 152, 130), c.P(Mid + 56), c.P(cy - 120));
            Bitmap red = Case(s, "red", cy, m, "scabbard-", -335, -22, 350, 178); c.Put(red, casedAt.X, casedAt.Y); Halo(c, s, Hex(0xff6a4a), x, y, 34, .25 + .55 * beat); Hang(c, s, false, cy); return;
        }
        else if (s.Act == Act.Pause)
        {
            Hang(c, s, false, cy); if (s.Level >= .999) return; Turned(c.G, cy);
            // What is left of the pause, as a line on the scabbard.
            const float From = -232, To = -8; using (Pen p = new Pen(Ink.Fade(Ink.Warn, .22), 1.6f)) c.G.DrawLine(p, From, -17, To, -17); using (Pen p = new Pen(Ink.Warn, 1.8f)) c.G.DrawLine(p, From, -17, From + (To - From) * (float)s.Level, -17);
            c.G.ResetTransform(); return;
        }
        else Rain(c, s, air.Drop, cy, 60, slim ? .32 : .3, false);
        if (large.One > .02) Shine(c, s, slim, cy, m, (slim ? .72 : .6) + .28 * s.Flash);
        Bitmap b = Case(s, slim ? "qi" : "steel", cy, m, "scabbard-", -335, -22, 350, 178); c.Put(b, casedAt.X, casedAt.Y); Hang(c, s, slim, cy); float edge = slim ? -9.5f : -12.5f;
        if (s.Act == Act.Seek) { double way = s.Turn * .5 % 1; Gleam(c, s, Color.White, cy, -250 + 335 * way, -16.5, .75 * Math.Sin(Math.PI * way), true); }
        else if (s.Flash > 0 && s.Act != Act.Tape) { double way = 1 - s.Flash, from = m + 8; if (Guard - from > 20) Gleam(c, s, Color.White, cy, from + (Guard - 12 - from) * way, edge, Math.Sin(Math.PI * Math.Min(1, way * 1.05 + .02)) * .95); }
        else if (s.Act == Act.Done) { double way = s.Turn * .22 % 1; Gleam(c, s, Color.White, cy, m + 8 + (Guard - 20 - m) * way, edge, .8 * Math.Sin(Math.PI * way)); }
    }
    static RectangleF Round(float r) { return new RectangleF(Core.X - r, Core.Y - r, 2 * r, 2 * r); }
    /// <summary>The forge.</summary>
    static void Brew(Canvas c, Scene s, string sky)
    {
        float cy = Middle(1); if (s.Act == Act.Off) return;
        if (s.Act == Act.Stop) { Halo(c, s, Ink.Bad, Core.X, Core.Y, 74, .15 + .5 * s.Beat(1.6)); return; }
        Sparks(c, s, cy, s.Act == Act.Seek ? 20 : 40, s.Act == Act.Seek ? .7 : 1); if (s.Act == Act.Fire) { Fire(c, s, cy); return; }
        if (s.Act == Act.Seek && !s.Graded) { double way = s.Turn * .45 % 1; Gleam(c, s, Hex(0xfff0d0), cy, -245 + 255 * way, -14.5, .8 * Math.Sin(Math.PI * way), true); }
        if (s.Act == Act.Pill && !s.Still) Halo(c, s, Hex(0xffcf7d), Core.X, Core.Y, 84, .1 + .22 * s.Beat(1.4));
        // The answer to a ring is a light around the guard, in the color of its grade.
        if (s.Flash > 0) { Bitmap b = Kept("rim", s, 176, 176, s.Mood, (x, y) => { double r = Math.Sqrt((x - 88) * (x - 88) + (y - 88) * (y - 88)); return r < Disc ? .5 * Math.Exp(-(Disc - r) / 3) : .95 * Math.Exp(-(r - Disc) / 11) * Math.Max(0, Math.Min(1, (88 - r) / 12)); }); c.Put(b, c.P(Core.X - 88), c.P(Core.Y - 88), s.Flash); }
        if (s.Act != Act.Ring || s.Closing < 0) return; float far = (float)(Disc + 34 * Math.Min(1, s.Closing));
        using (Pen p = new Pen(Ink.Fade(Hex(0xff9a45), .16), 13)) c.G.DrawEllipse(p, Round(far)); using (Pen p = new Pen(Ink.Fade(Hex(0xffa85a), .34), 7.5f)) c.G.DrawEllipse(p, Round(far)); using (Pen p = new Pen(Hex(0xfff6e4), 3.6f)) c.G.DrawEllipse(p, Round(far));
    }
    /// <summary>The bar of the game lies along the blade: its top is near the tip.</summary>
    static float Place0(double at) { return (float)(146 - 292 * Math.Max(0, Math.Min(1, at))); }
    static void Fire(Canvas c, Scene s, float cy)
    {
        Graphics g = c.G;
        if (s.Zone)
        {
            float a = Place0(s.Bottom), b = Place0(s.Top); GraphicsState was = g.Save(); Turned(g, cy); double seen = s.Inside ? 1 : .62;
            // Its light above and below the blade.
            foreach (int side in new[] { -1, 1 }) { RectangleF beside = new RectangleF(a, side < 0 ? -27 : 14.5f, b - a, 12.5f), all = beside; all.Inflate(0, .5f); Color glow = Ink.Fade(Hex(0x6fe0a0), .36 * seen), none = Color.FromArgb(0, glow); if (b - a > 1) using (LinearGradientBrush f = new LinearGradientBrush(all, side < 0 ? none : glow, side < 0 ? glow : none, 90f)) g.FillRectangle(f, beside); }
            using (LinearGradientBrush jade = new LinearGradientBrush(new RectangleF(0, -15.5f, 10, 31), Color.Black, Color.Black, 90f) { InterpolationColors = new ColorBlend { Colors = new[] { Ink.Fade(Hex(0xb6edc6), seen), Ink.Fade(Hex(0x5fae82), seen), Ink.Fade(Hex(0x3c8560), seen), Ink.Fade(Hex(0x235940), seen) }, Positions = new[] { 0, .48f, .52f, 1 } } }) g.FillRectangle(jade, a, -15, b - a, 30);
            using (Pen p = new Pen(Ink.Fade(Hex(0xeafff0), seen), 1.5f)) g.DrawLine(p, a, -15, b, -15); using (Pen p = new Pen(Ink.Fade(Hex(0xc9f5d6), Math.Min(1, seen + .2)), 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) foreach (float x in new[] { a, b }) g.DrawLine(p, x, -25, x, 25);
            g.Restore(was);
        }
        if (s.Ball < 0) return; float at = Place0(s.Ball), bx = Mid + at * Along, by = cy - at * Up; Color own = s.Inside ? Hex(0xff9a34) : Hex(0xf0442c); Halo(c, s, own, bx, by, 40, .9);
        Bitmap ball = Art.Made("blade ball" + s.Inside, P(30, s), P(30, s), to => { to.ScaleTransform(s.K, s.K); foreach (int n in new[] { 0, 1, 2 }) using (SolidBrush f = new SolidBrush(n == 0 ? Hex(s.Inside ? 0x7a2a0c : 0x5a0f08) : n == 1 ? own : Hex(s.Inside ? 0xfff0c4 : 0xffd6c8))) { float r = n == 0 ? 14 : n == 1 ? 12 : 7.6f, up = n == 2 ? 1.4f : 0; to.FillEllipse(f, 15 - r - up, 15 - r - up, 2 * r, 2 * r); } });
        c.Put(ball, c.P(bx) - ball.Width / 2, c.P(by) - ball.Height / 2);
    }

    public override void Say(Canvas c, Scene s)
    {
        string sky = Sky(s); bool idle = s.Act == Act.Off; Color small = s.Alarm ? Hex(0xf7b3a4) : s.Act == Act.Tape || s.Mode == 1 && s.Small == "OUT OF THE JADE" ? Ink.Bad : s.Mode == 1 && sky != "cold" ? Hex(0xefd0b6) : sky == "qi" ? Hex(0xbfe3ea) : Hex(0xcbd6dd);
        Say(c, s, "", s.Mode == 1 && s.Graded ? Ink.Mix(s.Color, Color.White, .25) : idle ? Ink.Mix(Ink.Text, Ink.Dim, .2) : Color.White, small, s.Mode == 0 ? 388 : s.Mode == 1 ? 222 : 330);
    }

    // ---- The small window

    /// <summary>A piece of the sky, cut off along a slanted line.</summary>
    public override void Bar(Graphics g, Scene s)
    {
        Tone of = Of(Sky(s)); using (GraphicsPath p = new GraphicsPath()) { p.AddPolygon(new[] { new PointF(0, 0), new PointF(58, 0), new PointF(45, 56), new PointF(0, 56) }); using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(-1, -1, 62, 58), of.High, of.Deep, 125f)) g.FillPath(b, p); }
        using (Pen p = new Pen(Ink.Fade(Sky(s) == "alarm" ? Ink.Bad : Sky(s).StartsWith("idle") || Sky(s) == "cold" ? Ink.Dim : Ink.Own(s.Mode), .75), 1.2f)) g.DrawLine(p, 58, 0, 45, 56);
    }
    public override void Tiny(Canvas c, Scene s)
    {
        if (s.Mode == 3) s = s.AsMacro(); Graphics g = c.G; string sky = Sky(s); bool idle = s.Act == Act.Off; Follow(little, s); GraphicsState was = g.Save(); g.TranslateTransform(22, 25); g.RotateTransform(-48);
        if (s.Mode == 1)
        {
            using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(-31, -5, 62, 10), Color.Black, Color.Black, 0f) { InterpolationColors = new ColorBlend { Colors = sky == "cold" ? new[] { Hex(0x2f2f30), Hex(0x6b6965), Hex(0x4b4947) } : s.Act == Act.Fire ? new[] { Hex(0x59636b), Hex(0x7b868e), Hex(0x9a4326) } : new[] { Hex(0x6b2417), Hex(0xffa045), Hex(0xd4501f) }, Positions = new[] { 0, .6f, 1 } } }) g.FillPolygon(b, new[] { new PointF(-27, -4), new PointF(19, -4), new PointF(28, .5f), new PointF(19, 4), new PointF(-27, 4) });
            if (s.Act == Act.Fire)
            {
                Func<double, float> at = n => (float)(21 - 44 * Math.Max(0, Math.Min(1, n))); if (s.Zone) { float a = at(s.Bottom), b = at(s.Top); using (SolidBrush f = new SolidBrush(Ink.Fade(Hex(0x6fbf90), s.Inside ? 1 : .7))) g.FillRectangle(f, a, -4.6f, b - a, 9.2f); using (Pen p = new Pen(Hex(0xc9f5d6), 1.3f)) { g.DrawLine(p, a, -7, a, 7); g.DrawLine(p, b, -7, b, 7); } }
                if (s.Ball >= 0) { float x = at(s.Ball); Dot(g, Hex(s.Inside ? 0x7a2a0c : 0x5a0f08), x, 0, 5); Dot(g, Hex(s.Inside ? 0xffc060 : 0xff6a50), x, 0, 3.9f); }
                g.Restore(was); return;
            }
            Dot(g, Hex(sky == "cold" ? 0x1c1a19 : 0x2a1c15), 0, 0, 9.5f); if (s.Act == Act.Pill) Dot(g, Hex(0xf7c263), 0, 0, 5); else using (Pen p = new Pen(sky == "cold" ? Hex(0x0b0a09) : Hex(0xffb060), 2.2f)) g.DrawLine(p, -4, 0, 4, 0);
            Color rim = s.Graded ? s.Mood : s.Act == Act.Stop ? Ink.Mix(Hex(0x6b625b), Ink.Bad, s.Beat(1.6)) : sky == "cold" ? Hex(0x6b625b) : Hex(0xffe9cc); using (Pen p = new Pen(rim, 1.7f)) g.DrawEllipse(p, -9.5f, -9.5f, 19, 19);
            if (s.Act == Act.Ring && s.Closing >= 0) { float r = (float)(9.5 + 10 * Math.Min(1, s.Closing)); using (Pen p = new Pen(Hex(0xfff6e4), 1.9f)) g.DrawEllipse(p, -r, -r, 2 * r, 2 * r); }
            if (s.Act == Act.Seek) Dot(g, Ink.Fade(Color.White, .8 * Math.Sin(Math.PI * (s.Turn * .6 % 1))), (float)(-27 + 17 * (s.Turn * .6 % 1)), -4, 1.6f);
            g.Restore(was); return;
        }
        double seen = idle ? .62 : 1; bool slim = sky == "qi", red = sky == "alarm"; float hilt = 8, wide = slim ? 2.6f : 3.3f, m = (float)(hilt - 1.5 - 28 * little.One); Color metal = Ink.Fade(Hex(red ? 0xd9b1a6 : slim ? 0x9fd2dc : 0xb4c0c8), seen);
        if (s.Mode == 2) using (Pen p = new Pen(Ink.Fade(s.Act == Act.Tape ? Ink.Bad : Ink.Text, s.Act == Act.Tape ? .5 + .4 * s.Beat(2) : .28), 1.3f)) { if (s.Act == Act.Tape) p.DashPattern = new[] { 2.4f, 1.6f }; g.DrawLine(p, -26, 9, 20, 9); g.DrawLine(p, 6, 5.5f, 6, 12.5f); }
        if (m < hilt) { using (SolidBrush b = new SolidBrush(red ? Hex(0xff9a7c) : slim ? Hex(0xa5e3ef) : Hex(0xe2e9ee))) g.FillRectangle(b, m, -wide, hilt - m, wide); using (SolidBrush b = new SolidBrush(red ? Hex(0xc8442c) : slim ? Hex(0x2f6e80) : Hex(0x66747f))) g.FillRectangle(b, m, 0, hilt - m, wide); }
        using (SolidBrush b = new SolidBrush(Hex(0x0c1013))) g.FillRectangle(b, -29, -4.4f, m + 29, 8.8f); using (Pen p = new Pen(Ink.Fade(slim ? Hex(0x79b3c0) : Hex(0x8a98a3), seen), .9f)) g.DrawLine(p, -29, -4.2f, m, -4.2f); using (SolidBrush b = new SolidBrush(metal)) { g.FillRectangle(b, m - 4.4f, -5, 4.6f, 10); g.FillRectangle(b, hilt, -8.4f, 3.2f, 16.8f); }
        using (SolidBrush b = new SolidBrush(Hex(0x0c1013))) g.FillRectangle(b, hilt + 3.2f, -2.5f, 12, 5); using (Pen p = new Pen(Ink.Fade(Hex(slim ? 0x4d8492 : 0x64727d), seen), 1)) for (int n = 0; n < 4; n++) g.DrawLine(p, hilt + 5 + 3 * n, -2.5f, hilt + 6.4f + 3 * n, 2.5f);
        if (slim) using (Pen p = new Pen(metal, 1.7f)) g.DrawEllipse(p, hilt + 15.4f, -2.7f, 5.4f, 5.4f); else Dot(g, metal, hilt + 17, 0, 3.2f);
        if (s.Act == Act.Pause) using (Pen p = new Pen(Ink.Warn, 1.5f)) { g.DrawLine(p, 1, -5, 4, 5); g.DrawLine(p, 4, -5, 1, 5); }
        if (s.Act == Act.Seek) { double way = s.Turn * .6 % 1; Dot(g, Ink.Fade(Color.White, .85 * Math.Sin(Math.PI * way)), (float)(-27 + 32 * way), -4.2f, 1.8f); }
        else if (s.Flash > 0 && hilt - m > 6) Dot(g, Ink.Fade(Color.White, .9 * s.Flash), (float)(m + (hilt - m) * (1 - s.Flash)), -wide, 2);
        g.Restore(was);
        if (red || s.Act == Act.Stop) Halo(c, s, Hex(0xff5a3c), 22 + (m + 1) * .669f, 25 - (m + 1) * .743f, 17, .3 + .7 * s.Beat(red ? 5 : 1.6));
    }
    static void Dot(Graphics g, Color c, float x, float y, float r) { using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r); }
    /// <summary>Half steel and half Qi, with the edge of a blade between them.</summary>
    public override void Sample(Graphics g, float x, float y, float r)
    {
        RectangleF disc = new RectangleF(x - r, y - r, 2 * r, 2 * r); using (SolidBrush b = new SolidBrush(Hex(0x4a5862))) g.FillPie(b, disc.X, disc.Y, disc.Width, disc.Height, 135, 180); using (SolidBrush b = new SolidBrush(Hex(0x2a6675))) g.FillPie(b, disc.X, disc.Y, disc.Width, disc.Height, 315, 180);
        float n = r * .7071f; g.FillPolygon(Brushes.White, new[] { new PointF(x - n, y + n), new PointF(x + n * .72f, y - n), new PointF(x + n, y - n), new PointF(x + n, y - n * .72f) });
    }

    // ---- The parts

    /// <summary>A shape that leans to the right, like everything here.</summary>
    static GraphicsPath Lean(RectangleF r, float by) { GraphicsPath p = new GraphicsPath(); p.AddPolygon(new[] { new PointF(r.X + by, r.Y), new PointF(r.Right, r.Y), new PointF(r.Right - by, r.Bottom), new PointF(r.X, r.Bottom) }); return p; }
    static float By(float high, float k) { return Math.Min(11 * k, high * .2f); }
    public override GraphicsPath Box(RectangleF r, float k) { return Lean(r, By(r.Height, k)); }
    /// <summary>Two halves that a cut has parted.</summary>
    public override GraphicsPath Button(RectangleF r, float k, bool right)
    {
        float by = r.Height * .36f; GraphicsPath p = new GraphicsPath();
        p.AddPolygon(right ? new[] { new PointF(r.X + by, r.Y), new PointF(r.Right, r.Y), new PointF(r.Right, r.Bottom), new PointF(r.X, r.Bottom) } : new[] { new PointF(r.X, r.Y), new PointF(r.Right, r.Y), new PointF(r.Right - by, r.Bottom), new PointF(r.X, r.Bottom) }); return p;
    }
    /// <summary>A slash, and a broken one while it is off.</summary>
    public override void Mark(Graphics g, float x, float y, float r, double on, Color c, Color off, double seen)
    {
        float w = r * .86f, h = r * 1.25f; if (on < 1) using (Pen p = new Pen(Ink.Fade(off, seen * (1 - on)), r * .38f)) { g.DrawLine(p, x - w, y + h, x - w * .2f, y + h * .23f); g.DrawLine(p, x + w * .22f, y - h * .23f, x + w, y - h); }
        if (on > 0) using (Pen p = new Pen(Ink.Fade(Ink.Text, seen * on), r * .56f)) { float l = (float)(.5 + .5 * on); g.DrawLine(p, x - w * l, y + h * l, x + w * l, y - h * l); }
    }
    public override void Switch(Graphics g, float right, float y, float k, double at, Color c, bool lit, double seen)
    {
        const float W = 38, H = 17, By = 4; RectangleF all = new RectangleF(right - W * k, y - H / 2 * k, W * k, H * k); float half = 21 * k;
        using (GraphicsPath p = Lean(all, By * k)) using (SolidBrush b = new SolidBrush(Ink.Fade(Ink.Text, .04))) using (Pen l = new Pen(lit ? Ink.Dim : Ink.Mix(Ink.Line, Ink.Dim, .55), k)) { g.FillPath(b, p); g.DrawPath(l, p); }
        using (GraphicsPath p = Lean(new RectangleF(all.X + (float)at * (W * k - half), all.Y, half, all.Height), By * k)) using (SolidBrush b = new SolidBrush(Ink.Fade(Ink.Mix(Hex(0x46525b), c, at), seen))) g.FillPath(b, p);
    }
    protected override void Handle(Graphics g, float x, float y, float k, Color c, bool on, bool focus)
    {
        if (focus) using (GraphicsPath p = Lean(new RectangleF(x - 10.5f * k, y - 12 * k, 21 * k, 24 * k), 7.5f * k)) using (SolidBrush b = new SolidBrush(Ink.Fade(c, .25))) g.FillPath(b, p);
        using (GraphicsPath p = Lean(new RectangleF(x - 6.5f * k, y - 9 * k, 13 * k, 18 * k), 7 * k)) using (SolidBrush b = new SolidBrush(on ? Color.White : Ink.Dim)) g.FillPath(b, p);
    }
    /// <summary>A cut that rises a little.</summary>
    public override void Under(Graphics g, float x, float wide, float y, float k, Color c, bool mode)
    {
        float low = (mode ? 5.4f : 4.2f) * k, up = (mode ? 1 : .6f) * k, thick = (mode ? 1.7f : 1.5f) * k; using (SolidBrush b = new SolidBrush(c)) g.FillPolygon(b, new[] { new PointF(x, y + low), new PointF(x + wide, y + up), new PointF(x + wide, y + up + thick), new PointF(x, y + low + thick * .8f) });
    }
    /// <summary>The chosen one has a slash at its left end.</summary>
    public override void Chosen(Graphics g, RectangleF r, float k, Color c, bool row)
    {
        float by = By(r.Height, k), w = (row ? 3.4f : 4) * k; if (row) using (GraphicsPath p = Lean(r, by)) using (SolidBrush b = new SolidBrush(Ink.Fade(c, .16))) g.FillPath(b, p);
        using (GraphicsPath p = Lean(new RectangleF(r.X, r.Y, by + w, r.Height), by)) using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
    }
}
