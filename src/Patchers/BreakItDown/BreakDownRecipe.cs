// SPDX-FileCopyrightText: 2014 matortheeternal
// SPDX-FileCopyrightText: 2020 danielleonyett
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: LicenseRef-GPL-2.0-only-with-mator-exemption
// Ported from https://www.nexusmods.com/skyrimspecialedition/mods/28608 CCOR SSEEdit Scripts 2.6.3.1: CCOR Break it Down v2_4.pas

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.BreakItDown;

/// <summary>Makes a recipe breaking each item made at the forge back down into the materials it took.</summary>
/// <param name="modlist">The load order, for CCOR's protection globals.</param>
internal sealed class BreakDownRecipe(IModlistContext modlist) : IRecipe
{
    private const string GetItemCount = "GetItemCount";
    private const string Skip = "skip";
    private const string Whole = "whole";

    private static readonly FormKey ProtectedChest = new(ModKey.FromFileName("Update.esm"), 0xCC1112);

    // an item made with any of these is left alone unless asked
    private static readonly string[] Daedric = ["DaedraHeart"];
    private static readonly string[] Chitin = ["DragonBone", "DragonScales", "DLC2ChitinPlate", "ChaurusChitin", "BoneMeal"];

    private readonly CraftingRecipes _recipes = new(modlist, new HashSet<string>(["CraftingSmithingForge", "CraftingSmithingSkyForge"], StringComparer.Ordinal));
    private readonly TextSetting _prefix = new("prefix", Strings.SettingPrefix, "Breakdown", Strings.SettingPrefixDescription);
    private readonly TextSetting _suffix = new("suffix", Strings.SettingSuffix, "", Strings.SettingSuffixDescription);
    private readonly ToggleSetting _equipped = new("equipped", Strings.SettingEquipped, false, Strings.SettingEquippedDescription);
    private readonly ToggleSetting _enchanted = new("enchanted", Strings.SettingEnchanted, false);
    private readonly ToggleSetting _daedric = new("daedric", Strings.SettingDaedric, false);
    private readonly ToggleSetting _chitin = new("chitin", Strings.SettingChitin, false, Strings.SettingChitinDescription);

    private readonly ChoiceSetting _strips = new(
        "strips", Strings.SettingStrips,
        [
            new SettingChoice(Breakdown.Strips.Never, Strings.StripsNever),
            new SettingChoice(Breakdown.Strips.OneLeather, Strings.StripsOneLeather),
            new SettingChoice(Breakdown.Strips.Always, Strings.StripsAlways),
        ],
        Breakdown.Strips.Always, Strings.SettingStripsDescription);

    private readonly ChoiceSetting _batches = new(
        "batches", Strings.SettingBatches,
        [
            new SettingChoice(Skip, Strings.BatchesSkip),
            new SettingChoice(Whole, Strings.BatchesWhole),
        ],
        Skip, Strings.SettingBatchesDescription);

    private readonly Lazy<(FormKey Equipped, FormKey Favorite)?> _protection = new(() =>
        modlist.FormsNamed("PRUFEI_EquippedProtectedAmt") is [var equipped, ..] && modlist.FormsNamed("PRUFEI_FavoriteProtectedAmt") is [var favorite, ..]
            ? (equipped, favorite)
            : null);

    public RecipeInfo Info { get; } = new("breakdown", Strings.RecipeName, Strings.RecipeDescription);

    public RecipeType Type { get; } = new("breakitdown:breakdown", Strings.RecipeName, Strings.RecipeDescription);

    public IReadOnlySet<string> RecordTypes { get; } = new HashSet<string>(CraftingRecipes.ItemTypes, StringComparer.Ordinal);

    public IReadOnlyList<RecipeSetting> Settings => [_prefix, _suffix, _equipped, _enchanted, _daedric, _chitin, _strips, _batches];

    public IReadOnlySet<string> Traits { get; } = new HashSet<string>(StringComparer.Ordinal);

    public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask) => [];

    public IEnumerable<Edit> Edits(IRecordContext record, RecipeAsk ask)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(ask);
        if (ask.Records is not { } maker || string.IsNullOrEmpty(record.EditorId) || _recipes.For(record.FormKey, ask.Modlist) is not { } recipe
            || (!ask.Value(_enchanted) && Enchanted(record))
            || (!ask.Value(_daedric) && Uses(recipe, Daedric, ask.Modlist))
            || (!ask.Value(_chitin) && Uses(recipe, Chitin, ask.Modlist))
            || (Batch(recipe) is var batch && batch > 1 && ask.Value(_batches) != Whole)
            || Breakdown.Of(recipe, ask.Modlist, ask.Value(_strips)) is not { } breakdown)
        {
            return [];
        }
        var item = record.FormKey;
        var made = maker.Make("ConstructibleObject", ask.Value(_prefix) + record.EditorId + ask.Value(_suffix));
        List<Change> changes =
        [
            new SetLink(RecordLink.WorkbenchKeyword, breakdown.Bench),
            new SetIngredient(item, batch),
            new SetLink(RecordLink.CreatedObject, breakdown.Gives),
            new SetField(RecordField.CreatedObjectCount, breakdown.Count),
            new AddCondition(new RecordCondition(GetItemCount, item, "GreaterThanOrEqualTo", batch)),
        ];
        // CCOR's protection for equipped and favorited items: not equipped or more than it keeps, and none in its chest or more than it keeps
        if (!ask.Value(_equipped) && _protection.Value is var (equipped, favorite))
        {
            changes.AddRange(
            [
                new AddCondition(new RecordCondition("GetEquipped", item, "EqualTo", 0, Or: true)),
                new AddCondition(new RecordCondition(GetItemCount, item, "GreaterThan", null, equipped)),
                new AddCondition(new RecordCondition(GetItemCount, item, "EqualTo", 0, Or: true, RunOn: "Reference", Reference: ProtectedChest)),
                new AddCondition(new RecordCondition(GetItemCount, item, "GreaterThan", null, favorite)),
            ]);
        }
        return [.. changes.Select(c => new Edit(made, c))];
    }

    // how many of the item the recipe makes at once
    private static int Batch(IRecordContext recipe) => Math.Max(1, (int)((recipe.Record as IConstructibleObjectGetter)?.CreatedObjectCount ?? 1));

    private static bool Uses(IRecordContext recipe, string[] editorIds, IModlistContext seen) =>
        (recipe.Ingredients ?? []).Any(i => CraftingRecipes.ItemOf(i.Item, seen)?.EditorId is { } id && editorIds.Contains(id, StringComparer.Ordinal));

    private static bool Enchanted(IRecordContext record) => record.Record switch
    {
        IArmorGetter armor => !armor.ObjectEffect.IsNull,
        IWeaponGetter weapon => !weapon.ObjectEffect.IsNull,
        _ => false,
    };
}
