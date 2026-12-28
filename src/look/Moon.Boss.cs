using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

/// <summary>The boss in the theme Moon: it rises behind the roof, before a violet moon. The light of the moon is its life, and the night climbs up from below until nothing of it is left.</summary>
partial class MoonLook
{
    static readonly Color Pale = Color.FromArgb(214, 200, 250), Black = Color.FromArgb(6, 5, 8);
    /// <summary>The picture of the boss begins here.</summary>
    const float FoeX = 104, FoeY = 90, FoeWide = 276, FoeHigh = 246;

    // ---- What does not move

    /// <summary>The silver night, but violet. `light`: how much of it. It is only needed while other pictures are made, so nobody keeps it.</summary>
    static Bitmap Violet(Scene s, double light)
    {
        float l = (float)light; Bitmap to = new Bitmap(P(440, s), P(400, s), PixelFormat.Format32bppPArgb); using (Graphics g = Graphics.FromImage(to)) using (ImageAttributes a = new ImageAttributes())
        {
            a.SetColorMatrix(new ColorMatrix(new[] { new[] { .22f * l, .155f * l, .32f * l, 0, 0 }, new[] { .28f * l, .195f * l, .4f * l, 0, 0 }, new[] { .11f * l, .075f * l, .16f * l, 0, 0 }, new[] { 0, 0, 0, 1f, 0 }, new[] { -.012f, -.012f, -.012f, 0, 1 } }));
            Bitmap b = Art.Sky("silver", P(440, s), P(400, s)); g.PixelOffsetMode = PixelOffsetMode.None; g.InterpolationMode = InterpolationMode.NearestNeighbor; g.CompositingMode = CompositingMode.SourceCopy; g.DrawImage(b, new Rectangle(0, 0, b.Width, b.Height), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel, a);
        }
        return to;
    }
    void BossGround(Graphics g, Scene s)
    {
        bool off = s.Act == Act.Off, stop = s.Act == Act.Stop; using (Bitmap sky = Violet(s, off ? .36 : stop ? .42 : s.Act == Act.Done ? 1.12 : 1)) Art.Put(g, sky, 0, 0);
        // The dark lower edge of the sky goes over into the window.
        using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(0, 339, 440, 62), Ink.Fade(Ink.Back, 0), Ink.Back, 90f)) g.FillRectangle(b, 0, 340, 440, 60);
        Art.Put(g, BossFront(s), 0, P(FrontAt, s)); using (Pen line = new Pen(Ink.Mix(Ink.Back, Ink.Line, .75), 1)) g.DrawLine(line, 22, 473.5f, 418, 473.5f);
    }
    /// <summary>The roof with the small swordsman at its left end. While nothing is fought, only his sword is there.</summary>
    static Bitmap BossFront(Scene s)
    {
        bool gone = s.Act == Act.Off || s.Act == Act.Stop; Color rim = Ink.Fade(Ink.Mix(gone ? Ink.Dim : Ink.Foe, Color.White, .2), gone ? .4 : .7);
        return Art.Made("boss front" + gone, P(440, s), P(170, s), g =>
        {
            g.ScaleTransform(s.K, s.K); g.TranslateTransform(0, -FrontAt); Color black = Color.FromArgb(6, 5, 6);
            using (GraphicsPath roof = Art.Shape(Art.Roof)) using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(0, 280, 440, 112), black, Ink.Back, 90f) { Blend = new Blend { Positions = new[] { 0, .5f, 1 }, Factors = new[] { 0, .15f, 1 } } }) { g.SetClip(new RectangleF(0, 281, 440, 110)); g.FillPath(b, roof); g.ResetClip(); }
            using (GraphicsPath edge = Art.Shape(Art.Rim)) using (Pen p = new Pen(rim, .9f)) g.DrawPath(p, edge);
            if (gone) { g.TranslateTransform(286, 333); g.RotateTransform(16); }
            using (GraphicsPath man = Art.Shape(gone ? Planted : Swordsman, gone ? 0 : 124, gone ? 0 : 330, gone ? 1 : .92f)) using (SolidBrush b = new SolidBrush(black)) using (Pen p = new Pen(Ink.Fade(rim, .55), 1.6f) { LineJoin = LineJoin.Round }) { man.FillMode = FillMode.Winding; if (gone) g.SetClip(new RectangleF(-60, -90, 120, 88)); g.DrawPath(p, man); g.FillPath(b, man); if (gone) using (Pen cord = new Pen(rim, 1)) { g.ResetClip(); g.DrawBezier(cord, 0, -67, 10, -66, 6, -54, 13, -47); g.DrawBezier(cord, 0, -67, 13, -68, 12, -56, 18, -51); } }
        });
    }
    /// <summary>He stands on 0, 0, looks to the right and holds his sword low behind him. And a sword that stands in the roof.</summary>
    const string Swordsman = "M -13 -50 C -7 -54 -2 -58 1 -63 C 4 -58 9 -54 16 -51 C 8 -48.5 -6 -48 -13 -50 Z M -3 -50 L 5 -50 L 5 -43 L -4 -43 Z M -5 -44 C -10 -36 -11 -24 -14 -10 C -17 -5 -22 -2 -27 1 L -15 0 L -13 4 L -5 0 L 1 3 L 7 0 L 11 3 L 13 0 C 11 -12 9 -22 9 -31 C 9 -37 8 -41 5 -44 Z M -7 -40 C -12 -35 -15 -29 -16 -23 L -12 -21 C -9 -26 -5 -30 -2 -33 Z M -12 -27 L -47 -9 L -13 -23 Z M -17 -28 L -13 -18 L -11.5 -18.6 L -15.500 -28.600 Z",
        Planted = "M -2 2 L -2 -44 L 2 -44 L 2 2 Z M -7 -40 C -5 -43 -3 -46 0 -46 C 3 -46 5 -43 7 -40 C 4 -41.500 2 -42 0 -42 C -2 -42 -4 -41.500 -7 -40 Z M -1.500 -45 L -1.800 -62 L 1.800 -62 L 1.500 -45 Z M -2.800 -62 L 0 -68 L 2.800 -62 Z";

    // ---- The boss

    /// <summary>A lock of hair or the end of a ribbon: a curve that is `wide` at its begin and ends in a point.</summary>
    static void Lock(GraphicsPath p, float wide, params float[] v)
    {
        const int Steps = 14; PointF[] all = new PointF[2 * Steps + 1];
        for (int n = 0; n <= Steps; n++)
        {
            double t = n / (double)Steps, u = 1 - t, x = u * u * u * v[0] + 3 * u * u * t * v[2] + 3 * u * t * t * v[4] + t * t * t * v[6], y = u * u * u * v[1] + 3 * u * u * t * v[3] + 3 * u * t * t * v[5] + t * t * t * v[7];
            double dx = u * u * (v[2] - v[0]) + 2 * u * t * (v[4] - v[2]) + t * t * (v[6] - v[4]), dy = u * u * (v[3] - v[1]) + 2 * u * t * (v[5] - v[3]) + t * t * (v[7] - v[5]), far = Math.Sqrt(dx * dx + dy * dy) + .001, w = wide / 2 * Math.Pow(1 - t, .75);
            all[n] = new PointF((float)(x - dy / far * w), (float)(y + dx / far * w)); if (n < Steps) all[2 * Steps - n] = new PointF((float)(x + dy / far * w), (float)(y - dx / far * w));
        }
        p.StartFigure(); p.AddPolygon(all);
    }
    /// <summary>A long robe with shoulders like blades, a crown, hair in the wind, and a long sword. Each part is a shape of its own.</summary>
    static GraphicsPath[] Body()
    {
        GraphicsPath hair = new GraphicsPath(FillMode.Winding);
        Lock(hair, 24, 211, 118, 190, 128, 198, 160, 172, 206); Lock(hair, 22, 230, 118, 250, 130, 246, 160, 264, 208); Lock(hair, 13, 210, 120, 194, 134, 192, 152, 164, 164); Lock(hair, 9, 212, 116, 196, 124, 186, 140, 170, 141);
        Lock(hair, 16, 230, 118, 252, 116, 268, 142, 304, 130); Lock(hair, 13, 231, 124, 252, 132, 274, 160, 316, 149); Lock(hair, 10, 229, 116, 250, 102, 268, 127, 296, 113); Lock(hair, 5, 226, 109, 246, 99, 262, 116, 284, 102); Lock(hair, 8, 234, 134, 250, 146, 268, 168, 292, 168);
        return new[]
        {
            // The blade with its guard and the grip, and then the sleeve that holds it.
            Art.Shape("M 324.400 262 L 354.500 124 C 356.500 115 359 109 363 102 C 362 110 361 118 359 126 L 328.600 263 Z"), Art.Shape("M 312.500 265 C 319 263 329 259 335.500 253.500 L 337 256 C 331 262 321 266.500 314 268.500 Z"), Art.Shape("M 323 264 L 317 291 L 320.500 292 L 326.500 265 Z"),
            Art.Shape("M 288 180 C 304 200 316 226 326 258 L 329 270 C 326 277 319 279 314 274 C 317 288 316 302 311 318 C 304 300 290 280 280 262 Z"),
            // The robe.
            Art.Shape("M 209 150 C 204 160 192 166 178 169 C 164 171 148 166 130 151 C 136 168 142 178 148 188 C 146 208 142 230 136 254 C 132 284 128 312 119 336 L 322 336 C 314 312 309 292 306 272 C 306 244 302 214 294 188 C 300 178 306 167 312 150 C 294 166 278 171 264 169 C 250 166 237 160 232 150 Z"), Art.Shape("M 144 168 C 134 172 126 172 116 169 C 124 180 134 186 148 190 Z"), Art.Shape("M 298 168 C 308 172 316 172 326 168 C 318 180 308 187 294 191 Z"),
            hair, Art.Shape("M 209 138 L 232 138 L 240 168 L 201 168 Z"), Art.Shape("M 220.500 110 C 210 110 206 120 206.500 131 C 207 142 213 151 220.500 158 C 228 151 234 142 234.500 131 C 235 120 231 110 220.500 110 Z"),
            // The crown and its pin.
            Art.Shape("M 212.500 115 L 209.500 104 L 216 108.500 L 220.500 97 L 225 108.500 L 231.500 104 L 228.500 115 Z"), Art.Shape("M 201 110 L 240 105.500 L 240.500 107.500 L 201 111.600 Z")
        };
    }
    /// <summary>Where the last cut goes through: a line from the left to the right, above the words.</summary>
    static float Cut(float x) { return 162 - .3f * (x - Core.X); }
    /// <summary>`part`: 0 all of it, 1 what is above the cut, 2 what is below, 3 only a shape in the mist, without its edge of light.</summary>
    static Bitmap Boss(Scene s, int part)
    {
        return Art.Made("boss" + part, P(FoeWide, s), P(FoeHigh, s), g =>
        {
            g.ScaleTransform(s.K, s.K); g.TranslateTransform(-FoeX, -FoeY);
            if (part == 1 || part == 2) using (GraphicsPath side = new GraphicsPath()) { float edge = part == 1 ? 0 : 600; side.AddPolygon(new[] { new PointF(0, edge), new PointF(0, Cut(0)), new PointF(440, Cut(440)), new PointF(440, edge) }); g.SetClip(side); }
            GraphicsPath[] all = Body(); using (Pen rim = new Pen(Ink.Fade(Pale, .46), 1.7f) { LineJoin = LineJoin.Round }) if (part < 3) foreach (GraphicsPath p in all) g.DrawPath(rim, p); using (SolidBrush b = new SolidBrush(Black)) foreach (GraphicsPath p in all) { g.FillPath(b, p); p.Dispose(); }
            // The folds of the robe, hardly to be seen.
            if (part < 3) using (Pen p = new Pen(Ink.Fade(Ink.Foe, .13), 1.1f)) { g.DrawBezier(p, 207, 162, 214, 180, 222, 192, 246, 336); g.DrawBezier(p, 234, 162, 226, 180, 210, 210, 190, 336); g.DrawBezier(p, 158, 180, 162, 220, 158, 280, 150, 336); g.DrawBezier(p, 284, 180, 280, 220, 286, 280, 296, 336); }
        });
    }
    /// <summary>Two narrow eyes.</summary>
    static Bitmap Eyes(Scene s)
    {
        return Art.Made("eyes", P(40, s), P(20, s), g =>
        {
            g.ScaleTransform(s.K, s.K); g.TranslateTransform(-200.5f, -122); foreach (int side in new[] { -1, 1 })
            {
                PointF[] slit = { new PointF(220.5f + side * 3.2f, 134.2f), new PointF(220.5f + side * 10.2f, 129.6f), new PointF(220.5f + side * 8.6f, 133.6f), new PointF(220.5f + side * 5, 135.4f) };
                foreach (float w in new[] { 6, 3.4f }) using (Pen p = new Pen(Ink.Fade(Ink.Foe, .22), w) { LineJoin = LineJoin.Round }) g.DrawPolygon(p, slit); using (SolidBrush b = new SolidBrush(Color.FromArgb(246, 238, 255))) g.FillPolygon(b, slit);
            }
        });
    }
    /// <summary>The boss is held: a thin ring around its head, with four ticks.</summary>
    static Bitmap Held(Scene s)
    {
        return Art.Made("held", P(84, s), P(84, s), g =>
        {
            g.ScaleTransform(s.K, s.K); g.TranslateTransform(42, 42); using (Pen p = new Pen(Ink.Fade(Pale, .8), 1)) g.DrawEllipse(p, -31, -31, 62, 62);
            using (Pen p = new Pen(Color.FromArgb(246, 240, 255), 1.8f)) for (int n = 0; n < 4; n++) { g.DrawLine(p, 0, -39, 0, -27); g.RotateTransform(90); }
        });
    }

    /// <summary>The rim of the moon flares up. It stays inside of the stage.</summary>
    static Bitmap Flare(Scene s, Color c)
    {
        return Art.Made("flare" + c.ToArgb(), P(250, s), P(250, s), g => { g.ScaleTransform(s.K, s.K); g.TranslateTransform(-95, -87); foreach (float w in new[] { 11, 8, 5.4f, 3 }) using (Pen p = new Pen(Ink.Fade(c, w > 10 ? .1 : w > 7 ? .16 : w > 4 ? .24 : .4), w)) g.DrawEllipse(p, Round(R - .6f)); });
    }

    // ---- What moves

    int BossPace(Scene s) { return s.Act == Act.Off || s.Act == Act.Stop ? 0 : s.Act == Act.Check ? 33 : s.Flash > 0 ? 40 : s.Act == Act.Done ? 0 : s.Act == Act.Seek ? 50 : 90; }

    /// <summary>The moon without its light, up to `life` from the top. `rest`: how much light it keeps. The border is soft like mist.</summary>
    static void Drain(Canvas c, Scene s, double life, double rest)
    {
        Bitmap b = Art.Made("spent" + rest, P(246, s), P(246, s), g =>
        {
            g.ScaleTransform(s.K, s.K); g.TranslateTransform(-97, -89); using (Bitmap sky = Violet(s, rest))
            using (TextureBrush t = new TextureBrush(sky)) { t.ScaleTransform(1 / s.K, 1 / s.K); g.FillEllipse(t, Round(R + .8f)); }
            using (Pen p = new Pen(Ink.Fade(Ink.Foe, .55), 1.1f)) g.DrawEllipse(p, Round(R + .4f));
        });
        if (life >= 1) return; int x = c.P(97), y = c.P(89), top = life <= 0 ? 0 : c.P((float)(Core.Y - R + 2 * R * life)) - y, soft = life <= 0 ? 0 : c.P(18), all = b.Width, low = Math.Max(0, top + soft / 2);
        const int Steps = 12; if (soft > 0) for (int n = 0; n < Steps; n++) { int a = top - soft / 2 + soft * n / Steps, e = top - soft / 2 + soft * (n + 1) / Steps; if (e > a && a >= 0) c.Put(b, new Rectangle(x, y + a, all, e - a), new Rectangle(0, a, all, e - a), (n + .5) / Steps); }
        if (low < b.Height) c.Put(b, new Rectangle(x, y + low, all, b.Height - low), new Rectangle(0, low, all, b.Height - low));
    }
    /// <summary>Petals in the wind, from the right to the left, always the same few.</summary>
    static void Petals(Canvas c, Scene s, int many, Color color)
    {
        for (int n = 0; n < many; n++)
        {
            double way = (s.Turn * (.055 + .012 * (n % 3)) + n * .381) % 1, x = 430 - 440 * way, y = 112 + n * 53 % 150 + 60 * way + 9 * Math.Sin(s.Turn * 1.3 + n * 2); int turn = (int)(s.Turn * 2.2 + n) % 4;
            Bitmap b = Art.Made("petal" + turn + color.ToArgb(), P(10, s), P(10, s), g => { g.ScaleTransform(s.K, s.K); g.TranslateTransform(5, 5); g.RotateTransform(28 + 47 * turn); using (SolidBrush f = new SolidBrush(color)) using (GraphicsPath p = new GraphicsPath()) { p.AddBezier(-4, 0, -1, -3.4f, 3, -2, 4, .4f); p.AddBezier(4, .4f, 1, 1.4f, -2, 1.8f, -4, 0); g.FillPath(f, p); } });
            // Not on the words.
            double words = Math.Max(Math.Abs(x - Core.X) / 70, Math.Abs(y - 214) / 42);
            c.Put(b, c.P((float)x) - b.Width / 2, c.P((float)y) - b.Height / 2, .75 * Math.Min(1, Math.Min(way, 1 - way) * 7) * Math.Max(0, Math.Min(1, 4 * (words - 1))));
        }
    }

    void BossMove(Canvas c, Scene s)
    {
        bool known = s.Health >= 0, there = s.Act == Act.Fight || s.Act == Act.Check || s.Act == Act.Seek && known; Graphics g = c.G;
        if (s.Act == Act.Done) { Won(c, s); return; }
        if (s.Act != Act.Off && s.Act != Act.Stop) Drain(c, s, there ? known ? s.Health : 1 : 0, s.Act == Act.Seek && !there ? .42 : .2);
        double hit = Math.Max(s.Flash * .85, s.Act == Act.Stop ? .8 : 0); if (hit > 0) c.Put(Flare(s, s.Act == Act.Stop ? Ink.Bad : Pale), c.P(95), c.P(87), hit);
        if (s.Act == Act.Seek) Seek(g, s, Pale);
        if (s.Act == Act.Summon) Ticket(c, s);
        else if (s.Act != Act.Off)
        {
            // Not there yet, or left behind: only a shape in the mist.
            c.Put(Boss(s, there ? 0 : 3), c.P(FoeX), c.P(FoeY), there ? 1 : .7); if (there) c.Put(Eyes(s), c.P(200.5f), c.P(122), .6 + .4 * s.Beat(1.6));
        }
        Clouds(c, s, "boss"); if (there && s.Act != Act.Check) Petals(c, s, 6, Pale); if (there && s.Locked && s.Act != Act.Check) c.Put(Held(s), c.P(220.5f - 42), c.P(133 - 42));
        if (s.Act == Act.Check) Meet(c, s);
        c.Put(BossFront(s), 0, c.P(FrontAt));
    }
    /// <summary>A skill check: a dark circle with the key, and a ring of light that closes on it. When the key is pressed many times, the ring fills instead.</summary>
    static void Meet(Canvas c, Scene s)
    {
        const float In = 60; c.Put(Art.Made("meet", P(140, s), P(140, s), to => { to.ScaleTransform(s.K, s.K); to.TranslateTransform(-150, -142); using (SolidBrush b = new SolidBrush(Color.FromArgb(238, 9, 7, 13))) to.FillEllipse(b, Round(In + 1)); using (Pen p = new Pen(Ink.Fade(Pale, .85), 1.4f)) { to.DrawEllipse(p, Round(In)); } }), c.P(150), c.P(142));
        Graphics g = c.G; if (s.Mash)
        {
            using (Pen p = new Pen(Ink.Fade(Ink.Gold, .22), 6)) g.DrawEllipse(p, Round(In + 8)); float sweep = (float)(360 * s.Far); if (sweep > 1) using (Pen p = new Pen(Ink.Mix(Ink.Gold, Color.White, .25), 6)) g.DrawArc(p, Round(In + 8), -90, sweep); return;
        }
        float r = In + 50 * (float)(1 - s.Far); bool met = s.Far > .97; Color light = met ? Ink.Mix(Ink.Gold, Color.White, .3) : Color.White;
        using (Pen p = new Pen(Ink.Fade(Ink.Gold, .3), 7)) g.DrawEllipse(p, Round(r)); using (Pen p = new Pen(light, met ? 3.6f : 2.4f)) g.DrawEllipse(p, Round(r));
        using (Pen p = new Pen(light, 2.6f)) for (int n = 0; n < 4; n++) { int x = n == 1 ? 1 : n == 3 ? -1 : 0, y = n == 0 ? -1 : n == 2 ? 1 : 0; g.DrawLine(p, Core.X + x * (r + 1), Core.Y + y * (r + 1), Core.X + x * (r + 9), Core.Y + y * (r + 9)); }
    }
    /// <summary>The ticket: a slip of paper before the dark moon that burns from below.</summary>
    static void Ticket(Canvas c, Scene s)
    {
        c.Put(Art.Made("ticket", P(120, s), P(110, s), g =>
        {
            g.ScaleTransform(s.K, s.K); g.TranslateTransform(-160, -86); using (GraphicsPath p = new GraphicsPath()) { p.AddEllipse(168, 118, 104, 76); using (PathGradientBrush b = new PathGradientBrush(p) { CenterPoint = new PointF(220, 160), CenterColor = Color.FromArgb(120, 226, 130, 60), SurroundColors = new[] { Color.FromArgb(0, 226, 130, 60) } }) g.FillPath(b, p); }
            using (GraphicsPath p = Art.Shape("M 201 98 L 240 95 L 241 154 C 238 158 236 152 233 157 C 230 163 228 158 225 162 C 221 167 219 158 215 161 C 211 165 209 157 206 160 L 203 156 Z")) using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(200, 92, 42, 76), Color.FromArgb(232, 222, 200), Color.FromArgb(70, 40, 30), 90f) { Blend = new Blend { Positions = new[] { 0, .55f, .82f, 1 }, Factors = new[] { 0, .12f, .75f, 1 } } })
            { using (Pen e = new Pen(Color.FromArgb(255, 170, 80), 2.4f) { LineJoin = LineJoin.Round }) { g.SetClip(new RectangleF(190, 150, 60, 40)); g.DrawPath(e, p); g.ResetClip(); } g.FillPath(b, p); }
            // A frame, and the sign that calls.
            using (Pen p = new Pen(Color.FromArgb(150, 91, 63, 145), 1)) g.DrawPolygon(p, new[] { new PointF(205, 101.500f), new PointF(236.500f, 99), new PointF(237.200f, 144), new PointF(206.500f, 146) });
            Bitmap sign = Art.Tinted("boss-call.png", P(36, s), P(36, s), Color.FromArgb(66, 34, 116)); g.DrawImage(sign, new RectangleF(203, 104, 36, 36));
        }), c.P(160), c.P(86));
        // Sparks go up from the burning edge.
        for (int n = 0; n < 9; n++)
        {
            double way = (s.Turn * (.3 + .05 * (n % 4)) + n * .37) % 1; float x = 204 + n * 13 % 34 + (float)(7 * Math.Sin(s.Turn * 2 + n) * way) + (n % 2 == 0 ? -10 : 10) * (float)way, y = 158 - 58 * (float)way; Dot(c.G, Ink.Fade(Ink.Mix(Color.FromArgb(255, 214, 140), Color.FromArgb(200, 70, 40), way), .95 * (1 - way)), x, y, (float)(1.9 - way));
        }
    }
    /// <summary>One cut, and the boss falls apart. The moon has its light again.</summary>
    static void Won(Canvas c, Scene s)
    {
        double gone = 1 - s.Flash, far = 1 - (1 - gone) * (1 - gone); if (s.Flash > 0) c.Put(Flare(s, Color.White), c.P(95), c.P(87), s.Flash); Clouds(c, s, "boss"); c.Put(Boss(s, 2), c.P(FoeX), c.P(FoeY)); c.Put(Boss(s, 1), c.P(FoeX - (float)(15 * far)), c.P(FoeY + (float)(1.500 * far)));
        c.Put(Art.Made("cut", P(440, s), P(180, s), g =>
        {
            g.ScaleTransform(s.K, s.K); g.TranslateTransform(0, -86); foreach (float w in new[] { 9, 5, 1.8f }) { float y0 = Cut(66), y1 = Cut(392); using (GraphicsPath p = new GraphicsPath()) using (SolidBrush b = new SolidBrush(w > 8 ? Ink.Fade(Pale, .16) : w > 4 ? Ink.Fade(Pale, .3) : Color.White)) { p.AddPolygon(new[] { new PointF(66, y0), new PointF(230, Cut(230) - w / 2), new PointF(392, y1), new PointF(210, Cut(210) + w / 2) }); g.FillPath(b, p); } }
        }), 0, c.P(86), .8 + .2 * s.Flash);
        Petals(c, s, 11, Pale); c.Put(BossFront(s), 0, c.P(FrontAt));
    }
    /// <summary>The name of the boss and its grade are often too long for one line, so each gets its own.</summary>
    internal static void Lines(Scene s) { int at = s.Third == "" ? s.Small.IndexOf(", ") : -1; if (at > 0) { s.Third = s.Small.Substring(at + 2); s.Small = s.Small.Substring(0, at); } }
    void BossSay(Canvas c, Scene s)
    {
        string small = s.Small, third = s.Third; Lines(s);
        Color big = s.Color == Ink.Text ? Color.FromArgb(255, 250, 244) : s.Color == Ink.Dim ? Ink.Mix(Ink.Dim, Ink.Text, .8) : s.Color; Say(c, s, "", big, Ink.Mix(Ink.Text, Color.White, .15), s.Act == Act.Check ? 111 : 204); s.Small = small; s.Third = third;
    }

    /// <summary>A small moon with the head and the shoulders of the boss before it.</summary>
    void BossTiny(Canvas c, Scene s)
    {
        const float C = 24, R0 = 19; RectangleF ring = new RectangleF(C - R0, C - R0, 2 * R0, 2 * R0); int side = c.P(2 * R0), at = c.P(C - R0); Graphics g = c.G; bool known = s.Health >= 0, there = s.Act == Act.Fight || s.Act == Act.Check || s.Act == Act.Seek && known; double life = s.Act == Act.Done ? 1 : there ? known ? s.Health : 1 : 0;
        Func<double, Bitmap> moon = light => Art.Made("small violet" + light, side, side, to => { using (Bitmap large = Violet(s, light)) using (Bitmap sky = new Bitmap(large, side * 440 / 236, side * 400 / 236)) using (TextureBrush sun = new TextureBrush(sky)) { sun.TranslateTransform(-side * 102f / 236, -side * 94f / 236); to.FillEllipse(sun, .5f, .5f, side - 1, side - 1); } });
        c.Put(moon(1.12), at, at); int top = (int)Math.Round(side * life); if (top < side) c.Put(moon(.22), new Rectangle(at, at + top, side, side - top), new Rectangle(0, top, side, side - top));
        if (s.Act != Act.Off && s.Act != Act.Summon) c.Put(Art.Made("small boss", side, side, to =>
        {
            to.ScaleTransform(s.K, s.K); to.TranslateTransform(-C + R0, -C + R0); using (GraphicsPath disc = new GraphicsPath()) { disc.AddEllipse(ring); to.SetClip(disc); }
            to.TranslateTransform(C - 220.5f * .27f, 19 - 133 * .27f); to.ScaleTransform(.27f, .27f); using (SolidBrush b = new SolidBrush(Black)) foreach (GraphicsPath p in Body()) { to.FillPath(b, p); p.Dispose(); }
        }), at, at, there || s.Act == Act.Done ? 1 : .6);
        if (there && s.Act != Act.Check) foreach (int x in new[] { -1, 1 }) using (Pen p = new Pen(Color.FromArgb(246, 238, 255), 1.2f)) g.DrawLine(p, C + x * 1.2f, 19.4f, C + x * 3.2f, 18.2f);
        Color rim = s.Act == Act.Stop ? Ink.Bad : s.Act == Act.Done ? Ink.Gold : Ink.Foe; using (Pen p = new Pen(Ink.Fade(rim, s.Act == Act.Stop || s.Act == Act.Done ? 1 : .6), s.Act == Act.Stop || s.Act == Act.Done ? 1.6f : 1)) g.DrawEllipse(p, ring);
        if (s.Act == Act.Check) { Dot(g, Color.FromArgb(235, 9, 7, 13), C, C, 10); if (s.Mash) using (Pen p = new Pen(Ink.Gold, 2.4f)) g.DrawArc(p, C - 12, C - 12, 24, 24, -90, (float)(360 * Math.Max(.01, s.Far))); else using (Pen p = new Pen(Ink.Mix(Ink.Gold, Color.White, .3), 1.8f)) { float r = (float)(10 + 9 * (1 - s.Far)); g.DrawEllipse(p, C - r, C - r, 2 * r, 2 * r); } }
        if (s.Act == Act.Done) using (Pen p = new Pen(Color.White, 1.6f)) g.DrawLine(p, C - 21, 29, C + 21, 19);
        if (s.Act == Act.Seek || s.Act == Act.Summon) for (int n = 0; n < 5; n++) using (Pen p = new Pen(Ink.Fade(s.Act == Act.Seek ? Color.White : Color.FromArgb(255, 190, 110), .1 + .18 * n), 2)) g.DrawArc(p, ring, (float)(s.Turn * 70 - 90 + n * 18), 19);
    }
}
