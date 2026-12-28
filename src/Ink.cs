using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

/// <summary>What lies behind the buttons, so that they can show it around themselves.</summary>
interface IGround { void Under(Graphics g, Rectangle part); }
/// <summary>A control with a sign "i" behind its name: where that begins, in its own pixels.</summary>
interface ISigned { float SignAt { get; } }

/// <summary>The colours, the letters and the way of drawing, shared by the window and its buttons. The user chooses a theme: a Look.</summary>
static class Ink
{
    /// <summary>All themes, in the order of the settings.</summary>
    public static readonly Look[] Looks = { new MoonLook(), new BrushLook(), new BladeLook(), new IncenseLook(), new TalismanLook(), new LiliesLook() };
    public static readonly string[] Themes = Looks.Select(l => l.Name).ToArray();
    /// <summary>The theme now.</summary>
    public static int Theme { get; private set; }
    public static Look Look { get { return Looks[Theme]; } }
    /// <summary>Qi is trained, and not Physique. Most themes have another color then.</summary>
    public static bool Cold;
    /// <summary>`Cult`, `Jade`, `Violet` and `Foe` are the colors of cultivation, alchemy, the macros and the boss. `Qi` and `Physique` are what is trained. `Paper` is the ground of a field, which Windows can only fill with one color.</summary>
    public static Color Back, Panel, Paper, Line, Text, Dim, Jade, Violet, Foe, Qi, Physique, Gold, Good, Bad, Warn;
    public static Color Cult { get { return Look.Cult(Cold); } }
    static Ink() { Use(0); }
    static Color Hex(int c) { return Color.FromArgb(255, c >> 16 & 255, c >> 8 & 255, c & 255); }
    public static void Use(int theme) { Drop(); Theme = theme; Look.Colors(); }
    /// <summary>Another size of the window, or another theme.</summary>
    public static void Drop() { Art.Drop(); foreach (Look l in Looks) l.Drop(); }
    /// <summary>The color of a mode: cultivation, alchemy, macros, boss.</summary>
    public static Color Own(int mode) { return mode == 0 ? Cult : mode == 1 ? Jade : mode == 2 ? Violet : Foe; }
    /// <summary>The color of a full button of this mode.</summary>
    public static Color Deep(int mode) { return Look.Deep(mode); }
    /// <summary>Letters that can be read on this color.</summary>
    public static Color On(Color c) { return c.R * 3 + c.G * 6 + c.B > 1300 ? Hex(0x141416) : Hex(0xfff0e2); }

    // The fonts are in the app, so nobody has to install them. .NET needs them in one way, and the fields of Windows in another.
    static readonly Dictionary<string, FontFamily> families = new Dictionary<string, FontFamily>(); static readonly List<PrivateFontCollection> fonts = new List<PrivateFontCollection>();
    [DllImport("gdi32.dll")] static extern IntPtr AddFontMemResourceEx(IntPtr font, int size, IntPtr none, out int count);
    static FontFamily Family(string file)
    {
        FontFamily f; if (families.TryGetValue(file, out f)) return f;
        using (Stream s = typeof(Ink).Assembly.GetManifestResourceStream(file))
        {
            if (s == null) return families[file] = new FontFamily("Palatino Linotype");
            byte[] all = new byte[s.Length]; s.Read(all, 0, all.Length); IntPtr p = Marshal.AllocCoTaskMem(all.Length); Marshal.Copy(all, 0, p, all.Length); int n;      // this memory has to stay
            PrivateFontCollection c = new PrivateFontCollection(); c.AddMemoryFont(p, all.Length); fonts.Add(c); AddFontMemResourceEx(p, all.Length, IntPtr.Zero, out n); return families[file] = c.Families[0];
        }
    }
    /// <summary>The letters of the theme. `size` is the same for all themes, and each one looks as large. `heavy`: only for a few strong words.</summary>
    public static Font Font(float size, bool heavy = false) { Look l = Look; return new Font(Family(heavy ? l.Large : l.Small), size * (heavy ? l.LargeSize : l.Size), FontStyle.Regular, GraphicsUnit.Pixel); }
    public static Color Fade(Color c, double a) { return Color.FromArgb((int)Math.Max(0, Math.Min(255, 255 * a)), c); }
    /// <summary>A color between two others. 0 is the first one.</summary>
    public static Color Mix(Color a, Color b, double way) { return Color.FromArgb((int)(a.R + (b.R - a.R) * way), (int)(a.G + (b.G - a.G) * way), (int)(a.B + (b.B - a.B) * way)); }

    /// <summary>A box with round corners.</summary>
    public static GraphicsPath Box(RectangleF r, float c)
    {
        GraphicsPath p = new GraphicsPath(); float d = 2 * c;
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure();
        return p;
    }
    /// <summary>The ground of a field. `line`: its color.</summary>
    public static void Field(Graphics g, RectangleF r, float k, Color line, float thick, double fill = 0, Color? with = null) { r.Inflate(-1.2f * k, -1.2f * k); Look.Field(g, r, k, line, thick, fill, with ?? Text); }
    /// <summary>A mark that is on or off. `on`: 0 to 1.</summary>
    public static void Mark(Graphics g, float x, float y, float r, double on, Color c, Color off, double seen = 1) { Look.Mark(g, x, y, r, on, c, off, seen); }

