using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

/// <summary>One tip: what to do or what is wrong, and one or two sentences about it. `Fix`: it helps when something does not work.</summary>
class Tip
{
    public readonly string Head, Text; public readonly bool Fix;
    Tip(bool fix, string head, string text) { Fix = fix; Head = head; Text = text; }

    /// <summary>The pages of the tips: one for the whole app, and one for each part in the order of the tabs at the top.</summary>
    public static readonly string[] Pages = { "General", "Cultivation", "Alchemy", "Macro", "Boss" };
    public const string Use = "Use it right", Mend = "If something does not work";
    static Tip Do(string head, string text) { return new Tip(false, head, text); }
    static Tip If(string head, string text) { return new Tip(true, head, text); }
    /// <summary>The page on GitHub has the same ones. A test compares them.</summary>
    public static readonly Tip[][] All =
    {
        new[]
        {
            Do("Rest the mouse on the small i", "It tells what each function does."),
            Do("Keep Roblox open, not minimized", "While you train it may lie behind other windows. The app cannot see a minimized game."),
            Do("Use UI Scale 100% in the game", "From 80% to 120% works too, but 100% is the safest."),
            If("The app reads nothing", "Windows needs English for that. Add it under Settings > Time & language > Language."),
            If("Everything comes twice", "Close Cultivation Watcher and Cauldron Keeper. This app does their work."),
            If("No message in Discord", "Press Send a Test on a Discord page. If it fails, copy the webhook link again."),
            If("A key does nothing", "Another program may use it, so choose another one. A key that parts share works only for the part that is open."),
            If("The PC gets slow", "Turn on Performance Mode in the settings."),
        },
        new[]
        {
            Do("Zoom in", "You should be able to read the gains yourself. From far away the app misses many."),
            Do("Keep Qi and Physique in your toolbar", "When your training stops, Anti AFK presses the one that you trained last."),
            Do("Leave the mouse alone", "Pills, herbs, rewards and cards begin only while you do not play. They stop when you move the mouse."),
            Do("Press Pause when you want to play", "Walking pauses it too. After that it goes back to your training if Anti AFK is on."),
            If("Alerts while you train", "Zoom in and close the menus of the game, or choose a longer time at Alert After."),
            If("Auto Pills takes nothing", "Read what stands beside its switch. It needs Supreme pills in your Medicine Pouch, and under Wait for Boosts only boosts that you really get."),
            If("The boosts cannot be read", "The game has a button for its list only while you have more than five."),
        },
        new[]
        {
            Do("Press Start first, then begin the pill", "Keep Roblox in front until the pill is done. A ring that closes while you are in another window is a Miss."),
            Do("Make a cheap pill first", "The app learns your timing from the first rings, and keeps it until you close it."),
            Do("Keep the game at an even 60 FPS", "Close heavy programs. A freeze right before a ring closes can cost it."),
            Do("Keep the circle free", "No other window may lie on the rings, the fire bar or the result."),
            If("It does not see the brew", "Press Check View while the minigame is open, and use UI Scale 100%."),
            If("Rings come out Good", "That is normal for the first ones and for high grades. Even frames and a stable connection help."),
            If("Repeat stops by itself", "You are out of herbs, or your inventory is full."),
        },
        new[]
        {
            Do("Start from the same place", "Use the same camera, zoom and window size as in the recording. A macro does not see the game."),
            Do("Take your time while you record", "Wait a moment after each click, so that a menu that opens slowly does no harm."),
            Do("Play it once before you repeat it", "Then you see at once whether it hits everything."),
            Do("Type no password while you record", "Everything that you type in Roblox is recorded, also in its chat."),
            If("It clicks beside the button", "Make the game as large as it was, or record again."),
            If("It only waits", "Roblox must be in front, and nothing may cover the place of the next click."),
            If("Clicks are missing", "Some touchpads cannot be recorded. Use a mouse."),
        },
        new[]
        {
            Do("Start at the gate or in the arena", "It goes in by itself. The way to the ticket is known only for Han Bi-Ryeong."),
            Do("Choose your skills", "Put the keys of your attacks on the page Skills. They are pressed all the time."),
            Do("Take a difficulty that you can win", "The app attacks and plays the skill checks, but it does not dodge."),
            Do("Look at Tickets at Most", "It burns real Boss Summon Tickets, but never more than that after each Start. All the way right it uses all of them."),
            Do("Hands off while it fights", "It needs your mouse and keys. Keep Roblox in front, and do not leave the chat open for typing."),
            If("It cannot find the ticket", "Nothing may cover the middle of the game. Or walk to the ticket yourself and press Start."),
            If("The pity could not be read", "Do not touch the mouse while the Bestiary is open, and use UI Scale 100%."),
            If("Another boss", "The app uses your skills, the lock and Skip there, but it does not know its skill checks."),
        },
    };
}

