// SPDX-FileCopyrightText: 2014 matortheeternal
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: LicenseRef-GPL-2.0-only-with-mator-exemption
// Ported from https://github.com/matortheeternal/TES5EditScripts abe8a57fd6f73c9ad4e1f734800f0b519f176fd3: Edit Scripts/AT - Re-Evaluator v1.0.pas

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.ReEvaluator;

/// <summary>Sets the value of each item made at the forge from what its recipe's ingredients are worth, scaled by the rules.</summary>
/// <param name="recipes">The forge's recipes.</param>
/// <param name="gamePlugins">The game's own plugins, whose items can be left alone.</param>
internal sealed class ReEvaluateRecipe(ForgeRecipes recipes, IReadOnlySet<ModKey> gamePlugins) : IRecipe
{
    private readonly TableSetting _rules = new(
        "rules", Strings.SettingRules,
        [
            new ChoiceColumn(Strings.ColumnCondition,
            [
                new SettingChoice(ReEvaluateRules.HasItem, Strings.ConditionHasItem),
                new SettingChoice(ReEvaluateRules.HasPerkCondition, Strings.ConditionHasPerkCondition),
                new SettingChoice(ReEvaluateRules.HasKeyword, Strings.ConditionHasKeyword),
                new SettingChoice(ReEvaluateRules.NameContains, Strings.ConditionNameContains),
                new SettingChoice(ReEvaluateRules.EditorIdContains, Strings.ConditionEditorIdContains),
            ]),
            new TextColumn(Strings.ColumnText, Strings.ColumnTextDescription),
            new TextColumn(Strings.ColumnMultiplier, Strings.ColumnMultiplierDescription),
            new ToggleColumn(Strings.ColumnElse, Strings.ColumnElseDescription),
        ],
        ReEvaluateDefaults.Rules, Strings.SettingRulesDescription);

    private readonly ToggleSetting _ignoreGame = new("ignore-game-items", Strings.SettingIgnoreGameItems, true, Strings.SettingIgnoreGameItemsDescription);

    public RecipeInfo Info { get; } = new("reevaluate", Strings.RecipeName, Strings.RecipeDescription);

    public RecipeType Type { get; } = new("reevaluator:reevaluate", Strings.RecipeName, Strings.RecipeDescription);

    public IReadOnlySet<string> RecordTypes { get; } =
        new HashSet<string>(["Weapon", "Armor", "Ammunition", "MiscItem", "Ingredient", "Ingestible", "SoulGem", "Book", "Scroll", "Key"], StringComparer.Ordinal);

    public IReadOnlyList<RecipeSetting> Settings => [_rules, _ignoreGame];

    public IReadOnlySet<string> Traits { get; } = new HashSet<string>(StringComparer.Ordinal);

    public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask) => [];

    // the script left alone items whose winning record is the game's own, and recipes without ingredients
    public IEnumerable<Edit> Edits(IRecordContext record, RecipeAsk ask)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(ask);
        if (!ask.Running || recipes.For(record.FormKey) is not { Ingredients.Count: > 0 } recipe || (ask.Value(_ignoreGame) && gamePlugins.Contains(record.Plugin)))
        {
            return [];
        }
        var value = ReEvaluateRules.Value(record, recipe, recipes, ask.Value(_rules));
        return record.Field(RecordField.Value) == value ? [] : [new Edit(record.FormKey, new SetField(RecordField.Value, value))];
    }
}
