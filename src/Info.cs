using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

/// <summary>A small "i" beside a function. Its bubble explains the function. It lies on the switch itself, or beside the name on the window, and shows what is below it.</summary>
class Info : Control
{
    /// <summary>What it explains, and the name in the bubble.</summary>
    public readonly Control Of;
    public readonly string Title;
    /// <summary>The scale of the window.</summary>
    public float K = 1;
    readonly Melt melt;
    bool over;
    public Info(Control of, string title)
    {
        Of = of; Title = title; melt = new Melt(this); TabStop = false; Cursor = Cursors.Help; AccessibleName = "About " + title; AccessibleRole = AccessibleRole.HelpBalloon;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); SetStyle(ControlStyles.Selectable, false);
    }
    /// <summary>The mouse is on it.</summary>
    public bool Lit { get { return over; } }
    /// <summary>Lays it on the right end of a switch.</summary>
    public void Join(Control on)
    {
        on.Controls.Add(this); on.Resize += (s, e) => Place(); on.Invalidated += (s, e) => Invalidate(); Place();
    }
    public void Place() { int side = Math.Min(Parent.Height - 4, (int)Math.Round(22 * K)); Bounds = new Rectangle(Parent.Width - side - (int)Math.Round(4 * K), (Parent.Height - side) / 2, side, side); }
    /// <summary>How much of a switch it takes at the right end, in its own pixels.</summary>
    public static float Room(Control on) { return on.Controls.Count == 0 ? 0 : on.Width - on.Controls[0].Left; }
    protected override void OnMouseEnter(EventArgs e) { melt.From(); over = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { melt.From(); over = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void Dispose(bool all) { if (all) melt.Dispose(); base.Dispose(all); }
    protected override void OnPaintBackground(PaintEventArgs e) { }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; GraphicsState s = g.Save(); g.TranslateTransform(-Left, -Top);
        using (PaintEventArgs below = new PaintEventArgs(g, Bounds)) InvokePaint(Parent, below);
        g.Restore(s); Ink.Smooth(g); g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        float x = Width / 2f, y = Height / 2f, r = 6.2f * K; Color c = over ? Ink.Text : Ink.Fade(Ink.Dim, .8);
        if (over) using (SolidBrush b = new SolidBrush(Ink.Fade(Ink.Text, .16))) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r);
        using (Pen p = new Pen(c, 1.1f * K)) g.DrawEllipse(p, x - r, y - r, 2 * r, 2 * r);
        using (SolidBrush b = new SolidBrush(c)) { g.FillEllipse(b, x - .95f * K, y - 3.7f * K, 1.9f * K, 1.9f * K); g.FillRectangle(b, x - .7f * K, y - .8f * K, 1.4f * K, 4.2f * K); }
        melt.Over(g);
    }
}

/// <summary>A tooltip in the look of the app. For an `Info` it has the name of the function on top.</summary>
class Bubble : ToolTip
{
    public float K = 1;
    public Bubble()
    {
        OwnerDraw = true; AutoPopDelay = 25000;
        Popup += (s, e) => { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) { Size z = Lay(null, g, Title(e.AssociatedControl), GetToolTip(e.AssociatedControl)); e.ToolTipSize = z; if (z.Width < 2) e.Cancel = true; } };
        Draw += (s, e) => { e.Graphics.Clear(Ink.Panel); using (Pen p = new Pen(Ink.Mix(Ink.Line, Ink.Dim, .35))) e.Graphics.DrawRectangle(p, 0, 0, e.Bounds.Width - 1, e.Bounds.Height - 1); Lay(e.Graphics, e.Graphics, Title(e.AssociatedControl), e.ToolTipText); };
    }
    static string Title(Control c) { Info i = c as Info; return i == null ? "" : i.Title; }
    /// <summary>Its size, and when `to` is given its words.</summary>
    Size Lay(Graphics to, Graphics g, string title, string text)
    {
        float left = (title == "" ? 8 : 12) * K, y = (title == "" ? 5 : 10) * K, wide = 0, most = 300 * K; Ink.Smooth(g);
        using (StringFormat f = new StringFormat(StringFormat.GenericTypographic)) using (Font head = Ink.Font(12 * K, true)) using (Font font = Ink.Font(13 * K)) using (SolidBrush b = new SolidBrush(title == "" ? Ink.Text : Ink.Mix(Ink.Dim, Ink.Text, .7)))
        {
            if (title != "") { string t = title.ToUpperInvariant(); wide = Ink.Wide(g, t, head, K); if (to != null) Ink.Spaced(to, t, head, Ink.Text, left, y, K, 0); y += head.GetHeight(g) + 6 * K; }
            string[] parts = (text ?? "").Split('\n');
            for (int n = 0; n < parts.Length; n++)
            {
                SizeF z = g.MeasureString(parts[n], font, new SizeF(most, 9999), f); wide = Math.Max(wide, z.Width);
                if (to != null) to.DrawString(parts[n], font, b, new RectangleF(left, y, most + K, z.Height + K), f);
                y += z.Height + (n < parts.Length - 1 ? (title == "" ? 1 : 6) * K : 0);
            }
        }
        return new Size((int)Math.Ceiling(wide + 2 * left + K), (int)Math.Ceiling(y + (title == "" ? 5 : 11) * K));
    }
    /// <summary>How it looks. For the tests and the guide.</summary>
    internal Bitmap Picture(Control c)
    {
        Size z; using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) z = Lay(null, g, Title(c), GetToolTip(c));
        Bitmap b = new Bitmap(z.Width, z.Height); using (Graphics g = Graphics.FromImage(b)) { g.Clear(Ink.Panel); Lay(g, g, Title(c), GetToolTip(c)); using (Pen p = new Pen(Ink.Mix(Ink.Line, Ink.Dim, .35))) g.DrawRectangle(p, 0, 0, z.Width - 1, z.Height - 1); } return b;
    }
}
