using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Cultivation
{
    /// <summary>`Off`: a press starts it. `On`: a press would stop it. `Unknown`: the square is hidden, blocked or not in the toolbar.</summary>
    public enum Training { Unknown, Off, On }

    public struct Square { public Training Is; public Point At; }

    /// <summary>Finds the squares of Physique and Qi in the toolbar at the bottom of the game, wherever the user put them.
    /// Each has a disc in its middle, red with an arm or blue with a yin-yang. The square is white when idle and golden while it trains.</summary>
    public static class Toolbar
    {
        /// <summary>How high above the bottom of the game the middle of a square can be, in widths of its disc. The large emblems beside the bars look the same, but are higher.</summary>
        const double Lowest = 2.8;

        public static Square Find(Bitmap game, string kind)
        {
            // Large enough for the toolbar in a small window too.
            Rectangle part = new Rectangle(0, game.Height * 83 / 100, game.Width, game.Height - game.Height * 83 / 100);
            int w = part.Width, h = part.Height; byte[] c = new byte[4 * w * h];
            BitmapData d = game.LockBits(part, ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
            for (int y = 0; y < h; y++) Marshal.Copy(IntPtr.Add(d.Scan0, y * d.Stride), c, 4 * w * y, 4 * w);
            game.UnlockBits(d);
            // The arm and the yin-yang cut the disc into pieces, so pieces that are close together count as one. How close, that depends on the UI Scale of the game: at 60 percent the frame of the square is that close too.
            int far = Math.Max(2, game.Height / 250), near = Math.Max(1, (int)(far * .6)); Square s = Find(c, w, h, part.Y, kind, far);
            return s.Is == Training.Unknown && near < far ? Find(c, w, h, part.Y, kind, near) : s;
        }
        static Square Find(byte[] c, int w, int h, int high0, string kind, int gap)
        {
            bool red = kind == "Physique"; bool[] seen = new bool[w * h]; List<int> disc = new List<int>();
            for (int i = 0; i < seen.Length; i++)
            {
                if (seen[i] || !Disc(c, i, red)) continue;
                disc.Clear(); disc.Add(i); seen[i] = true; int left = w, right = 0, top = h, bottom = 0;
                for (int n = 0; n < disc.Count; n++)
                {
                    int at = disc[n], x = at % w, y = at / w;
                    left = Math.Min(left, x); right = Math.Max(right, x); top = Math.Min(top, y); bottom = Math.Max(bottom, y);
                    for (int ty = Math.Max(0, y - gap); ty <= Math.Min(h - 1, y + gap); ty++) for (int tx = Math.Max(0, x - gap); tx <= Math.Min(w - 1, x + gap); tx++)
                    {
                        int to = ty * w + tx;
                        if (!seen[to] && Disc(c, to, red)) { seen[to] = true; disc.Add(to); }
                    }
                }
                int wide = right - left + 1, high = bottom - top + 1; double size = Math.Max(wide, high), my = (top + bottom) / 2.0;
                // The left half of the yin-yang is white, and the thin blue line around it can be lost.
                double mx = red || wide >= high ? (left + right) / 2.0 : right - (size - 1) / 2;
                // The toolbar is the lowest thing in the game, so a square elsewhere, such as in a menu, is none of these.
                if (size < 8 || wide * (red ? 4 : 5) < high * 3 || high * 4 < wide * 3 || Strong(c, disc, red) * 100 < size * size * 18 || h - my > size * Lowest) continue;
                Training now = Paper(c, w, h, mx, my, size);
                if (now != Training.Unknown) return new Square { Is = now, At = new Point((int)mx, high0 + (int)my) };
            }
            return new Square();
        }

        static bool Disc(byte[] c, int i, bool red)
        {
            int b = c[4 * i], g = c[4 * i + 1], r = c[4 * i + 2];
            return red ? r > 95 && g * 10 < r * 6 && b * 10 < r * 6 : b > 85 && b - r > 25 && g < b;
        }

        /// <summary>How many of the points have the full color, not only a trace of it as in the sky.</summary>
        static int Strong(byte[] c, List<int> disc, bool red)
        {
            int n = 0;
            foreach (int i in disc) if (red || c[4 * i] - c[4 * i + 2] > 45 && c[4 * i + 2] < 150) n++;
            return n;
        }

        /// <summary>The color of the square around the ornament of the disc.</summary>
        static Training Paper(byte[] c, int w, int h, double mx, double my, double size)
        {
            int all = 0, white = 0, gold = 0, ring = 0, brown = 0;
            for (double dy = -1.25; dy <= 1.26; dy += .08) for (double dx = -1.25; dx <= 1.26; dx += .08)
            {
                double far = Math.Abs(dx) + Math.Abs(dy); bool frame = far < 1.1 && dx * dx + dy * dy > .4;
                if (far < 1.6 && !frame) continue;
                if (frame) ring++; else all++;
                int x = (int)Math.Round(mx + dx * size), y = (int)Math.Round(my + dy * size);
                if (x < 0 || y < 0 || x >= w || y >= h) continue;
                int i = 4 * (y * w + x), b = c[i], g = c[i + 1], r = c[i + 2];
                if (frame) { if (r < 215 && r - b > 15 && r >= g) brown++; }
                else if (r > 205 && g > 195 && b > 185 && r - b < 45) white++;
                else if (r > 205 && g > 175 && r - b >= 45 && r - b < 140 && g > b) gold++;
            }
            // Without its brown ornament it is only something in front of a white wall.
            if (brown * 100 < ring * 30) return Training.Unknown;
            return white * 100 > all * 65 ? Training.Off : gold * 100 > all * 65 ? Training.On : Training.Unknown;
        }
    }
}
