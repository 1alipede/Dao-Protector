using System;
using System.Drawing;
using System.Drawing.Drawing2D;

/// <summary>Ink on dark paper: one brush stroke makes a ring. It is whole right after a gain, and it gets shorter until the alert goes out. The modes and the large buttons are characters.</summary>
partial class BrushLook : Look
{
    static readonly PointF Core = new PointF(246, 236);
    readonly BrushRing stroke = new BrushRing("ring.png"), hair = new BrushRing("thin.png"), second = new BrushRing("thin.png");
    public BrushLook() : base("Ink")
    {
        Small = "font-ink.ttf"; Large = "font-ink-large.ttf"; Size = 1; LargeSize = 1.05f; PlainNumbers = true; Corner = 4; Knob = 20;
        Title = "Dao Protector"; TitleSize = 14.5f; TitleGap = 0;
        Modes = new[] { new RectangleF(12, 54, 96, 80), new RectangleF(12, 136, 96, 80), new RectangleF(12, 218, 96, 80), new RectangleF(12, 300, 96, 80) }; ModeHigh = 80;
        Stage = new RectangleF(100, 90, 292, 292); Words = new RectangleF(139, 186, 214, 100); WordSize = 36;
        Note = new RectangleF(22, 382, 396, 46); NoteSide = 0; NoteSize = 21; Page = 494; Tabs = 475; TabGap = 24; TabSize = 14.5f;
        Facts = new[] { Fact(22, 122), Fact(156, 132), Fact(290, 130) }; Start = new RectangleF(22, 650, 190, 64); Second = new RectangleF(228, 650, 190, 64);
    }
    static Spot Fact(float x, float wide) { return new Spot { NameX = x, NameY = 439, ValueY = 439, Behind = true, NameSize = 12.4f, ValueSize = 12.4f, Area = new RectangleF(x - 1, 429, wide, 20) }; }

    public override void Colors()
    {
        Ink.Back = Hex(0x141311); Ink.Panel = Hex(0x201e1a); Ink.Line = Hex(0x4c463c); Ink.Text = Hex(0xece4d4); Ink.Dim = Hex(0x9c9486); Ink.Jade = Hex(0xc08a2e); Ink.Violet = Hex(0x7d8f9d); Ink.Foe = Hex(0xa07ba5);
        Ink.Qi = Hex(0xb9d3d3); Ink.Physique = Hex(0xb93226); Ink.Gold = Hex(0xd8a657); Ink.Good = Hex(0xa3b57c); Ink.Bad = Hex(0xdd5a46); Ink.Warn = Hex(0xe0925e); Ink.Paper = Ink.Back;
    }
    public override Color Cult(bool cold) { return Hex(0xb93226); }
    public override Color Deep(int mode) { return Hex(mode == 3 ? 0x957099 : mode == 2 ? 0x7d8f9d : mode == 1 ? 0xc08a2e : 0xb93226); }

    public override string Sky(Scene s) { return "ink"; }
    public override void Ground(Graphics g, Scene s) { Paper(g); }
    public override void Setup(Graphics g, Scene s) { Paper(g); }
    public override void Bar(Graphics g, Scene s) { Paper(g); }
    /// <summary>The fibres of dark paper: long and faint.</summary>
    static void Paper(Graphics g)
    {
        GraphicsState was = g.Save(); Random r = new Random(9);
        using (Pen p = new Pen(Color.FromArgb(7, 236, 228, 212), 1)) for (int n = 0; n < 1600; n++) { float x = r.Next(-200, 440), y = r.Next(738), w = r.Next(60, 320); g.DrawBezier(p, x, y, x + w / 3, y + r.Next(-2, 3), x + 2 * w / 3, y + r.Next(-2, 3), x + w, y + r.Next(-1, 2)); }
        g.Restore(was);
    }
    public override void Drop() { base.Drop(); foreach (BrushRing r in new[] { stroke, hair, second }) { r.Dispose(); } }

