// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>magiceffect.cpp: keywords, editor IDs, archetypes, health damage and sounds, then plugin and effect restrictions.</summary>
internal sealed class MagicEffect : ScanFolder
{
    private static readonly string[] Restricting = ["restrictToCastingType", "restrictToDeliveryType", "restrictToResistType", "restrictToMagicSkill", "restrictToActorValue"];

    public override string Name => "magicEffect";

    public override string Switch => "iEnableMagicEffectPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["MagicEffect"];

    protected override string NamedKey => "filterByMgefs";

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) =>
        [Given(line.ListFilter("filterByArchetypes")), Given(line.ValueFilter("filterByDamageHealthMgefs")), Given(line.ListFilter("filterBySounds"))];

    protected override IEnumerable<RuleFilter?> OwnExclusions(SkyPatcherLineReader line) =>
    [
        line.Listed("modNamesExcluded") ? line.AnyOf("modNamesExcluded", n => new DefinedIn(n, TextCase.Exact)) : null,
        line.ListFilter("modNamesLastOverriddenExcluded"),
        line.ListFilter("effectShadersExcluded"),
        line.ListFilter("hitShaderExcluded"),
    ];

    protected override IEnumerable<RuleFilter?> Restrictions(SkyPatcherLineReader line) =>
    [
        .. Restricting.Select(line.ListFilter),
        line.ValueFilter("restrictToAreaEffects"),
        line.ValueFilter("restrictToDetrimentalEffects"),
    ];

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        .. line.ValueActions("enchantArt", "enchantShader", "hitShader"),
        .. line.ListActions("setFlags", "removeFlags"),
        .. line.AddKeywords(),
        .. line.Name(),
        .. line.ValueActions("magicItemDescription"),
        .. line.RemoveKeywords(),
        .. line.ValueActions(
            "impactDataSet", "baseCost", "minimumSkillLevel", "spellmakingCastingTime", "spellmakingArea", "skillUsageMult", "castingType", "projectile",
            "castingArt", "perkToApply", "removeEdgeGlow"),
        .. line.ListActions("soundsToChange"),
    ];
}
