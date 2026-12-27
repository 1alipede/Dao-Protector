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

        public static string Message(Alert alert, bool disconnected, string lastGain, DateTime lastAt, int seconds, string ping)
        {
            string last = lastGain == null ? "" : "\n\n**Last gain:** " + lastGain + " at " + lastAt.ToString("h:mm:ss tt", System.Globalization.CultureInfo.InvariantCulture);
            Func<string, string> what = todo => last + (last == "" ? "\n\n" : "\n") + "**What to do:** " + todo;
            switch (alert)
            {
                case Alert.Back: return Webhook.Body("✅ Cultivating Again", "Your " + (lastGain != null && lastGain.EndsWith(" Qi") ? "Qi" : lastGain != null && lastGain.EndsWith(" Physique") ? "Physique" : "Qi or Physique") + " is going up again. You do not need to do anything.", 0x3BA55D, "");
                case Alert.Closed: return Webhook.Body("❌ Roblox Is Closed", "The game is not open, so you are not cultivating." + what("Open the game and start cultivating again."), 0xED4245, ping);
                case Alert.Minimized: return Webhook.Body("🙈 I Cannot See the Game", "Roblox is minimized, so I cannot check your gains." + what("Open its window again. Other windows may cover it."), 0xFAA61A, ping);
                default:
                    return disconnected ? Webhook.Body("🔌 Roblox Disconnected", "The game lost its connection, so you are not cultivating." + what("Join the game again."), 0xED4245, ping)
                        : Webhook.Body("⚠️ You Stopped Cultivating", "I saw no Qi or Physique gain for " + seconds + " seconds." + what("Look at the game and start cultivating again."), 0xED4245, ping);
            }
        }
    }

    /// <summary>What the window shows after each look.</summary>
    public class State
    {
        public string Text = "", Gain, Kind;
        /// <summary>`Seen`: this look showed a gain.</summary>
        public bool Good, Alerted, Seen;
        public View View = View.NoGain;
        /// <summary>Since when there is no gain: the last one, the start of the session or the end of alchemy, whichever came last.</summary>
        public DateTime LastGain;
        public int Alerts;
        /// <summary>The next click against the idle kick, or null when that is off.</summary>
        public DateTime? NextClick;
        public bool ClickFails;
        /// <summary>The user paused the watch, or plays.</summary>
        public bool Paused;
        /// <summary>Alchemy is on or it is paused, so a missing gain does not count. False when something is wrong anyway: the game is hidden, closed or disconnected.</summary>
        public bool Held;
        /// <summary>The game cannot be seen at all. The window shows that at once, although the alert waits.</summary>
        public bool Hidden { get { return View == View.Minimized || View == View.Closed; } }
        public bool Alarm { get { return !Paused && (Alerted || Hidden); } }
        public State With(string text) { State s = (State)MemberwiseClone(); s.Text = text; return s; }
    }

    /// <summary>Looks at the game once a second until it is stopped.</summary>
    public class Runner
    {
        /// <summary>`Body`: the text for a Discord ID to ping.</summary>
        class Message { public Func<string, string> Body; public Shot Shot; }

        readonly string process;
        readonly int seconds;
        readonly Action<State> tell;
        readonly Func<string, string, Shot, string> post;
        readonly Func<IntPtr, Func<bool>, bool> click;
        readonly Func<IntPtr, PointF, Func<bool>, bool> press;
        readonly ManualResetEvent stop = new ManualResetEvent(false);
        /// <summary>Asked at every look, from the thread of this.</summary>
        public Func<bool> Alchemy = () => false, Brewing = () => false;
        /// <summary>Off until the window turns it on. It can change while this runs.</summary>
        public readonly AntiAfk Afk = new AntiAfk();
        /// <summary>The status cards, and where they go. "" for nowhere.</summary>
        public readonly ReportClock Clock = new ReportClock();
        public volatile string Goal = "";
        readonly Func<IntPtr, Func<Bitmap>, Reader, Func<bool>, Trip> trip;
        /// <summary>The pills outlive a session: a round of them lasts for hours.</summary>
        public PillKeeper Pills = new PillKeeper();
        public Taker Take;
        public Herbs Garden = new Herbs();
        public Gardener Look;
        /// <summary>Closes what a visit has left open in the game.</summary>
        public Func<IntPtr, Func<Bitmap>, Reader, Func<bool>, bool> Clear = (h, look, reader, wanted) => true;
        readonly Leftover left = new Leftover();
        public readonly Pause Pause = new Pause();
        /// <summary>The boosts for the window. They outlive a session too.</summary>
        public Signs Signs = new Signs();
        /// <summary>The free rewards of the game, and who claims them. `Told`: something of it changed, so it has to be kept.</summary>
        public Rewards Gifts = new Rewards();
        public Claimer Claims;
        public Action Told = () => { };
        /// <summary>The totals of each day, when to look at the stats for them, and if each finished day gets a card.</summary>
        public Totals Sums = new Totals(null);
        public Study Study = new Study();
        public volatile bool Daily;
        /// <summary>The card about a day is on its way. The next try.</summary>
        volatile bool daily; DateTime dailyNext;
        /// <summary>Why the newest status card did not arrive, or null.</summary>
        volatile string uncarded;
        int stops, restarts;
        /// <summary>`stopped`: until the next gain. `pressed`: this started it again. `ours`: the trip may have stopped it, so that is no stop.</summary>
        bool stopped, pressed, ours;
        readonly DateTime began = DateTime.Now;
        bool brewed;
        readonly Resume resume = new Resume();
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

        public Runner(string process, int seconds, Action<State> tell, Func<string, string, Shot, string> post, Func<IntPtr, Func<bool>, bool> click, Func<IntPtr, PointF, Func<bool>, bool> press, Visit visit, Func<IntPtr, Func<Bitmap>, Reader, Func<bool>, Trip> trip)
        { this.trip = trip; this.process = process; this.seconds = seconds; this.tell = tell; this.post = post; this.click = click; this.press = press; this.visit = visit; }

        public void Start() { new Thread(Run) { IsBackground = true, Name = "Watch" }.Start(); }
        public void Stop() { stop.Set(); }
        /// <summary>A second between two looks. Meanwhile it looks for steps, because half a second of walking counts. False after Stop.</summary>
        bool Next()
        {
            for (int n = 0; n < 4; n++) { if (stop.WaitOne(250)) return false; Pause.Walk(DateTime.Now, Mouse.Walks(GameWindow.Find(process)) && !Brewing()); }
            return true;
        }
        bool Stopped { get { return stop.WaitOne(0); } }
        bool Paused { get { return Pause.On(DateTime.Now); } }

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
                int alerts = 0; bool rested = false; DateTime lately = DateTime.MinValue;
                using (GameWindow game = new GameWindow(process))
                    do
                    {
                        View view = View.NoGain;
                        string seen = null;
                        bool lost = false;
                        string trouble = null, back = null;
                        Square square = new Square(); PointF place = PointF.Empty; bool looked = false;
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
                                    else if (Afk.On && steady.Kind != null && DateTime.Now - watch.Since >= TimeSpan.FromSeconds(4))
                                    {
                                        square = Toolbar.Find(b, steady.Kind); looked = true;
                                        place = new PointF((square.At.X + .5f) / b.Width, (square.At.Y + .5f) / b.Height);
                                    }
                                    if (seen == null && !watch.Alerted && DateTime.Now - watch.Since >= TimeSpan.FromSeconds(seconds)) lost = reader.IsDisconnected(b);
                                }
                            }
                        }
                        catch (Exception e) { view = View.NoGain; game.Dispose(); trouble = "Could not look at the game: " + e.Message; }
                        // A look can take a while. Nothing is sent or clicked after Stop.
                        if (Stopped) break;
                        if (seen != null) { steady.Add(seen); resume.Gained(); lately = DateTime.Now; left.Gained(); if (stopped && pressed) { restarts++; Sums.Restarted(DateTime.Now); } stopped = pressed = ours = false; }
                        string lastGain = steady.Gain;
                        bool hidden = view == View.Minimized || view == View.Closed;
                        // Asked again, because alchemy can start during the look.
                        bool paused = Pause.On(DateTime.Now), held = paused || !hidden && !loss.Sure && (alchemy || Alchemy());
                        // What stopped meanwhile was no stop, and the way back to training begins anew.
                        if (paused) ours = true; else if (rested) resume.Fresh(); rested = paused;
                        Alert alert = Alert.None;
                        if (!held) alert = watch.Look(DateTime.Now, view, loss.Sure);
                        else if (paused || !loss.Maybe) { if (watch.Alerted) Forget(); watch.Hold(DateTime.Now); }
                        if (alert != Alert.None && alert != Alert.Back) { alerts++; if (!stopped) { stopped = true; stops++; Sums.Stopped(DateTime.Now); } }
                        if (alert != Alert.None)
                        {
                            DateTime at = watch.LastGain; bool gone = lost || loss.Sure;
                            Send(who => Sender.Message(alert, gone, lastGain, at, seconds, who), last == null ? null : Picture(last, hidden || DateTime.Now - taken > TimeSpan.FromSeconds(5) ? "The last picture I took, at " + taken.ToString("h:mm:ss tt", System.Globalization.CultureInfo.InvariantCulture) : null), alert == Alert.Back);
                        }
                        KeepAwake();
                        if (looked && !held && !lost && !loss.Sure) back = Return(square, place, steady.Kind, watch.Since);
                        int quiet = (int)(DateTime.Now - watch.Since).TotalSeconds;
                        string alertText = held ? null : AboutAlert(watch.Alerted);
                        string text = paused ? (Pause.Walked ? "You are walking, so it is paused." : "Paused.") : held ? "Paused while alchemy is on." : trouble != null ? trouble : view == View.Closed ? "Roblox is not open." : view == View.Minimized ? "Roblox is minimized. Open its window."
                            : seen != null || lastGain != null && DateTime.Now - watch.LastGain < TimeSpan.FromSeconds(5) ? (lastGain == null ? "Cultivating." : "Cultivating: " + lastGain)
                            : loss.Sure ? "Roblox lost its connection." : watch.Alerted ? "Not cultivating." : "No gain seen for " + quiet + " seconds.";
                        // There is room for two sentences.
                        if (back != null && (alertText == null || alertText == "Alert sent.")) text += " " + back;
                        if (back == null) back = uncarded;
                        State state = new State { Text = alertText == null ? text : text + " " + alertText, Good = !held && !hidden && !loss.Sure && quiet < 5 && alertText == null, View = view, Gain = lastGain, Kind = steady.Kind,
                            LastGain = watch.Since, Alerted = watch.Alerted && !held, Alerts = alerts, Seen = seen != null, NextClick = Afk.Next, ClickFails = Afk.Fails, Held = held, Paused = paused };
                        tell(state);
                        DateTime? next; if (Goal != "" && Garden.Ring(DateTime.Now, out next)) Tell(who => Notice.Ripe(next, who), null, 20);
                        // A gain shows only every few seconds.
                        Sums.Look(DateTime.Now, DateTime.Now - lately < TimeSpan.FromSeconds(8) ? steady.Kind : null);
                        double? qi, physique; if (Study.Carry(DateTime.Now, out qi, out physique)) Sums.Profile(DateTime.Now, qi, physique);
                        Yesterday();
                        // A pill runs out whether one trains or not, so only a gain just now counts as training.
                        string trains = view == View.Gain && !alchemy && !paused ? steady.Kind : null; bool free = !paused && !alchemy && view != View.Closed && !lost && !loss.Sure;
                        if (free && left.Due(DateTime.Now, Mouse.Quiet()))
                        {
                            IntPtr h = GameWindow.Find(process);
                            if (h != IntPtr.Zero && !Brewing() && !Alchemy())
                            {
                                tell(state.With("Closing what is still open in the game.")); bool done;
                                visit.Begin(h, Mouse.InFront());
                                try { done = Clear(h, () => { View none; return game.Take(out none); }, reader, () => !Stopped && !Paused && !Brewing() && !Alchemy()); }
                                finally { visit.End(DateTime.Now); visit.On(DateTime.Now, Mouse.InFront); }
                                left.Tried(DateTime.Now, done); if (done && !watch.Alerted) watch.Hold(DateTime.Now);
                            }
                        }
                        else if (Pills.Due(DateTime.Now, trains, Mouse.Quiet()))
                        {
                            IntPtr h = GameWindow.Find(process);
                            if (h != IntPtr.Zero && !Brewing() && !Alchemy())
                            {
                                tell(state.With(Plans(trains)));
                                Feed(h, () => { View none; return game.Take(out none); }, reader, trains);
                                if (!watch.Alerted) watch.Hold(DateTime.Now);
                            }
                        }
                        else if (free && Gifts.Due(DateTime.Now, Mouse.Quiet()))
                        {
                            IntPtr h = GameWindow.Find(process);
                            if (h != IntPtr.Zero && !Brewing() && !Alchemy())
                            {
                                tell(state.With("Claiming your rewards."));
                                Gift(h, () => { View none; return game.Take(out none); }, reader);
                                if (!watch.Alerted) watch.Hold(DateTime.Now);
                            }
                        }
                        else if (free && Goal != "" && Garden.Due(DateTime.Now, Mouse.Quiet()))
                        {
                            IntPtr h = GameWindow.Find(process);
                            if (h != IntPtr.Zero && !Brewing() && !Alchemy())
                            {
                                tell(state.With("Looking at your garden."));
                                Weed(h, () => { View none; return game.Take(out none); }, reader);
                                if (!watch.Alerted) watch.Hold(DateTime.Now);
                            }
                        }
                        else if (free && Goal != "" && Clock.Due(DateTime.Now, Mouse.Quiet()))
                        {
                            IntPtr h = GameWindow.Find(process);
                            if (h != IntPtr.Zero && !Brewing() && !Alchemy())
                            {
                                tell(state.With("Reading your boosts and stats for Discord."));
                                Card(h, () => { View none; return game.Take(out none); }, reader, new Report { Kind = steady.Kind ?? "", Gain = lastGain ?? "", Training = !hidden && quiet < 8, Session = DateTime.Now - began, Stops = stops, Restarts = restarts });
                                // Nobody could see a gain behind the open menus.
                                if (!watch.Alerted) watch.Hold(DateTime.Now);
                            }
                        }
                        else if (free && trains != null && Study.Due(DateTime.Now, Mouse.Quiet()))
                        {
                            IntPtr h = GameWindow.Find(process);
                            if (h != IntPtr.Zero && !Brewing() && !Alchemy())
                            {
                                tell(state.With("Looking at your stats for the totals."));
                                Trip t = Tour(h, () => { View none; return game.Take(out none); }, reader); if (t == null) Study.Later(DateTime.Now); else if (t.Stats != null) t.Stats.Dispose();
                                if (!watch.Alerted) watch.Hold(DateTime.Now);
                            }
                        }
                    } while (Next());
            }
            catch (Exception e) { tell(new State { Text = "Stopped: " + e.Message, View = View.Closed }); }
            finally { if (last != null) last.Dispose(); Sums.Save(); }
        }

        /// <summary>What the window says during a visit.</summary>
        string Plans(string kind) { PillPlan p = Pills.Plan(kind, DateTime.Now); return p.Glance ? "Looking at your boosts." : p.Wishes.Boosts ? "Looking at your boosts and pills." : "Taking pills for " + kind + "."; }
        /// <summary>One visit to the pill page of the game.</summary>
        void Feed(IntPtr h, Func<Bitmap> look, Reader reader, string kind)
        {
            PillVisit v;
            visit.Begin(h, Mouse.InFront());
            try { v = Take(h, look, reader, () => !Stopped && !Paused && !Brewing() && !Alchemy() && Pills.On, kind, Pills.Plan(kind, DateTime.Now)); }
            finally { visit.End(DateTime.Now); visit.On(DateTime.Now, Mouse.InFront); }
            ours = true; left.Visited(DateTime.Now);
            if (v == null) { Pills.Later(DateTime.Now, kind); return; }
            Pills.Done(DateTime.Now, kind, v); Afk.Used(DateTime.Now); if (v.All != null) Signs.Read(DateTime.Now, v.All); if (v.Now != null) Signs.Took(DateTime.Now, kind, v.Now); Sums.Took(DateTime.Now, v.Took);
            bool told = Pills.Known(kind, v);
            if (Notice.Pills(kind, v, told, "") != null) Tell(who => Notice.Pills(kind, v, told, who), null, 20);
        }

        /// <summary>One look at the garden of the game.</summary>
        void Weed(IntPtr h, Func<Bitmap> look, Reader reader)
        {
            GardenVisit v;
            visit.Begin(h, Mouse.InFront());
            try { v = Look(h, look, reader, () => !Stopped && !Paused && !Brewing() && !Alchemy() && Garden.On); }
            finally { visit.End(DateTime.Now); visit.On(DateTime.Now, Mouse.InFront); }
            ours = true; left.Visited(DateTime.Now);
            if (v == null) { Garden.Later(DateTime.Now); return; }
            Afk.Used(DateTime.Now); string body = Garden.Done(DateTime.Now, v.Page); if (body != null) Tell(who => body, null, 4);
        }

        /// <summary>A card to the link for cards, in the background, and again when it does not arrive. An old one is worth nothing, so it is not tried for ever.</summary>
        void Tell(Func<string, string> body, Shot shot, int tries)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                for (int n = 0; n < tries; n++)
                {
                    string to = Goal, who; lock (gate) who = ping; if (to == "" || Stopped) return;
                    uncarded = post(to, body(who), shot); if (uncarded == null || stop.WaitOne(15000)) return;
                }
            });
        }

        /// <summary>One visit to the rewards of the game.</summary>
        void Gift(IntPtr h, Func<Bitmap> look, Reader reader)
        {
            RewardVisit v;
            visit.Begin(h, Mouse.InFront());
            try { v = Claims(h, look, reader, () => !Stopped && !Paused && !Brewing() && !Alchemy() && Gifts.On); }
            finally { visit.End(DateTime.Now); visit.On(DateTime.Now, Mouse.InFront); }
            ours = true; left.Visited(DateTime.Now);
            if (v == null) { Gifts.Later(DateTime.Now); return; }
            Afk.Used(DateTime.Now); string body = Gifts.Done(DateTime.Now, v); Sums.Claimed(DateTime.Now, v.Took.Count + (v.Day != 0 ? 1 : 0)); Told();
            if (body != null) Tell(who => body, null, 20);
        }

        /// <summary>The card about the day before, soon after midnight, or later when the app was closed then.</summary>
        void Yesterday()
        {
            if (!Daily || Goal == "" || daily || DateTime.Now < dailyNext && dailyNext - DateTime.Now < TimeSpan.FromHours(1)) return;
            dailyNext = DateTime.Now.AddMinutes(1); Day d = Sums.Finished(DateTime.Now); if (d == null) return;
            daily = true; string body = TotalsCard.Body(d, DateTime.Now), to = Goal;
            ThreadPool.QueueUserWorkItem(_ => { try { if (post(to, body, null) == null) Sums.Sent(d); } finally { daily = false; } });
        }

        /// <summary>One trip through the menus of the game, to the boosts and the stats. Null when the user came back. The caller disposes the picture.</summary>
        Trip Tour(IntPtr h, Func<Bitmap> look, Reader reader)
        {
            Trip t;
            visit.Begin(h, Mouse.InFront());
            try { t = trip(h, look, reader, () => !Stopped && !Paused && !Brewing() && !Alchemy()); }
            finally { visit.End(DateTime.Now); visit.On(DateTime.Now, Mouse.InFront); }
            ours = true; left.Visited(DateTime.Now); if (t == null) return null;
            Afk.Used(DateTime.Now); if (t.Whole && t.Boosts != null) Signs.Read(DateTime.Now, t.Boosts);
            double? qi = null, physique = null; if (t.Stats != null) ProfileReader.Read(reader, t.Stats, out qi, out physique);
            Sums.Profile(DateTime.Now, qi, physique); Study.Done(DateTime.Now, qi, physique); return t;
        }
        /// <summary>That trip, and then the card with what it brought.</summary>
        void Card(IntPtr h, Func<Bitmap> look, Reader reader, Report r)
        {
            Shot shot = null; Trip t = Tour(h, look, reader);
            if (t == null) { Clock.Later(DateTime.Now); return; }
            Clock.Done(DateTime.Now); r.Boosts = t.Boosts; r.Garden = Garden.About(DateTime.Now);
            if (t.Stats != null) using (t.Stats) shot = Picture(t.Stats, null);
            string body = ReportCard.Body(r, DateTime.Now);
            Tell(who => body, shot, 4);
        }

        void KeepAwake()
        {
            // One look longer than the brew itself, so that the pause after it is never too short.
            bool brews = Brewing();
            if (brews || brewed) Afk.Wait(DateTime.Now);
            brewed = brews;
            IntPtr h = GameWindow.Find(process);
            if (h == IntPtr.Zero) return;
            if (Mouse.Playing(h)) { left.Played(DateTime.Now); Clock.Played(DateTime.Now); Pills.Played(DateTime.Now); Garden.Played(DateTime.Now); Gifts.Played(DateTime.Now); Study.Played(DateTime.Now); }
            if (!Afk.On) return;
            // The click opens a minimized game and minimizes it again before it returns, so no look ever sees it open.
            // Who plays may have stopped the training to do something else, so that counts at every look.
            if (Mouse.Playing(h)) { Afk.Used(DateTime.Now); resume.Played(DateTime.Now); }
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

        /// <summary>Goes back to training when that stopped. Gives what to say about it, or null.</summary>
        string Return(Square square, PointF at, string kind, DateTime last)
        {
            IntPtr h = GameWindow.Find(process);
            if (h == IntPtr.Zero || Brewing()) return null;
            // A golden square trains already, and a press would stop it.
            if (square.Is == Training.Off && resume.Due(DateTime.Now, last, Mouse.Quiet()))
            {
                bool done;
                visit.Begin(h, Mouse.InFront());
                try { done = press(h, at, () => !Stopped && !Paused && !Brewing() && !Alchemy()); }
                finally { visit.End(DateTime.Now); visit.On(DateTime.Now, Mouse.InFront); }
                resume.Tried(DateTime.Now);
                if (done) { Afk.Used(DateTime.Now); if (!stopped && !ours) { stops++; Sums.Stopped(DateTime.Now); } if (!ours) stopped = pressed = true; }
            }
            return resume.Over ? "Pressing " + kind + " did not help." : resume.Tries > 0 ? "Pressed " + kind + " in the toolbar."
                : square.Is == Training.Unknown && DateTime.Now - last >= TimeSpan.FromSeconds(10) ? "I cannot see " + kind + " in the toolbar." : null;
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
                    if (stop.WaitOne(15000)) return;
                }
            });
        }
    }
}