    static RectangleF Round(float r) { return new RectangleF(Core.X - r, Core.Y - r, 2 * r, 2 * r); }
    static void Dot(Graphics g, Color c, float x, float y, float r) { using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r); }
    static void Brushed(Canvas c, BrushRing r, Color color, double part, double strong = 1, float dx = 0, float dy = 0) { if (part <= 0) return; int side = 2 * c.P(144); c.Put(r.Cut(side, color, part), c.P(Core.X + dx) - side / 2, c.P(Core.Y + dy) - side / 2, strong); }

    /// <summary>The stroke rests while nothing changes: it is drawn anew when a part of it goes.</summary>
    public override int Pace(Scene s) { if (s.Mode == 3) return BossPace(s); return s.Mode == 0 && s.Act != Act.Seek ? s.Act == Act.Stop ? 66 : 0 : s.Act == Act.Pill || s.Act == Act.Done ? 0 : base.Pace(s); }
    public override void Move(Canvas c, Scene s)
    {
        if (s.Mode == 3) { BossMove(c, s); return; }
        Graphics g = c.G; Color bone = Ink.Text, pale = Ink.Mix(Ink.Back, bone, .28), gray = Ink.Mix(Ink.Back, bone, .5), wrong = Ink.Mix(Ink.Bad, Ink.Back, .35), blue = Ink.Mix(Ink.Back, Ink.Violet, .6);
        if (s.Mode == 0)
        {
            if (s.Act == Act.Off || s.Act == Act.Seek) Brushed(c, hair, pale, 1); else { using (Pen p = new Pen(Ink.Mix(Ink.Back, s.Act == Act.Stop ? Ink.Bad : bone, s.Act == Act.Stop ? .45 : .24), 1.5f) { DashPattern = new[] { 1.3f, 4.6f } }) if (s.Level < .98 || s.Act == Act.Stop) g.DrawEllipse(p, Round(118)); }
            if (s.Act == Act.Stop) Brushed(c, stroke, Ink.Bad, .2, s.Still ? 1 : .62 + .38 * s.Beat(5)); else if (s.Act == Act.Run || s.Act == Act.Pause) Brushed(c, stroke, s.Act == Act.Pause ? gray : s.Cold ? Ink.Qi : bone, s.Level);
        }
        else if (s.Mode == 1)
        {
            Color own = s.Graded ? s.Mood : Ink.Gold;
            if (s.Act == Act.Ring)
            {
                using (Pen p = new Pen(bone, 1.8f)) g.DrawEllipse(p, Round(66)); if (s.Closing < 0) return; float r = (float)(66 + 58 * Math.Min(1, s.Closing));
                // A few hairs that lie close together.
                double[] far = { -3.4, -1.4, .5, 2.2, 3.8 }; float[] wide = { .9f, 2.4f, 2.6f, 1.6f, .8f }; for (int n = 0; n < 5; n++) using (Pen p = new Pen(Ink.Fade(own, n % 4 == 0 ? .6 : .95), wide[n])) g.DrawArc(p, Round((float)(r + far[n])), -84 + 3 * n, 350 - 5 * n);
            }
            else if (s.Act == Act.Fire) { Brushed(c, hair, pale, 1); Band(c, s); }
            else if (s.Act == Act.Pill || s.Graded) Brushed(c, stroke, own, 1);
            else Brushed(c, hair, s.Act == Act.Stop ? wrong : pale, 1);
        }
        else if (s.Act == Act.Done) Brushed(c, stroke, bone, 1);
        else
        {
            Brushed(c, hair, s.Act == Act.Stop ? wrong : s.Act == Act.Off ? pale : blue, 1);
            if (s.Act == Act.Tape && s.Ms >= 60000) Brushed(c, second, blue, 1, 1, 6, 5); if (s.Act == Act.Play || s.Act == Act.Tape) Brushed(c, stroke, bone, s.Act == Act.Tape ? s.Ms % 60000 / 60000.0 : s.Swept);
        }
        // A drop of ink that runs around while it looks for something to do.
        if (s.Act == Act.Seek) for (int n = 0; n < 9; n++) { double a = (s.Turn * 60 + n * 7) * Math.PI / 180; Dot(g, Ink.Fade(Ink.Text, .1 + .1 * n), Core.X + 116 * (float)Math.Cos(a), Core.Y + 116 * (float)Math.Sin(a), 1.4f + .42f * n); }
    }
    static float Level(double at) { return (float)(-100 + 200 * Math.Max(0, Math.Min(1, at))); }
    static void Band(Canvas c, Scene s)
    {
        float x = Core.X; if (s.Zone)
        {
            float a = Core.Y + Level(s.Top), b = Core.Y + Level(s.Bottom);
            using (GraphicsPath p = new GraphicsPath()) using (SolidBrush f = new SolidBrush(Ink.Fade(Color.FromArgb(83, 112, 77), s.Inside ? .85 : .5))) { p.AddBezier(x - 122, a + 1, x - 60, a - 3, x + 60, a + 3, x + 124, a - 1); p.AddLine(x + 124, a - 1, x + 121, b); p.AddBezier(x + 121, b, x + 50, b + 3, x - 60, b - 3, x - 119, b + 1); p.CloseFigure(); c.G.FillPath(f, p); }
        }
        if (s.Ball < 0) return; int d = c.P(19); float y = Core.Y + Level(s.Ball); Bitmap dot = Art.Of("dot", d, d, s.Inside ? Ink.Gold : Ink.Bad); foreach (int side in new[] { -1, 1 }) c.Put(dot, c.P(x + 117 * side) - d / 2, c.P(y) - d / 2);
    }
    public override void Say(Canvas c, Scene s)
    {
        string small = s.Small, third = s.Third; if (s.Mode == 3) MoonLook.Lines(s);
        Say(c, s, "", s.Color == Ink.Text ? Color.FromArgb(255, 250, 240) : s.Color, s.Alarm ? Ink.Bad : Ink.Mix(Ink.Text, Ink.Dim, .35), s.Act == Act.Ring ? 104 : s.Act == Act.Check ? 111 : 178); s.Small = small; s.Third = third;
        if (s.Act == Act.Tape) Dot(c.G, Ink.Fade(Ink.Bad, .45 + .55 * s.Beat(2)), Core.X, Core.Y - 42, 5);
    }

    /// <summary>The character of the mode, and beside it the stroke that gets shorter.</summary>
    public override void Tiny(Canvas c, Scene s)
    {
        if (s.Mode == 3) { BossTiny(c, s); return; }
        bool on = s.Act != Act.Off; int side = c.P(42), high = c.P(44), top = c.P(2); double part = s.Act == Act.Run || s.Act == Act.Pause ? s.Level : s.Act == Act.Play ? s.Swept : s.Act == Act.Tape ? s.Ms % 60000 / 60000.0 : s.Act == Act.Ring ? 1 - Math.Max(0, Math.Min(1, s.Closing)) : on && s.Act != Act.Seek ? 1 : 0; int left = (int)(high * part);
        c.Put(Art.Of("mode" + s.Mode, side, side, s.Act == Act.Stop ? Ink.Bad : on ? Ink.Text : Ink.Dim), c.P(8), c.P(2), s.Act == Act.Stop ? .55 + .45 * s.Beat(5) : 1); Bitmap b = Art.Of("bar", c.P(6), high, s.Act == Act.Stop ? Ink.Bad : s.Mode == 0 ? Ink.Cult : on ? s.Mood : Ink.Dim);
        c.Put(Art.Of("bar", c.P(6), high, Ink.Mix(Ink.Back, Ink.Text, .2)), c.P(1), top); if (left > 0) c.Put(b, new Rectangle(c.P(1), top + high - left, b.Width, left), new Rectangle(0, high - left, b.Width, left));
        if (s.Act == Act.Seek) Dot(c.G, Ink.Text, 4, (float)(24 + 19 * Math.Sin(s.Turn * 2.4)), 2.6f);
        if (s.Act == Act.Fire && s.Ball >= 0) Dot(c.G, s.Inside ? Ink.Good : Ink.Bad, 4, (float)(4 + 40 * s.Ball), 3);
    }
    public override void Sample(Graphics g, float x, float y, float r) { r *= .8f; using (Pen p = new Pen(Color.FromArgb(236, 228, 212), r * .5f) { StartCap = LineCap.Round, EndCap = LineCap.Triangle }) g.DrawArc(p, x - r * .8f, y - r * .8f, r * 1.6f, r * 1.6f, -110, 300); }

    // ---- The parts

    /// <summary>A drop of ink and a circle.</summary>
    public override void Mark(Graphics g, float x, float y, float r, double on, Color c, Color off, double seen)
    {
        if (on < 1) using (Pen p = new Pen(Ink.Fade(off, seen * (1 - on)), r * .24f)) g.DrawEllipse(p, x - r * .86f, y - r * .86f, r * 1.72f, r * 1.72f);
        if (on > 0) using (SolidBrush b = new SolidBrush(Ink.Fade(c, seen * on))) g.FillClosedCurve(b, Blot(x, y, r * (float)(.6 + .4 * on)), FillMode.Winding, .5f);
    }
    /// <summary>Nearly a circle.</summary>
    static PointF[] Blot(float x, float y, float r)
    {
        double[] far = { 1, .95, 1.03, .97, 1.04, .94, 1, 1.05, .96, 1.02, .95, 1.03, .98, 1.04, .95, 1.01, .97, 1.03 }; PointF[] all = new PointF[far.Length];
        for (int n = 0; n < far.Length; n++) { double a = n * 2 * Math.PI / far.Length; all[n] = new PointF(x + (float)(r * far[n] * Math.Cos(a)), y + (float)(r * far[n] * Math.Sin(a))); } return all;
    }
    public override void Switch(Graphics g, float right, float y, float k, double at, Color c, bool lit, double seen) { Mark(g, right - 9 * k, y, 8.4f * k, at, c, lit ? Ink.Text : Ink.Dim, seen); }
    public override void Slide(Graphics g, float x0, float x1, float x, float y, float k, Color c, bool on, bool focus)
    {
        using (Pen back = new Pen(Ink.Line, 1.5f * k)) g.DrawBezier(back, x0, y, x1 * .3f, y - 1.3f * k, x1 * .7f, y + 1.4f * k, x1, y); Color own = on ? Ink.Text : Ink.Dim;
        Bitmap b = Art.Of("line", (int)x1, (int)Math.Round(9 * k), own); Art.Put(g, b, new Rectangle(0, (int)(y - 4.4f * k), (int)x, b.Height), new Rectangle(0, 0, (int)x, b.Height)); int d = (int)Math.Round((focus ? 19 : 17) * k); Art.Put(g, Art.Of("dot", d, d, own), (int)(x - d / 2f), (int)(y - d / 2f));
    }
    public override void Under(Graphics g, float x, float wide, float y, float k, Color c, bool mode) { Art.Put(g, Art.Of("under", (int)(wide + 6 * k), (int)Math.Round(7 * k), c == Ink.Warn || c == Ink.Dim ? c : Ink.Text), (int)(x - 3 * k), (int)y); }
    /// <summary>Its character with its name below, and a stroke at the left of the open one.</summary>
    public override void Mode(Graphics g, int mode, string name, RectangleF r, float k, bool lit, bool over, int state, Color own, Color lamp)
    {
        int s = (int)Math.Round(50 * k); Color sign = state == 2 && lamp == Ink.Bad ? Ink.Bad : lit || over ? Ink.Text : state == 1 ? Ink.Mix(own, Ink.Back, .15) : Ink.Mix(Ink.Dim, Ink.Back, .45);
        Art.Put(g, Art.Of("mode" + mode, s, s, sign), (int)(10 * k), (int)(4 * k)); if (lit) Art.Put(g, Art.Of("bar", (int)Math.Round(7 * k), (int)(68 * k), own), 0, (int)(5 * k));
        using (Font f = Ink.Font(12.3f * k)) { Ink.Spaced(g, name, f, lit || over ? Ink.Text : Ink.Dim, 13 * k, Ink.Middle(f, 65 * k), 0, 0); if (state > 0) Mark(g, 13 * k + Ink.Wide(g, name, f, 0) + 8 * k, 66 * k, 3.4f * k, 1, lamp, lamp, 1); }
    }
    /// <summary>Only a line below it.</summary>
    public override void Field(Graphics g, RectangleF r, float k, Color line, float thick, double fill, Color with)
    {
        if (fill > 0) using (GraphicsPath p = Ink.Box(r, 3 * k)) using (SolidBrush b = new SolidBrush(Ink.Fade(with, fill))) g.FillPath(b, p);
        using (Pen l = new Pen(line, (thick + .4f) * k)) g.DrawBezier(l, r.Left, r.Bottom, r.Left + r.Width * .3f, r.Bottom - 1.4f * k, r.Left + r.Width * .7f, r.Bottom + 1.2f * k, r.Right, r.Bottom - .5f * k);
    }
    public override void Chosen(Graphics g, RectangleF r, float k, Color c, bool row) { Art.Put(g, Art.Of("mark", (int)r.Width, (int)r.Height, Ink.Fade(c, row ? .55 : .62)), (int)r.X, (int)Math.Round(r.Y)); }
    /// <summary>It is struck out.</summary>
    public override void Missing(Graphics g, float x, float wide, float y, float k) { using (Pen p = new Pen(Ink.Fade(Ink.Bad, .6), 1.1f * k)) g.DrawBezier(p, x - 2 * k, y + 1.5f * k, x + wide * .3f, y - .8f * k, x + wide * .7f, y + 2.4f * k, x + wide + 2 * k, y); }
}
