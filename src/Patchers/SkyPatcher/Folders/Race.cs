// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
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

    public override string Filter => "filterByRaces";

    protected override bool KeepsEditorIds => true;

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) =>
        [Given(Skeleton(line, "filterByMaleModelContains", TextSource.MaleSkeletonModel)), Given(Skeleton(line, "filterByFemaleModelContains", TextSource.FemaleSkeletonModel)), Given(line.ListFilter("filterByVoiceTypeOr"))];

    // any needle within the skeleton path (race.cpp:212-222, 299-317)
    private static AnyOf? Skeleton(SkyPatcherLineReader line, string key, TextSource source) =>
        line.Listed(key) ? new AnyOf([.. line.Text.List(key).Select(n => new TextMatches(source, TextMatch.Contains, n, TextCase.Path))]) : null;

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        .. line.ListActions("changeStats"),
        .. line.AddKeywords(),
        .. line.ListActions("keywordToAddIfKeywordsEIDDoesNotContain"),
        .. line.RemoveKeywords(),
        // race.cpp:748-820
        .. line.Entries("spellsToAdd", RecordList.Spells, "Spell", add: true),
        .. line.Entries("spellsToRemove", RecordList.Spells, "Spell", add: false),
        .. line.Entries("levSpellsToAdd", RecordList.Spells, "LeveledSpell", add: true),
        .. line.Entries("levSpellsToRemove", RecordList.Spells, "LeveledSpell", add: false),
        .. line.Entries("shoutsToAdd", RecordList.Spells, "Shout", add: true),
        .. line.Entries("shoutsToRemove", RecordList.Spells, "Shout", add: false),
        .. line.ValueActions([.. Numbers, .. Numbers.Select(n => n + "Mult")]),
        .. line.ValueActions(
            "skin", "voiceTypeMale", "voiceTypeFemale", "heightMale", "heightFemale", "weightMale", "weightFemale", "accelerationRate", "decelerationRate",
            "accelerationAngularRate", "aimAngleTolerance"),
    ];
}
