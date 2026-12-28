using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

/// <summary>What Discord said. Code 0: it could not be reached.</summary>
public class Answer
{
    public int Code;
    public string Text = "";
    /// <summary>With code 429: wait this many seconds.</summary>
    public double Wait;
    public bool Good { get { return Code >= 200 && Code < 300; } }
}

/// <summary>Counts pills and writes the messages. Nothing here ever says the link.</summary>
public static class Webhook
{
    const int Jade = 0x3CE2A4, Gold = 0xFFD262, MostNames = 10, MostLines = 20;
    static readonly Regex Link = new Regex(@"\Ahttps://(?:(?:ptb\.|canary\.)?discord\.com|discordapp\.com)/api/(?:v[0-9]+/)?webhooks/[0-9]+/[A-Za-z0-9_-]+\z");
    public static bool IsLink(string text) { return text.Length < 300 && Link.IsMatch(text); }

    /// <summary>910 becomes "x9.10".</summary>
    public static string Times(int n) { return n <= 0 ? "Not read" : "x" + n / 100 + "." + (n % 100).ToString("00"); }

    /// <summary>How many pills of each multiplier, the highest first, and the ones that were not read last.</summary>
    public static KeyValuePair<int, int>[] Tally(IEnumerable<Pill> pills)
    {
        return pills.GroupBy(p => Math.Max(0, p.Times)).OrderByDescending(g => g.Key).Select(g => new KeyValuePair<int, int>(g.Key, g.Count())).ToArray();
    }

    /// <summary>Text from the game may hold misread signs. Discord must not take them for its own.</summary>
    internal static string Clean(string s, int most)
    {
        s = Regex.Replace(Regex.Replace(s ?? "", @"[^\w .,:;'!?%+()/-]|_|(?<![0-9])/|/(?![0-9])", " "), @"\s+", " ").Trim();
        return s.Length > most ? s.Substring(0, most).Trim() + "..." : s;
    }
    /// <summary>A sentence for the log, without folders, the name of the Windows user and anything of a webhook link. `link`: the one that is used now, or "".</summary>
    public static string Safe(string s, string link)
    {
        const string Gone = "(hidden)"; const RegexOptions Any = RegexOptions.IgnoreCase;
        // The last part of the link is its password. It is hidden wherever it stands.
        string key = link.Substring(link.LastIndexOf('/') + 1); if (key.Length > 7) s = Regex.Replace(s, Regex.Escape(key), Gone, Any);
        s = Regex.Replace(s, @"[^\s'""]*(?:://|%3A%2F%2F|discord(?:app)?\.com|webhooks(?:/|%2F))[^\s'""]*", Gone, Any);
        // In quotes it is known where a folder ends. Without them it can have spaces, so the rest of the sentence goes.
        s = Regex.Replace(s, @"(['""])(?:[A-Z]:[\\/]|\\).*?\1", Gone, Any); s = Regex.Replace(s, @"[^\s'""]*(?:\b[A-Z]:/|\\).*", Gone, Any | RegexOptions.Singleline);
        string user = Environment.UserName; return user.Length < 3 ? s : Regex.Replace(s, Regex.Escape(user), Gone, Any);
    }
    static string NameOf(Pill p) { string s = Clean(p.Name, 60); return s == "" ? "Unknown Pill" : s; }
    static string About(Pill p)
    {
        string all = string.Join(", ", new[] { p.Times > 0 ? "" : "Multiplier not read", Clean(p.Grade, 40), p.Purity < 0 ? "" : p.Purity + "% pure", p.Lasts == "" ? "" : "lasts " + Clean(p.Lasts, 20) }.Where(s => s != ""));
        return all == "" ? "The details could not be read." : all;
    }
    static string Table(IEnumerable<Pill> pills)
    {
        KeyValuePair<int, int>[] all = Tally(pills); StringBuilder s = new StringBuilder("```\n");
        // One line more is no longer than the line that would stand for it.
        int show = all.Length > MostLines + 1 ? MostLines : all.Length;
        foreach (KeyValuePair<int, int> n in all.Take(show)) s.Append(Times(n.Key).PadRight(9)).Append(n.Value.ToString().PadLeft(4)).Append(n.Value == 1 ? " pill\n" : " pills\n");
        if (show < all.Length) s.Append("+" + (all.Length - show) + " more values, " + all.Skip(show).Sum(n => n.Value) + " pills\n");
        return s.Append("```").ToString();
    }
    internal static string Long(TimeSpan t) { return t.TotalMinutes < 1 ? "Under 1 min" : t.TotalHours < 1 ? (int)t.TotalMinutes + " min" : (int)t.TotalHours + " h " + t.Minutes.ToString("00") + " min"; }
    internal static object Field(string name, string value, bool inline) { return new Dictionary<string, object> { { "name", name }, { "value", value }, { "inline", inline } }; }

