using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Cultivation;

/// <summary>The pill page of a real game, with other numbers written into it.</summary>
class Page : IDisposable
{
    const string Signs = ",().0123456789:BDEHIJMNOPQRSTYacdefghiklmnopqrstuvwxyz";
    static readonly int[] Widths = { 36, 44, 44, 36, 61, 61, 61, 61, 61, 61, 61, 61, 61, 61, 36, 67, 82, 60, 86, 40, 37, 91, 78, 83, 59, 83, 69, 53, 71, 70, 54, 49, 63, 54, 41, 59, 63, 34, 60, 32, 99, 67, 62, 63, 62, 47, 43, 38, 59, 54, 85, 61, 54, 51 };
    const int Cell = 148, Em = 128, Pad = 16, Up = 104;
    public static readonly Color Gray = Color.FromArgb(94, 87, 77), Black = Color.FromArgb(20, 16, 14), Green = Color.FromArgb(42, 122, 72), Teal = Color.FromArgb(0, 118, 108), Red = Color.FromArgb(190, 32, 42), Pale = Color.FromArgb(252, 240, 214), Gold = Color.FromArgb(140, 100, 20);
    public static string Folder; static int[] sheet; static Dictionary<string, int[]> files = new Dictionary<string, int[]>();
    public int W = 1920, H = 1040; public int[] C; public double One = 1;
    static int[] Load(string file)
    {
        int[] c; if (files.TryGetValue(file, out c)) return c;
        using (Bitmap b = new Bitmap(Path.Combine(Folder, file))) { c = new int[b.Width * b.Height]; BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); Marshal.Copy(d.Scan0, c, 0, c.Length); b.UnlockBits(d); }
        return files[file] = c;
    }
    public Page(string file = "../menu/pills.jpg") { C = (int[])Load(file).Clone(); if (sheet == null) sheet = Load("letters.png"); }
    public void Dispose() { }
    public Bitmap Picture() { Bitmap b = new Bitmap(W, H, PixelFormat.Format32bppRgb); BitmapData d = b.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, b.PixelFormat); Marshal.Copy(C, 0, d.Scan0, C.Length); b.UnlockBits(d); return b; }
    /// <summary>The game in another size.</summary>
    public Bitmap Picture(double scale)
    {
        Bitmap a = Picture(); if (scale == 1) return a; Bitmap b = new Bitmap((int)Math.Round(W * scale), (int)Math.Round(H * scale), PixelFormat.Format32bppRgb);
        using (a) using (Graphics g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(a, new Rectangle(0, 0, b.Width, b.Height), 0, 0, W, H, GraphicsUnit.Pixel); }
        return b;
    }
    /// <summary>From now on the game itself has this size, and draws its letters that small.</summary>
    public void Shrink(double scale) { using (Bitmap b = Picture(scale)) { W = b.Width; H = b.Height; C = new int[W * H]; BitmapData d = b.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); Marshal.Copy(d.Scan0, C, 0, C.Length); b.UnlockBits(d); } One = scale; }

    /// <summary>Copies a part of the page, again and again until `to` is full.</summary>
    public void Tile(Rectangle from, Rectangle to) { int[] c = (int[])C.Clone(); for (int y = 0; y < to.Height; y++) for (int x = 0; x < to.Width; x++) C[(to.Y + y) * W + to.X + x] = c[(from.Y + y % from.Height) * W + from.X + x % from.Width]; }
    /// <summary>Moves a part of the page up and leaves the rest of it as it was.</summary>
    public void Scroll(Rectangle part, int up) { int[] c = (int[])C.Clone(); for (int y = part.Top; y < part.Bottom; y++) for (int x = part.Left; x < part.Right; x++) { int from = y + up; if (from >= part.Bottom) from -= 64 * (1 + (from - part.Bottom) / 64); C[y * W + x] = c[from * W + x]; } }
    /// <summary>One of the lines of `lines.jpg`, which were cut out of the real game.</summary>
    public void Real62(int row, int line) { int[] all = Load("lines.jpg"); for (int y = 0; y < 62; y++) for (int x = 0; x < 454; x++) C[(Middle(row) - 31 + y) * 1920 + 440 + x] = all[(62 * line + y) * 454 + x]; }
    /// <summary>The list fades into the paper, from `from` until nothing is left at `to`.</summary>
    public void Fade(int from, int to) { for (int y = Math.Min(from, to < from ? to - 60 : to); y < Math.Max(from, to > from ? to + 60 : to); y++) for (int x = 440; x < 893; x++) Mix(x, y, Math.Min(1, (y + .5 - from) / (to - from)), Color.FromArgb(236, 232, 222)); }
    /// <summary>A window of another shape: the menu does not stand in the middle.</summary>
    public Bitmap Cut(Rectangle part, double scale) { using (Bitmap a = Picture(scale)) return a.Clone(new Rectangle((int)(part.X * scale), (int)(part.Y * scale), (int)(part.Width * scale), (int)(part.Height * scale)), a.PixelFormat); }
    static readonly Rectangle Blank = new Rectangle(1040, 600, 420, 60), Yellow = new Rectangle(545, 391, 330, 17);
    public void Clean(Rectangle r) { Tile(Blank, r); }
    public void Text(string text, double size, double x, double line, Color color)
    {
        size *= One; x *= One; line = Math.Round(line * One);
        foreach (char c in text)
        {
            if (c == ' ') { x += .244 * size; continue; }
            int n = Signs.IndexOf(c); double k = Em / size, left = Math.Round(x * 2) / 2;
            for (int j = (int)(-Up / k) - 1; j < (Cell - Up) / k + 1; j++) for (int i = (int)(-Pad / k) - 1; i < (Cell - Pad) / k + 1; i++)
            {
                double sum = 0; const int Many = 8; double fx = left - Math.Floor(left);
                for (int v = 0; v < Many; v++) for (int u = 0; u < Many; u++) { int a = (int)Math.Floor((i - fx + (u + .5) / Many) * k) + Pad, b = (int)Math.Floor((j + (v + .5) / Many) * k) + Up; if (a >= 0 && b >= 0 && a < Cell && b < Cell) sum += sheet[b * Cell * Signs.Length + n * Cell + a] & 255; }
                Mix((int)Math.Floor(left) + i, (int)line + j, sum / 255 / Many / Many, color);
            }
            x += Widths[n] / 128.0 * size;
        }
    }
    void Mix(int x, int y, double much, Color to)
    {
        if (much <= 0 || x < 0 || y < 0 || x >= W || y >= H) return; int c = C[y * W + x]; Func<int, int, int> one = (a, b) => (int)Math.Round(a + (b - a) * much);
        C[y * W + x] = one(c >> 16 & 255, to.R) << 16 | one(c >> 8 & 255, to.G) << 8 | one(c & 255, to.B);
    }
    public static double Wide(string text, double size) { return text.Sum(c => c == ' ' ? .244 : Widths[Signs.IndexOf(c)] / 128.0) * size; }

    // Real letters of the game: which picture, where it begins, on which line.
    static readonly string[] Real = { "0 shop.jpg 511.6 497", "1 shop.jpg 577 433", "2 shop.jpg 584.6 433", "3 ../menu/pills.jpg 635.5 530", "4 shop.jpg 592.1 689", "5 shop.jpg 584.6 497", "6 shop.jpg 504 433", "7 ../menu/pills.jpg 643.1 530", "8 shop.jpg 504 497", "9 shop.jpg 592.2 433",
        "0 ../menu/pills.jpg 580.9 658", "1 shop.jpg 577 497", "2 shop.jpg 584.5 689", "3 ../menu/pills.jpg 673.5 594", "4 ../menu/pills.jpg 671 658", "5 shop.jpg 511.6 433", "6 shop.jpg 504 433", "7 ../menu/pills.jpg 643.1 530", "8 shop.jpg 584.6 561", "9 ../menu/pills.jpg 561.1 658", ". ../menu/pills.jpg 568.7 658", ": ../menu/pills.jpg 686.3 658", "x ../menu/pills.jpg 553.5 658" };
    /// <summary>Like Text, with pieces of the real letters. Only for the small gray line of the list.</summary>
    public void Pieces(string text, double x, int line, int which)
    {
        foreach (char c in text)
        {
            if (c == ' ') { x += 4; continue; }
            string[] all = Real.Where(r => r[0] == c).ToArray(), p = all[which % all.Length].Split(' '); int[] from = Load(p[1]); double begin = double.Parse(p[2], CultureInfo.InvariantCulture); int l = int.Parse(p[3]), wide = c == '.' || c == ':' ? 4 : 8, shift = (int)Math.Round(x - begin);
            for (int j = -12; j < 5; j++) for (int i = (int)Math.Round(begin); i < Math.Round(begin) + wide; i++)
            {
                int a = from[(l + j) * 1920 + i], to = (line + j) * W + i + shift, b = C[to]; Func<int, int, int> one = (paper, s) => { int v = a >> s & 255; return v > paper - 12 ? b >> s & 255 : (b >> s & 255) * v / paper; };
                C[to] = one(237, 16) << 16 | one(233, 8) << 8 | one(222, 0);
            }
            x += c == '.' || c == ':' ? 4.45 : 7.6;
        }
    }

    // ---- The parts of the page ----
    public static string Num(double times) { return "x" + times.ToString("0.00", CultureInfo.InvariantCulture); }
    public static string Clock(TimeSpan t) { return (int)t.TotalMinutes + ":" + t.Seconds.ToString("00"); }
    public static int Middle(int row) { return 512 + 64 * row; }
    // ---- The page while the game has another UI scale ----
    // The game makes the window smaller around the point 960, 531, but gives each text a size of its own: small letters stay larger than their window.
    double scaled = 1;
    /// <summary>How high the letters are in pixels at each scale, measured in the real game: the small line of the list, and the count at its end.</summary>
    public static readonly double[][] Letters = { new[] { .6, 10.8, 15.7 }, new[] { .7, 12.6, 17.7 }, new[] { .8, 15.1, 18 }, new[] { .9, 15.1, 18 }, new[] { 1.07, 15.9, 18.3 } };
    public static Page Scaled(string file, double scale) { return new Page(file) { scaled = scale }; }
    int Sx(double x) { return (int)Math.Round(960 + (x - 960) * scaled); }
    int Sy(double y) { return (int)Math.Round(531 + (y - 531) * scaled); }
    Rectangle Sr(double x, double y, double right, double bottom) { return Rectangle.FromLTRB(Sx(x), Sy(y), Sx(right), Sy(bottom)); }
    /// <summary>Another pill in this line of the list, in the letters of this scale.</summary>
    public void ScaledRow(int row, string kind, double times, TimeSpan adds, int count, bool lasts, double small, double large, double begins)
    {
        int y = Middle(row); Rectangle paper = Sr(1040, 600, 1420, 660); Tile(paper, Sr(begins - 2, y + 4, 748, y + 26)); double x = 960 + (begins - 960) * scaled, line = 531 + (y + 18 - 531) * scaled; string text = Num(times) + " " + kind + (lasts ? " for " : "  ") + Clock(adds);
        Text(text, small, x, line, Gray);
        int left = Sx(850), right = Sx(887), upper = Sy(y - 14), lower = Sy(y + 14); int[] c = (int[])C.Clone(); for (int j = upper; j < lower; j++) for (int i = left; i < right; i++) C[j * W + i] = c[(upper - 1 - (j - upper) % 2) * W + i];
        Text("x" + count, large, 960 + (883.5 - 960) * scaled - Wide("x" + count, large), 531 + (y + 6 - 531) * scaled + (large - 18 * scaled) * .3, Black);
    }

    /// <summary>Another pill in this line of the list. `kind` may be "Qi and Physique".</summary>
    public void Row(int row, string kind, double times, TimeSpan adds, int count, bool lasts, int real = -1)
    {
        int y = Middle(row); double x = lasts ? 554 : 568; string text = Num(times);
        if (real >= 0)
        {
            Clean(new Rectangle((int)x - 3, y + 4, 742 - (int)x, 21)); Pieces(text, x, y + 18, real); x += 7.6 * (text.Length - 1) + 4.45 + 4; Text(kind, 16, x, y + 18, Gray); x += Wide(kind, 16) + 4;
            if (lasts) { Text("for", 16, x, y + 18, Gray); x += Wide("for ", 16); } else x += 4; Pieces(Clock(adds), x, y + 18, real + 1);
        }
        else { Text(text, 16, x, y + 18, Gray); x += Wide(text + " ", 16); Text(kind, 16, x, y + 18, Gray); x += Wide(kind + " ", 16) + (lasts ? 0 : 4); Text((lasts ? "for " : "") + Clock(adds), 16, x, y + 18, Gray); }
        if (count > 0) Text("x" + count, 18, 883.5 - Wide("x" + count, 18), y + 6, Black);
    }
    public void NoRow(int row) { int y = Middle(row); Rectangle r = new Rectangle(550, y + 4, 192, 21); if (row < 2) r = new Rectangle(562, y + 4, 180, 21); Clean(r); }
    public void NoCount(int row) { int y = Middle(row); for (int x = 862; x < 888; x++) for (int j = 0; j < 20; j++) C[(y - 8 + j) * W + x] = C[(y - 10 - j % 2) * W + x]; }
    public void NoRunning() { Tile(Yellow, new Rectangle(450, 412, 437, 21)); }
    public void Running(string kind, double x, double times, TimeSpan left, bool paused)
    {
        Text(kind, 18, x, 427, Black); x += Wide(kind, 18) + 4.5; Text(Num(times), 18, x, 427, Green); x += Wide(Num(times), 18) + 9; Text(Clock(left), 18, x, 427, Black); x += Wide(Clock(left), 18) + 5; Text(paused ? "paused" : "left", 18, x, 427, paused ? Gray : Black);
    }
    public static double Long(string kind, double times, TimeSpan left, bool paused) { return Wide(kind, 18) + 4.5 + Wide(Num(times), 18) + 9 + Wide(Clock(left), 18) + 5 + Wide(paused ? "paused" : "left", 18); }
    /// <summary>The button "Qi" or "Physique" above the list is chosen instead of "All".</summary>
    public void Press(string name) { int[] c = (int[])C.Clone(); int from = name == "Qi" ? 595 : 746; for (int y = 440; y < 480; y++) for (int x = 0; x < 147; x++) { C[y * W + from + x] = c[y * W + 444 + x]; C[y * W + 444 + x] = c[y * W + from + x]; } Tile(new Rectangle(from + 20, 446, 30, 27), new Rectangle(from + 50, 446, 46, 27)); Text(name, 16, name == "Qi" ? 661.5 : 793.5, 465, Pale); }
    public void NoChosen() { Clean(new Rectangle(1020, 427, 330, 24)); Clean(new Rectangle(1020, 454, 330, 32)); Clean(new Rectangle(1020, 494, 330, 24)); }
    public void Chosen(string kind, double times, TimeSpan adds, int count, string grade)
    {
        Text("Perfect", 16, 1023, 443, Red); double x = 1032 + Wide("Perfect", 16); Text(grade + " grade", 16, x, 443, Gray); x += Wide(grade + " grade", 16) + 12; Text("You have " + count, 16, x, 443, Gray);
        Text(Num(times), 25.5, 1023, 478, Black); Text(kind, 25.5, 1023 + Wide(Num(times) + " ", 25.5), 478, Black); Text("for " + Clock(adds), 18, 1023, 509, Gray);
    }
    public void NoButton() { Clean(new Rectangle(1020, 818, 456, 62)); }
    /// <summary>Empties the button, then writes this on it.</summary>
    public void Button(string text) { Tile(new Rectangle(1100, 832, 50, 34), new Rectangle(1150, 832, 200, 34)); if (text != "") Text(text, 21, 1249 - Wide(text, 21) / 2, 856, Pale); }
}

