using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

/// <summary>What goes on in the open mode. Off: nothing. Seek: it looks for something. Run: gains come. Pause: it waits for the user or for alchemy. Stop: something is wrong.
/// Ring and Fire: the two games of a brew. Pill: a new one is there. Play and Tape: a macro is played or recorded. Done: all rounds are over, or the boss is defeated.
/// Summon: it burns a ticket to call the boss. Fight: the boss is there. Check: the game asks for a key in the middle of that.</summary>
public enum Act { Off, Seek, Run, Pause, Stop, Ring, Fire, Pill, Play, Tape, Done, Summon, Fight, Check }

/// <summary>All that a theme has to know to draw the window. The window fills it before each picture.</summary>
class Scene
{
    /// <summary>`Mode`: 0 cultivation, 1 alchemy, 2 macros, 3 the boss. `K`: the scale. `Still`: Performance Mode, nothing moves.</summary>
    public int Mode; public float K = 1; public bool Still, Setup, Mini; public Act Act;
    /// <summary>Qi is trained and not Physique.</summary>
    public bool Cold;
    /// <summary>Cultivation: 1 right after a gain, 0 when the alert goes out. While it is paused by the user, how much of the pause is left.</summary>
    public double Level = 1;
    /// <summary>Cultivation: the seconds from a gain to the alert, for which `Level` goes from 1 to 0.</summary>
    public int Wait = 60;
    /// <summary>Seconds, for everything that moves by itself. It stands still in Performance Mode.</summary>
    public double Turn;
    /// <summary>1 right after a gain, a graded ring, a round, a skill check or a kill, and 0 a second later.</summary>
    public double Flash;
    /// <summary>A ring was just graded, and how: P for Perfect, G for Good, M for Miss.</summary>
    public bool Graded; public char Grade;
    /// <summary>The ring game: 1 while the ring is far out, 0 when it meets the circle, -1 when there is none.</summary>
    public double Closing = -1;
    /// <summary>The fire game, 0 at the top of its bar and 1 at the bottom, -1 when it is not seen. `Inside`: the ball is in the jade zone.</summary>
    public double Top = -1, Bottom = -1, Ball = -1; public bool Inside;
    /// <summary>Macros: how much of this round is over, 0 to 1. `Round` of `Rounds`; `Rounds` is 0 when it repeats without an end. `Ms`: how long the recording is.</summary>
    public double Swept; public int Round, Rounds; public long Ms;
    /// <summary>How many macros there are, and which one is chosen, from 0. -1: none.</summary>
    public int Macros, Chosen = -1;
    /// <summary>The boss: how much life it has, 1 to 0, or -1 when nobody knows. It follows softly. `Locked`: the view is locked on it.</summary>
    public double Health = -1; public bool Locked;
    /// <summary>A skill check: its key, if the key is pressed many times, and how far it is. 0 it just came, 1 it is full or closed.</summary>
    public char Key; public bool Mash; public double Far;
    /// <summary>The same moment as if a macro ran, for a theme that has no scene of its own for the boss. A fight is a round that is over when the boss has no life left.</summary>
    public Scene AsMacro()
    {
        Scene s = (Scene)MemberwiseClone(); s.Mode = 2; s.Act = Act == Act.Fight || Act == Act.Check ? Act.Play : Act == Act.Summon ? Act.Seek : Act; s.Swept = Act == Act.Check ? Far : Health < 0 ? 0 : 1 - Health; s.Round = s.Rounds = s.Macros = 1; s.Chosen = 0; return s;
    }
    /// <summary>The words: one large, one small, and sometimes a third. `Color`: the color of the large one. `Alarm`: the small one is part of an alarm.</summary>
    public string Big = "", Small = "", Third = ""; public Color Color; public bool Alarm;
    /// <summary>The color of what goes on.</summary>
    public Color Mood;
    public bool Zone { get { return Top >= 0 && Bottom > Top; } }
    /// <summary>A quiet beat between 0 and 1. `fast`: how quick, 1.6 is calm and 5 an alarm.</summary>
    public double Beat(double fast) { return Still || Act == Act.Stop && Mode != 0 ? .6 : .5 + .5 * Math.Sin(Turn * fast); }
}

