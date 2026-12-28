using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

/// <summary>What happened since Start, for the card.</summary>
public class BossRun
{
    /// <summary>The bosses that were defeated, such as "Han Bi-Ryeong, the Dawn Sky" and "Nightmare", with how often. The name is "" when it could not be read.</summary>
    public readonly List<KeyValuePair<string, int>> Beaten = new List<KeyValuePair<string, int>>();
    public int Kills, Checks;
    /// <summary>The tickets that were burnt, or -1 when it may not use any.</summary>
    public int Tickets = -1;
    /// <summary>How long it runs, and how long a fight takes. Zero: not known.</summary>
    public TimeSpan Ran, Fight;
    /// <summary>What the Bestiary says, and if it could be read this time.</summary>
    public Pity[] Pity = new Pity[0]; public bool PityRead;

    /// <summary>One more boss is defeated.</summary>
    public void Beat(string name, string grade)
    {
        Kills++; string key = (name ?? "") + (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(grade) ? "" : "\n" + grade); int at = Beaten.FindIndex(b => b.Key == key);
        if (at < 0) Beaten.Add(new KeyValuePair<string, int>(key, 1)); else Beaten[at] = new KeyValuePair<string, int>(key, Beaten[at].Value + 1);
    }
}

/// <summary>The card for Discord about the bosses that were defeated, and how far each pity is.</summary>
public static class BossCard
{
    const int Jade = 0x3CE2A4, Gold = 0xFFD262, MostNames = 5, MostBosses = 10, MostLetters = 1000, MostPity = 3200;

    /// <summary>`done`: it is the last card. `why`: the reason when it stopped by itself, or "".</summary>
    public static string Body(BossRun r, bool done, string why)
    {
        List<object> fields = new List<object>(); Action<string, string> add = (name, text) => fields.Add(Webhook.Field(name, text, true));
        add("Bosses Defeated", Count(r.Kills)); if (r.Tickets >= 0) add("Tickets Used", Count(r.Tickets)); add("Skill Checks", Count(r.Checks));
        add("Running Time", Webhook.Long(r.Ran)); if (r.Fight > TimeSpan.Zero) add("Average Fight", (int)r.Fight.TotalMinutes + ":" + r.Fight.Seconds.ToString("00", CultureInfo.InvariantCulture));
        // A path could hold the name of the Windows user. A card needs no half sentence, so all of it goes.
        why = why.IndexOf('\\') >= 0 ? "" : Webhook.Clean(why, 200); if (done && why != "") fields.Add(Webhook.Field("Why It Stopped", why, false));
        fields.AddRange(PityFields(r.PityRead ? r.Pity : null));
        return Webhook.Body(new Dictionary<string, object> { { "title", (done ? "✅ Finished: " : "⚔️ ") + Count(r.Kills) + (r.Kills == 1 ? " Boss" : " Bosses") + " Defeated" }, { "description", Names(r.Beaten) }, { "color", done ? Gold : Jade }, { "fields", fields } });
    }

    /// <summary>One boss with its grade below, or one line for each of them.</summary>
    static string Names(List<KeyValuePair<string, int>> all)
    {
        Func<string, string[]> parts = key => { string[] p = key.Split('\n'); string name = Webhook.Clean(p[0], 80); return new[] { name == "" ? "Unknown Boss" : name, p.Length > 1 ? Webhook.Clean(p[1], 40) : "" }; };
        if (all.Count == 0) return "**Unknown Boss**"; if (all.Count == 1) { string[] p = parts(all[0].Key); return "**" + p[0] + "**" + (p[1] == "" ? "" : "\n" + p[1]); }
        List<string> lines = all.OrderByDescending(b => b.Value).Take(all.Count > MostNames + 1 ? MostNames : all.Count).Select(b => { string[] p = parts(b.Key); return "**" + p[0] + "**" + (p[1] == "" ? "" : ", " + p[1]) + ": " + Count(b.Value); }).ToList();
        if (lines.Count < all.Count) lines.Add("+" + (all.Count - lines.Count) + " more"); return string.Join("\n", lines);
    }

    /// <summary>One field for all lines. More than one boss: a field for each, with its name above. Null: it could not be read. Empty: nothing there has a pity, so there is no field.</summary>
    static IEnumerable<object> PityFields(Pity[] all)
    {
        List<object> fields = new List<object>(); if (all == null) { fields.Add(Webhook.Field("Pity", "Could not be read", false)); return fields; }
        List<IGrouping<string, Pity>> bosses = all.GroupBy(p => Webhook.Clean(p.Boss, 60)).ToList(); int letters = 0, shown = 0;
        foreach (IGrouping<string, Pity> b in bosses.Take(MostBosses))
        {
            string text = Lines(b); if (letters + text.Length > MostPity) break; letters += text.Length; shown++;
            fields.Add(Webhook.Field("Pity" + (bosses.Count == 1 || b.Key == "" ? "" : ": " + b.Key), text, false));
        }
        if (shown < bosses.Count) fields.Add(Webhook.Field("More Pity", "+" + (bosses.Count - shown) + (bosses.Count - shown == 1 ? " more boss" : " more bosses"), false)); return fields;
    }
    static string Lines(IEnumerable<Pity> of)
    {
        string[] all = of.Select(p => { string drop = Webhook.Clean(p.Drop, 60); return "**" + (drop == "" ? "Unknown Drop" : drop) + "** " + Count(p.Now) + " / " + Count(p.Most); }).ToArray(); string text = all[0]; int n = 1;
        for (; n < all.Length && text.Length + all[n].Length < MostLetters - 12; n++) text += "\n" + all[n]; return n < all.Length ? text + "\n+" + (all.Length - n) + " more" : text;
    }
    static string Count(int n) { return n.ToString(CultureInfo.InvariantCulture); }
}
