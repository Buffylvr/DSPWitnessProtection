# DSP Witness Protection

Gives your items new identities. Renames things in Dyson Sphere Program **everywhere they appear**: item and recipe pickers in assemblers, the tech tree, ILS and storage slots, tooltips, descriptions, statistics, the dashboard, milestones and achievements.

![White Candy tooltip in game](https://raw.githubusercontent.com/Buffylvr/DSPWitnessProtection/main/docs/screenshots/white-candy-tooltip.png)

It works by renaming the game's own text, so every screen picks up the new name without being patched one by one.

## Default renames

The mod ships with a default list. Right now it renames:

| Game name | Renamed to |
|---|---|
| Electromagnetic Matrix | Blue Candy |
| Energy Matrix | Red Candy |
| Structure Matrix | Yellow Candy |
| Information Matrix | Purple Candy |
| Gravity Matrix | Green Candy |
| Universe Matrix | White Candy |
| Advanced Mining Machine | Node Depleter 2000 |
| Logistics Bot | Fidget Spinner |
| Graviton Lens | Green Drop |
| Dark Fog Lens | Purple Drop |
| Logistics Distributor | Top Hat |
| Proliferator Mk.I / Mk.II / Mk.III | Orange / Green / Blue Juice |

Plurals and "a/an" in descriptions follow too ("Upload Red Candies...", "You've built a Node Depleter 2000"). The Matrix Lab and the Dark Fog Matrix keep their names.

## Your own renames

On first start the mod creates `BepInEx/config/DSPWitnessProtection.Renames.txt`. Add one line per rename:

```
Iron Ingot = Iron Bar
Iron Ingots = Iron Bars
```

- Use the **English names exactly as the game shows them** (capitals matter). Only whole words match: `Energy Matrix` never changes inside another word.
- A rename changes that text everywhere, so a recipe or tech with the same name follows the item.
- **Your lines win over the default list.** To switch off one default, leave its right side empty: `Energy Matrix =`
- For another game language, put its renames after a language line such as `[zh-CN]` (also `[fr]`, `[de]`, `[ja]`, `[ko]`, `[es]`, `[ru]`; `[en]` switches back).
- To switch off all defaults, set `UseDefaultRenames = false` in `BepInEx/config/buffylvr.dsp.witnessprotection.cfg`.
- Mod updates never overwrite your file. Changes apply the next time the game starts.

You can edit both files from r2modman's **Config editor**.

## Notes

- The default list covers every language the game offers: English, Chinese (简体中文), French, German, Japanese, Korean, Spanish and Russian. It follows the language the game is set to.
- **Every language but English was written by an AI language model, best effort.** The jokes may land oddly; corrections and better names are welcome (open an issue, or put your own in `BepInEx/config/DSPWitnessProtection.Renames.txt`).
- It changes display text only. Save files, blueprints and other mods see the same items as before, so adding or removing the mod is safe.

## Install

Install with r2modman / Thunderstore Mod Manager, or copy the files into `BepInEx/plugins/DSPWitnessProtection/` (keep `Renames.default.txt` next to `DSPWitnessProtection.dll`).

## Building

```
dotnet build -c Release
cd tests/LogicTests && dotnet run -c Release -- --report
```

`--report` applies the default list to the game's English text files and prints every entry that changes.
