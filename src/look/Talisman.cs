using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

/// <summary>Talisman: a paper charm hangs at the left. It is whole right after a gain, and it burns upward until the alert goes out. Yellow paper is Physique, blue paper is Qi. Alchemy has red papers, and the macros have white ones: one for each round. The boss is a demon on black paper.</summary>
class TalismanLook : Look
{
    /// <summary>The picture of the wide paper stands at `Left`, 0. `Whole` and `Least`: where its edge burns right after a gain, and when the alert goes out.</summary>
    const float Left = 14, Wide = 134, High = 436, Mid = 81, Whole = 392, Least = 60;
    static readonly Color night = Color.FromArgb(12, 15, 23), ash = Color.FromArgb(98, 93, 92);
    static readonly Fire orange = new Fire(0xff7a24, 0xff9a3c, 0xffe6b0, 9, .9, 2.4, .9), blue = new Fire(0x3f86ff, 0x86b8ff, 0xf2f8ff, 9, .9, 2.4, .9), ember = new Fire(0xe0401c, 0xff6a35, 0xffa070, 8, .85, 1.8, .4), soul = new Fire(0x8a4fff, 0xb48cff, 0xf8f0ff, 9, .95, 2.4, 1), cold = new Fire(0, 0x7a6a5c, 0, 0, 0, 1.1, 0);
    /// <summary>The mode that was seen last. A button that rests has its color.</summary>
    int open;

    public TalismanLook() : base("Talisman")
    {
        Small = "font-talisman.ttf"; Large = "font-talisman-large.ttf"; Corner = 0; Knob = 41;
        Title = ""; Modes = new[] { new RectangleF(168, 44, 126, 24), new RectangleF(168, 69, 126, 24), new RectangleF(168, 94, 126, 24), new RectangleF(168, 119, 126, 24) }; ModeHigh = 24; ModeSide = new float[4]; ModeSize = 16;
        Stage = new RectangleF(0, 0, 166, 478); Words = new RectangleF(167, 144, 252, 104); WordSide = 0; WordSize = 54;
        Note = new RectangleF(168, 249, 250, 62); NoteSide = 0; NoteSize = 15.5f; Page = 512; Tabs = 491; TabSize = 14.2f; LogSize = 11.1f;
        Facts = new[] { Spot.Row(168, 418, 328), Spot.Row(168, 418, 362), Spot.Row(168, 418, 396) };
    }

    public override void Colors()
    {
        Ink.Back = night; Ink.Panel = Hex(0x131824); Ink.Line = Hex(0x30374a); Ink.Text = Hex(0xf3ead2); Ink.Dim = Hex(0x8d93a3); Ink.Jade = Hex(0xf0b35c); Ink.Violet = Hex(0xe6dec9); Ink.Foe = Hex(0xc4a6ee);
        Ink.Qi = Hex(0x6f9ee0); Ink.Physique = Hex(0xe8b33c); Ink.Gold = Hex(0xf0c060); Ink.Good = Hex(0xa9cf94); Ink.Bad = Hex(0xff7d55); Ink.Warn = Hex(0xff9a66); Ink.Paper = Ink.Mix(Ink.Back, Ink.Text, .035);
    }
    public override Color Cult(bool cold) { return Hex(cold ? 0x92b8f0 : 0xe8b33c); }
    /// <summary>The button that ends a recording asks for the color of cultivation, but among the white papers it is white too.</summary>
    public override Color Deep(int mode) { return Hex(mode == 3 || open == 3 ? 0x6a45a0 : mode == 2 || open == 2 ? 0xe1d8c2 : mode == 1 ? 0xa8281c : Ink.Cold ? 0x2b5291 : 0xe8b33c); }
    public override Color Rest { get { return Deep(open); } }

    // ---- The ground: nothing but the name, two lines, and the ash when all is burnt

    public override string Sky(Scene s)
    {
        open = s.Mode; if (s.Mode == 3) return "3 " + (s.Act == Act.Check ? Act.Fight : s.Act); string own = s.Mode + " " + s.Act + (s.Mode == 0 && s.Cold ? " cold" : "");
        return s.Mode != 2 ? own : s.Act == Act.Off ? own + " " + s.Macros + " " + s.Chosen : s.Act == Act.Play || s.Act == Act.Seek ? own + " " + s.Rounds : own;
    }
    public override void Ground(Graphics g, Scene s)
    {
        Name0(g); using (Pen p = new Pen(Hex(0x232836), 1)) foreach (float y in new[] { 345.5f, 379.5f }) g.DrawLine(p, 168, y, 418, y);
        if (s.Mode == 0 && s.Act == Act.Stop) Pile(g);
    }
    /// <summary>The name of the app in two lines, because the signs begin right beside it.</summary>
    static void Name0(Graphics g) { using (Font f = Ink.Font(12.6f)) { Ink.Spaced(g, "Dao", f, Ink.Text, 168, Ink.Middle(f, 15), 0, 0); Ink.Spaced(g, "Protector", f, Ink.Text, 168, Ink.Middle(f, 30), 0, 0); } }
    /// <summary>The charm is rolled up while the settings are open.</summary>
    public override void Setup(Graphics g, Scene s) { Name0(g); Art.Put(g, Art.Picture("talisman-roll.png", P(140, s), P(44, s)), P(11, s), 0); }
    static void Pile(Graphics g)
    {
        Random r = new Random(31); for (int n = 0; n < 74; n++)
        {
            // Higher in the middle.
            double side = r.NextDouble() + r.NextDouble() - 1; float x = (float)(Mid + side * 50), y = (float)(470 - r.NextDouble() * 17 * (1 - Math.Abs(side))), z = 1.6f + 2 * (float)r.NextDouble();
            using (SolidBrush b = new SolidBrush(n % 13 == 0 ? Color.FromArgb(230, 110, 50) : Ink.Mix(ash, night, .1 + .5 * r.NextDouble()))) g.FillPolygon(b, Flake(x, y, z, n % 3));
        }
    }
    static PointF[] Flake(float x, float y, float z, int kind)
    {
        if (kind == 0) return new[] { new PointF(x, y), new PointF(x + z * 1.6f, y - z * .7f), new PointF(x + z * 2.3f, y + z * .3f), new PointF(x + z * .6f, y + z * .9f) };
        if (kind == 1) return new[] { new PointF(x, y - z * .5f), new PointF(x + z, y - z * .8f), new PointF(x + z * 1.5f, y + z * .4f), new PointF(x + z * .3f, y + z * .6f) };
        return new[] { new PointF(x, y), new PointF(x + z * .9f, y - z), new PointF(x + z * 1.7f, y - z * .1f), new PointF(x + z * .8f, y + z * .7f) };
    }
    static int P(float n, Scene s) { return (int)Math.Round(n * s.K); }

    // ---- The papers