/// <summary>Where one of the three facts stands: its name and its value, and the part that is drawn anew when it changes. `side`: 0 begins there, 1 ends there.</summary>
class Spot
{
    public RectangleF Area; public float NameX, NameY, ValueX, ValueY, NameSide, ValueSide, NameSize = 12.2f, ValueSize = 19.5f;
    /// <summary>The value follows its name in the same line.</summary>
    public bool Behind;
    /// <summary>The value below its name.</summary>
    public static Spot Below(float x, float y, float side, float wide = 130) { return new Spot { NameX = x, ValueX = x, NameY = y, ValueY = y + 22, NameSide = side, ValueSide = side, Area = new RectangleF(x - wide * side - 1, y - 12, wide + 2, 50) }; }
    /// <summary>Name at the left, value at the right.</summary>
    public static Spot Row(float x, float right, float y) { return new Spot { NameX = x, ValueX = right, NameY = y, ValueY = y, ValueSide = 1, ValueSize = 18, NameSize = 13.4f, Area = new RectangleF(x - 1, y - 14, right - x + 2, 28) }; }
}

/// <summary>A theme: its colors, its letters, where everything stands, and how it is drawn. All places are for a scale of 100 %, in a window of 440 by 738.
/// Whatever a theme does not say looks as it is written here: thin lines, round marks, full rectangles.</summary>
abstract class Look
{
    public readonly string Name;
    protected Look(string name) { Name = name; }

    // ---- Colors and letters

    /// <summary>Puts the colors into Ink.</summary>
    public abstract void Colors();
    /// <summary>The color of cultivation, for Qi or for Physique.</summary>
    public abstract Color Cult(bool cold);
    /// <summary>The color of a full button of this mode.</summary>
    public abstract Color Deep(int mode);
    /// <summary>The button that ends a recording.</summary>
    public virtual Color Tape { get { return Deep(0); } }
    /// <summary>A full button while nothing goes on.</summary>
    public virtual Color Rest { get { return Hex(0x6b6058); } }
    /// <summary>The fonts, as files in src/theme: the usual one, and one for a few large words. The factors make each font as large as the others look.</summary>
    public string Small = "font-moon.ttf", Large = "font-moon.ttf"; public float Size = 1, LargeSize = 1;
    /// <summary>Words with numbers in them, such as "+12.6Sx", are written with the usual font, because the large one is hard to read there.</summary>
    public bool PlainNumbers;
    protected static Color Hex(int c) { return Color.FromArgb(255, c >> 16 & 255, c >> 8 & 255, c & 255); }

    // ---- Places

    /// <summary>The name of the app.</summary>
    public string Title = "DAO PROTECTOR"; public float TitleX = 22, TitleSize = 12, TitleGap = 3;
    /// <summary>The names of the modes. `ModeSide`: 0 the name begins at the left edge of its place, .5 it is in the middle, 1 it ends at the right edge.</summary>
    public RectangleF[] Modes = { new RectangleF(22, 46, 130, 40), new RectangleF(159, 46, 118, 40), new RectangleF(281, 46, 68, 40), new RectangleF(350, 46, 68, 40) }; public float[] ModeSide = { 0, 0, 0, 1 }; public float ModeSize = 14.6f;
    /// <summary>How high a mode is at 100 %, which gives its scale.</summary>
    public float ModeHigh = 40;
    /// <summary>What moves. It is drawn anew for each picture, so it is not larger than it has to be.</summary>
    public RectangleF Stage = new RectangleF(0, 88, 440, 272);
    /// <summary>The large word and the small ones below it. `Side`: 0 left, .5 in the middle. `WordSize`: at most so large.</summary>
    public RectangleF Words = new RectangleF(113, 162, 214, 100); public float WordSide = .5f, WordSize = 42;
    /// <summary>One or two sentences.</summary>
    public RectangleF Note = new RectangleF(22, 363, 396, 46); public float NoteSide = .5f, NoteSize = 15.5f;
    public Spot[] Facts = { Spot.Below(22, 424, 0), Spot.Below(220, 424, .5f), Spot.Below(418, 424, 1) };
    /// <summary>The names of the pages: their middle, and the room between them, or 0 when they reach from edge to edge.</summary>
    public float Tabs = 493, TabGap = 0, TabSize = 13.7f;
    /// <summary>How large the log is written. Its longest line has to fit.</summary>
    public float LogSize = 11.4f;
    /// <summary>Where the pages begin. They are 396 wide and 150 high, from x 22.</summary>
    public float Page = 512;
    public RectangleF Start = new RectangleF(22, 668, 190, 46), Second = new RectangleF(228, 668, 190, 46);

