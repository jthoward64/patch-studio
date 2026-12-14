// SPDX-FileCopyrightText: 2014 matortheeternal
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: LicenseRef-GPL-2.0-only-with-mator-exemption
// Ported from https://github.com/matortheeternal/TES5EditScripts abe8a57fd6f73c9ad4e1f734800f0b519f176fd3: Edit Scripts/AT - Re-Balancer v1.0.pas

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.ReBalancer;

/// <summary>Sets weapons' damage and armor's armor rating to what the rules work out for each.</summary>
/// <param name="gamePlugins">The game's own plugins, whose items can be left alone.</param>
internal sealed class ReBalanceRecipe(IReadOnlySet<ModKey> gamePlugins) : IRecipe
{
    private const string Weapon = "Weapon";
    private const string Armor = "Armor";

    private readonly TableSetting _rules = new(
        "rules", Strings.SettingRules,
        [
            new ChoiceColumn(Strings.ColumnCondition,
            [
                new SettingChoice(ReBalanceRules.HasKeyword, Strings.ConditionHasKeyword),
                new SettingChoice(ReBalanceRules.NameContains, Strings.ConditionNameContains),
                new SettingChoice(ReBalanceRules.EditorIdContains, Strings.ConditionEditorIdContains),
            ]),
            new TextColumn(Strings.ColumnText, Strings.ColumnTextDescription),
            new TextColumn(Strings.ColumnValue, Strings.ColumnValueDescription),
            new ToggleColumn(Strings.ColumnElse, Strings.ColumnElseDescription),
        ],
        ReBalanceDefaults.Rules, Strings.SettingRulesDescription);

    private readonly ToggleSetting _ignoreOnePoint = new("ignore-one-point", Strings.SettingIgnoreOnePoint, true, Strings.SettingIgnoreOnePointDescription);

    private readonly ToggleSetting _ignoreGame = new("ignore-game-items", Strings.SettingIgnoreGameItems, true, Strings.SettingIgnoreGameItemsDescription);

    public RecipeInfo Info { get; } = new("rebalance", Strings.RecipeName, Strings.RecipeDescription);

    public RecipeType Type { get; } = new("rebalancer:rebalance", Strings.RecipeName, Strings.RecipeDescription);

    public IReadOnlySet<string> RecordTypes { get; } = new HashSet<string>([Weapon, Armor], StringComparer.Ordinal);

    public IReadOnlyList<RecipeSetting> Settings => [_rules, _ignoreOnePoint, _ignoreGame];

    public IReadOnlySet<string> Traits { get; } = new HashSet<string>(StringComparer.Ordinal);

    public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask) => [];

    public IEnumerable<Edit> Edits(IRecordContext record, RecipeAsk ask)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(ask);
        if (!ask.Running || Field(record) is not { } field || record.Field(field) is not { } old || old == 0 || !Playable(record)
            || (ask.Value(_ignoreGame) && gamePlugins.Contains(record.FormKey.ModKey))
            || ReBalanceRules.Value(record, ask.Value(_rules)) is not { } value)
        {
            return [];
        }
        var changed = ask.Value(_ignoreOnePoint) ? Math.Abs(value - old) > 1 : value != old;
        return changed ? [new Edit(record.FormKey, new SetField(field, value))] : [];
    }

    private static RecordField? Field(IRecordContext record) => record.RecordType switch
    {
        Weapon => RecordField.Damage,
        Armor => RecordField.ArmorRating,
        _ => null,
    };

    // items made from a template take their stats from it; the script also leaves unplayable ones alone, and weapons without a model or name
    private static bool Playable(IRecordContext record) => record.Record switch
    {
        IArmorGetter armor => armor.TemplateArmor.IsNull && !armor.MajorFlags.HasFlag(Mutagen.Bethesda.Skyrim.Armor.MajorFlag.NonPlayable)
            && armor.BodyTemplate?.Flags.HasFlag(BodyTemplate.Flag.NonPlayable) != true,
        IWeaponGetter weapon => weapon.Template.IsNull && !weapon.MajorFlags.HasFlag(Mutagen.Bethesda.Skyrim.Weapon.MajorFlag.NonPlayable)
            && weapon.Data?.Flags.HasFlag(WeaponData.Flag.NonPlayable) != true && weapon.Model is not null && !string.IsNullOrEmpty(record.Name),
        _ => false,
    };
}
