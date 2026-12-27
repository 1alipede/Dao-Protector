using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Cultivation;
using View = Cultivation.View;

/// <summary>The small window: the same form as a bar of one row, with a ring, two lines and the buttons. All places are for a scale of 100 %.</summary>
public partial class App
{
    internal const int BarWide = 340, BarHigh = 56;
    /// <summary>The window is the small bar now.</summary>
    internal bool Mini { get; private set; }
    /// <summary>It turns the large window into the small one and back, from the same place.</summary>
    internal readonly BarButton shape = new BarButton(4);
    /// <summary>The ring of the small window. A click leads to the next tab.</summary>
    internal readonly RingButton wheel = new RingButton();
    /// <summary>The scale of the screen. The large window is smaller than that when it would not fit. `given`: the test chose it.</summary>
    float full;
    bool given;
    float Suit() { return Mini || given ? full : Fit(full, Screen.FromHandle(Handle).WorkingArea.Height); }

    /// <summary>Where the top right corner was before the shape changed last, and where the window was put. Who did not move it meanwhile gets it back at the old place.</summary>
    Point corner, put = new Point(int.MinValue, 0);
    internal virtual Rectangle Free(Rectangle near) { return Screen.FromRectangle(near).WorkingArea; }

    // ---- Transitions. A picture of the old look lies over the window, and what is below it is already new. So nobody sees anything half drawn.

    internal const double BlendTime = .24, MorphTime = .32;
    internal virtual bool Glides { get { return !Still && Visible && WindowState == FormWindowState.Normal; } }
    bool ILively.Lively { get { return Glides && !changing; } }
    /// <summary>`changing`: the window gets its new look now. `morphs`: it changes its shape, and not only what is in it.</summary>
    bool changing, morphs, glides;
    internal Phantom veil;
    /// <summary>The old look, the new look, and the mix of both that can be seen. Only `former` is there while a page changes.</summary>
    Sheet former, latter, mix;
    double veilAt;
    Rectangle origin;

