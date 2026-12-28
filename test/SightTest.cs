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
/// SightTest.exe folder [names] [looks a second] [height] [folder for notes and pictures] [a picture every so many seconds]</summary>
static class SightTest
{
    static int passed, failed;
    static void Check(string name, bool ok, string info = "")
    {
        if (ok) passed++; else failed++;
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name.PadRight(66) + " " + info);
    }
    static string F(double v, string f = "0.##") { return v.ToString(f, CultureInfo.InvariantCulture); }

    static int Main(string[] a)
    {
        if (a.Length > 0 && File.Exists(a[0])) { string q = Environment.GetEnvironmentVariable("SLIM"); if (q != null) Letters.Soft = double.Parse(q, CultureInfo.InvariantCulture); return Pictures(a); }
        if (a.Length > 0 && a[0] == "letters") return LetterTable(a);
        if (a.Length > 0) return Watch(a);
        Console.WriteLine(passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }

    /// <summary>Which letters are told apart, in fonts and sizes that the eyes do not know.</summary>
    static int LetterTable(string[] a)
    {
        if (a.Length > 1) Letters.Soft = double.Parse(a[1], CultureInfo.InvariantCulture);
        double cut = a.Length > 2 ? double.Parse(a[2], CultureInfo.InvariantCulture) : .4;
        if (a.Length > 3) Letters.Slim = double.Parse(a[3], CultureInfo.InvariantCulture);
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
                            char got = l.Read(v, n, 0, 0, n, n, cut, .6, .03);
                            if (got == c) good++; else if (got == '?') none++; else { bad++; string k = c + ">" + got; int z; slips.TryGetValue(k, out z); slips[k] = z + 1; sizes.TryGetValue(font + tall, out z); sizes[font + tall] = z + 1; }
                        }
                }
        Console.WriteLine("soft " + Letters.Soft + " cut " + cut + ": right " + good + ", not sure " + none + ", wrong " + bad + "  " + string.Join(" ", slips.OrderByDescending(s => s.Value).Select(s => s.Key + s.Value)) + "  " + string.Join(" ", sizes.OrderByDescending(s => s.Value).Take(8).Select(s => s.Key + ":" + s.Value)));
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
            string name, grade; double each = t.Elapsed.TotalMilliseconds / 100; sight.Name(p, out name, out grade); Map m = sight.Above(p);
            Console.WriteLine(Path.GetFileName(f) + ": " + Words(s) + "  \"" + name + "\" \"" + grade + "\"" + (m == null ? "" : "  from above " + m.Middle + " " + m.Gate) + "  " + F(first) + " then " + F(each) + " ms, own time " + F(mine) + "  " + sight.Told + "\n" + sight.Ink.Replace("0","."));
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
        for (int n = 0; n < b.Width * b.Height; n++) p.Px[n] &= 0xFFFFFF;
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
                Map from1 = sight.Above(p); Note(was, since, clip, time, "above", from1 == null ? "" : "seen");
                if (notes != null)
                {
                    if (to == null) to = new StreamWriter(Path.Combine(notes, clip + ".csv"));
                    to.WriteLine(string.Join(",", F(time, "0.000"), s.Bar ? "1" : "0", F(s.Health, "0.0000"), s.Scene ? "1" : "0", At(s.Skip), s.Check == null ? "" : s.Check.Key.ToString(), s.Check == null ? "" : s.Check.Mash ? "1" : "0",
                        s.Check == null ? "" : F(s.Check.Far, "0.000"), At(s.Lock), At(s.Ticket), s.Ticket == null ? "" : s.TicketKey.ToString(), F(s.TicketFull, "0.000"), F(took[took.Count - 1]), sight.Told.Replace(',', ' ')) + "," + (from1 == null ? "" : F(from1.Middle.X) + " " + F(from1.Middle.Y) + " " + F(from1.Gate.X) + " " + F(from1.Gate.Y)));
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