    // ---- The scene

    /// <summary>All that `Ground` depends on. When it changes, the whole window fades over to the new one.</summary>
    public abstract string Sky(Scene s);
    /// <summary>What does not move, for the whole window. `g` is in places of 100 %. Ink.Back is there already. It is drawn once and kept, so it may be slow.</summary>
    public abstract void Ground(Graphics g, Scene s);
    /// <summary>The same for the page of the settings, where names stand from y 90 to 640.</summary>
    public virtual void Setup(Graphics g, Scene s) { }
    /// <summary>What moves, on the ground inside of `Stage`. This is drawn many times a second, so it has to be quick: `c.Put` for pictures costs nearly nothing, large shapes with soft edges cost much.</summary>
    public abstract void Move(Canvas c, Scene s);
    /// <summary>So many milliseconds until the next picture, or 0 when nothing moves and a change of `Scene` is enough. 33 for the games, 90 for something slow.</summary>
    public virtual int Pace(Scene s) { return s.Act == Act.Ring || s.Act == Act.Fire || s.Act == Act.Seek || s.Act == Act.Play || s.Act == Act.Tape || s.Act == Act.Summon || s.Act == Act.Fight || s.Act == Act.Check || s.Flash > 0 ? 33 : 0; }
    /// <summary>The words, after `Move`. They are kept as a picture as long as they stay the same.</summary>
    public virtual void Say(Canvas c, Scene s) { Say(c, s, "", s.Color == Ink.Text ? Ink.Mix(Ink.Text, Color.White, .4) : s.Color, s.Alarm ? Ink.Bad : Ink.Mix(Ink.Text, Ink.Dim, .35), Words.Width); }
    /// <summary>The picture of the small window, in 48 by 48, on a ground of Ink.Back.</summary>
    public abstract void Tiny(Canvas c, Scene s);
    /// <summary>The ground of the small window, 340 by 56. A thin edge comes around it.</summary>
    public virtual void Bar(Graphics g, Scene s) { }
    /// <summary>The sample in the settings, in a circle with this middle and radius.</summary>
    public abstract void Sample(Graphics g, float x, float y, float r);
    /// <summary>What it keeps for one size of the window.</summary>
    public virtual void Drop() { foreach (Bitmap b in words) if (b != null) { Canvas.Forget(b); b.Dispose(); } words[0] = words[1] = null; keys[0] = keys[1] = null; }

