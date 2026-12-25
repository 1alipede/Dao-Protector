using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Cultivation;

/// <summary>What the flame shows of the alchemy. Cold: idle. Warm: watching. Hot: the fire. Gold: rings. Halted: stopped, or something is wrong.</summary>
public enum SignMood { Cold, Warm, Hot, Gold, Halted }

/// <summary>The living emblem of the app: a golden shield that holds the watching eye, with the flame of alchemy on top.
/// The eye shows cultivation, the flame shows alchemy. The layers are in emblem.png, which docs/emblem.py makes.</summary>
public class Emblem
{
    /// <summary>Few pictures of the flame, so that each one is made only once.</summary>
    const int Frames = 4;
    /// <summary>The picture in full size. Below 40 pixels its details would only be mud, so a bolder one takes over, and below 22 a plain drawing.</summary>
    const int Full = 256, Large = 40, Simple = 22;
    static readonly Bitmap Sheet = Load();
    static Bitmap Load() { using (Stream s = typeof(Emblem).Assembly.GetManifestResourceStream("emblem.png")) using (Bitmap b = new Bitmap(s)) return new Bitmap(b); }

    /// <summary>What there is to see, as one value.</summary>
    struct Look
    {
        /// <summary>The lids. 0: closed, 1: half, 2: nearly open, 3: open.</summary>
        public int Lids;
        /// <summary>The eye, -1 looks left, 1 looks right.</summary>
        public int Side;
        public EyeMood Eye;
        public bool Bright, Dull;
        public SignMood Pot;
        public int Frame;
        public int Key { get { return (((((int)Eye * 4 + Lids) * 3 + Side + 1) * 2 + (Bright ? 1 : 0)) * 2 + (Dull ? 1 : 0)) * 5 * Frames + (int)Pot * Frames + Frame; } }
    }

    readonly Eye eye = new Eye();
    SignMood pot;
    int frame;
    double time;

    /// <summary>It moves fast now, so it needs more pictures a second.</summary>
    public bool Busy { get { return eye.Busy; } }

    /// <summary>Goes on by some seconds. True when it looks different now.</summary>
    public bool Tick(double seconds, EyeMood look, SignMood flame)
    {
        int before = Now.Key;
        eye.Tick(seconds, look);
        if (flame != pot) { pot = flame; time = 0; }
        time += seconds;
        frame = pot == SignMood.Cold || pot == SignMood.Halted ? 0 : (int)(time / (pot == SignMood.Warm ? .7 : .22)) % Frames;
        return Now.Key != before;
    }

    /// <summary>Things that nobody can see now are always the same here, so that no picture is made twice.</summary>
    Look Now
    {
        get
        {
            int lids = eye.Open == 0 ? 0 : eye.Open <= 3 || eye.Mood == EyeMood.Blind ? 1 : eye.Open == 4 ? 2 : 3;
            return new Look { Lids = lids, Side = lids == 0 ? 0 : eye.Look, Eye = lids == 0 || eye.Mood == EyeMood.Asleep ? EyeMood.Watching : eye.Mood, Bright = lids == 0 || eye.Bright,
                Dull = eye.Mood == EyeMood.Asleep && pot == SignMood.Cold, Pot = pot, Frame = frame };
        }
    }

    // ---- Putting the layers together

    /// <summary>Colors that are darker or lighter, and paler when `color` is below 1.</summary>
    static ImageAttributes Tone(float light, float color)
    {
        float r = .3f * (1 - color) * light, g = .59f * (1 - color) * light, b = .11f * (1 - color) * light, own = color * light;
        ImageAttributes a = new ImageAttributes();
        a.SetColorMatrix(new ColorMatrix(new[] { new[] { r + own, r, r, 0, 0 }, new[] { g, g + own, g, 0, 0 }, new[] { b, b, b + own, 0, 0 }, new[] { 0f, 0, 0, 1, 0 }, new[] { 0f, 0, 0, 0, 1 } }));
        a.SetWrapMode(WrapMode.TileFlipXY);
        return a;
    }
    static void Layer(Graphics g, int x, int y, int w, int h, RectangleF to, float light, float color)
    {
        using (ImageAttributes tone = Tone(light, color)) g.DrawImage(Sheet, new[] { to.Location, new PointF(to.Right, to.Top), new PointF(to.Left, to.Bottom) }, new RectangleF(x, y, w, h), GraphicsUnit.Pixel, tone);
    }
    /// <summary>One of the six pictures for the opening: the eye, the red one, the amber one, the open lids, the half closed lid, the closed lids.</summary>
    static void Inside(Graphics g, int n, float x, float y, float light, float color) { Layer(g, Full + n % 2 * 184, n / 2 * 120, 184, 120, new RectangleF(36 + x, 68 + y, 184, 120), light, color); }