    readonly Dictionary<string, Charm> charms = new Dictionary<string, Charm>();
    Bitmap written, before; int inked = -1; double inkedTo; float inkedK;
    public override void Drop()
    {
        base.Drop(); foreach (Charm c in charms.Values) c.Dispose(); charms.Clear(); behind.Drop();
        foreach (Bitmap b in new[] { written, before }) if (b != null) { Canvas.Forget(b); b.Dispose(); } written = before = null; inked = -1;
    }
    Charm Keep(string key, Func<Charm> make) { Charm c; if (!charms.TryGetValue(key, out c)) charms[key] = c = make(); return c; }
    static Color Script(string paper) { return Hex(paper == "yellow" ? 0xb3261a : paper == "blue" ? 0xdce6f2 : paper == "red" ? 0xf2c063 : 0x1d1a18); }
    /// <summary>A wide paper with its script. `shown`: how strong the script is. `shade`: how dark all of it lies.</summary>
    Charm Large0(Scene s, string paper, string script, double shown = 1, double shade = 0)
    {
        float k = s.K; return Keep(paper + script + shown + shade, () =>
        {
            int w = P(Wide, s), h = P(High, s); Bitmap b = Canvas.New(w, h);
            using (Graphics g = Graphics.FromImage(b))
            {
                Art.Put(g, Art.Picture("talisman-" + paper + ".jpg", w, h), 0, 0); if (script != "") Art.Put(g, Art.Tinted("talisman-" + script + ".png", w, h, Ink.Fade(Script(paper), shown)), 0, 0);
                if (script == "fire") { Ink.Smooth(g); g.ScaleTransform(k, k); using (GraphicsPath p = Ink.Box(new RectangleF(46, 106, 42, 296), 21)) using (SolidBrush f = new SolidBrush(Hex(0x170706))) using (Pen l = new Pen(Script(paper), 1.8f)) { g.FillPath(f, p); g.DrawPath(l, p); } g.ResetTransform(); }
                Shade(g, shade, w, h);
            }
            Charm.Trim(b, Art.Tinted("talisman-edge.png", w, h, Color.White), 0, 0, 0); return new Charm(b, k, 1, (x, y) => Way(x, y, 118, 8));
        });
    }
    static void Shade(Graphics g, double shade, int w, int h) { if (shade > 0) using (SolidBrush b = new SolidBrush(Ink.Fade(night, shade))) g.FillRectangle(b, 0, 0, w, h); }
    /// <summary>A narrow one is cut out of the white paper. It keeps the lower end of that.</summary>
    Charm Narrow(Scene s, string script, float wide, float high, double shade)
    {
        float k = s.K; return Keep(script + wide + " " + high + " " + shade, () =>
        {
            int w = P(wide, s), h = P(high, s), all = P(wide * Wide / 118, s), tall = P(High, s), off = P(wide * 8 / 118, s), end = P(14, s), from = P(426, s) - end; Bitmap b = Canvas.New(w, h), paper = Art.Picture("talisman-white.jpg", all, tall);
            using (Graphics g = Graphics.FromImage(b))
            {
                Art.Put(g, paper, new Rectangle(-off, 0, all, h - end), new Rectangle(0, 0, all, h - end)); Art.Put(g, paper, new Rectangle(-off, h - end, all, end), new Rectangle(0, from, all, end));
                Art.Put(g, Art.Tinted("talisman-" + script + ".png", w, h, Script("white")), 0, 0); Shade(g, shade, w, h);
            }
            Charm.Trim(b, Art.Tinted("talisman-edge.png", all, tall, Color.White), off, h - end, from - (h - end)); return new Charm(b, k, .42, (x, y) => Way(x, y, wide, 0));
        });
    }
    /// <summary>The round paper. The fire comes from outside.</summary>
    Charm Round0(Scene s, double shade)
    {
        float k = s.K; return Keep("round" + shade, () =>
        {
            int w = P(160, s); Bitmap b = Canvas.New(w, w); using (Graphics g = Graphics.FromImage(b)) { Art.Put(g, Art.Picture("talisman-disc.jpg", w, w), 0, 0); Shade(g, shade, w, w); }
            Charm.Trim(b, Art.Tinted("talisman-round.png", w, w, Color.White), 0, 0, 0);
            return new Charm(b, k, 1.25, (x, y) => { double dx = x - 80, dy = y - 80, a = Math.Atan2(dy, dx); return Math.Sqrt(dx * dx + dy * dy) - 1.1 * Math.Sin(5 * a + 1) - .8 * Math.Sin(13 * a) - 1.6 * (Charm.Noise(x / 3.4, y / 3.4) - .5); }, true);
        });
    }
    /// <summary>The small one of the small window: one large character on a piece of paper.</summary>
    Charm Tiny0(Scene s, string paper, int sign, double shade)
    {
        float k = s.K; return Keep("tiny" + paper + sign + shade, () =>
        {
            int w = P(36, s), h = P(52, s), all = P(36 * Wide / 118, s), tall = P(High, s), off = P(36 * 8f / 118, s), from = P(426, s) - h; Bitmap b = Canvas.New(w, h);
            using (Graphics g = Graphics.FromImage(b)) { Art.Put(g, Art.Picture((paper == "black" ? "boss-talisman-paper" : "talisman-" + paper) + ".jpg", all, tall), new Rectangle(-off, 0, all, h), new Rectangle(0, from, all, h)); if (sign >= 0) { int d = P(30, s); Art.Put(g, Art.Tinted("talisman-signs.png", 5 * d, d, Script(paper)), new Rectangle((w - d) / 2, P(11, s), d, d), new Rectangle(sign * d, 0, d, d)); } Shade(g, shade, w, h); }
            Charm.Trim(b, Art.Tinted("talisman-edge.png", all, tall, Color.White), off, 0, from); return new Charm(b, k, .5, (x, y) => Way(x, y, 36, 0));
        });
    }
    /// <summary>When the fire comes to this point of a paper: at its height, but never in a straight line, and always a little different on its way up.</summary>
    static double Way(double x, double y, double wide, double from)
    {
        double t = (x - from) / wide, less = Math.Pow(wide / 118, .7), fine = Math.Pow(wide / 118, .4);
        double edge = -9 * Math.Pow(Math.Abs(Math.Sin(t * 8.3 + .5 + y * .011)), .7) + 9 * Math.Sin(t * 3.4 + .3 + y * .006) + 14 * t * Math.Sin(y * .013) + 3.2 * Math.Sin(t * 21 + y * .03);
        return y - less * edge - fine * (3.4 * (Charm.Noise(x / 3.4, y / 8) - .5) + 1.6 * (Charm.Noise(x / 1.5, y / 3) - .5));
    }

    // ---- What moves

    /// <summary>The embers fall slowly, so few pictures are enough. The games and a new paper need more.</summary>
    public override int Pace(Scene s)
    {
        if (s.Act == Act.Off || s.Act == Act.Done && s.Flash <= 0) return 0; if (s.Mode == 3) return s.Act == Act.Stop ? 0 : s.Act == Act.Check ? 30 : s.Flash > 0 ? 40 : s.Act == Act.Fight ? 80 : 60; if (s.Act == Act.Ring || s.Act == Act.Fire) return 33;
        return s.Mode == 0 ? s.Act == Act.Stop ? 66 : s.Act == Act.Seek || s.Flash > 0 ? 50 : 70 : s.Act == Act.Seek ? 50 : s.Flash > 0 ? 40 : s.Act == Act.Play || s.Act == Act.Tape ? 60 : 90;
    }
    public override void Move(Canvas c, Scene s) { if (s.Mode == 0) Watch(c, s); else if (s.Mode == 1) Brew(c, s); else if (s.Mode == 2) Shadow(c, s); else Demon(c, s); }
    static void At(Canvas c, Bitmap b, float x, float y, double strong = 1) { c.Put(b, c.P(x), c.P(y), strong); }
    static double Frac(double n) { return n - Math.Floor(n); }
    static float Height0(double level) { return (float)(Least + (Whole - Least) * Math.Max(0, Math.Min(1, level))); }

    /// <summary>A soft light. It ends before the edge of what is drawn anew.</summary>
    static void Glow(Canvas c, Scene s, Color own, float x, float y, float rx, float ry, double strong)
    {
        int w = P(2 * rx, s), h = P(2 * ry, s); if (strong <= 0) return;
        Bitmap b = Art.Made("glow" + own.ToArgb(), w, h, g =>
        {
            using (GraphicsPath p = new GraphicsPath()) { p.AddEllipse(0, 0, w, h); using (PathGradientBrush l = new PathGradientBrush(p) { CenterColor = Ink.Fade(own, .62), SurroundColors = new[] { Color.FromArgb(0, own) }, Blend = new Blend { Positions = new[] { 0, .2f, .4f, .6f, .8f, 1 }, Factors = new[] { 0, .07f, .24f, .5f, .79f, 1 } } }) g.FillPath(l, p); }
        });
        c.Put(b, c.P(x) - w / 2, c.P(y) - h / 2, strong);
    }
    /// <summary>Small burning pieces that come off the edge and go out while they fall. `most`: how far.</summary>
    static void Embers(Canvas c, Scene s, Fire f, int many, float y, float x0, float x1, float most, float low = 470)
    {
        for (int n = 0; n < many; n++)
        {
            double own = Charm.Noise(n * 7 + 3, 1), lasts = 4.5 + 4 * own, go = s.Turn / lasts + Charm.Noise(n * 5 + 1, 9), at = Frac(go); int turn = (int)Math.Floor(go) & 1023; double where = Charm.Noise(n * 3 + 1, turn + 20), way = most * (.55 + .45 * own);
            float dy = (float)(y - 6 + at * way); if (dy > low) continue; bool hot = Charm.Noise(n + 40, turn) < .62; double left = Math.Min(1, at * 7) * (1 - at) * Math.Min(1, (low - dy) / 20);
            At(c, Piece(s, n % 3, hot ? f.Line : ash, 1 + n % 2), (float)(x0 + (x1 - x0) * where + 7 * at + 3 * Math.Sin(s.Turn * 1.1 + n * 2)), dy, left * (hot ? .75 + .25 * Math.Sin(s.Turn * 3 + n) : .8));
        }
    }
    static Bitmap Piece(Scene s, int kind, Color c, int large) { return Art.Made("piece" + kind + c.ToArgb() + large, P(8, s), P(8, s), g => { g.ScaleTransform(s.K, s.K); using (SolidBrush b = new SolidBrush(c)) g.FillPolygon(b, Flake(1.6f, 3.6f, .9f + .55f * large, kind)); }); }
    /// <summary>The script lights up from one end to the other while it looks for something.</summary>
    static void Look0(Canvas c, Scene s, Bitmap light, int x, int y)
    {
        const int Rows = 13; int high = Math.Max(1, c.P(9)); double at = Frac(s.Turn / 2.6) * (light.Height + 2 * Rows * high) - Rows * high;
        for (int n = 0; n < Rows; n++) { int from = (int)at + (n - Rows / 2) * high, to = Math.Min(light.Height, from + high); from = Math.Max(0, from); if (to > from) c.Put(light, new Rectangle(x, y + from, light.Width, to - from), new Rectangle(0, from, light.Width, to - from), .5 + .5 * Math.Cos((n - Rows / 2) * Math.PI / (Rows / 2 + 1))); }
    }
    static Bitmap Lit(Scene s, string script, Color c) { return Art.Tinted("talisman-" + script + ".png", P(Wide, s), P(High, s), c); }

