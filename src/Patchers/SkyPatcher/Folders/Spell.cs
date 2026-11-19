// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>spell.cpp: keywords, editor IDs, casting perk, flags, effects and type, then casting type and school.</summary>
internal sealed class Spell : ScanFolder
{
    public override string Name => "spell";

    public override string Switch => "iEnableSpellPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Spell"];

    public override string Filter => "filterBySpells";

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) =>
    [
        Given(line.ListFilter("filterByCastingPerk")),
        line.Listed("filterByFlags") || line.Listed("filterByFlagsOr") ? (true, RuleFilters.All(line.ListFilter("filterByFlags"), line.ListFilter("filterByFlagsOr"))) : (false, null),
        MagicItem.Effects(line),
        Given(line.ValueFilter("filterByType")),
    ];

    protected override IEnumerable<RuleFilter?> OwnExclusions(SkyPatcherLineReader line) => [line.ListFilter("filterByFlagsExcluded"), line.ListFilter("filterByMgefsExcluded")];

    protected override IEnumerable<RuleFilter?> Restrictions(SkyPatcherLineReader line) => [line.ListFilter("restrictToCastingType"), line.ListFilter("restrictToSchool")];

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        .. line.AddKeywords(),
        .. line.RemoveKeywords(),
        .. line.ValueActions("clear"),
        .. line.ListActions(MagicItem.EffectActions),
        .. line.Name(),
        // std::stoi into costOverride, std::stof into chargeTime, each skipped when it throws (spell.cpp:897-952)
        .. line.Set("baseCost", RecordField.BaseCost, CNumbers.Stoi),
        .. line.ValueActions("halfCostPerk", "castType", "equipSlot"),
        .. line.Set("chargeTime", RecordField.ChargeTime, CNumbers.Stof),
        .. line.ListActions("setFlags", "removeFlags"),
    ];
}
