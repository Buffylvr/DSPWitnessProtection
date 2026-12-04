using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace DSPWitnessProtection
{
    [BepInPlugin(Guid, Name, Version)]
    [BepInProcess("DSPGAME.exe")]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "buffylvr.dsp.witnessprotection";
        public const string Name = "DSP Witness Protection";
        public const string Version = "1.0.2";

        internal const string DefaultFileName = "Renames.default.txt";
        internal const string LocalFileName = "DSPWitnessProtection.Renames.txt";

        internal static ManualLogSource Log;
        internal static List<RenameRule> Rules = new List<RenameRule>();

        private ConfigEntry<bool> useDefaults;
        private Harmony harmony;

        private void Awake()
        {
            Log = Logger;
            useDefaults = Config.Bind("General", "UseDefaultRenames", true,
                "Use the rename list that ships with the mod (" + DefaultFileName + " in the plugin folder). " +
                "Your own renames go in BepInEx/config/" + LocalFileName + " and win over the defaults either way.");

            LoadRules();

            harmony = new Harmony(Guid);
            harmony.PatchAll(typeof(LocalizationPatch));
            harmony.PatchAll(typeof(LensLabelPatch));

            // If the game loaded its text before this plugin, rename the table that's already in use.
            if (Localization.Loaded)
            {
                LocalizationPatch.ApplyTo(Localization.CurrentLanguageIndex);
                Localization.NotifyLanguageChange();
            }
        }

        private void OnDestroy()
        {
            harmony?.UnpatchSelf();
        }

        private void LoadRules()
        {
            var warnings = new List<string>();
            string pluginDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? Paths.PluginPath;
            string defaultPath = Path.Combine(pluginDir, DefaultFileName);
            string localPath = Path.Combine(Paths.ConfigPath, LocalFileName);

            List<RenameRule> defaults = null;
            if (useDefaults.Value)
            {
                string text = RenameRules.ReadFile(defaultPath);
                if (text == null)
                {
                    Log.LogWarning("Default rename list not found at " + defaultPath);
                }
                defaults = RenameRules.Parse(text, DefaultFileName, warnings);
            }

            if (!File.Exists(localPath))
            {
                try
                {
                    File.WriteAllText(localPath, LocalTemplate(defaults));
                }
                catch (Exception e)
                {
                    Log.LogWarning("Could not create " + localPath + ": " + e.Message);
                }
            }
            List<RenameRule> local = RenameRules.Parse(RenameRules.ReadFile(localPath), LocalFileName, warnings);

            foreach (string w in warnings)
            {
                Log.LogWarning(w);
            }
            Rules = RenameRules.Merge(defaults, local);
            Log.LogInfo($"{Rules.Count} rename rules active ({defaults?.Count ?? 0} default, {local.Count} local)");
        }

        private static string LocalTemplate(List<RenameRule> defaults)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("# DSP Witness Protection - your own renames. This file is yours: mod updates never overwrite it.");
            sb.AppendLine("#");
            sb.AppendLine("# One rename per line:   Old name = New name");
            sb.AppendLine("# Use the English names exactly as the game shows them (capitals matter).");
            sb.AppendLine("# A rename changes that text everywhere: items, recipes, tech tree, descriptions, stats, stations.");
            sb.AppendLine("# Add a separate line for plurals used in descriptions, e.g. Energy Matrices = Red Candies");
            sb.AppendLine("#");
            sb.AppendLine("# Your lines win over the mod's default list. To switch one default off, leave the right side empty:");
            sb.AppendLine("#   Energy Matrix =");
            sb.AppendLine("# To switch all defaults off, set UseDefaultRenames = false in " + Guid + ".cfg.");
            sb.AppendLine("#");
            sb.AppendLine("# Lines are English unless they come after a language line, e.g. [zh-CN] for Chinese:");
            sb.AppendLine("#   [zh-CN]");
            sb.AppendLine("#   铁块 = 铁条");
            sb.AppendLine("# Languages: [en] [zh-CN] [fr] [de] [ja] [ko] [es] [ru]. [en] switches back to English.");
            sb.AppendLine("# Changes apply the next time the game starts.");
            if (defaults != null && defaults.Count > 0)
            {
                sb.AppendLine("#");
                sb.AppendLine("# The mod's default list (for reference):");
                int lcid = RenameRules.EnglishLcid;
                foreach (var r in defaults)
                {
                    if (r.Lcid != lcid)
                    {
                        lcid = r.Lcid;
                        sb.AppendLine("#   [" + lcid + "]");
                    }
                    sb.AppendLine("#   " + r.From + " = " + r.To);
                }
            }
            sb.AppendLine();
            return sb.ToString();
        }
    }

    /// <summary>
    /// Every display name in the game (items, recipes, techs, descriptions, UI) is looked up in Localization's string
    /// table. Renaming the English entries there renames the text on every screen.
    /// </summary>
    [HarmonyPatch]
    internal static class LocalizationPatch
    {
        private static readonly FieldInfo StringsField = AccessTools.Field(typeof(Localization), "strings");
        private static readonly HashSet<object> Patched = new HashSet<object>(); // tables already renamed (by reference)

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Localization), nameof(Localization.LoadLanguage))]
        private static void LoadLanguagePostfix(int index, bool __result)
        {
            if (__result)
            {
                ApplyTo(index);
            }
        }

        internal static void ApplyTo(int index)
        {
            try
            {
                var languages = Localization.Languages;
                if (languages == null || (uint)index >= languages.Length)
                {
                    return;
                }
                List<RenameRule> rules = RenameRules.ForLanguage(Plugin.Rules, languages[index].lcId);
                if (rules.Count == 0)
                {
                    return;
                }
                var tables = StringsField?.GetValue(null) as string[][];
                string[] table = tables != null && (uint)index < tables.Length ? tables[index] : null;
                if (table == null || Patched.Contains(table))
                {
                    return;
                }
                Patched.Add(table);
                int changed = RenameRules.ApplyAll(table, rules);
                Plugin.Log.LogInfo($"Renamed text in {changed} entries for {languages[index].name} ({languages[index].lcId})");
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Rename failed: " + e);
            }
        }
    }
}
