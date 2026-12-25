using System;
using System.Drawing;
using System.Drawing.Drawing2D;

/// <summary>The three simple signs of the modes, on a field of 100 by 100. They are drawn as shapes and not kept as pictures, so that they are sharp at every scale.</summary>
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
