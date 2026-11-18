// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>spell.cpp: keywords, editor IDs, casting perk, flags, effects and type, then casting type and school.</summary>
internal sealed class Spell : ScanFolder
{
    public override string Name => "spell";

    public override string Switch => "iEnableSpellPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Spell"];

    protected override string NamedKey => "filterBySpells";

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) =>
    [
        Given(line.ListFilter("filterByCastingPerk")),
        line.Listed("filterByFlags") || line.Listed("filterByFlagsOr") ? (true, SkyPatcherLineReader.All(line.ListFilter("filterByFlags"), line.ListFilter("filterByFlagsOr"))) : (false, null),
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
        .. line.ValueActions("baseCost", "halfCostPerk", "castType", "equipSlot", "chargeTime"),
        .. line.ListActions("setFlags", "removeFlags"),
    ];
}
