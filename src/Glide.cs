using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

/// <summary>A window that says if things may glide in it. In Performance Mode they may not.</summary>
interface ILively { bool Lively { get; } }

/// <summary>The clock of all short transitions. It runs only while something glides, and then once for each picture of the screen.</summary>
static class Glide
{
    static readonly Stopwatch watch = Stopwatch.StartNew();
    /// <summary>Seconds. A test has its own.</summary>
    public static Func<double> Clock = () => watch.Elapsed.TotalSeconds;
    static readonly List<Func<bool>> all = new List<Func<bool>>();
    static Pulse pulse;
    public static int Count { get { return all.Count; } }
    /// <summary>`step` is asked again and again until it says that it is done, with false.</summary>
    public static void Run(Func<bool> step)
    {
        all.Add(step);
        if (pulse == null) pulse = new Pulse();
        pulse.Start();
    }
    public static void Next()
    {
        foreach (Func<bool> step in all.ToArray()) if (!step()) all.Remove(step);
    }
    /// <summary>Quick at first and soft at the end. From 0 to 1.</summary>
    public static double Ease(double t) { t = Math.Max(0, Math.Min(1, t)); return 1 - (1 - t) * (1 - t) * (1 - t); }
    /// <summary>Soft at both ends, for one picture that fades into another.</summary>
    public static double Even(double t) { t = Math.Max(0, Math.Min(1, t)); return t * t * (3 - 2 * t); }
    public static bool May(Control c) { ILively w = c.IsHandleCreated && c.Visible && c.Width > 1 && c.Height > 1 ? c.FindForm() as ILively : null; return w != null && w.Lively; }
}

/// <summary>Beats with the screen. An ordinary timer of Windows misses every few pictures, and the eye sees that.</summary>
class Pulse : NativeWindow
{
    const int Beat = 0x8001;
    int waits, runs, last;                              // `runs`: the number of the thread that beats, or 0
    public Pulse() { CreateHandle(new CreateParams { Parent = (IntPtr)(-3) }); }
    public void Start()
    {
        if (runs != 0) return;
        int me = ++last; Volatile.Write(ref runs, me); IntPtr to = Handle; new Thread(() => Run(to, me)) { IsBackground = true, Name = "Glide" }.Start();
    }
    void Run(IntPtr to, int me)
    {
        Stopwatch w = Stopwatch.StartNew(); double before = 0;
        while (Volatile.Read(ref runs) == me)
        {
            // Without a picture of the screen to wait for it returns at once.
            if (DwmFlush() != 0 || w.Elapsed.TotalMilliseconds - before < 3) Thread.Sleep(10);
            before = w.Elapsed.TotalMilliseconds;
            // Never more than one beat waits, so that a slow moment is not followed by many at once.
            if (Interlocked.Exchange(ref waits, 1) == 0 && !PostMessage(to, Beat, IntPtr.Zero, IntPtr.Zero)) return;
        }
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg != Beat) { base.WndProc(ref m); return; }
        Interlocked.Exchange(ref waits, 0);
        if (Glide.Count > 0) Glide.Next();
        if (Glide.Count == 0) Volatile.Write(ref runs, 0);
    }
    [DllImport("dwmapi.dll")] static extern int DwmFlush();
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int what, IntPtr a, IntPtr b);
}

/// <summary>Lets the old look of a control melt into the new one.</summary>
class Melt : IDisposable
{
    internal const double Time = .18;
    readonly Control c;
    Bitmap old;
    double since;
    bool runs;
    readonly PaintEventHandler paint;
    /// <summary>`paint`: how a control with others on it draws only itself.</summary>
    public Melt(Control c, PaintEventHandler paint = null) { this.c = c; this.paint = paint; }
    /// <summary>Call this just before the look changes.</summary>
    public void From()
    {
        if (!Glide.May(c)) return;
        Bitmap b = new Bitmap(c.Width, c.Height, PixelFormat.Format32bppPArgb); Rectangle all = new Rectangle(0, 0, b.Width, b.Height); if (paint == null) c.DrawToBitmap(b, all); else using (Graphics g = Graphics.FromImage(b)) using (PaintEventArgs e = new PaintEventArgs(g, all)) paint(c, e);
        Dispose(); old = b; since = Glide.Clock();
        if (!runs) { runs = true; Glide.Run(Step); }
    }
    bool Step()
    {
        if (old != null && (c.IsDisposed || Glide.Clock() - since >= Time)) Dispose();
        if (!c.IsDisposed) c.Invalidate();
        return runs = old != null;
    }
    /// <summary>Draws what is left of the old look over the new one.</summary>
    public void Over(Graphics g)
    {
        if (old == null) return;
        float left = (float)(1 - Glide.Ease((Glide.Clock() - since) / Time)); if (left <= 0 || old.Width != c.Width || old.Height != c.Height) return;
        g.CompositingMode = CompositingMode.SourceOver; g.PixelOffsetMode = PixelOffsetMode.None; g.InterpolationMode = InterpolationMode.NearestNeighbor;
        using (ImageAttributes a = new ImageAttributes()) { a.SetColorMatrix(new ColorMatrix { Matrix33 = left }); g.DrawImage(old, new Rectangle(0, 0, old.Width, old.Height), 0, 0, old.Width, old.Height, GraphicsUnit.Pixel, a); }
    }
    public void Dispose() { if (old != null) { old.Dispose(); old = null; } }
}

