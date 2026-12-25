using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Alchemy
{
    public struct Box { public int X, Y, W, H; }

    /// <summary>The screen, the clock, the Space key and the mouse. The tests put a recording one here, so that they never send real input.</summary>
    public interface IWorld : IDisposable
    {
        /// <summary>Seconds, only going up.</summary>
        double Clock();
        void Sleep(double seconds);
        /// <summary>The inside of the game's window on the screen. False when the game is not the window in front.</summary>
        bool Game(out Box inside);
        /// <summary>A picture of a part of the game, cut to its window. False when nothing is left of it.</summary>
        bool Grab(Box game, int x, int y, int w, int h, Pic to);
        /// <summary>True when the game is in front and nothing covers it at this point of the screen.</summary>
        bool Free(int x, int y);
        /// <summary>Space down or up. Does nothing when it already is.</summary>
        void Key(bool down);
        bool KeyDown { get; }
        bool Mouse(out int x, out int y);
        void MouseTo(int x, int y);
        void Button(bool down);
    }

    /// <summary>Every key press and mouse move goes through here. Only while On, only with the game in front.</summary>
    public class Hands
    {
        readonly IWorld world;
        readonly object gate = new object();
        readonly Timer guard;
        bool on;
        /// <summary>Space is let go after this long even when the player's thread hangs.</summary>
        const int HoldMaxMs = 1200;
        /// <summary>guarded: with the timer above. Tests with a drawn clock go without it.</summary>
        public Hands(IWorld world, bool guarded = false)
        {
            this.world = world;
            if (guarded) guard = new Timer(x => Release(), null, Timeout.Infinite, Timeout.Infinite);
        }

        /// <summary>Setting it to false lets go of Space before it returns. After that nothing is pressed any more, also not by a look that is still running.</summary>
        public bool On { get { return on; } set { lock (gate) { on = value; if (!on) Release(); } } }
        public bool Held { get { return world.KeyDown; } }
        /// <summary>When Space went down.</summary>
        public double Since { get; private set; }

        public bool Hold()
        {
            lock (gate)
            {
                Box g;
                if (!on || !world.Game(out g)) return false;
                if (!world.KeyDown) { Since = world.Clock(); world.Key(true); if (guard != null) guard.Change(HoldMaxMs, Timeout.Infinite); }
                return true;
            }
        }
        public void Release() { lock (gate) { world.Key(false); if (guard != null) guard.Change(Timeout.Infinite, Timeout.Infinite); } }

        /// <summary>One short press. Gives its time, or NaN when it was not allowed.</summary>
        public double Tap()
        {
            Release();
            if (!Hold()) return double.NaN;
            double t = Since;
            try { world.Sleep(.04); } finally { Release(); }
            return t;
        }

        /// <summary>Puts the mouse at a point of the screen, unless it is already within r of it. Never clicks.</summary>
        public bool MouseIn(int x, int y, double r)
        {
            lock (gate)
            {
                if (!on || !world.Free(x, y)) return false;
                int mx, my;
                if (r > 0 && world.Mouse(out mx, out my) && (mx - x) * (double)(mx - x) + (my - y) * (double)(my - y) <= r * r) return true;
                world.MouseTo(x, y);
                return true;
            }
        }

        /// <summary>One left click. False when it was not made: the game is not in front or covered there, or the player moved the mouse meanwhile.</summary>
        public bool Click(int x, int y)
        {
            if (!MouseIn(x, y, 0)) return false;
            world.Sleep(.08);                            // the game needs a moment to see the mouse there
            lock (gate)
            {
                int mx, my;
                if (!on || !world.Free(x, y) || !world.Mouse(out mx, out my) || Math.Abs(mx - x) > 4 || Math.Abs(my - y) > 4) return false;
                world.Button(true);
            }
            try { world.Sleep(.04); } finally { world.Button(false); }
            return true;
        }
    }

    /// <summary>The real screen, keyboard and mouse. Reads only the picture on the screen and sends normal key presses, moves and clicks.</summary>
    public class Desk : IWorld
    {
        const string GameFile = "robloxplayerbeta.exe";
        const ushort SpaceScan = 0x39;

        [StructLayout(LayoutKind.Sequential)] struct Pt { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct Rc { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] struct MouseIn { public int Dx, Dy; public uint Data, Flags, Time; public IntPtr Extra; }
        [StructLayout(LayoutKind.Sequential)] struct KeyIn { public ushort Vk, Scan; public uint Flags, Time; public IntPtr Extra; }
        [StructLayout(LayoutKind.Explicit)] struct Either { [FieldOffset(0)] public MouseIn Mouse; [FieldOffset(0)] public KeyIn Key; }
        [StructLayout(LayoutKind.Sequential)] struct Input { public uint Type; public Either U; }
        [StructLayout(LayoutKind.Sequential)] struct BitmapInfo { public int Size, Width, Height; public short Planes, Bits; public int Compression, SizeImage, Xp, Yp, Used, Important, Colors; }
        [StructLayout(LayoutKind.Sequential)] struct Throttle { public uint Version, Control, State; }
        [DllImport("user32.dll")] static extern uint SendInput(uint count, Input[] what, int size);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out Rc r);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref Pt p);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Pt p);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint which);
        [DllImport("user32.dll")] static extern bool GetCursorPos(out Pt p);
        [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int what);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapInfo info, uint usage, out IntPtr bits, IntPtr section, uint offset);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr what);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr what);
        [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr to, int x, int y, int w, int h, IntPtr from, int fx, int fy, uint how);
        [DllImport("gdi32.dll")] static extern bool GdiFlush();
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, uint flags, StringBuilder name, ref uint size);
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] static extern bool SetProcessInformation(IntPtr h, int what, ref Throttle t, int size);
        [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
        [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);

        readonly object keyGate = new object();
        readonly EventHandler leave;
        bool down, pressed, disposed;
        IntPtr memory, bitmap, before, bits;
        int bw, bh;

        public Desk()
        {
            leave = (s, e) => LetGo();
            AppDomain.CurrentDomain.ProcessExit += leave;
            AppDomain.CurrentDomain.UnhandledException += Crash;
            timeBeginPeriod(1);                          // waits of 1 ms: timing matters here
            // Windows 11 slows programs in the background down, and this one always is while the game is played.
            Throttle t = new Throttle { Version = 1, Control = 1 | 4, State = 0 };
            try { SetProcessInformation(GetCurrentProcess(), 4, ref t, Marshal.SizeOf(typeof(Throttle))); } catch (EntryPointNotFoundException) { }
        }
        void Crash(object sender, UnhandledExceptionEventArgs e) { LetGo(); }
        void LetGo() { Key(false); Button(false); }

        /// <summary>Call it on the thread that takes the pictures.</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            LetGo();
            AppDomain.CurrentDomain.ProcessExit -= leave;
            AppDomain.CurrentDomain.UnhandledException -= Crash;
            FreeBitmap();
            timeEndPeriod(1);
        }

        public double Clock() { return Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency; }
        public void Sleep(double seconds)
        {
            // Thread.Sleep is only right to 1-2 ms: the rest is waited out.
            double end = Clock() + seconds;
            for (double left; (left = end - Clock()) > 0; ) if (left > .003) Thread.Sleep((int)((left - .002) * 1000)); else Thread.SpinWait(50);
        }

        /// <summary>Asked anew each time: Windows gives the number of a closed program to another one.</summary>
        static bool IsGame(IntPtr window)
        {
            uint pid; GetWindowThreadProcessId(window, out pid);
            if (pid == 0) return false;
            IntPtr h = OpenProcess(0x1000, false, pid);
            if (h == IntPtr.Zero) return false;
            StringBuilder name = new StringBuilder(1024); uint size = 1024;
            bool ok = QueryFullProcessImageName(h, 0, name, ref size);
            CloseHandle(h);
            return ok && Path.GetFileName(name.ToString()).ToLowerInvariant() == GameFile;
        }
        public bool Game(out Box b)
        {
            b = new Box();
            IntPtr h = GetForegroundWindow(); Rc r; Pt p = new Pt();
            if (h == IntPtr.Zero || !IsGame(h) || !GetClientRect(h, out r) || !ClientToScreen(h, ref p) || r.Right < 200 || r.Bottom < 150) return false;
            b = new Box { X = p.X, Y = p.Y, W = r.Right, H = r.Bottom };
            return true;
        }
        public bool Free(int x, int y)
        {
            Box g; if (!Game(out g)) return false;
            IntPtr h = WindowFromPoint(new Pt { X = x, Y = y });
            if (h != IntPtr.Zero) h = GetAncestor(h, 2);
            return h != IntPtr.Zero && IsGame(h);
        }

        void FreeBitmap()
        {
            if (memory == IntPtr.Zero) return;
            SelectObject(memory, before); DeleteObject(bitmap); DeleteDC(memory);
            memory = bitmap = IntPtr.Zero; bw = bh = 0;
        }
        public bool Grab(Box g, int x, int y, int w, int h, Pic to)
        {
            x = Math.Max(0, x); y = Math.Max(0, y); w = Math.Min(w, g.W - x); h = Math.Min(h, g.H - y);
            if (w <= 0 || h <= 0) return false;
            IntPtr screen = GetDC(IntPtr.Zero);
            if (screen == IntPtr.Zero) return false;
            try
            {
                if (w > bw || h > bh)
                {
                    int nw = Math.Max(w, bw), nh = Math.Max(h, bh);
                    FreeBitmap();
                    BitmapInfo info = new BitmapInfo { Size = 40, Width = nw, Height = -nh, Planes = 1, Bits = 32 };
                    memory = CreateCompatibleDC(screen);
                    bitmap = CreateDIBSection(memory, ref info, 0, out bits, IntPtr.Zero, 0);
                    if (bitmap == IntPtr.Zero) { DeleteDC(memory); memory = IntPtr.Zero; return false; }
                    before = SelectObject(memory, bitmap);
                    bw = nw; bh = nh;
                }
                if (!BitBlt(memory, 0, 0, w, h, screen, g.X + x, g.Y + y, 0x00CC0020)) return false;
                GdiFlush();
            }
            finally { ReleaseDC(IntPtr.Zero, screen); }
            to.Size(w, h);
            for (int r = 0; r < h; r++) Marshal.Copy(bits + r * bw * 4, to.Px, r * w, w);
            return true;
        }

        /// <summary>False when Windows did not take it, for example while its lock screen is open.</summary>
        static bool Send(Input i) { return SendInput(1, new[] { i }, Marshal.SizeOf(typeof(Input))) == 1; }
        /// <summary>What really presses. The tests put a recording one here.</summary>
        internal Func<bool, bool> SendKey = d => Send(new Input { Type = 1, U = new Either { Key = new KeyIn { Scan = SpaceScan, Flags = 8u | (d ? 0u : 2u) } } });   // 8: by the place of the key, which the game reads. 2: up.
        internal Func<bool, bool> SendButton = d => { bool swapped = GetSystemMetrics(23) != 0; return MouseEvent(swapped ? (d ? 8u : 16u) : (d ? 2u : 4u), 0); };
        public bool KeyDown { get { return down; } }
        public void Key(bool d)
        {
            lock (keyGate)
            {
                if (d == down || d && disposed) return;
                // Not taken: a release stays due and is sent again with the next look, and a press was no press.
                if (SendKey(d)) down = d;
            }
        }
        static bool MouseEvent(uint flags, int dx) { return Send(new Input { Type = 0, U = new Either { Mouse = new MouseIn { Dx = dx, Flags = flags } } }); }
        public bool Mouse(out int x, out int y) { Pt p; bool ok = GetCursorPos(out p); x = p.X; y = p.Y; return ok; }
        public void MouseTo(int x, int y)
        {
            SetCursorPos(x, y);
            MouseEvent(1, 1); MouseEvent(1, -1);         // small real moves, so that Roblox sees the mouse there
        }
        public void Button(bool d)
        {
            if (d) { if (!disposed) pressed = SendButton(true); }
            else if (pressed) pressed = !SendButton(false);
        }
    }
}
