using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

/// <summary>Cold: idle. Warm: watching. Hot: the fire. Gold: rings. Halted: stopped, or something is wrong.</summary>
public enum SignMood { Cold, Warm, Hot, Gold, Halted }

/// <summary>The living cauldron: its flame shows what happens, in the window and on the taskbar.</summary>
public class Sign
{
    /// <summary>Few pictures of the flame, so that each one is made only once.</summary>
    const int Frames = 4;
    SignMood mood;
    int frame;
    double time;

    /// <summary>Goes on by some seconds. True when it looks different now.</summary>
    public bool Tick(double seconds, SignMood now)
    {
        int before = Key;
        if (now != mood) { mood = now; time = 0; }
        time += seconds;
        frame = mood == SignMood.Cold || mood == SignMood.Halted ? 0 : (int)(time / (mood == SignMood.Warm ? .7 : .22)) % Frames;
        return Key != before;
    }
    int Key { get { return (int)mood * Frames + frame; } }
    public void Draw(Graphics g, RectangleF r) { Draw(g, r, mood, frame); }

    static GraphicsPath Flame(float x, float bottom, float high, float wide, float lean)
    {
        GraphicsPath p = new GraphicsPath(); float top = bottom - high;
        p.AddBezier(x + lean, top, x + lean + wide * .1f, top + high * .32f, x + wide * .62f, top + high * .42f, x + wide * .5f, bottom - high * .22f);
        p.AddBezier(x + wide * .5f, bottom - high * .22f, x + wide * .42f, bottom, x - wide * .42f, bottom, x - wide * .5f, bottom - high * .22f);
        p.AddBezier(x - wide * .5f, bottom - high * .22f, x - wide * .6f, top + high * .5f, x + lean - wide * .16f, top + high * .4f, x + lean, top);
        p.CloseFigure();
        return p;
    }

    public static void Draw(Graphics g, RectangleF r, SignMood mood, int frame)
    {
        GraphicsState old = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TranslateTransform(r.X, r.Y); g.ScaleTransform(r.Width / 100, r.Height / 100);

        Color fire = mood == SignMood.Gold ? Ink.Gold : mood == SignMood.Halted ? Ink.Warn : Ink.Jade;
        float high = mood == SignMood.Cold ? 24 : mood == SignMood.Halted ? 30 : mood == SignMood.Warm ? 46 : 54, wide = mood == SignMood.Cold ? 17 : mood == SignMood.Halted ? 22 : 38;
        float lean = new[] { 0, 6, -1, -6 }[frame]; high -= new[] { 0, 4, 1, 5 }[frame];
        using (GraphicsPath p = Flame(50, 56, high, wide, lean))
        using (LinearGradientBrush b = new LinearGradientBrush(new PointF(0, 0), new PointF(0, 58), Ink.Fade(fire, mood == SignMood.Cold ? .5 : .85), Ink.Fade(fire, mood == SignMood.Cold ? .5 : 1))) g.FillPath(b, p);
        if (mood != SignMood.Cold && mood != SignMood.Halted)
            using (GraphicsPath p = Flame(50, 56, high * .55f, wide * .48f, lean * .5f)) using (SolidBrush b = new SolidBrush(Color.FromArgb(240, 255, 246))) g.FillPath(b, p);

        // The cauldron: two ears, a rim, a round belly and three legs.
        bool cold = mood == SignMood.Cold;
        Color light = cold ? Color.FromArgb(176, 160, 124) : Color.FromArgb(255, 222, 134), dark = cold ? Color.FromArgb(100, 88, 64) : Color.FromArgb(190, 122, 40);
        using (LinearGradientBrush b = new LinearGradientBrush(new PointF(0, 28), new PointF(0, 98), light, dark))
        using (Pen ear = new Pen(b, 7) { LineJoin = LineJoin.Round })
        using (Pen leg = new Pen(b, 10) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        using (GraphicsPath belly = new GraphicsPath())
        {
            g.DrawLines(ear, new[] { new PointF(12, 52), new PointF(10, 33), new PointF(24, 33), new PointF(24, 52) });
            g.DrawLines(ear, new[] { new PointF(88, 52), new PointF(90, 33), new PointF(76, 33), new PointF(76, 52) });
            g.DrawLine(leg, 28, 80, 23, 93); g.DrawLine(leg, 72, 80, 77, 93); g.DrawLine(leg, 50, 84, 50, 93);
            belly.AddBezier(13, 58, 14, 96, 86, 96, 87, 58); belly.CloseFigure();
            g.FillPath(b, belly); g.FillRectangle(b, 5, 49, 90, 11);
        }
        // The pill inside shines through.
        using (SolidBrush b = new SolidBrush(cold ? Color.FromArgb(60, 54, 42) : Color.FromArgb(20, 34, 28))) g.FillPolygon(b, new[] { new PointF(50, 62), new PointF(62, 73), new PointF(50, 84), new PointF(38, 73) });
        if (!cold) using (SolidBrush b = new SolidBrush(fire)) g.FillPolygon(b, new[] { new PointF(50, 66), new PointF(57.5f, 73), new PointF(50, 80), new PointF(42.5f, 73) });
        g.Restore(old);
    }

    readonly Dictionary<int, IntPtr> made = new Dictionary<int, IntPtr>();
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

    /// <summary>The cauldron as an icon for the taskbar.</summary>
    public IntPtr ToIcon(int size)
    {
        int key = Key * 1000 + size; IntPtr h;
        if (made.TryGetValue(key, out h)) return h;
        using (Bitmap b = new Bitmap(size, size, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(b)) Draw(g, new RectangleF(0, 0, size, size));
            return made[key] = b.GetHicon();
        }
    }
    public void Free() { foreach (IntPtr h in made.Values) DestroyIcon(h); made.Clear(); }

    /// <summary>Makes icon.ico, the sign of the program file. Run: test\WindowTest.exe icon</summary>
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
        using (Bitmap b = new Bitmap(size, size, PixelFormat.Format32bppArgb)) using (MemoryStream m = new MemoryStream())
        {
            using (Graphics g = Graphics.FromImage(b))
            {
                bool plate = size > 24;
                if (plate)
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    using (GraphicsPath p = Ink.Cut(new RectangleF(size * .01f, size * .01f, size * .98f, size * .98f), size * .16f))
                    using (LinearGradientBrush f = new LinearGradientBrush(new Rectangle(0, 0, size, size), Color.FromArgb(22, 46, 42), Ink.Back, 60f)) using (Pen l = new Pen(Ink.Fade(Ink.Jade, .5), size * .015f)) { g.FillPath(f, p); g.DrawPath(l, p); }
                }
                float edge = plate ? size * .12f : 0;
                Draw(g, new RectangleF(edge, edge * .9f, size - 2 * edge, size - 2 * edge), SignMood.Hot, 0);
            }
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
