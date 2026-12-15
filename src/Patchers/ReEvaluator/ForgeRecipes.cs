// SPDX-FileCopyrightText: 2014 matortheeternal
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: LicenseRef-GPL-2.0-only-with-mator-exemption
// Ported from https://github.com/matortheeternal/TES5EditScripts abe8a57fd6f73c9ad4e1f734800f0b519f176fd3: Edit Scripts/AT - Re-Evaluator v1.0.pas

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.ReEvaluator;

/// <summary>The load order's recipes made at the forge, by the item each makes; read on first use.</summary>
internal sealed class ForgeRecipes(IModlistContext modlist)
{
    private const string Recipe = "ConstructibleObject";
    private const string Forge = "CraftingSmithingForge";

    // the types an ingredient's value is read from
    private static readonly string[] Valued = ["MiscItem", "Ingredient", "Ingestible", "Weapon", "Armor", "Ammunition", "SoulGem", "Book", "Scroll", "Key"];

    private readonly Lazy<ILookup<FormKey, IRecordContext>> _byItem = new(() => Read(modlist));

    /// <summary>The recipe that makes the item at the forge; the one latest in the load order where several do.</summary>
    public IRecordContext? For(FormKey item) => _byItem.Value[item].LastOrDefault();

    /// <summary>What the recipe's ingredients are worth together: each one's value as the load order leaves it times its count.</summary>
    public long Worth(IRecordContext recipe) =>
        (recipe.Ingredients ?? []).Sum(i => i.Count * (long)(ValueOf(i.Item) ?? 0));

    /// <summary>Whether the recipe has the ingredient of the editor ID, matching case.</summary>
    public bool HasItem(IRecordContext recipe, string editorId) =>
        (recipe.Ingredients ?? []).Any(i => ItemOf(i.Item)?.EditorId == editorId);

    /// <summary>Whether a condition of the recipe asks for the perk of the editor ID, matching case.</summary>
    public bool HasPerkCondition(IRecordContext recipe, string editorId) =>
        (recipe.Conditions ?? []).Any(c => c.Function == "HasPerk" && c.Parameter is { } perk && modlist.Record(perk, "Perk")?.EditorId == editorId);

    private double? ValueOf(FormKey item) => ItemOf(item)?.Field(RecordField.Value);

    private IRecordContext? ItemOf(FormKey item) =>
        Valued.FirstOrDefault(t => modlist.IsRecordType(item, t) == true) is { } type ? modlist.Record(item, type) : null;

    // each recipe's place in the load order is its winning plugin's, then its form ID
    private static ILookup<FormKey, IRecordContext> Read(IModlistContext modlist)
    {
        var order = modlist.LoadOrder.Select((p, i) => (p, i)).ToDictionary(x => x.p, x => x.i);
        return (modlist.FormsOf(Recipe) ?? [])
            .Select(f => modlist.Record(f, Recipe))
            .OfType<IRecordContext>()
            .Where(r => r.Link(RecordLink.WorkbenchKeyword) is { } bench && modlist.KeywordEditorId(bench) == Forge && r.Link(RecordLink.CreatedObject) is not null)
            .OrderBy(r => order.GetValueOrDefault(r.Plugin, -1))
            .ThenBy(r => r.FormKey.ID)
            .ToLookup(r => r.Link(RecordLink.CreatedObject)!.Value);
    }
}
