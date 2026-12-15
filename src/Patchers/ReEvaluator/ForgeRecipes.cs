// SPDX-FileCopyrightText: 2014 matortheeternal
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: LicenseRef-GPL-2.0-only-with-mator-exemption
// Ported from https://github.com/matortheeternal/TES5EditScripts abe8a57fd6f73c9ad4e1f734800f0b519f176fd3: Edit Scripts/AT - Re-Evaluator v1.0.pas

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.ReEvaluator;

/// <summary>The forge's recipes and what their ingredients and conditions say.</summary>
internal sealed class ForgeRecipes(IModlistContext modlist)
{
    private readonly CraftingRecipes _recipes = new(modlist, new HashSet<string>(["CraftingSmithingForge"], StringComparer.Ordinal));

    /// <summary>The recipe that makes the item at the forge; the one latest in the load order where several do.</summary>
    public IRecordContext? For(FormKey item) => _recipes.For(item);

    /// <summary>What the recipe's ingredients are worth together: each one's value as the load order leaves it times its count.</summary>
    public long Worth(IRecordContext recipe) =>
        (recipe.Ingredients ?? []).Sum(i => i.Count * (long)(_recipes.ItemOf(i.Item)?.Field(RecordField.Value) ?? 0));

    /// <summary>Whether the recipe has the ingredient of the editor ID, matching case.</summary>
    public bool HasItem(IRecordContext recipe, string editorId) =>
        (recipe.Ingredients ?? []).Any(i => _recipes.ItemOf(i.Item)?.EditorId == editorId);

    /// <summary>Whether a condition of the recipe asks for the perk of the editor ID, matching case.</summary>
    public bool HasPerkCondition(IRecordContext recipe, string editorId) =>
        (recipe.Conditions ?? []).Any(c => c.Function == "HasPerk" && c.Parameter is { } perk && modlist.Record(perk, "Perk")?.EditorId == editorId);
}
