// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>scroll.cpp: keywords and editor IDs, alternate textures, skill, type and effects, then school and casting type.</summary>
internal sealed class Scroll : ScanFolder
{
    public override string Name => "scroll";

    public override string Switch => "iEnableScrollPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Scroll"];

    public override string Filter => "filterByScrolls";

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) =>
    [
        Given(line.ListFilter("filterByAlternateTextures")),
        Given(line.ListFilter("filterByMinimumSkillLevel")),
        Given(line.ValueFilter("filterByType")),
        MagicItem.Effects(line),
    ];

    protected override IEnumerable<RuleFilter?> OwnExclusions(SkyPatcherLineReader line) => [MagicItem.Excluded(line)];

    protected override IEnumerable<RuleFilter?> Restrictions(SkyPatcherLineReader line) => [line.ListFilter("restrictToSchool"), line.ListFilter("restrictToCastingType")];

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        .. line.AddKeywords(),
        .. line.RemoveKeywords(),
        .. MagicItem.Changes(line, EffectKeys.Scroll),
        .. MagicItem.Carried(line, EffectKeys.Scroll),
        .. line.Name(),
        // as spell.cpp, on the scroll's spell data (scroll.cpp:833-878)
        .. line.Set("baseCost", RecordField.BaseCost, CNumbers.Stoi),
        .. line.ValueActions("halfCostPerk", "castType"),
        .. line.Set("chargeTime", RecordField.ChargeTime, CNumbers.Stof),
        .. line.ListActions("setFlags", "removeFlags"),
        .. line.Set("weight", RecordField.Weight, CNumbers.Stof),
        .. line.Set("value", RecordField.Value, CNumbers.Stoi),
        .. line.Multiply("weightMult", RecordField.Weight, CNumbers.Stof),
        .. line.Multiply("valueMult", RecordField.Value, SkyPatcherValues.Stof, SkyPatcherValues.Value),
        .. line.ValueActions("model", "alternateTexturesClear"),
        .. line.ListActions(Bounds.AlternateTextures),
    ];
}
