using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

/// <summary>The three simple signs of the modes and the signs of GitHub and Discord. The first are on a field of 100 by 100. They are drawn as shapes and not kept as pictures, so that they are sharp at every scale.</summary>
static class Glyph
{
    /// <summary>All lines are this wide, so that the three look like one family.</summary>
    const float Line = 10;

    /// <summary>`side`: 0 a figure that meditates, 1 a cauldron with its flame, 2 an arrow that goes around a play sign.</summary>
    public static void Draw(Graphics g, int side, RectangleF r, Color top, Color bottom)
    {
        GraphicsState was = g.Save();
        g.TranslateTransform(r.X, r.Y); g.ScaleTransform(r.Width / 100, r.Height / 100);
        using (LinearGradientBrush fill = new LinearGradientBrush(new RectangleF(0, -5, 100, 110), top, bottom, 90f))
        using (Pen line = new Pen(fill, Line) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            if (side == 0) Sitting(g, fill, line); else if (side == 1) Cauldron(g, fill, line); else Loop(g, fill, line);
        g.Restore(was);
    }

    /// <summary>The marks of GitHub (16 wide) and Discord (24 wide), as they give them out themselves: M, L and C with places, and Z.</summary>
    public const string GitHub = "M 8 0 C 3.58 0 0 3.58 0 8 C 0 11.54 2.29 14.53 5.47 15.59 C 5.87 15.66 6.02 15.42 6.02 15.21 C 6.02 15.02 6.01 14.39 6.01 13.72 C 4 14.09 3.48 13.23 3.32 12.78 C 3.23 12.55 2.84 11.84 2.5 11.65 C 2.22 11.5 1.82 11.13 2.49 11.12 C 3.12 11.11 3.57 11.7 3.72 11.94 C 4.44 13.15 5.59 12.81 6.05 12.6 C 6.12 12.08 6.33 11.73 6.56 11.53 C 4.78 11.33 2.92 10.64 2.92 7.58 C 2.92 6.71 3.23 5.99 3.74 5.43 C 3.66 5.23 3.38 4.41 3.82 3.31 C 3.82 3.31 4.49 3.1 6.02 4.13 C 6.66 3.95 7.34 3.86 8.02 3.86 C 8.7 3.86 9.38 3.95 10.02 4.13 C 11.55 3.09 12.22 3.31 12.22 3.31 C 12.66 4.41 12.38 5.23 12.3 5.43 C 12.81 5.99 13.12 6.7 13.12 7.58 C 13.12 10.65 11.25 11.33 9.47 11.53 C 9.76 11.78 10.01 12.26 10.01 13.01 C 10.01 14.08 10 14.94 10 15.21 C 10 15.42 10.15 15.67 10.55 15.59 C 13.71 14.53 16 11.54 16 8 C 16 3.58 12.42 0 8 0 Z",
        Discord = "M 20.317 4.37 L 15.432 2.855 L 15.353 2.892 C 15.142 3.267 14.909 3.756 14.745 4.141 C 12.9 3.865 11.065 3.865 9.258 4.141 C 9.095 3.748 8.852 3.267 8.641 2.892 L 8.562 2.855 L 3.677 4.37 L 3.645 4.397 C 0.533 9.046 -0.319 13.58 0.099 18.058 L 0.13 18.114 C 2.183 19.622 4.172 20.537 6.123 21.143 L 6.207 21.116 C 6.669 20.485 7.081 19.82 7.433 19.122 L 7.392 19.016 C 6.739 18.768 6.118 18.466 5.52 18.124 L 5.512 17.996 C 5.638 17.902 5.764 17.804 5.884 17.704 L 5.962 17.694 C 9.889 19.487 14.142 19.487 18.023 17.694 L 18.101 17.703 C 18.222 17.802 18.347 17.902 18.474 17.996 L 18.468 18.123 L 16.595 19.015 L 16.554 19.122 C 16.914 19.82 17.326 20.484 17.779 21.115 L 17.863 21.143 C 19.824 20.537 21.813 19.621 23.865 18.114 L 23.897 18.059 C 24.397 12.882 23.059 8.385 20.348 4.398 L 20.317 4.37 Z M 8.02 15.331 C 6.837 15.331 5.863 14.245 5.863 12.912 C 5.863 11.579 6.819 10.493 8.02 10.493 C 9.231 10.493 10.196 11.589 10.177 12.912 C 10.177 14.246 9.221 15.331 8.02 15.331 Z M 15.995 15.331 C 14.812 15.331 13.838 14.245 13.838 12.912 C 13.838 11.579 14.793 10.493 15.995 10.493 C 17.206 10.493 18.171 11.589 18.152 12.912 C 18.152 14.246 17.206 15.331 15.995 15.331 Z";
    /// <summary>A shape out of such lines.</summary>
    public static GraphicsPath Shape(string mark)
    {
        GraphicsPath p = new GraphicsPath(FillMode.Alternate);
        string[] t = mark.Split(' '); PointF at = PointF.Empty; char kind = 'M'; int n = 0;
        Func<PointF> next = () => new PointF(float.Parse(t[n++], CultureInfo.InvariantCulture), float.Parse(t[n++], CultureInfo.InvariantCulture));
        while (n < t.Length)
        {
            kind = t[n++][0];
            if (kind == 'Z') p.CloseFigure();
            else if (kind == 'M') { p.StartFigure(); at = next(); }
            else if (kind == 'L') { PointF to = next(); p.AddLine(at, to); at = to; }
            else { PointF a = next(), b = next(), to = next(); p.AddBezier(at, a, b, to); at = to; }
        }
        return p;
    }
    /// <summary>One of the two marks in one color, as large as `r` allows, in its middle.</summary>
    public static void Mark(Graphics g, string mark, RectangleF r, Color c)
    {
        using (GraphicsPath p = Shape(mark))
        {
            RectangleF own = p.GetBounds(); float k = Math.Min(r.Width / own.Width, r.Height / own.Height);
            using (Matrix m = new Matrix(k, 0, 0, k, r.X + r.Width / 2 - (own.X + own.Width / 2) * k, r.Y + r.Height / 2 - (own.Y + own.Height / 2) * k)) p.Transform(m);
            using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
        }
    }

    static void Sitting(Graphics g, Brush fill, Pen line)
    {
        g.FillEllipse(fill, 38.5f, 3, 23, 23);
        using (GraphicsPath body = new GraphicsPath())
        {
            // The shoulders and the trunk, then the arms down to the knees.
            body.AddBezier(35, 35, 42, 31, 58, 31, 65, 35); body.AddBezier(65, 35, 61, 48, 60, 58, 62, 69); body.AddLine(62, 69, 38, 69); body.AddBezier(38, 69, 40, 58, 39, 48, 35, 35); body.CloseFigure();
            g.FillPath(fill, body);
        }
        g.DrawBezier(line, 36, 39, 27, 45, 25, 58, 15, 67); g.DrawBezier(line, 64, 39, 73, 45, 75, 58, 85, 67);
        using (GraphicsPath legs = new GraphicsPath())
        {
            legs.AddBezier(5, 84, 10, 73, 32, 74, 50, 82); legs.AddBezier(50, 82, 68, 74, 90, 73, 95, 84); legs.AddBezier(95, 84, 92, 98, 66, 97, 50, 97); legs.AddBezier(50, 97, 34, 97, 8, 98, 5, 84); legs.CloseFigure();
            g.FillPath(fill, legs);
        }
    }

    static void Cauldron(Graphics g, Brush fill, Pen line)
    {
        using (GraphicsPath flame = new GraphicsPath())
        {
            flame.AddBezier(52, -3, 53, 9, 66, 14, 66, 26); flame.AddBezier(66, 26, 66, 35, 59, 39, 50, 39); flame.AddBezier(50, 39, 41, 39, 34, 34, 34, 25); flame.AddBezier(34, 25, 34, 18, 39, 15, 41, 9); flame.AddBezier(41, 9, 43, 12, 44, 14, 45, 16); flame.AddBezier(45, 16, 49, 11, 52, 6, 52, -3); flame.CloseFigure();
            g.FillPath(fill, flame);
        }
        // The rim with its two ears, and a round belly on two feet.
        g.DrawLines(line, new[] { new PointF(17, 36), new PointF(17, 50), new PointF(83, 50), new PointF(83, 36) });
        using (GraphicsPath belly = new GraphicsPath())
        {
            belly.AddLine(17, 60, 83, 60); belly.AddBezier(83, 60, 94, 74, 78, 91, 50, 91); belly.AddBezier(50, 91, 22, 91, 6, 74, 17, 60); belly.CloseFigure();
            g.FillPath(fill, belly);
        }
        g.DrawLine(line, 29, 86, 25, 96); g.DrawLine(line, 71, 86, 75, 96);
    }

    static void Loop(Graphics g, Brush fill, Pen line)
    {
        // Open at the top right, where the head of the arrow is.
        line.StartCap = LineCap.Round; line.EndCap = LineCap.Flat;
        g.DrawArc(line, 9, 9, 82, 82, 0, 290);
        g.FillPolygon(fill, new[] { new PointF(62, -5), new PointF(90, 13), new PointF(60, 29) });
        using (GraphicsPath play = new GraphicsPath())
        {
            play.AddPolygon(new[] { new PointF(42, 34), new PointF(67, 50), new PointF(42, 66) });
            g.FillPath(fill, play);
            using (Pen soft = new Pen(fill, 5) { LineJoin = LineJoin.Round }) g.DrawPath(soft, play);
        }
    }
}