    readonly Bitmap[] words = new Bitmap[2]; readonly string[] keys = new string[2];
    /// <summary>The words as a picture as large as `Words`. `which`: "" or "2", for words that are there in two ways at once.</summary>
    protected Bitmap Said(Scene s, string which, Color big, Color small, float room)
    {
        int n = which == "" ? 0 : 1; string one = Ink.Calm(s.Big, true), two = Ink.Calm(s.Small, false), three = Ink.Calm(s.Third, false); if (two != "" && three != "" && (s.Mode == 0 || room < 110)) { two += ", " + three; three = ""; }
        string key = one + "|" + two + "|" + three + "|" + room + "|" + big.ToArgb() + "|" + small.ToArgb() + "|" + s.K; if (key == keys[n]) return words[n];
        if (words[n] != null) { Canvas.Forget(words[n]); words[n].Dispose(); }
        Bitmap b = Canvas.New((int)Math.Ceiling(Words.Width * s.K), (int)Math.Ceiling(Words.Height * s.K)); words[n] = b; keys[n] = key;
        using (Graphics g = Graphics.FromImage(b)) { Ink.Smooth(g); g.ScaleTransform(s.K, s.K); Write(g, one, two, three, big, small, room); }
        return b;
    }
    protected void Say(Canvas c, Scene s, string which, Color big, Color small, float room) { c.Put(Said(s, which, big, small, room), c.P(Words.X), c.P(Words.Y)); }
    void Write(Graphics g, string one, string two, string three, Color big, Color small, float room)
    {
        bool heavy = !PlainNumbers || !one.Any(char.IsDigit); float size = room < 110 ? Math.Min(26, WordSize) : WordSize, mid = Words.Height / 2, x = Words.Width * WordSide + (WordSide == 0 ? 1 : 0);
        for (; size > 13; size -= 1) using (Font f = Ink.Font(size, heavy)) if (Ink.Wide(g, one, f, 0) <= room) break;
        float up = two == "" ? 0 : room < 110 ? 9 : three != "" ? 17 : 12, low = one.IndexOfAny("gjpqyQ".ToCharArray()) >= 0 ? size * .12f : 0;
        using (Font f = Ink.Font(size, heavy)) Ink.Spaced(g, one, f, big, x, Ink.Middle(f, mid - up), 0, WordSide);
        if (two != "") using (Font f = Ink.Font(room < 110 ? 12 : 13.8f)) Ink.Spaced(g, two, f, small, x, Ink.Middle(f, mid - up + size * .36f + low + (room < 110 ? 13 : 16)), 0, WordSide);
        if (three != "") using (Font f = Ink.Font(12.6f)) Ink.Spaced(g, three, f, small, x, Ink.Middle(f, mid - up + size * .36f + low + 35), 0, WordSide);
    }

    // ---- The parts. `k` is the scale here, because each control has its own places.

