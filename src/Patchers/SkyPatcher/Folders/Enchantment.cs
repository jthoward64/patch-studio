// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>enchant.cpp: spell's filters without flags or casting perk, with minimum skill and spell type.</summary>
internal sealed class Enchantment : ScanFolder
{
    public override string Name => "enchantment";

    public override string Switch => "iEnableEnchantmentPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["ObjectEffect"];

    public override string Filter => "filterByEnchs";

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) =>
        [Given(line.ListFilter("filterByMinimumSkillLevel")), Given(line.ValueFilter("filterByType")), MagicItem.Effects(line)];

    protected override IEnumerable<RuleFilter?> OwnExclusions(SkyPatcherLineReader line) => [line.ListFilter("filterByMgefsExcluded")];

    protected override IEnumerable<RuleFilter?> Restrictions(SkyPatcherLineReader line) =>
        [line.ListFilter("restrictToSchool"), line.ListFilter("restrictToCastingType"), line.ListFilter("restrictToSpellType")];

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        .. line.AddKeywords(),
        .. line.RemoveKeywords(),
        .. line.ValueActions("clear"),
        .. line.ListActions(MagicItem.EffectActions),
        // std::stoi into costOverride and chargeOverride, std::stof into chargeTime, each skipped when it throws (enchant.cpp:823-872)
        .. line.Set("baseCost", RecordField.BaseCost, CNumbers.Stoi),
        .. line.Set("enchantmentAmount", RecordField.EnchantmentAmount, CNumbers.Stoi),
        .. line.Name(),
        .. line.ValueActions("castType"),
        .. line.Set("chargeTime", RecordField.ChargeTime, CNumbers.Stof),
        .. line.ListActions("setFlags", "removeFlags"),
    ];
}
