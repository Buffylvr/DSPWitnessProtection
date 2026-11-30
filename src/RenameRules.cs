using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace DSPWitnessProtection
{
    /// <summary>One "Old text = New text" rule.</summary>
    internal sealed class RenameRule
    {
        public string From;
        public string To;
        public string Source; // file and line, for the log
        public int Lcid = RenameRules.EnglishLcid; // game language the rule applies to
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
            int lcid = EnglishLcid;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line[0] == '#')
                {
                    continue;
                }
                if (line[0] == '[' && line[line.Length - 1] == ']')
                {
                    int? parsed = ParseLanguage(line.Substring(1, line.Length - 2));
                    if (parsed == null)
                    {
                        warnings?.Add($"{sourceName} line {i + 1}: unknown language {line}; its renames are skipped until the next [language] line");
                        lcid = -1;
                    }
                    else
                    {
                        lcid = parsed.Value;
                    }
                    continue;
                }
                if (lcid < 0)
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
                rules.Add(new RenameRule { From = from, To = to, Source = $"{sourceName} line {i + 1}", Lcid = lcid });
            }
            return rules;
        }

        public const int EnglishLcid = 1033;

        private static readonly Dictionary<string, int> LanguageTags = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "en", 1033 }, { "en-US", 1033 }, { "English", 1033 },
            { "zh", 2052 }, { "zh-CN", 2052 }, { "Chinese", 2052 },
            { "fr", 1036 }, { "fr-FR", 1036 }, { "de", 1031 }, { "de-DE", 1031 },
            { "ja", 1041 }, { "ja-JP", 1041 }, { "ko", 1042 }, { "ko-KR", 1042 },
            { "es", 3082 }, { "es-ES", 3082 }, { "ru", 1049 }, { "ru-RU", 1049 },
        };

        /// <summary>"[zh-CN]", "[zh]", "[2052]"... -> the game's language id (LCID).</summary>
        public static int? ParseLanguage(string tag)
        {
            tag = tag.Trim();
            if (LanguageTags.TryGetValue(tag, out int lcid))
            {
                return lcid;
            }
            return int.TryParse(tag, out lcid) && lcid > 0 ? lcid : (int?)null;
        }

        /// <summary>The active rules for one game language.</summary>
        public static List<RenameRule> ForLanguage(List<RenameRule> rules, int lcid)
        {
            return rules?.FindAll(r => r.Lcid == lcid) ?? new List<RenameRule>();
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
                string key = r.Lcid + "\u0001" + r.From;
                if (!byFrom.ContainsKey(key))
                {
                    order.Add(key);
                }
                byFrom[key] = r;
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

        // Letters and digits join words, except CJK/kana/hangul ("other letters"): those languages don't use
        // spaces, so a Chinese name must match inside a sentence.
        private static bool IsWordChar(char c) =>
            char.IsLetterOrDigit(c) && char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.OtherLetter;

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
