using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Windows.Forms;

/// <summary>The colours and the way of drawing, shared by the window and its buttons.</summary>
static class Ink
{
    public static readonly Color Back = Color.FromArgb(7, 15, 20), Panel = Color.FromArgb(16, 25, 29), Line = Color.FromArgb(35, 53, 60),
        Text = Color.FromArgb(234, 242, 238), Dim = Color.FromArgb(134, 153, 152),
        Qi = Color.FromArgb(52, 207, 255), Physique = Color.FromArgb(255, 112, 61),
        Jade = Color.FromArgb(62, 234, 170), Violet = Color.FromArgb(178, 130, 255), Gold = Color.FromArgb(248, 205, 106), Good = Color.FromArgb(140, 216, 92), Bad = Color.FromArgb(255, 62, 86), Warn = Color.FromArgb(255, 146, 72);

    public static Font Font(float size, bool bold = false) { return new Font(bold ? "Bahnschrift SemiBold" : "Bahnschrift", size, FontStyle.Regular, GraphicsUnit.Pixel); }
    public static Color Fade(Color c, double a) { return Color.FromArgb((int)Math.Max(0, Math.Min(255, 255 * a)), c); }
    /// <summary>A color between two others. 0 is the first one.</summary>
    public static Color Mix(Color a, Color b, double way) { return Color.FromArgb((int)(a.R + (b.R - a.R) * way), (int)(a.G + (b.G - a.G) * way), (int)(a.B + (b.B - a.B) * way)); }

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

    /// <summary>Where `Spaced` has to begin so that capital letters have their middle at `mid`. The line of a font has more room above the letters than below them. Windows puts letters on whole pixels, mostly upwards, so half a pixel is added.</summary>
    public static float Middle(Font f, float mid)
    {
        FontFamily own = f.FontFamily; float em = f.Size / own.GetEmHeight(f.Style);
        return mid - own.GetCellAscent(f.Style) * em + f.Size * .35f + .5f;
    }

    /// <summary>How wide `Spaced` draws it.</summary>
    public static float Wide(Graphics g, string text, Font f, float gap)
    {
        using (StringFormat s = new StringFormat(StringFormat.GenericTypographic)) { s.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces; return text.Sum(l => g.MeasureString(l.ToString(), f, PointF.Empty, s).Width) + gap * (text.Length - 1); }
    }

    /// <summary>One line of text that ends in dots when it is too long.</summary>
    public static void Dots(Graphics g, string text, float size, bool bold, Color c, RectangleF r)
    {
        using (Font f = Font(size, bold)) using (SolidBrush b = new SolidBrush(c)) using (StringFormat s = new StringFormat(StringFormat.GenericTypographic) { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap }) g.DrawString(text, f, b, new RectangleF(r.X, Middle(f, r.Y + r.Height / 2), r.Width, f.Height + 2), s);
    }

    public static void Smooth(Graphics g) { g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.PixelOffsetMode = PixelOffsetMode.HighQuality; }
}

/// <summary>What a button of the small window shows instead of its word.</summary>
enum Sign { None, Play, Dot, Stop }

