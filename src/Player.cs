using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Alchemy
{
    /// <summary>One target circle with the ring that closes onto it.</summary>
    class Ring
    {
        const double RimOut = 1.22;                     // the rim's real outer radius = its inner radius x this
        // The closing band's outer edge at the meeting = the rim's inner radius x this. The outer edge tells Perfect from Good best (43 live
        // presses: 3 on the wrong side of the window, with the band's middle 8). The rim's inner edge is steady, its outer one reads up to
        // 17 px too far out in some light.
        const double MeetAt = 1.182;
        const double SpeedMin = .5, SpeedMax = 4.0;     // closing speed, target radii a second (video 1.1-1.5)
        const int MinSamples = 4; const double MinSpan = .10;       // measurements, and seconds between them, before a press
        const double FitWindow = .60;                   // the meeting is fitted on the latest 0.6 s of measurements ...
        const double FitMax = 2.1;                      // ... inside this many radii (herb rings close slowly for their first ~0.3 s, then steadily)

        const double SamePill = .025, OwnShare = .3;    // the first rings: this close to the brew before is the same pill again, and then the own speed counts this much
        const double Bent = .04;                        // measurements this far beside their line (rim radii): the game stood still, the speed is wrong
        const double Jump = .09;                        // measurements this far (rim radii) beside the line of the latest ones are from before a freeze

        public int X, Y;
        public double In, Out, Meet, First, Last, Seen, Planned = double.NaN, Pressed = double.NaN, MeetTime, Speed, Own;
        public bool Rough = true, Done, MouseSet, Clean = true;
        public readonly List<KeyValuePair<double, double>> Samples = new List<KeyValuePair<double, double>>();

        public void SetRim(double rin, double rout) { In = rin; Out = Math.Min(rout, RimOut * rin); Meet = MeetAt * rin; }

        /// <summary>A straight line through the measurements: when the ring meets the rim. False while that is not known.
        /// usual: the speed of the rings before it (rim radii a second, NaN = not known). All rings of a brew are equally fast, what differs is only
        /// the measuring, so the line's speed stays within that +- limit. before: the speed of the brew before, used when this ring looks like it.</summary>
        public bool Predict(double usual = double.NaN, double limit = 0, double before = double.NaN)
        {
            if (Samples.Count == 0) return false;
            double end = Samples[Samples.Count - 1].Key, t0 = double.NaN, st = 0, sr = 0, stt = 0, str = 0;
            use.Clear();
            foreach (KeyValuePair<double, double> s in Samples)
            {
                if (s.Key < end - FitWindow || s.Value > FitMax * Meet) continue;
                if (use.Count == 0) t0 = s.Key;
                double t = s.Key - t0;
                use.Add(new KeyValuePair<double, double>(t, s.Value));
                st += t; sr += s.Value; stt += t * t; str += t * s.Value;
            }
            int n = use.Count;
            if (n < MinSamples || use[n - 1].Key < MinSpan) return false;
            double k = (n * str - st * sr) / (n * stt - st * st), c = (sr - k * st) / n;
            if (-k / Out < SpeedMin || -k / Out > SpeedMax) return false;
            Own = -k / In;
            double off = 0; foreach (KeyValuePair<double, double> u in use) off += Math.Pow(u.Value - c - k * u.Key, 2);
            Clean = Math.Sqrt(off / n) <= Bent * In;
            double speed = Own;
            if (!double.IsNaN(usual)) speed = Math.Max(usual * (1 - limit), Math.Min(usual * (1 + limit), Own));
            else if (!double.IsNaN(before) && Math.Abs(Own / before - 1) < SamePill) speed = before + OwnShare * (Own - before);
            if (speed != Own)
            {
                // A line of that speed through the measurements. When the game or its picture stood still they lie on two lines: the latest is right.
                k = -In * speed; double sum = 0; int m = 0;
                for (int i = n - 1; i >= 0; i--)
                {
                    double at = use[i].Value - k * use[i].Key;
                    if (m > 0 && Math.Abs(at - sum / m) > Jump * In) break;
                    sum += at; m++;
                }
                c = m >= 3 ? sum / m : (sr - k * st) / n;
            }
            MeetTime = t0 + (Meet - c) / k; Speed = -k;
            return true;
        }
        readonly List<KeyValuePair<double, double>> use = new List<KeyValuePair<double, double>>();
    }

    /// <summary>Watches the game and decides. One thread calls Next again and again. The settings and Now may be used from any thread.</summary>
    public class Brain
    {
        const double HintEvery = .40;                   // the bottom line is read this often ...
        const double HintQuiet = .30;                   // ... but not when a press is due within this time
        const double HintKeep = 1.5;                    // a step stays known this long after it was last read
        const double AfterSeal = 12;                    // Pill Tribulation: rings are also played under an unknown hint this long after the seal or the last ring
        const double StartMin = 1.35;                   // a closing ring is taken up only while at least this many radii out
        /// <summary>The press comes this long before the meeting: AimMs, and LeadMs more for the lag of screen and key. Live, measured from pictures:
        /// Perfect from ~102 to ~175 ms before the meeting, Good on both sides.</summary>
        public const double AimMs = 40, LeadMs = 95;
        const double Lost = .35;                        // target gone this long = that ring is over
        const double NearRim = 1.20;                    // closer readings are not used: the ring merges with the rim there and the reading sticks
        const double TrackBox = 2.8;                    // while a ring is followed only this many radii around it are looked at
        const double SlowGrab = .10;                    // a picture that took this long shows the game at the end of the wait, not at its start: not measured
        const double SpeedFrom = 40;                    // rings of one brew close at nearly the same speed: the last 8 pressed in this many seconds count ...
        const int SpeedRings = 3;                       // ... once there are this many. One ring came out at 123 px/s instead of 157 after a freeze: a Miss
        const double LateOk = .25;                      // a late press is still made up to this long after the meeting (late is Good, none is a Miss) ...
        const double SeenOk = .12;                      // ... but only while the closing ring was seen this recently
        const double AfterPress = .6, AfterPressR = .15;            // after a press its place is left alone this long and wide: there is a gold burst
        const double GrowDrop = .30, StillTime = .80;   // a "ring" that grows by this many radii, or has not closed by them in this time, is dropped
        const double MouseClosed = .04;                 // the mouse goes into the circle once the ring has closed by this many radii ...
        const double MouseR = .5;                       // ... and is put back before the press if it is further out than this
        const double GradeFrom = .15, GradeTo = 1.30;   // seconds after a press when its grade is on screen (seen from 0.2 to 0.9)
        const double GradeEvery = .06;
        const double GradeStays = 1.0;                  // the word of the ring before is gone after this

        const double FireLag = .06;                     // the ball is predicted this far ahead (lag of screen and key)
        const double FireDead = .006;                   // no change while the ball is this close to the middle of the zone
        const double HoldMax = 1.2;                     // Space is never held longer than this in one go
        const double BallLost = .20;                    // ball not seen this long: let go
        const double BarTop = .327, BarBottom = .764;   // the ends of the bar, for the window

        const double TapEvery = 1.2;                    // "Skip" and "Continue": one tap in this time
        const double PanelEvery = .6;
        const double ButtonS = 120, ButtonV = 185;      // a gold button has S ~175 V ~130 (grey: S ~70 V ~180, "Take it": S 15)
        const double ButtonSettle = .4;                 // clicked only if it is still gold this long after it was first seen
        const double ClickEvery = 2.0;
        const double PillEvery = .25;                   // the panel of a finished pill is read this often until its numbers are sure ...
        const double PillWait = 2.0;                    // ... and holds back the click on "Refine again" for at most this long
        const double PillMiddle = .35;                  // "Continue" is tapped this much later when the purity above it is not read yet
        const double PillLost = 30;                     // no panel after this long: counted with what is known
        const double StartWait = 7.0;                   // after "Refine" a brew must start within this
        /// <summary>The same button is clicked this often, and "Refine" tried this often without a brew, before it stops.</summary>
        public int ClickTries = 3, StartTries = 2;
        /// <summary>A ring's speed is kept this close to the usual speed of its brew.</summary>
        public double SpeedLimit = .01;

        // The middles of the three circles, from the middle of the width and from the top at 1008 high. The game's cameras are fixed.
        static readonly int[][] spots = { new[] { 122, 490 }, new[] { -137, 402 }, new[] { -3, 370 } };
        /// <summary>The true middle of the circle whose rim was found at x, y.</summary>
        public static int[] Middle(int x, int y, int w, int h) 
        {
            double k = h / 1008.0;
            foreach (int[] m in middles)
                if (Math.Abs(x - w / 2.0 - m[0] * k) <= 8 * k && Math.Abs(y - m[1] * k) <= 8 * k) return new[] { (int)Math.Round(w / 2.0 + m[0] * k), (int)Math.Round(m[1] * k) };
            return new[] { x, y };
        }
        // Measured in the recordings of 7 brews. A found rim lies 3-4 px beside, and then the closing ring reads up to 3 % too fast or too slow.
        static readonly int[][] middles = { new[] { 123, 488 }, new[] { -135, 401 }, new[] { 0, 372 } };
        const double SpotAround = 302;                  // the closing ring starts ~250 px out
        const double WideEvery = .12;                   // with nothing at the three places the rest is searched, at most this often

        readonly IWorld world; readonly Hands hands; readonly Reader reader, wordReader; readonly Func<Action, bool> later;
        readonly Eye eye = new Eye(), wordEye = new Eye();
        readonly Pic look = new Pic(), half = new Pic(); readonly Mask gold = new Mask();

        volatile bool lookOnly, repeat, clear; volatile string stoppedWhy = ""; volatile Status now;
        bool wasOn, front, inBrew, trial; string text = "", grade = "";
        Step shown; double fired = double.NaN, sealedAt = double.NaN;        // this brew's fire step, and the press after it
        Step step; double stepSeen = -9, hintAt = -9, lookTime, wideAt = -9, lastTap = -9, panelAt = -9, lastClick = -9;
        Ring ring; Bar ball; double ballSeen = -9;
        string buttonWord, clickWord; double buttonSeen; int clicks, starts; double startBy = double.NaN;
        readonly List<double[]> pressedAt = new List<double[]>(), speeds = new List<double[]>();
        int perfect, good, miss, rings, brews, fireIn, fireOut;
        PillNotes notes; Pill[] pills = new Pill[0]; double pillAt, pillPanel, pillSeen, pillTried = -9, continueAt = double.NaN; int way;
        int gradeId, gradeCounted; double gradeFrom, gradeTo, gradeTried = -9, lastPress = -9; bool gradeWaits, ink;
        double lastBrew = double.NaN;                   // the ring speed of the brew before
        readonly Timing timing = new Timing(); double pressSpeed, pressLead;        // the last press: circle radii a second, ms before the meeting
        readonly object foundGate = new object(); readonly Queue<KeyValuePair<int, string>> found = new Queue<KeyValuePair<int, string>>();

        /// <summary>later: runs the reading of a grade beside the looks. It returns false while it is still busy with the one before.</summary>
        public Brain(IWorld world, Reader reader, Func<Action, bool> later, Reader wordReader = null, bool live = false)
        {
            this.world = world; this.reader = reader; this.later = later; this.wordReader = wordReader ?? reader;
            hands = new Hands(world, live);
            now = new Status { Text = "Off." };
        }

        public bool On { get { return hands.On; } set { if (value) stoppedWhy = ""; hands.On = value; } }
        public bool LookOnly { get { return lookOnly; } set { lookOnly = value; } }
        public bool Repeat { get { return repeat; } set { repeat = value; } }
        public Status Now { get { return now; } }
        public void ClearCounts() { clear = true; }

        /// <summary>Gets each graded or missed ring, and each error, as one short sentence. Null: nobody listens.</summary>
        public volatile Action<LogKind, string> Log;
        void Tell(LogKind kind, string text, params object[] numbers) { Action<LogKind, string> log = Log; if (log != null) log(kind, string.Format(System.Globalization.CultureInfo.InvariantCulture, text, numbers)); }
        string lastError = ""; double errorAt = double.NegativeInfinity;
        /// <summary>The same error can come 20 times a second. Once in 10 seconds is enough.</summary>
        void TellError(Exception e, double t)
        {
            if (e.Message == lastError && t - errorAt < 10) return;
            lastError = e.Message; errorAt = t; Tell(LogKind.Error, "{0}", e.Message);
        }

        // For the tests.
        public readonly List<double> EndedUnpressed = new List<double>();
        public double LeadFor(double speed) { return timing.Best(speed); }
        public bool Tracking { get { return ring != null; } }
        public double Planned { get { return ring == null ? double.NaN : ring.Planned; } }
        public bool ReadSomething { get; private set; }
        public bool HintIsDue(double t) { return t - hintAt >= HintEvery && !Due(t); }
        public void PretendStep(Step s) { step = s; stepSeen = hintAt = 1e9; }
        public void PretendSeal(double at) { inBrew = true; fired = sealedAt = at; }
        public void EndPretend() { step = Step.None; stepSeen = hintAt = -9; }

        /// <summary>Seconds from the start of one look to the next. More looks would only take time from the game.</summary>
        public double Pace { get { return !On && !lookOnly ? .1 : !front ? .05 : ring != null || ball != null ? .015 : .025; } }

        void Stop(string why)
        {
            FinishPill();
            stoppedWhy = why; text = why;
            hands.On = false;
        }
        /// <summary>After an exception.</summary>
        public void Trouble(Exception e) { TellError(e, world.Clock()); hands.Release(); ring = null; ball = null; text = "Something went wrong. Trying again."; Publish(world.Clock()); }

        public void Next(double t)
        {
            ReadSomething = false;
            if (clear) { clear = false; notes = null; perfect = good = miss = rings = brews = fireIn = fireOut = 0; grade = ""; pills = new Pill[0]; }
            bool act = On;
            if (act != wasOn)
            {
                wasOn = act; hands.Release(); ring = null; ball = null; startBy = double.NaN; starts = 0; clicks = 0; clickWord = buttonWord = null;
                gradeWaits = false;
                // A panel that is open already when it is switched on belongs to an older brew.
                FinishPill(); inBrew = trial = false; fired = sealedAt = double.NaN;
            }
            Box g; front = world.Game(out g);
            if (!act && !lookOnly) { hands.Release(); ring = null; ball = null; step = shown = Step.None; text = stoppedWhy != "" ? stoppedWhy : "Off."; }
            else if (!front) { hands.Release(); ball = null; text = "Waiting for Roblox to be the window in front."; }
            else Look(t, g, act);
            Publish(t);
        }

        void Publish(double t)
        {
            Status s = new Status {
                On = On, LookOnly = lookOnly, GameInFront = front, ReaderMissing = !reader.Works, Step = shown, Text = text, LastGrade = grade, StoppedWhy = On ? "" : stoppedWhy,
                Perfect = perfect, Good = good, Miss = miss, Rings = rings, Brews = brews, FireIn = fireIn, FireOut = fireOut, Pills = pills };
            Ring r = ring;
            if (r != null && double.IsNaN(r.Pressed) && r.Samples.Count > 0)
            {
                double at = r.Predict(Usual(t), SpeedLimit, lastBrew) ? r.Meet + r.Speed * (r.MeetTime - t) : r.Samples[r.Samples.Count - 1].Value;
                s.Closing = Math.Max(0, Math.Min(1, (at - r.Meet) / (2.5 * r.Out - r.Meet)));
            }
            if (ball != null) { s.Ball = Along(ball.Y); s.ZoneTop = Along(ball.Top); s.ZoneBottom = Along(ball.Bottom); }
            now = s;
        }
        int height;
        double Along(double y) { return Math.Max(0, Math.Min(1, (y / height - BarTop) / (BarBottom - BarTop))); }

        bool Due(double t) { return ring != null && !double.IsNaN(ring.Planned) && double.IsNaN(ring.Pressed) && ring.Planned - t < HintQuiet; }
        bool Grab(Box g, double x0, double y0, double x1, double y1, out int x, out int y)
        {
            x = (int)(x0 * g.W); y = (int)(y0 * g.H);
            return world.Grab(g, x, y, (int)((x1 - x0) * g.W), (int)((y1 - y0) * g.H), look);
        }
        string Read(Mask m) { ReadSomething = true; return reader.Text(m); }

        void Look(double t, Box g, bool act)
        {
            height = g.H; int x, y;
            if (HintIsDue(t))
            {
                hintAt = t;
                Step s = Grab(g, .20, .915, .80, .995, out x, out y) ? Say.Hint(Read(eye.Gray(look))) : Step.None;
                if (s == Step.None && (step == Step.Skip || step == Step.Continue)) step = Step.None;
                if (s != Step.None) { step = s; stepSeen = t; }
                // After the seal a "Pill Tribulation" with more circles can come. The brew goes on until it is over.
                if (step == Step.Ring || step == Step.Fire) trial = false;
                else if (inBrew) trial = Grab(g, .33, .05, .67, .15, out x, out y) && Say.Tribulation(Read(eye.Gray(look)));
                t = world.Clock();                              // reading took a while: the next picture is newer
            }
            if (step != Step.None && t - stepSeen > HintKeep) step = Step.None;

            // A "Pill Tribulation" brings more circles after the seal. What the hint says then is not known, so it is not waited for.
            shown = step == Step.None && inBrew && t - sealedAt <= AfterSeal ? Step.Ring : step;

            if (shown != Step.Fire) { hands.Release(); ball = null; }
            if (shown != Step.Ring) EndRing();
            if (step == Step.Ring || step == Step.Fire) { clickWord = buttonWord = null; clicks = 0; FinishPill(); if (!inBrew) { EndSpeeds(); fired = sealedAt = double.NaN; } inBrew = true; startBy = double.NaN; starts = 0; }

            TakeGrades(t);
            if (step == Step.Fire) fired = t;
            if (shown == Step.Ring)
            {
                Rings(t, g, act);
                // The result can have been tapped away already: then its panel ends the brew.
                if (step == Step.None && ring == null && !trial) ReadPill(t, g);
            }
            else if (step == Step.Fire) Fire(t, g, act);
            else if (step == Step.Skip || step == Step.Continue)
            {
                if (inBrew && !trial) EndBrew(t);
                text = "Result: tapping Space.";
                bool known = true;
                if (step == Step.Continue && notes != null)
                {
                    if (double.IsNaN(continueAt)) continueAt = t;
                    known = ReadMiddle(t, g) || t - continueAt >= PillMiddle;
                }
                if (act && known && t - lastTap >= TapEvery) { lastTap = t; hands.Tap(); }
            }
            else
            {
                text = !reader.Works ? "Windows has no text reader, so nothing is pressed." : trial ? "Pill Tribulation. Watching." : "Watching. Start a brew.";
                if (!trial) ReadPill(t, g);
                if (act && repeat && !trial) Panel(t, g);
            }
            if (gradeWaits && shown != Step.Ring) Word(t, g, null, 0, 0);
        }

        // ---------------------------------------------------------------- rings
        void Rings(double t, Box g, bool act)
        {
            if (ring != null && t - ring.Pressed > .25) ring = null;        // done: look for the next one
            if (ring == null) Search(t, g);
            else if (double.IsNaN(ring.Pressed)) Track(t, g, act);
            else Word(t, g, null, 0, 0);
            text = ring == null ? trial ? "Pill Tribulation. Waiting for a ring." : "Waiting for a ring." : !double.IsNaN(ring.Pressed) ? "Pressed." : "Following the ring.";
        }

        /// <summary>No ring yet: a half-size look for a target with a closing ring far out. First at the three known places, then everywhere.</summary>
        void Search(double t, Box g)
        {
            double k = g.H / 1008.0, h = g.H / 2.0; int x0, y0;
            bool wide = wideAt < t - WideEvery && wideAt > -9;
            if (wide) { if (!Grab(g, .06, .10, .94, .90, out x0, out y0)) return; }
            else
            {
                x0 = Math.Max(0, (int)(g.W / 2.0 + (spots.Min(s => s[0]) - SpotAround) * k)); y0 = Math.Max(0, (int)((spots.Min(s => s[1]) - SpotAround) * k));
                int x1 = (int)(g.W / 2.0 + (spots.Max(s => s[0]) + SpotAround) * k), y1 = (int)((spots.Max(s => s[1]) + SpotAround) * k);
                if (!world.Grab(g, x0, y0, x1 - x0, y1 - y0, look)) return;
            }
            Word(t, g, look, x0, y0);
            eye.Half(look, half); eye.Gold(half, h, gold);
            int reach = Math.Max(8, (int)(.048 * h) / 4 * 4);
            IEnumerable<Rim> targets = wide ? eye.Circles(gold, h)
                : spots.Select(s => eye.BestRim(gold, (int)(g.W / 2.0 + s[0] * k - x0) / 2, (int)(s[1] * k - y0) / 2, h, reach)).Where(r => r != null);
            Rim best = null; double closing = 0;
            foreach (Rim r in targets)
            {
                int x = 2 * r.X + x0, y = 2 * r.Y + y0;
                if (pressedAt.Any(p => t - p[0] < AfterPress && Math.Sqrt((x - p[1]) * (x - p[1]) + (y - p[2]) * (y - p[2])) < AfterPressR * g.H)) continue;
                double rc = eye.Closing(gold, r.X, r.Y, r.In, r.Out, -1);
                if (rc >= StartMin * r.Out && (best == null || r.Share > best.Share)) { best = r; closing = rc; }
            }
            // Looks at the known places and at everything take turns while there is nothing.
            wideAt = wide || wideAt < -8 ? t : wideAt;
            if (best == null) return;
            ring = new Ring { X = 2 * best.X + x0, Y = 2 * best.Y + y0, First = t, Last = t, Seen = t };
            ring.SetRim(2 * best.In, 2 * best.Out);     // from the half-size look: made exact by the next one
            ring.Samples.Add(new KeyValuePair<double, double>(t, 2 * closing));
        }

        /// <summary>A full-size look in a small box around the ring, many times a second.</summary>
        void Track(double t, Box g, bool act)
        {
            Ring r = ring;
            lookTime = Math.Min(.08, Math.Max(t - r.Last, .7 * lookTime));     // how long a look takes (live 30-60 ms)
            int box = (int)(TrackBox * r.Out), x0 = Math.Max(0, r.X - box), y0 = Math.Max(0, r.Y - box);
            if (!world.Grab(g, x0, y0, 2 * box, 2 * box, look)) return;
            bool frozen = world.Clock() - t > SlowGrab;
            Word(t, g, look, x0, y0);
            eye.Gold(look, g.H, gold);
            Rim rim = r.Rough ? null : eye.RimAt(gold, r.X - x0, r.Y - y0, g.H);
            if (rim == null)
            {
                rim = eye.Again(gold, r.X - x0, r.Y - y0, g.H, r.Out);         // first full-size look, or the camera moved
                if (rim != null)
                {
                    r.X = rim.X + x0; r.Y = rim.Y + y0;
                    if (r.Rough) { r.SetRim(rim.In, rim.Out); r.Rough = false; }
                }
            }
            if (rim == null)
            {
                if (t - r.Last > Lost) EndRing(); else Plan(t, g, r, act);
                return;
            }
            r.Last = t;
            int[] mid = Middle(r.X, r.Y, g.W, g.H);
            double rc = eye.Closing(gold, mid[0] - x0, mid[1] - y0, r.In, r.Out, r.Samples.Count > 0 ? r.Samples[r.Samples.Count - 1].Value : -1);
            if (rc >= 0) r.Seen = t;
            if (rc >= NearRim * r.Out && !frozen)
            {
                r.Samples.Add(new KeyValuePair<double, double>(t, rc));
                double first = r.Samples[0].Value;
                if (rc > first + GrowDrop * r.Out || t - r.First >= StillTime && first - rc < GrowDrop * r.Out)
                {
                    pressedAt.Add(new[] { t, r.X, r.Y });       // not a closing ring
                    ring = null;
                    return;
                }
                if (act && !r.MouseSet && first - rc >= MouseClosed * r.Out)
                {
                    r.MouseSet = true;                          // the game only takes the press with the mouse in the circle
                    hands.MouseIn(g.X + r.X, g.Y + r.Y, 0);
                }
            }
            Plan(t, g, r, act);
        }

        /// <summary>Another brew or a Tribulation begins: its rings may have another speed.</summary>
        void EndSpeeds()
        {
            double v = speeds.Count == 0 ? double.NaN : Usual(speeds[speeds.Count - 1][0]);
            if (!double.IsNaN(v)) lastBrew = v;
            speeds.Clear();
        }
        /// <summary>The middle speed of the last rings of this brew, NaN while there are too few.</summary>
        double Usual(double t)
        {
            List<double> v = speeds.Where(s => t - s[0] < SpeedFrom).Select(s => s[1]).ToList();
            v = v.Skip(v.Count - 8).OrderBy(x => x).ToList();
            return v.Count < SpeedRings ? double.NaN : (v[(v.Count - 1) / 2] + v[v.Count / 2]) / 2;
        }

        void Plan(double t, Box g, Ring r, bool act)
        {
            if (r.Done || !r.Predict(Usual(t), SpeedLimit, lastBrew)) return;
            r.Planned = r.MeetTime - timing.Best(r.Speed / r.In) / 1000;
            if (!act)
            {
                if (t >= r.MeetTime) { r.Pressed = t; Remember(t, r); }        // LookOnly: this one is over
                return;
            }
            if (r.Planned - t > Math.Max(.030, 2.2 * lookTime)) return;         // one more look would still be done in time
            // Late, after a slow look: press now if the ring is still there.
            if (t > r.Planned + .03 && (t > r.MeetTime + LateOk || t - r.Seen > SeenOk)) { r.Done = true; lastPress = t; return; }        // the game will say Miss: not the next ring's word
            hands.MouseIn(g.X + r.X, g.Y + r.Y, MouseR * r.In);
            double wait = r.Planned - world.Clock();
            if (wait > 0) world.Sleep(wait);
            double at = hands.Tap();
            if (double.IsNaN(at)) { r.Done = true; return; }
            r.Pressed = at; rings++; if (r.Clean) speeds.Add(new[] { at, r.Own });
            // The rings of a Tribulation may have another speed than those of the brew.
            if (!double.IsNaN(fired)) { if (double.IsNaN(sealedAt)) EndSpeeds(); sealedAt = at; }
            Remember(at, r);
            // The word of the ring before must be gone, or it would be taken for this one's.
            gradeFrom = Math.Max(at + GradeFrom, lastPress + GradeStays); gradeTo = at + GradeTo;
            pressSpeed = r.Speed / r.In; pressLead = at > r.Planned + .015 ? double.NaN : (r.MeetTime - at) * 1000;        // late after a slow look: its grade says nothing about the timing
            gradeId++; gradeWaits = true; gradeTried = -9; ink = true; lastPress = at;
        }
        void Remember(double t, Ring r) { pressedAt.RemoveAll(p => t - p[0] > 2); pressedAt.Add(new[] { t, r.X, r.Y }); }

        void EndRing()
        {
            if (ring != null && !double.IsNaN(ring.Planned) && double.IsNaN(ring.Pressed) && !ring.Done) { EndedUnpressed.Add(ring.Planned); if (On) Tell(LogKind.Miss, "The ring was gone before Space was due."); }
            ring = null;
        }

        // ---------------------------------------------------------------- grades
        /// <summary>Cuts the grade word out of a look that shows it, or takes a small picture of it, and has it read beside the looks.</summary>
        void Word(double t, Box g, Pic from, int x0, int y0)
        {
            if (!gradeWaits || t < gradeFrom || t - gradeTried < GradeEvery) return;
            if (t > gradeTo) { gradeWaits = false; return; }
            Pic word = from == null ? null : Reader.GradeWord(from, x0, y0, g.W, g.H);
            if (word == null)
            {
                if (Due(t)) return;
                Box b = Reader.GradeBox(g.W, g.H); word = new Pic();
                if (!world.Grab(g, b.X, b.Y, b.W, b.H, word)) return;
            }
            int id = gradeId; bool way = ink;
            if (!later(() =>
            {
                string s = wordReader.GradeIn(wordEye, word, way);
                if (s == "") s = wordReader.GradeIn(wordEye, word, !way);        // the two ways miss different pictures, and there are few
                if (s != "") lock (foundGate) found.Enqueue(new KeyValuePair<int, string>(id, s));
            })) return;
            ReadSomething = true;
            gradeTried = t; ink = !ink;
            TakeGrades(t);
        }
        void TakeGrades(double t)
        {
            lock (foundGate)
                while (found.Count > 0)
                {
                    KeyValuePair<int, string> f = found.Dequeue();
                    if (f.Key <= gradeCounted) continue;        // that ring has its grade
                    gradeCounted = f.Key; grade = f.Value;
                    LogKind kind = f.Value == "Perfect" ? LogKind.Perfect : f.Value == "Good" ? LogKind.Good : LogKind.Miss;
                    if (f.Key != gradeId) Tell(kind, "The ring before this one.");
                    else if (double.IsNaN(pressLead)) Tell(kind, "Space came late, because a look took too long. Speed {0:0.00}", pressSpeed);
                    else Tell(kind, "Space {0:0} ms before the circle (plan {1:0}), speed {2:0.00}", pressLead, timing.Best(pressSpeed), pressSpeed);
                    if (f.Key == gradeId) { timing.Learn(pressSpeed, pressLead, f.Value); }
                    if (f.Value == "Perfect") perfect++; else if (f.Value == "Good") good++; else miss++;
                    if (f.Key == gradeId) gradeWaits = false;
                }
        }

        // ---------------------------------------------------------------- fire
        void Fire(double t, Box g, bool act)
        {
            double h = g.H;
            // Right of the middle: 1376-1380 at 1920x1008 in all videos (fixed camera). This keeps the cauldron, the red pot on the table and the panels out.
            int x0 = (int)(g.W / 2.0 + .25 * h), x1 = (int)Math.Min(g.W, g.W / 2.0 + .60 * h), y0 = (int)(.12 * h), y1 = (int)(.96 * h);
            if (ball != null) { x0 = Math.Max(0, (int)(ball.X - .06 * h)); x1 = x0 + (int)(.12 * h); }     // a small strip once it is known
            if (!world.Grab(g, x0, y0, x1 - x0, y1 - y0, look)) return;
            Bar b = eye.FindBar(look, h);
            if (b == null)
            {
                if (t - ballSeen > BallLost) { hands.Release(); ball = null; text = "Looking for the fire bar."; }
                return;
            }
            b.X += x0; b.Y += y0; b.Top += y0; b.Bottom += y0;
            Bar was = ball; double dt = t - ballSeen;
            ball = b; ballSeen = t;
            bool inside = b.Top + b.R * .5 <= b.Y && b.Y <= b.Bottom - b.R * .5;
            if (inside) fireIn++; else fireOut++;
            double middle = (b.Top + b.Bottom) / 2.0, ballSpeed = 0, zoneSpeed = 0;
            if (was != null && dt > 0 && dt < .2) { ballSpeed = (b.Y - was.Y) / dt; zoneSpeed = (middle - (was.Top + was.Bottom) / 2.0) / dt; }
            double off = b.Y + ballSpeed * FireLag - (middle + zoneSpeed * FireLag);      // below the middle: feed the fire
            bool held = hands.Held, want = off > FireDead * h || held && off >= -FireDead * h;
            if (want && held && t - hands.Since > HoldMax) want = false;                  // never too long in one go
            if (act) { if (want && !held) hands.Hold(); else if (!want && held) hands.Release(); }
            text = inside ? "The fire is in the jade." : "Bringing the fire into the jade.";
        }

        // ---------------------------------------------------------------- the finished pill
        void EndBrew(double t)
        {
            FinishPill();
            inBrew = false; brews++; fired = sealedAt = double.NaN;
            notes = new PillNotes(); pillAt = t; pillPanel = pillSeen = continueAt = double.NaN; pillTried = -9; middleRead = 0;
        }
        /// <summary>One pill for each brew, also when nothing could be read.</summary>
        void FinishPill()
        {
            if (notes == null) return;
            pills = pills.Concat(new[] { notes.Pill() }).ToArray();
            notes = null;
        }

        int middleRead;
        /// <summary>Grade and purity while the game says "Continue": the list of players can cover them on the panel. True when it has them.</summary>
        bool ReadMiddle(double t, Box g)
        {
            int x, y;
            if (middleRead >= 2) return true;
            way = way % 4 == 0 ? 1 : way * 2;
            // Two narrow strips: with the pill and its light around them the reader finds no words.
            string title = Grab(g, .39, .665, .61, .74, out x, out y) ? Read(Ink(way)) : "";
            if (Grab(g, .42, .755, .58, .81, out x, out y) && notes.Middle(title, Read(Ink(way)), way)) middleRead++;
            return middleRead >= 2;
        }

        /// <summary>The look for the text reader: 1 plain, 2 enlarged, 4 the brightest color. Each misreads other letters.</summary>
        Mask Ink(int way) { return way == 1 ? eye.Gray(look) : way == 2 ? Eye.Twice(eye.Gray(look)) : eye.Brightest(look); }

        void ReadPill(double t, Box g)
        {
            // A brew that was left without a result is not looked for all the time.
            if (notes == null && (!inBrew || t - stepSeen > PillLost) || t - pillTried < PillEvery) return;
            pillTried = t;
            int x, y;
            if (!Grab(g, .77, .035, 1, .21, out x, out y)) return;
            ReadSomething = true;
            way = way % 4 == 0 ? 1 : way * 2;
            List<Line> lines = reader.Lines(Ink(way));
            if (PillNotes.IsResult(lines))
            {
                if (notes == null) EndBrew(t);          // the result was tapped away before it was seen
                pillTried = pillSeen = t;
                if (double.IsNaN(pillPanel)) pillPanel = t;
                notes.Panel(lines, way);
                if (notes.Sure && t - pillPanel >= PillEvery) FinishPill();
            }
            else if (notes != null && (t - pillSeen > 1 || t - pillAt > PillLost)) FinishPill();
        }
        /// <summary>True while the panel should stay open a little longer to be read.</summary>
        bool WaitForPill(double t)
        {
            if (notes == null) return false;
            if (double.IsNaN(pillPanel)) pillPanel = t;
            if (t - pillPanel < PillWait) { text = "Reading the pill."; return true; }
            FinishPill();
            return false;
        }

        // ---------------------------------------------------------------- the panel after a brew (Repeat)
        void Panel(double t, Box g)
        {
            if (t > startBy && starts >= StartTries) { Stop("No brew started after Refine. Out of herbs?"); return; }
            if (t - panelAt < PanelEvery || t - lastClick < ClickEvery) return;
            panelAt = t;
            int x0, y0;
            if (!Grab(g, .70, .40, 1, .95, out x0, out y0)) return;
            ReadSomething = true;
            List<Line> lines = reader.Lines(eye.Gray(look));
            // The reader sometimes sees more in the brightest color.
            if (!lines.Any(l => Say.Button(l.Text) != null || Say.NeedMore(l.Text))) lines = reader.Lines(eye.Brightest(look));
            if (lines.Any(l => Say.Button(l.Text) == "again" || Say.Breakthrough(l.Text) || Say.NeedMore(l.Text)) && WaitForPill(t)) return;
            if (lines.Any(l => Say.Breakthrough(l.Text))) { Stop("Breakthrough screen. That choice is yours."); return; }
            Line need = lines.FirstOrDefault(l => Say.NeedMore(l.Text));
            if (need != null) { Stop("Out of herbs: " + need.Text.Trim()); return; }
            Line button = lines.FirstOrDefault(l => Say.Button(l.Text) != null);
            if (button == null) return;
            string word = Say.Button(button.Text), name = word == "again" ? "Refine again" : "Refine";
            int pad = (int)(button.H * .6); double sat, val;
            Eye.Middle(look, button.X - pad, button.Y - pad, button.X + button.W + pad, button.Y + button.H + pad, out sat, out val);
            if (sat < ButtonS || val > ButtonV)
            {
                if (word == "again") Stop("'Refine again' is greyed out (out of herbs, or inventory full?)."); else text = "Refine is grey. Waiting.";
                return;
            }
            // The panel slides in gold and turns grey a moment later when herbs are missing.
            if (buttonWord != word || t - buttonSeen > 2.5) { buttonWord = word; buttonSeen = t; text = name + " seen. Checking it once more."; return; }
            if (t - buttonSeen < ButtonSettle) return;
            if (word == clickWord && clicks >= ClickTries) { Stop(name + " does not respond."); return; }
            if (!hands.Click(g.X + x0 + button.X + button.W / 2, g.Y + y0 + button.Y + button.H / 2)) { text = name + " is covered or the mouse moved. Not clicked."; return; }
            clicks = word == clickWord ? clicks + 1 : 1; clickWord = word;
            lastClick = t; buttonWord = null;
            if (word == "refine") { startBy = t + StartWait; starts++; }
            text = "Clicked " + name + ".";
        }

        /// <summary>Lets .NET prepare the code of a look, so that the first ring is not looked at slowly.</summary>
        public void Warm()
        {
            Pic p = new Pic(), s = new Pic(); p.Size(600, 600); Mask m = new Mask();
            for (int n = 0; n < p.Px.Length; n++)
            {
                double d = Math.Sqrt((n % 600 - 300) * (n % 600 - 300) + (n / 600 - 300) * (n / 600 - 300));
                p.Px[n] = d > 87 && d < 106 || d > 190 && d < 210 ? 0xC8A052 : 0x203040;
            }
            eye.Gold(p, 1008, m); eye.Again(m, 300, 300, 1008, 106); eye.Closing(m, 300, 300, 87, 106, -1);
            eye.Half(p, s); eye.Gold(s, 504, m); eye.Circles(m, 504); eye.FindBar(p, 1008);
            reader.Text(eye.Gray(s));
        }
    }

    /// <summary>One thread that does one thing at a time beside the looks.</summary>
    class Helper : IDisposable
    {
        readonly AutoResetEvent start = new AutoResetEvent(false); volatile Action work; volatile bool quit;
        public Helper() { new Thread(Run) { IsBackground = true, Name = "Grades" }.Start(); }
        public bool Try(Action a) { if (work != null || quit) return false; work = a; start.Set(); return true; }
        void Run()
        {
            while (true)
            {
                start.WaitOne();
                if (quit) return;
                try { work(); } catch (Exception) { }          // a grade that cannot be read is only not counted
                work = null;
            }
        }
        public void Dispose() { quit = true; start.Set(); }
    }
}

