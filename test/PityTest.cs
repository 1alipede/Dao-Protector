using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Cultivation;

/// <summary>The pity from the Bestiary: the whole way in a pretend game. Touches no real game and sends nothing. The pretend game is painted, so it needs no pictures of the real one.
/// Without a word it goes the way once. "names", "open", "odd", "wheel", "stops", "blind1" to "blind3", "size65" to "size135", "scale80" to "scale120", "small80", "pictures65" to "pictures125", "real65" to "real125" and "time" are the other parts. Pictures and real need the private pictures in test/menu and are left out without them. "live [folder] [numbers]" reads pictures of real visits, "show [folder]" saves pictures of the pretend game.</summary>
class PityTest
{
    static int bad, good;
    static void Is(object got, object want, string what)
    {
        if (Equals(got, want)) { good++; return; }
        bad++; Console.WriteLine("FAIL " + what + ":\n   got  " + got + "\n   want " + want);
    }

    /// <summary>Reads each picture only once, for a test that shows the same ones over and over. `Spent`: how long the reader worked.</summary>
    class Quick : Reader
    {
        readonly Dictionary<string, List<Word>> known = new Dictionary<string, List<Word>>(); public bool Forget; public Stopwatch Spent = new Stopwatch(); public int Times;
        public override List<Word> Words(Bitmap b)
        {
            if (Forget) { Spent.Start(); List<Word> all = base.Words(b); Spent.Stop(); Times++; return all; }
            BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); byte[] c = new byte[4 * b.Width * b.Height]; Marshal.Copy(d.Scan0, c, 0, c.Length); b.UnlockBits(d);
            string key = b.Size.ToString(); using (MD5 sum = MD5.Create()) key += Convert.ToBase64String(sum.ComputeHash(c)); List<Word> w; if (!known.TryGetValue(key, out w)) known[key] = w = base.Words(b);
            return w.Select(x => new Word { Text = x.Text, At = x.At }).ToList();
        }
    }
    static readonly Quick R = new Quick();

    /// <summary>One boss of the pretend game. `Drops`: "name;how many;chance;pity".</summary>
    class Foe { public string Name, Realm = "Loose Immortal", Kind = "Great Boss"; public int Slain; public string[] Drops; }
    static readonly string[] HanDrops = { "3B Spirit Stones;;Sure;", "Blood Shard;2-4;Sure;", "Beast Core;x2;Sure;", "Random Pills;;Sure;", "Aptitude Tokens;1-2;Sure;", "Ancestral Bloodstone;1-2;Sure;0/12", "Root Tokens;;Sure;", "Boss Summon Ticket;;4%;", "Dawn Plum Sword Canon (yours);;1 in 250;", "Plum Branch in Eternal Bloom;;1 in 625;27/250", "Robe of the Dawn Sky;;1 in 1,250;28/300", "Plum Blossom Petal Jar;;1 in 1,250;28/300" };
    const string HanRows = "Ancestral Bloodstone 0/12, Plum Branch in Eternal Bloom 27/250, Robe of the Dawn Sky 28/300, Plum Blossom Petal Jar 28/300", Han = "opened Han Bi-Ryeong 10: " + HanRows;
    static readonly string[] Many = Enumerable.Range(0, 34).Select(n => new[] { "Tiger Essence", "Spirit Stones", "Beast Core", "Dragon Scale", "Jade Lotus", "Iron Sand", "Moon Pearl" }[n % 7] + " " + new[] { "of Heaven", "of the North", "of Dawn", "of the Abyss", "of Old" }[n % 5] + ";" + (n % 4 == 0 ? "1-3" : n % 4 == 1 ? "x2" : "") + ";Sure;" + (n % 3 == 0 ? n + "/" + (40 + 7 * n) : "")).ToArray();
    static List<Foe> Foes()
    {
        string[] plain = { "1.5M Spirit Stones;;Sure;", "Tiger Essence;5-9;Sure;", "Random Pills;;Sure;", "Sword Heart (Title);;2%;" };
        return new List<Foe> {
            new Foe { Name = "Swordmaster, Bao", Realm = "Nascent Soul", Kind = "Boss", Slain = 72, Drops = plain.Concat(new[] { "Celestial Essence;1-2;Sure;10/15", "Fox Essence;1-2;Sure;1/15", "Ancestral Bloodstone;;Sure;0/12" }).ToArray() },
            new Foe { Name = "Xuemang, the Blood Mist Python", Realm = "Dao Integration", Slain = 1, Drops = plain }, new Foe { Name = "Dragon-Soul Sovereign, Zhenyu", Slain = 95, Drops = plain },
            new Foe { Name = "Heart Demon of the Mahayana Elder", Realm = "Mahayana", Slain = 39, Drops = plain.Concat(new[] { "Elder Robe;;1 in 400;39/150" }).ToArray() }, new Foe { Name = "Qinglong, the Azure Dragon", Realm = "Mahayana", Slain = 89, Drops = Many },
            new Foe { Name = "Dan Mu-Gyeol, the Ninth Bell", Slain = 1, Drops = plain.Concat(new[] { "Ninth Bell;;1 in 900;1/250" }).ToArray() }, new Foe { Name = "Fallen Immortal General, Heart-Demon Ascendant", Slain = 87, Drops = plain.Concat(new[] { "General Seal;;1 in 90;87/120" }).ToArray() },
            new Foe { Name = "Han Bi-Ryeong, the Dawn Sky", Slain = 10, Drops = HanDrops }, new Foe { Name = "Sun Wukong, the Midnight Sky", Slain = 3, Drops = plain.Concat(new[] { "Golden Staff;;1 in 900;3/250" }).ToArray() }, new Foe { Name = "Yanluo, King of the Ten Courts", Slain = 1461, Drops = plain } };
    }

    static Bitmap Sized(Bitmap from, double size) { Bitmap b = new Bitmap((int)(1920 * size), (int)(1040 * size), PixelFormat.Format32bppRgb); using (Graphics g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(from, new Rectangle(0, 0, b.Width, b.Height), 0, 0, from.Width, from.Height, GraphicsUnit.Pixel); } return b; }

    /// <summary>A pretend game. It fails when anything but the way to a boss is pressed.</summary>
    class Den
    {
        /// <summary>"play", a page of the menu such as "World", or "window". `Menu`: the page where the menu was closed. `After`: what shows when the window is closed.</summary>
        public string At = "play", Menu = "Character", After = "play", Tab = "Bosses"; public bool Stuck, Shut, Real; public string Still; public List<Foe> All = Foes();
        /// <summary>`Rolling`: for so many looks the window is a little smaller and higher. `Lazy`: so many turns of the wheel on the page are lost. `Spot`: until this look something lies over the lower numbers. `Lies`: before the wheel turns, the bar of the page stands at its end.</summary>
        public int Rolling, Lazy, Spot; public bool Lies; int seen, turned;
        public int Chosen, Stop = 999, Blind = -9, Notch = 100, Presses, Looks, Lost, Rested, Turns, Notches; public double ListDown, PageDown; public List<string> Way = new List<string>();
        readonly double size, u, menu; readonly Dictionary<string, Bitmap> all = new Dictionary<string, Bitmap>(); PointF over;
        /// <summary>`percent`: the UI Scale of the game. The menu follows it, a window only up to its own limit.</summary>
        public Den(double size = 1, int percent = 100) { this.size = size; menu = percent / 100.0; u = Math.Min(menu, 1.06); }
        static readonly Dictionary<string, Bitmap> files = new Dictionary<string, Bitmap>();
        static Bitmap File(string name) { Bitmap b; if (!files.TryGetValue(name, out b)) using (Bitmap f = new Bitmap(name.EndsWith(".jpg") ? name : "test/menu/" + name + ".jpg")) files[name] = b = new Bitmap(f); return b; }

        static readonly Color Paper = Color.FromArgb(236, 232, 222), Red = Color.FromArgb(130, 20, 35), Gray = Color.FromArgb(110, 104, 96), Gold = Color.FromArgb(150, 112, 30), Jade = Color.FromArgb(20, 115, 80), Ink = Color.FromArgb(25, 22, 22), Tan = Color.FromArgb(205, 180, 135);
        /// <summary>Writes at `x`, which is the left end, the middle or the right end. `y`: the middle. Gives how wide it is.</summary>
        static float Write(Graphics g, string text, float height, Color c, double x, double y, int side = 0)
        {
            if (text == "") return 0;
            using (Font f = new Font("Times New Roman", height, GraphicsUnit.Pixel)) using (Brush b = new SolidBrush(c))
            {
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; float wide = g.MeasureString(text, f, 9999, StringFormat.GenericTypographic).Width;
                g.DrawString(text, f, b, (float)(x - (side == 0 ? 0 : side == 1 ? wide / 2 : wide)), (float)(y - height * .56), StringFormat.GenericTypographic); return wide;
            }
        }
        /// <summary>The name in lines that fit.</summary>
        static List<string> Fold(Graphics g, string text, float height, double wide)
        {
            List<string> lines = new List<string> { "" }; using (Font f = new Font("Times New Roman", height, GraphicsUnit.Pixel))
            foreach (string w in text.Split(' ')) { string longer = (lines.Last() + " " + w).Trim(); if (g.MeasureString(longer, f, 9999, StringFormat.GenericTypographic).Width > wide && lines.Last() != "") lines.Add(w); else lines[lines.Count - 1] = longer; }
            return lines;
        }
        static void Box(Graphics g, Color c, double x, double y, double w, double h) { using (Brush b = new SolidBrush(c)) g.FillRectangle(b, (float)x, (float)y, (float)w, (float)h); }
        /// <summary>The list has 83 points for each boss. Its first line stands 20 points below its upper end.</summary>
        double ListMost { get { return Real ? 230 : Math.Max(0, 83 * All.Count - 575); } }
        double PageMost { get { return Chosen == 7 && Real ? 92 : Math.Max(0, Page(null, 0) - 575); } }
        /// <summary>Paints the page of the chosen boss from `top` on and gives how high it is.</summary>
        double Page(Graphics g, double top)
        {
            using (Bitmap small = g == null ? new Bitmap(9, 9) : null) using (Graphics own = g == null ? Graphics.FromImage(small) : null)
            {
                Graphics to = g ?? own; Foe f = All[Chosen]; double y = top + 15;
                foreach (string l in Fold(to, f.Name, 23, 380)) { Write(to, l, 23, Red, 896, y); y += 26; } y += 3; double at = 896 + Write(to, f.Kind, 16, Red, 896, y); Write(to, "·", 16, Gray, at + 12, y); Write(to, f.Realm + " / Undying Body", 16, Ink, at + 28, y); y += 30;
                foreach (string[] l in new[] { new[] { "Found", "The plum blossom gate on Spirit Root Isle" }, new[] { "Comes", "Back an hour after you defeat him" } }) { Write(to, l[0], 16, Gold, 896, y); Write(to, l[1], 16, Ink, 952, y); y += 24; }
                Write(to, "Slain", 16, Gold, 896, y); at = 942 + Write(to, f.Slain.ToString("#,##0", System.Globalization.CultureInfo.InvariantCulture), 16, Ink, 942, y); Write(to, "Your drop luck x62.23", 16, Jade, at + 26, y); y += 22; Box(to, Tan, 896, y, 380, 2); y += 25;
                Write(to, "Drop", 15, Gold, 902, y); Write(to, "Your chance", 15, Jade, 1196, y, 2); if (f.Drops.Any(d => !d.EndsWith(";"))) Write(to, "Your pity", 15, Gold, 1270, y, 2); y += 15;
                for (int n = 0; n < f.Drops.Length; n++)
                {
                    string[] d = f.Drops[n].Split(';'); List<string> name = Fold(to, d[0], 16, 205); double high = 31 + 19 * (name.Count - 1), mid = y + high / 2; if (n % 2 == 0) Box(to, Color.FromArgb(226, 217, 200), 896, y + 2, 380, high - 4);
                    for (int k = 0; k < name.Count; k++) { double end = 902 + Write(to, name[k], 16, Ink, 902, mid + 19 * (k - (name.Count - 1) / 2.0)); if (k == name.Count - 1) Write(to, d[1], 15, Gray, end + 8, mid + 9.5 * (name.Count - 1)); }
                    Write(to, d[2], 16, d[2] == "Sure" && n % 2 == 0 ? Ink : Jade, 1196, mid, 2); Write(to, d[3], 16, Ink, 1270, mid, 2); y += high;
                }
                Write(to, "Chances in jade are raised by your Drop Luck.", 14, Jade, 896, y + 19); return y + 34 - top;
            }
        }
        static void Bar(Graphics g, double x, double down, double most) { if (most <= 0) return; double all = 575 + most; Box(g, Tan, x - 2, 336 + 575 * down / all, 4, 575 * 575 / all); }
        static void Fade(Graphics g, double x, double w, bool top, bool low)
        {
            if (top) using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF((float)x, 334, (float)w, 32), Color.FromArgb(210, Paper), Color.FromArgb(0, Paper), 90f)) g.FillRectangle(b, (float)x, 335, (float)w, 30);
            if (low) using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF((float)x, 869, (float)w, 45), Color.FromArgb(0, Paper), Color.FromArgb(230, Paper), 90f)) g.FillRectangle(b, (float)x, 870, (float)w, 43);
        }
        Bitmap Window()
        {
            if (Still != null) return new Bitmap(File(Still));
            Bitmap b = Real ? new Bitmap(File("bestiary first")) : Play();
            using (Graphics g = Graphics.FromImage(b))
            {
                if (!Real)
                {
                    Box(g, Color.FromArgb(25, 22, 22), 640, 100, 640, 42); Box(g, Paper, 602, 142, 716, 820); Box(g, Color.FromArgb(25, 22, 22), 640, 962, 640, 40); Box(g, Color.FromArgb(25, 22, 22), 1258, 217, 36, 36); Write(g, "X", 20, Gold, 1276, 235, 1);
                    Write(g, "Bestiary", 44, Ink, 961, 229, 1); foreach (string t in new[] { "Bosses 782", "Mini-Bosses 960", "Creatures 1138" }) { string[] p = t.Split(' '); Write(g, p[0], 32, p[0] == Tab ? Gold : Gray, double.Parse(p[1]), 294, 1); }
                }
                g.SetClip(new Rectangle(630, 335, 239, 578)); if (!Real || ListDown > 0) Box(g, Paper, 630, 335, 239, 578);
                if (Tab == "Bosses")
                {
                    if (Real) { g.DrawImage(File("bestiary list"), new RectangleF(630, (float)(600 + ListMost - ListDown), 232, 313), new RectangleF(630, 600, 232, 313), GraphicsUnit.Pixel); g.DrawImage(File("bestiary first"), new RectangleF(630, (float)(335 - ListDown), 232, 495), new RectangleF(630, 335, 232, 495), GraphicsUnit.Pixel); }
                    else for (int n = 0; n < All.Count; n++)
                    {
                        double y = 355 + 83 * n - ListDown; if (y < 250 || y > 960) continue; List<string> name = Fold(g, All[n].Name, 18, 195); using (Pen p = new Pen(n == Chosen ? Gold : Color.LightGray, 2)) g.DrawRectangle(p, 639, (int)y - 19, 216, 75);
                        for (int k = 0; k < name.Count; k++) Write(g, name[k], 18, Red, 651, y + 22 * k); double end = 651 + Write(g, All[n].Realm, 14, Gray, 651, y + 22 * name.Count - 2); Write(g, "·", 14, Gray, end + 12, y + 22 * name.Count - 2); Write(g, All[n].Slain.ToString("#,##0", System.Globalization.CultureInfo.InvariantCulture) + " slain", 14, Gold, end + 25, y + 22 * name.Count - 2);
                    }
                    Fade(g, 630, 232, ListDown > 0, ListDown < ListMost); g.ResetClip(); Bar(g, 866, ListDown, ListMost);
                    g.SetClip(new Rectangle(884, 335, 405, 578)); bool han = Real && Chosen == 7; if (!Real || Chosen != 0 || PageDown > 0) Box(g, Paper, 884, 335, 405, 578);
                    if (han) { g.DrawImage(File("bestiary han"), new RectangleF(884, (float)(335 - PageDown), 394, 500), new RectangleF(884, 335, 394, 500), GraphicsUnit.Pixel); g.DrawImage(File("bestiary han end"), new RectangleF(884, (float)(500 + 92 - PageDown), 394, 413), new RectangleF(884, 500, 394, 413), GraphicsUnit.Pixel); }
                    else if (!Real || Chosen != 0) Page(g, 335 - PageDown);
                    if (!Real || Chosen != 0) { Fade(g, 884, 394, PageDown > 0, PageDown < PageMost); if (Lies && turned == 0) Box(g, Tan, 1280, 336, 4, 575); else Bar(g, 1282, PageDown, PageMost); if (seen <= Spot) Box(g, Color.FromArgb(240, 150, 170), 1200, 770, 78, 110); }
                }
                else Write(g, "Wild Boar", 18, Red, 651, 355);
            }
            return b;
        }
        /// <summary>The game with its bar at the top, and what else is written there.</summary>
        static Bitmap Play()
        {
            Bitmap b = new Bitmap(1920, 1040, PixelFormat.Format32bppRgb);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.Clear(Color.FromArgb(70, 92, 110)); g.SmoothingMode = SmoothingMode.AntiAlias; Box(g, Color.FromArgb(18, 18, 20), 0, 0, 1920, 23); Box(g, Color.FromArgb(18, 18, 20), 68, 36, 190, 42);
                foreach (int n in Enumerable.Range(0, 7)) { double x = 230 + (n == 6 ? 0 : 10.5 * Math.Cos(n * Math.PI / 3 + Math.PI / 6)), y = 57 + (n == 6 ? 0 : 10.5 * Math.Sin(n * Math.PI / 3 + Math.PI / 6)); g.FillEllipse(Brushes.White, (float)x - 4, (float)y - 4, 8, 8); }
                Write(g, "[Sword Saint] Somebody: the Bestiary says 3/250 for all Bosses", 17, Color.White, 16, 365);
            }
            return b;
        }
        Bitmap Open()
        {
            Bitmap b = Play(); string[] names = At == "Character" ? new[] { "Inventory", "Quests", "Skills", "Profile", "Paths", "Gear" } : At == "Journey" ? new[] { "Aptitude", "Shop", "Roots", "Cosmetics", "Sect", "Rewards" } : At == "World" ? new[] { "Map", "Bestiary", "Events", "Players", "Ranking", "Codes" } : new[] { "Sound", "Camera", "Keys", "Display", "Scale", "Language" };
            using (Graphics g = Graphics.FromImage(b))
            {
                Write(g, "MENU", 30, Color.FromArgb(250, 220, 150), 960, 227, 1); int[] x = { 960, 802, 1118, 802, 1118, 960 }, y = { 414, 507, 507, 690, 689, 780 };
                for (int n = 0; n < 6; n++) { Box(g, Color.FromArgb(250, 247, 240), x[n] - 70, y[n] - 120, 140, 145); Write(g, names[n], 22, Ink, x[n], y[n], 1); }
                Box(g, Color.FromArgb(28, 27, 32), 890, 480, 140, 145); Write(g, "Close", 22, Color.FromArgb(245, 220, 160), 960, 587, 1); Box(g, Color.FromArgb(34, 37, 46), 699, 843, 522, 45);
                foreach (string t in new[] { "Character 764", "Journey 894", "World 1025", "Settings 1156" }) { string[] p = t.Split(' '); Write(g, p[0], 18, p[0] == At ? Color.FromArgb(245, 205, 110) : Color.FromArgb(170, 168, 165), double.Parse(p[1]), 866, 1); }
            }
            return b;
        }
        public Bitmap Look()
        {
            Looks++; if (Looks == Blind) return new Bitmap((int)(1920 * size), (int)(1040 * size));
            if (At == "window") seen++; bool rolls = At == "window" && seen <= Rolling;
            string key = At + Tab + Chosen + " " + ListDown + " " + PageDown + (rolls ? " rolls" : "") + (seen <= Spot ? " spot" : "") + (turned == 0 ? " new" : ""); Bitmap b;
            if (!all.TryGetValue(key, out b))
            {
                bool window = At == "window"; double k = (window ? u : menu) * (rolls ? .985 : 1); Rectangle part = window ? new Rectangle(525, 80, 870, 945) : new Rectangle(690, 200, 545, 700);
                using (Bitmap one = At == "play" ? Play() : window ? Window() : Open())
                {
                    // Around the menu the game itself is seen. The window stays in the middle.
                    if (k != 1 && At != "play") using (Bitmap cut = one.Clone(part, PixelFormat.Format32bppRgb)) using (Bitmap game = Play()) using (Graphics g = Graphics.FromImage(one))
                    {
                        g.DrawImage(game, 0, 0, 1920, 1040); g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(cut, new RectangleF((float)(960 + (part.X - 960) * k), (float)(531 + (part.Y - 531) * k - (rolls ? 5 : 0)), (float)(part.Width * k), (float)(part.Height * k)), new RectangleF(0, 0, part.Width, part.Height), GraphicsUnit.Pixel);
                    }
                    b = Sized(one, size);
                }
                all[key] = b;
            }
            return new Bitmap(b);
        }
        void Go(string to) { At = to; Way.Add(to); }
        /// <summary>The real X swings when the mouse arrives, and loses the press of that moment.</summary>
        bool Swings(PointF p) { if (Math.Abs(p.X - over.X) < .001 && Math.Abs(p.Y - over.Y) < .001) return false; over = p; Lost++; return true; }
        public bool Press(PointF p)
        {
            if (++Presses > Stop) return false; bool window = At == "window", open = !window && At != "play"; double k = At == "play" ? 1 : window ? u : menu, x = (p.X * 1920 - 960) / k + 960, y = (p.Y * 1040 - 531) / k + 531;
            Func<double, double, double, double, bool> near = (a, b, wide, high) => Math.Abs(x - a) <= wide && Math.Abs(y - b) <= high; bool right = true; double inList = y + ListDown; int n = Real ? inList < 396 ? 0 : 1 + (int)Math.Floor((inList - 396) / 83) : (int)Math.Floor((inList - 336) / 83);
            if (At == "play" && near(230, 57, 14, 14)) { if (!Stuck) Go(Menu); }
            else if (open && At != "World" && near(1025, 865, 35, 14)) Go("World");
            else if (open && near(960, 553, 30, 30)) Go("play");
            else if (At == "World" && near(802, 475, 50, 50)) { if (!Shut) Go("window"); }
            else if (window && near(1276, 235, 13, 13)) { if (!Swings(p)) Go(After); }
            else if (window && Tab != "Bosses" && near(782, 294, 40, 14)) Tab = "Bosses";
            else if (window && Tab == "Bosses" && near(745, y, 90, 0) && y > 340 && y < 905 && n >= 0 && n < All.Count) { if (Still == null) { Chosen = n; PageDown = Math.Min(PageDown, PageMost); Way.Add(All[n].Name.Split(',')[0]); } }
            else right = false;
            Is(right, true, "a press only on an allowed button: " + At + " " + x + "," + y); return true;
        }
        public bool Turn(PointF p, int n)
        {
            Turns++; Notches += Math.Abs(n); if (n == 0) { over = p; return Presses < Stop; } double x = (p.X * 1920 - 960) / u + 960, y = (p.Y * 1040 - 531) / u + 531; bool list = Math.Abs(x - 745) < 90, page = Math.Abs(x - 1085) < 150;
            Is(At == "window" && (list || page) && y > 380 && y < 880, true, "the wheel turns over the list or the page: " + At + " " + x + "," + y); if (Still != null) return Presses < Stop;
            if (list) ListDown = Math.Max(0, Math.Min(ListMost, ListDown - Notch * n)); else if (n < 0 && Lazy > 0) Lazy--; else { if (n < 0) turned++; PageDown = Math.Max(0, Math.Min(PageMost, PageDown - Notch * n)); } return Presses < Stop;
        }
        public Hands Hands { get { return new Hands { Look = Look, Press = Press, Turn = Turn, Rest = ms => { Rested += ms; return Presses < Stop; } }; } }
        public PityVisit Go() { return Visit("Han Bi-Ryeong"); }
        public PityVisit Visit(string boss) { return new Trip(Hands, R).Pities(boss); }
    }
    static string Sum(PityVisit v) { return v == null ? "null" : (v.Opened ? "opened" : "closed") + " " + v.Boss + (v.Boss == "" ? "" : " " + v.Slain + ": ") + (v.Unclear == 0 ? "" : "(" + v.Unclear + " unclear) ") + string.Join(", ", v.Rows.Select(r => { Is(r.Boss, v.Boss, "whose pity it is"); return r.Drop + " " + r.Now + "/" + r.Most; })); }
    static string Rows(Foe f) { return string.Join(", ", f.Drops.Select(d => d.Split(';')).Where(d => d[3] != "").Select(d => d[0] + " " + d[3])); }

    /// <summary>Of small letters a name may have some mistakes, but never a number.</summary>
    static void Near(string got, string want, bool small, string what)
    {
        if (small && got != want)
        {
            string[] a = got.Split(new[] { ": ", ", " }, StringSplitOptions.None), b = want.Split(new[] { ": ", ", " }, StringSplitOptions.None); Func<string, string> number = s => s.Split(' ').Last();
            if (a.Length == b.Length && a[0] == b[0] && a.Zip(b, (x, y) => number(x) == number(y) && Differ(x, y) * 3 <= y.Length).All(x => x)) { good++; Console.WriteLine("names with mistakes " + what + ": " + got); return; }
        }
        Is(got, want, what);
    }
    /// <summary>The painted letters are worse than the real ones when they are small. Then something may be left out, but nothing may be wrong.</summary>
    static void Part(PityVisit v, string boss, int slain, string rows, bool small, string what)
    {
        string got = Sum(v), want = "opened " + boss + " " + slain + ": " + rows; if (!small || got == want) { Is(got, want, what); return; }
        string[] all = rows.Split(new[] { ", " }, StringSplitOptions.None); Is(v != null && v.Opened && v.Boss == boss && (v.Slain == slain || v.Slain == -1) && v.Rows.All(r => all.Any(a => a.EndsWith(" " + r.Now + "/" + r.Most) && Differ(a, r.Drop + " " + r.Now + "/" + r.Most) * 3 <= a.Length)), true, what + ": " + got);
        Console.WriteLine("not whole " + what + ": " + got);
    }
    static int Differ(string a, string b) { int[] row = Enumerable.Range(0, b.Length + 1).ToArray(); for (int i = 1; i <= a.Length; i++) { int[] next = new int[row.Length]; next[0] = i; for (int j = 1; j < row.Length; j++) next[j] = Math.Min(Math.Min(next[j - 1], row[j]) + 1, row[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1)); row = next; } return row[b.Length]; }

    static void Way(double size, int percent)
    {
        string what = " at size " + size + ", " + percent + " percent"; Den g = new Den(size, percent); Part(g.Go(), "Han Bi-Ryeong", 10, HanRows, size * percent < 100, "the whole way" + what);
        Is(string.Join(" ", g.Way), "Character World window Han Bi-Ryeong play", "its steps" + what); Is(g.Lost, 0, "the X is pressed only after it swings" + what);
        g = new Den(size, percent) { Menu = "World", After = "World" }; Part(g.Visit("Dan Mu-Gyeol"), "Dan Mu-Gyeol", 1, "Ninth Bell 1/250", size * percent < 100, "one that is seen at once" + what); Is(string.Join(" ", g.Way), "World window Dan Mu-Gyeol World play", "the menu below the window is closed too" + what);
    }
    static void Names()
    {
        foreach (string s in new[] { "Swordmaster, Bao", "Xuemang", "Heart Demon", "Qinglong", "Dan Mu-Gyeol", "Fallen Immortal General", "Sun Wukong", "Yanluo" }) { Den g = new Den(); Foe f = g.All.First(x => x.Name.StartsWith(s)); Near(Sum(g.Visit(s)), "opened " + s + " " + f.Slain + ": " + Rows(f), f.Drops == Many, s); Is(g.At, "play", "closed again"); }
        foreach (string s in Foes().Select(f => f.Name)) { Den g = new Den(); Foe f = g.All.First(x => x.Name == s); Near(Sum(g.Visit(s)), "opened " + s + " " + f.Slain + ": " + Rows(f), f.Drops == Many, "the whole name: " + s); Is(g.All[g.Chosen].Name + g.At, s + "play", "that one was chosen, and closed again"); }
        Is(Sum(new Den().Visit("Han 8i-Ryeonq")), "opened Han 8i-Ryeonq 10: " + HanRows, "a name with a mistake");
        foreach (string s in new[] { "Long Aotian", "Demon", "Dawn Sky", "Heart-Demon Ascendant" }) { Den g = new Den(); Is(Sum(g.Visit(s)), "opened ", "not in the list: " + s); Is(g.At + g.Chosen, "play0", "closed again, and none was chosen"); }
        Den two = new Den(); two.All.Insert(2, new Foe { Name = "Heart Demon of the Young Prince", Slain = 4, Drops = HanDrops }); Is(Sum(two.Visit("Heart Demon")), "opened ", "two that fit: none"); Is(two.Chosen, 0, "none is pressed"); Is(Sum(two.Visit("Heart Demon of the Mahayana Elder")), "opened Heart Demon of the Mahayana Elder 39: Elder Robe 39/150", "with its whole name it is clear");
        foreach (string s in new[] { "", null, " ", "?", "Bao" }) { Den g = new Den(); Is(Sum(g.Visit(s)), "closed ", "no name"); Is(g.Presses + g.Turns + g.Looks, 0, "nothing is done then"); } Is(Sum(Trip.Bestiary(IntPtr.Zero, null, null, null, "")), "closed ", "no name, in the real game");
    }
    static void Open()
    {
        foreach (string page in new[] { "Character", "Journey", "World", "Settings" }) { Den g = new Den { At = page }; Is(Sum(g.Go()), Han, "the menu is open: " + page); Is(string.Join(" ", g.Way), (page == "World" ? "" : "World ") + "window Han Bi-Ryeong play", "its steps"); }
        Den d = new Den { At = "window", Chosen = 7 }; Is(Sum(d.Go()), Han, "its page is open"); Is(string.Join(" ", d.Way), "play", "then nothing is chosen");
        d = new Den { At = "window", Chosen = 7, PageDown = 92 }; Is(Sum(d.Go()), Han, "its page is open and turned down"); d = new Den { ListDown = 230 }; Is(Sum(d.Go()), Han, "the list is turned down"); d = new Den { ListDown = 255 }; Is(Sum(d.Visit("Swordmaster, Bao")), "opened Swordmaster, Bao 72: Celestial Essence 10/15, Fox Essence 1/15, Ancestral Bloodstone 0/12", "one above");
        d = new Den { Tab = "Creatures" }; Is(Sum(d.Go()), Han, "the window opens on another page"); Is(d.Tab, "Bosses", "it goes to the bosses");
        foreach (string at in new[] { "window", "World", "Character" }) foreach (string after in new[] { "play", "World" }) { d = new Den { At = at, After = after }; Is(new Trip(d.Hands, R).Clear(), true, "what was left open"); Is(d.At, "play", "is closed: " + at); }
    }
    static void Odd()
    {
        Den g = new Den { Stuck = true }; Is(Sum(g.Go()), "closed ", "the menu does not open"); Is(g.Presses, 1, "one press, no more");
        g = new Den { Shut = true }; Is(Sum(g.Go()), "closed ", "the window does not open"); Is(g.At, "play", "the menu is closed again");
        g = new Den(); g.All[7].Drops = HanDrops.Select(d => d.Substring(0, d.LastIndexOf(';') + 1)).ToArray(); Is(Sum(g.Go()), "opened Han Bi-Ryeong 10: ", "a table without any pity");
        g = new Den(); g.All[7].Drops = new[] { "Beast Core;x2;Sure;1/15", "Beast Core;x3;Sure;2/15", "Jade;;Sure;1/15", "The Very Long Name of a Drop That Needs Three Lines to Be Written;1-2;Sure;11/111", "Seal of the Ten Thousand Sects (yours);;1 in 9;120/1,000" }; g.All[7].Slain = 0;
        Is(Sum(g.Go()), "opened Han Bi-Ryeong 0: Beast Core 1/15, Beast Core 2/15, Jade 1/15, The Very Long Name of a Drop That Needs Three Lines to Be Written 11/111, Seal of the Ten Thousand Sects 120/1000", "odd lines");
        g = new Den(); g.All[7].Drops = new[] { "Beast Core;;Sure;16/15", "Jade Lotus;;Sure;3/0", "Iron Sand;;Sure;4/9" }; Is(Sum(g.Go()), "opened Han Bi-Ryeong 10: (2 unclear) Iron Sand 4/9", "what cannot be is left out, and that is said");
        foreach (string at in new[] { "play", "window" })
        {
            foreach (int rolls in new[] { 1, 2, 3, 5 }) { g = new Den { At = at, Chosen = 7, Rolling = rolls }; Is(Sum(g.Go()), Han, "it still unrolls for " + rolls + " looks, from " + at); }
            foreach (int lazy in new[] { 1, 2, 3 }) { g = new Den { At = at, Chosen = 7, Lazy = lazy }; Near(Sum(g.Go()), Han, true, "lost turns of the wheel: " + lazy + ", from " + at); }
            g = new Den { At = at, Chosen = 7, Lies = true }; Is(Sum(g.Go()), Han, "the bar is wrong at first, from " + at);
        }
        g = new Den { At = "window", Chosen = 7, Spot = 9 }; Near(Sum(g.Go()), Han, true, "something lies over the numbers for a while"); g = new Den { At = "window", Chosen = 7, Spot = 999 }; PityVisit hidden = g.Go(); Is(hidden.Unclear > 0 && hidden.Rows.All(r => HanRows.Contains(r.Drop + " " + r.Now + "/" + r.Most)) && g.At == "play", true, "it stays there: " + Sum(hidden));
        g = new Den { At = "window", Chosen = 7, Lazy = 999 }; hidden = g.Visit("Han Bi-Ryeong"); Is(hidden.Unclear, 1, "the wheel never turns: that is said"); Is(hidden.Rows.All(r => HanRows.Contains(" " + r.Now + "/" + r.Most)), true, "and nothing is wrong: " + Sum(hidden)); Is(g.At, "play", "closed again");
        g = new Den(.5); PityVisit v = g.Go(); Is(v != null && g.At == "play" && v.Rows.All(r => HanRows.Contains(r.Drop + " " + r.Now + "/" + r.Most)), true, "a window that is too small says nothing wrong: " + Sum(v));
    }
    static void Wheel() { foreach (int notch in new[] { 30, 60, 100, 160, 260 }) { Den g = new Den { Notch = notch }; Near(Sum(g.Visit("Qinglong")), "opened Qinglong 89: " + Rows(g.All[4]), true, "a long table, one notch is " + notch); g = new Den { Notch = notch }; Is(Sum(g.Go()), Han, "one notch is " + notch); } }
    static void Stops()
    {
        Den g = new Den(); g.Go(); int all = g.Presses; Is(all, 5, "so many presses are in a visit");
        for (int n = 0; n < all; n++) { g = new Den { Stop = n }; Is(Sum(g.Go()), n == 0 ? "null" : "null", "the user comes back at press " + n); Is(g.Presses <= n + 1, true, "nothing is pressed after that"); }
    }
    /// <summary>At any one look nothing can be seen.</summary>
    static void Blind(int part) { Den g = new Den(); g.Go(); int all = g.Looks; for (int n = part; n <= all; n += 3) { g = new Den { Blind = n }; Is(Sum(g.Go()), Han, "look " + n + " shows nothing"); Is(g.At, "play", "closed again"); } }

    static bool Private() { string[] all = { "bestiary first", "bestiary list", "bestiary han", "bestiary han end" }; if (all.All(f => File.Exists("test/menu/" + f + ".jpg"))) return true; Console.WriteLine("left out: the private pictures of the Bestiary are not in test/menu"); return false; }
    static void Pictures(double size)
    {
        if (!Private()) return; const string Bao = "opened Swordmaster, Bao 80: Celestial Essence 10/15, Fox Essence 1/15, Ancestral Bloodstone 0/12"; string what = " at size " + size;
        // The first one was not turned to its end, so its last line is not whole, but it stands still.
        if (size > .7) foreach (string[] p in new[] { new[] { "first", "Swordmaster, Bao", Bao }, new[] { "list", "Swordmaster, Bao", Bao }, new[] { "han", "Han Bi-Ryeong", null } })
        {
            // The wheel turns nothing in a picture, so the visit has to say that it did not see the end.
            Den g = new Den(size) { At = "window", Still = "bestiary " + p[0] }; PityVisit v = g.Visit(p[1]); Is(v.Unclear > 0, true, "the end was not seen: " + p[0] + what); string got = System.Text.RegularExpressions.Regex.Replace(Sum(v), @"\(\d+ unclear\) ", "");
            if (p[2] != null) Near(got, p[2], size < 1, p[0] + what); else if (got != "opened Han Bi-Ryeong 10: Ancestral Bloodstone 0/12") Near(got, "opened Han Bi-Ryeong 10: Ancestral Bloodstone 0/12, Plum Branch in Eternal Bloom 27/250", true, p[0] + what);
        }
        if (size == 1) foreach (string file in Directory.GetFiles("test/menu", "*.jpg").Where(f => !f.Contains("bestiary"))) { Den g = new Den { At = "window", Still = Path.GetFileNameWithoutExtension(file), Stop = 0 }; PityVisit v = g.Go(); Is(v == null || !v.Opened, true, "no Bestiary in " + file); }
    }
    static void Real(double size)
    {
        if (!Private()) return; Den g = new Den(size) { Real = true }; Near(Sum(g.Go()), Han, size != 1, "out of the real pictures at size " + size); Is(string.Join(" ", g.Way), "Character World window Han Bi-Ryeong play", "its steps");
        g = new Den(size, 80) { Real = true, ListDown = 230 }; PityVisit v = g.Go(); // So small, the last line and the bar are not always clear, and then it says that it is not sure.
        if (size > .7) Near(size < 1 ? Sum(v).Replace("(1 unclear) ", "") : Sum(v), Han, true, "and at 80 percent, the list turned down, size " + size); else Is(v != null && v.Rows.All(r => HanRows.Contains(r.Drop + " " + r.Now + "/" + r.Most)), true, "too small, but nothing wrong: " + Sum(v));
    }
    /// <summary>Pictures of real visits in this folder, private and never in the repository: each window that is turned to its end has to show the same.</summary>
    static void Live(string folder, string rows)
    {
        foreach (string file in Directory.GetFiles(folder, "*.jpg"))
        {
            Den g = new Den { At = "window", Still = file, Chosen = 7 }; PityVisit v = g.Go(); if (v == null || !v.Opened) { Console.WriteLine(Path.GetFileName(file) + " no window"); continue; }
            Console.WriteLine(Path.GetFileName(file) + " " + Sum(v)); Is(v.Rows.All(r => rows.Contains(" " + r.Now + "/" + r.Most)), true, "nothing wrong in " + file);
        }
    }
    static void Time()
    {
        R.Forget = true; bool real = Private(); foreach (string s in new[] { "Han Bi-Ryeong", "Yanluo", "Heart Demon", "Qinglong", "Long Aotian" })
        {
            R.Spent.Reset(); R.Times = 0; Den g = new Den { Real = real && s[0] == 'H' && s[1] == 'a' }; PityVisit v = g.Visit(s);
            // A press takes 0.28 seconds and a turn 0.16, with 0.015 for each notch. That is what the class Mouse rests.
            Console.WriteLine(s + ": " + g.Rested / 1000.0 + " s of rests, " + g.Looks + " looks with " + R.Times + " readings in " + R.Spent.ElapsedMilliseconds / 1000.0 + " s, " + g.Presses + " presses, " + g.Turns + " turns. About " + Math.Round(g.Rested / 1000.0 + R.Spent.ElapsedMilliseconds / 1000.0 + g.Presses * .28 + g.Turns * .16 + g.Notches * .015, 1) + " s, without the time that a picture of the game takes. " + Sum(v));
        }
    }

    static int Main(string[] a)
    {
        string p = a.Length == 0 ? "" : a[0]; Stopwatch t = Stopwatch.StartNew(); Func<string, double> number = s => int.Parse(p.Substring(s.Length)) / 100.0;
        if (p == "") Way(1, 100); else if (p == "names") Names(); else if (p == "open") Open(); else if (p == "odd") Odd(); else if (p == "wheel") Wheel(); else if (p == "stops") Stops(); else if (p.StartsWith("blind")) Blind(int.Parse(p.Substring(5))); else if (p.StartsWith("size")) Way(number("size"), 100); else if (p.StartsWith("scale")) Way(1, (int)Math.Round(100 * number("scale")));
        else if (p.StartsWith("small")) Way(number("small"), 80); else if (p.StartsWith("pictures")) Pictures(number("pictures")); else if (p.StartsWith("real")) Real(number("real")); else if (p == "time") Time(); else if (p == "live") Live(a[1], a[2]);
        else if (p == "show") { foreach (string at in new[] { "play", "World", "window" }) foreach (bool real in new[] { false, true }) { Den g = new Den { At = at, Chosen = 7, Real = real, PageDown = 40, ListDown = 100 }; using (Bitmap b = g.Look()) b.Save(Path.Combine(a[1], at + (real ? " real" : "") + ".png")); } }
        else { Console.WriteLine("no such part: " + p); return 1; }
        Console.WriteLine(good + " good, " + bad + " bad" + (p == "" ? "" : ", part " + p) + ", " + t.Elapsed.TotalSeconds.ToString("0") + " s"); return bad == 0 ? 0 : 1;
    }
}
