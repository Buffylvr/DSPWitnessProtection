using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using DSPWitnessProtection;

// Offline checks of the rename rules. No game code runs here.
// --report also applies the shipped default list to the game's English text files and prints every change.
internal static class Program
{
    private static int failures;

    private static int Main(string[] args)
    {
        ParsesLinesAndComments();
        LocalOverridesAndRemovesDefaults();
        WholeWordsOnly();
        LongestFirstAndNoChaining();
        UnchangedReturnsSameInstance();
        DefaultListCoversAllMatrices();
        PatchTargetsResolve();
        LanguageSections();
        ChineseDefaults();
        if (args.Contains("--report"))
        {
            Report(1033, args.Contains("--quiet"));
            foreach (int l in new[] { 2052, 1036, 1031, 1041, 1042, 3082, 1049 }) Report(l, args.Contains("--quiet") && l != int.Parse(Environment.GetEnvironmentVariable("SHOWLANG") ?? "0"));
        }
        Console.WriteLine(failures == 0 ? "ALL PASSED" : $"{failures} FAILED");
        return failures == 0 ? 0 : 1;
    }

    private static void Check(bool ok, string what)
    {
        if (!ok)
        {
            failures++;
            Console.WriteLine("FAIL: " + what);
        }
    }

    private static List<RenameRule> Rules(string text) => RenameRules.Merge(RenameRules.Parse(text, "t", null), null);

    private static void ParsesLinesAndComments()
    {
        var warnings = new List<string>();
        var r = RenameRules.Parse("# c\n\n  Iron Ingot =  Iron Bar \r\nno equals\n= x\nA=B=C\n", "t", warnings);
        Check(r.Count == 2, "parse count " + r.Count);
        Check(r[0].From == "Iron Ingot" && r[0].To == "Iron Bar", "trim");
        Check(r[1].From == "A" && r[1].To == "B=C", "first = splits");
        Check(warnings.Count == 2, "warnings " + warnings.Count);
    }

    private static void LocalOverridesAndRemovesDefaults()
    {
        var d = RenameRules.Parse("Energy Matrix = Red Candy\nGravity Matrix = Green Candy\n", "d", null);
        var l = RenameRules.Parse("Energy Matrix = Red Gem\nGravity Matrix =\nIron Ingot = Iron Bar\n", "l", null);
        var m = RenameRules.Merge(d, l);
        Check(m.Count == 2, "merge count " + m.Count);
        Check(m.Any(x => x.From == "Energy Matrix" && x.To == "Red Gem"), "local wins");
        Check(!m.Any(x => x.From == "Gravity Matrix"), "empty removes default");
        Check(m.Any(x => x.From == "Iron Ingot"), "local adds");
    }

    private static void WholeWordsOnly()
    {
        var r = Rules("Energy Matrix = Red Candy");
        Check(RenameRules.Apply("Energy Matrix", r) == "Red Candy", "exact");
        Check(RenameRules.Apply("the Energy Matrix, and", r) == "the Red Candy, and", "in sentence");
        Check(RenameRules.Apply("Energy Matrixes", r) == "Energy Matrixes", "not inside word (end)");
        Check(RenameRules.Apply("SuperEnergy Matrix", r) == "SuperEnergy Matrix", "not inside word (start)");
        Check(RenameRules.Apply("<color=#fff>Energy Matrix</color>", r) == "<color=#fff>Red Candy</color>", "rich text");
        Check(RenameRules.Apply("energy matrix", r) == "energy matrix", "case-sensitive");
    }

    private static void LongestFirstAndNoChaining()
    {
        var r = Rules("Matrix = Thing\nUniverse Matrix = White Candy\nWhite Candy = Nope");
        Check(RenameRules.Apply("Universe Matrix and Matrix", r) == "White Candy and Thing", "longest first, no chain: "
            + RenameRules.Apply("Universe Matrix and Matrix", r));
    }

    private static void UnchangedReturnsSameInstance()
    {
        var r = Rules("Energy Matrix = Red Candy");
        string s = "Iron Ingot";
        Check(ReferenceEquals(RenameRules.Apply(s, r), s), "same instance");
        var table = new[] { "Energy Matrix", "Iron", null, "" };
        Check(RenameRules.ApplyAll(table, r) == 1 && table[0] == "Red Candy", "ApplyAll");
    }

    private static string DefaultFile()
    {
        string dir = AppDomain.CurrentDomain.BaseDirectory;
        for (int i = 0; i < 6 && dir != null; i++, dir = Path.GetDirectoryName(dir))
        {
            string p = Path.Combine(dir, "Renames.default.txt");
            if (File.Exists(p))
            {
                return p;
            }
        }
        return null;
    }