class PillTest
{
    static int good, bad; static Reader reader; static long longest, all, reads;
    static void Is(object got, object want, string what) { if (Equals(got, want)) good++; else { bad++; Console.WriteLine("FAIL " + what + ": " + (got ?? "null") + ", expected " + (want ?? "null")); } }
    static string Say(Running r) { return r == null ? "null" : r.Times.ToString("0.00", CultureInfo.InvariantCulture) + " " + Page.Clock(r.Left) + (r.Paused ? " paused" : ""); }
    static string Say(PillRow r) { return r == null ? "null" : r.Kind + " " + r.Times.ToString("0.00", CultureInfo.InvariantCulture) + " " + Page.Clock(r.Adds) + " x" + r.Count; }
    static PillPage Read(Bitmap b) { Stopwatch t = Stopwatch.StartNew(); PillPage p = PillReader.Read(reader, b); if (reads++ > 0) longest = Math.Max(longest, t.ElapsedMilliseconds); all += t.ElapsedMilliseconds; return p; }
    static PillPage Read(Page p, double scale) { using (Bitmap b = p.Picture(scale)) return Read(b); }
    static PillPage Read(string file, double scale) { return Read(new Page(file), scale); }
    /// <summary>A line of the list is known by its place.</summary>
    static PillRow At(PillPage p, int row, double up = 0) { return p.Rows.FirstOrDefault(r => Math.Abs(r.At.Y * 1040 - (Page.Middle(row) - up)) < 6); }
    static TimeSpan M(int minutes, int seconds) { return new TimeSpan(0, minutes, seconds); }
    static readonly double[] Sizes = { .65, .8, 1, 1.3 };