    static readonly Dictionary<string, string> names = new Dictionary<string, string> { { "QI", "Qi" }, { "PHYSIQUE", "Physique" }, { "AFK", "AFK" }, { "ID", "ID" }, { "ROBLOX", "Roblox" }, { "DISCORD", "Discord" }, { "WINDOWS", "Windows" }, { "ENGLISH", "English" }, { "SERVER", "Server" }, { "REC", "Recording" } };
    /// <summary>The parts of the app shout, such as "NEXT IN 2:15". Here it is said in a calm way. `first`: with a large first letter.</summary>
    public static string Calm(string s, bool first)
    {
        if (s == null || s.Any(char.IsLower)) return s;
        string t = string.Join(" ", s.Split(' ').Select(w => { string n; return names.TryGetValue(w, out n) ? n : w.Length > 1 && w[0] == 'F' && w.Skip(1).All(char.IsDigit) ? w : w.ToLowerInvariant(); }));
        return first && t.Length > 0 ? char.ToUpperInvariant(t[0]) + t.Substring(1) : t;
    }

    /// <summary>One line of text. `align`: 0 starts at x, .5 has its middle there, 1 ends there. `gap`: space between the letters, for the name of the app only.</summary>
    public static void Spaced(Graphics g, string text, Font f, Color c, float x, float y, float gap, float align)
    {
        if (text == "") return;
        using (StringFormat s = new StringFormat(StringFormat.GenericTypographic))
        using (SolidBrush b = new SolidBrush(c))
        {
            s.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
            if (align != 0) x -= Wide(g, text, f, gap) * align;
            if (gap < 2) { g.DrawString(text, f, b, x, y, s); return; }
            foreach (char l in text) { string one = l.ToString(); g.DrawString(one, f, b, x, y, s); x += g.MeasureString(one, f, PointF.Empty, s).Width + gap; }
        }
    }

    /// <summary>Where `Spaced` has to begin so that capital letters have their middle at `mid`. Each font has its own room above the letters.</summary>
    public static float Middle(Font f, float mid)
    {
        FontFamily own = f.FontFamily; string key = own.Name + (int)f.Style; float up;
        if (!ups.TryGetValue(key, out up)) using (GraphicsPath p = new GraphicsPath()) { p.AddString("H", own, (int)f.Style, 1000, PointF.Empty, StringFormat.GenericTypographic); RectangleF r = p.GetBounds(); ups[key] = up = (r.Top + r.Height / 2) / 1000; }
        return mid - f.Size * up + .6f;
    }
    static readonly Dictionary<string, float> ups = new Dictionary<string, float>();

    /// <summary>How wide `Spaced` draws it.</summary>
    public static float Wide(Graphics g, string text, Font f, float gap)
    {
        if (text == "") return 0;
        using (StringFormat s = new StringFormat(StringFormat.GenericTypographic)) { s.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap; return gap < 2 ? g.MeasureString(text, f, PointF.Empty, s).Width : text.Sum(l => g.MeasureString(l.ToString(), f, PointF.Empty, s).Width) + gap * (text.Length - 1); }
    }

    /// <summary>One line of text that ends in dots when it is too long.</summary>
    public static void Dots(Graphics g, string text, float size, bool heavy, Color c, RectangleF r)
    {
        using (Font f = Font(size, heavy)) using (SolidBrush b = new SolidBrush(c)) using (StringFormat s = new StringFormat(StringFormat.GenericTypographic) { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap, LineAlignment = StringAlignment.Center }) g.DrawString(text, f, b, r, s);
    }

