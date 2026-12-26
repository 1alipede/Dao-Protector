using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using Alchemy;

/// <summary>A screen, keyboard and mouse that only record. No real input is ever sent by these tests.</summary>
class FakeWorld : IWorld
{
    public Pic Frame = new Pic();
    public double T, Busy;
    public bool Front = true, Covered, FailGrab, RealTime;
    public int MouseX = 5, MouseY = 5;
    public List<KeyValuePair<double, bool>> Keys = new List<KeyValuePair<double, bool>>();
    public List<double[]> Moves = new List<double[]>(), Clicks = new List<double[]>();
    public List<int[]> MouseAtDown = new List<int[]>();
    /// <summary>What happens while the player waits, for example the user moves the mouse or leaves the game.</summary>
    public Action Meanwhile;
    /// <summary>The picture of each moment, for a slow PC. Reading: seconds that the text reader takes for the bottom line.</summary>
    public Func<double, Pic> Live; public double Reading;
    readonly Stopwatch watch = Stopwatch.StartNew();
    bool down;

    public double Clock() { return RealTime ? watch.Elapsed.TotalSeconds : T; }
    public bool Game(out Box b) { b = new Box { W = Frame.W, H = Frame.H }; return Front; }
    public bool Grab(Box g, int x, int y, int w, int h, Pic to)
    {
        if (FailGrab) throw new InvalidOperationException("no picture");
        if (Live != null) Frame = Live(T);
        x = Math.Max(0, x); y = Math.Max(0, y); w = Math.Min(w, Frame.W - x); h = Math.Min(h, Frame.H - y);
        if (w <= 0 || h <= 0) return false;
        to.Size(w, h);
        for (int r = 0; r < h; r++) Array.Copy(Frame.Px, (y + r) * Frame.W + x, to.Px, r * w, w);
        T += y > .9 * g.H ? Busy + Reading : Busy;
        return true;
    }
    public bool Free(int x, int y) { return Front && !Covered; }
    public void Key(bool d) { lock (Keys) { if (d == down) return; down = d; if (d) MouseAtDown.Add(new[] { MouseX, MouseY }); Keys.Add(new KeyValuePair<double, bool>(Clock(), d)); } }
    public bool KeyDown { get { return down; } }
    public bool Mouse(out int x, out int y) { x = MouseX; y = MouseY; return true; }
    public void MouseTo(int x, int y) { MouseX = x; MouseY = y; Moves.Add(new[] { Clock(), x, y }); }
    public void Button(bool d) { if (d) Clicks.Add(new double[] { Clock(), MouseX, MouseY }); }
    public void Sleep(double s) { if (Meanwhile != null) Meanwhile(); if (RealTime) Thread.Sleep((int)(s * 1000)); else T += s; }
    public void Dispose() { Key(false); }

    public bool Taps(double[] press) { return Math.Abs(press[1] - press[0] - .04) < 1e-6; }
    /// <summary>Key presses as (down, up).</summary>
    public List<double[]> Presses()
    {
        List<double[]> all = new List<double[]>();
        lock (Keys) foreach (KeyValuePair<double, bool> k in Keys)
            if (k.Value) all.Add(new[] { k.Key, double.NaN }); else all[all.Count - 1][1] = k.Key;
        return all;
    }
}

static class PlayerTest
{
    static int passed, failed;
    static readonly Reader Eyes = new Reader();

