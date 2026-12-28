using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Bosses
{
    // In here, so that the Act of the macros comes before the one of the themes.
    using Alchemy;
    using Macros;

    /// <summary>Decides what to press in a boss fight, one look after the other. Everything goes through Fingers, so nothing is pressed while the game is not in front, and nothing stays down.
    /// The key of a skill can also be the key that burns a ticket. So skills are tapped only in a look that shows the bar of the boss, always shortly, and only Summon ever holds a key.</summary>
    class Fighter
    {
        // Seconds.
        /// <summary>A tap, and the time from one skill to the next.</summary>
        const double TapLong = .035, SkillEvery = .11;
        /// <summary>From one press to the next while a ring has to be filled, and in a check that takes any press.</summary>
        const double MashEvery = .07, AgainEvery = .16;
        /// <summary>So long before the petals are home the key goes down: the game needs a moment to see it. A check that does not move for `Stuck` is pressed anyway.</summary>
        const double Ahead = .05, Stuck = .6;
        /// <summary>The ring of the lock is hidden by every flash. After `Unlocked` without it the button is clicked, and the next time after `LockEvery`.</summary>
        const double Unlocked = .9, LockEvery = 1.3;
        /// <summary>The bar has to be gone this long before the fight is over. The prompt of the ticket comes about 5 seconds after a kill.</summary>
        const double Over = 1, PromptAfter = 7;
        /// <summary>The key of the ticket is held until the prompt goes, but never longer. Then the boss has to come.</summary>
        const double HoldMost = 2.6, ComeMost = 9;
        /// <summary>From one click on Skip to the next, if the first one did nothing.</summary>
        const double SkipEvery = 1.5;
        const double DeadBelow = .35;                    // the last blow can take a third of its life
        const int SummonTries = 3, WalkTries = 3;

        readonly IStage stage; readonly Func<Box, Pic, bool> grab; readonly ISight sight; readonly Func<Keys, int> scan; readonly Fingers fingers; readonly Pic pic = new Pic();
        readonly Walker walker;
        public Func<BossWishes> Wishes = () => new BossWishes();
        public Action<LogKind, string> Log = (k, t) => { };
        /// <summary>Why it stopped by itself, or "".</summary>
        public string Why = "";
        public BossStatus Now = new BossStatus();
        public int Kills, Checks, Tickets;
        /// <summary>Seconds until the next look.</summary>
        public double Pace = .066;

        double began = -1, seen = -99, lastLock = -99, lastClick = -99, lastSkill = -99, ended = -99, asked = -99, called = -99, named = -99;
        double health = -1; int skill, tries, walks, names; string name = "", grade = ""; bool fighting; TimeSpan last;
        // The check that is open now.
        /// <summary>For a letter that cannot be read: F and E in turn.</summary>
        bool turn;
        char key; double since, pressed = -99, far, farAt, speed; bool mash;
        int misses, skips; double lastSkip = -99;

        public Fighter(IStage stage, Func<Box, Pic, bool> grab, ISight sight, Func<Keys, int> scan)
        { this.stage = stage; this.grab = grab; this.sight = sight; this.scan = scan; fingers = new Fingers(stage); walker = new Walker(stage, fingers, sight, scan); }

        /// <summary>Any thread. When it returns, everything is let go, and nothing is pressed any more.</summary>
        public void Close() { fingers.Close(); }
        public bool Clean { get { fingers.LetGo(); return fingers.Empty; } }

        /// <summary>For this boss any press during a check counts. For all others the moment does.</summary>
        internal static bool AnyPress(string name) { string n = new string(name.ToLowerInvariant().Where(char.IsLetter).ToArray()); return n.Contains("ryeong") || n.Contains("dawnsky"); }

        /// <summary>One look and what follows from it.</summary>
        public void Next()
        {
            double t = stage.Clock(); Box g; BossWishes w = Wishes(); if (front && t - ran < 5) runs += t - ran; ran = t;
            if (!stage.Front(out g) || !grab(g, pic))
            {
                front = false; fingers.LetGo(); walker.Forget(); Pace = .2; asked = -99;
                Tell(BossStage.Look, stage.Open() ? "Waiting until Roblox is in front." : "Open Roblox first.", null, false); return;
            }
            front = true; Seen s = sight.Look(pic); Pace = .066;
            if (s.Check != null) { misses = 0; Play(s, t); return; }
            // A check flickers for a look or two when something flies over it.
            if (key != 0 && ++misses < 3) { Pace = .03; return; }
            key = '\0';
            if (s.Skip == null) skips = 0; else if (++skips >= 2 && t - lastSkip > SkipEvery && Click(g, s.Skip.Value)) { lastSkip = t; Log(LogKind.Info, "Skipped a scene."); }
            if (s.Bar) { Fight(s, g, t, w); return; }
            if (s.Scene) { seen = t; if (called > 0) called = t; if (!fighting && Enter(g, t, w, true)) return; over = Math.Max(over, t - PromptAfter / 2); Tell(BossStage.Scene, fighting ? "The boss makes a move." : "Waiting for the boss to begin.", s, true); return; }
            if (fighting)
            {
                if (t - seen < Over) { Tell(BossStage.Fight, "Fighting" + Short(" ") + ".", s, true); return; }
                End(t);
            }
            if (t - ended < 2.5) { Tell(BossStage.Won, "Won" + (name == "" ? "." : " against " + Short("") + "."), s, true); return; }
            Between(s, g, t, w);
        }

        // ------------------------------------------------------------ the fight
        void Fight(Seen s, Box g, double t, BossWishes w)
        {
            walker.Forget(); asked = -99; tries = walks = 0; seen = t; if (s.Health >= 0) health = s.Health;
            if (!fighting) { fighting = true; began = t; names = 0; named = -99; name = grade = ""; lastLock = t; Log(LogKind.Info, "A fight begins."); }
            if (called > 0) called = -99;
            if (name == "" && names < 4 && t - named > 1.5)
            {
                names++; named = t; string n, r; sight.Name(pic, out n, out r); if (n != "") { name = n; grade = r; Log(LogKind.Info, "It is " + n + (r == "" ? "." : ", " + r + ".")); }
                t = stage.Clock();
            }
            if (s.Lock != null) lastLock = t;
            else if (w.LockOn && t - lastLock > Unlocked && t - lastClick > LockEvery) { if (Middle(g)) { lastClick = t; } }
            Keys[] all = w.Skills.Where(k => k != Keys.None).ToArray();
            if (all.Length > 0 && t - lastSkill >= SkillEvery - .01) { lastSkill = t; Tap(all[skill++ % all.Length]); }
            Tell(BossStage.Fight, "Fighting" + Short(" ") + ".", s, true);
        }
        void End(double t)
        {
            fighting = false; ended = -99; last = TimeSpan.FromSeconds(Math.Max(0, seen - began));
            if (health >= 0 && health < DeadBelow) { Kills++; ended = t; Log(LogKind.Perfect, (name == "" ? "The boss" : Short("")) + " is dead after " + (int)last.TotalMinutes + ":" + last.Seconds.ToString("00") + "."); }
            else Log(LogKind.Miss, "The boss is gone with " + (health < 0 ? "its life" : (int)(health * 100) + "% left") + ".");
            over = t; health = -1;
        }
        double over = -99;

        /// <summary>A click that locks the target, where the mouse is when that is free, or else in the middle of the game.</summary>
        bool Middle(Box g)
        {
            int x, y; bool there = false; if (!stage.Cursor(out x, out y) || !stage.Free(x, y)) { x = g.X + g.W / 2; y = g.Y + g.H * 2 / 5; there = true; if (!stage.Free(x, y)) return false; }
            Act a = new Act { Do = Do.Press, Code = 2, X = x, Y = y }; if (!fingers.Make(a, there)) return false; stage.Rest(TapLong, true); fingers.LetGo(a, false); return true;
        }
        /// <summary>A left click at this place of the game. The mouse goes back to where it was.</summary>
        bool Click(Box g, Point at)
        {
            int x, y; bool had = stage.Cursor(out x, out y); Act to = new Act { Do = Do.Move, X = g.X + at.X, Y = g.Y + at.Y }, a = new Act { Do = Do.Press, X = to.X, Y = to.Y };
            if (!stage.Free(to.X, to.Y) || !fingers.Make(to, false)) return false;
            // Small real moves, so that Roblox sees the mouse on the button.
            stage.Rest(.03, false); foreach (int n in new[] { 1, -1 }) { fingers.Make(new Act { Do = Do.Turn, X = n }, false); stage.Rest(.03, false); } stage.Rest(.08, false);
            bool done = fingers.Make(a, true); if (done) { stage.Rest(TapLong, true); fingers.LetGo(a, false); stage.Rest(.03, false); }
            if (had) fingers.Make(new Act { Do = Do.Move, X = x, Y = y }, false); return done;
        }
        bool Tap(Keys k)
        {
            int code = scan(k); if (code == 0) return false; Act a = new Act { Do = Do.Down, Code = code };
            if (!fingers.Make(a, false)) return false; stage.Rest(TapLong, true); fingers.LetGo(a, false); return true;
        }

        // ------------------------------------------------------------ skill checks
        void Play(Seen s, double t)
        {
            Check c = s.Check; Pace = .02; seen = t; walker.Forget();
            // A letter can be unread at first, and the ring of a mash comes and goes for a look.
            if (key != 0 && c.Key != '?' && key == '?') key = c.Key; if (key != 0 && c.Mash) mash = true;
            if (key == 0 || c.Key != '?' && c.Key != key || !mash && c.Far < far - .5) { key = c.Key; mash = c.Mash; since = t; pressed = -99; far = c.Far; farAt = t; speed = 0; Checks++; Log(LogKind.Info, key == '?' ? "Skill check: a letter that I cannot read." : "Skill check: " + (mash ? "spam " : "press ") + key + "."); }
            if (c.Far > far + .004) { double v = (c.Far - far) / Math.Max(.001, t - farAt); speed = speed == 0 ? v : speed * .6 + v * .4; far = c.Far; farAt = t; }
            Keys k = key == '?' ? turn ? Keys.F : Keys.E : KeyOf(key); bool any = AnyPress(name), now = false;
            if (mash) now = t - pressed >= MashEvery;
            else if (any) now = t - pressed >= AgainEvery && t - since > .03;
            else if (far >= .97 || speed > 0 && far + speed * (t - farAt + Ahead) >= 1) now = pressed < 0 || t - pressed >= .3;
            else if (t - farAt > Stuck) now = t - pressed >= AgainEvery;     // nothing closes in that it knows
            if (key == '?') now = t - pressed >= MashEvery;
            if (now && k != Keys.None && Tap(k)) { pressed = t; turn = !turn; }
            Tell(BossStage.Check, key == '?' ? "Skill check: trying F and E." : mash ? "Skill check: spamming " + key + "." : "Skill check: " + key + ".", s, true);
        }
        internal static Keys KeyOf(char c) { return c >= 'A' && c <= 'Z' ? (Keys)c : c >= '0' && c <= '9' ? (Keys)c : Keys.None; }

        // ------------------------------------------------------------ between two fights
        void Between(Seen s, Box g, double t, BossWishes w)
        {
            if (called > 0)
            {
                if (t - called < ComeMost) { Tell(BossStage.Summon, "The boss is coming.", s, true); return; }
                called = -99; Why = "A ticket was burnt, but no boss came."; return;
            }
            if (s.Ticket == null && Enter(g, t, w, false)) return;
            if (w.Cards && Kills - carded >= Math.Max(1, w.CardEvery) && t - over > 2.5) { Card(true); return; }
            if (!w.Tickets) { walker.Forget(); Tell(BossStage.Look, "Waiting for a boss.", s, true); Pace = .2; return; }
            if (Tickets >= Math.Max(1, w.Most)) { if (w.Cards && Kills > carded) { if (t - over > 2.5) Card(true); return; } Finished = true; Why = "Done: " + Tickets + (Tickets == 1 ? " ticket" : " tickets") + " used."; return; }
            if (s.Ticket != null && s.TicketKey != 0)
            {
                walker.Back(); walks = 0;
                // Twice in a row, so that one wrong look never burns a ticket.
                if (asked < 0) { asked = t; Tell(BossStage.Summon, "Found the place for the ticket.", s, true); return; }
                if (t - asked < .4) { Tell(BossStage.Summon, "Found the place for the ticket.", s, true); return; }
                Summon(s, g, t); return;
            }
            asked = -99;
            if (t - over < PromptAfter) { Tell(BossStage.Look, "Waiting until a ticket can be used.", s, true); return; }
            if (walks >= WalkTries) { Why = "I cannot find the place for the ticket. Go there, then press Start."; return; }
            Tell(BossStage.Walk, "Walking to the place for the ticket.", s, true);
            if (walker.Step(g, pic, t)) { Pace = .05; return; }
            walks++; walker.Back(); walker.Forget();
        }

        /// <summary>A card is due. `read`: with a look into the Bestiary first.</summary>
        void Card(bool read)
        {
            if (read && Bestiary != null)
            {
                Tell(BossStage.Look, "Reading the pity in the Bestiary.", null, true); walker.Back(); pityRead = false;
                try { Pity[] p = Bestiary(name); if (p != null) { pity = p; pityRead = true; } } catch (Exception e) { Log(LogKind.Error, "The Bestiary could not be read: " + e.Message); }
                Log(pityRead ? LogKind.Info : LogKind.Miss, pityRead ? "Read the pity: " + (pity.Length == 0 ? "nothing has one." : string.Join(", ", pity.Select(x => x.Drop + " " + x.Now + "/" + x.Most)) + ".") : "The pity could not be read.");
            }
            carded = Kills; Reports++; Tell(BossStage.Look, "Waiting for a boss.", null, true);
        }
        /// <summary>Opens the Bestiary at this boss, reads the pity and closes it again. Null: it did not work.</summary>
        public Func<string, Pity[]> Bestiary;
        public int Reports; public bool Finished; internal int carded; bool front, pityRead; double ran = -99, runs; Pity[] pity = new Pity[0];

        /// <summary>At the gate of an arena: opens its window, chooses the difficulty and goes in. False when there is no gate. `scene`: the bars of the game are gone, as behind that window.</summary>
        bool Enter(Box g, double t, BossWishes w, bool scene)
        {
            if (Gates == null) return false;
            if (t - gated < 1.2) return atGate; gated = t; Gate d = Gates(pic); atGate = d.Open || d.Prompt; if (!atGate) { enters = 0; return false; }
            walker.Forget(); Tell(BossStage.Look, "Going in at the gate.", null, true);
            if (++enters > 12) { Why = "I cannot get through the gate. Go in, then press Start."; return true; }
            if (!d.Open)
            {
                int code = scan(Keys.E); Act a = new Act { Do = Do.Down, Code = code }; if (!fingers.Make(a, false)) return true;
                try { stage.Rest(1.1, false); } finally { fingers.LetGo(a, false); } gated = stage.Clock() - .4; return true;
            }
            int want = Array.IndexOf(BossWishes.Difficulties, w.Difficulty);
            if (want >= 0 && d.Chosen != w.Difficulty) { if (d.Rows[want] != null) Click(g, d.Rows[want].Value); gated = stage.Clock() - .5; return true; }
            if (d.Go != null && Click(g, d.Go.Value)) { Log(LogKind.Info, "Going in" + (d.Chosen == "" ? "." : " on " + d.Chosen + ".")); over = gated = stage.Clock(); }
            return true;
        }
        /// <summary>Reads the gate, or null when it should not look for one.</summary>
        public Func<Pic, Gate> Gates;
        double gated = -99; bool atGate; int enters;

        void Summon(Seen s, Box g, double t)
        {
            asked = -99; Keys k = s.TicketKey == '?' ? Keys.E : KeyOf(s.TicketKey);      // the letter there is tiny, and the game uses E for all such prompts
             int code = scan(k); if (code == 0) return;
            if (tries >= SummonTries) { Why = "The ticket could not be used. Do you have one left?"; return; }
            tries++; Log(LogKind.Info, "Calling the boss with a ticket."); Tell(BossStage.Summon, "Calling the boss with a ticket.", s, true);
            Act a = new Act { Do = Do.Down, Code = code }; bool gone = false; double full = 0; int none = 0;
            if (!fingers.Make(a, false)) return;
            try
            {
                while (stage.Clock() - t < HoldMost)
                {
                    stage.Rest(.03, false); Box now; if (!stage.Front(out now) || !grab(now, pic)) break;
                    Seen n = sight.Look(pic); if (n.Ticket != null) { full = Math.Max(full, n.TicketFull); none = 0; } else if (++none >= 4) { gone = true; break; }
                }
            }
            finally { fingers.LetGo(a, false); }
            if (gone && full > .5) { Tickets++; called = stage.Clock(); tries = 0; Log(LogKind.Good, "Ticket " + Tickets + " is burnt."); }
        }

        string Short(string before) { if (name == "") return before == "" ? "the boss" : ""; int n = name.IndexOf(','); return before + (n > 0 ? name.Substring(0, n) : name); }

        void Tell(BossStage stageNow, string text, Seen s, bool front)
        {
            BossStatus n = new BossStatus { On = true, GameInFront = front, Stage = stageNow, Text = text, Name = name, Grade = grade, Kills = Kills, Checks = Checks, Tickets = Tickets, Last = last, Reports = Reports, Pity = pity, PityRead = pityRead, Finished = Finished, Runs = TimeSpan.FromSeconds(runs) };
            if (fighting) { n.Health = health; n.Fight = TimeSpan.FromSeconds(Math.Max(0, stage.Clock() - began)); n.Locked = stage.Clock() - lastLock < Unlocked; }
            if (stageNow == BossStage.Check) { n.Key = key; n.Mash = mash; n.Far = far; }
            Now = n;
        }
    }
}
