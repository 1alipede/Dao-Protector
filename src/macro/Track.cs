using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Macros
{
    /// <summary>Key down and up, button down and up, the wheel, the pointer goes to a place, the mouse moves by some way while the game holds the pointer.</summary>
    public enum Do { Down, Up, Press, Release, Wheel, Move, Turn }

    /// <summary>One input of a macro.</summary>
    public struct Act
    {
        public const int Left = 0, Right = 1, Middle = 2;
        /// <summary>Milliseconds after the start.</summary>
        public int At;
        public Do Do;
        /// <summary>Keys: the place of the key on the keyboard (scan code), with 0xE000 for the extended ones. Buttons: 0 left, 1 right, 2 middle, 3 and 4 the ones at the side. Wheel: how far, 120 is one notch.</summary>
        public int Code;
        /// <summary>A place in the game, or how far the mouse moved.</summary>
        public int X, Y;
        public bool IsKey { get { return Do == Do.Down || Do == Do.Up; } }
        /// <summary>It goes to the window under the pointer.</summary>
        public bool IsClick { get { return Do == Do.Press || Do == Do.Wheel; } }
        /// <summary>What the user calls an input: a key, a click or a turn of the wheel.</summary>
        public bool Counts { get { return Do == Do.Down || IsClick; } }
        /// <summary>The same key or the same button.</summary>
        public bool Same(Act o) { return IsKey == o.IsKey && Code == o.Code; }
    }

    /// <summary>A whole macro, and how it looks as a text file.</summary>
    public class Track
    {
        public const int MaxMs = 30 * 60 * 1000, MaxActs = 120000, MinMs = 50;
        const string Title = "Dao Protector macro, version ";
        const int Version = 1, MaxBytes = 8 << 20;
        static readonly string[] Buttons = { "left", "right", "middle", "side1", "side2" };

        /// <summary>How long one round takes, and the size of the game that the places belong to.</summary>
        public int Length, W, H;
        public List<Act> Acts = new List<Act>();
        public int Inputs { get { int n = 0; foreach (Act a in Acts) if (a.Counts) n++; return n; } }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetKeyNameText(int key, StringBuilder name, int size);

        /// <summary>The Windows keys, Print Screen and the special keys for mail, browser, sleep and power never belong to the game, and a macro from somebody else could do harm with them.</summary>
        public static bool KeyAllowed(int code)
        {
            if (code >> 8 == 0) return code > 0 && code < 0x7F && code != 0x54;
            return code >> 8 == 0xE0 && Array.IndexOf(new[] { 0x1C, 0x1D, 0x35, 0x38, 0x47, 0x48, 0x49, 0x4B, 0x4D, 0x4F, 0x50, 0x51, 0x52, 0x53 }, code & 0xFF) >= 0;
        }

        /// <summary>Only for people who read the file.</summary>
        static string KeyName(int code)
        {
            StringBuilder s = new StringBuilder(64);
            return GetKeyNameText((code & 0xFF) << 16 | (code > 0xFF ? 1 << 24 : 0), s, 64) > 0 ? " ; " + s : "";
        }

        public void Write(TextWriter to)
        {
            to.WriteLine(Title + Version);
            to.WriteLine("; Each line: milliseconds after the start, what happens, and where in the game (x and y).");
            to.WriteLine("; Keys are written as their place on the keyboard. Everything after a ; is only a note.");
            to.WriteLine("size " + W + " " + H);
            to.WriteLine("length " + Length);
            foreach (Act a in Acts)
            {
                string s = a.At + " " + a.Do.ToString().ToLowerInvariant() + " ";
                if (a.IsKey) s += a.Code.ToString("X2") + KeyName(a.Code);
                else s += (a.Do == Do.Press || a.Do == Do.Release ? Buttons[a.Code] + " " : a.Do == Do.Wheel ? a.Code + " " : "") + a.X + " " + a.Y;
                to.WriteLine(s);
            }
        }

        /// <summary>Reads a file, which may come from somebody else, so nothing in it is taken on trust. Throws a FormatException with one sentence for the user.</summary>
        public static Track Read(string path)
        {
            string name = "\"" + Path.GetFileNameWithoutExtension(path) + "\"";
            int n = 0;
            using (FileStream file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
            {
                if (file.Length > MaxBytes) throw new FormatException(name + " is too large for a macro.");
                StreamReader from = new StreamReader(file, Encoding.UTF8);
                string line = from.ReadLine();
                if (line == null || !line.StartsWith(Title, StringComparison.Ordinal)) throw new FormatException(name + " is not a macro of this app.");
                if (line.Trim() != Title + Version) throw new FormatException(name + " was made by another version of this app.");
                Track t = new Track(); int last = 0;
                try
                {
                    for (n = 2; (line = from.ReadLine()) != null; n++)
                    {
                        int note = line.IndexOf(';');
                        string[] w = (note < 0 ? line : line.Substring(0, note)).Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                        if (w.Length == 0) continue;
                        if (w[0] == "size") { Words(w, 3); t.W = Number(w[1], 200, 16384); t.H = Number(w[2], 150, 16384); continue; }
                        if (w[0] == "length") { Words(w, 2); t.Length = Number(w[1], MinMs, MaxMs); continue; }
                        if (t.W == 0 || t.Length == 0 || t.Acts.Count > MaxActs + 1000) throw new FormatException();      // 1000: what was held at the end is let go after the last input
                        Act a = Line(w, t);
                        if (a.At < last) throw new FormatException();
                        last = a.At;
                        t.Acts.Add(a);
                    }
                }
                catch (FormatException) { throw new FormatException(name + " is damaged in line " + n + ", so it was not opened."); }
                if (t.Inputs == 0) throw new FormatException(name + " is damaged: it has no inputs.");
                return t;
            }
        }
        static Act Line(string[] w, Track t)
        {
            if (w.Length < 3) throw new FormatException();
            Act a = new Act { At = Number(w[0], 0, t.Length) }; int k = 2;
            switch (w[1])
            {
                case "down": case "up":
                    a.Do = w[1] == "down" ? Do.Down : Do.Up; Words(w, 3);
                    if (!int.TryParse(w[2], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out a.Code) || !KeyAllowed(a.Code)) throw new FormatException();
                    return a;
                case "press": case "release":
                    a.Do = w[1] == "press" ? Do.Press : Do.Release;
                    a.Code = Array.IndexOf(Buttons, w[k++]);
                    if (a.Code < 0) throw new FormatException();
                    break;
                case "wheel": a.Do = Do.Wheel; a.Code = Number(w[k++], -12000, 12000); break;
                case "move": a.Do = Do.Move; break;
                case "turn": a.Do = Do.Turn; break;
                default: throw new FormatException();
            }
            Words(w, k + 2);
            bool turn = a.Do == Do.Turn;
            a.X = Number(w[k], turn ? -30000 : 0, turn ? 30000 : t.W - 1);
            a.Y = Number(w[k + 1], turn ? -30000 : 0, turn ? 30000 : t.H - 1);
            return a;
        }
        static void Words(string[] w, int n) { if (w.Length != n) throw new FormatException(); }
        static int Number(string s, int least, int most)
        {
            int v;
            if (!int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v) || v < least || v > most) throw new FormatException();
            return v;
        }
    }
}
