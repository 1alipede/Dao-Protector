using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

/// <summary>The colours and the way of drawing, shared by the window and its buttons.</summary>
static class Ink
{
    public static readonly Color Back = Color.FromArgb(9, 13, 14), Panel = Color.FromArgb(17, 24, 27), Line = Color.FromArgb(38, 51, 55),
        Text = Color.FromArgb(234, 242, 238), Dim = Color.FromArgb(134, 153, 152),
        Qi = Color.FromArgb(79, 216, 255), Physique = Color.FromArgb(255, 112, 61),
        Jade = Color.FromArgb(60, 226, 164), Gold = Color.FromArgb(255, 210, 98), Good = Color.FromArgb(140, 216, 92), Bad = Color.FromArgb(255, 62, 86), Warn = Color.FromArgb(255, 146, 72);

    public static Font Font(float size, bool bold = false) { return new Font(bold ? "Bahnschrift SemiBold" : "Bahnschrift", size, FontStyle.Regular, GraphicsUnit.Pixel); }
    public static Color Fade(Color c, double a) { return Color.FromArgb((int)Math.Max(0, Math.Min(255, 255 * a)), c); }

    /// <summary>A box with two cut corners.</summary>
    public static GraphicsPath Cut(RectangleF r, float c)
    {
        GraphicsPath p = new GraphicsPath();
        p.AddPolygon(new[] { new PointF(r.Left + c, r.Top), new PointF(r.Right, r.Top), new PointF(r.Right, r.Bottom - c), new PointF(r.Right - c, r.Bottom), new PointF(r.Left, r.Bottom), new PointF(r.Left, r.Top + c) });
        return p;
    }

    /// <summary>Text with space between the letters. `align`: 0 starts at x, .5 has its middle there, 1 ends there.</summary>
    public static void Spaced(Graphics g, string text, Font f, Color c, float x, float y, float gap, float align)
    {
        using (StringFormat s = new StringFormat(StringFormat.GenericTypographic))
        using (SolidBrush b = new SolidBrush(c))
        {
            s.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
            float[] w = text.Select(l => g.MeasureString(l.ToString(), f, PointF.Empty, s).Width).ToArray();
            x -= (w.Sum() + gap * (text.Length - 1)) * align;
            for (int n = 0; n < text.Length; n++) { g.DrawString(text[n].ToString(), f, b, x, y, s); x += w[n] + gap; }
        }
    }

    public static void Smooth(Graphics g) { g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.PixelOffsetMode = PixelOffsetMode.HighQuality; }
}

/// <summary>A button with cut corners that lights up. It is always 44 high, times the scale of the window.</summary>
class GlowButton : Button
{
    Color glow = Ink.Jade;
    public Color Glow { get { return glow; } set { if (glow != value) { glow = value; Invalidate(); } } }
    public bool Strong;
    protected bool over, down;
    public GlowButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        FlatStyle = FlatStyle.Flat; BackColor = Ink.Back; Cursor = Cursors.Hand;
    }
    protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { over = down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back);
        float k = Height / 44f; Color glow = Enabled ? Glow : Ink.Dim;
        using (GraphicsPath p = Ink.Cut(new RectangleF(1.5f * k, 1.5f * k, Width - 3 * k, Height - 3 * k), 10 * k))
        using (LinearGradientBrush fill = new LinearGradientBrush(ClientRectangle, Ink.Fade(glow, Strong ? (down ? .55 : over ? .95 : .82) : over ? .22 : .07), Ink.Fade(glow, Strong ? (over ? .7 : .5) : .03), 20f))
        using (Pen line = new Pen(Ink.Fade(glow, !Enabled ? .25 : over || Focused ? 1 : .55), (Focused ? 2 : 1.2f) * k))
        {
            g.FillPath(fill, p); g.DrawPath(line, p);
        }
        using (Font f = Ink.Font(15 * k, true)) Ink.Spaced(g, Text.ToUpperInvariant(), f, !Enabled ? Ink.Fade(Ink.Dim, .6) : Strong && Glow != Ink.Bad ? Color.FromArgb(6, 12, 10) : Ink.Text, Width / 2f, (Height - f.Height) / 2f + k, 2 * k, .5f);
    }
}