/// <summary>A button with cut corners that lights up. It is always 44 high, times the scale of the window, or 34 with a sign.</summary>
class GlowButton : Button
{
    Color glow = Ink.Jade;
    public Color Glow { get { return glow; } set { if (glow != value) { Soft(); glow = value; Invalidate(); } } }
    public bool Strong;
    /// <summary>The hotkey that does the same, in small letters, or "".</summary>
    public string Key { get { return key; } set { if (key != value) { key = value; Invalidate(); } } }
    string key = "";
    /// <summary>A sign instead of the word.</summary>
    public Sign Sign { get { return sign; } set { if (sign != value) { sign = value; Invalidate(); } } }
    Sign sign;
    protected bool over, down;
    readonly Melt melt;
    /// <summary>Call this just before the look changes, and it melts into the new one.</summary>
    public void Soft() { if (melt != null) melt.From(); }
    public override string Text { get { return base.Text; } set { if (base.Text != value) { Soft(); base.Text = value; } } }
    public GlowButton()
    {
        melt = new Melt(this);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        FlatStyle = FlatStyle.Flat; BackColor = Ink.Back; Cursor = Cursors.Hand;
    }
    protected override void OnMouseEnter(EventArgs e) { Soft(); over = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { Soft(); over = down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { Soft(); down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void Dispose(bool all) { if (all) melt.Dispose(); base.Dispose(all); }
    protected sealed override void OnPaint(PaintEventArgs e) { GraphicsState s = e.Graphics.Save(); Draw(e); e.Graphics.Restore(s); melt.Over(e.Graphics); }
    /// <summary>How it looks now.</summary>
    protected virtual void Draw(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back);
        float k = Height / (sign == Sign.None ? 44f : 34f); Color glow = Enabled ? Glow : Ink.Dim;
        using (GraphicsPath p = Ink.Cut(new RectangleF(1.5f * k, 1.5f * k, Width - 3 * k, Height - 3 * k), (sign == Sign.None ? 10 : 7) * k))
        using (LinearGradientBrush fill = new LinearGradientBrush(ClientRectangle, Ink.Fade(glow, Strong ? (down ? .55 : over ? .95 : .82) : over ? .22 : .07), Ink.Fade(glow, Strong ? (over ? .7 : .5) : .03), 20f))
        using (Pen line = new Pen(Ink.Fade(glow, !Enabled ? .25 : over || Focused ? 1 : .55), (Focused ? 2 : 1.2f) * k))
        {
            g.FillPath(fill, p); g.DrawPath(line, p);
        }
        Color word = !Enabled ? Ink.Fade(Ink.Dim, .6) : Strong && Glow != Ink.Bad ? Color.FromArgb(6, 12, 10) : Ink.Text, small = Ink.Fade(word, !Enabled ? .4 : Strong ? .85 : .6);
        if (sign != Sign.None)
        {
            float x = Width / 2f, y = Height / 2f;
            using (SolidBrush b = new SolidBrush(sign == Sign.Dot && Enabled && !Strong ? Ink.Bad : word))
                if (sign == Sign.Play) g.FillPolygon(b, new[] { new PointF(x - 4.5f * k, y - 6.5f * k), new PointF(x + 7 * k, y), new PointF(x - 4.5f * k, y + 6.5f * k) });
                else if (sign == Sign.Dot) g.FillEllipse(b, x - 5.5f * k, y - 5.5f * k, 11 * k, 11 * k);
                else g.FillRectangle(b, x - 5 * k, y - 5 * k, 10 * k, 10 * k);
            return;
        }
        string name = Text.ToUpperInvariant(), hot = Key.ToUpperInvariant();
        using (Font f = Ink.Font(15 * k, true)) using (Font s = Ink.Font(12 * k, true))
        {
            float wide = Ink.Wide(g, name, f, 2 * k), more = hot == "" ? 0 : Ink.Wide(g, hot, s, .6f * k), gap = 9 * k; bool beside = wide + gap + more < Width - 20 * k;
            // A long key stands below the word.
            float x = (Width - wide - (more > 0 && beside ? gap + more : 0)) / 2, y = Ink.Middle(f, Height / 2f - (more > 0 && !beside ? 8 * k : 0));
            Ink.Spaced(g, name, f, word, x, y, 2 * k, 0);
            if (more > 0 && beside) Ink.Spaced(g, hot, s, small, x + wide + gap, y + (f.Height - s.Height) * .72f, .6f * k, 0); else if (more > 0) Ink.Spaced(g, hot, s, small, Width / 2f, y + f.Height - k, .3f * k, .5f);
        }
    }
}

/// <summary>A small button with quiet letters, for something on the side. Always 26 high, times the scale.</summary>
class SmallButton : GlowButton
{
    protected override void Draw(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(BackColor);
        float k = Height / 26f;
        using (GraphicsPath p = Ink.Cut(new RectangleF(1.5f * k, 1.5f * k, Width - 3 * k, Height - 3 * k), 6 * k)) using (SolidBrush f = new SolidBrush(Ink.Fade(Glow, over && Enabled ? .18 : 0)))
        using (Pen l = new Pen(!Enabled ? Ink.Line : Focused || over ? Glow : Ink.Fade(Glow, .4), (Focused ? 1.8f : 1.1f) * k)) { g.FillPath(f, p); g.DrawPath(l, p); }
        using (Font f = Ink.Font(12 * k, true)) Ink.Spaced(g, Text.ToUpperInvariant(), f, !Enabled ? Ink.Fade(Ink.Dim, .6) : over || Focused ? Ink.Text : Ink.Dim, Width / 2f, Ink.Middle(f, Height / 2f), k, .5f);
    }
}

/// <summary>The ring at the left end of the small window. The window draws it, because it knows what to show.</summary>
class RingButton : GlowButton
{
    public Action<Graphics> Picture;
    /// <summary>The mouse or the keyboard is on it.</summary>
    public bool Lit { get { return over || Focused; } }
    protected override void Draw(PaintEventArgs e) { Picture(e.Graphics); }
}

/// <summary>One of the signs at the top right: settings, pin, small window, minimize, close. Always 32 high, times the scale.</summary>
class BarButton : GlowButton
{
    int kind;
    public int Kind { set { if (kind != value) { kind = value; Invalidate(); } } }
    /// <summary>The pin: bright and upright. The gear: its page is open.</summary>
    public bool Lit;
    public BarButton(int kind) { this.kind = kind; }
    protected override void Draw(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back);
        float k = Height / 32f; g.ScaleTransform(k, k);
        if (over || Focused) using (SolidBrush b = new SolidBrush(kind == 2 && over ? Ink.Fade(Ink.Bad, .8) : Ink.Line)) g.FillRectangle(b, 0, 0, Width / k, 32);
        g.TranslateTransform(Width / k / 2, 16);
        Color c = kind == 1 || kind == 2 ? Ink.Text : Lit ? Glow : over ? Ink.Text : Ink.Dim;
        using (SolidBrush b = new SolidBrush(c)) using (Pen p = new Pen(c, 1.5f))
            if (kind == 1) g.DrawLine(p, -6, 1, 6, 1);
            else if (kind == 2) { g.DrawLine(p, -6, -6, 6, 6); g.DrawLine(p, 6, -6, -6, 6); }
            else if (kind > 3) foreach (int n in new[] { 1, -1 })
            {
                // Two arrows on one slanted line: to the middle, or away from it.
                float tip = kind == 4 ? 2 * n : 6.5f * n, tail = kind == 4 ? 7 * n : 2 * n, back = kind == 4 ? 4.5f * n : -4.5f * n;
                g.DrawLine(p, tail, -tail, tip, -tip); g.DrawLines(p, new[] { new PointF(tip, -tip - back), new PointF(tip, -tip), new PointF(tip + back, -tip) });
            }
            else if (kind == 3) using (GraphicsPath wheel = new GraphicsPath(FillMode.Alternate))
            {
                // Eight teeth. The hole shows what is behind.
                PointF[] edge = new PointF[32]; double[] at = { -.27, -.17, .17, .27 };
                for (int n = 0; n < 32; n++) { double a = (n / 4 + at[n % 4]) * Math.PI / 4, r = n % 4 == 1 || n % 4 == 2 ? 8 : 5.8; edge[n] = new PointF((float)(r * Math.Cos(a)), (float)(r * Math.Sin(a))); }
                wheel.AddPolygon(edge); wheel.AddEllipse(-2.7f, -2.7f, 5.4f, 5.4f); g.FillPath(b, wheel);
            }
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
    bool over, lit;
    readonly Melt melt;
    public Choice()
    {
        melt = new Melt(this, (s, e) => OnPaint(e));
        AutoSize = false; Cursor = Cursors.Hand; BackColor = Ink.Back;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }
    protected override void OnMouseEnter(EventArgs e) { melt.From(); over = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { melt.From(); over = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnCheckedChanged(EventArgs e) { melt.From(); lit = Checked; Invalidate(); base.OnCheckedChanged(e); }
    protected override void Dispose(bool all) { if (all) melt.Dispose(); base.Dispose(all); }
    protected override void OnPaint(PaintEventArgs e) { GraphicsState s = e.Graphics.Save(); Draw(e); e.Graphics.Restore(s); melt.Over(e.Graphics); }
    void Draw(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back);
        float k = Height / 38f, y = Height / 2f, x = 21 * k, d = 7 * k;
        using (GraphicsPath p = Ink.Cut(new RectangleF(1.5f * k, 1.5f * k, Width - 3 * k, Height - 3 * k), 8 * k))
        using (SolidBrush f = new SolidBrush(Ink.Panel)) using (SolidBrush on = new SolidBrush(Ink.Fade(Ink.Jade, .13)))
        using (Pen l = new Pen(lit ? Ink.Fade(Ink.Jade, Focused ? 1 : .6) : over || Focused ? Ink.Dim : Ink.Line, (Focused ? 2 : 1.2f) * k))
        {
            g.FillPath(f, p); if (lit) g.FillPath(on, p); g.DrawPath(l, p);
        }
        PointF[] mark = { new PointF(x, y - d), new PointF(x + d, y), new PointF(x, y + d), new PointF(x - d, y) };
        if (lit) using (SolidBrush b = new SolidBrush(Ink.Jade)) g.FillPolygon(b, mark); else using (Pen p = new Pen(Ink.Dim, 1.4f * k)) g.DrawPolygon(p, mark);
        using (Font f = Ink.Font(14 * k, true)) Ink.Spaced(g, Text.ToUpperInvariant(), f, lit || over ? Ink.Text : Ink.Dim, 38 * k, Ink.Middle(f, y), k, 0);
    }
}

/// <summary>A choice of its own, next to others: a box with a mark that is on or off. A small one belongs to a larger one above it. Always 30 high, times the scale, or 22 when it is small.</summary>
class Option : CheckBox
{
    /// <summary>One of the small ones.</summary>
    public bool Little;
    Color glow = Ink.Jade;
    bool over, lit, quiet;
    double shown = 1;
    readonly Melt melt;
    public Color Glow { get { return glow; } set { if (glow != value) { melt.From(); glow = value; Invalidate(); } } }
    /// <summary>What it belongs to is off, so it shines less. It can still be changed.</summary>
    public bool Quiet { get { return quiet; } set { if (quiet != value) { melt.From(); quiet = value; Invalidate(); } } }
    /// <summary>How much of it is there, from 0 to 1. It comes from above.</summary>
    public double Shown { get { return shown; } set { if (shown != value) { shown = value; Invalidate(); } } }
    public Option()
    {
        melt = new Melt(this, (s, e) => OnPaint(e));
        AutoSize = false; Cursor = Cursors.Hand; BackColor = Ink.Back;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }
    protected override void OnMouseEnter(EventArgs e) { melt.From(); over = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { melt.From(); over = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnCheckedChanged(EventArgs e) { melt.From(); lit = Checked; Invalidate(); base.OnCheckedChanged(e); }
    protected override void Dispose(bool all) { if (all) melt.Dispose(); base.Dispose(all); }
    protected override void OnPaint(PaintEventArgs e) { GraphicsState s = e.Graphics.Save(); Draw(e.Graphics); e.Graphics.Restore(s); if (shown >= 1) melt.Over(e.Graphics); }
    float K { get { return Height / (Little ? 22f : 30f); } }
    float From { get { return (Little ? 21 : 31) * K; } }
    float Gap { get { return (Little ? .3f : .25f) * K; } }
    Font Letters() { return Ink.Font((Little ? 11 : 12) * K, true); }
    /// <summary>What is left between the name and the edge.</summary>
    internal float Room { get { using (Graphics g = CreateGraphics()) using (Font f = Letters()) return Width - From - Ink.Wide(g, Text.ToUpperInvariant(), f, Gap) - Info.Room(this); } }
    Color Seen(Color c, double a) { return Ink.Fade(c, a * shown); }
    void Draw(Graphics g)
    {
        Ink.Smooth(g); g.Clear(Ink.Back); if (shown <= 0) return;
        float k = K, y = Height / 2f, x = (Little ? 12 : 17) * k, d = (Little ? 4 : 6) * k;
        if (shown < 1) g.TranslateTransform(0, (float)((shown - 1) * 10 * k));
        Color light = quiet ? Ink.Mix(Ink.Dim, glow, .3) : glow;
        using (GraphicsPath p = Ink.Cut(new RectangleF(1.5f * k, 1.5f * k, Width - 3 * k, Height - 3 * k), (Little ? 5 : 7) * k))
        using (SolidBrush f = new SolidBrush(Seen(Ink.Panel, 1))) using (SolidBrush on = new SolidBrush(Seen(light, quiet ? .06 : .13)))
        using (Pen l = new Pen(lit ? Seen(light, Focused ? 1 : quiet ? .4 : .6) : Seen(over || Focused ? Ink.Dim : Ink.Line, 1), (Focused ? 2 : 1.2f) * k))
        {
            g.FillPath(f, p); if (lit) g.FillPath(on, p); g.DrawPath(l, p);
        }
        PointF[] mark = { new PointF(x, y - d), new PointF(x + d, y), new PointF(x, y + d), new PointF(x - d, y) };
        if (lit) using (SolidBrush b = new SolidBrush(Seen(light, 1))) g.FillPolygon(b, mark); else using (Pen p = new Pen(Seen(Ink.Dim, 1), (Little ? 1.2f : 1.4f) * k)) g.DrawPolygon(p, mark);
        using (Font f = Letters()) Ink.Spaced(g, Text.ToUpperInvariant(), f, Seen(over || lit && !quiet ? Ink.Text : lit ? Ink.Mix(Ink.Dim, Ink.Text, .45) : Ink.Dim, 1), From, Ink.Middle(f, y), Gap, 0);
    }
}

/// <summary>One line of small signs: the four boosts, and how long the pill still works. It is always 24 high, times the scale.</summary>
class Lamps : Control
{
    internal static readonly string[] Names = { "Server 2x", "Blessing", "Mandate", "Territory" };
    readonly Melt melt; bool?[] on = new bool?[4]; string pill = ""; Color glow = Ink.Qi;
    public Lamps()
    {
        melt = new Melt(this, (s, e) => OnPaint(e)); TabStop = false; AccessibleRole = AccessibleRole.StaticText;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); SetStyle(ControlStyles.Selectable, false);
        Set(new bool?[4], "", Ink.Qi);
    }
    /// <summary>`on`: null for not known. `pill`: such as "3:12", or "" for none.</summary>
    public void Set(bool?[] on, string pill, Color glow)
    {
        string name = string.Join(", ", Names.Select((n, i) => n + (on[i] == null ? " not known" : on[i].Value ? " on" : " missing"))) + ", " + (pill == "" ? "no pill" : "pill " + pill + " left"); if (name == AccessibleName && glow == this.glow) return;
        // Only the time changed: then nothing has to melt.
        if (!on.SequenceEqual(this.on) || (pill == "") != (this.pill == "")) melt.From();
        this.on = (bool?[])on.Clone(); this.pill = pill; this.glow = glow; AccessibleName = name; Invalidate();
    }
    protected override void Dispose(bool all) { if (all) melt.Dispose(); base.Dispose(all); }
    string[] Words { get { return Names.Concat(new[] { pill == "" ? "No Pill" : "Pill " + pill }).Select(s => s.ToUpperInvariant()).ToArray(); } }
    const float Mark = 13;
    /// <summary>What is left between two of them.</summary>
    internal float Gap { get { float k = Height / 24f; using (Graphics g = CreateGraphics()) using (Font f = Ink.Font(11 * k, true)) return (Width - Info.Room(this) - 2 * k - Words.Sum(s => Mark * k + Ink.Wide(g, s, f, .2f * k))) / 4; } }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; GraphicsState was = g.Save(); Ink.Smooth(g); g.Clear(Ink.Back); float k = Height / 24f, x = 0, y = Height / 2f, gap = Gap, d = 3.6f * k; string[] words = Words;
        using (Font f = Ink.Font(11 * k, true)) for (int n = 0; n < 5; n++)
        {
            bool lit = n < 4 ? on[n] == true : pill != "", miss = n < 4 && on[n] == false; Color c = lit ? n < 4 ? glow : Ink.Gold : miss ? Ink.Warn : Ink.Dim; float m = x + 5 * k;
            PointF[] mark = { new PointF(m, y - d), new PointF(m + d, y), new PointF(m, y + d), new PointF(m - d, y) };
            if (lit) { using (SolidBrush b = new SolidBrush(Ink.Fade(c, .22))) g.FillEllipse(b, m - 1.6f * d, y - 1.6f * d, 3.2f * d, 3.2f * d); using (SolidBrush b = new SolidBrush(c)) g.FillPolygon(b, mark); } else using (Pen p = new Pen(miss ? c : Ink.Fade(c, .7), 1.2f * k)) g.DrawPolygon(p, mark);
            Ink.Spaced(g, words[n], f, lit ? Ink.Text : miss ? Ink.Mix(Ink.Dim, c, .75) : Ink.Dim, x + Mark * k, Ink.Middle(f, y), .2f * k, 0); x += Mark * k + Ink.Wide(g, words[n], f, .2f * k) + gap;
        }
        g.Restore(was); melt.Over(g);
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

    protected override void Draw(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back);
        float k = Height / 36f; Color glow = Waiting ? Ink.Gold : Taken ? Ink.Warn : Glow;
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
        using (Font f = Ink.Font(size * k, true)) Ink.Spaced(g, big, f, Waiting ? Ink.Gold : Ink.Text, 13 * k, Ink.Middle(f, Height / 2f), (all ? .2f : 1) * k, 0);
        if (!all) using (Font f = Ink.Font(10.5f * k)) Ink.Spaced(g, hint, f, Taken && !Waiting ? Ink.Warn : over || Focused ? Ink.Text : Ink.Dim, Width - 13 * k, Ink.Middle(f, Height / 2f), .8f * k, 1);
    }
}

/// <summary>A sign and a word in a box, which leads out of the app. Always 36 high, times the scale.</summary>
class MarkButton : GlowButton
{
    /// <summary>The sign, out of Glyph. `Lift`: the word while the mouse is on it. `Copies`: a click copies, so a small sign of that stands at the right end then.</summary>
    public string Mark = "", Lift = "";
    public bool Copies;
    string say = "";
    /// <summary>What just happened, instead of the word. "" when that is over.</summary>
    public string Say { get { return say; } set { if (say != value) { Soft(); say = value; Invalidate(); } } }
    /// <summary>A click with the mouse leaves the focus here, so the focus alone counts only for the keyboard.</summary>
    bool Lifted { get { return over || Focused && ShowFocusCues; } }
    public string Shown { get { return say != "" ? say : Lifted && Lift != "" ? Lift : Text; } }
    const float Start = 38, Letters = 13.5f;
    /// <summary>How much stays free at the right of this word.</summary>
    internal float Room(string text) { float k = Height / 36f; using (Graphics g = CreateGraphics()) using (Font f = Ink.Font(Letters * k, true)) return Width - (Copies ? 31 : 13) * k - Start * k - Ink.Wide(g, text, f, .2f * k); }
    protected override void Draw(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back); float k = Height / 36f; bool lit = Lifted, done = say == "Copied"; Color c = say == "" ? Glow : done ? Ink.Jade : Ink.Warn;
        using (GraphicsPath p = Ink.Cut(new RectangleF(1.5f * k, 1.5f * k, Width - 3 * k, Height - 3 * k), 8 * k))
        using (SolidBrush f = new SolidBrush(Ink.Panel)) using (SolidBrush on = new SolidBrush(Ink.Fade(c, lit || say != "" ? .16 : 0)))
        using (Pen l = new Pen(lit || say != "" ? c : Ink.Line, (Focused && lit ? 2 : 1.2f) * k)) { g.FillPath(f, p); g.FillPath(on, p); g.DrawPath(l, p); }
        Glyph.Mark(g, Mark, new RectangleF(12 * k, 9 * k, 18 * k, 18 * k), say != "" ? c : lit ? Ink.Text : Glow);
        using (Font f = Ink.Font(Letters * k, true)) Ink.Spaced(g, Shown, f, say != "" ? c : Ink.Text, Start * k, Ink.Middle(f, Height / 2f), .2f * k, 0);
        if (!Copies || !lit && say == "" || say != "" && !done) return;
        float x = Width - 25 * k, y = Height / 2f;
        using (Pen l = new Pen(done ? c : Ink.Text, (done ? 2 : 1.4f) * k) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            if (done) g.DrawLines(l, new[] { new PointF(x, y), new PointF(x + 4 * k, y + 4 * k), new PointF(x + 12 * k, y - 5 * k) });
            else { g.DrawLines(l, new[] { new PointF(x + 2.5f * k, y + 3 * k), new PointF(x, y + 3 * k), new PointF(x, y - 6 * k), new PointF(x + 8 * k, y - 6 * k), new PointF(x + 8 * k, y - 3.5f * k) }); g.DrawRectangle(l, x + 3 * k, y - 3 * k, 8 * k, 9 * k); }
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
        Soft(); this.lit = lit; this.number = number; this.wrong = wrong;
        AccessibleName = Text + " Page" + (number > 0 ? ", " + number : "") + (lit ? ", open" : "") + (wrong ? ", needs a look" : "");
        Invalidate();
    }
    protected override void Draw(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back);
        float k = Height / 30f; Color c = wrong ? Ink.Warn : lit ? Glow : Ink.Dim;
        if (over || Focused) using (SolidBrush b = new SolidBrush(Ink.Panel)) g.FillRectangle(b, ClientRectangle);
        using (Pen p = new Pen(lit || Focused ? c : Ink.Line, (lit ? 2.5f : 1.2f) * k)) g.DrawLine(p, 0, Height - 1.5f * k, Width, Height - 1.5f * k);
        using (Font f = Ink.Font(13 * k, true)) Ink.Spaced(g, Text.ToUpperInvariant() + (number > 0 ? "  " + number : ""), f, wrong ? c : lit || over ? Ink.Text : Ink.Dim, Width / 2f, Ink.Middle(f, Height / 2f), 1.6f * k, .5f);
    }
}

/// <summary>What the light of a mode says.</summary>
enum Light { Off, On, Look }

/// <summary>One of the three large tabs at the top. Its sign also shows what the mode does while another one is open. Always 40 high, times the scale.</summary>
class ModeTab : GlowButton
{
    /// <summary>How many signs were made since the app started, for the tests.</summary>
    internal static int Made;
    readonly Bitmap[] signs = new Bitmap[4];
    readonly int side;
    int size;
    bool lit, bright;
    Light light;
    public Light Light { get { return light; } }
    internal bool Bright { get { return bright; } }
    /// <summary>`side`: which of the three signs.</summary>
    public ModeTab(int side) { this.side = side; AccessibleRole = AccessibleRole.PageTab; }
    /// <summary>`words`: what the mode does now, for a screen reader. `bright`: the light beats, and this is the bright half.</summary>
    public void Set(bool lit, Light light, bool bright, string words)
    {
        string name = Text + ", " + words + (lit ? ", open" : "");
        if (AccessibleName != name) AccessibleName = name;
        if (this.lit == lit && this.light == light && this.bright == bright) return;
        if (this.lit != lit || this.light != light) Soft();      // but the beat of the red light stays hard
        this.lit = lit; this.light = light; this.bright = bright;
        Invalidate();
    }

    /// <summary>The sign with its glow, as high as the tab. Each one is made once and kept, because a soft glow is slow to draw.</summary>
    Bitmap Picture()
    {
        if (size != Height) { Drop(); size = Height; }
        int n = light == Light.Off ? 0 : light == Light.On ? 1 : bright ? 2 : 3;
        if (signs[n] != null) return signs[n];
        // The states differ in how bright they are too, not only in color: gray and dim, in color, and red that beats.
        float k = Height / 40f; Color c = n == 1 ? Glow : Ink.Bad;
        Color top = n == 0 ? Color.FromArgb(118, 130, 134) : n == 1 ? Ink.Mix(c, Color.White, .55) : n == 2 ? Color.White : Ink.Mix(c, Ink.Back, .12), bottom = n == 0 ? Color.FromArgb(72, 82, 87) : n == 1 ? c : n == 2 ? Ink.Mix(c, Color.White, .45) : Ink.Mix(c, Ink.Back, .4);
        Bitmap b = new Bitmap((int)Math.Round(48 * k), Height, PixelFormat.Format32bppPArgb); Made++;
        using (Graphics g = Graphics.FromImage(b))
        {
            Ink.Smooth(g);
            if (n > 0) using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(1 * k, -3 * k, 46 * k, 46 * k);
                using (PathGradientBrush halo = new PathGradientBrush(p) { CenterColor = Ink.Fade(c, n == 1 ? .32 : n == 2 ? 1 : .5), SurroundColors = new[] { Ink.Fade(c, 0) } }) g.FillPath(halo, p);
            }
            // On whole pixels, so that straight edges are sharp.
            int large = (int)Math.Round(24 * k); Glyph.Draw(g, side, new RectangleF((b.Width - large) / 2, (Height - large) / 2, large, large), top, bottom);
        }
        return signs[n] = b;
    }
    void Drop() { for (int n = 0; n < signs.Length; n++) if (signs[n] != null) { signs[n].Dispose(); signs[n] = null; } }
    protected override void Dispose(bool all) { if (all) Drop(); base.Dispose(all); }

    protected override void Draw(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back);
        float k = Height / 40f;
        using (GraphicsPath p = Ink.Cut(new RectangleF(1.5f * k, 1.5f * k, Width - 3 * k, Height - 3 * k), 8 * k))
        using (SolidBrush f = new SolidBrush(Ink.Panel)) using (SolidBrush on = new SolidBrush(Ink.Fade(Glow, lit ? .16 : over ? .07 : 0)))
        using (Pen l = new Pen(lit ? Ink.Fade(Glow, Focused ? 1 : .7) : over || Focused ? Ink.Dim : Ink.Line, (Focused ? 2 : 1.2f) * k)) { g.FillPath(f, p); g.FillPath(on, p); g.DrawPath(l, p); }
        Bitmap b = Picture(); GraphicsState was = g.Save(); g.PixelOffsetMode = PixelOffsetMode.None; g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.DrawImage(b, new Rectangle((int)Math.Round(2 * k), 0, b.Width, b.Height), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel); g.Restore(was);
        using (Font f = Ink.Font(13 * k, true)) Ink.Spaced(g, Text.ToUpperInvariant(), f, lit || over ? Ink.Text : Ink.Dim, (Width + 33 * k) / 2f, Ink.Middle(f, Height / 2f), 1.1f * k, .5f);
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
    /// <summary>Where the knob is: 0 for off, 1 for on. It slides.</summary>
    internal double At { get; private set; }
    double from, since;
    bool runs;
    protected override void OnCheckedChanged(EventArgs e)
    {
        from = At; since = Glide.Clock();
        if (!Glide.May(this)) At = Checked ? 1 : 0; else if (!runs) { runs = true; Glide.Run(Step); }
        Invalidate(); base.OnCheckedChanged(e);
    }
    /// <summary>The color between off and on.</summary>
    Color Blend(Color off, Color on) { return At <= 0 ? off : At >= 1 ? on : Color.FromArgb((int)(off.A + (on.A - off.A) * At), (int)(off.R + (on.R - off.R) * At), (int)(off.G + (on.G - off.G) * At), (int)(off.B + (on.B - off.B) * At)); }
    bool Step()
    {
        double t = !IsDisposed && Glide.May(this) ? (Glide.Clock() - since) / Melt.Time : 1; At = from + ((Checked ? 1 : 0) - from) * Glide.Ease(t);
        if (!IsDisposed) Invalidate();
        return runs = t < 1;
    }
    /// <summary>What is left between the name and the words at the right end, or the edge.</summary>
    internal float Room { get { float k = Height / 36f; using (Graphics g = CreateGraphics()) using (Font f = Ink.Font(13 * k, true)) using (Font f2 = Ink.Font(12 * k)) return Width - 69 * k - Ink.Wide(g, Text.ToUpperInvariant(), f, .8f * k) - (words == "" ? 0 : Ink.Wide(g, words, f2, .4f * k)) - Right; } }
    /// <summary>What the "i" takes at the right end.</summary>
    float Right { get { return Math.Max(0, Info.Room(this) - 5 * Height / 36f); } }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back);
        float k = Height / 36f, y = Height / 2f, x = (float)(18 + 20 * At) * k;
        using (GraphicsPath p = Ink.Cut(new RectangleF(1.5f * k, 1.5f * k, Width - 3 * k, Height - 3 * k), 8 * k)) using (SolidBrush f = new SolidBrush(Ink.Panel)) using (Pen l = new Pen(Focused ? glow : Ink.Line, (Focused ? 2 : 1.2f) * k)) { g.FillPath(f, p); g.DrawPath(l, p); }
        using (Pen back = new Pen(Enabled ? Blend(Ink.Line, Ink.Fade(glow, .45)) : Ink.Fade(Ink.Line, .5), 12 * k) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(back, 18 * k, y, 38 * k, y);
        using (SolidBrush b = new SolidBrush(!Enabled ? Ink.Line : Blend(Ink.Dim, glow))) g.FillPolygon(b, new[] { new PointF(x, y - 9 * k), new PointF(x + 9 * k, y), new PointF(x, y + 9 * k), new PointF(x - 9 * k, y) });
        using (Font f = Ink.Font(13 * k, true)) Ink.Spaced(g, Text.ToUpperInvariant(), f, Enabled ? Blend(Ink.Dim, Ink.Text) : Ink.Dim, 58 * k, Ink.Middle(f, y), .8f * k, 0);
        if (words != "") using (Font f = Ink.Font(12 * k)) Ink.Spaced(g, words, f, Ink.Dim, Width - 11 * k - Right, Ink.Middle(f, y), .4f * k, 1);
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
    /// <summary>The number in words, for a slider whose number stands somewhere else. Then its line is as long as it is wide.</summary>
    public Func<int, string> Words;
    public string Said { get { return Words == null ? number + unit : Words(number); } }
    public Color Glow { get { return glow; } set { if (glow != value) { glow = value; Invalidate(); } } }
    public int Number
    {
        get { return number; }
        set { int n = Math.Max(least, Math.Min(most, value)); if (n == number) return; number = n; Invalidate(); if (Moved != null) Moved(); }
    }
    float Unit { get { return Height / 36f; } }
    float From { get { return 9 * Unit; } }
    float Long { get { return Width - (Words == null ? 76 : 18) * Unit; } }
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
        public override string Value { get { return s.Said; } set { } }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back);
        float k = Unit, y = Height / 2f, x = From + Long * (number - least) / (most - least); Color c = Enabled ? glow : Ink.Dim;
        using (Pen back = new Pen(Ink.Line, 4 * k)) g.DrawLine(back, k, y, From + Long + 8 * k, y);       // as wide as the words above it
        using (Pen on = new Pen(c, 4 * k)) g.DrawLine(on, k, y, x, y);
        using (SolidBrush halo = new SolidBrush(Ink.Fade(c, Focused ? .45 : .2))) g.FillEllipse(halo, x - 9 * k, y - 9 * k, 18 * k, 18 * k);
        using (SolidBrush dot = new SolidBrush(Enabled ? Ink.Text : Ink.Dim)) g.FillPolygon(dot, new[] { new PointF(x, y - 7 * k), new PointF(x + 7 * k, y), new PointF(x, y + 7 * k), new PointF(x - 7 * k, y) });
        if (Words == null) using (Font f = Ink.Font(14 * k, true)) Ink.Spaced(g, number + unit, f, Enabled ? Ink.Text : Ink.Dim, Width - 2 * k, Ink.Middle(f, y), 0, 1);
    }
}

