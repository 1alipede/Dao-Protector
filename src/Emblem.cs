using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

/// <summary>What the icon says. Rest: nothing goes on. Runs: a mode does something. Look: something needs the user.</summary>
public enum IconMood { Rest, Runs, Look }

/// <summary>The icon of the window and of the taskbar: someone who cultivates, guarded by swords, in the style of the theme. A dot at its corner says what goes on.
/// The pictures are src/theme/icon-(theme)-(size).png. The small ones are drawings of their own, with fewer and bolder parts.</summary>
class Emblem
{
    static readonly int[] Sizes = { 16, 20, 24, 32, 40, 48, 256 };
    string theme = ""; IconMood mood; bool bright = true; double time;

    /// <summary>Goes on by some seconds. True when it looks different now. `still`: it does not beat.</summary>
    public bool Tick(double seconds, string theme, IconMood mood, bool still)
    {
        time = mood == this.mood ? time + seconds : 0; bool now = still || mood != IconMood.Look || time % 1 < .5;
        if (theme == this.theme && mood == this.mood && now == bright) return false;
        this.theme = theme; this.mood = mood; bright = now; return true;
    }

    readonly Dictionary<string, IntPtr> icons = new Dictionary<string, IntPtr>();
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
    /// <summary>It stays until Free, because Windows does not copy it.</summary>
    public IntPtr ToIcon(int size)
    {
        string key = theme + mood + bright + size; IntPtr h; if (icons.TryGetValue(key, out h)) return h;
        using (Bitmap b = Make(size)) return icons[key] = b.GetHicon();
    }
    public void Free() { foreach (IntPtr h in icons.Values) DestroyIcon(h); icons.Clear(); }

    internal Bitmap Make(int size)
    {
        Bitmap b = new Bitmap(size, size, PixelFormat.Format32bppArgb); int from = Sizes.FirstOrDefault(s => s >= size); if (from == 0) from = 256;
        using (Graphics g = Graphics.FromImage(b)) using (Stream s = typeof(Emblem).Assembly.GetManifestResourceStream("icon-" + theme.ToLowerInvariant() + "-" + from + ".png")) using (Bitmap p = new Bitmap(s))
        {
            g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.SmoothingMode = SmoothingMode.AntiAlias;
            if (from == size) g.DrawImage(p, new Rectangle(0, 0, size, size), 0, 0, size, size, GraphicsUnit.Pixel); else { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(p, new Rectangle(0, 0, size, size)); }
            if (mood == IconMood.Rest) return b;
            // The dot, with a dark edge around it so that it can be seen on everything.
            float r = Math.Max(2.6f, size * .13f), x = size - r - size * .04f; Color c = mood == IconMood.Runs ? Color.FromArgb(120, 200, 120) : bright ? Color.FromArgb(255, 70, 50) : Color.FromArgb(120, 34, 26);
            using (SolidBrush edge = new SolidBrush(Color.FromArgb(230, 12, 12, 14))) g.FillEllipse(edge, x - r - size * .04f, x - r - size * .04f, 2 * r + size * .08f, 2 * r + size * .08f); using (SolidBrush dot = new SolidBrush(c)) g.FillEllipse(dot, x - r, x - r, 2 * r, 2 * r);
        }
        return b;
    }
}
