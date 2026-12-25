using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Alchemy;

namespace Macros
{
    /// <summary>Key combinations that belong to the app or to Windows, never to a macro.</summary>
    static class Combos
    {
        /// <summary>They leave the game or close it.</summary>
        static readonly Keys[] windows = { Keys.Alt | Keys.Tab, Keys.Alt | Keys.Escape, Keys.Control | Keys.Escape, Keys.Alt | Keys.F4, Keys.Alt | Keys.Space };
        [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code, uint what);

        public static Keys Mod(int code)
        {
            switch (code) { case 0x1D: case 0xE01D: return Keys.Control; case 0x38: case 0xE038: return Keys.Alt; case 0x2A: case 0x36: return Keys.Shift; default: return Keys.None; }
        }
        static bool Is(Keys k, int code, int vk)
        {
            k &= Keys.KeyCode;
            if (k == Keys.None) return false;
            // Windows leaves out the flag of the arrows and their neighbors.
            int own = (int)MapVirtualKey((uint)k, 4);
            if (k >= Keys.PageUp && k <= Keys.Down || k == Keys.Insert || k == Keys.Delete) own |= 0xE000;
            return (int)k == vk || own == code;
        }
        /// <summary>The combination that is complete now, or None. Extra Ctrl, Alt and Shift do not save a key.</summary>
        public static Keys Hit(Keys[] own, int code, int vk, Keys mods)
        {
            foreach (Keys[] all in new[] { own, windows })
                foreach (Keys k in all)
                    if (Is(k, code, vk) && (k & Keys.Modifiers & ~mods) == 0) return k;
            return Keys.None;
        }
        /// <summary>Ctrl, Alt and Shift as far as some combination needs them.</summary>
        public static Keys Mods(Keys[] own)
        {
            Keys m = Keys.None;
            foreach (Keys[] all in new[] { own, windows }) foreach (Keys k in all) m |= k & Keys.Modifiers;
            return m;
        }
        /// <summary>The inputs without the main keys of all combinations. The hotkeys may have changed since the recording, and a file may come from somebody else.</summary>
        public static List<Act> Without(List<Act> acts, Keys[] own)
        {
            // Sets, and each question only once: a file can hold the same key 120,000 times.
            List<Act> left = new List<Act>(acts.Count); HashSet<int> mods = new HashSet<int>(), skip = new HashSet<int>(); Dictionary<long, bool> asked = new Dictionary<long, bool>();
            foreach (Act a in acts)
            {
                if (a.Do == Do.Down)
                {
                    Keys m = Keys.None; foreach (int c in mods) m |= Mod(c);
                    bool hit; long key = (long)(uint)m << 20 | (uint)a.Code;
                    if (!asked.TryGetValue(key, out hit)) asked[key] = hit = Hit(own, a.Code, 0, m) != Keys.None;
                    if (hit) { skip.Add(a.Code); continue; }
                    if (Mod(a.Code) != Keys.None) mods.Add(a.Code);
                }
                else if (a.Do == Do.Up) { if (skip.Remove(a.Code)) continue; mods.Remove(a.Code); }
                left.Add(a);
            }
            return left;
        }
    }

    /// <summary>Tells when the game has been without a window for a second. Looking for one takes a while, so it looks only twice a second.</summary>
    class Gone
    {
        double next, since = double.NaN;
        public void Back() { next = 0; since = double.NaN; }
        public bool Now(IStage stage, double now)
        {
            if (now < next) return false;
            next = now + .5;
            if (stage.Open()) since = double.NaN; else if (double.IsNaN(since)) since = now;
            return now - since >= 1;                     // never true for NaN
        }
    }

    /// <summary>Turns what the user does in the game into a macro. Nothing that belongs to another window gets in here.</summary>
    public class Recorder
    {
        /// <summary>Seconds. Moves: 100 a second are smooth, and the file stays small.</summary>
        const double Every = .0095, Settle = .05, TooOld = .25;
        /// <summary>The Windows keys. Their places on the keyboard have the same numbers.</summary>
        const int LWin = 0x5B, RWin = 0x5C;

        readonly IStage stage; readonly Func<Keys[]> own;
        readonly Track track = new Track();
        readonly List<Act> held = new List<Act>();
        /// <summary>Keys that are down but do not count until they were let go: as Windows numbers them when they were down before, and by their place otherwise.</summary>
        readonly HashSet<int> before = new HashSet<int>(), ignored = new HashSet<int>();
        readonly Gone gone = new Gone();
        Box game;
        bool front, moved;
        double total, since, lastMove;
        int dx, dy, pointerX = int.MinValue, pointerY, placeX, placeY;

