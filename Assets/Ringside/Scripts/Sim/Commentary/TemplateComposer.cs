using System;
using System.Collections.Generic;
using System.Text;

namespace Ringside.Sim.Commentary
{
    /// <summary>
    /// Procedural composition engine shared by match commentary, news feed and flavor events.
    /// Templates contain {slot} placeholders. A slot value may itself be a list of variants
    /// (SetVariants) so the same template never reads identically twice.
    /// No-repeat-recently: a template is not reused until Balance.CommentaryNoRepeatWindow other
    /// templates of that key have been used (or the pool is exhausted).
    /// Unknown slots render as empty and collapse surrounding whitespace, so templates can carry
    /// optional slots like {traitLine} or {formerChampionLine}.
    /// Deterministic: seeded System.Random.
    /// </summary>
    public sealed class TemplateComposer
    {
        readonly Dictionary<string, List<string>> _templates = new Dictionary<string, List<string>>();
        readonly Dictionary<string, List<int>> _recent = new Dictionary<string, List<int>>();
        readonly Dictionary<string, string[]> _variants = new Dictionary<string, string[]>();
        readonly Dictionary<string, int> _lastVariant = new Dictionary<string, int>();
        readonly Random _rng;

        /// <summary>Optional no-repeat memory that outlives this composer ("key#index", oldest first). The career keeps it
        /// in the save: its text banks are rebuilt every week, so their own memory would be lost.</summary>
        public List<string> History;

        /// <summary>The booth's memory: every line keeps one place in History (its last use) and is never forgotten, and lines never said go first.</summary>
        public bool RemembersAll;

        /// <summary>Share (0..1) of each pool's reserve lines that may be used. The match booth opens them over a career.</summary>
        public double Opened = 1;
        readonly Dictionary<string, int> _reserved = new Dictionary<string, int>();

        public TemplateComposer(int seed = 12345) { _rng = new Random(seed); }

        public void Register(string key, params string[] templates)
        {
            if (!_templates.TryGetValue(key, out var list)) _templates[key] = list = new List<string>();
            list.AddRange(templates);
        }

        /// <summary>Lines at the end of a pool that open bit by bit (see <see cref="Opened"/>). Register the pool's first lines before.</summary>
        public void Reserve(string key, params string[] templates)
        {
            Register(key, templates);
            _reserved.TryGetValue(key, out int n);
            _reserved[key] = n + templates.Length;
        }

        /// <summary>How many lines of the pool are open now.</summary>
        public int OpenCount(string key)
        {
            int all = Count(key);
            if (!_reserved.TryGetValue(key, out int held)) return all;
            return all - held + (int)(held * Math.Max(0, Math.Min(1, Opened)));
        }

        public bool Has(string key) => _templates.ContainsKey(key);
        public int Count(string key) => _templates.TryGetValue(key, out var l) ? l.Count : 0;
        public IEnumerable<string> Keys => _templates.Keys;

        /// <summary>Global slot variants, e.g. crowdNoun = ["crowd","fans","faithful"]. Per-call slots override these.</summary>
        public void SetVariants(string slot, params string[] values) => _variants[slot] = values;

        /// <summary>Set by the caller for one line: templates that may be used right now (null = all). Ignored if it would leave nothing.</summary>
        public Func<string, bool> Allowed;

        /// <summary>The open lines of a pool that are allowed right now.</summary>
        List<int> OpenLines(string key, List<string> list)
        {
            int open = OpenCount(key);
            var lines = new List<int>();
            if (Allowed != null) for (int i = 0; i < open; i++) if (Allowed(list[i])) lines.Add(i);
            if (lines.Count == 0) for (int i = 0; i < open; i++) lines.Add(i);
            return lines;
        }

