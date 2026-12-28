using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Text.RegularExpressions;

namespace Cultivation
{
    /// <summary>One visit to the window "Bestiary" of the game.</summary>
    public class PityVisit
    {
        /// <summary>The window was open.</summary>
        public bool Opened;
        /// <summary>The boss that was asked for, or "" when its page was not found.</summary>
        public string Boss = "";
        /// <summary>How often it was slain, or -1 when that was not clear.</summary>
        public int Slain = -1;
        /// <summary>The drops with a pity, from the top to the bottom. What was not clear is left out.</summary>
        public Pity[] Rows = new Pity[0];
        /// <summary>How many lines have something in the column of the pity that is missing in `Rows`, because it was not clear. One more when the end of the table was not surely reached. 0: `Rows` is all there is.</summary>
        public int Unclear;
    }

    /// <summary>The way to the pity of a boss: menu, World, Bestiary. In the menu it presses only what it has read at its place, and in the window only a page name, a boss in the list and the X.</summary>
    public partial class Trip
    {
        static readonly Plan Beasts = new Plan(3, "Bestiary 961 233 Bosses 782 294 Mini-Bosses 960 294 Mini 912 294 -Bosses 992 294 Creatures 1138 294"),
            Land = new Plan(2, "Bestiary 802 507 Close 960 587 Character 764 865 Journey 894 868 World 1025 865 Settings 1156 868");
        /// <summary>The bars that show how far the list and the page of the boss are turned, and the part of the window where both are seen. At its edges the letters fade.</summary>
        const double ListBar = 866, PageBar = 1282, Upper = 335, Lower = 913, ClearTop = 366, ClearLow = 884;
        /// <summary>Letters that are smaller than this cannot be told from each other.</summary>
        const double Smallest = .62;

        /// <summary>The visit in the real game. Null when the user came back or the game could not be used. Without a name it does nothing.</summary>
        public static PityVisit Bestiary(IntPtr game, Func<Bitmap> look, Reader reader, Func<bool> wanted, string boss)
        {
            if (Plain(boss).Length < 4) return new PityVisit(); PityVisit v = null;
            Mouse.Stay(game, wanted, Again(look), hands => { v = new Trip(hands, reader).Pities(boss); return v != null; });
            return v;
        }

        /// <summary>Reads the page of this boss. Null when the user came back in the middle.</summary>
        public PityVisit Pities(string boss)
        {
            PityVisit v = new PityVisit(); if (Plain(boss).Length < 4) return v;
            skim = true;
            try
            {
                Fit f; if (Enter(Lands) && (f = rolled = Bosses()) != null)
                {
                    v.Opened = true; Votes slain = new Votes();
                    if (f.One >= Smallest && Choose(boss, f, slain)) { v.Boss = boss.Trim(); v.Rows = Drops(v.Boss, f, slain, out v.Unclear); v.Slain = Number(slain.Sure); }
                }
                Fold(rolled); return v;
            }
            catch (Back) { return null; }
        }

