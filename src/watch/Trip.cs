using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;

namespace Cultivation
{
    /// <summary>What the trip needs: a look at the game, and a hand that presses and turns the wheel there. Places are parts of the picture, 0 to 1.
    /// Each gives false when the user is back or the game is not in front. Then the trip ends at once.</summary>
    public class Hands
    {
        public Func<Bitmap> Look;
        public Func<PointF, bool> Press;
        /// <summary>Positive: up. 0: only moves the mouse there.</summary>
        public Func<PointF, int, bool> Turn;
        public Func<int, bool> Rest;
    }

    /// <summary>Opens the list "Active Effects" and the profile in the game, reads and photographs them, and closes them again.
    /// It knows where it is only by the words it reads, and presses nothing else than those. A press on a pill in the list would pause it, so it never presses there.</summary>
    public partial class Trip
    {
        /// <summary>The trip in the real game: takes it to the front, and puts all back afterwards. Null when the user came back or the game could not be used.</summary>
        public static Trip Take(IntPtr game, Func<Bitmap> look, Reader reader, Func<bool> wanted)
        {
            Trip t = null;
            Mouse.Stay(game, wanted, Again(look), hands => { Trip mine = new Trip(hands, reader); if (mine.Go()) t = mine; return t != null; });
            return t;
        }
        /// <summary>A picture sometimes comes only a moment later.</summary>
        static Func<Bitmap> Again(Func<Bitmap> look) { return () => { Bitmap b = null; for (int n = 0; n < 10 && b == null; n++) { if (n > 0) System.Threading.Thread.Sleep(150); b = look(); } return b; }; }

        class Back : Exception { }

        readonly Hands hands; readonly Reader reader;
        /// <summary>The list, or null when it could not be read.</summary>
        public Boost[] Boosts { get; private set; }
        /// <summary>The profile, or null. The caller disposes it.</summary>
        public Bitmap Stats { get; private set; }
        /// <summary>The list was read down to its end.</summary>
        public bool Whole { get { return whole; } }

        public Trip(Hands hands, Reader reader) { this.hands = hands; this.reader = reader; }

        /// <summary>False when the user came back in the middle. What was open then is used the next time.</summary>
        public bool Go()
        {
            try
            {
                bool first; using (Sight s = See()) first = Page.On(s) != null;
                if (first) Stats = Profile();
                Boosts = List(); if (Stats == null) Stats = Profile(); if (Stats == null) Shut(Middle); return true;
            }
            catch (Back) { if (Stats != null) { Stats.Dispose(); Stats = null; } return false; }
        }

        /// <summary>Where the words of a menu stand in a game of 1920 x 1040. A word is often misread, so a menu is known by several, and they also tell its size and place.</summary>
        class Plan
        {
            readonly Dictionary<string, PointF> words = new Dictionary<string, PointF>(); readonly int least;
            /// <summary>`words`: each with its middle, such as "Gear 960 781". `least`: so many of them have to fit.</summary>
            public Plan(int least, string words) { this.least = least; string[] w = words.Split(' '); for (int i = 0; i < w.Length; i += 3) this.words[w[i]] = new PointF(int.Parse(w[i + 1]), int.Parse(w[i + 2])); }
            /// <summary>The size and the place, or null when this menu is not open.</summary>
            public Fit On(Sight s)
            {
                var found = s.Words.Select(w => new { Text = w.Text.Trim('.', ',', ':', '\'', '|'), X = w.At.X + w.At.Width / 2.0, Y = w.At.Y + w.At.Height / 2.0 }).Where(w => words.ContainsKey(w.Text)).Select(w => new { w.Text, w.X, w.Y, At = words[w.Text] }).ToList();
                Fit best = null; int most = least - 1;
                foreach (var a in found) foreach (var b in found)
                {
                    double far = Math.Abs(b.At.X - a.At.X) + Math.Abs(b.At.Y - a.At.Y); if (far < 90 || a.At.X > b.At.X) continue;
                    double one = (Math.Abs(b.X - a.X) + Math.Abs(b.Y - a.Y)) / far; if (one < .3 || one > 4) continue;
                    Fit f = new Fit { One = one, X = a.X - one * a.At.X, Y = a.Y - one * a.At.Y };
                    int count = found.Where(w => Math.Abs(f.X + f.One * w.At.X - w.X) < 10 * one && Math.Abs(f.Y + f.One * w.At.Y - w.Y) < 8 * one).Select(w => w.Text).Distinct().Count();
                    if (count > most) { most = count; best = f; }
                }
                return best;
            }
        }
        class Fit { public double One, X, Y; public PointF At(Sight s, double x, double y) { return s.At(X + One * x, Y + One * y); } }
        static readonly Plan Menu = new Plan(2, "Character 764 865 Journey 894 868 World 1025 865 Settings 1156 868"), Hexes = new Plan(3, "Inventory 961 419 Quests 802 508 Skills 1118 506 Profile 802 691 Paths 1118 689 Gear 960 781"),
            Page = new Plan(4, "STATS 963 348 Spirit 822 465 Stones 881 462 Jade 1052 464 Reputation 964 541 TALENT 961 634 Aptitude 766 671 Equipped 769 701 Level 820 728");