    /// <summary>What lies behind this control, instead of a color of its own.</summary>
    public static void Clear(Graphics g, Control c)
    {
        IGround p = c.Parent as IGround; if (p == null) { g.Clear(c.BackColor); return; }
        p.Under(g, c.Bounds);
    }
    public static void Smooth(Graphics g) { g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; }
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
    /// <summary>The color of a full button at night, or nothing for its usual one.</summary>
    public Color Fill { get { return fill; } set { if (fill != value) { Soft(); fill = value; Invalidate(); } } }
    Color fill = Color.Empty;
    /// <summary>What stands on the stamp, and the line below the name.</summary>
    string Stamp { get { string s = Text.Split(' ')[0].ToLowerInvariant(); return s == "check" ? "look" : s == "send" ? "test" : new[] { "stop", "start", "pause", "resume", "record", "reset" }.Contains(s) ? s : "start"; } }
    string Below { get { return Key != "" ? "Key " + Key : Text == "Stop" ? "End it" : Text == "Start" ? "Begin" : Text == "Pause" ? "Take a break" : Text.StartsWith("Resume ") ? Text.Substring(7) + " left" : Text == "Send a Test" ? "To Discord" : Text == "Reset" ? "Back to zero" : ""; } }
    /// <summary>How it looks now.</summary>
    protected virtual void Draw(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Clear(g, this); Ink.Smooth(g); bool sign = Sign != Sign.None; float left = Enabled ? 1 : .36f;
        if (Ink.Look is BrushLook)
        {
            // A stamp with its name beside it. It goes down a little when it is pressed.
            float k = Height / (sign ? 34f : 64f); int side = (int)Math.Round((sign ? 34 : 62) * k), low = down ? Math.Max(1, (int)k) : 0; Color c = Strong ? Glow : Ink.Text; if (over && Enabled) c = Ink.Mix(c, Color.White, .22);
            Art.Put(g, Art.Of((sign ? Sign == Sign.Stop ? "stop" : Sign == Sign.Dot ? "record" : "start" : Stamp) + (Strong ? 1 : 0), side, side, c), 0, (Height - side) / 2 + low, left);
            if (sign) { if (Focused) using (Pen p = new Pen(Ink.Fade(Ink.Text, .7), 1.2f * k)) g.DrawRectangle(p, k, k, Width - 2 * k, Height - 2 * k); return; }
            string say = Text.StartsWith("Resume ") ? "Resume" : Text; float x = 75 * k; using (Font f = Ink.Font((say.Length < 8 ? 19 : 16.5f) * k)) Ink.Spaced(g, say, f, Ink.Fade(Ink.Text, left), x, Ink.Middle(f, Height * .4f + low), 0, 0);
            float fine = 12; for (; fine > 9; fine -= .5f) using (Font f = Ink.Font(fine * k)) if (Ink.Wide(g, Below, f, 0) <= Width - x - 2 * k) break;
            using (Font f = Ink.Font(fine * k)) if (Ink.Wide(g, Below, f, 0) <= Width - x) Ink.Spaced(g, Below, f, Ink.Fade(Ink.Dim, left), x, Ink.Middle(f, Height * .7f + low), 0, 0); else Ink.Dots(g, Below, fine * k, false, Ink.Fade(Ink.Dim, left), new RectangleF(x, Height * .7f + low - 9 * k, Width - x, 18 * k));
            if (Focused && ShowFocusCues) Art.Put(g, Art.Of("under", (int)(80 * k), (int)(8 * k), Ink.Text), (int)x, (int)(Height * .83f));
            return;
        }
        {
            float k = Height / (sign ? 34f : 46f); Color own = fill != Color.Empty ? fill : Ink.Mix(Glow, Ink.Back, .35); if (over && Enabled) own = Ink.Mix(own, Color.White, own.GetBrightness() > .7 ? .4 : .12); if (down) own = Ink.Mix(own, Color.Black, .18);
            bool right = Left > Parent.Width / 2; RectangleF all = new RectangleF(.8f * k, .8f * k, Width - 1.6f * k, Height - 1.6f * k), inside = all; inside.Inflate(-2.8f * k, -2.8f * k);
            using (GraphicsPath p = sign ? Ink.Look.Box(all, k) : Ink.Look.Button(all, k, right))
            {
                if (Strong) using (SolidBrush b = new SolidBrush(Ink.Fade(own, left))) g.FillPath(b, p);
                else using (SolidBrush b = new SolidBrush(Ink.Fade(Ink.Text, over && Enabled ? .08 : 0))) using (Pen l = new Pen(Ink.Fade(over && Enabled ? Ink.Text : Ink.Mix(Ink.Line, Ink.Dim, .35), over ? .7 * left : left), 1.1f * k)) { g.FillPath(b, p); g.DrawPath(l, p); }
                if (Focused && (Strong || ShowFocusCues)) using (GraphicsPath q = sign ? Ink.Look.Box(inside, k) : Ink.Look.Button(inside, k, right)) using (Pen l = new Pen(Ink.Fade(Strong ? Ink.On(own) : Ink.Text, .45), k)) g.DrawPath(l, q);
            }
            Color word = Ink.Fade(Strong ? Ink.On(own) : Ink.Text, left), small = Ink.Fade(word, .62 * left);
            if (sign)
            {
                float x = Width / 2f, y = Height / 2f;
                using (SolidBrush b = new SolidBrush(Sign == Sign.Dot && Enabled && !Strong ? Ink.Bad : word))
                    if (Sign == Sign.Play) g.FillPolygon(b, new[] { new PointF(x - 4.5f * k, y - 6.5f * k), new PointF(x + 7 * k, y), new PointF(x - 4.5f * k, y + 6.5f * k) });
                    else if (Sign == Sign.Dot) g.FillEllipse(b, x - 5.5f * k, y - 5.5f * k, 11 * k, 11 * k);
                    else g.FillRectangle(b, x - 5 * k, y - 5 * k, 10 * k, 10 * k);
                return;
            }
            using (Font f = Ink.Font(16.5f * k)) using (Font s = Ink.Font(11.5f * k))
            {
                string say = Text, hot = Key; if (say.StartsWith("Resume ")) { hot = say.Substring(7); say = "Resume"; }
                float wide = Ink.Wide(g, say, f, 0), more = hot == "" ? 0 : Ink.Wide(g, hot, s, 0), gap = 7 * k; bool beside = wide + gap + more < Width - Ink.Look.Edge * 2 * k;
                // A long key stands below the word.
                float x = (Width - wide - (more > 0 && beside ? gap + more : 0)) / 2, y = Height / 2f - (more > 0 && !beside ? 7 * k : 0);
                Ink.Spaced(g, say, f, word, x, Ink.Middle(f, y), 0, 0);
                if (more > 0 && beside) Ink.Spaced(g, hot, s, small, x + wide + gap, Ink.Middle(s, y + k), 0, 0); else if (more > 0) Ink.Spaced(g, hot, s, small, Width / 2f, Ink.Middle(s, y + 17 * k), 0, .5f);
            }
        }
    }
}

