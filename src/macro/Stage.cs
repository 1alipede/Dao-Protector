using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Alchemy;

namespace Macros
{
    /// <summary>The game's window, the clock, and what really presses. The tests put a recording one here, so that they never send real input.</summary>
    public interface IStage : IDisposable
    {
        /// <summary>Seconds, only going up.</summary>
        double Clock();
        /// <summary>exact: to a fraction of a millisecond, which costs some processor time.</summary>
        void Rest(double seconds, bool exact);
        /// <summary>True while a window of the game is in front, with the inside of it on the screen.</summary>
        bool Front(out Box inside);
        /// <summary>True while the game has a window at all.</summary>
        bool Open();
        /// <summary>True when the game is in front and no other window covers it at this point of the screen.</summary>
        bool Free(int x, int y);
        bool Cursor(out int x, out int y);
        /// <summary>The keys that are down at this moment, as Windows numbers them.</summary>
        int[] Held();
        /// <summary>True while Windows counts this key or button as down.</summary>
        bool IsDown(Act a);
        /// <summary>True while the window in front belongs to a program that runs as administrator. Windows says that it took a release then, but drops it.</summary>
        bool Blocked();
        /// <summary>Sends one input. X and Y are points of the screen here, or the way of a Turn. there: puts the pointer at X, Y first, in one piece with the press, so that nothing can come between. False when Windows did not take it.</summary>
        bool Send(Act a, bool there);
    }

    /// <summary>A stage on which the game is not in front while Anti AFK visits it, whatever the screen shows.</summary>
    class Unvisited : IStage
    {
        readonly IStage inner; readonly Func<bool> visited;
        public Unvisited(IStage inner, Func<bool> visited) { this.inner = inner; this.visited = visited; }
        bool Visited { get { try { return visited(); } catch (Exception) { return false; } } }

        public bool Front(out Box inside) { return inner.Front(out inside) && !Visited; }
        public bool Free(int x, int y) { return inner.Free(x, y) && !Visited; }
        public double Clock() { return inner.Clock(); }
        public void Rest(double seconds, bool exact) { inner.Rest(seconds, exact); }
        public bool Open() { return inner.Open(); }
        public bool Cursor(out int x, out int y) { return inner.Cursor(out x, out y); }
        public int[] Held() { return inner.Held(); }
        public bool IsDown(Act a) { return inner.IsDown(a); }
        public bool Blocked() { return inner.Blocked(); }
        public bool Send(Act a, bool there) { return inner.Send(a, there); }
        public void Dispose() { inner.Dispose(); }
    }

    /// <summary>One input of the user, as it came in.</summary>
    public struct Heard
    {
        /// <summary>Down, Up, Press, Release, Wheel, or Turn for any way that the mouse moved.</summary>
        public Do Do;
        /// <summary>As in Act.</summary>
        public int Code;
        /// <summary>The number that Windows gives the key.</summary>
        public int Vk;
        public int X, Y;
        /// <summary>A program sent it, not a keyboard or a mouse.</summary>
        public bool Injected;
        /// <summary>How many seconds ago it happened.</summary>
        public double Age;
    }

    /// <summary>Hears the keyboard and the mouse, only between Start and Stop.</summary>
    public interface IListener
    {
        /// <summary>All three are called on the listener's own thread. tick: about 100 times a second. It says whether the game is in front, and only then the listener listens at all.</summary>
        void Start(Action<Heard> heard, Func<bool> tick, Action failed);
        /// <summary>Returns at once.</summary>
        void Stop();
    }

