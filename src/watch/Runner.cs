using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;

namespace Cultivation
{
    /// <summary>A picture of the game for Discord: small enough to send fast.</summary>
    public class Shot
    {
        public byte[] Jpeg;
        /// <summary>A line below the picture, or null.</summary>
        public string Foot;

        public static Shot Of(Bitmap game, string foot)
        {
            double fit = Math.Min(1, 1280.0 / game.Width);
            using (Bitmap b = new Bitmap(Math.Max(1, (int)(game.Width * fit)), Math.Max(1, (int)(game.Height * fit)), PixelFormat.Format24bppRgb))
            using (MemoryStream m = new MemoryStream())
            using (EncoderParameters p = new EncoderParameters(1))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(game, new Rectangle(0, 0, b.Width, b.Height));
                }
                p.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 82L);
                b.Save(m, ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid), p);
                return new Shot { Jpeg = m.ToArray(), Foot = foot };
            }
        }

        /// <summary>The game right now, or null when it cannot be seen.</summary>
        public static Shot Now(string process)
        {
            try
            {
                View view;
                using (GameWindow game = new GameWindow(process)) using (Bitmap b = game.Take(out view)) return b == null ? null : Of(b, null);
            }
            catch (Exception) { return null; }
        }
    }

    public static class Sender
    {
        /// <summary>The message and its picture in one piece, the way a web form sends a file.</summary>
        static byte[] Form(string body, Shot shot, string mark)
        {
            using (MemoryStream m = new MemoryStream())
            {
                Action<string> text = s => { byte[] d = Encoding.UTF8.GetBytes(s); m.Write(d, 0, d.Length); };
                text("--" + mark + "\r\nContent-Disposition: form-data; name=\"payload_json\"\r\nContent-Type: application/json\r\n\r\n" + Webhook.WithPicture(body, shot.Foot));
                text("\r\n--" + mark + "\r\nContent-Disposition: form-data; name=\"files[0]\"; filename=\"game.jpg\"\r\nContent-Type: image/jpeg\r\n\r\n");
                m.Write(shot.Jpeg, 0, shot.Jpeg.Length);
                text("\r\n--" + mark + "--\r\n");
                return m.ToArray();
            }
        }

        /// <summary>Null when Discord took the message, otherwise what went wrong. Never says the link. `shot`: a picture, or null.</summary>
        public static string Post(string link, string body, Shot shot)
        {
            try
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                HttpWebRequest r = (HttpWebRequest)WebRequest.Create(link);
                r.Method = "POST"; r.UserAgent = "DaoProtector/1.0"; r.Timeout = shot == null ? 15000 : 30000;
                // Windows allows two at a time, so a message that hangs could hold the next one back.
                r.ServicePoint.ConnectionLimit = 10;
                string mark = "watcher" + Guid.NewGuid().ToString("N");
                r.ContentType = shot == null ? "application/json" : "multipart/form-data; boundary=" + mark;
                byte[] data = shot == null ? Encoding.UTF8.GetBytes(body) : Form(body, shot, mark);
                using (Stream s = r.GetRequestStream()) s.Write(data, 0, data.Length);
                using (r.GetResponse()) return null;
            }
            catch (WebException e)
            {
                HttpWebResponse answer = e.Response as HttpWebResponse;
                if (answer == null) return "Discord cannot be reached. Check your internet.";
                int code;
                using (answer) code = (int)answer.StatusCode;
                // When Discord does not want the picture, the alert itself must still arrive.
                if (shot != null && (code == 400 || code == 403 || code == 413 || code == 415)) return Post(link, body, null);
                return code == 404 || code == 401 ? "Discord does not know this webhook link." : "Discord refused the message (" + code + ").";
            }
            // Such as a connection that is cut in the middle.
            catch (Exception) { return "The message could not be sent to Discord."; }
        }

        /// <summary>How much is left, in words.</summary>
        public static string About(double left)
        {
            foreach (var p in new[] { new { Of = 2 / 3.0, Word = "two thirds" }, new { Of = .5, Word = "half" }, new { Of = 1 / 3.0, Word = "a third" }, new { Of = .25, Word = "a quarter" }, new { Of = .2, Word = "a fifth" }, new { Of = .1, Word = "a tenth" } })
                if (Math.Abs(left - p.Of) < .02) return "about " + p.Word + " of before";
            return left < .01 ? "less than 1% of before" : "about " + Math.Round(left * 100) + "% of before";
        }
        public static string Fell(Drop d, string ping)
        {
            return Webhook.Body("📉 " + d.Kind + " Gain Dropped", "From **" + d.From + "** to **" + d.To + "**, " + About(d.Left) + ". A boost or pill may have run out.", 0xFAA61A, ping);
        }

        public static string Message(Alert alert, bool disconnected, string lastGain, DateTime lastAt, int seconds, string ping)
        {
            string last = lastGain == null ? "" : "\nLast gain: **" + lastGain + "** at " + lastAt.ToString("h:mm:ss tt", System.Globalization.CultureInfo.InvariantCulture) + ".";
            switch (alert)
            {
                case Alert.Back: return Webhook.Body("✅ Cultivating Again", "Your Qi or Physique is going up again.", 0x3BA55D, "");
                case Alert.Closed: return Webhook.Body("❌ Roblox Is Closed", "You are not cultivating, because the game is not open." + last, 0xED4245, ping);
                case Alert.Minimized: return Webhook.Body("🙈 I Cannot See the Game", "Roblox is minimized, so I cannot check. Open its window again. Other windows may cover it." + last, 0xFAA61A, ping);
                default:
                    return disconnected ? Webhook.Body("🔌 Roblox Disconnected", "You are not cultivating, because the game lost its connection." + last, 0xED4245, ping)
                        : Webhook.Body("⚠️ You Stopped Cultivating", "I saw no Qi or Physique gain for " + seconds + " seconds." + last, 0xED4245, ping);
            }
        }
    }

    /// <summary>What the window shows after each look.</summary>
    public class State
    {
        public string Text = "", Gain, Kind;
        /// <summary>For a minute after the gain got smaller: "Qi gain dropped from +41.2T to +13.7T." Otherwise null.</summary>
        public string Dropped;
        /// <summary>`Seen`: this look showed a gain.</summary>
        public bool Good, Alerted, Seen;
        public View View = View.NoGain;
        /// <summary>Since when there is no gain: the last one, the start of the session or the end of alchemy, whichever came last.</summary>
        public DateTime LastGain;
        public int Alerts;
        /// <summary>The next click against the idle kick, or null when that is off.</summary>
        public DateTime? NextClick;
        public bool ClickFails;
        /// <summary>Alchemy is on, so a missing gain does not count. False when something is wrong anyway: the game is hidden, closed or disconnected.</summary>
        public bool Held;
        /// <summary>The game cannot be seen at all. The window shows that at once, although the alert waits.</summary>
        public bool Hidden { get { return View == View.Minimized || View == View.Closed; } }
        public bool Alarm { get { return Alerted || Hidden; } }
    }

    /// <summary>Looks at the game once a second until it is stopped.</summary>
    public class Runner
    {
        /// <summary>`Body`: the text for a Discord ID to ping.</summary>
        class Message { public Func<string, string> Body; public Shot Shot; }

        /// <summary>Milliseconds until a message that did not arrive is tried again. Only the tests change it.</summary>
        public static int Again = 15000;

        readonly string process;
        readonly int seconds;
        readonly Action<State> tell;
        readonly Func<string, string, Shot, string> post;
        readonly Func<IntPtr, Func<bool>, bool> click;
        readonly ManualResetEvent stop = new ManualResetEvent(false);
        /// <summary>Asked at every look, from the thread of this.</summary>
        public Func<bool> Alchemy = () => false, Brewing = () => false, Drops = () => true;
        /// <summary>Off until the window turns it on. It can change while this runs.</summary>
        public readonly AntiAfk Afk = new AntiAfk();
        bool brewed;
        readonly Visit visit;

        /// <summary>For everything below, which several threads use.</summary>
        readonly object gate = new object();
        string link = "", ping = "";
        /// <summary>Counts the messages, so that an old one is not tried again after a newer one.</summary>
        int newest;
        /// <summary>The newest message while it has not arrived, or null.</summary>
        Message open;
        /// <summary>Why the newest message did not arrive, or null. And if it did.</summary>
        string unsent;
        bool arrived;

        public Runner(string process, int seconds, Action<State> tell, Func<string, string, Shot, string> post, Func<IntPtr, Func<bool>, bool> click, Visit visit)
        { this.process = process; this.seconds = seconds; this.tell = tell; this.post = post; this.click = click; this.visit = visit; }

        public void Start() { new Thread(Run) { IsBackground = true, Name = "Watch" }.Start(); }
        public void Stop() { stop.Set(); }
        bool Stopped { get { return stop.WaitOne(0); } }

        /// <summary>Where the alerts go. An alert that did not arrive yet goes to a new link at once.</summary>
        public void Reach(string link, string ping)
        {
            lock (gate)
            {
                this.ping = ping;
                if (this.link == link) return;
                this.link = link; newest++; unsent = null;
                if (open != null) Deliver();
            }
        }

        void Run()
        {
            // The newest picture, and when it was taken. After the game closed, it still shows what happened last.
            Bitmap last = null;
            DateTime taken = DateTime.Now;
            try
            {
                Reader reader = new Reader();
                Watch watch = new Watch(DateTime.Now, TimeSpan.FromSeconds(seconds));
                LossCheck loss = new LossCheck();
                Steady steady = new Steady();
                DropCheck falls = new DropCheck(); Drop drop = null; DateTime dropped = DateTime.MinValue;
                int alerts = 0;
                using (GameWindow game = new GameWindow(process))
                    do
                    {
                        View view = View.NoGain;
                        string seen = null;
                        bool lost = false;
                        string trouble = null;
                        bool alchemy = Alchemy();
                        if (!alchemy) loss.Saw(false);
                        try
                        {
                            // Alchemy leaves no gains to read, so a visible game costs only a rare look for a lost connection.
                            bool rest = alchemy && Mouse.CanSee(GameWindow.Find(process)), check = rest && loss.Due(DateTime.Now, Brewing());
                            Bitmap b = !rest || check ? game.Take(out view) : null;
                            if (b != null)
                            {
                                if (last != null) last.Dispose();
                                last = b; taken = DateTime.Now; view = View.NoGain;
                                if (check) loss.Saw(reader.IsKicked(b));
                                else
                                {
                                    seen = reader.FindGain(b);
                                    if (seen != null) view = View.Gain;
                                    if (seen == null && !watch.Alerted && DateTime.Now - watch.Since >= TimeSpan.FromSeconds(seconds)) lost = reader.IsDisconnected(b);
                                }
                            }
                        }
                        catch (Exception e) { view = View.NoGain; game.Dispose(); trouble = "Could not look at the game: " + e.Message; }
                        // A look can take a while. Nothing is sent or clicked after Stop.
                        if (Stopped) break;
                        if (seen != null) steady.Add(seen);
                        string lastGain = steady.Gain;
                        bool hidden = view == View.Minimized || view == View.Closed;
                        // Asked again, because alchemy can start during the look.
                        bool held = !hidden && !loss.Sure && (alchemy || Alchemy());
                        Alert alert = Alert.None;
                        if (!held) alert = watch.Look(DateTime.Now, view, loss.Sure);
                        else if (!loss.Maybe) { if (watch.Alerted) Forget(); watch.Hold(DateTime.Now); }
                        if (alert != Alert.None && alert != Alert.Back) alerts++;
                        if (alert != Alert.None)
                        {
                            DateTime at = watch.LastGain; bool gone = lost || loss.Sure;
                            Send(who => Sender.Message(alert, gone, lastGain, at, seconds, who), last == null ? null : Picture(last, hidden || DateTime.Now - taken > TimeSpan.FromSeconds(5) ? "The last picture I took, at " + taken.ToString("h:mm:ss tt", System.Globalization.CultureInfo.InvariantCulture) : null), alert == Alert.Back);
                        }
                        // Looked for also while it is switched off, so that switching it on brings no old news.
                        Drop fell = seen != null && !held ? falls.Look(DateTime.Now, seen, steady.Kind) : null;
                        if (fell != null && Drops())
                        {
                            drop = fell; dropped = DateTime.Now; alerts++;
                            Mention(who => Sender.Fell(fell, who), last == null ? null : Picture(last, null));
                        }
                        if (!Drops() || DateTime.Now - dropped > TimeSpan.FromMinutes(1)) drop = null;
                        KeepAwake();
                        int quiet = (int)(DateTime.Now - watch.Since).TotalSeconds;
                        string alertText = held ? null : AboutAlert(watch.Alerted);
                        string text = held ? "Paused while alchemy is on." : trouble != null ? trouble : view == View.Closed ? "Roblox is not open." : view == View.Minimized ? "Roblox is minimized. Open its window."
                            : seen != null || lastGain != null && DateTime.Now - watch.LastGain < TimeSpan.FromSeconds(5) ? (lastGain == null ? "Cultivating." : "Cultivating: " + lastGain + (drop == null || lastGain != drop.To + " " + drop.Kind ? "" : ". It was " + drop.From + " before."))
                            : loss.Sure ? "Roblox lost its connection." : watch.Alerted ? "Not cultivating." : "No gain seen for " + quiet + " seconds.";
                        tell(new State { Text = alertText == null ? text : text + " " + alertText, Good = !held && !hidden && !loss.Sure && quiet < 5 && alertText == null, View = view, Gain = lastGain, Kind = steady.Kind, Dropped = drop == null ? null : drop.Kind + " gain dropped from " + drop.From + " to " + drop.To + ".",
                            LastGain = watch.Since, Alerted = watch.Alerted && !held, Alerts = alerts, Seen = seen != null, NextClick = Afk.Next, ClickFails = Afk.Fails, Held = held });
                    } while (!stop.WaitOne(1000));
            }
            catch (Exception e) { tell(new State { Text = "Stopped: " + e.Message, View = View.Closed }); }
            finally { if (last != null) last.Dispose(); }
        }

        void KeepAwake()
        {
            // One look longer than the brew itself, so that the pause after it is never too short.
            bool brews = Brewing();
            if (brews || brewed) Afk.Wait(DateTime.Now);
            brewed = brews;
            if (!Afk.On) return;
            IntPtr h = GameWindow.Find(process);
            if (h == IntPtr.Zero) return;
            // The click opens a minimized game and minimizes it again before it returns, so no look ever sees it open.
            if (Mouse.Playing(h)) Afk.Used(DateTime.Now);
            else if (Afk.Due(DateTime.Now, Mouse.Quiet()))
            {
                // A brew can open, or Stop can come, while the game is brought to the front.
                bool done;
                visit.Begin(h, Mouse.InFront());
                try { done = click(h, () => !Stopped && !Brewing()); }
                // Asked at once, so that a user who comes back soon after it is not taken for the visit.
                finally { visit.End(DateTime.Now); visit.On(DateTime.Now, Mouse.InFront); }
                if (done) Afk.Used(DateTime.Now);
                else if (Brewing()) Afk.Wait(DateTime.Now);
                else Afk.Failed(DateTime.Now);
            }
        }

        /// <summary>An alert without a picture is better than none.</summary>
        static Shot Picture(Bitmap b, string foot) { try { return Shot.Of(b, foot); } catch (Exception) { return null; } }

        /// <summary>What happened to the newest message, or null when there is nothing to say.</summary>
        string AboutAlert(bool alerted)
        {
            lock (gate) return unsent != null ? unsent : !alerted ? null : arrived ? "Alert sent." : link == "" ? "The alert shows only here, nothing is sent to Discord." : "Sending the alert…";
        }

        void Send(Func<string, string> body, Shot shot, bool back)
        {
            lock (gate)
            {
                newest++; arrived = false;
                // Without a link nobody got the alert, so nobody needs to hear later that it is over.
                open = back && link == "" ? null : new Message { Body = body, Shot = shot };
                if (open != null) Deliver();
            }
        }

        /// <summary>For the smaller gain, which matters less than the other alerts. It goes its own way, so it never takes the place of one, and none waits for it.
        /// Without a link it is only shown, and a link that comes later does not get it.</summary>
        void Mention(Func<string, string> body, Shot shot)
        {
            new Thread(() =>
            {
                for (int n = 0; n < 20; n++)
                {
                    string to, text;
                    lock (gate) { if (Stopped || !Drops() || link == "") return; to = link; text = body(ping); }
                    if (post(to, text, shot) == null || stop.WaitOne(Again)) return;
                }
            }) { IsBackground = true, Name = "Drop" }.Start();
        }

        /// <summary>The alert is over without a word. If it did not arrive yet, it never will.</summary>
        void Forget() { lock (gate) { newest++; open = null; unsent = null; arrived = false; } }

        /// <summary>In the background, and again when the internet is gone for a moment.</summary>
        void Deliver()
        {
            if (link == "") return;
            int mine = newest; Message m = open;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                for (int n = 0; n < 20; n++)
                {
                    string to, body;
                    lock (gate) { if (mine != newest || Stopped) return; to = link; body = m.Body(ping); }
                    string bad = post(to, body, m.Shot);
                    lock (gate)
                    {
                        if (mine != newest) return;
                        unsent = bad; arrived = bad == null;
                        if (arrived) { open = null; return; }
                    }
                    if (stop.WaitOne(Again)) return;
                }
            });
        }
    }
}
