using System;

namespace Cultivation
{
    public enum EyeMood { Asleep, Watching, Alarm, Blind }

    /// <summary>The living eye: asleep when nothing is watched, and it blinks and looks around while it watches.</summary>
    public class Eye
    {
        /// <summary>From closed to wide open. Few steps, so that each picture is made only once.</summary>
        public const int Steps = 6;

        EyeMood mood = EyeMood.Asleep;
        double time, open;
        public int Open { get { return (int)Math.Round(open * Steps); } }
        /// <summary>-1 looks left, 1 looks right.</summary>
        public int Look { get; private set; }
        /// <summary>For the alarm: light and dark in turn.</summary>
        public bool Bright { get; private set; }
        public EyeMood Mood { get { return mood; } }
        /// <summary>It moves fast now, so it needs more pictures a second.</summary>
        public bool Busy { get; private set; }

        /// <summary>Goes on by some seconds. True when it looks different now.</summary>
        public bool Tick(double seconds, EyeMood now)
        {
            int before = Key;
            if (now != mood) { mood = now; time = 0; }
            time += seconds;
            double want = mood == EyeMood.Asleep ? 0 : mood == EyeMood.Blind ? .5 : mood == EyeMood.Alarm ? 1 : .84;
            // Every nine seconds: one blink, a look to each side, and later two quick blinks.
            double t = time % 9;
            if (mood == EyeMood.Watching && (Near(t, 2.6) || Near(t, 7.4) || Near(t, 7.9))) want = 0;
            Look = mood == EyeMood.Watching ? (t > 4 && t < 4.9 ? -1 : t > 5.1 && t < 6 ? 1 : 0) : 0;
            Bright = mood != EyeMood.Alarm || time % 1 < .5;
            double way = seconds * (mood == EyeMood.Asleep ? 2 : 9);
            open = open < want ? Math.Min(want, open + way) : Math.Max(want, open - way);
            Busy = Math.Abs(open - want) > .01 || mood == EyeMood.Watching && (t > 2.3 && t < 3 || t > 7.1 && t < 8.3);
            return Key != before;
        }
        static bool Near(double t, double at) { return t > at && t < at + .16; }
        public int Key { get { return ((int)mood * 100 + Open * 10 + Look + 1) * 2 + (Bright ? 1 : 0); } }
    }
}