    /// <summary>All that is inside the golden frame of the eye.</summary>
    static void Eyes(Graphics g, Look l, float glow, float light, float color)
    {
        using (SolidBrush dark = new SolidBrush(Color.FromArgb(3, 5, 6))) g.FillRectangle(dark, 40, 78, 176, 104);
        if (l.Lids == 0) Inside(g, 5, 0, 0, light * glow * 1.15f, color);
        else
        {
            Inside(g, l.Eye == EyeMood.Alarm ? 1 : l.Eye == EyeMood.Blind ? 2 : 0, 13 * l.Side, 0, glow * (l.Eye == EyeMood.Alarm ? (l.Bright ? 1.15f : .5f) : l.Eye == EyeMood.Blind ? 1.3f : 1), 1);
            Inside(g, 3, 0, 0, light, color);
            // This lid slides below the golden frame.
            if (l.Lids < 3) Inside(g, 4, 0, l.Lids == 2 ? -15 : 0, light, color);
        }
    }
    static void Fire(Graphics g, Look l, float large, float foot)
    {
        // The flame grows out of the frame of the eye, at 128 and `foot`.
        float k = large * (l.Pot == SignMood.Cold ? .5f : l.Pot == SignMood.Halted ? .88f : l.Pot == SignMood.Warm ? .84f : 1);
        RectangleF to = new RectangleF(128 - 38 * k, foot - 66 * k, 76 * k, 72 * k);
        if (l.Pot == SignMood.Halted) Layer(g, 0, 280, 76, 72, to, 1.1f, 1);
        else Layer(g, (l.Pot == SignMood.Gold ? 4 + l.Frame : l.Frame) * 76, 360, 76, 72, to, l.Pot == SignMood.Cold ? .5f : 1, l.Pot == SignMood.Cold ? .5f : 1);
    }

