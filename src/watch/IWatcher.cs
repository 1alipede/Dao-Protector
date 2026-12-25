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
        /// <summary>An alert when the gain gets smaller, because then a boost or a pill has probably run out. True at first. Works at once.</summary>
        bool Drops { get; set; }
        /// <summary>The right-click against the idle kick. Works at once, also in the middle of a session.</summary>
        void KeepAwake(bool on, int minutes);
        /// <summary>The next click, or null when that is off or nothing is watched.</summary>
        DateTime? NextClick { get; }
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
