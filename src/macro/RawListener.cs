using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace Macros
{
    /// <summary>Hears the real keyboard and mouse with Raw Input, on a thread of its own.
    /// Raw Input and not a hook: Windows waits for a hook with every key and every mouse move of the whole PC, so a slow moment here would slow the game down.
    /// Of Raw Input this program only gets a copy. It also gives the bare way of the mouse, which turns the camera, and tells real devices from programs.
    /// While another window is in front it is switched off, so keys that are typed there do not even arrive here.</summary>
    public class RawListener : IListener
    {
        [StructLayout(LayoutKind.Sequential)] struct Device { public ushort Page, Usage; public uint Flags; public IntPtr Window; }
        [StructLayout(LayoutKind.Sequential)] struct Msg { public IntPtr Window; public uint What; public IntPtr W, L; public uint Time; public int X, Y; }
        [DllImport("user32.dll")] static extern bool RegisterRawInputDevices(Device[] all, uint count, int size);
        [DllImport("user32.dll")] static extern int GetRawInputData(IntPtr input, uint what, IntPtr to, ref int size, int header);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowEx(uint ex, string kind, string name, uint style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr module, IntPtr extra);
        [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool PeekMessage(out Msg m, IntPtr h, uint from, uint to, uint remove);
        [DllImport("user32.dll")] static extern IntPtr DispatchMessage(ref Msg m);
        [DllImport("user32.dll")] static extern uint MsgWaitForMultipleObjects(uint count, IntPtr handles, bool all, uint ms, uint what);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int what);

        const int TickMs = 10, Header = 24, Room = 256;
        /// <summary>Windows knows only one listener for each program, so a new one waits until the old one is gone.</summary>
        static readonly object turn = new object();
        volatile bool quit, on;
        Action<Heard> heard;
        /// <summary>True while Windows sends the input here.</summary>
        public bool On { get { return on; } }

        public void Start(Action<Heard> heard, Func<bool> tick, Action failed)
        {
            this.heard = heard;
            new Thread(() =>
            {
                try { lock (turn) Run(tick); }
                catch (Exception) { if (!quit) failed(); }
            }) { IsBackground = true, Name = "Macro listener" }.Start();
        }
        public void Stop() { quit = true; }

        void Run(Func<bool> tick)
        {
            IntPtr window = IntPtr.Zero, buffer = Marshal.AllocHGlobal(Room);
            try
            {
                // -3: a window that only gets messages. Nobody can see it.
                window = CreateWindowEx(0, "STATIC", null, 0, 0, 0, 0, 0, new IntPtr(-3), IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
                if (window == IntPtr.Zero) throw new InvalidOperationException();
                for (int last = Environment.TickCount - TickMs; !quit; )
                {
                    Msg m;
                    if (unchecked(Environment.TickCount - last) >= TickMs) { last = Environment.TickCount; Listen(tick() && !quit, window); }
                    if (!PeekMessage(out m, IntPtr.Zero, 0, 0, 1)) { MsgWaitForMultipleObjects(0, IntPtr.Zero, false, TickMs, 0x4FF); continue; }
                    if (m.What == 0xFF && on) Read(m.L, buffer, Math.Max(0, unchecked(Environment.TickCount - (int)m.Time)) / 1000.0);
                    DispatchMessage(ref m);
                }
            }
            finally
            {
                try { Listen(false, window); } catch (InvalidOperationException) { }
                if (window != IntPtr.Zero) DestroyWindow(window);
                Marshal.FreeHGlobal(buffer);
            }
        }

        void Listen(bool yes, IntPtr window)
        {
            if (yes == on) return;
            // 0x100: although the window is not in front, which this program never is while the game is played. 1: no longer.
            uint flags = yes ? 0x100u : 1u; if (!yes) window = IntPtr.Zero;
            Device[] both = { new Device { Page = 1, Usage = 2, Flags = flags, Window = window }, new Device { Page = 1, Usage = 6, Flags = flags, Window = window } };   // mouse and keyboard
            on = false;
            if (!RegisterRawInputDevices(both, 2, Marshal.SizeOf(typeof(Device)))) throw new InvalidOperationException();
            on = yes;
        }

        void Read(IntPtr input, IntPtr b, double age)
        {
            int size = Room;
            if (GetRawInputData(input, 0x10000003, b, ref size, Header) <= Header) return;
            Heard h = new Heard { Age = age, Injected = Marshal.ReadIntPtr(b, 8) == IntPtr.Zero };       // no device: SendInput of some program
            if (Marshal.ReadInt32(b) == 1)
            {
                int flags = Marshal.ReadInt16(b, Header + 2);
                h.Code = Marshal.ReadInt16(b, Header) & 0xFF | ((flags & 2) != 0 ? 0xE000 : (flags & 4) != 0 ? 0xE100 : 0);
                h.Vk = Marshal.ReadInt16(b, Header + 6) & 0xFFFF;
                if (h.Vk >= 0xFF) return;                // the second half of a key that sends two
                h.Do = (flags & 1) != 0 ? Do.Up : Do.Down;
                heard(h);
                return;
            }
            if (Marshal.ReadInt32(b) != 0) return;
            int buttons = Marshal.ReadInt16(b, Header + 4) & 0xFFFF; bool places = (Marshal.ReadInt16(b, Header) & 1) != 0;
            int dx = Marshal.ReadInt32(b, Header + 12), dy = Marshal.ReadInt32(b, Header + 16);
            // A graphics tablet or a remote desktop sends places and no way, so only the pointer counts there.
            if (dx != 0 || dy != 0 || places) { h.Do = Do.Turn; h.X = places ? 0 : dx; h.Y = places ? 0 : dy; heard(h); }
            h.X = h.Y = 0;
            for (int n = 0; n < 5; n++)
                for (int up = 0; up < 2; up++)
                {
                    if ((buttons & 1 << 2 * n + up) == 0) continue;
                    h.Do = up == 1 ? Do.Release : Do.Press;
                    h.Code = n < 2 && GetSystemMetrics(23) != 0 ? 1 - n : n;       // left and right may be swapped in Windows
                    heard(h);
                }
            if ((buttons & 0x400) != 0) { h.Do = Do.Wheel; h.Code = Marshal.ReadInt16(b, Header + 6); heard(h); }
        }
    }
}