        public string Compose(string key, IDictionary<string, string> slots = null)
        {
            if (!_templates.TryGetValue(key, out var list) || list.Count == 0) return "";
            if (History != null) return Fill(list[PickFromHistory(key, OpenLines(key, list))], slots);
            if (!_recent.TryGetValue(key, out var recent)) _recent[key] = recent = new List<int>();
            var open = OpenLines(key, list);
            int window = Math.Min(Balance.CommentaryNoRepeatWindow, open.Count - 1);
            var candidates = new List<int>();
            foreach (int i in open) if (!recent.Contains(i)) candidates.Add(i);
            if (candidates.Count == 0) { recent.Clear(); candidates.AddRange(open); }
            int pick = candidates[_rng.Next(candidates.Count)];
            recent.Add(pick);
            while (recent.Count > window) recent.RemoveAt(0);
            return Fill(list[pick], slots);
        }

        /// <summary>Skips the lines of this key used most recently (two thirds of the pool).</summary>
        int PickFromHistory(string key, List<int> open)
        {
            string prefix = key + "#";
            var used = new List<int>();
            int window = open.Count * 2 / 3;
            for (int i = History.Count - 1; i >= 0 && used.Count < window; i--)
                if (History[i].StartsWith(prefix, StringComparison.Ordinal) && int.TryParse(History[i].Substring(prefix.Length), out int n) && open.Contains(n)) used.Add(n);
            var candidates = new List<int>();
            foreach (int i in open) if (!used.Contains(i)) candidates.Add(i);
            if (RemembersAll && _rng.NextDouble() < Balance.CommentaryUnheardFirst)
            {
                var fresh = candidates.FindAll(i => !History.Contains(prefix + i));
                if (fresh.Count > 0) candidates = fresh;
            }
            int pick = candidates[_rng.Next(candidates.Count)];
            if (RemembersAll) { History.Remove(prefix + pick); History.Add(prefix + pick); return pick; }
            History.Add(prefix + pick);
            if (History.Count > Balance.TextHistorySize) History.RemoveRange(0, History.Count - Balance.TextHistorySize);
            return pick;
        }

        public string Fill(string template, IDictionary<string, string> slots)
        {
            var sb = new StringBuilder(template.Length + 32);
            int i = 0;
            while (i < template.Length)
            {
                char c = template[i];
                if (c == '{')
                {
                    int end = template.IndexOf('}', i + 1);
                    if (end > i)
                    {
                        string name = template.Substring(i + 1, end - i - 1);
                        sb.Append(Resolve(name, slots));
                        i = end + 1;
                        continue;
                    }
                }
                sb.Append(c);
                i++;
            }
            return Tidy(sb.ToString());
        }

        string Resolve(string name, IDictionary<string, string> slots)
        {
            if (slots != null && slots.TryGetValue(name, out var v) && v != null)
                return v.IndexOf('|') >= 0 ? PickVariant(name, v.Split('|')) : v;
            // {belt}: the title's name without its noun, so "{belt} champion" never reads "Championship champion".
            if (name == "belt" && slots != null && slots.TryGetValue("title", out var t) && t != null)
            {
                foreach (var tail in new[] { " Championships", " Championship", " Titles", " Title", " Belt" })
                    if (t.EndsWith(tail, StringComparison.Ordinal)) return t.Substring(0, t.Length - tail.Length);
                return t;
            }
            if (_variants.TryGetValue(name, out var arr) && arr.Length > 0) return PickVariant(name, arr);
            return "";
        }

        string PickVariant(string slot, string[] arr)
        {
            if (arr.Length == 1) return arr[0];
            _lastVariant.TryGetValue(slot, out int last);
            int idx = _rng.Next(arr.Length - 1);
            if (idx >= last) idx++; // never the same variant twice in a row
            _lastVariant[slot] = idx;
            return arr[idx];
        }

        static string Tidy(string s)
        {
            var sb = new StringBuilder(s.Length);
            bool space = false;
            foreach (char ch in s)
            {
                if (ch == ' ') { if (!space && sb.Length > 0) sb.Append(' '); space = true; continue; }
                if ((ch == '!' || ch == '.' || ch == ',' || ch == '?') && sb.Length > 0 && sb[sb.Length - 1] == ' ') sb.Length--;
                sb.Append(ch); space = false;
            }
            return sb.ToString().Trim();
        }
    }
}
