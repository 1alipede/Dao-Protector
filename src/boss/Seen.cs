using System.Drawing;
using Alchemy;

namespace Bosses
{
    /// <summary>A skill check of the game: a letter in a black circle at the lower middle of the screen.</summary>
    public class Check
    {
        /// <summary>The letter to press. '.' when three points stand there ("Don't move": nothing may be pressed), '?' when it cannot be read surely.</summary>
        public char Key;
        /// <summary>A ring around it fills while the key is pressed many times. Otherwise petals, or something else, close in on it and it is pressed once.</summary>
        public bool Mash;
        /// <summary>0 it just came, 1 the ring is full, or the petals are home.</summary>
        public double Far;
    }

    /// <summary>What one picture of the game shows. All places are pixels of the picture.</summary>
    public class Seen
    {
        /// <summary>The bar of the boss at the top, and how much of it is red, 0 to 1.</summary>
        public bool Bar; public double Health = -1;
        /// <summary>The bars of the game are gone: a scene plays.</summary>
        public bool Scene;
        /// <summary>The word Skip at the lower right of a scene.</summary>
        public Point? Skip;
        public Check Check;
        /// <summary>The thin gold ring with four ticks that the game puts on a locked target.</summary>
        public Point? Lock;
        /// <summary>The prompt "Burn a Boss Summon Ticket": the middle of its black circle, its letter, and how far its line is filled, 0 to 1.</summary>
        public Point? Ticket; public char TicketKey; public double TicketFull;
    }

    /// <summary>The arena of Han Bi-Ryeong from straight above: the white middle of the large flower, and the round gate at the edge. `Gate` is empty when it is hidden, for example behind the bars of the game.</summary>
    public class Map { public PointF Middle, Gate; }

    /// <summary>Looks at pictures of the game. It presses nothing. One of it belongs to one thread.</summary>
    public interface ISight
    {
        /// <summary>The whole inside of the game's window. Quick enough for 30 looks a second.</summary>
        Seen Look(Pic game);
        /// <summary>The name and the grade above the bar, such as "Han Bi-Ryeong, the Dawn Sky" and "Nightmare", or "". Slow: it reads text.</summary>
        void Name(Pic game, out string name, out string grade);
        /// <summary>Null when the flower is not seen whole and from straight above. Gate is empty when the gate and its rocks are hidden.</summary>
        Map Above(Pic game);
    }
}
