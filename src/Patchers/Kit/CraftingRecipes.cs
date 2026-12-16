// SPDX-FileCopyrightText: 2014 matortheeternal
// SPDX-FileCopyrightText: 2020 danielleonyett
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: LicenseRef-GPL-2.0-only-with-mator-exemption
// Ported from https://github.com/matortheeternal/TES5EditScripts abe8a57fd6f73c9ad4e1f734800f0b519f176fd3: Edit Scripts/AT - Re-Evaluator v1.0.pas
// Ported from https://www.nexusmods.com/skyrimspecialedition/mods/28608 CCOR SSEEdit Scripts 2.6.3.1: CCOR Break it Down v2_4.pas

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

/// <summary>The recipes made at some workbenches, by the item each makes: found as the load order leaves them on first use, each given as the modlist a
/// Recipe is asked through gives it, with the records the layers below make.</summary>
/// <param name="modlist">The load order.</param>
/// <param name="benches">The workbench keywords' editor IDs, matching case.</param>
public sealed class CraftingRecipes(IModlistContext modlist, IReadOnlySet<string> benches)
{
    private const string Recipe = "ConstructibleObject";

    private readonly Lazy<ILookup<FormKey, FormKey>> _byItem = new(() => Read(modlist, benches));

    // the recipes the layers below make, by the item each makes, for each modlist a Recipe is asked through
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<IModlistContext, ILookup<FormKey, FormKey>> _made = [];

    /// <summary>The types of item a recipe makes or takes that carry a value.</summary>
    public static IReadOnlyList<string> ItemTypes { get; } = ["MiscItem", "Ingredient", "Ingestible", "Weapon", "Armor", "Ammunition", "SoulGem", "Book", "Scroll", "Key"];

    /// <summary>The recipe that makes the item at one of the benches: the project's own last made, else the one latest in the load order.</summary>
    /// <param name="item">The item.</param>
    /// <param name="seen">The modlist as the Recipe asking sees it, as <see cref="RecipeAsk.Modlist"/>.</param>
    public IRecordContext? For(FormKey item, IModlistContext seen) =>
        _made.GetValue(seen, Made)[item].Reverse().Concat(_byItem.Value[item].Reverse()).Select(f => seen.Record(f, Recipe)).OfType<IRecordContext>()
            .FirstOrDefault(r => r.Link(RecordLink.CreatedObject) == item && MadeAt(seen, r, benches));

    /// <summary>An item a recipe takes, as the modlist the Recipe asking sees gives it; null for one of another type.</summary>
    public static IRecordContext? ItemOf(FormKey item, IModlistContext seen) =>
        ItemTypes.FirstOrDefault(t => seen.IsRecordType(item, t) == true) is { } type ? seen.Record(item, type) : null;

    private static ILookup<FormKey, FormKey> Made(IModlistContext seen) =>
        seen.Made(Recipe).Select(f => seen.Record(f, Recipe)).OfType<IRecordContext>().Where(r => r.Link(RecordLink.CreatedObject) is not null)
            .ToLookup(r => r.Link(RecordLink.CreatedObject)!.Value, r => r.FormKey);

    // each recipe's place in the load order is its winning plugin's, then its form ID
    private static ILookup<FormKey, FormKey> Read(IModlistContext modlist, IReadOnlySet<string> benches)
    {
        var order = modlist.LoadOrder.Select((p, i) => (p, i)).ToDictionary(x => x.p, x => x.i);
        return (modlist.FormsOf(Recipe) ?? [])
            .Select(f => modlist.Record(f, Recipe))
            .OfType<IRecordContext>()
            .Where(r => MadeAt(modlist, r, benches) && r.Link(RecordLink.CreatedObject) is not null)
            .OrderBy(r => order.GetValueOrDefault(r.Plugin, -1))
            .ThenBy(r => r.FormKey.ID)
            .ToLookup(r => r.Link(RecordLink.CreatedObject)!.Value, r => r.FormKey);
    }

    private static bool MadeAt(IModlistContext modlist, IRecordContext recipe, IReadOnlySet<string> benches) =>
        recipe.Link(RecordLink.WorkbenchKeyword) is { } bench && modlist.KeywordEditorId(bench) is { } name && benches.Contains(name);
}
