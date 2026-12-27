using System;

namespace Cultivation
{
    /// <summary>The part that watches the gains of Qi and Physique. The window only talks to this.</summary>
    public interface IWatcher : IDisposable
    {
        /// <summary>Watches while true. Setting it to true starts a new session with the values below.</summary>
        bool On { get; set; }
        /// <summary>The newest look, about one a second, or null before the first one of a session. A new object for each look. Any thread, returns at once.</summary>
        State Now { get; }
        /// <summary>Seconds without a gain before the alert. Counts from the next session on.</summary>
        int Seconds { get; set; }
        /// <summary>The webhook link, "" to send nothing, and the Discord user ID to ping, "" for no ping. They work at once.</summary>
        string Link { get; set; }
        string Ping { get; set; }
        /// <summary>The right-click against the idle kick. Works at once, also in the middle of a session.</summary>
        void KeepAwake(bool on, int minutes);
        /// <summary>The next click, or null when that is off or nothing is watched.</summary>
        DateTime? NextClick { get; }
        /// <summary>The status card: a message every so many minutes with the boosts, the time left of the pills and a picture of the stats. Works at once, also in the middle of a session.</summary>
        void Report(bool on, int minutes);
        /// <summary>Takes pills of the kind that is trained. Works at once, also while the watch runs.</summary>
        void Pills(bool on);
        /// <summary>The choices for that switch. A new object each time. They work at once, also while the watch runs.</summary>
        void Wish(PillWishes w);
        /// <summary>A few capital letters for that switch, such as "3:12 LEFT" or "NO PILLS", or "" for nothing.</summary>
        string PillWords { get; }
        /// <summary>The herb timer: looks at the garden about once an hour and tells when herbs are ready. It goes to the link for cards. Works at once, also while the watch runs.</summary>
        void Herbs(bool on);
        /// <summary>A few capital letters for that switch, such as "READY IN 7:11" or "HARVEST NOW", or "" for nothing.</summary>
        string HerbWords { get; }
        /// <summary>Pauses the watch now, or goes on. While it is paused nothing is pressed and no alert goes out. Walking in the game pauses it too.</summary>
        bool Paused { get; set; }
        /// <summary>How many minutes a pause lasts. Counts from the next one on, or from the next step.</summary>
        int PauseFor { get; set; }
        /// <summary>The end of the pause, or null while there is none.</summary>
        DateTime? PausedUntil { get; }
        /// <summary>Server 2x, Blessing, Mandate and Territory for what is trained, as the last look at the boost list said. Null: not known.</summary>
        bool?[] Boosts { get; }
        /// <summary>How long the pill of what is trained still works, or null.</summary>
        TimeSpan? Pill { get; }
        /// <summary>Claims the free Daily and Playtime Rewards of the game. Works at once, also while the watch runs.</summary>
        void Claim(bool on);
        /// <summary>A few capital letters for that switch, such as "NEXT IN 2:15" or "ALL CLAIMED", or "" for nothing.</summary>
        string ClaimWords { get; }
        /// <summary>The last seven days, oldest first. The last one is today.</summary>
        Day[] Days { get; }
        /// <summary>One card about each finished day, to the link for cards. For the gains it looks at the stats now and then.</summary>
        void Daily(bool on);
        /// <summary>So many brews were finished. For the totals.</summary>
        void Brewed(int brews);
        /// <summary>Where it keeps the totals and what is claimed, or null to keep nothing. Once, before the first session.</summary>
        void Keep(string folder);
        /// <summary>The webhook link for the status cards, or "" for none. The alerts can be off while this is on.</summary>
        string Cards { get; set; }
        /// <summary>The next status card, or null when that is off or nothing is watched.</summary>
        DateTime? NextReport { get; }
        /// <summary>True while Anti AFK has the game in front for its click. Any thread, returns at once.</summary>
        bool Visiting { get; }
        /// <summary>True while alchemy is switched on. Then nobody can cultivate, so a missing gain is no reason for an alert. A closed, minimized or disconnected game still is.</summary>
        Func<bool> Alchemy { get; set; }
        /// <summary>True while a brew is open in the game. Then it never clicks.</summary>
        Func<bool> Brewing { get; set; }
        /// <summary>Sends a test alert with a picture of the game. Takes a while. "" when it arrived, otherwise one plain sentence for the user.</summary>
        string Test();
    }
}