        public Recorder(IStage stage, Func<Keys[]> own) { this.stage = stage; this.own = own; }

        public bool Waiting { get { return !front; } }
        public int Inputs { get; private set; }
        public int Milliseconds { get; private set; }
        /// <summary>A click or a key came from no real device while the game was in front.</summary>
        public bool SawInjected { get; private set; }
        /// <summary>The game has no window any more.</summary>
        public bool Closed { get; private set; }
        public bool TooLong { get { return Milliseconds >= Track.MaxMs; } }
        public bool TooMany { get { return track.Acts.Count >= Track.MaxActs; } }

        // ------------------------------------------------------------ which window is in front
        /// <summary>True while the game is in front. Notices the change by itself.</summary>
        bool Look(double now)
        {
            Box b;
            bool is_ = stage.Front(out b);
            if (is_) game = b;
            if (is_ && !front)
            {
                front = true; since = now; gone.Back();
                if (track.W == 0) { track.W = Math.Min(b.W, 16384); track.H = Math.Min(b.H, 16384); }
                // What is down now was pressed for the other window, for example Alt+Tab.
                before.Clear(); ignored.Clear();
                foreach (int k in stage.Held()) before.Add(k);
                if (stage.Cursor(out pointerX, out pointerY) && stage.Free(pointerX, pointerY)) Add(Place(new Act { Do = Do.Move }), now);
            }
            else if (!is_ && front) { LetGo(now); total += now - since; front = false; moved = false; dx = dy = 0; }
            Count(now);
            return front;
        }
        void Count(double now) { Milliseconds = Math.Min(Track.MaxMs, (int)Math.Round((total + (front ? now - since : 0)) * 1000)); }

        public void Tick()
        {
            double now = stage.Clock();
            if (!Look(now)) { if (gone.Now(stage, now)) Closed = true; }
            else if (now - lastMove >= Every) Moves(now);
        }

        public void Hear(Heard h)
        {
            if (h.Do == Do.Turn)
            {
                if (!front || h.Injected) return;
                dx += h.X; dy += h.Y; moved = true;
                double t = stage.Clock();
                if (t - lastMove >= Every) Moves(t);
                return;
            }
            double now = stage.Clock();
            if (!Look(now)) return;
            if (h.Injected) { SawInjected = true; return; }
            // From before the window changed, or so late that nobody knows which window it was for.
            bool stray = h.Age > TooOld || now - h.Age < since + Settle;
            switch (h.Do)
            {
                case Do.Down: if (stray) ignored.Add(h.Code); else KeyDown(h, now); break;
                case Do.Up:
                    before.Remove(h.Vk); ignored.Remove(h.Code);
                    if (Holds(h)) { Moves(now); Release(new Act { Do = Do.Up, Code = h.Code }, now); }
                    break;
                case Do.Press: case Do.Wheel:
                    if (stray || Holds(h)) return;
                    Moves(now);
                    if (!stage.Cursor(out pointerX, out pointerY) || !stage.Free(pointerX, pointerY)) return;        // another window is there, or the frame of this one
                    Act a = Place(new Act { Do = h.Do, Code = h.Code });
                    Add(a, now);
                    if (h.Do == Do.Press) held.Add(a);
                    break;
                case Do.Release:
                    if (!Holds(h)) return;
                    Moves(now); stage.Cursor(out pointerX, out pointerY);
                    Release(Place(new Act { Do = Do.Release, Code = h.Code }), now);
                    break;
            }
        }