        /// <summary>The place of the open window, or null. The two names that stand far apart tell its size best.</summary>
        static Fit Unrolled(Sight s)
        {
            Fit f = Beasts.On(s); if (f == null) return null;
            Func<string, double, Word> at = (text, x) => s.Words.FirstOrDefault(w => w.Text == text && Math.Abs(w.At.X + w.At.Width / 2.0 - f.X - x * f.One) < 14 * f.One && Math.Abs(w.At.Y + w.At.Height / 2.0 - f.Y - 294 * f.One) < 10 * f.One);
            Word a = at("Bosses", 782), b = at("Creatures", 1138); if (a == null || b == null) return f;
            double left = a.At.X + a.At.Width / 2.0, one = (b.At.X + b.At.Width / 2.0 - left) / 356.5;
            return new Fit { One = one, X = left - 781.5 * one, Y = (a.At.Y + a.At.Height / 2.0 + b.At.Y + b.At.Height / 2.0) / 2 - 294 * one };
        }
        /// <summary>The place of the menu, when this word was read where it stands on the page World.</summary>
        static Fit Landed(Sight s, string word, double x, double y)
        {
            Fit f = Land.On(s); return f != null && s.Words.Any(w => Apart(Plain(word), Plain(w.Text), true) <= word.Length / 4 && Math.Abs(w.At.X + w.At.Width / 2.0 - f.X - x * f.One) < 14 * f.One && Math.Abs(w.At.Y + w.At.Height / 2.0 - f.Y - y * f.One) < 12 * f.One) ? f : null;
        }
        /// <summary>1: the game, 2: the menu on another page, 3: the menu on the page World, 4: the window "Bestiary". `next`: the button that leads on, or null.</summary>
        static int Lands(Sight s, out PointF? next)
        {
            next = null; if (Unrolled(s) != null) return 4; Fit f = Landed(s, "Bestiary", 802, 507); if (f != null) { next = f.At(s, 802, 475); return 3; }
            f = Menu.On(s) ?? Hexes.On(s) ?? Journey.On(s); next = f == null ? Dots(s.Game) : f.At(s, 1025, 865); return f == null ? 1 : 2;
        }
        /// <summary>The X of the open window or the middle of the open menu, or null.</summary>
        static PointF? Folds(Sight s) { Fit f = Unrolled(s); return f != null ? f.At(s, 1276, 235) : (f = Landed(s, "Close", 960, 587) ?? Landed(s, "Bestiary", 802, 507)) != null ? f.At(s, 960, 553) : (PointF?)null; }
        /// <summary>Closes the window and the menu. That nothing is open any more is believed only after two looks.</summary>
        void Fold(Fit open)
        {
            for (int n = 0, gone = 0; n < 5;)
            {
                // The first time its place is still known.
                PointF? at; bool window; using (Sight s = open != null ? Glance() : Peek()) { window = open != null || Unrolled(s) != null; at = open != null ? open.At(s, 1276, 235) : Folds(s) ?? Middle(s); open = null; }
                if (at == null) { if (++gone > 1) return; Rest(200); continue; }
                gone = 0; n++;
                // The X hangs on a tassel. That starts to swing when the mouse arrives, and the game loses a press at that moment.
                if (window) { if (!hands.Turn(at.Value, 0)) throw new Back(); Rest(450); }
                Press(at.Value); Rest(400);
            }
        }

        /// <summary>This trip looks for the window first, and at the whole middle of the game only when it is not there. The window has much more to read than its head.</summary>
        bool skim;
        void Head(Sight s) { double h = s.Game.Height / 1040.0, middle = s.Game.Width / 2.0; s.Words = Larger(reader, s.Game, new[] { 1.5, 2, 1.25 }[peeks++ % 3] / h, middle - 390 * h, 170 * h, middle + 390 * h, 440 * h); }
        /// <summary>Goes to the page "Bosses" of the window and gives its place, or null.</summary>
        Fit Bosses()
        {
            Fit before = null;
            for (int n = 0, pressed = 0; n < 12; n++)
            {
                if (n > 0) Rest(250); PointF tab;
                using (Sight s = Glance())
                {
                    Head(s); Fit f = Unrolled(s); if (f == null) continue;
                    // While it unrolls it is a little smaller and higher, and then all places in it would be wrong.
                    if (!Same(before, f)) { before = f; continue; }
                    // The name of the open page is golden, the others are gray.
                    double gold = 0; int dark = 0; for (double y = 284; y < 306; y++) for (double x = 737; x < 828; x++) { Color c = Dot(s.Game, f, x, y); if (c.R + c.G + c.B < 450) { gold += c.R - c.B; dark++; } }
                    if (dark > 0 && gold / dark > 40) return f; tab = f.At(s, 782, 294);
                }
                if (++pressed > 2) return null; Press(tab); before = null; Rest(300);
            }
            return null;
        }
        static bool Same(Fit a, Fit b) { return a != null && b != null && Math.Abs(a.One - b.One) < .006 * b.One && Math.Abs(a.X + 960 * a.One - b.X - 960 * b.One) < 2.5 * b.One && Math.Abs(a.Y + 294 * a.One - b.Y - 294 * b.One) < 2.5 * b.One; }
        /// <summary>The color at this place of the window.</summary>
        static Color Dot(Bitmap game, Fit f, double x, double y) { int u = (int)(f.X + x * f.One), v = (int)(f.Y + y * f.One); return u < 0 || v < 0 || u >= game.Width || v >= game.Height ? Color.White : game.GetPixel(u, v); }
        /// <summary>This bar reaches one end of its way, which is there.</summary>
        static bool Ended(Bitmap game, Fit f, double bar, double at) { int all = 0, tan = 0; for (double y = at; y < at + 9; y++) for (double x = bar - 1; x <= bar + 1; x++) { Color c = Dot(game, f, x, y); all++; if (c.R - c.B > 40) tan++; } return tan > all * .7; }

