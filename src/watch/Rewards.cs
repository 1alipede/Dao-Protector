using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Cultivation
{
    /// <summary>The message about claimed rewards.</summary>
    public static class RewardNote
    {
        static readonly DateTime Start = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        /// <summary>Discord shows it in the time of whoever reads it, and counts down by itself.</summary>
        static string Clock(DateTime at) { long s = (long)(at.ToUniversalTime() - Start).TotalSeconds; return "<t:" + s + ":t> (<t:" + s + ":R>)"; }
        /// <summary>Null when this visit claimed nothing. `last`: when three hours of play can be reached, or null. `reset`: when new ones come.</summary>
        public static string Body(RewardVisit v, DateTime? last, DateTime reset)
        {
            if (v.Day == 0 && v.Took.Count == 0) return null; List<string> s = new List<string>();
            if (v.Day != 0) s.Add("**Daily:** " + (v.Day > 0 ? "Day " + v.Day : "claimed")); if (v.Took.Count > 0) s.Add("**Playtime:** " + string.Join(", ", v.Took));
            if (last != null) s.Add("**Next:** the other playtime rewards, " + Clock(last.Value)); s.Add("**New rewards:** " + Clock(reset));
            return Webhook.Body("🎁 Rewards Claimed", string.Join("\n", s), 0x3CE2A4, "");
        }
    }

    /// <summary>The free rewards: when to look at them. The game has new ones at 00:00 UTC each day. What is claimed is not looked at again before that.</summary>
    public class Rewards
    {
        /// <summary>The last playtime reward needs this much.</summary>
        public static readonly TimeSpan Whole = TimeSpan.FromHours(3);
        static readonly TimeSpan Away = TimeSpan.FromSeconds(10), Soon = TimeSpan.FromSeconds(20), Day = TimeSpan.FromDays(1);
        // All times in here are in UTC. `day`: the day of the game that all the rest is about. `reach`: when three hours of play can be reached.
        bool on, daily, all, bad; DateTime day, due, played; DateTime? reach; int broken, unread;

        public bool On { get { lock (this) return on; } }
        /// <summary>What is claimed today stays known when it is switched off and on. After trouble it looks again at once.</summary>
        public void Set(bool on) { lock (this) { if (on && !this.on) { if (bad || broken > 0) due = reach ?? DateTime.MinValue; bad = false; broken = unread = 0; } this.on = on; } }
        public void Played(DateTime now) { lock (this) played = now.ToUniversalTime(); }

        /// <summary>A new day has new rewards.</summary>
        DateTime Today(DateTime now)
        {
            now = now.ToUniversalTime(); if (day == now.Date || day == now.Date + Day) return now;
            day = now.Date; daily = all = bad = false; reach = null; broken = unread = 0; due = day + Soon; return now;
        }
        DateTime Reset { get { return day + Day; } }

        public bool Due(DateTime now, bool quiet) { lock (this) { now = Today(now); return on && quiet && !(daily && all) && now >= due && (now - played).Duration() >= Away; } }
        /// <summary>The user came back in the middle.</summary>
        public void Later(DateTime now) { lock (this) { now = Today(now); broken++; due = now.AddMinutes(broken % 3 == 0 ? 30 : 1); } }

        /// <summary>After a visit. Gives the message about it, or null when it claimed nothing.</summary>
        public string Done(DateTime now, RewardVisit v)
        {
            lock (this)
            {
                now = Today(now); broken = 0; if (v == null || !v.Opened) { Trouble(now); return null; }
                TimeSpan mine = now.Date + Day - now; bool claimed = v.Day != 0 || v.Took.Count > 0;
                // The clock of this PC may run ahead or behind. Around the reset, the game says which day it is there.
                TimeSpan off = v.Resets == null ? TimeSpan.Zero : v.Resets.Value - mine;
                if (off < TimeSpan.FromHours(-23.5)) { reach = null; due = now + v.Resets.Value + TimeSpan.FromSeconds(90); return RewardNote.Body(v, null, now + v.Resets.Value); }
                if (v.Resets == null && !claimed && mine > TimeSpan.FromMinutes(24 * 60 - 10)) { Trouble(now); return null; }
                if (off > TimeSpan.FromHours(23.5) && day == now.Date) { day += Day; daily = all = false; }
                daily |= v.Daily; all |= v.Playtime; reach = null;
                if (daily && all) { bad = false; unread = 0; }
                // Something is left that should have been claimed, or nobody knows how long the user has played.
                else if (!daily || !all && (v.Played == null || v.Played >= Whole)) Trouble(now);
                else { bad = false; unread = 0; TimeSpan rest = Whole - v.Played.Value + TimeSpan.FromMinutes(1); due = now + (rest < TimeSpan.FromMinutes(5) ? TimeSpan.FromMinutes(5) : rest); if (due < Reset) reach = due; }
                return RewardNote.Body(v, reach, Reset);
            }
        }
        /// <summary>Again in ten minutes, but not for ever.</summary>
        void Trouble(DateTime now) { bad = true; reach = null; due = ++unread < 3 ? now.AddMinutes(10) : now.AddHours(1); }

        /// <summary>For the switch in the window.</summary>
        public string Words(DateTime now)
        {
            lock (this)
            {
                now = Today(now); if (!on) return ""; if (daily && all) return "ALL CLAIMED"; if (bad) return "CANNOT READ"; if (now >= due) return "WAITING";
                int minutes = (int)Math.Ceiling(((due < Reset + Soon ? due : Reset + Soon) - now).TotalMinutes); return "NEXT IN " + minutes / 60 + ":" + (minutes % 60).ToString("00");
            }
        }

        const string Form = "yyyy-MM-dd'T'HH:mm:ss'Z'";
        /// <summary>One line with what is claimed, for the next start of the program: "2026-12-27 daily", "2026-12-27 daily playtime" or "2026-12-27 daily next 2026-12-27T05:20:00Z". Empty when nothing is claimed. A line that is not clear counts as nothing.</summary>
        public string Memory
        {
            get { lock (this) return !daily && !all && reach == null ? "" : day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + (daily ? " daily" : "") + (all ? " playtime" : "") + (reach == null ? "" : " next " + reach.Value.ToString(Form, CultureInfo.InvariantCulture)); }
            set
            {
                lock (this)
                {
                    day = due = DateTime.MinValue; daily = all = bad = false; reach = null; broken = unread = 0;
                    Match m = Regex.Match(value ?? "", @"\A(\d{4}-\d\d-\d\d)( daily)?( playtime)?(?: next (\S+))?\z"); DateTime of, next; const DateTimeStyles utc = DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal;
                    if (!m.Success || !DateTime.TryParseExact(m.Groups[1].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, utc, out of)) return;
                    if (m.Groups[4].Success) { if (!DateTime.TryParseExact(m.Groups[4].Value, Form, CultureInfo.InvariantCulture, utc, out next) || next < of || next > of + Day) return; reach = due = next; }
                    day = of; daily = m.Groups[2].Success; all = m.Groups[3].Success;
                }
            }
        }
    }
}
