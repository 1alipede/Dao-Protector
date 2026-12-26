using System;
using System.Collections.Generic;

namespace Alchemy
{
    /// <summary>How long before the meeting of ring and circle to press (milliseconds). Better pills have faster rings, and those may need another
    /// moment. It starts with a rule and learns from the grades of the rings before: Perfect keeps it, some Good in a row move it.
    /// Speeds are in circle radii a second. Used by one thread only.</summary>
    public class Timing
    {
        const double Normal = 1.85;                     // up to this speed the rule is the time that was measured live (135 ms)
        // The delay of screen and key, and the part that is a distance and so gets shorter for a faster ring. 12 recorded rings of a Supreme pill
        // (200 px/s): pressed 135 ms before the meeting 7 were Good. 27 live rings of Primordial pills (speed 2.0-2.2, ping 230 ms): Perfect from
        // 94 to 122 ms, Good now and then from 119 ms on. The better pills are stricter, so their part is smaller from the speed Better on.
        const double Lag = 40, Aim = 95, Strict = 78, Better = 2.05;
        const double Fastest = 2.7;                     // the rule does not change beyond this
        const double Near = .13;                        // rings of about this much other speed still teach something
        const double Step = 12;                         // the most it moves from one ring to the next
        const int Last = 30, Keep = 200;                // rings looked at, rings kept
        const double Shake = 12;                        // how uneven the presses land
        const double Sure = 9, Doubt = 22;              // how wrong the rule may well be: up to the normal speed, and for much faster rings
        const int Far = 60, Grid = 4, Range = 120;      // the shift is looked for from -Far to +Far; Range: the farthest press from a window's middle in the table
        static readonly double[] Half = { 10, 14, 19, 25, 33 }, HalfOdds = { .20, .25, .25, .20, .10 };     // half the Perfect window
        static readonly double[,,] Odds = Table();      // [press - middle + Range, window, grade]

        class Ring { public double Speed, Shift, Was; public int Grade; }
        readonly List<Ring> rings = new List<Ring>();
        double doneAt = double.NaN, done;               // the last answer: it is asked many times for one ring

        public static double Lead(double speed)
        {
            if (double.IsNaN(speed) || speed <= Normal) return Lag + Aim;
            double aim = Aim + (Strict - Aim) * Math.Min(1, (speed - Normal) / (Better - Normal));
            return Lag + aim * Normal / Math.Min(speed, Fastest);
        }

        /// <summary>The share of a bell curve left of z (Zelen and Severo's formula).</summary>
        static double Bell(double z)
        {
            double t = 1 / (1 + .2316419 * Math.Abs(z));
            double p = .3989423 * Math.Exp(-z * z / 2) * t * (.3193815 + t * (-.3565638 + t * (1.781478 + t * (-1.821256 + t * 1.330274))));
            return z > 0 ? 1 - p : p;
        }
        static double[,,] Table()
        {
            double[,,] o = new double[2 * Range + 1, Half.Length, 3];
            for (int e = -Range; e <= Range; e++)
                for (int w = 0; w < Half.Length; w++)
                {
                    double p = Bell((Half[w] - e) / Shake) - Bell((-Half[w] - e) / Shake), g = Bell((3 * Half[w] - e) / Shake) - Bell((-3 * Half[w] - e) / Shake);
                    // Some grades are read wrong or come from a freeze, and a Miss often has another cause: a covered circle, a moved mouse.
                    o[e + Range, w, 0] = .86 * p + .02; o[e + Range, w, 1] = .86 * Math.Max(0, g - p) + .02; o[e + Range, w, 2] = .86 * (1 - g) + .10;
                }
            return o;
        }
        static int At(double e) { return Range + (int)Math.Max(-Range, Math.Min(Range, Math.Round(e))); }

        double Shift(double speed)
        {
            if (double.IsNaN(speed)) return 0;
            speed = Math.Round(speed / .02) * .02;
            if (speed != doneAt) { done = Find(speed); doneAt = speed; }
            return done;
        }
        double Find(double speed)
        {
            double doubt = Sure + (Doubt - Sure) * Math.Max(0, Math.Min(1, (speed - Normal) / .3));
            int n = 2 * Far / Grid + 1; double[,] log = new double[n, Half.Length];
            for (int d = 0; d < n; d++)
                for (int w = 0; w < Half.Length; w++) { double m = (-Far + d * Grid) / doubt; log[d, w] = -m * m / 2 + Math.Log(HalfOdds[w]); }
            double was = 0; int used = 0; bool first = true, told = false;
            for (int i = rings.Count - 1; i >= 0 && used < Last; i--)
            {
                Ring r = rings[i]; double far = (r.Speed - speed) / Near, weight = Math.Exp(-far * far / 2);
                if (weight < .05) continue;
                if (first && weight > .3) { was = r.Was; first = false; }
                used++; if (r.Grade != 2) told = true;
                for (int d = 0; d < n; d++)
                    for (int w = 0; w < Half.Length; w++) log[d, w] += weight * Math.Log(Odds[At(r.Shift - (-Far + d * Grid)), w, r.Grade]);
            }
            if (!told) return was;                      // Misses alone do not say where to go
            double top = double.MinValue, best = -1; foreach (double v in log) top = Math.Max(top, v);
            for (int d = 0; d < n; d++) for (int w = 0; w < Half.Length; w++) log[d, w] = Math.Exp(log[d, w] - top);
            double to = was;
            for (double x = was - Step; x <= was + Step; x += 2)
            {
                if (Math.Abs(x) > Far) continue;
                double p = 0;
                for (int d = 0; d < n; d++) for (int w = 0; w < Half.Length; w++) p += log[d, w] * Odds[At(x - (-Far + d * Grid)), w, 0];
                p *= 1 - .0005 * Math.Abs(x - was);     // equally good: stay
                if (p > best) { best = p; to = x; }
            }
            return to;
        }

        public double Best(double speed) { return Lead(speed) + Shift(speed); }

        /// <summary>A ring's grade. lead: how long before the meeting it was pressed.</summary>
        public void Learn(double speed, double lead, string grade)
        {
            if (double.IsNaN(speed) || double.IsNaN(lead)) return;
            int g = grade == "Perfect" ? 0 : grade == "Good" ? 1 : grade == "Miss" ? 2 : -1;
            if (g < 0) return;
            rings.Add(new Ring { Speed = speed, Shift = lead - Lead(speed), Was = Shift(speed), Grade = g });
            if (rings.Count > Keep) rings.RemoveAt(0);
            doneAt = double.NaN;
        }
    }
}
