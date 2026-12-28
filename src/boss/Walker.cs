using System;
using System.Drawing;
using System.Windows.Forms;

namespace Bosses
{
    // In here, so that the Act of the macros comes before the one of the themes.
    using Alchemy;
    using Macros;

    /// <summary>Goes to the place in the arena of Han Bi-Ryeong where a ticket can be burnt. It looks straight down from high above, finds the large flower and the round gate, and walks to the side that lies opposite the gate.</summary>
    class Walker
    {
        /// <summary>How far that place is from the middle of the flower, as a part of the way to the gate.</summary>
        internal const double Off = .39;
        const double Near = .07;                         // close enough, in the same measure
        const int Down = 1400, Up = 420, Aside = 260, Notches = 14, Closer = 10;   // the mouse for the camera, and the wheel
        const double Most = 25;                          // seconds for one try

        readonly IStage stage; readonly Fingers fingers; readonly ISight sight; readonly Func<Keys, int> scan;
        double began = -1; bool above; int blind;
        /// <summary>From the middle of the flower to the gate. The view does not turn on the way, so it has to be seen only once.</summary>
        PointF? gate;
        public Walker(IStage stage, Fingers fingers, ISight sight, Func<Keys, int> scan) { this.stage = stage; this.fingers = fingers; this.sight = sight; this.scan = scan; }

        /// <summary>The next try starts anew. The camera stays as it is.</summary>
        public void Forget() { began = -1; above = false; blind = 0; gate = null; }

        /// <summary>A part of the way. False: it does not get there.</summary>
        public bool Step(Box g, Pic pic, double t)
        {
            if (began < 0) { began = t; blind = 0; }
            if (t - began > Most) return false;
            if (!above) { if (!Camera(g, Down, -Notches, 0)) return false; above = true; gate = null; stage.Rest(.35, false); return true; }
            Map m = sight.Above(pic);
            if (m != null && !m.Gate.IsEmpty) gate = new PointF(m.Gate.X - m.Middle.X, m.Gate.Y - m.Middle.Y);
            if (m == null || gate == null)
            {
                // The gate can lie behind the bars of the game: then the view turns by a part of a circle, and it looks again.
                if (++blind % 6 == 0 && blind < 40) { if (!Camera(g, 0, 0, Aside)) return false; gate = null; stage.Rest(.3, false); }
                return blind < 40;
            }
            m = new Map { Middle = m.Middle, Gate = new PointF(m.Middle.X + gate.Value.X, m.Middle.Y + gate.Value.Y) };
            blind = 0; PointF to = Goal(m, To), me = new PointF(pic.W * .5f, pic.H * .495f); double far = Far(m), x = (to.X - me.X) / far, y = (to.Y - me.Y) / far, way = Math.Sqrt(x * x + y * y);
            // The prompt should be in sight long before that. It may take a moment.
            if (way < Near) { stage.Rest(.2, false); return ++close < 10; }
            close = 0; Go(x, y, way); return true;
        }
        int close;
        static double Far(Map m) { double x = m.Middle.X - m.Gate.X, y = m.Middle.Y - m.Gate.Y; return Math.Max(1, Math.Sqrt(x * x + y * y)); }
        /// <summary>Where it goes, in the measure of `Off`. A test tool goes to the gate with -.9.</summary>
        public double To = Off;
        internal static PointF Goal(Map m, double off) { return new PointF((float)(m.Middle.X + (m.Middle.X - m.Gate.X) * off), (float)(m.Middle.Y + (m.Middle.Y - m.Gate.Y) * off)); }

        /// <summary>Which of the eight ways, as the keys W, A, S and D.</summary>
        internal static Keys[] Way(double x, double y)
        {
            int n = (int)Math.Round(Math.Atan2(y, x) / (Math.PI / 4)); n = (n + 8) % 8;
            return new[] { new[] { Keys.D }, new[] { Keys.D, Keys.S }, new[] { Keys.S }, new[] { Keys.S, Keys.A }, new[] { Keys.A }, new[] { Keys.A, Keys.W }, new[] { Keys.W }, new[] { Keys.W, Keys.D } }[n];
        }
        void Go(double x, double y, double way)
        {
            Keys[] keys = Way(x, y);
            try { foreach (Keys k in keys) if (!fingers.Make(new Act { Do = Do.Down, Code = scan(k) }, false)) return; stage.Rest(Math.Max(.08, Math.Min(.6, way * 1.2)), false); }
            finally { foreach (Keys k in keys) fingers.LetGo(new Act { Do = Do.Down, Code = scan(k) }, false); }
            stage.Rest(.12, false);                      // it stops, and the picture comes a little later
        }

        /// <summary>Turns the camera up or down, or to the side, with the right button held, and then the wheel.</summary>
        bool Camera(Box g, int turn, int wheel, int side)
        {
            int x = g.X + g.W / 2, y = g.Y + g.H / 2; if (!stage.Free(x, y)) return false; int all = Math.Abs(turn) + Math.Abs(side);
            Act right = new Act { Do = Do.Press, Code = 1, X = x, Y = y }; if (!fingers.Make(right, true)) return false;
            try { stage.Rest(.08, false); for (int left = all; left > 0; left -= 40) { int n = Math.Min(40, left); if (!fingers.Make(new Act { Do = Do.Turn, X = side == 0 ? 0 : Math.Sign(side) * n, Y = side == 0 ? Math.Sign(turn) * n : 0 }, false)) return false; stage.Rest(.008, true); } }
            finally { fingers.LetGo(right, false); }
            for (int n = 0; n < Math.Abs(wheel); n++) { if (!fingers.Make(new Act { Do = Do.Wheel, Code = Math.Sign(wheel) * 120, X = x, Y = y }, true)) return false; stage.Rest(.02, false); }
            return true;
        }
        /// <summary>A quarter of a turn to the side, to look for the gate.</summary>
        public bool Aside1(Box g) { return Camera(g, 0, 0, Aside); }
        /// <summary>Back to a view from behind, after it looked down.</summary>
        public void Back()
        {
            if (!above) return; above = false; Box g; if (stage.Front(out g)) Camera(g, -Up, Closer, 0);
        }
    }
}