    /// <summary>How round the corners of boxes and buttons are.</summary>
    public float Corner = 3;
    public virtual GraphicsPath Box(RectangleF r, float k) { return Corner <= 0 ? Plain(r) : Ink.Box(r, Math.Min(Corner * k, Math.Min(r.Width, r.Height) / 2)); }
    protected static GraphicsPath Plain(RectangleF r) { GraphicsPath p = new GraphicsPath(); p.AddRectangle(r); return p; }
    /// <summary>How much of a large button stays free at each side of its words.</summary>
    public float Edge = 9;
    /// <summary>The shape of a large button. `right`: it is the second one.</summary>
    public virtual GraphicsPath Button(RectangleF r, float k, bool right) { return Box(r, k); }
    /// <summary>A mark that is on or off, or in between while it changes. `on`: 0 to 1. `seen`: how strong all of it is.</summary>
    public virtual void Mark(Graphics g, float x, float y, float r, double on, Color c, Color off, double seen)
    {
        if (on < 1) using (Pen p = new Pen(Ink.Fade(off, seen * (1 - on)), r * .26f)) g.DrawEllipse(p, x - r * .8f, y - r * .8f, r * 1.6f, r * 1.6f);
        if (on > 0) using (SolidBrush b = new SolidBrush(Ink.Fade(c, seen * on))) { float s = r * (float)(.6 + .4 * on); g.FillEllipse(b, x - s, y - s, 2 * s, 2 * s); }
    }
    /// <summary>How wide a switch is.</summary>
    public float Knob = 38;
    /// <summary>A switch that ends at `right`. `at`: 0 off, 1 on.</summary>
    public virtual void Switch(Graphics g, float right, float y, float k, double at, Color c, bool lit, double seen)
    {
        float w = 34 * k, h = 18 * k, d = 12 * k, x = right - w + 3 * k + (float)at * (w - d - 6 * k);
        using (GraphicsPath p = Ink.Box(new RectangleF(right - w, y - h / 2, w, h), h / 2)) using (SolidBrush b = new SolidBrush(Ink.Mix(Ink.Mix(Ink.Back, Ink.Line, .6), c, at * .9 * seen))) using (Pen l = new Pen(lit ? Ink.Dim : Ink.Mix(Ink.Line, Ink.Dim, .3), k)) { g.FillPath(b, p); if (at < 1 || lit) g.DrawPath(l, p); }
        using (SolidBrush b = new SolidBrush(Ink.Fade(Ink.Mix(Ink.Dim, Ink.On(c), at), seen))) g.FillEllipse(b, x, y - d / 2, d, d);
    }
    /// <summary>The line of a slider: from `x0` to `x1`, and the knob at `x`.</summary>
    public virtual void Slide(Graphics g, float x0, float x1, float x, float y, float k, Color c, bool on, bool focus)
    {
        using (Pen back = new Pen(Ink.Line, 2 * k)) g.DrawLine(back, x0, y, x1, y); using (Pen p = new Pen(on ? c : Ink.Dim, 2 * k)) g.DrawLine(p, x0, y, x, y);
        Handle(g, x, y, k, c, on, focus);
    }
    protected virtual void Handle(Graphics g, float x, float y, float k, Color c, bool on, bool focus)
    {
        if (focus) using (SolidBrush b = new SolidBrush(Ink.Fade(c, .35))) g.FillEllipse(b, x - 11 * k, y - 11 * k, 22 * k, 22 * k);
        using (SolidBrush b = new SolidBrush(on ? Ink.Text : Ink.Dim)) g.FillEllipse(b, x - 6.5f * k, y - 6.5f * k, 13 * k, 13 * k);
    }
    /// <summary>What shows below the open page or mode. `x`, `wide`: the name. `y`: just below its letters. `mode`: it is one of the modes.</summary>
    public virtual void Under(Graphics g, float x, float wide, float y, float k, Color c, bool mode) { using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, x, y, wide, (mode ? 2 : 1.6f) * k); }
    /// <summary>The name of a mode. `state`: 0 nothing runs there, 1 it runs, 2 it needs a look. `lamp`: the color of that.</summary>
    public virtual void Mode(Graphics g, int mode, string name, RectangleF r, float k, bool lit, bool over, int state, Color own, Color lamp)
    {
        float wide, x; Color c = lit || over ? Ink.Text : Ink.Dim; using (Font f = Ink.Font(ModeSize * k)) { wide = Ink.Wide(g, name, f, 0); x = (r.Width - wide) * ModeSide[mode]; Ink.Spaced(g, name, f, c, x, Ink.Middle(f, 17 * k), 0, 0); }
        if (lit) Under(g, x, wide, 29 * k, k, own, true); if (state > 0) Lamp(g, ModeSide[mode] == 1 ? x - 9 * k : x + wide + 9 * k, 17.5f * k, k, lamp);
    }
    protected static void Lamp(Graphics g, float x, float y, float k, Color c) { using (SolidBrush b = new SolidBrush(Ink.Fade(c, .25))) g.FillEllipse(b, x - 5 * k, y - 5 * k, 10 * k, 10 * k); using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, x - 2.6f * k, y - 2.6f * k, 5.2f * k, 5.2f * k); }
    /// <summary>The ground of a field.</summary>
    public virtual void Field(Graphics g, RectangleF r, float k, Color line, float thick, double fill, Color with)
    {
        using (GraphicsPath p = Box(r, k)) using (SolidBrush b = new SolidBrush(Ink.Fade(Ink.Text, .035))) using (SolidBrush more = new SolidBrush(Ink.Fade(with, fill))) using (Pen l = new Pen(line, thick * k)) { g.FillPath(b, p); if (fill > 0) g.FillPath(more, p); g.DrawPath(l, p); }
    }
    /// <summary>The chosen one of two choices, or the chosen row of a list, on its field.</summary>
    public virtual void Chosen(Graphics g, RectangleF r, float k, Color c, bool row) { if (row) using (SolidBrush b = new SolidBrush(Ink.Fade(Ink.Text, .12))) g.FillRectangle(b, r); using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, r.X, r.Y, (row ? 2 : 3) * k, r.Height); }
    /// <summary>A boost that is missing, at its name.</summary>
    public virtual void Missing(Graphics g, float x, float wide, float y, float k) { }
}

