using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

/// <summary>The pictures of the themes: the night skies with their moons, and the strokes and stamps of Ink. The gray ones say how much of a color is there, so each can have any color.
/// Each is made once for its size and its color, and then only copied.</summary>
static class Art
{
    /// <summary>Where the strokes and stamps lie on their sheet, which is twice as large.</summary>
    static readonly Dictionary<string, Rectangle> places = new Dictionary<string, Rectangle>
    {
        { "mode0", new Rectangle(4, 4, 56, 56) }, { "mode1", new Rectangle(64, 4, 56, 56) }, { "mode2", new Rectangle(124, 4, 56, 56) }, { "mode3", new Rectangle(184, 4, 56, 56) },
        { "stop1", new Rectangle(4, 70, 66, 66) }, { "stop0", new Rectangle(4, 140, 66, 66) }, { "start1", new Rectangle(74, 70, 66, 66) }, { "start0", new Rectangle(74, 140, 66, 66) }, { "pause1", new Rectangle(144, 70, 66, 66) }, { "pause0", new Rectangle(144, 140, 66, 66) },
        { "resume1", new Rectangle(214, 70, 66, 66) }, { "resume0", new Rectangle(214, 140, 66, 66) }, { "look1", new Rectangle(284, 70, 66, 66) }, { "look0", new Rectangle(284, 140, 66, 66) }, { "record1", new Rectangle(354, 70, 66, 66) }, { "record0", new Rectangle(354, 140, 66, 66) }, { "test1", new Rectangle(424, 70, 66, 66) }, { "test0", new Rectangle(424, 140, 66, 66) },
        { "reset1", new Rectangle(284, 284, 66, 66) }, { "reset0", new Rectangle(354, 284, 66, 66) },
        { "under", new Rectangle(4, 214, 120, 12) }, { "line", new Rectangle(130, 214, 240, 10) }, { "mark", new Rectangle(4, 232, 400, 30) }, { "dot", new Rectangle(410, 232, 24, 24) }, { "bar", new Rectangle(440, 214, 10, 66) }, { "brush", new Rectangle(4, 268, 260, 84) }
    };
    static readonly Dictionary<string, Bitmap> kept = new Dictionary<string, Bitmap>();
    static Bitmap sheet;

