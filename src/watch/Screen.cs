using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading;
using Windows.Foundation;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace Cultivation
{
    [ComImport, Guid("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ICaptureItemInterop
    {
        IntPtr CreateForWindow(IntPtr window, [In] ref Guid iid);
        IntPtr CreateForMonitor(IntPtr monitor, [In] ref Guid iid);
    }

    /// <summary>Takes pictures of one window, also when other windows cover it. Never sends keys or clicks, and reads nothing but the picture.</summary>
    public class GameWindow : IDisposable
    {
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(IntPtr adapter, int type, IntPtr software, uint flags, IntPtr levels, uint count, uint sdk, out IntPtr device, IntPtr level, IntPtr context);
        [DllImport("d3d11.dll")] static extern int CreateDirect3D11DeviceFromDXGIDevice(IntPtr dxgi, out IntPtr device);

        readonly string process;
        IntPtr window;
        IDirect3DDevice device;
        Direct3D11CaptureFramePool pool;
        GraphicsCaptureSession session;
        Windows.Graphics.SizeInt32 size;

        public GameWindow(string process) { this.process = process; }

        static IDirect3DDevice MakeDevice()
        {
            IntPtr d3d, dxgi, made;
            int bad = D3D11CreateDevice(IntPtr.Zero, 1, IntPtr.Zero, 0x20, IntPtr.Zero, 0, 7, out d3d, IntPtr.Zero, IntPtr.Zero);
            // 5: drawing by the processor, for a PC without a usable graphics card.
            if (bad < 0) bad = D3D11CreateDevice(IntPtr.Zero, 5, IntPtr.Zero, 0x20, IntPtr.Zero, 0, 7, out d3d, IntPtr.Zero, IntPtr.Zero);
            Marshal.ThrowExceptionForHR(bad);
            try
            {
                Guid iid = new Guid("54ec77fa-1377-44e6-8c32-88fd5f44c84c");
                Marshal.ThrowExceptionForHR(Marshal.QueryInterface(d3d, ref iid, out dxgi));
                try
                {
                    Marshal.ThrowExceptionForHR(CreateDirect3D11DeviceFromDXGIDevice(dxgi, out made));
                    try { return (IDirect3DDevice)Marshal.GetObjectForIUnknown(made); }
                    finally { Marshal.Release(made); }
                }
                finally { Marshal.Release(dxgi); }
            }
            finally { Marshal.Release(d3d); }
        }

        void Open(IntPtr h)
        {
            Close();
            if (device == null) device = MakeDevice();
            ICaptureItemInterop maker = (ICaptureItemInterop)WindowsRuntimeMarshal.GetActivationFactory(typeof(GraphicsCaptureItem));
            Guid iid = new Guid("79C3F95B-31F7-4EC2-A464-632EF5D30760");
            IntPtr p = maker.CreateForWindow(h, ref iid);
            GraphicsCaptureItem item;
            try { item = (GraphicsCaptureItem)Marshal.GetObjectForIUnknown(p); } finally { Marshal.Release(p); }
            size = item.Size;
            pool = Direct3D11CaptureFramePool.CreateFreeThreaded(device, DirectXPixelFormat.B8G8R8A8UIntNormalized, 1, size);
            session = pool.CreateCaptureSession(item);
            try { session.IsCursorCaptureEnabled = false; } catch (Exception) { }
            // Without the yellow frame around the game, where Windows allows it.
            try { session.IsBorderRequired = false; } catch (Exception) { }
            session.StartCapture();
            window = h;
        }

        void Close()
        {
            if (session != null) session.Dispose();
            if (pool != null) pool.Dispose();
            session = null; pool = null; window = IntPtr.Zero;
        }
        /// <summary>Also lets go of the graphics device, which stops working when the driver restarts. The next look makes a new one.</summary>
        public void Dispose()
        {
            try { Close(); }
            catch (Exception) { session = null; pool = null; window = IntPtr.Zero; }
            device = null;
        }

        /// <summary>The window of the game, or zero.</summary>
        public static IntPtr Find(string process)
        {
            IntPtr h = IntPtr.Zero;
            foreach (Process p in Process.GetProcessesByName(process))
                using (p) if (h == IntPtr.Zero && p.MainWindowHandle != IntPtr.Zero) h = p.MainWindowHandle;
            return h;
        }

        /// <summary>A new picture, or null when the game is closed or minimized.</summary>
        public Bitmap Take(out View problem)
        {
            problem = View.Closed;
            IntPtr h = Find(process);
            if (h == IntPtr.Zero) { Close(); return null; }
            problem = View.Minimized;
            if (IsIconic(h)) { Close(); return null; }
            if (h != window) Open(h);
            Direct3D11CaptureFrame frame;
            // What waited here is from the last look.
            while ((frame = pool.TryGetNextFrame()) != null) frame.Dispose();
            for (int n = 0; n < 100 && (frame = pool.TryGetNextFrame()) == null; n++) Thread.Sleep(20);
            if (frame == null) { Close(); problem = View.NoGain; return null; }
            using (frame)
            {
                if (frame.ContentSize.Width != size.Width || frame.ContentSize.Height != size.Height)
                {
                    size = frame.ContentSize;
                    pool.Recreate(device, DirectXPixelFormat.B8G8R8A8UIntNormalized, 1, size);
                }
                using (SoftwareBitmap soft = Reader.Wait(SoftwareBitmap.CreateCopyFromSurfaceAsync(frame.Surface, BitmapAlphaMode.Ignore)))
                    return Reader.ToBitmap(soft);
            }
        }
    }

    /// <summary>One word and where it stands in the picture.</summary>
    public class Word { public string Text; public Rectangle At; }

    /// <summary>Reads text from a picture with the reader that Windows brings along. Nothing leaves this PC.</summary>
    public class Reader
    {
        readonly OcrEngine engine;
        public Reader()
        {
            engine = OcrEngine.TryCreateFromUserProfileLanguages() ?? OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language("en-US"));
            if (engine == null) throw new Exception("Windows has no text reader. Add English under Settings > Time & language > Language.");
        }

        public static T Wait<T>(IAsyncOperation<T> work)
        {
            for (int n = 0; work.Status == AsyncStatus.Started; n++)
            {
                if (n > 1000) { work.Cancel(); throw new TimeoutException("Windows took too long."); }
                Thread.Sleep(5);
            }
            if (work.Status == AsyncStatus.Error) throw work.ErrorCode;
            return work.GetResults();
        }

        public static Bitmap ToBitmap(SoftwareBitmap soft)
        {
            byte[] bytes = new byte[4 * soft.PixelWidth * soft.PixelHeight];
            Windows.Storage.Streams.Buffer data = new Windows.Storage.Streams.Buffer((uint)bytes.Length);
            soft.CopyToBuffer(data);
            using (DataReader from = DataReader.FromBuffer(data)) from.ReadBytes(bytes);
            Bitmap b = new Bitmap(soft.PixelWidth, soft.PixelHeight, PixelFormat.Format32bppRgb);
            BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.WriteOnly, b.PixelFormat);
            Marshal.Copy(bytes, 0, d.Scan0, bytes.Length);
            b.UnlockBits(d);
            return b;
        }

        public List<string> Lines(Bitmap b)
        {
            byte[] bytes = new byte[4 * b.Width * b.Height];
            BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
            Marshal.Copy(d.Scan0, bytes, 0, bytes.Length);
            b.UnlockBits(d);
            IBuffer data;
            using (DataWriter to = new DataWriter()) { to.WriteBytes(bytes); data = to.DetachBuffer(); }
            using (SoftwareBitmap soft = SoftwareBitmap.CreateCopyFromBuffer(data, BitmapPixelFormat.Bgra8, b.Width, b.Height, BitmapAlphaMode.Ignore))
                return Wait(engine.RecognizeAsync(soft)).Lines.Select(l => l.Text).ToList();
        }

        /// <summary>Like Lines, but word by word, with the place of each in the picture.</summary>
        public virtual List<Word> Words(Bitmap b)
        {
            byte[] bytes = new byte[4 * b.Width * b.Height];
            BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
            Marshal.Copy(d.Scan0, bytes, 0, bytes.Length);
            b.UnlockBits(d);
            IBuffer data;
            using (DataWriter to = new DataWriter()) { to.WriteBytes(bytes); data = to.DetachBuffer(); }
            using (SoftwareBitmap soft = SoftwareBitmap.CreateCopyFromBuffer(data, BitmapPixelFormat.Bgra8, b.Width, b.Height, BitmapAlphaMode.Ignore))
            {
                OcrResult all = Wait(engine.RecognizeAsync(soft)); double tilt = (all.TextAngle ?? 0) * Math.PI / 180;
                return all.Lines.SelectMany(l => l.Words).Select(w => new Word { Text = w.Text, At = Back(Place(w), tilt, b.Size) }).ToList();
            }
        }
        /// <summary>One tilted text, such as the game's "890 HITS", is enough for Windows to turn the whole picture before it reads. Its places are those in the turned picture, up to 50 points off, so they are turned back around the middle.</summary>
        static Rectangle Back(Rectangle r, double tilt, Size size)
        {
            if (tilt == 0) return r;
            double x = r.X + r.Width / 2.0 - size.Width / 2.0, y = r.Y + r.Height / 2.0 - size.Height / 2.0, c = Math.Cos(tilt), s = Math.Sin(tilt);
            return new Rectangle((int)Math.Round(size.Width / 2.0 + x * c - y * s - r.Width / 2.0), (int)Math.Round(size.Height / 2.0 + x * s + y * c - r.Height / 2.0), r.Width, r.Height);
        }
        /// <summary>The compiler cannot see inside of the rectangle without one more file of Windows, so it is asked while the program runs.</summary>
        static Rectangle Place(OcrWord w)
        {
            object at = typeof(OcrWord).GetProperty("BoundingRect").GetValue(w, null);
            Func<string, int> side = name => (int)Math.Round(Convert.ToDouble(at.GetType().GetProperty(name).GetValue(at, null)));
            return new Rectangle(side("X"), side("Y"), side("Width"), side("Height"));
        }

        /// <summary>One way to prepare a picture for reading: how much larger, and which colors stay.</summary>
        class Way
        {
            public double Scale; public ColorMatrix Look;
            /// <summary>Dark letters on white, from how much red, green and blue there is, each 0 to 1.</summary>
            public static ColorMatrix Ink(float r, float g, float b, float start)
            {
                return new ColorMatrix(new[] { new[] { -r, -r, -r, 0, 0 }, new[] { -g, -g, -g, 0, 0 }, new[] { -b, -b, -b, 0, 0 },
                    new[] { 0f, 0, 0, 1, 0 }, new[] { start, start, start, 0, 1 } });
            }
        }
        /// <summary>The last way that worked comes first. Physique letters are orange, so red without blue shows them best. Qi letters are pale and thin.
        /// Sea, sky and ice have hardly any red, so red alone keeps a thin 4 whole there.</summary>
        readonly List<Way> ways = new List<Way> {
            new Way { Scale = 2, Look = Way.Ink(1, 0, 0, 1) },
            new Way { Scale = 1 }, new Way { Scale = 2, Look = Way.Ink(2.2f, 0, -1.3f, 1.1f) }, new Way { Scale = 2, Look = Way.Ink(2.2f, 0, -2.2f, 1) },
            new Way { Scale = 2 }, new Way { Scale = 2, Look = Way.Ink(0, .75f, .75f, 1.43f) }, new Way { Scale = 3, Look = Way.Ink(2.2f, 0, -1.3f, 1.1f) },
            // For tiny letters, when the camera is far away.
            new Way { Scale = 5, Look = Way.Ink(3.5f, 0, -3.5f, 1) }, new Way { Scale = 4, Look = Way.Ink(2.2f, 0, -1.3f, 1.1f) }, new Way { Scale = 3 } };

        static Bitmap Cut(Bitmap from, Rectangle part, double scale, ColorMatrix colors)
        {
            Bitmap b = new Bitmap(Math.Max(1, (int)(part.Width * scale)), Math.Max(1, (int)(part.Height * scale)), PixelFormat.Format32bppRgb);
            using (Graphics g = Graphics.FromImage(b))
            using (ImageAttributes look = new ImageAttributes())
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                if (colors != null) look.SetColorMatrix(colors);
                g.DrawImage(from, new Rectangle(0, 0, b.Width, b.Height), part.X, part.Y, part.Width, part.Height, GraphicsUnit.Pixel, look);
            }
            return b;
        }

        /// <summary>The rows of the gains alone, dark on white, the oldest first. Each gain has a cream-colored icon on its left,
        /// a yin-yang or an arm. Trees, ice and the icons themselves confuse the reader, so they stay out.</summary>
        public static List<Bitmap> Rows(Bitmap game, Rectangle part)
        {
            const int Most = 5;
            // The word of the last letters may stand outside of the part, the icon does not.
            int inside = part.Width; part.Width = Math.Min(game.Width - part.X, part.Width * 7 / 5);
            int w = part.Width, h = part.Height; byte[] c = new byte[4 * w * h];
            BitmapData d = game.LockBits(part, ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
            for (int y = 0; y < h; y++) Marshal.Copy(IntPtr.Add(d.Scan0, y * d.Stride), c, 4 * w * y, 4 * w);
            game.UnlockBits(d);
            List<Rectangle> rows = new List<Rectangle>(); bool[] seen = new bool[w * h]; Stack<int> next = new Stack<int>();
            for (int i = 0; i < w * h; i++)
            {
                if (seen[i] || i % w >= inside || !Cream(c, i)) continue;
                int left = w, right = 0, top = h, bottom = 0, size = 0; seen[i] = true; next.Push(i);
                while (next.Count > 0)
                {
                    int at = next.Pop(), x = at % w, y = at / w; size++;
                    left = Math.Min(left, x); right = Math.Max(right, x); top = Math.Min(top, y); bottom = Math.Max(bottom, y);
                    if (x > 0) Reach(c, seen, next, at - 1);
                    if (x < w - 1) Reach(c, seen, next, at + 1);
                    if (y > 0) Reach(c, seen, next, at - w);
                    if (y < h - 1) Reach(c, seen, next, at + w);
                }
                int wide = right - left + 1, high = bottom - top + 1;
                if (high < 11 || high > h / 6 || wide < high / 2 || wide > high * 3 / 2 || size * 4 < wide * high) continue;
                // The letters stand a little lower than the icon.
                Rectangle row = Rectangle.Intersect(new Rectangle(left + high * 11 / 10, top, high * 8, high * 31 / 20), new Rectangle(0, 0, w, h));
                if (row.Width > high * 2 && row.Height > high / 2 && rows.Count < Most) rows.Add(row);
            }
            return rows.Select(r => Ink(c, w, r)).ToList();
        }
        /// <summary>One page for the reader with rows below each other, or with one row twice side by side. `icon`: how high the icon would be.</summary>
        static Bitmap Page(IList<Bitmap> rows, int icon, bool twice)
        {
            const int Gap = 24; int high = icon * 31 / 20, wide = icon * 8 + 2 * Gap;
            Bitmap page = new Bitmap(twice ? wide * 2 : wide, rows.Count * (high + Gap) + Gap, PixelFormat.Format32bppRgb);
            using (Graphics g = Graphics.FromImage(page))
            {
                g.Clear(Color.White); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                for (int n = 0; n < rows.Count; n++)
                {
                    Rectangle to = new Rectangle(Gap, Gap + n * (high + Gap), rows[n].Width * high / rows[n].Height, high);
                    g.DrawImage(rows[n], to);
                    if (twice) { to.X += wide * 6 / 10; g.DrawImage(rows[n], to); }
                }
            }
            return page;
        }
        /// <summary>The gain in the rows, or null. One reading often misses a letter, and it is quick, so several vote, until two agree.</summary>
        string Vote(IList<Bitmap> rows)
        {
            List<string> all = new List<string>(), votes = new List<string>();
            for (int pass = 0; pass < 4; pass++)
            {
                IEnumerable<IList<Bitmap>> pages = pass == 0 ? new[] { rows } : rows.Select(r => (IList<Bitmap>)new[] { r });
                foreach (IList<Bitmap> page in pages)
                    using (Bitmap b = Page(page, pass == 0 || pass == 3 ? 72 : 56, pass > 1))
                    {
                        List<string> found = Lines(b).Select(Popups.Row).ToList(); all.AddRange(found);
                        IEnumerable<string> clear = found.Select(Popups.Number).Where(n => n != null);
                        votes.AddRange(pass > 1 ? clear.Distinct() : clear);
                    }
                if (votes.GroupBy(n => n).Any(g => g.Count() > 1)) break;
            }
            string kind = all.Select(Popups.Kind).Where(k => k != null).GroupBy(k => k).OrderByDescending(g => g.Count()).Select(g => " " + g.Key).FirstOrDefault();
            // The new gain at the bottom still grows, so the number of most rows counts, else the oldest one.
            string best = votes.GroupBy(n => n).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault();
            return best != null ? best + kind : all.FirstOrDefault(Popups.IsGain);
        }
        static bool Cream(byte[] c, int i) { i *= 4; return c[i + 2] > 200 && c[i + 1] > 185 && c[i] > 160 && c[i + 2] >= c[i]; }
        static void Reach(byte[] c, bool[] seen, Stack<int> next, int at) { if (!seen[at] && Cream(c, at)) { seen[at] = true; next.Push(at); } }
        /// <summary>One row, dark letters on white. The letters are pale, the ground is not: its smallest color is low, whether sea, fire or stone.</summary>
        static Bitmap Ink(byte[] c, int w, Rectangle r)
        {
            int[] pale = new int[r.Width * r.Height], many = new int[256];
            for (int y = 0; y < r.Height; y++) for (int x = 0; x < r.Width; x++)
            {
                int i = 4 * ((r.Y + y) * w + r.X + x), v = Math.Min(c[i], Math.Min(c[i + 1], c[i + 2]));
                pale[y * r.Width + x] = v; many[v]++;
            }
            int ground = Level(many, pale.Length / 2), letter = Math.Max(ground + 40, Level(many, pale.Length * 96 / 100));
            double low = ground + .3 * (letter - ground), high = ground + .8 * (letter - ground);
            // On snow the ground is almost as pale as the letters, so their color has to tell them apart.
            if (ground > 75 && Salmon(c, w, r, pale)) { low = 200; high = 800; }
            else if (ground > 75 && Snow(c, w, r, pale, ground + .7 * (Level(many, pale.Length * 98 / 100) - ground))) { low = 300; high = 550; }
            for (int i = 0; i < pale.Length; i++) pale[i] = (int)Math.Max(0, Math.Min(255, 255 * (pale[i] - low) / (high - low)));
            Letters(pale, r.Width, r.Height);
            Bitmap b = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppRgb); byte[] to = new byte[4 * pale.Length];
            for (int i = 0; i < pale.Length; i++) to[4 * i] = to[4 * i + 1] = to[4 * i + 2] = (byte)(255 - pale[i]);
            BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.WriteOnly, b.PixelFormat);
            Marshal.Copy(to, 0, d.Scan0, to.Length); b.UnlockBits(d); return b;
        }
        /// <summary>The letters of Physique are salmon, which is darker than snow. Puts into `pale` how much each place has that color, up to 1000. False when there is too little of it for a gain.</summary>
        static bool Salmon(byte[] c, int w, Rectangle r, int[] pale)
        {
            int[] red = new int[pale.Length]; int sure = 0;
            for (int i = 0; i < red.Length; i++)
            {
                int at = 4 * ((r.Y + i / r.Width) * w + r.X + i % r.Width), b = c[at], g = c[at + 1], v = c[at + 2];
                red[i] = Math.Max(0, Math.Min(1000, Math.Min((v - 130) * 1000 / 90, (v - Math.Max(g, b) - 15) * 1000 / 50))); if (red[i] > 700) sure++;
            }
            if (sure * 100 < red.Length * 4) return false; Array.Copy(red, pale, red.Length); return true;
        }
        /// <summary>Puts into `pale` how much the color goes from the ground, 0, to the letters, 1000. `sure`: what is paler than this is a letter.
        /// The bright line around the dark border of the letters has the color of the ground, so the brightness counts less. False when there is no clear difference.</summary>
        static bool Snow(byte[] c, int w, Rectangle r, int[] pale, double sure)
        {
            double[] from = new double[3], to = new double[3]; List<int> at = Enumerable.Range(0, pale.Length).Select(i => 4 * ((r.Y + i / r.Width) * w + r.X + i % r.Width)).ToList();
            List<int> letters = at.Where((p, i) => pale[i] > sure).ToList(); if (letters.Count < 5) return false;
            for (int k = 0; k < 3; k++) { int[] many = new int[256], best = new int[256]; foreach (int p in at) many[c[p + k]]++; foreach (int p in letters) best[c[p + k]]++; from[k] = Level(many, at.Count / 2); to[k] = Level(best, letters.Count / 2) - from[k]; }
            const double Light = .3; double gray = to.Average(), all = 3 * Light * gray * gray + to.Sum(v => (v - gray) * (v - gray)); if (gray <= 0 || all < 600) return false;
            for (int i = 0; i < pale.Length; i++)
            {
                double x = c[at[i]] - from[0], y = c[at[i] + 1] - from[1], z = c[at[i] + 2] - from[2], m = (x + y + z) / 3;
                pale[i] = (int)(1000 * (3 * Light * m * gray + (x - m) * (to[0] - gray) + (y - m) * (to[1] - gray) + (z - m) * (to[2] - gray)) / all);
            }
            return true;
        }
        /// <summary>Takes away what is no letter: what reaches in from outside, such as a tree or the icon, what is only a little pale, and the golden line below.</summary>
        static void Letters(int[] ink, int w, int h)
        {
            const int Solid = 90; bool[] seen = new bool[ink.Length], keep = new bool[ink.Length]; List<int> piece = new List<int>();
            for (int i = 0; i < ink.Length; i++)
            {
                if (seen[i] || ink[i] < Solid) continue;
                piece.Clear(); piece.Add(i); seen[i] = true; int most = 0, left = w, right = 0, top = h, bottom = 0;
                for (int n = 0; n < piece.Count; n++)
                {
                    int at = piece[n], x = at % w, y = at / w; most = Math.Max(most, ink[at]);
                    left = Math.Min(left, x); right = Math.Max(right, x); top = Math.Min(top, y); bottom = Math.Max(bottom, y);
                    foreach (int to in new[] { x > 0 ? at - 1 : at, x < w - 1 ? at + 1 : at, y > 0 ? at - w : at, y < h - 1 ? at + w : at })
                        if (!seen[to] && ink[to] >= Solid) { seen[to] = true; piece.Add(to); }
                }
                bool line = right - left > h / 2 && bottom - top < h / 4;
                if (line || most < 170 || left == 0 || top == 0 || bottom == h - 1) continue;
                // With the soft edge around it.
                foreach (int at in piece) foreach (int to in new[] { at, at - 1, at + 1, at - w, at + w }) if (to >= 0 && to < keep.Length) keep[to] = true;
            }
            for (int i = 0; i < ink.Length; i++) if (!keep[i]) ink[i] = 0;
        }
        static int Level(int[] many, int count) { int v = 0; for (int sum = many[0]; sum < count && v < 255; sum += many[++v]) { } return v; }

        /// <summary>The line with a gain above the character, or null. Reads the picture in several ways, because each one misses some.</summary>
        public string FindGain(Bitmap game)
        {
            // The gains float above the character, higher or lower with the camera.
            Rectangle part = new Rectangle((int)(game.Width * .41), (int)(game.Height * .07), (int)(game.Width * .19), (int)(game.Height * .42));
            // A smaller window has smaller letters.
            double fit = Math.Min(2, Math.Max(1, 1000.0 / game.Height));
            // Who trains Physique lies down, and then the icon is further to the left.
            int left = (int)(game.Width * .05); List<Bitmap> rows = Rows(game, new Rectangle(part.X - left, part.Y, part.Width + left, part.Height));
            string gain = rows.Count == 0 ? null : Vote(rows);
            foreach (Bitmap row in rows) row.Dispose();
            if (gain != null) return gain;
            // No icon in sight, or none of the rows is clear: the whole part.
            // A gain without a clear number is a gain, but two more ways may read the number.
            string unclear = null; int more = 2;
            foreach (Way way in ways)
            {
                List<string> found;
                using (Bitmap b = Cut(game, part, way.Scale * fit, way.Look)) found = Lines(b).Where(Popups.IsGain).ToList();
                string clear = found.FirstOrDefault(l => Popups.Exact(l, null) != null) ?? found.FirstOrDefault(l => Popups.Exact(l, "Qi") != null);
                if (clear != null) { ways.Remove(way); ways.Insert(0, way); return clear; }
                if (unclear == null && found.Count > 0) unclear = found[0];
                if (unclear != null && more-- == 0) return unclear;
            }
            return unclear;
        }

        public bool IsDisconnected(Bitmap game) { return Popups.IsDisconnected(string.Join(" ", Lines(game))); }
        public bool IsKicked(Bitmap game) { return Popups.IsKicked(string.Join(" ", Lines(game))); }
    }
}
