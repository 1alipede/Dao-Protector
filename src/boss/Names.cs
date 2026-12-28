using System;
using System.Collections.Generic;
using System.Linq;

namespace Bosses
{
    /// <summary>The bosses of the game as its Bestiary calls them. A name that was read from the screen can have wrong letters, so it is compared with these.</summary>
    static class Names
    {
        public static readonly string[] All =
        {
            "Swordmaster, Bao", "Xuemang, the Blood Mist Python", "Dragon-Soul Sovereign, Zhenyu", "Heart Demon of the Mahayana Elder", "Qinglong, the Azure Dragon", "Dan Mu-Gyeol, the Ninth Bell",
            "Fallen Immortal General, Heart-Demon Ascendant", "Han Bi-Ryeong, the Dawn Sky", "Sun Wukong, the Midnight Sky", "Yanluo, King of the Ten Courts"
        };
        static string Plain(string s) { return new string(s.ToLowerInvariant().Where(char.IsLetter).ToArray()); }
        static HashSet<string> Pairs(string s) { HashSet<string> all = new HashSet<string>(); for (int n = 0; n + 1 < s.Length; n++) all.Add(s.Substring(n, 2)); return all; }
        /// <summary>How much of `name` is found in what was read, 0 to 1.</summary>
        static double Like(string read, string name) { HashSet<string> a = Pairs(Plain(read)), b = Pairs(Plain(name)); return b.Count == 0 ? 0 : b.Count(a.Contains) / (double)b.Count; }

        /// <summary>The name of the boss in this text and its difficulty, both "" when it is none that is known. The best one has to be clearly better than the next one.</summary>
        public static bool Find(string read, out string name, out string grade)
        {
            name = grade = ""; if (string.IsNullOrEmpty(read)) return false;
            // The difficulty stands behind the name, and its letters would count for another boss.
            string g = BossWishes.Difficulties.OrderByDescending(n => Like(read, n)).First(); if (Like(read, g) >= .75) grade = g;
            read = Plain(read); if (grade != "") read = read.Replace(Plain(grade), "");
            string[] best = All.OrderByDescending(n => Like(read, n)).ToArray(); double one = Like(read, best[0]), two = Like(read, best[1]);
            if (one >= .5 && one >= two + .15) name = best[0];
            return name != "";
        }
    }
}