/// <summary>One of the three signs at the top right: pin, minimize, close. Always 32 high, times the scale.</summary>
class BarButton : GlowButton
{
    readonly int kind;
    /// <summary>The pin: bright and upright.</summary>
    public bool Lit;
    public BarButton(int kind) { this.kind = kind; }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back);
        float k = Height / 32f; g.ScaleTransform(k, k);
        if (over || Focused) using (SolidBrush b = new SolidBrush(kind == 2 && over ? Ink.Fade(Ink.Bad, .8) : Ink.Line)) g.FillRectangle(b, 0, 0, Width / k, 32);
        g.TranslateTransform(Width / k / 2, 16);
        Color c = kind > 0 ? Ink.Text : Lit ? Glow : over ? Ink.Text : Ink.Dim;
        using (SolidBrush b = new SolidBrush(c)) using (Pen p = new Pen(c, 1.5f))
            if (kind == 1) g.DrawLine(p, -6, 1, 6, 1);
            else if (kind == 2) { g.DrawLine(p, -6, -6, 6, 6); g.DrawLine(p, 6, -6, -6, 6); }
            else
            {
                g.RotateTransform(Lit ? 0 : 40);
                g.FillPolygon(b, new[] { new PointF(-4, -8), new PointF(4, -8), new PointF(3, -2), new PointF(6, 2), new PointF(-6, 2), new PointF(-3, -2) });
                g.DrawLine(p, 0, 2, 0, 9);
            }
    }
}

/// <summary>One of two choices, in a box with cut corners. The arrow keys go to the other one. Always 38 high, times the scale.</summary>
class Choice : RadioButton
{
    bool over;
    public Choice()
    {
        AutoSize = false; Cursor = Cursors.Hand; BackColor = Ink.Back;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }
    protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { over = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back);
        float k = Height / 38f, y = Height / 2f, x = 21 * k, d = 7 * k;
        using (GraphicsPath p = Ink.Cut(new RectangleF(1.5f * k, 1.5f * k, Width - 3 * k, Height - 3 * k), 8 * k))
        using (SolidBrush f = new SolidBrush(Ink.Panel)) using (SolidBrush on = new SolidBrush(Ink.Fade(Ink.Jade, .13)))
        using (Pen l = new Pen(Checked ? Ink.Fade(Ink.Jade, Focused ? 1 : .6) : over || Focused ? Ink.Dim : Ink.Line, (Focused ? 2 : 1.2f) * k))
        {
            g.FillPath(f, p); if (Checked) g.FillPath(on, p); g.DrawPath(l, p);
        }
        PointF[] mark = { new PointF(x, y - d), new PointF(x + d, y), new PointF(x, y + d), new PointF(x - d, y) };
        if (Checked) using (SolidBrush b = new SolidBrush(Ink.Jade)) g.FillPolygon(b, mark); else using (Pen p = new Pen(Ink.Dim, 1.4f * k)) g.DrawPolygon(p, mark);
        using (Font f = Ink.Font(14 * k, true)) Ink.Spaced(g, Text.ToUpperInvariant(), f, Checked || over ? Ink.Text : Ink.Dim, 38 * k, y - f.Height / 2f + k, k, 0);
    }
}

/// <summary>Shows a hotkey. After a click, or Enter or Space, it waits for the new one. Always 36 high, times the scale.</summary>
class KeyChip : GlowButton
{
    public bool Waiting, Taken;
    /// <summary>What gets the key while it waits.</summary>
    public Action<Keys> Pressed;

    public void Set(string what, string key, bool waiting, bool taken)
    {
        if (Text == key && Waiting == waiting && Taken == taken && AccessibleName != null) return;
        Text = key; Waiting = waiting; Taken = taken;
        AccessibleName = what + " Key: " + (waiting ? "press the new key, or Esc to keep " + key : key + (taken ? ", used by another program" : ""));
        Invalidate();
    }

