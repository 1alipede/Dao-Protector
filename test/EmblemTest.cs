using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Cultivation;

/// <summary>Tests the icons of the themes without any window. "messages folder" writes the alerts and the pill cards for docs/make.py.</summary>
static class EmblemTest
{
    static int bad, all;
    static void Check(bool ok, string what) { all++; if (!ok) { bad++; Console.WriteLine("FAIL  " + what); } }
    static readonly string[] Names = { "Moon", "Ink", "Blade", "Incense", "Talisman", "Lilies" }; static readonly IconMood[] Moods = { IconMood.Rest, IconMood.Runs, IconMood.Look };
    static readonly int[] Sizes = { 16, 18, 20, 24, 28, 32, 40, 48, 64, 128, 256 };
    static Emblem In(string theme, IconMood mood) { Emblem e = new Emblem(); e.Tick(.05, theme, mood, true); return e; }
    static int[] Points(Emblem e, int size)
    {
        using (Bitmap b = e.Make(size)) { BitmapData d = b.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb); int[] p = new int[size * size]; Marshal.Copy(d.Scan0, p, 0, p.Length); b.UnlockBits(d); return p; }
    }
    /// <summary>How many of the pixels look clearly different, as a share of the picture.</summary>
    static double Apart(int[] a, int[] b)
    {
        return a.Where((v, i) => { Color x = Color.FromArgb(v), y = Color.FromArgb(b[i]); return Math.Abs(x.A - y.A) + Math.Abs(x.R * x.A - y.R * y.A) / 255 + Math.Abs(x.G * x.A - y.G * y.A) / 255 + Math.Abs(x.B * x.A - y.B * y.A) / 255 > 90; }).Count() / (double)a.Length;
    }

    static void Pictures()
    {
        foreach (int size in Sizes)
        {
            foreach (string name in Names)
            {
                int[] p = Points(In(name, IconMood.Rest), size); double full = p.Count(c => Color.FromArgb(c).A > 128) / (double)p.Length; Check(full > .3 && full < .97, name + ", " + size + " px: covers " + full.ToString("0.00"));
                for (int i = 0; i < 3; i++) for (int j = 0; j < i; j++) { double far = Apart(Points(In(name, Moods[i]), size), Points(In(name, Moods[j]), size)); Check(far > .02, name + ", " + size + " px: " + Moods[i] + " looks like " + Moods[j] + ", " + far.ToString("0.000")); }
            }
            for (int i = 0; i < Names.Length; i++) for (int j = 0; j < i; j++) { double far = Apart(Points(In(Names[i], IconMood.Rest), size), Points(In(Names[j], IconMood.Rest), size)); Check(far > .15, size + " px: " + Names[i] + " looks like " + Names[j] + ", " + far.ToString("0.000")); }
        }
    }
    /// <summary>Tick says true exactly when the picture is another one.</summary>
    static void Changes()
    {
        foreach (bool still in new[] { false, true }) foreach (IconMood mood in Moods)
        {
            Emblem e = In("Moon", mood); int[] before = Points(e, 32); int wrong = 0, changes = 0;
            for (int n = 0; n < 60; n++) { bool said = e.Tick(.25, "Moon", mood, still); int[] now = Points(e, 32); bool really = !now.SequenceEqual(before); if (said != really) wrong++; if (really) changes++; before = now; }
            Check(wrong == 0, mood + ": Tick was wrong " + wrong + " times"); Check(changes > 5 == (mood == IconMood.Look && !still), mood + (still ? ", still" : "") + ": it changed " + changes + " times");
            Check(e.Tick(.1, "Ink", mood, still), "another theme is another icon");
        }
    }
    [DllImport("user32.dll")] static extern int GetGuiResources(IntPtr process, int kind);
    [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
    static void Icons()
    {
        In("Moon", IconMood.Runs).ToIcon(16); int before = GetGuiResources(GetCurrentProcess(), 1); Emblem e = In("Moon", IconMood.Runs); IntPtr a = e.ToIcon(32), b = e.ToIcon(16);
        Check(a != IntPtr.Zero && a == e.ToIcon(32), "the icon is made again each time"); Check(a != b, "two sizes are one icon"); using (Icon i = Icon.FromHandle(a)) Check(i.Width == 32, "the icon is " + i.Width + " px wide");
        HashSet<IntPtr> seen = new HashSet<IntPtr>(); for (int n = 0; n < 3000; n++) { e.Tick(.2, Names[n / 500], Moods[n / 40 % 3], false); seen.Add(e.ToIcon(32)); } Check(seen.Count <= 24, "different icons: " + seen.Count);
        e.Free(); int after = GetGuiResources(GetCurrentProcess(), 1); Check(after <= before + 2, "Free left icons behind: " + before + " before, " + after + " after"); Check(e.ToIcon(32) != IntPtr.Zero, "no icon after Free"); e.Free();
    }
    /// <summary>The icon of the program file has every size that Windows asks for.</summary>
    static void File_()
    {
        byte[] b = File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\src\icon.ico")); int many = BitConverter.ToInt16(b, 4); int[] sizes = Enumerable.Range(0, many).Select(n => b[6 + 16 * n] == 0 ? 256 : b[6 + 16 * n]).ToArray();
        foreach (int size in new[] { 16, 20, 24, 32, 40, 48, 64, 128, 256 }) Check(sizes.Contains(size), "the file has no picture of " + size + " px");
        foreach (int size in new[] { 16, 32, 48 }) using (MemoryStream s = new MemoryStream(b)) using (Icon i = new Icon(s, size, size)) Check(i.Width == size, "Windows takes " + i.Width + " for " + size);
    }

    /// <summary>The alerts and the pill cards for docs/make.py, with made-up numbers.</summary>
    static void Messages(string folder)
    {
        Directory.CreateDirectory(folder);
        DateTime at = new DateTime(2026, 1, 1, 14, 35, 10);
        Action<string, Alert, bool, string> save = (name, alert, lost, foot) => File.WriteAllText(Path.Combine(folder, "alert-" + name + ".json"),
            Cultivation.Webhook.WithPicture(Sender.Message(alert, lost, "+137.8Sx Physique", at, 60, "123456789012345678"), foot));
        save("stopped", Alert.Stopped, false, null); save("lost", Alert.Stopped, true, null); save("back", Alert.Back, false, null);
        save("closed", Alert.Closed, false, "The last picture I took, at 2:35:12 PM"); save("minimized", Alert.Minimized, false, "The last picture I took, at 2:35:12 PM");
        Action<string, string> card = (name, body) => File.WriteAllText(Path.Combine(folder, "card-" + name + ".json"), body);
        Func<string, string, double, bool, Boost> b = (name, about, minutes, paused) => new Boost { Name = name, About = about, Left = minutes < 0 ? (TimeSpan?)null : TimeSpan.FromMinutes(minutes), Paused = paused };
        Boost ready = new Boost { Name = "Heaven-Defying Pill", Ready = true };
        Boost[] boosts = { b("Refined Qi Pill", "9.1x Qi gain", 225, false), b("Refined Body Pill", "10x Physique gain", -1, true), ready, b("Server 2x Qi", "", 29, false), b("Admin Abuse: 2.5x Drops", "", 700, false), b("Admin Abuse: 2.5x Gains", "", 700, false) };
        Herbs h = new Herbs(); h.Set(true); string planted = h.Done(at, new GardenPage { Growing = 10, Times = new[] { TimeSpan.FromMinutes(431), TimeSpan.FromMinutes(432) } });
        card("status", Cultivation.Webhook.WithPicture(ReportCard.Body(new Report { Kind = "Qi", Gain = "+13.7T Qi", Training = true, Session = TimeSpan.FromMinutes(212), Stops = 1, Restarts = 1, Boosts = boosts, Garden = h.About(at) }, at), null));
        card("planted", planted); card("ripe", Notice.Ripe(null, "1")); card("ripe-some", Notice.Ripe(at.AddMinutes(25), "1"));
        PillVisit v = new PillVisit { Now = new Running { Times = 9.1, Left = TimeSpan.FromMinutes(225) }, Taken = { 7.75, 7.75, 7.75, 9.1, 9.1, 9.1 }, Wait = TimeSpan.FromMinutes(22.5) }; card("taken", Notice.Pills("Qi", v, false, "1"));
        v = new PillVisit { Now = new Running { Times = 10, Left = TimeSpan.FromMinutes(239.5) }, Taken = { 10 }, Wait = TimeSpan.FromMinutes(239.5), Rests = true }; card("topped", Notice.Pills("Qi", v, false, "1"));
        v = new PillVisit { Now = new Running { Times = 9.1, Left = TimeSpan.FromMinutes(153) }, Rested = new Running { Times = 10, Left = TimeSpan.FromMinutes(48) }, Rests = true, Wait = TimeSpan.FromMinutes(153) }; card("rested", Notice.Pills("Qi", v, false, "1"));
        v = new PillVisit { Now = new Running() }; card("empty", Notice.Pills("Physique", v, false, "1")); v.Refused = true; card("refused", Notice.Pills("Physique", v, false, "1"));
        v = new PillVisit { Now = new Running { Times = 9.1, Paused = true }, Missing = { "Server 2x Qi", "Heaven's Blessing" }, Held = true, Fortune = true }; card("held", Notice.Pills("Qi", v, false, "1"));
        v = new PillVisit { Now = new Running { Times = 9.1, Left = TimeSpan.FromMinutes(153) }, Back = true, Fortune = false, Rests = true, Wait = TimeSpan.FromMinutes(153) }; card("back", Notice.Pills("Qi", v, false, "1"));
        v = new PillVisit { Now = new Running(), Fortune = true }; card("fortune", Notice.Pills("Qi", v, true, "1"));
        card("test-watch", Cultivation.Webhook.WithPicture(Cultivation.Webhook.Body("🔔 The Test Works", "Alerts from Dao Protector will come to this channel.", 0x4FD8FF, "1"), null)); card("test-brew", global::Webhook.Named(global::Webhook.Test()));
        BossRun fights = new BossRun { Checks = 34, Tickets = 5, Ran = TimeSpan.FromMinutes(23.5), Fight = TimeSpan.FromSeconds(104), PityRead = true, Pity = new[] { new Pity { Boss = "Han Bi-Ryeong", Drop = "Plum Branch in Eternal Bloom", Now = 32, Most = 250 }, new Pity { Boss = "Han Bi-Ryeong", Drop = "Robe of the Dawn Sky", Now = 33, Most = 300 }, new Pity { Boss = "Han Bi-Ryeong", Drop = "Plum Blossom Petal Jar", Now = 33, Most = 300 }, new Pity { Boss = "Han Bi-Ryeong", Drop = "Ancestral Bloodstone", Now = 5, Most = 12 } } };
        for (int n = 0; n < 5; n++) fights.Beat("Han Bi-Ryeong, the Dawn Sky", "Nightmare"); card("boss", global::Webhook.Named(BossCard.Body(fights, false, "")));
        for (int n = 0; n < 2; n++) fights.Beat("Han Bi-Ryeong, the Dawn Sky", "Nightmare"); fights.Checks = 47; fights.Tickets = 7; fights.Ran = TimeSpan.FromMinutes(33); fights.Pity = fights.Pity.Select(p => new Pity { Boss = p.Boss, Drop = p.Drop, Now = Math.Min(p.Most, p.Now + 2), Most = p.Most }).ToArray(); card("boss-end", global::Webhook.Named(BossCard.Body(fights, true, "The ticket could not be used. Do you have one left?")));
        Pill[] some = new[] { 910, 1000, 910, 0, 910, 1000, 725 }.Select(n => new Pill { Times = n, Name = "Refined Lightning Pill", Grade = "Flawless", Purity = 99, Lasts = "6:30" }).ToArray();
        Pill other = new Pill { Times = 500, Name = "Calm Mind Pill", Grade = "Fine", Purity = 71, Lasts = "12:00" };
        File.WriteAllText(Path.Combine(folder, "card-refining.json"), global::Webhook.Named(global::Webhook.Card(some, "77%", TimeSpan.FromMinutes(65.5), false, "")));
        File.WriteAllText(Path.Combine(folder, "card-finished.json"), global::Webhook.Card(some.Concat(new[] { other, some[1] }).ToArray(), "81%", TimeSpan.FromMinutes(71), true, "'Refine again' is greyed out (out of herbs, or inventory full?)."));
    }

    static int Main(string[] a)
    {
        if (a.Length > 1 && a[0] == "messages") { Messages(a[1]); return 0; }
        Pictures(); Changes(); Icons(); File_(); Console.WriteLine(all - bad + " of " + all + " passed"); return bad == 0 ? 0 : 1;
    }
}
