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
/// The eye shows cultivation, the flame shows alchemy. The layers are in emblem.png, which docs/emblem.py draws.</summary>
public class Emblem
{
    /// <summary>Few pictures of the flame, so that each one is made only once.</summary>
    const int Frames = 4;
    /// <summary>All places are in a square of this size.</summary>
    const int Full = 256;

    /// <summary>The emblem is drawn five times: with all its details, and with fewer and bolder parts the smaller it is shown.</summary>
    class Kit
    {
        /// <summary>From this size on it is used, and where it lies in emblem.png. All but the first are half as large.</summary>
        public int From, X, Y, Part;
        Bitmap layers;
        /// <summary>Only the drawings that are shown stay in the memory.</summary>
        public Bitmap Layers
        {
            get
            {
                if (layers == null)
                    using (Stream s = typeof(Emblem).Assembly.GetManifestResourceStream("emblem.png")) using (Bitmap b = new Bitmap(s))
                        layers = b.Clone(new Rectangle(X, Y, 656 / Part, 440 / Part), PixelFormat.Format32bppPArgb);
                return layers;
            }
        }
    }
    static readonly Kit[] Kits = { new Kit { From = 80, Part = 1 }, new Kit { From = 44, Y = 440, Part = 2 }, new Kit { From = 30, X = 328, Y = 440, Part = 2 }, new Kit { From = 22, Y = 660, Part = 2 }, new Kit { X = 328, Y = 660, Part = 2 } };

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
    /// <summary>It does not live now: no blink, no look aside, no beat and no swaying flame, only the picture of its mood.</summary>
    bool frozen;
    EyeMood mood;
    int frame;
    double time;

    /// <summary>It moves fast now, so it needs more pictures a second.</summary>
    public bool Busy { get { return !frozen && eye.Busy; } }

    /// <summary>Goes on by some seconds. True when it looks different now. `still`: one picture for each mood, and nothing moves.</summary>
    public bool Tick(double seconds, EyeMood look, SignMood flame, bool still = false)
    {
        int before = Now.Key;
        frozen = still; if (still) { mood = look; pot = flame; time = 0; frame = 0; return Now.Key != before; }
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
            if (frozen) return new Look { Lids = mood == EyeMood.Asleep ? 0 : mood == EyeMood.Blind ? 1 : 3, Eye = mood == EyeMood.Asleep ? EyeMood.Watching : mood, Bright = true, Dull = mood == EyeMood.Asleep && pot == SignMood.Cold, Pot = pot };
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
    /// <summary>Puts the layer at x, y of the drawing to a place in the square.</summary>
    static void Layer(Graphics g, Kit kit, int x, int y, int w, int h, RectangleF to, float light, float color)
    {
        int n = kit.Part;
        using (ImageAttributes tone = light == 1 && color == 1 ? null : Tone(light, color))
            g.DrawImage(kit.Layers, new[] { new PointF(to.X / n, to.Y / n), new PointF(to.Right / n, to.Y / n), new PointF(to.X / n, to.Bottom / n) }, new Rectangle(x / n, y / n, w / n, h / n), GraphicsUnit.Pixel, tone);
    }

    static void Eyes(Graphics g, Kit kit, Look l, float light, float color)
    {
        if (l.Lids > 0)
        {
            // It moves by whole pixels of the drawing. On the smallest icon that is one pixel there, too.
            int side = (kit.From == 0 ? 16 : 12) * l.Side, n = l.Eye == EyeMood.Alarm ? 1 : l.Eye == EyeMood.Blind ? 2 : 0;
            // Looking to the side it would stand out beside the shield.
            g.SetClip(new Rectangle(36 / kit.Part, 90 / kit.Part, 184 / kit.Part, 112 / kit.Part));
            Layer(g, kit, 256, n * 112, 216, 112, new RectangleF(20 + side, 90, 216, 112), l.Bright ? 1 : .5f, 1);
            g.ResetClip();
        }
        // The upper lid slides below the golden frame.
        if (l.Lids < 3) Layer(g, kit, 472, l.Lids == 0 ? 0 : 112, 184, 112, new RectangleF(36, l.Lids == 2 ? 74 : 90, 184, 112), light, color);
    }
    static void Fire(Graphics g, Kit kit, Look l)
    {
        bool ember = l.Pot == SignMood.Cold, halted = l.Pot == SignMood.Halted;
        // The flame grows out of the frame of the eye, at 128 and 90.
        float k = l.Pot == SignMood.Warm ? .82f : 1;
        if (k < 1) g.InterpolationMode = InterpolationMode.HighQualityBilinear;
        RectangleF to = new RectangleF(128 - 41 * k, 90 - 90 * k, 82 * k, 104 * k);
        if (ember || halted) Layer(g, kit, ember ? 472 : 554, 224, 82, 104, to, l.Dull ? .8f : 1, 1);
        else Layer(g, kit, (l.Pot == SignMood.Gold ? 4 + l.Frame : l.Frame) * 82, 336, 82, 104, to, 1, 1);
    }

    static Bitmap Make(Look l, int size)
    {
        Kit kit = Kits.First(k => size >= k.From);
        using (Bitmap b = new Bitmap(Full / kit.Part, Full / kit.Part, PixelFormat.Format32bppPArgb))
        {
            using (Graphics g = Graphics.FromImage(b))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                float light = l.Dull ? .62f : 1, color = l.Dull ? .45f : 1;
                Eyes(g, kit, l, light, color);
                Layer(g, kit, 0, 0, Full, Full, new RectangleF(0, 0, Full, Full), light, color);
                Fire(g, kit, l);
            }
            return Smaller(b, size);
        }
    }