    /// <summary>The card of one run. `share`: Perfect rings, such as "77%". `why`: the reason when it stopped by itself, or "".</summary>
    public static string Card(IList<Pill> pills, string share, TimeSpan ran, bool done, string why)
    {
        Pill last = pills[pills.Count - 1];
        List<object> fields = new List<object>();
        List<IGrouping<string, Pill>> names = pills.GroupBy(p => NameOf(p)).OrderByDescending(g => g.Count()).ToList();
        int show = names.Count > MostNames + 1 ? MostNames : names.Count;
        foreach (IGrouping<string, Pill> g in names.Take(show)) fields.Add(Field(g.Key + " (" + g.Count() + ")", Table(g), false));
        if (show < names.Count) { Pill[] rest = names.Skip(show).SelectMany(g => g).ToArray(); fields.Add(Field("Other Pills (" + rest.Length + ")", Table(rest), false)); }
        fields.Add(Field("Perfect Rings", share, true));
        fields.Add(Field("Running Time", Long(ran), true));
        // A path could hold the name of the Windows user. A card needs no half sentence, so all of it goes.
        why = why.IndexOf('\\') >= 0 ? "" : Clean(why, 200);
        if (done && why != "") fields.Add(Field("Why It Stopped", why, false));
        return Body(new Dictionary<string, object> {
            { "title", (done ? "✅ Finished: " : "⚗️ Refining: ") + pills.Count + (pills.Count == 1 ? " Pill" : " Pills") + " Made" },
            { "description", "**Newest pill:** " + (last.Times > 0 ? Times(last.Times) + " " : "") + NameOf(last) + "\n" + About(last) }, { "color", done ? Gold : Jade }, { "fields", fields } });
    }
    /// <summary>`what`: such as "pill cards".</summary>
    public static string Test(string what = "pill cards") { return Body(new Dictionary<string, object> { { "title", "🔔 The Test Works" }, { "description", "The " + what + " of Dao Protector will come to this channel." }, { "color", Jade } }); }

    internal static string Body(object card)
    {
        return new JavaScriptSerializer().Serialize(new Dictionary<string, object> { { "allowed_mentions", new Dictionary<string, object> { { "parse", new string[0] } } }, { "embeds", new[] { card } } });
    }
    /// <summary>A new message also says who it is from. An edit cannot.</summary>
    public static string Named(string body) { return "{\"username\":\"Dao Protector\"," + body.Substring(1); }

    /// <summary>One value from the answer of Discord, or null.</summary>
    public static object Value(string json, string name)
    {
        try { Dictionary<string, object> d = new JavaScriptSerializer().DeserializeObject(json) as Dictionary<string, object>; object o; return d != null && d.TryGetValue(name, out o) ? o : null; }
        catch (Exception) { return null; }
    }

    /// <summary>What went wrong, in plain words.</summary>
    public static string Words(int code)
    {
        return code == 401 || code == 403 || code == 404 ? "Discord does not know this webhook link. Paste a new one." : code == 429 ? "Discord asks to wait a moment."
            : code == 0 || code >= 500 ? "Discord cannot be reached. Check your internet." : "Discord refused the message (" + code + ").";
    }

    /// <summary>Sends over the internet and waits for the answer. Never throws.</summary>
    public static Answer Send(string method, string url, string body)
    {
        try
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            HttpWebRequest r = (HttpWebRequest)WebRequest.Create(url);
            r.Method = method; r.UserAgent = "DaoProtector/1.0"; r.ContentType = "application/json"; r.Timeout = r.ReadWriteTimeout = 15000; r.AllowAutoRedirect = false; r.ServicePoint.Expect100Continue = false;
            byte[] data = Encoding.UTF8.GetBytes(body);
            using (Stream s = r.GetRequestStream()) s.Write(data, 0, data.Length);
            using (HttpWebResponse a = (HttpWebResponse)r.GetResponse()) return Read(a);
        }
        catch (WebException e)
        {
            HttpWebResponse a = e.Response as HttpWebResponse;
            if (a != null) try { using (a) return Read(a); } catch (Exception) { }
        }
        catch (Exception) { /* Such as a connection that is cut in the middle. */ }
        return new Answer();
    }
    static Answer Read(HttpWebResponse a)
    {
        Answer got = new Answer { Code = (int)a.StatusCode };
        using (StreamReader s = new StreamReader(a.GetResponseStream(), Encoding.UTF8)) got.Text = s.ReadToEnd();
        if (got.Code == 429)
        {
            object wait = Value(got.Text, "retry_after") ?? a.Headers["Retry-After"];
            double.TryParse(Convert.ToString(wait, System.Globalization.CultureInfo.InvariantCulture), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out got.Wait);
        }
        return got;
    }
}

/// <summary>Brings the cards to Discord on its own thread, one card for each run. Nobody ever waits for it, only Finish does, for a moment.</summary>
public class Courier
{
    class Run { public string Body, Id, Link; public bool Dirty, Done; public int Fails; }

