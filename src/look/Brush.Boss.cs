using System;
using System.Drawing;
using System.Drawing.Drawing2D;

/// <summary>The boss in the theme Ink: the ring is its face, with two horns and two eyes, painted in some strokes. The ring is its life and gets shorter.</summary>
partial class BrushLook
{
    // ---- The strokes

    static Color Faint(Color c, double way) { return Ink.Mix(Ink.Back, c, way); }
    /// <summary>`dx`, `dy`: how far it is shaken.</summary>
    static void Horns(Canvas c, Color color, float dx = 0, float dy = 0) { c.Put(Art.Tinted("boss-horns.png", c.P(292), c.P(100), color), c.P(Core.X - 146 + dx), c.P(Core.Y - 146 + dy)); }
    static void Eyes(Canvas c, bool open, Color color, double strong = 1, float dx = 0, float dy = 0) { c.Put(Art.Tinted(open ? "boss-eyes.png" : "boss-asleep.png", c.P(140), c.P(49), color), c.P(Core.X - 70 + dx), c.P(Core.Y - 86 + dy), strong); }
    /// <summary>The boss is held: four short strokes around it.</summary>
    static void Held(Canvas c, Color color)
    {
        Bitmap high = Art.Of("bar", c.P(10), c.P(17), color), wide = Art.Of("under", c.P(17), c.P(7), color); int x = c.P(Core.X), y = c.P(Core.Y), far = c.P(131);
        foreach (int side in new[] { -1, 1 }) { c.Put(high, x - high.Width / 2, y + side * far - high.Height / 2); c.Put(wide, x + side * far - wide.Width / 2, y - wide.Height / 2); }
    }

    // ---- What moves

    int BossPace(Scene s) { return s.Act == Act.Off || s.Act == Act.Stop || s.Act == Act.Done && s.Flash <= 0 ? 0 : s.Act == Act.Check || s.Flash > 0 ? 33 : s.Act == Act.Fight ? 100 : 60; }

