using System;
using System.Drawing;
using System.Drawing.Drawing2D;

/// <summary>Talisman: a paper charm burns up from below while no gain comes.</summary>
class TalismanLook : Look
{
    public TalismanLook() : base("Talisman") { Small = "font-talisman.ttf"; Large = "font-talisman-large.ttf"; }
    public override void Colors() { new MoonLook().Colors(); }
    public override Color Cult(bool cold) { return cold ? Color.SteelBlue : Color.Firebrick; }
    public override Color Deep(int mode) { return Ink.Own(mode); }
    public override string Sky(Scene s) { return s.Mode + " " + s.Act; }
    public override void Ground(Graphics g, Scene s) { }
    public override void Move(Canvas c, Scene s) { }
    public override void Tiny(Canvas c, Scene s) { }
    public override void Sample(Graphics g, float x, float y, float r) { using (SolidBrush b = new SolidBrush(Ink.Dim)) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r); }
}
