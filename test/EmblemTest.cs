using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Cultivation;

/// <summary>Tests the emblem without any window. "sheet file.png" draws every mood and size, "icon file.ico" makes the icon of the program,
/// "moods docs/emblem" the small ones of the README, and "messages folder" writes the alerts and the pill cards for docs/make.py.</summary>
static class EmblemTest
{
    static int bad, all;
    static void Check(bool ok, string what) { all++; if (!ok) { bad++; Console.WriteLine("FAIL  " + what); } }

    static readonly EyeMood[] Eyes = { EyeMood.Asleep, EyeMood.Watching, EyeMood.Alarm, EyeMood.Blind };
    static readonly SignMood[] Pots = { SignMood.Cold, SignMood.Warm, SignMood.Hot, SignMood.Gold, SignMood.Halted };
    static readonly int[] Sizes = { 16, 20, 24, 32, 40, 48 };

    /// <summary>An emblem that has been in this mood for a while.</summary>
    static Emblem In(EyeMood eye, SignMood pot, double after = 1.6)
    {
        Emblem e = new Emblem();
        for (double t = 0; t < after; t += .05) e.Tick(.05, eye, pot);
        return e;
    }
    static Bitmap Picture(Emblem e, int size)
    {
        Bitmap b = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(b)) e.Draw(g, new RectangleF(0, 0, size, size));
        return b;
    }
    static int[] Points(Bitmap b)
    {
        BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int[] p = new int[b.Width * b.Height]; Marshal.Copy(d.Scan0, p, 0, p.Length); b.UnlockBits(d);
        return p;
    }
    static int[] Points(Emblem e, int size) { using (Bitmap b = Picture(e, size)) return Points(b); }
    /// <summary>How many of the pixels look clearly different, as a share of the picture.</summary>
    static double Apart(int[] a, int[] b)
    {
        int n = 0;
        for (int i = 0; i < a.Length; i++)
        {
            Color x = Color.FromArgb(a[i]), y = Color.FromArgb(b[i]);
            if (Math.Abs(x.A - y.A) + Math.Abs(x.R * x.A - y.R * y.A) / 255 + Math.Abs(x.G * x.A - y.G * y.A) / 255 + Math.Abs(x.B * x.A - y.B * y.A) / 255 > 90) n++;
        }
        return n / (double)a.Length;
    }

    static void Moods()
    {
        foreach (int size in Sizes)
        {
            foreach (SignMood pot in Pots)
                for (int i = 0; i < Eyes.Length; i++) for (int j = 0; j < i; j++)
                    Check(Apart(Points(In(Eyes[i], pot), size), Points(In(Eyes[j], pot), size)) > .025, size + " px: the eye " + Eyes[i] + " looks like " + Eyes[j] + " at " + pot);
            foreach (EyeMood eye in Eyes)
                for (int i = 0; i < Pots.Length; i++) for (int j = 0; j < i; j++)
                    if (Pots[i] != SignMood.Hot || Pots[j] != SignMood.Warm)            // these two differ in how the flame moves
                        Check(Apart(Points(In(eye, Pots[i]), size), Points(In(eye, Pots[j]), size)) > (size < 40 ? .025 : .015), size + " px: the flame " + Pots[i] + " looks like " + Pots[j] + " at " + eye);
        }
        Check(Apart(Points(In(EyeMood.Watching, SignMood.Hot, 1.6), 48), Points(In(EyeMood.Watching, SignMood.Warm, 1.6), 48)) > .01, "the flame Hot looks like Warm");
    }

    /// <summary>It is the picture of the user, and the shield stands still whatever happens in it.</summary>
    static void Art()
    {
        string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\docs\art\main.png");
        foreach (int size in new[] { 64, 128, 256 })
            using (Bitmap art = new Bitmap(file)) using (Bitmap b = new Bitmap(size, size, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(art, new Rectangle(0, 0, size, size), new Rectangle(53, 39, 918, 918), GraphicsUnit.Pixel); }
                double off = Apart(Points(In(EyeMood.Watching, SignMood.Hot, .8), size), Points(b));
                Check(off < .06, size + " px: differs from the art in " + (100 * off).ToString("0.0") + "% of the pixels");
            }
        int[] first = Points(In(EyeMood.Watching, SignMood.Hot), 128);
        foreach (EyeMood eye in Eyes) foreach (SignMood pot in Pots) if (eye != EyeMood.Asleep || pot != SignMood.Cold)
        {
            int[] p = Points(In(eye, pot), 128); int moved = 0, holes = 0;
            for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
            {
                bool changes = y < 36 && x > 40 && x < 88 || y > 32 && y < 96 && x > 16 && x < 112;
                if (!changes && p[y * 128 + x] != first[y * 128 + x]) moved++;
                if (x > 20 && x < 108 && y > 34 && y < 100 && Color.FromArgb(p[y * 128 + x]).A < 255) holes++;
            }
            Check(moved == 0, eye + " and " + pot + ": the shield moved in " + moved + " pixels"); Check(holes == 0, eye + " and " + pot + ": " + holes + " pixels shine through");
        }
        foreach (int size in Sizes) foreach (EyeMood eye in Eyes)
            Check(!Points(In(eye, SignMood.Warm), size).Any(c => { Color x = Color.FromArgb(c); return x.A > 10 && x.A < 220 && Math.Min(x.R, Math.Min(x.G, x.B)) > 150; }), size + " px: a white fringe at " + eye);
    }

    /// <summary>The window draws it many times a second. A picture that was made before costs next to nothing.</summary>
    static void Cheap()
    {
        Emblem e = In(EyeMood.Watching, SignMood.Hot);
        using (Bitmap b = new Bitmap(64, 64, PixelFormat.Format32bppPArgb)) using (Graphics g = Graphics.FromImage(b))
        {
            e.Draw(g, new RectangleF(0, 0, 33, 33)); e.Draw(g, new RectangleF(0, 0, 64, 64));
            System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew();
            for (int n = 0; n < 500; n++) { e.Draw(g, new RectangleF(0, 0, 33, 33)); e.Draw(g, new RectangleF(0, 0, 64, 64)); }
            Console.WriteLine("one drawing: " + (w.Elapsed.TotalMilliseconds / 1000).ToString("0.000") + " ms"); Check(w.ElapsedMilliseconds < 300, "drawing again takes " + w.ElapsedMilliseconds / 1000.0 + " ms each");
        }
    }

    /// <summary>Tick says true exactly when the picture is another one.</summary>
    static void Changes()
    {
        foreach (EyeMood eye in Eyes) foreach (SignMood pot in Pots)
        {
            Emblem e = new Emblem(); int[] before = Points(e, 64); int wrong = 0, changes = 0;
            for (int n = 0; n < 300; n++)
            {
                bool said = e.Tick(.05, eye, pot); int[] now = Points(e, 64); bool really = !now.SequenceEqual(before);
                if (said != really) wrong++;
                if (really) changes++;
                before = now;
            }
            Check(wrong == 0, eye + " and " + pot + ": Tick was wrong " + wrong + " times");
            if (eye == EyeMood.Asleep && pot == SignMood.Cold) Check(changes == 0, "switched off it still moves: " + changes);
            if (eye == EyeMood.Watching) Check(changes > 5, "the watching eye does not live: " + changes);
        }
        Emblem quiet = In(EyeMood.Asleep, SignMood.Cold);
        Check(!quiet.Busy, "busy while asleep");
        quiet.Tick(.02, EyeMood.Alarm, SignMood.Cold);
        Check(quiet.Busy, "not busy while the eye opens");
    }

    [DllImport("user32.dll")] static extern int GetGuiResources(IntPtr process, int kind);
    [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
    static int Handles { get { return GetGuiResources(GetCurrentProcess(), 1); } }

    static void Icons()
    {
        In(EyeMood.Watching, SignMood.Hot).ToIcon(16);                                  // whatever is loaded once
        int before = Handles;
        Emblem e = In(EyeMood.Watching, SignMood.Hot);
        IntPtr a = e.ToIcon(32), b = e.ToIcon(16);
        Check(a != IntPtr.Zero && a == e.ToIcon(32), "the icon is made again each time");
        Check(a != b, "two sizes are one icon");
        using (Icon i = Icon.FromHandle(a)) Check(i.Width == 32, "the icon is " + i.Width + " px wide");
        // Ten minutes in every mood: the pictures repeat, so there are not many.
        HashSet<IntPtr> seen = new HashSet<IntPtr>();
        for (int n = 0; n < 12000; n++) { e.Tick(.05, EyeMood.Watching, Pots[n / 100 % 5]); seen.Add(e.ToIcon(32)); }
        Console.WriteLine("different icons while it watches: " + seen.Count);
        Check(seen.Count > 10 && seen.Count <= 120, "different icons: " + seen.Count);
        for (int n = 0; n < 12000; n++) { e.Tick(.05, Eyes[n / 70 % 4], Pots[n / 100 % 5]); seen.Add(e.ToIcon(32)); }
        Console.WriteLine("different icons in all moods: " + seen.Count);
        Check(seen.Count <= 400, "different icons in all moods: " + seen.Count);
        e.Free();
        Check(Handles <= before + 2, "Free left icons behind: " + before + " before, " + Handles + " after");
        Check(e.ToIcon(32) != IntPtr.Zero, "no icon after Free");
        e.Free();
    }

    static void EverySize()
    {
        foreach (int size in new[] { 12, 16, 18, 20, 24, 28, 32, 40, 48, 64, 128, 256 })
        {
            int[] p = Points(In(EyeMood.Watching, SignMood.Hot), size);
            double full = p.Count(c => Color.FromArgb(c).A > 128) / (double)p.Length;
            Check(full > .4 && full < .9, size + " px: covers " + full.ToString("0.00"));
            Check(p.Any(c => { Color x = Color.FromArgb(c); return x.A > 200 && x.R > 180 && x.G > 130 && x.B < 150; }), size + " px: no gold");
            Check(p.Any(c => { Color x = Color.FromArgb(c); return x.A > 200 && x.G > 170 && x.R < 130; }), size + " px: no jade");
        }
        // The old sizes of the window: a place that does not begin at 0, and a canvas that is scaled.
        using (Bitmap b = new Bitmap(100, 100, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(b)) { g.ScaleTransform(2, 2); In(EyeMood.Watching, SignMood.Hot).Draw(g, new RectangleF(20, 20, 20, 20)); }
            Check(b.GetPixel(20, 20).A == 0 && b.GetPixel(60, 65).A > 200 && b.GetPixel(95, 60).A == 0, "drawn in the wrong place");
        }
    }

    static void File_()
    {
        string file = Path.Combine(Path.GetTempPath(), "dao-emblem-test.ico");
        Emblem.SaveIcon(file);
        byte[] b = File.ReadAllBytes(file);
        Check(b.Length > 6 && BitConverter.ToInt16(b, 4) == 9, "the file does not have 9 pictures");
        if (b.Length > 6) foreach (int size in new[] { 16, 20, 24, 32, 40, 48, 64, 128 })
            using (Icon i = new Icon(file, size, size)) using (Bitmap p = i.ToBitmap()) Check(i.Width == size && Points(p).Count(c => Color.FromArgb(c).A > 128) > size * size * .4, "the picture of " + size + " px in the file is wrong");
        File.Delete(file);
    }

    /// <summary>Every mood and size on a dark and on a light taskbar, enlarged, and once in the real size.</summary>
    static void Sheet(string file)
    {
        int[] sizes = { 16, 20, 24, 32, 48, 96 }; int cell = 104, left = 10;
        List<Tuple<string, Emblem>> rows = new List<Tuple<string, Emblem>>();
        foreach (EyeMood eye in Eyes) rows.Add(Tuple.Create(eye + ", Cold", In(eye, SignMood.Cold, 1.2)));
        foreach (SignMood pot in Pots.Skip(1)) rows.Add(Tuple.Create("Watching, " + pot, In(EyeMood.Watching, pot)));
        rows.Add(Tuple.Create("Asleep, Hot", In(EyeMood.Asleep, SignMood.Hot)));
        rows.Add(Tuple.Create("Alarm, Gold", In(EyeMood.Alarm, SignMood.Gold)));
        rows.Add(Tuple.Create("Looks left", In(EyeMood.Watching, SignMood.Warm, 4.5)));
        rows.Add(Tuple.Create("Looks right", In(EyeMood.Watching, SignMood.Warm, 5.5)));
        int half = sizes.Length * cell + 160;
        using (Bitmap b = new Bitmap(half * 2, rows.Count * cell + 20 + 270)) using (Graphics g = Graphics.FromImage(b)) using (Font f = new Font("Segoe UI", 9))
        {
            g.Clear(Color.FromArgb(28, 32, 36));
            using (SolidBrush w = new SolidBrush(Color.FromArgb(238, 241, 245))) g.FillRectangle(w, half, 0, half, b.Height);
            g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            for (int side = 0; side < 2; side++) for (int r = 0; r < rows.Count; r++)
            {
                int y = r * cell + 16, x = side * half + left;
                g.DrawString(rows[r].Item1, f, side == 0 ? Brushes.White : Brushes.Black, x, y - 16);
                int real = x + sizes.Length * cell;
                foreach (int size in sizes)
                    using (Bitmap one = Picture(rows[r].Item2, size))
                    {
                        int k = 96 / size; g.DrawImage(one, x, y, size * k, size * k); x += cell;
                        if (size < 48) { g.DrawImage(one, real, y + 20, size, size); real += size + 8; }
                    }
            }
            int big = 0;
            foreach (Emblem e in new[] { rows[0].Item2, rows[4].Item2, rows[2].Item2, rows[3].Item2, rows[6].Item2, rows[7].Item2 })
                using (Bitmap one = Picture(e, 256)) { g.DrawImage(one, 8 + big * 262, b.Height - 264, 256, 256); big++; }
            b.Save(file, ImageFormat.Png);
        }
    }

    /// <summary>The alerts and the pill cards for docs/make.py, with made-up numbers.</summary>
    static void Messages(string folder)
    {
        Directory.CreateDirectory(folder);
        DateTime at = new DateTime(2026, 1, 1, 14, 35, 10);
        Action<string, Alert, bool, string> save = (name, alert, lost, foot) => File.WriteAllText(Path.Combine(folder, "alert-" + name + ".json"),
            Cultivation.Webhook.WithPicture(Sender.Message(alert, lost, "+137.8Sx Physique", at, 60, "123456789012345678"), foot));
        save("stopped", Alert.Stopped, false, null); save("lost", Alert.Stopped, true, null); save("back", Alert.Back, false, null);
        save("minimized", Alert.Minimized, false, "The last picture I took, at 2:35:12 PM");
        Pill[] some = new[] { 910, 1000, 910, 0, 910, 1000, 725 }.Select(n => new Pill { Times = n, Name = "Refined Lightning Pill", Grade = "Flawless", Purity = 99, Lasts = "6:30" }).ToArray();
        Pill other = new Pill { Times = 500, Name = "Calm Mind Pill", Grade = "Fine", Purity = 71, Lasts = "12:00" };
        File.WriteAllText(Path.Combine(folder, "card-refining.json"), global::Webhook.Named(global::Webhook.Card(some, "77%", TimeSpan.FromMinutes(65.5), false, "")));
        File.WriteAllText(Path.Combine(folder, "card-finished.json"), global::Webhook.Card(some.Concat(new[] { other, some[1] }).ToArray(), "81%", TimeSpan.FromMinutes(71), true, "'Refine again' is greyed out (out of herbs, or inventory full?)."));
    }

    /// <summary>The energy in the ring of the cultivation.</summary>
    static void Energy()
    {
        Color c = Color.FromArgb(255, 112, 61); const int Size = 303; Swirl s = new Swirl();
        Func<double, double, int[]> look = (degrees, bright) =>
        {
            Bitmap b = s.Turned(Size, c, degrees, bright); BitmapData d = b.LockBits(new Rectangle(0, 0, Size, Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            int[] p = new int[Size * Size]; Marshal.Copy(d.Scan0, p, 0, p.Length); b.UnlockBits(d); return p;
        };
        Func<int, int> alpha = p => (p >> 24) & 255; Func<int[], double> sum = p => p.Average(v => (double)alpha(v));
        int[] still = look(0, 1), quarter = look(90, 1);
        double off = 0; for (int y = 1; y < Size - 1; y++) for (int x = 1; x < Size - 1; x++) off = Math.Max(off, Math.Abs(alpha(still[y * Size + x]) - alpha(quarter[x * Size + Size - 1 - y])));
        Check(off <= 3, "swirl: a quarter turn clockwise moves each pixel to its place, off by " + off);
        Check(Enumerable.Range(0, 12).All(n => Math.Abs(sum(look(n * 37, 1)) / sum(still) - 1) < .03), "swirl: as bright at every angle");
        Check(Enumerable.Range(0, 24).All(n => { int[] p = look(n * 15 + 7, 1); return alpha(p[0]) == 0 && alpha(p[Size * Size - 1]) == 0 && Enumerable.Range(0, Size * Size).Where(i => Math.Sqrt(Math.Pow(i % Size - 151, 2) + Math.Pow(i / Size - 151, 2)) < 58).All(i => alpha(p[i]) < 12); }), "swirl: nothing behind the words or in the corners");
        Check(still.Concat(look(33, .5)).All(p => ((p >> 16) & 255) <= alpha(p) && ((p >> 8) & 255) <= alpha(p) && (p & 255) <= alpha(p)), "swirl: colors that Windows can draw");
        Check(Math.Abs(sum(look(0, .5)) / sum(still) - .5) < .03 && sum(look(0, 0)) == 0, "swirl: half as bright, and dark");
        Check(sum(still) > 15, "swirl: there is something to see, " + sum(still));
        foreach (int size in new[] { 202, 303, 404 }) s.Turned(size, c, 5, 1);
        System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew(); double best = 99;
        for (int n = 0; n < 60; n++) { w.Restart(); s.Turned(404, c, n, 1); best = Math.Min(best, w.Elapsed.TotalMilliseconds); }
        Console.WriteLine("swirl at 200 %: " + best.ToString("0.0") + " ms"); Check(best < 5, "swirl: cheap enough, " + best + " ms");
        s.Dispose();
    }

    static int Main(string[] a)
    {
        if (a.Length > 1 && a[0] == "moods")
        {
            Directory.CreateDirectory(a[1]);
            Action<string, EyeMood, SignMood> save = (name, eye, pot) => { using (Bitmap b = Picture(In(eye, pot, eye == EyeMood.Alarm ? 1.2 : .3), 144)) b.Save(Path.Combine(a[1], name + ".png"), ImageFormat.Png); };
            foreach (EyeMood eye in Eyes) save("eye-" + eye.ToString().ToLowerInvariant(), eye, SignMood.Cold);
            foreach (SignMood pot in Pots.Skip(1)) save("flame-" + pot.ToString().ToLowerInvariant(), EyeMood.Asleep, pot);
            return 0;
        }
        if (a.Length > 1 && a[0] == "messages") { Messages(a[1]); return 0; }
        if (a.Length > 1 && a[0] == "sheet") { Sheet(a[1]); return 0; }
        if (a.Length > 1 && a[0] == "icon") { Emblem.SaveIcon(a[1]); return 0; }
        EverySize(); Art(); Moods(); Changes(); Icons(); Cheap(); Energy(); File_();
        Console.WriteLine(all - bad + " of " + all + " passed");
        return bad == 0 ? 0 : 1;
    }
}
