using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;

/// <summary>A stick of incense burns down while no gain comes, and its smoke rises: gray for Physique, a pale blue spiral for Qi. A cauldron stands there for alchemy, and a hanging coil for the macros.
/// For the boss the smoke itself is somebody: a tall figure with two embers as its eyes, who comes apart with every wound.</summary>
class IncenseLook : Look
{
    /// <summary>The middle of the stick, the cauldron and the coil. A new stick begins at `Top` and ends in the ash.</summary>
    const float X = 372, Top = 243, Ash = 419, PotRim = 394, Low = 92, High = 280;
    static readonly PointF Land = new PointF(360, 141), Orb = new PointF(356, 151);
    readonly Smoke smoke = new Smoke(new Size(156, 433)); readonly Coil coil = new Coil();
    public IncenseLook() : base("Incense")
    {
        Small = "font-incense.ttf"; Large = "font-incense-large.ttf"; Size = 1.13f; LargeSize = 1.2f; Corner = 13; Knob = 38; TitleSize = 11.6f; TitleGap = 3;
        Modes = new[] { new RectangleF(22, 46, 104, 40), new RectangleF(128, 46, 84, 40), new RectangleF(214, 46, 68, 40), new RectangleF(285, 46, 46, 40) }; ModeSide = new float[4]; ModeSize = 14.6f;
        Stage = new RectangleF(284, 44, 156, 433); Words = new RectangleF(21, 118, 258, 116); WordSide = 0; WordSize = 56;
        Note = new RectangleF(22, 254, 254, 84); NoteSide = 0; NoteSize = 17; Tabs = 491; TabSize = 14;
        Facts = new[] { Spot.Below(22, 384, 0, 80), Spot.Below(105, 384, 0, 82), Spot.Below(196, 384, 0, 86) };
        Start = new RectangleF(22, 668, 236, 46); Second = new RectangleF(270, 668, 148, 46);
    }

    public override void Colors()
    {
        Ink.Back = Hex(0x252321); Ink.Panel = Hex(0x302d2a); Ink.Line = Hex(0x5a554f); Ink.Text = Hex(0xf1ece4); Ink.Dim = Hex(0xaaa299); Ink.Jade = Hex(0xe9b65e); Ink.Violet = Hex(0xe6dfd3); Ink.Foe = Hex(0xc9a5dc);
        Ink.Qi = Hex(0x93b7c4); Ink.Physique = Hex(0xe07434); Ink.Gold = Hex(0xe9b65e); Ink.Good = Hex(0xa9c08a); Ink.Bad = Hex(0xff7a55); Ink.Warn = Hex(0xffa05c); Ink.Paper = Hex(0x1d1b1a);
    }
    public override Color Cult(bool cold) { return Hex(cold ? 0x9cc6d6 : 0xff8a3d); }
    public override Color Deep(int mode) { return Hex(mode == 3 ? 0x77508f : mode == 2 ? 0xdcd5c9 : mode == 1 ? 0x9a6a1e : Ink.Cold ? 0x3f6f80 : 0xc4571f); }
    public override Color Rest { get { return Hex(0x6d665f); } }

    // ---- What does not move

    public override string Sky(Scene s)
    {
        if (s.Mode == 3) return s.Act == Act.Off || s.Act == Act.Stop ? "hollow" : s.Act == Act.Done ? "after" : "foe"; if (s.Act == Act.Off) return "idle"; if (s.Mode == 2) return "macro"; if (s.Mode == 1) return s.Act == Act.Stop ? "idle" : "gold";
        return s.Act == Act.Stop ? "stop" : s.Act == Act.Pause ? "pause" : s.Cold ? "qi" : "warm";
    }
    /// <summary>The light, from the top to the bottom.</summary>
    static Color[] Air(string sky)
    {
        int[] c = sky == "warm" ? new[] { 0x4a4743, 0x2f2d2b, 0x1b1a19 } : sky == "qi" ? new[] { 0x434c51, 0x2a3034, 0x171b1d } : sky == "stop" ? new[] { 0x33292a, 0x231d1c, 0x141110 } : sky == "gold" ? new[] { 0x4b4438, 0x2f2a23, 0x1a1713 } : sky == "macro" ? new[] { 0x474645, 0x2d2d2c, 0x191919 } : sky == "foe" ? new[] { 0x453e4d, 0x2a2531, 0x17141b } : sky == "after" ? new[] { 0x4e4a50, 0x312e33, 0x1a191b } : sky == "hollow" ? new[] { 0x3c393f, 0x28262a, 0x181719 } : new[] { 0x403f3d, 0x2a2928, 0x191918 };
        return c.Select(Hex).ToArray();
    }
    /// <summary>The light with a little grain, so that it has no steps. Each row is worked out once, which is much quicker than a brush.</summary>
    static void Fill(Graphics g, Scene s, string sky)
    {
        int w = P(440, s), h = P(738, s); Color[] c = Air(sky); Random r = new Random(4); int[] row = new int[w]; byte[] dust = new byte[w * 2 + 64]; r.NextBytes(dust);
        using (Bitmap air = new Bitmap(w, h, PixelFormat.Format32bppPArgb))
        {
            BitmapData d = air.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            for (int y = 0; y < h; y++)
            {
                double at = (y + .5) / h, way = at < .42 ? at / .42 : (at - .42) / .58; Color a = at < .42 ? c[0] : c[1], b = at < .42 ? c[1] : c[2]; int red = (int)(256 * (a.R + (b.R - a.R) * way)), green = (int)(256 * (a.G + (b.G - a.G) * way)), blue = (int)(256 * (a.B + (b.B - a.B) * way)), from = r.Next(w + 60);
                for (int x = 0; x < w; x++) { int n = (dust[from + x] - 100) * 5 / 2; row[x] = -16777216 | red + n >> 8 << 16 | green + n >> 8 << 8 | blue + n >> 8; }
                Marshal.Copy(row, 0, d.Scan0 + y * d.Stride, w);
            }
            air.UnlockBits(d); Art.Put(g, air, 0, 0);
        }
    }
    public override void Ground(Graphics g, Scene s)
    {
        string sky = Sky(s); Fill(g, s, sky); if (sky == "gold") Light(g, Color.FromArgb(56, 217, 154, 58), 366, 160, 170); if (sky == "stop") Light(g, Color.FromArgb(110, 184, 44, 26), X, 444, 190); if (sky == "foe") Light(g, Color.FromArgb(64, 150, 96, 196), FaceX, 200, 210);
    }
    public override void Setup(Graphics g, Scene s) { Fill(g, s, "idle"); Light(g, Ink.Fade(Ink.Cult, .16), 220, 790, 300); }
    public override void Bar(Graphics g, Scene s) { Color[] c = Air(Sky(s)); using (SolidBrush b = new SolidBrush(c[1])) g.FillRectangle(b, 0, 0, 340, 56); if (s.Act != Act.Off) Light(g, Ink.Fade(s.Act == Act.Stop ? Ink.Bad : Ink.Own(s.Mode), .3), 28, 30, 74); }
    /// <summary>A soft light that ends without an edge.</summary>
    static void Light(Graphics g, Color c, float x, float y, float r)
    {
        using (GraphicsPath p = new GraphicsPath())
        {
            p.AddEllipse(x - r, y - r, 2 * r, 2 * r); Color no = Color.FromArgb(0, c);
            using (PathGradientBrush b = new PathGradientBrush(p) { CenterColor = c, SurroundColors = new[] { no }, Blend = new Blend { Positions = new[] { 0, .2f, .4f, .6f, .8f, 1 }, Factors = new[] { 0, .03f, .12f, .3f, .62f, 1 } } }) g.FillPath(b, p);
        }
    }

    // ---- What moves

