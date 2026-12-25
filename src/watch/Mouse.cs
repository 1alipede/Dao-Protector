using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;

namespace Cultivation
{
    /// <summary>One right-click in the game, so that Roblox does not close it for being idle. A left click could press a button there.</summary>
    public static class Mouse
    {
        [StructLayout(LayoutKind.Sequential)] struct LastInput { public uint Size, Time; }
        [StructLayout(LayoutKind.Sequential)] struct Box { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        /// <summary>The desktop.</summary>
        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr h);
        [DllImport("user32.dll")] static extern bool AttachThreadInput(uint a, uint b, bool on);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, IntPtr process);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LastInput i);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] static extern bool GetCursorPos(out Point p);
        [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint which);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out Box r);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref Point p);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int what);
        [DllImport("user32.dll")] static extern void mouse_event(uint what, int x, int y, uint data, UIntPtr extra);

        [StructLayout(LayoutKind.Sequential)] struct Placement { public int Size, Flags, Show; public Point Min, Max; public Box Normal; }
        [DllImport("user32.dll")] static extern bool GetWindowPlacement(IntPtr h, ref Placement p);
        [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int how);
        [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint how, uint ms, out IntPtr answer);

        static uint Still() { LastInput i = new LastInput { Size = 8 }; return GetLastInputInfo(ref i) ? unchecked((uint)Environment.TickCount - i.Time) : 0; }
        static bool Over(IntPtr h, Point p) { return GetAncestor(WindowFromPoint(p), 2) == h; }

        /// <summary>The window in front, or zero.</summary>
        public static IntPtr InFront() { return GetForegroundWindow(); }
        public static bool CanSee(IntPtr h) { return h != IntPtr.Zero && !IsIconic(h); }

        /// <summary>Someone, or an auto clicker, uses the game right now.</summary>
        public static bool Playing(IntPtr h) { Point p; return CanSee(h) && GetForegroundWindow() == h && Still() < 3000 && GetCursorPos(out p) && Over(h, p); }

        /// <summary>Nobody types, drags or moves the mouse at this moment.</summary>
        public static bool Quiet()
        {
            // Mouse buttons, Shift, Ctrl, Alt and the Windows keys.
            foreach (int key in new[] { 1, 2, 4, 0x10, 0x11, 0x12, 0x5B, 0x5C }) if (GetAsyncKeyState(key) < 0) return false;
            return Still() >= 2000;
        }

        static bool Front(IntPtr h)
        {
            for (int n = 0; n < 3; n++)
            {
                IntPtr now = GetForegroundWindow();
                if (now == h) return true;
                // Windows lets only the program in front give its place away, so join it for a moment.
                uint me = GetCurrentThreadId(), other = now == IntPtr.Zero ? 0 : GetWindowThreadProcessId(now, IntPtr.Zero);
                bool joined = other != 0 && other != me && AttachThreadInput(me, other, true);
                try { BringWindowToTop(h); SetForegroundWindow(h); }
                finally { if (joined) AttachThreadInput(me, other, false); }
                for (int k = 0; k < 15; k++) { if (GetForegroundWindow() == h) return true; Thread.Sleep(10); }
            }
            return false;
        }

        /// <summary>Opens a minimized game and waits until it answers. False when it does not.</summary>
        static bool Open(IntPtr h, bool large)
        {
            // 9: the way it was, also maximized. 4: open, but without the focus.
            ShowWindowAsync(h, large ? 9 : 4);
            for (int n = 0; n < 100; n++)
            {
                Box r; IntPtr answer;
                Thread.Sleep(20);
                if (IsIconic(h) || !GetClientRect(h, out r) || r.Right <= 0 || r.Bottom <= 0 || SendMessageTimeout(h, 0, IntPtr.Zero, IntPtr.Zero, 2, 500, out answer) == IntPtr.Zero) continue;
                // Windows still moves it into its place for a moment.
                Thread.Sleep(250);
                return !IsIconic(h);
            }
            return false;
        }

        /// <summary>Clicks, then puts the mouse and the window in front back. A minimized game is opened for this and minimized again.
        /// False when it was not safe to click. `wanted`: asked again right before the click.</summary>
        public static bool Click(IntPtr h, Func<bool> wanted)
        {
            Box r; Point old = Point.Empty, zero = Point.Empty;
            if (h == IntPtr.Zero || !wanted()) return false;
            IntPtr before = GetForegroundWindow();
            bool done = false, moved = false, opened = false;
            try
            {
                if (IsIconic(h))
                {
                    Placement p = new Placement { Size = 44 };
                    bool large = GetWindowPlacement(h, ref p) && (p.Flags & 2) != 0, ready;
                    opened = true;
                    ready = Open(h, large);
                    // In front without help from here: the user opened it at the same moment, so it stays open.
                    if (!large && before != IntPtr.Zero && before != h && GetForegroundWindow() == h && Still() < 1500) { opened = false; before = h; }
                    if (!ready || !wanted()) return false;
                }
                if (!GetClientRect(h, out r) || !ClientToScreen(h, ref zero) || !Front(h) || !GetCursorPos(out old)) return false;
                moved = true;
                Thread.Sleep(80);
                foreach (double x in new[] { .5, .38, .62, .3, .7 })
                {
                    Point p = new Point(zero.X + (int)(r.Right * x), zero.Y + (int)(r.Bottom * .6));
                    SetCursorPos(p.X, p.Y);
                    Thread.Sleep(40);
                    // Never click into anything else, such as a window that stays on top.
                    if (GetForegroundWindow() != h || !Over(h, p)) continue;
                    if (!wanted()) break;
                    bool swapped = GetSystemMetrics(23) != 0;
                    mouse_event(swapped ? 2u : 8u, 0, 0, 0, UIntPtr.Zero);
                    Thread.Sleep(60);
                    mouse_event(swapped ? 4u : 16u, 0, 0, 0, UIntPtr.Zero);
                    Thread.Sleep(60);
                    done = true;
                    break;
                }
            }
            finally
            {
                if (moved) SetCursorPos(old.X, old.Y);
                // Nothing was in front: then the desktop, because the game must not stay there. It lies below all windows and covers none.
                if (before == IntPtr.Zero) before = GetShellWindow();
                bool other = before != IntPtr.Zero && before != h;
                if (other) Front(before);
                if (opened)
                {
                    // 7: minimized, and the focus stays where it is.
                    ShowWindowAsync(h, 7);
                    for (int n = 0; n < 50 && !IsIconic(h); n++) Thread.Sleep(20);
                    if (other) Front(before);
                }
            }
            return done;
        }
    }
}