    static Bitmap Load(string name) { using (Stream s = typeof(Art).Assembly.GetManifestResourceStream(name)) using (Bitmap b = new Bitmap(s)) return new Bitmap(b); }
    /// <summary>Another size of the window, or another theme: all of them are made anew when they are needed.</summary>
    public static void Drop() { foreach (Bitmap b in kept.Values) { Canvas.Forget(b); b.Dispose(); } kept.Clear(); if (sheet != null) sheet.Dispose(); sheet = null; }
    static Bitmap Keep(string key, Func<Bitmap> make)
    {
        Bitmap b; if (kept.TryGetValue(key, out b)) return b;
        // Nobody needs so many at once.
        if (kept.Count > 160) { foreach (Bitmap old in kept.Values) { Canvas.Forget(old); old.Dispose(); } kept.Clear(); }
        return kept[key] = make();
    }
    static Bitmap Sized(Bitmap from, Rectangle part, int w, int h, PixelFormat format)
    {
        Bitmap b = new Bitmap(Math.Max(1, w), Math.Max(1, h), format);
        using (Graphics g = Graphics.FromImage(b)) using (ImageAttributes edge = new ImageAttributes())
        {
            edge.SetWrapMode(WrapMode.TileFlipXY); g.CompositingMode = CompositingMode.SourceCopy; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(from, new Rectangle(0, 0, b.Width, b.Height), part.X, part.Y, part.Width, part.Height, GraphicsUnit.Pixel, edge);
        }
        return b;
    }
    /// <summary>How bright each point is, from 0 to 255.</summary>
    internal static byte[] Light(Bitmap b)
    {
        int[] row = new int[b.Width]; byte[] all = new byte[b.Width * b.Height]; BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
        for (int y = 0; y < b.Height; y++) { Marshal.Copy(d.Scan0 + y * d.Stride, row, 0, row.Length); for (int x = 0; x < row.Length; x++) all[y * row.Length + x] = (byte)(row[x] >> 8); }
        b.UnlockBits(d); return all;
    }
    static int[] Colors(Color c) { return Enumerable.Range(0, 256).Select(n => { int a = n * c.A / 255; return a << 24 | c.R * a / 255 << 16 | c.G * a / 255 << 8 | c.B * a / 255; }).ToArray(); }
    static Bitmap Tint(byte[] light, int w, int h, Color c)
    {
        int[] of = Colors(c), row = new int[w]; Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppPArgb); BitmapData d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
        for (int y = 0; y < h; y++) { for (int x = 0; x < w; x++) row[x] = of[light[y * w + x]]; Marshal.Copy(row, 0, d.Scan0 + y * d.Stride, w); }
        b.UnlockBits(d); return b;
    }

    /// <summary>A stroke or a stamp in this size and color.</summary>
    public static Bitmap Of(string name, int w, int h, Color c)
    {
        w = Math.Max(1, w); h = Math.Max(1, h);
        return Keep(name + w + "x" + h + "#" + c.ToArgb(), () =>
        {
            if (sheet == null) sheet = Load("sheet.png"); Rectangle r = places[name];
            using (Bitmap b = Sized(sheet, new Rectangle(2 * r.X, 2 * r.Y, 2 * r.Width, 2 * r.Height), w, h, PixelFormat.Format32bppRgb)) return Tint(Light(b), w, h, c);
        });
    }
    /// <summary>The sky with its moon, 440 by 400 times the scale. `red`, `silver`, `gold`, `dark` or `shadow`.</summary>
    public static Bitmap Sky(string name, int w, int h) { return Keep(name + w + "x" + h, () => { using (Bitmap b = Load(name + ".jpg")) using (Bitmap s = Sized(b, new Rectangle(0, 0, b.Width, b.Height), w, h, PixelFormat.Format32bppRgb)) return s.Clone(new Rectangle(0, 0, w, h), PixelFormat.Format32bppPArgb); }); }
    /// <summary>The clouds, 880 by 190 times the scale. Their ends fit together.</summary>
    public static Bitmap Clouds(int w, int h, Color c) { return Keep("clouds" + w + "x" + h + "#" + c.ToArgb(), () => { using (Bitmap b = Load("clouds.png")) using (Bitmap s = Sized(b, new Rectangle(0, 0, b.Width, b.Height), w, h, PixelFormat.Format32bppRgb)) return Tint(Light(s), w, h, c); }); }
    /// <summary>A picture out of src/theme in this size: `file` such as "blade-sword.png", with its own colors and its clear parts.</summary>
    public static Bitmap Picture(string file, int w, int h) { return Keep(file + w + "x" + h, () => { using (Bitmap b = Load(file)) return Sized(b, new Rectangle(0, 0, b.Width, b.Height), w, h, PixelFormat.Format32bppPArgb); }); }
    /// <summary>The same for a gray picture that says how much of the color is there.</summary>
    public static Bitmap Tinted(string file, int w, int h, Color c) { return Keep(file + w + "x" + h + "#" + c.ToArgb(), () => { using (Bitmap b = Load(file)) using (Bitmap s = Sized(b, new Rectangle(0, 0, b.Width, b.Height), w, h, PixelFormat.Format32bppRgb)) return Tint(Light(s), w, h, c); }); }
    /// <summary>Something else that is made only once for its size.</summary>
    public static Bitmap Made(string key, int w, int h, Action<Graphics> draw)
    {
        return Keep("~" + key + w + "x" + h, () => { Bitmap b = Canvas.New(w, h); using (Graphics g = Graphics.FromImage(b)) { Ink.Smooth(g); draw(g); } return b; });
    }

    /// <summary>Copies it to whole pixels, whatever the scale of `g` is, but with its place. That is quick and stays sharp.</summary>
    public static void Put(Graphics g, Bitmap b, int x, int y, float strong = 1) { Put(g, b, new Rectangle(x, y, b.Width, b.Height), new Rectangle(0, 0, b.Width, b.Height), strong); }
    public static void Put(Graphics g, Bitmap b, Rectangle to, Rectangle from, float strong = 1)
    {
        if (to.Width < 1 || to.Height < 1) return;
        GraphicsState was = g.Save(); float dx = 0, dy = 0; using (Matrix m = g.Transform) { dx = m.OffsetX; dy = m.OffsetY; }
        g.ResetTransform(); g.TranslateTransform((float)Math.Round(dx), (float)Math.Round(dy)); g.PixelOffsetMode = PixelOffsetMode.None; g.InterpolationMode = InterpolationMode.NearestNeighbor;
        if (strong >= 1) g.DrawImage(b, to, from.X, from.Y, from.Width, from.Height, GraphicsUnit.Pixel);
        else using (ImageAttributes a = new ImageAttributes()) { a.SetColorMatrix(new ColorMatrix { Matrix33 = strong }); g.DrawImage(b, to, from.X, from.Y, from.Width, from.Height, GraphicsUnit.Pixel, a); }
        g.Restore(was);
    }

    // ---- What stands in front of the moon, as lines with places in the window. The guard and the cauldron stand on 0, 0.
    public const string Roof = "M -10 430 L -10 352 C 30 354 74 342 104 312 C 108 308 116 307 120 312 C 113 317 111 322 113 327 C 170 336 236 336 292 331 C 330 331 368 326 398 306 C 396 300 393 296 388 292 C 395 288 403 290 407 295 C 418 318 434 330 452 332 L 452 430 Z",
        Rim = "M 120 312 C 113 317 111 322 113 327 C 170 336 236 336 292 331 C 330 331 368 326 398 306",
        Guard = "M -15 -47 C -8 -51 -3 -57 0 -61 C 3 -57 8 -51 15 -47 C 6 -44.5 -6 -44.5 -15 -47 Z M -4 -46 L 4 -46 L 5 -40 L -5 -40 Z M -6 -41 C -11 -34 -12 -20 -13 -2 L -9 3 L -3 0 L 2 4 L 8 1 C 10 -8 9 -14 13 -18 C 20 -24 24 -20 30 -25 C 24 -28 18 -27 13 -30 C 11 -35 9 -39 6 -41 Z M -22 -8 L 17 -47 L 18.5 -45.5 L -20.5 -6.5 Z M 12 -45 L 18 -40 L 16.5 -38.5 L 10.5 -43.5 Z",
        Pot = "M -27 -34 C -29 -14 -17 -8 0 -8 C 17 -8 29 -14 27 -34 Z M -31 -38 L 31 -38 L 31 -33 L -31 -33 Z M -22 -14 L -26 4 L -20 4 L -13 -9 Z M 22 -14 L 26 4 L 20 4 L 13 -9 Z M -3 -9 L 3 -9 L 4 4 L -4 4 Z M -25 -38 L -25 -49 L -16 -49 L -16 -38 L -19.5 -38 L -19.5 -45.5 L -21.5 -45.5 L -21.5 -38 Z M 25 -38 L 25 -49 L 16 -49 L 16 -38 L 19.5 -38 L 19.5 -45.5 L 21.5 -45.5 L 21.5 -38 Z";
    /// <summary>These lines as a shape.</summary>
    public static GraphicsPath Shape(string lines, float x = 0, float y = 0, float large = 1) { GraphicsPath p = Glyph.Shape(lines); using (Matrix m = new Matrix(large, 0, 0, large, x, y)) p.Transform(m); return p; }
}