    /// <summary>The smoke drifts slowly. A gain and an alarm are a little quicker, the games as quick as they need it.</summary>
    public override int Pace(Scene s)
    {
        if (s.Mode == 3) return s.Act == Act.Off || s.Act == Act.Stop || s.Act == Act.Done && s.Flash <= 0 ? 0 : s.Act == Act.Check ? s.Mini ? 50 : 33 : s.Flash > 0 ? 50 : s.Act == Act.Summon ? 66 : s.Mini ? 100 : 90; if (s.Act == Act.Off) return 0; if (s.Act == Act.Ring || s.Act == Act.Fire) return 33; if (s.Act == Act.Stop) return s.Mode == 0 ? 60 : 100; return s.Flash > 0 || s.Act == Act.Seek ? 50 : 100;
    }
    static int P(float n, Scene s) { return (int)Math.Round(n * s.K); }
    static double Clamp(double n) { return Math.Max(0, Math.Min(1, n)); }
    static double Soft(double n) { n = Clamp(n); return n * n * (3 - 2 * n); }
    static void Dot(Graphics g, Color c, float x, float y, float r) { using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r); }
    /// <summary>A light that is kept, with its middle at this place.</summary>
    static void Glow(Canvas c, Color color, float x, float y, float r, double strong)
    {
        int d = c.P(2 * r); Bitmap b = Art.Made("glow" + color.ToArgb(), d, d, g => { g.ScaleTransform(d / (2 * r), d / (2 * r)); Light(g, color, r, r, r); }); c.Put(b, c.P(x) - d / 2, c.P(y) - d / 2, Math.Min(1, strong));
    }
    static readonly Color Warm = Color.FromArgb(190, 240, 108, 44), Red = Color.FromArgb(200, 232, 56, 30), Blue = Color.FromArgb(130, 140, 205, 228), Honey = Color.FromArgb(150, 240, 180, 86);

    public override void Drop() { base.Drop(); smoke.Dispose(); coals.Dispose(); flame.Dispose(); coil.Dispose(); Canvas.Forget(told); if (told != null) told.Dispose(); told = null; tellKey = ""; Canvas.Forget(column); if (column != null) column.Dispose(); column = null; columnKey = ""; }

    public override void Move(Canvas c, Scene s)
    {
        smoke.Begin(s.K); if (s.Mode == 3) { double turn = s.Turn; if (Pace(s) == 0) s.Turn = 4; try { Shade(c, s); } finally { s.Turn = turn; } return; } if (s.Mode == 0) Stick(c, s); else if (s.Mode == 1) Pot(c, s); else Hang(c, s);
    }
    void Show(Canvas c, Color thin, Color thick, double strong) { c.Put(smoke.Colored(thin, thick, strong), c.P(Stage.X), c.P(Stage.Y)); }
    /// <summary>Smoke that rises from this place and spreads out. `wide`: also the two veils beside the first one.</summary>
    void Rise(Scene s, float x, float y, double power, bool wide)
    {
        double t = s.Turn, flash = s.Flash; float foot = y - 44, side = x - X;
        // Each veil goes its own way, further the higher it is. Lighter parts wander up with it.
        for (int n = 0; n < (wide ? 2 : 1); n++)
        {
            int own = n; smoke.Add("smoke" + (n + 1), 404, r => 404 - foot + r, r => { double up = foot - r, most = Math.Min(9, up * .07); return side + most * Math.Sin(up / 47 - t * (own == 0 ? .75 : .55) + own * 2) + most * .4 * Math.Sin(up / 23 - t * 1.15 + own); },
                r => { double up = foot - r; return power * Soft((r - 3) / 135) * Clamp(up / 5) * (.86 + .16 * Math.Sin(up / 31 - t * 1.3 + own * 1.4) + flash * .5 * Math.Exp(-Math.Pow((up - (1 - flash) * 190) / 46, 2))); });
        }
    }
    /// <summary>Light that runs along the smoke into its spiral.</summary>
    static int[] Wave(double t, double turns, double flash) { int[] w = new int[256]; for (int n = 0; n < 256; n++) { double at = n / 255.0; w[n] = (int)(256 * (.84 + .17 * Math.Sin(at * turns * 2 * Math.PI - t * 1.25) + flash * .55 * Math.Exp(-Math.Pow((at - (1 - flash) * 1.1) / .13, 2)))); } return w; }

    static Bitmap Wood(Scene s) { return Art.Made("wood", Math.Max(3, P(5.4f, s)), P(Ash - Top + 6, s), g => { using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(-1, 0, g.VisibleClipBounds.Width + 2, 9), Hex(0x957f66), Hex(0x352b23), 0f) { InterpolationColors = new ColorBlend { Colors = new[] { Hex(0x957f66), Hex(0x6b5a48), Hex(0x352b23) }, Positions = new[] { 0, .45f, 1 } } }) g.FillRectangle(b, g.VisibleClipBounds); }); }
    static void Thing(Canvas c, string file, float x, float y, float w, float h, double strong = 1) { c.Put(Art.Picture("incense-" + file + ".png", c.P(w), c.P(h)), c.P(x), c.P(y), strong); }

    /// <summary>Cultivation: what is left of the stick is the time until the alert.</summary>
    void Stick(Canvas c, Scene s)
    {
        bool off = s.Act == Act.Off, seek = s.Act == Act.Seek; float y = off || seek ? Top : (float)(Ash - 3 - (Ash - 3 - Top) * Clamp(s.Level));
        if (s.Act == Act.Stop)
        {
            // It is burnt down, and only the ash glows.
            double beat = s.Beat(5); Rise(s, X, Ash - 2, .5, false); Glow(c, Red, X, Ash, 66, .55 + .45 * beat); Show(c, Hex(0xcfc0b8), Hex(0xefe2da), .55); Thing(c, "hot", 312, 408, 120, 68); Glow(c, Color.FromArgb(220, 255, 120, 70), X, Ash, 30, .2 + .6 * beat); return;
        }
        Color ember = s.Cold ? Blue : Warm; double low = Clamp(1 - s.Level);
        if (!off)
        {
            if (seek) Rise(s, X, y - 4, .4, false);
            else if (s.Act == Act.Pause) Rise(s, X, y - 15, .6, false);
            else if (s.Cold) Spiral(s, y - 5);
            else Rise(s, X, y - 4, .98 - .3 * low, true);
            if (s.Act != Act.Pause) Glow(c, ember, X, y, 68, (seek ? .35 + .35 * s.Beat(2.2) : .62 + .08 * s.Beat(1.1)) + .38 * s.Flash);
            if (s.Cold && s.Act == Act.Run) Glow(c, Color.FromArgb(70, 120, 190, 214), 346, 136, 62, .8 + .2 * s.Flash);
            if (s.Cold) Show(c, Hex(0xa9d2e2), Hex(0xe2f5fc), .78); else Show(c, Hex(0xdcd6cd), Hex(0xf6f1e8), .62);
        }
        Thing(c, "bowl", 312, 408, 120, 68); Bitmap wood = Wood(s); int top = c.P(y), foot = c.P(Ash); if (foot > top) c.Put(wood, new Rectangle(c.P(X) - wood.Width / 2, top, wood.Width, foot - top), new Rectangle(0, 0, wood.Width, foot - top));
        if (off) { using (SolidBrush b = new SolidBrush(Hex(0xc0aa8c))) c.G.FillEllipse(b, X - 2.7f, y - 1, 5.4f, 2.2f); return; }
        if (s.Act == Act.Pause) { Thing(c, "bell", X - 14, y - 20, 28, 36); return; }
        Ember(c, s, y, seek ? .5 + .5 * s.Beat(2.2) : 1);
        if (!seek) { Sparks(c, s, y); if (s.Mode == 0 && y < Ash - 12) Left(c, s, y); }
        else for (int n = 0; n < 14; n++) { double a = s.Turn * 2.6 + n * .11; Dot(c.G, Ink.Fade(Hex(0xffe2b8), .04 + .065 * n), X + 17 * (float)Math.Cos(a), y - 1 + 5.5f * (float)Math.Sin(a), .7f + .07f * n); }
    }
    /// <summary>The glowing end, and the ash that still hangs on it.</summary>
    static void Ember(Canvas c, Scene s, float y, double strong)
    {
        bool cold = s.Cold; int w = c.P(24), h = c.P(40);
        c.Put(Art.Made("ember" + cold, w, h, g =>
        {
            g.ScaleTransform(s.K, s.K); g.TranslateTransform(6, 32); using (Pen p = new Pen(Hex(cold ? 0xc3cfd4 : 0xc9c3ba), 3.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawBezier(p, 0, -5, -.5f, -13, 1, -19, 7, -25);
            using (GraphicsPath p = Ink.Box(new RectangleF(-3.2f, -6, 6.4f, 11), 2.6f)) using (SolidBrush b = new SolidBrush(Hex(0xff8a3d))) g.FillPath(b, p); using (GraphicsPath p = Ink.Box(new RectangleF(-1.7f, -4, 3.4f, 7), 1.6f)) using (SolidBrush b = new SolidBrush(Hex(0xffe8c4))) g.FillPath(b, p);
        }), c.P(X) - c.P(6), c.P(y) - c.P(32), strong);
    }
    /// <summary>A few are always there, and a gain throws up more of them.</summary>
    static void Sparks(Canvas c, Scene s, float y)
    {
        Color own = Hex(s.Cold ? 0xc8ecfa : 0xffb067);
        for (int n = 0; n < 3; n++) { double t = (s.Turn * .23 + n * .37) % 1, a = n * 2.4 + Math.Floor(s.Turn * .23 + n * .37); Dot(c.G, Ink.Fade(own, .85 * (1 - t) * Clamp(t * 8)), X + (float)(Math.Sin(a * 1.7) * (4 + 20 * t)), y - 12 - (float)(82 * t), 1.5f - (float)t * .7f); }
        if (s.Flash > 0) for (int n = 0; n < 9; n++) { double t = 1 - s.Flash, a = (n * 137.5 % 100) / 100, far = 26 + 60 * a, way = 1 - Math.Pow(1 - t, 2.2); Dot(c.G, Ink.Fade(own, .95 * s.Flash), X + (float)((n - 4) * 6.4 * way + 3 * Math.Sin(n + t * 5)), y - 8 - (float)(far * way), 1.9f - (float)t); }
    }
    /// <summary>The seconds until the alert, beside the ember. They are kept until they change.</summary>
    Bitmap told; string tellKey = "";
    void Left(Canvas c, Scene s, float y)
    {
        string say = (int)Math.Ceiling(s.Level * s.Wait - .02) + " s", key = say + s.K + s.Cold;
        if (key != tellKey) { Canvas.Forget(told); if (told != null) told.Dispose(); told = Canvas.New(c.P(48), c.P(22)); tellKey = key; using (Graphics g = Graphics.FromImage(told)) { Ink.Smooth(g); g.ScaleTransform(s.K, s.K); using (Font f = Ink.Font(13.4f)) Ink.Spaced(g, say, f, Hex(s.Cold ? 0xdff1f7 : 0xffe9d2), 1, Ink.Middle(f, 11), 0, 0); } }
        c.Put(told, c.P(X + 13), c.P(y) - c.P(11));
    }
    /// <summary>Qi: up and into a spiral. Its lower part gets longer while the stick burns down.</summary>
    void Spiral(Scene s, float y)
    {
        float foot = y - 44, join = 150; double t = s.Turn;
        smoke.Add("curl", 386, r => r <= join ? r : join + (r - join) * (384 - join) / Math.Max(1, foot - join), r => 2.4 * Math.Sin(r / 38 - t * .8) * Clamp((foot - r) / 50), r => r > foot ? 0 : 1, Wave(t, 3, s.Flash));
    }

    // ---- Alchemy

    /// <summary>The color of a grade.</summary>
    static Color Of(Scene s) { return s.Grade == 'P' ? Ink.Gold : s.Grade == 'G' ? Ink.Good : Ink.Bad; }
    void Pot(Canvas c, Scene s)
    {
        bool cold = s.Act == Act.Off || s.Act == Act.Stop; Graphics g = c.G;
        if (!cold)
        {
            Color own = s.Graded ? Color.FromArgb(150, Of(s)) : Honey; Color thin = Hex(0xefd9ae), thick = Hex(0xfff5de);
            if (s.Act == Act.Fire) Glow(c, Warm, X, 292, 68, .5 + .1 * s.Beat(3));
            else if (s.Act == Act.Ring)
            {
                double near = s.Closing < 0 ? 0 : 1 - Clamp(s.Closing); float r = (float)(70 - 32 * near); Glow(c, own, Land.X, Land.Y, 76, .3 + .3 * near + .4 * s.Flash);
                smoke.Add("stem", 352, y => y - 1, y => (r - 70) * Soft((292 - y) / 190), y => .95 * Clamp((y - 97) / 26), null); smoke.Ring(Land.X - 284, Land.Y - 44, r, s.Turn); Show(c, thin, thick, .66);
                Dot(g, Hex(0x17130e), Land.X, Land.Y, 38); using (Pen p = new Pen(s.Graded ? Of(s) : Hex(0xe9b65e), s.Graded ? 3.6f : 2.4f)) g.DrawEllipse(p, Land.X - 38, Land.Y - 38, 76, 76);
                if (s.Graded && s.Flash > 0) Dot(g, Ink.Fade(Of(s), .45 * s.Flash), Land.X, Land.Y, 37); if (s.Closing >= 0) using (Pen p = new Pen(Hex(0xfff6e2), 3.2f)) g.DrawEllipse(p, Land.X - r, Land.Y - r, 2 * r, 2 * r);
            }
            else if (s.Act == Act.Pill) { Glow(c, own, Orb.X, Orb.Y, 72, .7 + .3 * s.Flash); smoke.Add("halo", 352, y => y - 1, y => 1.6 * Math.Sin(y / 40 - s.Turn * .8) * Clamp((350 - y) / 60), y => y > 351 ? 0 : 1, Wave(s.Turn, 3, s.Flash)); Show(c, thin, thick, .66); int d = c.P(56), up = P((float)(2 * Math.Sin(s.Turn * 1.3)), s); c.Put(Art.Picture("incense-pill.png", d, d), c.P(Orb.X) - d / 2, c.P(Orb.Y) - d / 2 + up); }
            else { Rise(s, X, PotRim + 2, .8, true); Show(c, thin, thick, .55); }
            // The fire below the cauldron.
            Glow(c, Warm, X, 451, 28, .2 + .55 + .16 * Math.Sin(s.Turn * 5.3) * Math.Sin(s.Turn * 3.1)); c.Put(Coals(s), c.P(X - 28), c.P(440));
        }
        else if (s.Act == Act.Stop) Glow(c, Red, X, 451, 28, .2 + .45 + .3 * s.Beat(1.6));
        Thing(c, "pot", 312, 366, 120, 112); if (!cold) using (SolidBrush b = new SolidBrush(Ink.Fade(Hex(0xe7902f), .72 + .1 * s.Beat(2)))) g.FillEllipse(b, X - 34, PotRim - 3.6f, 68, 8);
        if (s.Act == Act.Fire) Fire(c, s);
    }
    static readonly int[] Heat = Smoke.Colors(Color.FromArgb(0, 150, 46, 20), Color.FromArgb(215, 176, 62, 26), Color.FromArgb(255, 238, 120, 44), Color.FromArgb(255, 255, 186, 92), Color.FromArgb(255, 255, 243, 208)), Jade = Smoke.Colors(Color.FromArgb(0, 40, 92, 66), Color.FromArgb(215, 46, 110, 78), Color.FromArgb(255, 74, 152, 108), Color.FromArgb(255, 134, 208, 158), Color.FromArgb(255, 222, 250, 224));
    Bitmap Coals(Scene s)
    {
        double t = s.Turn; return coals.Shown(s.K, "coals", 34, y => y, y => (34 - y) * .13 * Math.Sin(t * 5 + y / 7), y => .9 + .14 * Math.Sin(t * 7 + y / 5), y => Heat);
    }
    readonly Smoke coals = new Smoke(new Size(56, 34)), flame = new Smoke(new Size(120, 322));
    static float Level(double at) { return Low + High * (float)Clamp(at); }
    /// <summary>The bar of the game is the height of the flame: the same place there and here. In the zone the fire has the color of jade.</summary>
    void Fire(Canvas c, Scene s)
    {
        const float From = 72; Graphics g = c.G; double t = s.Turn, a = s.Zone ? Level(s.Top) - From : -1, b = s.Zone ? Level(s.Bottom) - From : -1; float left = X - 46;
        if (s.Zone) using (SolidBrush f = new SolidBrush(Color.FromArgb(s.Inside ? 205 : 150, 28, 54, 41))) g.FillRectangle(f, left, (float)a + From, 92, (float)(b - a));
        double tall = 1.066 + .035 * Math.Sin(t * 3.7) + .025 * Math.Sin(t * 6.1);
        c.Put(flame.Shown(s.K, "flame", 336, y => 332 - (322 - y) * tall, y => { double up = (322 - y) / 322; return 9 * up * Math.Sin(up * 6 - t * 5) + 4 * up * Math.Sin(up * 13 - t * 8.3); }, y => .97 + .05 * Math.Sin(t * 9 - y / 30), y => y >= a && y < b ? Jade : Heat), c.P(X - 60), c.P(From));
        if (s.Zone) using (SolidBrush f = new SolidBrush(Hex(0xc4f2cc))) foreach (double y in new[] { a, b }) g.FillRectangle(f, left - 2, (float)y + From - 1.1f, 96, 2.2f);
        if (s.Ball < 0) return; float at = Level(s.Ball); Dot(g, Color.FromArgb(120, 15, 24, 19), X, at + 1, 14.5f); Dot(g, s.Inside ? Hex(0xff8a3d) : Hex(0xe8402a), X, at, 11); Dot(g, s.Inside ? Hex(0xfff4d8) : Hex(0xffd2c4), X, at, 7);
    }

    // ---- Macros

    /// <summary>A round burns the coil from its low end up. While it records, the coil grows from the top.</summary>
    void Hang(Canvas c, Scene s)
    {
        bool play = s.Act == Act.Play, tape = s.Act == Act.Tape, broken = s.Act == Act.Stop, seek = s.Act == Act.Seek; double left = play ? 1 - Clamp(s.Swept) : tape ? Math.Max(.012, s.Ms % 60000 / 60000.0) : s.Act == Act.Done ? 0 : 1; PointF end = Coil.At(left);
        if (play) { Rise(s, end.X, end.Y, .72, true); Show(c, Hex(0xd6d3ce), Hex(0xf0ede7), .5); } else if (s.Act == Act.Done) { Rise(s, X, Ash - 2, .55, false); Show(c, Hex(0xd6d3ce), Hex(0xf0ede7), .5); }
        if (play) Glow(c, Warm, end.X, end.Y, 56, .75 + .08 * s.Beat(1.3) + .2 * s.Flash); else if (tape || broken) Glow(c, Red, end.X, end.Y, 50, .4 + .5 * s.Beat(2)); else if (seek) Glow(c, Warm, end.X, end.Y, 50, .2 + .5 * s.Beat(2.2));
        Thing(c, "bowl", 312, 408, 120, 68); c.Put(coil.Cut(s.K, left), c.P(Stage.X), c.P(Stage.Y), broken ? .6 : 1); Graphics g = c.G;
        if (play) { for (int n = 0; n < 5; n++) { double t = (s.Turn * .16 + n * .2) % 1; float y = end.Y + 8 + (float)((Ash - 10 - end.Y) * t); if (y < Ash - 6) using (SolidBrush b = new SolidBrush(Ink.Fade(Hex(0xc9c3ba), .75 * Clamp((1 - t) * 4)))) g.FillRectangle(b, end.X + (float)((X - end.X) * t * .5 + 5 * Math.Sin(n * 2.1 + t * 7)), y, 1.4f + n % 3 * .6f, 1.5f); } Dot(g, Hex(0xff8a3d), end.X, end.Y, 4.6f); Dot(g, Hex(0xffe8c8), end.X, end.Y, 2.4f); }
        if (tape) { double beat = s.Beat(2); using (Pen p = new Pen(Ink.Fade(Hex(0xff6a45), .85 - .6 * beat), 1.3f)) { float r = (float)(7.5 + 4 * beat); g.DrawEllipse(p, end.X - r, end.Y - r, 2 * r, 2 * r); } Dot(g, Hex(0xff5a36), end.X, end.Y, 5); }
        if (broken || seek) Dot(g, broken ? Ink.Bad : Ink.Fade(Hex(0xffb067), .4 + .6 * s.Beat(2.2)), end.X, end.Y, 3.8f);
    }

    // ---- The boss

    /// <summary>The middle of its face, and the circle around that.</summary>
    const float FaceX = 364, FaceY = 160, Eye = 34, Out = 32;
    static readonly Color Shadow = Color.FromArgb(150, 150, 96, 196), Spark = Color.FromArgb(210, 255, 112, 46);
    /// <summary>How far each row of the figure drifts to the side: the higher, the further.</summary>
    static double Drift(double r, double t) { double up = Clamp((375 - r) / 330); return up * (2.6 * Math.Sin(r / 64 + t * .8) + 1.3 * Math.Sin(r / 27 + t * 1.45)); }
    /// <summary>The figure. What is loose goes first when it loses its life, and in the end only its face is left on a thin thread of smoke. `power`: how much smoke it is.</summary>
    void Figure(Scene s, double life, double power)
    {
        double t = s.Turn, gone = .84 * (1 - life); int[] w = new int[256]; for (int n = 0; n < 256; n++) w[n] = (int)(256 * Soft((n / 255.0 - gone + .05) / .2));
        smoke.Add("boss", 404, r => r, r => Drift(r, t), r => power * (.95 + .13 * Math.Sin(r / 34 + t * 1.5) + .06 * Math.Sin(r / 13 + t * 2.6)), w);
        // Loose smoke goes up around it. It is less when there is less of the figure.
        smoke.Add("boss-aura", 404, r => r - (float)(5 * Math.Sin(r / 80 + t * .7)), r => Drift(r, t * 1.2 + 2) * 2.2, r => power * (.35 + .65 * life) * (.62 + .3 * Math.Sin(r / 36 + t * 1.7)) * Clamp((372 - r) / 30), null);
    }
    /// <summary>Its eyes: two embers that never close while it lives.</summary>
    static void Eyes(Canvas c, Scene s, double strong)
    {
        Bitmap b = Art.Made("boss eyes", c.P(64), c.P(40), g =>
        {
            g.ScaleTransform(s.K, s.K); foreach (int side in new[] { -1, 1 })
            {
                Light(g, Color.FromArgb(235, 255, 86, 30), 32 + side * 6.4f, 20, 15); GraphicsState was = g.Save(); g.TranslateTransform(32 + side * 6.4f, 20); g.ScaleTransform(side, 1); g.RotateTransform(-24);
                using (GraphicsPath p = Art.Shape("M -4.800 .300 C -2 -2.600 2 -2.700 5.200 -.800 C 2.600 2 -1.800 2.300 -4.800 .300 Z")) using (SolidBrush f = new SolidBrush(Hex(0xff7a34))) g.FillPath(f, p);
                using (GraphicsPath p = Art.Shape("M -3 .200 C -1.200 -1.500 1.200 -1.600 3.400 -.500 C 1.600 1.100 -1 1.300 -3 .200 Z")) using (SolidBrush f = new SolidBrush(Hex(0xfff0d0))) g.FillPath(f, p); g.Restore(was);
            }
        }); c.Put(b, c.P((float)(FaceX + Drift(116, s.Turn) - 32)), c.P(FaceY - 20.5f), Math.Min(1, strong));
    }
    static RectangleF Circle(float r) { return new RectangleF(FaceX - r, FaceY - r, 2 * r, 2 * r); }
    void Shade(Canvas c, Scene s)
    {
        Graphics g = c.G; Color thin = Hex(0x9a80b8), thick = Hex(0xf3e9fb), pale = Hex(0xdcd4e2);
        if (s.Act == Act.Off || s.Act == Act.Stop)
        {
            // The ticket stands in the cold ash. When something went wrong, its fire has gone out.
            if (s.Act == Act.Stop) Glow(c, Red, X, 416, 54, .5); Thing(c, "bowl", 312, 408, 120, 68); Slip(c, s, s.Act == Act.Stop ? .42 : 0, false, s.Act == Act.Stop ? .95 : .8); return;
        }
        double life = s.Health < 0 ? 1 : Clamp(s.Health);
        if (s.Act == Act.Seek) { double near = s.Beat(1.1); Rise(s, X, Ash - 2, .42, false); Figure(s, .42, .1 + .26 * near); Show(c, thin, thick, .7); Eyes(c, s, .1 + .75 * near * near); Thing(c, "bowl", 312, 408, 120, 68); Glow(c, Warm, X, Ash, 24, .35 + .3 * near); return; }
        if (s.Act == Act.Summon)
        {
            double at = s.Still ? .5 : s.Turn / 4.2 % 1, burnt = Clamp(at / .84), leave = at > .84 ? 1 - (at - .84) / .16 : 1; float y = (float)(Tip + (Ash - Tip) * burnt);
            Rise(s, X, Math.Min(Ash - 2, y + 2), .5 + .2 * burnt, false); Figure(s, .25 + .5 * burnt, .62 * Soft(burnt * 1.2) * leave); if (burnt < 1) Glow(c, Warm, X, y, 58, .8 + .12 * s.Beat(5)); Show(c, thin, thick, .78); Eyes(c, s, Soft((burnt - .45) * 2) * leave);
            Thing(c, "bowl", 312, 408, 120, 68); if (burnt < 1) Slip(c, s, burnt, true, 1); Embers(c, s, X, y, 6, 15); return;
        }
        if (s.Act == Act.Done)
        {
            // One clean cut, and both halves drift apart.
            double f = s.Flash, apart = f * f; smoke.Add("boss-cut", 404, r => r, r => (25 * Soft((r - 165) / 62) - 13) * apart * Clamp((375 - r) / 120) + Drift(r, s.Turn * .8) * 1.8, r => (.62 + .4 * f) * (.94 + .1 * Math.Sin(r / 30 + s.Turn)), null); Show(c, Hex(0xa99bb4), Hex(0xf4eef8), .62);
            Thing(c, "bowl", 312, 408, 120, 68); if (f <= 0) return; double way = 1 - f; float x0 = 294, y0 = 272, x1 = 434, y1 = 207, to = (float)Clamp(way * 5); using (Pen p = new Pen(Ink.Fade(Hex(0xffe9c4), .34 * f * f * f), 9) { StartCap = LineCap.Triangle, EndCap = LineCap.Triangle }) g.DrawLine(p, x0, y0, x0 + (x1 - x0) * to, y0 + (y1 - y0) * to); using (Pen p = new Pen(Ink.Fade(Color.White, f * f), (float)(.4 + 2.8 * f)) { StartCap = LineCap.Triangle, EndCap = LineCap.Triangle }) g.DrawLine(p, x0, y0, x0 + (x1 - x0) * to, y0 + (y1 - y0) * to); return;
        }
        bool check = s.Act == Act.Check; float far = (float)Clamp(s.Far), ring = Eye + Out * (1 - far); double wild = s.Still ? .4 : Math.Pow(.5 + .5 * Math.Sin(s.Turn * 1.9), 3);
        Figure(s, life, (.62 + .38 * life) * (check ? .8 : 1) * (1 + .1 * wild) + .25 * s.Flash); if (check) smoke.Ring(FaceX - 284, FaceY - 44, s.Mash ? Eye : ring, s.Turn, s.Mash ? far : 1);
        Glow(c, Shadow, FaceX, 194, 78, (.25 + .5 * life) * (check ? .7 : 1)); Glow(c, Warm, X, Ash - 2, 52, .45 + .12 * s.Beat(1.3)); if (s.Flash > 0) Glow(c, Honey, FaceX, FaceY, 74, s.Flash); Show(c, thin, thick, .86);
        Eyes(c, s, (.62 + .2 * life + .3 * wild) * (check ? .85 : 1)); Thing(c, "hot", 312, 408, 120, 68); Embers(c, s, X, Ash - 6, 5, 20);
        if (s.Flash > 0) for (int n = 0; n < 11; n++) { double a = n * 2.399, way = 1 - Math.Pow(s.Flash, 2.2); Dot(g, Ink.Fade(Hex(0xffc887), .95 * s.Flash), FaceX + (float)((14 + (24 + n * 13 % 30) * way) * Math.Cos(a)), FaceY + (float)((14 + (24 + n * 13 % 30) * way) * Math.Sin(a)), 1.8f - (float)way); }
        if (!check)
        {
            Bitmap b = Art.Made("boss lock" + s.Locked, c.P(100), c.P(100), to =>
            {
                to.ScaleTransform(s.K, s.K); to.TranslateTransform(50, 50); RectangleF r = new RectangleF(-Eye, -Eye, 2 * Eye, 2 * Eye); if (!s.Locked) { using (Pen p = new Pen(Hex(0xf1ece4), 1.2f)) for (int n = 0; n < 4; n++) to.DrawArc(p, r, 35 + 90 * n, 20); return; }
                using (Pen p = new Pen(Color.FromArgb(110, 18, 14, 22), 3.4f)) to.DrawEllipse(p, r); using (Pen p = new Pen(Hex(0xf6efe4), 1.4f)) to.DrawEllipse(p, r); using (Pen p = new Pen(Hex(0xfff8ec), 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) for (int n = 0; n < 4; n++) { to.DrawLine(p, Eye - 4, 0, Eye + 6, 0); to.RotateTransform(90); }
            }); c.Put(b, c.P(FaceX - 50), c.P(FaceY - 50), s.Locked ? .95 : .42); return;
        }
        using (Pen p = new Pen(Color.FromArgb(120, 18, 14, 22), 6)) g.DrawEllipse(p, Circle(Eye)); using (Pen p = new Pen(s.Mash ? Ink.Fade(Ink.Gold, .4) : Ink.Gold, s.Mash ? 4 : 2.8f)) g.DrawEllipse(p, Circle(Eye));
        if (!s.Mash) { using (Pen p = new Pen(Hex(0xfff6e2), 3.2f)) g.DrawEllipse(p, Circle(ring)); return; }
        if (far <= 0) return; using (Pen p = new Pen(Hex(0xffd98f), 5.2f)) g.DrawArc(p, Circle(Eye), -90, 360 * far); double end = (360 * far - 90) * Math.PI / 180; Glow(c, Honey, FaceX + Eye * (float)Math.Cos(end), FaceY + Eye * (float)Math.Sin(end), 15, 1); Dot(g, Hex(0xfff6e2), FaceX + Eye * (float)Math.Cos(end), FaceY + Eye * (float)Math.Sin(end), 3.6f);
    }
    /// <summary>A few sparks over a place that burns. `wide`: how far to the sides.</summary>
    static void Embers(Canvas c, Scene s, float x, float y, int many, float wide) { for (int n = 0; n < many; n++) { double t = (s.Turn * .4 + n * .381) % 1; Dot(c.G, Ink.Fade(n % 2 == 0 ? Hex(0xffc887) : Hex(0xff8a48), .9 * (1 - t) * Clamp(t * 6)), x + (float)((n * 37 % 41 / 20.0 - 1) * wide * (.5 + .5 * t) + 3 * Math.Sin(n + t * 5)), y - (float)(46 * t), 1.6f - (float)t * .7f); } }
    /// <summary>Where the ticket begins, and how wide it is.</summary>
    const float Tip = 300, Paper = 34;
    /// <summary>The ticket stands in the ash and burns from its upper end. `burnt`: 0 to 1. `glows`: it burns now.</summary>
    static void Slip(Canvas c, Scene s, double burnt, bool glows, double seen)
    {
        const float H = Ash - Tip; float gone = H * (float)burnt; Bitmap paper = Art.Made("boss slip", c.P(Paper), c.P(H), g =>
        {
            g.ScaleTransform(s.K, s.K); using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(0, -1, Paper, H + 2), Hex(0xeee4d2), Hex(0x9c8f86), 78f)) g.FillRectangle(b, .5f, .5f, Paper - 1, H);
            Color ink = Hex(0x5a3a72); using (Pen p = new Pen(ink, 1.1f)) { g.DrawLines(p, new[] { new PointF(4, H), new PointF(4, 4), new PointF(Paper - 4, 4), new PointF(Paper - 4, H) }); g.DrawLine(p, Paper / 2, 38, Paper / 2, H - 14); }
            // A face with two eyes, and three strokes below it.
            using (Pen p = new Pen(ink, 1.9f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) { g.DrawBezier(p, 9.5f, 12, 7, 24, 11, 32, 17, 35); g.DrawBezier(p, 24.5f, 12, 27, 24, 23, 32, 17, 35); g.DrawLine(p, 11.5f, 20, 15, 22); g.DrawLine(p, 22.5f, 20, 19, 22); foreach (float y in new[] { 48f, 60, 72, 84 }) g.DrawBezier(p, 10, y, 14, y + 4, 20, y + 4, 24, y - 1); }
            using (LinearGradientBrush low = new LinearGradientBrush(new RectangleF(0, H - 27, Paper, 28), Color.FromArgb(0, 30, 26, 28), Color.FromArgb(150, 30, 26, 28), 90f)) g.FillRectangle(low, 0, H - 26, Paper, 26);
        });
        int x = c.P(X - Paper / 2), top = c.P(Tip + gone), cut = top - c.P(Tip), high = paper.Height - cut; if (high > 0) c.Put(paper, new Rectangle(x, top, paper.Width, high), new Rectangle(0, cut, paper.Width, high), seen);
        // A little ash lies around its foot.
        c.Put(Art.Made("boss ash", c.P(48), c.P(10), g => { g.ScaleTransform(s.K, s.K); using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(0, 0, 48, 10), Hex(0xa69f96), Hex(0x8a837b), 90f)) using (GraphicsPath p = Art.Shape("M 3 8 C 6 4 12 5 15 3 C 20 1 27 3 31 2 C 37 3 41 4 45 8 C 36 10 12 10 3 8 Z")) g.FillPath(b, p); }), c.P(X - 24), c.P(Ash - 5)); if (burnt <= 0) return;
        for (int n = 0; n < (glows ? 2 : 1); n++)
        {
            int own = n; Bitmap edge = Art.Made("boss burn" + n + glows, c.P(Paper), c.P(14), g =>
            {
                g.ScaleTransform(s.K, s.K); Random r = new Random(4 + own); PointF[] line = new PointF[13]; for (int i = 0; i < line.Length; i++) line[i] = new PointF(i * Paper / 12, 7 + (float)(2.2 * Math.Sin(i * .95 + own * 2) + 2 * r.NextDouble() - 1));
                using (Pen p = new Pen(Hex(0x1d171b), glows ? 6 : 7.5f) { LineJoin = LineJoin.Round }) { g.TranslateTransform(0, glows ? 1.2f : -.6f); g.DrawLines(p, line); g.TranslateTransform(0, glows ? -1.2f : .6f); } if (!glows) return;
                using (Pen p = new Pen(Hex(0xff7a34), 3.4f) { LineJoin = LineJoin.Round }) g.DrawLines(p, line); using (Pen p = new Pen(Hex(0xffeccb), 1.2f) { LineJoin = LineJoin.Round }) g.DrawLines(p, line);
            }); c.Put(edge, x, top - c.P(7), n == 0 ? 1 : .5 + .5 * Math.Sin(s.Turn * 6));
        }
    }
    /// <summary>Only its head and its shoulders over the bowl.</summary>
    static void TinyShade(Canvas c, Scene s)
    {
        Graphics g = c.G; const float C = 24, Y = 17, R = 11; bool cold = s.Act == Act.Off || s.Act == Act.Stop, check = s.Act == Act.Check; double life = s.Health < 0 ? 1 : Clamp(s.Health);
        if (cold || s.Act == Act.Summon)
        {
            double at = cold ? s.Act == Act.Stop ? .45 : 0 : s.Still ? .4 : s.Turn / 4.2 % 1; float top = 5 + 31 * (float)at; if (s.Act == Act.Stop) Glow(c, Red, C, 34, 20, .7); Thing(c, "bowl", 0, 27, 48, 27.2f); using (SolidBrush b = new SolidBrush(cold ? Hex(0xb3a99d) : Hex(0xe6dccb))) g.FillRectangle(b, C - 6, top, 12, 36 - top);
            using (Pen p = new Pen(Hex(0x5a3a72), 1.2f)) for (float y = 11; y < 34; y += 6) if (y > top + 3) g.DrawLine(p, C - 3, y, C + 3, y); if (!cold) Glow(c, Warm, C, top, 15, .9); if (at > 0) using (Pen p = new Pen(cold ? Hex(0x1d171b) : Hex(0xff9a50), 2)) g.DrawLine(p, C - 6, top, C + 6, top); return;
        }
        bool won = s.Act == Act.Done; double seen = s.Act == Act.Seek ? .25 + .4 * s.Beat(1.1) : won ? .7 : .35 + .6 * life; if (!won) Glow(c, Shadow, C, Y + 2, 23, .4 + .6 * seen);
        Bitmap b0 = Art.Made("tiny shade" + won, c.P(48), c.P(40), to =>
        {
            to.ScaleTransform(s.K, s.K); if (won) to.TranslateTransform(2, -1); using (GraphicsPath p = Art.Shape("M 15 11 C 9 9 7 5 9 0 C 11 5 14 6 18 6.500 C 21 3 27 3 30 6.500 C 34 6 37 5 39 0 C 41 5 39 9 33 11 C 35 16 35 19 37 21 C 43 22 47 26 46 31 C 42 30 39 32 34 38 L 14 38 C 9 32 6 30 2 31 C 1 26 5 22 11 21 C 13 19 13 16 15 11 Z")) using (LinearGradientBrush f = new LinearGradientBrush(new RectangleF(0, -1, 48, 41), Hex(0xd9c6ea), Color.FromArgb(70, 122, 96, 150), 90f)) to.FillPath(f, p);
            using (SolidBrush f = new SolidBrush(Hex(0x1b1620))) to.FillEllipse(f, 18, 8.5f, 12, 17); if (!won) return; to.CompositingMode = CompositingMode.SourceCopy; using (Pen p = new Pen(Color.Transparent, 5)) to.DrawLine(p, -3, 32, 48, 13);
        }); c.Put(b0, 0, c.P(1), seen); Thing(c, "bowl", 0, 27, 48, 27.2f); if (won) { if (s.Flash > 0) using (Pen p = new Pen(Ink.Fade(Color.White, s.Flash), 2)) g.DrawLine(p, 1, 31, 47, 14); return; }
        double eyes = s.Act == Act.Seek ? s.Beat(1.1) : 1; foreach (int side in new[] { -1, 1 }) { Glow(c, Spark, C + side * 3, Y, 6, eyes); using (Pen p = new Pen(Ink.Fade(Hex(0xffe0b0), eyes), 1.7f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(p, C + side * 1.7f, Y + .5f, C + side * 4.2f, Y - .8f); }
        if (s.Flash > 0) Glow(c, Honey, C, Y, 20, s.Flash); if (s.Act == Act.Fight && s.Locked) using (Pen p = new Pen(Hex(0xfff8ec), 1.2f)) { g.DrawEllipse(p, C - R, Y - R, 2 * R, 2 * R); foreach (int n in new[] { -1, 1 }) { g.DrawLine(p, C + n * (R - 2), Y, C + n * (R + 3), Y); g.DrawLine(p, C, Y + n * (R - 2), C, Y + n * (R + 3)); } }
        if (!check) return; float far = (float)Clamp(s.Far); using (Pen p = new Pen(Color.FromArgb(150, 18, 14, 22), 4)) g.DrawEllipse(p, C - R, Y - R, 2 * R, 2 * R); using (Pen p = new Pen(s.Mash ? Ink.Fade(Ink.Gold, .4) : Ink.Gold, 2)) g.DrawEllipse(p, C - R, Y - R, 2 * R, 2 * R);
        if (s.Mash) { if (far > 0) using (Pen p = new Pen(Hex(0xffd98f), 2.8f)) g.DrawArc(p, C - R, Y - R, 2 * R, 2 * R, -90, 360 * far); } else { float r = R + 5.4f * (1 - far); using (Pen p = new Pen(Hex(0xfff6e2), 1.9f)) g.DrawEllipse(p, C - r, Y - r, 2 * r, 2 * r); }
    }

    /// <summary>The small word is warmer when more than half of the time is over.</summary>
    public override void Say(Canvas c, Scene s)
    {
        Color big = s.Color == Ink.Text ? s.Mode == 0 && s.Cold ? Hex(0xf3fbff) : Hex(0xfffaf2) : s.Color == Ink.Dim ? Hex(0xe4ddd2) : s.Color == Ink.Gold ? Hex(0xffe3a4) : s.Color == Ink.Bad ? Hex(0xffd2c2) : s.Color;
        Column(c, s, big, s.Alarm ? Ink.Bad : s.Mode == 0 && s.Act == Act.Run && s.Level < .5 ? Hex(0xffb07c) : s.Mode == 0 && s.Cold && s.Act == Act.Run ? Hex(0xc6dde6) : Hex(0xddd5ca));
    }

    /// <summary>The large word always stands on the same line, whatever is below it.</summary>
    Bitmap column; string columnKey = "";
    void Column(Canvas c, Scene s, Color big, Color small)
    {
        string one = Ink.Calm(s.Big, true), two = Ink.Calm(s.Small, false), three = Ink.Calm(s.Third, false); if (two != "" && three != "" && s.Mode == 0) { two += ", " + three; three = ""; }
        string key = one + "|" + two + "|" + three + "|" + big.ToArgb() + "|" + small.ToArgb() + "|" + s.K;
        if (key != columnKey)
        {
            Canvas.Forget(column); if (column != null) column.Dispose(); column = Canvas.New((int)Math.Ceiling(Words.Width * s.K), (int)Math.Ceiling(Words.Height * s.K)); columnKey = key;
            using (Graphics g = Graphics.FromImage(column))
            {
                Ink.Smooth(g); g.ScaleTransform(s.K, s.K); float size = WordSize; for (; size > 16; size -= 1) using (Font f = Ink.Font(size, true)) if (Ink.Wide(g, one, f, 0) <= Words.Width - 6) break;
                using (Font f = Ink.Font(size, true)) Ink.Spaced(g, one, f, big, 0, Ink.Middle(f, 40), 0, 0); using (Font f = Ink.Font(14.8f)) { Ink.Spaced(g, two, f, small, 1.5f, Ink.Middle(f, 84), 0, 0); Ink.Spaced(g, three, f, small, 1.5f, Ink.Middle(f, 104), 0, 0); }
            }
        }
        c.Put(column, c.P(Words.X), c.P(Words.Y));
    }

    // ---- The small window and the parts

    public override void Tiny(Canvas c, Scene s)
    {
        if (s.Mode == 3) { TinyShade(c, s); return; } Graphics g = c.G; const float C = 24;
        if (s.Mode == 0)
        {
            bool stop = s.Act == Act.Stop, off = s.Act == Act.Off, seek = s.Act == Act.Seek; float y = off || seek ? 13 : (float)(36 - 23 * Clamp(s.Level));
            if (stop) { Glow(c, Red, C, 35, 23, .5 + .5 * s.Beat(5)); Thing(c, "hot", 0, 27, 48, 27.2f); return; }
            Thing(c, "bowl", 0, 27, 48, 27.2f); using (Pen p = new Pen(Hex(0x957f66), 2.4f)) g.DrawLine(p, C, y, C, 32); if (off) return;
            if (s.Act == Act.Pause) { c.Put(Art.Picture("incense-bell.png", c.P(14), c.P(18)), c.P(C - 7), c.P(y - 9)); return; }
            Glow(c, s.Cold ? Blue : Warm, C, y, 17, .8 + .2 * s.Flash); float w = (float)(2.2 * Math.Sin(s.Turn * 1.1)); foreach (float wide in new[] { 3.6f, 1.5f }) using (Pen p = new Pen(Ink.Fade(s.Cold ? Hex(0xd5effa) : Hex(0xf4efe6), wide > 2 ? .16 : .42), wide) { EndCap = LineCap.Round }) g.DrawBezier(p, C, y - 4, C - 5 + w, y - 8, C + 5 + w, y - 11, C + 1 - w, Math.Max(1.5f, y - 18));
            using (Pen p = new Pen(Hex(0xff8a3d), 3.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(p, C, y - 1.6f, C, y + 1.6f); Dot(g, Hex(0xffe8c4), C, y, seek ? (float)(.4 + s.Beat(2.2)) : 1.1f); return;
        }
        if (s.Mode == 1)
        {
            Color own = s.Graded ? Of(s) : Ink.Gold;
            if (s.Act == Act.Ring) { Glow(c, Honey, C, C, 23, .5); Dot(g, Hex(0x17130e), C, C, 10.5f); using (Pen p = new Pen(own, s.Graded ? 2.4f : 1.6f)) g.DrawEllipse(p, C - 10.5f, C - 10.5f, 21, 21); if (s.Closing >= 0) using (Pen p = new Pen(Hex(0xfff6e2), 2)) { float r = (float)(10.5 + 10 * Clamp(s.Closing)); g.DrawEllipse(p, C - r, C - r, 2 * r, 2 * r); } return; }
            if (s.Act == Act.Fire)
            {
                c.Put(Art.Made("tiny fire", c.P(26), c.P(44), to => { using (GraphicsPath p = Art.Shape("M 13 1 C 16 9 25 20 24 32 C 23 40 18 43 13 43 C 8 43 3 40 2 32 C 1 22 8 17 13 1 Z")) using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(0, 0, 26, 45), Hex(0xb03e1a), Hex(0xffca78), 90f)) { to.ScaleTransform(s.K, s.K); to.FillPath(b, p); } }), c.P(11), c.P(2));
                if (s.Zone) { float a = (float)(4 + 40 * s.Top), b = (float)(4 + 40 * s.Bottom); using (SolidBrush f = new SolidBrush(Color.FromArgb(200, 63, 143, 102))) g.FillRectangle(f, 8, a, 32, b - a); using (Pen p = new Pen(Hex(0xc4f2cc), 1.2f)) { g.DrawLine(p, 7, a, 41, a); g.DrawLine(p, 7, b, 41, b); } } if (s.Ball >= 0) { float y = (float)(4 + 40 * s.Ball); Dot(g, s.Inside ? Hex(0xff8a3d) : Hex(0xe8402a), C, y, 4.4f); Dot(g, Hex(0xfff4d8), C, y, 2.4f); } return;
            }
            if (s.Act == Act.Pill) { Glow(c, Honey, C, C, 23, .9); using (Pen p = new Pen(Ink.Fade(Hex(0xfff3d8), .5), 2.2f)) g.DrawArc(p, C - 19, C - 19, 38, 38, (float)(s.Turn * 14 % 360), 300); int d = c.P(28); c.Put(Art.Picture("incense-pill.png", d, d), c.P(C) - d / 2, c.P(C) - d / 2); return; }
            bool cold = s.Act == Act.Off || s.Act == Act.Stop; if (!cold) { Glow(c, Warm, C, 38, 20, .7 + .2 * s.Beat(3)); c.Put(Art.Made("tiny coals", c.P(16), c.P(12), to => { to.ScaleTransform(s.K, s.K); using (GraphicsPath p = Art.Shape("M 2 11 C 0 7 4 6 4 2 C 6 4 7 5 8 0 C 11 4 11 5 13 3 C 15 6 15 9 13 11 Z")) using (SolidBrush b = new SolidBrush(Hex(0xff9a4c))) to.FillPath(b, p); }), c.P(16), c.P(32)); }
            else if (s.Act == Act.Stop) Glow(c, Red, C, 34, 20, .4 + .5 * s.Beat(1.6)); Thing(c, "pot", 0, 3, 48, 44.8f); return;
        }
        // The coil: the front of each turn.
        double left = s.Act == Act.Play ? 1 - Clamp(s.Swept) : s.Act == Act.Tape ? Math.Max(.03, s.Ms % 60000 / 60000.0) : s.Act == Act.Done ? 0 : 1; List<PointF> on = new List<PointF>(), gone = new List<PointF>();
        for (int n = 0; n <= 64; n++) { double q = n / 64.0; PointF at = new PointF(C + (float)((3 + 15 * q) * Math.Cos(8 * Math.PI * q)), 6 + (float)(34 * q + (.8 + 3.4 * q) * Math.Sin(8 * Math.PI * q))); if (q <= left) on.Add(at); if (q >= left) gone.Add(at); }
        PointF tip = on.Count > 0 ? on[on.Count - 1] : gone[0]; if (gone.Count > 1) using (Pen p = new Pen(Ink.Fade(Hex(0xc9c1b5), .28), 1)) g.DrawCurve(p, gone.ToArray()); if (on.Count > 1) using (Pen p = new Pen(s.Act == Act.Off ? Hex(0x8f836f) : Hex(0xb5a88f), 2)) g.DrawCurve(p, on.ToArray());
        if (s.Act == Act.Off || s.Act == Act.Done) return; bool red = s.Act == Act.Tape || s.Act == Act.Stop; Glow(c, red ? Red : Warm, tip.X, tip.Y, 13, red ? .4 + .6 * s.Beat(2) : .9); Dot(g, red ? Hex(0xff5a36) : Hex(0xffa860), tip.X, tip.Y, 2.6f);
    }
    /// <summary>An ember with its smoke.</summary>
    public override void Sample(Graphics g, float x, float y, float r)
    {
        using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(x - r - 1, y - r - 1, 2 * r + 2, 2 * r + 2), Hex(0x77706a), Hex(0x2f2d2b), 90f)) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r);
        using (Pen p = new Pen(Color.FromArgb(225, 240, 235, 226), r * .2f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawBezier(p, x, y + r * .2f, x - r * .75f, y - r * .15f, x + r * .6f, y - r * .4f, x + r * .02f, y - r * .74f); using (Pen p = new Pen(Hex(0xc0a688), r * .2f)) g.DrawLine(p, x, y + r * .3f, x, y + r * .92f); Dot(g, Hex(0xff8a3d), x, y + r * .3f, r * .25f);
    }

    /// <summary>A button is as round as it is high.</summary>
    public override GraphicsPath Button(RectangleF r, float k, bool right) { return Ink.Box(r, r.Height / 2); }
    public override GraphicsPath Box(RectangleF r, float k) { return Ink.Box(r, Math.Abs(r.Width - r.Height) < 1 ? r.Height / 2 : Math.Min(Corner * k, Math.Min(r.Width, r.Height) / 2)); }
    /// <summary>A bright dot and an empty one.</summary>
    public override void Mark(Graphics g, float x, float y, float r, double on, Color c, Color off, double seen)
    {
        if (on < 1) { float s = r * .74f; using (Pen p = new Pen(Ink.Fade(off, seen * (1 - on)), r * .3f)) g.DrawEllipse(p, x - s, y - s, 2 * s, 2 * s); }
        if (on > 0) Dot(g, Ink.Fade(c == Ink.Good ? Ink.Text : Ink.Mix(c, Ink.Text, .25), seen * on), x, y, r * (float)(.5 + .32 * on));
    }
    public override void Switch(Graphics g, float right, float y, float k, double at, Color c, bool lit, double seen)
    {
        float w = 36 * k, h = 19 * k, x = right - w + (float)(9.5 + 17 * at) * k;
        using (GraphicsPath p = Ink.Box(new RectangleF(right - w, y - h / 2, w, h), h / 2)) using (SolidBrush b = new SolidBrush(Ink.Fade(Hex(0x8a8179), at * seen))) using (Pen l = new Pen(Ink.Fade(lit ? Ink.Text : Hex(0x7a736b), lit ? .8 : 1), 1.2f * k)) { if (at > 0) g.FillPath(b, p); if (at < 1 || lit) g.DrawPath(l, p); }
        Dot(g, Ink.Fade(Ink.Mix(Hex(0x9d948a), Ink.Text, at), at * seen + (1 - at)), x, y, (float)(5.6 + 1.6 * at) * k);
    }
    public override void Slide(Graphics g, float x0, float x1, float x, float y, float k, Color c, bool on, bool focus)
    {
        using (Pen back = new Pen(Ink.Line, 2.2f * k) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(back, x0 + k, y, x1 - k, y); if (x > x0 + 2 * k) using (Pen p = new Pen(on ? Hex(0xd8d0c5) : Ink.Dim, 2.2f * k) { StartCap = LineCap.Round }) g.DrawLine(p, x0 + k, y, x, y);
        Handle(g, x, y, k, c, on, focus);
    }
    /// <summary>A dot below the middle of the name.</summary>
    public override void Under(Graphics g, float x, float wide, float y, float k, Color c, bool mode) { Dot(g, c, x + wide / 2, y + (mode ? 4 : 2.6f) * k, 2.4f * k); }
    /// <summary>One color that is the same as that of the fields of Windows in it.</summary>
    public override void Field(Graphics g, RectangleF r, float k, Color line, float thick, double fill, Color with)
    {
        using (GraphicsPath p = Box(r, k)) using (SolidBrush b = new SolidBrush(fill > 0 ? Ink.Mix(Ink.Paper, with, fill) : Ink.Paper)) using (Pen l = new Pen(line, thick * k)) { g.FillPath(b, p); g.DrawPath(l, p); }
    }
    public override void Chosen(Graphics g, RectangleF r, float k, Color c, bool row)
    {
        using (GraphicsPath p = Ink.Box(r, Math.Min((row ? 16 : Corner) * k, r.Height / 2))) { using (SolidBrush b = new SolidBrush(Ink.Fade(Ink.Text, row ? .13 : .07))) g.FillPath(b, p); if (!row) using (Pen l = new Pen(c, 1.2f * k)) g.DrawPath(l, p); }
    }
}

/// <summary>Smoke and flames out of a few gray pictures. For each moment its rows are moved a little to the side, so it drifts without being drawn anew. That is quick: some additions for each point.</summary>
class Smoke : IDisposable
{
    /// <summary>A picture in the size of the window. `Way`: how far along the smoke each point is.</summary>
    class Veil { public int W, H; public byte[] Light, Way; }
    readonly Size at; float k; int w, h; int[] sum, line; Bitmap picture; readonly Dictionary<string, Veil> veils = new Dictionary<string, Veil>(); int first, last, oldFirst, oldLast; byte[] far, angle; float ringAt;
    /// <summary>`at`: how large it is at 100 %.</summary>
    public Smoke(Size at) { this.at = at; }
    /// <summary>Nothing is there yet.</summary>
    public void Begin(float scale)
    {
        if (picture == null || k != scale) { Dispose(); k = scale; w = (int)Math.Round(at.Width * k); h = (int)Math.Round(at.Height * k); sum = new int[w * h]; line = new int[w]; picture = Canvas.New(w, h); oldFirst = 0; oldLast = h; }
        else if (last > first) Array.Clear(sum, first * w, (last - first) * w);
        first = h; last = 0;
    }
    Veil Of(string name, int high)
    {
        Veil v; if (veils.TryGetValue(name, out v)) return v;
        Bitmap b = Art.Picture("incense-" + name + ".png", w, (int)Math.Round(high * k)); v = new Veil { W = b.Width, H = b.Height, Light = Art.Light(b) };
        if (name == "curl") v.Way = Along(v, 384, 62, 92, 50, 7, 1.72, 150); if (name == "halo") v.Way = Along(v, 350, 72, 106, 57, 45, 1.96, 150); if (name == "boss") v.Way = Art.Light(Art.Picture("incense-boss-way.png", v.W, v.H)); return veils[name] = v;
    }
    /// <summary>The same line that the smoke was drawn along: up from the ember, and then around.</summary>
    byte[] Along(Veil v, float foot, float cx, float cy, float r0, float r1, double turns, int n)
    {
        List<PointF> all = new List<PointF>(); for (int i = 0; i <= 90; i++) { double q = i / 90.0, o = 1 - q, m1 = 3 * q * o * o, m2 = 3 * q * q * o, m3 = q * q * q; all.Add(new PointF((float)(88 * (o * o * o + m1) + (cx + r0) * (m2 + m3)), (float)(foot * o * o * o + (foot - (foot - cy) * .45) * m1 + (cy + (foot - cy) * .5) * m2 + cy * m3))); }
        for (int i = 1; i <= n; i++) { double a = 2 * Math.PI * turns * i / n, r = r0 + (r1 - r0) * i / n; all.Add(new PointF(cx + (float)(r * Math.Cos(a)), cy - (float)(r * Math.Sin(a)))); }
        double whole = 0, gone = 0; for (int i = 1; i < all.Count; i++) whole += Far(all[i - 1], all[i]);
        using (Bitmap b = new Bitmap(v.W, v.H, PixelFormat.Format32bppRgb)) using (Graphics g = Graphics.FromImage(b))
        {
            g.ScaleTransform(k, k); for (int i = 1; i < all.Count; i++) { gone += Far(all[i - 1], all[i]); int n0 = (int)(255 * gone / whole); using (Pen p = new Pen(Color.FromArgb(n0, n0, n0), 30) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(p, all[i - 1], all[i]); }
            return Art.Light(b);
        }
    }
    static double Far(PointF a, PointF b) { return Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y)); }

    /// <summary>One veil more. All for the row at this height, at 100 %: `from`: which row of the picture is there, `side`: how far it is moved, `power`: how strong it is. `wave`: the light along it, 256 as it is.</summary>
    public void Add(string name, int high, Func<float, float> from, Func<float, double> side, Func<float, double> power, int[] wave)
    {
        Veil v = Of(name, high); byte[] light = v.Light, way = wave == null ? null : v.Way;
        for (int y = 0; y < h; y++)
        {
            float r = (y + .5f) / k; int row = (int)Math.Floor(from(r) * k); if (row < 0 || row >= v.H) continue; int p = (int)(256 * power(r)); if (p <= 0) continue;
            if (y < first) first = y; if (y >= last) last = y + 1;
            double s = side(r) * k; int whole = (int)Math.Floor(s), part = (int)((s - whole) * 256), rest = 256 - part, a = Math.Max(0, whole + 1), b = Math.Min(w, whole + v.W), to = y * w + a, of = row * v.W + a - whole;
            for (int x = a; x < b; x++, to++, of++) { int l = light[of] * rest + light[of - 1] * part; if (l == 0) continue; l = (l >> 8) * p >> 8; sum[to] += way == null ? l : l * wave[way[of]] >> 8; }
        }
    }
    public void Add(string name, int high, Func<float, float> from, Func<float, double> side, Func<float, double> power) { Add(name, high, from, side, power, null); }

    /// <summary>A ring of smoke of any size, for the game. Its hairs wave a little. `part`: how much of it is there, from the top around.</summary>
    public void Ring(float cx, float cy, float r, double t, double part = 1)
    {
        int side = Math.Min(w, (int)(156 * k)), top = (int)((cy - 78) * k); double mx = cx * k, my = 78 * k;
        if (far == null || ringAt != cx) { ringAt = cx; far = new byte[side * side]; angle = new byte[side * side]; for (int y = 0; y < side; y++) for (int x = 0; x < side; x++) { double dx = x + .5 - mx, dy = y + .5 - my; far[y * side + x] = (byte)Math.Min(255, Math.Sqrt(dx * dx + dy * dy) / k * 3); angle[y * side + x] = (byte)((Math.Atan2(dy, dx) / (2 * Math.PI) + 1) % 1 * 255); } }
        int[] hair = new int[96]; for (int n = 0; n < 96; n++) { double d = (n - 48) / 3.0; hair[n] = (int)(120 * Math.Exp(-d * d / 26) + 70 * Math.Exp(-(d - 5) * (d - 5) / 1.6) + 60 * Math.Exp(-(d + 4.4) * (d + 4.4) / 1.4)); }
        int[] bend = new int[256], glow = new int[256]; for (int n = 0; n < 256; n++) { double a = n * Math.PI / 127.5; bend[n] = (int)(3 * (r + 1.3 * Math.Sin(3 * a + t * 1.3) + .8 * Math.Sin(5 * a - t * 1.9))) - 48; glow[n] = part < 1 && (n / 255.0 + .25) % 1 > part ? 0 : (int)(256 * (.82 + .2 * Math.Sin(2 * a - t * 2.2))); }
        for (int y = 0; y < side; y++)
        {
            int to = (top + y) * w; if (top + y < 0 || top + y >= h) continue;
            for (int x = 0; x < side; x++) { int i = y * side + x, n = angle[i], d = far[i] - bend[n]; if (d > 0 && d < 95) sum[to + x] += hair[d] * glow[n] >> 8; }
        }
        first = Math.Min(first, Math.Max(0, top)); last = Math.Max(last, Math.Min(h, top + side));
    }

    /// <summary>The whole picture in one color. `strong`: how much of it, 0 to 1.</summary>
    public Bitmap Colored(Color thin, Color thick, double strong)
    {
        string key = thin.ToArgb() + "|" + thick.ToArgb() + "|" + strong; int[] c; if (!palettes.TryGetValue(key, out c)) { c = new int[256]; for (int n = 0; n < 256; n++) c[n] = Flat(Color.FromArgb((int)(n * strong), Ink.Mix(thin, thick, n / 255.0))); palettes[key] = c; }
        return Paint(y => c);
    }
    static readonly Dictionary<string, int[]> palettes = new Dictionary<string, int[]>();
    /// <summary>One picture of its own, with the colors of `of` for each row.</summary>
    public Bitmap Shown(float scale, string name, int high, Func<float, float> from, Func<float, double> side, Func<float, double> power, Func<float, int[]> of) { Begin(scale); Add(name, high, from, side, power, null); return Paint(of); }
    public Bitmap Shown(float scale, string name, int high, Func<float, double> from, Func<float, double> side, Func<float, double> power, Func<float, int[]> of) { return Shown(scale, name, high, y => (float)from(y), side, power, of); }
    Bitmap Paint(Func<float, int[]> of)
    {
        int a = Math.Min(first, oldFirst), b = Math.Max(last, oldLast); oldFirst = first; oldLast = last; if (b <= a) return picture;
        BitmapData d = picture.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
        for (int y = a; y < b; y++) { int[] c = of((y + .5f) / k); int i = y * w; for (int x = 0; x < w; x++, i++) line[x] = c[sum[i] > 255 ? 255 : sum[i]]; Marshal.Copy(line, 0, d.Scan0 + y * d.Stride, w); }
        picture.UnlockBits(d); return picture;
    }
    static int Flat(Color c) { return c.A << 24 | c.R * c.A / 255 << 16 | c.G * c.A / 255 << 8 | c.B * c.A / 255; }
    /// <summary>256 colors with these in between, from nothing to the brightest.</summary>
    public static int[] Colors(params Color[] c)
    {
        int[] all = new int[256]; for (int n = 0; n < 256; n++) { double at = n / 255.0 * (c.Length - 1); int i = Math.Min(c.Length - 2, (int)at); at -= i; Color a = c[i], b = c[i + 1]; all[n] = Flat(Color.FromArgb((int)(a.A + (b.A - a.A) * at), Ink.Mix(a, b, at))); } return all;
    }
    public void Dispose() { Canvas.Forget(picture); if (picture != null) picture.Dispose(); picture = null; veils.Clear(); far = angle = null; sum = null; first = last = 0; }
}

