using System;
using System.Collections.Generic;
using Alchemy;

namespace Macros
{
    /// <summary>Everything that a playing macro presses goes through here. It knows what is down, and nothing gets through any more once it is closed.</summary>
    class Fingers
    {
        readonly IStage stage; readonly object gate = new object();
        readonly List<Act> down = new List<Act>();
        /// <summary>A release that was sent while another window was in front. Task Manager and other programs of an administrator drop it without a word.</summary>
        class Doubt { public Act A; public int Tries; }
        readonly List<Doubt> doubts = new List<Doubt>();
        bool closed;
        public Fingers(IStage stage) { this.stage = stage; }

        public bool Empty { get { lock (gate) return down.Count == 0 && doubts.Count == 0; } }

        /// <summary>One input that is not a release. False when it was not made: closed, the game is not in front, or something covers it there.</summary>
        public bool Make(Act a, bool there)
        {
            lock (gate)
            {
                Box b; int x = a.X, y = a.Y;
                if (closed || !stage.Front(out b)) return false;
                if (a.IsClick && (!there && !stage.Cursor(out x, out y) || !stage.Free(x, y))) return false;
                if (a.Do != Do.Down && a.Do != Do.Press) return stage.Send(a, there);
                if (down.Exists(d => d.Same(a))) return true;
                doubts.RemoveAll(d => d.A.Same(a));
                down.Add(a);                             // first, so that an error in the middle of it does not leave it held
                if (stage.Send(a, there)) return true;
                down.RemoveAt(down.Count - 1);
                return false;
            }
        }
        /// <summary>Lets go of one key or button. `there` counts only while the game is in front.</summary>
        public void LetGo(Act a, bool there)
        {
            lock (gate)
            {
                Box b; int n = down.FindIndex(d => d.Same(a));
                if (n >= 0 && Up(a, there && !closed && stage.Front(out b))) down.RemoveAt(n);
            }
        }
        /// <summary>Lets go of everything, the last one first. What Windows does not take stays due, so this is called again until it is Empty.</summary>
        public void LetGo()
        {
            lock (gate)
            {
                if (doubts.Count > 0) Again();
                for (int n = down.Count - 1; n >= 0; n--)
                    if (Up(down[n], false)) down.RemoveAt(n);
            }
        }
        /// <summary>Looks whether the releases worked, once a window is in front that does not drop them. A key that is down again after three of them is held by the user, so it is left to him.</summary>
        void Again()
        {
            try
            {
                if (stage.Blocked()) return;
                doubts.RemoveAll(d => !stage.IsDown(d.A) || d.Tries++ == 3);
                foreach (Doubt d in doubts) stage.Send(d.A, false);
            }
            catch (Exception) { }                        // the next call tries again
        }
        bool Up(Act a, bool there)
        {
            a.Do = a.IsKey ? Do.Up : Do.Release;
            try { if (!stage.Send(a, there)) return false; } catch (Exception) { return false; }       // the others still have to be let go
            Box b; bool sure = false;
            try { sure = stage.Front(out b); } catch (Exception) { }
            if (!sure) doubts.Add(new Doubt { A = a });
            return true;
        }
        public void Close() { lock (gate) closed = true; LetGo(); }
    }

    /// <summary>Plays one macro, on the thread that calls Run.</summary>
    class Performer
    {
        /// <summary>Seconds. It looks at the game at least every Slice, waits Settle after the game is back, and after a pause longer than Behind it does not catch up.</summary>
        const double Slice = .015, Settle = .25, Behind = .5;
        const string NotInFront = "Waiting until Roblox is in front.", Covered = "Waiting. Something covers the game where the next click belongs.";

        readonly IStage stage; readonly Track track; readonly List<Act> acts; readonly int rounds; readonly double speed;
        readonly Fingers fingers;
        readonly Gone gone = new Gone();
        /// <summary>What the macro holds at this point, also while it waits and nothing is really down. Oldest first.</summary>
        readonly List<Act> hold = new List<Act>();
        Act spot;                                        // the last place of the pointer
        double start;
        int round = 1;
        volatile bool stop;

        /// <summary>Gets the round, the way in it in milliseconds, and why it waits or null.</summary>
        public Action<int, int, string> Tell = (r, ms, w) => { };
        /// <summary>Why it stopped by itself, or "".</summary>
        public string Why = "";

        public Performer(IStage stage, Track track, List<Act> acts, int rounds, double speed)
        { this.stage = stage; this.track = track; this.acts = acts; this.rounds = rounds; this.speed = speed; fingers = new Fingers(stage); }

        /// <summary>Any thread. When it returns, everything is let go, and nothing is pressed any more.</summary>
        public void Stop() { stop = true; fingers.Close(); }

