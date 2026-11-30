using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using ItemRenamer;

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
        if (args.Contains("--report"))
        {
            Report();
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
        var r = RenameRules.Merge(RenameRules.Parse(File.ReadAllText(path), "default", null), null);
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

    // Applies the default list to the game's English text (Locale/1033/*.txt, UTF-16, "key\t#\tflags\tvalue").
    private static void Report()
    {
        string dsp = Environment.GetEnvironmentVariable("DSPDir") ?? @"C:\Program Files (x86)\Steam\steamapps\common\Dyson Sphere Program";
        string dir = Path.Combine(dsp, "Locale", "1033");
        var r = RenameRules.Merge(RenameRules.Parse(File.ReadAllText(DefaultFile()), "default", null), null);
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
                    Console.WriteLine($"[{Path.GetFileName(file)}] {Short(before)}\n    -> {Short(after)}");
                }
            }
        }
        Console.WriteLine($"REPORT: {changed} of {total} English entries change");
    }

    private static string Short(string s) => s.Length > 150 ? s.Substring(0, 150) + "..." : s;
}