    /// <summary>Every key comes here first, also Tab, Enter and F10. The key that is still held down from before does not count.</summary>
    protected override bool ProcessCmdKey(ref Message m, Keys key)
    {
        if (!Waiting) return base.ProcessCmdKey(ref m, key);
        if (((long)m.LParam >> 30 & 1) == 0) Pressed(key);
        return true;
    }
    /// <summary>Letting go of Alt would open the menu of the window.</summary>
    protected override void WndProc(ref Message m) { if (!Waiting || m.Msg != 0x105) base.WndProc(ref m); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back);
        float k = Height / 36f; Color glow = Waiting ? Ink.Gold : Taken ? Ink.Warn : Ink.Jade;
        using (GraphicsPath p = Ink.Cut(new RectangleF(1.5f * k, 1.5f * k, Width - 3 * k, Height - 3 * k), 8 * k))
        using (SolidBrush f = new SolidBrush(Ink.Panel)) using (SolidBrush on = new SolidBrush(Ink.Fade(glow, Waiting ? .2 : over ? .1 : 0)))
        using (Pen l = new Pen(Waiting || Taken || Focused ? glow : over ? Ink.Dim : Ink.Line, (Waiting || Focused ? 2 : 1.2f) * k))
        {
            g.FillPath(f, p); g.FillPath(on, p); g.DrawPath(l, p);
        }
        string big = Waiting ? "PRESS A KEY" : Text.ToUpperInvariant(), hint = Waiting ? "ESC" : Taken ? "TAKEN" : "CHANGE";
        // A long name needs the whole chip, and smaller letters.
        bool all = big.Length > 11;
        float size = !all ? 15 : big.Length < 18 ? 14 : big.Length < 25 ? 11.5f : 10.5f;
        using (Font f = Ink.Font(size * k, true)) Ink.Spaced(g, big, f, Waiting ? Ink.Gold : Ink.Text, 13 * k, (Height - f.Height) / 2f + k, (all ? .2f : 1) * k, 0);
        if (!all) using (Font f = Ink.Font(10.5f * k)) Ink.Spaced(g, hint, f, Taken && !Waiting ? Ink.Warn : over || Focused ? Ink.Text : Ink.Dim, Width - 13 * k, (Height - f.Height) / 2f + k, .8f * k, 1);
    }
}

/// <summary>The name of a page. The open page is underlined. Always 30 high, times the scale.</summary>
class TabButton : GlowButton
{
    bool lit, wrong;
    int number;
    public TabButton() { AccessibleRole = AccessibleRole.PageTab; }
    /// <summary>`number`: a count next to the name, 0 for none. `wrong`: something on this page needs a look.</summary>
    public void Set(bool lit, int number, bool wrong)
    {
        if (this.lit == lit && this.number == number && this.wrong == wrong && AccessibleName != null) return;
        this.lit = lit; this.number = number; this.wrong = wrong;
        AccessibleName = Text + " Page" + (number > 0 ? ", " + number : "") + (lit ? ", open" : "") + (wrong ? ", needs a look" : "");
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back);
        float k = Height / 30f; Color c = wrong ? Ink.Warn : lit ? Glow : Ink.Dim;
        if (over || Focused) using (SolidBrush b = new SolidBrush(Ink.Panel)) g.FillRectangle(b, ClientRectangle);
        using (Pen p = new Pen(lit || Focused ? c : Ink.Line, (lit ? 2.5f : 1.2f) * k)) g.DrawLine(p, 0, Height - 1.5f * k, Width, Height - 1.5f * k);
        using (Font f = Ink.Font(13 * k, true)) Ink.Spaced(g, Text.ToUpperInvariant() + (number > 0 ? "  " + number : ""), f, wrong ? c : lit || over ? Ink.Text : Ink.Dim, Width / 2f, (Height - f.Height) / 2f, 1.6f * k, .5f);
    }
}

/// <summary>What the light of a mode says.</summary>
enum Light { Off, On, Look }

