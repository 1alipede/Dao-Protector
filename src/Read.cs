using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using Windows.Foundation;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace Alchemy
{
    /// <summary>What the words on the screen mean.</summary>
    public static class Say
    {
        static string Letters(string text, string other) { return Regex.Replace(text.ToLowerInvariant(), "[^a-z]+", other); }

        /// <summary>Which step the bottom line shows.</summary>
        public static Step Hint(string text)
        {
            string t = Letters(text, " ");
            if (Regex.IsMatch(t, "ring clo|as the ring|press as")) return Step.Ring;
            if (Regex.IsMatch(t, "feed the|the jade|in the jade|hold to feed")) return Step.Fire;
            if (Regex.IsMatch(t, @"\bcontinue\b")) return Step.Continue;
            if (Regex.IsMatch(t, @"\bskip\b")) return Step.Skip;
            return Step.None;
        }

        /// <summary>"again" for "Refine again", "refine" for "Refine", else null. Strict: nothing else is ever clicked.</summary>
        public static string Button(string text)
        {
            string t = Letters(text, "");
            return Regex.IsMatch(t, "^ref[il]neaga[il]n$") ? "again" : Regex.IsMatch(t, "^ref[il]ne$") ? "refine" : null;
        }

        /// <summary>"Need 1 more Crimson Qi Blossom". The 1 may read as I.</summary>
        public static bool NeedMore(string text) { return Regex.IsMatch(text, @"\bneed\s*[0-9Iil|]{1,3}\s*more\b", RegexOptions.IgnoreCase); }
        /// <summary>The rank-up panel after a brew: the player's own choice, never clicked.</summary>
        public static bool Breakthrough(string text) { return Regex.IsMatch(text, @"break\s*through", RegexOptions.IgnoreCase); }
        public static bool Tribulation(string text) { return Letters(text, "").Contains("tribulat"); }

        /// <summary>"Perfect", "Good", "Miss" or "". Light and rings behind the word hide some letters, so its core is enough.
        /// On 1200 pictures of 52 grades none was read as a wrong one.</summary>
        public static string Grade(string text)
        {
            string t = Letters(text.Replace('0', 'o'), "");
            return Regex.IsMatch(t, "erf|rfe|fec|effe") ? "Perfect" : t.Contains("oo") ? "Good" : Regex.IsMatch(t, "mis|iss|lis") ? "Miss" : "";
        }
    }

    /// <summary>Collects what several looks say about one finished pill. One look alone can misread a letter.</summary>
    public class PillNotes
    {
        readonly Dictionary<string, Dictionary<string, int>> votes = new Dictionary<string, Dictionary<string, int>>();
        // The same slip can come twice from the same picture. A number counts only when two of the three ways to prepare it (1, 2, 4) agree.
        readonly Dictionary<string, int> ways = new Dictionary<string, int>();

        void Vote(string what, string value, int way)
        {
            Dictionary<string, int> of; int n;
            if (!votes.TryGetValue(what, out of)) votes[what] = of = new Dictionary<string, int>();
            of.TryGetValue(value, out n); of[value] = n + 1;
            ways.TryGetValue(what + value, out n); ways[what + value] = n | way;
        }
        string Best(string what, bool sure)
        {
            Dictionary<string, int> of;
            if (!votes.TryGetValue(what, out of)) return "";
            // The enlarged picture alone reads names worst.
            List<KeyValuePair<string, int>> good = of.OrderByDescending(v => v.Value).ThenByDescending(v => (ways[what + v.Key] & 5) != 0).ToList();
            if (!sure) return good[0].Key;
            int w = ways[what + good[0].Key];
            return w == 1 || w == 2 || w == 4 || good.Count > 1 && good[0].Value == good[1].Value ? "" : good[0].Key;
        }

        /// <summary>The usual slips of the reader: "x2.()0", "x'2.25", "950/0".</summary>
        static string Clean(string line) { return Regex.Replace(line.Replace("()", "0"), "['\u2019`]", "").Replace("0/0", "%").Replace("O/0", "%"); }
        /// <summary>Digits that read as letters: "xl0.00", "x9,1O". Null when it is not a plain number after that.</summary>
        static string Digits(string text, string shape)
        {
            string d = Regex.Replace(Regex.Replace(text, "[lI|i]", "1"), "[Oo]", "0").Replace(',', '.').Replace(" ", "");
            return Regex.IsMatch(d, "^" + shape + "$") ? d : null;
        }
        /// <summary>"x9.10 for 6:30" at the start of a line: 910, else 0.</summary>
        public static int Times(string line)
        {
            Match m = Regex.Match(Clean(line), @"^\W*[xX\u00D7]\s*([0-9OolI|i]{1,3}\s?[.,]\s?[0-9OolI|i]{2})(?![0-9.,OolI|i])");
            string d = m.Success ? Digits(m.Groups[1].Value, @"[1-9]\d{0,2}\.\d\d") : null;
            return d == null ? 0 : int.Parse(d.Replace(".", ""));
        }
        static string Lasts(string line)
        {
            Match m = Regex.Match(Clean(line), @"\bfor\s+([0-9OolI|i]{1,2}(?::[0-9OolI|i]{2}){1,2})(?![0-9:OolI|i])");
            return (m.Success ? Digits(m.Groups[1].Value, @"\d{1,2}(:[0-5]\d){1,2}") : null) ?? "";
        }
        static int Purity(string line)
        {
            Match m = Regex.Match(Clean(line), @"(?:ity|pur[a-z1|]{2,3}y?)\s*([0-9OolI|]{1,3})\s*%", RegexOptions.IgnoreCase); int n;
            string d = m.Success ? Digits(m.Groups[1].Value, @"\d{1,3}") : null;
            return d != null && int.TryParse(d, out n) && n <= 100 ? n : -1;
        }

        /// <summary>The panel of a finished pill. The panel before a brew also has "x2.00 for 5:15", but says "Earth grade" and
        /// "at Medium quality", and no purity, mastery or "+5% longer". ("Medium Quality" alone is also the grade of a pill.)</summary>
        public static bool IsResult(List<Line> lines)
        {
            string all = string.Join("\n", lines.Select(l => l.Text));
            return lines.Any(l => Regex.IsMatch(Clean(l.Text), @"^\W*[xX\u00D7]\s*[0-9OolI|]")) && Regex.IsMatch(all, "mastery|purity|longer", RegexOptions.IgnoreCase)
                && !Regex.IsMatch(all, @"\bat \w+ quality|your best|perfect\s*:|\bgrade\b", RegexOptions.IgnoreCase);
        }
        public void Panel(List<Line> lines, int way)
        {
            lines = lines.OrderBy(l => l.Y).ToList();
            int name = lines.FindIndex(l => Regex.IsMatch(l.Text, @"\bPill\b"));
            foreach (Line l in lines)
            {
                int times = Times(l.Text);
                if (times > 0) Vote("times", times.ToString(), way);
                if (Regex.IsMatch(l.Text, @"^\W*[xX\u00D7]") && Lasts(l.Text) != "") Vote("lasts", Lasts(l.Text), way);
            }
            if (name < 0) return;
            Vote("name", Regex.Match(lines[name].Text, @"^\W*(.*?\bPill)\b").Groups[1].Value, way);
            if (Purity(lines[name].Text) >= 0) Vote("purity", Purity(lines[name].Text).ToString(), way);
            // The list of players can be read as part of the grade's line: only the first word counts, or "Medium Quality".
            Match title = Regex.Match(name > 0 ? lines[0].Text : "", "^[^A-Za-z]*([A-Z][a-z]{3,}(?: Quality)?)");
            if (title.Success) Vote("grade", title.Groups[1].Value, way);
        }
        /// <summary>"Flawless" and "Purity 95%" in the middle of the screen, before the panel.</summary>
        public bool Middle(string title, string below, int way)
        {
            Match m = Regex.Match(title, "^[^A-Za-z]*([A-Z][a-z]{3,}(?: Quality)?)[^A-Za-z]*$");
            if (m.Success) Vote("grade", m.Groups[1].Value, way);
            if (Purity(below) < 0) return false;
            Vote("purity", Purity(below).ToString(), way);
            return true;
        }

        public bool Sure { get { return Best("times", true) != ""; } }
        public Pill Pill()
        {
            string times = Best("times", true), purity = Best("purity", false);
            return new Pill { Name = Best("name", false), Grade = Best("grade", false), Purity = purity == "" ? -1 : int.Parse(purity), Times = times == "" ? 0 : int.Parse(times), Lasts = Best("lasts", true) };
        }
    }

    /// <summary>A line of text and its place in the picture.</summary>
    public class Line { public string Text; public int X, Y, W, H; }

    /// <summary>Reads text from a picture in memory with the reader that Windows brings along. Nothing leaves this PC.</summary>
    public class Reader
    {
        readonly OcrEngine engine;
        public Reader()
        {
            // The words of the game are English.
            try { engine = OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language("en-US")) ?? OcrEngine.TryCreateFromUserProfileLanguages(); }
            catch (Exception) { engine = null; }
        }
        public bool Works { get { return engine != null; } }

        OcrResult Read(Mask m)
        {
            if (engine == null || m.W < 8 || m.H < 8) return null;
            byte[] bytes = new byte[4 * m.W * m.H];
            for (int n = 0, i = 0; i < bytes.Length; n++, i += 4) { bytes[i] = bytes[i + 1] = bytes[i + 2] = m.On[n]; bytes[i + 3] = 255; }
            IBuffer data;
            using (DataWriter to = new DataWriter()) { to.WriteBytes(bytes); data = to.DetachBuffer(); }
            using (SoftwareBitmap soft = SoftwareBitmap.CreateCopyFromBuffer(data, BitmapPixelFormat.Bgra8, m.W, m.H, BitmapAlphaMode.Ignore))
            {
                IAsyncOperation<OcrResult> work = engine.RecognizeAsync(soft);
                for (int n = 0; work.Status == AsyncStatus.Started; n++)
                {
                    if (n > 2000) { work.Cancel(); throw new TimeoutException("The text reader took too long."); }
                    Thread.Sleep(1);
                }
                if (work.Status == AsyncStatus.Error) throw work.ErrorCode;
                return work.GetResults();
            }
        }

        public string Text(Mask m) { OcrResult r = Read(m); return r == null ? "" : r.Text; }

        // The box of a word is a Windows.Foundation.Rect. Its class lives in a part of .NET this program is not built with, so it is read by name.
        static PropertyInfo box, left, top, width, height;
        public List<Line> Lines(Mask m)
        {
            List<Line> all = new List<Line>();
            OcrResult r = Read(m);
            if (r == null) return all;
            foreach (OcrLine l in r.Lines)
            {
                double x0 = 1e9, y0 = 1e9, x1 = -1, y1 = -1;
                foreach (OcrWord w in l.Words)
                {
                    if (box == null) box = typeof(OcrWord).GetProperty("BoundingRect");
                    object b = box.GetValue(w, null);
                    if (height == null) { Type t = b.GetType(); left = t.GetProperty("X"); top = t.GetProperty("Y"); width = t.GetProperty("Width"); height = t.GetProperty("Height"); }
                    double x = Convert.ToDouble(left.GetValue(b, null)), y = Convert.ToDouble(top.GetValue(b, null));
                    x0 = Math.Min(x0, x); y0 = Math.Min(y0, y);
                    x1 = Math.Max(x1, x + Convert.ToDouble(width.GetValue(b, null))); y1 = Math.Max(y1, y + Convert.ToDouble(height.GetValue(b, null)));
                }
                if (x1 >= 0) all.Add(new Line { Text = l.Text, X = (int)x0, Y = (int)y0, W = (int)x1 - (int)x0, H = (int)y1 - (int)y0 });
            }
            return all;
        }

        /// <summary>Where the grade word is: always in the middle of the screen, whichever ring it belongs to (videos and live: 874-1044, 338-394
        /// at 1920x1008).</summary>
        public static Box GradeBox(double w, double h) { return new Box { X = (int)(w / 2 - .099 * h), Y = (int)(.3215 * h), W = (int)(.198 * h), H = (int)(.0855 * h) }; }

        /// <summary>Cuts the grade word out of a look that starts at x0, y0 of a game of w x h. Null when the look does not show all of it.</summary>
        public static Pic GradeWord(Pic look, int x0, int y0, int w, int h)
        {
            Box b = GradeBox(w, h);
            int x = b.X - x0, y = b.Y - y0;
            if (x < 0 || y < 0 || x + b.W > look.W || y + b.H > look.H) return null;
            Pic p = new Pic(); p.Size(b.W, b.H);
            for (int r = 0; r < b.H; r++) Array.Copy(look.Px, (y + r) * look.W + x, p.Px, r * b.W, b.W);
            return p;
        }
        /// <summary>The grade in a cut-out word, or "". The two ways miss different pictures.</summary>
        public string GradeIn(Eye eye, Pic word, bool ink)
        {
            Mask m = ink ? eye.GradeInk(word) : eye.Gray(word);
            return Say.Grade(Text(word.H < 65 ? Eye.Twice(m) : m));
        }
        public string GradeOf(Eye eye, Pic look, int x0, int y0, int w, int h)
        {
            Pic word = GradeWord(look, x0, y0, w, h);
            if (word == null) return "";
            string g = GradeIn(eye, word, true);
            return g != "" ? g : GradeIn(eye, word, false);
        }
    }
}
