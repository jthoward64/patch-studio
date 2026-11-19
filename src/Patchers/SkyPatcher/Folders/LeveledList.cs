// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>leveledlist.cpp: named item and NPC lists, every list of a kind, or item lists by editor ID; no plugin check, no deleted check.</summary>
internal sealed class LeveledList : SkyPatcherFolder
{
    public override string Name => "leveledList";

    public override string Switch => "iEnableLeveledListPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["LeveledItem", "LeveledNpc"];

    public override string Filter => "filterByLLs";

    public override string FilterOf(string recordType) => recordType == "LeveledNpc" ? "filterByLLNPCs" : Filter;

    public override IEnumerable<Rule> Read(SkyPatcherLineReader line)
    {
        // whole-list selections take only lists of at most 120 entries, which the rule cannot see
        var small = new FrameworkFilter(SkyPatcherFramework.Id, "entries", "<=120");
        var items = new RecordTypeIs("LeveledItem");
        var editorIds = line.Group("filterByEditorIdContains", "filterByEditorIdContainsOr", line.EditorIdContains);
        var filter = new AnyOf(
        [
            RuleFilters.All(items, line.Named(Filter)),
            RuleFilters.All(new RecordTypeIs("LeveledNpc"), line.Named(FilterOf("LeveledNpc"))),
            .. On(line, "noFilterLL") ? [RuleFilters.All(items, small)] : Array.Empty<RuleFilter>(),
            .. editorIds is null ? [] : new[]
            {
                RuleFilters.All(items, small, editorIds, new Negated(line.AnyOf("filterByEditorIdContainsExcluded", line.EditorIdContains))),
            },
            .. On(line, "noFilterLLNPC") ? [RuleFilters.All(new RecordTypeIs("LeveledNpc"), small)] : Array.Empty<RuleFilter>(),
        ]);
        return One(filter,
        [
            .. line.ListActions("formsToReplace", "removeFromLLs", "removeObjectsByKeyword"),
            .. line.ValueActions("clear", "calcForLevel", "calcEachItem", "calcLevelAndEachItem", "calcUseAll", "clearFlags"),
            .. Distributions.Leveled(line, "addToLLs"),
            .. line.ListActions("addOnceToLLs"),
            .. line.ValueActions("chanceGlobal", "chanceNone"),
            .. line.ListActions("objectMultCount"),
        ]);
    }

    // noFilterLL=... anywhere in the line, any case; on for true or yes (leveledlist.cpp:50-88)
    private static bool On(SkyPatcherLineReader line, string key) =>
        Patterns.Of(Regex.Escape(key) + @"\s*=([^:]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant).Match(line.Text.Line) is { Success: true } match
        && CText.Trim(match.Groups[1].Value) is var value
        && (value.Equals("true", StringComparison.OrdinalIgnoreCase) || value.Equals("yes", StringComparison.OrdinalIgnoreCase));
}
