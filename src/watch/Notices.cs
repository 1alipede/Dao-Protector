using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Cultivation
{
    /// <summary>The short messages about pills and herbs. Each says what happened, what is next and, when needed, what to do.</summary>
    public static class Notice
    {
        const int Green = 0x3CE2A4, Red = 0xED4245, Yellow = 0xFAA61A;
        static string Times(double t) { return t.ToString("0.##", CultureInfo.InvariantCulture) + "x"; }
        public static string Long(TimeSpan t) { return t.TotalMinutes < 1 ? "under 1 min" : t.TotalHours < 1 ? t.Minutes + " min" : (int)t.TotalHours + " h " + t.Minutes.ToString("00") + " min"; }
        /// <summary>Discord shows it in the time of whoever reads it, and counts down by itself.</summary>
        static string Clock(DateTime at) { long s = (long)(at.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds; return "<t:" + s + ":t> (<t:" + s + ":R>)"; }

        /// <summary>What to say after a visit to the pill page, or null. `told`: that there are none was already said.</summary>
        public static string Pills(string kind, PillVisit v, bool told, string ping)
        {
            string taken = v.Taken.Count == 0 ? "" : "**Taken:** " + string.Join(", ", v.Taken.GroupBy(t => t).Select(g => g.Count() + " of " + Times(g.Key)));
            string now = v.Now == null || v.Now.Times <= 0 ? "" : "**Now active:** " + Times(v.Now.Times) + " " + kind + ", " + Long(v.Now.Left) + " left" + (v.Now.Paused ? " (paused)" : "");
            string rests = v.Rested == null ? "" : "**Paused:** " + Times(v.Rested.Times) + " " + (kind == "Qi" ? "Physique" : "Qi") + ", " + Long(v.Rested.Left) + " left";
            string luck = v.Fortune == null ? "" : "**Fortune Pill:** " + (v.Fortune.Value ? "running" : "paused");
            Func<string, string> all = next => string.Join("\n", new[] { taken, rests, now, luck, next }.Where(s => s != ""));
            if (v.Refused) return Webhook.Body("⛔ Could Not Take a " + kind + " Pill", "I pressed Take, but the game did not take the pill, so I stopped.\n\n" + all("**What to do:** Look at your pills. Turn Auto Pills off and on to try again."), Red, ping);
            if (v.Now == null || v.Glanced || v.Unread) return null;
            if (v.Missing.Count > 0)
            {
                string gone = "**Missing:** " + string.Join(", ", v.Missing) + "\n", then1 = "**Next:** I look every " + (int)PillKeeper.Again.TotalMinutes + " minutes. " + (v.Now.Times > 0 ? "Your pill goes on" : "I take pills again") + " when " + (v.Missing.Count == 1 ? "it is" : "they are") + " back.";
                // A paused pill shows no time in that list.
                if (v.Now.Left <= TimeSpan.Zero) now = "";
                if (v.Held) { now = ""; return Webhook.Body("⏸️ Paused Your " + kind + " Pill", gone + all(then1), Yellow, ""); }
                return told && v.Rested == null && v.Fortune == null ? null : Webhook.Body("⏳ Waiting for Boosts", gone + all(then1), Yellow, "");
            }
            if (v.Kept && v.Taken.Count == 0 && !told) return Webhook.Body("📭 Only 10x " + kind + " Pills Left", "Sleep Mode keeps your 10x pills, so I take none.\n\n" + all("**What to do:** Make weaker Supreme ones, or turn Sleep Mode off. I look again every hour."), Yellow, ping);
            if (v.Wait == null && v.Taken.Count == 0 && !told) return Webhook.Body("📭 No Supreme " + kind + " Pills Left", "Your pouch has no Supreme " + kind + " pill that I can take.\n\n" + all("**What to do:** Make some more. I look again every hour."), Yellow, ping);
            if (v.Taken.Count == 0 && v.Back) return Webhook.Body("▶️ Your Boosts Are Back", all(""), Green, "");
            if (v.Taken.Count == 0 && v.Rested == null) return v.Fortune == null ? null : Webhook.Body("🍀 Fortune Pill " + (v.Fortune.Value ? "Running" : "Paused"), (v.Fortune.Value ? "No " + kind + " pill runs now, so it helps until one does." : "Your " + kind + " pill runs again.") + (now == "" ? "" : "\n\n" + now), Green, "");
            if (v.Taken.Count == 0) return Webhook.Body("⏸️ Paused Your " + (kind == "Qi" ? "Physique" : "Qi") + " Pill", "You train " + kind + " now.\n\n" + all(""), Green, "");
            string then = v.Wait == null || v.Empty ? "Your pouch has no more of them." : v.Rests ? "Nothing until it runs out. Then I start again." : "One of the strongest, in " + Long(v.Wait.Value) + ".";
            return Webhook.Body("💊 Took " + v.Taken.Count + " " + kind + (v.Taken.Count == 1 ? " Pill" : " Pills"), all("**Next:** " + then), Green, "");
        }

        public static string Planted(int growing, DateTime first, DateTime last)
        {
            string one = growing == 1 ? "1 herb is growing." : growing + " herbs are growing.";
            return Webhook.Body("🌱 Herb Timer Started", one + "\n\n" + (last - first < Herbs.Together ? "**Ready:** " + Clock(last) : "**First ready:** " + Clock(first) + "\n**All ready:** " + Clock(last)), Green, "");
        }
        /// <summary>`next`: when more are ready, or null when these were the last ones.</summary>
        public static string Ripe(DateTime? next, string ping)
        {
            return Webhook.Body("🌿 Herbs Ready to Harvest", (next == null ? "All your herbs are ready." : "Some of your herbs are ready.\n\n**More ready:** " + Clock(next.Value)) + (next == null ? "\n\n" : "\n") + "**What to do:** Open Alchemy, then Garden, and harvest them.", Green, ping);
        }
    }

    /// <summary>One look at the garden. `Page`: null when it could not be read.</summary>
    public class GardenVisit { public GardenPage Page; }
    /// <summary>Looks at the garden in the game with this window. Null when the user came back.</summary>
    public delegate GardenVisit Gardener(IntPtr game, Func<System.Drawing.Bitmap> look, Reader reader, Func<bool> wanted);

    /// <summary>The herb timer: when to look at the garden, and when herbs are ready.</summary>
    public class Herbs
    {
        /// <summary>What gets ready within this time is one message.</summary>
        public static readonly TimeSpan Together = TimeSpan.FromMinutes(5);
        static readonly TimeSpan Away = TimeSpan.FromSeconds(10);
        bool on, known, bad, told; DateTime due, played; int broken, growing, ready; List<DateTime> times = new List<DateTime>();

        public bool On { get { lock (this) return on; } }
        public void Set(bool on) { lock (this) { if (on && !this.on) { known = bad = told = false; due = DateTime.MinValue; broken = growing = ready = 0; times.Clear(); } this.on = on; } }
        public void Played(DateTime now) { lock (this) played = now; }
        public bool Due(DateTime now, bool quiet) { lock (this) return on && quiet && now >= due && (now - played).Duration() >= Away; }
        /// <summary>The user came back in the middle.</summary>
        public void Later(DateTime now) { lock (this) { broken++; due = now.AddMinutes(broken % 3 == 0 ? 30 : 1); } }
        /// <summary>Gives the message that a new timer runs, or null. `p`: null when the garden could not be read.</summary>
        public string Done(DateTime now, GardenPage p)
        {
            lock (this)
            {
                due = now.AddHours(1); bad = p == null || p.Growing > 0 && p.Times.Length == 0;
                // The times that are known already still count.
                if (bad) { broken++; if (broken < 3) due = now.AddMinutes(10); return null; }
                broken = 0; List<DateTime> before = times; bool fresh = !known; known = true;
                times = p.Growing == 0 ? new List<DateTime>() : p.Times.Select(t => now + t).OrderBy(t => t).ToList(); growing = p.Growing;
                if (p.Ready == 0) told = false; ready = p.Ready;
                if (times.Count == 0) return null;
                // Dew and rain make herbs faster, so a timer that moved is a new one too.
                bool moved = fresh || before.Count == 0 || !times.All(t => before.Any(o => (o - t).Duration() < TimeSpan.FromMinutes(2)));
                return moved ? Notice.Planted(growing, times[0], times[times.Count - 1]) : null;
            }
        }
        /// <summary>Asked every second. True once when herbs got ready. `next`: when more are ready, or null.</summary>
        public bool Ring(DateTime now, out DateTime? next)
        {
            lock (this)
            {
                next = null; if (!on) return false;
                if (ready > 0 && !told) { told = true; next = times.Count == 0 ? (DateTime?)null : times[0]; return true; }
                if (times.Count == 0) return false;
                DateTime last = times.Last(t => t - times[0] <= Together); if (now < last) return false;
                times.RemoveAll(t => t <= last); ready++; growing = times.Count; told = true; next = times.Count == 0 ? (DateTime?)null : times[0];
                // Soon after it, because then there is often something new in the ground.
                if (due > now.AddMinutes(10)) due = now.AddMinutes(10); return true;
            }
        }
        public string Words(DateTime now)
        {
            lock (this)
            {
                if (!on) return ""; if (ready > 0) return "HARVEST NOW"; if (times.Count > 0) { TimeSpan t = times[0] > now ? times[0] - now : TimeSpan.Zero; return "READY IN " + (int)t.TotalHours + ":" + t.Minutes.ToString("00"); }
                return bad ? "CANNOT READ" : known ? "NOTHING PLANTED" : "WAITING";
            }
        }
        /// <summary>One line for the status card, or null when nothing is known.</summary>
        public string About(DateTime now)
        {
            lock (this)
            {
                if (!on || !known) return null; List<string> s = new List<string>(); if (ready > 0) s.Add("🌿 **Ready to harvest**");
                if (times.Count > 0) s.Add("🌱 **" + growing + " growing**: " + (times.Count > 1 && times[times.Count - 1] - times[0] > Together ? "the first" : "ready") + " in " + Notice.Long(times[0] > now ? times[0] - now : TimeSpan.Zero));
                return s.Count == 0 ? "⚪ Nothing planted" : string.Join("\n", s);
            }
        }
    }
}