        // ------------------------------------------------------------ keys
        void KeyDown(Heard h, double now)
        {
            if (before.Contains(h.Vk) || ignored.Contains(h.Code) || Holds(h)) return;       // Windows repeats a held key
            // Win+D and the like belong to Windows. Without the Windows key, which is never stored, a plain D would be left.
            if (h.Vk == LWin || h.Vk == RWin) TakeBack(Keys.Modifiers, now);
            if (ignored.Contains(0xE000 | LWin) || ignored.Contains(0xE000 | RWin) || before.Contains(LWin) || before.Contains(RWin) || h.Vk == LWin || h.Vk == RWin) { ignored.Add(h.Code); return; }
            Keys mods = Keys.None;
            foreach (Act a in held) if (a.IsKey) mods |= Combos.Mod(a.Code);
            foreach (int c in ignored) mods |= Combos.Mod(c);
            if (before.Contains(0x10)) mods |= Keys.Shift; if (before.Contains(0x11)) mods |= Keys.Control; if (before.Contains(0x12)) mods |= Keys.Alt;
            Keys hit = Combos.Hit(own(), h.Code, h.Vk, mods);
            if (hit != Keys.None) { TakeBack(hit, now); ignored.Add(h.Code); return; }
            if (!Track.KeyAllowed(h.Code)) return;
            Moves(now);
            Act k = new Act { Do = Do.Down, Code = h.Code };
            Add(k, now); held.Add(k);
        }
        /// <summary>The Ctrl, Alt and Shift of a hotkey vanish from the recording. One that was used in the game since then stays, and is let go here.</summary>
        void TakeBack(Keys mods, double now)
        {
            foreach (Act k in held.ToArray())
            {
                if (!k.IsKey || (Combos.Mod(k.Code) & mods) == 0) continue;
                int at = track.Acts.FindLastIndex(a => a.Do == Do.Down && a.Code == k.Code);
                bool used = track.Acts.FindIndex(at + 1, a => a.IsClick || a.Do == Do.Down && Combos.Mod(a.Code) == Keys.None) >= 0;
                if (used) Release(new Act { Do = Do.Up, Code = k.Code }, now);
                else { track.Acts.RemoveAt(at); Inputs--; held.Remove(k); }
                ignored.Add(k.Code);
            }
        }
        bool Holds(Heard h) { return held.Exists(a => a.Same(new Act { Do = h.Do, Code = h.Code })); }

        // ------------------------------------------------------------ the mouse
        /// <summary>Stores where the mouse went since the last time.</summary>
        void Moves(double now)
        {
            if (!moved || !Look(now)) return;
            int x, y;
            if (!stage.Cursor(out x, out y)) return;
            bool still = x == pointerX && y == pointerY, turning = held.Exists(a => a.Do == Do.Press && a.Code == Act.Right);
            // Roblox holds the pointer in place while the camera turns. Then only the way of the mouse counts.
            if (turning || still)
            {
                if (!turning && Math.Abs(dx) + Math.Abs(dy) < 3) return;       // a shaking hand
                if ((dx != 0 || dy != 0) && (turning || stage.Free(x, y))) Add(new Act { Do = Do.Turn, X = Math.Max(-30000, Math.Min(30000, dx)), Y = Math.Max(-30000, Math.Min(30000, dy)) }, now);
            }
            else
            {
                pointerX = x; pointerY = y;
                if (held.Exists(a => a.Do == Do.Press) || stage.Free(x, y)) Add(Place(new Act { Do = Do.Move }), now);
            }
            dx = dy = 0; moved = false; lastMove = now;
        }
        /// <summary>The place of the pointer in a game of the size that it had at the start. A drag that leaves the game stays at its edge.</summary>
        Act Place(Act a)
        {
            a.X = placeX = Scale(pointerX - game.X, game.W, track.W); a.Y = placeY = Scale(pointerY - game.Y, game.H, track.H);
            return a;
        }
        /// <summary>The same place in a window of another size, and never outside of it.</summary>
        public static int Scale(int v, int from, int to) { return Math.Max(0, Math.Min(to - 1, (int)Math.Floor((v + .5) * to / from))); }

        // ------------------------------------------------------------ the list
        void Add(Act a, double now)
        {
            Count(now); a.At = Milliseconds;
            track.Acts.Add(a);
            if (a.Counts) Inputs++;
        }
        void Release(Act a, double now) { held.RemoveAll(h => h.Same(a)); Add(a, now); }
        void LetGo(double now)
        {
            TakeBack(Combos.Mods(own()), now);           // half of a hotkey, or of Alt+Tab
            for (int n = held.Count - 1; n >= 0; n--)
                Release(held[n].IsKey ? new Act { Do = Do.Up, Code = held[n].Code } : new Act { Do = Do.Release, Code = held[n].Code, X = placeX, Y = placeY }, now);
        }

        /// <summary>The whole recording. Asks nothing of the game, so that it also works after an error. Null when there is no input in it.</summary>
        public Track Finish()
        {
            double now = stage.Clock();
            if (front) { LetGo(now); Count(now); }
            track.Length = Math.Max(Track.MinMs, Milliseconds);
            return Inputs > 0 ? track : null;
        }
    }
}