    static int Main(string[] a)
    {
        Page.Folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pills"); reader = new Reader();
        if (a.Length > 0 && a[0] == "many") return Many(int.Parse(a[1]), int.Parse(a[2]), double.Parse(a[3], CultureInfo.InvariantCulture), a.Length > 4);
        string part = a.Length > 0 ? a[0] : "";
        if (part == "" || part == "garden") Herbs(a.Length > 1 ? new[] { double.Parse(a[1], CultureInfo.InvariantCulture) } : Sizes); if (part == "" || part == "real") Real(); if (part == "" || part == "other") Other(); if (part == "" || part == "scales") Scales(a.Length > 1 ? a[1] : ""); if (part == "" || part == "icons") Icons(Sizes); if (part == "" || part == "place") Moved(Sizes); if (part == "speed") Speed(); if (part == "") Drawn(Sizes); if (part == "drawn") Drawn(double.Parse(a[1], CultureInfo.InvariantCulture)); if (part == "" || part == "random") foreach (double s in Sizes) { Many(3, 1, s, false); Many(2, 2, s, true); }
        Console.WriteLine("{0} ms a look, {1} ms the longest", all / Math.Max(1, reads), longest); Console.WriteLine("{0} good, {1} bad", good, bad); return bad > 0 ? 1 : 0;
    }

