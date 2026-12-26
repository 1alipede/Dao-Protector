using System;

/// <summary>What the bottom line of the game asks for.</summary>
public enum Step { None, Ring, Fire, Skip, Continue }

/// <summary>One finished pill, read from the result panel. Never changes after it was made.</summary>
public class Pill
{
    /// <summary>For example "Refined Lightning Pill" and "Flawless". "" when it could not be read.</summary>
    public string Name = "", Grade = "";
    /// <summary>In percent, -1 when it could not be read.</summary>
    public int Purity = -1;
    /// <summary>In hundredths, so x9.10 is 910 and equal pills count together. 0 when it could not be read.</summary>
    public int Times;
    /// <summary>How long it works, as the game writes it: "6:30". "" when it could not be read.</summary>
    public string Lasts = "";
}

/// <summary>One moment of the player, for the window to show. Never changes after it was made.</summary>
public class Status
{
    public bool On, LookOnly, GameInFront, ReaderMissing;
    /// <summary>The language of the text reader when it is not English, for example "pt-BR". Else "".</summary>
    public string Foreign = "";
    public Step Step;
    /// <summary>One short plain sentence, for example "Watching. Start a brew."</summary>
    public string Text = "";
    /// <summary>"Perfect", "Good", "Miss" or "".</summary>
    public string LastGrade = "";
    /// <summary>Why it stopped by itself, or "". Set while On is false again.</summary>
    public string StoppedWhy = "";
    public int Perfect, Good, Miss, Rings, Brews, FireIn, FireOut;
    /// <summary>Every pill made since ClearCounts, oldest first. A new array for each new pill, never null.</summary>
    public Pill[] Pills = new Pill[0];
    /// <summary>The closing ring: 1 far out, 0 on the circle, -1 when there is none.</summary>
    public double Closing = -1;
    /// <summary>The fire: 0 top of the bar, 1 bottom, -1 when there is none.</summary>
    public double Ball = -1, ZoneTop = -1, ZoneBottom = -1;
}

/// <summary>What a line of the log is about. It decides the color.</summary>
public enum LogKind { Info, Perfect, Good, Miss, Error }

/// <summary>The part that watches the game and plays. The window only talks to this.</summary>
public interface IPlayer : IDisposable
{
    /// <summary>Plays while true. Setting it to true clears StoppedWhy. The player sets it to false when it stops by itself.</summary>
    bool On { get; set; }
    /// <summary>Shows what it sees, but never presses or moves anything. On wins over this.</summary>
    bool LookOnly { get; set; }
    /// <summary>True: also clicks "Refine again" and "Refine" until the herbs run out. False: the player starts each brew.</summary>
    bool Repeat { get; set; }
    /// <summary>The newest moment. Any thread, never null, returns at once.</summary>
    Status Now { get; }
    /// <summary>Gets each graded or missed ring with its milliseconds, and each error, as one short sentence. It is called on the thread of the player, so it has to return at once. Null: nobody listens.</summary>
    Action<LogKind, string> Log { get; set; }
    /// <summary>Sets all the counts to zero.</summary>
    void ClearCounts();
}

public enum MacroMode { Idle, Recording, Playing }

/// <summary>One saved macro. Never changes after it was made.</summary>
public class MacroInfo
{
    public string Name = "";
    /// <summary>How long one round takes at normal speed, and how many keys and clicks it has.</summary>
    public int Milliseconds, Inputs;
}

/// <summary>One moment of the macro part, for the window to show. Never changes after it was made.</summary>
public class MacroStatus
{
    public MacroMode Mode;
    /// <summary>Recording or playing, but Roblox is not in front, so nothing is recorded or pressed.</summary>
    public bool Waiting;
    /// <summary>One short plain sentence, for example "Recording. 12 inputs."</summary>
    public string Text = "";
    /// <summary>Why it stopped by itself, or "". Set while Mode is Idle again.</summary>
    public string StoppedWhy = "";
    /// <summary>The macro that plays, or was recorded last.</summary>
    public string Name = "";
    /// <summary>The round that plays, from 1, and how many there will be, 0 until it is stopped.</summary>
    public int Round, Rounds;
    /// <summary>How far the round is, or how long the recording has gone on, and how many inputs it has.</summary>
    public int Milliseconds, Length, Inputs;
    /// <summary>During and after a recording: clicks or keys came in that no real keyboard or mouse sent, and they were not recorded. They come from another program, or from a touchpad.</summary>
    public bool Missed;
}

/// <summary>Records keys and mouse in Roblox and plays them again. The window only talks to this.</summary>
public interface IMacro : IDisposable
{
    /// <summary>The newest moment. Any thread, never null, returns at once.</summary>
    MacroStatus Now { get; }
    /// <summary>All saved macros, by name. Never null, returns at once.</summary>
    MacroInfo[] All { get; }
    /// <summary>The keys of the app itself. They are never recorded.</summary>
    System.Windows.Forms.Keys[] Own { get; set; }
    /// <summary>True while Anti AFK has the game in front for its click. Then nothing is recorded or pressed, as if the game were not in front. Any thread.</summary>
    Func<bool> Visited { get; set; }
    /// <summary>Starts a new recording. Null, or one short sentence why not.</summary>
    string Record();
    /// <summary>Plays a saved macro. `rounds` 0: until it is stopped. `speed`: 0.5 to 3. Null, or one short sentence why not.</summary>
    string Play(string name, int rounds, double speed);
    /// <summary>Ends a recording and saves it under a free name such as "Macro 3", or ends the playing and lets go of every key and button. When idle, it only tries again to save a recording that could not be saved.</summary>
    void Stop();
    /// <summary>Null, or one short sentence why not.</summary>
    string Rename(string from, string to);
    string Delete(string name);
}