    /// <summary>The real screen, keyboard and mouse. Sends normal key presses, moves and clicks, only to the window in front.</summary>
    public class Desktop : IStage
    {
        [StructLayout(LayoutKind.Sequential)] struct Pt { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct Rc { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] struct MouseIn { public int Dx, Dy, Data; public uint Flags, Time; public IntPtr Extra; }
        [StructLayout(LayoutKind.Sequential)] struct KeyIn { public ushort Vk, Scan; public uint Flags, Time; public IntPtr Extra; }
        [StructLayout(LayoutKind.Explicit)] struct Either { [FieldOffset(0)] public MouseIn Mouse; [FieldOffset(0)] public KeyIn Key; }
        [StructLayout(LayoutKind.Sequential)] struct Input { public uint Type; public Either U; }
        [StructLayout(LayoutKind.Sequential)] struct Throttle { public uint Version, Control, State; }
        delegate bool Each(IntPtr h, IntPtr l);
        [DllImport("user32.dll")] static extern uint SendInput(uint count, Input[] what, int size);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out Rc r);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref Pt p);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Pt p);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint which);
        [DllImport("user32.dll")] static extern bool GetCursorPos(out Pt p);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int what);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code, uint what);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool EnumWindows(Each each, IntPtr l);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, uint flags, StringBuilder name, ref uint size);
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] static extern bool SetProcessInformation(IntPtr h, int what, ref Throttle t, int size);
        [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
        [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);

        readonly string file;
        bool disposed;

        /// <summary>process: the name of the game's program, without ".exe".</summary>
        public Desktop(string process)
        {
            file = process + ".exe";
            timeBeginPeriod(1);                          // waits of 1 ms: timing matters here
            // Windows 11 slows programs in the background down, and this one always is while the game is played.
            Throttle t = new Throttle { Version = 1, Control = 1 | 4, State = 0 };
            try { SetProcessInformation(GetCurrentProcess(), 4, ref t, Marshal.SizeOf(typeof(Throttle))); } catch (EntryPointNotFoundException) { }
        }
        public void Dispose() { if (!disposed) { disposed = true; timeEndPeriod(1); } }

        public double Clock() { return Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency; }
        public void Rest(double seconds, bool exact)
        {
            if (!exact) { Thread.Sleep(Math.Max(1, (int)(seconds * 1000))); return; }
            // Thread.Sleep is only right to 1-2 ms: the rest is waited out.
            double end = Clock() + seconds;
            for (double left; (left = end - Clock()) > 0; ) if (left > .003) Thread.Sleep((int)((left - .002) * 1000)); else Thread.SpinWait(50);
        }

        /// <summary>Asked anew each time: Windows gives the number of a closed program to another one.</summary>
        bool IsGame(IntPtr window)
        {
            uint pid; GetWindowThreadProcessId(window, out pid);
            IntPtr h = pid == 0 ? IntPtr.Zero : OpenProcess(0x1000, false, pid);
            if (h == IntPtr.Zero) return false;
            StringBuilder name = new StringBuilder(1024); uint size = 1024;
            bool ok = QueryFullProcessImageName(h, 0, name, ref size);
            CloseHandle(h);
            return ok && string.Equals(Path.GetFileName(name.ToString()), file, StringComparison.OrdinalIgnoreCase);
        }
        public bool Front(out Box b)
        {
            b = new Box();
            IntPtr h = GetForegroundWindow(); Rc r; Pt p = new Pt();
            if (h == IntPtr.Zero || !IsGame(h) || !GetClientRect(h, out r) || !ClientToScreen(h, ref p) || r.Right < 200 || r.Bottom < 150) return false;
            b = new Box { X = p.X, Y = p.Y, W = r.Right, H = r.Bottom };
            return true;
        }
        public bool Open()
        {
            bool found = false;
            // A closed Roblox can stay in the background without a window. A minimized window still counts as visible.
            EnumWindows((h, l) => !(found = IsWindowVisible(h) && IsGame(h)), IntPtr.Zero);
            return found;
        }
        public bool Free(int x, int y)
        {
            Box g; Pt p = new Pt { X = x, Y = y };
            if (!Front(out g) || x < g.X || y < g.Y || x >= g.X + g.W || y >= g.Y + g.H) return false;
            IntPtr h = WindowFromPoint(p);
            return h != IntPtr.Zero && GetAncestor(h, 2) == GetForegroundWindow();
        }
        public bool Cursor(out int x, out int y) { Pt p; bool ok = GetCursorPos(out p); x = p.X; y = p.Y; return ok; }
        public int[] Held()
        {
            List<int> down = new List<int>();
            for (int k = 1; k < 255; k++) if (GetAsyncKeyState(k) < 0) down.Add(k);
            return down.ToArray();
        }

        /// <summary>What the keys of the number block are called while Num Lock is on, from 7 on.</summary>
        static readonly int[] numbers = { 0x67, 0x68, 0x69, 0, 0x64, 0x65, 0x66, 0, 0x61, 0x62, 0x63, 0x60, 0x6E };
        public bool IsDown(Act a)
        {
            if (!a.IsKey) return GetAsyncKeyState(new[] { 1, 2, 4, 5, 6 }[Finger(a.Code)]) < 0;
            return GetAsyncKeyState((int)MapVirtualKey((uint)a.Code, 3)) < 0 || a.Code >= 0x47 && a.Code <= 0x53 && GetAsyncKeyState(numbers[a.Code - 0x47]) < 0;
        }
        public bool Blocked()
        {
            IntPtr h = GetForegroundWindow(); uint pid;
            if (h == IntPtr.Zero) return true;           // the lock screen, or a window is just changing
            if (IsGame(h)) return false;
            // The same rule that drops the input also keeps this program from opening such a process.
            GetWindowThreadProcessId(h, out pid);
            IntPtr p = OpenProcess(0x400, false, pid);
            if (p == IntPtr.Zero) return true;
            CloseHandle(p);
            return false;
        }
        /// <summary>Left and right may be swapped in Windows. The button that the finger is on.</summary>
        static int Finger(int button) { return button < 2 && GetSystemMetrics(23) != 0 ? 1 - button : button; }

        public bool Send(Act a, bool there)
        {
            if (a.IsKey) return Send(new Input { Type = 1, U = new Either { Key = new KeyIn { Scan = (ushort)(a.Code & 0xFF), Flags = 8u | (a.Code > 0xFF ? 1u : 0) | (a.Do == Do.Up ? 2u : 0) } } });   // 8: by the place of the key, which the game reads
            Input move = Mouse(0x8000 | 0x4000 | 1, 0), press;       // to a place, counted over all screens together
            move.U.Mouse.Dx = Whole(a.X, 76, 78); move.U.Mouse.Dy = Whole(a.Y, 77, 79);
            if (a.Do == Do.Move) return Send(move);
            if (a.Do == Do.Turn) { press = Mouse(1, 0); press.U.Mouse.Dx = a.X; press.U.Mouse.Dy = a.Y; return Send(press); }
            if (a.Do == Do.Wheel) press = Mouse(0x800, a.Code);
            else
            {
                int b = Finger(a.Code); bool up = a.Do == Do.Release;
                press = b > 2 ? Mouse(up ? 0x100u : 0x80u, b - 2) : Mouse((up ? 4u : 2u) << 2 * b, 0);
            }
            return there ? Send(move, press) : Send(press);
        }
        static Input Mouse(uint flags, int data) { return new Input { U = new Either { Mouse = new MouseIn { Flags = flags, Data = data } } }; }
        /// <summary>Windows wants a place as a part of 65536. The middle of the pixel, so that rounding never lands on the next one.</summary>
        static int Whole(int at, int first, int size) { return (int)((at - GetSystemMetrics(first) + .5) * 65536 / GetSystemMetrics(size)); }
        static bool Send(params Input[] what) { return SendInput((uint)what.Length, what, Marshal.SizeOf(typeof(Input))) == what.Length; }
    }
}
