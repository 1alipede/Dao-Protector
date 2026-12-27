using System;
using System.Drawing;
using System.Drawing.Drawing2D;

/// <summary>Spider Lilies: six flowers lose their petals one after another while no gain comes.</summary>
class LiliesLook : Look
{
    public LiliesLook() : base("Lilies") { Small = "font-lilies.ttf"; Large = "font-lilies-large.ttf"; }
    public override void Colors() { new MoonLook().Colors(); }
    public override Color Cult(bool cold) { return cold ? Color.SteelBlue : Color.Firebrick; }
    public override Color Deep(int mode) { return Ink.Own(mode); }
    public override string Sky(Scene s) { return s.Mode + " " + s.Act; }
    public override void Ground(Graphics g, Scene s) { }
    public override void Move(Canvas c, Scene s) { }
    public override void Tiny(Canvas c, Scene s) { }
    public override void Sample(Graphics g, float x, float y, float r) { using (SolidBrush b = new SolidBrush(Ink.Dim)) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r); }
}
