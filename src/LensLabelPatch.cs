using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine.UI;

namespace DSPWitnessProtection
{
    /// <summary>
    /// The Ray Receiver window labels its lens slot with a fixed "Graviton Lens" caption, even when a Dark Fog Lens
    /// is inside. With the lenses renamed that reads as a mistake (a "Green Drop" label over a purple drop), so the
    /// caption shows the name of the lens actually in the slot, and goes back to the game's caption when it's empty.
    /// </summary>
    [HarmonyPatch]
    internal static class LensLabelPatch
    {
        // per window: the caption Text components whose key is a lens name
        private static readonly Dictionary<UIPowerGeneratorWindow, List<(Text text, string key)>> captions =
            new Dictionary<UIPowerGeneratorWindow, List<(Text, string)>>();
        private static HashSet<string> lensKeys;

        [HarmonyPostfix]
        [HarmonyPatch(typeof(UIPowerGeneratorWindow), "_OnUpdate")]
        public static void UIPowerGeneratorWindow_OnUpdate_Postfix(UIPowerGeneratorWindow __instance)
        {
            try
            {
                Relabel(__instance);
            }
            catch (System.Exception e)
            {
                Plugin.Log?.LogDebug("Lens caption: " + e.Message);
            }
        }

        private static void Relabel(UIPowerGeneratorWindow w)
        {
            if (w.powerSystem == null || w.generatorId <= 0 || w.generatorId >= w.powerSystem.genPool.Length)
            {
                return;
            }
            List<(Text text, string key)> list = Captions(w);
            if (list.Count == 0)
            {
                return;
            }
            PowerGeneratorComponent g = w.powerSystem.genPool[w.generatorId];
            // the same lens the window's slot shows
            int lensId = g.catalystCount > 0 ? g.catalystId : g.catalystPoint > 0 ? g.curCatalystId : 0;
            ItemProto lens = lensId > 0 ? LDB.items.Select(lensId) : null;
            foreach (var (text, key) in list)
            {
                if (text == null)
                {
                    continue;
                }
                string want = lens != null ? lens.name : key.Translate();
                if (text.text != want)
                {
                    text.text = want;
                }
            }
        }

        private static List<(Text, string)> Captions(UIPowerGeneratorWindow w)
        {
            if (captions.TryGetValue(w, out var list))
            {
                return list;
            }
            if (lensKeys == null)
            {
                lensKeys = new HashSet<string>(LDB.items.dataArray.Where(i => i != null && i.CatalystType > 0).Select(i => i.Name));
            }
            list = new List<(Text, string)>();
            foreach (Localizer loc in w.GetComponentsInChildren<Localizer>(true))
            {
                Text t = loc.GetComponent<Text>();
                if (t != null && loc.stringKey != null && lensKeys.Contains(loc.stringKey))
                {
                    list.Add((t, loc.stringKey));
                }
            }
            captions[w] = list;
            if (list.Count > 0)
            {
                Plugin.Log?.LogInfo($"Ray Receiver lens caption follows the lens in the slot ({list.Count} caption(s) found)");
            }
            return list;
        }
    }
}
