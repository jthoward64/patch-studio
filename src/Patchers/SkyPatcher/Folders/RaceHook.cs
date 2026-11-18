// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>race.cpp's hook: attack data changed as each race loads, before any other folder; named races still pass the exclusions.</summary>
internal sealed class RaceHook : SkyPatcherFolder
{
    public override string Name => "raceHook";

    public override string Switch => "iEnableRaceHookPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Race"];

    public override IEnumerable<Rule> Read(SkyPatcherLineReader line)
    {
        var keywords = line.Group("filterByKeywords", "filterByKeywordsOr", line.HasKeyword);
        var filter = SkyPatcherLineReader.All(
            SkyPatcherLineReader.Types(RecordTypes),
            line.ModNames(),
            new AnyOf(
            [
                line.Named("filterByRaces"),
                .. keywords is null ? [] : new[] { keywords },
                .. line.Listed("filterByRaces") || keywords is not null ? [] : new[] { SkyPatcherLineReader.Everything },
            ]),
            new Negated(line.AnyOf("filterByKeywordsExcluded", line.HasKeyword)),
            new Negated(line.Named("filterByRacesExcluded")));
        return One(filter, line.ListActions("attackDataToAdd", "attackDataToRemove", "attackDataToChange"));
    }
}