/// <summary>One of the two large tabs at the top. Its light also shows what the mode does while the other one is open. Always 34 high, times the scale.</summary>
class ModeTab : GlowButton
{
    bool lit, bright;
    Light light;
    public Light Light { get { return light; } }
    public ModeTab() { AccessibleRole = AccessibleRole.PageTab; }
    /// <summary>`words`: what the mode does now, for a screen reader. `bright`: the light beats, and this is the bright half.</summary>
    public void Set(bool lit, Light light, bool bright, string words)
    {
        string name = Text + ", " + words + (lit ? ", open" : "");
        if (AccessibleName != name) AccessibleName = name;
        if (this.lit == lit && this.light == light && this.bright == bright) return;
        this.lit = lit; this.light = light; this.bright = bright;
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back);
        float k = Height / 34f, x = 20 * k, y = Height / 2f; Color c = light == Light.Look ? Ink.Bad : Glow;
        using (GraphicsPath p = Ink.Cut(new RectangleF(1.5f * k, 1.5f * k, Width - 3 * k, Height - 3 * k), 8 * k))
        using (SolidBrush f = new SolidBrush(Ink.Panel)) using (SolidBrush on = new SolidBrush(Ink.Fade(Glow, lit ? .16 : over ? .07 : 0)))
        using (Pen l = new Pen(lit ? Ink.Fade(Glow, Focused ? 1 : .7) : over || Focused ? Ink.Dim : Ink.Line, (Focused ? 2 : 1.2f) * k)) { g.FillPath(f, p); g.FillPath(on, p); g.DrawPath(l, p); }
        if (light == Light.Off) using (Pen p = new Pen(Ink.Dim, 1.4f * k)) g.DrawEllipse(p, x - 4 * k, y - 4 * k, 8 * k, 8 * k);
        else
        {
            float r = (light == Light.Look && bright ? 10 : 8) * k;
            using (SolidBrush halo = new SolidBrush(Ink.Fade(c, bright ? .3 : .1))) g.FillEllipse(halo, x - r, y - r, 2 * r, 2 * r);
            using (SolidBrush b = new SolidBrush(Ink.Fade(c, bright ? 1 : .45))) g.FillEllipse(b, x - 4.5f * k, y - 4.5f * k, 9 * k, 9 * k);
        }
        using (Font f = Ink.Font(14 * k, true)) Ink.Spaced(g, Text.ToUpperInvariant(), f, lit || over ? Ink.Text : Ink.Dim, (Width + 18 * k) / 2f, (Height - f.Height) / 2f + k, 1.8f * k, .5f);
    }
}

/// <summary>An on and off switch in a box, with a few words in it. Always 36 high, times the scale.</summary>
class Toggle : CheckBox
{
    Color glow = Ink.Jade;
    string words = "";
    public Color Glow { get { return glow; } set { if (glow != value) { glow = value; Invalidate(); } } }
    /// <summary>A few words more, at the right end.</summary>
    public string Words { get { return words; } set { if (words != value) { words = value; Invalidate(); } } }
    public Toggle()
    {
        AutoSize = false; Cursor = Cursors.Hand; BackColor = Ink.Back;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back);
        float k = Height / 36f, y = Height / 2f, x = Checked ? 38 * k : 18 * k;
        using (GraphicsPath p = Ink.Cut(new RectangleF(1.5f * k, 1.5f * k, Width - 3 * k, Height - 3 * k), 8 * k)) using (SolidBrush f = new SolidBrush(Ink.Panel)) using (Pen l = new Pen(Focused ? glow : Ink.Line, (Focused ? 2 : 1.2f) * k)) { g.FillPath(f, p); g.DrawPath(l, p); }
        using (Pen back = new Pen(Checked ? Ink.Fade(glow, .45) : Ink.Line, 12 * k) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(back, 18 * k, y, 38 * k, y);
        using (SolidBrush b = new SolidBrush(Checked ? glow : Ink.Dim)) g.FillPolygon(b, new[] { new PointF(x, y - 9 * k), new PointF(x + 9 * k, y), new PointF(x, y + 9 * k), new PointF(x - 9 * k, y) });
        using (Font f = Ink.Font(13 * k, true)) Ink.Spaced(g, Text.ToUpperInvariant(), f, Checked ? Ink.Text : Ink.Dim, 58 * k, y - f.Height / 2f + k, .8f * k, 0);
        if (words != "") using (Font f = Ink.Font(12 * k)) Ink.Spaced(g, words, f, Ink.Dim, Width - 11 * k, y - f.Height / 2f + k, .4f * k, 1);
    }
}

