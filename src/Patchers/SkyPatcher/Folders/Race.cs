// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>race.cpp: keywords, editor IDs, skeleton paths and voices; the game keeps races' editor IDs.</summary>
internal sealed class Race : ScanFolder
{
    private static readonly string[] Numbers =
    [
        "baseMass", "baseCarryweight", "startingHealth", "startingStamina", "startingMagicka", "regenHealth", "regenStamina", "regenMagicka", "damageUnarmed", "reachUnarmed",
    ];

    public override string Name => "race";

    public override string Switch => "iEnableRacePatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Race"];

    protected override string NamedKey => "filterByRaces";

    protected override bool KeepsEditorIds => true;

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) =>
        [Given(line.ListFilter("filterByMaleModelContains")), Given(line.ListFilter("filterByFemaleModelContains")), Given(line.ListFilter("filterByVoiceTypeOr"))];

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        .. line.ListActions("changeStats"),
        .. line.AddKeywords(),
        .. line.ListActions("keywordToAddIfKeywordsEIDDoesNotContain"),
        .. line.RemoveKeywords(),
        .. line.ListActions("spellsToAdd", "spellsToRemove", "levSpellsToAdd", "levSpellsToRemove", "shoutsToAdd", "shoutsToRemove"),
        .. line.ValueActions([.. Numbers, .. Numbers.Select(n => n + "Mult")]),
        .. line.ValueActions(
            "skin", "voiceTypeMale", "voiceTypeFemale", "heightMale", "heightFemale", "weightMale", "weightFemale", "accelerationRate", "decelerationRate",
            "accelerationAngularRate", "aimAngleTolerance"),
    ];
}
