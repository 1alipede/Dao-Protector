using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

/// <summary>The page with the tips. It lies over everything like the settings, and is reached from there.</summary>
public partial class App
{
    /// <summary>The tips are open. Then `Setup` is true too.</summary>
    internal bool Tips { get; private set; }
    internal readonly SmallButton hints = new SmallButton { Text = "Tips", AccessibleName = "Tips and Fixes" };
    internal readonly TabButton[] topics = Tip.Pages.Select(p => new TabButton { Text = p }).ToArray();
    internal readonly TipsView guide = new TipsView();
    /// <summary>The page that is open there.</summary>
    internal int Topic { get; private set; }

    void HearTips()
    {
        Controls.Add(hints); Controls.AddRange(topics); Controls.Add(guide); tip.SetToolTip(hints, "How to use everything, and what to do when something does not work.");
        hints.Click += (s, e) => Blend(() => { Topic = mode + 1; Advise(true); });
        for (int i = 0; i < topics.Length; i++) { int n = i; topics[n].Click += (s, e) => { if (Topic != n) Blend(() => { Topic = n; Advise(true); }); }; }
    }
    /// <summary>Back: from the tips to the settings, and from there to the app.</summary>
    void Backward() { if (Tips) Blend(() => Advise(false)); else Gear(false); }
    /// <summary>Opens the tips over the settings, or goes back to them.</summary>
    void Advise(bool on)
    {
        bool was = Tips; Tips = on; guide.Still = Still; if (on) guide.Show(Topic, Topic == 0 ? Ink.Jade : Ink.Own(Topic - 1));
        for (int n = 0; n < topics.Length; n++) { topics[n].Glow = n == 0 ? Ink.Jade : Ink.Own(n - 1); topics[n].Set(on && n == Topic, 0, false); }
        ShowPage(); if (on != was) ActiveControl = on ? (Control)guide : back; Invalidate(); Tick();
    }
    void LayTips()
    {
        hints.Bounds = Area(342, 48, 76, 26); guide.K = k; guide.Bounds = Area(22, 134, 396, 584);
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
        {
            TabButton[] all = topics.Where((t, n) => n == 0 || Kind.Has(n - 1)).ToArray(); float[] wide = all.Select(t => t.Need(g, k) / k).ToArray(); float gap = (396 - wide.Sum()) / (all.Length - 1), x = 22;
            for (int n = 0; n < all.Length; n++) { all[n].Bounds = Area(x - 7, 91, wide[n] + 14, 30); x += wide[n] + gap; }
        }
    }
}
