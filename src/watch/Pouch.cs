using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Cultivation
{
    /// <summary>The way to the pill page of the game: menu, Inventory, Open Alchemy, Recipe book, Pills. There it takes the pills of a PillPlan.
    /// It presses Take only when the right page shows just that pill and calls it Supreme. The shop of the game has its buttons "Buy" in the same place, so without the word Take it never presses there.</summary>
    public partial class Trip
    {
        /// <summary>More than this many in one visit is no sign of a normal round.</summary>
        const int MostPills = 14;
        static readonly Plan Book = new Plan(3, "Refine 470 308 Pills 559 308 Herbs 671 308 Garden 772 308 Shop 873 310");

        /// <summary>The visit in the real game. Null when the user came back or the game could not be used.</summary>
        public static PillVisit Pills(IntPtr game, Func<Bitmap> look, Reader reader, Func<bool> wanted, string kind, PillPlan plan)
        {
            PillVisit v = null;
            Mouse.Stay(game, wanted, Again(look), hands => { v = new Trip(hands, reader).Visit(kind, plan, b => PillReader.Read(reader, b)); return v != null; });
            return v;
        }

        /// <summary>`kind`: "Qi" or "Physique". Null when the user came back in the middle.</summary>
        public PillVisit Visit(string kind, PillPlan plan, Func<Bitmap, PillPage> read)
        {
            PillVisit v = new PillVisit();
            try
            {
                PillWishes w = plan.Wishes; string mine = Refined(kind), others = Refined(Other(kind)); listed = false; mineNow = null;
                if (w.Boosts)
                {
                    Boost[] all = List(); if (all == null || !whole) { v.Unread = true; return v; }
                    v.All = all; Running own = Cultivation.Boosts.Pill(all, mine); listed = true; mineNow = own; v.Missing = Cultivation.Boosts.Missing(all, kind, w);
                    if (v.Missing.Count > 0 && own != null && !own.Paused)
                    {
                        // Before a pill is paused for it: one more look, because a line may have been overlooked.
                        all = List(); if (all == null || !whole) { v.Missing.Clear(); v.Unread = true; return v; } v.All = all;
                        List<string> still = Cultivation.Boosts.Missing(all, kind, w); v.Missing.RemoveAll(m => !still.Contains(m)); own = Cultivation.Boosts.Pill(all, mine); listed = true; mineNow = own;
                    }
                    v.Look = Cultivation.Boosts.Until(all, kind, w); v.Other = Cultivation.Boosts.Pill(all, others); Running luck = Cultivation.Boosts.Pill(all, "Fortune Pill");
                    if (v.Missing.Count > 0) { v.Now = own ?? new Running(); Tidy(kind, false, w, v); return v; }
                    if (plan.Glance && own != null && !own.Paused && (v.Other == null || v.Other.Paused) && (!w.Fortune || luck == null || luck.Paused)) { v.Now = own; v.Glanced = true; return v; }
                }
                if (!Open(read)) { Leave(); return v; }
                if (!Swallow(kind, plan, read, v))
                {
                    // Only the list "Active Effects" tells which pill that is.
                    Leave(); Boost[] all = List(); if (all == null || !whole) { v.Unread = true; return v; } v.All = all;
                    listed = true; mineNow = Cultivation.Boosts.Pill(all, mine); if (!Open(read)) { Leave(); return v; } Swallow(kind, plan, read, v);
                }
                Leave();
                if (v.Now != null) Tidy(kind, true, w, v);
                return v;
            }
            catch (Back) { return null; }
        }

        /// <summary>The refined pill of this kind in the list "Active Effects", or null. `listed`: somebody looked in this visit.</summary>
        Running mineNow; bool listed;

        /// <summary>What is trained runs, unless `run` is false because a boost is missing. The other kind would only lose its time, so it rests. The Fortune Pill, when the user wants that, runs only while no other pill does.</summary>
        void Tidy(string kind, bool run, PillWishes w, PillVisit v)
        {
            bool turn = v.Now.Times > 0 && v.Now.Paused == run; Running other = v.Other != null && v.Other.Times > 0 && !v.Other.Paused ? v.Other : null;
            if (!turn && other == null && !w.Fortune || !Effects()) return;
            if (turn && Switch(Refined(kind), run)) { v.Now.Paused = !run; v.Held = !run; }
            if (other != null && Switch(Refined(Other(kind)), false)) { other.Paused = true; v.Rested = other; }
            if (w.Fortune) { bool luck = v.Now.Times <= 0 || v.Now.Paused; if (Switch("Fortune Pill", luck) && turned) v.Fortune = luck; }
            // "Cancel" stands to the left of the middle.
            Shut(Cancel);
            Shut(Close);
        }
        static PointF? Cancel(Sight s) { PointF? ask = Ask(s); Point? title = s.Title; double one = s.One; return ask == null || title == null ? (PointF?)null : s.At(title.Value.X - 95 * one, ask.Value.Y * s.Game.Height + 119 * one); }
        static string Refined(string kind) { return kind == "Qi" ? "Refined Qi Pill" : "Refined Body Pill"; }

        /// <summary>Two words that stand side by side, or null.</summary>
        static PointF? Pair(Sight s, string first, string second)
        {
            foreach (Word a in s.Words.Where(w => w.Text == first)) foreach (Word b in s.Words.Where(w => w.Text == second))
                if (Math.Abs(a.At.Y - b.At.Y) < Math.Max(a.At.Height, b.At.Height) && b.At.X >= a.At.Right - 2 && b.At.X - a.At.Right < 2 * Math.Max(a.At.Height, b.At.Height)) return s.At((a.At.X + b.At.Right) / 2.0, (a.At.Y + a.At.Bottom) / 2.0);
            return null;
        }
        static PointF? Alchemy(Sight s) { return Pair(s, "Open", "Alchemy"); }
        static PointF? Recipes(Sight s) { return Pair(s, "Medicine", "Pouch") == null ? null : Pair(s, "Recipe", "book"); }

        /// <summary>Who stands at a cauldron gets the brewing screen in place of the pouch. Its lowest line has "Leave" at the left and "Book" at the right. Gives the middle of that word, or null.</summary>
        static PointF? Cauldron(Sight s, string word)
        {
            foreach (Word leave in s.Words.Where(w => w.Text == "Leave" && w.At.Y > .85 * s.Game.Height && w.At.X < .3 * s.Game.Width)) foreach (Word book in s.Words.Where(w => w.Text == "Book" && w.At.X > .6 * s.Game.Width))
                if (Math.Abs(leave.At.Y - book.At.Y) < 1.5 * Math.Max(leave.At.Height, book.At.Height)) { Rectangle a = (word == "Leave" ? leave : book).At; return s.At(a.X + a.Width / 2.0, a.Y + a.Height / 2.0); }
            return null;
        }

        bool Open(Func<Bitmap, PillPage> read) { return OpenBook() && Turn(571, s => read(s.Game) != null); }
        /// <summary>To a page of the alchemy menu, whose name stands at `x`.</summary>
        bool Turn(int x, Func<Sight, bool> there)
        {
            PointF at = PointF.Empty; bool open = false; if (!Sure(s => { if (there(s)) return open = true; Fit f = Book.On(s); if (f != null) at = f.At(s, x, 308); return f != null; })) return false;
            if (open) return true; Press(at); return Wait(there);
        }

        /// <summary>One look at the garden in the real game. Null when the user came back or the game could not be used.</summary>
        public static GardenVisit Garden(IntPtr game, Func<Bitmap> look, Reader reader, Func<bool> wanted)
        {
            GardenVisit v = null;
            Mouse.Stay(game, wanted, Again(look), hands => { v = new Trip(hands, reader).Herbs(b => GardenReader.Read(reader, b)); return v != null; });
            return v;
        }
        /// <summary>Reads the times of all plots. It only turns the wheel there, because a press on a plot could harvest or plant. Null when the user came back.</summary>
        public GardenVisit Herbs(Func<Bitmap, GardenPage> read)
        {
            GardenVisit v = new GardenVisit();
            try
            {
                if (OpenBook() && Turn(772, s => read(s.Game) != null))
                {
                    PointF middle = PointF.Empty; if (!Sure(s => { Fit f = Book.On(s); if (f != null) middle = f.At(s, 660, 700); return f != null; })) { Leave(); return v; }
                    if (!hands.Turn(middle, 25)) throw new Back(); List<TimeSpan> all = new List<TimeSpan>(); string before = null;
                    for (int n = 0; n < 8; n++)
                    {
                        Rest(350); GardenPage p = null; for (int k = 0; k < 4 && p == null; k++) { if (k > 0) Rest(300); using (Sight s = Glance()) p = read(s.Game); }
                        if (p == null) break; v.Page = v.Page ?? p; all.AddRange(p.Times);
                        // Seconds pass from one look to the next.
                        string now = string.Join("|", p.Times.Select(t => (int)t.TotalMinutes)); if (now == before && n > 1) break; before = now;
                        if (!hands.Turn(middle, -3)) throw new Back();
                    }
                    if (v.Page != null) v.Page = new GardenPage { Growing = v.Page.Growing, Ready = v.Page.Ready, Times = all.ToArray() };
                }
                Leave(); return v;
            }
            catch (Back) { return null; }
        }

        bool OpenBook()
        {
            Fit book; PointF? recipes, alchemy; using (Sight s = See()) { book = Book.On(s); recipes = Recipes(s) ?? Cauldron(s, "Book"); alchemy = Alchemy(s); }
            if (book == null)
            {
                if (recipes == null)
                {
                    if (alchemy == null)
                    {
                        if (!Character()) return false;
                        PointF bag = PointF.Empty; if (!Sure(s => { Fit f = Hexes.On(s); if (f != null) bag = f.At(s, 961, 400); return f != null; })) return false;
                        Press(bag); if (!Bag(out alchemy)) return false;
                    }
                    Press(alchemy.Value); if (!Wait(s => Recipes(s) != null || Cauldron(s, "Book") != null || Book.On(s) != null)) return false; Rest(300);
                    Sure(s => { recipes = Recipes(s) ?? Cauldron(s, "Book"); book = Book.On(s); return recipes != null || book != null; });
                }
                if (book == null) { if (recipes == null) return false; Press(recipes.Value); if (!Wait(s => Book.On(s) != null)) return false; Rest(300); }
            }
            return true;
        }

        /// <summary>The inventory opens where it was closed. Its page Alchemy has the button "Open Alchemy" as soon as a pill or an herb is chosen.</summary>
        bool Bag(out PointF? alchemy)
        {
            alchemy = null; bool there = false; Rest(500);
            for (int n = 0; n < 12; n++)
            {
                PointF next;
                using (Sight s = See())
                {
                    alchemy = Alchemy(s); if (alchemy != null) return true;
                    // The title tells how large the inventory is.
                    Word title = s.Words.FirstOrDefault(w => w.Text == "Inventory" && w.At.Y < s.Game.Height / 2); if (title == null) { Rest(300); continue; }
                    double center = s.Game.Height * 531 / 1040.0, one = (center - title.At.Y - title.At.Height / 2.0) / 260, middle = s.Game.Width / 2.0; Func<double, double> down = y => center + (y - 531) * one; if (one < .3 || one > 4) { Rest(300); continue; }
                    Closer(s, one, middle - 330 * one, down(310), middle + 60 * one, down(375));
                    // The names of the pages stand in one line that is pushed to the side with an arrow.
                    List<Word> pages = s.Words.Where(w => w.At.Y > down(320) && w.At.Y < down(365) && w.At.X > middle - 330 * one && w.At.X < middle + 60 * one).ToList();
                    Word page = pages.FirstOrDefault(w => w.Text.StartsWith("Alchem"));
                    if (page != null) { next = there ? s.At(middle - 368 * one, down(460)) : s.At(page.At.X + page.At.Width / 2.0, page.At.Y + page.At.Height / 2.0); there = true; }
                    else if (pages.Count == 0) { Rest(300); continue; }
                    else { next = s.At(middle + 25 * one, down(347)); there = false; }
                }
                Press(next); Rest(450);
            }
            return false;
        }

        /// <summary>Takes what the plan says. False, before anything was done, when nobody can tell if a refined pill works.</summary>
        bool Swallow(string kind, PillPlan plan, Func<Bitmap, PillPage> read, PillVisit v)
        {
            PointF middle = PointF.Empty, only = PointF.Empty; if (!Sure(s => { Fit f = Book.On(s); if (f != null) { middle = f.At(s, 660, 700); only = f.At(s, kind == "Qi" ? 669 : 820, 461); } return f != null; })) return true;
            Func<PillPage> top = () => { if (!hands.Turn(middle, 25)) throw new Back(); Rest(350); return Page2(read, p => p.Of(kind) != null && p.Grade != "?") ?? Page2(read, p => p.Of(kind) != null); };
            PillPage page = top(); if (page == null) return true; Running first = page.Of(kind); double strange = 0;
            // The page shows only the strongest pill of a kind, also when that one is paused. The other pills have no more than x3.00, but the Fortune Pill may last for days. So a refined pill may hide behind it, or there is none, and only the list tells.
            Running back = null;
            if (first.Times > 0 && (first.Times < 3.005 || first.Left > PillPlan.Full))
            {
                if (!listed) return false;
                if (mineNow == null || mineNow.Times < first.Times + .005) back = mineNow == null ? new Running() : new Running { Times = mineNow.Times, Left = mineNow.Left, Paused = mineNow.Paused }; strange = first.Times;
                // The list tells no time for a paused one. It goes on first, and the next look sees how long.
                if (back != null && back.Times > 0 && back.Left <= TimeSpan.Zero) { v.Now = back; v.Wait = TimeSpan.FromSeconds(30); return true; }
            }
            Func<PillPage, Running> own = p => { Running x = p.Of(kind); return x != null && back != null && Math.Abs(x.Times - strange) < .005 ? back : x; };
            // Only the pills of this kind.
            Press(only); Rest(400); page = top(); if (page == null) return true;
            List<PillRow> all = new List<PillRow>(); string before = null;
            for (int n = 0; n < 25; n++)
            {
                foreach (PillRow r in page.Rows.Where(p => p.Kind == kind))
                {
                    PillRow old = all.FirstOrDefault(o => o.Same(r));
                    // At the edge of the list a line has no clear picture yet.
                    if (old == null) all.Add(new PillRow { Kind = r.Kind, Times = r.Times, Adds = r.Adds, Count = r.Count, Icon = r.Icon }); else if (old.Icon == null) old.Icon = r.Icon;
                }
                string now = string.Join("|", page.Rows.Select(r => r.Times + " " + r.Adds + " " + r.Count + " " + (int)(r.At.Y * 200))); if (now == before) break; before = now;
                if (!hands.Turn(middle, -2)) throw new Back(); Rest(300); page = Page2(read, p => true); if (page == null) return true;
            }
            page = top(); if (page == null) return true; List<PillRow> sure = new List<PillRow>();
            for (int turns = 0; turns < 90; turns++)
            {
                Running now = own(page); if (now == null) return true; v.Now = now; Running rest = page.Of(Other(kind)); v.Other = rest == null ? v.Other : rest.Left > PillPlan.Full ? new Running() : rest; TimeSpan? wait = null;
                // The best one sets the end of the round, so its grade has to be sure before the plan counts with it.
                PillRow best = all.OrderBy(p => p.Times).LastOrDefault(p => p.Count > 0 && !p.Lower && !plan.Keeps(p)); bool ask = best != null && !sure.Any(p => p == best || p.Alike(best)) && (!plan.Resting || now.Times <= 0);
                PillRow next = ask ? best : plan.Next(now, all, out wait); v.Wait = wait; v.Rests = plan.Resting; v.Empty = next == null && !all.Any(p => p.Count > 0 && !p.Lower && !plan.Keeps(p)); v.Kept = next == null && wait == null && all.Any(p => p.Count > 0 && plan.Keeps(p));
                if (next == null || !ask && v.Took >= (plan.Wishes.Lower ? 2 * MostPills : MostPills)) { if (next != null) v.Wait = TimeSpan.FromMinutes(10); return true; }
                if (!next.Same(page.Chosen) || page.Grade == null || page.Grade == "?") { page = Choose(next, middle, read); if (page == null) { v.Now = null; return true; } }
                // Of a grade that nobody can read it takes nothing.
                if (page.Grade == "?") { all.Remove(next); plan.Unknown(); page = top(); if (page == null) { v.Now = null; return true; } continue; }
                // The small picture shows the grade too, so one look is enough for all with the same picture. What is taken is looked at once more below.
                bool supreme = page.Grade == "Supreme"; if (supreme && next.Lower) { next.Lower = false; continue; }
                if (!supreme && !next.Lower)
                {
                    bool odd = sure.Any(p => p.Alike(next)); List<PillRow> low = all.Where(p => p == next || !odd && p.Alike(next)).ToList();
                    // The weak ones are wanted only for the time below a Supreme one.
                    if (plan.Wishes.Lower) low.ForEach(p => p.Lower = true); else all.RemoveAll(low.Contains);
                    page = top(); if (page == null) { v.Now = null; return true; } continue;
                }
                if (supreme && !sure.Contains(next)) { sure.Add(next); if (ask) { page = top(); if (page == null) { v.Now = null; return true; } continue; } }
                // One more look, right before the press.
                page = top(); if (page == null) { v.Now = null; return true; }
                if (!next.Same(page.Chosen) || page.Grade == null || page.Grade == "?" || (page.Grade == "Supreme") == next.Lower || page.Take == null || page.Of(kind) == null) { v.Now = null; return true; }
                TimeSpan after = PillPlan.After(own(page), next), want = after - TimeSpan.FromSeconds(90); if (want > PillPlan.Full - TimeSpan.FromMinutes(3)) want = PillPlan.Full - TimeSpan.FromMinutes(3);
                int had = page.Chosen.Count, gone = 0; bool hides = back != null && next.Times < strange + .005; plan.Pressed(); Press(page.Take.Value); bool done = false;
                for (int n = 0; n < 6 && !done; n++) { Rest(400); page = Page2(read, p => p.Of(kind) != null); if (page == null) break;
                    if (!hides) { done = own(page).Times >= next.Times - .005 && own(page).Left >= want; continue; }
                    // It does not show among those that work, but there is one less in the pouch. The last one leaves the right page.
                    if (next.Same(page.Chosen)) { gone = 0; done = page.Chosen.Count == had - 1; } else done = had == 1 && (page.Chosen != null || ++gone > 1);
                }
                if (page == null) { v.Now = null; return true; }
                if (!done) { plan.Missed(); v.Now = own(page); v.Refused = true; return true; }
                if (hides) { TimeSpan sum = PillPlan.After(back, next); back = new Running { Times = Math.Max(back.Times, next.Times), Left = sum > PillPlan.Full ? PillPlan.Full : sum }; }
                plan.Took(); next.Count--; v.Taken.Add(next.Times);
            }
            return true;
        }
        /// <summary>The page as soon as it can be read, or null.</summary>
        PillPage Page2(Func<Bitmap, PillPage> read, Func<PillPage, bool> so)
        {
            for (int n = 0; n < 4; n++) { if (n > 0) Rest(300); using (Sight s = Glance()) { PillPage p = read(s.Game); if (p != null && so(p)) return p; } }
            return null;
        }
        /// <summary>A look without reading all words of the game.</summary>
        Sight Glance() { Bitmap b = hands.Look(); if (b == null) throw new Back(); return new Sight { Game = b, Words = new List<Word>() }; }

        /// <summary>Presses the line of this pill. Gives the page that shows it on the right, with its grade, or null.</summary>
        PillPage Choose(PillRow pill, PointF middle, Func<Bitmap, PillPage> read)
        {
            if (!hands.Turn(middle, 25)) throw new Back(); Rest(350);
            for (int n = 0; n < 25; n++)
            {
                PillPage page = Page2(read, p => true); if (page == null) return null; PillRow line = page.Rows.FirstOrDefault(r => r.Same(pill));
                if (line != null) { Press(line.At); return Page2(read, p => pill.Same(p.Chosen) && p.Grade != null && p.Grade != "?") ?? Page2(read, p => pill.Same(p.Chosen) && p.Grade != null); }
                if (!hands.Turn(middle, -2)) throw new Back(); Rest(300);
            }
            return null;
        }

        /// <summary>Closes what is still open on this way.</summary>
        void Leave() { Shut(Exit); }
        /// <summary>The button that closes the alchemy menu, the pouch, the inventory, the brewing screen or the menu, or null.</summary>
        static PointF? Exit(Sight s)
        {
            Fit f = Book.On(s); if (f != null) return f.At(s, 1487, 338); double one;
            // The X of the pouch stands to the right of its title, the one of the inventory on the tassel. How far, that is told by two things that are read: each window grows and shrinks in its own way.
            PointF? at = Recipes(s) == null ? null : Pair(s, "Medicine", "Pouch"); one = at == null ? 0 : (Recipes(s).Value.Y - at.Value.Y) * s.Game.Height / 691; if (at != null) return new PointF(at.Value.X + (float)(488 * one / s.Game.Width), at.Value.Y + (float)(8 * one / s.Game.Height));
            at = Alchemy(s); one = at == null ? 0 : (at.Value.X - .5) * s.Game.Width / 283; if (at != null) return new PointF(at.Value.X + (float)(184 * one / s.Game.Width), at.Value.Y - (float)(414 * one / s.Game.Height));
            at = Cauldron(s, "Leave"); if (at != null) return at;
            // The menu itself, when nothing in it opened.
            at = Middle(s); if (at != null) return at;
            // The inventory on another page than Alchemy. Its title tells how large it is, and a name of a page below it that this is no hexagon of the menu.
            Word title = s.Words.FirstOrDefault(w => w.Text == "Inventory" && Math.Abs(w.At.X + w.At.Width / 2.0 - s.Game.Width / 2.0) < .02 * s.Game.Width); if (title == null) return null;
            double center = s.Game.Height * 531 / 1040.0; one = (center - title.At.Y - title.At.Height / 2.0) / 260; if (one < .3 || one > 4) return null;
            return s.Words.Any(w => new[] { "Pills", "Essence", "Misc", "Rarity" }.Contains(w.Text) && Math.Abs(w.At.Y + w.At.Height / 2.0 - center + 186 * one) < 20 * one) ? s.At(s.Game.Width / 2.0 + 465 * one, center - 198 * one) : (PointF?)null;
        }

        static string Other(string kind) { return kind == "Qi" ? "Physique" : "Qi"; }
        /// <summary>Opens the list "Active Effects".</summary>
        bool Effects()
        {
            PointF? more = null; if (!Sure(s => Close(s) != null || (more = More(s.Game)) != null)) return false;
            if (more == null) return true;
            Press(more.Value); return Wait(s => Close(s) != null);
        }
        /// <summary>The last Switch pressed something, and the pill was not already so.</summary>
        bool turned;
        /// <summary>Lets this pill run, or pauses it. `pill`: "Refined Qi Pill", "Refined Body Pill" or "Fortune Pill". A press on its line does the opposite of what it does now, so the line is pressed only when it says the opposite of `run`. Before a pill runs again, the game asks. True when it did something and the list shows it.</summary>
        bool Switch(string pill, bool run)
        {
            turned = false; bool runs; PointF? line = Seek(pill, out runs); if (line == null) return false; if (runs == run) return run;
            Press(line.Value);
            if (run)
            {
                if (!Wait(s => { Panel(s); return Yes(s, pill) != null; })) return false;
                PointF? yes = null; if (!Sure(s => { Panel(s); return (yes = Yes(s, pill)) != null; })) return false;
                Press(yes.Value);
            }
            // The game sorts the list again then: what runs comes first. So the line may be out of sight.
            bool here = false; if (!Wait(s => { bool so; Panel(s); bool seen = Line(s, pill, out so) != null; here = seen && so == run; return here || !seen && Close(s) != null && Ask(s) == null; })) return false;
            return turned = here || Seek(pill, out runs) != null && runs == run;
        }
        /// <summary>Looks for the line of this pill, from the top of the list to its end. Null when it is not there.</summary>
        PointF? Seek(string pill, out bool runs)
        {
            runs = false; string before = null; int same = 0; PointF middle; if (!Center(out middle)) return null;
            if (!hands.Turn(middle, 20)) throw new Back();
            for (int n = 0; n < 24; n++)
            {
                bool list; string now; Rest(300); PointF? line; using (Sight s = See()) { Panel(s); line = Line(s, pill, out runs); list = Close(s) != null; now = string.Join(" ", s.Words.Where(w => w.At.Height > 0 && w.Text.All(char.IsLetter)).Select(w => w.Text)); }
                if (line != null) return line; if (!list) continue;
                // At the end of the list the same lines stand there again.
                same = now == before ? same + 1 : 0; before = now; if (same > 2) return null; if (!hands.Turn(middle, -1)) throw new Back();
            }
            return null;
        }
        /// <summary>The list and the question in front of it are full of small letters.</summary>
        void Panel(Sight s) { Point? t = s.Title; double one = s.One; if (t != null) Closer(s, one, t.Value.X - 220 * one, t.Value.Y + 40 * one, t.Value.X + 220 * one, t.Value.Y + 460 * one); }
        /// <summary>The middle of the line of this pill, or null. `runs`: it is not paused. A line of a refined pill that names the other kind too is left out.</summary>
        static PointF? Line(Sight s, string pill, out bool runs)
        {
            runs = false; PointF? close = Close(s); Point? title = s.Title; if (close == null || title == null || Ask(s) != null) return null; double one = s.One; string[] name = pill.Split(' ');
            foreach (Word a in s.Words.Where(w => w.Text == name[0]))
            {
                Word b = s.Words.FirstOrDefault(w => w.Text == name[1] && Math.Abs(w.At.Y - a.At.Y) < 8 * one && w.At.X >= a.At.Right - 2 && w.At.X - a.At.Right < 20 * one); if (b == null) continue;
                // Lines at the edges of the list fade, and a press there can miss.
                double y = a.At.Y + a.At.Height / 2.0; if (y < title.Value.Y + 60 * one || y > close.Value.Y * s.Game.Height - 75 * one) continue;
                if (name.Length > 2 && s.Words.Any(w => w.Text == (name[1] == "Qi" ? "Physique" : "Qi") && w.At.Y > a.At.Bottom && w.At.Y < a.At.Bottom + 28 * one && w.At.X > title.Value.X - 160 * one && w.At.X < title.Value.X + 130 * one)) continue;
                // On the right stands the time in black, or "Paused" in red.
                int red = 0, dark = 0; for (int v = (int)(y - 4 * one); v < y + 30 * one; v++) for (int u = (int)(title.Value.X + 130 * one); u < title.Value.X + 210 * one; u++)
                {
                    if (u < 0 || v < 0 || u >= s.Game.Width || v >= s.Game.Height) continue; Color c = s.Game.GetPixel(u, v); if (c.R > 100 && c.G < c.R * .65 && c.B < c.R * .65) red++; else if (c.R < 90 && c.G < 90 && c.B < 90) dark++;
                }
                double least = 30 * one * one; if (red > least && red > dark) return s.At(title.Value.X, y); if (dark > least && dark > red * 3) { runs = true; return s.At(title.Value.X, y); }
            }
            return null;
        }
        /// <summary>The place of a question such as "Resume Refined Qi Pill?", or null.</summary>
        static PointF? Ask(Sight s) { return Pair(s, "Resume", "Refined") ?? Pair(s, "Pause", "Refined") ?? Pair(s, "Resume", "Fortune") ?? Pair(s, "Pause", "Fortune"); }
        /// <summary>The button "Resume" below the question for this very pill, or null. It is the golden one to the right of the middle.</summary>
        static PointF? Yes(Sight s, string pill)
        {
            string[] name = pill.Split(' '); PointF? ask = Pair(s, "Resume", name[0]); Point? title = s.Title; if (ask == null || title == null || name.Length > 2 && Pair(s, name[0], name[1]) == null) return null;
            double one = s.One, y = ask.Value.Y * s.Game.Height; double sumX = 0, sumY = 0; int gold = 0;
            for (int v = (int)(y + 80 * one); v < y + 160 * one && v < s.Game.Height; v++) for (int u = (int)(title.Value.X + 5 * one); u < title.Value.X + 190 * one && u < s.Game.Width; u++)
            { Color c = s.Game.GetPixel(u, v); if (c.R > 110 && c.R > c.G * 1.3 && c.G > c.B * 1.3) { gold++; sumX += u; sumY += v; } }
            return gold < 2500 * one * one ? (PointF?)null : s.At(sumX / gold, sumY / gold);
        }
    }
}