/// <summary>One line of the log.</summary>
class Entry
{
    public DateTime At;
    public LogKind Kind;
    /// <summary>`Word`: what it is about, for example "Perfect" or "Pill".</summary>
    public string Word, Text;
    /// <summary>The text in as many rows as it needs, or null when that is not known yet.</summary>
    public string[] Rows;
    public override string ToString() { return At.ToString("HH:mm:ss") + "  " + Word.PadRight(9) + Text; }
}

/// <summary>The newest lines of the log, the last one at the bottom. The mouse wheel and the arrow keys look back. Always 102 high, times the scale.</summary>
class LogView : Control
{
    /// <summary>So many lines are kept, and so many rows are seen.</summary>
    public const int Most = 500, Page = 7;
    public readonly List<Entry> Lines = new List<Entry>();
    /// <summary>How many of the newest lines lie below the ones that are seen. 0: it stays at the end.</summary>
    public int Back { get; private set; }
    /// <summary>A line came since it was drawn last. The window decides when to draw, because nobody may see it.</summary>
    public bool Old { get; private set; }
    string empty = "";
    /// <summary>What it says without lines.</summary>
    public string Empty { get { return empty; } set { if (empty != value) { empty = value; Invalidate(); } } }
    int wheel;

    public LogView()
    {
        TabStop = true; BackColor = Ink.Back; AccessibleRole = AccessibleRole.List;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
    }
    public void Add(Entry e)
    {
        Lines.Add(e); if (Lines.Count > Most) Lines.RemoveAt(0);
        // Who reads something older keeps it before the eyes.
        if (Back > 0) Back++;
        Old = true;
    }
    /// <summary>Looks this many lines further back, or forward again.</summary>
    public void Roll(int lines)
    {
        int to; using (Graphics g = CreateGraphics()) to = Math.Max(0, Math.Min(Limit(g), Back + lines));
        if (to != Back) { Back = to; Invalidate(); }
    }
    /// <summary>One step of the wheel is 120. A touchpad sends smaller ones.</summary>
    public void Wheel(int delta) { wheel += delta; int lines = wheel / 40; wheel -= lines * 40; if (lines != 0) Roll(lines); }