    void Watch(Canvas c, Scene s)
    {
        string paper = s.Cold ? "blue" : "yellow", script = s.Cold ? "qi" : "guard"; Fire f = s.Cold ? blue : orange; int x = c.P(Left); Color bright = Hex(s.Cold ? 0xffffff : 0xff3a1c); float at = Height0(s.Level);
        if (s.Act == Act.Off) { c.Put(Large0(s, paper, script, .3, .42).All, x, 0); return; }
        if (s.Act == Act.Seek) { c.Put(Large0(s, paper, script, .45, .2).All, x, 0); Look0(c, s, Lit(s, script, bright), x, 0); return; }
        if (s.Act == Act.Pause)
        {
            // Its height is what is left of the pause. The fire is out, and a seal lies on it.
            at = 176 + (Whole - 176) * (float)Math.Max(0, Math.Min(1, s.Level)); Large0(s, paper, script, 1, .5).Put(c, x, 0, at, cold, 0); Smoke(c, s, at); At(c, Art.Picture("talisman-rest.png", c.P(96), c.P(96)), Mid - 48, 56); return;
        }
        if (s.Act == Act.Stop)
        {
            Glow(c, s, ember.Glow, Mid, at, 85, 84, .5 + .5 * s.Beat(5)); Large0(s, paper, script).Put(c, x, 0, at, ember, s.Turn);
            for (int n = 0; n < 26; n++)
            {
                double own = Charm.Noise(n * 7 + 3, 2), go = s.Turn / (9 + 7 * own) + Charm.Noise(n * 5 + 1, 3), way = Frac(go); double where = Charm.Noise(n * 3 + 1, ((int)Math.Floor(go) & 1023) + 50); bool hot = n % 5 == 0;
                At(c, Piece(s, n % 3, hot ? ember.Line : ash, 1 + n % 3), (float)(26 + 104 * where + 5 * Math.Sin(s.Turn * .9 + n * 2)), (float)(at + 6 + (452 - at) * way), Math.Min(1, way * 12) * Math.Min(1, (1 - way) * 10) * (hot ? .6 + .4 * Math.Sin(s.Turn * 2.4 + n) : .85));
            }
            return;
        }
        Glow(c, s, f.Glow, Mid, at, 85, 84, .8 + .1 * Math.Sin(s.Turn * 1.7) + .06 * Math.Sin(s.Turn * 4.1) + .25 * s.Flash); Large0(s, paper, script).Put(c, x, 0, at, f, s.Turn);
        // The script answers to each gain.
        if (s.Flash > 0) { Bitmap b = Lit(s, script, bright); Rectangle whole = new Rectangle(0, 0, b.Width, Math.Max(1, c.P(at - 34))); c.Put(b, new Rectangle(x, 0, whole.Width, whole.Height), whole, s.Flash * .8); }
        Embers(c, s, f, 14 + (int)(12 * (1 - s.Level)), at, 26, 126, 78 + 70 * (1 - (float)s.Level));
    }
    /// <summary>It rises over the paper, very slowly.</summary>
    static void Smoke(Canvas c, Scene s, float at)
    {
        Bitmap b = Art.Tinted("talisman-smoke.png", c.P(90), c.P(190), Color.FromArgb(120, 170, 176, 189));
        for (int n = 0; n < 2; n++) { double way = Frac(s.Turn / 9 + n * .5); At(c, b, (float)(Mid - 47 + 16 * n + 5 * Math.Sin(s.Turn * .6 + n * 2)), (float)(at - 162 - 46 * way), Math.Sin(way * Math.PI) * .9); }
    }

    void Brew(Canvas c, Scene s)
    {
        int x = c.P(Left); if (s.Act == Act.Fire) { Slot(c, s); return; }
        if (s.Act == Act.Pill)
        {
            Glow(c, s, orange.Glow, Mid, 282, 85, 100, .5 + .12 * s.Beat(1.6) + .35 * s.Flash); c.Put(Large0(s, "red", "pillscript").All, x, 0); c.Put(Lit(s, "pillscript", Hex(0xfff0c0)), x, 0, .1 + .35 * s.Beat(1.6)); At(c, Art.Picture("talisman-pill.png", c.P(96), c.P(96)), Mid - 48, 234); return;
        }
        bool off = s.Act == Act.Off, wrong = s.Act == Act.Stop, burns = wrong || s.Act == Act.Ring && s.Closing >= 0; Color warm = s.Graded ? s.Color : wrong ? ember.Glow : orange.Glow; double near = burns && !wrong ? 1 - Math.Min(1, s.Closing) : 0;
        if (!off) Glow(c, s, warm, Mid, 236, 85, 100, wrong ? .3 + .4 * s.Beat(1.6) : s.Act == Act.Ring || s.Graded ? .55 + .3 * near + .15 * s.Flash : .25);
        At(c, Art.Picture("talisman-cord.png", c.P(44), c.P(196)), Mid - 22, 0, off ? .7 : 1); Tassel(c, s, off);
        Charm paper = Round0(s, off ? .45 : wrong ? .3 : 0); int left = c.P(Mid - 80), top = c.P(156);
        if (burns) paper.Put(c, left, top, wrong ? 60 : 43 + 33 * Math.Min(1, s.Closing), wrong ? ember : orange, s.Turn); else c.Put(paper.All, left, top);
        At(c, Art.Picture("talisman-core.png", c.P(92), c.P(92)), Mid - 46, 190, off ? .5 : wrong ? .7 : 1);
        if (s.Graded || near > .75) using (Pen p = new Pen(Ink.Fade(s.Graded ? s.Color : Hex(0xffffff), s.Graded ? Math.Min(1, .3 + s.Flash) : (near - .75) * 4), s.Graded ? 3 + 3 * (float)s.Flash : 3.4f)) c.G.DrawEllipse(p, Mid - 42, 194, 84, 84);
        if (s.Act == Act.Seek) for (int n = 0; n < 9; n++) { double a = s.Turn * 1.3 + n * .11; Bitmap dot = Art.Made("spark", c.P(12), c.P(12), g => { using (GraphicsPath p = new GraphicsPath()) { p.AddEllipse(0, 0, c.P(12), c.P(12)); using (PathGradientBrush l = new PathGradientBrush(p) { CenterColor = Hex(0xfff0c8), SurroundColors = new[] { Color.FromArgb(0, 255, 154, 60) } }) g.FillPath(l, p); } }); At(c, dot, (float)(Mid + 68 * Math.Cos(a)) - 6, (float)(236 + 68 * Math.Sin(a)) - 6, .1 + .1 * n); }
        if (burns && !wrong) Embers(c, s, orange, 10, 300, 22, 136, 120, 440);
    }
    /// <summary>The tassel swings: each row of it goes a little further than the one above.</summary>
    static void Tassel(Canvas c, Scene s, bool off)
    {
        Bitmap b = Art.Picture("talisman-tassel.png", c.P(36), c.P(148)); int x = c.P(Mid - 18), y = c.P(278); if (off || s.Still) { c.Put(b, x, y, off ? .7 : 1); return; }
        int row = Math.Max(2, c.P(5)); for (int n = 0; n < b.Height; n += row) { double low = (double)n / b.Height; c.Put(b, new Rectangle(x + (int)Math.Round(5 * s.K * low * low * Math.Sin(s.Turn * 1.5 - low)), y + n, b.Width, Math.Min(row, b.Height - n)), new Rectangle(0, n, b.Width, Math.Min(row, b.Height - n))); }
    }

    /// <summary>The bar of the game is a slot in the paper: the same height means the same place.</summary>
    static float Slot0(double at) { return (float)(127 + 254 * Math.Max(0, Math.Min(1, at))); }
    void Slot(Canvas c, Scene s)
    {
        Graphics g = c.G; float y = Slot0(s.Ball); if (s.Ball >= 0) Glow(c, s, s.Inside ? orange.Glow : ember.Glow, Mid, y, 85, 95, .8);
        c.Put(Large0(s, "red", "fire").All, c.P(Left), 0);
        if (s.Zone)
        {
            float a = Slot0(s.Top), b = Slot0(s.Bottom), more = s.Inside ? 1 : .6f; using (SolidBrush f = new SolidBrush(Ink.Fade(Hex(0x3f9c6d), .82 * more))) g.FillRectangle(f, 10, a, 142, b - a); using (SolidBrush f = new SolidBrush(Ink.Fade(Hex(0x0b3a2a), .6))) g.FillRectangle(f, 60, a, 42, b - a);
            using (SolidBrush f = new SolidBrush(Ink.Fade(Hex(0xc9f5d6), .45 + .55 * more))) { g.FillRectangle(f, 10, a, 142, 2.2f); g.FillRectangle(f, 10, b - 2.2f, 142, 2.2f); }
        }
        if (s.Ball >= 0) Flame(c, s, Mid, y, 1);
    }
    /// <summary>Four pictures of the flame, one after the other.</summary>
    static void Flame(Canvas c, Scene s, float x, float y, float large)
    {
        int n = s.Still ? 0 : (int)(s.Turn * 9) & 3; bool good = s.Inside; int w = c.P(60 * large), h = c.P(72 * large);
        Bitmap b = Art.Made("flame" + n + good, w, h, g =>
        {
            g.ScaleTransform(s.K * large, s.K * large); using (GraphicsPath p = new GraphicsPath()) { p.AddEllipse(2, 12, 56, 56); using (PathGradientBrush l = new PathGradientBrush(p) { CenterColor = Ink.Fade(Hex(good ? 0xff8a2a : 0xe0401c), .85), SurroundColors = new[] { Color.FromArgb(0, 255, 120, 40) } }) g.FillPath(l, p); }
            float lean = new[] { 0, .07f, 0, -.07f }[n], tall = new[] { 1, 1.05f, .96f, 1.03f }[n]; int[] of = good ? new[] { 0xff8a2a, 0xffc35a, 0xfff6da } : new[] { 0xc2381c, 0xff7d55, 0xffd0b0 }; float[] size = { 1.35f, .98f, .6f };
            for (int i = 0; i < 3; i++) using (GraphicsPath p = Glyph.Shape("M 0 12 C -10 12 -13 4 -11 -3 C -9 -9 -5 -11 -5 -19 C 0 -16 2 -12 2 -8 C 4 -10 5 -12 5 -15 C 10 -9 13 -4 11 3 C 10 9 6 12 0 12 Z")) using (Matrix m = new Matrix(size[i], 0, -lean * size[i], size[i] * tall, 30, 42)) using (SolidBrush f = new SolidBrush(Hex(of[i]))) { p.Transform(m); g.FillPath(f, p); }
        });
        c.Put(b, c.P(x) - w / 2, c.P(y) - c.P(40 * large));
    }