    /// <summary>Changes what is in the window. The old look fades away over it.</summary>
    internal void Blend(Action change)
    {
        if (changing || morphs || !Glides) { change(); return; }
        Sheet now = Seen(); Phantom p = new Phantom(this); p.Show(now, 0, Bounds, 255); Clear(); veil = p; former = now;
        changing = true; try { change(); Redraw(); } finally { changing = false; Roll(); }
    }
    /// <summary>What the user sees now. In the middle of another transition that is a mix, so that nothing jumps.</summary>
    Sheet Seen() { Sheet s = Sheet.Of(this); if (veil != null && former != null && former.Width == s.Width) s.Take(former, 0, veil.Alpha); return s; }
    /// <summary>The user wants the small bar, or the large window. In Performance Mode it is there at once.</summary>
    internal void Shrink(bool on)
    {
        if (on == Mini) return;
        if (!Glides) { Reshape(on); return; }
        // It turns around where it is.
        Rectangle from = morphs ? veil.At : Bounds; Sheet seen = morphs ? mix : Seen(); mix = null;
        Size all = new Size(P0(W), P0(High)); Phantom p = new Phantom(this); p.Show(seen, seen.Width - from.Width, from, 255);
        morphs = false; Clear(); veil = p; morphs = true; origin = from;      // the window itself stays unseen, if it was
        Veil(0);
        changing = true; try { Turn0(on); Redraw(); } catch { Clear(); throw; } finally { changing = false; }
        all = new Size(Math.Max(Math.Max(all.Width, Width), seen.Width), Math.Max(Math.Max(all.Height, Height), seen.Height));
        former = Canvas(all, seen); latter = Canvas(all, Sheet.Of(this)); mix = new Sheet(all.Width, all.Height);
        Roll();
    }
    int P0(float size) { return (int)Math.Ceiling(size * full); }
    /// <summary>A picture in the top right corner of a dark one, because the window keeps that corner.</summary>
    static Sheet Canvas(Size all, Sheet s) { Sheet c = new Sheet(all.Width, all.Height); c.Fill(Ink.Back); c.Take(s, all.Width - s.Width, 255); s.Dispose(); return c; }
    /// <summary>Everything is drawn now, not a little later.</summary>
    void Redraw() { Update(); foreach (Control c in Controls) if (c.Visible) c.Update(); }
    void Roll() { veilAt = Glide.Clock(); if (!glides) { glides = true; Glide.Run(Unveil); } }
    bool Unveil()
    {
        if (veil == null || gone) return glides = false;
        double t = (Glide.Clock() - veilAt) / (morphs ? MorphTime : BlendTime);
        if (!Glides || t >= 1 && !morphs || !morphs && former.Width != Width) { Clear(); return glides = false; }
        if (!morphs) { veil.Show(former, 0, Bounds, (int)(255 * (1 - Glide.Even(t)))); return true; }
        // The window is there again below the last picture, and a moment later the picture goes.
        if (t >= 1.15) { Clear(); return glides = false; }
        double way = Glide.Ease(t); Rectangle to = Bounds; Func<int, int, int> between = (a, b) => (int)Math.Round(a + (b - a) * way);
        int right = between(origin.Right, to.Right), wide = between(origin.Width, to.Width);
        mix.Take(former, 0, 255); mix.Take(latter, 0, (int)(255 * Math.Min(1, way * 1.25)));
        veil.Show(mix, mix.Width - wide, new Rectangle(right - wide, between(origin.Top, to.Top), wide, between(origin.Height, to.Height)), 255);
        if (t >= 1) Veil(255);
        return true;
    }
    /// <summary>The transition is over, or something needs the window now.</summary>
    void Clear()
    {
        if (morphs) { morphs = false; Veil(255); }
        if (veil != null) { veil.Dispose(); veil = null; }
        foreach (Sheet s in new[] { former, latter, mix }) if (s != null) s.Dispose();
        former = latter = mix = null;
    }
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int what);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int what, int to);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, int color, byte alpha, int how);
    /// <summary>How much of the window can be seen, up to 255. Then it is an ordinary window again.</summary>
    internal virtual void Veil(int alpha)
    {
        const int Style = -20, Layered = 0x80000; int style = GetWindowLong(Handle, Style);
        if (alpha < 255) { if ((style & Layered) == 0) SetWindowLong(Handle, Style, style | Layered); SetLayeredWindowAttributes(Handle, 0, (byte)Math.Max(0, alpha), 2); }
        else if ((style & Layered) != 0) { SetLayeredWindowAttributes(Handle, 0, 255, 2); SetWindowLong(Handle, Style, style & ~Layered); Invalidate(true); }
    }

    /// <summary>The boosts below `Wait for Boosts` come one after the other, and go the same way.</summary>
    internal const double FoldTime = .22, FoldGap = .035;
    bool unfolds;
    double foldAt;
    readonly double[] foldFrom = new double[4];
    void Unfold()
    {
        bool on = settings.Wishes[2]; for (int n = 0; n < 4; n++) foldFrom[n] = !needs[n].Visible ? 0 : needs[n].Shown;
        if (!Glide.May(wishes[2])) { unfolds = false; ShowPage(); return; }
        if (on) for (int n = 0; n < 4; n++) { needs[n].Shown = foldFrom[n]; needs[n].Visible = true; }
        foldAt = Glide.Clock(); if (!unfolds) { unfolds = true; Glide.Run(Fold); }
    }
    bool Fold()
    {
        if (gone || !unfolds) return unfolds = false;
        bool on = settings.Wishes[2]; double t = Glide.Clock() - foldAt;
        // Another page, or Performance Mode: at once.
        if (!Glide.May(wishes[2]) || t >= FoldTime + 3 * FoldGap) { unfolds = false; ShowPage(); return false; }
        for (int n = 0; n < 4; n++) needs[n].Shown = foldFrom[n] + ((on ? 1 : 0) - foldFrom[n]) * Glide.Ease((t - n * FoldGap) / FoldTime);
        return true;
    }

    /// <summary>Changes the shape at once.</summary>
    void Reshape(bool on) { Clear(); if (on != Mini) Turn0(on); }
    /// <summary>What runs goes on.</summary>
    void Turn0(bool on)
    {
        Gear(false); Leave1(); if (waiting >= 0) Quiet();
        Rectangle was = Bounds, room = Free(was);
        ActiveControl = null; Mini = settings.Small = on; k = Suit();
        SuspendLayout();
        ShowMode();
        Point end = was.Location == put ? corner : new Point(was.Right, was.Top); Size size = new Size(P(on ? BarWide : W), P(on ? BarHigh : High));
        // All of it can be seen, and when the screen is too small, at least the top.
        int x = Math.Max(room.Left, Math.Min(room.Right - size.Width, end.X - size.Width)), y = Math.Max(room.Top, Math.Min(room.Bottom - size.Height, end.Y));
        Bounds = new Rectangle(new Point(x, y), size);
        Lay();
        ResumeLayout();
        corner = new Point(was.Right, was.Top); put = Location;
        Edge(); Array.Clear(drawn, 0, drawn.Length); ActiveControl = shape; Save(); Tick();
    }

    void LayBar()
    {
        ClientSize = new Size(P(BarWide), P(BarHigh));
        wheel.Bounds = Area(4, 4, 48, 48);
        rec.Bounds = Area(198, 11, 34, 34); start.Bounds = Area(236, 11, 34, 34); shape.Bounds = Area(277, 12, 28, 32); close.Bounds = Area(305, 12, 28, 32);
    }
    /// <summary>Between the ring and the first button.</summary>
    internal float TextEnd { get { return (mode == Mimic ? 198 : 236) - 8; } }
    Rectangle TextArea { get { return Area(TextFrom - 2, 4, TextEnd - TextFrom + 4, 48); } }
    const float TextFrom = 60;

    // ---- What it says

    /// <summary>The small line, and an end that is never cut off, for example the time that is left. `LineBad`: something needs the user.</summary>
    string line = "", rest = "";
    internal string Line { get { return line + rest; } }
    internal bool LineBad { get; private set; }
    /// <summary>What another mode does: it needs a look, it runs, or nothing. `other`: which one.</summary>
    internal Light Other { get; private set; }
    int other;

    static string Calm(string s) { return s.Length < 2 ? s : s.Substring(0, 1) + s.Substring(1).ToLowerInvariant(); }
    void Put1(string text, string end = "") { line = text; rest = end; }

    /// <summary>The large window has room for a sentence. Here only the part that counts is left, and the sentence is the tooltip.</summary>
    void DecideLine(double t)
    {
        LineBad = noteBad;
        if (t < asideUntil && aside != "" && asideMode == mode) Put1(aside);
        else if (mode == Cultivate) LineWatch(t);
        else if (mode == Refine) LineBrew();
        else LineMacro();
        // One line, whatever the sentence was.
        line = line.Replace('\n', ' ');
    }
    void LineWatch(double t)
    {
        State s = state; bool on = watcher.On;
        if (told != "" && toldBad && (!on || t < toldUntil)) { Put1(told); LineBad = true; }
        else if (!on) { Put1("Not watching"); LineBad = false; }
        else if (s == null) Put1("Finding the game");
        else if (watcher.PausedUntil != null) { Put1(Small.ToLowerInvariant()); LineBad = false; }
        else if (s.Alarm || s.Text.StartsWith("Could not")) Put1(s.Text);
        else if (s.Held) Put1("During alchemy");
        else if (s.Gain != null) Put1(s.Kind ?? "Gain", ", " + Third.ToLowerInvariant());
        else Put1(Calm(Small));
        if (on && !(s != null && s.Alarm) && testNote == "") LineBad = told != "" && toldBad && t < toldUntil || s != null && s.Text.StartsWith("Could not");
    }
    void LineBrew()
    {
        Pill[] made = Made;
        if (face == Face.Idle) Put1(said != "" && said != "Stopped." ? said : repeat.Checked ? "Repeat" : "Minigame Only");
        else if (face == Face.Stopped) Put1(now.StoppedWhy); else if (face == Face.NoEnglish) Put1("Add it to Windows");
        else if (face == Face.Waiting) Put1("Click on Roblox");
        else if (Small == "NEW PILL" && made[made.Length - 1].Name != "") Put1(made[made.Length - 1].Name);
        else Put1(Calm(Small));
        LineBad |= Small == "OUT OF THE JADE";
        if (face == Face.Idle && said == "") LineBad = false;
    }
    void LineMacro()
    {
        MacroStatus s = doing; MacroInfo m = Chosen; string time = MacroFacts()[2]; time = time == "No end" ? "no end" : time;
        if (Broken) Put1(s.StoppedWhy);
        else if (s.Mode == MacroMode.Idle && answer != "" && answer != "Stopped.") Put1(answer);
        else if (done) Put1(Calm(Small));
        else if (s.Mode == MacroMode.Idle) { if (m == null) Put1("No macros yet"); else Put1(m.Name, ", " + time); }
        else if (s.Waiting) Put1(s.Text.Contains("covers") ? "The game is covered" : "Click on Roblox");
        else if (s.Mode == MacroMode.Recording) Put1("Recording");
        else Put1(s.Name, ", " + time + (time == "no end" ? "" : " left"));
    }

    // ---- How it looks

    /// <summary>The ground with a little light behind the moon, and a thin edge.</summary>
    void BarGround(Graphics g)
    {
        if (!Ink.Drawn) using (GraphicsPath p = new GraphicsPath())
        {
            p.AddEllipse(-92, -72, 240, 200);
            using (PathGradientBrush light = new PathGradientBrush(p) { CenterColor = Ink.Mix(Ink.Back, sky.StartsWith("dark") ? Ink.Dim : Ink.Own(mode), .3), SurroundColors = new[] { Ink.Back } }) g.FillPath(light, p);
        }
        GraphicsState was = g.Save(); g.ResetTransform(); g.SmoothingMode = SmoothingMode.None; g.PixelOffsetMode = PixelOffsetMode.None; int thick = Math.Max(1, (int)k);
        using (SolidBrush b = new SolidBrush(Ink.Line)) foreach (Rectangle r in new[] { new Rectangle(0, 0, P(BarWide), thick), new Rectangle(0, P(BarHigh) - thick, P(BarWide), thick), new Rectangle(0, 0, thick, P(BarHigh)), new Rectangle(P(BarWide) - thick, 0, thick, P(BarHigh)) }) g.FillRectangle(b, r);
        g.Restore(was);
        using (Pen cut = new Pen(Ink.Line, 1)) g.DrawLine(cut, 273.5f, 18, 273.5f, 38);
    }
    void BarText(Graphics g)
    {
        float wide = TextEnd - TextFrom, size = 17.5f; string big = Ink.Calm(Big, true);
        for (; size > 13; size--) using (Font f = Ink.Font(size, true)) if (Ink.Wide(g, big, f, 0) <= wide) break;
        using (Font f = Ink.Font(size, true)) Ink.Spaced(g, Cut(g, big, f, 0, wide), f, BigColor, TextFrom, Ink.Middle(f, 19), 0, 0);
        using (Font f = Ink.Font(12.4f)) Ink.Spaced(g, Cut(g, line, f, 0, rest == "" ? wide : wide - Ink.Wide(g, rest, f, 0)) + rest, f, LineBad ? Ink.Warn : Ink.Dim, TextFrom, Ink.Middle(f, 39), 0, 0);
    }
    /// <summary>As much of the text as there is room for, with dots at its end when something is missing.</summary>
    static string Cut(Graphics g, string text, Font f, float gap, float room)
    {
        if (text == "" || Ink.Wide(g, text, f, gap) <= room) return text;
        int n = text.Length - 1; while (n > 1 && Ink.Wide(g, text.Substring(0, n) + "…", f, gap) > room) n--;
        return text.Substring(0, n).TrimEnd(' ', '.', ',') + "…";
    }

    /// <summary>The ring says the same as the large one: the time until the alert, the ring of the minigame, the round.</summary>
    void BarRing(Graphics g)
    {
        Ink.Clear(g, wheel); Ink.Smooth(g); g.ScaleTransform(k, k);
        const float C = 24, R0 = 19; RectangleF ring = new RectangleF(C - R0, C - R0, 2 * R0, 2 * R0);
        Color mood = Mood; bool on, alarm = false, seek = false; float sweep = 0; double beat = Still ? .5 : .5 + .5 * Math.Sin(turn * 2), whole = 0;
        if (mode == Cultivate)
        {
            on = watcher.On; alarm = on && state != null && state.Alarm; seek = on && state == null;
            if (alarm) whole = Still ? 1 : .4 + .6 * (.5 + .5 * Math.Sin(turn * 6)); else if (on && !seek) sweep = (float)(360 * level);
        }
        else if (mode == Refine)
        {
            on = face != Face.Idle; bool graded = Graded; if (graded) mood = Of(grade);
            if (graded || face == Face.Stopped || face == Face.NoEnglish || face == Face.Result) whole = graded || face == Face.Result ? 1 : .6;
            else if (face == Face.Ring) sweep = now.Closing < 0 ? 0 : (float)(360 * (1 - Math.Min(1, now.Closing)));
            else if (face == Face.Fire) { bool known = now.Ball >= 0 && now.ZoneTop >= 0; if (known && !InJade) mood = Ink.Warn; whole = known ? .7 + .3 * beat : .3; }
            else seek = on;
        }
        else
        {
            on = doing.Mode != MacroMode.Idle || done || Broken; bool tape = doing.Mode == MacroMode.Recording;
            if (doing.Mode == MacroMode.Idle) whole = done ? 1 : Broken ? .6 : 0; else if (doing.Waiting) seek = true;
            else { sweep = (float)(360 * (tape ? doing.Milliseconds % 60000 / 60000.0 : Swept)); if (tape && doing.Milliseconds >= 60000) whole = .3; }
        }
        if (Ink.Drawn)
        {
            // The sign of the mode, and beside it the stroke that gets shorter.
            int s = P(42), high = P(44), left = (int)(high * (sweep > 1 ? sweep / 360 : whole > 0 ? 1 : 0)), top = P(2); Color c = on ? mode == Cultivate && !alarm ? Ink.Cult : mood : Ink.Dim;
            Art.Put(g, Art.Of("mode" + mode, s, s, alarm || LineBad ? Ink.Mix(Ink.Bad, Ink.Back, Still ? 0 : .5 - .5 * whole) : on ? Ink.Text : Ink.Dim), P(8), P(2)); Bitmap b = Art.Of("bar", P(6), high, c), faint = Art.Of("bar", P(6), high, Ink.Mix(Ink.Back, Ink.Text, .2));
            Art.Put(g, faint, P(1), top); if (left > 0) Art.Put(g, b, new Rectangle(P(1), top + high - left, b.Width, left), new Rectangle(0, high - left, b.Width, left));
            if (seek) Dot(g, Ink.Text, 4, (float)(24 + 19 * Math.Sin(turn * 2.4)), 2.6f);
        }
        else
        {
            string[] what = sky.Split(' '); PointF m = new PointF(C, C); int side = P(2 * R0); Art.Put(g, Art.Made("small " + what[0], side, side, to => { using (TextureBrush sun = new TextureBrush(Art.Sky(what[0], side * 440 / 236, side * 400 / 236))) { sun.TranslateTransform(-side * 102f / 236, -side * 94f / 236); to.PixelOffsetMode = PixelOffsetMode.HighQuality; to.FillEllipse(sun, .5f, .5f, side - 1, side - 1); } }), P(C - R0), P(C - R0));
            if (mode == Cultivate && on && !seek && level < .985) using (GraphicsPath p = Shade(m, R0, new PointF(C + (float)(3 + 36 * level) * .87f, C - (float)(3 + 36 * level) * .49f), R0 + .4f)) using (SolidBrush b = new SolidBrush(Color.FromArgb(235, 9, 8, 9))) g.FillPath(b, p);
            if (mode == Refine && face == Face.Ring) { Dot(g, Ink.Back, C, C, 10.5f); if (now.Closing >= 0) using (Pen p = new Pen(Color.White, 1.6f)) { float r = (float)(10.5 + 8 * Math.Min(1, now.Closing)); g.DrawEllipse(p, C - r, C - r, 2 * r, 2 * r); } }
            Color rim = mode == Cultivate && !alarm ? Ink.Cult : mood; if (whole > 0) using (Pen p = new Pen(Ink.Fade(rim, whole), 1.8f)) g.DrawEllipse(p, ring); if (mode == Mimic && sweep > 1) using (Pen p = new Pen(Color.White, 2.2f)) g.DrawArc(p, ring, -90, sweep); else if (mode == Mimic) using (Pen p = new Pen(Ink.Fade(Ink.Violet, .4), 1)) g.DrawEllipse(p, ring);
            if (seek) for (int n = 0; n < 5; n++) using (Pen p = new Pen(Ink.Fade(Color.White, .1 + .18 * n), 2)) g.DrawArc(p, ring, (float)(turn * 70 - 90 + n * 18), 19);
        }
        // Something goes on in another mode.
        if (Other != Light.Off) { Dot(g, Ink.Back, 41, 7, 5.5f); Dot(g, Other == Light.Look ? Ink.Bad : Ink.Own(other), 41, 7, 3.5f); }
        if (wheel.Lit) using (Pen p = new Pen(Ink.Fade(Ink.Text, .55), 1.2f)) g.DrawEllipse(p, C - 21.5f, C - 21.5f, 43, 43);
    }

    // ---- What happens now

    /// <summary>The part of Show that is only for the small window. True while the ring moves.</summary>
    bool ShowBar(bool seen, bool live, Light[] lights)
    {
        Other = Light.Off; for (int n = 1; n < 3; n++) { int i = (mode + n) % 3; if (lights[i] > Other) { Other = lights[i]; other = i; } }
        int next = (mode + 1) % 3; string[] names = modes.Select(m => m.Text).ToArray();
        string busy = Other == Light.Off ? "" : names[other] + (Other == Light.Look ? " needs a look." : " is running."), name = names[mode] + (busy == "" ? "" : ", " + busy.TrimEnd('.'));
        Say1(wheel, (busy == "" ? "" : busy + "\n") + "Click for " + names[next] + "."); if (wheel.AccessibleName != name) wheel.AccessibleName = name;
        if (!seen) return false;
        New(1, mode + "|" + Big + "|" + line + "|" + rest + LineBad + BigColor.ToArgb(), TextArea);
        bool moves = live && !Still; string all = mode + Big + "|" + Small + Other + other + Mood.ToArgb() + (Still ? Now0() : "");
        if (drawn[0] != all || moves) { drawn[0] = all; wheel.Invalidate(); }
        return moves;
    }
    /// <summary>The words that show when the mouse rests on a part.</summary>
    void Say1(Control c, string text) { if (tip.GetToolTip(c) != text) tip.SetToolTip(c, text); }
}
