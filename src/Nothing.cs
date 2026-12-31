#if LITE
using System;

/// <summary>In place of alchemy, in the build without it. It is never on and does nothing.</summary>
class NoPlayer : IPlayer
{
    readonly Status rest = new Status();
    public bool On { get { return false; } set { } }
    public bool LookOnly { get { return false; } set { } }
    public bool Repeat { get; set; }
    public Status Now { get { return rest; } }
    public Action<LogKind, string> Log { get; set; }
    public void ClearCounts() { }
    public void Dispose() { }
}
#endif