        /// <summary>The page has a bar at all. One that is short enough has none.</summary>
        static bool Barred(Bitmap game, Fit f, double bar) { int tan = 0; for (double y = 400; y < 910; y += 2) { Color c = Dot(game, f, bar, y); if (c.R - c.B > 40) tan++; } return tan > 12; }

        /// <summary>What was read for one thing, and how often. One look can misread a letter, so what counts is said twice at least, and hardly ever otherwise.</summary>
        class Votes
        {
            readonly List<string> all = new List<string>(); public void Add(string s) { if (!string.IsNullOrEmpty(s)) all.Add(s); }
            public string Best { get { return all.GroupBy(s => s).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault(); } }
            public string Sure { get { int most = all.Count(s => s == Best); return most > 1 && most >= 3 * (all.Count - most) ? Best : null; } }
            /// <summary>The same for a pity. A reading without its slash speaks for the one with the same digits, but where the slash stands has to be read too.</summary>
            public string Pity
            {
                get
                {
                    Func<string, int> like = s => all.Count(o => o == s || o == s.Replace("/", "")); string best = all.Where(s => s.Contains("/")).OrderByDescending(like).ThenByDescending(s => all.Count(o => o == s)).FirstOrDefault(); if (best == null) return null;
                    int most = like(best); return most >= (all.Count(s => s == best) > 1 ? 2 : 3) && most >= 3 * (all.Count - most) ? best : null;
                }
            }
            /// <summary>The one that resembles all others most, for a name that is read a little differently each time.</summary>
            public string Middle { get { return Sure ?? all.OrderBy(s => all.Sum(o => Apart(s, o, true))).FirstOrDefault(); } }
        }
        /// <summary>A line of words.</summary>
        class Verse { public List<Written> Words = new List<Written>(); public double Y; public string Text { get { return string.Join(" ", Words.Select(w => w.Text)); } } }
        /// <summary>The lines in this part of the window, from the top to the bottom.</summary>
        List<Verse> Read(Bitmap game, Fit f, double large, double left, double top, double right, double bottom)
        {
            List<Verse> all = new List<Verse>();
            foreach (Written w in Place(Larger(reader, game, large / f.One, f.X + left * f.One, f.Y + top * f.One, f.X + right * f.One, f.Y + bottom * f.One), f).OrderBy(w => w.Y))
            { Verse l = all.LastOrDefault(); if (l == null || w.Y - l.Y > 7) all.Add(l = new Verse { Y = w.Y }); l.Words.Add(w); l.Y = l.Words.Average(x => x.Y); }
            foreach (Verse l in all) l.Words = l.Words.OrderBy(w => w.Left).ToList(); return all;
        }

        /// <summary>Only the letters, and those that the reader takes for each other made the same: a small e is often read as c, and an H as Il.</summary>
        static string Plain(string s)
        {
            System.Text.StringBuilder to = new System.Text.StringBuilder();
            foreach (char c in (s ?? "").ToLowerInvariant()) { int n = "01958ehmw".IndexOf(c); if (n >= 0) to.Append(new[] { "o", "i", "g", "s", "b", "c", "ii", "rn", "vv" }[n]); else if (c == 'l') to.Append('i'); else if (char.IsLetter(c)) to.Append(c); }
            return to.ToString();
        }
        /// <summary>How many letters differ between `a` and the beginning of `b`, or all of it.</summary>
        static int Apart(string a, string b, bool whole)
        {
            int[] row = Enumerable.Range(0, b.Length + 1).ToArray();
            for (int i = 1; i <= a.Length; i++) { int[] next = new int[row.Length]; next[0] = i; for (int j = 1; j < row.Length; j++) next[j] = Math.Min(Math.Min(next[j - 1], row[j]) + 1, row[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1)); row = next; }
            return whole ? row[b.Length] : row.Min();
        }
        /// <summary>How far this name in the game is from the one that is asked for, or 99 when it is another one. "Han Bi-Ryeong" is asked for "Han Bi-Ryeong, the Dawn Sky".</summary>
        static int Far(string boss, string name) { string a = Plain(boss), b = Plain(name); int far = b.Length < 4 ? 99 : Apart(a, b, false); return far * 6 > a.Length ? 99 : far; }
        static bool Alike(string a, string b) { a = Plain(a); b = Plain(b); return a.Length > 0 && b.Length > 0 && Apart(a, b, true) * 8 <= Math.Max(a.Length, b.Length); }
        /// <summary>The name is read without a mistake, and what is asked for is all of it or all before its comma. Then no other boss can be meant.</summary>
        static bool Exact(string boss, string name)
        {
            if (Far(boss, name) != 0) return false; int left = Plain(boss).Length, n = 0; while (n < name.Length && left > 0) left -= Plain(name[n++].ToString()).Length;
            return left == 0 && (n == name.Length || name[n] == ',' || name[n] == '.');
        }

