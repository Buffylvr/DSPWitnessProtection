using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ItemRenamer
{
    /// <summary>One "Old text = New text" rule.</summary>
    internal sealed class RenameRule
    {
        public string From;
        public string To;
        public string Source; // file and line, for the log
    }

    /// <summary>
    /// Parses rename files and applies the rules to game text. No game code is used here, so it can be tested offline.
    ///
    /// File format (UTF-8, one rule per line):
    ///   # comment
    ///   Old text = New text
    ///   Old text =            (empty right side: removes a default rule of that name)
    ///
    /// Matching is case-sensitive and whole-phrase: "Energy Matrix" matches in "the Energy Matrix," but not in
    /// "Energy Matrixes". Longer phrases win, and each piece of text is replaced once (A=B and B=C never chain).
    /// </summary>
    internal static class RenameRules
    {
        public static List<RenameRule> Parse(string text, string sourceName, List<string> warnings)
        {
            var rules = new List<RenameRule>();
            if (text == null)
            {
                return rules;
            }
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line[0] == '#')
                {
                    continue;
                }
                int eq = line.IndexOf('=');
                if (eq < 0)
                {
                    warnings?.Add($"{sourceName} line {i + 1}: no '=' in \"{line}\", skipped");
                    continue;
                }
                string from = line.Substring(0, eq).Trim();
                string to = line.Substring(eq + 1).Trim();
                if (from.Length == 0)
                {
                    warnings?.Add($"{sourceName} line {i + 1}: nothing before '=', skipped");
                    continue;
                }
                rules.Add(new RenameRule { From = from, To = to, Source = $"{sourceName} line {i + 1}" });
            }
            return rules;
        }

        /// <summary>
        /// Default rules, then local rules on top. A local rule replaces the default with the same old text; a local
        /// rule with an empty new text removes it. Returns the active rules, longest old text first.
        /// </summary>
        public static List<RenameRule> Merge(IEnumerable<RenameRule> defaults, IEnumerable<RenameRule> local)
        {
            var byFrom = new Dictionary<string, RenameRule>(StringComparer.Ordinal);
            var order = new List<string>();
            void Add(RenameRule r)
            {
                if (!byFrom.ContainsKey(r.From))
                {
                    order.Add(r.From);
                }
                byFrom[r.From] = r;
            }
            if (defaults != null)
            {
                foreach (var r in defaults)
                {
                    Add(r);
                }
            }
            if (local != null)
            {
                foreach (var r in local)
                {
                    Add(r);
                }
            }
            var result = new List<RenameRule>();
            foreach (string from in order)
            {
                RenameRule r = byFrom[from];
                if (r.To.Length > 0 && r.To != r.From)
                {
                    result.Add(r);
                }
            }
            result.Sort((a, b) => b.From.Length.CompareTo(a.From.Length)); // stable enough: equal lengths can't overlap at one spot
            return result;
        }

        private static bool IsWordChar(char c) => char.IsLetterOrDigit(c);

        /// <summary>Applies the rules to one string. Returns the same instance when nothing matched.</summary>
        public static string Apply(string s, List<RenameRule> rules)
        {
            if (string.IsNullOrEmpty(s) || rules == null || rules.Count == 0)
            {
                return s;
            }
            bool any = false;
            foreach (var r in rules)
            {
                if (s.IndexOf(r.From, StringComparison.Ordinal) >= 0)
                {
                    any = true;
                    break;
                }
            }
            if (!any)
            {
                return s;
            }
            StringBuilder sb = null;
            int copied = 0;
            int i = 0;
            while (i < s.Length)
            {
                RenameRule hit = null;
                if (i == 0 || !IsWordChar(s[i - 1]) || !IsWordChar(s[i]))
                {
                    foreach (var r in rules)
                    {
                        int n = r.From.Length;
                        if (i + n <= s.Length
                            && string.CompareOrdinal(s, i, r.From, 0, n) == 0
                            && (i + n == s.Length || !IsWordChar(s[i + n]) || !IsWordChar(r.From[n - 1])))
                        {
                            hit = r;
                            break;
                        }
                    }
                }
                if (hit == null)
                {
                    i++;
                    continue;
                }
                sb ??= new StringBuilder(s.Length + 16);
                sb.Append(s, copied, i - copied).Append(hit.To);
                i += hit.From.Length;
                copied = i;
            }
            if (sb == null)
            {
                return s;
            }
            sb.Append(s, copied, s.Length - copied);
            return sb.ToString();
        }

        /// <summary>Applies the rules to every entry of a string table in place. Returns how many entries changed.</summary>
        public static int ApplyAll(string[] table, List<RenameRule> rules)
        {
            if (table == null)
            {
                return 0;
            }
            int changed = 0;
            for (int i = 0; i < table.Length; i++)
            {
                string after = Apply(table[i], rules);
                if (!ReferenceEquals(after, table[i]))
                {
                    table[i] = after;
                    changed++;
                }
            }
            return changed;
        }

        public static string ReadFile(string path)
        {
            return File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : null;
        }
    }
}
