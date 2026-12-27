using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.Script.Serialization;

namespace Cultivation
{
    /// <summary>The card for Discord about a day that is over.</summary>
    public static class TotalsCard
    {
        const int Jade = 0x3CE2A4, Gold = 0xFFD262;

        /// <summary>The message without a picture. It ends with the card, so Webhook.WithPicture can put one in. `now`: goes to the bottom of the card, in the time of whoever reads it.</summary>
        public static string Body(Day d, DateTime now)
        {
            List<string> lines = new List<string>(); Action<string, string> add = (name, text) => lines.Add("**" + name + ":** " + text);
            add("Trained", Trained(d));
            string gained = string.Join(", ", new[] { Gain("Physique", d.PhysiqueGained), Gain("Qi", d.QiGained) }.Where(s => s != null)); if (gained != "") add("Gained", gained);
            add("Pills Taken", d.Pills < 1 ? "none" : Count(d.Pills));
            add("Stops", d.Stops < 1 ? "none" : Count(d.Stops) + (d.Restarts < 1 ? ", not started again" : ", started again " + (d.Restarts == 1 ? "1 time" : Count(d.Restarts) + " times")));
            if (d.Brews > 0) add("Brews", Count(d.Brews)); if (d.Rewards > 0) add("Rewards Claimed", Count(d.Rewards));
            Dictionary<string, object> card = new Dictionary<string, object> { { "title", "📅 Your Day: " + d.Date.ToString("MMMM d", CultureInfo.InvariantCulture) }, { "description", string.Join("\n", lines) },
                { "color", d.QiSeconds + d.PhysiqueSeconds >= 60 ? Jade : Gold }, { "timestamp", now.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture) } };
            return new JavaScriptSerializer().Serialize(new Dictionary<string, object> { { "username", "Dao Protector" },
                { "allowed_mentions", new Dictionary<string, object> { { "parse", new string[0] } } }, { "embeds", new[] { card } } });
        }

        /// <summary>"Physique 5 h 12 min, Qi 1 h 03 min", the longer one first. Less than a minute shows only when there is nothing else.</summary>
        static string Trained(Day d)
        {
            var all = new[] { new { Kind = "Physique", Time = d.PhysiqueSeconds }, new { Kind = "Qi", Time = d.QiSeconds } }.Where(k => k.Time >= 1).OrderByDescending(k => k.Time).ToList();
            if (all.Count > 1 && all[1].Time < 60) all.RemoveAt(1);
            return all.Count > 0 ? string.Join(", ", all.Select(k => k.Kind + " " + Long(k.Time))) : d.WatchSeconds >= 60 ? "nothing in " + Long(d.WatchSeconds) : "nothing";
        }
        /// <summary>Null when it is not known, or too small to see in the profile.</summary>
        static string Gain(string kind, double? n) { return n == null || n.Value <= 0 ? null : kind + " +" + ProfileReader.Short(n.Value); }
        static string Count(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        static string Long(double seconds)
        {
            int minutes = (int)(seconds / 60); return minutes < 1 ? "under 1 min" : minutes < 60 ? minutes + " min" : minutes / 60 + " h " + (minutes % 60).ToString("00", CultureInfo.InvariantCulture) + " min";
        }
    }
}
