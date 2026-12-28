using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Alchemy;
using Bosses;

/// <summary>Tests the eyes of the boss part. Without words it draws its own pictures. With a folder it looks at the recordings in it:
/// SightTest.exe picture.png ... tells what is seen in single pictures, SightTest.exe letters how sure letters are told apart, and
/// SightTest.exe folder [names] [looks a second] [height] [folder for notes and pictures] [a picture every so many seconds]</summary>
static class SightTest
{
    static int passed, failed;
    static void Check(string name, bool ok, string info = "")
    {
        if (ok) passed++; else failed++;
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name.PadRight(66) + " " + F(Clock.Elapsed.TotalSeconds, "0.0").PadLeft(5) + " s  " + info); Clock.Restart();
    }
    static readonly Stopwatch Clock = Stopwatch.StartNew();
    static string F(double v, string f = "0.##") { return v.ToString(f, CultureInfo.InvariantCulture); }

    static int Main(string[] a)
    {
        if (a.Length > 1) Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal;       // the game may be running, and what this starts is as modest
        if (a.Length > 0 && File.Exists(a[0])) return Pictures(a);
        if (a.Length > 0 && a[0] == "letters") return LetterTable();
        if (a.Length > 0) return Watch(a);
        foreach (int[] size in new[] { new[] { 1920, 1017 }, new[] { 1600, 900 }, new[] { 1280, 720 }, new[] { 2560, 1377 } }) Drawn(size[0], size[1]);
        Speed();
        Console.WriteLine(passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }

    // ---------------------------------------------------------------- drawn pictures
    /// <summary>A picture that is drawn like the game: all numbers are for a height of 1017, x counts from the middle.</summary>
    class Stage : IDisposable
    {
        public readonly Bitmap Picture; public readonly Graphics G; readonly double u, mid; readonly int w, h;
        public Stage(int w, int h, int look)
        {
            this.w = w; this.h = h; u = h / 1017.0; mid = w / 2.0; 
            string kept = w + " " + h + " " + look; int[] known; bool old = Grounds.TryGetValue(kept, out known);
            Picture = new Bitmap(w, h, PixelFormat.Format32bppRgb); if (old) Whole(Picture, known, true); G = Graphics.FromImage(Picture); G.SmoothingMode = SmoothingMode.AntiAlias; G.TextRenderingHint = TextRenderingHint.AntiAlias;
            if (old) return;
            // An evening, a night, a white flash and a black scene, with petals and stones on it.
            Color[] sky = { Color.FromArgb(214, 150, 160), Color.FromArgb(40, 25, 90), Color.FromArgb(244, 250, 255), Color.Black }, floor = { Color.FromArgb(200, 125, 105), Color.FromArgb(120, 70, 110), Color.FromArgb(150, 215, 250), Color.FromArgb(24, 16, 14) };
            using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, w, h), sky[look], floor[look], 90)) G.FillRectangle(b, 0, 0, w, h);
            Random r = new Random(look + 7);
            for (int n = 0; n < 60; n++)
            {
                Color c = look == 3 ? Color.FromArgb(40 + r.Next(40), 20, 25) : look == 2 ? Color.FromArgb(200 + r.Next(50), 230, 255) : r.Next(2) == 0 ? Color.FromArgb(235, 130 + r.Next(60), 180) : Color.FromArgb(60 + r.Next(90), 40 + r.Next(40), 40 + r.Next(50));
                double s = 10 + r.Next(90); using (Brush b = new SolidBrush(c)) G.FillEllipse(b, r.Next(w), r.Next(h), (float)(s * u), (float)(s * u * .6));
            }
            G.Flush(); Grounds[kept] = known = new int[w * h]; Whole(Picture, known, false);
        }
        static readonly Dictionary<string, int[]> Grounds = new Dictionary<string, int[]>(); static readonly Pic Seen = new Pic();
        static void Whole(Bitmap b, int[] px, bool write)
        {
            BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), write ? ImageLockMode.WriteOnly : ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
            if (write) Marshal.Copy(px, 0, d.Scan0, b.Width * b.Height); else Marshal.Copy(d.Scan0, px, 0, b.Width * b.Height);
            b.UnlockBits(d);
        }
        public void Disc(double x, double y, double r, Color c) { using (Brush b = new SolidBrush(c)) G.FillEllipse(b, (float)(mid + (x - r) * u), (float)((y - r) * u), (float)(2 * r * u), (float)(2 * r * u)); }
        public void Ring(double x, double y, double r, double thick, Color c, double from = 0, double sweep = 360) { using (Pen q = new Pen(c, (float)(thick * u))) G.DrawArc(q, (float)(mid + (x - r) * u), (float)((y - r) * u), (float)(2 * r * u), (float)(2 * r * u), (float)from, (float)sweep); }
        public void Box(double x, double y, double x1, double y1, Color c) { using (Brush b = new SolidBrush(c)) G.FillRectangle(b, (float)(mid + x * u), (float)(y * u), (float)((x1 - x) * u), (float)((y1 - y) * u)); }
        /// <summary>Text of this height of its capital letters, with its middle here, or its left end.</summary>
        public void Text(string s, double x, double y, double tall, Color c, string font, FontStyle style = FontStyle.Bold, bool left = false, Color? edge = null, double most = 0)
        {
            using (GraphicsPath p = new GraphicsPath()) using (FontFamily f = new FontFamily(font)) using (Brush b = new SolidBrush(c))
            {
                p.AddString(s, f, (int)style, 100, PointF.Empty, StringFormat.GenericTypographic); RectangleF a = p.GetBounds(); float k = (float)(tall * u / CapHeight(f, style));
                using (Matrix m = new Matrix()) { m.Translate((float)(mid + x * u), (float)(y * u)); m.Scale(most > 0 && a.Width * k > most * u ? (float)(most * u / a.Width) : k, k); m.Translate(left ? -a.X : -a.X - a.Width / 2, -a.Y - a.Height / 2); p.Transform(m); }
                if (edge != null) using (Pen q = new Pen(edge.Value, (float)(3 * u))) { q.LineJoin = LineJoin.Round; G.DrawPath(q, p); }
                G.FillPath(b, p);
            }
        }
        static float CapHeight(FontFamily f, FontStyle style) { using (GraphicsPath p = new GraphicsPath()) { p.AddString("E", f, (int)style, 100, PointF.Empty, StringFormat.GenericTypographic); return p.GetBounds().Height; } }

        public void Gauge()
        {
            foreach (int s in new[] { -1, 1 })
            {
                double a = s < 0 ? -230 : 45, b = s < 0 ? -45 : 230;
                Box(a, 842, b, 896, Color.FromArgb(236, 220, 200)); Box(a, 848, b, 889, Color.FromArgb(62, 35, 14)); Box(a, 859, b, 879, s < 0 ? Color.FromArgb(56, 102, 150) : Color.FromArgb(168, 48, 46));
            }
            Disc(0, 866, 50, Color.FromArgb(230, 220, 208)); Text("BREAK", 0, 866, 14, Color.FromArgb(120, 90, 30), "Times New Roman");
        }
        public void Bar(double health, double lost, string name)
        {
            Box(-380, 40, 380, 84, Color.FromArgb(178, 124, 62)); Box(-377, 44, 377, 79, Color.FromArgb(84, 60, 58));
            Box(-375.5, 44, -375.5 + 751 * (health + lost), 79, Color.FromArgb(124, 38, 38)); Box(-375.5, 44, -375.5 + 751 * health, 79, Color.FromArgb(172, 12, 10));
            Text("5No / 10No", 0, 64, 12, Color.FromArgb(200, 170, 130), "Times New Roman", FontStyle.Regular);
            Text(name, 0, 20, 14, Color.FromArgb(205, 170, 120), "Georgia", FontStyle.Bold, false, Color.FromArgb(35, 22, 10));
        }
        /// <summary>petals: how far they are, or 0. ring: the radius of a plain ring that closes in, or 0. fill: a check with many presses that is so full, or -1.</summary>
        public void Check(string sign, string font, double petals, double ring, double fill, double r = 36)
        {
            Color pink = Color.FromArgb(255, 160, 190), plum = Color.FromArgb(90, 30, 60);
            if (fill >= 0) { Ring(0, 854, 83.5, 7, Color.FromArgb(170, 20, 15, 12)); if (fill > 0) Ring(0, 854, 83.5, 4, Color.FromArgb(255, 190, 212), -90, 360 * fill); }
            else for (int k = 0; k < 5; k++) Ring(45 * Math.Cos((72 * k - 18) * Math.PI / 180), 854 + 45 * Math.Sin((72 * k - 18) * Math.PI / 180), 28, 2, Color.FromArgb(petals > 0 ? 200 : 0, 255, 235, 235));
            if (petals > 0) for (int k = 0; k < 5; k++)
            {
                double a = (-18 + .67 * (petals - 45) + 72 * k) * Math.PI / 180, x = petals * Math.Cos(a), y = 854 + petals * Math.Sin(a), q = 28.5 + .075 * (petals - 45); Disc(x, y, q + 1.2, plum); Disc(x, y, q - 1.2, pink);
            }
            if (ring > 0) Ring(0, 854, ring, 4, Color.FromArgb(120, 230, 255));
            Disc(0, 854, r + 1.5, Color.FromArgb(255, 205, 215)); Disc(0, 854, r - 1.5, Color.FromArgb(30, 22, 20));
            if (sign == "...") for (int k = -1; k <= 1; k++) Disc(k * 10.5, 864, 3, Color.FromArgb(245, 235, 220)); else Text(sign, 0, 854, 21, Color.FromArgb(245, 235, 220), font);
        }
        /// <summary>v: 1 when the camera is far away. x, y: the middle of its circle.</summary>
        public void Prompt(double x, double y, double v, string one, string two, double fill)
        {
            double l = x - 17 * v, t = y - 17.5 * v;
            Box(l, t, l + 170 * v, t + 35 * v, Color.FromArgb(184, 146, 88)); Box(l + 1.5 * v, t + 1.2 * v, l + 168.5 * v, t + 33.8 * v, Color.FromArgb(246, 238, 226));
            Box(l + 8 * v, t + 30.4 * v, l + 162 * v, t + 31.8 * v, Color.FromArgb(214, 206, 193)); if (fill > 0) Box(l + 8 * v, t + 30.4 * v, l + (8 + 154 * fill) * v, t + 31.8 * v, Color.FromArgb(180, 152, 102));
            Disc(x, y, 12.5 * v, Color.FromArgb(28, 22, 18)); Text("E", x, y, 8.5 * v, Color.FromArgb(230, 205, 150), "Times New Roman", FontStyle.Regular);
            Text(one, l + 36 * v, t + 10.5 * v, 6 * v, Color.FromArgb(150, 135, 125), "Times New Roman", FontStyle.Regular, true, null, 126 * v); Text(two, l + 36 * v, t + 22.5 * v, 8 * v, Color.FromArgb(50, 40, 30), "Times New Roman", FontStyle.Bold, true, null, 126 * v);
        }
        public void Lock(double x, double y, double gap)
        {
            Color c = Color.FromArgb(232, 206, 156); Ring(x, y, 17.6, 2.4, c, gap + 25, 200); Ring(x, y, 17.6, 1.7, c, gap + 220, 115);
            for (int k = 0; k < 3; k++) { double a = (gap * .5 + 120 * k) * Math.PI / 180; for (double d = 22; d <= 25; d++) Disc(x + d * Math.Cos(a), y + d * Math.Sin(a), .9, c); }
        }
        public void Arena(double x, double y, double r, double way, bool rocks, bool red = false)
        {
            Box(-2000, 0, 2000, 1017, (red ? Color.FromArgb(229, 172, 165) : Color.FromArgb(230, 205, 210))); Disc(x, y, 3.45 * r, (red ? Color.FromArgb(176, 106, 84) : Color.FromArgb(205, 140, 120))); double a = way * Math.PI / 180;
            if (rocks) { for (int k = -2; k <= 2; k++) Disc(x + 4 * r * Math.Cos(a + .11 * k), y + 4 * r * Math.Sin(a + .11 * k), .42 * r, (red ? Color.FromArgb(122, 98, 58) : Color.FromArgb(138, 124, 86))); for (int k = -9; k <= 9; k++) Disc(x + 3.5 * r * Math.Cos(a + .011 * k), y + 3.5 * r * Math.Sin(a + .011 * k), .05 * r, Color.FromArgb(200, 78, 42)); }
            for (int k = 0; k < 5; k++) Disc(x + .55 * r * Math.Cos((72 * k - 18) * Math.PI / 180), y + .55 * r * Math.Sin((72 * k - 18) * Math.PI / 180), .46 * r, red ? k < 2 || k == 4 ? Color.FromArgb(222, 152, 150) : Color.FromArgb(201, 125, 138) : Color.FromArgb(232, 150, 190));
            Disc(x, y, .5 * r, red ? Color.FromArgb(200, 118, 128) : Color.FromArgb(232, 150, 190)); Disc(x, y, .235 * r, red ? Color.FromArgb(214, 168, 152) : Color.FromArgb(228, 208, 202)); Gauge();
        }
        public Pic Pic() { G.Flush(); Take(Picture, Seen); return Seen; }
        public void Dispose() { G.Dispose(); Picture.Dispose(); }
    }

    static bool Close(Point? p, double x, double y, double off) { return p != null && Math.Abs(p.Value.X - x) <= off && Math.Abs(p.Value.Y - y) <= off; }
    static void Drawn(int w, int h)
    {
        string at = w + " x " + h + ": "; double u = h / 1017.0, mid = w / 2.0; Sight sight = new Sight(); Seen s; List<string> slips = new List<string>(); int n = 0;
        // The letters of checks, in a font the eyes do not know, on four backgrounds.
        string font = new[] { "Book Antiqua", "Sylfaen" }.FirstOrDefault(f => FontFamily.Families.Any(q => q.Name == f)) ?? "Times New Roman";
        foreach (string c in new[] { "E", "F", "Q", "R", "G", "T", "X", "C", "V", "Z", "1", "2", "3", "4" })
            for (int look = 0; look < 4; look++)
                using (Stage g = new Stage(w, h, look))
                {
                    g.Check(c, font, 45 + 30 * look, 0, -1, 33 + 2 * look); sight = Fresh(sight); s = sight.Look(g.Pic()); n++;
                    if (s.Check == null || s.Check.Key != c[0] || s.Check.Mash || !s.Scene || s.Bar || s.Ticket != null) slips.Add(c + " on " + look + ": " + Words(s));
                }
        Check(at + "letters in checks", slips.Count == 0, n - slips.Count + " of " + n + " " + string.Join(", ", slips.Take(3))); slips.Clear();
        List<double> far = new List<double>();
        foreach (double d in new[] { 160.0, 130, 100, 70, 45 }) using (Stage g = new Stage(w, h, 0)) { g.Check("F", "Georgia", d, 0, -1); s = Fresh(sight).Look(g.Pic()); far.Add(s.Check == null ? -1 : s.Check.Far); }
        Check(at + "petals come home", far.Zip(new[] { .04, .29, .54, .79, 1 }, (a, b) => Math.Abs(a - b)).All(d => d < .04), List(far)); far.Clear();
        foreach (double d in new[] { 150.0, 110, 70 }) using (Stage g = new Stage(w, h, 1)) { g.Check("E", "Georgia", 0, d, -1); s = Fresh(sight).Look(g.Pic()); far.Add(s.Check == null || s.Check.Mash ? -1 : s.Check.Far); }
        Check(at + "a plain ring closes in", far[0] >= 0 && far[0] < .2 && far[1] > far[0] + .2 && far[2] > far[1] + .2, List(far)); far.Clear();
        foreach (double d in new[] { 0, .15, .5, .9 }) using (Stage g = new Stage(w, h, 0)) { g.Check("E", "Georgia", 0, 0, d); s = Fresh(sight).Look(g.Pic()); far.Add(s.Check == null || !s.Check.Mash ? -1 : s.Check.Far); }
        Check(at + "many presses", far.Zip(new[] { 0, .15, .5, .9 }, (a, b) => Math.Abs(a - b)).All(d => d < .04), List(far));
        using (Stage g = new Stage(w, h, 0)) { g.Check("...", "Georgia", 0, 0, .3); s = Fresh(sight).Look(g.Pic()); Check(at + "three points", s.Check != null && s.Check.Key == '.' && s.Check.Mash, Words(s)); }
        for (int look = 0; look < 4; look++) using (Stage g = new Stage(w, h, look)) { s = Fresh(sight).Look(g.Pic()); if (s.Check != null || s.Bar || !s.Scene || s.Lock != null || s.Ticket != null || s.Skip != null) slips.Add(look + ": " + Words(s)); }
        Check(at + "nothing in a plain scene", slips.Count == 0, string.Join(", ", slips)); slips.Clear();
        foreach (double v in new[] { 1, .73, .5, .21, .04, 0 })
            using (Stage g = new Stage(w, h, (int)(v * 10) % 3))
            {
                g.Gauge(); g.Bar(v, Math.Min(.08, 1 - v), "Han Bi-Ryeong, the Dawn Sky"); s = Fresh(sight).Look(g.Pic());
                if (!s.Bar || s.Scene || Math.Abs(s.Health - v) > .03 || s.Check != null) slips.Add(v + ": " + Words(s));
            }
        Check(at + "the bar within 3 %", slips.Count == 0, string.Join(", ", slips)); slips.Clear();
        n = 0; int seen = 0;
        for (int look = 0; look < 4; look++)
            for (int gap = 0; gap < 360; gap += 45)
                using (Stage g = new Stage(w, h, look))
                {
                    double x = -200 + gap, y = 300 + gap; g.Gauge(); g.Bar(.6, 0, "X"); g.Lock(x, y, gap); s = Fresh(sight).Look(g.Pic()); n++;
                    if (Close(s.Lock, mid + x * u, y * u, 3)) seen++; else if (s.Lock != null) slips.Add(look + " " + gap + ": " + At(s.Lock));
                }
        Check(at + "the lock, never at a wrong place", slips.Count == 0 && seen >= .85 * n, seen + " of " + n + " " + string.Join(", ", slips)); slips.Clear();
        if (!new Reader().Works) { Console.WriteLine("     no text reader on this PC: the prompt is not tested"); return; }
        foreach (int look in new[] { 0, 1, 3 })
            using (Stage g = new Stage(w, h, look))
            {
                double x = mid / u - 74; g.Text("Skip", x, 898, 12, Color.FromArgb(240, 205, 228), "Georgia", FontStyle.Regular, false, Color.FromArgb(58, 24, 50));
                Pic p = g.Pic(); Fresh(sight); Point? found = null; for (int k = 0; k < 7 && found == null; k++) found = sight.Look(p).Skip;
                bool first = Close(found, w - 74 * u, 898 * u, 8 * u), again = Close(sight.Look(p).Skip, w - 74 * u, 898 * u, 8);
                using (Stage other = new Stage(w, h, look)) if (!first || !again || sight.Look(other.Pic()).Skip != null) slips.Add(look + ": " + first + " " + again + " " + At(found) + " " + sight.Told);
            }
        Check(at + "the word Skip comes and goes", slips.Count == 0, string.Join(", ", slips)); slips.Clear();
        foreach (double v in new[] { 1, 1.4 })
            foreach (double fill in new[] { 0, .4, 1 })
                using (Stage g = new Stage(w, h, 0))
                {
                    g.Gauge(); g.Prompt(-60, 430, v, "Call him back (Nightmare)", "Burn a Boss Summon Ticket", fill); Pic p = g.Pic(); Fresh(sight); s = sight.Look(p); for (int k = 0; k < 9 && s.Ticket == null; k++) s = sight.Look(p);      // small words can need a second reading
                    if (!Close(s.Ticket, mid - 60 * u, 430 * u, 2) || Math.Abs(s.TicketFull - fill) > .04 || s.TicketKey != 'E' && s.TicketKey != '?' || s.Scene || s.Lock != null) slips.Add(v + " " + fill + ": " + Words(s) + " " + sight.Told);
                }
        Check(at + "the prompt of the ticket", slips.Count == 0, string.Join(", ", slips)); slips.Clear();
        foreach (string other in new[] { "Talk to the old gatekeeper", "Enter the hall of the boss", "Leave the arena now, friend" })
            using (Stage g = new Stage(w, h, 0)) { g.Gauge(); g.Prompt(-60, 430, 1.2, "Someone (Nightmare)", other, 0); sight = Fresh(sight); Pic p = g.Pic(); for (int k = 0; k < 9; k++) { s = sight.Look(p); if (s.Ticket != null) { slips.Add(other); break; } } }
        Check(at + "another prompt is no ticket", slips.Count == 0, string.Join(", ", slips)); slips.Clear();
        foreach (double way in new[] { 126.0, -12, 28, 200 })
            using (Stage g = new Stage(w, h, 0))
            {
                g.Arena(60, 400, 95, way, true); Map m = sight.Above(g.Pic()); double a = way * Math.PI / 180;
                if (m == null || Math.Abs(m.Middle.X - mid - 60 * u) > 3 || Math.Abs(m.Middle.Y - 400 * u) > 3 || Math.Abs(m.Gate.X - mid - (60 + 332 * Math.Cos(a)) * u) > 25 * u || Math.Abs(m.Gate.Y - (400 + 332 * Math.Sin(a)) * u) > 25 * u) slips.Add(way + ": " + (m == null ? "nothing" : m.Middle + " " + m.Gate));
            }
        Check(at + "the arena from above", slips.Count == 0, string.Join(", ", slips)); slips.Clear();
        // While the Heart Demon is in the world, all light is red: the sky is pink, and some petals are nearly orange.
        foreach (double way in new[] { 126.0, -12, 28, 200 })
            using (Stage g = new Stage(w, h, 0))
            {
                g.Arena(60, 400, 95, way, true, true); Map m = sight.Above(g.Pic()); double a = way * Math.PI / 180;
                if (m == null || Math.Abs(m.Middle.X - mid - 60 * u) > 4 || Math.Abs(m.Middle.Y - 400 * u) > 4 || Math.Abs(m.Gate.X - mid - (60 + 332 * Math.Cos(a)) * u) > 25 * u || Math.Abs(m.Gate.Y - (400 + 332 * Math.Sin(a)) * u) > 25 * u) slips.Add(way + ": " + (m == null ? "nothing" : m.Middle + " " + m.Gate));
            }
        Check(at + "the arena in red light", slips.Count == 0, string.Join(", ", slips)); slips.Clear();
        using (Stage g = new Stage(w, h, 0)) { g.Arena(60, 400, 95, 0, false); Map m = sight.Above(g.Pic()); Check(at + "without its gate", m != null && m.Gate.IsEmpty, m == null ? "nothing" : m.Middle + " " + m.Gate); }
        using (Stage g = new Stage(w, h, 0)) Check(at + "no arena", sight.Above(g.Pic()) == null);
    }
    /// <summary>The eyes remember a little from picture to picture. Each drawn picture is a new one to them.</summary>
    static Sight Fresh(Sight s) { s.Forget(); return s; }
    static string List(IEnumerable<double> v) { return string.Join(" ", v.Select(d => F(d))); }

    static void Speed()
    {
        Sight sight = new Sight();
        using (Stage g = new Stage(1920, 1017, 0))
        {
            Pic p = g.Pic(); for (int n = 0; n < 30; n++) sight.Look(p);
            double t = Mine(); int before = GC.CollectionCount(0); for (int n = 0; n < 300; n++) sight.Look(p);
            Check("a look takes less than 8 ms", (Mine() - t) / 300 < 8, F((Mine() - t) / 300) + " ms, garbage collected " + (GC.CollectionCount(0) - before) + " times in 300 looks");
        }
    }

    /// <summary>Which letters are told apart, in fonts and sizes that the eyes do not know.</summary>
    static int LetterTable()
    {
        Letters l = new Letters(); int good = 0, none = 0, bad = 0; Dictionary<string, int> slips = new Dictionary<string, int>(), sizes = new Dictionary<string, int>();
        foreach (string font in new[] { "Garamond", "Book Antiqua", "Sylfaen", "Century", "Bodoni MT", "Californian FB", "Baskerville Old Face", "Perpetua", "Segoe UI", "Arial" })
            foreach (FontStyle style in new[] { FontStyle.Regular, FontStyle.Bold })
                using (Font f = new Font(font, 96, style, GraphicsUnit.Pixel))
                {
                    if (f.Name != font) continue;
                    foreach (int tall in new[] { 9, 12, 16, 20, 24 })
                        foreach (char c in "EFQRGTXCVZ1234")
                        {
                            float[] v; int n = Glyph(c, f, tall, out v);
                            char got = l.Read(v, n, 0, 0, n, n);
                            if (got == c) good++; else if (got == '?') none++; else { bad++; string k = c + ">" + got; int z; slips.TryGetValue(k, out z); slips[k] = z + 1; sizes.TryGetValue(font + tall, out z); sizes[font + tall] = z + 1; }
                        }
                }
        Console.WriteLine("right " + good + ", not sure " + none + ", wrong " + bad + "  " + string.Join(" ", slips.OrderByDescending(s => s.Value).Select(s => s.Key + s.Value)) + "  " + string.Join(" ", sizes.OrderByDescending(s => s.Value).Take(8).Select(s => s.Key + ":" + s.Value)));
        return 0;
    }
    /// <summary>A letter of this height in pixels, as soft as the game draws it, in a square of ink.</summary>
    static int Glyph(char c, Font f, int tall, out float[] v)
    {
        const int Big = 160; int n = 2 * tall;
        using (Bitmap b = new Bitmap(Big, Big, PixelFormat.Format32bppRgb)) using (Graphics g = Graphics.FromImage(b))
        {
            g.Clear(Color.Black); g.TextRenderingHint = TextRenderingHint.AntiAlias; g.DrawString(c.ToString(), f, Brushes.White, 20, 15);
            Pic p = new Pic(); Take(b, p); int top = Big, low = 0, left = Big, right = 0;
            for (int y = 0; y < Big; y++) for (int x = 0; x < Big; x++) if ((p.Px[y * Big + x] & 255) > 128) { top = Math.Min(top, y); low = Math.Max(low, y); left = Math.Min(left, x); right = Math.Max(right, x); }
            double k = (low - top + 1.0) / tall, x0 = (left + right) / 2.0 - k * n / 2 + .3 * k, y0 = (top + low) / 2.0 - k * n / 2 + .4 * k; v = new float[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                double s = 0;
                for (int q = 0; q < 64; q++) { int ax = (int)(x0 + (x + (q % 8 + .5) / 8) * k), ay = (int)(y0 + (y + (q / 8 + .5) / 8) * k); if (ax >= 0 && ay >= 0 && ax < Big && ay < Big) s += (p.Px[ay * Big + ax] & 255) / 255.0; }
                v[y * n + x] = (float)(s / 64);
            }
        }
        return n;
    }

    // ---------------------------------------------------------------- the recordings
    /// <summary>What is seen in single pictures, each looked at several times.</summary>
    static int Pictures(string[] files)
    {
        Sight sight = new Sight();
        foreach (string f in files)
        {
            Pic p = new Pic();
            using (Bitmap from = new Bitmap(f)) using (Bitmap b = new Bitmap(from.Width, from.Height, PixelFormat.Format32bppRgb))
            {
                using (Graphics g = Graphics.FromImage(b)) g.DrawImage(from, new Rectangle(0, 0, b.Width, b.Height));
                Take(b, p);
            }
            Seen s = null; Stopwatch t = Stopwatch.StartNew(); double first = 0, mine = 0;
            for (int n = 0; n < 101; n++) { s = sight.Look(p); if (n == 0) { first = t.Elapsed.TotalMilliseconds; t.Restart(); mine = Mine(); } }
            mine = (Mine() - mine) / 100;
            string name, grade, told = sight.Told; double each = t.Elapsed.TotalMilliseconds / 100; sight.Name(p, out name, out grade); Map m = sight.Above(p);
            Console.WriteLine(Path.GetFileName(f) + ": " + Words(s) + "  \"" + name + "\" \"" + grade + "\"" + (m == null ? "" : "  from above " + m.Middle + " " + m.Gate) + "  " + F(first) + " then " + F(each) + " ms, own time " + F(mine) + "  " + told + " " + sight.Told);
        }
        return 0;
    }
    [DllImport("kernel32.dll")] static extern IntPtr GetCurrentThread();
    [DllImport("kernel32.dll")] static extern bool GetThreadTimes(IntPtr thread, out long a, out long b, out long kernel, out long user);
    /// <summary>The milliseconds this thread really worked: the PC may be busy with the game.</summary>
    static double Mine() { long a, b, k, u; GetThreadTimes(GetCurrentThread(), out a, out b, out k, out u); return (k + u) / 1e4; }
    static void Take(Bitmap b, Pic p)
    {
        p.Size(b.Width, b.Height);
        BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); Marshal.Copy(d.Scan0, p.Px, 0, b.Width * b.Height); b.UnlockBits(d);
        for (int n = 0, all = p.W * p.H; n < all; n++) p.Px[n] &= 0xFFFFFF;
    }
    static string Words(Seen s)
    {
        return (s.Bar ? "bar " + F(s.Health, "0.000") : "no bar") + (s.Scene ? "  scene" : "") + (s.Skip != null ? "  skip" : "") + (s.Check != null ? "  check " + s.Check.Key + (s.Check.Mash ? " many " : " once ") + F(s.Check.Far) : "")
            + (s.Lock != null ? "  lock " + At(s.Lock) : "") + (s.Ticket != null ? "  ticket " + s.TicketKey + " " + F(s.TicketFull) : "");
    }

    static string At(Point? p) { return p == null ? "" : p.Value.X + " " + p.Value.Y; }
    static int Watch(string[] a)
    {
        string names = a.Length > 1 ? a[1] : "all", fps = a.Length > 2 ? a[2] : "30", height = a.Length > 3 ? a[3] : "0", notes = a.Length > 4 ? a[4] : null;
        double every = a.Length > 5 ? double.Parse(a[5], CultureInfo.InvariantCulture) : 0;
        string script = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "bossfeed.py");
        ProcessStartInfo i = new ProcessStartInfo("python", "\"" + script + "\" \"" + a[0].TrimEnd('\\') + "\" " + names + " " + fps + " " + height) { UseShellExecute = false, RedirectStandardOutput = true };
        Sight sight = new Sight(); Pic p = new Pic(); Stopwatch t = new Stopwatch();
        string clip = ""; StreamWriter to = null; List<double> took = new List<double>(), all = new List<double>(); double next = 0;
        Dictionary<string, string> was = new Dictionary<string, string>(); Dictionary<string, double> since = new Dictionary<string, double>();
        using (Process run = Process.Start(i))
        using (BinaryReader from = new BinaryReader(run.StandardOutput.BaseStream))
        {
            byte[] raw = new byte[0]; double time = 0;
            while (true)
            {
                byte[] head = from.ReadBytes(4);
                string name = head.Length < 4 ? null : Encoding.UTF8.GetString(from.ReadBytes(BitConverter.ToInt32(head, 0)));
                if (name != clip && clip != "")
                {
                    foreach (string k in was.Keys.ToList()) Say(clip, k, was[k], since[k], time);
                    was.Clear(); since.Clear();
                    Console.WriteLine(clip + "  " + took.Count + " looks, " + F(took.Average()) + " ms each, slowest " + F(took.Max()) + " ms, 99 % under " + F(took.OrderBy(v => v).ElementAt((int)(.99 * (took.Count - 1)))) + " ms");
                    all.AddRange(took); took.Clear(); next = 0;
                    if (to != null) { to.Dispose(); to = null; }
                }
                if (name == null) break;
                clip = name; time = from.ReadDouble(); int w = from.ReadInt32(), h = from.ReadInt32();
                if (raw.Length != w * h * 4) raw = new byte[w * h * 4];
                for (int n = 0; n < raw.Length; ) { int got = from.Read(raw, n, raw.Length - n); if (got <= 0) return 2; n += got; }
                p.Size(w, h); Buffer.BlockCopy(raw, 0, p.Px, 0, raw.Length);
                for (int n = 0; n < w * h; n++) p.Px[n] &= 0xFFFFFF;
                t.Restart(); Seen s = sight.Look(p); t.Stop(); took.Add(t.Elapsed.TotalMilliseconds);
                Note(was, since, clip, time, "bar", s.Bar ? "seen" : "");
                Note(was, since, clip, time, "scene", s.Scene ? "seen" : "");
                Note(was, since, clip, time, "skip", s.Skip != null ? "seen" : "");
                Note(was, since, clip, time, "check", s.Check == null ? "" : s.Check.Key + (s.Check.Mash ? " many times" : " once"));
                Note(was, since, clip, time, "ticket", s.Ticket == null ? "" : s.TicketKey.ToString());
                string told = sight.Told; Map from1 = sight.Above(p); Note(was, since, clip, time, "above", from1 == null ? "" : "seen");
                if (notes != null)
                {
                    if (to == null) to = new StreamWriter(Path.Combine(notes, clip + ".csv"));
                    to.WriteLine(string.Join(",", F(time, "0.000"), s.Bar ? "1" : "0", F(s.Health, "0.0000"), s.Scene ? "1" : "0", At(s.Skip), s.Check == null ? "" : s.Check.Key.ToString(), s.Check == null ? "" : s.Check.Mash ? "1" : "0",
                        s.Check == null ? "" : F(s.Check.Far, "0.000"), At(s.Lock), At(s.Ticket), s.Ticket == null ? "" : s.TicketKey.ToString(), F(s.TicketFull, "0.000"), F(took[took.Count - 1]), told.Replace(',', ' ')) + "," + (from1 == null ? "" : F(from1.Middle.X) + " " + F(from1.Middle.Y) + " " + F(from1.Gate.X) + " " + F(from1.Gate.Y)));
                    if (every > 0 && time >= next - 1e-6) { next += every; Save(p, s, Path.Combine(notes, clip + "-" + F(time, "00.00") + ".jpg")); }
                }
            }
            run.WaitForExit();
        }
        if (all.Count > 0) Console.WriteLine("all  " + all.Count + " looks, " + F(all.Average()) + " ms each, slowest " + F(all.Max()) + " ms");
        return 0;
    }
    static void Note(Dictionary<string, string> was, Dictionary<string, double> since, string clip, double t, string what, string now)
    {
        string old; if (!was.TryGetValue(what, out old)) old = "";
        if (old == now) return;
        Say(clip, what, old, old == "" ? 0 : since[what], t);
        was[what] = now; since[what] = t;
    }
    static void Say(string clip, string what, string old, double from, double to) { if (old != "") Console.WriteLine("  " + clip + "  " + what.PadRight(7) + F(from, "0.00").PadLeft(6) + " - " + F(to, "0.00").PadLeft(5) + "  " + old); }

    /// <summary>The picture with what was found drawn on it.</summary>
    static void Save(Pic p, Seen s, string file)
    {
        using (Bitmap b = new Bitmap(p.W, p.H, PixelFormat.Format32bppRgb))
        {
            BitmapData d = b.LockBits(new Rectangle(0, 0, p.W, p.H), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb); Marshal.Copy(p.Px, 0, d.Scan0, p.W * p.H); b.UnlockBits(d);
            using (Graphics g = Graphics.FromImage(b)) using (Pen pen = new Pen(Color.Lime, 2)) using (Font f = new Font("Arial", p.H / 40f, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                Action<Point?, double> mark = (at, r) => { if (at != null) g.DrawEllipse(pen, (float)(at.Value.X - r * p.H), (float)(at.Value.Y - r * p.H), (float)(2 * r * p.H), (float)(2 * r * p.H)); };
                mark(s.Lock, .035); mark(s.Ticket, .02); mark(s.Skip, .03);
                string text = Words(s);
                g.FillRectangle(Brushes.Black, 0, p.H * .36f, p.W * .5f, p.H / 30f); g.DrawString(text, f, Brushes.Lime, 0, p.H * .36f);
            }
            b.Save(file, ImageFormat.Jpeg);
        }
    }
}