/// <summary>A coil of incense that hangs on a thread. It is drawn once, with a second one of dashes for what is burnt, and each point knows how far along the coil it is.</summary>
class Coil : IDisposable
{
    const int Turns = 8, Parts = Turns * 48; const float X = 372, Y = 104, W = 156, H = 433;
    Bitmap picture; float k; int w, h, now; int[] whole, burnt, order, mixed;
    /// <summary>`part`: 0 at the thread, 1 at the low end.</summary>
    public static PointF At(double part) { double a = 2 * Math.PI * Turns * part, r = 6 + 40 * Math.Pow(Math.Max(0, part), .85); return new PointF(X + (float)(r * Math.Cos(a)), Y + (float)(280 * part + r * .25 * Math.Sin(a))); }
    static bool Behind(double part) { return Math.Sin(2 * Math.PI * Turns * part) < -.02; }
    public Bitmap Cut(float scale, double part)
    {
        if (picture == null || k != scale) Make(scale); int to = (int)(part * Parts) + 1; if (to == now) return picture; now = to;
        for (int n = 0; n < order.Length; n++) mixed[n] = order[n] <= to ? whole[n] : burnt[n];
        BitmapData d = picture.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb); for (int y = 0; y < h; y++) Marshal.Copy(mixed, y * w, d.Scan0 + y * d.Stride, w); picture.UnlockBits(d); return picture;
    }
    void Make(float scale)
    {
        Dispose(); k = scale; w = (int)Math.Round(W * k); h = (int)Math.Round(H * k); picture = Canvas.New(w, h); mixed = new int[w * h]; now = -1;
        whole = Drawn(true, g =>
        {
            using (Pen p = new Pen(Color.FromArgb(90, 201, 193, 181), 1)) g.DrawLine(p, X, 46, X, Y - 4); using (Pen p = new Pen(Color.FromArgb(185, 174, 156), 2) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(p, X, Y - 4, X + 6, Y);
            foreach (bool behind in new[] { true, false }) Strands(behind, l => { using (Pen p = new Pen(behind ? Color.FromArgb(91, 83, 71) : Color.FromArgb(143, 131, 111), behind ? 3.4f : 4.4f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLines(p, l); if (!behind) using (Pen p = new Pen(Color.FromArgb(215, 211, 200, 180), 1.2f) { LineJoin = LineJoin.Round }) g.DrawLines(p, l.Select(a => new PointF(a.X, a.Y - 1.3f)).ToArray()); });
        });
        burnt = Drawn(true, g => { using (Pen p = new Pen(Color.FromArgb(70, 201, 193, 181), 1) { DashPattern = new[] { 5f, 5 } }) g.DrawLines(p, Enumerable.Range(0, Parts + 1).Select(n => At((double)n / Parts)).ToArray()); });
        order = Drawn(false, g =>
        {
            using (Pen p = new Pen(Color.FromArgb(255, 0, 0, 1), 6)) g.DrawLine(p, X, 44, X, Y);
            foreach (bool behind in new[] { true, false }) for (int n = 0; n < Parts; n++) if (Behind((n + .5) / Parts) == behind) using (Pen p = new Pen(Color.FromArgb(255, 0, n + 2 >> 8, n + 2 & 255), 8) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(p, At((double)n / Parts), At((n + 1.0) / Parts));
        });
        for (int n = 0; n < order.Length; n++) order[n] = (order[n] & 0xffff) == 0 ? int.MaxValue : order[n] & 0xffff;
    }
    /// <summary>Each half of a turn in one piece.</summary>
    static void Strands(bool behind, Action<PointF[]> draw)
    {
        List<PointF> l = new List<PointF>(); for (int n = 0; n <= Parts; n++) { double q = (double)n / Parts; if (n < Parts && Behind(q + .5 / Parts) == behind) { if (l.Count == 0) l.Add(At(q)); l.Add(At((n + 1.0) / Parts)); } else { if (l.Count > 1) draw(l.ToArray()); l.Clear(); } }
    }
    int[] Drawn(bool smooth, Action<Graphics> draw)
    {
        using (Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppPArgb))
        {
            using (Graphics g = Graphics.FromImage(b)) { if (smooth) Ink.Smooth(g); g.ScaleTransform(k, k); g.TranslateTransform(-284, -44); draw(g); }
            int[] all = new int[w * h]; BitmapData d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); for (int y = 0; y < h; y++) Marshal.Copy(d.Scan0 + y * d.Stride, all, y * w, w); b.UnlockBits(d); return all;
        }
    }
    public void Dispose() { Canvas.Forget(picture); if (picture != null) picture.Dispose(); picture = null; whole = burnt = order = mixed = null; }
}
