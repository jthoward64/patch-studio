// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo.Folders;

/// <summary>object_races.cpp: one scan by names and keywords, then exclusions and a chance roll.</summary>
internal sealed class Race : RobCoFolder
{
    private static readonly string[] Positive = ["filterByRaces", "filterByKeywords", "filterByKeywordsOr"];

    public override string Name => "race";

    public override string Switch => "iEnableRacePatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Race"];

    public override string Filter => "filterByRaces";

    public override IEnumerable<Rule> Read(RobCoLineReader line)
    {
        var positive = new[] { line.Listed(Filter) ? line.Named(Filter) : null, line.KeywordGroup("filterByKeywords", "filterByKeywordsOr") };
        var everything = !Positive.Any(line.Listed);
        var filter = line.Scan(RecordTypes, positive, everything, [line.AnyKeyword("filterByKeywordsExcluded"), line.Named("filterByRacesExcluded")]);
        return One(RuleFilters.All(filter, Roll(line.Text)),
        [
            .. line.UnmodelledActions("changeAVIFS"),
            .. line.AddKeywords("keywordsToAdd"),
            .. line.RemoveKeywords("keywordsToRemove"),
            // object_races.cpp:294-306
            .. line.Entries("spellsToAdd", RecordList.Spells, "Spell", add: true),
        ]);
    }

    /// <summary>The <c>chance</c> roll, <c>rand 1..100 &gt; chance</c> dropping the record; null without one.</summary>
    public static RuleFilter? Roll(RobCoText text) => text.Squeezed("chance") is { } chance && CNumbers.Stoi(chance).Value is { } percent ? new Chance(percent) : null;
}