    static void Real()
    {
        string[] rows = { "Qi 10.00 37:30 x3", "Physique 10.00 31:30 x2", "Physique 9.10 45:00 x4", "Physique 9.10 37:30 x4", "Qi 9.10 37:30 x4", "Physique 9.10 30:00 x6" };
        foreach (double s in Sizes)
        {
            string at = " at " + s; PillPage p = Read("../menu/taken.jpg", s); Is(p != null && Say(p.Qi) == "7.75 198:29", true, "a pill that works, Qi" + at + ": " + (p == null ? "" : Say(p.Qi))); Is(p != null && Say(p.Physique) == "10.00 17:27 paused", true, "beside it, Physique" + at); Is(p != null && Say(p.Chosen) == "Qi 7.75 45:00 x2", true, "what was taken" + at);
            p = Read("../menu/pills.jpg", s); Is(p != null, true, "the page" + at); if (p == null) continue;
            Is(Say(p.Qi), "7.75 153:30 paused", "Qi" + at); Is(Say(p.Physique), "10.00 17:31 paused", "Physique" + at); Is(Say(p.Chosen), "Qi 10.00 37:30 x3", "chosen" + at); Is(p.Grade, "Supreme", "grade" + at);
            Is(p.Take != null && Math.Abs(p.Take.Value.X * 1920 - 1248) < 5 && Math.Abs(p.Take.Value.Y * 1040 - 849) < 5, true, "Take" + at); Is(p.Rows.Length, rows.Length, "lines" + at);
            for (int n = 0; n < rows.Length; n++) { PillRow r = At(p, n); Is(Say(r), rows[n], "line " + n + at); Is(r != null && r.At.X * 1920 > 520 && r.At.X * 1920 < 740, true, "place of line " + n + at); }
        }
    }
    /// <summary>The page while the game has another UI scale: pictures of the real game, and other numbers in letters of that size.</summary>
    static void Scales(string only)
    {
        string[] rows = { "Qi 10.00 37:30 x3", "Physique 10.00 31:30 x1", "Physique 9.10 45:00 x4", "Physique 9.10 37:30 x4", "Qi 9.10 37:30 x4", "Qi 9.10 30:00 x36" };
        // Three of the pictures were taken with the button Physique pressed.
        string[] mixed = rows, body = { "Physique 10.00 31:30 x1", "Physique 9.10 45:00 x4", "Physique 9.10 37:30 x4", "Physique 7.45 30:00 x1", "Physique 3.85 15:00 x1", "Physique 3.00 12:30 x1" };
        foreach (string file in Directory.GetFiles(Path.Combine(Page.Folder, "../scale"), "* pills.jpg"))
        {
            string scale = Path.GetFileName(file).Split(' ')[0], at = " at a UI scale of " + scale, name = "../scale/" + Path.GetFileName(file); if (only != "" && only != scale) continue; double one = Math.Min(1.07, int.Parse(scale) / 100.0); rows = scale == "60" || scale == "80" || scale == "120" ? body : mixed;
            for (int look = 0; look < 2; look++)
            {
                // The first look has to find all sizes, the next one knows them.
                PillReader.Forget(look == 0); Stopwatch w = Stopwatch.StartNew(); PillPage p = Read(name, 1); Console.WriteLine("{0}, look {1}: {2} ms", scale, look, w.ElapsedMilliseconds); Is(p != null, true, "the page" + at); if (p == null) continue;
                Is(Say(p.Qi), "7.75 220:41 paused", "Qi" + at); Is(Say(p.Physique), "10.00 223:08 paused", "Physique" + at); Is(Say(p.Chosen), scale == "90" ? "Qi 10.00 37:30 x3" : "Physique 10.00 31:30 x1", "chosen" + at); Is(p.Grade, "Supreme", "grade" + at);
                Is(p.Take != null && Math.Abs(p.Take.Value.X * 1920 - 960 - 288 * one) < 6 && Math.Abs(p.Take.Value.Y * 1040 - 531 - 318 * one) < 6, true, "Take" + at); Is(p.Rows.Length >= 5, true, "lines" + at);
                for (int n = 0; n < rows.Length; n++) { PillRow r = p.Rows.FirstOrDefault(o => Math.Abs(o.At.Y * 1040 - 531 - (Page.Middle(n) - 531) * one) < 6); /* The last one fades. */ if (n == 5 && r == null) continue; Is(Say(r), rows[n], "line " + n + at); if (n < 5) Is(r != null && r.Icon != null, true, "the picture of line " + n + at); }
            }
            Is(Garden(new Page(name), 1), "null", "no garden" + at); string herbs = name.Replace("pills", "garden"); Is(Garden(new Page(herbs), 1), "0 growing, 10 ready:", "the garden" + at); Is(Read(herbs, 1) == null, true, "the garden is not the pill page" + at);
            double[] letters = Page.Letters.First(l => Math.Abs(l[0] - one) < .001); Random z = new Random(int.Parse(scale)); int right = 0, left = 0;
            for (int n = 0; n < 5; n++)
            {
                Page page = Page.Scaled(name, one); string[] want = new string[6];
                for (int i = 0; i < 6; i++)
                {
                    PillRow r = new PillRow { Kind = z.Next(2) == 0 ? "Qi" : "Physique", Times = z.Next(100, 2001) / 100.0, Adds = M(z.Next(1, 120), z.Next(2) * 30), Count = z.Next(3) == 0 ? z.Next(10, 130) : z.Next(1, 10) }; want[i] = Say(r);
                    page.ScaledRow(i, r.Kind, r.Times, r.Adds, r.Count, i > 1, letters[1], letters[2], i > 1 ? 560 : 575);
                }
                PillPage got = Read(page, 1); if (got == null) { Is(false, true, "page " + n + at); continue; }
                for (int i = 0; i < 6; i++) { PillRow r = got.Rows.FirstOrDefault(o => Math.Abs(o.At.Y * 1040 - 531 - (Page.Middle(i) - 531) * one) < 6); if (r == null) left++; else { right++; Is(Say(r), want[i], "page " + n + ", line " + i + at); } }
            }
            Console.WriteLine("other numbers at {0}: {1} right, {2} left out", scale, right, left); Is(right > 2 * left, true, "most are read" + at);
        }
    }
    static void Other()
    {
        foreach (string file in Directory.GetFiles(Page.Folder, "*.jpg").Where(f => !Path.GetFileName(f).StartsWith("garden")).Concat(Directory.GetFiles(Path.Combine(Page.Folder, "../menu"), "*.jpg")).ToArray())
            foreach (double s in new[] { .65, 1 }) { string name = Path.GetFileName(file) + " at " + s; if (!name.StartsWith("pills.jpg") && !name.StartsWith("taken.jpg")) Is(Read(file, s) == null, true, name + " is not the pill page"); if (!name.StartsWith("garden")) Is(Garden(new Page(file), s), "null", name + " is not the garden"); }
        // Something in front of the page makes it darker.
        Page dark = new Page(); for (int i = 0; i < dark.C.Length; i++) dark.C[i] = (dark.C[i] >> 1) & 0x7f7f7f; Is(Read(dark, 1) == null, true, "a page behind a question");
        using (Bitmap b = new Bitmap(200, 100)) Is(Read(b) == null, true, "a tiny picture"); using (Bitmap b = new Bitmap(1920, 1040)) Is(Read(b) == null, true, "a black picture");
    }
    /// <summary>The lines cut out of the real game: which pill and which grade their pictures show.</summary>
    static readonly string[] Cut = { "Physique 10.00 31:30 x2 Supreme", "Physique 9.10 45:00 x4 Supreme", "Qi 10.00 37:30 x3 Supreme", "Qi 9.10 37:30 x4 Supreme", "Qi 9.10 30:00 x36 Supreme", "Qi 7.75 45:00 x3 Supreme", "Qi 7.25 30:00 x3 Supreme", "Qi 5.85 34:30 x1 two rings", "Qi 4.60 40:30 x1 two rings", "Qi 3.05 12:00 x1 one ring",
        "Qi 7.25 30:00 x3 Supreme", "Qi 5.85 34:30 x1 two rings", "Qi 4.60 40:30 x1 two rings", "Qi 3.05 12:00 x1 one ring", "Qi 2.35 12:00 x1 no ring", "Qi 2.35 10:00 x1 no ring", "Qi 1.90 10:00 x1 no ring", "Qi 10.00 37:30 x3 Supreme" };
    static void Icons(params double[] sizes)
    {
        List<KeyValuePair<string, PillRow>> all = new List<KeyValuePair<string, PillRow>>(); Func<string, string> kind = c => { string[] w = c.Split(' '); return w[0] + " " + string.Join(" ", w.Skip(4)); };
        foreach (double s in sizes)
        {
            List<KeyValuePair<string, PillRow>> here = new List<KeyValuePair<string, PillRow>>(); int missed = 0;
            for (int n = 0; n < 3; n++)
            {
                Page p = new Page(); for (int i = 0; i < 6; i++) p.Real62(i, 6 * n + i); PillPage got = Read(p, s);
                for (int i = 0; i < 6; i++) { string line = Cut[6 * n + i], what = "real line " + (6 * n + i) + " at " + s; PillRow row = At(got, i); if (row == null && s < 1) { missed++; continue; } Is(row != null && line.StartsWith(Say(row) + " "), true, what + ": " + Say(row)); Is(row != null && row.Icon != null, true, "the picture of " + what); if (row != null && row.Icon != null) here.Add(new KeyValuePair<string, PillRow>(kind(line), row)); }
            }
            Is(missed < 3, true, missed + " real lines left out at " + s); Console.WriteLine("real lines at {0}: {1} right, {2} left out", s, here.Count, missed);
            foreach (var a in here) foreach (var b in here) Is(a.Value.Alike(b.Value), a.Key == b.Key, a.Key + " " + Say(a.Value) + " and " + b.Key + " " + Say(b.Value) + " at " + s); all.AddRange(here);
            // A line that fades has no picture, or still the right one.
            int none = 0, still = 0; foreach (int line in new[] { 0, 7, 14 }) for (int at = -20; at <= 30; at += 10) foreach (int way in new[] { -1, 1 })
            {
                Page p = new Page(); p.Real62(3, line); p.Fade(Page.Middle(3) + way * at, Page.Middle(3) + way * (at + 45)); PillRow row = At(Read(p, s), 3); if (row == null || row.Icon == null) { none++; continue; }
                still++; Is(here.Where(o => o.Key == kind(Cut[line])).All(o => row.Alike(o.Value)) && here.Where(o => o.Key != kind(Cut[line])).All(o => !row.Alike(o.Value)), true, "a fading line " + line + ", " + way * at + " at " + s);
            }
            Console.WriteLine("fading at {0}: {1} without a picture, {2} with the right one", s, none, still);
        }
        foreach (var a in all) foreach (var b in all) Is(a.Value.Alike(b.Value), a.Key == b.Key, a.Key + " and " + b.Key + " in two sizes"); PillRow no = new PillRow(); Is(no.Alike(no) || all[0].Value.Alike(null) || all[0].Value.Alike(no) || no.Alike(all[0].Value), false, "without a picture");
    }
    /// <summary>Windows of another shape, where the menu is not at its usual place, one after the other.</summary>
    static void Moved(params double[] sizes)
    {
        foreach (double s in sizes) foreach (Rectangle part in new[] { new Rectangle(60, 20, 1700, 1000), new Rectangle(0, 0, 1920, 1040), new Rectangle(200, 0, 1720, 1040), new Rectangle(0, 0, 1720, 1040), new Rectangle(0, 100, 1920, 940) })
            foreach (string tab in new[] { "pills", "garden", "shop" })
            {
                string what = tab + " in the part " + part + " at " + s; Page page = new Page(tab == "pills" ? "../menu/pills.jpg" : tab == "shop" ? "shop.jpg" : "garden 014725_9.jpg"); if (tab == "shop" && s < .7) continue;
                using (Bitmap b = page.Cut(part, s))
                {
                    PillPage p = Read(b); Is(p != null, tab == "pills", what); if (p == null || tab != "pills") continue; Is(Say(p.Qi) + ", " + Say(p.Physique) + ", " + Say(p.Chosen) + ", " + p.Grade + ", " + p.Rows.Length, "7.75 153:30 paused, 10.00 17:31 paused, Qi 10.00 37:30 x3, Supreme, 6", what);
                    PillPage q = PillReader.Read(reader, b, false); Is(q != null && q.Rows.Length == 0 && Say(q.Qi) == Say(p.Qi) && Say(q.Physique) == Say(p.Physique) && Say(q.Chosen) == Say(p.Chosen) && q.Grade == p.Grade && q.Take != null && Math.Abs(q.Take.Value.X - p.Take.Value.X) < .001 && Math.Abs(q.Take.Value.Y - p.Take.Value.Y) < .001, true, what + ", without the list");
                }
            }
    }
    /// <summary>How long a look takes. The first one also prepares the letters.</summary>
    static void Speed()
    {
        foreach (double s in Sizes) using (Bitmap b = new Page().Picture(s)) using (Bitmap herbs = new Page("garden 014725_9.jpg").Picture(s)) using (Bitmap play = new Page("../menu/play.jpg").Picture(s))
        {
            Func<Action, string> time = look => { List<long> t = new List<long>(); for (int n = 0; n < 10; n++) { Stopwatch w = Stopwatch.StartNew(); look(); t.Add(w.ElapsedMilliseconds); } long first = t[0]; t.RemoveAt(0); t.Sort(); return "first " + first + ", then usually " + t[4] + ", at most " + t[8]; };
            string all = time(() => PillReader.Read(reader, b)), few = time(() => PillReader.Read(reader, b, false)), garden = time(() => GardenReader.Read(reader, herbs)), none = time(() => PillReader.Read(reader, play)); Console.WriteLine("ms at {0}\n  pills: {1}\n  without the list: {2}\n  garden: {3}\n  no menu: {4}", s, all, few, garden, none);
            if (s == 1) { Is(int.Parse(all.Split(' ', ',').Last(w => w != "")) < 700, true, "the pills in 0.7 s"); Is(int.Parse(few.Split(' ', ',').Last(w => w != "")) < 250, true, "without the list in 0.25 s"); Is(int.Parse(garden.Split(' ', ',').Last(w => w != "")) < 700, true, "the garden in 0.7 s"); }
        }
    }
    static string Garden(Page p, double scale) { using (Bitmap b = p.Picture(scale)) return Garden(b); }
    static string Garden(Bitmap b) { Stopwatch t = Stopwatch.StartNew(); GardenPage g = GardenReader.Read(reader, b); if (reads++ > 0) longest = Math.Max(longest, t.ElapsedMilliseconds); all += t.ElapsedMilliseconds; return g == null ? "null" : Line(g.Growing, g.Ready, g.Times); }
    static string Line(int growing, int ready, IEnumerable<TimeSpan> times) { return growing + " growing, " + ready + " ready:" + string.Concat(times.Select(t => " " + Hours(t))); }
    static string Hours(TimeSpan t) { return t.TotalHours >= 1 ? (int)t.TotalHours + ":" + t.ToString("mm':'ss") : Page.Clock(t); }
    static void Herbs(params double[] sizes)
    {
        string[] real = { "014602_7 0", "014653_7 1", "014658_1 2 7:12:00", "014706_7 4 7:11:51 7:11:54 7:11:59", "014713_1 7 7:11:16", "014715_3 7 7:11:53 7:11:56 7:11:59 7:11:16", "014721_7 9 7:11:46 7:11:49 7:11:52 7:11:59 7:11:55 7:11:09", "014722_7 10 7:11:44 7:11:47 7:11:50 7:11:57 7:11:53 7:11:07",
            "014725_9 10 7:11:30 7:11:33 7:11:38 7:11:41 7:11:44 7:11:47", "014735_6 10 7:11:44 7:11:40 7:10:54 7:11:46", "014737_0 10 7:11:45", "014739_2 10 7:11:16 7:11:19 7:11:24 7:11:27 7:11:30 7:11:33" };
        foreach (double s in sizes)
        {
            foreach (string f in real) { string[] w = f.Split(' '); Page p = new Page("garden " + w[0] + ".jpg"); Is(Garden(p, s), w[1] + " growing, 0 ready:" + string.Concat(w.Skip(2).Select(t => " " + t)), "garden " + w[0] + " at " + s); if (w[1] == "7") Is(Read(p, s) == null, true, "the garden is not the pill page at " + s); }
            Page dark = new Page("garden 014725_9.jpg"); for (int i = 0; i < dark.C.Length; i++) dark.C[i] = (dark.C[i] >> 1) & 0x7f7f7f; Is(Garden(dark, s), "null", "a garden behind a question at " + s);
            // Other numbers. A plot that is ready shows no time, and what cannot be a time is left out.
            Random r = new Random((int)(s * 100)); int right = 0, left = 0;
            for (int n = 0; n < 8; n++)
            {
                Page p = new Page("garden 014739_2.jpg"); int growing = r.Next(0, 19), ready = r.Next(0, 13); p.Clean(new Rectangle(441, 359, 260, 22)); p.Text(growing + " growing, " + ready + " ready, Dew " + r.Next(11) + " left", 16, 444, 375, Page.Gray); List<string> times = new List<string>();
                for (int i = 0; i < 6; i++)
                {
                    int x = 515 + 149 * (i % 3), y = 582 + 156 * (i / 3), kind = r.Next(8); TimeSpan t = kind < 4 ? new TimeSpan(r.Next(1, 24), r.Next(60), r.Next(60)) : M(r.Next(60), r.Next(60)); string text = kind == 7 ? "Ready" : kind == 6 ? "7:75:10" : Hours(t);
                    p.Clean(new Rectangle(x - 50, y - 14, 100, 20)); p.Text(text, 18, x - Page.Wide(text, 18) / 2, y, Page.Black); if (kind < 6) times.Add(text);
                }
                string got = Garden(p, s), head = growing + " growing, " + ready + " ready:"; if (got == "null") { left += 6; continue; }
                Is(got.StartsWith(head), true, "garden, page " + n + " at " + s + ": " + got + ", drawn " + head); int at = 0;
                foreach (string t in got.Substring(got.IndexOf(':') + 1).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) { int found = times.IndexOf(t, at); Is(found >= 0, true, "garden, page " + n + " at " + s + ": " + t + " of " + string.Join(" ", times)); if (found >= 0) { at = found + 1; right++; } }
                left += times.Count;
            }
            left -= right; Console.WriteLine("garden {0}: {1} times right, {2} left out", s, right, left); Is(right > 5 * left, true, "most times are read at " + s);
        }
    }
    static void Drawn(params double[] sizes)
    {
        foreach (double s in sizes)
        {
            string at = " at " + s; PillPage r; Page p = new Page(); p.NoRunning(); p.Running("Qi", 452, 3.25, M(240, 0), false); r = Read(p, s); Is(Say(r.Qi), "3.25 240:00", "Qi alone" + at); Is(Say(r.Physique), "0.00 0:00", "no Physique" + at);
            p = new Page(); p.NoRunning(); p.Running("Physique", 452, 12.68, M(5, 7), true); r = Read(p, s); Is(Say(r.Physique), "12.68 5:07 paused", "Physique alone" + at); Is(Say(r.Qi), "0.00 0:00", "no Qi" + at);
            p = new Page(); p.NoRunning(); r = Read(p, s); Is(Say(r.Qi), "0.00 0:00", "an empty box, Qi" + at); Is(Say(r.Physique), "0.00 0:00", "an empty box, Physique" + at);
            // The Fortune Pill stands there while no refined pill does, and it can last for days.
            p = new Page(); p.NoRunning(); p.Running("Qi", 452, 7.75, M(220, 41), true); p.Running("Physique", 880 - Page.Long("Physique", 3, M(3999, 7), true), 3, M(3999, 7), true); r = Read(p, s); Is(Say(r.Physique), "3.00 3999:07 paused", "the Fortune Pill" + at); Is(Say(r.Qi), "7.75 220:41 paused", "Qi beside it" + at);
            foreach (int m in new[] { 241, 999, 1000, 10080, 14399 }) { p = new Page(); p.NoRunning(); p.Running("Qi", 452, 3, M(m, 59), false); r = Read(p, s); Is(Say(r.Qi), "3.00 " + m + ":59", "a time of " + m + " minutes" + at); }
            // Nobody has seen the page yet while no pill works. Most likely the box is gone then and all below it stands higher, with the bar at the top.
            foreach (string chosen in new[] { "All", "Qi", "Physique" })
            {
                p = new Page(); if (chosen != "All") p.Press(chosen); p.Scroll(new Rectangle(440, 384, 453, 500), 56); r = Read(p, s); Is(Say(r.Qi), "0.00 0:00", "no box, " + chosen + " chosen, Qi" + at); Is(Say(r.Physique), "0.00 0:00", "no box, " + chosen + " chosen, Physique" + at);
                // The same view, but the bar tells that it is only scrolled.
                p.Tile(new Rectangle(893, 700, 7, 100), new Rectangle(893, 384, 7, 17)); r = Read(p, s); Is(Say(r.Qi), "null", "box out of sight, " + chosen + " chosen, Qi" + at); Is(Say(r.Physique), "null", "box out of sight, " + chosen + " chosen, Physique" + at);
            }
            p = new Page(); p.NoRunning(); p.Text("Nothing is running", 18, 452, 427, Page.Gray); r = Read(p, s); Is(Say(r.Qi) == "0.00 0:00" || r.Qi == null, true, "nothing, Qi" + at);
            // A pill for both kinds is no Qi pill, and what else runs is not known then.
            p = new Page(); p.NoRunning(); p.Running("Qi and Physique", 452, 5.3, M(30, 0), false); r = Read(p, s); Is(Say(r.Qi), "null", "a pill for both, Qi" + at); Is(Say(r.Physique) == "null" || Say(r.Physique) == "5.30 30:00", true, "a pill for both, Physique" + at);
            p = new Page(); p.NoRow(3); p.Row(3, "Qi and Physique", 5.3, M(30, 0), 0, true); r = Read(p, s); Is(Say(At(r, 3)), "null", "a line for both" + at); Is(Say(At(r, 2)), "Physique 9.10 45:00 x4", "the line above it" + at);
            p = new Page(); p.NoChosen(); p.Chosen("Qi and Physique", 5.3, M(30, 0), 4, "Supreme"); Is(Say(Read(p, s).Chosen), "null", "chosen for both" + at);
            // Numbers that cannot be.
            p = new Page(); p.NoRow(3); p.Row(3, "Qi", 45.5, M(30, 0), 0, true); p.NoRow(4); p.Row(4, "Qi", 5.5, M(130, 0), 0, true); r = Read(p, s); Is(Say(At(r, 3)), "null", "x45.50" + at); Is(Say(At(r, 4)), "null", "130 minutes" + at);
            // A grade that nobody knew is no reason to stop. It is just not Supreme.
            foreach (string grade in new[] { "Sovereign", "Supreme", "Eternal", "Mythic" }) { p = new Page(); p.NoChosen(); p.Chosen("Physique", 3.85, M(15, 0), 1, grade); Is(Read(p, s).Grade, grade == "Sovereign" || grade == "Supreme" ? grade : "?", grade + " grade" + at); }
            // The button.
            p = new Page(); p.NoButton(); Is(Read(p, s).Take, null, "no button" + at);
            foreach (string t in new[] { "Buy for 65 Jade", "", "Open", "Refine" }) { p = new Page(); p.Button(t); Is(Read(p, s).Take, null, "button \"" + t + "\"" + at); }
            // While no pill of this kind works, there is no time on it.
            p = new Page(); p.Button("Take"); PointF? press = Read(p, s).Take; Is(press != null && Math.Abs(press.Value.X * 1920 - 1248) < 5, true, "button \"Take\"" + at);
            foreach (string other in new[] { "Buy", "Take all", "Take 10", "Taken", "Make", "Sell" }) { p = new Page(); p.Button(other); Is(Read(p, s).Take, null, "button \"" + other + "\"" + at); }
            p = new Page(); p.Button("Take (adds 1:02)"); Is(Read(p, s).Take != null, true, "button \"Take (adds 1:02)\"" + at);
            // Both buttons of the shop, cut out of its page.
            p = new Page(); Page shop = new Page("shop.jpg"); for (int y = 755; y < 882; y++) for (int x = 1018; x < 1478; x++) p.C[y * 1920 + x] = shop.C[y * 1920 + x]; Is(Read(p, s).Take, null, "the buttons of the shop" + at);
            // The list is scrolled: first with everything above it, then alone.
            foreach (int up in new[] { 8, 20, 32, 45, 58, 90 })
            {
                p = new Page(); p.Scroll(new Rectangle(440, 384, 453, 500), up); if (up > 12) p.Tile(new Rectangle(893, 700, 7, 100), new Rectangle(893, 384, 7, (int)(up * .294))); r = Read(p, s); Is(r != null, true, "scrolled by " + up + at); if (r == null) continue;
                if (up > 14) { Is(Say(r.Qi), "null", "Qi, scrolled by " + up + at); Is(Say(r.Physique), "null", "Physique, scrolled by " + up + at); }
                foreach (PillRow row in r.Rows) Is(row.Same(Row6((row.At.Y * 1040 + up - 512) / 64)), true, "a line, scrolled by " + up + at + ": " + Say(row)); Is(r.Rows.Length >= (s < .7 ? 3 : 5), true, r.Rows.Length + " lines, scrolled by " + up + at);
                p = new Page(); p.Scroll(new Rectangle(440, 481, 454, 403), up); r = Read(p, s); Is(Say(r.Qi), "7.75 153:30 paused", "Qi above a list, scrolled by " + up + at); if (up > 14) Is(At(r, 0, up) == null, true, "the cut line, scrolled by " + up + at);
                foreach (PillRow row in r.Rows) Is(row.Same(Row6((row.At.Y * 1040 + up - 512) / 64)), true, "a line of a list, scrolled by " + up + at + ": " + Say(row));
            }
        }
    }
    /// <summary>The lines of the real page. Below the sixth the scrolled list repeats them.</summary>
    static PillRow Row6(double at)
    {
        int n = (int)Math.Round(at); if (Math.Abs(at - n) > .1) return null; while (n > 5) n--;
        return new[] { new PillRow { Kind = "Qi", Times = 10, Adds = M(37, 30) }, new PillRow { Kind = "Physique", Times = 10, Adds = M(31, 30) }, new PillRow { Kind = "Physique", Times = 9.1, Adds = M(45, 0) }, new PillRow { Kind = "Physique", Times = 9.1, Adds = M(37, 30) }, new PillRow { Kind = "Qi", Times = 9.1, Adds = M(37, 30) }, new PillRow { Kind = "Physique", Times = 9.1, Adds = M(30, 0) } }[n];
    }

