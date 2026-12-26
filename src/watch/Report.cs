using System;

namespace Cultivation
{
    /// <summary>One line of the boost list in the game. Never changes after it was made.</summary>
    public class Boost
    {
        /// <summary>As the game writes it, for example "Refined Qi Pill" and "7.75x Qi gain".</summary>
        public string Name = "", About = "";
        /// <summary>The time left, or null when the list shows none or it could not be read.</summary>
        public TimeSpan? Left;
        public bool Paused, Ready;
    }

    /// <summary>When the next status card is due.</summary>
    public class ReportClock
    {
        bool on; int minutes = Report.Usual, broken; DateTime next, played;
        /// <summary>Who plays is not disturbed until so long after it.</summary>
        static readonly TimeSpan Away = TimeSpan.FromSeconds(10);
        public DateTime? Next { get { lock (this) return on ? next : (DateTime?)null; } }
        public void Set(DateTime now, bool on, int minutes)
        {
            lock (this)
            {
                minutes = Math.Max(Report.Least, Math.Min(Report.Most, minutes));
                // The first one comes soon, so that everybody sees that it works.
                if (on && !this.on) next = now.AddMinutes(1); else if (next > now.AddMinutes(minutes)) next = now.AddMinutes(minutes);
                this.on = on; this.minutes = minutes;
            }
        }
        public void Played(DateTime now) { lock (this) played = now; }
        public void Done(DateTime now) { lock (this) { next = now.AddMinutes(minutes); broken = 0; } }
        /// <summary>The user came back in the middle. Three quick tries, then it waits as long as after a card: each one brings the game to the front.</summary>
        public void Later(DateTime now) { lock (this) { broken++; next = now.AddMinutes(broken < 3 ? 1 : minutes); if (broken == 3) broken = 0; } }
        /// <summary>It takes some seconds in front, so it always waits for a moment when nobody uses the mouse or the keyboard.</summary>
        public bool Due(DateTime now, bool quiet) { lock (this) return on && quiet && now >= next && (now - played).Duration() >= Away; }
    }

    /// <summary>What a status card says. Never changes after it was made.</summary>
    public class Report
    {
        public const int Least = 5, Most = 180, Usual = 30;
        /// <summary>Empty when the list is empty, null when it could not be read.</summary>
        public Boost[] Boosts;
        /// <summary>What the herb timer knows, or null when it is off.</summary>
        public string Garden;
        /// <summary>How often the training stopped in this session, and how often the app started it again.</summary>
        public int Stops, Restarts;
        /// <summary>"Qi", "Physique" or "", the last clear gain such as "+13.7T Qi" or "", and if it trains right now.</summary>
        public string Kind = "", Gain = "";
        public bool Training;
        public TimeSpan Session;
    }
}