/// <summary>A picture in the memory of Windows, which can be copied and mixed quickly.</summary>
class Sheet : IDisposable
{
    public readonly int Width, Height;
    public IntPtr Dc { get; private set; }
    readonly IntPtr bits, before;
    Sheet(int width, int height, Func<IntPtr, IntPtr> make) { Width = width; Height = height; IntPtr screen = GetDC(IntPtr.Zero); Dc = CreateCompatibleDC(screen); bits = make(screen); before = SelectObject(Dc, bits); ReleaseDC(IntPtr.Zero, screen); }
    public Sheet(int width, int height) : this(width, height, screen => CreateCompatibleBitmap(screen, width, height)) { }
    /// <summary>What a window shows now, with everything in it. Other windows above it are not in the picture.</summary>
    public static Sheet Of(Form f)
    {
        const int Own = 2;                               // a fresh device context, which does not leave out the controls
        Sheet s = new Sheet(f.Width, f.Height); IntPtr dc = GetDCEx(f.Handle, IntPtr.Zero, Own);
        BitBlt(s.Dc, 0, 0, s.Width, s.Height, dc, 0, 0, 0xCC0020); ReleaseDC(f.Handle, dc); return s;
    }
    public void Fill(Color c) { using (Graphics g = Graphics.FromHdc(Dc)) g.Clear(c); }
    /// <summary>`alpha`: how much of the other picture is mixed in, 255 for all of it.</summary>
    public void Take(Sheet from, int x, int alpha)
    {
        // Only what both have: AlphaBlend refuses places outside of its source.
        int left = Math.Max(0, x), right = Math.Min(Width, x + from.Width), high = Math.Min(Height, from.Height); if (right <= left || alpha <= 0) return;
        AlphaBlend(Dc, left, 0, right - left, high, from.Dc, left - x, 0, right - left, high, new Blend { Alpha = (byte)Math.Min(255, alpha) });
    }
    public void Dispose() { if (Dc == IntPtr.Zero) return; SelectObject(Dc, before); DeleteObject(bits); DeleteDC(Dc); Dc = IntPtr.Zero; }

    [StructLayout(LayoutKind.Sequential, Pack = 1)] internal struct Blend { public byte Op, Flags, Alpha, Format; }
    [DllImport("user32.dll")] static extern IntPtr GetDCEx(IntPtr h, IntPtr clip, int how);
    [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr to, int x, int y, int w, int h, IntPtr from, int fx, int fy, int how);
    [DllImport("msimg32.dll")] static extern bool AlphaBlend(IntPtr to, int x, int y, int w, int h, IntPtr from, int fx, int fy, int fw, int fh, Blend how);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleBitmap(IntPtr dc, int w, int h);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr what);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr what);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
}

/// <summary>A picture of the window that lies over it for a moment. The mouse and the focus go through it, and Windows itself mixes it with what is below.</summary>
class Phantom : NativeWindow, IDisposable
{
    /// <summary>Where it was last, and how much of it could be seen.</summary>
    public Rectangle At { get; private set; }
    public int Alpha { get; private set; }
    public Phantom(Form owner)
    {
        const int Layered = 0x80000, Through = 0x20, Tool = 0x80, NoFocus = 0x8000000, OnTop = 8, Popup = unchecked((int)0x80000000);
        CreateHandle(new CreateParams { Parent = owner.Handle, Style = Popup, ExStyle = Layered | Through | Tool | NoFocus | (owner.TopMost ? OnTop : 0) });
    }
    /// <summary>Shows the part of the picture that begins at `x`.</summary>
    public void Show(Sheet s, int x, Rectangle at, int alpha)
    {
        bool first = At.IsEmpty; At = at; Alpha = Math.Max(0, Math.Min(255, alpha));
        Spot to = new Spot { X = at.X, Y = at.Y }, size = new Spot { X = at.Width, Y = at.Height }, from = new Spot { X = x }; Sheet.Blend how = new Sheet.Blend { Alpha = (byte)Alpha };
        UpdateLayeredWindow(Handle, IntPtr.Zero, ref to, ref size, s.Dc, ref from, 0, ref how, 2);
        if (first) ShowWindow(Handle, 4);
    }
    public void Dispose() { if (Handle != IntPtr.Zero) DestroyHandle(); }
    [StructLayout(LayoutKind.Sequential)] struct Spot { public int X, Y; }
    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr screen, ref Spot to, ref Spot size, IntPtr dc, ref Spot from, int key, ref Sheet.Blend how, int flags);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int how);
}