/// <summary>The tips of one page, one below the other. The mouse wheel and the arrow keys go down when there are more than fit.</summary>
class TipsView : Control
{
    /// <summary>The scale of the window.</summary>
    public float K = 1;
    /// <summary>It jumps to its place in place of gliding.</summary>
    public bool Still;
    Tip[] tips = new Tip[0]; Color glow = Color.White; float at, aim; readonly Timer glide = new Timer { Interval = 15 };
    public TipsView()
    {
        TabStop = true; BackColor = Ink.Back; AccessibleRole = AccessibleRole.List;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
        glide.Tick += (s, e) => { at += (aim - at) * .28f; if (Math.Abs(aim - at) < .6f) { at = aim; glide.Stop(); } Invalidate(); };
    }
    protected override void Dispose(bool all) { if (all) glide.Dispose(); base.Dispose(all); }
    public void Show(int page, Color glow) { tips = Tip.All[page]; this.glow = glow; at = aim = 0; glide.Stop(); AccessibleName = "Tips: " + Tip.Pages[page]; Invalidate(); }
    /// <summary>How far down it is, and how far it can go.</summary>
    internal float At { get { return aim; } }
    internal float Limit { get { using (Graphics g = CreateGraphics()) return Math.Max(0, Put(g, false, 0) - Height); } }
    public void Roll(float way) { aim = Math.Max(0, Math.Min(Limit, aim + way)); if (aim == at) return; if (Still) { at = aim; Invalidate(); } else glide.Start(); }
    public void Wheel(int delta) { Roll(-delta * .5f * K); }
    protected override bool IsInputKey(Keys key) { return key >= Keys.PageUp && key <= Keys.Down || base.IsInputKey(key); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        float way = e.KeyCode == Keys.Up ? -40 * K : e.KeyCode == Keys.Down ? 40 * K : e.KeyCode == Keys.PageUp ? -Height * .8f : e.KeyCode == Keys.PageDown ? Height * .8f : e.KeyCode == Keys.Home ? -99999 : e.KeyCode == Keys.End ? 99999 : 0;
        if (way != 0) Roll(way); base.OnKeyDown(e);
    }
    protected override void OnMouseDown(MouseEventArgs e) { Focus(); base.OnMouseDown(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override AccessibleObject CreateAccessibilityInstance() { return new Spoken(this); }
    class Spoken : ControlAccessibleObject
    {
        readonly TipsView v; public Spoken(TipsView v) : base(v) { this.v = v; }
        public override string Value { get { return string.Join("\r\n", v.tips.Select(t => t.Head + ". " + t.Text)); } set { } }
    }

    static List<string> Rows(Graphics g, string text, Font f, float wide)
    {
        List<string> all = new List<string>(); string row = "";
        foreach (string word in text.Split(' ')) { string more = row == "" ? word : row + " " + word; if (row != "" && Ink.Wide(g, more, f, 0) > wide) { all.Add(row); more = word; } row = more; }
        all.Add(row); return all;
    }
    /// <summary>Draws or only measures everything, and tells where it ends.</summary>
    float Put(Graphics g, bool draw, float y)
    {
        bool fix = false; float wide = Width - 10 * K;
        using (Font title = Ink.Font(12.5f * K), head = Ink.Font(14 * K), text = Ink.Font(12.8f * K))
            for (int n = 0; n < tips.Length; n++)
            {
                Tip t = tips[n];
                if (n == 0 || t.Fix != fix) { if (n > 0) y += 6 * K; fix = t.Fix; if (draw) Ink.Spaced(g, fix ? Tip.Mend : Tip.Use, title, fix ? Ink.Dim : glow, 0, Ink.Middle(title, y + 10 * K), 0, 0); y += 26 * K; }
                foreach (string row in Rows(g, t.Head, head, wide)) { if (draw) Ink.Spaced(g, row, head, Ink.Text, 0, Ink.Middle(head, y + 10 * K), 0, 0); y += 20 * K; }
                foreach (string row in Rows(g, t.Text, text, wide)) { if (draw) Ink.Spaced(g, row, text, Ink.Mix(Ink.Dim, Ink.Text, .25), 0, Ink.Middle(text, y + 8 * K), 0, 0); y += 16.5f * K; }
                y += 11 * K;
            }
        return y;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Ink.Clear(g, this); Ink.Smooth(g); base.OnPaint(e); float all = Put(g, true, -at), over = all + at - Height; if (over <= 0) return;
        float bar = Math.Max(24 * K, Height * Height / (over + Height)), down = (Height - bar) * Math.Min(1, at / over);
        using (SolidBrush b = new SolidBrush(Focused ? Ink.Jade : Ink.Mix(Ink.Line, Ink.Dim, .3))) g.FillRectangle(b, Width - 3 * K, down, 3 * K, bar);
    }
}