    float Unit { get { return Height / 102f; } }
    /// <summary>With the oldest line at the top, the page is still full.</summary>
    int Limit(Graphics g) { int n = 0; for (int rows = 0; n < Lines.Count && rows < Page; n++) rows += Rows(g, Lines[n]).Length; return Lines.Count - n; }
    string[] Rows(Graphics g, Entry e)
    {
        if (e.Rows != null) return e.Rows;
        List<string> all = new List<string>(); string row = "";
        using (Font f = Ink.Font(12 * Unit))
            foreach (string word in e.Text.Replace('\r', ' ').Replace('\n', ' ').Split(' '))
            {
                string more = row == "" ? word : row + " " + word;
                if (row != "" && g.MeasureString(more, f, PointF.Empty, StringFormat.GenericTypographic).Width > Width - 102 * Unit) { all.Add(row); more = word; }
                row = more;
            }
        all.Add(row);
        return e.Rows = all.ToArray();
    }
    protected override void OnResize(EventArgs e) { foreach (Entry n in Lines) n.Rows = null; Invalidate(); base.OnResize(e); }
    protected override bool IsInputKey(Keys key) { return key >= Keys.PageUp && key <= Keys.Down || base.IsInputKey(key); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        int way = e.KeyCode == Keys.Up ? 1 : e.KeyCode == Keys.Down ? -1 : e.KeyCode == Keys.PageUp ? Page - 1 : e.KeyCode == Keys.PageDown ? 1 - Page : e.KeyCode == Keys.Home ? Most : e.KeyCode == Keys.End ? -Most : 0;
        if (way != 0) Roll(way);
        base.OnKeyDown(e);
    }
    protected override void OnMouseDown(MouseEventArgs e) { Focus(); base.OnMouseDown(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override AccessibleObject CreateAccessibilityInstance() { return new Spoken(this); }
    class Spoken : ControlAccessibleObject
    {
        readonly LogView v;
        public Spoken(LogView v) : base(v) { this.v = v; }
        /// <summary>The newest line that is seen.</summary>
        public override string Value { get { int n = v.Lines.Count - 1 - v.Back; return n < 0 ? v.empty : v.Lines[n].ToString(); } set { } }
    }

    static Color Of(LogKind kind) { return kind == LogKind.Perfect ? Ink.Gold : kind == LogKind.Good ? Ink.Good : kind == LogKind.Info ? Ink.Dim : Ink.Bad; }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back); Old = false; base.OnPaint(e);
        float k = Unit, high = (float)Height / Page;
        if (Lines.Count == 0) { using (Font f = Ink.Font(13 * k)) Ink.Spaced(g, empty, f, Ink.Dim, Width / 2f, Height / 2f - 9 * k, .2f * k, .5f); return; }
        int limit = Limit(g); Back = Math.Min(Back, limit);
        int last = Lines.Count - 1 - Back, first = last + 1, rows = 0;
        while (first > 0 && rows < Page) rows += Rows(g, Lines[--first]).Length;
        // The newest one ends at the bottom. Only the oldest page begins at the top.
        float y = rows <= Page || limit > 0 && Back == limit ? 0 : (Page - rows) * high;
        using (Font f = Ink.Font(12 * k), bold = Ink.Font(12 * k, true)) using (SolidBrush dim = new SolidBrush(Ink.Dim), text = new SolidBrush(Ink.Text))
            for (int n = first; n <= last; n++)
            {
                Entry a = Lines[n];
                g.DrawString(a.At.ToString("HH:mm:ss"), f, dim, 0, y, StringFormat.GenericTypographic);
                using (SolidBrush b = new SolidBrush(Of(a.Kind))) g.DrawString(a.Word, bold, b, 51 * k, y, StringFormat.GenericTypographic);
                foreach (string row in Rows(g, a)) { g.DrawString(row, f, text, 97 * k, y, StringFormat.GenericTypographic); y += high; }
            }
        if (limit == 0) return;
        // Where this is in the whole log.
        float bar = Math.Max(12 * k, Height * (float)(Lines.Count - limit) / Lines.Count), at = (Height - bar) * (limit - Back) / limit;
        using (SolidBrush b = new SolidBrush(Focused ? Ink.Jade : Ink.Line)) g.FillRectangle(b, Width - 3 * k, at, 3 * k, bar);
    }
}