    readonly Func<string, string, string, Answer> send;
    readonly object gate = new object();
    readonly List<Run> runs = new List<Run>();
    Run now = new Run();
    /// <summary>`dead`: Discord does not know this link, so it is not tried again.</summary>
    string link = "", dead, trouble = "";
    bool closing, sent;
    Thread thread;
    /// <summary>Makes all pauses shorter. Only for the test.</summary>
    internal double Pace = 1;

    /// <summary>`send`: method, address and message. The test has its own.</summary>
    public Courier(Func<string, string, string, Answer> send) { this.send = send; }

    /// <summary>What is wrong now, or "".</summary>
    public string Trouble { get { lock (gate) return trouble; } }
    /// <summary>The card of this run is in Discord.</summary>
    public bool Sent { get { lock (gate) return sent; } }
    public bool Busy { get { lock (gate) return Next() != null; } }

    /// <summary>"" sends nothing. A new link in the middle of a run gets a card at once.</summary>
    public string Link
    {
        set
        {
            lock (gate)
            {
                if (link == value) return;
                // What ended while nothing was sent stays unsent.
                if (link == "") runs.RemoveAll(r => r.Done);
                link = value; dead = null; trouble = ""; sent = false;
                if (now.Body != null && !now.Done) now.Dirty = true;
                Wake();
            }
        }
    }

    public void Begin()
    {
        lock (gate) { if (runs.Count > 5) runs.RemoveAt(0); now = new Run(); runs.Add(now); sent = false; }
    }

    /// <summary>The card looks like this now. Several of these in a short time become one message.</summary>
    public void Update(string body, bool done)
    {
        lock (gate)
        {
            now.Body = body; now.Done = done; now.Dirty = true; now.Fails = 0;
            if (done && link == "") runs.Remove(now);
            Wake();
        }
    }

    /// <summary>Sends what is left and waits for that, but not longer than this.</summary>
    public void Finish(int ms)
    {
        lock (gate) { closing = true; Monitor.PulseAll(gate); }
        if (thread != null) thread.Join(ms);
    }

    void Wake()
    {
        if (thread == null && Next() != null) { thread = new Thread(Work) { IsBackground = true, Name = "Discord", Priority = ThreadPriority.BelowNormal }; thread.Start(); }
        Monitor.PulseAll(gate);
    }
    Run Next() { return link == "" || link == dead ? null : runs.FirstOrDefault(r => r.Dirty); }

    void Work()
    {
        while (true)
        {
            Run r; string to, body;
            lock (gate)
            {
                while ((r = Next()) == null) { if (closing) return; Monitor.Wait(gate); }
                r.Dirty = false; to = link; body = r.Body;
                if (r.Link != to) { r.Id = null; r.Link = to; }
            }
            Answer a;
            try { a = r.Id == null ? send("POST", to + "?wait=true", Webhook.Named(body)) : send("PATCH", to + "/messages/" + r.Id, body); }
            catch (Exception) { a = new Answer(); }
            Pause(Take(r, a, to), a.Code != 429 && a.Good);
        }
    }

    /// <summary>Decides what comes after this answer. Gives the seconds to wait before the next message.</summary>
    double Take(Run r, Answer a, string to)
    {
        lock (gate)
        {
            if (a.Good)
            {
                if (r.Id == null) r.Id = Webhook.Value(a.Text, "id") as string;
                // Without its number the card can never be changed, and a new card for each pill would be a flood.
                if (r.Id == null || !Regex.IsMatch(r.Id, @"\A[0-9]+\z")) { runs.Remove(r); trouble = "Discord gave a strange answer, so this card stays as it is."; return 2; }
                trouble = ""; r.Fails = 0; if (r == now && to == link) sent = true;
                return 2;
            }
            if (a.Code == 404 && r.Id != null && !a.Text.Contains("10015")) { r.Id = null; r.Dirty = true; return 0; }   // Somebody deleted the card, so make a new one.
            if (to == link) trouble = Webhook.Words(a.Code);
            if (a.Code == 401 || a.Code == 403 || a.Code == 404) { if (to == link) dead = to; r.Dirty = true; return 0; }
            if (a.Code == 429) { r.Dirty = true; return Math.Min(3600, Math.Max(1, a.Wait + .1)); }
            if (a.Code != 0 && a.Code != 408 && a.Code < 500) return 2;
            // No internet, or trouble at Discord: a few times more, then with the next pill.
            int[] later = { 2, 5, 15, 30, 60 };
            if (r.Fails >= later.Length) return 2;
            r.Dirty = true;
            return later[r.Fails++];
        }
    }

    void Pause(double seconds, bool hurry)
    {
        lock (gate)
        {
            Stopwatch w = Stopwatch.StartNew(); double all = seconds * 1000 * Pace;
            while (w.ElapsedMilliseconds < all && !(hurry && closing)) Monitor.Wait(gate, Math.Max(1, (int)(all - w.ElapsedMilliseconds)));
        }
    }
}