/// <summary>The player of the window: a Brain on its own thread.</summary>
public class Player : IPlayer
{
    readonly Alchemy.IWorld world; readonly Alchemy.Brain brain; readonly Alchemy.Helper helper = new Alchemy.Helper();
    readonly AutoResetEvent wake = new AutoResetEvent(false); readonly Thread thread; volatile bool quit;

    public Player() : this(new Alchemy.Desk()) { }
    public Player(Alchemy.IWorld world)
    {
        this.world = world;
        brain = new Alchemy.Brain(world, new Alchemy.Reader(), helper.Try, new Alchemy.Reader(), true);
        thread = new Thread(Run) { IsBackground = true, Name = "Player" };
        thread.Start();
    }

    public bool On { get { return brain.On; } set { if (value && quit) return; brain.On = value; wake.Set(); } }
    public bool LookOnly { get { return brain.LookOnly; } set { brain.LookOnly = value; wake.Set(); } }
    public bool Repeat { get { return brain.Repeat; } set { brain.Repeat = value; } }
    public Status Now { get { return brain.Now; } }
    public Action<LogKind, string> Log { get { return brain.Log; } set { brain.Log = value; } }
    public void ClearCounts() { brain.ClearCounts(); wake.Set(); }

    void Run()
    {
        try
        {
            try { brain.Warm(); } catch (Exception) { }
            while (!quit)
            {
                int rest; double t = world.Clock();
                try { brain.Next(t); rest = Math.Max(1, (int)((t + brain.Pace - world.Clock()) * 1000)); }
                catch (Exception e) { brain.Trouble(e); rest = 50; }
                wake.WaitOne(rest);
            }
            brain.On = brain.LookOnly = false;
            try { brain.Next(world.Clock()); } catch (Exception) { }     // counts the pill that was still being read
        }
        finally { brain.On = false; world.Dispose(); }
    }

    public void Dispose()
    {
        quit = true;
        brain.On = false;                                // lets go of Space at once
        wake.Set();
        helper.Dispose();
        thread.Join(2000);
    }
}
