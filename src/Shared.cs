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

/// <summary>What the boss part does. Off: not started. Look: no boss and no ticket prompt in sight. Walk: on the way to the place where a ticket is burnt. Summon: it holds the key of the ticket.
/// Gate: it goes in at the gate of an arena. Book: it reads the pity in the Bestiary. Scene: the game shows a scene without its bars. Fight, and Check: a skill check inside of it. Won: right after a kill.</summary>
public enum BossStage { Off, Look, Gate, Book, Walk, Summon, Scene, Fight, Check, Won }

/// <summary>What the user wants of the boss part. Never changes after it was made.</summary>
public class BossWishes
{
    /// <summary>Up to four keys that are tapped again and again during a fight. Keys.None: this place is empty.</summary>
    public System.Windows.Forms.Keys[] Skills = { System.Windows.Forms.Keys.E, System.Windows.Forms.Keys.Q, System.Windows.Forms.Keys.None, System.Windows.Forms.Keys.None };
    /// <summary>Clicks the middle mouse button whenever the boss is not locked.</summary>
    public bool LockOn = true;
    /// <summary>Burns a Boss Summon Ticket when there is no boss, and at most so many of them after each start.</summary>
    public bool Tickets; public int Most = 5;
    /// <summary>For Most: it goes on until no ticket is left.</summary>
    public const int All = int.MaxValue;
    /// <summary>After so many kills it reads the pity in the Bestiary, and a card is due. 1 to 99.</summary>
    public bool Cards; public int CardEvery = 5;
    /// <summary>One of Difficulties, which it chooses at the gate of the arena. "": the one that is chosen in the game. The game keeps the choice, also for tickets.</summary>
    public string Difficulty = "";
    public static readonly string[] Difficulties = { "Easy", "Normal", "Hard", "Extreme", "Nightmare", "Heaven-Defying" };
}

/// <summary>One line of the Bestiary: a drop that comes for sure after so many kills. Never changes after it was made.</summary>
public class Pity
{
    /// <summary>For example "Han Bi-Ryeong" and "Robe of the Dawn Sky".</summary>
    public string Boss = "", Drop = "";
    /// <summary>Kills so far, and how many it takes at most.</summary>
    public int Now, Most;
}

/// <summary>One moment of the boss part, for the window to show. Never changes after it was made.</summary>
public class BossStatus
{
    public bool On, GameInFront, Locked;
    public BossStage Stage;
    /// <summary>One short plain sentence, for example "Fighting Han Bi-Ryeong."</summary>
    public string Text = "";
    /// <summary>Why it stopped by itself, or "". Set while On is false again.</summary>
    public string StoppedWhy = "";
    /// <summary>For example "Han Bi-Ryeong" and "Nightmare", or "".</summary>
    public string Name = "", Grade = "";
    /// <summary>How much life the boss has, 0 to 1, or -1 when there is none.</summary>
    public double Health = -1;
    /// <summary>During a skill check: its key, if the key has to be pressed many times, and how far it is: 0 it just came, 1 it is full or closed.</summary>
    public char Key; public bool Mash; public double Far;
    /// <summary>Since ClearCounts: kills, skill checks that were played, and tickets that were burnt since the last start.</summary>
    public int Kills, Checks, Tickets;
    /// <summary>How long this fight goes on, and how long the last one took. Zero when there was none.</summary>
    public TimeSpan Fight, Last;
    /// <summary>Goes up by one whenever a card is due: after every so many kills, and at the end when there were kills since the last one. The pity is read before that.</summary>
    public int Reports;
    /// <summary>What the Bestiary said last, never null. Empty when it was not read, or when nothing there has a pity.</summary>
    public Pity[] Pity = new Pity[0];
    /// <summary>The Bestiary was read before this card. False: it was not, or it could not be read.</summary>
    public bool PityRead;
    /// <summary>It stopped by itself because all is done, and not because something is wrong.</summary>
    public bool Finished;
    /// <summary>How long it runs, without the time that Roblox was not in front.</summary>
    public TimeSpan Runs;
}

/// <summary>Fights a boss. The window only talks to this.</summary>
public interface IBoss : IDisposable
{
    /// <summary>Fights while true. Setting it to true clears StoppedWhy. It sets itself to false when it stops by itself.</summary>
    bool On { get; set; }
    /// <summary>Any thread, never null. May be changed at any time.</summary>
    BossWishes Wishes { get; set; }
    /// <summary>The newest moment. Any thread, never null, returns at once.</summary>
    BossStatus Now { get; }
    /// <summary>As in IPlayer.</summary>
    Action<LogKind, string> Log { get; set; }
    /// <summary>True while Anti AFK has the game in front for its click. Then nothing is pressed.</summary>
    Func<bool> Visited { get; set; }
    void ClearCounts();
}
