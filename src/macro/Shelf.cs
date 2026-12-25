using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Macros
{
    /// <summary>The folder with the saved macros: one text file for each, named like the macro.</summary>
    public class Shelf
    {
        class Entry { public string Name, Path; public long Size; public DateTime Time; public MacroInfo Info; }

        const int NameMost = 40;
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int StrCmpLogicalW(string a, string b);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct FileJob { public IntPtr Window; public uint What; public string From, To; public ushort Flags; public bool Aborted; public IntPtr Names; public string Title; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHFileOperation(ref FileJob job);

        readonly string folder; readonly object gate = new object();
        List<Entry> entries = new List<Entry>();
        volatile MacroInfo[] all = new MacroInfo[0];
        int looked, looking;
        /// <summary>Puts a file into the Recycle Bin. The tests put a pretend one here.</summary>
        public Func<string, bool> ToBin = Bin;

        public Shelf(string folder) { this.folder = Path.GetFullPath(folder); Look(); }

        /// <summary>Returns at once. Files that the user put into the folder appear a moment later.</summary>
        public MacroInfo[] All
        {
            get
            {
                if (unchecked(Environment.TickCount - looked) > 2000 && Interlocked.Exchange(ref looking, 1) == 0)
                    ThreadPool.QueueUserWorkItem(x => { try { Look(); } catch (Exception) { } finally { looking = 0; } });      // the next look tries again
                return all;
            }
        }

        void Look()
        {
            lock (gate)
            {
                List<Entry> found = new List<Entry>(); List<MacroInfo> good = new List<MacroInfo>();
                try
                {
                    if (Directory.Exists(folder))
                        foreach (FileInfo f in new DirectoryInfo(folder).GetFiles("*.txt"))
                        {
                            if (!string.Equals(f.Extension, ".txt", StringComparison.OrdinalIgnoreCase)) continue;
                            Entry e = entries.Find(o => o.Path == f.FullName && o.Size == f.Length && o.Time == f.LastWriteTimeUtc);
                            if (e == null)
                            {
                                e = new Entry { Name = Path.GetFileNameWithoutExtension(f.Name), Path = f.FullName, Size = f.Length, Time = f.LastWriteTimeUtc };
                                Track t;
                                if (Read(e, out t) == null) e.Info = new MacroInfo { Name = e.Name, Milliseconds = t.Length, Inputs = t.Inputs };
                            }
                            found.Add(e);
                        }
                }
                catch (Exception x) { if (!Files(x)) throw; }
                found.Sort((a, b) => StrCmpLogicalW(a.Name, b.Name));
                foreach (Entry e in found) if (e.Info != null) good.Add(e.Info);
                entries = found; all = good.ToArray(); looked = Environment.TickCount;
            }
        }
        /// <summary>What can go wrong with files. Everything else is a mistake in this program.</summary>
        static bool Files(Exception e) { return e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException; }

        /// <summary>Null, or why it cannot be read. A bad file is asked again the next time, because it may only be open elsewhere.</summary>
        static string Read(Entry e, out Track t)
        {
            t = null;
            try { t = Track.Read(e.Path); return null; }
            catch (FormatException x) { return x.Message; }
            catch (Exception x) { if (!Files(x)) throw; e.Size = -1; return "\"" + e.Name + "\" cannot be opened right now."; }
        }
        /// <summary>By the names that really are in the folder, so a name can never lead to another place.</summary>
        Entry Find(string name) { Look(); return entries.Find(e => string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase)); }
        const string None = "There is no macro with this name.";

        /// <summary>Null, or why not.</summary>
        public string Load(string name, out Track t, out string real)
        {
            lock (gate)
            {
                Entry e = Find(name);
                t = null; real = e == null ? "" : e.Name;
                return e == null ? None : Read(e, out t);
            }
        }

        /// <summary>A new name each time, because an antivirus program may still hold the last one.</summary>
        string Temp() { return Path.Combine(folder, "~new macro " + Guid.NewGuid().ToString("N") + ".tmp"); }
        const string CannotWrite = "The app cannot write into its folder \"macros\". Put the app into a folder of your own, such as Documents.";
        /// <summary>Null when a file can be saved. Asked before a recording, so that no work is lost.</summary>
        public string Ready()
        {
            lock (gate)
                try { string temp = Temp(); Directory.CreateDirectory(folder); File.WriteAllText(temp, "x"); File.Delete(temp); return null; }
                catch (Exception e) { if (!Files(e)) throw; return CannotWrite; }
        }

        /// <summary>Saves under the first free name. Null, or why not. Trouble that lasts less than half a second is waited out.</summary>
        public string Save(Track t, out string name)
        {
            for (int n = 1; ; n++, Thread.Sleep(100))
            {
                if (Write(t, out name)) return null;
                if (n == 5) return "The recording is not saved yet. Is the disk full, or the folder \"macros\" gone? The app tries again when you record and when it closes.";
            }
        }
        bool Write(Track t, out string name)
        {
            string temp = Temp();
            lock (gate)
                try
                {
                    Directory.CreateDirectory(folder);
                    // Written completely before it gets its name, so half a macro never appears.
                    using (FileStream f = File.Create(temp)) using (StreamWriter w = new StreamWriter(f, new UTF8Encoding(false))) { t.Write(w); w.Flush(); f.Flush(true); }
                    int n = 1;
                    while (File.Exists(PathOf("Macro " + n)) || Directory.Exists(PathOf("Macro " + n))) n++;
                    File.Move(temp, PathOf("Macro " + n));               // never replaces a file
                    name = "Macro " + n;
                    Look();
                    return true;
                }
                catch (Exception e)
                {
                    if (!Files(e)) throw;
                    try { File.Delete(temp); } catch (Exception x) { if (!Files(x)) throw; }
                    name = ""; return false;
                }
        }
        string PathOf(string name) { return Path.Combine(folder, name + ".txt"); }

        /// <summary>Null, or why not. real: the name after the cleaning.</summary>
        public string Rename(string from, string to, out string real)
        {
            real = Clean(to);
            if (real == "") return "Type a name with letters or numbers.";
            if (Reserved(real)) return "Windows keeps the name \"" + real + "\" for itself. Choose another one.";
            lock (gate)
            {
                Entry e = Find(from);
                if (e == null) return None;
                if (e.Name == real) return null;
                bool same = string.Equals(e.Name, real, StringComparison.OrdinalIgnoreCase);      // only large and small letters
                if (!same && (File.Exists(PathOf(real)) || Directory.Exists(PathOf(real)))) return "There is already a file named \"" + real + "\".";
                try { File.Move(e.Path, PathOf(real)); }
                catch (Exception x) { if (!Files(x)) throw; return "\"" + e.Name + "\" could not be renamed. Is it open in another program?"; }
                Look();
                return null;
            }
        }
        public string Delete(string name)
        {
            Entry e;
            lock (gate) e = Find(name);
            if (e == null) return None;
            bool ok = ToBin(e.Path);                     // may ask the user something, so nothing else waits for it
            Look();
            return ok ? null : "\"" + e.Name + "\" was not deleted. Is it open in another program?";
        }

        static string Clean(string s)
        {
            StringBuilder b = new StringBuilder(); char[] bad = Path.GetInvalidFileNameChars();
            foreach (char c in s ?? "")
            {
                UnicodeCategory k = char.GetUnicodeCategory(c);
                if (char.IsWhiteSpace(c)) { if (b.Length > 0 && b[b.Length - 1] != ' ') b.Append(' '); }
                // Format: signs that nobody sees, which can turn the direction of the letters around.
                else if (Array.IndexOf(bad, c) < 0 && k != UnicodeCategory.Control && k != UnicodeCategory.Format && k != UnicodeCategory.Surrogate) b.Append(c);
            }
            string name = b.ToString().Trim(' ', '.');
            return name.Length <= NameMost ? name : name.Substring(0, NameMost).TrimEnd(' ', '.');
        }
        /// <summary>Names of devices from the days of DOS. They count with any ending, too.</summary>
        static bool Reserved(string name)
        {
            string s = name.Split('.')[0].Trim().ToUpperInvariant();
            return Array.IndexOf(new[] { "CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$", "CLOCK$" }, s) >= 0
                || s.Length == 4 && (s.StartsWith("COM", StringComparison.Ordinal) || s.StartsWith("LPT", StringComparison.Ordinal)) && "0123456789\u00b9\u00b2\u00b3".IndexOf(s[3]) >= 0;
        }

        /// <summary>The real Recycle Bin.</summary>
        public static bool Bin(string path)
        {
            if (!File.Exists(path)) return false;
            // 3: delete. 0x40: into the bin. 0x4000: ask first where there is no bin, such as on a USB stick. The rest: no other questions and windows. The list of files ends with an empty one.
            FileJob job = new FileJob { What = 3, From = path + "\0", Flags = 0x4000 | 0x40 | 0x10 | 4 | 0x400 };
            return SHFileOperation(ref job) == 0 && !job.Aborted && !File.Exists(path);
        }
    }
}