/// <summary>A ring of one brush stroke that begins at the top. Any part of it can be there, and it ends in dry hairs.</summary>
class BrushRing : IDisposable
{
    readonly string name; byte[] light; ushort[] way; int[] pixels; Bitmap picture; int size; string key;
    public BrushRing(string name) { this.name = name; }
    /// <summary>The same picture each time, only drawn anew when something is different. `part`: 0 to 1.</summary>
    public Bitmap Cut(int size, Color c, double part)
    {
        if (this.size != size) Load(size);
        int end = (int)(Math.Max(0, Math.Min(1, part)) * 1440); string now = end + "#" + c.ToArgb(); if (now == key) return picture; key = now;
        int[] of = new int[256]; for (int n = 0; n < 256; n++) of[n] = n << 24 | c.R * n / 255 << 16 | c.G * n / 255 << 8 | c.B * n / 255;
        // From here on it fades out within some degrees. The whole ring has its own dry end.
        int last = end >= 1440 ? 1 << 20 : (int)(end / 1440.0 * 65536), soft = 900;
        for (int n = 0; n < light.Length; n++) { int left = last - way[n]; pixels[n] = light[n] == 0 || left <= 0 ? 0 : left >= soft ? of[light[n]] : of[light[n] * left / soft]; }
        BitmapData d = picture.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
        for (int y = 0; y < size; y++) Marshal.Copy(pixels, y * size, d.Scan0 + y * d.Stride, size);
        picture.UnlockBits(d); return picture;
    }
    void Load(int size)
    {
        Dispose(); this.size = size; way = new ushort[size * size]; pixels = new int[size * size]; picture = Canvas.New(size, size);
        using (Stream s = typeof(Art).Assembly.GetManifestResourceStream(name)) using (Bitmap full = new Bitmap(s)) using (Bitmap b = new Bitmap(size, size, PixelFormat.Format32bppRgb))
        {
            using (Graphics g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(full, new Rectangle(0, 0, size, size)); }
            light = Art.Light(b);
        }
        // Each hair of the brush ends somewhere else.
        Random r = new Random(5); int[] hair = Enumerable.Range(0, size).Select(n => r.Next(3200)).ToArray(); double mid = (size - 1) / 2.0;
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            double dx = x - mid, dy = y - mid, a = Math.Atan2(dx, -dy) / (2 * Math.PI); if (a < 0) a += 1;
            way[y * size + x] = (ushort)Math.Min(65535, a * 62300 + hair[(int)Math.Min(size - 1, Math.Sqrt(dx * dx + dy * dy))]);
        }
    }
    public void Dispose() { Canvas.Forget(picture); picture = null; size = 0; key = null; }
}
