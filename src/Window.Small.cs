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

    // The change of the shape is a short fade: out, then the window changes while nobody sees it, then in. Windows would show half drawn pictures if it grew step by step.
    const double Out = .06, In = .11;
    /// <summary>Since when it fades, or -1. `aim`: the shape that it will have. `turned`: it has it already. `seen`: how much of the window can be seen now, up to 1.</summary>
    double fadeAt = -1, seen = 1;
    bool aim, turned;
    internal virtual bool Glides { get { return !Still && Visible && WindowState == FormWindowState.Normal; } }

    /// <summary>The user wants the small bar, or the large window. In Performance Mode it is there at once.</summary>
    internal void Shrink(bool on)
    {
        if (on == (fadeAt >= 0 ? aim : Mini)) return;
        if (!Glides) { Reshape(on); return; }
        // In the middle of a fade it turns around where it is.
        aim = on; turned = on == Mini; fadeAt = Seconds() - (turned ? In * seen : Out * (1 - seen)); clock.Interval = 15;
    }
    /// <summary>The next step of the fade. It hangs on the clock of the window, so everything else goes on meanwhile.</summary>
    void Fade()
    {
        if (fadeAt < 0) return;
        double t = Seconds() - fadeAt;
        if (!turned && t < Out) { seen = 1 - t / Out; Veil((int)(255 * seen)); return; }
        if (!turned) { seen = 0; Veil(0); turned = true; Turn0(aim); fadeAt = Seconds(); return; }
        if (t < In) { seen = t / In; Veil((int)(255 * seen)); } else Clear();
    }
    /// <summary>The fade is over, or something needs the window now.</summary>
    void Clear() { if (fadeAt < 0) return; fadeAt = -1; seen = 1; Veil(255); }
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

    /// <summary>The dark ground, with a little light behind the ring and a thin edge.</summary>
    void BarGround(Graphics g)
    {
        using (GraphicsPath p = new GraphicsPath())
        {
            p.AddEllipse(-92, -72, 240, 200);
            using (PathGradientBrush light = new PathGradientBrush(p) { CenterColor = new[] { Color.FromArgb(24, 42, 60), Color.FromArgb(22, 48, 44), Color.FromArgb(40, 32, 66) }[mode], SurroundColors = new[] { Ink.Back } }) g.FillPath(light, p);
        }
        GraphicsState was = g.Save(); g.ResetTransform(); g.SmoothingMode = SmoothingMode.None; g.PixelOffsetMode = PixelOffsetMode.None; int thick = Math.Max(1, (int)k);
        using (SolidBrush b = new SolidBrush(Ink.Line)) foreach (Rectangle r in new[] { new Rectangle(0, 0, P(BarWide), thick), new Rectangle(0, P(BarHigh) - thick, P(BarWide), thick), new Rectangle(0, 0, thick, P(BarHigh)), new Rectangle(P(BarWide) - thick, 0, thick, P(BarHigh)) }) g.FillRectangle(b, r);
        g.Restore(was);
        using (Pen cut = new Pen(Ink.Line, 1)) g.DrawLine(cut, 273.5f, 18, 273.5f, 38);
    }
    void BarText(Graphics g)
    {
        float wide = TextEnd - TextFrom, size = 20;
        for (; size > 15; size--) using (Font f = Ink.Font(size, true)) if (Ink.Wide(g, Big, f, 0) <= wide) break;
        using (Font f = Ink.Font(size, true)) Ink.Spaced(g, Cut(g, Big, f, 0, wide), f, BigColor, TextFrom, 19.5f - f.Height / 2f, 0, 0);
        using (Font f = Ink.Font(12.5f)) Ink.Spaced(g, Cut(g, line, f, .2f, rest == "" ? wide : wide - Ink.Wide(g, rest, f, .2f)) + rest, f, LineBad ? Ink.Warn : Ink.Dim, TextFrom, 31, .2f, 0);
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
        g.CompositingMode = CompositingMode.SourceCopy; g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.None;
        g.DrawImage(Ground(), wheel.ClientRectangle, wheel.Bounds, GraphicsUnit.Pixel); g.CompositingMode = CompositingMode.SourceOver;
        Ink.Smooth(g); g.ScaleTransform(k, k);
        const float C = 24, R = 17.5f; RectangleF ring = new RectangleF(C - R, C - R, 2 * R, 2 * R);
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
        using (Pen track = new Pen(mode == Mimic ? Color.FromArgb(38, 38, 58) : Bed, 4)) g.DrawEllipse(track, ring);
        if (whole > 0) using (Pen p = new Pen(Ink.Fade(mood, whole), 4)) g.DrawEllipse(p, ring);
        if (seek) for (int n = 0; n < 4; n++) using (Pen p = new Pen(Ink.Fade(mood, .15 + .25 * n), 4)) g.DrawArc(p, ring, (float)(turn * 70 - 90 + n * 24), 25);
        if (sweep > 1)
        {
            using (Pen glow = new Pen(Ink.Fade(mood, .1 + .1 * beat), 9)) g.DrawArc(glow, ring, -90, sweep);
            using (Pen p = new Pen(mood, 4)) g.DrawArc(p, ring, -90, sweep);
            double end = (sweep - 90) * Math.PI / 180; Dot(g, Color.White, C + R * (float)Math.Cos(end), C + R * (float)Math.Sin(end), 1.8f);
        }
        Glyph.Draw(g, mode, new RectangleF(C - 10, C - 10, 20, 20), on ? Ink.Mix(mood, Color.White, .5) : Color.FromArgb(118, 130, 134), on ? mood : Color.FromArgb(72, 82, 87));
        // Something goes on in another mode.
        if (Other != Light.Off) { Dot(g, Ink.Back, 41, 7, 5.5f); Dot(g, Other == Light.Look ? Ink.Bad : new[] { Ink.Qi, Ink.Jade, Ink.Violet }[other], 41, 7, 3.5f); }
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
