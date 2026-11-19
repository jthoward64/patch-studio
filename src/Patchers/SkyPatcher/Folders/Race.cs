// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>race.cpp: keywords, editor IDs, skeleton paths and voices; the game keeps races' editor IDs.</summary>
internal sealed class Race : ScanFolder
{
    private static readonly (string Key, RecordField Field)[] Numbers =
    [
        ("baseMass", RecordField.Mass), ("baseCarryweight", RecordField.CarryWeight), ("startingHealth", RecordField.StartingHealth),
        ("startingStamina", RecordField.StartingStamina), ("startingMagicka", RecordField.StartingMagicka), ("regenHealth", RecordField.HealthRegen),
        ("regenStamina", RecordField.StaminaRegen), ("regenMagicka", RecordField.MagickaRegen), ("damageUnarmed", RecordField.UnarmedDamage),
        ("reachUnarmed", RecordField.UnarmedReach),
    ];

    private static readonly (string Key, RecordField Field)[] Build =
    [
        ("heightMale", RecordField.MaleHeight), ("heightFemale", RecordField.FemaleHeight), ("weightMale", RecordField.MaleWeight),
        ("weightFemale", RecordField.FemaleWeight), ("accelerationRate", RecordField.AccelerationRate), ("decelerationRate", RecordField.DecelerationRate),
        ("accelerationAngularRate", RecordField.AngularAccelerationRate), ("aimAngleTolerance", RecordField.AimAngleTolerance),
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
        [.. Before(line), .. line.ListActions("keywordToAddIfKeywordsEIDDoesNotContain"), .. After(line)];

    // each part~keyword adds the keyword unless a keyword the race carries by then has the part in its editor ID, in any case (race.cpp:709-731);
    // checked step by step as the race stands, which holds only while the line's own filter reads no keyword
    protected override IEnumerable<(RuleFilter? Condition, IEnumerable<Change> Changes)> Steps(SkyPatcherLineReader line, RuleFilter filter)
    {
        var entries = line.Text.Entries("keywordToAddIfKeywordsEIDDoesNotContain");
        if (entries.Count == 0 || RuleFilters.Leaves(filter).Any(f => f is HasKeyword or TextMatches { Source: TextSource.KeywordEditorIds }))
        {
            return base.Steps(line, filter);
        }
        return
        [
            (null, Before(line)),
            .. entries.Where(e => e.Length >= 2).Select(e => (Part: e[0], Keyword: SkyPatcherForms.Keyword(e[1], line.Modlist))).Where(e => e.Keyword is not null).Select(e =>
                ((RuleFilter?)new Negated(new TextMatches(TextSource.KeywordEditorIds, TextMatch.Contains, e.Part, TextCase.AsciiInsensitive)),
                (IEnumerable<Change>)[new AddKeyword(new KeywordForm(e.Keyword!.Value))])),
            (null, After(line)),
        ];
    }

    private static IEnumerable<Change> Before(SkyPatcherLineReader line) => [.. line.ListActions("changeStats"), .. line.AddKeywords()];

    private static IEnumerable<Change> After(SkyPatcherLineReader line) =>
    [
        .. line.RemoveKeywords(),
        // race.cpp:748-820
        .. line.Entries("spellsToAdd", RecordList.Spells, "Spell", add: true),
        .. line.Entries("spellsToRemove", RecordList.Spells, "Spell", add: false),
        .. line.Entries("levSpellsToAdd", RecordList.Spells, "LeveledSpell", add: true),
        .. line.Entries("levSpellsToRemove", RecordList.Spells, "LeveledSpell", add: false),
        .. line.Entries("shoutsToAdd", RecordList.Spells, "Shout", add: true),
        .. line.Entries("shoutsToRemove", RecordList.Spells, "Shout", add: false),
        // std::stof into the race's data, every value set before any is multiplied (race.cpp:835-994, 1049-1110)
        .. Numbers.SelectMany(n => line.Set(n.Key, n.Field, CNumbers.Stof)),
        .. Numbers.SelectMany(n => line.Multiply(n.Key + "Mult", n.Field, CNumbers.Stof)),
        .. line.ValueActions("skin", "voiceTypeMale", "voiceTypeFemale"),
        .. Build.SelectMany(n => line.Set(n.Key, n.Field, CNumbers.Stof)),
    ];
}
