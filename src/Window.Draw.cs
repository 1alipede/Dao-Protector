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

    /// <summary>The middle of the moon, or of the ring of ink.</summary>
    static PointF Core { get { return Ink.Drawn ? new PointF(246, 236) : new PointF(220, 212); } }
    /// <summary>The radius of the moon.</summary>
    const float R = 118;
    /// <summary>How far the pages of a theme are moved. All their places are written for a page that begins at 526.</summary>
    static float D { get { return Ink.Drawn ? -32 : -14; } }
    /// <summary>The parts that are drawn on their own. The tabs of the pages and the buttons lie between and below them.</summary>
    Rectangle RingArea { get { return Ink.Drawn ? Area(110, 96, 278, 280) : Area(0, 88, W, 272); } }
    RectangleF NoteBox { get { return Ink.Drawn ? new RectangleF(22, 382, 396, 46) : new RectangleF(22, 363, 396, 46); } }
    Rectangle NoteArea { get { RectangleF r = NoteBox; return Area(r.X - 2, r.Y - 1, r.Width + 4, r.Height + 1); } }
    /// <summary>The same words, on the page of the settings.</summary>
    Rectangle SayArea { get { return Area(20, 676, 400, 44); } }
    Rectangle FactArea(int n) { return Ink.Drawn ? Area(21 + 134 * n, 429, 132, 20) : Area(21 + 134 * n, 412, 130, 50); }
    Rectangle PageArea { get { return Area(0, 526 + D, W, 150); } }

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
        for (int n = 0; n < 3; n++) modes[n].Bounds = Ink.Drawn ? Area(12, 88 + 90 * n, 96, 80) : Area(14 + 146 * n, 46, 120, 40);
        PlaceMode();
        // Two columns on every page: 22 to 212, and 228 to 418.
        game.Bounds = Area(22, 530 + D, 396, 52); repeat.Bounds = Area(22, 590 + D, 396, 52);
        lamps.Bounds = Area(22, 530 + D, 396, 24); seconds.Bounds = Area(22, 576 + D, 396, 36); afk.Bounds = Area(22, 626 + D, 396, 34);
        // The boosts have their own place even while they are not there, so that nothing moves away below the mouse.
        feed.Bounds = Area(22, 532 + D, 396, 34); for (int n = 0; n < 4; n++) { wishes[n].Bounds = Area(n % 2 == 0 ? 22 : 228, 574 + 38 * (n / 2) + D, 190, 30); needs[n].Bounds = Rectangle.FromLTRB(P(22 + 100.5f * n), P(651 + D), n == 3 ? wishes[1].Right : P(116.5f + 100.5f * n), P(673 + D)); }
        story.Bounds = Area(22, 534 + D, 396, 102); copy.Bounds = Area(334, 643 + D, 84, 26);
        back.Bounds = Area(22, 48, 76, 26);
        Control[] row = { calm, themes, minutes, often, pauseFor, chips[0], chips[1], record, chips[2], chips[3] }; for (int n = 0; n < row.Length; n++) row[n].Bounds = row[n] == themes ? Area(100, Rows[n] - 18, 318, 36) : Area(228, Rows[n] - 18, 190, 36); web.Bounds = Area(22, Rows[10] - 18, 190, 36); maker.Bounds = Area(228, Rows[10] - 18, 190, 36);
        Letters(link, 15 * k); Letters(ping, 15 * k);
        link.Bounds = Area(138, 541 + D, 272, 20); ping.Bounds = Area(138, 583 + D, 272, 20); change.Bounds = Area(334, 538 + D, 78, 26);
        // Only as wide as its whole dots, so that none is cut in half at an edge.
        using (TextBox two = new TextBox { UseSystemPasswordChar = true, BorderStyle = BorderStyle.None, Font = link.Font, Width = link.Width, Text = "xx" })
        {
            int dot = two.Handle == IntPtr.Zero ? 0 : two.GetPositionFromCharIndex(1).X - two.GetPositionFromCharIndex(0).X;
            if (dot > 0) link.Width -= link.Width % dot;
        }
        claim.Bounds = Area(22, 534 + D, 396, 34); herbs.Bounds = Area(22, 576 + D, 396, 34); stats.Bounds = Area(22, 618 + D, 396, 34); week.Bounds = Area(22, 532 + D, 396, 92); daily.Bounds = Area(22, 632 + D, 396, 34);
        picker.Bounds = Area(22, 540 + D, 396, 36); rounds.Bounds = Area(22, 608 + D, 190, 36); speed.Bounds = Area(228, 608 + D, 190, 36);
        Named(true); Letters(title, 13.5f * k);
        shelf.Bounds = Area(22, 532 + D, 396, 104); rename.Bounds = Area(22, 643 + D, 96, 26); remove.Bounds = Area(322, 643 + D, 96, 26);
        Signs();
        float low = Ink.Drawn ? 650 : 668, tall = Ink.Drawn ? 64 : 46; start.Bounds = Area(22, low, 190, tall); check.Bounds = trial.Bounds = rec.Bounds = pause.Bounds = Area(228, low, 190, tall);
    }
    /// <summary>The signs that explain. On the window each one stands behind the name that is drawn there.</summary>
    void Signs()
    {
        Control[] lines = { calm, themes, minutes, often, pauseFor, chips[0], chips[1], record, chips[2], chips[3] }; about.K = tip.K = k; using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) using (Font name = Ink.Font(14 * k)) using (Font small = Ink.Font(12.5f * k)) foreach (Info i in Infos)
        {
            i.K = k; if (i.Parent != this) { i.Place(); continue; }
            int row = Array.IndexOf(lines, i.Of); Slider s = i.Of as Slider;
            if (row >= 0) i.Bounds = Area(22 + (int)(Ink.Wide(g, RowNames[row], name, 0) / k) + 5, Rows[row] - 10, 20, 20);
            else if (s != null) i.Bounds = Area(s.Left / k + 4 + Ink.Wide(g, i.Title, name, 0) / k, (s == seconds ? 556 : 588) + D, 20, 18);
            else i.Bounds = Area(34 + Ink.Wide(g, i.Title, small, 0) / k, (i.Of == link ? 541 : 583) + D, 20, 20);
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
        alerts.Bounds = Area(22, 618 + D, mode == Cultivate ? 396 : 184, 34); cards.Bounds = Area(234, 618 + D, 184, 34);
        // The names of the pages reach from one edge to the other at night. With the brush they stand close together.
        int[] all = PagesOf[mode]; const float Edge = 7; using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
        {
            float[] wide = all.Select(n => tabs[n].Need(g, k) / k).ToArray(); float gap = Ink.Drawn ? 27 : all.Length == 2 ? 50 : (396 - wide.Sum()) / (all.Length - 1), x = 22;
            for (int n = 0; n < all.Length; n++) { tabs[all[n]].Bounds = Area(x - Edge, 494 + D, wide[n] + 2 * Edge, 30); x += wide[n] + gap; }
        }
    }

    /// <summary>What does not move, for each mode and each sky. The buttons show it around themselves.</summary>
    readonly Dictionary<string, Bitmap> grounds = new Dictionary<string, Bitmap>();
    /// <summary>The sky that is shown now. `Sky`: the one that belongs to what happens.</summary>
    string sky = "";
    string Sky
    {
        get
        {
            if (Ink.Drawn) return "ink"; State s = state; string own = Ink.Cold ? "silver" : "red";
            if (mode == Cultivate) return !watcher.On ? "dark" : watcher.PausedUntil != null || s != null && s.Held && !s.Alarm ? own + " pause" : s != null && s.Alarm ? own + " stop" : own;
            if (mode == Mimic) return doing.Mode == MacroMode.Idle && !done ? "shadow idle" : "shadow";
            return face == Face.Idle || face == Face.NoEnglish || face == Face.Stopped ? "dark" : face == Face.Fire ? "gold fire" : "gold";
        }
    }
    Bitmap Ground()
    {
        string which = (Mini ? "bar" : Setup ? "setup" : mode.ToString()) + (Setup ? "" : sky); Bitmap b; if (grounds.TryGetValue(which, out b)) return b;
        if (grounds.Count > 5) Clean();
        b = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(b))
        {
            g.Clear(Ink.Back); Ink.Smooth(g); g.ScaleTransform(k, k); if (Ink.Drawn) Paper(g);
            if (Mini) { BarGround(g); return grounds[which] = b; }
            if (Setup) SetupGround(g); else if (!Ink.Drawn) Night(g);
            using (Font f = Ink.Font(Ink.Drawn ? 14.5f : 12)) Ink.Spaced(g, Ink.Drawn ? "Dao Protector" : "DAO PROTECTOR", f, Ink.Text, 22, Ink.Middle(f, 22), Ink.Drawn ? 0 : 3, 0);
        }
        return grounds[which] = b;
    }
    void IGround.Under(Graphics g, Rectangle part) { Art.Put(g, Ground(), new Rectangle(0, 0, part.Width, part.Height), part); }

    /// <summary>The fibres of dark paper: long and faint.</summary>
    void Paper(Graphics g)
    {
        Bitmap b = Art.Made("paper", ClientSize.Width, ClientSize.Height, to =>
        {
            Random r = new Random(9); to.ResetTransform();
            using (Pen p = new Pen(Color.FromArgb(7, 236, 228, 212), 1)) for (int n = 0; n < ClientSize.Height * 2.2; n++) { float x = r.Next(-200, ClientSize.Width), y = r.Next(ClientSize.Height), w = r.Next(60, 320); to.DrawBezier(p, x, y, x + w / 3, y + r.Next(-2, 3), x + 2 * w / 3, y + r.Next(-2, 3), x + w, y + r.Next(-1, 2)); }
        });
        Art.Put(g, b, 0, 0);
    }
    /// <summary>The sky with its moon and what stands in front of it.</summary>
    void Night(Graphics g)
    {
        string[] now = sky.Split(' '); string more = now.Length > 1 ? now[1] : ""; Art.Put(g, Art.Sky(now[0], P(W), P(400)), 0, 0);
        double dim = more == "stop" ? .42 : more == "pause" ? .5 : more == "idle" ? .45 : 0; if (dim > 0) using (SolidBrush b = new SolidBrush(Ink.Fade(Ink.Back, dim))) g.FillRectangle(b, 0, 0, W, 400);
        if (more == "fire") using (SolidBrush b = new SolidBrush(Ink.Fade(Ink.Back, .74))) g.FillEllipse(b, Round(R + .5f));
        Art.Put(g, Roofs(), 0, P(FrontAt)); using (Pen line = new Pen(Ink.Mix(Ink.Back, Ink.Line, .75), 1)) g.DrawLine(line, 22, 473.5f, 418, 473.5f);
    }
    const float FrontAt = 230;
    /// <summary>The roof and who stands on it: the guard, the cauldron, or the guard and a shadow of him. Nobody while the watch is off.</summary>
    Bitmap Roofs()
    {
        bool gone = mode == Cultivate && !watcher.On; Color rim = Ink.Fade(Ink.Mix(sky == "dark" ? Ink.Dim : Ink.Own(mode), Color.White, .15), sky == "dark" ? .4 : .6);
        return Art.Made("front" + mode + gone + rim.ToArgb(), P(W), P(170), g =>
        {
            g.ScaleTransform(k, k); g.TranslateTransform(0, -FrontAt); Color black = Color.FromArgb(6, 5, 6);
            using (GraphicsPath roof = Art.Shape(Art.Roof)) using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(0, 280, W, 112), black, Ink.Back, 90f) { Blend = new Blend { Positions = new[] { 0, .5f, 1 }, Factors = new[] { 0, .15f, 1 } } }) { g.SetClip(new RectangleF(0, 281, W, 110)); g.FillPath(b, roof); g.ResetClip(); }
            using (GraphicsPath edge = Art.Shape(Art.Rim)) using (Pen p = new Pen(rim, .9f)) g.DrawPath(p, edge);
            if (gone) return; using (SolidBrush b = new SolidBrush(black)) using (SolidBrush twin = new SolidBrush(Color.FromArgb(217, 43, 46, 51)))
            {
                if (mode == Mimic) using (GraphicsPath p = Art.Shape(Art.Guard, 186, 333, 1.02f)) { p.FillMode = FillMode.Winding; g.FillPath(twin, p); }
                using (GraphicsPath p = mode == Refine ? Art.Shape(Art.Pot, 268, 330) : Art.Shape(Art.Guard, 268, 331, 1.06f)) { p.FillMode = FillMode.Winding; g.FillPath(b, p); }
            }
        });
    }
    /// <summary>The middle of each row of the settings, and what stands there. The controls are on the right.</summary>
    static readonly int[] Rows = { 128, 166, 232, 270, 308, 374, 412, 450, 516, 554, 620 }, FirstRows = { 0, 2, 5, 8, 10 };
    static readonly string[] RowNames = { "Performance Mode", "Theme", "Anti AFK Clicks Every", "Status Card Every", "Pause For", "Start / Stop", "Check View", "Log", "Record", "Play" };
    static readonly string[] Heads = { "General", "Cultivation", "Alchemy", "Macro", "About" };
    void SetupGround(Graphics g)
    {
        if (!Ink.Drawn)
        {
            // The last light behind a roof.
            using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(0, 580, W, 159), Ink.Back, Ink.Mix(Ink.Back, Ink.Cult, .34), 90f) { Blend = new Blend { Positions = new[] { 0, .4f, 1 }, Factors = new[] { 0, .12f, 1 } } }) g.FillRectangle(b, 0, 582, W, 156);
            GraphicsState was = g.Save(); g.TranslateTransform(0, 392); using (GraphicsPath roof = Art.Shape(Art.Roof)) using (SolidBrush b = new SolidBrush(Color.FromArgb(6, 5, 6))) g.FillPath(b, roof); g.Restore(was);
        }
        using (Font f = Ink.Font(20)) Ink.Spaced(g, "Settings", f, Ink.Text, W / 2, Ink.Middle(f, 61), 0, .5f);
        Color[] of = { Ink.Dim, Ink.Cult, Ink.Jade, Ink.Violet, Ink.Dim };
        for (int n = 0; n < FirstRows.Length; n++) using (Font f = Ink.Font(12.5f)) Ink.Spaced(g, Heads[n], f, Ink.Drawn && n == 1 ? Ink.Bad : of[n], 22, Ink.Middle(f, Rows[FirstRows[n]] - 30), 0, 0);
        using (Font f = Ink.Font(12)) Ink.Spaced(g, Release, f, Ink.Dim, W - 22, Ink.Middle(f, Rows[10] - 30), 0, 1);
        for (int n = 0; n < RowNames.Length; n++) using (Font f = Ink.Font(14)) Ink.Spaced(g, RowNames[n], f, Ink.Text, 22, Ink.Middle(f, Rows[n]), 0, 0);
        using (Pen line = new Pen(Ink.Mix(Ink.Back, Ink.Line, .8), 1)) foreach (int n in FirstRows.Skip(1)) g.DrawLine(line, 22, Rows[n] - 45, 418, Rows[n] - 45);
    }
    /// <summary>The scale of the screen that the window is on.</summary>
    float k;
    /// <summary>The words in the middle, once as they are on the moon and once as they are in its shadow.</summary>
    readonly Bitmap[] words = new Bitmap[2];
    readonly string[] wordsKey = new string[2];
    void Clean() { foreach (Bitmap b in grounds.Values.Concat(words)) if (b != null) b.Dispose(); grounds.Clear(); words[0] = words[1] = null; }

    protected override void OnPaintBackground(PaintEventArgs e) { }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Rectangle clip = e.ClipRectangle;
        g.InterpolationMode = InterpolationMode.NearestNeighbor; g.CompositingMode = CompositingMode.SourceCopy;
        g.DrawImage(Ground(), clip, clip, GraphicsUnit.Pixel);
        g.CompositingMode = CompositingMode.SourceOver;
        Ink.Smooth(g); g.ScaleTransform(k, k);
        if (Mini) { BarText(g); return; }
        if (Setup) { if (clip.IntersectsWith(SayArea)) DrawNote(g, new RectangleF(22, 678, 396, 40)); return; }
        if (clip.IntersectsWith(RingArea)) { Region was = g.Clip; g.SetClip(new RectangleF(RingArea.X / k, RingArea.Y / k, RingArea.Width / k, RingArea.Height / k), CombineMode.Intersect); if (Ink.Drawn) Strokes(g); else Moonlight(g); g.Clip = was; }
        if (clip.IntersectsWith(NoteArea)) DrawNote(g, NoteBox);
        for (int n = 0; n < 3; n++) if (clip.IntersectsWith(FactArea(n))) Fact(g, n);
        if (clip.IntersectsWith(PageArea)) { if (page == Pills) PillPage(g); else if (page == Discord) DiscordPage(g); else if (page == Watching) Above(g, seconds, "Alert After", 22, 396, 559 + D); else if (page == Replay) { Above(g, rounds, "Repeat", 22, 190, 591 + D); Above(g, speed, "Speed", 228, 190, 591 + D); } }
    }

    /// <summary>Something in the middle moves faster than the clouds.</summary>
    bool Quick
    {
        get
        {
            if (mode == Refine) return face != Face.Idle && face != Face.Stopped && face != Face.NoEnglish || Seconds() - gradeAt < 1.2;
            if (mode == Mimic) return doing.Mode != MacroMode.Idle || Seconds() - roundAt < 1.1;
            return watcher.On && (state == null || state.Alarm || Seconds() - gainAt < 1.1 && !Ink.Drawn || Math.Abs(level - aim) > .004);
        }
    }
    /// <summary>Where `level` goes to.</summary>
    double aim;
    static RectangleF Round(float r) { return new RectangleF(Core.X - r, Core.Y - r, 2 * r, 2 * r); }
    static Color Of(char c) { return c == 'P' ? Ink.Gold : c == 'G' ? Ink.Good : Ink.Bad; }
    static void Dot(Graphics g, Color c, float x, float y, float r) { using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r); }

    internal double Full { get { return level; } }
    void Spin(double past, bool live)
    {
        // In whole seconds when nothing moves, so that the ring stays the same between two looks.
        DateTime? until = watcher.PausedUntil; double want = !watcher.On ? 0 : until != null ? Math.Min(1, Math.Floor((until.Value - Today()).TotalSeconds) / (60.0 * watcher.PauseFor)) : state == null || state.Held ? 1 : state.Alarm ? 0 : Math.Max(0, 1 - (Still ? Math.Floor(QuietFor) : QuietFor) / seconds.Number);
        aim = want; if (Still) { level = want; return; }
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
    /// <summary>The color of what goes on in this mode, for both shapes of the window.</summary>
    Color Mood
    {
        get
        {
            State s = state;
            if (mode == Cultivate) return !watcher.On ? Ink.Dim : s == null ? Ink.Cult : s.Alarm ? (s.View == View.Minimized ? Ink.Gold : Ink.Bad) : s.Held ? Ink.Jade : Ink.Cult;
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

    // ---- The night. The moon is full right after a gain, and a shadow covers it until the alert goes out.

    /// <summary>What two circles share: the part of the moon that lies in the shadow.</summary>
    static GraphicsPath Shade(PointF a, float ra, PointF b, float rb)
    {
        GraphicsPath p = new GraphicsPath(); double dx = b.X - a.X, dy = b.Y - a.Y, d = Math.Sqrt(dx * dx + dy * dy); if (d >= ra + rb) return p;
        if (d <= Math.Abs(ra - rb)) { float r = Math.Min(ra, rb); PointF m = ra < rb ? a : b; p.AddEllipse(m.X - r, m.Y - r, 2 * r, 2 * r); return p; }
        double way = Math.Atan2(dy, dx) * 180 / Math.PI, x = (d * d + ra * ra - rb * rb) / (2 * d), one = Math.Acos(Math.Max(-1, Math.Min(1, x / ra))) * 180 / Math.PI, two = Math.Acos(Math.Max(-1, Math.Min(1, (d - x) / rb))) * 180 / Math.PI;
        p.AddArc(a.X - ra, a.Y - ra, 2 * ra, 2 * ra, (float)(way - one), (float)(2 * one)); p.AddArc(b.X - rb, b.Y - rb, 2 * rb, 2 * rb, (float)(way + 180 - two), (float)(2 * two)); p.CloseFigure(); return p;
    }
    /// <summary>Where the shadow stands. `full`: how much of the moon is left. A thin crescent stays.</summary>
    static PointF Shadow(double full) { double far = 17 + 226 * Math.Pow(full, .8); return new PointF((float)(Core.X + far * .87), (float)(Core.Y - far * .49)); }

    void Moonlight(Graphics g)
    {
        State s = state; bool on = watcher.On, alarm = mode == Cultivate && on && s != null && s.Alarm, veil = mode == Cultivate && on && s != null && level < .985; Color mood = Mood; PointF dark = Shadow(level);
        double flash = mode == Cultivate ? on ? Flash(gainAt, 1.1) : 0 : mode == Refine ? Flash(gradeAt, 1.2) : Flash(roundAt, 1.1), beat = .5 + .5 * Math.Sin(turn * (alarm ? 5 : 1.6)); bool idle = doing.Mode == MacroMode.Idle, tape = doing.Mode == MacroMode.Recording;
        if (veil) foreach (float r in new[] { 125, 122, 119f }) using (GraphicsPath p = Shade(Core, R + .6f, dark, r)) using (SolidBrush b = new SolidBrush(Ink.Fade(Color.FromArgb(9, 8, 9), r > 124 ? .3 : r > 121 ? .45 : .92))) g.FillPath(b, p);
        // The light around the moon answers to each gain, and beats while something is wrong.
        double glow = Math.Max(flash * .55, alarm || Broken && mode == Mimic || mode == Refine && face == Face.Stopped ? .12 + .3 * beat : 0); Color halo = mode == Refine && Graded ? Of(grade) : alarm ? Ink.Bad : Ink.Mix(mode == Cultivate && !alarm ? Ink.Cult : mood, Color.White, .25);
        if (glow > 0) for (int n = 0; n < 4; n++) using (Pen p = new Pen(Ink.Fade(halo, glow * (.5 - .11 * n)), 3.2f)) g.DrawEllipse(p, Round(R + 2 + 3 * n + (float)(5 * (1 - flash)) * (flash > 0 ? 1 : 0)));
        if (on && mode == Cultivate && s == null || mode == Refine && (face == Face.Waiting || face == Face.Watching || face == Face.Skip) || mode == Mimic && !idle && doing.Waiting) Seek(g, mode == Cultivate ? Ink.Mix(Ink.Cult, Color.White, .4) : Color.White);
        if (mode == Refine && face == Face.Ring) Land(g); else if (mode == Refine && face == Face.Fire) Fire(g, beat);
        if (mode == Mimic && !idle && !doing.Waiting)
        {
            float sweep = (float)(360 * (tape ? doing.Milliseconds % 60000 / 60000.0 : Swept)); bool full = tape && doing.Milliseconds >= 60000;
            if (full) using (Pen p = new Pen(Ink.Fade(Color.White, .3), 3)) g.DrawEllipse(p, Round(R)); if (sweep > 1) { using (Pen p = new Pen(Ink.Fade(Color.White, .16 + .08 * beat), 9)) g.DrawArc(p, Round(R), -90, sweep); using (Pen p = new Pen(Color.FromArgb(246, 244, 238), 3.4f)) g.DrawArc(p, Round(R), -90, sweep); }
        }
        else if (mode == Mimic) using (Pen p = new Pen(Ink.Fade(done ? Color.White : Ink.Violet, done ? .9 : .35), done ? 3 : 1.2f)) g.DrawEllipse(p, Round(R));
        Clouds(g); Art.Put(g, Roofs(), 0, P(FrontAt)); if (mode == Refine && face != Face.Idle) Smoke(g);
        // On a pale moon the words are dark, and in its shadow they are bright.
        bool pale = mode == Refine ? sky == "gold" && face != Face.Ring : mode == Cultivate && sky == "silver", red = sky == "red"; Color night = mode == Refine ? Color.FromArgb(28, 19, 6) : Color.FromArgb(13, 20, 23), day = Color.FromArgb(255, 244, 230);
        Color big = BigColor == Ink.Text ? red || pale ? day : Ink.Mix(Ink.Text, Color.White, .4) : BigColor == Ink.Dim ? Ink.Mix(Ink.Dim, Ink.Text, .8) : BigColor, small = alarm ? Ink.Bad : red ? Color.FromArgb(246, 208, 188) : Ink.Mix(Ink.Text, Ink.Dim, .35);
        float room = mode == Refine && face == Face.Ring ? 104 : 200;
        if (!pale) { Words(g, 0, room, big, small); return; }
        Color deep = mode == Refine && Graded && grade == 'M' ? Color.FromArgb(122, 20, 8) : night, soft = Ink.Mix(night, mode == Refine ? Color.FromArgb(180, 130, 60) : Color.FromArgb(130, 150, 156), .22);
        if (!veil) { Words(g, 1, room, deep, soft); return; }
        using (GraphicsPath p = Shade(Core, R + 1, dark, 120)) { Region was = g.Clip; g.SetClip(p, CombineMode.Exclude); Words(g, 1, room, deep, soft); g.Clip = was; g.SetClip(p, CombineMode.Intersect); Words(g, 0, room, day, small); g.Clip = was; }
    }
    /// <summary>They drift by, very slowly, and begin again where they end.</summary>
    void Clouds(Graphics g)
    {
        Bitmap b = Art.Clouds(P(880), P(190), Ink.Back); int all = b.Width, wide = P(W), y = P(138), from = (int)((turn * 4.5 * k + P(300)) % all); float strong = sky.EndsWith("pause") ? 1 : sky == "dark" ? .5f : .92f;
        int first = Math.Min(wide, all - from); Art.Put(g, b, new Rectangle(0, y, first, b.Height), new Rectangle(from, 0, first, b.Height), strong); if (first < wide) Art.Put(g, b, new Rectangle(first, y, wide - first, b.Height), new Rectangle(0, 0, wide - first, b.Height), strong);
    }
    void Smoke(Graphics g)
    {
        for (int n = 0; n < 2; n++)
        {
            float x = 262 + 14 * n, a = (float)(5 * Math.Sin(turn * 1.1 + n * 1.7)), b = (float)(5 * Math.Sin(turn * 1.1 + n * 1.7 + 1.6));
            foreach (float wide in new[] { 6, 3f }) using (Pen p = new Pen(Ink.Fade(Ink.Mix(Ink.Gold, Color.White, .3), wide > 5 ? .1 : .16), wide) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawBezier(p, x, 285, x - 11 + a, 270, x + 13 + b, 259, x + a, 243);
        }
    }
    /// <summary>A light that goes around the moon while it looks for something to do.</summary>
    void Seek(Graphics g, Color c) { for (int n = 0; n < 7; n++) using (Pen p = new Pen(Ink.Fade(c, .05 + .1 * n), 2.6f)) g.DrawArc(p, Round(R + 1.5f), (float)(turn * 60 + n * 11), 11.4f); }
    /// <summary>The dark circle in the middle is where the ring has to land.</summary>
    void Land(Graphics g)
    {
        bool any = now.Closing >= 0; double near = any ? 1 - Math.Min(1, now.Closing) : 0; float r = (float)(66 + 49 * (1 - near));
        using (SolidBrush b = new SolidBrush(Ink.Back)) g.FillEllipse(b, Round(67)); using (Pen p = new Pen(Ink.Fade(Color.FromArgb(255, 246, 222), .55 + .45 * near), 1.6f)) g.DrawEllipse(p, Round(66));
        if (!any) return; using (Pen p = new Pen(Ink.Fade(Color.White, .25), 8)) g.DrawEllipse(p, Round(r)); using (Pen p = new Pen(Color.FromArgb(255, 250, 240), 3.6f)) g.DrawEllipse(p, Round(r));
    }

    /// <summary>The bar of the game, laid over the moon: the same height means the same place.</summary>
    void Fire(Graphics g, double beat)
    {
        bool zone = now.ZoneTop >= 0 && now.ZoneBottom > now.ZoneTop, inside = zone && InJade; Color jade = Color.FromArgb(111, 159, 106);
        if (zone)
        {
            float top = Level(now.ZoneTop), bottom = Level(now.ZoneBottom);
            using (GraphicsPath p = new GraphicsPath())
            {
                double a = Math.Asin(Math.Max(-1, Math.Min(1, top / R))) * 180 / Math.PI, b = Math.Asin(Math.Max(-1, Math.Min(1, bottom / R))) * 180 / Math.PI; p.AddArc(Round(R), (float)a, (float)(b - a)); p.AddArc(Round(R), (float)(180 - b), (float)(b - a)); p.CloseFigure();
                using (SolidBrush f = new SolidBrush(Ink.Fade(jade, inside ? .42 + .08 * beat : .26))) g.FillPath(f, p);
            }
            foreach (float y in new[] { top, bottom }) { float x = (float)Math.Sqrt(Math.Max(0, R * R - y * y)); using (Pen p = new Pen(Color.FromArgb(185, 219, 164), 1.4f)) g.DrawLine(p, Core.X - x, Core.Y + y, Core.X + x, Core.Y + y); }
        }
        if (now.Ball < 0) return;
        float at = Level(now.Ball), far = (float)Math.Sqrt(Math.Max(0, R * R - at * at)); Color c = inside ? Color.FromArgb(240, 166, 60) : Ink.Bad;
        foreach (int side in new[] { -1, 1 }) { Dot(g, Ink.Fade(c, .3), Core.X + side * far, Core.Y + at, 13); Dot(g, inside ? Color.FromArgb(255, 226, 160) : c, Core.X + side * far, Core.Y + at, 7.5f); }
    }

    /// <summary>The words in the middle. They change rarely, and letters are slow, so they are kept as a picture.</summary>
    void Words(Graphics g, int which, float room, Color big, Color small)
    {
        string one = Ink.Calm(Big, true), two = Ink.Calm(Small, false), three = Ink.Calm(Third, false); if (two != "" && three != "" && (mode == Cultivate || room < 110)) { two += ", " + three; three = ""; }
        const int Wide = 214, High0 = 100; string key = one + "|" + two + "|" + three + "|" + room + "|" + big.ToArgb() + "|" + small.ToArgb() + "|" + Ink.Theme;
        if (words[which] == null || key != wordsKey[which])
        {
            if (words[which] == null) words[which] = new Bitmap(P(Wide), P(High0), PixelFormat.Format32bppPArgb); wordsKey[which] = key;
            using (Graphics w = Graphics.FromImage(words[which]))
            {
                w.Clear(Color.Transparent); Ink.Smooth(w); w.ScaleTransform(k, k); float size = room < 110 ? 26 : Ink.Drawn ? 36 : 42, mid = High0 / 2f;
                for (; size > 13; size -= 1) using (Font f = Ink.Font(size, true)) if (Ink.Wide(w, one, f, 0) <= room) break;
                bool more = two != ""; float up = !more ? 0 : room < 110 ? 9 : three != "" ? 17 : 12, low = one.IndexOfAny("gjpqyQ".ToCharArray()) >= 0 ? size * .12f : 0;
                using (Font f = Ink.Font(size, true)) Ink.Spaced(w, one, f, big, Wide / 2f, Ink.Middle(f, mid - up), 0, .5f);
                if (more) using (Font f = Ink.Font(room < 110 ? 12 : 13.8f)) Ink.Spaced(w, two, f, small, Wide / 2f, Ink.Middle(f, mid - up + size * .36f + low + (room < 110 ? 13 : 16)), 0, .5f);
                if (three != "") using (Font f = Ink.Font(12)) Ink.Spaced(w, three, f, small, Wide / 2f, Ink.Middle(f, mid - up + size * .36f + low + 34), 0, .5f);
            }
        }
        Art.Put(g, words[which], P(Core.X) - words[which].Width / 2, P(Core.Y - 1) - words[which].Height / 2);
        // The red light that every recorder has.
        if (mode == Mimic && doing.Mode == MacroMode.Recording && !doing.Waiting) Dot(g, Ink.Fade(Ink.Bad, .45 + .55 * (.5 + .5 * Math.Sin(turn * 2))), Core.X, Core.Y - 42, 5);
    }

    // ---- The brush. One stroke is full right after a gain, and it gets shorter until the alert goes out.

    readonly BrushRing stroke = new BrushRing("ring.png"), hair = new BrushRing("thin.png"), second = new BrushRing("thin.png");
    void Brushed(Graphics g, BrushRing r, Color c, double part, float dx = 0, float dy = 0) { if (part <= 0) return; int side = 2 * P(144); Bitmap b = r.Cut(side, c, part); Art.Put(g, b, P(Core.X + dx) - side / 2, P(Core.Y + dy) - side / 2); }
    void Strokes(Graphics g)
    {
        State s = state; bool on = watcher.On; Color bone = Ink.Text, pale = Ink.Mix(Ink.Back, bone, .28), gray = Ink.Mix(Ink.Back, bone, .5); double beat = .5 + .5 * Math.Sin(turn * 5);
        Color small = Ink.Mix(Ink.Text, Ink.Dim, .35);
        if (mode == Cultivate)
        {
            bool alarm = on && s != null && s.Alarm;
            if (!on || s == null) Brushed(g, hair, pale, 1); else if (alarm)
            {
                using (Pen p = new Pen(Ink.Mix(Ink.Back, Ink.Bad, .4), 1.5f) { DashPattern = new[] { 1.3f, 4.6f } }) g.DrawEllipse(p, Round(118)); Brushed(g, stroke, Ink.Mix(Ink.Bad, Ink.Back, Still ? 0 : .32 * beat), .2); small = Ink.Bad;
            }
            else Brushed(g, stroke, s.Held || watcher.PausedUntil != null ? gray : s.Kind == "Qi" ? Ink.Qi : bone, level);
            if (on && s == null) Seek0(g);
        }
        else if (mode == Refine)
        {
            Color own = Graded ? Of(grade) : Ink.Gold;
            if (face == Face.Ring)
            {
                bool any = now.Closing >= 0; float r = (float)(66 + 58 * (any ? Math.Min(1, now.Closing) : 1)); using (Pen p = new Pen(bone, 1.8f)) g.DrawEllipse(p, Round(66));
                // A few hairs that lie close together.
                if (any) { double[] far = { -3.4, -1.4, .5, 2.2, 3.8 }; float[] wide = { .9f, 2.4f, 2.6f, 1.6f, .8f }; for (int n = 0; n < 5; n++) using (Pen p = new Pen(Ink.Fade(own, n % 4 == 0 ? .6 : .95), wide[n])) g.DrawArc(p, Round((float)(r + far[n])), -84 + 3 * n, 350 - 5 * n); }
            }
            else if (face == Face.Fire) { Brushed(g, hair, pale, 1); Band(g); }
            else if (face == Face.Result || Graded || Small == "NEW PILL") Brushed(g, stroke, own, 1);
            else { Brushed(g, hair, face == Face.Stopped || face == Face.NoEnglish ? Ink.Mix(Ink.Bad, Ink.Back, .35) : pale, 1); if (face != Face.Idle && face != Face.Stopped && face != Face.NoEnglish) Seek0(g); }
        }
        else
        {
            bool idle = doing.Mode == MacroMode.Idle, tape = doing.Mode == MacroMode.Recording; Color blue = Ink.Mix(Ink.Back, Ink.Violet, .6);
            if (idle && done) Brushed(g, stroke, bone, 1); else Brushed(g, hair, Broken ? Ink.Mix(Ink.Bad, Ink.Back, .35) : idle ? pale : blue, 1); if (!idle && doing.Waiting) Seek0(g);
            if (!idle && !doing.Waiting) { if (tape && doing.Milliseconds >= 60000) Brushed(g, second, blue, 1, 6, 5); Brushed(g, stroke, bone, tape ? doing.Milliseconds % 60000 / 60000.0 : Swept); }
        }
        Words(g, 0, mode == Refine && face == Face.Ring ? 104 : 178, BigColor, small);
    }
    /// <summary>A drop of ink that runs around while it looks for something to do.</summary>
    void Seek0(Graphics g) { for (int n = 0; n < 9; n++) { double a = (turn * 60 + n * 7) * Math.PI / 180; Dot(g, Ink.Fade(Ink.Text, .1 + .1 * n), Core.X + 116 * (float)Math.Cos(a), Core.Y + 116 * (float)Math.Sin(a), 1.4f + .42f * n); } }
    void Band(Graphics g)
    {
        bool zone = now.ZoneTop >= 0 && now.ZoneBottom > now.ZoneTop, inside = zone && InJade; float x = Core.X;
        if (zone)
        {
            float a = Core.Y + Level(now.ZoneTop), b = Core.Y + Level(now.ZoneBottom);
            using (GraphicsPath p = new GraphicsPath()) using (SolidBrush f = new SolidBrush(Ink.Fade(Color.FromArgb(83, 112, 77), inside ? .85 : .5))) { p.AddBezier(x - 122, a + 1, x - 60, a - 3, x + 60, a + 3, x + 124, a - 1); p.AddLine(x + 124, a - 1, x + 121, b); p.AddBezier(x + 121, b, x + 50, b + 3, x - 60, b - 3, x - 119, b + 1); p.CloseFigure(); g.FillPath(f, p); }
        }
        if (now.Ball < 0) return; int d = P(19); float y = Core.Y + Level(now.Ball); Bitmap dot = Art.Of("dot", d, d, inside ? Ink.Gold : Ink.Bad); foreach (int side in new[] { -1, 1 }) Art.Put(g, dot, P(x + 117 * side) - d / 2, P(y) - d / 2);
    }
    static float Level(double at) { return (float)(-100 + 200 * Math.Max(0, Math.Min(1, at))); }

    void DrawNote(Graphics g, RectangleF r)
    {
        Color c = noteBad ? Ink.Warn : Ink.Text;
        if (Ink.Drawn && !Setup)
        {
            // The first sentence is large when it is short.
            string[] l = Note.Split(new[] { '\n' }, 2);
            using (Font f = Ink.Font(21)) if (l[0].Length > 0 && Ink.Wide(g, l[0], f, 0) <= r.Width) { Ink.Spaced(g, l[0], f, c, r.X, Ink.Middle(f, r.Y + (l.Length > 1 ? 11 : 25)), 0, 0); if (l.Length > 1) Fit(g, l[1].Replace('\n', ' '), 12.5f, false, Ink.Dim, new RectangleF(r.X, r.Y + 24, r.Width, 21)); return; }
            using (Font f = Ink.Font(13.4f)) using (SolidBrush b = new SolidBrush(c)) using (StringFormat s = new StringFormat(StringFormat.GenericTypographic) { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisWord }) g.DrawString(Note, f, b, r, s);
            return;
        }
        using (Font f = Ink.Font(Note.Length < 46 ? 15.5f : 13.8f)) using (SolidBrush b = new SolidBrush(c))
        using (StringFormat mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisWord }) g.DrawString(Note, f, b, r, mid);
    }

    static readonly string[][] FactNames = { new[] { "Session", "With a gain", "Alerts" }, new[] { "Brews", "Perfect rings", "Fire in the jade" }, new[] { "Length", "Inputs", "Total time" } };
    void Fact(Graphics g, int n)
    {
        string value = Facts()[n], name = mode == Mimic && n == 2 && doing.Mode == MacroMode.Playing ? "Time left" : FactNames[mode][n]; Color c = value == "–" ? Ink.Dim : mode == Cultivate && n == 2 && value != "0" ? Ink.Bad : Ink.Text;
        if (Ink.Drawn) { float x = 22 + 134 * n; using (Font f = Ink.Font(12.4f)) { Ink.Spaced(g, name, f, Ink.Dim, x, Ink.Middle(f, 439), 0, 0); Ink.Spaced(g, value, f, c, x + Ink.Wide(g, name, f, 0) + 6, Ink.Middle(f, 439), 0, 0); } return; }
        float at = new[] { 22, 220, 418 }[n], side = n / 2f; using (Font f = Ink.Font(12.2f)) Ink.Spaced(g, name, f, Ink.Dim, at, Ink.Middle(f, 424), 0, side); using (Font f = Ink.Font(19.5f)) Ink.Spaced(g, value, f, c, at, Ink.Middle(f, 446), 0, side);
    }

    static void Label(Graphics g, string text, float x, float y) { using (Font f = Ink.Font(12.5f)) Ink.Spaced(g, text, f, Ink.Dim, x, Ink.Middle(f, y), 0, 0); }
    /// <summary>Text that ends in dots when it is too long.</summary>
    static void Fit(Graphics g, string text, float size, bool bold, Color c, RectangleF r, bool lines = false)
    {
        using (Font f = Ink.Font(size, bold)) using (SolidBrush b = new SolidBrush(c))
        using (StringFormat s = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = lines ? 0 : StringFormatFlags.NoWrap }) g.DrawString(text, f, b, r, s);
    }

    /// <summary>What a slider is for on the left, and its number on the right, both above its line.</summary>
    void Above(Graphics g, Slider s, string name, float x, float wide, float y)
    {
        using (Font f = Ink.Font(14)) Ink.Spaced(g, name, f, s.Enabled ? Ink.Text : Ink.Dim, x, Ink.Middle(f, y + 6), 0, 0);
        using (Font f = Ink.Font(14)) Ink.Spaced(g, s.Said, f, s.Enabled ? Ink.Text : Ink.Dim, x + wide, Ink.Middle(f, y + 6), 0, 1);
    }

    /// <summary>The newest pill on the left, and how many of each multiplier on the right.</summary>
    void PillPage(Graphics g)
    {
        Pill[] made = Made; GraphicsState was = g.Save(); g.TranslateTransform(0, D);
        Label(g, "Newest pill", 22, 538); Label(g, "How many of each", 228, 538);
        if (made.Length == 0) { Fit(g, "No pill yet.", 14, false, Ink.Text, new RectangleF(19, 551, 190, 22)); g.Restore(was); return; }
        Pill p = made[made.Length - 1];
        using (Font f = Ink.Font(p.Times > 0 ? 30 : 21, true)) Ink.Spaced(g, Webhook.Times(p.Times), f, p.Times > 0 ? Ink.Gold : Ink.Dim, 22, Ink.Middle(f, 568), 0, 0);
        Fit(g, p.Name == "" ? "Unknown pill" : p.Name, 13.4f, false, Ink.Text, new RectangleF(19, 588, 190, 21));
        Fit(g, string.Join(", ", new[] { p.Grade, p.Purity < 0 ? "" : p.Purity + "% pure" }.Where(s => s != "")), 12.4f, false, Ink.Dim, new RectangleF(19, 610, 190, 19));
        if (p.Lasts != "") Fit(g, "Lasts " + p.Lasts, 12.4f, false, Ink.Dim, new RectangleF(19, 630, 190, 19));

        KeyValuePair<int, int>[] all = Webhook.Tally(made); int show = all.Length > 7 ? 6 : all.Length; float most = all.Max(n => n.Value);
        for (int n = 0; n < show; n++)
        {
            float y = 558 + 17 * n; Color c = all[n].Key == 0 ? Ink.Dim : Ink.Gold;
            using (Font f = Ink.Font(13)) { Ink.Spaced(g, Webhook.Times(all[n].Key), f, all[n].Key == 0 ? Ink.Dim : Ink.Text, 228, Ink.Middle(f, y), 0, 0); Ink.Spaced(g, all[n].Value.ToString(), f, Ink.Text, W - 22, Ink.Middle(f, y), 0, 1); }
            using (SolidBrush back = new SolidBrush(Ink.Line)) using (SolidBrush b = new SolidBrush(Ink.Fade(c, .9))) { g.FillRectangle(back, 292, y - 1, 88, 3); g.FillRectangle(b, 292, y - 1, Math.Max(3, 88 * all[n].Value / most), 3); }
        }
        if (show < all.Length) using (Font f = Ink.Font(12)) { Ink.Spaced(g, "+" + (all.Length - show) + " more", f, Ink.Dim, 228, Ink.Middle(f, 661), 0, 0); Ink.Spaced(g, all.Skip(show).Sum(n => n.Value).ToString(), f, Ink.Dim, W - 22, Ink.Middle(f, 661), 0, 1); }
        g.Restore(was);
    }

    void DiscordPage(Graphics g)
    {
        GraphicsState was = g.Save(); g.TranslateTransform(0, D);
        foreach (int n in new[] { 0, 1 }) { Ink.Field(g, new RectangleF(21, 533 + 42 * n, 398, 36), 1, Ink.Mix(Ink.Line, Ink.Dim, .2), 1.1f); Label(g, n == 0 ? "Webhook" : "ID to Ping", 32, 551 + 42 * n); }
        if (!field) { Ink.Moon(g, 145, 551, 5, 1, Ink.Drawn ? Ink.Good : Ink.Text, Ink.Dim); using (Font f = Ink.Font(14.5f)) Ink.Spaced(g, "Connected", f, Ink.Text, 158, Ink.Middle(f, 551), 0, 0); }
        bool bad; string note = DiscordNote(out bad);
        Fit(g, note, 11.4f, false, bad ? Ink.Warn : Ink.Dim, new RectangleF(20, 656, 402, 19)); g.Restore(was);
    }
}
