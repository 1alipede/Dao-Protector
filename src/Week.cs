using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Cultivation;
using Day = Cultivation.Day;

/// <summary>The totals: four numbers of one day on the left, and a bar for each of the last seven days on the right. The day below the mouse is the one that is shown, otherwise today. Always 92 high, times the scale.</summary>
class WeekView : Control
{
    Day[] days = new Day[0]; int over = -1; string said = "";
    readonly Melt melt;
    public WeekView()
    {
        melt = new Melt(this); TabStop = false; BackColor = Ink.Back; AccessibleRole = AccessibleRole.Chart;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); SetStyle(ControlStyles.Selectable, false);
    }
    /// <summary>Oldest first, the last one is today.</summary>
    public void Set(Day[] all)
    {
        days = all ?? new Day[0]; string now = string.Join("|", days.Select(d => d.Date.Ticks + " " + string.Join(" ", Facts(d)) + " " + (int)(d.QiSeconds / 60) + " " + (int)(d.PhysiqueSeconds / 60)));
        if (now == said) return; said = now; AccessibleDescription = Shown == null ? "" : Name(Shown) + ": trained " + string.Join(", ", Facts(Shown).Select((f, n) => n == 0 ? f : Names[n].ToLowerInvariant() + " " + f)); Invalidate();
    }
    /// <summary>The day whose numbers are shown, or null.</summary>
    internal Day Shown { get { return over >= 0 && over < days.Length ? days[over] : days.LastOrDefault(); } }
    static readonly string[] Names = { "TRAINED", "GAINED", "PILLS", "STOPS" };
    static bool Physical(Day d) { return d.PhysiqueSeconds > d.QiSeconds; }
    internal static string[] Facts(Day d)
    {
        double all = d.QiSeconds + d.PhysiqueSeconds; double? more = Physical(d) ? d.PhysiqueGained : d.QiGained; TimeSpan t = TimeSpan.FromSeconds(all);
        return new[] { all < 60 ? "–" : (int)t.TotalHours + " h " + t.Minutes.ToString("00"), more == null || more <= 0 ? "–" : "+" + ProfileReader.Short(more.Value), d.Pills.ToString(), d.Stops.ToString() };
    }
    static string Name(Day d) { return d.Date.ToString("dddd", CultureInfo.InvariantCulture); }

    float K { get { return Height / 92f; } }
    const float From = 212, Step = 27, Wide = 14, Most = 66;
    RectangleF Bar(int n) { return new RectangleF((From + Step * n) * K, 0, (Step - 1) * K, Height); }
    /// <summary>The middle of a bar, for the tests.</summary>
    internal Point Middle(int n) { RectangleF r = Bar(n); return new Point((int)(r.X + r.Width / 2), Height / 2); }
    internal void Point0(Point at) { int now = Enumerable.Range(0, days.Length).Where(n => Bar(n).Contains(at)).DefaultIfEmpty(-1).First(); if (now == over) return; melt.From(); over = now; Invalidate(); }
    protected override void OnMouseMove(MouseEventArgs e) { Point0(e.Location); base.OnMouseMove(e); }
    protected override void OnMouseLeave(EventArgs e) { Point0(new Point(-1, -1)); base.OnMouseLeave(e); }
    protected override void Dispose(bool all) { if (all) melt.Dispose(); base.Dispose(all); }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; GraphicsState was = g.Save(); Ink.Smooth(g); g.Clear(Ink.Back); g.ScaleTransform(K, K); Day day = Shown;
        if (day != null)
        {
            string[] facts = Facts(day);
            for (int n = 0; n < 4; n++)
            {
                float x = n % 2 == 0 ? 0 : 104, y = n < 2 ? 0 : 47; Color c = facts[n] == "–" ? Ink.Dim : n == 1 ? (Physical(day) ? Ink.Physique : Ink.Qi) : Ink.Text;
                using (Font f = Ink.Font(11)) Ink.Spaced(g, Names[n], f, Ink.Dim, x, y, 1.4f, 0); using (Font f = Ink.Font(20, true)) Ink.Spaced(g, facts[n], f, c, x, y + 15, 0, 0);
            }
            // The longest day fills the height, but a few minutes are not a full bar.
            double most = Math.Max(3600, days.Max(d => d.QiSeconds + d.PhysiqueSeconds));
            for (int n = 0; n < days.Length; n++)
            {
                Day d = days[n]; float x = From + Step * n + (Step - 1 - Wide) / 2, low = Most; bool lit = d == day;
                using (SolidBrush b = new SolidBrush(Ink.Line)) g.FillRectangle(b, x, Most - 2, Wide, 2);
                foreach (bool body in new[] { true, false })
                {
                    float h = (float)((Most - 2) * (body ? d.PhysiqueSeconds : d.QiSeconds) / most); if (h < .5f) continue;
                    using (SolidBrush b = new SolidBrush(Ink.Fade(body ? Ink.Physique : Ink.Qi, lit ? 1 : .42))) g.FillRectangle(b, x, low - h, Wide, h); low -= h;
                }
                using (Font f = Ink.Font(11, lit)) Ink.Spaced(g, Name(d).Substring(0, 2).ToUpperInvariant(), f, lit ? Ink.Text : Ink.Dim, x + Wide / 2, Most + 7, 0, .5f);
            }
        }
        g.Restore(was); melt.Over(g);
    }
}
