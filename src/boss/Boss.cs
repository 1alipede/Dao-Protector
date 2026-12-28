using System;

namespace Bosses
{
    /// <summary>Stands in for the part that fights a boss, until that is there. It does nothing.</summary>
    public class Boss : IBoss
    {
        readonly BossStatus idle = new BossStatus();
        public Boss(string process) { Wishes = new BossWishes(); }
        public bool On { get; set; }
        public BossWishes Wishes { get; set; }
        public BossStatus Now { get { return idle; } }
        public Action<LogKind, string> Log { get; set; }
        public Func<bool> Visited { get; set; }
        public void ClearCounts() { }
        public void Dispose() { On = false; }
    }
}
