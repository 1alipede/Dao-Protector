using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Cultivation;
using View = Cultivation.View;

/// <summary>How the window looks. All places are for a scale of 100 %.</summary>
public partial class App
{
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, int kind);
    /// <summary>False when other windows cover this part from top to bottom, so nobody would see it change.</summary>
    internal virtual bool Seen(int top, int bottom)
    {
        // At most this far from one row to the next.
        int rows = Math.Max(2, (bottom - top) / 120);
        for (int n = 0; n < 3 * (rows + 1); n++) if (GetAncestor(WindowFromPoint(PointToScreen(new Point(P(24 + 196 * (n % 3)), P(top + (bottom - top) * (n / 3) / rows)))), 2) == Handle) return true;
        return false;
    }

    int P(float n) { return (int)Math.Round(n * k); }
    Rectangle Area(float x, float y, float w, float h) { return new Rectangle(P(x), P(y), P(w), P(h)); }

    static readonly PointF Core = new PointF(220, 226);
    /// <summary>The empty ring.</summary>
    static readonly Color Bed = Color.FromArgb(27, 38, 42);
    /// <summary>The parts that are drawn on their own. The tabs of the pages and the buttons lie between and below them.</summary>
    Rectangle RingArea { get { return Area(82, 88, 276, 275); } }
    Rectangle NoteArea { get { return Area(20, 363, 400, 40); } }
    Rectangle BarArea { get { return Area(20, 403, 400, 25); } }
    Rectangle FactArea(int n) { return Area(21 + 134 * n, 431, 130, 58); }
    Rectangle PageArea { get { return Area(0, 526, W, 150); } }

    void Lay()
    {
        ClientSize = new Size(P(W), P(High));
        pin.Bounds = Area(320, 6, 34, 32); hide.Bounds = Area(358, 6, 34, 32); close.Bounds = Area(396, 6, 34, 32);
        // As wide as their names need.
        float[] wide = { 152, 126, 106 }; for (int n = 0, x = 22; n < 3; x += (int)wide[n++] + 6) modes[n].Bounds = Area(x, 48, wide[n], 40);
        PlaceMode();
        game.Bounds = Area(22, 534, 194, 38); repeat.Bounds = Area(224, 534, 194, 38);
        chips[0].Bounds = Area(22, 608, 194, 36); chips[1].Bounds = Area(224, 608, 194, 36);
        seconds.Bounds = Area(22, 548, 396, 36);
        afk.Bounds = Area(22, 608, 194, 36); minutes.Bounds = Area(224, 608, 194, 36);
        story.Bounds = Area(22, 532, 396, 102); record.Bounds = Area(22, 640, 128, 30); copy.Bounds = Area(334, 640, 84, 30);
        foreach (TextBox b in new[] { link, ping }) { Font before = b.Font; b.Font = Ink.Font(15 * k); if (before != Font) before.Dispose(); }
        link.Bounds = Area(138, 541, 272, 20); ping.Bounds = Area(138, 583, 272, 20); change.Bounds = Area(334, 538, 78, 26);
        // Only as wide as its whole dots, so that none is cut in half at an edge.
        using (TextBox two = new TextBox { UseSystemPasswordChar = true, BorderStyle = BorderStyle.None, Font = link.Font, Width = link.Width, Text = "xx" })
        {
            int dot = two.Handle == IntPtr.Zero ? 0 : two.GetPositionFromCharIndex(1).X - two.GetPositionFromCharIndex(0).X;
            if (dot > 0) link.Width -= link.Width % dot;
        }
        picker.Bounds = Area(22, 530, 396, 34); rounds.Bounds = Area(22, 588, 194, 36); speed.Bounds = Area(224, 588, 194, 36);
        chips[2].Bounds = Area(22, 634, 194, 34); chips[3].Bounds = Area(224, 634, 194, 34);
        Named(true); { Font before = title.Font; title.Font = Ink.Font(13.5f * k); if (before != Font) before.Dispose(); }
        shelf.Bounds = Area(22, 530, 396, 104); rename.Bounds = Area(22, 641, 96, 28); remove.Bounds = Area(322, 641, 96, 28);
        alerts.Bounds = Area(22, 618, 194, 34); cards.Bounds = Area(224, 618, 194, 34);
        start.Bounds = Area(22, 678, 226, 42); check.Bounds = trial.Bounds = rec.Bounds = Area(256, 678, 162, 42);
        Clean();
        // Room for one picture of the whole window, so that Windows does not make a new one each time.
        BufferedGraphicsManager.Current.MaximumBuffer = new Size(ClientSize.Width + 1, ClientSize.Height + 1);
        Invalidate(true);
    }
    /// <summary>What has another place in each mode.</summary>
    void PlaceMode()
    {
        int[] all = PagesOf[mode]; float gap = all.Length == 2 ? 8 : 4, wide = (396 - gap * (all.Length - 1)) / all.Length;
        for (int n = 0; n < all.Length; n++) tabs[all[n]].Bounds = Area(22 + (wide + gap) * n, 494, wide, 30);
    }

    /// <summary>What never changes in this mode, drawn only once.</summary>
    Bitmap Ground()
    {
        if (grounds[mode] != null) return grounds[mode];
        Bitmap b = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(b))
        {
            Ink.Smooth(g); g.Clear(Ink.Back); g.ScaleTransform(k, k);
            using (GraphicsPath p = new GraphicsPath())
            {
                g.SetClip(new RectangleF(0, 44, W, High));
                p.AddEllipse(Core.X - 260, Core.Y - 230, 520, 460);
                using (PathGradientBrush light = new PathGradientBrush(p) { CenterColor = new[] { Color.FromArgb(22, 35, 50), Color.FromArgb(22, 42, 40), Color.FromArgb(33, 28, 54) }[mode], SurroundColors = new[] { Ink.Back } }) g.FillPath(light, p);
                g.ResetClip();
            }
            using (Pen grid = new Pen(Ink.Fade(Ink.Dim, .05), 1)) { for (int x = 20; x < W; x += 20) g.DrawLine(grid, x, 44, x, 390); for (int y = 44; y < 390; y += 20) g.DrawLine(grid, 0, y, W, y); }
            using (Font f = new Font("Microsoft YaHei", 128, FontStyle.Bold, GraphicsUnit.Pixel)) using (SolidBrush c = new SolidBrush(Ink.Fade(Ink.Text, .05)))
            using (StringFormat mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString("修丹印"[mode].ToString(), f, c, new RectangleF(Core.X - 110, Core.Y - 110, 220, 220), mid);
            using (Pen track = new Pen(mode == Mimic ? Color.FromArgb(34, 34, 52) : Bed, 11)) g.DrawEllipse(track, Round(108));
            using (Pen line = new Pen(Ink.Line, 1)) g.DrawLine(line, 0, 44, W, 44);
            using (Font f = Ink.Font(14, true)) Ink.Spaced(g, "DAO PROTECTOR", f, Ink.Text, 46, 14, 2.6f, 0);
        }
        return grounds[mode] = b;
    }
    /// <summary>The scale of the screen that the window is on.</summary>
    float k;
    readonly Bitmap[] grounds = new Bitmap[3];
    Bitmap words;
    string wordsKey;
    void Clean()
    {
        foreach (Bitmap b in new[] { grounds[0], grounds[1], grounds[2], words }) if (b != null) b.Dispose();
        grounds[0] = grounds[1] = grounds[2] = words = null;
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Rectangle clip = e.ClipRectangle;
        g.InterpolationMode = InterpolationMode.NearestNeighbor; g.CompositingMode = CompositingMode.SourceCopy;
        g.DrawImage(Ground(), clip, clip, GraphicsUnit.Pixel);
        g.CompositingMode = CompositingMode.SourceOver;
        Ink.Smooth(g); g.ScaleTransform(k, k);
        if (clip.Top < P(44)) emblem.Draw(g, new RectangleF(10, 7, 30, 30));
        if (clip.IntersectsWith(RingArea)) { if (mode == Refine) Cauldron(g); else if (mode == Mimic) Loop(g); else Energy(g); }
        if (clip.IntersectsWith(NoteArea)) DrawNote(g);
        if (clip.IntersectsWith(BarArea)) Bars(g);
        for (int n = 0; n < 3; n++) if (clip.IntersectsWith(FactArea(n))) Fact(g, n);
        if (clip.IntersectsWith(PageArea)) { if (page == Play) PlayPage(g); else if (page == Pills) PillPage(g); else if (page == Discord) DiscordPage(g); else if (page == Watching) WatchPage(g); else if (page == Replay) ReplayPage(g); }
    }

    static RectangleF Round(float r) { return new RectangleF(Core.X - r, Core.Y - r, 2 * r, 2 * r); }
    static Color Of(char c) { return c == 'P' ? Ink.Gold : c == 'G' ? Ink.Good : Ink.Bad; }
    static void Dot(Graphics g, Color c, float x, float y, float r) { using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r); }

    /// <summary>The 72 marks turn slowly, and faster while something runs.</summary>
    double marks;
    internal double Full { get { return level; } }
    void Spin(double past, bool live)
    {
        marks += past * (live ? .12 : .03);
        double want = !watcher.On ? 0 : state == null || state.Held ? 1 : state.Alarm ? 0 : Math.Max(0, 1 - QuietFor / seconds.Number);
        level += (want - level) * (1 - Math.Exp(-7 * past));
    }
    void Marks(Graphics g, Color mood)
    {
        using (Pen large = new Pen(Ink.Fade(mood, .7), 2)) using (Pen small = new Pen(Ink.Fade(mood, .28), 1))
            for (int n = 0; n < 72; n++)
            {
                double a = n * Math.PI / 36 + marks; float far = n % 6 == 0 ? 134 : 129, x = (float)Math.Cos(a), y = (float)Math.Sin(a);
                g.DrawLine(n % 6 == 0 ? large : small, Core.X + 124 * x, Core.Y + 124 * y, Core.X + far * x, Core.Y + far * y);
            }
    }
    void Arcs(Graphics g, Color c) { for (int n = 0; n < 3; n++) using (Pen p = new Pen(c, 1.5f)) g.DrawArc(p, Round(94), (float)(-turn * 22 + n * 120), 62); }
    /// <summary>A light that goes around while it looks for something to do.</summary>
    void Seek(Graphics g, Color mood) { for (int n = 0; n < 5; n++) using (Pen p = new Pen(Ink.Fade(mood, .12 + .2 * n), 11)) g.DrawArc(p, Round(108), (float)(turn * 70 + n * 16), 16.5f); }

    /// <summary>The words in the middle, on a soft shade, so that they stand out from the sign and the sparks. They change rarely, and letters are slow, so they are kept as a picture.</summary>
    void Words(Graphics g, float room, float size, Color big, Color small, float smallSize, float gap)
    {
        const int Half = 96;
        string key = Big + "|" + Small + "|" + Third + "|" + room + "|" + size + "|" + big.ToArgb() + "|" + small.ToArgb();
        if (words == null || key != wordsKey)
        {
            if (words == null) words = new Bitmap(2 * P(Half), 2 * P(Half), PixelFormat.Format32bppPArgb);
            wordsKey = key;
            using (Graphics w = Graphics.FromImage(words))
            {
                w.Clear(Color.Transparent); Ink.Smooth(w);
                using (GraphicsPath p = new GraphicsPath())
                {
                    p.AddEllipse(P(Half) - P(room), P(Half) - P(room), 2 * P(room), 2 * P(room));
                    using (PathGradientBrush f = new PathGradientBrush(p) { CenterColor = Ink.Fade(Ink.Back, .85), SurroundColors = new[] { Ink.Fade(Ink.Back, 0) }, FocusScales = new PointF(.45f, .2f) }) w.FillPath(f, p);
                }
                w.ScaleTransform(k, k);
                using (Font f = Ink.Font(size, true)) Ink.Spaced(w, Big, f, big, Half, Half - 14 - size / 2, 0, .5f);
                using (Font f = Ink.Font(smallSize, true)) Ink.Spaced(w, Small, f, small, Half, Half + 10, gap, .5f);
                if (Third != "") using (Font f = Ink.Font(12)) Ink.Spaced(w, Third, f, Ink.Dim, Half, Half + 32, 1, .5f);
            }
        }
        GraphicsState was = g.Save(); g.ResetTransform(); g.PixelOffsetMode = PixelOffsetMode.None; g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.DrawImage(words, new Rectangle(P(Core.X) - P(Half), P(Core.Y) - P(Half), words.Width, words.Height), 0, 0, words.Width, words.Height, GraphicsUnit.Pixel); g.Restore(was);
    }

    /// <summary>Cultivation: the ring is full right after a gain, and empty when the alert goes out.</summary>
    void Energy(Graphics g)
    {
        State s = state; bool on = watcher.On, alarm = on && s != null && s.Alarm, held = on && s != null && s.Held && !alarm;
        Color mood = !on ? Ink.Dim : s == null ? Ink.Qi : alarm ? (s.View == View.Minimized ? Ink.Gold : Ink.Bad) : held ? Ink.Jade : s.Kind == "Physique" ? Ink.Physique : Ink.Qi;
        double beat = .5 + .5 * Math.Sin(turn * (alarm ? 6 : 2)), flash = on ? Math.Max(0, 1 - (Seconds() - gainAt) / .9) : 0;
        Marks(g, mood);
        if (on && s == null) Seek(g, mood);
        else if (alarm) using (Pen p = new Pen(Ink.Fade(mood, .25 + .6 * beat), 11)) g.DrawEllipse(p, Round(108));
        float sweep = (float)(360 * level);
        if (sweep > 1 && on && s != null && !alarm)
        {
            if (held) using (Pen p = new Pen(Ink.Fade(mood, .3 + .15 * beat), 11)) g.DrawArc(p, Round(108), -90, sweep);
            else Sweep(g, mood, sweep, .07 + .06 * beat + .12 * flash);
        }
        Arcs(g, Ink.Fade(mood, on ? .5 : .25));
        if (on && !alarm && !held) Flow(g, mood, beat, flash);
        if (flash > 0 && !alarm) using (Pen p = new Pen(Ink.Fade(mood, flash * .8), 2)) g.DrawEllipse(p, Round((float)(116 + 19 * (1 - flash))));
        Words(g, 62, Big.Length > 8 ? 30 : 35, !on ? Ink.Dim : alarm ? mood : Ink.Text, mood, 13, Small.Length > 14 ? 1.8f : 2.6f);
    }

    /// <summary>The ring as far as it is full, with a glow and a light at its end.</summary>
    static void Sweep(Graphics g, Color mood, float sweep, double strong)
    {
        // So faint that nobody sees rough edges, and smooth ones take twice as long.
        g.SmoothingMode = SmoothingMode.None;
        foreach (int wide in new[] { 30, 20 }) using (Pen glow = new Pen(Ink.Fade(mood, strong), wide)) g.DrawArc(glow, Round(108), -90, sweep);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (Pen p = new Pen(mood, 11)) g.DrawArc(p, Round(108), -90, sweep);
        using (Pen p = new Pen(Ink.Fade(Color.White, .5), 2)) g.DrawArc(p, Round(111), -90, sweep);
        double end = (sweep - 90) * Math.PI / 180; Dot(g, Color.White, Core.X + 108 * (float)Math.Cos(end), Core.Y + 108 * (float)Math.Sin(end), 4);
    }

    /// <summary>Macro: the ring is the round that plays, or the minute that is recorded. Calm waves run inward while it takes something in, and outward while it plays.</summary>
    void Loop(Graphics g)
    {
        MacroStatus s = doing; bool idle = s.Mode == MacroMode.Idle, tape = s.Mode == MacroMode.Recording, runs = !idle && !s.Waiting;
        Color mood = Broken || !idle && s.Waiting ? Ink.Warn : idle && !done ? Ink.Dim : Ink.Violet;
        double beat = .5 + .5 * Math.Sin(turn * 2), flash = Math.Max(0, 1 - (Seconds() - roundAt) / .9);
        Marks(g, mood); Arcs(g, Ink.Fade(mood, idle ? .25 : .5));
        if (Broken || idle && done) using (Pen p = new Pen(Ink.Fade(mood, done ? .9 : .5), 11)) g.DrawEllipse(p, Round(108));
        if (!idle && s.Waiting) Seek(g, mood);
        if (runs)
        {
            for (int n = 0; n < 3; n++)
            {
                double way = (turn * .16 + n / 3.0) % 1, r = tape ? 96 - 40 * way : 56 + 40 * way;
                using (Pen p = new Pen(Ink.Fade(mood, .34 * Math.Sin(way * Math.PI)), 1.6f)) g.DrawEllipse(p, Round((float)r));
            }
            float sweep = (float)(360 * (tape ? s.Milliseconds % 60000 / 60000.0 : Swept));
            if (tape && s.Milliseconds >= 60000) using (Pen p = new Pen(Ink.Fade(mood, .3), 11)) g.DrawEllipse(p, Round(108));
            if (sweep > 1) Sweep(g, mood, sweep, .07 + .06 * beat + .12 * flash);
        }
        if (flash > 0) using (Pen p = new Pen(Ink.Fade(mood, flash * .8), 2)) g.DrawEllipse(p, Round((float)(116 + 19 * (1 - flash))));
        Words(g, runs ? 62 : 80, Big.Length > 8 ? 30 : 35, Broken ? mood : idle && !done ? Ink.Dim : Ink.Text, mood, 13, Small.Length > 14 ? 1.8f : 2.6f);
        // The red light that every recorder has.
        if (tape && runs) Dot(g, Ink.Fade(Ink.Bad, .45 + .55 * beat), Core.X - 27, Core.Y + 16.5f, 3.6f);
    }

    readonly Swirl swirl = new Swirl();
    /// <summary>The energy between the ring and the words. It turns once in half a minute, breathes a little, and flares up with each gain.</summary>
    void Flow(Graphics g, Color mood, double beat, double flash)
    {
        int size = 2 * P(101);
        Bitmap b = swirl.Turned(size, mood, turn * 12, .62 + .16 * beat + .22 * flash);
        GraphicsState was = g.Save(); g.ResetTransform(); g.PixelOffsetMode = PixelOffsetMode.None; g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.DrawImage(b, new Rectangle(P(Core.X) - size / 2, P(Core.Y) - size / 2, size, size), 0, 0, size, size, GraphicsUnit.Pixel); g.Restore(was);
    }

    /// <summary>Alchemy: the closing ring, the fire, or a light that looks for them.</summary>
    void Cauldron(Graphics g)
    {
        bool still = face == Face.Idle || face == Face.Stopped || face == Face.NoEnglish, brew = face == Face.Ring || face == Face.Fire;
        Color mood = face == Face.Idle ? Ink.Dim : face == Face.Ring || face == Face.Result ? Ink.Gold : still || face == Face.Waiting ? Ink.Warn : Ink.Jade;
        double flash = still ? 0 : Math.Max(0, 1 - (Seconds() - gradeAt) / 1.2), beat = .5 + .5 * Math.Sin(turn * 2);
        Marks(g, mood);
        if (face == Face.Ring) Land(g);
        else if (face == Face.Fire) Fire(g, beat);
        else
        {
            Arcs(g, Ink.Fade(mood, still ? .25 : .5));
            if (face == Face.Result || face == Face.Stopped) using (Pen p = new Pen(Ink.Fade(mood, face == Face.Result ? .9 : .5), 11)) g.DrawEllipse(p, Round(108));
            else if (!still) Seek(g, mood);
        }
        // Sparks that rise from the cauldron.
        if (!still && face != Face.Waiting && face != Face.Ring) for (int n = 0; n < 16; n++)
        {
            double way = (turn * (.2 + n % 3 * .05) + n * .618) % 1; float x = (float)((n * 37 % 120 - 60) * (1 - .3 * way) + 5 * Math.Sin(turn * 2 + n)), y = (float)(72 - 146 * way);
            Dot(g, Ink.Fade(n % 3 == 0 ? Ink.Gold : mood, .7 * Math.Sin(way * Math.PI)), Core.X + x, Core.Y + y, (float)(2.6 - 1.4 * way));
        }
        if (flash > 0)
        {
            using (Pen p = new Pen(Ink.Fade(Of(grade), flash * .9), 3)) g.DrawEllipse(p, Round((float)(112 + 22 * (1 - flash))));
            using (Pen p = new Pen(Ink.Fade(Of(grade), flash * .22), 16)) g.DrawEllipse(p, Round((float)(100 + 22 * (1 - flash))));
        }
        float size = face == Face.Ring ? (Big.Length > 5 ? 25 : 32) : Big.Length > 8 ? 28 : Big.Length > 7 ? 32 : 35;
        Words(g, face == Face.Ring ? 60 : 88, size, Small == "NEW PILL" ? Ink.Gold : flash > 0 ? Of(grade) : face == Face.Idle ? Ink.Dim : still ? mood : Ink.Text, face == Face.Fire && Small.StartsWith("OUT") ? Ink.Warn : mood, brew ? 11 : 12, brew ? 1.2f : 2.2f);
    }

    /// <summary>The circle in the middle is where the ring has to land.</summary>
    void Land(Graphics g)
    {
        bool any = now.Closing >= 0; double near = any ? 1 - Math.Min(1, now.Closing) : 0; float r = (float)(66 + 50 * (1 - near));
        using (Pen p = new Pen(Bed, 50)) g.DrawEllipse(p, Round(92));
        using (Pen p = new Pen(Ink.Fade(Ink.Gold, .18 + .3 * near), 9)) g.DrawEllipse(p, Round(66));
        using (Pen p = new Pen(Ink.Text, 2)) g.DrawEllipse(p, Round(66));
        if (!any) return;
        foreach (int wide in new[] { 20, 13 }) using (Pen p = new Pen(Ink.Fade(Ink.Gold, .1 + .1 * near), wide)) g.DrawEllipse(p, Round(r));
        using (Pen p = new Pen(Ink.Gold, 5)) g.DrawEllipse(p, Round(r));
    }

    /// <summary>The bar of the game, laid over the ring: the same height means the same place.</summary>
    void Fire(Graphics g, double beat)
    {
        bool zone = now.ZoneTop >= 0 && now.ZoneBottom > now.ZoneTop, inside = zone && InJade;
        if (zone)
        {
            float top = Level(now.ZoneTop), bottom = Level(now.ZoneBottom), from = Turn(top), sweep = Turn(bottom) - from;
            GraphicsState old = g.Save();
            using (GraphicsPath p = new GraphicsPath()) { p.AddEllipse(Round(101)); g.SetClip(p, CombineMode.Intersect); }
            using (SolidBrush b = new SolidBrush(Ink.Fade(Ink.Jade, inside ? .2 + .06 * beat : .12))) g.FillRectangle(b, Core.X - 102, Core.Y + top, 204, bottom - top);
            using (Pen p = new Pen(Ink.Fade(Ink.Jade, .5), 1.2f)) { g.DrawLine(p, Core.X - 102, Core.Y + top, Core.X + 102, Core.Y + top); g.DrawLine(p, Core.X - 102, Core.Y + bottom, Core.X + 102, Core.Y + bottom); }
            g.Restore(old);
            foreach (int wide in new[] { 26, 19, 11 }) using (Pen p = new Pen(wide == 11 ? Ink.Jade : Ink.Fade(Ink.Jade, .12), wide)) { g.DrawArc(p, Round(108), from, sweep); g.DrawArc(p, Round(108), 180 - from - sweep, sweep); }
        }
        if (now.Ball < 0) return;
        float y = Level(now.Ball), x = (float)Math.Sqrt(108 * 108 - y * y); Color c = inside ? Ink.Gold : Ink.Warn;
        using (Pen p = new Pen(Ink.Fade(c, .45), 1.5f)) g.DrawLine(p, Core.X - x, Core.Y + y, Core.X + x, Core.Y + y);
        foreach (int side in new[] { -1, 1 })
        {
            Dot(g, Ink.Fade(c, .22), Core.X + side * x, Core.Y + y, 17); Dot(g, c, Core.X + side * x, Core.Y + y, 10); Dot(g, Color.FromArgb(255, 250, 232), Core.X + side * x, Core.Y + y, 5);
        }
    }
    static float Level(double at) { return (float)(-100 + 200 * Math.Max(0, Math.Min(1, at))); }
    static float Turn(float y) { return (float)(Math.Asin(y / 108) * 180 / Math.PI); }

    void DrawNote(Graphics g)
    {
        using (Font f = Ink.Font(14)) using (SolidBrush b = new SolidBrush(noteBad ? Ink.Warn : Ink.Text))
        using (StringFormat mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisWord }) g.DrawString(Note, f, b, new RectangleF(22, 362, W - 44, 40), mid);
    }

    /// <summary>The newest grade, or the newest look, is on the right.</summary>
    void Bars(Graphics g)
    {
        const int Count = 66; Color mood = state != null && state.Kind == "Physique" ? Ink.Physique : Ink.Qi;
        for (int n = 0; n < Count; n++)
        {
            float h = 4; Color c = Ink.Fade(Ink.Line, .6); double strong = .45 + .55 * n / Count;
            int i = (mode == Refine ? Grades.Length : mode == Mimic ? Wave.Count : Looks.Count) - Count + n;
            if (i >= 0 && mode == Refine) { char w = Grades[i]; h = w == 'P' ? 22 : w == 'G' ? 14 : 8; c = Ink.Fade(Of(w), strong); }
            else if (i >= 0 && mode == Mimic) { h = 4 + 18 * (float)Wave[i]; c = Ink.Fade(Ink.Violet, Wave[i] > 0 ? strong : .3); }
            else if (i >= 0) { h = Looks[i] ? 22 : 8; c = Looks[i] ? Ink.Fade(mood, strong) : Ink.Fade(Ink.Bad, .6); }
            using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, 22 + n * 6, 427 - h, 4, h);
        }
    }
    static readonly string[][] FactNames = { new[] { "SESSION", "LOOKS WITH A GAIN", "ALERTS" }, new[] { "BREWS", "PERFECT RINGS", "FIRE IN THE JADE" }, new[] { "LENGTH", "INPUTS", "TOTAL TIME" } };
    void Fact(Graphics g, int n)
    {
        float x = 22 + n * 134; string value = Facts()[n];
        Color c = value == "–" ? Ink.Dim : mode == Cultivate ? (n == 2 && value != "0" ? Ink.Bad : Ink.Text) : mode == Mimic ? (n == 2 ? Ink.Violet : Ink.Text) : n == 1 ? Ink.Gold : n == 2 ? Ink.Jade : Ink.Text;
        string name = mode == Mimic && n == 2 && doing.Mode == MacroMode.Playing ? "TIME LEFT" : FactNames[mode][n];
        Box(g, x, 432, 128, 56);
        using (Font f = Ink.Font(10)) Ink.Spaced(g, name, f, Ink.Dim, x + 10, 440, .6f, 0);
        using (Font f = Ink.Font(21, true)) Ink.Spaced(g, value, f, c, x + 10, 456, 0, 0);
    }

    static void Label(Graphics g, string text, float x, float align = 0, float y = 534) { using (Font f = Ink.Font(11)) Ink.Spaced(g, text, f, Ink.Dim, x, y, 1.4f, align); }
    static void Box(Graphics g, float x, float y, float w, float h) { using (GraphicsPath p = Ink.Cut(new RectangleF(x, y, w, h), 8)) using (SolidBrush f = new SolidBrush(Ink.Panel)) using (Pen l = new Pen(Ink.Line, 1)) { g.FillPath(f, p); g.DrawPath(l, p); } }
    /// <summary>Text that ends in dots when it is too long.</summary>
    static void Fit(Graphics g, string text, float size, bool bold, Color c, RectangleF r, bool lines = false)
    {
        using (Font f = Ink.Font(size, bold)) using (SolidBrush b = new SolidBrush(c))
        using (StringFormat s = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = lines ? 0 : StringFormatFlags.NoWrap }) g.DrawString(text, f, b, r, s);
    }

    void PlayPage(Graphics g)
    {
        for (int n = 0; n < 2; n++) Label(g, KeyWords[n].ToUpperInvariant() + " KEY", 22 + 202 * n, 0, 592);
    }

    void ReplayPage(Graphics g)
    {
        int x = 22; foreach (Slider s in new[] { rounds, speed })
        {
            Label(g, s == rounds ? "REPEAT" : "SPEED", x, 0, 577.5f);
            using (Font f = Ink.Font(14, true)) Ink.Spaced(g, s.Said, f, s.Enabled ? Ink.Text : Ink.Dim, x + 192, 575.5f, .2f, 1); x += 202;
        }
    }

    void WatchPage(Graphics g)
    {
        Label(g, "ALERT AFTER", 22);
        Label(g, "ANTI AFK", 22, 0, 592); Label(g, "RIGHT-CLICK EVERY", 224, 0, 592);
    }

    /// <summary>The newest pill on the left, and how many of each multiplier on the right.</summary>
    void PillPage(Graphics g)
    {
        Pill[] made = Made;
        Label(g, "NEWEST PILL", 22); Label(g, "HOW MANY OF EACH", 224); Label(g, made.Length.ToString(), W - 22, 1);
        Box(g, 22, 551, 194, 118);
        if (made.Length == 0) { Fit(g, "No pill yet.", 13, false, Ink.Dim, new RectangleF(30, 562, 180, 20)); Fit(g, "Nothing to count.", 13, false, Ink.Dim, new RectangleF(221, 554, 190, 20)); return; }
        Pill p = made[made.Length - 1];
        Fit(g, Webhook.Times(p.Times), p.Times > 0 ? 30 : 22, true, p.Times > 0 ? Ink.Gold : Ink.Dim, new RectangleF(28, 558, 184, 38));
        Fit(g, p.Name == "" ? "Unknown pill" : p.Name, 13, true, Ink.Text, new RectangleF(30, 598, 182, 19));
        Fit(g, string.Join(", ", new[] { p.Grade, p.Purity < 0 ? "" : p.Purity + "% pure" }.Where(s => s != "")), 12, false, Ink.Dim, new RectangleF(30, 619, 182, 18));
        if (p.Lasts != "") Fit(g, "Lasts " + p.Lasts, 12, false, Ink.Dim, new RectangleF(30, 639, 182, 18));

        KeyValuePair<int, int>[] all = Webhook.Tally(made); int show = all.Length > 7 ? 6 : all.Length; float most = all.Max(n => n.Value);
        for (int n = 0; n < show; n++)
        {
            float y = 551 + 17 * n; Color c = all[n].Key == 0 ? Ink.Dim : n == 0 ? Ink.Gold : Ink.Jade;
            using (Font f = Ink.Font(14, true)) { Ink.Spaced(g, Webhook.Times(all[n].Key), f, all[n].Key == 0 ? Ink.Dim : Ink.Text, 224, y, .2f, 0); Ink.Spaced(g, all[n].Value.ToString(), f, Ink.Text, W - 22, y, .2f, 1); }
            using (SolidBrush back = new SolidBrush(Ink.Line)) using (SolidBrush b = new SolidBrush(Ink.Fade(c, .8))) { g.FillRectangle(back, 288, y + 6, 92, 4); g.FillRectangle(b, 288, y + 6, Math.Max(3, 92 * all[n].Value / most), 4); }
        }
        if (show < all.Length) using (Font f = Ink.Font(12)) { Ink.Spaced(g, "+" + (all.Length - show) + " more", f, Ink.Dim, 224, 655, .2f, 0); Ink.Spaced(g, all.Skip(show).Sum(n => n.Value).ToString(), f, Ink.Dim, W - 22, 655, .2f, 1); }
    }

    void DiscordPage(Graphics g)
    {
        Box(g, 22, 534, 396, 34); Label(g, "WEBHOOK LINK", 32, 0, 545);
        Box(g, 22, 576, 396, 34); Label(g, "ID TO PING", 32, 0, 587);
        if (!field) { Dot(g, Ink.Fade(Ink.Jade, .25), 144, 551, 8); Dot(g, Ink.Jade, 144, 551, 4.5f); using (Font f = Ink.Font(15)) Ink.Spaced(g, "Connected", f, Ink.Text, 159, 542, .2f, 0); }
        bool bad; string note = DiscordNote(out bad);
        Fit(g, note, 12, false, bad ? Ink.Warn : Ink.Dim, new RectangleF(20, 657, 402, 17));
    }
}