    static Bitmap Whole(Look l)
    {
        Bitmap b = new Bitmap(Full, Full, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(b))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float light = l.Dull ? .62f : 1, color = l.Dull ? .45f : 1;
            Eyes(g, l, 1, light, color);
            Layer(g, 0, 0, Full, Full, new RectangleF(0, 0, Full, Full), light, color);
            Fire(g, l, 1, 66);
        }
        return b;
    }

    /// <summary>For the taskbar: a thick frame, and the eye and the flame larger.</summary>
    static Bitmap Bold(Look l)
    {
        Bitmap b = new Bitmap(Full, Full, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float light = l.Dull ? .62f : 1, color = l.Dull ? .45f : 1;
            GraphicsState plain = g.Save(); g.ScaleTransform(2.56f, 2.56f);
            using (Brush gold = Metal(l.Dull))
            using (SolidBrush night = new SolidBrush(Color.FromArgb(8, 13, 16))) using (GraphicsPath open = Almond(57, 42, 38, 38))
            {
                g.FillPolygon(gold, Shield(0)); g.FillPolygon(night, Shield(9.5f));
                g.SetClip(open);
                g.Transform = new Matrix(1.24f, 0, 0, 1.55f, 128 - 128 * 1.24f, 146 - 126 * 1.55f);
                Eyes(g, l, 1.35f, light, color);
                g.Restore(plain); plain = g.Save(); g.ScaleTransform(2.56f, 2.56f);
                using (Pen p = new Pen(gold, 3.4f) { LineJoin = LineJoin.Round }) g.DrawPath(p, open);
            }
            g.Restore(plain);
            Fire(g, l, 1.42f, 93);
        }
        return b;
    }

    static Bitmap Make(Look l, int size)
    {
        Bitmap b = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            if (size < Simple) Plain(g, size, l);
            else using (Bitmap whole = size < Large ? Bold(l) : Whole(l)) using (ImageAttributes tone = Tone(size < Large ? 1.05f : size <= 64 ? 1.15f : 1, 1)) g.DrawImage(whole, new Rectangle(0, 0, size, size), 0, 0, Full, Full, GraphicsUnit.Pixel, tone);
        }
        return b;
    }

    // ---- The same emblem with few parts, for the taskbar

    static GraphicsPath Flame(float x, float bottom, float high, float wide, float lean)
    {
        GraphicsPath p = new GraphicsPath(); float top = bottom - high;
        p.AddBezier(x + lean, top, x + lean + wide * .1f, top + high * .32f, x + wide * .62f, top + high * .42f, x + wide * .5f, bottom - high * .22f);
        p.AddBezier(x + wide * .5f, bottom - high * .22f, x + wide * .42f, bottom, x - wide * .42f, bottom, x - wide * .5f, bottom - high * .22f);
        p.AddBezier(x - wide * .5f, bottom - high * .22f, x - wide * .6f, top + high * .5f, x + lean - wide * .16f, top + high * .4f, x + lean, top);
        p.CloseFigure();
        return p;
    }
    /// <summary>The shield, or a smaller one inside it: `n` in from its edge.</summary>
    static PointF[] Shield(float n)
    {
        float s = n * .72f, e = n * 1.06f;
        return new[] { new PointF(50, 9 + e), new PointF(89 - s, 21 + s), new PointF(100 - n, 53), new PointF(89 - s, 85 - s), new PointF(50, 100 - e), new PointF(11 + s, 85 - s), new PointF(n, 53), new PointF(11 + s, 21 + s) };
    }
    static GraphicsPath Almond(float y, float w, float up, float down)
    {
        GraphicsPath p = new GraphicsPath();
        p.AddBezier(50 - w, y, 50 - w * .45f, y - up, 50 + w * .45f, y - up, 50 + w, y); p.AddBezier(50 + w, y, 50 + w * .45f, y + down, 50 - w * .45f, y + down, 50 - w, y);
        p.CloseFigure();
        return p;
    }

    static Brush Metal(bool dull)
    {
        return dull ? new LinearGradientBrush(new PointF(0, 8), new PointF(0, 101), Color.FromArgb(150, 134, 96), Color.FromArgb(88, 74, 48)) : new LinearGradientBrush(new PointF(0, 8), new PointF(0, 101), Color.FromArgb(255, 212, 84), Color.FromArgb(196, 124, 16));
    }

    static void Plain(Graphics g, int size, Look l)
    {
        g.ScaleTransform(size / 100f, size / 100f);
        // Whole pixels, so that the edges are sharp.
        Func<double, float> whole = share => (float)(100.0 / size * Math.Max(1, Math.Round(size * share)));
        Color night = Color.FromArgb(8, 13, 16);
        using (Brush b = Metal(l.Dull)) g.FillPolygon(b, Shield(0));
        using (SolidBrush b = new SolidBrush(night)) g.FillPolygon(b, Shield(whole(.1)));

        const float y = 57;
        float w = 50 - whole(.1) - whole(.05), x = 50 + whole(.1) * l.Side;
        if (l.Lids == 0)
            using (Pen p = new Pen(l.Dull ? Color.FromArgb(150, 160, 162) : Color.FromArgb(196, 208, 210), Math.Max(whole(.08), 9)) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawBezier(p, 50 - w * .72f, y - 1, 50 - w * .35f, y + 14, 50 + w * .35f, y + 14, 50 + w * .72f, y - 1);
        else
        {
            // As in the picture: bright in the middle, deep at the corners.
            Color left = Color.FromArgb(8, 92, 226), right = Color.FromArgb(214, 34, 0), nearLeft = Color.FromArgb(52, 206, 255), nearRight = Color.FromArgb(255, 136, 24);
            if (l.Eye == EyeMood.Alarm) { left = right = l.Bright ? Color.FromArgb(232, 10, 26) : Color.FromArgb(112, 8, 20); nearLeft = nearRight = l.Bright ? Color.FromArgb(255, 48, 40) : Color.FromArgb(150, 26, 30); }
            if (l.Eye == EyeMood.Blind) { left = right = Color.FromArgb(222, 130, 10); nearLeft = nearRight = Color.FromArgb(255, 204, 70); }
            using (GraphicsPath open = Almond(y, w, l.Lids == 3 ? 30 : l.Lids == 2 ? 16 : 2, 30))
            using (LinearGradientBrush a = new LinearGradientBrush(new PointF(0, 0), new PointF(x + 1, 0), left, nearLeft)) using (LinearGradientBrush b = new LinearGradientBrush(new PointF(x - 1, 0), new PointF(100, 0), nearRight, right))
            {
                g.SetClip(open); g.FillRectangle(a, 0, 0, x, 100); g.FillRectangle(b, x, 0, 100 - x, 100);
                float slit = whole(.07);
                g.FillPolygon(Brushes.White, new[] { new PointF(x, y - 26), new PointF(x + slit, y), new PointF(x, y + 26), new PointF(x - slit, y) });
                g.ResetClip();
            }
        }

        // The flame, with a dark edge so that a golden one does not melt into the gold.
        Color fire = l.Pot == SignMood.Gold ? Color.FromArgb(255, 226, 92) : l.Pot == SignMood.Halted ? Color.FromArgb(255, 74, 26) : l.Pot == SignMood.Cold ? Color.FromArgb(70, 116, 98) : Color.FromArgb(40, 238, 140);
        float high = l.Pot == SignMood.Cold ? 18 : l.Pot == SignMood.Halted ? 30 : l.Pot == SignMood.Warm ? 33 : 37, wide = l.Pot == SignMood.Cold ? 16 : l.Pot == SignMood.Halted ? 26 : l.Pot == SignMood.Warm ? 26 : 32;
        float lean = new[] { 0, 6, -1, -6 }[l.Frame];
        using (GraphicsPath p = Flame(50, 37, high, wide, lean)) using (SolidBrush b = new SolidBrush(fire)) using (Pen edge = new Pen(night, 2 * whole(.05)) { LineJoin = LineJoin.Round }) { g.DrawPath(edge, p); g.FillPath(b, p); }
    }

    // ---- Showing it

    readonly Dictionary<int, IntPtr> icons = new Dictionary<int, IntPtr>();
    readonly Dictionary<int, Bitmap> pictures = new Dictionary<int, Bitmap>();
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

    /// <summary>The window draws in few sizes, so each picture is made once and kept until Free.</summary>
    public void Draw(Graphics g, RectangleF r)
    {
        PointF[] at = { r.Location, new PointF(r.Right, r.Bottom) };
        using (Matrix m = g.Transform) m.TransformPoints(at);
        int size = (int)Math.Round(at[1].X - at[0].X), key = Now.Key * 2000 + size; Bitmap b;
        if (size < 1) return;
        if (!pictures.TryGetValue(key, out b)) { b = Make(Now, size); if (size <= Full) pictures[key] = b; }
        // Pixel by pixel: drawn in between, it would lose its sharp edges.
        GraphicsState old = g.Save();
        g.ResetTransform(); g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(b, new Rectangle((int)Math.Round(at[0].X), (int)Math.Round(at[0].Y), size, size), 0, 0, size, size, GraphicsUnit.Pixel);
        g.Restore(old);
        if (size > Full) b.Dispose();
    }

    /// <summary>The emblem as an icon for the taskbar. It stays until Free.</summary>
    public IntPtr ToIcon(int size)
    {
        int key = Now.Key * 2000 + size; IntPtr h;
        if (icons.TryGetValue(key, out h)) return h;
        using (Bitmap b = Make(Now, size)) return icons[key] = b.GetHicon();
    }
    public void Free()
    {
        foreach (IntPtr h in icons.Values) DestroyIcon(h);
        foreach (Bitmap b in pictures.Values) b.Dispose();
        icons.Clear(); pictures.Clear();
    }

    /// <summary>Makes icon.ico, the sign of the program file. Run: test\EmblemTest.exe icon src\icon.ico</summary>
    public static void SaveIcon(string file)
    {
        int[] sizes = { 256, 128, 64, 48, 40, 32, 24, 20, 16 };
        byte[][] pictures = sizes.Select(One).ToArray();
        using (BinaryWriter w = new BinaryWriter(File.Create(file)))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int at = 6 + 16 * sizes.Length;
            for (int n = 0; n < sizes.Length; n++)
            {
                w.Write((byte)sizes[n]); w.Write((byte)sizes[n]); w.Write((short)0); w.Write((short)1); w.Write((short)32); w.Write(pictures[n].Length); w.Write(at);
                at += pictures[n].Length;
            }
            foreach (byte[] p in pictures) w.Write(p);
        }
    }

    static byte[] One(int size)
    {
        using (Bitmap b = Make(new Look { Lids = 3, Eye = EyeMood.Watching, Bright = true, Pot = SignMood.Hot }, size)) using (MemoryStream m = new MemoryStream())
        {
            if (size == 256) { b.Save(m, ImageFormat.Png); return m.ToArray(); }
            // The older kind of icon picture: a head, the rows from the bottom up, and an empty mask.
            BinaryWriter w = new BinaryWriter(m);
            w.Write(40); w.Write(size); w.Write(size * 2); w.Write((short)1); w.Write((short)32); w.Write(new byte[24]);
            for (int y = size - 1; y >= 0; y--) for (int x = 0; x < size; x++) w.Write(b.GetPixel(x, y).ToArgb());
            w.Write(new byte[(size + 31) / 32 * 4 * size]);
            return m.ToArray();
        }
    }
}