/// <summary>The chosen macro. The two arrows go to the next one, and a click on the name shows all of them. Always 36 high, times the scale.</summary>
class Picker : GlowButton
{
    string about = "";
    /// <summary>There is more than one, so the arrows are there.</summary>
    public bool More { get; private set; }
    /// <summary>One arrow was used: -1 or 1.</summary>
    public event Action<int> Moved;
    /// <summary>What is below the mouse: -1 and 1 the arrows, 0 the name.</summary>
    int part;

    /// <summary>`about`: how long it is, for a screen reader, or "" while there is no macro.</summary>
    public void Set(string name, string about, bool more)
    {
        if (Text == name && this.about == about && More == more) return;
        Text = name; this.about = about; More = more; AccessibleName = about == "" ? name : "Macro: " + name + ", " + about;
        Invalidate();
    }
    public void Go(int way) { if (More && Enabled && Moved != null) Moved(way); }

    float Unit { get { return Height / 36f; } }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        int now = !More ? 0 : e.X < 34 * Unit ? -1 : e.X >= Width - 34 * Unit ? 1 : 0; if (now != part) { part = now; Invalidate(); }
        base.OnMouseMove(e);
    }
    protected override void OnMouseLeave(EventArgs e) { part = 0; base.OnMouseLeave(e); }
    protected override void OnClick(EventArgs e) { if (part != 0) Go(part); else base.OnClick(e); }
    protected override bool IsInputKey(Keys key) { return key == Keys.Left || key == Keys.Right || base.IsInputKey(key); }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Left) Go(-1); if (e.KeyCode == Keys.Right) Go(1); base.OnKeyDown(e); }

    protected override void Draw(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back);
        float k = Unit, y = Height / 2f; bool on = over && Enabled;
        using (GraphicsPath p = Ink.Cut(new RectangleF(1.5f * k, 1.5f * k, Width - 3 * k, Height - 3 * k), 8 * k)) using (SolidBrush f = new SolidBrush(Ink.Panel))
        using (Pen l = new Pen(Focused ? Glow : on ? Ink.Dim : Ink.Line, (Focused ? 2 : 1.2f) * k)) { g.FillPath(f, p); g.DrawPath(l, p); }
        if (More) foreach (int way in new[] { -1, 1 })
            using (Pen p = new Pen(!Enabled ? Ink.Line : on && part == way ? Glow : Ink.Dim, 2 * k) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            { float x = way < 0 ? 17 * k : Width - 17 * k; g.DrawLines(p, new[] { new PointF(x - way * 2.5f * k, y - 5 * k), new PointF(x + way * 2.5f * k, y), new PointF(x - way * 2.5f * k, y + 5 * k) }); }
        float left = (More ? 36 : 14) * k, right = Width - left;
        Ink.Dots(g, Text, 15 * k, true, about == "" ? Ink.Dim : Ink.Text, new RectangleF(left, y - 11 * k, right - left, 22 * k));
    }
}