        public void Run()
        {
            try { HandsOff(); start = stage.Clock(); while (Round() && round != rounds) round = round == int.MaxValue ? 1 : round + 1; }
            catch (Exception) { Why = "Something went wrong, so the macro stopped."; }
            finally { fingers.Close(); }
        }
        /// <summary>Ctrl, Alt, Shift or a Windows key may still be down from the hotkey that started this, and would change the first keys. After two seconds they are the user's business.</summary>
        void HandsOff()
        {
            for (double end = stage.Clock() + 2; !stop && stage.Clock() < end; stage.Rest(Slice, false))
                if (!Array.Exists(stage.Held(), k => k >= 0x10 && k <= 0x12 || k == 0x5B || k == 0x5C)) return;
        }
        /// <summary>Windows does not take a release while its lock screen is open, so it is sent until it does.</summary>
        public void Finish() { while (!fingers.Empty) { stage.Rest(.05, false); fingers.LetGo(); } }

        bool Round()
        {
            foreach (Act a in acts)
            {
                if (!Until(a.At, a.IsKey || a.Do == Do.Press || a.Do == Do.Release)) return false;
                while (!Try(a)) if (!Wait(a)) return false;
            }
            if (!Until(track.Length, false)) return false;
            // The next round counts from where this one had to end, so no error adds up.
            start += track.Length / 1000.0 / speed;
            hold.Clear(); fingers.LetGo();
            return true;
        }

        /// <summary>Waits for this moment of the round. False when it is over.</summary>
        bool Until(int ms, bool exact)
        {
            for (; ; )
            {
                Box b;
                if (stop) return false;
                if (!stage.Front(out b)) { if (!Wait(null)) return false; continue; }
                double left = start + ms / 1000.0 / speed - stage.Clock();
                Progress(null);
                if (left < -Behind) start -= left;
                if (left <= 0) return true;
                stage.Rest(Math.Min(left, Slice), exact && left <= Slice);
            }
        }
        void Progress(string waits) { Tell(round, Math.Max(0, Math.Min(track.Length, (int)((stage.Clock() - start) * speed * 1000))), waits); }

        bool Turning { get { return hold.Exists(a => a.Code == Act.Right && !a.IsKey); } }
        /// <summary>Changes the place in the game to the one on the screen, in the window as it is now. False when the game is not in front.</summary>
        bool OnScreen(ref Act a)
        {
            Box b;
            if (!stage.Front(out b)) return false;
            a.X = b.X + Recorder.Scale(a.X, track.W, b.W); a.Y = b.Y + Recorder.Scale(a.Y, track.H, b.H);
            return true;
        }

        bool Try(Act a)
        {
            // While the camera turns, the game holds the pointer. Putting it somewhere would jerk the camera.
            bool there = !Turning; Act s = a;
            switch (a.Do)
            {
                case Do.Down: if (!fingers.Make(a, false)) return false; Take(a); return true;
                case Do.Up: hold.RemoveAll(h => h.Same(a)); fingers.LetGo(a, false); return true;
                case Do.Turn: return fingers.Make(a, false);
                case Do.Move: if (there) { if (!OnScreen(ref s) || !fingers.Make(s, true)) return false; spot = a; } return true;
                case Do.Wheel: return OnScreen(ref s) && fingers.Make(s, there);
                case Do.Press: if (!OnScreen(ref s) || !fingers.Make(s, there)) return false; if (there) spot = a; Take(a); return true;
                default: hold.RemoveAll(h => h.Same(a)); if (there) spot = a; there &= OnScreen(ref s); fingers.LetGo(s, there); return true;
            }
        }

        /// <summary>A file can press the same key many times, and it is held only once.</summary>
        void Take(Act a) { if (!hold.Exists(h => h.Same(a))) hold.Add(a); }

        /// <summary>Lets go of everything until the game is in front and free for the next input, then takes everything up again. This time does not count. False when it is over.</summary>
        bool Wait(Act? next)
        {
            double from = stage.Clock(), since = double.NaN;
            for (gone.Back(); ; stage.Rest(Slice, false))
            {
                Box b; double now = stage.Clock();
                fingers.LetGo();
                if (stop) return false;
                bool front = stage.Front(out b), ready = front;
                if (ready && next != null && next.Value.IsClick) ready = Free(Turning ? spot : next.Value);
                if (ready && hold.Exists(h => !h.IsKey)) ready = Free(spot);
                if (front) gone.Back();
                else if (gone.Now(stage, now)) { Why = "Roblox was closed, so the macro stopped."; return false; }
                Tell(round, Math.Max(0, Math.Min(track.Length, (int)((from - start) * speed * 1000))), front && !ready ? Covered : NotInFront);
                if (!ready) since = double.NaN; else if (double.IsNaN(since)) since = now;
                // The hands of the user may still be on Alt+Tab or on the click that brought the game back.
                if (now - since >= Settle && TakeUp()) { start += stage.Clock() - from; return true; }
            }
        }
        bool Free(Act a) { return OnScreen(ref a) && stage.Free(a.X, a.Y); }
        bool TakeUp()
        {
            bool turning = false;
            foreach (Act h in hold)
            {
                Act a = h; if (!a.IsKey) { a.X = spot.X; a.Y = spot.Y; if (!OnScreen(ref a)) return false; }
                if (!fingers.Make(a, !a.IsKey && !turning)) return false;
                turning |= !a.IsKey && a.Code == Act.Right;
            }
            return true;
        }
    }
}