/// <summary>Chooses a number, with the mouse or with the arrow keys. Always 36 high, times the scale.</summary>
class Slider : Control
{
    readonly int least, most, step;
    readonly string unit;
    int number;
    Color glow = Ink.Qi;
    public Slider(int least, int most, int step, string unit)
    {
        this.least = number = least; this.most = most; this.step = step; this.unit = unit;
        TabStop = true; Cursor = Cursors.Hand; BackColor = Ink.Back; AccessibleRole = AccessibleRole.Slider;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
    }
    /// <summary>`Moved`: at every change. `Chosen`: when the user has finished, so that it is saved once and not at every step.</summary>
    public event Action Moved, Chosen;
    public Color Glow { get { return glow; } set { if (glow != value) { glow = value; Invalidate(); } } }
    public int Number
    {
        get { return number; }
        set { int n = Math.Max(least, Math.Min(most, value)); if (n == number) return; number = n; Invalidate(); if (Moved != null) Moved(); }
    }
    float Unit { get { return Height / 36f; } }
    float From { get { return 9 * Unit; } }
    float Long { get { return Width - 76 * Unit; } }
    void Go(int x) { Number = (int)Math.Round((least + (most - least) * (x - From) / Long) / step) * step; }
    void Done() { if (Chosen != null) Chosen(); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { Focus(); Go(e.X); } base.OnMouseDown(e); }
    protected override void OnMouseMove(MouseEventArgs e) { if (e.Button == MouseButtons.Left) Go(e.X); base.OnMouseMove(e); }
    protected override void OnMouseUp(MouseEventArgs e) { Done(); base.OnMouseUp(e); }
    protected override bool IsInputKey(Keys key) { return key >= Keys.Left && key <= Keys.Down || base.IsInputKey(key); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        int way = e.KeyCode == Keys.Left || e.KeyCode == Keys.Down ? -1 : e.KeyCode == Keys.Right || e.KeyCode == Keys.Up ? 1 : 0;
        if (way != 0) { Number += way * step; Done(); }
        base.OnKeyDown(e);
    }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override AccessibleObject CreateAccessibilityInstance() { return new Spoken(this); }
    class Spoken : ControlAccessibleObject
    {
        readonly Slider s;
        public Spoken(Slider s) : base(s) { this.s = s; }
        public override string Value { get { return s.number + s.unit; } set { } }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back);
        float k = Unit, y = Height / 2f, x = From + Long * (number - least) / (most - least); Color c = Enabled ? glow : Ink.Dim;
        using (Pen back = new Pen(Ink.Line, 4 * k)) g.DrawLine(back, From, y, From + Long, y);
        using (Pen on = new Pen(c, 4 * k)) g.DrawLine(on, From, y, x, y);
        using (SolidBrush halo = new SolidBrush(Ink.Fade(c, Focused ? .45 : .2))) g.FillEllipse(halo, x - 9 * k, y - 9 * k, 18 * k, 18 * k);
        using (SolidBrush dot = new SolidBrush(Enabled ? Ink.Text : Ink.Dim)) g.FillPolygon(dot, new[] { new PointF(x, y - 7 * k), new PointF(x + 7 * k, y), new PointF(x, y + 7 * k), new PointF(x - 7 * k, y) });
        using (Font f = Ink.Font(17 * k, true)) Ink.Spaced(g, number + unit, f, Enabled ? Ink.Text : Ink.Dim, Width - 2 * k, y - f.Height / 2f + k, 0, 1);
    }
}
