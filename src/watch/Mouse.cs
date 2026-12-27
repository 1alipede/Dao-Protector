using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;

namespace Cultivation
{
    /// <summary>One right-click in the game, so that Roblox does not close it for being idle. A left click could press a button there, so that comes only on Physique or Qi in the toolbar.</summary>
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
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int what, out Box r, int size);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int what);
        [DllImport("user32.dll")] static extern bool GetClipCursor(out Box r);
        [DllImport("user32.dll")] static extern void keybd_event(byte key, byte scan, uint what, UIntPtr extra);
        [DllImport("user32.dll")] static extern void mouse_event(uint what, int x, int y, uint data, UIntPtr extra);

        [StructLayout(LayoutKind.Sequential)] struct Placement { public int Size, Flags, Show; public Point Min, Max; public Box Normal; }
        [DllImport("user32.dll")] static extern bool GetWindowPlacement(IntPtr h, ref Placement p);
        [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int how);
        [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint how, uint ms, out IntPtr answer);

        delegate bool Each(IntPtr h, IntPtr with);
        [DllImport("user32.dll")] static extern bool EnumWindows(Each each, IntPtr with);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int what);
        [DllImport("user32.dll", EntryPoint = "GetWindowThreadProcessId")] static extern uint ProcessOf(IntPtr h, out int process);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int high, uint how);

        /// <summary>If the window of this program stays on top. Asked before it goes there again.</summary>
        public static Func<bool> Pinned = () => true;
        static bool OnTop(IntPtr h) { return (GetWindowLong(h, -20) & 8) != 0; }
        /// <summary>A window of this program that stays on top would cover the buttons of the game, so it goes behind the game for a moment. Gives those windows.</summary>
        static List<IntPtr> Aside(IntPtr game)
        {
            List<IntPtr> mine = new List<IntPtr>(); int me; using (Process p = Process.GetCurrentProcess()) me = p.Id;
            EnumWindows((h, _) => { int of; ProcessOf(h, out of); if (of == me && h != game && IsWindowVisible(h) && OnTop(h)) mine.Add(h); return true; }, IntPtr.Zero);
            // Same size, same place, without the focus, and without waiting for the thread of that window.
            foreach (IntPtr h in mine) SetWindowPos(h, game, 0, 0, 0, 0, 0x4013);
            for (int n = 0; n < 30 && mine.Exists(OnTop); n++) Thread.Sleep(10);
            return mine;
        }

        static uint Still() { LastInput i = new LastInput { Size = 8 }; return GetLastInputInfo(ref i) ? unchecked((uint)Environment.TickCount - i.Time) : 0; }
        static bool Over(IntPtr h, Point p) { return GetAncestor(WindowFromPoint(p), 2) == h; }

        /// <summary>The window in front, or zero.</summary>
        public static IntPtr InFront() { return GetForegroundWindow(); }
        public static bool CanSee(IntPtr h) { return h != IntPtr.Zero && !IsIconic(h); }

        /// <summary>Someone, or an auto clicker, uses the game right now.</summary>
        public static bool Playing(IntPtr h) { Point p; return CanSee(h) && GetForegroundWindow() == h && Still() < 3000 && GetCursorPos(out p) && Over(h, p); }

        /// <summary>W, A, S or D is down in the game, without Ctrl, Alt or a Windows key.</summary>
        public static bool Walks(IntPtr h)
        {
            if (h == IntPtr.Zero || GetForegroundWindow() != h) return false;
            foreach (int key in new[] { 0x11, 0x12, 0x5B, 0x5C }) if (GetAsyncKeyState(key) < 0) return false;
            foreach (int key in new[] { 0x57, 0x41, 0x53, 0x44 }) if (GetAsyncKeyState(key) < 0) return true;
            return false;
        }

        /// <summary>Alt holds the mouse at one point of the game, also the Alt of Alt+Tab. Then no press reaches a button, so it is pressed once more.
        /// `clip`: where the mouse may go now. False when it stays held.</summary>
        internal static bool Loose(Func<Rectangle> clip, Action alt, Action<int> wait)
        {
            Func<bool> held = () => Held(clip());
            // The game takes the mouse a moment after it came to the front.
            for (int n = 0; n < 6 && !held(); n++) wait(50);
            if (!held()) return true;
            // It lets go at its next picture, or a good while later.
            alt(); for (int n = 0; n < 40 && held(); n++) wait(50);
            return !held();
        }
        static bool Held(Rectangle clip) { return clip.Width < 3 && clip.Height < 3; }
        static Rectangle Clip() { Box r; return GetClipCursor(out r) ? Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom) : new Rectangle(0, 0, 9999, 9999); }
        static void Alt() { keybd_event(0xA4, 0x38, 0, UIntPtr.Zero); Thread.Sleep(70); keybd_event(0xA4, 0x38, 2, UIntPtr.Zero); }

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
        public static bool Click(IntPtr h, Func<bool> wanted) { return Do(h, wanted, false, () => Once(h, null, wanted)); }

        /// <summary>The same with the left button at one place of the game, in parts of its window as GameWindow takes it: 0 to 1 from the left and from the top.</summary>
        public static bool Press(IntPtr h, PointF at, Func<bool> wanted) { return Do(h, wanted, true, () => Once(h, at, wanted)); }

        /// <summary>Keeps the game in front for several presses. `work` gets the hands for it. As soon as someone moves the mouse or types, the hands do nothing more.</summary>
        public static bool Stay(IntPtr h, Func<bool> wanted, Func<Bitmap> look, Func<Hands, bool> work)
        {
            return Do(h, wanted, true, () =>
            {
                Point mine; GetCursorPos(out mine); uint mark = Mark();
                Func<bool> alone = () => { Point p; return wanted() && GetForegroundWindow() == h && GetCursorPos(out p) && (p == mine || Held(Clip())) && Mark() == mark; };
                Func<int, bool> rest = ms => { for (; ms > 0; ms -= 50) { if (!alone()) return false; Thread.Sleep(Math.Min(50, ms)); } return alone(); };
                // What this did itself is no sign of the user. Windows counts it a moment later.
                Action did = () => { Thread.Sleep(40); GetCursorPos(out mine); mark = Mark(); };
                return work(new Hands
                {
                    Look = () => alone() ? look() : null, Rest = rest,
                    Press = at => { if (!alone()) return false; bool done = Once(h, at, wanted); did(); return done; },
                    Turn = (at, n) =>
                    {
                        Point p; if (!alone() || !Go(h, at, out p)) return false;
                        for (int k = 0; k < Math.Abs(n); k++) { mouse_event(0x800, 0, 0, n > 0 ? 120u : unchecked((uint)-120), UIntPtr.Zero); Thread.Sleep(15); }
                        did(); return true;
                    }
                });
            });
        }
        /// <summary>When Windows last got a key or a move of the mouse.</summary>
        static uint Mark() { LastInput i = new LastInput { Size = 8 }; return GetLastInputInfo(ref i) ? i.Time : 0; }

        /// <summary>Moves the mouse to this part of the game. False when something else lies there.</summary>
        static bool Go(IntPtr h, PointF at, out Point p)
        {
            Box frame; p = Point.Empty;
            // 9: the window without its shadow, which is what the picture shows.
            if (DwmGetWindowAttribute(h, 9, out frame, 16) != 0) return false;
            p = new Point(frame.Left + (int)((frame.Right - frame.Left) * at.X), frame.Top + (int)((frame.Bottom - frame.Top) * at.Y));
            for (int n = 0; n < 2; n++)
            {
                SetCursorPos(p.X, p.Y);
                // Small real moves, so that Roblox sees the mouse on the button.
                mouse_event(1, 1, 0, 0, UIntPtr.Zero); mouse_event(1, -1, 0, 0, UIntPtr.Zero); Thread.Sleep(120);
                // The game can take the mouse up to a second after it came to the front.
                if (!Held(Clip())) break; if (n > 0 || GetForegroundWindow() != h || !Loose(Clip, Alt, Thread.Sleep)) return false;
            }
            return GetForegroundWindow() == h && Over(h, p);
        }

        /// <summary>One click in the game that is in front. `at`: the left button there, null: the right button somewhere free.</summary>
        static bool Once(IntPtr h, PointF? at, Func<bool> wanted)
        {
            Box r; Point zero = Point.Empty; if (!GetClientRect(h, out r) || !ClientToScreen(h, ref zero)) return false;
            foreach (double x in at != null ? new[] { 0.0 } : new[] { .5, .38, .62, .3, .7 })
            {
                Point p;
                // Never click into anything else, such as a window that stays on top.
                if (at != null) { if (!Go(h, at.Value, out p)) return false; }
                else { p = new Point(zero.X + (int)(r.Right * x), zero.Y + (int)(r.Bottom * .6)); SetCursorPos(p.X, p.Y); Thread.Sleep(40); if (GetForegroundWindow() != h || !Over(h, p)) continue; }
                if (!wanted()) return false;
                bool left = GetSystemMetrics(23) != 0 != (at != null);
                mouse_event(left ? 2u : 8u, 0, 0, 0, UIntPtr.Zero);
                Thread.Sleep(60);
                mouse_event(left ? 4u : 16u, 0, 0, 0, UIntPtr.Zero);
                Thread.Sleep(60);
                return true;
            }
            return false;
        }

        /// <summary>`exact`: it presses certain places, so nothing of this program may cover them.</summary>
        static bool Do(IntPtr h, Func<bool> wanted, bool exact, Func<bool> work)
        {
            Point old = Point.Empty; List<IntPtr> aside = null;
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
                if (exact) aside = Aside(h);
                if (!Front(h) || !GetCursorPos(out old)) return false;
                moved = true;
                if (!Loose(Clip, Alt, Thread.Sleep) || !wanted()) return false;
                done = work();
            }
            finally
            {
                if (moved) SetCursorPos(old.X, old.Y);
                if (aside != null && Pinned()) foreach (IntPtr w in aside) SetWindowPos(w, new IntPtr(-1), 0, 0, 0, 0, 0x4013);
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