    // ---- The macros

    void Shadow(Canvas c, Scene s)
    {
        int x = c.P(Left); if (s.Act == Act.Off) { Shelf(c, s); return; } if (s.Act == Act.Tape) { Tape(c, s); return; }
        if (s.Act == Act.Stop) { Glow(c, s, ember.Glow, Mid, 260, 85, 84, .35 + .4 * s.Beat(1.6)); Large0(s, "white", "shadow", 1, .3).Put(c, x, 0, 260, ember, s.Turn); Embers(c, s, ember, 10, 260, 26, 126, 100); return; }
        if (s.Act == Act.Done) { c.Put(Large0(s, "white", "shadow", 1, .1).All, x, 0); float high = (float)(26 * s.Flash * s.Flash); At(c, Art.Picture("talisman-done.png", c.P(96), c.P(96)), Mid - 48, 232 - high, Math.Min(1, 1.4 * (1 - s.Flash) + .1)); return; }
        bool seek = s.Act == Act.Seek; double slide = s.Flash * s.Flash * s.Flash;
        // One paper for a macro without an end, or with one round. A new one comes down for each round.
        if (s.Rounds < 2)
        {
            if (seek) { c.Put(Large0(s, "white", "shadow", .5, .25).All, x, 0); Look0(c, s, Lit(s, "shadow", Hex(0xb3261a)), x, 0); return; }
            int up = (int)(-c.P(High) * slide); float at = Height0(1 - s.Swept); Glow(c, s, orange.Glow, Mid, at + up / s.K, 85, 84, .8 + .08 * Math.Sin(s.Turn * 1.7)); Large0(s, "white", "shadow").Put(c, x, up, at, orange, s.Turn); Embers(c, s, orange, 14, at + up / s.K, 26, 126, 90); return;
        }
        // One for each round, but never more than ten. When more rounds are to come, the first one burns again and again, until only ten are left.
        int left = s.Rounds - Math.Max(1, s.Round) + 1, many = Math.Min(10, s.Rounds), now = Math.Max(0, many - left), row = Math.Min(5, many); bool again = left >= many && s.Round > 1; float wide = many > 4 ? 20 : 26, step = many > 4 ? 24.5f : 31, begin = Mid - ((row - 1) * step + wide) / 2;
        if (many > 5) { using (Pen p = new Pen(Color.FromArgb(107, 102, 92), 1.5f)) c.G.DrawBezier(p, 12, 226, 54, 230, 108, 230, 150, 226); }
        for (int n = 0; n < many; n++)
        {
            float px = begin + n % 5 * step, py = n < 5 ? 0 : 228, high = many > 5 ? 208 : 400; Charm paper = Narrow(s, many > 5 ? "short" : many == 5 ? "slim" : "long", wide, high, seek ? .4 : n > now ? .16 : 0); int cx = c.P(px), cy = c.P(py);
            if (n == now && !seek)
            {
                float at = 24 + (high - 34) * (float)(1 - s.Swept); if (again) { cy -= (int)(c.P(high) * slide); py -= (float)(high * slide); }
                Glow(c, s, orange.Glow, px + wide / 2, py + at, Math.Min(60, 165 - px - wide / 2), 60, .75 + .08 * Math.Sin(s.Turn * 1.7)); paper.Put(c, cx, cy, at, orange, s.Turn); Embers(c, s, orange, 9, py + at, px + 1, px + wide - 5, 70);
            }
            else if (n < now) Narrow(s, many > 5 ? "short" : many == 5 ? "slim" : "long", wide, high, .4).Put(c, cx, cy, 20 + 3 * (n % 3), cold, 0, 1 + n % 3); else c.Put(paper.All, cx, cy);
            if (n > 4) using (SolidBrush b = new SolidBrush(Hex(0x8a6b3a))) c.G.FillRectangle(b, px + wide / 2 - 3.5f, 224, 7, 10);
        }
        if (seek) { int gx = c.P(begin), high = c.P(many > 5 ? 208 : 400); Bitmap b = Art.Tinted("talisman-" + (many > 5 ? "short" : many == 5 ? "slim" : "long") + ".png", c.P(wide), high, Hex(0xb3261a)); for (int n = 0; n < row; n++) Look0(c, s, b, c.P(begin + n * step), 0); }
    }
    /// <summary>One charm for each macro. The chosen one hangs lower and is bright.</summary>
    void Shelf(Canvas c, Scene s)
    {
        if (s.Macros == 0) { c.Put(Large0(s, "white", "shadow", .2, .5).All, c.P(Left), 0); return; }
        int many = Math.Min(4, s.Macros), first = Math.Max(0, Math.Min(s.Macros - many, s.Chosen - 1)); float begin = Mid - ((many - 1) * 31 + 26) / 2f;
        for (int n = 0; n < many; n++)
        {
            bool lit = first + n == s.Chosen; float x = begin + 31 * n; if (lit) Glow(c, s, Hex(0xe6dec9), Math.Max(45, Math.Min(117, x + 13)), 210, 44, 230, .3);
            c.Put(Narrow(s, "long", 26, lit ? 400 : 366 - 24 * ((first + n) % 3), lit ? 0 : .62).All, c.P(x), 0);
        }
    }