/// <summary>A small button with quiet letters, for something on the side. Always 26 high, times the scale.</summary>
class SmallButton : GlowButton
{
    protected override void Draw(PaintEventArgs e)
    {
        Graphics g = e.Graphics; if (Parent is IGround && BackColor != Ink.Paper) Ink.Clear(g, this); else g.Clear(BackColor); Ink.Smooth(g); float k = Height / 26f; Color line = !Enabled ? Ink.Line : over || Focused ? Ink.Text : Ink.Mix(Ink.Line, Ink.Dim, .5);
        using (GraphicsPath p = Ink.Look.Box(new RectangleF(1.2f * k, 1.2f * k, Width - 2.4f * k, Height - 2.4f * k), k)) using (SolidBrush f = new SolidBrush(Ink.Fade(Glow, over && Enabled ? .2 : 0))) using (Pen l = new Pen(line, (Focused ? 1.8f : 1.2f) * k)) { g.FillPath(f, p); g.DrawPath(l, p); }
        using (Font f = Ink.Font(12.5f * k)) Ink.Spaced(g, Text, f, !Enabled ? Ink.Fade(Ink.Dim, .6) : Ink.Text, Width / 2f, Ink.Middle(f, Height / 2f), 0, .5f);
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
        Graphics g = e.Graphics; Ink.Clear(g, this); Ink.Smooth(g);
        float k = Height / 32f; g.ScaleTransform(k, k);
        if (over || Focused) using (SolidBrush b = new SolidBrush(kind == 2 && over ? Ink.Fade(Ink.Bad, .8) : Ink.Fade(Ink.Text, .1))) g.FillRectangle(b, 0, 0, Width / k, 32);
        g.TranslateTransform(Width / k / 2, 16);
        Color c = kind == 1 || kind == 2 ? Ink.Mix(Ink.Dim, Ink.Text, .7) : Lit ? Glow : over ? Ink.Text : Ink.Mix(Ink.Dim, Ink.Text, .2);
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

/// <summary>One of two choices, with a line that explains it. The arrow keys go to the other one. Always 52 high, times the scale.</summary>
class Choice : RadioButton, ISigned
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
    /// <summary>A line below the name.</summary>
    public string About = "";
    float K { get { return Height / 52f; } }
    float From { get { return (Ink.Look is BrushLook ? 6 : 42) * K; } }
    public float SignAt { get { using (Graphics g = CreateGraphics()) using (Font f = Ink.Font((Ink.Look is BrushLook ? 17 : 15.5f) * K)) return From + Ink.Wide(g, Text, f, 0) + 5 * K; } }
    void Draw(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Clear(g, this); Ink.Smooth(g); float k = K, y = Height / 2f;
        if (Ink.Look is BrushLook) { if (lit) Ink.Look.Chosen(g, new RectangleF(0, 3 * k, Math.Min(Width, SignAt + 34 * k), 27 * k), k, Ink.Jade, false); }
        else
        {
            Ink.Field(g, new RectangleF(0, 0, Width, Height), k, Focused ? Ink.Dim : over ? Ink.Mix(Ink.Line, Ink.Dim, .6) : Ink.Line, Focused ? 1.5f : 1.1f, over ? .03 : 0);
            if (lit) Ink.Look.Chosen(g, new RectangleF(1.2f * k, 1.2f * k, Width - 2.4f * k, Height - 2.4f * k), k, Ink.Jade, false);
            Ink.Mark(g, 22 * k, y, 6 * k, lit ? 1 : 0, Ink.Jade, Ink.Dim);
        }
        using (Font f = Ink.Font((Ink.Look is BrushLook ? 17 : 15.5f) * k)) Ink.Spaced(g, Text, f, lit || over ? Ink.Text : Ink.Dim, From, Ink.Middle(f, (Ink.Look is BrushLook ? 16 : 18) * k), 0, 0);
        using (Font f = Ink.Font(12 * k)) Ink.Spaced(g, About, f, Ink.Dim, From, Ink.Middle(f, (Ink.Look is BrushLook ? 40 : 37) * k), 0, 0);
    }
}

/// <summary>A choice of its own, next to others: a box with a mark that is on or off. A small one belongs to a larger one above it. Always 30 high, times the scale, or 22 when it is small.</summary>
class Option : CheckBox, ISigned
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
    float From { get { return (Little ? 16 : 20) * K; } }
    Font Letters() { return Ink.Font((Little ? 12.3f : 13.2f) * K); }
    public float SignAt { get { using (Graphics g = CreateGraphics()) using (Font f = Letters()) return From + Ink.Wide(g, Text, f, 0) + 1 * K; } }
    /// <summary>What is left between the name, with its sign, and the edge.</summary>
    internal float Room { get { return Width - SignAt - (Controls.Count == 0 ? 0 : Controls[0].Width); } }
    void Draw(Graphics g)
    {
        Ink.Clear(g, this); Ink.Smooth(g); if (shown <= 0) return;
        float k = K, y = Height / 2f; if (shown < 1) g.TranslateTransform(0, (float)((shown - 1) * 10 * k));
        double seen = shown * (quiet ? .5 : 1); Ink.Mark(g, 6 * k, y, (Little ? 4.6f : 5.4f) * k, lit ? 1 : 0, glow, Ink.Dim, seen);
        using (Font f = Letters()) Ink.Spaced(g, Text, f, Ink.Fade(over ? Ink.Text : lit ? quiet ? Ink.Mix(Ink.Dim, Ink.Text, .3) : Ink.Text : Ink.Dim, shown), From, Ink.Middle(f, y), 0, 0);
        if (Focused && ShowFocusCues) using (Pen p = new Pen(Ink.Fade(Ink.Text, .6 * shown), k)) g.DrawLine(p, From, Height - 2 * k, SignAt, Height - 2 * k);
    }
}