/// <summary>All saved macros. A click or the arrow keys choose one, and the wheel looks further. Always 104 high, times the scale.</summary>
class ShelfView : Control
{
    /// <summary>So many are seen at once.</summary>
    public const int Page = 4;
    MacroInfo[] items = new MacroInfo[0];
    /// <summary>The name of the chosen one, or "".</summary>
    public string Chosen { get; private set; }
    /// <summary>The first one that is seen.</summary>
    public int Top0 { get; private set; }
    /// <summary>`about`: what stands at the right end of a row.</summary>
    public Func<MacroInfo, string> About;
    public string Empty = "", EmptyMore = "";
    public Color Glow = Ink.Violet;
    /// <summary>The user chose this one, or pressed F2 or Delete.</summary>
    public event Action<string> Picked;
    public event Action Renaming, Removing;
    int wheel, over = -1;

    public ShelfView()
    {
        Chosen = ""; TabStop = true; BackColor = Ink.Back; Cursor = Cursors.Hand; AccessibleRole = AccessibleRole.List;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
    }
    int At { get { return Array.FindIndex(items, m => m.Name == Chosen); } }
    public void Set(MacroInfo[] all, string chosen)
    {
        if (chosen == Chosen && all.SequenceEqual(items)) return;
        bool other = chosen != Chosen; items = all; Chosen = chosen; Top0 = Math.Max(0, Math.Min(items.Length - Page, Top0));
        if (other) Reveal(); Invalidate();
    }
    /// <summary>Scrolls just so far that the chosen one is seen.</summary>
    public void Reveal() { int n = At; if (n < 0) return; int to = Math.Max(n - Page + 1, Math.Min(n, Top0)); if (to != Top0) { Top0 = to; Invalidate(); } }
    public void Roll(int rows) { int to = Math.Max(0, Math.Min(items.Length - Page, Top0 + rows)); if (to != Top0) { Top0 = to; over = -1; Invalidate(); } }
    /// <summary>One step of the wheel is 120. A touchpad sends smaller ones.</summary>
    public void Wheel(int delta) { wheel += delta; int rows = wheel / 120; wheel -= rows * 120; if (rows != 0) Roll(-rows); }

