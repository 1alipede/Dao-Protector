using System;
using System.Drawing;
using System.Drawing.Drawing2D;

/// <summary>Night: a moon, red for Physique and silver for Qi. It is full right after a gain, and a shadow covers it until the alert goes out. For alchemy it is golden, for the macros the sun behind it makes a ring.</summary>
partial class MoonLook : Look
{
    static readonly PointF Core = new PointF(220, 212);
    const float R = 118, FrontAt = 230;
    public MoonLook() : base("Moon") { Knob = 33; Size = 1.06f; LargeSize = 1.12f; }

    public override void Colors()
    {
        Ink.Back = Hex(0x0a0a0b); Ink.Panel = Hex(0x1a1718); Ink.Line = Hex(0x3e3536); Ink.Text = Hex(0xe9dfd0); Ink.Dim = Hex(0x9a8f85); Ink.Jade = Hex(0xdda94f); Ink.Violet = Hex(0xcfd3d8); Ink.Foe = Hex(0xa88fd8);
        Ink.Qi = Hex(0x93b6ba); Ink.Physique = Hex(0xc8412e); Ink.Gold = Hex(0xdda94f); Ink.Good = Hex(0x9dba72); Ink.Bad = Hex(0xe0604a); Ink.Warn = Hex(0xe08a5c); Ink.Paper = Ink.Mix(Ink.Back, Ink.Text, .035);
    }
    public override Color Cult(bool cold) { return Hex(cold ? 0x7fb0b4 : 0xc8412e); }
    public override Color Deep(int mode) { return Hex(mode == 3 ? 0x5b3f91 : mode == 2 ? 0xd9d6ce : mode == 1 ? 0x8a5c1c : Ink.Cold ? 0x2f5a60 : 0x9c2a1e); }