        /// <summary>One boss in the list at the left.</summary>
        class Foe { public string Name; public double Y; public string Slain; public bool Whole; }
        static List<Foe> Foes(Bitmap game, Fit f, List<Verse> lines)
        {
            List<List<Verse>> all = new List<List<Verse>>(); foreach (Verse l in lines) { if (all.Count == 0 || l.Y - all[all.Count - 1].Last().Y > 31) all.Add(new List<Verse>()); all[all.Count - 1].Add(l); }
            List<Foe> foes = new List<Foe>();
            foreach (List<Verse> of in all)
            {
                // The name is red. Below it stand the realm in gray and "10 slain" in gold.
                int end = of.FindIndex(l => !Reddish(game, f, l)); if (end == 0) continue; string slain = null;
                if (end > 0) { int at = of[end].Words.FindIndex(w => Regex.IsMatch(w.Text, @"\A[sS][l1Ii]a\w{1,3}\z")); if (at > 0) slain = Digits(of[end].Words[at - 1].Text); }
                List<Verse> name = end > 0 ? of.Take(end).ToList() : of; foes.Add(new Foe { Name = string.Join(" ", name.Select(l => l.Text)), Y = name[0].Y, Slain = slain, Whole = end > 0 });
            }
            return foes;
        }
        static bool Reddish(Bitmap game, Fit f, Verse l)
        {
            double red = 0; int dark = 0; Written w = l.Words[0]; for (double y = l.Y - 6; y <= l.Y + 6; y++) for (double x = w.Left; x < w.Right; x++) { Color c = Dot(game, f, x, y); if (c.G < 150) { red += c.R - Math.Max(c.G, c.B); dark++; } }
            return dark > 0 && red / dark > 20;
        }
        /// <summary>"1,461" as "1461", or null when it is no number. An S is left alone, because an 8 is read so as well as a 5.</summary>
        static string Digits(string s)
        {
            s = s.Replace('O', '0').Replace('o', '0').Replace('I', '1').Replace('l', '1').Replace('|', '1');
            return Regex.IsMatch(s, @"\A(\d{1,6}|\d{1,3}([.,]\d{3})+)\z") ? int.Parse(s.Replace(".", "").Replace(",", "")).ToString() : null;
        }
        static int Number(string s) { return s == null ? -1 : int.Parse(s); }

        /// <summary>How far the lines went up from one look to the next, or null when the two looks have too little in common.</summary>
        static double? Moved(List<Verse> before, List<Verse> now, double right)
        {
            Func<Verse, string> text = l => Plain(string.Concat(l.Words.Where(w => w.X < right).Select(w => w.Text))); List<double> all = new List<double>();
            var old = before.Select(l => new { Text = text(l), l.Y }).Where(l => l.Text.Length > 3).ToList();
            foreach (Verse l in now) { string t = text(l); if (t.Length > 3) all.AddRange(old.Where(o => Math.Abs(o.Text.Length - t.Length) < 4 && Apart(o.Text, t, true) * 6 <= t.Length).Select(o => o.Y - l.Y)); }
            List<double> most = all.Select(d => all.Where(o => Math.Abs(o - d) < 4).ToList()).OrderByDescending(g => g.Count).FirstOrDefault(); if (most == null || most.Count < 2) return null;
            // Lines that say the same, such as "Loose Immortal", agree on several ways. Then nobody can tell.
            double at = most.Average(); return all.Count(o => Math.Abs(o - at) >= 8) > 0 && all.Where(o => Math.Abs(o - at) >= 8).Max(d => all.Count(o => Math.Abs(o - d) < 4)) >= most.Count ? (double?)null : at;
        }
        /// <summary>How many notches show enough of the last look again. `moved`: what so many notches did.</summary>
        static int Notches(double moved, int notches) { return moved < 3 ? notches : Math.Max(1, Math.Min(4, (int)(300 * notches / moved))); }

