using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Bosses
{
    using Alchemy;

    /// <summary>What stands on the screen before the gate of an arena, read from the lines of text.</summary>
    class Gate
    {
        /// <summary>The prompt that opens the window of the gate.</summary>
        public bool Prompt;
        /// <summary>The window with the difficulties is open. `Chosen`: which one is chosen there, or "". `Go`: the red button that goes in.</summary>
        public bool Open; public string Chosen = ""; public Point? Go;
        /// <summary>Where each difficulty can be clicked, in the order of BossWishes.Difficulties.</summary>
        public readonly Point?[] Rows = new Point?[BossWishes.Difficulties.Length];

        static string Plain(string s) { return new string(s.ToLowerInvariant().Where(char.IsLetter).ToArray()); }
        /// <summary>Which difficulty this text begins with, or -1. One wrong letter in a long word is no matter.</summary>
        internal static int Which(string text)
        {
            string t = Plain(text);
            for (int n = 0; n < BossWishes.Difficulties.Length; n++)
            {
                string w = Plain(BossWishes.Difficulties[n]); if (t.Length < w.Length) continue;
                int off = 0; for (int i = 0; i < w.Length; i++) if (t[i] != w[i]) off++; if (off <= (w.Length > 6 ? 1 : 0)) return n;
            }
            return -1;
        }
        /// <summary>`w`, `h`: the size of the picture.</summary>
        public static Gate Read(List<Line> lines, int w, int h)
        {
            Gate g = new Gate(); bool title = false;
            foreach (Line l in lines)
            {
                string t = Plain(l.Text); int n = Which(l.Text), x = l.X + l.W / 2, y = l.Y + l.H / 2; bool left = l.X < w * .47;
                if (t.Contains("chooseadifficulty") || t.Contains("yourstatsdecide")) title = true;
                if (left && n >= 0 && l.X > w * .2 && g.Rows[n] == null) g.Rows[n] = new Point(l.X + (int)(h * .05), y);
                int at = t.IndexOf("fighthimon"), len = 10; if (at < 0) { at = t.IndexOf("fightheron"); } if (at < 0) { at = t.IndexOf("goin"); len = 4; }
                if (!left && at >= 0 && y > h * .5) { int c = Which(t.Substring(at + len)); if (c >= 0) { g.Go = new Point(x, y); g.Chosen = BossWishes.Difficulties[c]; } }
                if (t == "climb" || t.EndsWith("stairclimb")) g.Prompt = true;
            }
            g.Open = title && g.Rows.Count(r => r != null) >= 4; if (!g.Open) { g.Go = null; g.Chosen = ""; } else { g.Prompt = false; Fill(g.Rows); } return g;
        }
        /// <summary>A row that was not read stands where the distance of the others puts it.</summary>
        static void Fill(Point?[] rows)
        {
            int a = Array.FindIndex(rows, r => r != null), b = Array.FindLastIndex(rows, r => r != null); if (a < 0 || b <= a) return;
            double step = (rows[b].Value.Y - rows[a].Value.Y) / (double)(b - a); int x = rows[a].Value.X, y = rows[a].Value.Y; if (step < 5) return;
            for (int n = 0; n < rows.Length; n++) if (rows[n] == null) rows[n] = new Point(x, (int)(y + step * (n - a)));
        }
    }

    /// <summary>Reads the gate in the middle of a picture of the game. It takes about a tenth of a second.</summary>
    class GateReader
    {
        readonly Reader reader = new Reader(); readonly Eye eye = new Eye(); readonly Pic part = new Pic();
        public Gate Look(Pic p)
        {
            if (!reader.Works) return new Gate();
            int x = p.W / 4, y = p.H / 5, w = p.W / 2, h = p.H * 5 / 8; part.Size(w, h); for (int r = 0; r < h; r++) Array.Copy(p.Px, (y + r) * p.W + x, part.Px, r * w, w);
            List<Line> all = reader.Lines(eye.Gray(part)); foreach (Line l in all) { l.X += x; l.Y += y; }
            return Gate.Read(all, p.W, p.H);
        }
    }
}