    void BossMove(Canvas c, Scene s)
    {
        bool there = s.Act == Act.Fight || s.Act == Act.Check || s.Act == Act.Seek && s.Health >= 0; Color bone = Ink.Text, pale = Faint(bone, .28), foe = Ink.Foe, wrong = Ink.Mix(Ink.Bad, Ink.Back, .35);
        float shake = s.Act == Act.Done ? 0 : (float)(3.2 * s.Flash * s.Flash * Math.Sin(s.Turn * 47));
        if (s.Act == Act.Check) { Meet(c, s); return; }
        if (s.Act == Act.Done)
        {
            Brushed(c, hair, Faint(foe, .5), 1); Horns(c, Faint(foe, .5)); double drawn = Math.Min(1, (1 - s.Flash) * 4); int wide = c.P(292), high = c.P(110), left = (int)(wide * drawn), x = c.P(Core.X - 146), y = c.P(121); if (left <= 0) return;
            // The cut takes away what it goes through.
            Bitmap gap = Art.Tinted("boss-slash.png", wide, high, Ink.Back), cut = Art.Tinted("boss-slash.png", wide, high, Ink.Mix(bone, Color.White, .3 + .7 * s.Flash)); Rectangle part = new Rectangle(0, 0, left, high);
            foreach (int up in new[] { -6, 6 }) c.Put(gap, new Rectangle(x, y + c.P(up), left, high), part); c.Put(cut, new Rectangle(x, y, left, high), part); return;
        }
        if (there)
        {
            double life = s.Health < 0 ? 1 : s.Health; if (life < .985) Brushed(c, hair, Faint(foe, .34), 1, 1, shake); Horns(c, foe, shake); Brushed(c, stroke, foe, life, 1, shake); Eyes(c, true, Ink.Mix(bone, Color.White, .4), .72 + .28 * s.Beat(1.8), shake);
            if (s.Locked) Held(c, bone);
        }
        else
        {
            Color all = s.Act == Act.Stop ? wrong : pale; Brushed(c, hair, all, 1); Horns(c, all); if (s.Act == Act.Summon) { Ticket(c, s); return; }
            Eyes(c, s.Act == Act.Seek, all, s.Act == Act.Seek ? .55 + .45 * s.Beat(1.2) : 1);
        }
        if (s.Act == Act.Seek) Drop(c.G, s);
    }
    /// <summary>A drop of ink that runs around while it looks for something to do.</summary>
    static void Drop(Graphics g, Scene s) { for (int n = 0; n < 9; n++) { double a = (s.Turn * 60 + n * 7) * Math.PI / 180; Dot(g, Ink.Fade(Ink.Text, .1 + .1 * n), Core.X + 116 * (float)Math.Cos(a), Core.Y + 116 * (float)Math.Sin(a), 1.4f + .42f * n); } }
    /// <summary>A skill check: four strokes close in on the circle with the key. When it is pressed many times, the ring is painted instead.</summary>
    void Meet(Canvas c, Scene s)
    {
        Graphics g = c.G; Color own = Ink.Gold; if (!s.Mash) Brushed(c, hair, Faint(Ink.Foe, .3), 1); Horns(c, Ink.Foe);
        if (s.Mash) { Brushed(c, hair, Faint(own, .4), 1); Brushed(c, stroke, own, s.Far); return; }
        using (Pen p = new Pen(Ink.Text, 1.8f)) g.DrawEllipse(p, Round(62)); float r = 62 + 54 * (float)(1 - s.Far); bool met = s.Far > .97; if (met) own = Ink.Mix(own, Color.White, .45);
        double[] far = { -3.2, -1, 1.2, 3.2 }; float[] wide = { 1, 2.6f, 2.4f, .9f };
        for (int n = 0; n < 4; n++) using (Pen p = new Pen(Ink.Fade(own, n % 3 == 0 ? .6 : .95), wide[n])) for (int side = 0; side < 4; side++) g.DrawArc(p, Round((float)(r + far[n])), -82 + 90 * side + 2 * n, 74 - 5 * n);
    }
    /// <summary>The ticket hangs on the ring and burns from below.</summary>
    static void Ticket(Canvas c, Scene s)
    {
        c.Put(Art.Made("paper", c.P(120), c.P(130), g =>
        {
            g.ScaleTransform(s.K, s.K); g.TranslateTransform(60 - Core.X, -88);
            using (GraphicsPath p = new GraphicsPath()) { p.AddEllipse(Core.X - 46, 150, 92, 64); using (PathGradientBrush b = new PathGradientBrush(p) { CenterPoint = new PointF(Core.X, 184), CenterColor = Color.FromArgb(95, 221, 90, 60), SurroundColors = new[] { Color.FromArgb(0, 221, 90, 60) } }) g.FillPath(b, p); }
            using (GraphicsPath p = Art.Shape("M 223 97 C 236 95.500 256 97 268 95 C 269.500 118 268 150 269.500 184 C 266 189 264 181 260 187 C 257 194 254 187 250 192 C 246 197 243 187 239 190 C 235 194 233 185 229 189 L 224 184 C 222 150 224.500 122 223 97 Z"))
            {
                using (Pen dark = new Pen(Ink.Back, 9)) g.DrawPath(dark, p); using (Pen glow = new Pen(Color.FromArgb(240, 150, 80), 2.6f) { LineJoin = LineJoin.Round }) { g.SetClip(new RectangleF(200, 178, 100, 40)); g.DrawPath(glow, p); g.ResetClip(); }
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(200, 92, 92, 106), Color.FromArgb(222, 212, 190), Color.FromArgb(48, 34, 28), 90f) { Blend = new Blend { Positions = new[] { 0, .62f, .84f, 1 }, Factors = new[] { 0, .08f, .8f, 1 } } }) g.FillPath(b, p);
            }
            g.DrawImage(Art.Tinted("boss-call.png", c.P(42), c.P(42), Color.FromArgb(24, 21, 19)), new RectangleF(Core.X - 21, 104, 42, 42)); g.DrawImage(Art.Of("dot", c.P(9), c.P(9), Color.FromArgb(178, 44, 34)), new RectangleF(Core.X + 9, 149, 9, 9));
        }), c.P(Core.X - 60), c.P(88));
        for (int n = 0; n < 8; n++) { double way = (s.Turn * (.3 + .05 * (n % 4)) + n * .37) % 1; float side = n % 2 == 0 ? -1 : 1; Dot(c.G, Ink.Fade(Ink.Mix(Color.FromArgb(250, 190, 110), Ink.Bad, way), .95 * (1 - way)), Core.X + side * (24 + 5 * (n % 3) + 14 * (float)way), 186 - 62 * (float)way, (float)(2.1 - way)); }
    }

    /// <summary>The face as a small sign, and beside it the stroke of its life.</summary>
    void BossTiny(Canvas c, Scene s)
    {
        bool there = s.Act == Act.Fight || s.Act == Act.Check || s.Act == Act.Seek && s.Health >= 0, stop = s.Act == Act.Stop, done = s.Act == Act.Done; int side = c.P(42), high = c.P(44), top = c.P(2);
        double part = s.Act == Act.Check ? s.Far : there ? s.Health < 0 ? 1 : s.Health : done || stop ? 1 : 0; int left = (int)(high * part); Color own = stop ? Ink.Bad : done || s.Act == Act.Check ? Ink.Gold : Ink.Foe, face = stop ? Ink.Bad : there ? Ink.Text : s.Act == Act.Off || done ? Ink.Dim : Ink.Mix(Ink.Dim, Ink.Text, .5);
        c.Put(Art.Made("face" + face.ToArgb() + (there || s.Act == Act.Seek || s.Act == Act.Summon) + done, side, side, g =>
        {
            float a = side / 292f; g.InterpolationMode = InterpolationMode.HighQualityBicubic; Bitmap horns = Art.Tinted("boss-horns.png", 292, 100, face), eyes = Art.Tinted(there || s.Act == Act.Seek || s.Act == Act.Summon ? "boss-eyes.png" : "boss-asleep.png", 160, 56, face);
            g.DrawImage(Art.Tinted("ring.png", 288, 288, face), new RectangleF(12 * a, 22 * a, 268 * a, 268 * a)); g.DrawImage(horns, new RectangleF(0, 0, 292 * a, 116 * a)); if (!done) g.DrawImage(eyes, new RectangleF(34 * a, 82 * a, 224 * a, 96 * a));
            else using (Pen gap = new Pen(Ink.Back, 46 * a)) using (Pen cut = new Pen(Ink.Text, 20 * a) { StartCap = LineCap.Triangle, EndCap = LineCap.Triangle }) { g.DrawLine(gap, 20 * a, 206 * a, 276 * a, 118 * a); g.DrawLine(cut, 14 * a, 208 * a, 278 * a, 117 * a); }
        }), c.P(8), c.P(3));
        c.Put(Art.Of("bar", c.P(6), high, Ink.Mix(Ink.Back, Ink.Text, .2)), c.P(1), top); if (left > 0) { Bitmap b = Art.Of("bar", c.P(6), high, own); c.Put(b, new Rectangle(c.P(1), top + high - left, b.Width, left), new Rectangle(0, high - left, b.Width, left)); }
        if (s.Act == Act.Seek || s.Act == Act.Summon) Dot(c.G, s.Act == Act.Seek ? Ink.Text : Ink.Warn, 4, (float)(24 + 19 * Math.Sin(s.Turn * 2.4)), 2.6f);
    }
}
