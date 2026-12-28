using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

/// <summary>Drawn Blade: a sword lies across the window, in thin rain. It is bare right after a gain, and its scabbard slides back over it until the alert goes out. Cold steel for Physique, a slim sword with stars for Qi.
/// For alchemy a raw blade glows in the forge, and its round guard is the circle that the ring has to meet. For the macros a second sword in still water does what the first one did a moment ago.
/// The large dark sword of the boss comes down on a bright one: the light in its groove is the life of the boss, and it cracks and breaks with it.</summary>
class BladeLook : Look
{
    /// <summary>The swords rise to the right by 22 degrees. All parts are given along that line: `a` along it, `t` across it, and 0 is at x 220.</summary>
    const float Along = .927184f, Up = .374607f, Slope = .404026f, Mid = 220;
    /// <summary>The guard of the sword, and how far the scabbard slides. `Edge`: half of the blade.</summary>
    const float Guard = 104, Way = 212, Disc = 46;
    public BladeLook() : base("Blade")
    {
        Small = "font-blade.ttf"; Large = "font-blade-large.ttf"; Size = 1.1f; LargeSize = 1.1f; Corner = 3; Knob = 42;
        Edge = 22; TitleSize = 13; TitleGap = 2.6f; Modes = new[] { new RectangleF(22, 46, 94, 40), new RectangleF(120, 46, 80, 40), new RectangleF(204, 46, 68, 40), new RectangleF(274, 46, 60, 40) }; ModeSide = new float[4]; ModeSize = 15.4f;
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
            case "foe": return Make(0x443a63, 0x272039, 0x171322, 0x0a0810, 0xd6cdf4); case "dawn": return Make(0x5d5a68, 0x322f3b, 0x1b1920, 0x0b0a0e, 0xe6e2f2); case "grave": return Make(0x302b3d, 0x1e1b27, 0x141219, 0x0a090d, 0xd6cdf4);
            case "cold": return Make(0x302a27, 0x1e1b19, 0x141211, 0x0b0a09, 0xffb46a); default: return Make(0x434851, 0x23272d, 0x14171b, 0x090a0d, 0xdfe6f0);
        }
    }
    static Tone Make(int high, int low, int deep, int ground, int drop) { return new Tone { High = Hex(high), Low = Hex(low), Deep = Hex(deep), Ground = Hex(ground), Drop = Hex(drop) }; }
    public override string Sky(Scene s)
    {
        if (s.Mode == 3) return s.Act == Act.Off || s.Act == Act.Stop ? "grave" : s.Act == Act.Done ? "dawn" : "foe"; if (s.Mode == 0) return s.Act == Act.Off ? "idle" : s.Act == Act.Pause ? "rest" : s.Act == Act.Stop ? "alarm" : s.Cold ? "qi" : "steel";
        if (s.Mode == 1) return s.Act == Act.Off || s.Act == Act.Stop ? "cold" : s.Act == Act.Fire ? "forge fire" : s.Act == Act.Pill ? "forge pill" : "forge";
        return s.Act == Act.Off || s.Act == Act.Stop ? "echo idle" : "echo";
    }
    static float Middle(int mode) { return mode == 0 ? 266 : 244; }
    static string Kind(string sky) { return sky == "qi" ? "qi" : sky == "alarm" ? "red" : "steel"; }
    static int P(float n, Scene s) { return (int)Math.Round(n * s.K); }

    public override void Ground(Graphics g, Scene s)
    {
        string sky = Sky(s); if (s.Mode == 3) { Field(g, s, sky); return; } float cy = Middle(s.Mode); Air(g, s, Of(sky), cy);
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
    public override int Pace(Scene s) { if (s.Mode == 3) return s.Act == Act.Off || s.Act == Act.Stop || s.Act == Act.Done && s.Flash <= 0 ? 0 : s.Act == Act.Check ? s.Mini ? 50 : 33 : s.Mini ? 100 : s.Act == Act.Done && s.Flash <= 0 ? 90 : s.Act == Act.Fight && s.Flash <= 0 ? 66 : 60; return s.Act == Act.Off ? 0 : s.Act == Act.Ring || s.Act == Act.Fire ? 33 : s.Mini && s.Act != Act.Seek && s.Act != Act.Stop && s.Flash <= 0 ? 100 : s.Act == Act.Pause ? 90 : 50; }

    public override void Move(Canvas c, Scene s)
    {
        if (s.Mode == 3) { double turn = s.Turn; if (Pace(s) == 0) s.Turn = 4; try { Duel(c, s); } finally { s.Turn = turn; } return; } string sky = Sky(s); Tone air = Of(sky); float cy = Middle(s.Mode); Follow(large, s); if (s.Mode == 1) { Brew(c, s, sky); return; }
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

    // ---- The boss

    /// <summary>The middle of the bright sword, and of the ground that the dark one stands in while nothing goes on.</summary>
    const float Duel0 = 270, Grave = 322;
    /// <summary>Where the two swords meet, the circle there, and how far out the ring of a skill check begins.</summary>
    const float MeetX = 318.8f, MeetY = 230.1f, Meet = 34, Out = 20;
    static readonly Color Soul = Hex(0x8f6cff);
    /// <summary>The parts of this scene are given in places of the window.</summary>
    static Bitmap Foe(Scene s, string name, float w, float h) { return Art.Picture("blade-boss-" + name + ".png", P(w, s), P(h, s)); }
    static void Field(Graphics g, Scene s, string sky)
    {
        bool grave = sky == "grave"; float cy = grave ? Grave : Duel0; Tone of = Of(sky); Air(g, s, of, cy);
        if (grave)
        {
            // It stands deep in the ground, and nobody is there.
            Soft(g, s, new RectangleF(190, 210, 250, 170), Color.Black, (x, y) => { float t = Across(x, y, cy), a = (x - 300) / 46; return t < 0 ? 0 : .5 * Math.Exp(-a * a) * Math.Exp(-t / 16); });
            Art.Put(g, Foe(s, "dark", 190, 268), P(226, s), P(84, s), .92f); Soft(g, s, new RectangleF(226, 240, 120, 112), of.Ground, (x, y) => { double t = Across(x, y, cy) - 1.6 * Math.Sin(x * .5) - 1.1 * Math.Sin(x * 1.13 + 1); return Math.Max(0, Math.Min(1, (t + .5) * s.K)); });
            GraphicsState was = g.Save(); using (Pen p = new Pen(Hex(0x040306), 1.5f) { LineJoin = LineJoin.Bevel }) using (Pen l = new Pen(Ink.Fade(Hex(0x8a7fae), .35), .8f)) foreach (string crack in new[] { "M 262 306 L 250 317 L 252 324 L 238 335", "M 288 300 L 290 311 L 284 319 L 288 330", "M 306 291 L 316 298 L 314 304" }) using (GraphicsPath c = Glyph.Shape(crack)) { g.TranslateTransform(.8f, .9f); g.DrawPath(l, c); g.TranslateTransform(-.8f, -.9f); g.DrawPath(p, c); } g.Restore(was); return;
        }
        Soft(g, s, new RectangleF(0, 150, 440, 270), Color.Black, (x, y) => { float a = Lengthwise(x, y, cy), t = Across(x, y, cy); return .6 * Fall((t - 3) / 7) * (1 - Fall((t - 26) / 8)) * (1 - Fall((a - 188) / 12)) * Fall((a + 196) / 10); });
        if (sky != "dawn") { Art.Put(g, Foe(s, "mine", 440, 216), 0, P(170, s)); return; }
        Soft(g, s, new RectangleF(170, 60, 270, 280), Hex(0xe9e4f6), (x, y) => { double q = Math.Sqrt((x - MeetX) * (x - MeetX) + (y - MeetY + 30) * (y - MeetY + 30)) / 140; return y > Line(x, cy) ? 0 : .22 * Math.Pow(Math.Max(0, 1 - q), 1.6); });
        Art.Put(g, Foe(s, "broken", 232, 300), P(190, s), P(84, s)); Art.Put(g, Foe(s, "mine", 440, 216), 0, P(170, s));
    }
    /// <summary>The bright sword is a part of the ground, and only its upper half is drawn again over the dark one. The life of the boss is the light in the groove of its sword, from the guard to the point.</summary>
    static void Dark(Canvas c, Scene s, float dx, float dy, double life, double seen, double light) { Black(c, s, dx, dy, life, seen, light); Bitmap mine = Foe(s, "mine", 440, 216); int from = c.P(202); c.Put(mine, new Rectangle(from, c.P(170), mine.Width - from, mine.Height), new Rectangle(from, 0, mine.Width - from, mine.Height)); }
    static void Black(Canvas c, Scene s, float dx, float dy, double life, double seen, double light)
    {
        double one = Math.Max(0, Math.Min(1, (.70 - life) / .08)), two = Math.Max(0, Math.Min(1, (.36 - life) / .08)); int x = c.P(226 + dx), y = c.P(84 + dy);
        if (one < 1) c.Put(Foe(s, "dark", 190, 268), x, y, seen); if (one > 0 && two < 1) c.Put(Foe(s, "cracked", 190, 268), x, y, seen * one); if (two > 0) c.Put(Foe(s, "worn", 190, 268), x, y, seen * two);
        if (light <= 0) return; Bitmap vein = Foe(s, "vein", 190, 268); float end = 180 + 118 * (float)life; int high = c.P(end - 90);
        // It ends softly, in some strips that get fainter.
        if (high > 0) c.Put(vein, new Rectangle(x, y, vein.Width, high), new Rectangle(0, 0, vein.Width, high), light); for (int n = 0; n < 13; n++) { int from = c.P(end - 90 + 1.6f * n), next = c.P(end - 88.4f + 1.6f * n); int side = Math.Max(0, c.P(390 - .5426f * (end + 1.6f * n - 105) - 226 - 24)), wide = c.P(48); if (from > 0 && next < vein.Height) c.Put(vein, new Rectangle(x + side, y + from, wide, next - from), new Rectangle(side, from, wide, next - from), light * (12.5 - n) / 13); }
        if (life > 0 && life < .985) Halo(c, s, Hex(0xe4d8ff), 390 - .5426f * (end - 99) + dx + 1.5f, end + dy, 11, light);
    }
    /// <summary>Sparks that fly from the place where the swords meet. `age`: 0 they just came, 1 they are gone.</summary>
    static void Burst(Canvas c, Scene s, double age, int many, float far, int seed)
    {
        if (age <= 0 || age >= 1) return;
        for (int n = 0; n < many; n++)
        {
            double a = (n * 137.508 + seed * 71) % 360 * Math.PI / 180, speed = .2 + .8 * ((n * 61 + n * n * 7 + seed * 17) % 100) / 100, way = far * speed * (1 - Math.Pow(1 - age, 2.4)), own = Math.Min(1, age / speed); if (own >= 1) continue; int kind = n % 3;
            Bitmap b = Art.Made("blade mote" + kind, P(9, s), P(9, s), g => { g.ScaleTransform(s.K, s.K); Dot(g, Ink.Fade(kind == 0 ? Color.White : Soul, .28), 4.5f, 4.5f, 4); Dot(g, kind == 0 ? Color.White : Hex(kind == 1 ? 0xd9ccff : 0xffe2b0), 4.5f, 4.5f, kind == 0 ? 1.7f : 1.3f); });
            c.Put(b, c.P((float)(MeetX + way * Math.Cos(a) - 4.5)), c.P((float)(MeetY + way * Math.Sin(a) * .8 + 26 * age * age - 4.5)), 1 - own * own);
        }
    }
    static RectangleF Circle(float r) { return new RectangleF(MeetX - r, MeetY - r, 2 * r, 2 * r); }
    /// <summary>The view is locked on the boss: a thin circle with four ticks. Without that only four pieces of it are there, and they are faint.</summary>
    static void Lock(Canvas c, Scene s, bool on, double strong)
    {
        Bitmap b = Art.Made("blade lock" + on, P(100, s), P(100, s), g =>
        {
            g.ScaleTransform(s.K, s.K); g.TranslateTransform(50, 50); RectangleF r = new RectangleF(-Meet, -Meet, 2 * Meet, 2 * Meet);
            if (!on) { using (Pen p = new Pen(Color.White, 1.2f)) for (int n = 0; n < 4; n++) g.DrawArc(p, r, 33 + 90 * n, 24); return; }
            using (Pen p = new Pen(Color.FromArgb(120, 10, 6, 20), 3.4f)) g.DrawEllipse(p, r); using (Pen p = new Pen(Hex(0xf0eaff), 1.4f)) g.DrawEllipse(p, r);
            using (Pen p = new Pen(Color.White, 2.4f)) for (int n = 0; n < 4; n++) { g.DrawLine(p, Meet - 6, 0, Meet + 7, 0); g.RotateTransform(90); }
        }); c.Put(b, c.P(MeetX - 50), c.P(MeetY - 50), strong);
    }
    static float Ease(double n) { n = Math.Max(0, Math.Min(1, n)); return (float)(n * n * (3 - 2 * n)); }
    static void Duel(Canvas c, Scene s)
    {
        const float GemX = 348.2f, GemY = 166.7f; Color drop = Of("foe").Drop;
        if (s.Act == Act.Off) return; if (s.Act == Act.Stop) { Halo(c, s, Ink.Warn, GemX, GemY, 46, .75); return; }
        double life = s.Health < 0 ? 1 : Math.Min(1, s.Health); Rain(c, s, drop, Duel0, s.Act == Act.Done ? 22 : 34, .32, false);
        if (s.Act == Act.Done)
        {
            if (s.Flash > 0) { double way = 1 - s.Flash; Halo(c, s, Color.White, MeetX, MeetY, 96, s.Flash * s.Flash); Gleam(c, s, Color.White, Duel0, -90 + 270 * way, -9.5, Math.Sin(Math.PI * way), true); Burst(c, s, way, 26, 110, 5); }
            else { double way = s.Turn * .2 % 1; Gleam(c, s, Color.White, Duel0, -96 + 256 * way, -9.5, .8 * Math.Sin(Math.PI * way)); }
            return;
        }
        if (s.Act == Act.Seek)
        {
            // Nobody is there yet, only something that waits in the dark.
            double near = s.Beat(1.1); Dark(c, s, 0, 0, 1, .16 + .2 * near, .1 + .22 * near); double way = s.Turn * .4 % 1; Gleam(c, s, Color.White, Duel0, -96 + 256 * way, -9.5, .85 * Math.Sin(Math.PI * way), true); return;
        }
        if (s.Act == Act.Summon)
        {
            double at = s.Still ? .48 : s.Turn / 4.2 % 1, burnt = Math.Min(1, at / .82), come = s.Still ? .5 : Math.Sin(Math.PI * at); Dark(c, s, 0, 0, 1, .1 + .34 * come, .1 + .4 * come); Ticket(c, s, burnt, at > .82 ? 1 - (at - .82) / .18 : 1); return;
        }
        // It draws back along the bright sword and comes down again, once in two seconds and a half.
        double beat = s.Turn / 2.5, turn = beat % 1; bool check = s.Act == Act.Check; float back = s.Still || check ? 0 : turn < .7 ? Ease(turn / .7) : 1 - Ease((turn - .7) / .07); float dx = 9 * back * Along, dy = -9 * back * Up; double hit = check || s.Still || turn < .765 ? -1 : (turn - .765) / .235;
        double glow = .55 + .45 * life; Halo(c, s, Soul, 312, 236, 112, (.16 + .5 * life) * (check ? .7 : .85 + .15 * s.Beat(1.6))); Dark(c, s, dx, dy, life, 1, glow * (.86 + .14 * s.Beat(2.3)));
        if (hit >= 0) { Halo(c, s, Color.White, MeetX, MeetY, 42, .85 * (1 - hit) * (1 - hit)); Burst(c, s, hit, 13, 62, (int)(beat % 97)); Gleam(c, s, Color.White, Duel0, 96 - 180 * hit, -9.5, .8 * (1 - hit)); }
        if (s.Flash > 0) { double way = 1 - s.Flash; Halo(c, s, Hex(0xffe6bd), MeetX, MeetY, 70, .9 * s.Flash); Burst(c, s, way, 20, 86, 3); }
        if (!check) { Lock(c, s, s.Locked, s.Locked ? .92 : .4); return; }
        // The answer is due when the ring lies on the circle, or when the circle is full.
        Graphics g2 = c.G; Color gold = Hex(0xffc98a); float far = (float)Math.Max(0, Math.Min(1, s.Far)); using (SolidBrush b = new SolidBrush(Color.FromArgb(92, 12, 8, 22))) g2.FillEllipse(b, Circle(Meet)); using (Pen p = new Pen(Color.FromArgb(130, 10, 6, 20), 7)) g2.DrawEllipse(p, Circle(Meet));
        if (s.Mash)
        {
            using (Pen p = new Pen(Ink.Fade(gold, .32), 5)) g2.DrawEllipse(p, Circle(Meet)); if (far <= 0) return; using (Pen p = new Pen(gold, 5.4f)) g2.DrawArc(p, Circle(Meet), -90, 360 * far);
            double a = (-90 + 360 * far) * Math.PI / 180; float ex = MeetX + Meet * (float)Math.Cos(a), ey = MeetY + Meet * (float)Math.Sin(a); Halo(c, s, Hex(0xffe6bd), ex, ey, 15, .95); Dot(g2, Color.White, ex, ey, 3.6f); return;
        }
        using (Pen p = new Pen(gold, 2.8f)) g2.DrawEllipse(p, Circle(Meet)); float ring = Meet + Out * (1 - far); using (Pen p = new Pen(Ink.Fade(Hex(0xffe6bd), .26), 8)) g2.DrawEllipse(p, Circle(ring)); using (Pen p = new Pen(Color.White, 3.2f)) g2.DrawEllipse(p, Circle(ring));
    }
    /// <summary>The ticket hangs over the bright sword and burns from below. `burnt`: 0 to 1.</summary>
    static void Ticket(Canvas c, Scene s, double burnt, double seen)
    {
        const float X = 292, Y = 100, W = 48, H = 104; float sway = s.Still ? 0 : (float)(1.5 * Math.Sin(s.Turn * 1.3)), left = H * (1 - (float)burnt);
        Bitmap paper = Art.Made("blade ticket", P(W, s), P(H, s), g =>
        {
            g.ScaleTransform(s.K, s.K); using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(0, -1, W, H + 2), Hex(0xe9e2f4), Hex(0xb7a9d2), 70f)) g.FillRectangle(b, 1, 1, W - 2, H - 2);
            using (Pen p = new Pen(Hex(0x4a3a72), 1.1f)) { g.DrawRectangle(p, 4.5f, 4.5f, W - 9, H - 9); g.DrawEllipse(p, W / 2 - 13, 18, 26, 26); g.DrawLine(p, W / 2, 50, W / 2, 95); }
            // Two crossed swords in a circle, and three cuts below it.
            using (Pen p = new Pen(Hex(0x3a2a62), 2.2f)) { g.DrawLine(p, W / 2 - 8, 39, W / 2 + 8, 23); g.DrawLine(p, W / 2 + 8, 39, W / 2 - 8, 23); foreach (float y in new[] { 58f, 70, 82 }) g.DrawLine(p, W / 2 - 9, y + 3, W / 2 + 9, y - 3); }
        });
        int x = c.P(X + sway), cut = c.P(left); if (cut > 0) c.Put(paper, new Rectangle(x, c.P(Y), paper.Width, cut), new Rectangle(0, 0, paper.Width, cut), Math.Min(1, seen * 1.2));
        if (burnt >= 1) { Rise(c, s, X + W / 2, Y + 6, 7, seen); return; }
        Halo(c, s, Hex(0xff8a48), X + W / 2 + sway, Y + left, 44, .75); Rise(c, s, X + W / 2, Y + left, 7, 1);
        for (int n = 0; n < 2; n++)
        {
            // The edge that glows: dark, orange, and nearly white. Two of them wander along the paper.
            int own = n; Bitmap edge = Art.Made("blade burn" + n, P(W, s), P(14, s), g =>
            {
                g.ScaleTransform(s.K, s.K); Random r = new Random(4 + own); PointF[] line = new PointF[17]; for (int i = 0; i < line.Length; i++) line[i] = new PointF(i * W / 16, 7 + (float)(2.4 * Math.Sin(i * .9 + own * 2) + 2 * r.NextDouble() - 1));
                using (Pen p = new Pen(Hex(0x1a1018), 6.5f) { LineJoin = LineJoin.Round }) { g.TranslateTransform(0, -2.4f); g.DrawLines(p, line); g.TranslateTransform(0, 2.4f); } using (Pen p = new Pen(Hex(0xff7a34), 3.4f) { LineJoin = LineJoin.Round }) g.DrawLines(p, line); using (Pen p = new Pen(Hex(0xffeccb), 1.2f) { LineJoin = LineJoin.Round }) g.DrawLines(p, line);
            }); c.Put(edge, x, c.P(Y + left - 8), n == 0 ? 1 : .5 + .5 * Math.Sin(s.Turn * 6));
        }
    }
    /// <summary>A few embers over a place that burns.</summary>
    static void Rise(Canvas c, Scene s, float x, float y, int many, double seen) { for (int n = 0; n < many; n++) { double t = (s.Turn * .55 + n * .381) % 1; float high = y - 4 - (float)(44 * t); if (high > 91) Dot(c.G, Ink.Fade(n % 2 == 0 ? Hex(0xffc98a) : Hex(0xff8a48), seen * (1 - t) * Math.Min(1, t * 6)), x + (float)((n * 37 % 41 - 20) + 5 * Math.Sin(n + t * 5)), high, 1.6f - (float)t * .7f); } }

    public override void Say(Canvas c, Scene s)
    {
        if (s.Mode == 3) { Say(c, s, "", s.Act == Act.Off ? Ink.Mix(Ink.Text, Ink.Dim, .2) : s.Color == Ink.Text ? Color.White : Ink.Mix(s.Color, Color.White, .35), Hex(s.Act == Act.Off ? 0xb9b3c9 : 0xd6cfea), 262); return; }
        string sky = Sky(s); bool idle = s.Act == Act.Off; Color small = s.Alarm ? Hex(0xf7b3a4) : s.Act == Act.Tape || s.Mode == 1 && s.Small == "OUT OF THE JADE" ? Ink.Bad : s.Mode == 1 && sky != "cold" ? Hex(0xefd0b6) : sky == "qi" ? Hex(0xbfe3ea) : Hex(0xcbd6dd);
        Say(c, s, "", s.Mode == 1 && s.Graded ? Ink.Mix(s.Color, Color.White, .25) : idle ? Ink.Mix(Ink.Text, Ink.Dim, .2) : Color.White, small, s.Mode == 0 ? 388 : s.Mode == 1 ? 222 : 330);
    }

    // ---- The small window

    /// <summary>A piece of the sky, cut off along a slanted line.</summary>
    public override void Bar(Graphics g, Scene s)
    {
        Tone of = Of(Sky(s)); using (GraphicsPath p = new GraphicsPath()) { p.AddPolygon(new[] { new PointF(0, 0), new PointF(58, 0), new PointF(45, 56), new PointF(0, 56) }); using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(-1, -1, 62, 58), of.High, of.Deep, 125f)) g.FillPath(b, p); }
        using (Pen p = new Pen(Ink.Fade(Sky(s) == "alarm" ? Ink.Bad : Sky(s).StartsWith("idle") || Sky(s) == "grave" || Sky(s) == "cold" ? Ink.Dim : Ink.Own(s.Mode), .75), 1.2f)) g.DrawLine(p, 58, 0, 45, 56);
    }
    public override void Tiny(Canvas c, Scene s)
    {
        if (s.Mode == 3) { TinyDuel(c, s); return; } Graphics g = c.G; string sky = Sky(s); bool idle = s.Act == Act.Off; Follow(little, s); GraphicsState was = g.Save(); g.TranslateTransform(22, 25); g.RotateTransform(-48);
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
    /// <summary>The two swords, very small.</summary>
    static void TinyDuel(Canvas c, Scene s)
    {
        Graphics g = c.G; bool off = s.Act == Act.Off || s.Act == Act.Stop, won = s.Act == Act.Done, call = s.Act == Act.Summon, seek = s.Act == Act.Seek; double life = s.Health < 0 ? 1 : Math.Min(1, s.Health), seen = seek ? .45 + .3 * s.Beat(1.4) : call ? .4 : 1; GraphicsState was = g.Save();
        if (!off && !won) Halo(c, s, Soul, 25, 25, 24, .2 + .6 * life * seen);
        // The dark one from the top right, with its light. When it is over, its lower part has fallen.
        if (off) using (GraphicsPath above = Glyph.Shape("M -2 -2 L 50 -2 L 50 23.700 L -2 42 Z")) g.SetClip(above, CombineMode.Intersect); g.TranslateTransform(38, 6); g.RotateTransform(125);
        using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(0, -7, 46, 14), Ink.Fade(Hex(0x4a3f6b), seen), Ink.Fade(Hex(0x17121f), seen), 90f)) using (Pen p = new Pen(Ink.Fade(Hex(0xa99cd4), seen), 1))
        {
            using (GraphicsPath hilt = Glyph.Shape("M -4 -2 L 8 -2 L 8 -7.500 L 11 -7.500 L 11 7.500 L 8 7.500 L 8 2 L -4 2 Z")) { g.FillPath(b, hilt); g.DrawPath(p, hilt); }
            using (GraphicsPath near = Glyph.Shape("M 11 -4.500 L 20 -5 L 22 0 L 19 5 L 11 4.500 Z")) using (GraphicsPath rest = Glyph.Shape("M 20 -5 L 36 -6 L 44 2 L 35 6 L 19 5 L 22 0 Z")) using (GraphicsPath all = Glyph.Shape("M 11 -4.500 L 36 -6 L 44 2 L 35 6 L 11 4.500 Z"))
            {
                if (!won) { g.FillPath(b, all); g.DrawPath(p, all); if (off) { } else using (Pen v = new Pen(Ink.Fade(Hex(0xd9ccff), seen), 2)) if (life > 0) g.DrawLine(v, 12, 0, 12 + 24 * (float)life, 0); }
                else { g.FillPath(b, near); g.DrawPath(p, near); g.TranslateTransform(5, -5); g.RotateTransform(-16); g.FillPath(b, rest); g.DrawPath(p, rest); }
            }
        }
        g.Restore(was); if (off) { using (Pen p = new Pen(Hex(0x8a7fae), 1)) g.DrawLine(p, 4, 39.8f, 33, 29.7f); if (s.Act == Act.Stop) Halo(c, s, Ink.Warn, 32, 14, 15, .8); return; }
        was = g.Save(); g.TranslateTransform(24, 27); g.RotateTransform(-22); using (SolidBrush up = new SolidBrush(Hex(0xf2f5f8))) using (SolidBrush low = new SolidBrush(Hex(0x7c8995))) { g.FillPolygon(up, new[] { new PointF(-13, -2.2f), new PointF(18, -2.2f), new PointF(23, 0), new PointF(-13, 0) }); g.FillPolygon(low, new[] { new PointF(-13, 0), new PointF(23, 0), new PointF(18, 2.2f), new PointF(-13, 2.2f) }); g.FillRectangle(low, -22, -1.5f, 8, 3); g.FillRectangle(up, -15, -5, 2.6f, 10); } g.Restore(was);
        if (call) { double at = s.Still ? .4 : s.Turn / 4.2 % 1; float high = 26 * (1 - (float)at); using (SolidBrush b = new SolidBrush(Hex(0xe3daf2))) g.FillRectangle(b, 18, 4, 13, high); using (Pen p = new Pen(Hex(0xff8a48), 2)) g.DrawLine(p, 17.5f, 4 + high, 31.5f, 4 + high); return; }
        const float X = 27, Y = 25.6f, R = 9; if (s.Flash > 0) Halo(c, s, Hex(0xffe6bd), X, Y, 18, s.Flash);
        if (s.Act == Act.Fight && s.Locked) using (Pen p = new Pen(Color.White, 1.2f)) { g.DrawEllipse(p, X - R, Y - R, 2 * R, 2 * R); foreach (int n in new[] { -1, 1 }) { g.DrawLine(p, X + n * (R - 2), Y, X + n * (R + 3), Y); g.DrawLine(p, X, Y + n * (R - 2), X, Y + n * (R + 3)); } }
        if (s.Act != Act.Check) return; float far = (float)s.Far; Color gold = Hex(0xffc98a); using (Pen p = new Pen(Color.FromArgb(150, 10, 6, 20), 4)) g.DrawEllipse(p, X - R, Y - R, 2 * R, 2 * R); using (Pen p = new Pen(s.Mash ? Ink.Fade(gold, .35) : gold, 2)) g.DrawEllipse(p, X - R, Y - R, 2 * R, 2 * R);
        if (s.Mash) { if (far > 0) using (Pen p = new Pen(gold, 2.8f)) g.DrawArc(p, X - R, Y - R, 2 * R, 2 * R, -90, 360 * far); } else { float r = R + 9 * (1 - far); using (Pen p = new Pen(Color.White, 1.8f)) g.DrawEllipse(p, X - r, Y - r, 2 * r, 2 * r); }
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