        /// <summary>One look and its words.</summary>
        class Sight : IDisposable
        {
            public Bitmap Game; public List<Word> Words;
            public void Dispose() { Game.Dispose(); }
            public PointF At(double x, double y) { return new PointF((float)(x / Game.Width), (float)(y / Game.Height)); }
            /// <summary>The middle of the title "Active Effects", or null.</summary>
            public Point? Title { get { Rectangle? r = Head; return r == null ? (Point?)null : new Point(r.Value.X + r.Value.Width / 2, r.Value.Y + r.Value.Height / 2); } }
            /// <summary>How large the list "Active Effects" is. 1: as in a game of 1040 points with a UI Scale of 100 percent. Its title grows and shrinks with it.</summary>
            public double One { get { Rectangle? r = Head; return r == null ? 1 : r.Value.Width / 121.0; } }
            Rectangle? Head
            {
                get { Word a = Words.FirstOrDefault(w => w.Text == "Active"), b = Words.FirstOrDefault(w => w.Text == "Effects"); return a == null || b == null || Math.Abs(a.At.Y - b.At.Y) > a.At.Height || b.At.X < a.At.Right ? Cultivation.Boosts.Hidden(Words) : Rectangle.FromLTRB(a.At.X, a.At.Y, b.At.Right, a.At.Bottom); }
            }
        }
        /// <summary>The brown button "Close" below the title of the list, or null.</summary>
        static PointF? Close(Sight s)
        {
            Point? title = s.Title; if (title == null) return Button(s);
            double one = s.One; int half = (int)(52 * one), x = title.Value.X, first = -1; if (x < half || x + half >= s.Game.Width) return null;
            for (int y = title.Value.Y + (int)(208 * one); y < s.Game.Height; y++)
            {
                int brown = 0, all = 0;
                for (int k = -half; k <= half; k += 2) { Color c = s.Game.GetPixel(x + k, y); all++; if (c.R > 80 && c.R > c.G * 1.2 && c.G > c.B * 1.2) brown++; }
                if (brown * 10 >= all * 6) { if (first < 0) first = y; }
                else if (first >= 0) { if (y - first > 31 * one && y - first < 83 * one) return s.At(x, (first + y) / 2.0); first = -1; }
            }
            return Button(s);
        }
        /// <summary>That button without the title: the word "Close" in the middle of the game, on brown. Null when it is not there. The one in the menu is black.</summary>
        static PointF? Button(Sight s)
        {
            foreach (Word w in s.Words.Where(w => w.Text == "Close" && Math.Abs(w.At.X + w.At.Width / 2.0 - s.Game.Width / 2.0) < .02 * s.Game.Width && w.At.Y > .5 * s.Game.Height))
            {
                double x = w.At.X + w.At.Width / 2.0, y = w.At.Y + w.At.Height / 2.0; int brown = 0;
                foreach (double k in new[] { -1.6, -1.3, -1, 1, 1.3, 1.6 }) { Color c = s.Game.GetPixel((int)(x + k * w.At.Width), Math.Min(s.Game.Height - 1, (int)y)); if (c.R > 80 && c.R > c.G * 1.2 && c.G > c.B * 1.2) brown++; }
                if (brown > 4) return s.At(x, y);
            }
            return null;
        }
        Sight See() { Bitmap b = hands.Look(); if (b == null) throw new Back(); try { return new Sight { Game = b, Words = Read(b) }; } catch (Exception) { b.Dispose(); throw; } }
        /// <summary>The letters of a small window are too small to read, so that is enlarged first.</summary>
        List<Word> Read(Bitmap b)
        {
            if (b.Height >= 1000) return reader.Words(b);
            double large = Math.Min(2.5, 1300.0 / b.Height);
            using (Bitmap big = new Bitmap((int)(b.Width * large), (int)(b.Height * large), PixelFormat.Format32bppRgb))
            {
                using (Graphics g = Graphics.FromImage(big)) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.DrawImage(b, new Rectangle(0, 0, big.Width, big.Height), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel); }
                List<Word> all = reader.Words(big);
                // What is golden on paper shows best in blue.
                using (ImageAttributes blue = new ImageAttributes())
                {
                    blue.SetColorMatrix(new ColorMatrix(new[] { new float[] { 0, 0, 0, 0, 0 }, new float[] { 0, 0, 0, 0, 0 }, new float[] { 1, 1, 1, 0, 0 }, new float[] { 0, 0, 0, 1, 0 }, new float[] { 0, 0, 0, 0, 1 } }));
                    using (Bitmap copy = new Bitmap(big.Width, big.Height, PixelFormat.Format32bppRgb)) { using (Graphics g = Graphics.FromImage(copy)) g.DrawImage(big, new Rectangle(0, 0, big.Width, big.Height), 0, 0, big.Width, big.Height, GraphicsUnit.Pixel, blue); all.AddRange(reader.Words(copy)); }
                }
                return all.Select(w => new Word { Text = w.Text, At = new Rectangle((int)(w.At.X / large), (int)(w.At.Y / large), Math.Max(1, (int)(w.At.Width / large)), Math.Max(1, (int)(w.At.Height / large))) }).ToList();
            }
        }
        /// <summary>When the letters are small or very large: reads this part of the picture once more, much larger, and adds the words. `one`: how large what is read there is.</summary>
        void Closer(Sight s, double one, double left, double top, double right, double bottom)
        {
            // When it is much larger, the words of one line run together.
            if (one > .96 && one < 1.06) return;
            Rectangle part = Rectangle.Intersect(Rectangle.FromLTRB((int)left, (int)top, (int)right, (int)bottom), new Rectangle(Point.Empty, s.Game.Size)); if (part.Width < 10 || part.Height < 10) return;
            foreach (double height in new[] { 2300.0, 3100 })
            {
                double large = Math.Min(height / 1040 / one, 3000.0 / Math.Max(part.Width, part.Height));
                using (Bitmap big = new Bitmap((int)(part.Width * large), (int)(part.Height * large), PixelFormat.Format32bppRgb))
                {
                    using (Graphics g = Graphics.FromImage(big)) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.DrawImage(s.Game, new Rectangle(0, 0, big.Width, big.Height), part.X, part.Y, part.Width, part.Height, GraphicsUnit.Pixel); }
                    s.Words.AddRange(reader.Words(big).Select(w => new Word { Text = w.Text, At = new Rectangle(part.X + (int)(w.At.X / large), part.Y + (int)(w.At.Y / large), Math.Max(1, (int)(w.At.Width / large)), Math.Max(1, (int)(w.At.Height / large))) }));
                }
            }
        }
        void Press(PointF at) { if (!hands.Press(at)) throw new Back(); }
        void Rest(int ms) { if (!hands.Rest(ms)) throw new Back(); }
        /// <summary>Looks until this is so, for about six seconds. The first menu after the game has loaded took longer than three.</summary>
        bool Wait(Func<Sight, bool> so) { for (int n = 0; n < 14; n++) { Rest(250); using (Sight s = See()) if (so(s)) return true; } return false; }

        /// <summary>Looks until this is so, but only four times. Now and then one look cannot be read, and that must not end the way.</summary>
        bool Sure(Func<Sight, bool> so) { for (int n = 0; n < 4; n++) { if (n > 0) Rest(250); using (Sight s = See()) if (so(s)) return true; } return false; }

        /// <summary>The last list was read down to its end.</summary>
        bool whole;
        Boost[] List()
        {
            whole = false;
            PointF? more = null; bool open = false;
            for (int n = 0; n < 3 && !open && more == null; n++) { if (n > 0) Rest(400); using (Sight s = See()) { open = Close(s) != null; if (!open) more = More(s.Game); } }
            if (!open) { if (more == null) return null; Press(more.Value); if (!Wait(s => Close(s) != null)) { Clear(); return null; } }
            PointF middle; if (!Center(out middle)) { Shut(Close); return null; }
            // The list stays where it was left, so first to its top.
            if (!hands.Turn(middle, 20)) throw new Back();
            List<Boost[]> pages = new List<Boost[]>(); string before = null; int same = 0, step = 1, bad = 0; bool left = false;
            for (int n = 0; n < 24 && same < 2; n++)
            {
                Rest(300);
                using (Sight s = See())
                {
                    bool overlooked; Boost[] page = Cultivation.Boosts.Read(reader, s.Game, out overlooked); left |= overlooked; if (page == null) { if (++bad > 2) break; continue; }
                    if (pages.Count > 0)
                    {
                        // Faster while nearly all of the page before is still there, because each page must share rows with the next one.
                        Boost[] old = pages[pages.Count - 1]; int still = page.Count(b => old.Any(o => o.Name == b.Name)); step = still >= page.Length - 1 ? Math.Min(4, step + 1) : still < 2 ? Math.Max(1, step - 1) : step;
                    }
                    pages.Add(page); string now = string.Join("|", page.Select(b => b.Name)); same = now == before ? same + 1 : 0; before = now;
                }
                if (!hands.Turn(middle, -step)) throw new Back();
            }
            whole = same > 1 && !left;
            // In a small window its title may not be read at once.
            Shut(s => { PointF? at = Close(s); if (at != null) return at; double x = middle.X * s.Game.Width, y = middle.Y * s.Game.Height, h = s.Game.Height / 1040.0; Closer(s, .6 * h, x - 110 * h, y - 260 * h, x + 110 * h, y - 90 * h); return Close(s); });
            return pages.Count == 0 ? null : Cultivation.Boosts.Join(pages);
        }

        /// <summary>The middle of the open list "Active Effects".</summary>
        bool Center(out PointF middle)
        {
            PointF at = PointF.Empty; bool found = Sure(s => { Point? title = s.Title; PointF? close = Close(s); if (title == null || close == null) return false; at = new PointF(close.Value.X, (title.Value.Y / (float)s.Game.Height + close.Value.Y) / 2); return true; });
            middle = at; return found;
        }

        /// <summary>Opens the menu and its page Character. The menu opens where it was closed.</summary>
        bool Character()
        {
            for (int step = 0; step < 4; step++)
            {
                PointF? next = null; bool there = false, menu = false; int same = 0;
                // While the menu still moves, or after a bad look, it seems to be another page. So it takes two looks that agree.
                Sure(s =>
                {
                    if (Hexes.On(s) != null) return there = true;
                    Fit f = Menu.On(s); if ((f != null) != menu) { menu = f != null; same = 0; }
                    next = f != null ? f.At(s, 764, 865) : Dots(s.Game); return next != null && (step == 0 && !menu || ++same > 1);
                });
                if (there) return true; if (next == null) return false;
                Press(next.Value); if (!Wait(s => Hexes.On(s) != null || !menu && Menu.On(s) != null)) return false; Rest(400);
            }
            return false;
        }

        /// <summary>"Close" in the middle of the menu, when its page Character is open.</summary>
        static PointF? Middle(Sight s) { Fit f = Hexes.On(s); return f == null ? (PointF?)null : f.At(s, 960, 553); }

        Bitmap Profile()
        {
            PointF? next = null; bool shown; using (Sight s = See()) shown = Page.On(s) != null;
            if (!shown)
            {
                if (!Character()) return null;
                if (!Sure(s => { Fit f = Hexes.On(s); if (f != null) next = f.At(s, 802, 670); return f != null; })) return null;
                Press(next.Value); if (!Wait(s => Page.On(s) != null)) return null;
            }
            // Until it is unrolled.
            Rest(700);
            Bitmap cut = null;
            Sure(s =>
            {
                Fit f = Page.On(s); if (f == null) return false;
                Rectangle r = Rectangle.Intersect(new Rectangle((int)(f.X + 638 * f.One), (int)(f.Y + 86 * f.One), (int)(650 * f.One), (int)(925 * f.One)), new Rectangle(0, 0, s.Game.Width, s.Game.Height));
                if (r.Width > 50 && r.Height > 50) cut = s.Game.Clone(r, PixelFormat.Format24bppRgb);
                return true;
            });
            // The X on the tassel.
            try { Shut(s => { Fit f = Page.On(s); return f == null ? (PointF?)null : f.At(s, 1193, 230); }); } catch (Back) { if (cut != null) cut.Dispose(); throw; }
            return cut;
        }
        /// <summary>`where`: the button that closes it, or null when it is not open. That is believed only after two looks.</summary>
        void Shut(Func<Sight, PointF?> where)
        {
            for (int n = 0, gone = 0; n < 3;)
            {
                PointF? at; using (Sight s = See()) at = where(s);
                if (at == null) { if (++gone > 1) return; Rest(200); continue; }
                gone = 0; n++;
                // Most of them hang on a tassel. That starts to swing when the mouse arrives, and the game loses a press at that moment.
                if (!hands.Turn(at.Value, 0)) throw new Back(); Rest(450);
                Press(at.Value); Wait(s => { PointF? now = where(s); return now == null || Math.Abs(now.Value.X - at.Value.X) + Math.Abs(now.Value.Y - at.Value.Y) > .03; });
            }
        }

        /// <summary>One look in the real game for windows that a visit has left open, and closes them. True when nothing is open any more.</summary>
        public static bool Clear(IntPtr game, Func<Bitmap> look, Reader reader, Func<bool> wanted)
        {
            bool done = false; Mouse.Stay(game, wanted, Again(look), hands => done = new Trip(hands, reader).Clear()); return done;
        }
        public bool Clear()
        {
            try
            {
                for (int n = 0, gone = 0; n < 8;)
                {
                    PointF? at; using (Sight s = See()) { Magnify(s); at = Out(s); }
                    if (at == null) { if (++gone > 1) return true; Rest(300); continue; }
                    gone = 0; n++; if (!hands.Turn(at.Value, 0)) throw new Back(); Rest(450); Press(at.Value); Rest(500);
                }
                return false;
            }
            catch (Back) { return false; }
        }
        /// <summary>The button that closes what is in front, or null when nothing that it knows is open. Never one that does more than that.</summary>
        static PointF? Out(Sight s)
        {
            Fit f; return Cancel(s) ?? Close(s) ?? ((f = Scroll.On(s)) != null ? f.At(s, 1276, 235) : (f = Page.On(s)) != null ? f.At(s, 1193, 230) : (f = Journey.On(s)) != null ? f.At(s, 960, 553) : Exit(s) ?? Folds(s)
                // On its other pages the menu has no such button at that place, so first to the page Character.
                ?? ((f = Menu.On(s)) != null ? f.At(s, 764, 865) : (PointF?)null));
        }

        /// <summary>The round button "+9 MORE" at the end of the small icons at the bottom left. The game shows it when there are more than five. Its letters are often misread, so it is known by its shape: a pale disc.</summary>
        public static PointF? More(Bitmap game)
        {
            Rectangle part = new Rectangle(0, (int)(game.Height * .88), (int)(game.Width * .4), (int)(game.Height * .12)); int w = part.Width, h = part.Height; byte[] c;
            using (Bitmap b = game.Clone(part, PixelFormat.Format32bppRgb)) c = Bytes(b);
            Func<int, bool> pale = i => c[4 * i + 2] > 225 && c[4 * i + 1] > 215 && c[4 * i] > 190 && c[4 * i + 2] - c[4 * i] > 5;
            bool[] seen = new bool[w * h]; Stack<int> next = new Stack<int>();
            for (int i = 0; i < seen.Length; i++)
            {
                if (seen[i] || !pale(i)) continue;
                int count = 0, left = w, right = 0, top = h, bottom = 0; seen[i] = true; next.Push(i); List<int> piece = new List<int>();
                while (next.Count > 0)
                {
                    int at = next.Pop(), x = at % w, y = at / w; count++; piece.Add(at); left = Math.Min(left, x); right = Math.Max(right, x); top = Math.Min(top, y); bottom = Math.Max(bottom, y);
                    foreach (int to in new[] { x > 0 ? at - 1 : at, x < w - 1 ? at + 1 : at, y > 0 ? at - w : at, y < h - 1 ? at + w : at }) if (!seen[to] && pale(to)) { seen[to] = true; next.Push(to); }
                }
                // The game shows it at sizes from 60 to 120 percent. Below, the white letters MORE can touch it, so its width counts.
                int wide = right - left + 1; if (wide < game.Height * .025 || wide > game.Height * .075 || bottom - top + 1 < wide * .7) continue;
                // At the largest size the toolbar covers its right part. Then what is left of it is pressed.
                for (double size = wide; size < wide * 1.75 && size < game.Height * .075; size += Math.Max(1, wide * .05))
                {
                    double half = size / 2, mx = left + half, my = top + half; if (size < game.Height * .028) continue;
                    int inside = piece.Count(at => { double x = at % w + .5 - mx, y = at / w + .5 - my; return x * x + y * y <= half * half * 1.08; }), room = 0;
                    if (size > wide) { for (int y = 0; y < size; y++) for (int x = 0; x < wide; x++) { double dx = x + .5 - half, dy = y + .5 - half; if (dx * dx + dy * dy <= half * half) room++; } } else room = (int)(wide * wide * .785);
                    // A square of the toolbar has corners.
                    if (inside > room * (size > wide ? .6 : .51) && inside > count * .93) return new PointF((float)((left + wide / 2.0) / game.Width), (float)((part.Y + my) / game.Height));
                }
            }
            return null;
        }
        static byte[] Bytes(Bitmap b)
        {
            BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); byte[] c = new byte[4 * b.Width * b.Height];
            Marshal.Copy(d.Scan0, c, 0, c.Length); b.UnlockBits(d); return c;
        }

        /// <summary>The button of the menu in the bar at the top: six white dots around a seventh. Null when it is not there.</summary>
        public static PointF? Dots(Bitmap game)
        {
            int w = Math.Min(game.Width, 700), h = Math.Min(game.Height, 160); List<PointF> dots = new List<PointF>(); byte[] c;
            using (Bitmap part = game.Clone(new Rectangle(0, 0, w, h), PixelFormat.Format32bppRgb)) c = Bytes(part);
            bool[] seen = new bool[w * h]; Stack<int> next = new Stack<int>();
            Func<int, bool> white = i => c[4 * i] > 190 && c[4 * i + 1] > 190 && c[4 * i + 2] > 190;
            for (int i = 0; i < seen.Length; i++)
            {
                if (seen[i] || !white(i)) continue;
                int count = 0, left = w, right = 0, top = h, bottom = 0; double sx = 0, sy = 0; seen[i] = true; next.Push(i);
                while (next.Count > 0)
                {
                    int at = next.Pop(), x = at % w, y = at / w; count++; sx += x; sy += y; left = Math.Min(left, x); right = Math.Max(right, x); top = Math.Min(top, y); bottom = Math.Max(bottom, y);
                    foreach (int to in new[] { x > 0 ? at - 1 : at, x < w - 1 ? at + 1 : at, y > 0 ? at - w : at, y < h - 1 ? at + w : at }) if (!seen[to] && white(to)) { seen[to] = true; next.Push(to); }
                }
                int wide = right - left + 1, high = bottom - top + 1;
                if (wide >= 4 && wide <= 24 && Math.Abs(wide - high) <= 2 && count > wide * high * .6) dots.Add(new PointF((float)(sx / count), (float)(sy / count)));
            }
            foreach (PointF m in dots)
            {
                double[] far = dots.Select(p => Math.Sqrt((p.X - m.X) * (p.X - m.X) + (p.Y - m.Y) * (p.Y - m.Y))).Where(d => d > 0).OrderBy(d => d).Take(6).ToArray();
                if (far.Length == 6 && far[0] > 5 && far[5] < 40 && far[5] < far[0] * 1.3) return new PointF((m.X + .5f) / game.Width, (m.Y + .5f) / game.Height);
            }
            return null;
        }
    }
}