/// <summary>One line of small signs: the four boosts, and how long the pill still works. It is always 24 high, times the scale.</summary>
class Lamps : Control, ISigned
{
    internal static readonly string[] Names = { "Server 2x", "Blessing", "Mandate", "Territory" };
    readonly Melt melt; bool?[] on = new bool?[4]; string pill = ""; int theme = -1;
    public Lamps()
    {
        melt = new Melt(this, (s, e) => OnPaint(e)); TabStop = false; AccessibleRole = AccessibleRole.StaticText;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); SetStyle(ControlStyles.Selectable, false);
        Set(new bool?[4], "");
    }
    /// <summary>`on`: null for not known. `pill`: such as "3:12", or "" for none.</summary>
    public void Set(bool?[] on, string pill)
    {
        string name = string.Join(", ", Names.Select((n, i) => n + (on[i] == null ? " not known" : on[i].Value ? " on" : " missing"))) + ", " + (pill == "" ? "no pill" : "pill " + pill + " left"); if (name == AccessibleName && theme == Ink.Theme) return; theme = Ink.Theme;
        // Only the time changed: then nothing has to melt.
        if (!on.SequenceEqual(this.on) || (pill == "") != (this.pill == "")) melt.From();
        this.on = (bool?[])on.Clone(); this.pill = pill; AccessibleName = name; Invalidate();
    }
    protected override void Dispose(bool all) { if (all) melt.Dispose(); base.Dispose(all); }
    string[] Words { get { return Names.Concat(new[] { pill == "" ? "No Pill" : "Pill " + pill }).ToArray(); } }
    static float Mark { get { return 14; } }
    static Font Letters(float k) { return Ink.Font(12.3f * k); }
    /// <summary>What is left between two of them.</summary>
    internal float Gap { get { float k = Height / 24f; using (Graphics g = CreateGraphics()) using (Font f = Letters(k)) return (Width - (Controls.Count == 0 ? 0 : Controls[0].Width) - 3 * k - Words.Select((s, n) => (n < 4 ? Mark * k : 0) + Ink.Wide(g, s, f, 0)).Sum()) / 4; } }
    public float SignAt { get { return Width - 20 * Height / 24f; } }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; GraphicsState was = g.Save(); Ink.Clear(g, this); Ink.Smooth(g); float k = Height / 24f, x = 0, y = Height / 2f, gap = Gap; string[] words = Words;
        using (Font f = Letters(k)) for (int n = 0; n < 5; n++)
        {
            bool lit = n < 4 ? on[n] == true : pill != "", miss = n < 4 && on[n] == false; float wide = Ink.Wide(g, words[n], f, 0), from = x + (n < 4 ? Mark * k : 0);
            if (n < 4) Ink.Mark(g, x + 5 * k, y, 4.8f * k, lit ? 1 : 0, Ink.Good, miss ? Ink.Bad : Ink.Dim, on[n] == null ? .6 : 1);
            Ink.Spaced(g, words[n], f, n == 4 && lit ? Ink.Gold : lit ? Ink.Text : miss ? Ink.Bad : Ink.Dim, from, Ink.Middle(f, y), 0, 0);
            if (miss) Ink.Look.Missing(g, from, wide, y, k);
            x = from + wide + gap;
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
        Graphics g = e.Graphics; Ink.Clear(g, this); Ink.Smooth(g); float k = Height / 36f; Color glow = Waiting ? Ink.Gold : Taken ? Ink.Warn : Glow;
        Ink.Field(g, new RectangleF(0, 2 * k, Width, Height - 4 * k), k, Waiting || Taken || Focused ? glow : over ? Ink.Dim : Ink.Mix(Ink.Line, Ink.Dim, .2), Waiting || Focused ? 1.7f : 1.1f, Waiting ? .14 : over ? .05 : 0, Waiting ? glow : Ink.Text);
        string big = Waiting ? "Press a Key" : Text, hint = Waiting ? "Esc" : Taken ? "Taken" : "Change";
        // A long name needs the whole chip, and smaller letters.
        bool all = big.Length > 12; float size = !all ? 14.5f : big.Length < 20 ? 14 : big.Length < 27 ? 12.2f : 11;
        using (Font f = Ink.Font(size * k)) Ink.Spaced(g, big, f, Waiting ? Ink.Gold : big == "None" ? Ink.Dim : Ink.Text, 11 * k, Ink.Middle(f, Height / 2f), 0, 0);
        if (!all) using (Font f = Ink.Font(11.5f * k)) Ink.Spaced(g, hint, f, Taken && !Waiting ? Ink.Warn : over || Focused ? Ink.Text : Ink.Dim, Width - 10 * k, Ink.Middle(f, Height / 2f), 0, 1);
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
    const float Start = 38, Letters = 12.2f;
    /// <summary>How much stays free at the right of this word.</summary>
    internal float Room(string text) { float k = Height / 36f; using (Graphics g = CreateGraphics()) using (Font f = Ink.Font(Letters * k)) return Width - (Copies ? 31 : 13) * k - Start * k - Ink.Wide(g, text, f, .2f * k); }
    protected override void Draw(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Clear(g, this); Ink.Smooth(g); float k = Height / 36f; bool lit = Lifted, done = say == "Copied"; Color c = say == "" ? Glow : done ? Ink.Good : Ink.Warn;
        Ink.Field(g, new RectangleF(0, k, Width, Height - 2 * k), k, lit || say != "" ? c : Ink.Mix(Ink.Line, Ink.Dim, .2), Focused && lit ? 1.7f : 1.1f, lit || say != "" ? .13 : 0, c);
        Glyph.Mark(g, Mark, new RectangleF(12 * k, 9 * k, 18 * k, 18 * k), say != "" ? c : lit ? Ink.Text : Glow);
        using (Font f = Ink.Font(Letters * k)) Ink.Spaced(g, Shown, f, say != "" ? c : Ink.Text, Start * k, Ink.Middle(f, Height / 2f), .2f * k, 0);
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
    /// <summary>How wide the name is with its number.</summary>
    internal float Need(Graphics g, float k) { using (Font f = Ink.Font(Ink.Look.TabSize * k)) return Ink.Wide(g, Text + (number > 0 ? " " + number : ""), f, 0); }
    protected override void Draw(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Clear(g, this); Ink.Smooth(g); float k = Height / 30f, wide = Need(g, k), x = (Width - wide) / 2; Color c = wrong ? Ink.Warn : lit || over || Focused ? Ink.Text : Ink.Dim;
        using (Font f = Ink.Font(Ink.Look.TabSize * k)) { Ink.Spaced(g, Text, f, c, x, Ink.Middle(f, 13 * k), 0, 0); if (number > 0) Ink.Spaced(g, number.ToString(), f, wrong ? c : Ink.Dim, x + wide, Ink.Middle(f, 13 * k), 0, 1); }
        if (lit || Focused && ShowFocusCues) Ink.Look.Under(g, x, wide, 23 * k, k, !lit ? Ink.Dim : wrong ? Ink.Warn : Glow, false);
    }
}

/// <summary>What the light of a mode says.</summary>
enum Light { Off, On, Look }

/// <summary>One of the four large tabs at the top. Its sign also shows what the mode does while another one is open. Always 40 high, times the scale.</summary>
class ModeTab : GlowButton
{
    readonly int side;
    bool lit, bright;
    Light light;
    public Light Light { get { return light; } }
    internal bool Bright { get { return bright; } }
    /// <summary>`side`: which of the four signs.</summary>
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

    /// <summary>What the mode does shows beside its name: a small light, which is red and beats when it needs a look.</summary>
    Color Lamp { get { return light == Light.Look ? bright ? Ink.Bad : Ink.Mix(Ink.Bad, Ink.Back, .65) : Glow; } }
    protected override void Draw(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Clear(g, this); Ink.Smooth(g); Look l = Ink.Look; l.Mode(g, side, Text, ClientRectangle, Height / l.ModeHigh, lit, over || Focused, light == Light.Off ? 0 : light == Light.On ? 1 : 2, Glow, Lamp);
    }
}

/// <summary>An on and off switch in a box, with a few words in it. Always 36 high, times the scale.</summary>
class Toggle : CheckBox, ISigned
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
    bool Step()
    {
        double t = !IsDisposed && Glide.May(this) ? (Glide.Clock() - since) / Melt.Time : 1; At = from + ((Checked ? 1 : 0) - from) * Glide.Ease(t);
        if (!IsDisposed) Invalidate();
        return runs = t < 1;
    }
    /// <summary>Its name stands on the window, so here it only says "On" or "Off" beside the switch.</summary>
    public bool Bare;
    float K { get { return Height / 36f; } }
    float Knob { get { return Ink.Look.Knob * K; } }
    Font Letters() { return Ink.Font(14 * K); }
    public float SignAt { get { using (Graphics g = CreateGraphics()) using (Font f = Letters()) return Ink.Wide(g, Text, f, 0) + 1 * K; } }
    string Said { get { return Ink.Calm(words, false); } }
    /// <summary>What is left between the name, with its sign, and the words at the right end or the switch.</summary>
    internal float Room { get { using (Graphics g = CreateGraphics()) using (Font f = Ink.Font(12.5f * K)) return Width - Knob - (Bare ? 0 : SignAt) - (Controls.Count == 0 ? 0 : Controls[0].Width) - (words == "" ? 0 : Ink.Wide(g, Said, f, 0) + 9 * K); } }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Clear(g, this); Ink.Smooth(g); float k = K, y = Height / 2f, end = Width - k; double seen = Enabled ? 1 : .5;
        Ink.Look.Switch(g, end, y, k, At, glow, over || Focused, seen);
        if (Bare) { using (Font f = Ink.Font(12.5f * k)) Ink.Spaced(g, Text.ToLowerInvariant(), f, Ink.Dim, Width - Knob - 8 * k, Ink.Middle(f, y), 0, 1); }
        else using (Font f = Letters()) Ink.Spaced(g, Text, f, Checked || over ? Ink.Text : Ink.Mix(Ink.Dim, Ink.Text, .35), 0, Ink.Middle(f, y), 0, 0);
        if (words != "") using (Font f = Ink.Font(12.5f * k)) Ink.Spaced(g, Said, f, Ink.Dim, Width - Knob - 9 * k, Ink.Middle(f, y), 0, 1);
        if (Focused && ShowFocusCues) using (Pen p = new Pen(Ink.Fade(Ink.Text, .5), k)) g.DrawLine(p, 0, Height - 3 * k, Width, Height - 3 * k);
    }
    bool over;
    protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { over = false; Invalidate(); base.OnMouseLeave(e); }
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
    /// <summary>So much room is kept at the right for the number. Without it the number stands somewhere else.</summary>
    public float Beside;
    float Long { get { return Width - (Beside > 0 ? Beside : Words == null ? 76 : 18) * Unit; } }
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
        Graphics g = e.Graphics; Ink.Clear(g, this); Ink.Smooth(g); float k = Unit, y = Height / 2f, x = From + Long * (number - least) / (most - least), end = From + Long + 8 * k; Color c = Enabled ? glow : Ink.Dim;
        Ink.Look.Slide(g, k, end, x, y, k, c, Enabled, Focused);
        if (Words == null || Beside > 0) using (Font f = Ink.Font(13.5f * k)) Ink.Spaced(g, Said, f, Enabled ? Ink.Text : Ink.Dim, Width - k, Ink.Middle(f, y), 0, 1);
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
        using (Font f = Ink.Font(Ink.Look.LogSize * Unit))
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
        Graphics g = e.Graphics; Ink.Clear(g, this); Ink.Smooth(g); Old = false; base.OnPaint(e);
        float k = Unit, high = (float)Height / Page;
        if (Lines.Count == 0) { using (Font f = Ink.Font(13 * k)) Ink.Spaced(g, empty, f, Ink.Dim, Width / 2f, Height / 2f - 9 * k, .2f * k, .5f); return; }
        int limit = Limit(g); Back = Math.Min(Back, limit);
        int last = Lines.Count - 1 - Back, first = last + 1, rows = 0;
        while (first > 0 && rows < Page) rows += Rows(g, Lines[--first]).Length;
        // The newest one ends at the bottom. Only the oldest page begins at the top.
        float y = rows <= Page || limit > 0 && Back == limit ? 0 : (Page - rows) * high;
        // Each font has its own room above the letters, and the last row must not lose its lower end.
        using (Font f = Ink.Font(Ink.Look.LogSize * k), bold = Ink.Font(Ink.Look.LogSize * k)) using (SolidBrush dim = new SolidBrush(Ink.Dim), text = new SolidBrush(Ink.Text))
        {
            // Some letters make the time wider.
            y += Ink.Middle(f, high / 2) - .6f; float at = Math.Max(51 * k, Ink.Wide(g, "00:00:00", f, 0) + 5 * k);
            for (int n = first; n <= last; n++)
            {
                Entry a = Lines[n];
                g.DrawString(a.At.ToString("HH:mm:ss"), f, dim, 0, y, StringFormat.GenericTypographic);
                using (SolidBrush b = new SolidBrush(Of(a.Kind))) g.DrawString(a.Word, bold, b, at, y, StringFormat.GenericTypographic);
                foreach (string row in Rows(g, a)) { g.DrawString(row, f, text, 97 * k, y, StringFormat.GenericTypographic); y += high; }
            }
        }
        if (limit == 0) return;
        // Where this is in the whole log.
        float bar = Math.Max(12 * k, Height * (float)(Lines.Count - limit) / Lines.Count), down = (Height - bar) * (limit - Back) / limit;
        using (SolidBrush b = new SolidBrush(Focused ? Ink.Jade : Ink.Mix(Ink.Line, Ink.Dim, .3))) g.FillRectangle(b, Width - 3 * k, down, 3 * k, bar);
    }
}