        /// <summary>The page at the right belongs to this boss. `name`: how the list calls it, or null.</summary>
        bool Shown(Bitmap game, Fit f, string boss, string name, int look)
        {
            string head = ""; foreach (Verse l in Read(game, f, new[] { 1.5, 2, 1.25 }[look % 3], 888, 336, 1254, 430)) { if (l.Text.StartsWith("Boss") || l.Text.StartsWith("Great") || l.Text.Contains("/")) break; head += " " + l.Text; }
            return name == null ? Exact(boss, head.Trim()) : Far(boss, head) < 99 && Apart(Plain(name), Plain(head), false) * 5 <= Plain(name).Length;
        }
        /// <summary>Finds the boss in the list and presses it, until the page at the right shows its name. False when that does not work.</summary>
        bool Choose(string boss, Fit f, Votes slain)
        {
            PointF list, page;
            using (Sight s = Glance()) { list = f.At(s, 745, 620); page = f.At(s, 1085, 700); if (Shown(s.Game, f, boss, null, 0)) return true; }
            Foe best = null; int far = 99, step = 2, look = 0, pressed = 0; bool two = false, seen = false;
            for (int sweep = 0; sweep < 4; sweep++)
            {
                // It begins where the list was left, and later at its top.
                List<Verse> before = null; int still = 0; bool end = false, whole = sweep > 0;
                for (int n = 0; n < 30 && !end; n++)
                {
                    if (n + sweep > 0) { if (!hands.Turn(list, n == 0 ? 20 : -step)) throw new Back(); Rest(300); }
                    List<Verse> now; Foe found = null; PointF there = PointF.Empty;
                    using (Sight s = Glance())
                    {
                        now = Read(s.Game, f, new[] { 2, 1.5, 2.5 }[look++ % 3], 640, Upper, 861, Lower); end = Ended(s.Game, f, ListBar, 896); whole |= n == 0 && Ended(s.Game, f, ListBar, 338);
                        foreach (Foe b in Foes(s.Game, f, now))
                        {
                            int d = Far(boss, b.Name); if (d > 90) continue; bool inside = b.Y > 345 && b.Y < ClearLow, same = best != null && Alike(b.Name, best.Name);
                            // One that only resembles the name counts when no other boss in the whole list fits as well.
                            if (inside && (Exact(boss, b.Name) || seen && same && !two)) { found = b; there = f.At(s, 745, b.Y); break; }
                            if (!b.Whole) continue; if (d < far) { best = b; far = d; if (!same) two = false; } else if (d == far && !same) two = true;
                        }
                    }
                    if (found != null)
                    {
                        if (++pressed > 4) return false; Press(there);
                        for (int k = 0; k < 5; k++)
                        {
                            Rest(250); using (Sight s = Glance()) if (Shown(s.Game, f, boss, found.Name, k)) { slain.Add(found.Slain); return true; }
                            // The page may still be turned down.
                            if (k == 1 && !hands.Turn(page, 20)) throw new Back();
                        }
                        before = null; continue;
                    }
                    if (before != null) { double? moved = Moved(before, now, 861); if (moved == null) step = 1; else if (Math.Abs(moved.Value) < 3) end |= ++still > 1; else { still = 0; step = Notches(moved.Value, step); } }
                    before = now;
                }
                seen |= whole; if (seen && best == null && sweep > 1) return false;
            }
            return false;
        }

