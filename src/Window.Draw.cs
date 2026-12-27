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
        for (int n = 0; n < 3 * (rows + 1); n++) if (GetAncestor(WindowFromPoint(PointToScreen(new Point(P(24 + (Mini ? 100 : 196) * (n % 3)), P(top + (bottom - top) * (n / 3) / rows)))), 2) == Handle) return true;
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
    /// <summary>The same words, on the page of the settings.</summary>
    Rectangle SayArea { get { return Area(20, 672, 400, 42); } }
    Rectangle BarArea { get { return Area(20, 403, 400, 25); } }
    Rectangle FactArea(int n) { return Area(21 + 134 * n, 431, 130, 58); }
    Rectangle PageArea { get { return Area(0, 526, W, 150); } }

    void Lay()
    {
        if (Mini) LayBar(); else LayAll();
        Clean();
        // Room for one picture of the whole window, so that Windows does not make a new one each time.
        BufferedGraphicsManager.Current.MaximumBuffer = new Size(ClientSize.Width + 1, ClientSize.Height + 1);
        Invalidate(true);
    }
    void LayAll()
    {
        ClientSize = new Size(P(W), P(High));
        gear.Bounds = Area(244, 6, 34, 32); pin.Bounds = Area(282, 6, 34, 32); shape.Bounds = Area(320, 6, 34, 32); hide.Bounds = Area(358, 6, 34, 32); close.Bounds = Area(396, 6, 34, 32);
        // As wide as their names need.
        float[] wide = { 152, 126, 106 }; for (int n = 0, x = 22; n < 3; x += (int)wide[n++] + 6) modes[n].Bounds = Area(x, 48, wide[n], 40);
        PlaceMode();
        // Two columns on every page: 22 to 212, and 228 to 418.
        game.Bounds = Area(22, 540, 396, 38); repeat.Bounds = Area(22, 588, 396, 38);
        lamps.Bounds = Area(22, 532, 396, 24); seconds.Bounds = Area(22, 584, 396, 36); afk.Bounds = Area(22, 630, 396, 34);
        // The boosts have their own place even while they are not there, so that nothing moves away below the mouse.
        feed.Bounds = Area(22, 532, 396, 34); for (int n = 0; n < 4; n++) { wishes[n].Bounds = Area(n % 2 == 0 ? 22 : 228, 573 + 37 * (n / 2), 190, 30); needs[n].Bounds = Rectangle.FromLTRB(P(22 + 100.5f * n), P(647), n == 3 ? wishes[1].Right : P(116.5f + 100.5f * n), P(669)); }
        story.Bounds = Area(22, 534, 396, 102); copy.Bounds = Area(334, 643, 84, 26);
        back.Bounds = Area(22, 58, 84, 28);
        Control[] row = { calm, minutes, often, pauseFor, chips[0], chips[1], record, chips[2], chips[3] }; for (int n = 0; n < row.Length; n++) row[n].Bounds = Area(228, Rows[n] - 18, 190, 36); web.Bounds = Area(22, Rows[9] - 18, 190, 36); maker.Bounds = Area(228, Rows[9] - 18, 190, 36);
        Letters(link, 15 * k); Letters(ping, 15 * k);
        link.Bounds = Area(138, 541, 272, 20); ping.Bounds = Area(138, 583, 272, 20); change.Bounds = Area(334, 538, 78, 26);
        // Only as wide as its whole dots, so that none is cut in half at an edge.
        using (TextBox two = new TextBox { UseSystemPasswordChar = true, BorderStyle = BorderStyle.None, Font = link.Font, Width = link.Width, Text = "xx" })
        {
            int dot = two.Handle == IntPtr.Zero ? 0 : two.GetPositionFromCharIndex(1).X - two.GetPositionFromCharIndex(0).X;
            if (dot > 0) link.Width -= link.Width % dot;
        }
        claim.Bounds = Area(22, 534, 396, 34); herbs.Bounds = Area(22, 576, 396, 34); stats.Bounds = Area(22, 618, 396, 34); week.Bounds = Area(22, 532, 396, 92); daily.Bounds = Area(22, 632, 396, 34);
        picker.Bounds = Area(22, 540, 396, 36); rounds.Bounds = Area(22, 608, 190, 36); speed.Bounds = Area(228, 608, 190, 36);
        Named(true); Letters(title, 13.5f * k);
        shelf.Bounds = Area(22, 532, 396, 104); rename.Bounds = Area(22, 643, 96, 26); remove.Bounds = Area(322, 643, 96, 26);
        Signs();
        start.Bounds = Area(22, 678, 190, 42); check.Bounds = trial.Bounds = rec.Bounds = pause.Bounds = Area(228, 678, 190, 42);
    }
    /// <summary>The signs that explain. On the window each one stands behind the name that is drawn there.</summary>
    void Signs()
    {
        Control[] lines = { calm, minutes, often, pauseFor, chips[0], chips[1], record, chips[2], chips[3] }; about.K = tip.K = k; using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) using (Font name = Ink.Font(14 * k)) using (Font small = Ink.Font(11 * k)) foreach (Info i in Infos)
        {
            i.K = k; if (i.Parent != this) { i.Place(); continue; }
            int row = Array.IndexOf(lines, i.Of); Slider s = i.Of as Slider;
            if (row >= 0) i.Bounds = Area(22 + (int)(Ink.Wide(g, RowNames[row], name, .2f * k) / k) + 5, Rows[row] - 11, 22, 22);
            else if (s != null) i.Bounds = Area(s.Left / k + 4 + Ink.Wide(g, i.Title.ToUpperInvariant(), small, 1.4f * k) / k, s == seconds ? 570 : 594, 20, 14);
            else i.Bounds = Area(111, i.Of == link ? 540 : 582, 22, 22);
        }
    }
    /// <summary>A control keeps its old font when the new one is equal, so then the old one must not be thrown away.</summary>
    void Letters(Control c, float size)
    {
        Font before = c.Font, after = Ink.Font(size);
        if (after.Equals(before)) { after.Dispose(); return; }
        c.Font = after; if (before != Font) before.Dispose();
    }
    /// <summary>What has another place in each mode.</summary>
    void PlaceMode()
    {
        // In cultivation the alerts are alone in their row.
        alerts.Bounds = Area(22, 618, mode == Cultivate ? 396 : 190, 34); cards.Bounds = Area(228, 618, 190, 34);
        int[] all = PagesOf[mode]; float gap = all.Length == 2 ? 16 : 6, wide = (396 - gap * (all.Length - 1)) / all.Length;
        for (int n = 0; n < all.Length; n++) tabs[all[n]].Bounds = Area(22 + (wide + gap) * n, 494, wide, 30);
    }

    /// <summary>What never changes in this mode, drawn only once.</summary>
    Bitmap Ground()
    {
        int which = Setup ? 3 : mode; if (grounds[which] != null) return grounds[which];
        Bitmap b = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(b))
        {
            Ink.Smooth(g); g.Clear(Ink.Back); g.ScaleTransform(k, k);
            if (Mini) { BarGround(g); return grounds[which] = b; }
            if (Setup) SetupGround(g); else ModeGround(g);
            using (Pen line = new Pen(Ink.Line, 1)) g.DrawLine(line, 0, 44, W, 44);
            using (Font f = Ink.Font(14, true)) Ink.Spaced(g, "DAO PROTECTOR", f, Ink.Text, 46, Ink.Middle(f, 22), 2.6f, 0);
        }
        return grounds[which] = b;
    }
    void ModeGround(Graphics g)
    {
        using (GraphicsPath p = new GraphicsPath())
        {
            g.SetClip(new RectangleF(0, 44, W, High));
            p.AddEllipse(Core.X - 260, Core.Y - 230, 520, 460);
            using (PathGradientBrush light = new PathGradientBrush(p) { CenterColor = new[] { Color.FromArgb(22, 35, 50), Color.FromArgb(22, 42, 40), Color.FromArgb(33, 28, 54) }[mode], SurroundColors = new[] { Ink.Back } }) g.FillPath(light, p);
            g.ResetClip();
        }
        using (Font f = new Font("Microsoft YaHei", 128, FontStyle.Bold, GraphicsUnit.Pixel)) using (SolidBrush c = new SolidBrush(Ink.Fade(Ink.Text, .05)))
        using (StringFormat mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString("修丹印"[mode].ToString(), f, c, new RectangleF(Core.X - 110, Core.Y - 110, 220, 220), mid);
        using (Pen track = new Pen(mode == Mimic ? Color.FromArgb(34, 34, 52) : Bed, 11)) g.DrawEllipse(track, Round(108));
    }
    /// <summary>The middle of each row of the settings, and what stands there. The controls are on the right.</summary>
    static readonly int[] Rows = { 136, 209, 249, 289, 362, 402, 442, 515, 555, 628 };
    static readonly string[] RowNames = { "Performance Mode", "Anti AFK Clicks Every", "Status Card Every", "Pause For", "Start / Stop", "Check View", "Log", "Record", "Play" };
    static readonly string[] Heads = { "GENERAL", "CULTIVATION", "ALCHEMY", "MACRO", "ABOUT" };
    static void SetupGround(Graphics g)
    {
        using (Font f = Ink.Font(15, true)) Ink.Spaced(g, "SETTINGS", f, Ink.Text, W / 2, Ink.Middle(f, 72), 2.6f, .5f);
        int[] first = { 0, 1, 4, 7, 9 }; Color[] of = { Ink.Dim, Ink.Qi, Ink.Jade, Ink.Violet, Ink.Dim };
        for (int n = 0; n < first.Length; n++) using (Font f = Ink.Font(11, true)) Ink.Spaced(g, Heads[n], f, of[n], 22, Rows[first[n]] - 39, 1.4f, 0);
        using (Font f = Ink.Font(12)) Ink.Spaced(g, Release, f, Ink.Dim, W - 22, Rows[9] - 40, .3f, 1);
        for (int n = 0; n < RowNames.Length; n++) using (Font f = Ink.Font(14)) Ink.Spaced(g, RowNames[n], f, Ink.Text, 22, Ink.Middle(f, Rows[n]), .2f, 0);
        using (Pen line = new Pen(Ink.Line, 1)) foreach (int n in new[] { 1, 4, 7, 9 }) g.DrawLine(line, 22, Rows[n] - 49, 418, Rows[n] - 49);
    }
    /// <summary>The scale of the screen that the window is on.</summary>
    float k;
    readonly Bitmap[] grounds = new Bitmap[4];
    Bitmap words;
    string wordsKey;
    void Clean()
    {
        foreach (Bitmap b in grounds.Concat(new[] { words })) if (b != null) b.Dispose();
        Array.Clear(grounds, 0, grounds.Length); words = null;
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Rectangle clip = e.ClipRectangle;
        g.InterpolationMode = InterpolationMode.NearestNeighbor; g.CompositingMode = CompositingMode.SourceCopy;
        g.DrawImage(Ground(), clip, clip, GraphicsUnit.Pixel);
        g.CompositingMode = CompositingMode.SourceOver;
        Ink.Smooth(g); g.ScaleTransform(k, k);
        if (Mini) { BarText(g); return; }
        if (clip.Top < P(44)) emblem.Draw(g, new RectangleF(10, 7, 30, 30));
        if (Setup) { if (clip.IntersectsWith(SayArea)) DrawNote(g, 672); return; }
        if (clip.IntersectsWith(RingArea)) { if (mode == Refine) Cauldron(g); else if (mode == Mimic) Loop(g); else Energy(g); }
        if (clip.IntersectsWith(NoteArea)) DrawNote(g, 362);
        if (clip.IntersectsWith(BarArea)) Bars(g);
        for (int n = 0; n < 3; n++) if (clip.IntersectsWith(FactArea(n))) Fact(g, n);
        if (clip.IntersectsWith(PageArea)) { if (page == Pills) PillPage(g); else if (page == Discord) DiscordPage(g); else if (page == Watching) Above(g, seconds, "ALERT AFTER", 22, 396, 570); else if (page == Replay) { Above(g, rounds, "REPEAT", 22, 190, 594); Above(g, speed, "SPEED", 228, 190, 594); } }
    }

    static RectangleF Round(float r) { return new RectangleF(Core.X - r, Core.Y - r, 2 * r, 2 * r); }
    static Color Of(char c) { return c == 'P' ? Ink.Gold : c == 'G' ? Ink.Good : Ink.Bad; }
    static void Dot(Graphics g, Color c, float x, float y, float r) { using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r); }

    /// <summary>The 72 marks turn slowly, and faster while something runs.</summary>
    double marks;
    internal double Full { get { return level; } }
    void Spin(double past, bool live)
    {
        // In whole seconds when nothing moves, so that the ring stays the same between two looks.
        DateTime? until = watcher.PausedUntil; double want = !watcher.On ? 0 : until != null ? Math.Min(1, Math.Floor((until.Value - Today()).TotalSeconds) / (60.0 * watcher.PauseFor)) : state == null || state.Held ? 1 : state.Alarm ? 0 : Math.Max(0, 1 - (Still ? Math.Floor(QuietFor) : QuietFor) / seconds.Number);
        if (Still) { level = want; return; }
        marks += past * (live ? .12 : .03);
        level += (want - level) * (1 - Math.Exp(-7 * past));
    }
    /// <summary>Performance Mode: no part of the window moves.</summary>
    bool Still { get { return settings.Performance; } }
    /// <summary>All that the ring shows in Performance Mode, so that it is drawn only when it changes.</summary>
    string Now0()
    {
        return level.ToString("0.000") + "|" + (state == null ? "" : state.View + " " + state.Kind + state.Alarm + state.Held) + "|" + face + now.Closing.ToString("0.00") + " " + now.Ball.ToString("0.00") + " " + now.ZoneTop.ToString("0.00") + " " + now.ZoneBottom.ToString("0.00")
            + "|" + doing.Mode + doing.Waiting + done + Broken + (doing.Mode == MacroMode.Recording ? doing.Milliseconds / 1000 : (int)(Swept * 180));
    }
    /// <summary>1 right after something happened, and 0 after so many seconds.</summary>
    double Flash(double since, double lasts) { return Still ? 0 : Math.Max(0, 1 - (Seconds() - since) / lasts); }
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
                using (Font f = Ink.Font(size, true)) Ink.Spaced(w, Big, f, big, Half, Half - (Small == "" ? 1 : 14) - size / 2, 0, .5f);
                if (Small != "") using (Font f = Ink.Font(smallSize, true)) Ink.Spaced(w, Small, f, small, Half, Half + 10, gap, .5f);
                if (Third != "") using (Font f = Ink.Font(12)) Ink.Spaced(w, Third, f, Ink.Dim, Half, Half + 32, 1, .5f);
            }
        }
        GraphicsState was = g.Save(); g.ResetTransform(); g.PixelOffsetMode = PixelOffsetMode.None; g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.DrawImage(words, new Rectangle(P(Core.X) - P(Half), P(Core.Y) - P(Half), words.Width, words.Height), 0, 0, words.Width, words.Height, GraphicsUnit.Pixel); g.Restore(was);
    }

    /// <summary>The color of what goes on in this mode, for both shapes of the window.</summary>
    Color Mood
    {
        get
        {
            State s = state;
            if (mode == Cultivate) return !watcher.On ? Ink.Dim : s == null ? Ink.Qi : s.Alarm ? (s.View == View.Minimized ? Ink.Gold : Ink.Bad) : s.Held ? Ink.Jade : s.Kind == "Physique" ? Ink.Physique : Ink.Qi;
            if (mode == Mimic) return Broken || doing.Mode != MacroMode.Idle && doing.Waiting ? Ink.Warn : doing.Mode == MacroMode.Idle && !done ? Ink.Dim : Ink.Violet;
            return face == Face.Idle ? Ink.Dim : face == Face.Ring || face == Face.Result ? Ink.Gold : face == Face.Stopped || face == Face.NoEnglish || face == Face.Waiting ? Ink.Warn : Ink.Jade;
        }
    }
    /// <summary>A grade came just now.</summary>
    bool Graded { get { return face != Face.Idle && face != Face.Stopped && face != Face.NoEnglish && Seconds() - gradeAt < 1.2; } }
    /// <summary>The color of the strong word.</summary>
    internal Color BigColor
    {
        get
        {
            if (mode == Cultivate) return !watcher.On ? Ink.Dim : state != null && state.Alarm ? Mood : Ink.Text;
            if (mode == Mimic) return Broken ? Mood : doing.Mode == MacroMode.Idle && !done ? Ink.Dim : Ink.Text;
            return Small == "NEW PILL" ? Ink.Gold : Graded ? Of(grade) : face == Face.Idle ? Ink.Dim : face == Face.Stopped || face == Face.NoEnglish ? Mood : Ink.Text;
        }
    }

    /// <summary>Cultivation: the ring is full right after a gain, and empty when the alert goes out.</summary>
    void Energy(Graphics g)
    {
        State s = state; bool on = watcher.On, alarm = on && s != null && s.Alarm, held = on && s != null && s.Held && !alarm;
        Color mood = Mood;
        double beat = .5 + .5 * Math.Sin(turn * (alarm ? 6 : 2)), flash = on ? Flash(gainAt, .9) : 0;
        Marks(g, mood);
        if (on && s == null) Seek(g, mood);
        else if (alarm) using (Pen p = new Pen(Ink.Fade(mood, .25 + .6 * beat), 11)) g.DrawEllipse(p, Round(108));
        float sweep = (float)(360 * level);
        if (sweep > 1 && on && s != null && !alarm)
        {
            if (held) using (Pen p = new Pen(Ink.Fade(mood, .3 + .15 * beat), 11)) g.DrawArc(p, Round(108), -90, sweep);
            else Sweep(g, mood, sweep, .07 + .06 * beat + .12 * flash);
        }
        if (on) Arcs(g, Ink.Fade(mood, .5));
        if (on && !alarm && !held && !Still) Flow(g, mood, beat, flash);
        if (flash > 0 && !alarm) using (Pen p = new Pen(Ink.Fade(mood, flash * .8), 2)) g.DrawEllipse(p, Round((float)(116 + 19 * (1 - flash))));
        Words(g, 62, Big.Length > 8 ? 30 : 35, BigColor, mood, 13, Small.Length > 14 ? 1.8f : 2.6f);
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
        Color mood = Mood;
        double beat = .5 + .5 * Math.Sin(turn * 2), flash = Flash(roundAt, .9);
        Marks(g, mood); if (!idle) Arcs(g, Ink.Fade(mood, .5));
        if (Broken || idle && done) using (Pen p = new Pen(Ink.Fade(mood, done ? .9 : .5), 11)) g.DrawEllipse(p, Round(108));
        if (!idle && s.Waiting) Seek(g, mood);
        if (runs)
        {
            if (!Still) for (int n = 0; n < 3; n++)
            {
                double way = (turn * .16 + n / 3.0) % 1, r = tape ? 96 - 40 * way : 56 + 40 * way;
                using (Pen p = new Pen(Ink.Fade(mood, .34 * Math.Sin(way * Math.PI)), 1.6f)) g.DrawEllipse(p, Round((float)r));
            }
            float sweep = (float)(360 * (tape ? s.Milliseconds % 60000 / 60000.0 : Swept));
            if (tape && s.Milliseconds >= 60000) using (Pen p = new Pen(Ink.Fade(mood, .3), 11)) g.DrawEllipse(p, Round(108));
            if (sweep > 1) Sweep(g, mood, sweep, .07 + .06 * beat + .12 * flash);
        }
        if (flash > 0) using (Pen p = new Pen(Ink.Fade(mood, flash * .8), 2)) g.DrawEllipse(p, Round((float)(116 + 19 * (1 - flash))));
        Words(g, runs ? 62 : 80, Big.Length > 8 ? 30 : 35, BigColor, mood, 13, Small.Length > 14 ? 1.8f : 2.6f);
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
        Color mood = Mood; bool graded = Graded; double flash = still ? 0 : Flash(gradeAt, 1.2), beat = .5 + .5 * Math.Sin(turn * 2);
        Marks(g, mood);
        if (face == Face.Ring) Land(g);
        else if (face == Face.Fire) Fire(g, beat);
        else
        {
            if (!still) Arcs(g, Ink.Fade(mood, .5));
            if (face == Face.Result || face == Face.Stopped) using (Pen p = new Pen(Ink.Fade(mood, face == Face.Result ? .9 : .5), 11)) g.DrawEllipse(p, Round(108));
            else if (!still) Seek(g, mood);
        }
        // Sparks that rise from the cauldron.
        if (!still && !Still && face != Face.Waiting && face != Face.Ring) for (int n = 0; n < 16; n++)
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
        Words(g, face == Face.Ring ? 60 : 88, size, BigColor, face == Face.Fire && Small.StartsWith("OUT") ? Ink.Warn : mood, brew ? 11 : 12, brew ? 1.2f : 2.2f);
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

    void DrawNote(Graphics g, int y)
    {
        using (Font f = Ink.Font(14)) using (SolidBrush b = new SolidBrush(noteBad ? Ink.Warn : Ink.Text))
        using (StringFormat mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisWord }) g.DrawString(Note, f, b, new RectangleF(22, y, W - 44, 40), mid);
    }

    /// <summary>The newest grade, or the newest look, is on the right.</summary>
    void Bars(Graphics g)
    {
        int all = mode == Refine ? Grades.Length : mode == Mimic ? Wave.Count : Looks.Count; if (all == 0) return;
        const int Count = 66; Color mood = state != null && state.Kind == "Physique" ? Ink.Physique : Ink.Qi;
        for (int n = 0; n < Count; n++)
        {
            float h = 4; Color c = Ink.Fade(Ink.Line, .6); double strong = .45 + .55 * n / Count;
            int i = all - Count + n;
            if (i >= 0 && mode == Refine) { char w = Grades[i]; h = w == 'P' ? 22 : w == 'G' ? 14 : 8; c = Ink.Fade(Of(w), strong); }
            else if (i >= 0 && mode == Mimic) { h = 4 + 18 * (float)Wave[i]; c = Ink.Fade(Ink.Violet, Wave[i] > 0 ? strong : .3); }
            else if (i >= 0) { h = Looks[i] ? 22 : 8; c = Looks[i] ? Ink.Fade(mood, strong) : Ink.Fade(Ink.Bad, .6); }
            using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, 22 + n * 6, 427 - h, 4, h);
        }
    }
    static readonly string[][] FactNames = { new[] { "SESSION", "WITH A GAIN", "ALERTS" }, new[] { "BREWS", "PERFECT RINGS", "FIRE IN THE JADE" }, new[] { "LENGTH", "INPUTS", "TOTAL TIME" } };
    void Fact(Graphics g, int n)
    {
        float x = 22 + n * 134; string value = Facts()[n];
        Color c = value == "–" ? Ink.Dim : mode == Cultivate ? (n == 2 && value != "0" ? Ink.Bad : Ink.Text) : mode == Mimic ? (n == 2 ? Ink.Violet : Ink.Text) : n == 1 ? Ink.Gold : n == 2 ? Ink.Jade : Ink.Text;
        string name = mode == Mimic && n == 2 && doing.Mode == MacroMode.Playing ? "TIME LEFT" : FactNames[mode][n];
        Label(g, name, x, 0, 438);
        using (Font f = Ink.Font(21, true)) Ink.Spaced(g, value, f, c, x, 455, 0, 0);
    }

    static void Label(Graphics g, string text, float x, float align = 0, float y = 534) { using (Font f = Ink.Font(11)) Ink.Spaced(g, text, f, Ink.Dim, x, y, 1.4f, align); }
    static void Box(Graphics g, float x, float y, float w, float h) { using (GraphicsPath p = Ink.Cut(new RectangleF(x, y, w, h), 8)) using (SolidBrush f = new SolidBrush(Ink.Panel)) using (Pen l = new Pen(Ink.Line, 1)) { g.FillPath(f, p); g.DrawPath(l, p); } }
    /// <summary>Text that ends in dots when it is too long.</summary>
    static void Fit(Graphics g, string text, float size, bool bold, Color c, RectangleF r, bool lines = false)
    {
        using (Font f = Ink.Font(size, bold)) using (SolidBrush b = new SolidBrush(c))
        using (StringFormat s = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = lines ? 0 : StringFormatFlags.NoWrap }) g.DrawString(text, f, b, r, s);
    }

    /// <summary>What a slider is for on the left, and its number on the right, both above its line.</summary>
    void Above(Graphics g, Slider s, string name, float x, float wide, float y)
    {
        Label(g, name, x, 0, y + 1);
        using (Font f = Ink.Font(14, true)) Ink.Spaced(g, s.Said, f, s.Enabled ? Ink.Text : Ink.Dim, x + wide, y - 1.5f, .2f, 1);
    }

    /// <summary>The newest pill on the left, and how many of each multiplier on the right.</summary>
    void PillPage(Graphics g)
    {
        Pill[] made = Made;
        Label(g, "NEWEST PILL", 22); Label(g, "HOW MANY OF EACH", 228);
        if (made.Length == 0) { Fit(g, "No pill yet.", 13, false, Ink.Dim, new RectangleF(19, 554, 190, 20)); return; }
        Pill p = made[made.Length - 1];
        Fit(g, Webhook.Times(p.Times), p.Times > 0 ? 30 : 22, true, p.Times > 0 ? Ink.Gold : Ink.Dim, new RectangleF(17, 550, 184, 38));
        Fit(g, p.Name == "" ? "Unknown pill" : p.Name, 13, true, Ink.Text, new RectangleF(19, 592, 182, 19));
        Fit(g, string.Join(", ", new[] { p.Grade, p.Purity < 0 ? "" : p.Purity + "% pure" }.Where(s => s != "")), 12, false, Ink.Dim, new RectangleF(19, 613, 182, 18));
        if (p.Lasts != "") Fit(g, "Lasts " + p.Lasts, 12, false, Ink.Dim, new RectangleF(19, 633, 182, 18));

        KeyValuePair<int, int>[] all = Webhook.Tally(made); int show = all.Length > 7 ? 6 : all.Length; float most = all.Max(n => n.Value);
        for (int n = 0; n < show; n++)
        {
            float y = 551 + 17 * n; Color c = all[n].Key == 0 ? Ink.Dim : n == 0 ? Ink.Gold : Ink.Jade;
            using (Font f = Ink.Font(14, true)) { Ink.Spaced(g, Webhook.Times(all[n].Key), f, all[n].Key == 0 ? Ink.Dim : Ink.Text, 228, y, .2f, 0); Ink.Spaced(g, all[n].Value.ToString(), f, Ink.Text, W - 22, y, .2f, 1); }
            using (SolidBrush back = new SolidBrush(Ink.Line)) using (SolidBrush b = new SolidBrush(Ink.Fade(c, .8))) { g.FillRectangle(back, 292, y + 6, 88, 4); g.FillRectangle(b, 292, y + 6, Math.Max(3, 88 * all[n].Value / most), 4); }
        }
        if (show < all.Length) using (Font f = Ink.Font(12)) { Ink.Spaced(g, "+" + (all.Length - show) + " more", f, Ink.Dim, 228, 655, .2f, 0); Ink.Spaced(g, all.Skip(show).Sum(n => n.Value).ToString(), f, Ink.Dim, W - 22, 655, .2f, 1); }
    }

    void DiscordPage(Graphics g)
    {
        Box(g, 22, 534, 396, 34); Label(g, "WEBHOOK", 32, 0, 545);
        Box(g, 22, 576, 396, 34); Label(g, "ID TO PING", 32, 0, 587);
        if (!field) { Dot(g, Ink.Fade(Ink.Jade, .25), 144, 551, 8); Dot(g, Ink.Jade, 144, 551, 4.5f); using (Font f = Ink.Font(15)) Ink.Spaced(g, "Connected", f, Ink.Text, 159, 542, .2f, 0); }
        bool bad; string note = DiscordNote(out bad);
        Fit(g, note, 12, false, bad ? Ink.Warn : Ink.Dim, new RectangleF(20, 657, 402, 17));
    }
}