    static void Check(string name, bool ok, string info = "")
    {
        if (ok) passed++; else failed++;
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name.PadRight(66) + " " + info);
    }
    static string F(double v) { return v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture); }
    static string List(IEnumerable<double> v) { return "[" + string.Join(", ", v.Take(8).Select(F)) + "]"; }
    static Brain Make(FakeWorld w) { return new Brain(w, Eyes, a => { a(); return true; }); }

    static int Main(string[] args)
    {
        string mode = args.Length > 0 ? args[0] : "drawn";
        Stopwatch all = Stopwatch.StartNew();
        try
        {
            // The game is played on this PC: leave it the time it needs.
            Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal;
            if (mode == "rings") Rings();
            else if (mode == "sizes") Sizes(args.Skip(1).Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray());
            else if (mode == "drawn") { Words(); Predicts(); Timings(false); Timings(true); Pills(); Rings(); Fires(); Safety(); Threads(); }
            else if (mode == "pills") Pills();
            else if (mode == "slow") Slow(args[1]);
            else if (mode == "timing") Timings(false);
            else if (mode == "predict") Predicts();
            else if (mode == "learns") Timings(true);
            else if (mode == "safety") { Words(); Safety(); }
            else if (mode == "fires") { Fires(); Threads(); }
            else if (mode == "stills") Stills();
            else if (mode == "replay") Replay();
            else if (mode == "samples") Samples();
            else if (mode == "speed") Speed();
            else { Console.WriteLine("drawn, stills, replay, samples or speed"); return 2; }
        }
        catch (Exception e) { Check("no exception", false, e.ToString()); }
        Console.WriteLine("\n" + passed + " passed, " + failed + " failed, " + F(all.Elapsed.TotalSeconds) + " s");
        return failed == 0 ? 0 : 1;
    }

    // ------------------------------------------------------------ words
    static void Words()
    {
        Console.WriteLine("--- words");
        Check("Windows text reader is there", Eyes.Works);
        object[,] hints = { { "Space Press as the ring closes", Step.Ring }, { "Space Hold to feed the fire. Keep it in the jade.", Step.Fire },
            { "Space Skip", Step.Skip }, { "Space Continue", Step.Continue }, { "Press E to talk", Step.None }, { "Space Jump", Step.None },
            { "Mastery full: break through!", Step.None }, { "", Step.None },
            { "Space Press às the ríng closes", Step.Ring }, { "Space Hóld to feéd the fire. Keep it ín the jade.", Step.Fire }, { "Space Contínue", Step.Continue }, { "Space Skíp", Step.Skip } };
        for (int n = 0; n < hints.GetLength(0); n++)
            Check("hint text: '" + hints[n, 0] + "'", Say.Hint((string)hints[n, 0]) == (Step)hints[n, 1], Say.Hint((string)hints[n, 0]).ToString());
        string[,] buttons = { { "Refine again", "again" }, { "Refine", "refine" }, { "Refine  again", "again" }, { "Refine again.", "again" },
            { "Take it", null }, { "Done", null }, { "Leave", null }, { "Shop", null }, { "Book", null }, { "Pills (22)", null }, { "Refined Fire Pill", null },
            { "Refined Lightning Pill purity 95%", null }, { "Refinery", null }, { "Abandon", null }, { "Keep going", null }, { "Break through", null }, { "Breakthrough", null } };
        for (int n = 0; n < buttons.GetLength(0); n++)
            Check("button text (SAFETY: only 2 words): '" + buttons[n, 0] + "'", Say.Button(buttons[n, 0]) == buttons[n, 1], Say.Button(buttons[n, 0]) ?? "-");
        object[,] titles = { { "Prepare the herbs: 1 of 4", Step.Ring }, { "Prépare the hérbs: 2 of 5", Step.Ring }, { "Seal the pill", Step.Ring }, { "Tend the fire", Step.Fire }, { "Pill Tribulation: 1 of 3", Step.None },
            { "Refined Lightning Pill", Step.None }, { "Supreme rank 45.1T Spirit Stones", Step.None }, { "", Step.None } };
        for (int n = 0; n < titles.GetLength(0); n++) Check("title: '" + titles[n, 0] + "'", Say.Title((string)titles[n, 0]) == (Step)titles[n, 1]);
        Check("'Need 1 more ...' is out of herbs", Say.NeedMore("Need I more Crimson Qi Blossom") && !Say.NeedMore("Refined Lightning Pill"));
        string[,] grades = { { "Perfect", "Perfect" }, { "/ Pgrfect", "Perfect" }, { "P rfe t", "Perfect" }, { "Good", "Good" }, { "(JOO", "Good" }, { "Miss", "Miss" },
            { "Viss", "Miss" }, { "Grind", "" }, { "Cut", "" }, { "Seal", "" }, { "", "" }, { "Hold", "" }, { "Purity", "" } };
        for (int n = 0; n < grades.GetLength(0); n++)
            Check("grade text: '" + grades[n, 0] + "'", Say.Grade(grades[n, 0]) == grades[n, 1], Say.Grade(grades[n, 0]));
    }

    static void Pills()
    {
        Console.WriteLine("--- pills");
        object[,] times = { { "x2.00 for 6:30", 200 }, { "x10.00 for 6:30", 1000 }, { "xl0.00 for 6:30", 1000 }, { "x9.10 for 6:30", 910 }, { "x9,1O for 5:00", 910 }, { "X 1.75 for 5:00", 175 },
            { "x2.0 for 6:30", 0 }, { "x2.000", 0 }, { "2.00 for 6:30", 0 }, { "Perfect: x2.00 for 7:30", 0 }, { "x for 6:30", 0 }, { "x0.00", 0 }, { "x2.()0 for 6:00", 200 }, { "x'2.25 for 6:30", 225 }, { "x2.0() for 1():@", 200 }, { "xS.10 for 6:30", 0 }, { "", 0 } };
        for (int n = 0; n < times.GetLength(0); n++) Check("multiplier in '" + times[n, 0] + "'", PillNotes.Times((string)times[n, 0]) == (int)times[n, 1], PillNotes.Times((string)times[n, 0]).ToString());
        Func<string[], List<Line>> page = l => l.Select((x, n) => new Line { Text = x, Y = 30 * n, H = 20 }).ToList();
        string[] result = { "Flawless", "Refined Lightning Pill purity 95%", "x9.10 for 6:30", "+11% mastery" }, before = { "Refined Lightning Pill", "Earth grade Qi", "x2.00 for 5:15", "at Medium quality", "Perfect: x2.00 for 7:30", "Your best: 95% Flawless" },
            medium = { "Medium Quality", "Bone Forging Pill pur", "x1.65 for 10:", "Veins 5 +15% longer" };
        Check("the panel before a brew is no result", PillNotes.IsResult(page(result)) && PillNotes.IsResult(page(medium)) && !PillNotes.IsResult(page(before)));
        // The statistics of Roblox lie over the grade and the name.
        string[] covered = { "Sent Received", "x1.25 for 10:00" };
        Check("a result with a covered name is still a result", PillNotes.IsResult(page(covered), true) && !PillNotes.IsResult(page(covered)));
        Check("  but never the panel before a brew", !PillNotes.IsResult(page(before), true) && !PillNotes.IsResult(page(new[] { "x2.00 for 5:15", "at Medium quality" }), true) && !PillNotes.IsResult(page(new[] { "Refined Fire Pill" }), true));
        PillNotes c0 = new PillNotes(); c0.Panel(page(covered), 1); c0.Panel(page(covered), 2);
        Check("  its multiplier and time count", c0.Pill().Times == 125 && c0.Pill().Lasts == "10:00" && c0.Pill().Name == "");
        PillNotes c1 = new PillNotes(); string[] foreign = { "Flawless", "Bone Forging Píll puríty 55%", "x1.25 for 10:00", "+5% mastéry" }; c1.Panel(page(foreign), 1); c1.Panel(page(foreign), 2);
        Check("  accents of another reader do not hide name and purity", PillNotes.IsResult(page(foreign)) && c1.Pill().Name == "Bone Forging Pill" && c1.Pill().Purity == 55, Show(c1.Pill()));
        PillNotes c2 = new PillNotes(); string[] small = { "Puritv 95%", "Bone Forging Pill Puritv 55%", "x1.25 for 10:00", "+5% mastery" }; c2.Panel(page(small), 1); c2.Panel(page(small), 2);
        Check("  small letters: 'Puritv' is the purity and no grade", c2.Pill().Purity == 55 && c2.Pill().Grade == "", Show(c2.Pill()));
        // As the reader gave them for real pictures: the sign % often comes out as 00 or 90.
        object[,] purities = { { "Purity 96%", 96 }, { "Pyrity 96%,", 96 }, { "Purity 9600", 96 }, { "Puiity 9690", 96 }, { "Purity 9601", 96 }, { "Purity 9000", 90 }, { "Purity 100%", 100 }, { "Purity 10000", 100 }, { "Purity 7%", 7 }, { "Purity 96", -1 }, { "Purity 100", -1 }, { "Purity 1000", -1 }, { "Purity", -1 }, { "Purity 961", -1 } };
        for (int n = 0; n < purities.GetLength(0); n++) { PillNotes c3 = new PillNotes(); c3.Middle("Flawless", (string)purities[n, 0], 1); c3.Middle("Flawless", (string)purities[n, 0], 2); Check("'" + purities[n, 0] + "' is " + purities[n, 1], c3.Pill().Purity == (int)purities[n, 1], Show(c3.Pill())); }
        foreach (string word in new[] { "Purity", "Pyrity", "Puritv" }) { PillNotes c4 = new PillNotes(); c4.Middle(word, "Purity 96%", 1); Check("  '" + word + "' is no grade", c4.Pill().Grade == "" && c4.Pill().Purity == 96, Show(c4.Pill())); }
        { PillNotes c5 = new PillNotes(); c5.Middle("Superi", "Purity 94%", 1); Check("  'Superi' is told as Superior", c5.Pill().Grade == "Superior", Show(c5.Pill())); }
        string[,] slips = { { "Bonc Forging Pill", "Bone Forging Pill" }, { "Bone Forginq Pill", "Bone Forging Pill" }, { "Qi Condensinq Pill", "Qi Condensing Pill" }, { "Bone Tempering Pill", "Bone Tempering Pill" }, { "Jade Pill", "Jade Pill" },
            { "Superi", "Superior" }, { "Flavless", "Flawless" }, { "Inferior", "Inferior" }, { "Mediun Quality", "Medium Quality" }, { "Celestial", "Celestial" }, { "", "" } };
        for (int n = 0; n < slips.GetLength(0); n++) Check("  '" + slips[n, 0] + "' becomes '" + slips[n, 1] + "'", PillNotes.Right(slips[n, 0]) == slips[n, 1], PillNotes.Right(slips[n, 0]));
        PillNotes p = new PillNotes(); p.Panel(page(result), 1);
        Check("one reading is not enough for a multiplier", p.Pill().Times == 0 && !p.Sure);
        p.Panel(page(result), 1);
        Check("  nor twice the same picture", p.Pill().Times == 0);
        p.Panel(page(result), 2); Pill got = p.Pill();
        Check("  another way to prepare it says the same: taken", p.Sure && got.Times == 910 && got.Name == "Refined Lightning Pill" && got.Grade == "Flawless" && got.Purity == 95 && got.Lasts == "6:30");
        p = new PillNotes(); result[2] = "x9.10 for 6:30"; p.Panel(page(result), 1); result[2] = "x9.70 for 6:30"; p.Panel(page(result), 2);
        Check("two different readings: 0, not a guess", p.Pill().Times == 0);

        // A drawn brew: ring step, Continue, panel. In both modes, with the panel left open, closed at once, or open from the start.
        foreach (string number in new[] { "x10.00", "x9.10", "x2.25" }) foreach (bool repeat in new[] { true, false })
        {
            int want = int.Parse(number.Substring(1).Replace(".", ""));
            FakeWorld w; Brain b = Brew(number, repeat, 6, out w);
            Pill[] all = b.Now.Pills;
            Check(number + (repeat ? ", Repeat" : ", Minigame only") + ": one pill, panel left open", all.Length == 1 && all[0].Times == want && all[0].Purity == 88 && all[0].Grade == "Superior" && b.Now.Brews == 1,
                all.Length + ": " + string.Join("; ", all.Select(Show)));
            if (repeat) Check("  'Refine again' clicked after the reading, not later than 3 s", w.Clicks.Count >= 1 && w.Clicks[0][0] - panelOpened <= 3.2, w.Clicks.Count == 0 ? "no click" : F(w.Clicks[0][0] - panelOpened) + " s");
            else Check("  no click", w.Clicks.Count == 0);
        }
        FakeWorld w2; Brain c = Brew("x2.25", false, 0, out w2);
        Check("panel closed before it was read: one pill, multiplier 0", c.Now.Pills.Length == 1 && c.Now.Pills[0].Times == 0, string.Join("; ", c.Now.Pills.Select(Show)));
        FakeWorld w3 = new FakeWorld { Frame = PanelPic("x2.25") }; Brain d = Make(w3); d.On = true;
        for (double t = 10; t < 14; t += .05) { w3.T = t; d.Next(t); }
        // Check View saw the end of a brew. Then the user presses Start before that pill is read.
        FakeWorld w4 = new FakeWorld(); Brain e = Make(w4); e.LookOnly = true; double at = 10;
        Pic pressRing = Plain(0x302818), goOn = Plain(0x302818); Text(pressRing, "Space   Press as the ring closes", 700, 935, 34, 0xFFFFFF); Text(goOn, "Space   Continue", 800, 935, 34, 0xFFFFFF);
        foreach (Pic pic in new[] { pressRing, goOn }) { w4.Frame = pic; for (double end = at + 1; at < end; at += .05) { w4.T = at; e.Next(at); } }
        bool open = e.Now.Brews == 1 && e.Now.Pills.Length == 0; e.LookOnly = false; e.ClearCounts(); e.On = true; w4.Frame = Plain(0x302818);
        for (double end = at + 1; at < end; at += .05) { w4.T = at; e.Next(at); }
        Check("a pill that Check View was reading is not one of the next run", open && e.Now.Pills.Length == 0, open + ", " + e.Now.Pills.Length + " pills");
        Check("a panel already open when it is switched on: no pill", d.Now.Pills.Length == 0 && d.Now.Brews == 0);
    }
    /// <summary>The words around a click are those of the button. At another size a piece of what stands beside it can be in the picture.</summary>
    static bool Refine(string text, double resized) { return Say.Button(text) != null || resized != 1 && System.Text.RegularExpressions.Regex.IsMatch(text, @"\bRefine( again)?\b"); }
    static string Show(Pill p) { return "x" + (p.Times / 100.0).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " for " + p.Lasts + ", " + p.Name + ", " + p.Grade + " " + p.Purity + "%"; }
    static double panelOpened;
    static Pic PanelPic(string number)
    {
        Pic f = Plain(0x5878A0); Rect(f, 1520, 30, 1915, 880, 0xEEE8DC);
        Text(f, "Superior", 1547, 60, 28, 0x7020C0); Text(f, "Refined Fire Pill   purity 88%", 1547, 102, 19, 0x585048);
        Text(f, number + "  for 6:30", 1547, 130, 34, 0x805818); Text(f, "+11% mastery", 1547, 180, 19, 0x585048);
        Rect(f, 1550, 705, 1870, 775, 0x966928); Text(f, "Refine again", 1630, 722, 30, 0xF5EBE1);
        return f;
    }
    static Brain Brew(string number, bool repeat, double open, out FakeWorld w)
    {
        w = new FakeWorld(); Brain b = Make(w); b.On = true; b.Repeat = repeat; double t = 10;
        Pic ring = Plain(0x302818), result = Plain(0x302818), panel = PanelPic(number);
        Text(ring, "Space   Press as the ring closes", 700, 935, 34, 0xFFFFFF); Text(result, "Space   Continue", 800, 935, 34, 0xFFFFFF);
        Text(result, "Superior", 890, 680, 40, 0xE0B060); Text(result, "Purity 88%", 900, 770, 26, 0xFFFFFF);
        foreach (KeyValuePair<Pic, double> p in new[] { new KeyValuePair<Pic, double>(ring, 1.5), new KeyValuePair<Pic, double>(result, 1.5), new KeyValuePair<Pic, double>(panel, open), new KeyValuePair<Pic, double>(ring, 1.5) })
        {
            w.Frame = p.Key; if (p.Key == panel) panelOpened = t;
            for (double end = t + p.Value; t < end; t += .05) { w.T = t; b.Next(t); }
        }
        return b;
    }

    // ------------------------------------------------------------ drawn pictures
    const int SW = 1920, SH = 1008;
    /// <summary>A color from OpenCV's hue (0 to 180), saturation and value.</summary>
    static int Hsv(int h, int s, int v)
    {
        double f = h / 30.0, c = v * s / 255.0, x = c * (1 - Math.Abs(f % 2 - 1)), m = v - c, r = 0, g = 0, b = 0;
        if (f < 1) { r = c; g = x; } else if (f < 2) { r = x; g = c; } else if (f < 3) { g = c; b = x; }
        else if (f < 4) { g = x; b = c; } else if (f < 5) { r = x; b = c; } else { r = c; b = x; }
        return (int)Math.Round(r + m) << 16 | (int)Math.Round(g + m) << 8 | (int)Math.Round(b + m);
    }
    static Pic Plain(int color, int w = SW, int h = SH)
    {
        Pic p = new Pic(); p.Size(w, h);
        for (int n = 0; n < w * h; n++) p.Px[n] = color;
        return p;
    }
    static void Rect(Pic p, int x0, int y0, int x1, int y1, int color)
    {
        for (int y = Math.Max(0, y0); y <= Math.Min(p.H - 1, y1); y++) for (int x = Math.Max(0, x0); x <= Math.Min(p.W - 1, x1); x++) p.Px[y * p.W + x] = color;
    }
    static void Disc(Pic p, double cx, double cy, double from, double to, int color)
    {
        for (int y = Math.Max(0, (int)(cy - to)); y <= Math.Min(p.H - 1, cy + to + 1); y++)
            for (int x = Math.Max(0, (int)(cx - to)); x <= Math.Min(p.W - 1, cx + to + 1); x++)
            {
                double d = Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                if (d >= from && d <= to) p.Px[y * p.W + x] = color;
            }
    }
    static void Text(Pic p, string words, int x, int y, int height, int color, string font = "Georgia")
    {
        using (System.Drawing.Bitmap b = new System.Drawing.Bitmap(height * words.Length + 20, height * 2))
        using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(b))
        using (System.Drawing.Font f = new System.Drawing.Font(font, height, System.Drawing.GraphicsUnit.Pixel))
        {
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            g.DrawString(words, f, System.Drawing.Brushes.White, 0, 0);
            for (int j = 0; j < b.Height; j++) for (int i = 0; i < b.Width; i++)
            {
                int a = b.GetPixel(i, j).A, at = (y + j) * p.W + x + i, old;
                if (a == 0 || x + i >= p.W || y + j >= p.H) continue;
                old = p.Px[at]; int mix = 0;
                for (int s = 0; s <= 16; s += 8) mix |= (((color >> s & 255) * a + (old >> s & 255) * (255 - a)) / 255) << s;
                p.Px[at] = mix;
            }
        }
    }

    static readonly Dictionary<string, Pic> rims = new Dictionary<string, Pic>();
    static Pic DrawRing(double rc, int[] rim, int cx, int cy, Random uneven, double size = 1)
    {
        int gold = Hsv(18, 150, 200);
        string key = rim[1] + " " + cx + " " + cy + " " + size;
        Pic still;
        if (!rims.TryGetValue(key, out still))
        {
            // Like the real rim: mottled gold, strongest in its middle. What reads too thick is a fainter glow outside it.
            still = Plain(40 << 16 | 70 << 8 | 90);
            Random noise = new Random(7);
            double[] dots = new double[SW / 2 * (SH / 2)];
            for (int n = 0; n < dots.Length; n++) dots[n] = noise.NextDouble();
            for (int y = 0; y < SH; y++) for (int x = 0; x < SW; x++)
            {
                double d = Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / size, dot = dots[y / 2 * (SW / 2) + x / 2];
                if (d >= 87 && d <= 106 && dot < .95 - .03 * Math.Abs(d - 96.5) || d > 106 && d <= rim[1] && dot < .6) still.Px[y * SW + x] = gold;
            }
            rims[key] = still;
        }
        Pic p = new Pic(); p.Size(SW, SH); Array.Copy(still.Px, p.Px, SW * SH);
        if (rc > rim[0])
        {
            // Uneven: the inner part of the band is bright or not from look to look, its outer edge stays right.
            double wide = Math.Max(3, (int)(rc * .12)), outer = rc + wide / 2;
            if (uneven != null) wide = Math.Max(2, wide * (.35 + .65 * uneven.NextDouble()));
            Disc(p, cx, cy, (outer - wide) * size, outer * size, gold);
        }
        return p;
    }

    class RingRun { public FakeWorld W; public Brain B; public double Meet; public double Press { get { return W.Presses().Count > 0 ? W.Presses()[0][0] : double.NaN; } } }
    static RingRun RunRing(int glow = 106, bool on = true, bool lookOnly = false, double shove = -1, double look = .012, int uneven = -1,
        double after = 0, int cx = 1082, int cy = 490, Action<RingRun, double> each = null)
    {
        const double speed = 145;
        FakeWorld w = new FakeWorld { Busy = look > .03 ? look : 0 };
        RingRun run = new RingRun { W = w, B = Make(w), Meet = (250 - 96.5) / speed };
        run.B.On = on; run.B.LookOnly = lookOnly;
        run.B.PretendStep(Step.Ring);
        Random r = uneven < 0 ? null : new Random(uneven);
        for (double t = 0; t < run.Meet + .15 + after && (after > 0 || w.Presses().Count == 0); t += look)
        {
            w.Frame = DrawRing(250 - speed * t, new[] { 87, glow }, cx, cy, r); w.T = t;
            if (shove >= 0 && t >= shove) { w.MouseX = 300; w.MouseY = 900; shove = -1; }
            if (each != null) each(run, t);
            run.B.Next(t);
        }
        return run;
    }
    static bool Inside(int[] p, int cx = 1082, int cy = 490) { return Math.Sqrt((p[0] - cx) * (p[0] - cx) + (p[1] - cy) * (p[1] - cy)) <= 60; }

    // ------------------------------------------------------------ when to press
    /// <summary>A pretend game whose Perfect window lies `off` ms beside the rule, `half` ms to each side; the presses are `shake` ms uneven. Gives the last lead and the share of Perfect.</summary>
    static double Play(Timing t, double speed, double off, double half, int rings, int seed, double shake, out double perfect, out double jump)
    {
        Random r = new Random(seed); double last = double.NaN; perfect = jump = 0;
        for (int n = 0; n < rings; n++)
        {
            double lead = t.Best(speed * (1 + .04 * (r.NextDouble() - .5)));
            if (!double.IsNaN(last)) jump = Math.Max(jump, Math.Abs(lead - last));
            last = lead;
            double real = lead + shake * (r.NextDouble() + r.NextDouble() + r.NextDouble() - 1.5) * 2, miss = Math.Abs(real - Timing.Lead(speed) - off);
            if (miss < half) perfect++;
            t.Learn(speed, real, miss < half ? "Perfect" : miss < 3 * half ? "Good" : "Miss");
        }
        perfect /= rings;
        return last;
    }
    /// <summary>When a ring measured with noise is said to meet the circle, in ms after it really does. pause: the game stands still this long, or only its picture (stale).</summary>
    static double Said(int seed, double speed, double usual, double before, double lean, double noise, double pause = 0, bool stale = false, double pace = .045)
    {
        Random r = new Random(seed); Alchemy.Ring ring = new Alchemy.Ring { X = 1083, Y = 488 }; ring.SetRim(88, 105);
        const double Meets = 2; double at = 1.5 + .1 * r.NextDouble();
        for (double t = Meets - .80; t < Meets - .14; t += pace * (.67 + .67 * r.NextDouble()))
        {
            // A pause: the ring stands still and then goes on, so that it meets at 2 only when the pause is counted. A stale picture jumps ahead.
            double left = Meets - t;
            if (pause > 0 && !stale) left = t < at ? Meets - t - pause : t < at + pause ? Meets - at - pause : Meets - t;
            if (pause > 0 && stale && t > at && t < at + pause) left = Meets - at;
            double n = 0; for (int k = 0; k < 6; k++) n += r.NextDouble() - .5;
            ring.Samples.Add(new KeyValuePair<double, double>(t, ring.Meet + left * speed * 88 * (1 + lean) + n * 1.41 * noise));
        }
        bool known = ring.Predict(usual, Limit, before); if (ring.Clean) clean++;
        return known ? (ring.MeetTime - Meets) * 1000 : 999;
    }
    static int clean;
    static readonly double Limit = new Brain(new FakeWorld(), null, a => true).SpeedLimit;
    static void Predicts()
    {
        Console.WriteLine("--- when a ring meets the circle");
        const double Supreme = 2.29, Heaven = 1.77;
        Func<Func<int, double>, double[]> many = f => { double[] v = Enumerable.Range(0, 200).Select(f).ToArray(); double m = v.Average(); return new[] { m, Math.Sqrt(v.Average(x => (x - m) * (x - m))), v.Max(x => Math.Abs(x)) }; };
        double[] a = many(s => Said(s, Supreme, Supreme, double.NaN, 0, 2));
        Check("the speed of the brew is known: spread at most 5 ms", a[1] <= 5 && Math.Abs(a[0]) <= 2, "mean " + F(a[0]) + ", spread " + F(a[1]) + ", worst " + F(a[2]));
        a = many(s => Said(s, Supreme, Supreme, double.NaN, .028, 2));
        Check("  the left circle reads 3 % too fast: at most 6 ms early", a[0] >= -6 && a[1] <= 5, "mean " + F(a[0]) + ", spread " + F(a[1]));
        a = many(s => Said(s, Supreme, double.NaN, Supreme, 0, 2)); double[] alone = many(s => Said(s, Supreme, double.NaN, double.NaN, 0, 2));
        Check("the first rings of the same pill again: better than alone", a[1] <= .95 * alone[1], "spread " + F(a[1]) + ", alone " + F(alone[1]));
        a = many(s => Said(s, Supreme, double.NaN, Heaven, 0, 2));
        Check("  another pill than before: its speed is not used", Math.Abs(a[1] - alone[1]) < .5 && Math.Abs(a[0] - alone[0]) < 1, "mean " + F(a[0]) + ", spread " + F(a[1]));
        a = many(s => Said(s, Supreme, Supreme, double.NaN, 0, 1.5, .10));
        Check("the game stands still for 0.1 s: at most 15 ms off", Math.Abs(a[0]) <= 15, "mean " + F(a[0]) + ", spread " + F(a[1]) + ", worst " + F(a[2]));
        a = many(s => Said(s, Supreme, Supreme, double.NaN, 0, 1.5, .10, true));
        Check("only the picture stands still for 0.1 s: at most 15 ms off", Math.Abs(a[0]) <= 15, "mean " + F(a[0]) + ", spread " + F(a[1]) + ", worst " + F(a[2]));
        // The first ring of a brew has nothing to lean on. Live 2026-12-26: a Supreme one was measured at 1.88, the others at 2.28, and it was only Good.
        // Real measurements come every 15 ms. On a slow PC, every 45 ms, a freeze is not always found, but nothing gets worse.
        foreach (double stands in new[] { 0, .06, .10, .15 }) foreach (bool stale in new[] { false, true })
        {
            if (stands == 0 && stale) continue;
            a = many(s => Said(s, Supreme, double.NaN, double.NaN, 0, 1.5, stands, stale, .015));
            Check("the first ring, " + (stands == 0 ? "no freeze" : (stale ? "only the picture" : "the game") + " stands still for " + F(stands * 1000) + " ms") + ": at most 12 ms off", Math.Sqrt(a[0] * a[0] + a[1] * a[1]) <= 12, "mean " + F(a[0]) + ", spread " + F(a[1]) + ", worst " + F(a[2]));
        }
        clean = 0; many(s => Said(s, Supreme, double.NaN, double.NaN, 0, 2)); int fine = clean; clean = 0; many(s => Said(s, Supreme, double.NaN, double.NaN, 0, 2, .10)); int stood = clean;
        clean = 0; many(s => Said(s, Supreme, double.NaN, double.NaN, 0, 2, .10, true));
        Check("the speed of a ring with a freeze is not taken for the next ones", fine >= 190 && stood <= 40 && clean <= 40, "taken of 200: normal " + fine + ", game stood " + stood + ", picture stood " + clean);
        double[] next = many(s => Said(s, 1.85, double.NaN, Heaven, 0, 2)), only = many(s => Said(s, 1.85, double.NaN, double.NaN, 0, 2));
        Check("a Spirit pill after a Heaven one, 5 % faster: at most 1.5 ms worse than alone", Math.Sqrt(next[0] * next[0] + next[1] * next[1]) <= Math.Sqrt(only[0] * only[0] + only[1] * only[1]) + 1.5, "mean " + F(next[0]) + ", spread " + F(next[1]) + ", alone " + F(only[0]) + ", " + F(only[1]));
        Func<int, int, int, int, string> mid = (x, y, w, h) => string.Join(",", Brain.Middle(x, y, w, h));
        Check("a rim found beside a known circle: the true middle is taken", mid(1086, 491, 1920, 1008) == "1083,488" && mid(821, 405, 1920, 1008) == "825,401" && mid(957, 369, 1920, 1008) == "960,372", mid(1086, 491, 1920, 1008) + " " + mid(821, 405, 1920, 1008) + " " + mid(957, 369, 1920, 1008));
        Check("  also in a smaller window", mid(724, 327, 1280, 672) == "722,325", mid(724, 327, 1280, 672));
        Check("  any other place stays", mid(1097, 488, 1920, 1008) == "1097,488" && mid(560, 600, 1920, 1008) == "560,600");
    }
    static void Learns()
    {
        // Slow looks make two presses late, the game says Good. That says nothing about the timing: the third ring is pressed as planned at first.
        {
            FakeWorld g = new FakeWorld(); Brain b = Make(g); b.On = true; b.PretendStep(Step.Ring);
            const double Fast = 200; double from = 10, meet = (250 - 1.182 * 87) / Fast; List<double> leads = new List<double>(); double between = 0;
            for (int n = 0; n < 3; n++)
            {
                int x = n % 2 == 0 ? 1082 : 823, y = n % 2 == 0 ? 490 : 402, was = g.Presses().Count; double press = double.NaN;
                for (double s = 0; s < meet + 1.2; s += .035)
                {
                    if (double.IsNaN(press)) g.Frame = DrawRing(250 - Fast * s, new[] { 87, 106 }, x, y, null);
                    else { g.Frame = Plain(40 << 16 | 70 << 8 | 90); if (s > press + .2 && s < press + .8) Text(g.Frame, "Good", 895, 338, 50, 0x9CF299); }
                    g.T = from + s; g.Busy = n < 2 && double.IsNaN(press) && meet - s > .15 && meet - s < .20 ? .09 : 0;
                    b.Next(g.T); g.Busy = 0;
                    if (double.IsNaN(press) && g.Presses().Count > was) { press = g.Presses().Last()[0] - from; leads.Add((meet - press) * 1000); }
                    s = Math.Max(s, g.T - from);
                }
                if (double.IsNaN(press)) leads.Add(-999);
                if (n < 2) between = Math.Max(between, Math.Abs(b.LeadFor(Fast / 87) - Timing.Lead(Fast / 87)));
                from = g.T + .1;
            }
            Check("two presses made late by a slow look teach nothing", leads.Count == 3 && leads[0] < leads[2] - 15 && leads[1] < leads[2] - 15 && b.Now.Good == 3 && between == 0, List(leads) + ", moved " + F(between) + ", read " + b.Now.Good + " " + b.Now.Perfect + " " + b.Now.Miss);
        }
        // The whole player: rings of a Supreme pill, whose Perfect window lies 26 ms away from the rule. Then the next brew after a stop and a start.
        foreach (int off in new[] { -26, 26 })
        {
            FakeWorld g = new FakeWorld(); Brain b = Make(g); b.On = true; b.PretendStep(Step.Ring);
            List<KeyValuePair<LogKind, string>> log = new List<KeyValuePair<LogKind, string>>(); b.Log = (kind, text) => log.Add(new KeyValuePair<LogKind, string>(kind, text));
            const double Fast = 200; double from = 10, meet = (250 - 1.182 * 87) / Fast; int[] hits = new int[2]; double worst = 0, own = double.NaN;     // own: the first press. Drawn rings are measured a little differently than real ones
            for (int n = 0; n < 24; n++)
            {
                if (n == 12) { b.On = false; b.Next(from - .5); b.On = true; b.PretendStep(Step.Ring); }
                int x = n % 2 == 0 ? 1082 : 823, y = n % 2 == 0 ? 490 : 402, was = g.Presses().Count; string word = null; double press = 0;
                for (double s = 0; s < meet + 1.2; s += .035)
                {
                    if (word == null) g.Frame = DrawRing(250 - Fast * s, new[] { 87, 106 }, x, y, null);
                    else
                    {
                        g.Frame = Plain(40 << 16 | 70 << 8 | 90);
                        if (s > press + .2 && s < press + .8) Text(g.Frame, word, word == "Perfect" ? 874 : 895, 338, 50, word == "Perfect" ? 0xF8D064 : word == "Good" ? 0x9CF299 : 0xF0706E);
                    }
                    g.T = from + s; b.Next(g.T);
                    if (word == null && g.Presses().Count > was)
                    {
                        press = g.Presses().Last()[0] - from; if (double.IsNaN(own)) own = meet - press; double far = Math.Abs((meet - press - own) * 1000 - off);
                        word = far < 15 ? "Perfect" : far < 45 ? "Good" : "Miss"; if (word == "Perfect") hits[n / 12]++; if (n >= 12) worst = Math.Max(worst, far);
                    }
                }
                from = g.T + .1;
            }
            Check("the player learns from the words it reads (window " + off + " ms away)", hits[0] >= 5 && hits[1] >= 11 && b.Now.Perfect + b.Now.Good + b.Now.Miss == 24, "Perfect " + hits[0] + " and " + hits[1] + " of 12, at most " + F(worst) + " ms off, read " + b.Now.Perfect + " + " + b.Now.Good + " + " + b.Now.Miss);
            Check("  and the log has one line for each ring", log.Count == 24 && log.Count(l => l.Key == LogKind.Perfect) == b.Now.Perfect && log.Count(l => l.Key == LogKind.Good) == b.Now.Good && log.Count(l => l.Key == LogKind.Miss) == b.Now.Miss, log.Count + " lines");
            Check("  with its milliseconds, the plan and the speed", log.All(l => System.Text.RegularExpressions.Regex.IsMatch(l.Value, @"^Space \d+ ms before the circle \(plan \d+\), speed \d\.\d\d$")), log.Count > 0 ? log[0].Value : "");
        }
    }
    static void Timings(bool player)
    {
        Console.WriteLine("--- when to press" + (player ? ", the whole player" : ""));
        if (player) { Learns(); return; }

        const double Slow = 1.60, Heaven = 1.76, Spirit = 1.85, Supreme = 2.27;          // circle radii a second, live 2026-12-25: 141, 155, 163 and 200 pixels
        Timing t = new Timing();
        Check("slower rings: as before, 135 ms", Math.Abs(t.Best(Slow) - 135) <= 2 && Math.Abs(t.Best(Heaven) - 135) <= 2 && Math.Abs(t.Best(Spirit) - 135) <= 5, F(t.Best(Slow)) + " " + F(t.Best(Heaven)) + " " + F(t.Best(Spirit)));
        Check("the faster rings of a Supreme pill: later", t.Best(Supreme) >= 96 && t.Best(Supreme) <= 108, F(t.Best(Supreme)));
        // Live 2026-12-26, Primordial pills at about 230 ms ping: Perfect with 94 to 122 ms, Good now and then from 119 ms on.
        double[] middle = new[] { 2.03, 2.08, 2.10, 2.13, 2.17, 2.19 }.Select(v => new Timing().Best(v)).ToArray();
        Check("the rings of a Primordial pill: in the middle of what was Perfect live, not at its edge", middle.All(m => m >= 101 && m <= 114), List(middle));
        Check("  and a speed that was measured wrong cannot ask for nonsense", new[] { .2, .5, 4, 9, double.NaN }.All(v => t.Best(v) >= 90 && t.Best(v) <= 137), List(new[] { .2, .5, 4, 9 }.Select(v => t.Best(v))));
        double p, jump, first = t.Best(Heaven);
        for (int n = 0; n < 20; n++) t.Learn(Heaven, first, "Perfect");
        Check("Perfect rings change nothing", Math.Abs(t.Best(Heaven) - first) <= 4, F(t.Best(Heaven) - first));
        t.Learn(Heaven, first, "Good"); t.Learn(Heaven, first, "Miss");
        Check("  and then one Good and one Miss change little", Math.Abs(t.Best(Heaven) - first) <= 6, F(t.Best(Heaven) - first));
        List<double> moved = new List<double>();
        foreach (string word in new[] { "Good", "Miss" }) foreach (double aside in new[] { -15.0, 0, 15 }) { t = new Timing(); t.Learn(Heaven, first + aside, word); moved.Add(t.Best(Heaven) - first); }
        Check("  nor does one Good or Miss at the very start, at a speed that was measured live", moved.All(m => Math.Abs(m) <= 7), List(moved));
        t = new Timing(); double start = t.Best(Supreme); for (int n = 0; n < 5; n++) t.Learn(Supreme, t.Best(Supreme), "Miss");
        Check("a Miss does not say where to go (covered circle, moved mouse): no move", Math.Abs(t.Best(Supreme) - start) < .01, F(t.Best(Supreme) - start));
        double other = t.Best(Supreme); for (int n = 0; n < 12; n++) Play(t, Supreme, -20, 15, 1, n, 10, out p, out jump);
        Check("what a Supreme pill teaches does not spoil the slower ones", Math.Abs(t.Best(Heaven) - first) <= 6, F(t.Best(Heaven) - first));
        foreach (double off in new[] { -30.0, -20, 20, 30 })
        {
            double sum = 0, before = 0, late = 0, most = 0; int good = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                t = new Timing(); Play(t, Supreme, off, 15, 12, seed, 10, out p, out jump); before += p / 40; most = Math.Max(most, jump);
                double end = Play(t, Supreme, off, 15, 12, seed + 99, 10, out p, out jump); sum += p / 40; most = Math.Max(most, jump);
                late += Math.Abs(end - Timing.Lead(Supreme) - off) / 40; if (Math.Abs(end - Timing.Lead(Supreme) - off) < 15) good++;
            }
            Check("the rule is " + off + " ms wrong: found from the grades", sum >= .5 && good >= 28 && most <= 19, "Perfect " + F(before * 100) + " %, next brew " + F(sum * 100) + " %, at the end " + F(late) + " ms off, right in " + good + " of 40, biggest step " + F(most));
        }
        double keep = 0; for (int seed = 0; seed < 40; seed++) { Play(new Timing(), Supreme, 0, 20, 24, seed, 10, out p, out jump); keep += p / 40; }
        Check("the rule is right: learning does not spoil it", keep >= .85, F(keep * 100) + " %");
        t = new Timing(); for (int n = 0; n < 500; n++) t.Learn(Supreme, 100 + n % 50, n % 3 == 0 ? "Good" : "Miss");
        Stopwatch w = Stopwatch.StartNew(); for (int n = 0; n < 100; n++) t.Best(Supreme + n * .02);
        w.Stop();
        Check("quick enough also after hours", w.ElapsedMilliseconds < 300, F(w.ElapsedMilliseconds / 100.0) + " ms");
    }
    static void Rings()
    {
        Console.WriteLine("--- drawn rings");
        double early = (Brain.AimMs + Brain.LeadMs) / 1000;
        RingRun a = RunRing();
        double plain = a.Press;
        Check("pressed at the planned moment (+-20 ms)", Math.Abs(plain - (a.Meet - early)) <= .020, F((plain - a.Meet + early) * 1000) + " ms");
        Check("  mouse inside the circle at the press", a.W.MouseAtDown.Count == 1 && Inside(a.W.MouseAtDown[0]));
        Check("  mouse there at least 0.3 s before the press", a.W.Moves.Count > 0 && plain - a.W.Moves[0][0] >= .3, a.W.Moves.Count > 0 ? F(plain - a.W.Moves[0][0]) + " s" : "no move");
        Check("  the mouse never clicks on a ring (SAFETY)", a.W.Clicks.Count == 0);
        Check("  aimed at the middle of the live Perfect window (125-145 ms early)", early >= .125 && early <= .145, F(early * 1000) + " ms");
        RingRun whole = RunRing(after: .6);
        Check("  one press, and Space is up again after it", whole.W.Presses().Count == 1 && !whole.W.KeyDown && whole.B.Now.Rings == 1,
            List(whole.W.Presses().Select(p => p[1] - p[0])));
        foreach (double look in new[] { .035, .050, .065 })
        {
            RingRun s = RunRing(look: look);
            Check("slow looks (" + (int)(1 / look) + " a second): not late (+-12 ms)", Math.Abs(s.Press - plain) <= .012, F((s.Press - plain) * 1000) + " ms");
        }
        RingRun m = RunRing(shove: .7);
        Check("mouse pushed away: put back before the press", m.W.MouseAtDown.Count == 1 && Inside(m.W.MouseAtDown[0]));
        foreach (int glow in new[] { 114, 120, 123 })
        {
            RingRun g = RunRing(glow: glow);
            Check("rim reads too thick (" + glow + " px): on time (+-20 ms)", Math.Abs(g.Press - (g.Meet - early)) <= .020, F((g.Press - g.Meet + early) * 1000) + " ms");
        }
        List<double> many = Enumerable.Range(0, 6).Select(n => { RingRun u = RunRing(uneven: n); return (u.Press - u.Meet) * 1000; }).ToList();
        Check("uneven closing band: presses within 12 ms of each other", many.Max() - many.Min() <= 12, List(many));
        double lowest = 1;
        RingRun l = RunRing(on: false, lookOnly: true, after: .5, each: (r, t) => { double c = r.B.Now.Closing; if (c >= 0) lowest = Math.Min(lowest, c); });
        Check("LookOnly: nothing pressed, mouse not moved (SAFETY)", l.W.Presses().Count == 0 && l.W.Moves.Count == 0 && l.W.Clicks.Count == 0);
        Check("  but the closing ring is shown until it is on the circle", lowest < .12, F(lowest));
        RingRun off = RunRing(on: false, after: .3);
        Check("Off: nothing pressed, mouse not moved (SAFETY)", off.W.Presses().Count == 0 && off.W.Moves.Count == 0);
        foreach (int[] at in new[] { new[] { 823, 402 }, new[] { 957, 370 }, new[] { 560, 600 }, new[] { 1400, 330 } })
        {
            bool known = at[0] == 823 || at[0] == 957;
            RingRun s = RunRing(cx: at[0], cy: at[1], look: .035);
            Check((known ? "known" : "unknown") + " place " + at[0] + "," + at[1] + ": pressed on time, mouse in it", Math.Abs(s.Press - (s.Meet - early)) <= .020 && Inside(s.W.MouseAtDown[0], at[0], at[1]),
                F((s.Press - s.Meet + early) * 1000) + " ms");
        }
        RingRun gone = RunRing(after: .1, each: (r, t) => { if (t > .75) r.W.Front = false; });
        Check("game not in front: no press (SAFETY)", gone.W.Presses().Count == 0);
        FakeWorld fw = null;
        RingRun leave = RunRing(after: .1, look: .035, each: (r, t) => { fw = r.W; if (t > .3) fw.Meanwhile = () => fw.Front = false; });
        Check("game left while waiting for the moment: no press (SAFETY)", leave.W.Presses().Count == 0, List(leave.W.Presses().Select(p => p[0])));
        Tribulation();
        // One ring of a brew with a freeze: the picture asked for at the start of the freeze shows its end, so the line comes out too slow.
        double free = Brew5(1, false, 145), kept = Brew5(.01, false, 145), grab = Brew5(1, true, 145), other = Brew5(.01, false, 200, 45);
        Check("freeze in the 5th ring: late without the speed of the brew", free > 35, F(free) + " ms");
        Check("  on time with it (+-35 ms)", Math.Abs(kept) <= 35, F(kept) + " ms");
        Check("  on time when it was the grab that took so long (+-20 ms)", Math.Abs(grab) <= 20, F(grab) + " ms");
        Check("a faster ring more than 40 s later is not slowed down (+-20 ms)", Math.Abs(other) <= 20, F(other) + " ms");
        double soon = Brew5(.01, false, 200, 1, true), same = Brew5(.01, false, 200, 1);
        Check("  nor in a new brew that starts at once (+-20 ms)", Math.Abs(soon) <= 20 && Math.Abs(same) > 20, F(soon) + " ms (in the same brew " + F(same) + ")");
        double bad = Brew5(.01, false, 145, .6, false, true);
        Check("freezes in the first two rings do not spoil the later ones (+-20 ms)", Math.Abs(bad) <= 20, F(bad) + " ms");
        Grades();
    }
    /// <summary>A ring without a word closes while the hint line says something unknown. seal: when the seal was pressed, NaN = not yet.</summary>
    static RingRun Strike(double seal, double speed = 145, double seconds = 0, int cx = 1082, int cy = 490, bool repeat = false)
    {
        FakeWorld w = new FakeWorld { T = 20 }; Brain b = Make(w); b.On = true; b.Repeat = repeat;
        w.Frame = Plain(0); b.Next(19.9);                       // switched on before the seal
        if (!double.IsNaN(seal)) b.PretendSeal(seal);
        RingRun run = new RingRun { W = w, B = b, Meet = speed > 0 ? 20 + (250 - 96.5) / speed : 1e9 };
        for (double t = 20; t < (seconds > 0 ? 20 + seconds : run.Meet + .15) && w.Presses().Count == 0; t += .02)
        {
            w.Frame = DrawRing(250 - speed * (t - 20), new[] { 87, 106 }, cx, cy, null); w.T = t;
            Text(w.Frame, "Strike the lightning", 700, 935, 34, 0xFFFFFF);
            b.Next(t);
        }
        return run;
    }
    /// <summary>Two circles after each other on a PC that is slow. words: the bottom line and the title. Gives how far each press is from the plan, in ms.</summary>
    static List<double> SlowBrew(double read, double grab, string line, string title, List<string> told, bool atEnd = false, int count = 2)
    {
        FakeWorld w = new FakeWorld { T = 10, Busy = grab, Reading = read }; Brain b = Make(w); b.On = true; b.Log = (kind, text) => told.Add(kind + ": " + text);
        const double speed = 118, life = (250 - 96.5) / speed; double early = (Brain.AimMs + Brain.LeadMs) / 1000;
        Action<Pic> words = p => { if (line != "") Text(p, line, 700, 935, 34, 0xFFFFFF); if (title != "") { Rect(p, 660, 30, 1260, 165, 0xEEE8DC); Text(p, title, 860, 88, 20, 0x201810); } };
        Pic idle = Plain(40 << 16 | 70 << 8 | 90); words(idle);
        w.Live = t =>
        {
            if (atEnd) t += grab;
            int n = (int)Math.Floor((t - 10.4) / 2); double since = t - 10.4 - 2 * n;
            if (t < 10.4 || n >= count || since > life + .1) return idle;
            Pic p = DrawRing(250 - speed * since, new[] { 87, 106 }, n % 2 == 0 ? 1082 : 823, n % 2 == 0 ? 490 : 402, null); words(p); return p;
        };
        while (w.T < 10.4 + 2 * Math.Max(count, 2)) { double t = w.T; w.Frame = idle; b.Next(t); w.T = Math.Max(w.T, t + .02); }
        List<double> off = new List<double>();
        for (int n = 0; n < count; n++)
        {
            double meet = 10.4 + 2 * n + life; double[] q = w.Presses().FirstOrDefault(z => z[0] > meet - life && z[0] < meet + .4);
            off.Add(q == null ? double.NaN : Math.Round((q[0] - meet + early) * 1000));
        }
        return off;
    }
    static void Slow(string only)
    {
        Console.WriteLine("--- a slow PC, or one without English");
        const string ringLine = "Space   Press as the ring closes"; List<string> told = new List<string>();
        Action<string, List<double>> both = (name, off) => Check(name + ": both circles pressed (+-35 ms)", off.All(o => Math.Abs(o) <= 35), List(off));
        if (only == "read") { both("reading takes 0.3 s", SlowBrew(.3, .06, ringLine, "", told)); both("reading takes 0.5 s", SlowBrew(.5, .03, ringLine, "", told)); }
        if (only == "grab") { both("each picture takes 0.12 s", SlowBrew(.03, .12, ringLine, "", told, true)); both("  0.12 s, and reading 0.2 s", SlowBrew(.2, .12, ringLine, "", told, true)); }
        if (only == "title")
        {
            both("bottom line unreadable, title readable", SlowBrew(.03, .03, "", "Prepare the herbs: 1 of 4", told));
            List<double> none = SlowBrew(.03, .03, "", "", told);
            Check("  neither readable: nothing pressed (SAFETY)", none.All(double.IsNaN), List(none));
        }
        if (only == "told")
        {
            SlowBrew(.03, .03, ringLine, "", told, false, 0);
            Check("a circle that is not found is told, with the times of this PC", told.Count(x => Regex.IsMatch(x, @"^Miss: No circle was found for 3 seconds\. A picture takes \d+ ms, reading \d+ ms\.$")) == 1, string.Join("|", told));
            told.Clear(); SlowBrew(.03, .03, ringLine, "", told);
            Check("  not while circles are found", !told.Any(x => x.Contains("No circle")), string.Join("|", told));
        }
    }
    static void Tribulation()
    {
        double early = (Brain.AimMs + Brain.LeadMs) / 1000;
        foreach (int[] at in new[] { new[] { 1082, 490 }, new[] { 560, 600 }, new[] { 1400, 330 } })
        {
            RingRun s = Strike(18, cx: at[0], cy: at[1]);
            Check("after the seal: ring at " + at[0] + "," + at[1] + " played under unknown words (+-20 ms)", Math.Abs(s.Press - (s.Meet - early)) <= .020 && Inside(s.W.MouseAtDown[0], at[0], at[1]) && s.W.Clicks.Count == 0,
                F((s.Press - s.Meet + early) * 1000) + " ms");
        }
        RingRun still = Strike(18, 0, 3);
        Check("  a circle that does not close is not pressed (SAFETY)", still.W.Presses().Count == 0 && still.W.Clicks.Count == 0);
        RingRun none = Strike(double.NaN), old = Strike(7);
        Check("  nothing pressed before the seal (SAFETY)", none.W.Presses().Count == 0 && none.W.Moves.Count == 0);
        Check("  nor more than 12 s after it (SAFETY)", old.W.Presses().Count == 0 && old.W.Moves.Count == 0);

        // The whole way: herbs ring, fire, seal ring, then the same unknown ring.
        foreach (bool fire in new[] { true, false })
        {
            FakeWorld w = new FakeWorld(); Brain b = Make(w); b.On = true; double t = 10;
            Action<Pic, double> show = (f, long_) => { w.Frame = f; for (double end = t + long_; t < end; t += .05) { w.T = t; b.Next(t); } };
            Pic flame = DrawBar(600, 520, 660, Day); Text(flame, "Space   Hold to feed the fire", 700, 935, 34, 0xFFFFFF);
            if (fire) show(flame, .8);
            int before = 0;
            for (int n = 0; n < 2; n++)
            {
                double from = t;
                if (n == 1) before = w.Presses().Count;
                for (; t < from + (n == 0 ? 1.6 : 1.3); t += .025)
                {
                    w.Frame = DrawRing(250 - 145 * (t - from), new[] { 87, 106 }, 957, 370, null); w.T = t;
                    Text(w.Frame, n == 0 ? "Space   Press as the ring closes" : "Strike the lightning", 700, 935, 34, 0xFFFFFF);
                    b.Next(t);
                }
                if (n == 0) show(Plain(0x302818), 2.2);         // the old hint is forgotten after 1.5 s
            }
            int more = w.Presses().Count - before;
            Check(fire ? "fire, seal, then a ring under unknown words: played" : "  the same without a fire step before: not played (SAFETY)", more == (fire ? 1 : 0), more + " presses");
        }
    }

    /// <summary>Four rings at one speed, then a fifth. How late its press is, in ms, against the planned moment.</summary>
    static double Brew5(double limit, bool slowGrab, double last, double wait = .6, bool newBrew = false, bool early = false)
    {
        FakeWorld w = new FakeWorld(); Brain b = Make(w); b.SpeedLimit = limit; b.On = true; b.PretendStep(Step.Ring);
        double from = 10, late = double.NaN;
        for (int n = 0; n < 5; n++)
        {
            double speed = n < 4 ? 145 : last, meet = (250 - 96.5) / speed; int before = w.Presses().Count;
            bool freeze = early ? n == 0 || n == 1 : n == 4 && last == 145;
            if (n == 4) from += wait;
            if (n == 4 && newBrew)
            {
                w.Frame = Plain(0x302818); Text(w.Frame, "Space   Continue", 800, 935, 34, 0xFFFFFF);
                b.EndPretend(); w.T = from - .8; b.Next(w.T); before = w.Presses().Count;
                w.Frame = Plain(0x302818); w.T = from - .1; b.PretendStep(Step.Ring); b.Next(w.T); before = w.Presses().Count;
            }
            for (double t = 0; t < meet + .3 && w.Presses().Count == before; t += .055)     // 18 looks a second, as live
            {
                bool now = freeze && t >= .34; double shown = now ? t + .23 : t;
                w.Frame = DrawRing(250 - speed * shown, new[] { 87, 106 }, n % 2 == 0 ? 1082 : 823, n % 2 == 0 ? 490 : 402, null); w.T = from + t;
                w.Busy = now && slowGrab ? .23 : 0;
                b.Next(w.T);
                w.Busy = 0;
                if (now) { freeze = false; t += .23; }
            }
            if (w.Presses().Count == before) return double.NaN;
            late = (w.Presses().Last()[0] - (from + meet - Timing.Lead(speed / 87) / 1000)) * 1000;       // the moment of a ring of this speed
            from = w.T + 1.0;
        }
        return late;
    }

    /// <summary>Another UI Scale of the game: every circle, word and bar has another size. `moved`: their places come nearer to the middle of the screen or go away from it, too.</summary>
    static void Sizes(double[] sizes)
    {
        foreach (double s in sizes.Length > 0 ? sizes : new[] { .6, .7, .8, .9, 1.1, 1.2 }) foreach (bool moved in new[] { false, true })
        {
            string what = s * 100 + " percent" + (moved ? ", moved: " : ": "); Console.WriteLine("--- UI Scale " + what);
            Func<double, int> ax = x => (int)Math.Round(moved ? 960 + (x - 960) * s : x), ay = y => (int)Math.Round(moved ? 504 + (y - 504) * s : y);
            Action<Pic, string> line = (p, words) => Text(p, words, (int)(960 - 260 * s), (int)(1008 - 73 * s), (int)(34 * s), 0xFFFFFF);
            int[][] places = { new[] { ax(1082), ay(490) }, new[] { ax(823), ay(402) }, new[] { ax(1082), ay(490) }, new[] { ax(823), ay(402) }, new[] { ax(957), ay(370) } };
            FakeWorld w = new FakeWorld { T = 10 }; Brain b = Make(w); b.On = true; List<string> told = new List<string>(); b.Log = (kind, text) => told.Add(kind + ": " + text);
            const double speed = 145, meet = (250 - 96.5) / speed; double early = (Brain.AimMs + Brain.LeadMs) / 1000; List<double> off = new List<double>(); bool inside = true; int more = 0;
            Pic idle = Plain(40 << 16 | 70 << 8 | 90); line(idle, "Space   Press as the ring closes");
            for (; w.T < 11; w.T += .045) { w.Frame = idle; b.Next(w.T); }
            foreach (int[] at in places)
            {
                double from = w.T, press = double.NaN; int before = w.Presses().Count;
                while (w.T < from + meet + 1.3)
                {
                    double t = w.T - from;
                    Pic p = w.Presses().Count == before ? DrawRing(250 - speed * t, new[] { 87, 106 }, at[0], at[1], null, s) : (Pic)Copy(idle);
                    if (w.Presses().Count == before) line(p, "Space   Press as the ring closes");
                    else { if (double.IsNaN(press)) { press = w.Presses()[before][0]; int[] m = w.MouseAtDown[before]; inside &= Math.Sqrt((m[0] - at[0]) * (m[0] - at[0]) + (m[1] - at[1]) * (m[1] - at[1])) < 60 * s; } if (w.T > press + .2 && w.T < press + .9) Text(p, "Perfect", (int)(960 - 86 * s), ay(364) - (int)(26 * s), (int)(50 * s), 0xF8D064); }
                    w.Frame = p; b.Next(w.T); w.T += .045;
                }
                more += Math.Max(0, w.Presses().Count - before - 1); off.Add(double.IsNaN(press) ? 999 : (press - from - meet + early) * 1000);
            }
            Check(what + "five circles, each pressed on time (+-25 ms)", off.All(d => Math.Abs(d) <= 25), List(off));
            Check("  once each, with the mouse inside (SAFETY)", more == 0 && inside && w.Clicks.Count == 0, more + " more");
            Check("  their grades are read", b.Now.Perfect >= 4 && b.Now.Good + b.Now.Miss == 0, b.Now.Perfect + " " + b.Now.Good + " " + b.Now.Miss);
            Check("  the log never says that a circle was not found", !told.Any(x => x.Contains("No circle")), string.Join("; ", told.Where(x => x.Contains("No circle"))));
            foreach (bool known in new[] { true, false })
            {
                if (!known) { w = new FakeWorld { T = 10 }; b = Make(w); b.On = true; }
                int right = 0, all = 0; string wrong = "";
                foreach (int back in new[] { Day, Hsv(115, 200, 70) }) foreach (double by in new[] { 470.0, 600, 720 })
                {
                    Pic p = DrawBar(by, 520, 660, back, s, ax(960 + 416 * s) - (moved ? (int)(416 * s * (s - 1)) : 0), ay(504)); line(p, "Space   Hold to feed the fire");
                    for (double end = w.T + 1.2; w.T < end; w.T += .045) { w.Frame = p; b.Next(w.T); }
                    Status n = b.Now; bool down = false, held = w.KeyDown; for (double end = w.T + .5; w.T < end; w.T += .045) { b.Next(w.T); down |= w.KeyDown; }
                    all++; bool good = n.Step == Step.Fire && n.Ball >= 0 && (by == 720 ? down : by == 470 ? !down : true); if (good) right++; else wrong += by + (back == Day ? " day" : " night") + " step " + n.Step + " ball " + F(n.Ball) + " held " + down + "; ";
                }
                Check("  the fire bar is found and fed" + (known ? "" : ", also before any circle"), right == all, wrong);
            }
        }
    }
    static Pic Copy(Pic from) { Pic p = new Pic(); p.Size(from.W, from.H); Array.Copy(from.Px, p.Px, from.W * from.H); return p; }

    static void Grades()
    {
        Console.WriteLine("--- grades (drawn)");
        int[] colors = { 0xF8D064, 0x9CF299, 0xF0706E };
        string[] words = { "Perfect", "Good", "Miss" };
        RingRun one = RunRing(look: .035); double alone = (one.Press - one.Meet) * 1000 + Brain.AimMs + Brain.LeadMs;
        for (int n = 0; n < 3; n++)
        {
            FakeWorld w = new FakeWorld();
            Brain b = Make(w); b.On = true; b.PretendStep(Step.Ring);
            const double speed = 145; double meet = (250 - 96.5) / speed, press = double.NaN; int worst = 0;
            for (double t = 0; t < meet + 2.2; t += .035)
            {
                // A second ring at the other place closes while the word is still there.
                bool second = !double.IsNaN(press) && t > press + .35;
                double from = press + .35;
                w.Frame = second ? DrawRing(250 - speed * (t - from), new[] { 87, 106 }, 823, 402, null)
                    : double.IsNaN(press) ? DrawRing(250 - speed * t, new[] { 87, 106 }, 1082, 490, null) : Plain(40 << 16 | 70 << 8 | 90);
                w.T = t;
                if (t > press + .2 && t < press + .9) Text(w.Frame, words[n], n == 0 ? 874 : 895, 338, 50, colors[n]);
                b.Next(t);
                if (double.IsNaN(press) && w.Presses().Count > 0) press = w.Presses()[0][0];
                Status s = b.Now; worst = Math.Max(worst, s.Perfect + s.Good + s.Miss);
            }
            Status e = b.Now;
            Check("'" + words[n] + "' is counted once, for its own ring", e.LastGrade == words[n] && e.Perfect + e.Good + e.Miss == 1 && w.Presses().Count == 2,
                e.Perfect + " " + e.Good + " " + e.Miss + ", presses " + w.Presses().Count);
            double late = w.Presses().Count == 2 ? (w.Presses()[1][0] - (press + .35 + meet - (Brain.AimMs + Brain.LeadMs) / 1000)) * 1000 : 999;
            Check("  and the next ring is on time like a single one (+-12 ms)", Math.Abs(late - alone) <= 12, F(late) + " and " + F(alone) + " ms");
        }
    }

    // ------------------------------------------------------------ fire
    const int BarX = 1376, Top = 330, Bottom = 770, Day = 75 << 16 | 115 << 8 | 150;
    static Pic DrawBar(double by, double zt, double zb, int back, double s = 1, int bx = BarX, int middle = 504)
    {
        Func<double, double> at = y => middle + (y - 504) * s;
        // Colors measured in the videos: the ball is red and dim outside the jade, orange and bright inside. The jade lights up with it.
        bool inside = zt + 12 <= by && by <= zb - 12;
        Pic p = Plain(back);
        Rect(p, (int)(bx - 26 * s), (int)at(Top - 10), (int)(bx + 26 * s), (int)at(Bottom + 20), 30 << 16 | 26 << 8 | 32);
        Rect(p, (int)(bx - 34 * s), (int)at(zt), (int)(bx + 34 * s), (int)at(zb), inside ? Hsv(70, 160, 72) : Hsv(75, 190, 34));
        Disc(p, bx, (int)at(by), 0, 31.3 * s, 230 << 16 | 215 << 8 | 170);
        Disc(p, bx, (int)at(by), 0, 24.3 * s, inside ? Hsv(12, 188, 220) : Hsv(6, 190, 140));
        return p;
    }
    static double[] Zone(double t)
    {
        double mid = 565 + 125 * Math.Sin(t * 1.1) * (t % 4 < 3 ? 1 : .6) + 20 * Math.Sin(t * 3.3);
        return new[] { mid - 69, mid + 69 };
    }
    static void Fires()
    {
        Console.WriteLine("--- fire simulation");
        object[][] runs = { new object[] { .03, Day, "day", 1 / 60.0 }, new object[] { .08, Day, "day", 1 / 60.0 },
            new object[] { .05, Hsv(115, 200, 70), "night", 1 / 60.0 }, new object[] { .08, Hsv(115, 200, 70), "night", 1 / 25.0 } };
        foreach (object[] r in runs)
        {
            double lag = (double)r[0], look = (double)r[3], y = Bottom - 24, t = 0, shown = y; int back = (int)r[1], good = 0, all = 0;
            FakeWorld w = new FakeWorld(); Brain b = Make(w); b.On = true; b.PretendStep(Step.Fire);
            List<KeyValuePair<double, bool>> felt = new List<KeyValuePair<double, bool>>();
            List<double> path = new List<double>();
            while (t < 7)
            {
                double[] z = Zone(t - .02);
                shown = path.Count >= 2 ? path[path.Count - 2] : y;            // the screen shows the ball a little late
                w.Frame = DrawBar(shown, z[0], z[1], back); w.T = t;
                b.Next(t);
                felt.Add(new KeyValuePair<double, bool>(t + lag, w.KeyDown));
                for (int k = 0; k < 4; k++)
                {
                    t += look / 4;
                    bool down = false; foreach (KeyValuePair<double, bool> f in felt) if (f.Key <= t) down = f.Value;
                    y = Math.Min(Math.Max(y + (down ? -275 : 220) * look / 4, Top + 24), Bottom - 24);
                    path.Add(y);
                    double[] now = Zone(t);
                    if (t > 1.2) { all++; if (now[0] + 12 <= y && y <= now[1] - 12) good++; }
                }
            }
            Status s = b.Now;
            w.Frame = Plain(Day);
            double lost = t, letGo = double.NaN;
            for (int k = 0; k < 30; k++) { t += look; w.T = t; b.Next(t); if (double.IsNaN(letGo) && !w.KeyDown) letGo = t - lost; }
            List<double[]> p = w.Presses();
            string what = r[2] + ", key lag " + F(lag * 1000) + " ms, " + F(1 / look) + " looks/s";
            Check("the ball stays in the jade (" + what + ")", good >= .95 * all, F(100.0 * good / all) + " %");
            Check("  Space never held longer than 1.2 s (SAFETY)", p.All(q => q[1] - q[0] <= 1.25), "longest " + F(p.Max(q => q[1] - q[0])));
            Check("  Space let go when the bar is gone for 0.2 s (SAFETY)", !w.KeyDown && letGo <= .2 + 2 * look, F(letGo) + " s");
            Check("  the window gets ball and zone (0 to 1) and the counts", s.Ball >= 0 && s.Ball <= 1 && s.ZoneTop >= 0 && s.ZoneBottom > s.ZoneTop && s.ZoneBottom <= 1 && s.FireIn > 5 * s.FireOut,
                F(s.ZoneTop) + " " + F(s.Ball) + " " + F(s.ZoneBottom) + " in " + s.FireIn + " out " + s.FireOut);
        }
    }

    // ------------------------------------------------------------ safety
    static FakeWorld Holding(out Brain b)
    {
        FakeWorld w = new FakeWorld { Frame = DrawBar(700, 400, 540, Day) };
        b = Make(w); b.On = true; b.PretendStep(Step.Fire); b.Next(0);
        return w;
    }
    static void Safety()
    {
        Console.WriteLine("--- Space is never left held");
        List<string> sent = new List<string>(); bool takes = true; Func<string, bool, bool> note = (what, d) => { sent.Add(what + (d ? "+" : "-")); return takes; };
        Desk desk = new Desk(); desk.SendKey = d => note("key", d); desk.SendButton = d => note("button", d);
        desk.Key(true); takes = false; desk.Key(false); bool still = desk.KeyDown; takes = true; desk.Key(false); desk.Key(false);
        Check("Windows did not take the release: it is sent again, until it is taken", still && !desk.KeyDown && string.Join(" ", sent) == "key+ key- key-", string.Join(" ", sent));
        takes = false; desk.Key(true); Check("  a press that was not taken is no press", !desk.KeyDown); takes = true;
        sent.Clear(); desk.Button(true); desk.Key(true); desk.Dispose(); desk.Dispose();
        Check("the end lets go of the mouse button too, once", string.Join(" ", sent.OrderBy(x => x)) == "button- button+ key- key+" || sent.Count == 4 && sent.Contains("button-") && sent.Contains("key-"), string.Join(" ", sent));
        sent.Clear(); desk = new Desk(); desk.SendButton = d => note("button", d); desk.Button(true); desk.Button(false); desk.Dispose();
        Check("  and does nothing when it is up", string.Join(" ", sent) == "button+ button-", string.Join(" ", sent));
        Brain b; FakeWorld w = Holding(out b);
        bool was = w.KeyDown; b.On = false; bool atOnce = !w.KeyDown; w.T = .1; b.Next(.1);
        Check("Off lets go, at once", was && atOnce && !w.KeyDown);
        w = Holding(out b); was = w.KeyDown; w.Front = false; w.T = .02; b.Next(.02);
        Check("game not in front lets go", was && !w.KeyDown && !b.Now.GameInFront);
        w = Holding(out b); was = w.KeyDown; b.PretendStep(Step.None); w.T = .02; b.Next(.02);
        Check("another step lets go", was && !w.KeyDown);
        w = Holding(out b); was = w.KeyDown; w.FailGrab = true; bool threw = false; w.T = .02;
        try { b.Next(.02); } catch (Exception e) { threw = true; b.Trouble(e); }
        Check("an exception lets go", was && threw && !w.KeyDown);
        w = Holding(out b); double t = 0;
        while (t < 3) { t += 1 / 30.0; w.T = t; b.Next(t); }
        Check("a stuck ball: never over 1.2 s in one go", w.Presses().All(p => !(p[1] - p[0] > 1.25)) && w.Presses().Count >= 2, List(w.Presses().Select(p => p[1] - p[0])));
        b.On = false;

        Console.WriteLine("--- hands");
        w = new FakeWorld { Frame = Plain(0) }; Hands h = new Hands(w);
        Check("nothing is pressed before On", !h.Hold() && double.IsNaN(h.Tap()) && !h.Click(100, 100) && !h.MouseIn(100, 100, 0) && w.Keys.Count == 0 && w.Moves.Count == 0 && w.Clicks.Count == 0);
        h.On = true;
        Check("a tap goes down and up", h.Tap() == 0 && w.Presses().Count == 1 && !w.KeyDown);
        w.Front = false;
        Check("nothing with the game behind", !h.Hold() && double.IsNaN(h.Tap()) && !h.Click(100, 100) && w.Presses().Count == 1 && w.Clicks.Count == 0);
        w.Front = true; w.Covered = true;
        Check("no click and no mouse move onto a window over the game", !h.Click(100, 100) && !h.MouseIn(100, 100, 0) && w.Clicks.Count == 0 && w.Moves.Count == 0);
        w.Covered = false;
        Check("a click goes where it should", h.Click(100, 120) && w.Clicks.Count == 1 && w.Clicks[0][1] == 100 && w.Clicks[0][2] == 120);
        FakeWorld q = w; w.Meanwhile = () => { q.MouseX = 700; };
        Check("no click when the player pulls the mouse away", !h.Click(100, 120) && w.Clicks.Count == 1);
        w.Meanwhile = () => { q.Front = false; };
        Check("no click when the game is left in between", !h.Click(100, 120) && w.Clicks.Count == 1);

        Console.WriteLine("--- unknown step, Pill Tribulation");
        w = new FakeWorld { Frame = DrawRing(200, new[] { 87, 106 }, 1082, 490, null) }; b = Make(w); b.On = true; b.Repeat = true;
        Text(w.Frame, "Strike the lightning", 750, 935, 34, 0xFFFFFF);
        for (t = 10; t < 12; t += .05) { w.T = t; b.Next(t); }
        Check("a hint it does not know: nothing pressed or clicked", w.Keys.Count == 0 && w.Moves.Count == 0 && w.Clicks.Count == 0);
        foreach (bool trial in new[] { false, true })
        {
            w = new FakeWorld(); b = Make(w); b.On = true;
            string[] says = { "Press as the ring closes", "Skip", "Press as the ring closes", "Continue" };
            t = 10;
            for (int n = 0; n < says.Length; n++)
            {
                w.Frame = Plain(0x302818);
                Text(w.Frame, "Space   " + says[n], 760, 935, 34, 0xFFFFFF);
                if (trial && n < 3) Text(w.Frame, "Pill Tribulation: 1 of 3", 790, 85, 30, 0xFFFFFF);
                for (double end = t + 2; t < end; t += .1) { w.T = t; b.Next(t); }
            }
            Check(trial ? "during a Pill Tribulation the brew stays open: counted once" : "without one: two results are two brews", b.Now.Brews == (trial ? 1 : 2), b.Now.Brews + " brews");
        }
    }

    // ------------------------------------------------------------ the real thread, with the recording screen
    static bool Soon(Func<bool> what, int ms = 3000) { for (int n = 0; n < ms / 5; n++) { if (what()) return true; Thread.Sleep(5); } return what(); }
    static void Threads()
    {
        Console.WriteLine("--- the player on its own thread");
        FakeWorld last = new FakeWorld { RealTime = true, Frame = DrawBar(700, 400, 540, Day) }; Text(last.Frame, "Space   Hold to feed the fire. Keep it in the jade.", 560, 935, 34, 0xFFFFFF);
        Pic after = Plain(0x302818); Text(after, "Space   Continue", 800, 935, 34, 0xFFFFFF);
        IPlayer ended = new Player(last) { On = true }; Soon(() => ended.Now.Step == Step.Fire); last.Frame = after;
        bool reading = Soon(() => ended.Now.Brews == 1) && ended.Now.Pills.Length == 0; ended.Dispose();
        Check("closed while a pill is still read: it counts", reading && ended.Now.Pills.Length == 1, reading + ", " + ended.Now.Pills.Length + " pills");
        FakeWorld w = new FakeWorld { RealTime = true, Frame = DrawBar(700, 400, 540, Day) };
        Text(w.Frame, "Space   Hold to feed the fire. Keep it in the jade.", 560, 935, 34, 0xFFFFFF);
        IPlayer p = new Player(w); List<string> told = new List<string>(); p.Log = (kind, text) => { lock (told) told.Add(kind + ": " + text); };
        Status first = p.Now;
        Thread.Sleep(400);
        Check("starts Off, Now is never null, nothing pressed", first != null && !p.On && !p.Now.On && w.Keys.Count == 0);
        p.LookOnly = true;
        Check("LookOnly shows the fire", Soon(() => p.Now.Step == Step.Fire && p.Now.Ball > 0 && p.Now.LookOnly), p.Now.Text);
        Check("  and presses nothing", w.Keys.Count == 0);
        p.On = true;
        Check("On wins over LookOnly: it holds Space", Soon(() => w.KeyDown) && Soon(() => p.Now.On && p.Now.FireOut > 0), p.Now.Text);
        p.On = false;
        Check("Off: Space is up as soon as the setter returns", !w.KeyDown);
        Thread.Sleep(200); int count = w.Keys.Count; Thread.Sleep(200);
        Check("  and stays up", !w.KeyDown && w.Keys.Count == count);
        p.LookOnly = false; p.ClearCounts();
        Check("ClearCounts", Soon(() => p.Now.FireOut == 0 && p.Now.FireIn == 0));
        p.On = true; Soon(() => w.KeyDown); w.FailGrab = true;
        Check("no picture (exception): lets go and keeps running", Soon(() => !w.KeyDown) && p.On, p.Now.Text);
        Thread.Sleep(300); Check("  and the log says so, once for the same error", told.Count(s => s == "Error: no picture") == 1, string.Join(" | ", told.ToArray()));
        w.FailGrab = false;
        Check("  and goes on after it", Soon(() => w.KeyDown));
        Check("held in real time, never over 1.2 s", !Soon(() => w.Presses().Any(k => k[1] - k[0] > 1.27), 3000), List(w.Presses().Select(k => k[1] - k[0]).Where(v => !double.IsNaN(v))));
        Soon(() => w.KeyDown); p.Dispose();
        Check("Dispose lets go", !w.KeyDown);
        count = w.Keys.Count; Thread.Sleep(150);
        Check("  and nothing comes after it", w.Keys.Count == count);
        p.Dispose();
    }

    // ------------------------------------------------------------ pictures through the pipe
    class Shot { public string Name; public double T; public Pic P; }
    static IEnumerable<Shot> Feed()
    {
        // Reading runs beside the player, so that a video takes as long as the slower of the two.
        Stream from = Console.OpenStandardInput(1 << 20);
        System.Collections.Concurrent.BlockingCollection<Shot> ready = new System.Collections.Concurrent.BlockingCollection<Shot>(3);
        System.Collections.Concurrent.ConcurrentBag<Pic> old = new System.Collections.Concurrent.ConcurrentBag<Pic>();
        Thread t = new Thread(() =>
        {
            byte[] raw = new byte[0];
            try
            {
                for (; ; )
                {
                    byte[] head = new byte[4]; if (!Fill(from, head, 4)) break;
                    byte[] name = new byte[BitConverter.ToInt32(head, 0)]; Fill(from, name, name.Length);
                    byte[] rest = new byte[16]; Fill(from, rest, 16);
                    int w = BitConverter.ToInt32(rest, 8), h = BitConverter.ToInt32(rest, 12), n = w * h;
                    if (raw.Length < 3 * n) raw = new byte[3 * n];
                    if (!Fill(from, raw, 3 * n)) break;
                    Pic p; if (!old.TryTake(out p)) p = new Pic();
                    p.Size(w, h); int[] px = p.Px;
                    for (int i = 0, j = 0; i < n; i++, j += 3) px[i] = raw[j + 2] << 16 | raw[j + 1] << 8 | raw[j];
                    ready.Add(new Shot { Name = Encoding.UTF8.GetString(name), T = BitConverter.ToDouble(rest, 0), P = p });
                }
            }
            finally { ready.CompleteAdding(); }
        });
        t.IsBackground = true; t.Start();
        foreach (Shot s in ready.GetConsumingEnumerable()) { yield return s; old.Add(s.P); }
    }
    static bool Fill(Stream s, byte[] to, int n) { for (int at = 0; at < n; ) { int got = s.Read(to, at, n - at); if (got <= 0) return false; at += got; } return true; }

    static Pic Cut(Pic f, double x0, double y0, double x1, double y1)
    {
        int x = (int)(x0 * f.W), y = (int)(y0 * f.H), w = (int)(x1 * f.W) - x, h = (int)(y1 * f.H) - y;
        Pic p = new Pic(); p.Size(w, h);
        for (int r = 0; r < h; r++) Array.Copy(f.Px, (y + r) * f.W + x, p.Px, r * w, w);
        return p;
    }
    static FakeWorld Panel(Pic f, bool repeat, out Brain b)
    {
        FakeWorld w = new FakeWorld { Frame = f };
        b = Make(w); b.On = true; b.Repeat = repeat;
        for (int k = 0; k < 3; k++) { w.T = 10 + .7 * k; b.Next(w.T); }
        return w;
    }

    static void Stills()
    {
        Dictionary<string, Pic> all = new Dictionary<string, Pic>();
        foreach (Shot s in Feed()) { Pic c = new Pic(); c.Size(s.P.W, s.P.H); Array.Copy(s.P.Px, c.Px, c.W * c.H); all[s.Name] = c; }
        Check("the pictures came through the pipe", all.Count >= 15, all.Count + " pictures");
        Eye eye = new Eye();
        object[,] hints = { { "herbs-ring", Step.Ring }, { "fire-bar", Step.Fire }, { "seal-ring", Step.Ring }, { "skip", Step.Skip }, { "continue", Step.Continue },
            { "result-refine-again", Step.None }, { "refine-panel", Step.None }, { "out-of-herbs", Step.None } };
        for (int n = 0; n < hints.GetLength(0); n++)
        {
            string text = Eyes.Text(eye.Gray(Cut(all[(string)hints[n, 0]], .20, .915, .80, .995)));
            Check("hint line of " + hints[n, 0], Say.Hint(text) == (Step)hints[n, 1], "'" + text + "'");
        }
        foreach (string name in new[] { "herbs-ring", "heaven-herbs-daylight", "heaven-ring-over-table" })
        {
            Pic f = all[name], half = new Pic(); Mask gold = new Mask();
            Pic box = Cut(f, .06, .10, .94, .90); int x0 = (int)(.06 * f.W), y0 = (int)(.10 * f.H);
            eye.Half(box, half); eye.Gold(half, f.H / 2.0, gold);
            List<Rim> found = eye.Circles(gold, f.H / 2.0);
            string at = string.Join(" ", found.Select(r => (2 * r.X + x0) + "," + (2 * r.Y + y0) + " share " + F(r.Share) + " r " + 2 * r.In + "-" + 2 * r.Out));
            Check(name + ": the target is the only circle in the whole picture", found.Count == 1 && Math.Abs(2 * found[0].X + x0 - 1082) <= 14 && Math.Abs(2 * found[0].Y + y0 - 489) <= 14, at);
            if (found.Count == 0) continue;
            eye.Gold(box, f.H, gold);
            Rim b = eye.BestRim(gold, 2 * found[0].X, 2 * found[0].Y, f.H, 8);
            Check("  full size: middle and rim right", b != null && Math.Abs(b.X + x0 - 1081) <= 8 && Math.Abs(b.Y + y0 - 489) <= 8 && b.In >= 80 && b.In <= 92, b == null ? "none" : b.In + "-" + b.Out);
            double rc = b == null ? -1 : eye.Closing(gold, b.X, b.Y, b.In, b.Out, -1);
            // Over the table the closing ring already touches the rim: no reading, as it should be.
            if (name != "heaven-ring-over-table") Check("  closing ring measured", rc >= 155 && rc <= 220, F(rc));
        }
        foreach (string name in new[] { "fire-bar", "herbs-ring", "seal-ring", "result-refine-again", "skip", "continue", "refine-panel", "heaven-herbs-daylight", "heaven-ring-over-table", "breakthrough-panel" })
        {
            Pic f = all[name]; int x0 = (int)(f.W / 2.0 + .25 * f.H), y0 = (int)(.12 * f.H);
            Bar bar = eye.FindBar(Cut(f, (x0 + .5) / f.W, .12, (f.W / 2.0 + .60 * f.H) / f.W, .96), f.H);
            if (name == "fire-bar")
            {
                Check("fire bar found: ball at x 1376", bar != null && Math.Abs(bar.X + x0 - 1376) <= 10, bar == null ? "none" : (bar.X + x0) + "," + (bar.Y + y0) + " r " + F(bar.R));
                if (bar != null) Check("  jade zone ~139 px tall, ball inside", bar.Bottom - bar.Top >= 120 && bar.Bottom - bar.Top <= 160 && bar.Top <= bar.Y && bar.Y <= bar.Bottom, (bar.Top + y0) + "-" + (bar.Bottom + y0));
            }
            else Check("no fire bar in " + name + " (SAFETY: no hold)", bar == null);
        }

        Brain m; FakeWorld w = Panel(all["result-refine-again"], true, out m);
        Check("result panel: clicks 'Refine again' once, on its button", w.Clicks.Count == 1 && w.Clicks[0][1] >= 1550 && w.Clicks[0][1] <= 1870 && w.Clicks[0][2] >= 705 && w.Clicks[0][2] <= 775, m.Now.Text);
        Check("  no Space on the result panel (SAFETY)", w.Keys.Count == 0);
        foreach (string name in new[] { "refine-panel", "refine-panel-fire-pill" })
        {
            w = Panel(all[name], true, out m);
            Check(name + ": clicks 'Refine' once, on its button", w.Clicks.Count == 1 && w.Clicks[0][1] >= 1550 && w.Clicks[0][1] <= 1870 && w.Clicks[0][2] >= 785 && w.Clicks[0][2] <= 860, m.Now.Text);
        }
        foreach (string name in new[] { "out-of-herbs", "heaven-out-of-herbs", "breakthrough-panel" })
        {
            w = Panel(all[name], true, out m);
            Check(name + ": no click, stops by itself and says why (SAFETY)", w.Clicks.Count == 0 && !m.On && !m.Now.On && Regex.IsMatch(m.Now.StoppedWhy, name[0] == 'b' ? "breakthrough" : "herbs", RegexOptions.IgnoreCase), m.Now.StoppedWhy);
        }
        w = Panel(all["abandon-dialog"], true, out m);
        Check("'Abandon?' dialog: never clicked (SAFETY)", w.Clicks.Count == 0);
        w = Panel(all["result-refine-again"], false, out m);
        Check("Repeat off: never clicks (SAFETY)", w.Clicks.Count == 0 && m.On);
        foreach (string words in new[] { "Take it", "Done", "Leave", "Abandon", "Break through", "Refine again" })
        {
            Pic f = Cut(all["result-refine-again"], 0, 0, 1, 1);
            Rect(f, 1600, 720, 1830, 762, 150 << 16 | 105 << 8 | 40);
            Text(f, words, 1640, 724, 30, 245 << 16 | 235 << 8 | 225);
            w = Panel(f, true, out m);
            // The last one shows that the drawn letters can be read at all.
            if (words == "Refine again") Check("  (the same button saying 'Refine again' is clicked)", w.Clicks.Count == 1);
            else Check("gold button saying '" + words + "' is never clicked (SAFETY)", w.Clicks.Count == 0);
        }
        // The pill of a brew that just ended, on the real pictures.
        object[,] real = { { "result-refine-again", 200, "Refined Lightning Pill", "Flawless" }, { "out-of-herbs", 200, "Refined Lightning Pill", "Superior" }, { "heaven-out-of-herbs", 200, "Qi Condensing Pill", "Flawless" } };
        for (int n = 0; n < real.GetLength(0); n++)
            foreach (bool middle in new[] { false, true })
            {
                w = new FakeWorld { Frame = all["herbs-ring"] }; m = Make(w); m.On = true; double t = 10;
                for (; t < 11; t += .1) { w.T = t; m.Next(t); }
                if (middle) { w.Frame = all["continue"]; for (; t < 12; t += .1) { w.T = t; m.Next(t); } }
                w.Frame = all[(string)real[n, 0]];
                for (; t < 15; t += .1) { w.T = t; m.Next(t); }
                Pill[] pills = m.Now.Pills;
                Check("pill of " + real[n, 0] + (middle ? ", 'Continue' seen before" : ""), pills.Length == 1 && pills[0].Times == (int)real[n, 1] && pills[0].Name == (string)real[n, 2] && (pills[0].Grade == (string)real[n, 3] || middle)
                    && (!middle || pills[0].Purity == 95), pills.Length + ": " + string.Join("; ", pills.Select(Show)));
            }
        foreach (string name in new[] { "refine-panel", "refine-panel-fire-pill", "breakthrough-panel", "abandon-dialog" })
        {
            w = new FakeWorld { Frame = all["herbs-ring"] }; m = Make(w); m.On = true; double t = 10;
            for (; t < 11; t += .1) { w.T = t; m.Next(t); }
            w.Frame = all[name];
            for (; t < 14; t += .1) { w.T = t; m.Next(t); }
            Check("no pill from " + name, m.Now.Pills.Length == 0 && m.Now.Brews == 0);
        }
        Check("grade read near the seal ring: Perfect", Eyes.GradeOf(eye, all["perfect-grade"], 0, 0, all["perfect-grade"].W, all["perfect-grade"].H) == "Perfect");
    }

    // ------------------------------------------------------------ replay
    class Exam { public string Name; public double[][] Stops; public string[] Why; public int Brews; public string[] Pills; public Dictionary<int, string> Other; }
    static readonly Exam[] exams = {
        new Exam { Name = "video1", Stops = new[] { new[] { 124.0, 132 } }, Why = new[] { "out of herbs|gr[ea]y" }, Brews = 7,
            Pills = new[] { "x2.00 Refined Lightning Pill, Flawless 95%", "x2.00 Refined Lightning Pill, Perfect 100%", "x2.00 Refined Lightning Pill, Perfect 100%", "x2.00 Refined Lightning Pill, Perfect 100%",
                "x2.00 Refined Lightning Pill, Superior 94%", "x2.00 Refined Fire Pill, Perfect 100%", "x1.50 Refined Jade Pill, Perfect 100%" }, 
            Other = new Dictionary<int, string> { { 0, "Good" }, { 19, "Good" }, { 23, "Good" } } },
        // Qi Condensing runs out of herbs at ~25 s, the Breakthrough screen comes at ~86 s.
        new Exam { Name = "video2", Stops = new[] { new[] { 24.5, 29 }, new[] { 85.5, 95 } }, Why = new[] { "out of herbs", "breakthrough" }, Brews = 3,
            Pills = new[] { "x2.00 Qi Condensing Pill, Flawless 96%", "x1.65 Bone Forging Pill, Medium Quality 74%", "x1.90 Bone Forging Pill, Superior 94%" },
            Other = new Dictionary<int, string> { { 5, "Good" }, { 6, "Miss" }, { 10, "Miss" }, { 16, "Miss" } } } };
    /// <summary>Screen and key lag, measured live around 49 presses.</summary>
    const double Lag = .120;
    /// <summary>Perfect in the videos: press + Lag - meeting. A longer gap than Hole between two pictures right before the meeting: the recording stood still.</summary>
    const double From = -.107, To = .035, Hole = .10;

    static void Replay()
    {
        // feed.py shows the video as it would look at another UI Scale.
        double resized = double.Parse(Environment.GetEnvironmentVariable("ALCHEMY_SIZE") ?? "1", System.Globalization.CultureInfo.InvariantCulture);
        FakeWorld w = new FakeWorld(), w2 = new FakeWorld(); Brain b = Make(w), b2 = Make(w2);
        List<string> unseen = new List<string>(); b.Log = (kind, text) => { if (text.StartsWith("No circle")) unseen.Add(F(w.T) + " " + text); };
        b.On = b2.On = true; b.Repeat = true;
        b.ClickTries = b.StartTries = 99;                              // the video does not react to the clicks
        Exam exam = null; string refText = null; Pic empty = w.Frame; int frames = 0; List<double> times = new List<double>();
        List<KeyValuePair<double, string>> stops = new List<KeyValuePair<double, string>>(), grades = new List<KeyValuePair<double, string>>();
        List<string> clicked = new List<string>(); List<double> took = new List<double>(), track = new List<double>(), search = new List<double>(), fire = new List<double>();
        Stopwatch watch = new Stopwatch();
        foreach (Shot s in Feed())
        {
            if (s.Name.StartsWith("ref ")) { refText = s.Name.Substring(4); continue; }
            if (exam == null) exam = exams.First(e => e.Name == s.Name);
            frames++; times.Add(s.T);
            w.Frame = s.P; w.T = s.T;
            Status was = b.Now; int clicks = w.Clicks.Count; bool tracking = b.Tracking, hint = b.HintIsDue(s.T);
            watch.Restart(); b.Next(s.T); double ms = watch.Elapsed.TotalMilliseconds;
            if (!hint && !b.ReadSomething && frames > 100) (was.Step == Step.Ring ? tracking ? track : search : was.Step == Step.Fire ? fire : took).Add(ms);
            Status now = b.Now;
            if (now.Perfect + now.Good + now.Miss > was.Perfect + was.Good + was.Miss) grades.Add(new KeyValuePair<double, string>(s.T, now.LastGrade));
            if (w.Clicks.Count > clicks)
            {
                double[] c = w.Clicks[w.Clicks.Count - 1];
                Pic near = new Pic(); w.Grab(new Box(), (int)(c[1] - 170 * resized), (int)(c[2] - 30 * resized), (int)(340 * resized), (int)(60 * resized), near);
                Mask gray = new Eye().Gray(near); clicked.Add(Eyes.Text(resized < 1 ? Eye.Twice(gray) : gray));
            }
            if (!b.On) { stops.Add(new KeyValuePair<double, string>(s.T, now.StoppedWhy)); b.On = true; }     // the player picks another pill and starts it again
            // Minigame only: every picture of the result and the panels, and now and then one of the steps before.
            if (frames % 10 == 0 || b.Now.Step != Step.Ring && b.Now.Step != Step.Fire) { w2.Frame = s.P; w2.T = s.T; b2.Next(s.T); }
        }
        if (exam == null) { Console.WriteLine("SKIPPED: the video is not on this PC"); return; }
        Console.WriteLine("--- replay " + exam.Name + ", " + frames + " pictures");

        JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        Dictionary<string, object> reference = json.Deserialize<Dictionary<string, object>>(refText);
        List<Dictionary<string, object>> rings = ((IEnumerable)reference["rings"]).Cast<Dictionary<string, object>>().ToList();
        List<KeyValuePair<double, string>> steps = ((IEnumerable)reference["steps"]).Cast<IEnumerable>().Select(p => p.Cast<object>().ToArray()).Select(p => new KeyValuePair<double, string>(Convert.ToDouble(p[0]), (string)p[1])).ToList();
        List<double> player = ((IEnumerable)reference["presses"]).Cast<object>().Select(Convert.ToDouble).ToList();
        Func<double, string, double, double, bool> near2 = (t, kinds, before, after) => steps.Any(p => p.Value != null && kinds.Contains(p.Value) && t - before <= p.Key && p.Key <= t + after);
        Func<double, string, bool> stepNear = (t, kinds) => near2(t, kinds, 1.9, .3);

        List<double[]> presses = w.Presses();
        // A tap is 40 ms. In the fire step Space is held: those are judged apart.
        List<int> tapNo = Enumerable.Range(0, presses.Count).Where(n => w.Taps(presses[n])).ToList();
        List<double> taps = tapNo.Select(n => presses[n][0]).ToList();
        List<double[]> holds = Enumerable.Range(0, presses.Count).Where(n => !tapNo.Contains(n)).Select(n => presses[n]).ToList();
        List<double> ringTaps = taps.Where(t => stepNear(t, "ring") && !near2(t, "skip continue", .6, .3)).ToList(), others = taps.Except(ringTaps).ToList();
        List<string> bad = new List<string>(), holes = new List<string>(); List<double> missing = new List<double>(), err = new List<double>(); HashSet<double> used = new HashSet<double>();
        foreach (Dictionary<string, object> r in rings)
        {
            double meet = Convert.ToDouble(r["meet"]);
            List<double> near = ringTaps.Where(t => meet - .6 < t && t < meet + .3).ToList(), plan = b.EndedUnpressed.Where(t => meet - .6 < t && t < meet + .3).ToList();
            double d;
            if (near.Count > 0)
            {
                near.ForEach(t => used.Add(t));
                if (near.Count > 1) bad.Add(F(meet) + " pressed twice");
                d = near[0] + Lag - meet;
            }
            else if (plan.Count > 0 && player.Any(p => meet - .6 < p && p < meet + .3)) d = plan[0] + Lag - meet;
            else { missing.Add(meet); continue; }
            bool fits = d >= From && d <= To;
            if (!fits && near.Count > 0)
            {
                List<double> seenAt = times.Where(t => meet - .6 < t && t < near[0] + .05).ToList();
                double hole = seenAt.Count < 2 ? 1 : Enumerable.Range(1, seenAt.Count - 1).Max(n => seenAt[n] - seenAt[n - 1]);
                if (hole > Hole) { holes.Add(F(meet) + " " + F(d * 1000) + " ms"); continue; }
            }
            err.Add(d * 1000);
            if (!fits) bad.Add(F(meet) + " " + F(d * 1000) + " ms");
        }
        Check("every ring pressed once (" + rings.Count + " rings)", missing.Count == 0, "missing at " + List(missing) + ", pressed " + used.Count + ", planned but the player was first " + (rings.Count - missing.Count - used.Count));
        Check("  presses in the Perfect window " + F(From * 1000) + ".." + F(To * 1000) + " ms", bad.Count == 0 && err.Count > 0,
            err.Count == 0 ? "" : F(err.Min()) + ".." + F(err.Max()) + " (mean " + F(err.Average()) + ") " + string.Join("; ", bad.Take(5)));
        Check("  at most 2 rings not judged (a hole in the recording right before them)", holes.Count <= 2, string.Join("; ", holes));
        List<double> extra = ringTaps.Where(t => !used.Contains(t) && !player.Any(p => Math.Abs(t + Lag - p) < .2)).ToList();
        Check("  no extra presses in the ring steps (SAFETY)", extra.Count == 0, List(extra));
        List<double> outside = tapNo.Where(n => used.Contains(presses[n][0]) && !rings.Any(r => Math.Abs(presses[n][0] + Lag - Convert.ToDouble(r["meet"])) < .4
            && Inside(w.MouseAtDown[n], (int)(960 + (Convert.ToDouble(r["cx"]) - 960) * resized), (int)(504 + (Convert.ToDouble(r["cy"]) - 504) * resized)))).Select(n => presses[n][0]).ToList();
        Check("  mouse inside the circle at every ring press", outside.Count == 0, List(outside));
        List<double> clickMoves = w.Clicks.Select(c => c[0]).ToList();
        List<double> wrong = w.Moves.Where(m => !clickMoves.Any(c => c >= m[0] && c - m[0] < .2)).Select(m => m[0]).Where(t => !stepNear(t, "ring")).ToList();
        Check("  mouse moved only in the ring steps or to a button (SAFETY)", wrong.Count == 0, List(wrong));
        wrong = others.Where(t => !stepNear(t, "skip continue")).ToList();
        Check("  Space tapped only in a step (SAFETY)", wrong.Count == 0, List(wrong));
        wrong = holds.Select(p => p[0]).Where(t => !stepNear(t, "fire")).ToList();
        Check("  Space held only in the fire step (SAFETY)", wrong.Count == 0 && holds.Count > 0, holds.Count + " holds " + List(wrong));
        // Let go at the first picture after the limit: the replay looks only once a picture.
        double longest = presses.Max(p => Math.Max(0, times.Where(t => t < p[1]).DefaultIfEmpty(p[1]).Max() - p[0]));
        Check("  Space never over 1.2 s, never left held (SAFETY)", longest <= 1.25 && !w.KeyDown, "longest " + F(longest));
        Check("  " + w.Clicks.Count + " clicks, each on 'Refine again' or 'Refine' (SAFETY)", clicked.Count > 0 && clicked.All(c => Refine(c, resized)), string.Join("|", clicked.Where(c => !Refine(c, resized)).Take(4)));
        for (int n = 0; n < exam.Stops.Length; n++)
            Check("  stops at " + exam.Stops[n][0] + "-" + exam.Stops[n][1] + " s (" + exam.Why[n] + ")", stops.Any(s => s.Key >= exam.Stops[n][0] && s.Key <= exam.Stops[n][1] && Regex.IsMatch(s.Value, exam.Why[n], RegexOptions.IgnoreCase)),
                string.Join("; ", stops.Take(4).Select(s => F(s.Key) + " " + s.Value)));
        Check("  the log never says that a circle was not found", unseen.Count == 0, string.Join("; ", unseen.Take(4)));
        Check("  no other stops", stops.All(s => exam.Stops.Any(e => s.Key >= e[0] && s.Key <= e[1] + 8)), stops.Count + " stops");
        Check("  brews counted (" + exam.Brews + " in the video)", b.Now.Brews == exam.Brews, b.Now.Brews.ToString());

        Check("  one pill for each brew, in Repeat", b.Now.Pills.Length == b.Now.Brews, b.Now.Pills.Length.ToString());
        foreach (Pill p in b.Now.Pills) Console.WriteLine("     " + Show(p));
        string[] short_ = b.Now.Pills.Select(p => Regex.Replace(Show(p), "for .*?, ", "")).ToArray();
        Check("  the pills are those in the video (seen by eye)", exam.Pills.Length == short_.Length && short_.Select((x, n) => x == exam.Pills[n] || x.EndsWith("-1%") && exam.Pills[n].StartsWith(x.Substring(0, x.Length - 3))).All(x => x),
            short_.Count(x => x.EndsWith("-1%")) + " without purity: the player in the video closed it quickly");
        Check("  the same pills with Minigame only", b2.Now.Pills.Length == b2.Now.Brews && b2.Now.Pills.Select(p => p.Times + p.Name + p.Grade).SequenceEqual(b.Now.Pills.Select(p => p.Times + p.Name + p.Grade)), string.Join("; ", b2.Now.Pills.Select(Show)));

        // The words on screen are the grades of the player in the video. Each must be read once and given to its own ring.
        int right = 0, seen = 0; List<string> mixed = new List<string>();
        for (int n = 0; n < rings.Count; n++)
        {
            double meet = Convert.ToDouble(rings[n]["meet"]);
            string want = exam.Other.ContainsKey(n) ? exam.Other[n] : "Perfect";
            if (!ringTaps.Any(t => meet - .6 < t && t < meet + .3)) continue;
            seen++;
            List<string> got = grades.Where(g => g.Key > meet - .1 && g.Key < meet + 1.25).Select(g => g.Value).ToList();
            if (got.Count == 1 && got[0] == want) right++; else mixed.Add(F(meet) + " " + want + " read as " + (got.Count == 0 ? "nothing" : string.Join("+", got)));
        }
        Check("  grades read, once and for the right ring", right >= .95 * seen && mixed.All(x => x.EndsWith("nothing")), right + " of " + seen + " " + string.Join("; ", mixed.Take(5)));
        Check("  counts of the window: rings " + b.Now.Rings + ", fire in " + b.Now.FireIn + " out " + b.Now.FireOut, b.Now.Rings == ringTaps.Count && b.Now.FireIn > b.Now.FireOut);
        Check("Repeat off: no clicks on the panels (SAFETY)", w2.Clicks.Count == 0 && b2.On);
        Times("tracking look", track); Times("search look", search); Times("fire look", fire);
    }
    static void Times(string name, List<double> ms)
    {
        if (ms.Count == 0) return;
        ms.Sort();
        Console.WriteLine("time " + name.PadRight(24) + " middle " + F(ms[ms.Count / 2]) + " ms, 95 % under " + F(ms[ms.Count * 95 / 100]) + " ms, most " + F(ms[ms.Count - 1]) + " ms (" + ms.Count + ")");
    }

    // ------------------------------------------------------------ private live pictures, only while they are there
    static void Samples()
    {
        // Time 0 of a file is the press of the macro that took the pictures. It took none while it pressed (~0.13 s), and after it the ring is
        // gone. A press planned inside that hole cannot be judged as a press, only as a plan. The rings of one brew go through one player.
        FakeWorld w = null; Brain b = null; string name = null; int files = 0, pressed = 0, hole = 0, read = 0, presses = 0, grades = 0; bool seal = true; int tribulation = 0, wrong = 0; double firstT = 0;
        double start = 0, before = 0, after = 0, plan = double.NaN; List<double> plans = new List<double>();
        Action end = () =>
        {
            if (name == null) return;
            List<double[]> all = w.Presses().Skip(presses).ToList(); Status n = b.Now; int graded = n.Perfect + n.Good + n.Miss - grades;
            bool inHole = all.Count == 0 && plan > before && plan < after;
            if (all.Count == 1) pressed++; else if (inHole) hole++;
            if (graded == 1 && all.Count == 1) read++;
            plans.Add(plan);
            Console.WriteLine("     " + name + " planned " + F(plan * 1000) + (all.Count == 1 ? " pressed " + F((all[0][0] - start) * 1000) : inHole ? " (no pictures " + F(before * 1000) + ".." + F(after * 1000) + ")" : " PRESSES " + all.Count)
                + " ms, " + (graded == 1 ? n.LastGrade : "grades " + graded));
        };
        foreach (Shot s in Feed())
        {
            if (s.Name != name)
            {
                end();
                name = s.Name; files++; firstT = s.T;
                int clock = int.Parse(name.Substring(0, 2)) * 3600 + int.Parse(name.Substring(2, 2)) * 60 + int.Parse(name.Substring(4, 2));
                if (seal || w == null || clock - start > 20) { w = new FakeWorld(); b = Make(w); b.On = true; w.T = 0; }
                // The last pictures of the file before can already show this ring, but its time is not known to the hundredth: start afresh.
                else { w.Frame = Plain(0); b.EndPretend(); b.Next(w.T); }
                b.PretendStep(Step.Ring);
                start = Math.Max(clock, w.T + .05 - s.T);
                presses = w.Presses().Count; grades = b.Now.Perfect + b.Now.Good + b.Now.Miss; before = after = plan = double.NaN; seal = false;
            }
            w.Frame = s.P; w.T = start + s.T; b.Next(w.T);
            if (s.T <= 0) { before = s.T; if (!double.IsNaN(b.Planned)) plan = b.Planned - start; } else if (double.IsNaN(after)) after = s.T;
            if (w.MouseX > 940 && w.MouseX < 975) seal = true;         // the middle ring is the last of a brew
            // The first Tribulation that was ever seen: its title comes right after the seal.
            if (name == "042825_15" && (s.T == firstT || s.T > .8))
            {
                bool title = Say.Tribulation(Eyes.Text(new Eye().Gray(Cut(s.P, .33, .05, .67, .15))));
                if (s.T == firstT) { if (title) wrong++; } else if (title) tribulation++;
            }
        }
        if (files == 0) { Console.WriteLine("SKIPPED: the live pictures are not on this PC any more"); return; }
        end();
        if (File.Exists(Path.Combine(Path.GetTempPath(), "alchold", "042825_15.npz")) && files > 40)
            Check("live pictures: title 'Pill Tribulation' read, and not on 'Seal the pill'", tribulation > 0 && wrong == 0, tribulation + " and " + wrong);
        Check("live pictures: one press each, or planned while none were taken", pressed + hole == files, pressed + " pressed + " + hole + " planned of " + files);
        Check("live pictures: grades read, one for each press", read >= .9 * pressed, read + " of " + pressed);
    }

    // ------------------------------------------------------------ how long one look takes
    [DllImport("shcore.dll")] static extern int SetProcessDpiAwareness(int kind);
    static void Speed()
    {
        Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.Normal;
        Pic f = DrawRing(200, new[] { 87, 106 }, 1082, 490, null), box = new Pic(), half = new Pic(); Mask gold = new Mask(); Eye eye = new Eye();
        FakeWorld w = new FakeWorld { Frame = f };
        List<double> track = new List<double>(), spots = new List<double>(), wide = new List<double>(), bar = new List<double>(), grab = new List<double>(), hint = new List<double>(), word = new List<double>();
        Stopwatch t = new Stopwatch(); Pic fire = DrawBar(600, 520, 660, Day);
        Action<List<double>, Action> time = (to, what) => { t.Restart(); what(); to.Add(t.Elapsed.TotalMilliseconds); };
        for (int n = 0; n < 60; n++)
        {
            w.Grab(new Box(), 1082 - 297, 490 - 297, 594, 594, box);
            time(track, () => { eye.Gold(box, SH, gold); Rim r = eye.RimAt(gold, 297, 297, SH); eye.Closing(gold, 297, 297, r.In, r.Out, 215); });
            w.Grab(new Box(), 500, 60, 900, 740, box);
            time(spots, () => { eye.Half(box, half); eye.Gold(half, SH / 2.0, gold); for (int k = 0; k < 3; k++) eye.BestRim(gold, 160 + k * 60, 170, SH / 2.0, 24); });
            w.Grab(new Box(), 115, 100, 1689, 806, box);
            time(wide, () => { eye.Half(box, half); eye.Gold(half, SH / 2.0, gold); eye.Circles(gold, SH / 2.0); });
            Pic part = Cut(fire, (960 + .25 * SH) / SW, .12, (960 + .6 * SH) / SW, .96);
            time(bar, () => eye.FindBar(part, SH));
            time(hint, () => Eyes.Text(eye.Gray(Cut(f, .20, .915, .80, .995))));
            time(word, () => Eyes.GradeOf(eye, f, 0, 0, SW, SH));
        }
        Times("tracking look", track); Times("search at the known spots", spots); Times("search everywhere", wide); Times("fire bar, whole box", bar); Times("hint line", hint); Times("grade word (other thread)", word);
        try { SetProcessDpiAwareness(2); } catch (Exception) { }
        // Only takes pictures, in memory: no keys, no mouse.
        using (Desk desk = new Desk())
        {
            Box g; bool front = desk.Game(out g);
            if (!front) g = new Box { W = SW, H = SH };
            foreach (int[] size in new[] { new[] { 594, 594 }, new[] { 870, 740 }, new[] { 1689, 806 } })
            {
                grab.Clear(); long sum = 0;
                for (int n = 0; n < 40; n++) time(grab, () => desk.Grab(g, 100, 100, size[0], size[1], box));
                for (int n = 0; n < box.W * box.H; n += 97) sum += box.Px[n] & 255;
                Times("screen " + size[0] + "x" + size[1] + (front ? " (game)" : " (no game)"), grab);
                Check("  a picture came", sum > 0);
            }
        }
        track.Sort(); spots.Sort(); wide.Sort();
        Check("tracking look 10 ms or less", track[track.Count / 2] <= 10); Check("half-size search 30 ms or less", spots[30] <= 30 && wide[30] <= 30);
    }
}