    /// <summary>Each new pixel is the average of all that it covers. The colors are still times their alpha here, so the edge gets no dark
    /// or light fringe. The ways of Windows either skip pixels or draw lines beside the edges.</summary>
    static Bitmap Smaller(Bitmap from, int size)
    {
        int n = from.Width; int[] p = new int[n * n], to = new int[size * size]; double step = n / (double)size;
        BitmapData d = from.LockBits(new Rectangle(0, 0, n, n), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
        Marshal.Copy(d.Scan0, p, 0, p.Length); from.UnlockBits(d);
        float[] half = new float[size * n * 4];
        for (int x = 0; x < size; x++)
        {
            double a = x * step, b = a + step;
            for (int i = (int)a; i < n && i < b - 1e-9; i++)
            {
                float share = (float)((Math.Min(b, i + 1) - Math.Max(a, i)) / step);
                for (int y = 0, at = x * 4; y < n; y++, at += size * 4)
                {
                    int c = p[y * n + i];
                    half[at] += (c & 255) * share; half[at + 1] += (c >> 8 & 255) * share; half[at + 2] += (c >> 16 & 255) * share; half[at + 3] += (c >> 24 & 255) * share;
                }
            }
        }
        float[] sum = new float[size * 4];
        for (int y = 0; y < size; y++)
        {
            double a = y * step, b = a + step; Array.Clear(sum, 0, sum.Length);
            for (int i = (int)a; i < n && i < b - 1e-9; i++)
            {
                float share = (float)((Math.Min(b, i + 1) - Math.Max(a, i)) / step);
                for (int x = 0, at = i * size * 4; x < sum.Length; x++) sum[x] += half[at + x] * share;
            }
            for (int x = 0; x < size; x++)
            {
                int alpha = (int)(sum[x * 4 + 3] + .5f); if (alpha == 0) continue;
                float k = 255 / sum[x * 4 + 3];
                to[y * size + x] = alpha << 24 | Byte(sum[x * 4 + 2] * k) << 16 | Byte(sum[x * 4 + 1] * k) << 8 | Byte(sum[x * 4] * k);
            }
        }
        Bitmap small = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        d = small.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        Marshal.Copy(to, 0, d.Scan0, to.Length); small.UnlockBits(d);
        return small;
    }
    static int Byte(float v) { return v >= 255 ? 255 : (int)(v + .5f); }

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
