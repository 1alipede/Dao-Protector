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

    /// <summary>How far the pages of the theme are moved. All their places are written for a page that begins at 526.</summary>
    static float D { get { return Ink.Look.Page - 526; } }
    Rectangle Area(RectangleF r) { return Area(r.X, r.Y, r.Width, r.Height); }
    /// <summary>The parts that are drawn on their own. The tabs of the pages and the buttons lie between them.</summary>
    Rectangle RingArea { get { return Area(Ink.Look.Stage); } }
    /// <summary>The words do not have to be where something moves.</summary>
    Rectangle WordArea { get { return Area(Ink.Look.Words); } }
    Rectangle NoteArea { get { RectangleF r = Ink.Look.Note; return Area(r.X - 2, r.Y - 1, r.Width + 4, r.Height + 1); } }
    /// <summary>The same words, on the page of the settings.</summary>
    Rectangle SayArea { get { return Area(20, 676, 400, 44); } }
    Rectangle FactArea(int n) { return Area(Ink.Look.Facts[n].Area); }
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
        for (int n = 0; n < modes.Length; n++) modes[n].Bounds = Area(Ink.Look.Modes[n]);
        PlaceMode();
        // Two columns on every page: 22 to 212, and 228 to 418.
        game.Bounds = Area(22, 530 + D, 396, 52); repeat.Bounds = Area(22, 590 + D, 396, 52);
        lamps.Bounds = Area(22, 526 + D, 396, 24); seconds.Bounds = Area(22, 576 + D, 396, 36); afk.Bounds = Area(22, 626 + D, 396, 34);
        // The boosts have their own place even while they are not there, so that nothing moves away below the mouse.
        feed.Bounds = Area(22, 532 + D, 396, 34); for (int n = 0; n < 4; n++) { wishes[n].Bounds = Area(n % 2 == 0 ? 22 : 228, 574 + 38 * (n / 2) + D, 190, 30); needs[n].Bounds = Rectangle.FromLTRB(P(22 + 100.5f * n), P(651 + D), n == 3 ? wishes[1].Right : P(116.5f + 100.5f * n), P(673 + D)); }
        story.Bounds = Area(22, 534 + D, 396, 102); copy.Bounds = Area(334, 643 + D, 84, 26);
        back.Bounds = Area(22, 48, 76, 26);
        Control[] row = Lines; for (int n = 0; n < row.Length; n++) row[n].Bounds = row[n] == themes ? Area(100, Rows[n] - 18, 318, 36) : Area(228, Rows[n] - 18, 190, 36); web.Bounds = Area(22, Rows[11] - 18, 190, 36); maker.Bounds = Area(228, Rows[11] - 18, 190, 36);
        Letters(link, 15 * k); Letters(ping, 15 * k);
        link.Bounds = Area(138, 541 + D, 272, 20); ping.Bounds = Area(138, 583 + D, 272, 20); link.Top = (int)Math.Round(Ink.Middle(link.Font, (551 + D) * k)); ping.Top = (int)Math.Round(Ink.Middle(ping.Font, (593 + D) * k)); change.Bounds = Area(334, 538 + D, 78, 26);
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
        LayBoss(); LayTips();
        Signs();
        start.Bounds = Area(Ink.Look.Start); check.Bounds = trial.Bounds = rec.Bounds = pause.Bounds = reset.Bounds = Area(Ink.Look.Second);
    }
    /// <summary>What stands in the rows of the settings.</summary>
    Control[] Lines { get { return new Control[] { calm, themes, record, minutes, often, pauseFor, chips[0], chips[1], chips[2], chips[3], chips[4] }; } }
    /// <summary>The signs that explain. On the window each one stands behind the name that is drawn there.</summary>
    void Signs()
    {
        Control[] lines = Lines; about.K = tip.K = k; using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) using (Font name = Ink.Font(14 * k)) using (Font small = Ink.Font(12.5f * k)) foreach (Info i in Infos)
        {
            i.K = k; if (i.Parent != this) { i.Place(); continue; }
            int row = Array.IndexOf(lines, i.Of); Slider s = i.Of as Slider;
            if (row >= 0) i.Bounds = Area(22 + (int)(Ink.Wide(g, RowNames[row], name, 0) / k) + 5, Rows[row] - 10, 20, 20);
            else if (s == every || s == most || i.Of == grades) i.Bounds = Area(26 + Ink.Wide(g, i.Title, name, 0) / k, (i.Of.Top + i.Of.Height / 2) / k - 9, 20, 18);
            else if (skills.Contains(i.Of)) i.Bounds = Area(i.Of.Left / k + 4 + Ink.Wide(g, i.Title, name, 0) / k, i.Of.Top / k - 20, 20, 18);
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
        // The names of the pages reach from one edge to the other, or they stand close together.
        int[] all = PagesOf[mode]; const float Edge = 7; using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
        {
            float[] wide = all.Select(n => tabs[n].Need(g, k) / k).ToArray(); float gap = Ink.Look.TabGap, x = 22; if (gap == 0) gap = all.Length == 2 ? 50 : (396 - wide.Sum()) / (all.Length - 1);
            for (int n = 0; n < all.Length; n++) { tabs[all[n]].Bounds = Area(x - Edge, Ink.Look.Tabs - 13, wide[n] + 2 * Edge, 30); x += wide[n] + gap; }
        }
    }

    /// <summary>What does not move, for each mode and each sky. The buttons show it around themselves.</summary>
    readonly Dictionary<string, Bitmap> grounds = new Dictionary<string, Bitmap>();
    /// <summary>The sky that is shown now. `Sky`: the one that belongs to what happens.</summary>
    string sky = "";
    string Sky { get { return Ink.Look.Sky(See()); } }
    readonly Scene scene = new Scene();
    /// <summary>What goes on, for the theme.</summary>
    Scene See()
    {
        Scene s = scene; State w = state; bool still = Still; s.Mode = mode; s.K = k; s.Still = still; s.Setup = Setup; s.Mini = Mini; s.Cold = Ink.Cold; s.Turn = turn; s.Level = level; s.Wait = (int)seconds.Number;
        s.Graded = mode == Refine && Graded; s.Grade = grade; s.Closing = now.Closing; s.Top = now.ZoneTop; s.Bottom = now.ZoneBottom; s.Ball = now.Ball; s.Inside = s.Zone && InJade;
        s.Swept = Swept; s.Round = doing.Round; s.Rounds = doing.Rounds; s.Ms = doing.Milliseconds; s.Macros = saved.Length; s.Chosen = Chosen == null ? -1 : Array.FindIndex(saved, m => m.Name == Chosen.Name);
        if (mode == Cultivate) { s.Act = !watcher.On ? Act.Off : w == null ? Act.Seek : watcher.PausedUntil != null ? Act.Pause : w.Alarm ? Act.Stop : w.Held ? Act.Pause : Act.Run; s.Flash = watcher.On ? Flash(gainAt, 1.1) : 0; }
        else if (mode == Refine) { s.Act = face == Face.Idle ? Act.Off : face == Face.Stopped || face == Face.NoEnglish ? Act.Stop : face == Face.Ring ? Act.Ring : face == Face.Fire ? Act.Fire : face == Face.Result || Small == "NEW PILL" ? Act.Pill : Act.Seek; s.Flash = Flash(gradeAt, 1.2); }
        else if (mode == Fight) SeeBoss(s);
        else { s.Act = doing.Mode == MacroMode.Idle ? done ? Act.Done : Broken ? Act.Stop : Act.Off : doing.Waiting ? Act.Seek : doing.Mode == MacroMode.Recording ? Act.Tape : Act.Play; s.Flash = Flash(roundAt, 1.1); }
        s.Big = Big; s.Small = Small; s.Third = Third; s.Color = BigColor; s.Alarm = mode == Cultivate && s.Act == Act.Stop; s.Mood = Mood; return s;
    }
    Bitmap Ground()
    {
        if (sky == "") sky = Sky;
        string which = (Mini ? "bar" : Tips ? "tips" : Setup ? "setup" : mode.ToString()) + (Setup ? "" : sky); Bitmap b; if (grounds.TryGetValue(which, out b)) return b;
        if (grounds.Count > 5) Clean();
        b = Canvas.New(ClientSize.Width, ClientSize.Height); Look l = Ink.Look;
        using (Graphics g = Graphics.FromImage(b))
        {
            g.Clear(Ink.Back); Ink.Smooth(g); g.ScaleTransform(k, k); Scene s = See();
            if (Mini) { l.Bar(g, s); BarEdge(g); return grounds[which] = b; }
            GraphicsState was = g.Save(); if (Setup) l.Setup(g, s); else l.Ground(g, s); g.Restore(was); if (Setup) SetupGround(g);
            using (Font f = Ink.Font(l.TitleSize)) Ink.Spaced(g, l.Title, f, Ink.Text, Setup ? 22 : l.TitleX, Ink.Middle(f, 22), l.TitleGap, 0);
        }
        return grounds[which] = b;
    }
    void IGround.Under(Graphics g, Rectangle part) { Art.Put(g, Ground(), new Rectangle(0, 0, part.Width, part.Height), part); }

    /// <summary>The middle of each row of the settings, and what stands there. The controls are on the right.</summary>
    static readonly int[] Rows = { 128, 166, 204, 270, 308, 346, 412, 450, 488, 526, 564, 630 }, FirstRows = { 0, 3, 6, 11 };
    static readonly string[] RowNames = new[] { "Performance Mode", "Theme", "Log", "Anti AFK Clicks Every", "Status Card Every", "Pause For" }.Concat(KeyWords).ToArray();
    static readonly string[] Heads = { "General", "Cultivation", "Keys", "About" };
    void SetupGround(Graphics g)
    {
        using (Font f = Ink.Font(20)) Ink.Spaced(g, Tips ? "Tips" : "Settings", f, Ink.Text, W / 2, Ink.Middle(f, 61), 0, .5f);
        if (Tips) return;
        Color[] of = { Ink.Dim, Ink.Cult, Ink.Dim, Ink.Dim };
        for (int n = 0; n < FirstRows.Length; n++) using (Font f = Ink.Font(12.5f)) Ink.Spaced(g, Heads[n], f, of[n], 22, Ink.Middle(f, Rows[FirstRows[n]] - 30), 0, 0);
        using (Font f = Ink.Font(12)) Ink.Spaced(g, Release, f, Ink.Dim, W - 22, Ink.Middle(f, Rows[11] - 30), 0, 1);
        for (int n = 0; n < RowNames.Length; n++) using (Font f = Ink.Font(14)) Ink.Spaced(g, RowNames[n], f, Ink.Text, 22, Ink.Middle(f, Rows[n]), 0, 0);
        using (Pen line = new Pen(Ink.Mix(Ink.Back, Ink.Line, .8), 1)) foreach (int n in FirstRows.Skip(1)) g.DrawLine(line, 22, Rows[n] - 45, 418, Rows[n] - 45);
    }
    /// <summary>The scale of the screen that the window is on.</summary>
    float k;
    void Clean() { foreach (Bitmap b in grounds.Values) Canvas.Forget(b); grounds.Clear(); }
    /// <summary>What moves is put together here.</summary>
    readonly Canvas canvas = new Canvas(), small = new Canvas();

    protected override void OnPaintBackground(PaintEventArgs e) { }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Rectangle clip = e.ClipRectangle; PointF clip0; using (Matrix m = g.Transform) clip0 = new PointF(m.OffsetX, m.OffsetY);
        // What moves brings its own ground.
        if (Mini || Setup || !RingArea.Contains(clip)) { g.InterpolationMode = InterpolationMode.NearestNeighbor; g.CompositingMode = CompositingMode.SourceCopy; g.DrawImage(Ground(), clip, clip, GraphicsUnit.Pixel); }
        g.CompositingMode = CompositingMode.SourceOver;
        Ink.Smooth(g); g.ScaleTransform(k, k);
        if (Mini) { BarText(g); return; }
        if (Setup) { if (!Tips && clip.IntersectsWith(SayArea)) DrawNote(g, new RectangleF(22, 678, 396, 40)); return; }
        bool moved = clip.IntersectsWith(RingArea), apart = !RingArea.Contains(WordArea);
        if (moved || apart && clip.IntersectsWith(WordArea))
        {
            Scene s = See(); Look l = Ink.Look; GraphicsState was = g.Save(); Point to = Point.Round(clip0);
            if (moved) { canvas.Begin(RingArea, k, Ground()); l.Move(canvas, s); if (!apart) l.Say(canvas, s); canvas.End(g, to); }
            if (apart && clip.IntersectsWith(WordArea)) { small.Begin(WordArea, k, Ground()); l.Say(small, s); small.End(g, to); }
            g.Restore(was);
        }
        if (clip.IntersectsWith(NoteArea)) DrawNote(g, Ink.Look.Note);
        for (int n = 0; n < 3; n++) if (clip.IntersectsWith(FactArea(n))) Fact(g, n);
        if (clip.IntersectsWith(PageArea)) { if (page == Pills) PillPage(g); else if (page == Discord) DiscordPage(g); else if (page == Watching) Above(g, seconds, "Alert After", 22, 396, 559 + D); else if (page == Replay) { Above(g, rounds, "Repeat", 22, 190, 591 + D); Above(g, speed, "Speed", 228, 190, 591 + D); } else if (mode == Fight) BossPage(g); }
    }

    /// <summary>Where `level` goes to.</summary>
    double aim;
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
    /// <summary>All that the scene of the open mode shows, so that it is drawn only when that changes, for when nothing moves by itself.</summary>
    string Now0()
    {
        if (mode == Cultivate) return level.ToString("0.000") + "|" + (state == null ? "" : state.View + " " + state.Kind + state.Alarm + state.Held) + watcher.On + watcher.PausedUntil;
        if (mode == Refine) return face + now.Closing.ToString("0.00") + " " + now.Ball.ToString("0.00") + " " + now.ZoneTop.ToString("0.00") + " " + now.ZoneBottom.ToString("0.00") + Graded;
        if (mode == Fight) return BossNow();
        return "" + doing.Mode + doing.Waiting + done + Broken + saved.Length + (Chosen == null ? "" : Chosen.Name) + (doing.Mode == MacroMode.Recording ? doing.Milliseconds / 1000 : (int)(Swept * 180));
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
            if (mode == Fight) return BossMood;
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
            if (mode == Fight) return BossBig;
            return Small == "NEW PILL" ? Ink.Gold : Graded ? Of(grade) : face == Face.Idle ? Ink.Dim : face == Face.Stopped || face == Face.NoEnglish ? Mood : Ink.Text;
        }
    }

    void DrawNote(Graphics g, RectangleF r)
    {
        Color c = noteBad ? Ink.Warn : Ink.Text;
        Look o = Ink.Look; if (o.NoteSide == .5f || Setup)
        {
            // In the middle. Each sentence of its own has its rows.
            float high = Note.Length < 46 ? Setup ? 15.5f : o.NoteSize : 13.8f; List<string> rows; for (; ; high -= .4f) using (Font f = Ink.Font(high)) { rows = Note.Split('\n').SelectMany(s => Rows0(g, s, f, r.Width)).ToList(); if (rows.Count * high * 1.3f <= r.Height + 2 || high < 11) break; }
            float top = r.Y + (r.Height - rows.Count * high * 1.3f) / 2; using (Font f = Ink.Font(high)) foreach (string s in rows) { Ink.Spaced(g, s, f, c, r.X + r.Width / 2, Ink.Middle(f, top + high * .65f), 0, .5f); top += high * 1.3f; }
            return;
        }
        // At one side. The first sentence is large when it is short, and the others are quieter.
        string[] all = Note.Split(new[] { '\n' }, 2); float x = r.X + r.Width * o.NoteSide, one = o.NoteSize, two = 12.4f; List<string> first, more = new List<string>();
        using (Font f = Ink.Font(one)) if (Ink.Wide(g, all[0], f, 0) > r.Width) one = Math.Min(one, 13.6f);
        for (; ; one -= .4f, two = Math.Min(two, one))
        {
            using (Font f = Ink.Font(one)) first = Rows0(g, all[0], f, r.Width); if (all.Length > 1) using (Font f = Ink.Font(two)) more = Rows0(g, all[1].Replace('\n', ' '), f, r.Width);
            if (first.Count * one * 1.32f + more.Count * two * 1.32f <= r.Height + 2 || one < 11) break;
        }
        float y = r.Y + (r.Height - first.Count * one * 1.32f - more.Count * two * 1.32f) / 2;
        using (Font f = Ink.Font(one)) foreach (string s in first) { Ink.Spaced(g, s, f, c, x, Ink.Middle(f, y + one * .66f), 0, o.NoteSide); y += one * 1.32f; }
        using (Font f = Ink.Font(two)) foreach (string s in more) { Ink.Spaced(g, s, f, Ink.Dim, x, Ink.Middle(f, y + two * .66f), 0, o.NoteSide); y += two * 1.32f; }
    }
    /// <summary>The text in as few rows as it needs, all about as long, so that no word is left alone in the last one.</summary>
    internal static List<string> Rows0(Graphics g, string text, Font f, float wide)
    {
        // The number of a skill stays with its word.
        text = text.Replace("Skill ", "Skill\u00A0"); Func<float, List<string>> cut = most => { List<string> rows = new List<string>(); string row = ""; foreach (string w in text.Split(' ')) { string more = row == "" ? w : row + " " + w; if (row != "" && Ink.Wide(g, more, f, 0) > most) { rows.Add(row); more = w; } row = more; } rows.Add(row); return rows.Select(s => s.Replace('\u00A0', ' ')).ToList(); };
        List<string> best = cut(wide); if (best.Count == 1) return best;
        for (float w = wide - 4; w > wide / 3; w -= 4) { List<string> less = cut(w); if (less.Count > best.Count || less.Any(s => Ink.Wide(g, s, f, 0) > wide)) break; best = less; }
        return best;
    }

    static readonly string[][] FactNames = { new[] { "Session", "With a gain", "Alerts" }, new[] { "Brews", "Perfect rings", "Fire in the jade" }, new[] { "Length", "Inputs", "Total time" }, new[] { "Kills", "Skill checks", "Tickets" } };
    void Fact(Graphics g, int n)
    {
        string value = Facts()[n], name = mode == Mimic && n == 2 && doing.Mode == MacroMode.Playing ? "Time left" : FactNames[mode][n]; Color c = value == "–" ? Ink.Dim : mode == Cultivate && n == 2 && value != "0" ? Ink.Bad : Ink.Text;
        Spot p = Ink.Look.Facts[n]; float wide; using (Font f = Ink.Font(p.NameSize)) { wide = Ink.Wide(g, name, f, 0); Ink.Spaced(g, name, f, Ink.Dim, p.NameX, Ink.Middle(f, p.NameY), 0, p.NameSide); }
        using (Font f = Ink.Font(p.ValueSize)) Ink.Spaced(g, value, f, c, p.Behind ? p.NameX + wide + 6 : p.ValueX, Ink.Middle(f, p.ValueY), 0, p.ValueSide);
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
        using (Font f = Ink.Font(p.Times > 0 ? 30 : 21, !Ink.Look.PlainNumbers)) Ink.Spaced(g, Webhook.Times(p.Times), f, p.Times > 0 ? Ink.Gold : Ink.Dim, 22, Ink.Middle(f, 568), 0, 0);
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
        foreach (int n in mode == Fight ? new[] { 0 } : new[] { 0, 1 }) { Ink.Field(g, new RectangleF(21, 533 + 42 * n, 398, 36), 1, Ink.Mix(Ink.Line, Ink.Dim, .2), 1.1f); Label(g, n == 0 ? "Webhook" : "ID to Ping", 32, 551 + 42 * n); }
        if (!field) { Ink.Mark(g, 145, 551, 5, 1, Ink.Good, Ink.Dim); using (Font f = Ink.Font(14.5f)) Ink.Spaced(g, "Connected", f, Ink.Text, 158, Ink.Middle(f, 551), 0, 0); }
        if (mode == Fight && settings.BossCards) using (Font f = Ink.Font(14)) Ink.Spaced(g, "Card Every", f, Ink.Text, 22, Ink.Middle(f, 633), 0, 0);
        bool bad; string note = DiscordNote(out bad);
        Color c = bad ? Ink.Warn : Ink.Dim; bool all = false;
        for (float size = 11.4f; size >= 10 && !all; size -= .2f) using (Font f = Ink.Font(size)) if (all = Ink.Wide(g, note, f, 0) <= 396) Ink.Spaced(g, note, f, c, 22, Ink.Middle(f, 665), 0, 0);
        if (!all) Fit(g, note, 11.4f, false, c, new RectangleF(20, 656, 402, 19)); g.Restore(was);
    }
}
