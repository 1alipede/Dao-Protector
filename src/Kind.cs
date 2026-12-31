using System;
using System.Linq;

/// <summary>Which parts this build has. "build.ps1 -Lite" leaves alchemy out: neither its buttons nor the code that plays it is in that program.</summary>
static class Kind
{
#if LITE
    public static readonly bool Lite = true;
#else
    public static readonly bool Lite = false;
#endif
    /// <summary>The modes in the order of their tabs, and the hotkeys that belong to them.</summary>
    public static readonly int[] Modes = Lite ? new[] { App.Cultivate, App.Mimic } : new[] { App.Cultivate, App.Refine, App.Mimic };
    public static bool Has(int mode) { return Modes.Contains(mode); }
    public static bool HasKey(int hot) { return hot >= 2 || !Lite; }
    /// <summary>The mode after this one, for the button in the small window.</summary>
    public static int Next(int mode) { return Modes[(Array.IndexOf(Modes, mode) + 1) % Modes.Length]; }
    /// <summary>The place of its tab. With two parts Macro stands at the right edge, or right after Cultivation where the tabs stand close together or one below the other.</summary>
    public static int Place(int mode) { return Lite && mode == App.Mimic && (Ink.Look.ModeSide[2] != 1 || Ink.Look.Modes[0].X == Ink.Look.Modes[2].X) ? App.Refine : mode; }
    static readonly string[][] Words =
    {
        new[] { " Alchemy and Macro can share a key: then it works for the one that is open.", "" }, new[] { "The watch, alchemy and the macros work", "The watch and the macros work" }, new[] { "in the middle of a brew or a macro", "in the middle of a macro" },
        new[] { "while you play, brew or run a macro", "while you play or run a macro" }, new[] { "while you play, while you are in a brew and while a macro", "while you play and while a macro" }
    };
    /// <summary>An explanation without the parts that this build does not have.</summary>
    public static string Say(string text) { if (Lite) foreach (string[] w in Words) text = text.Replace(w[0], w[1]); return text; }
}