    private static void DefaultListCoversAllMatrices()
    {
        string path = DefaultFile();
        Check(path != null, "Renames.default.txt found");
        if (path == null)
        {
            return;
        }
        var r = RenameRules.ForLanguage(RenameRules.Merge(RenameRules.Parse(File.ReadAllText(path), "default", null), null), 1033);
        string[] colours = { "Electromagnetic:Blue", "Energy:Red", "Structure:Yellow", "Information:Purple", "Gravity:Green", "Universe:White" };
        foreach (string c in colours)
        {
            string[] p = c.Split(':');
            Check(RenameRules.Apply(p[0] + " Matrix", r) == p[1] + " Candy", p[0] + " singular");
            Check(RenameRules.Apply(p[0] + " Matrices", r) == p[1] + " Candies", p[0] + " plural");
        }
        Check(RenameRules.Apply("Proliferator Mk.II and Proliferator Mk.III", r) == "Green Juice and Blue Juice", "Mk.II vs Mk.III");
        Check(RenameRules.Apply("You've built an Advanced Mining Machine.", r) == "You've built a Node Depleter 2000.", "article fix");
        Check(RenameRules.Apply("+{0} logistics bot flight speed", r) == "+{0} fidget spinner flight speed", "lowercase bot");
        Check(RenameRules.Apply("Dark Fog Lens", r) == "Purple Drop", "Dark Fog Lens");
        Check(RenameRules.Apply("Matrix Lab", r) == "Matrix Lab", "Matrix Lab untouched");
        Check(RenameRules.Apply("Dark Fog Matrix", r) == "Dark Fog Matrix", "Dark Fog Matrix untouched");
    }

    private static void PatchTargetsResolve()
    {
        var t = typeof(Localization);
        Check(t.GetMethod("LoadLanguage", BindingFlags.Public | BindingFlags.Static) != null, "Localization.LoadLanguage exists");
        Check(t.GetField("strings", BindingFlags.NonPublic | BindingFlags.Static)?.FieldType == typeof(string[][]), "Localization.strings is string[][]");
        Check(t.GetProperty("Languages") != null && t.GetMethod("NotifyLanguageChange") != null, "Languages / NotifyLanguageChange exist");
    }

    private static void LanguageSections()
    {
        var warnings = new List<string>();
        var p = RenameRules.Parse("A = B\n[zh-CN]\n甲 = 乙\n[xx]\nC = D\n[en]\nE = F\n", "t", warnings);
        Check(p.Count == 3, "sections count " + p.Count);
        Check(p[0].Lcid == 1033 && p[1].Lcid == 2052 && p[2].Lcid == 1033, "section lcids");
        Check(warnings.Count == 1, "unknown language warns");
        var d = RenameRules.Parse("Energy Matrix = Red Candy\n[zh]\n能量矩阵 = 红色糖果\n", "d", null);
        var l = RenameRules.Parse("[2052]\n能量矩阵 =\n", "l", null);
        var m = RenameRules.Merge(d, l);
        Check(RenameRules.ForLanguage(m, 1033).Count == 1 && RenameRules.ForLanguage(m, 2052).Count == 0, "local removes only the Chinese rule");
    }

    private static void ChineseDefaults()
    {
        var all = RenameRules.Merge(RenameRules.Parse(File.ReadAllText(DefaultFile()), "default", null), null);
        var zh = RenameRules.ForLanguage(all, 2052);
        Check(zh.Count == 14, "14 Chinese rules, got " + zh.Count);
        Check(RenameRules.Apply("生产电磁矩阵需要", zh) == "生产蓝色糖果需要", "Chinese matches inside a sentence");
        Check(RenameRules.Apply("黑雾引力透镜和引力透镜", zh) == "紫色水滴和绿色水滴", "longest Chinese first");
        Check(RenameRules.Apply("增产剂 Mk.II", zh) == "绿色果汁", "Chinese Mk.II");
        Check(RenameRules.Apply("增产剂 Mk.III", zh) == "蓝色果汁", "Chinese Mk.III");
        Check(RenameRules.Apply("Energy Matrix", zh) == "Energy Matrix", "Chinese rules leave English alone");
    }

    // Applies the default list to the game's text for one language (Locale/<lcid>/*.txt, UTF-16, "key\t#\tflags\tvalue").
    private static void Report(int lcid, bool quiet)
    {
        string dsp = Environment.GetEnvironmentVariable("DSPDir") ?? @"C:\Program Files (x86)\Steam\steamapps\common\Dyson Sphere Program";
        string dir = Path.Combine(dsp, "Locale", lcid.ToString());
        var r = RenameRules.ForLanguage(RenameRules.Merge(RenameRules.Parse(File.ReadAllText(DefaultFile()), "default", null), null), lcid);
        int total = 0, changed = 0;
        foreach (string file in Directory.GetFiles(dir, "*.txt").OrderBy(f => f))
        {
            foreach (string line in File.ReadAllLines(file, Encoding.Unicode))
            {
                string[] parts = line.Split(new[] { '\t' }, 4);
                if (parts.Length < 4)
                {
                    continue;
                }
                total++;
                string before = parts[3];
                string after = RenameRules.Apply(before, r);
                if (!ReferenceEquals(before, after))
                {
                    changed++;
                    if (!quiet) Console.WriteLine($"[{Path.GetFileName(file)}] {Short(before)}\n    -> {Short(after)}");
                }
            }
        }
        Console.WriteLine($"REPORT {lcid}: {changed} of {total} entries change ({r.Count} rules)");
    }

    private static string Short(string s) => s.Length > 150 ? s.Substring(0, 150) + "..." : s;
}