    float High { get { return Height / (float)Page; } }
    /// <summary>Where the name of the chosen one stands.</summary>
    public RectangleF Name0 { get { float k = Height / 104f; return new RectangleF(30 * k, (At - Top0) * High, Width - 150 * k, High); } }
    void Pick(int n) { if (n < 0 || n >= items.Length) return; if (Picked != null) Picked(items[n].Name); Reveal(); }
    protected override void OnMouseDown(MouseEventArgs e) { Focus(); if (e.Button == MouseButtons.Left) Pick(Top0 + (int)(e.Y / High)); base.OnMouseDown(e); }
    protected override void OnMouseMove(MouseEventArgs e) { int now = Top0 + (int)(e.Y / High); if (now != over) { over = now; Invalidate(); } base.OnMouseMove(e); }
    protected override void OnMouseLeave(EventArgs e) { over = -1; Invalidate(); base.OnMouseLeave(e); }
    protected override bool IsInputKey(Keys key) { return key >= Keys.PageUp && key <= Keys.Down || base.IsInputKey(key); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        int n = At, last = items.Length - 1;
        if (e.KeyCode == Keys.F2 && n >= 0 && Renaming != null) Renaming();
        if (e.KeyCode == Keys.Delete && n >= 0 && Removing != null) Removing();
        int to = e.KeyCode == Keys.Up ? n - 1 : e.KeyCode == Keys.Down ? n + 1 : e.KeyCode == Keys.PageUp ? n - Page : e.KeyCode == Keys.PageDown ? n + Page : e.KeyCode == Keys.Home ? 0 : e.KeyCode == Keys.End ? last : -9999;
        if (to != -9999) Pick(Math.Max(0, Math.Min(last, to)));
        base.OnKeyDown(e);
    }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override AccessibleObject CreateAccessibilityInstance() { return new Spoken(this); }
    class Spoken : ControlAccessibleObject
    {
        readonly ShelfView v;
        public Spoken(ShelfView v) : base(v) { this.v = v; }
        public override string Value { get { int n = v.At; return n < 0 ? v.Empty + " " + v.EmptyMore : v.items[n].Name + ", " + v.About(v.items[n]) + ", " + (n + 1) + " of " + v.items.Length; } set { } }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Smooth(g); g.Clear(Ink.Back); base.OnPaint(e);
        float k = Height / 104f, high = High; bool bar = items.Length > Page; float wide = Width - (bar ? 10 : 0) * k;
        if (items.Length == 0)
        {
            using (Font f = Ink.Font(15 * k, true)) Ink.Spaced(g, Empty, f, Ink.Text, Width / 2f, 30 * k, .2f * k, .5f);
            using (Font f = Ink.Font(13 * k)) Ink.Spaced(g, EmptyMore, f, Ink.Dim, Width / 2f, 54 * k, .2f * k, .5f);
            return;
        }
        for (int n = Top0; n < items.Length && n < Top0 + Page; n++)
        {
            bool on = items[n].Name == Chosen; float y = (n - Top0) * high, mid = y + high / 2, x = 14 * k, d = 5 * k;
            if (on || n == over && Enabled) using (GraphicsPath p = Ink.Cut(new RectangleF(k, y + k, wide - 2 * k, high - 2 * k), 6 * k)) using (SolidBrush b = new SolidBrush(on ? Ink.Fade(Glow, .15) : Ink.Panel)) using (Pen l = new Pen(Ink.Fade(Glow, on ? Focused ? 1 : .55 : 0), (Focused ? 1.8f : 1.1f) * k)) { g.FillPath(b, p); g.DrawPath(l, p); }
            if (on) using (SolidBrush b = new SolidBrush(Glow)) g.FillPolygon(b, new[] { new PointF(x, mid - d), new PointF(x + d, mid), new PointF(x, mid + d), new PointF(x - d, mid) });
            string about = About(items[n]);
            using (Font f = Ink.Font(12 * k)) Ink.Spaced(g, about, f, Ink.Dim, wide - 11 * k, Ink.Middle(f, mid), .2f * k, 1);
            Ink.Dots(g, items[n].Name, 13.5f * k, on, on || n == over ? Ink.Text : Ink.Mix(Ink.Dim, Ink.Text, .5), new RectangleF(30 * k, mid - 10 * k, Width - 150 * k, 20 * k));
        }
        if (!bar) return;
        float large = Math.Max(12 * k, Height * Page / (float)items.Length);
        using (SolidBrush b = new SolidBrush(Focused ? Glow : Ink.Line)) g.FillRectangle(b, Width - 3 * k, (Height - large) * Top0 / (items.Length - Page), 3 * k, large);
    }
}