/// <summary>What moves is put together here, in the memory of Windows, and copied to the window at once. Windows copies and mixes pictures many times quicker than .NET does.</summary>
class Canvas : IDisposable
{
    /// <summary>For lines and shapes, in the places of the window at 100 %.</summary>
    public Graphics G { get; private set; }
    /// <summary>The scale.</summary>
    public float K { get; private set; }
    Dib dib; Rectangle at;
    public int P(float n) { return (int)Math.Round(n * K); }

    /// <summary>Begins a picture of this part of the window, with the ground in it. `from`: which place of the window is 0, 0 for what is drawn now.</summary>
    public void Begin(Rectangle part, float k, Bitmap ground, Point from = default(Point))
    {
        if (dib == null || dib.W != part.Width || dib.H != part.Height) { Dispose(); dib = new Dib(part.Width, part.Height); G = Graphics.FromImage(dib.Picture); }
        K = k; at = new Rectangle(part.X - from.X, part.Y - from.Y, part.Width, part.Height); G.ResetTransform(); G.ResetClip(); G.CompositingMode = CompositingMode.SourceOver; Ink.Smooth(G); G.TranslateTransform(-at.X, -at.Y); G.ScaleTransform(k, k);
        G.Flush(FlushIntention.Sync); BitBlt(dib.Dc, 0, 0, part.Width, part.Height, Of(ground).Dc, part.X, part.Y, 0xCC0020); GdiFlush();
    }
    /// <summary>A picture whose colors are laid over what is there. The places are real pixels of the window: `c.P(x)`. `strong`: 0 to 1.</summary>
    public void Put(Bitmap b, int x, int y, double strong = 1) { Put(b, new Rectangle(x, y, b.Width, b.Height), new Rectangle(0, 0, b.Width, b.Height), strong); }
    /// <summary>Only a part of the picture. When `to` has another size than `from`, it is stretched, without being smooth.</summary>
    public void Put(Bitmap b, Rectangle to, Rectangle from, double strong = 1)
    {
        to.Offset(-at.X, -at.Y); if (strong <= 0) return;
        // Windows refuses places outside of a picture.
        if (to.Size == from.Size)
        {
            Rectangle all = Rectangle.Intersect(to, new Rectangle(0, 0, dib.W, dib.H)); all.Intersect(new Rectangle(to.X - from.X, to.Y - from.Y, b.Width, b.Height)); if (all.Width <= 0 || all.Height <= 0) return;
            from = new Rectangle(from.X + all.X - to.X, from.Y + all.Y - to.Y, all.Width, all.Height); to = all;
        }
        else { from.Intersect(new Rectangle(0, 0, b.Width, b.Height)); if (from.Width <= 0 || from.Height <= 0 || to.Width <= 0 || to.Height <= 0) return; }
        G.Flush(FlushIntention.Sync); AlphaBlend(dib.Dc, to.X, to.Y, to.Width, to.Height, Of(b).Dc, from.X, from.Y, from.Width, from.Height, new Sheet.Blend { Alpha = (byte)Math.Min(255, 255 * strong), Format = 1 }); GdiFlush();
    }
    /// <summary>The same picture only inside of a shape, such as words that change their color where a shadow lies. This is slow: only for small ones.</summary>
    public void Put(Bitmap b, int x, int y, GraphicsPath only, bool outside)
    {
        GraphicsState was = G.Save(); G.SetClip(only, outside ? CombineMode.Exclude : CombineMode.Intersect); G.ResetTransform(); G.PixelOffsetMode = PixelOffsetMode.None; G.InterpolationMode = InterpolationMode.NearestNeighbor;
        G.DrawImage(b, new Rectangle(x - at.X, y - at.Y, b.Width, b.Height), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel); G.Restore(was);
    }
    /// <summary>Copies it to the window, whose place 0, 0 is `to` there.</summary>
    public void End(Graphics g, Point to = default(Point))
    {
        G.Flush(FlushIntention.Sync); GdiFlush(); IntPtr dc = g.GetHdc(); try { BitBlt(dc, at.X + to.X, at.Y + to.Y, at.Width, at.Height, dib.Dc, 0, 0, 0xCC0020); } finally { g.ReleaseHdc(dc); }
    }
    public void Dispose() { if (G != null) G.Dispose(); if (dib != null) dib.Dispose(); G = null; dib = null; }