    const string Line0 = "M 67 142 C 67 154 30 150 30 166 C 30 182 104 160 104 178 C 104 196 30 176 30 194 C 30 212 102 192 102 210 C 102 226 36 208 36 228 C 36 246 98 228 96 250 C 94 268 50 256 52 276 C 53 292 70 288 78 300";
    static PointF[] line; static double[] far;
    /// <summary>The script is written while it records: one paper for each minute.</summary>
    void Tape(Canvas c, Scene s)
    {
        if (line == null) { using (GraphicsPath p = Glyph.Shape(Line0)) { p.Flatten(null, .1f); line = p.PathPoints; } far = new double[line.Length]; for (int n = 1; n < line.Length; n++) far[n] = far[n - 1] + Math.Sqrt(Math.Pow(line[n].X - line[n - 1].X, 2) + Math.Pow(line[n].Y - line[n - 1].Y, 2)); }
        int minute = (int)(s.Ms / 60000); double now = s.Ms % 60000 / 60000.0 * far[far.Length - 1]; int x = c.P(Left); PointF tip = Tip(now);
        if (written == null || inkedK != s.K || minute != inked || now < inkedTo) { if (before != null) { Canvas.Forget(before); before.Dispose(); } before = minute == inked + 1 && inkedK == s.K ? written : null; if (before == null && written != null) { Canvas.Forget(written); written.Dispose(); } written = Canvas.New(P(Wide, s), P(High, s)); inked = minute; inkedTo = 0; inkedK = s.K; }
        if (now > inkedTo)
        {
            List<PointF> add = new List<PointF> { Tip(inkedTo) }; for (int n = 0; n < line.Length; n++) if (far[n] > inkedTo && far[n] < now) add.Add(line[n]); add.Add(tip);
            using (Graphics g = Graphics.FromImage(written)) using (Pen p = new Pen(Script("white"), 4.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) { Ink.Smooth(g); g.ScaleTransform(s.K, s.K); g.DrawLines(p, add.ToArray()); } inkedTo = now;
        }
        c.Put(Large0(s, "white", "record").All, x, 0); double gone = 1 - s.Ms % 60000 / 900.0; if (before != null && gone > 0) c.Put(before, x, 0, gone); c.Put(written, x, 0);
        At(c, Art.Picture("talisman-brush.png", c.P(74), c.P(170)), Left + tip.X - 12, tip.Y - 7);
        using (SolidBrush b = new SolidBrush(Ink.Fade(Script("yellow"), .35 + .65 * s.Beat(2)))) c.G.FillEllipse(b, Mid - 4.5f, 393, 9, 9);
    }
    static PointF Tip(double at) { int n = 1; while (n < line.Length - 1 && far[n] < at) n++; double part = Math.Max(0, Math.Min(1, (at - far[n - 1]) / Math.Max(.001, far[n] - far[n - 1]))); return new PointF((float)(line[n - 1].X + (line[n].X - line[n - 1].X) * part), (float)(line[n - 1].Y + (line[n].Y - line[n - 1].Y) * part)); }

    // ---- The boss: a demon that is sealed on black paper. Its life burns away from below, until only the mask is left.

    /// <summary>The middle of the mask, the circle around it, how far out the ring of a skill check begins, and where the paper burns when no life is left.</summary>
    const float MaskY = 104, Hold = 55, Out0 = 74, Bare = 166;
    static readonly Color pale = Color.FromArgb(233, 219, 255), paid = Color.FromArgb(240, 192, 96);
    /// <summary>When the ticket began to burn.</summary>
    double called = -1;

    Charm Black(Scene s, double shown, double shade)
    {
        float k = s.K; return Keep("black" + shown + " " + shade, () =>
        {
            int w = P(Wide, s), h = P(High, s); Bitmap b = Canvas.New(w, h); using (Graphics g = Graphics.FromImage(b)) { Art.Put(g, Art.Picture("boss-talisman-paper.jpg", w, h), 0, 0); Art.Put(g, Art.Tinted("boss-talisman-script.png", w, h, Ink.Fade(Ink.Foe, shown)), 0, 0); Shade(g, shade, w, h); }
            Charm.Trim(b, Art.Tinted("talisman-edge.png", w, h, Color.White), 0, 0, 0); return new Charm(b, k, 1, (x, y) => Way(x, y, 118, 8));
        });
    }
    Charm Ticket(Scene s, float large)
    {
        float k = s.K; return Keep("ticket" + large, () => { int w = P(72 * large, s), h = P(206 * large, s); Bitmap b = Canvas.New(w, h); using (Graphics g = Graphics.FromImage(b)) Art.Put(g, Art.Picture("boss-talisman-ticket.png", w, h), 0, 0); return new Charm(b, k, large < 1 ? .45 : .75, (x, y) => Way(x, y, 72 * large, 0)); });
    }
    static void Mask(Canvas c, float x, float y, float large, double strong) { At(c, Art.Picture("boss-talisman-mask.png", c.P(120 * large), c.P(130 * large)), x - 60 * large, y - 68 * large, strong); }
    static void Eyes(Canvas c, float x, float y, float large, Color own, double strong) { At(c, Art.Tinted("boss-talisman-eyes.png", c.P(120 * large), c.P(130 * large), own), x - 60 * large, y - 68 * large, strong); }
    /// <summary>A thin ring with four ticks, which are thin at both ends like strokes of a brush.</summary>
    static void Lock(Canvas c, Scene s, Color own, float wide)
    {
        c.Put(Art.Made("lock" + own.ToArgb() + wide, c.P(132), c.P(132), g => { g.ScaleTransform(s.K, s.K); using (Pen p = new Pen(own, wide)) { g.DrawEllipse(p, 66 - Hold, 66 - Hold, 2 * Hold, 2 * Hold); using (SolidBrush b = new SolidBrush(own)) for (int n = 0; n < 4; n++) { float x = n == 0 ? 1 : n == 2 ? -1 : 0, y = n == 1 ? 1 : n == 3 ? -1 : 0, t = 1.2f + wide * .5f; g.FillPolygon(b, new[] { new PointF(66 + x * (Hold - 9), 66 + y * (Hold - 9)), new PointF(66 + x * Hold + y * t, 66 + y * Hold + x * t), new PointF(66 + x * (Hold + 9), 66 + y * (Hold + 9)), new PointF(66 + x * Hold - y * t, 66 + y * Hold - x * t) }); } } }), c.P(Mid - 66), c.P(MaskY - 66));
    }
    /// <summary>One bright cut through the mask. `strong`: 1 at once, and then it goes out.</summary>
    static void Cut(Canvas c, Scene s, double strong)
    {
        if (strong <= 0) return; At(c, Art.Made("cut", c.P(164), c.P(130), g => { g.ScaleTransform(s.K, s.K); foreach (float wide in new[] { 6f, 3, 1.3f }) using (SolidBrush b = new SolidBrush(wide > 5 ? Ink.Fade(soul.Glow, .45) : wide > 2 ? Ink.Fade(Ink.Foe, .8) : Color.White)) g.FillPolygon(b, new[] { new PointF(2, 122), new PointF(82 - wide * .6f, 64 - wide), new PointF(162, 8), new PointF(82 + wide * .6f, 64 + wide) }); }), 0, MaskY - 65, strong);
    }

    void Demon(Canvas c, Scene s)
    {
        int x = c.P(Left); if (s.Act != Act.Summon) called = -1;
        if (s.Act == Act.Off) { At(c, Art.Picture("boss-talisman-roll.png", c.P(76), c.P(330)), Mid - 38, 0); return; }
        if (s.Act == Act.Summon) { Call(c, s); return; } if (s.Act == Act.Done) { Torn(c, s); return; }
        if (s.Act == Act.Seek) { c.Put(Black(s, .3, .3).All, x, 0); Look0(c, s, Art.Tinted("boss-talisman-script.png", P(Wide, s), P(High, s), pale), x, 0); Mask(c, Mid, MaskY, 1, .4); return; }
        if (s.Act == Act.Stop) { Glow(c, s, ember.Glow, Mid, 270, 85, 84, .5); Black(s, .8, .25).Put(c, x, 0, 270, ember, 0); Mask(c, Mid, MaskY, 1, .75); return; }
        if (s.Act == Act.Check)
        {
            Rectangle part = new Rectangle(0, 0, c.P(166), c.P(478)); string what = s.Health < 0 ? "" : s.Health.ToString("0.00"); if (!behind.Put(c, part, s.Turn, what)) { Seal(c, s, x, 0); behind.Keep(c, part, s.Turn, what); }
            Close(c, s); return;
        }
        double hit = s.Flash * s.Flash; Seal(c, s, x, hit); Cut(c, s, hit * 1.4); if (s.Locked) Lock(c, s, Ink.Fade(pale, .9), 1.3f);
    }
    readonly Backdrop behind = new Backdrop();
    /// <summary>The paper with the mask. `hit`: how bright it still is from a skill check.</summary>
    void Seal(Canvas c, Scene s, int x, double hit)
    {
        double life = Math.Max(0, Math.Min(1, s.Health)); float at = (float)(Bare + (Whole - Bare) * life); Charm paper = Black(s, .92, 0); Glow(c, s, soul.Glow, Mid, MaskY, 85, 100, .5 + .12 * s.Beat(1.6) + .4 * hit);
        // Nobody knows how much life it has: it does not burn yet.
        if (s.Health < 0) c.Put(paper.All, x, 0);
        else { Glow(c, s, soul.Glow, Mid, at, 85, 84, .8 + .1 * Math.Sin(s.Turn * 1.7) + .06 * Math.Sin(s.Turn * 4.1)); paper.Put(c, x, 0, at, soul, s.Turn); Embers(c, s, soul, 11, at, 26, 126, 90); }
        Mask(c, Mid, MaskY, 1, 1); Eyes(c, Mid, MaskY, 1, s.Act == Act.Check ? Hex(0xffe2a0) : pale, .93 + .07 * s.Beat(2.1));
    }
    /// <summary>The skill check: a ring closes on the circle, or strokes fill it.</summary>
    static void Close(Canvas c, Scene s)
    {
        Lock(c, s, paid, 2.2f); Graphics g = c.G; float far = (float)Math.Max(0, Math.Min(1, s.Far));
        if (s.Mash) { if (far > 0) using (Pen p = new Pen(paid, 7)) g.DrawArc(p, Mid - Hold - 8, MaskY - Hold - 8, 2 * Hold + 16, 2 * Hold + 16, -90, 360 * far); return; }
        float r = Out0 - (Out0 - Hold) * far; using (Pen p = new Pen(Ink.Fade(paid, .35), 8)) g.DrawEllipse(p, Mid - r, MaskY - r, 2 * r, 2 * r); using (Pen p = new Pen(Hex(0xfff3d2), 3.2f)) g.DrawEllipse(p, Mid - r, MaskY - r, 2 * r, 2 * r);
    }
    /// <summary>The ticket burns, and the demon looks out of its smoke. When it is burnt, another one comes.</summary>
    void Call(Canvas c, Scene s)
    {
        if (called < 0 || called > s.Turn) called = s.Turn; double way = s.Still ? .4 : Frac((s.Turn - called) / 7 + .06), burnt = Math.Min(1, way / .84), come = s.Still ? 1 : Math.Min(1, way * 14); float at = (float)(200 - 206 * burnt), top = 214;
        Glow(c, s, soul.Glow, Mid, MaskY, 85, 100, .25 + .5 * burnt); Bitmap b = Art.Tinted("talisman-smoke.png", c.P(90), c.P(190), Color.FromArgb(150, 150, 118, 214));
        for (int n = 0; n < 2; n++) { double up = Frac(s.Turn / 8 + n * .5); At(c, b, (float)(Mid - 47 + 16 * n + 5 * Math.Sin(s.Turn * .6 + n * 2)), (float)(top + at - 180 - 50 * up), Math.Sin(up * Math.PI) * .9); }
        Mask(c, Mid, MaskY, 1, .18 + .5 * burnt); Eyes(c, Mid, MaskY, 1, pale, .25 + .75 * burnt);
        if (at > 4) Glow(c, s, orange.Glow, Mid, top + at, 80, 60, .7 * come); if (come < 1) At(c, Ticket(s, 1).All, Mid - 36, top, come); else Ticket(s, 1).Put(c, c.P(Mid - 36), c.P(top), at, orange, s.Turn); if (at > 4) Embers(c, s, orange, 10, top + at, Mid - 34, Mid + 28, 80);
    }
    static readonly PointF[] tear = { new PointF(-4, 164), new PointF(12, 151), new PointF(21, 153), new PointF(33, 138), new PointF(44, 135), new PointF(52, 122), new PointF(63, 119), new PointF(74, 103), new PointF(86, 100), new PointF(95, 87), new PointF(108, 82), new PointF(119, 68), new PointF(138, 58) };
    /// <summary>One half of the torn paper with its half of the mask. `low`: the lower one, which hangs down a little to one side.</summary>
    Bitmap Half(Scene s, bool low)
    {
        return Art.Made("half" + low, P(166, s), P(High + 4, s), g =>
        {
            using (Bitmap all = new Bitmap(P(166, s), P(High, s), PixelFormat.Format32bppPArgb))
            {
                using (Graphics to = Graphics.FromImage(all)) { Art.Put(to, Black(s, .34, .12).All, P(Left, s), 0); Art.Put(to, Art.Picture("boss-talisman-mask.png", P(120, s), P(130, s)), P(Mid - 60, s), P(MaskY - 68, s)); }
                List<PointF> edge = new List<PointF>(); foreach (PointF p in tear) edge.Add(new PointF(p.X + Left, p.Y)); List<PointF> part = new List<PointF>(edge); float end = low ? High + 10 : -10; part.Add(new PointF(Left + 150, end)); part.Add(new PointF(-10, end));
                using (TextureBrush b = new TextureBrush(all, WrapMode.Clamp)) using (Matrix m = new Matrix(1 / s.K, 0, 0, 1 / s.K, 0, 0)) { b.Transform = m; g.ScaleTransform(s.K, s.K); if (low) { g.TranslateTransform(Mid, 250); g.RotateTransform(-2.6f); g.TranslateTransform(-Mid, -250); } g.FillPolygon(b, part.ToArray()); }
                using (GraphicsPath paper = Plain(new RectangleF(Left + 12, 0, 110, High))) { g.SetClip(paper, CombineMode.Intersect); using (Pen p = new Pen(Hex(0xb49ad8), 1.7f) { LineJoin = LineJoin.Round }) g.DrawLines(p, edge.ToArray()); g.ResetClip(); }
            }
        });
    }
    void Torn(Canvas c, Scene s)
    {
        double left = s.Still ? 0 : s.Flash, fall = 1 - left * left; At(c, Half(s, false), 0, (float)(-2 * fall)); At(c, Half(s, true), (float)(-2 * fall), (float)(20 * fall)); Cut(c, s, 1.6 * left - .4);
        // The stamp comes down a little later.
        double hit = Math.Max(0, Math.Min(1, (.62 - left) * 4)); if (hit > 0) At(c, Art.Picture("boss-talisman-won.png", c.P(96), c.P(96)), Mid - 50, (float)(249 - 22 * (1 - hit) * (1 - hit)), hit);
    }

    // ---- The words and the parts

    public override void Say(Canvas c, Scene s)
    {
        bool plain = s.Act == Act.Pause || s.Act == Act.Off || s.Act == Act.Seek; Color big = s.Color == Ink.Text ? plain ? Ink.Text : Ink.Own(s.Mode) : s.Color == Ink.Dim ? Ink.Text : s.Color;
        Say(c, s, "", big, s.Alarm ? Ink.Bad : Ink.Mix(Ink.Text, Ink.Dim, .15), 250);
    }
    /// <summary>A name in the list. A small triangle stands before the open one.</summary>
    public override void Mode(Graphics g, int mode, string name, RectangleF r, float k, bool lit, bool over, int state, Color own, Color lamp)
    {
        float x = lit ? 16 * k : 0, y = 12.3f * k; if (lit) using (SolidBrush b = new SolidBrush(own)) g.FillPolygon(b, new[] { new PointF(.5f * k, y - 5.2f * k), new PointF(9.5f * k, y), new PointF(.5f * k, y + 5.2f * k) });
        using (Font f = Ink.Font(ModeSize * k)) { Ink.Spaced(g, name, f, lit || over ? Ink.Text : Ink.Dim, x, Ink.Middle(f, y), 0, 0); if (state > 0) { float at = x + Ink.Wide(g, name, f, 0) + 10 * k; Lamp(g, at, y + .5f * k, k, lamp); } }
    }
    /// <summary>A small paper. When it is off, only the upper end of it hangs there.</summary>
    public override void Mark(Graphics g, float x, float y, float r, double on, Color c, Color off, double seen)
    {
        float w = r * 1.4f, h = r * 2.7f, left = x - w / 2, top = y - h / 2, end = top + h * (float)(.38 + .62 * on), rag = (float)(1 - on) * r * .42f; if (on >= 1) { using (SolidBrush b = new SolidBrush(Ink.Fade(c, seen))) g.FillRectangle(b, left, top, w, h); return; }
        using (SolidBrush b = new SolidBrush(Ink.Fade(Ink.Mix(off, c, on), seen))) g.FillPolygon(b, new[] { new PointF(left, top), new PointF(left + w, top), new PointF(left + w, end), new PointF(left + w * .7f, end - rag), new PointF(left + w * .42f, end + rag), new PointF(left, end - rag * .6f) });
    }
    public override void Switch(Graphics g, float right, float y, float k, double at, Color c, bool lit, double seen)
    {
        float w = 36 * k, h = 18.5f * k, x = right - w; using (Pen p = new Pen(lit ? Ink.Dim : Hex(0x4a5166), 1.1f * k)) g.DrawRectangle(p, x, y - h / 2, w - .6f * k, h);
        using (SolidBrush b = new SolidBrush(Ink.Fade(Ink.Mix(Hex(0x4a5166), c, at), seen))) g.FillRectangle(b, x + (3 + 14.4f * (float)at) * k, y - h / 2 + 3 * k, 15.4f * k, h - 6 * k);
    }
    protected override void Handle(Graphics g, float x, float y, float k, Color c, bool on, bool focus)
    {
        if (focus) using (SolidBrush b = new SolidBrush(Ink.Fade(c, .35))) g.FillRectangle(b, x - 7 * k, y - 12 * k, 14 * k, 24 * k);
        using (SolidBrush b = new SolidBrush(on ? Ink.Text : Ink.Dim)) g.FillRectangle(b, x - 4 * k, y - 9 * k, 8 * k, 18 * k);
    }
    public override void Under(Graphics g, float x, float wide, float y, float k, Color c, bool mode) { using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, x, y, wide, 2 * k); }