/// <summary>The chosen macro, or the difficulty of the boss. The two arrows go to the next one, and what a click on the name does is up to the window. Always 36 high, times the scale.</summary>
class Picker : GlowButton
{
    string about = "";
    /// <summary>There is more than one, so the arrows are there.</summary>
    public bool More { get; private set; }
    /// <summary>One arrow was used: -1 or 1.</summary>
    public event Action<int> Moved;
    /// <summary>What is below the mouse: -1 and 1 the arrows, 0 the name.</summary>
    int part;

    /// <summary>What is chosen, for a screen reader.</summary>
    public string What = "Macro";
    /// <summary>`about`: how long it is, for a screen reader, or "" while there is no macro.</summary>
    public void Set(string name, string about, bool more)
    {
        if (Text == name && this.about == about && More == more) return;
        Text = name; this.about = about; More = more; AccessibleName = What != "Macro" ? What + ": " + name : about == "" ? name : "Macro: " + name + ", " + about;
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
        Graphics g = e.Graphics; Ink.Clear(g, this); Ink.Smooth(g); float k = Unit, y = Height / 2f; bool on = over && Enabled;
        Ink.Field(g, new RectangleF(0, 0, Width, Height), k, Focused ? Glow : on ? Ink.Dim : Ink.Mix(Ink.Line, Ink.Dim, .2), Focused ? 1.7f : 1.1f, on ? .04 : 0);
        if (More) foreach (int way in new[] { -1, 1 })
            using (Pen p = new Pen(!Enabled ? Ink.Line : on && part == way ? Ink.Text : Ink.Dim, 1.6f * k) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            { float x = way < 0 ? 17 * k : Width - 17 * k; g.DrawLines(p, new[] { new PointF(x - way * 2.5f * k, y - 5.5f * k), new PointF(x + way * 2.5f * k, y), new PointF(x - way * 2.5f * k, y + 5.5f * k) }); }
        // In the middle, or from the left with dots at its end when it is too long.
        float left = (More ? 36 : 14) * k, room = Width - 2 * left; Color c = about == "" && What == "Macro" ? Ink.Dim : Ink.Text;
        // A difficulty is always seen whole.
        float size = 15; for (; What != "Macro" && size > 12; size -= .5f) using (Font f = Ink.Font(size * k)) if (Ink.Wide(g, Text, f, 0) <= room) break;
        using (Font f = Ink.Font(size * k)) if (Ink.Wide(g, Text, f, 0) <= room) Ink.Spaced(g, Text, f, c, Width / 2f, Ink.Middle(f, y), 0, .5f); else Ink.Dots(g, Text, 15 * k, false, c, new RectangleF(left, y - 12 * k, room, 24 * k));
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
    public RectangleF Name0 { get { float k = Height / 104f; return new RectangleF(14 * k, (At - Top0) * High, Width - 134 * k, High); } }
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
        Graphics g = e.Graphics; Ink.Clear(g, this); Ink.Smooth(g); base.OnPaint(e);
        float k = Height / 104f, high = High; bool bar = items.Length > Page; float wide = Width - (bar ? 10 : 0) * k;
        if (items.Length == 0)
        {
            using (Font f = Ink.Font(16 * k)) Ink.Spaced(g, Empty, f, Ink.Text, Width / 2f, 26 * k, 0, .5f);
            using (Font f = Ink.Font(13 * k)) Ink.Spaced(g, EmptyMore, f, Ink.Dim, Width / 2f, 54 * k, 0, .5f);
            return;
        }
        for (int n = Top0; n < items.Length && n < Top0 + Page; n++)
        {
            bool on = items[n].Name == Chosen; float y = (n - Top0) * high, mid = y + high / 2; Color c = on || n == over ? Ink.Text : Ink.Mix(Ink.Dim, Ink.Text, .25);
            if (on) Ink.Look.Chosen(g, new RectangleF(0, y + .5f * k, wide, high - k), k, Glow, true); else if (n == over && Enabled) using (SolidBrush b = new SolidBrush(Ink.Fade(Glow, .06))) g.FillRectangle(b, 0, y + .5f * k, wide, high - k);
            if (on && Focused) using (Pen p = new Pen(Ink.Fade(Ink.Text, .35), k)) g.DrawRectangle(p, .5f * k, y + k, wide - k, high - 2 * k);
            using (Font f = Ink.Font(12.5f * k)) Ink.Spaced(g, About(items[n]), f, on ? Ink.Text : Ink.Dim, wide - 11 * k, Ink.Middle(f, mid), 0, 1);
            Ink.Dots(g, items[n].Name, 13.6f * k, false, c, new RectangleF(14 * k, mid - 11 * k, Width - 134 * k, 22 * k));
        }
        if (!bar) return;
        float large = Math.Max(12 * k, Height * Page / (float)items.Length);
        using (SolidBrush b = new SolidBrush(Focused ? Glow : Ink.Line)) g.FillRectangle(b, Width - 3 * k, (Height - large) * Top0 / (items.Length - Page), 3 * k, large);
    }
}

/// <summary>Chooses the theme: a small picture for each, and the name of the one that is chosen. A click or the arrow keys change it. Always 36 high, times the scale.</summary>
class ThemePick : Control
{
    int chosen, over = -1; readonly Melt melt;
    public event Action<int> Picked;
    public ThemePick()
    {
        melt = new Melt(this); TabStop = true; Cursor = Cursors.Hand; AccessibleRole = AccessibleRole.RadioButton;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true); Set(0);
    }
    public int Chosen { get { return chosen; } }
    public void Set(int n) { chosen = n; AccessibleName = "Theme: " + Ink.Themes[n]; Invalidate(); }
    void Pick(int n) { if (n >= 0 && n < Ink.Themes.Length && n != chosen && Picked != null) Picked(n); }
    float K { get { return Height / 36f; } }
    const float Step = 31, R = 9.5f;
    float First { get { return Width / K - 15 - Step * (Ink.Themes.Length - 1); } }
    int At(int x) { int n = (int)Math.Floor((x / K - First + Step / 2) / Step); return n >= 0 && n < Ink.Themes.Length ? n : -1; }
    /// <summary>The middle of one of them, for the tests.</summary>
    internal Point Middle(int n) { return new Point((int)((First + Step * n) * K), Height / 2); }
    /// <summary>What is left for the longest name.</summary>
    internal float Room { get { using (Graphics g = CreateGraphics()) using (Font f = Ink.Font(13.4f * K)) return (First - 19) * K - Ink.Themes.Max(n => Ink.Wide(g, n, f, 0)); } }
    protected override void OnMouseDown(MouseEventArgs e) { Focus(); if (e.Button == MouseButtons.Left) Pick(At(e.X)); base.OnMouseDown(e); }
    protected override void OnMouseMove(MouseEventArgs e) { int n = At(e.X); if (n != over) { melt.From(); over = n; Invalidate(); } base.OnMouseMove(e); }
    protected override void OnMouseLeave(EventArgs e) { if (over >= 0) { melt.From(); over = -1; Invalidate(); } base.OnMouseLeave(e); }
    protected override bool IsInputKey(Keys key) { return key >= Keys.Left && key <= Keys.Down || base.IsInputKey(key); }
    protected override void OnKeyDown(KeyEventArgs e) { int way = e.KeyCode == Keys.Left || e.KeyCode == Keys.Up ? -1 : e.KeyCode == Keys.Right || e.KeyCode == Keys.Down ? 1 : 0; if (way != 0) Pick(chosen + way); base.OnKeyDown(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override void Dispose(bool all) { if (all) melt.Dispose(); base.Dispose(all); }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; GraphicsState was = g.Save(); Ink.Clear(g, this); Ink.Smooth(g); float k = K, y = Height / 2f;
        for (int n = 0; n < Ink.Themes.Length; n++)
        {
            float x = (First + Step * n) * k; Ink.Looks[n].Sample(g, x, y, (n == over ? R + 1 : R) * k);
            if (n == chosen) using (Pen p = new Pen(Ink.Fade(Ink.Text, Focused ? 1 : .7), 1.3f * k)) g.DrawEllipse(p, x - 14 * k, y - 14 * k, 28 * k, 28 * k);
        }
        using (Font f = Ink.Font(13.4f * k)) Ink.Spaced(g, Ink.Themes[over >= 0 ? over : chosen], f, over >= 0 && over != chosen ? Ink.Dim : Ink.Text, (First - 19) * k, Ink.Middle(f, y), 0, 1);
        g.Restore(was); melt.Over(g);
    }
}