    /// <summary>The pictures as Windows needs them. A picture that is thrown away or changed has to be forgotten.</summary>
    static readonly Dictionary<Bitmap, Dib> known = new Dictionary<Bitmap, Dib>();
    static Dib Of(Bitmap b)
    {
        Dib d; if (known.TryGetValue(b, out d)) return d;
        d = new Dib(b.Width, b.Height); using (Graphics g = Graphics.FromImage(d.Picture)) { g.CompositingMode = CompositingMode.SourceCopy; g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.None; g.DrawImage(b, new Rectangle(0, 0, b.Width, b.Height), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel); g.Flush(FlushIntention.Sync); }
        return known[b] = d;
    }
    /// <summary>A new picture that both know from the start, so that nothing has to be copied. For large ones that are used with `Put` or as a ground.</summary>
    public static Bitmap New(int w, int h) { Dib d = new Dib(Math.Max(1, w), Math.Max(1, h)); known[d.Picture] = d; return d.Picture; }
    public static void Forget(Bitmap b) { Dib d; if (b != null && known.TryGetValue(b, out d)) { known.Remove(b); d.Dispose(); } }
    /// <summary>How many it knows, for the tests.</summary>
    internal static int Known { get { return known.Count; } }

    /// <summary>A picture that both can draw on: .NET through `Picture`, Windows through `Dc`.</summary>
    class Dib : IDisposable
    {
        public readonly int W, H; public readonly Bitmap Picture; public readonly IntPtr Dc; readonly IntPtr bits, before;
        public Dib(int w, int h)
        {
            W = w; H = h; Head head = new Head { Size = 40, Width = w, Height = -h, Planes = 1, Bits = 32 }; IntPtr memory; Dc = CreateCompatibleDC(IntPtr.Zero);
            bits = CreateDIBSection(Dc, ref head, 0, out memory, IntPtr.Zero, 0); if (bits == IntPtr.Zero) throw new OutOfMemoryException("no picture of " + w + " x " + h); before = SelectObject(Dc, bits); Picture = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, memory);
        }
        public void Dispose() { Picture.Dispose(); SelectObject(Dc, before); DeleteObject(bits); DeleteDC(Dc); }
    }
    [StructLayout(LayoutKind.Sequential)] struct Head { public int Size, Width, Height; public short Planes, Bits; public int Kind, Bytes, X, Y, Used, Main; }
    [DllImport("gdi32.dll")] static extern bool GdiFlush();
    [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc, ref Head head, int use, out IntPtr memory, IntPtr section, int offset);
    [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr to, int x, int y, int w, int h, IntPtr from, int fx, int fy, int how);
    [DllImport("msimg32.dll")] static extern bool AlphaBlend(IntPtr to, int x, int y, int w, int h, IntPtr from, int fx, int fy, int fw, int fh, Sheet.Blend how);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr what);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr what);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
}
