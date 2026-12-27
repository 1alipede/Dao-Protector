using System;

namespace Cultivation
{
    /// <summary>When to look at the stats in the game for the totals: at the beginning of a day, every three hours, and shortly before midnight.</summary>
    public class Study
    {
        static readonly TimeSpan Away = TimeSpan.FromSeconds(10), Every = TimeSpan.FromHours(3), Late = new TimeSpan(23, 55, 0);
        bool on; int broken, bad; DateTime played, last, next; double? qi, physique;
        /// <summary>Switching it on looks soon.</summary>
        public void Set(bool on) { lock (this) { if (on && !this.on) { broken = bad = 0; next = DateTime.MinValue; } this.on = on; } }
        public bool On { get { lock (this) return on; } }
        public void Played(DateTime now) { lock (this) played = now; }
        public bool Due(DateTime now, bool quiet)
        {
            lock (this) return on && quiet && now >= next && (now - played).Duration() >= Away && (last.Date != now.Date || now - last >= Every || now.TimeOfDay >= Late && last.TimeOfDay < Late);
        }
        /// <summary>The user came back in the middle. Three quick tries, then it rests.</summary>
        public void Later(DateTime now) { lock (this) { broken++; next = now.AddMinutes(broken % 3 == 0 ? 30 : 1); } }
        /// <summary>Somebody looked, also for the status card. Null: that number could not be read.</summary>
        public void Done(DateTime now, double? qi, double? physique)
        {
            lock (this)
            {
                broken = 0; if (qi == null && physique == null) { next = now.AddMinutes(++bad < 3 ? 10 : 180); return; }
                bad = 0; last = now; this.qi = qi; this.physique = physique;
            }
        }
        /// <summary>True once after midnight, when the last look is only some minutes old: then the new day begins with the same numbers, without another look.</summary>
        public bool Carry(DateTime now, out double? qi, out double? physique)
        {
            lock (this)
            {
                qi = this.qi; physique = this.physique; if (last == DateTime.MinValue || last.Date == now.Date || now < last || now - last > TimeSpan.FromMinutes(10)) return false;
                last = now; return true;
            }
        }
    }
}
