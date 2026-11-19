// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>cobj.cpp: keyword filters test the created item, and keyword actions change it, so neither is the recipe's own.</summary>
internal sealed class ConstructibleObject : ScanFolder
{
    public override string Name => "constructibleObject";

    public override string Switch => "iEnableConstructibleObjectPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["ConstructibleObject"];

    public override string Filter => "filterByCobjs";

    protected override bool Keywords => false;

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) =>
    [
        Pair(line, "filterByKeywords", "filterByKeywordsOr"),
        Given(line.ListFilter("filterByWorkBenchKeywords")),
        Pair(line, "filterByIngredients", "filterByIngredientsOr"),
    ];

    protected override IEnumerable<RuleFilter?> OwnExclusions(SkyPatcherLineReader line) =>
    [
        line.ListFilter("filterByKeywordsExcluded"),
        line.ListFilter("filterByWorkbenchKeywordsExcluded"),
        line.ListFilter("filterWorkbenchKeywordsExcluded"),
        line.ListFilter("filterByIngredientsExcluded"),
    ];

    protected override IEnumerable<RuleFilter?> Restrictions(SkyPatcherLineReader line) => [line.ListFilter("restrictToKeywords")];

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        .. line.ValueActions("clear"),
        .. line.ListActions("removeFromCobjsByCount", "removeFromCobjs", "addToCobjs", "addToCobjsAdjusted", "replaceInCobjs", "changeCobjsCount", "changeCobjsCountByMult"),
        .. SkyPatcherLinks.Read(line, "workbenchKeyword", RecordLink.WorkbenchKeyword),
        .. line.ValueActions("createdObject", "count", "countMult"),
        .. line.ListActions("keywordsToAdd", "keywordsToRemove"),
    ];

    private static (bool Given, RuleFilter? Group) Pair(SkyPatcherLineReader line, string all, string any) =>
        line.Listed(all) || line.Listed(any) ? (true, RuleFilters.All(line.ListFilter(all), line.ListFilter(any))) : (false, null);
}