        /// <summary>One line of the table. `Y`: its place when the page is not turned.</summary>
        class Drop { public double Y; public Votes Name = new Votes(), Count = new Votes(); }
        /// <summary>The lines of the table that have a pity. Reads the open page down to its end, and once more from the top when something was not clear. `unclear`: how much is still missing then.</summary>
        Pity[] Drops(string boss, Fit f, Votes slain, out int unclear)
        {
            List<Drop> all = new List<Drop>(); int look = 0; bool whole = false; Func<Drop, bool> clear = d => d.Count.Pity != null && d.Name.Middle != null;
            for (int start = 0; start < 3; start++)
            {
                if (start > 0)
                {
                    // Perhaps the window itself was not where it seemed to be.
                    Fit now = Bosses(); if (now == null) break; if (Same(f, now)) all.RemoveAll(d => !clear(d)); else all.Clear(); f = now;
                }
                whole = Down(f, start, all, slain, ref look); if (whole && all.All(clear)) break;
            }
            unclear = all.Count(d => !clear(d)) + (whole ? 0 : 1);
            return all.Where(clear).OrderBy(d => d.Y).Select(d => { string[] n = d.Count.Pity.Split('/'); return new Pity { Boss = boss, Drop = d.Name.Middle, Now = int.Parse(n[0]), Most = int.Parse(n[1]) }; }).ToArray();
        }
        /// <summary>One way from the top of the page down. True when it surely reached the end.</summary>
        bool Down(Fit f, int start, List<Drop> all, Votes slain, ref int look)
        {
            PointF page; using (Sight s = Glance()) page = f.At(s, 1085, 700); int step = start == 0 ? 2 : 1, still = 0, bad = 0, turns = 0; double down = 0; List<Verse> before = null; bool turn = false, up = start > 0; begins = null;
            for (int n = 0; n < 60; n++)
            {
                if (up) { if (!hands.Turn(page, 20)) throw new Back(); Rest(400); up = false; }
                if (turn) { if (!hands.Turn(page, -step)) throw new Back(); turns++; Rest(300); }
                using (Sight s = Glance())
                {
                    List<Verse> now = Read(s.Game, f, new[] { 2, 1.5, 2.5 }[look++ % 3], 888, Upper, 1277, Lower); double? moved = before == null ? now.Count > 3 ? 0 : (double?)null : Moved(before, now, 1122);
                    // Nothing that is known: a bad look, or it went too far at once.
                    if (moved == null) { turn = false; if (++bad > 3) return false; Rest(200); continue; }
                    // The name of the boss stands at the top, unless the page is turned already.
                    if (before == null && now[0].Y < 343 && ++bad < 3) { up = true; continue; }
                    if (turn) { if (Math.Abs(moved.Value) < 3) still++; else { still = 0; step = Notches(moved.Value, step); } }
                    bad = 0; down += moved.Value; before = now; turn = true;
                    // The line below the table tells the end best. The bar can be wrong while the page of another boss is still laid out, so it counts only after the wheel has turned. The game sometimes loses a turn of the wheel, so a page that stands still is not enough while it has a bar.
                    bool end = now.Any(l => l.Words[0].X < 960 && Regex.IsMatch(l.Text, @"\bChances\b|\braised by\b")) || turns > 0 && Ended(s.Game, f, PageBar, 896) || still > 1 && !Barred(s.Game, f, PageBar);
                    Table(s.Game, f, now, down, end || still > 3, all, slain); if (end) return true; if (still > 3) return false;
                }
            }
            return false;
        }
        /// <summary>Where the first line of the table can stand when the page is not turned, as soon as that is known. Above it is text without any pity.</summary>
        double? begins;
        /// <summary>Adds what this look at the page says. `lines`: read from it already. What is not sure yet is read again at other sizes. `last`: the page does not go on below.</summary>
        void Table(Bitmap game, Fit f, List<Verse> lines, double down, bool last, List<Drop> all, Votes slain)
        {
            Verse kills = lines.FirstOrDefault(l => l.Words[0].X < 935 && Regex.IsMatch(l.Words[0].Text, @"\A[sS][l1Ii]a\w{1,3}\z"));
            if (kills != null && slain.Sure == null)
            {
                if (kills.Words.Count > 1 && kills.Words[1].Left < 955) slain.Add(Digits(kills.Words[1].Text));
                for (int n = 0; n < 3 && slain.Sure == null; n++) foreach (string said in Alone(game, f, 934, 48, kills.Y, n * .5, w => { string text = string.Concat(w.Select(x => x.Text)), d = Digits(text); return d == null || Math.Abs(w.Last().Right - w[0].Left - 8 * d.Length - 4 * (text.Length - d.Length)) > 5 ? null : d; })) slain.Add(said);
            }
            Verse head = lines.FirstOrDefault(l => l.Words.Any(w => w.X > 1110 && (w.Text == "pity" || w.Text == "chance")));
            if (head != null) begins = head.Y + 12 + down; else if (kills != null && begins == null) begins = kills.Y + 58 + down;
            double from = begins == null ? down > 2 ? ClearTop : Lower : down > 2 ? Math.Max(ClearTop, begins.Value - down) : begins.Value, to = last ? Lower : ClearLow; Func<double, bool> inside = y => y > from && y < to;
            Func<double, Drop> at = y => all.FirstOrDefault(d => Math.Abs(d.Y - y - down) < 12); Func<double, bool> sure = y => at(y) != null && at(y).Count.Pity != null;
            Action<double, string> count = (y, said) => { if (said == null || !inside(y)) return; Drop d = at(y); if (d == null) all.Add(d = new Drop { Y = y + down }); d.Count.Add(said); };
            Action<List<Verse>, Drop> name = (read, d) =>
            {
                // A long name has two lines, and the pity stands between them.
                d.Name.Add(Called(string.Join(" ", read.Where(l => inside(l.Y) && Math.Abs(l.Y + down - d.Y) < 24).Select(l => string.Join(" ", l.Words.Where(w => w.X < 1122).Select(w => w.Text))))));
            };
            foreach (Verse l in lines) count(l.Y, Count(l)); List<double> ink = Inked(game, f).Where(inside).ToList();
            // Something that lies over the window may hide a pity.
            foreach (Verse l in lines) if (inside(l.Y) && l.Words[0].X < 1122 && !ink.Any(y => Math.Abs(y - l.Y) < 14) && Covered(game, f, l.Y)) ink.Add(l.Y);
            foreach (double y in ink) if (at(y) == null) all.Add(new Drop { Y = y + down });
            // What is far down is seen again after the next turn. That is soon enough to read it more than once.
            Func<double, bool> leaves = y => last || y < ClearTop + 310;
            if (ink.Any(y => leaves(y) && !sure(y))) foreach (Verse l in Read(game, f, 3, 1203, Upper, 1277, Lower)) count(l.Y, Count(l));
            // The small ones are read best alone.
            foreach (double y in ink.Where(leaves)) for (int n = 0; n < 3 && !sure(y); n++) foreach (string said in Alone(game, f, 1208, 68, y, n * .5, Said)) count(y, said);
            List<Drop> here = all.Where(d => inside(d.Y - down)).ToList(); if (here.Count == 0) return;
            foreach (Drop d in here) name(lines, d); here.RemoveAll(d => d.Name.Sure != null || !leaves(d.Y - down)); if (here.Count == 0) return; List<Verse> again = Read(game, f, 2.4, 888, Upper, 1125, Lower); foreach (Drop d in here) name(again, d);
            foreach (Drop d in here) foreach (double large in new[] { 3, 3.5, 1.7 }) if (d.Name.Sure == null) name(Read(game, f, large, 888, d.Y - down - 27, 1125, d.Y - down + 27), d);
        }
        /// <summary>The pity in this line as "27/250", or only its digits "27250" when the slash was overlooked, or null when it is not clear.</summary>
        static string Count(Verse l) { List<Written> words = l.Words.Where(w => w.Left > 1200).ToList(); return words.Count == 0 || Math.Abs(words.Last().Right - 1270) > 5 ? null : Said(words); }
        static string Said(List<Written> words)
        {
            string all = string.Concat(words.Select(w => w.Text)).Replace('\'', '/');
            // The slash is often left out, but it leaves its gap.
            if (words.Count == 2 && all.All(char.IsLetterOrDigit) && words[1].Left - words[0].Right > 2.5 && words[1].Left - words[0].Right < 7) all = words[0].Text + "/" + words[1].Text;
            string[] n = all.Split('/'); string now = Digits(n[0]), most = n.Length == 2 ? Digits(n[1]) : null; if (n.Length > 2 || now == null || n.Length == 2 && (most == null || most == "0" || int.Parse(now) > int.Parse(most))) return null;
            // All digits are equally wide. So one that was overlooked shows.
            string digits = now + most; double wide = 8 * digits.Length + 4 + 4 * all.Count(c => c == ',' || c == '.'); return digits.Length < 2 || Math.Abs(words.Last().Right - words[0].Left - wide) > 5 ? null : most == null ? now : now + "/" + most;
        }
        /// <summary>Reads the number at this place alone, at three sizes and twice each. `more`: so much larger. `clear`: what the words say, or null.</summary>
        List<string> Alone(Bitmap game, Fit f, double start, double wide, double y, double more, Func<List<Written>, string> clear)
        {
            const double High = 22; double[] sizes = { 2 + more, 3 + more, 4 + more }; int w = (int)(2 * wide * sizes[2]) + 80, h = (int)sizes.Sum(k => High * k + 24) + 24;
            Rectangle part = Rectangle.Intersect(new Rectangle((int)(f.X + start * f.One), (int)(f.Y + (y - High / 2) * f.One), (int)(wide * f.One), (int)(High * f.One)), new Rectangle(Point.Empty, game.Size)); List<string> all = new List<string>(); if (part.Width < 10 || part.Height < 5) return all;
            using (Bitmap page = new Bitmap(w, h, PixelFormat.Format32bppRgb))
            {
                using (Graphics g = Graphics.FromImage(page))
                {
                    g.Clear(game.GetPixel(part.X, part.Y)); g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality; double top = 24;
                    foreach (double k in sizes) { for (int n = 0; n < 2; n++) g.DrawImage(game, new Rectangle((int)(20 + n * (wide * k + 30)), (int)top, (int)(wide * k), (int)(High * k)), part.X, part.Y, part.Width, part.Height, GraphicsUnit.Pixel); top += High * k + 24; }
                }
                List<Word> words = reader.Words(page).OrderBy(x => x.At.X).ToList(); double at = 24;
                foreach (double k in sizes)
                {
                    for (int n = 0; n < 2; n++)
                    {
                        double left = 20 + n * (wide * k + 30);
                        List<Written> own = words.Where(x => Math.Abs(x.At.Y + x.At.Height / 2.0 - at - High * k / 2) < High * k / 2 && x.At.X > left - 9 && x.At.Right < left + wide * k + 9).Select(x => new Written { Text = x.Text, Left = (x.At.X - left) / k, Right = (x.At.Right - left) / k }).ToList();
                        string said = own.Count == 0 ? null : clear(own); if (said != null) all.Add(said);
                    }
                    at += High * k + 24;
                }
            }
            return all;
        }
        /// <summary>The column of the pity shows neither paper nor letters here, but something with a color or something dark.</summary>
        static bool Covered(Bitmap game, Fit f, double y) { int all = 0, odd = 0; for (double v = y - 6; v <= y + 6; v++) for (double x = 1212; x < 1270; x += 2) { Color c = Dot(game, f, x, v); all++; int low = Math.Min(c.R, Math.Min(c.G, c.B)); if (low < 95 || Math.Max(c.R, Math.Max(c.G, c.B)) - low > 60) odd++; } return odd * 5 > all; }
        /// <summary>Where something is written in the column of the pity.</summary>
        static List<double> Inked(Bitmap game, Fit f)
        {
            List<double> all = new List<double>(); double first = -1, last = -1;
            for (double y = Upper; y < Lower + 9; y++)
            {
                // The mountains behind the lower lines are gray, so the letters are darker than what is around them.
                int dark = 0; if (y < Lower) { List<int> light = new List<int>(); for (double x = 1212; x < 1270; x += .5) { Color c = Dot(game, f, x, y); light.Add(c.R + c.G + c.B); } int paper = light.OrderBy(v => v).ElementAt(light.Count * 2 / 3); dark = light.Skip(56).Count(v => v < paper * .68); }
                if (dark > 1) { if (first < 0) first = y; last = y; } else if (first >= 0 && y - last > 3) { if (last - first > 5 && last - first < 24) all.Add((first + last) / 2); first = -1; }
            }
            return all;
        }
        /// <summary>The name of a drop without what stands behind it: how many of them come, such as "1-2" and "x2", and "(yours)".</summary>
        static string Called(string s) { s = Regex.Replace(s, @"\bthc\b", "the"); return Regex.Replace(Regex.Replace(s, @"[^\w\s'\-(),.:&+\u2013\u2014\u00D7]", "").Trim(), @"(\s+(\(y\S*|[xX\u00D7]\s?[\dIlOoSz]{1,3}|[\d.,IlOoS]{1,7}\s?[-.\u2013\u2014]\s?[\d.,IlOoS]{1,7}))+\z", "").Trim(' ', '.', ',', '-', '\u00B7'); }
    }
}