    public override string Sky(Scene s)
    {
        if (s.Mode == 3) return s.Act == Act.Off ? "boss off" : s.Act == Act.Stop ? "boss stop" : s.Act == Act.Done ? "boss won" : "boss";
        string own = s.Cold ? "silver" : "red";
        if (s.Mode == 0) return s.Act == Act.Off ? "dark" : s.Act == Act.Pause ? own + " pause" : s.Act == Act.Stop ? own + " stop" : own;
        if (s.Mode == 2) return s.Act == Act.Off ? "shadow idle" : "shadow";
        return s.Act == Act.Off || s.Act == Act.Stop ? "dark" : s.Act == Act.Fire ? "gold fire" : "gold";
    }
    public override void Ground(Graphics g, Scene s)
    {
        if (s.Mode == 3) { BossGround(g, s); return; }
        string[] now = Sky(s).Split(' '); string more = now.Length > 1 ? now[1] : ""; Art.Put(g, Art.Sky(now[0], P(440, s), P(400, s)), 0, 0);
        double dim = more == "stop" ? .42 : more == "pause" ? .5 : more == "idle" ? .45 : 0; if (dim > 0) using (SolidBrush b = new SolidBrush(Ink.Fade(Ink.Back, dim))) g.FillRectangle(b, 0, 0, 440, 400);
        if (more == "fire") using (SolidBrush b = new SolidBrush(Ink.Fade(Ink.Back, .74))) g.FillEllipse(b, Round(R + .5f));
        Art.Put(g, Front(s), 0, P(FrontAt, s)); using (Pen line = new Pen(Ink.Mix(Ink.Back, Ink.Line, .75), 1)) g.DrawLine(line, 22, 473.5f, 418, 473.5f);
    }
    public override void Setup(Graphics g, Scene s)
    {
        // The last light behind a roof.
        using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(0, 580, 440, 159), Ink.Back, Ink.Mix(Ink.Back, Ink.Cult, .34), 90f) { Blend = new Blend { Positions = new[] { 0, .4f, 1 }, Factors = new[] { 0, .12f, 1 } } }) g.FillRectangle(b, 0, 582, 440, 156);
        GraphicsState was = g.Save(); g.TranslateTransform(0, 392); using (GraphicsPath roof = Art.Shape(Art.Roof)) using (SolidBrush b = new SolidBrush(Color.FromArgb(6, 5, 6))) g.FillPath(b, roof); g.Restore(was);
    }
    static int P(float n, Scene s) { return (int)Math.Round(n * s.K); }
    static RectangleF Round(float r) { return new RectangleF(Core.X - r, Core.Y - r, 2 * r, 2 * r); }
    /// <summary>The roof and who stands on it: the guard, the cauldron, or the guard and a shadow of him. Nobody while the watch is off.</summary>
    Bitmap Front(Scene s)
    {
        bool gone = s.Mode == 0 && s.Act == Act.Off, dark = Sky(s) == "dark"; Color rim = Ink.Fade(Ink.Mix(dark ? Ink.Dim : Ink.Own(s.Mode), Color.White, .15), dark ? .4 : .6);
        return Art.Made("front" + s.Mode + gone + rim.ToArgb(), P(440, s), P(170, s), g =>
        {
            g.ScaleTransform(s.K, s.K); g.TranslateTransform(0, -FrontAt); Color black = Color.FromArgb(6, 5, 6);
            using (GraphicsPath roof = Art.Shape(Art.Roof)) using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(0, 280, 440, 112), black, Ink.Back, 90f) { Blend = new Blend { Positions = new[] { 0, .5f, 1 }, Factors = new[] { 0, .15f, 1 } } }) { g.SetClip(new RectangleF(0, 281, 440, 110)); g.FillPath(b, roof); g.ResetClip(); }
            using (GraphicsPath edge = Art.Shape(Art.Rim)) using (Pen p = new Pen(rim, .9f)) g.DrawPath(p, edge);
            if (gone) return; using (SolidBrush b = new SolidBrush(black)) using (SolidBrush twin = new SolidBrush(Color.FromArgb(217, 43, 46, 51)))
            {
                if (s.Mode == 2) using (GraphicsPath p = Art.Shape(Art.Guard, 186, 333, 1.02f)) { p.FillMode = FillMode.Winding; g.FillPath(twin, p); }
                using (GraphicsPath p = s.Mode == 1 ? Art.Shape(Art.Pot, 268, 330) : Art.Shape(Art.Guard, 268, 331, 1.06f)) { p.FillMode = FillMode.Winding; g.FillPath(b, p); }
            }
        });
    }

    // ---- What moves

    /// <summary>What two circles share: the part of the moon that lies in the shadow.</summary>
    static GraphicsPath Shade(PointF a, float ra, PointF b, float rb)
    {
        GraphicsPath p = new GraphicsPath(); double dx = b.X - a.X, dy = b.Y - a.Y, d = Math.Sqrt(dx * dx + dy * dy); if (d >= ra + rb) return p;
        if (d <= Math.Abs(ra - rb)) { float r = Math.Min(ra, rb); PointF m = ra < rb ? a : b; p.AddEllipse(m.X - r, m.Y - r, 2 * r, 2 * r); return p; }
        double way = Math.Atan2(dy, dx) * 180 / Math.PI, x = (d * d + ra * ra - rb * rb) / (2 * d), one = Math.Acos(Math.Max(-1, Math.Min(1, x / ra))) * 180 / Math.PI, two = Math.Acos(Math.Max(-1, Math.Min(1, (d - x) / rb))) * 180 / Math.PI;
        p.AddArc(a.X - ra, a.Y - ra, 2 * ra, 2 * ra, (float)(way - one), (float)(2 * one)); p.AddArc(b.X - rb, b.Y - rb, 2 * rb, 2 * rb, (float)(way + 180 - two), (float)(2 * two)); p.CloseFigure(); return p;
    }
    /// <summary>Where the shadow stands. `full`: how much of the moon is left. A thin crescent stays.</summary>
    static PointF Shadow(double full) { full = Math.Min(1, full / Whole); double far = 17 + 226 * Math.Pow(full, .8); return new PointF((float)(Core.X + far * .87), (float)(Core.Y - far * .49)); }
    static bool Veil(Scene s) { return s.Mode == 0 && s.Act != Act.Off && s.Act != Act.Seek && s.Level < Whole; }
    /// <summary>Right after a gain the moon stays whole for a moment.</summary>
    const double Whole = .94;

    /// <summary>The clouds drift slowly, so few pictures are enough while nothing else moves. A gain shines a little quicker.</summary>
    public override int Pace(Scene s)
    {
        if (s.Mode == 3) return BossPace(s); if (s.Act == Act.Off) return 0; int p = base.Pace(s); if (s.Mode == 0 && s.Act != Act.Seek && s.Flash > 0) p = 50;
        return s.Act == Act.Stop ? 50 : p == 0 ? 100 : p;
    }
    /// <summary>The shadow with its soft edge. It is the same for some seconds, so it is kept.</summary>
    Bitmap veil; int veilAt = -1; float veilK;
    Bitmap Cover(Scene s)
    {
        int now = (int)(s.Level * 400); if (veil != null && now == veilAt && veilK == s.K) return veil;
        Canvas.Forget(veil); veil = Canvas.New(P(246, s), P(246, s)); veilAt = now; veilK = s.K; PointF dark = Shadow(now / 400.0);
        using (Graphics g = Graphics.FromImage(veil)) { Ink.Smooth(g); g.ScaleTransform(s.K, s.K); g.TranslateTransform(-97, -89); foreach (float r in new[] { 125, 122, 119f }) using (GraphicsPath p = Shade(Core, R + .6f, dark, r)) using (SolidBrush b = new SolidBrush(Ink.Fade(Color.FromArgb(9, 8, 9), r > 124 ? .3 : r > 121 ? .45 : .92))) g.FillPath(b, p); }
        return veil;
    }
    /// <summary>The light around the moon, kept in one strength.</summary>
    static Bitmap Halo(Scene s, Color c)
    {
        return Art.Made("halo" + c.ToArgb(), P(274, s), P(274, s), g => { g.ScaleTransform(s.K, s.K); g.TranslateTransform(-83, -75); for (int n = 0; n < 5; n++) using (Pen p = new Pen(Ink.Fade(c, .5 - .1 * n), 3.4f)) g.DrawEllipse(p, Round(R + 2 + 3.2f * n)); });
    }
    public override void Drop() { base.Drop(); Canvas.Forget(veil); veil = null; veilAt = -1; }

    public override void Move(Canvas c, Scene s)
    {
        if (s.Mode == 3) { double turn = s.Turn; if (BossPace(s) == 0) s.Turn = 4; try { BossMove(c, s); } finally { s.Turn = turn; } return; }
        bool alarm = s.Act == Act.Stop; string sky = Sky(s); if (Veil(s)) c.Put(Cover(s), c.P(97), c.P(89));
        // The light answers to each gain, and beats while something is wrong.
        double glow = Math.Max(s.Flash * .8, alarm ? .25 + .55 * s.Beat(s.Mode == 0 ? 5 : 1.6) : 0); if (glow > 0) c.Put(Halo(s, s.Mode == 1 && s.Graded ? s.Mood : alarm ? Ink.Bad : Ink.Mix(s.Mode == 0 ? Ink.Cult : s.Mood, Color.White, .25)), c.P(83), c.P(75), glow);
        Graphics g = c.G; if (s.Act == Act.Seek) Seek(g, s, s.Mode == 0 ? Ink.Mix(Ink.Cult, Color.White, .4) : Color.White);
        if (s.Act == Act.Ring) Land(c, s); else if (s.Act == Act.Fire) Fire(g, s);
        if (s.Act == Act.Play || s.Act == Act.Tape)
        {
            float sweep = (float)(360 * (s.Act == Act.Tape ? s.Ms % 60000 / 60000.0 : s.Swept)); if (s.Act == Act.Tape && s.Ms >= 60000) using (Pen p = new Pen(Ink.Fade(Color.White, .3), 3)) g.DrawEllipse(p, Round(R));
            if (sweep > 1) { using (Pen p = new Pen(Ink.Fade(Color.White, .2), 9)) g.DrawArc(p, Round(R), -90, sweep); using (Pen p = new Pen(Color.FromArgb(246, 244, 238), 3.4f)) g.DrawArc(p, Round(R), -90, sweep); }
        }
        else if (s.Mode == 2) using (Pen p = new Pen(Ink.Fade(s.Act == Act.Done ? Color.White : Ink.Violet, s.Act == Act.Done ? .9 : .35), s.Act == Act.Done ? 3 : 1.2f)) g.DrawEllipse(p, Round(R));
        Clouds(c, s, sky); c.Put(Front(s), 0, c.P(FrontAt)); if (s.Mode == 1 && s.Act != Act.Off && s.Act != Act.Stop) Smoke(g, s);
    }
    /// <summary>On a pale moon the words are dark, and in its shadow they are bright.</summary>
    public override void Say(Canvas c, Scene s)
    {
        if (s.Mode == 3) { BossSay(c, s); return; }
        string sky = Sky(s); bool pale = s.Mode == 1 ? sky == "gold" && s.Act != Act.Ring : sky == "silver", red = sky == "red", veil = Veil(s); Color night = s.Mode == 1 ? Color.FromArgb(28, 19, 6) : Color.FromArgb(13, 20, 23), day = Color.FromArgb(255, 244, 230);
        Color big = s.Color == Ink.Text ? red || pale ? day : Ink.Mix(Ink.Text, Color.White, .4) : s.Color == Ink.Dim ? Ink.Mix(Ink.Dim, Ink.Text, .8) : s.Color, small = s.Alarm ? Ink.Bad : red ? Color.FromArgb(250, 220, 202) : Ink.Mix(Ink.Text, Ink.Dim, .35); float room = s.Act == Act.Ring ? 104 : 200;
        if (!pale) { Say(c, s, "", big, small, room); if (s.Act == Act.Tape) Dot(c.G, Ink.Fade(Ink.Bad, .45 + .55 * s.Beat(2)), Core.X, Core.Y - 42, 5); return; }
        Color deep = s.Mode == 1 && s.Graded && s.Grade == 'M' ? Color.FromArgb(122, 20, 8) : night, soft = Ink.Mix(night, s.Mode == 1 ? Color.FromArgb(180, 130, 60) : Color.FromArgb(130, 150, 156), .12);
        if (!veil) { Say(c, s, "", deep, soft, room); return; }
        // Twice, each only on its own side of the shadow.
        using (GraphicsPath p = Shade(Core, R + 1, Shadow(s.Level), 120)) { c.Put(Said(s, "", deep, soft, room), c.P(Words.X), c.P(Words.Y), p, true); c.Put(Said(s, "2", day, small, room), c.P(Words.X), c.P(Words.Y), p, false); }
    }
    static void Dot(Graphics g, Color c, float x, float y, float r) { using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r); }
    /// <summary>They drift by, very slowly, and begin again where they end.</summary>
    static void Clouds(Canvas c, Scene s, string sky)
    {
        Bitmap b = Art.Clouds(c.P(880), c.P(190), Ink.Back); int all = b.Width, wide = c.P(440), y = c.P(138), from = (int)((s.Turn * 4.5 * s.K + c.P(300)) % all); double strong = sky.EndsWith("pause") ? 1 : sky == "dark" ? .5 : .92;
        int first = Math.Min(wide, all - from); c.Put(b, new Rectangle(0, y, first, b.Height), new Rectangle(from, 0, first, b.Height), strong); if (first < wide) c.Put(b, new Rectangle(first, y, wide - first, b.Height), new Rectangle(0, 0, wide - first, b.Height), strong);
    }
    static void Smoke(Graphics g, Scene s)
    {
        for (int n = 0; n < 2; n++)
        {
            float x = 262 + 14 * n, a = (float)(5 * Math.Sin(s.Turn * 1.1 + n * 1.7)), b = (float)(5 * Math.Sin(s.Turn * 1.1 + n * 1.7 + 1.6));
            foreach (float wide in new[] { 6, 3f }) using (Pen p = new Pen(Ink.Fade(Ink.Mix(Ink.Gold, Color.White, .3), wide > 5 ? .1 : .16), wide) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawBezier(p, x, 285, x - 11 + a, 270, x + 13 + b, 259, x + a, 243);
        }
    }
    /// <summary>A light that goes around the moon while it looks for something to do.</summary>
    static void Seek(Graphics g, Scene s, Color c) { for (int n = 0; n < 7; n++) using (Pen p = new Pen(Ink.Fade(c, .05 + .1 * n), 2.6f)) g.DrawArc(p, Round(R + 1.5f), (float)(s.Turn * 60 + n * 11), 11.4f); }
    /// <summary>The dark circle in the middle is where the ring has to land.</summary>
    static void Land(Canvas c, Scene s)
    {
        c.Put(Art.Made("land", P(140, s), P(140, s), to => { to.ScaleTransform(s.K, s.K); to.TranslateTransform(-150, -142); using (SolidBrush b = new SolidBrush(Ink.Back)) to.FillEllipse(b, Round(67)); using (Pen p = new Pen(Color.FromArgb(225, 255, 246, 222), 1.6f)) to.DrawEllipse(p, Round(66)); }), c.P(150), c.P(142));
        if (s.Closing < 0) return; float r = (float)(66 + 49 * Math.Min(1, s.Closing));
        using (Pen p = new Pen(Ink.Fade(Color.White, .25), 7)) c.G.DrawEllipse(p, Round(r)); using (Pen p = new Pen(Color.FromArgb(255, 250, 240), 3.4f)) c.G.DrawEllipse(p, Round(r));
    }
    static float Level(double at) { return (float)(-100 + 200 * Math.Max(0, Math.Min(1, at))); }
    /// <summary>The bar of the game, laid over the moon: the same height means the same place.</summary>
    static void Fire(Graphics g, Scene s)
    {
        Color jade = Color.FromArgb(111, 159, 106);
        if (s.Zone)
        {
            float top = Level(s.Top), bottom = Level(s.Bottom);
            using (GraphicsPath p = new GraphicsPath())
            {
                double a = Math.Asin(Math.Max(-1, Math.Min(1, top / R))) * 180 / Math.PI, b = Math.Asin(Math.Max(-1, Math.Min(1, bottom / R))) * 180 / Math.PI; p.AddArc(Round(R), (float)a, (float)(b - a)); p.AddArc(Round(R), (float)(180 - b), (float)(b - a)); p.CloseFigure();
                using (SolidBrush f = new SolidBrush(Ink.Fade(jade, s.Inside ? .42 + .08 * s.Beat(1.6) : .26))) g.FillPath(f, p);
            }
            foreach (float y in new[] { top, bottom }) { float x = (float)Math.Sqrt(Math.Max(0, R * R - y * y)); using (Pen p = new Pen(Color.FromArgb(185, 219, 164), 1.4f)) g.DrawLine(p, Core.X - x, Core.Y + y, Core.X + x, Core.Y + y); }
        }
        if (s.Ball < 0) return;
        float at = Level(s.Ball), far = (float)Math.Sqrt(Math.Max(0, R * R - at * at)); Color c = s.Inside ? Color.FromArgb(240, 166, 60) : Ink.Bad;
        foreach (int side in new[] { -1, 1 }) { Dot(g, Ink.Fade(c, .3), Core.X + side * far, Core.Y + at, 13); Dot(g, s.Inside ? Color.FromArgb(255, 226, 160) : c, Core.X + side * far, Core.Y + at, 7.5f); }
    }

    // ---- The small window and the parts

    public override void Bar(Graphics g, Scene s)
    {
        using (GraphicsPath p = new GraphicsPath()) { p.AddEllipse(-92, -72, 240, 200); using (PathGradientBrush light = new PathGradientBrush(p) { CenterColor = Ink.Mix(Ink.Back, Sky(s).StartsWith("dark") ? Ink.Dim : Ink.Own(s.Mode), .3), SurroundColors = new[] { Ink.Back } }) g.FillPath(light, p); }
    }
    public override void Tiny(Canvas c, Scene s)
    {
        if (s.Mode == 3) { BossTiny(c, s); return; }
        const float C = 24, R0 = 19; RectangleF ring = new RectangleF(C - R0, C - R0, 2 * R0, 2 * R0); string sky = Sky(s).Split(' ')[0]; int side = c.P(2 * R0); Graphics g = c.G;
        c.Put(Art.Made("small " + sky, side, side, to => { using (TextureBrush sun = new TextureBrush(Art.Sky(sky, side * 440 / 236, side * 400 / 236))) { sun.TranslateTransform(-side * 102f / 236, -side * 94f / 236); to.FillEllipse(sun, .5f, .5f, side - 1, side - 1); } }), c.P(C - R0), c.P(C - R0));
        if (Veil(s)) using (GraphicsPath p = Shade(new PointF(C, C), R0, new PointF(C + (float)(3 + 36 * s.Level / Whole) * .87f, C - (float)(3 + 36 * s.Level / Whole) * .49f), R0 + .4f)) using (SolidBrush b = new SolidBrush(Color.FromArgb(235, 9, 8, 9))) g.FillPath(b, p);
        if (s.Act == Act.Ring) { Dot(g, Ink.Back, C, C, 10.5f); if (s.Closing >= 0) using (Pen p = new Pen(Color.White, 1.6f)) { float r = (float)(10.5 + 8 * Math.Min(1, s.Closing)); g.DrawEllipse(p, C - r, C - r, 2 * r, 2 * r); } }
        if (s.Act == Act.Fire && s.Zone) { using (SolidBrush b = new SolidBrush(Color.FromArgb(150, 111, 159, 106))) using (GraphicsPath p = new GraphicsPath()) { p.AddEllipse(ring); g.SetClip(p); g.FillRectangle(b, 0, (float)(C + (s.Top - .5) * 32), 48, (float)((s.Bottom - s.Top) * 32)); g.ResetClip(); } if (s.Ball >= 0) Dot(g, s.Inside ? Color.FromArgb(255, 226, 160) : Ink.Bad, C, (float)(C + (s.Ball - .5) * 32), 3.6f); }
        Color rim = s.Act == Act.Stop ? Ink.Bad : s.Mode == 0 ? Ink.Cult : s.Mood; double whole = s.Act == Act.Stop ? .4 + .6 * s.Beat(5) : s.Graded || s.Act == Act.Pill || s.Act == Act.Done ? 1 : s.Act == Act.Fire ? .7 : 0;
        if (whole > 0) using (Pen p = new Pen(Ink.Fade(rim, whole), 1.8f)) g.DrawEllipse(p, ring);
        if (s.Act == Act.Play || s.Act == Act.Tape) { float sweep = (float)(360 * (s.Act == Act.Tape ? s.Ms % 60000 / 60000.0 : s.Swept)); if (sweep > 1) using (Pen p = new Pen(Color.White, 2.2f)) g.DrawArc(p, ring, -90, sweep); }
        else if (s.Mode == 2 && whole == 0) using (Pen p = new Pen(Ink.Fade(Ink.Violet, .4), 1)) g.DrawEllipse(p, ring);
        if (s.Act == Act.Seek) for (int n = 0; n < 5; n++) using (Pen p = new Pen(Ink.Fade(Color.White, .1 + .18 * n), 2)) g.DrawArc(p, ring, (float)(s.Turn * 70 - 90 + n * 18), 19);
    }
    /// <summary>Half of each moon.</summary>
    public override void Sample(Graphics g, float x, float y, float r)
    {
        RectangleF disc = new RectangleF(x - r, y - r, 2 * r, 2 * r), large = disc; large.Inflate(1, 1);
        using (LinearGradientBrush b = new LinearGradientBrush(large, Color.FromArgb(226, 105, 74), Color.FromArgb(110, 28, 22), 60f)) g.FillPie(b, disc.X, disc.Y, disc.Width, disc.Height, 105, 180); using (LinearGradientBrush b = new LinearGradientBrush(large, Color.FromArgb(233, 240, 236), Color.FromArgb(94, 120, 130), 60f)) g.FillPie(b, disc.X, disc.Y, disc.Width, disc.Height, 285, 180);
    }
    /// <summary>A full moon and a thin crescent.</summary>
    public override void Mark(Graphics g, float x, float y, float r, double on, Color c, Color off, double seen)
    {
        c = Ink.Text; if (on >= 1) { Dot(g, Ink.Fade(c, seen), x, y, r); return; }
        // What the shadow leaves of it.
        using (GraphicsPath p = new GraphicsPath()) using (SolidBrush b = new SolidBrush(Ink.Fade(Ink.Mix(off, c, on), seen)))
        {
            double d = r * (.62 + 1.38 * on), a = Math.Acos(d / 2 / r) * 180 / Math.PI, turn = -27; float sx = x + (float)(d * Math.Cos(turn * Math.PI / 180)), sy = y + (float)(d * Math.Sin(turn * Math.PI / 180));
            p.AddArc(x - r, y - r, 2 * r, 2 * r, (float)(turn + a), (float)(360 - 2 * a)); p.AddArc(sx - r, sy - r, 2 * r, 2 * r, (float)(turn + 180 + a), (float)(-2 * a)); p.CloseFigure(); g.FillPath(b, p);
        }
    }
    /// <summary>Two moons, and the light goes from one to the other.</summary>
    public override void Switch(Graphics g, float right, float y, float k, double at, Color c, bool lit, double seen)
    {
        float r = 8.6f * k, x = right - 10 * k - (float)(12 * at) * k; using (Pen p = new Pen(lit ? Ink.Dim : Ink.Mix(Ink.Line, Ink.Dim, .35), 1.1f * k)) foreach (int n in new[] { 0, 1 }) g.DrawEllipse(p, right - (10 + 12 * n) * k - r, y - r, 2 * r, 2 * r);
        if (at > 0) Dot(g, Ink.Fade(c, at * seen), x, y, r);
    }
    public override void Under(Graphics g, float x, float wide, float y, float k, Color c, bool mode) { float more = mode ? 2 * k : 0; Art.Put(g, Art.Of("under", (int)(wide + 2 * more), (int)Math.Round((mode ? 6.5f : 4.6f) * k), c), (int)(x - more), (int)(y - (mode ? 0 : 1) * k)); }
}