    static readonly string[] Grades = { "Mortal", "Earth", "Heaven", "Spirit", "Profound", "Immortal", "Divine", "Primordial", "Transcendent", "Origin", "Dao", "Supreme" };
    /// <summary>Pages full of other numbers. What is read must be right, and most must be read. `native`: the game draws them that small itself.</summary>
    static int Many(int pages, int seed, double scale, bool native)
    {
        Random r = new Random(seed * 1000 + (int)(scale * 100)); int wrong = 0, right = 0, left = 0, was = bad; Dictionary<string, int> missed = new Dictionary<string, int>();
        Func<double> times = () => r.Next(100, 2001) / 100.0; Func<int, TimeSpan> time = most => r.Next(3) == 0 ? M(r.Next(1, most), 30 * r.Next(2)) : M(r.Next(1, most), r.Next(60)); Func<string> kind = () => r.Next(2) == 0 ? "Qi" : "Physique"; Func<int> count = () => r.Next(4) == 0 ? r.Next(10, 130) : r.Next(1, 10);
        for (int n = 0; n < pages; n++)
        {
            Page p = new Page(); string[] rows = new string[6]; Action draw = null; p.NoRunning(); p.NoChosen();
            for (int i = 0; i < 6; i++)
            {
                int row = i; string k = kind(); double t = times(); TimeSpan adds = time(120); int c = count(), real = native || r.Next(2) == 0 ? -1 : r.Next(4); bool lasts = i > 1; p.NoRow(i); p.NoCount(i); rows[i] = Say(new PillRow { Kind = k, Times = t, Adds = adds, Count = c });
                draw += () => p.Row(row, k, t, adds, c, lasts, real);
            }
            Running[] now = { new Running { Times = times(), Left = time(240), Paused = r.Next(2) == 0 }, new Running { Times = times(), Left = time(240), Paused = r.Next(2) == 0 } }; string grade = Grades[r.Next(12)]; PillRow chosen = new PillRow { Kind = kind(), Times = times(), Adds = time(120), Count = count() };
            if (native) p.Shrink(scale); p.Running("Qi", 452, now[0].Times, now[0].Left, now[0].Paused); p.Running("Physique", 883 - Page.Long("Physique", now[1].Times, now[1].Left, now[1].Paused), now[1].Times, now[1].Left, now[1].Paused); p.Chosen(chosen.Kind, chosen.Times, chosen.Adds, chosen.Count, grade); draw();
            PillPage got; using (Bitmap b = p.Picture(native ? 1 : scale)) { got = Read(b); }
            if (got == null) { left += 10; Console.WriteLine("no page"); continue; }
            Action<string, string, string> see = (what, g, want) => { if (g == want) right++; else if (g == "null" || g == null) { left++; int m; missed.TryGetValue(what.Split(' ')[0], out m); missed[what.Split(' ')[0]] = m + 1; } else { wrong++; Is(g, want, "page " + n + " of " + seed + " at " + scale + (native ? " small" : "") + ", " + what); } };
            see("Qi", Say(got.Qi), Say(now[0])); see("Physique", Say(got.Physique), Say(now[1])); see("chosen", Say(got.Chosen), Say(chosen)); see("grade", got.Grade, grade); for (int i = 0; i < 6; i++) see("line " + i, Say(At(got, i)), rows[i]);
        }
        Console.WriteLine("{0}{1}: {2} right, {3} left out, {4} wrong  {5}", scale, native ? " small" : "", right, left, wrong, string.Join(" ", missed.Select(m => m.Key + " " + m.Value)));
        if (wrong == 0) good++; Is(right > left, true, "more read than left out at " + scale); return bad > was ? 1 : 0;
    }
}
