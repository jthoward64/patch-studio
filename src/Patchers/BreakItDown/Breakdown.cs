// SPDX-FileCopyrightText: 2014 matortheeternal
// SPDX-FileCopyrightText: 2020 danielleonyett
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: LicenseRef-GPL-2.0-only-with-mator-exemption
// Ported from https://www.nexusmods.com/skyrimspecialedition/mods/28608 CCOR SSEEdit Scripts 2.6.3.1: CCOR Break it Down v2_4.pas

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.BreakItDown;

/// <summary>What breaking an item down gives: at which bench, what and how many.</summary>
internal sealed record Breakdown(FormKey Bench, FormKey Gives, int Count)
{
    private static readonly ModKey Skyrim = ModKey.FromFileName("Skyrim.esm");
    private static readonly FormKey Smelter = new(Skyrim, 0x0A5CCE);
    private static readonly FormKey TanningRack = new(Skyrim, 0x07866A);
    private static readonly FormKey LeatherStrips = new(Skyrim, 0x0800E4);
    private static readonly FormKey Leather = new(Skyrim, 0x0DB5D2);

    // what the smelter gives back
    private static readonly string[] Smelted = ["ingot", "bone", "scale", "chitin", "stalhrim"];

    /// <summary>
    /// The breakdown of the recipe's item: one less of its most used smelted ingredient at the smelter, else leather or strips at the tanning
    /// rack; null where it would give nothing.
    /// </summary>
    /// <param name="recipe">The recipe making the item.</param>
    /// <param name="seen">The modlist its ingredients are read through, as <see cref="RecipeAsk.Modlist"/>.</param>
    /// <param name="strips">When to give leather strips: <see cref="Strips"/>.</param>
    public static Breakdown? Of(IRecordContext recipe, IModlistContext seen, string strips)
    {
        List<(FormKey Item, int Count)> smelted = [];
        var leather = 0;
        foreach (var ingredient in recipe.Ingredients ?? [])
        {
            var editorId = CraftingRecipes.ItemOf(ingredient.Item, seen)?.EditorId ?? "";
            if (editorId == "LeatherStrips")
            {
                continue;
            }
            if (Smelted.Any(s => editorId.Contains(s, StringComparison.OrdinalIgnoreCase)))
            {
                smelted.Add((ingredient.Item, ingredient.Count));
            }
            if (editorId == "Leather01")
            {
                leather = ingredient.Count;
            }
        }
        // a single ingot gives nothing back at the smelter
        if (smelted is [(_, 1)])
        {
            smelted.Clear();
        }
        if (smelted.Count > 0)
        {
            // the most used, the last of those tied
            var most = smelted.Where(s => s.Count > 1).Select((s, i) => (s, i)).OrderBy(x => x.s.Count).ThenBy(x => x.i).Select(x => x.s).LastOrDefault();
            return most.Count > 1 ? new Breakdown(Smelter, most.Item, most.Count - 1) : null;
        }
        return (strips, leather) switch
        {
            (_, 0) or (Strips.Never, 1) => null,
            (_, 1) => new Breakdown(TanningRack, LeatherStrips, 2),
            (Strips.Always, _) => new Breakdown(TanningRack, LeatherStrips, 2 * leather),
            _ => new Breakdown(TanningRack, Leather, leather - 1),
        };
    }

    /// <summary>When a breakdown at the tanning rack gives leather strips.</summary>
    public static class Strips
    {
        public const string Never = "never";
        public const string OneLeather = "one-leather";
        public const string Always = "always";
    }
}
