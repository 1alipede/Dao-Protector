using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;

namespace Cultivation
{
    /// <summary>What the garden of the game shows (Alchemy, tab Garden).</summary>
    public class GardenPage
    {
        /// <summary>From the line "10 growing, 0 ready" at the top.</summary>
        public int Growing, Ready;
        /// <summary>How long the herbs still grow, from the plots that are wholly visible. Those that are not clear are left out.</summary>
        public TimeSpan[] Times;
    }

    /// <summary>Reads the garden from the picture of the game, with the letters of the PillReader.</summary>
    public static class GardenReader
    {
        static readonly string[] Heads = { "# growing, # ready", "## growing, # ready", "# growing, ## ready", "## growing, ## ready" }, Clocks = { "#:##", "##:##", "#:##:##", "##:##:##" };
        /// <summary>Three plots stand side by side.</summary>
        static readonly double[] Middles = { 515, 664, 813 };

        /// <summary>Null when the garden is not open, when something covers it or when the line at the top is not clear.</summary>
        public static GardenPage Read(Reader reader, Bitmap game)
        {
            PillReader.Game g; PillReader.Place at; if (!PillReader.Open(reader, game, "Garden", out g, out at)) return null;
            PillReader.Strip s = new PillReader.Strip(g, at.Box(438, 358, 720, 382), at.One) { Gray = true };
            PillReader.Found head = s.Find("head", 16, at.Y(375), 2.5, k => at.X(441), k => at.X(448), Heads); if (head == null || !head.Sure || !s.Blank(head.Line, 16 * head.K, at.X(439), head.Left)) return null;
            Match m = Regex.Match(head.Text, @"\A(\d+) growing, (\d+) ready\z"); List<TimeSpan> times = new List<TimeSpan>();
            // Like the plots stand there: the upper ones first, and from left to right.
            var plots = Middles.SelectMany(x => PillReader.Frames(g, at.Box(x - 58, 380, x + 58, 892), at.One, 73.5).Select(y => new { X = x, Y = (y - at.Top) / at.One })).ToArray();
            foreach (var p in plots.OrderBy(p => Math.Round((p.Y - plots.Min(o => o.Y)) / 156)).ThenBy(p => p.X)) { TimeSpan? time = Time(g, at, p.X, p.Y); if (time != null) times.Add(time.Value); }
            return new GardenPage { Growing = int.Parse(m.Groups[1].Value), Ready = int.Parse(m.Groups[2].Value), Times = times.ToArray() };
        }
        /// <summary>The time at the bottom of a plot, or null. `x` and `y`: the middle of the plot.</summary>
        static TimeSpan? Time(PillReader.Game g, PillReader.Place at, double x, double y)
        {
            PillReader.Strip s = new PillReader.Strip(g, at.Box(x - 60, y + 41, x + 60, y + 66), at.One); PillReader.Found f = s.Find("herb", 18, at.Y(y + 58), 2.5, k => at.X(x - 10 - 30 * k), k => at.X(x - 10), Clocks);
            if (f == null || !f.Sure || Math.Abs((f.Left + f.Right) / 2 - at.X(x)) > 4 * at.One || !s.Blank(f.Line, 18 * f.K, at.X(x - 56), f.Left) || !s.Blank(f.Line, 18 * f.K, f.Right, at.X(x + 56))) return null;
            int[] n = f.Text.Split(':').Select(int.Parse).ToArray(); int hours = n.Length > 2 ? n[0] : 0, minutes = n[n.Length - 2], seconds = n[n.Length - 1];
            return minutes > 59 || seconds > 59 ? (TimeSpan?)null : new TimeSpan(hours, minutes, seconds);
        }
    }
}