    // ---- The small window

    /// <summary>The paper of the small window hangs from its upper edge.</summary>
    static string Small0(Scene s, out string paper, out int sign, out double shade)
    {
        if (s.Mode == 3) { paper = s.Act == Act.Off || s.Act == Act.Summon ? "" : "black"; sign = -1; shade = 0; return paper; }
        shade = s.Act == Act.Off ? .42 : s.Act == Act.Pause ? .45 : 0; paper = s.Mode == 0 ? s.Cold ? "blue" : "yellow" : s.Mode == 1 ? "red" : "white"; sign = s.Mode == 0 ? s.Cold ? 1 : 0 : s.Mode == 1 ? s.Act == Act.Fire || s.Act == Act.Pill ? -1 : 2 : s.Act == Act.Tape ? 4 : 3; return s.Act == Act.Ring ? "" : paper;
    }
    public override void Bar(Graphics g, Scene s)
    {
        string paper; int sign; double shade; if (Small0(s, out paper, out sign, out shade) == "") return; Charm c = Tiny0(s, paper, sign, shade);
        Art.Put(g, c.All, new Rectangle(P(4, s) + P(6, s), 0, c.All.Width, P(4, s)), new Rectangle(0, 0, c.All.Width, P(4, s)));
    }
    public override void Tiny(Canvas c, Scene s)
    {
        if (s.Mode == 3) { TinyDemon(c, s); return; } string paper; int sign; double shade; string any = Small0(s, out paper, out sign, out shade); int x = c.P(6), y = -c.P(4); Graphics g = c.G;
        if (any == "")
        {
            int d = c.P(48); c.Put(Art.Picture("talisman-core.png", c.P(26), c.P(26)), c.P(24) - c.P(26) / 2, c.P(24) - c.P(26) / 2); if (s.Closing < 0) return; float r = (float)(12 + 9 * Math.Min(1, s.Closing));
            foreach (float wide in new[] { 5f, 2.4f, 1 }) using (Pen p = new Pen(wide > 4 ? Ink.Fade(orange.Glow, .5) : wide > 2 ? orange.Line : orange.Heart, wide)) g.DrawEllipse(p, 24 - r, 24 - r, 2 * r, 2 * r); return;
        }
        Charm own = Tiny0(s, paper, sign, shade); double left = s.Mode == 0 ? s.Level : s.Mode == 2 && s.Act == Act.Play ? 1 - s.Swept : 1; bool burns = s.Mode == 0 ? s.Act == Act.Run || s.Act == Act.Pause || s.Act == Act.Stop : s.Act == Act.Play || s.Act == Act.Stop;
        if (!burns) c.Put(own.All, x, y);
        else
        {
            Fire f = s.Act == Act.Pause ? cold : s.Act == Act.Stop ? ember : s.Mode == 0 && s.Cold ? blue : orange; double at = s.Act == Act.Stop ? s.Mode == 0 ? 25 : 34 : 25 + 21 * left;
            if (f != cold) Glow(c, s, f.Glow, 24, (float)at - 4, 23, 22, s.Act == Act.Stop ? .5 + .5 * s.Beat(5) : .85); own.Put(c, x, y, at, f, s.Turn);
        }
        if (s.Act == Act.Seek) { int h = c.P(14); Bitmap light = Art.Made("shine", own.All.Width - c.P(5), h, to => { using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(0, -1, 9, h + 2), Color.FromArgb(0, 255, 240, 210), Color.FromArgb(130, 255, 240, 210), 90f)) to.FillRectangle(b, 0, 0, own.All.Width, h); }); double at = Frac(s.Turn / 1.8); c.Put(light, x + c.P(2.5f), (int)(c.P(62) * at) - h, Math.Min(1, (1 - at) * 4)); }
        if (s.Act == Act.Tape) using (SolidBrush b = new SolidBrush(Ink.Fade(Hex(0xd8361e), .5 + .5 * s.Beat(2)))) g.FillEllipse(b, 34, 36, 7, 7);
        if (s.Act == Act.Pill) c.Put(Art.Picture("talisman-pill.png", c.P(44), c.P(44)), c.P(2), c.P(2));
        if (s.Act == Act.Done) c.Put(Art.Picture("talisman-done.png", c.P(38), c.P(38)), c.P(5), c.P(7));
        if (s.Act == Act.Fire)
        {
            using (SolidBrush b = new SolidBrush(Hex(0x170706))) using (GraphicsPath p = Ink.Box(new RectangleF(17, 3, 14, 41), 6.9f)) g.FillPath(b, p);
            if (s.Zone) { float a = (float)(4 + 40 * s.Top), b1 = (float)(4 + 40 * s.Bottom); using (SolidBrush b = new SolidBrush(Ink.Fade(Hex(0x4fae7c), s.Inside ? .8 : .5))) g.FillRectangle(b, 1, a, 46, b1 - a); using (SolidBrush b = new SolidBrush(Hex(0xc9f5d6))) { g.FillRectangle(b, 1, a, 46, 1.4f); g.FillRectangle(b, 1, b1 - 1.4f, 46, 1.4f); } }
            if (s.Ball >= 0) Flame(c, s, 24, (float)(4 + 40 * s.Ball), .5f);
        }
    }
    /// <summary>The mask on its black paper, which burns up to its chin.</summary>
    void TinyDemon(Canvas c, Scene s)
    {
        Graphics g = c.G; const float Y = 24; if (s.Act == Act.Off) { At(c, Art.Made("rolled", c.P(48), c.P(48), to => { Bitmap b = Art.Picture("boss-talisman-roll.png", c.P(76), c.P(330)); Art.Put(to, b, new Rectangle(c.P(24) - b.Width / 2, 0, b.Width, c.P(48)), new Rectangle(0, c.P(156), b.Width, c.P(48))); }), 0, 0, .8); return; }
        if (s.Act == Act.Summon) { double way = s.Still ? .35 : Frac(s.Turn / 5); float at = (float)(46 - 46 * Math.Min(1, way / .85)); if (at > 2) Glow(c, s, orange.Glow, 24, at, 22, 18, .7); Ticket(s, .22f).Put(c, c.P(16), c.P(1.5f), at, orange, s.Turn); return; }
        Charm own = Tiny0(s, "black", -1, 0); int x = c.P(6), y = -c.P(4); bool fire = s.Health >= 0 && (s.Act == Act.Fight || s.Act == Act.Check) || s.Act == Act.Stop, check = s.Act == Act.Check;
        if (fire) { double at = s.Act == Act.Stop ? 40 : 28 + 20 * Math.Min(1, s.Health); Fire f = s.Act == Act.Stop ? ember : soul; Glow(c, s, f.Glow, 24, (float)at - 4, 23, 22, s.Act == Act.Stop ? .5 : .85); own.Put(c, x, y, at, f, s.Turn); } else c.Put(own.All, x, y);
        Mask(c, 24, Y, .36f, s.Act == Act.Seek ? .35 + .3 * s.Beat(2) : s.Act == Act.Done ? .5 : 1); if (s.Act == Act.Fight || check) Eyes(c, 24, Y, .36f, check ? Hex(0xffe2a0) : pale, .93 + .07 * s.Beat(2.1)); if (s.Act == Act.Done) c.Put(Art.Picture("boss-talisman-won.png", c.P(38), c.P(38)), c.P(5), c.P(7));
        if (!check) return; float far = (float)Math.Max(0, Math.Min(1, s.Far)); using (Pen p = new Pen(Ink.Fade(paid, s.Mash ? .4 : 1), 1.6f)) g.DrawEllipse(p, 7, 7, 34, 34); if (s.Mash) { if (far > 0) using (Pen p = new Pen(paid, 3)) g.DrawArc(p, 7, 7, 34, 34, -90, 360 * far); return; }
        float r = 23 - 6 * far; using (Pen p = new Pen(Hex(0xfff3d2), 2)) g.DrawEllipse(p, 24 - r, 24 - r, 2 * r, 2 * r);
    }
    /// <summary>Half of each paper, with the lower end burnt off.</summary>
    public override void Sample(Graphics g, float x, float y, float r)
    {
        float w = r * .62f, top = y - r * .92f, end = y + r * .62f; PointF[] edge = { new PointF(x + w, end - r * .28f), new PointF(x + w * .45f, end + r * .06f), new PointF(x, end - r * .16f), new PointF(x - w * .5f, end + r * .2f), new PointF(x - w, end - r * .02f) };
        using (SolidBrush b = new SolidBrush(Hex(0xe8b33c))) g.FillPolygon(b, new[] { new PointF(x - w, top), new PointF(x, top), edge[2], edge[3], edge[4] }); using (SolidBrush b = new SolidBrush(Hex(0x3a69ad))) g.FillPolygon(b, new[] { new PointF(x, top), new PointF(x + w, top), edge[0], edge[1], edge[2] });
        using (Pen p = new Pen(Hex(0xff8a34), Math.Max(1, r * .16f)) { LineJoin = LineJoin.Round }) g.DrawLines(p, edge);
    }

    // ---- The burning. Both are only for this theme.

    /// <summary>The colors of a burning edge: its glow, its line, and the heart of that line, and how wide they are.</summary>
    class Fire
    {
        public readonly Color Glow, Line, Heart; public readonly double GlowWide, GlowStrong, LineWide, HeartWide;
        public Fire(int glow, int line, int heart, double glowWide, double glowStrong, double lineWide, double heartWide) { Glow = Of(glow); Line = Of(line); Heart = Of(heart); GlowWide = glowWide; GlowStrong = glowStrong; LineWide = lineWide; HeartWide = heartWide; }
        static Color Of(int c) { return Color.FromArgb(255, c >> 16 & 255, c >> 8 & 255, c & 255); }
    }

    /// <summary>A paper that burns. It knows for each point when the fire comes there, so the edge is never straight and changes on its way. Only a few rows around the edge are made anew, and the rest is one kept picture.</summary>
    class Charm : IDisposable
    {
        /// <summary>The whole paper.</summary>
        public readonly Bitmap All;
        readonly int w, h; readonly float k; readonly double fine, least, most; readonly bool round; readonly int[] pixels, row; readonly float[] way, steep, calm;
        readonly Dictionary<Fire, int[]> fires = new Dictionary<Fire, int[]>(); readonly byte[] chars; readonly Edge[] edges = new Edge[4];
        /// <summary>So far does the edge reach over what is burnt, and the black into the paper. In places of 100 %, for a wide paper.</summary>
        const double Out = 13, Deep = 27; const int Fineness = 8;
        class Edge { public Bitmap Picture; public int At = int.MinValue, Time, Top; public Fire Fire; }

        /// <summary>`when`: at which height, or how far from the middle, the fire comes to a point. `fine`: how thin the edge is. `round`: the fire comes from all sides.</summary>
        public Charm(Bitmap all, float k, double fine, Func<double, double, double> when, bool round = false)
        {
            All = all; w = all.Width; h = all.Height; this.k = k; this.fine = fine; this.round = round; pixels = new int[w * h]; way = new float[w * h]; steep = new float[w * h]; calm = new float[w * h]; row = new int[w];
            BitmapData d = all.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); for (int y = 0; y < h; y++) Marshal.Copy(d.Scan0 + y * d.Stride, pixels, y * w, w); all.UnlockBits(d);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { double v = when(x / k, y / k); way[y * w + x] = (float)v; least = Math.Min(least, v - y / k); most = Math.Max(most, v - y / k); }
            // The black part has no teeth: it is the same edge, made even over some points around.
            int wide = Math.Max(1, (int)(5 * k * Math.Min(1, fine))); double[] sum = new double[Math.Max(w, h) + 1];
            for (int y = 0; y < h; y++) { for (int x = 0; x < w; x++) sum[x + 1] = sum[x] + way[y * w + x]; for (int x = 0; x < w; x++) { int a = Math.Max(0, x - wide), b = Math.Min(w, x + wide + 1); calm[y * w + x] = (float)((sum[b] - sum[a]) / (b - a)); } }
            for (int x = 0; x < w; x++) { for (int y = 0; y < h; y++) sum[y + 1] = sum[y] + calm[y * w + x]; for (int y = 0; y < h; y++) { int reach = Math.Min(wide, Math.Min(y, h - 1 - y)), a = y - reach, b = y + reach + 1; calm[y * w + x] = (float)((sum[b] - sum[a]) / (b - a)); } }
            // How fast that changes says how far the edge really is.
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int i = y * w + x; double dx = (way[y * w + Math.Min(w - 1, x + 1)] - way[y * w + Math.Max(0, x - 1)]) * k / 2, dy = (way[Math.Min(h - 1, y + 1) * w + x] - way[Math.Max(0, y - 1) * w + x]) * k / 2; steep[i] = (float)(1 / Math.Max(1, Math.Min(2.2, Math.Sqrt(dx * dx + dy * dy)))); }
            chars = new byte[(int)(Deep * Fineness) + 2]; for (int n = 0; n < chars.Length; n++) { double at = n / (double)Fineness; chars[n] = (byte)(255 * (1 - (1 - .55 * Soft((20 - at) / 3.5)) * (1 - Soft((7.5 - at) / 3.5)) * (1 - Soft((3 - at) / .8))) * Math.Min(1, (Deep - at) / 4)); }
        }
        static double Soft(double n) { return 1 / (1 + Math.Exp(-1.7 * n)); }
        int[] Colors(Fire f)
        {
            int[] of; if (fires.TryGetValue(f, out of)) return of; of = new int[(int)(2 * Out * Fineness) + 2];
            for (int n = 0; n < of.Length; n++)
            {
                double far = Math.Abs(n / (double)Fineness - Out), a = f.GlowStrong * (Soft((f.GlowWide / 2 - far) / 3.5) - Soft((-f.GlowWide / 2 - far) / 3.5)) * Math.Min(1, (Out - far) / 3); double r = f.Glow.R * a, g = f.Glow.G * a, b = f.Glow.B * a;
                for (int i = 0; i < 2; i++) { Color c = i == 0 ? f.Line : f.Heart; double wide = i == 0 ? f.LineWide : f.HeartWide, s = wide <= 0 ? 0 : Math.Max(0, Math.Min(1, (wide / 2 - far) * k * fine + .5)); r += (c.R - r) * s; g += (c.G - g) * s; b += (c.B - b) * s; a += (1 - a) * s; }
                of[n] = (int)(255 * a) << 24 | (int)r << 16 | (int)g << 8 | (int)b;
            }
            return fires[f] = of;
        }

        /// <summary>Puts what is left of it there. `at`: how far the fire has come. `time`: seconds, for the edge that glimmers. `which`: 0, or up to 3 when one paper is seen with more edges at once.</summary>
        public void Put(Canvas c, int x, int y, double at, Fire f, double time, int which = 0)
        {
            Edge e = edges[which]; if (e == null) edges[which] = e = new Edge { Picture = Canvas.New(w, round ? h : Math.Min(h, (int)Math.Ceiling((most - least + Deep * fine + 2.2 * Out * fine) * k) + 2)) };
            int now = (int)Math.Round(at * k * 8), beat = f.GlowStrong <= 0 ? 0 : (int)(time * 14); if (e.At != now || e.Time != beat || e.Fire != f) { e.At = now; e.Time = beat; e.Fire = f; Burn(e, now / 8.0 / k, beat / 14.0); }
            if (e.Top > 0) c.Put(All, new Rectangle(x, y, w, e.Top), new Rectangle(0, 0, w, e.Top)); c.Put(e.Picture, x, y + e.Top);
        }
        void Burn(Edge e, double at, double time)
        {
            int high = e.Picture.Height, top = e.Top = round ? 0 : Math.Max(0, Math.Min(h - 1, (int)Math.Floor((at - Deep * fine - most) * k))); int[] of = Colors(e.Fire), flick = new int[w]; float reach = (float)(Out * fine), deep = (float)(Deep * fine), unit = (float)(Fineness / fine), sharp = k * (float)Math.Max(1, .6 / fine), fire = (float)at;
            for (int x = 0; x < w; x++) { double n = x / k / fine; flick[x] = (int)(256 * Math.Max(0, Math.Min(1, .93 + .07 * Math.Sin(n * .23 + time * 2.3 + 1.7 * Math.Sin(n * .07 - time * 1.1))))); }
            BitmapData d = e.Picture.LockBits(new Rectangle(0, 0, w, high), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            for (int y = 0; y < high; y++)
            {
                int from = (top + y) * w; for (int x = 0; x < w; x++)
                {
                    int i = from + x, p = top + y < h ? pixels[i] : 0; if (p == 0) { row[x] = 0; continue; } float left = fire - way[i], under = fire - calm[i]; if (left >= deep && under >= deep) { row[x] = p; continue; }
                    float near = left * steep[i]; if (near <= -reach) { row[x] = 0; continue; }
                    int solid = p >> 24 & 255, a = 0, r = 0, g = 0, b = 0; float seen = near * sharp + .5f;
                    if (seen > 0) { int keep = seen >= 1 ? 256 : (int)(256 * seen), black = under >= deep ? 0 : chars[Math.Max(0, (int)(under * unit))], bright = keep * (255 - black) >> 8; a = solid * keep >> 8; r = (p >> 16 & 255) * bright >> 8; g = (p >> 8 & 255) * bright >> 8; b = (p & 255) * bright >> 8;
                        // Yellow and white paper gets brown first, and not green.
                        if (r > b) g = g * (1020 - black) / 1020; }
                    if (near < reach) { int s = of[(int)((near + reach) * unit)], m = flick[x] * solid >> 8, sa = (s >> 24 & 255) * m >> 8, rest = 255 - sa; a = sa + a * rest / 255; r = ((s >> 16 & 255) * m >> 8) + r * rest / 255; g = ((s >> 8 & 255) * m >> 8) + g * rest / 255; b = ((s & 255) * m >> 8) + b * rest / 255; }
                    row[x] = a << 24 | Math.Min(a, r) << 16 | Math.Min(a, g) << 8 | Math.Min(a, b);
                }
                Marshal.Copy(row, 0, d.Scan0 + y * d.Stride, w);
            }
            e.Picture.UnlockBits(d);
        }
        /// <summary>Cuts a picture along the edge of the paper. `edge`: how much is there. It is read from `left`, and from row `after` on `more` rows further down.</summary>
        public static void Trim(Bitmap b, Bitmap edge, int left, int after, int more)
        {
            int w = b.Width, h = b.Height; int[] own = new int[w], cut = new int[edge.Width]; Rectangle all = new Rectangle(0, 0, w, h); BitmapData d = b.LockBits(all, ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb), m = edge.LockBits(new Rectangle(0, 0, edge.Width, edge.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            for (int y = 0; y < h; y++)
            {
                Marshal.Copy(d.Scan0 + y * d.Stride, own, 0, w); Marshal.Copy(m.Scan0 + Math.Min(edge.Height - 1, y >= after ? y + more : y) * m.Stride, cut, 0, cut.Length);
                for (int x = 0; x < w; x++) { int s = left + x < cut.Length ? cut[left + x] >> 24 & 255 : 0, p = own[x]; own[x] = s == 0 ? 0 : (p >> 24 & 255) * s / 255 << 24 | (p >> 16 & 255) * s / 255 << 16 | (p >> 8 & 255) * s / 255 << 8 | (p & 255) * s / 255; }
                Marshal.Copy(own, 0, d.Scan0 + y * d.Stride, w);
            }
            b.UnlockBits(d); edge.UnlockBits(m);
        }
        /// <summary>A number between 0 and 1 for each place, that changes softly from one whole place to the next.</summary>
        public static double Noise(double x, double y)
        {
            int a = (int)Math.Floor(x), b = (int)Math.Floor(y); double u = x - a, v = y - b; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
            return (Chance(a, b) * (1 - u) + Chance(a + 1, b) * u) * (1 - v) + (Chance(a, b + 1) * (1 - u) + Chance(a + 1, b + 1) * u) * v;
        }
        static double Chance(int x, int y) { unchecked { uint n = (uint)(x * 374761393 + y * 668265263); n = (n ^ n >> 13) * 1274126177; return ((n ^ n >> 16) & 0xffff) / 65536.0; } }
        public void Dispose() { foreach (Edge e in edges) if (e != null) { Canvas.Forget(e.Picture); e.Picture.Dispose(); } Canvas.Forget(All); All.Dispose(); }
    }
}
