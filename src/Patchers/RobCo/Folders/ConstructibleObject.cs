// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.RobCo.Folders;

/// <summary>object_cobjs.cpp: named recipes outright, then a scan by workbench and category keywords; no exclusions.</summary>
internal sealed class ConstructibleObject : RobCoFolder
{
    public override string Name => "constructibleObject";

    public override string Switch => "iEnableConstructibleObjectPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["ConstructibleObject"];

    public override string Filter => "filterByCobjs";

    public override IEnumerable<Rule> Read(RobCoLineReader line)
    {
        var keyed = line.Listed("filterByWorkbenchKeywordsOr") || line.Listed("filterByCategoryKeywordsOr");
        var scan = line.Listed(Filter) && !keyed
            ? null
            : line.Scan(
                RecordTypes,
                [line.Listed("filterByWorkbenchKeywordsOr") ? line.UnmodelledFilter("filterByWorkbenchKeywordsOr") : null, line.Listed("filterByCategoryKeywordsOr") ? line.UnmodelledFilter("filterByCategoryKeywordsOr") : null],
                !line.Listed(Filter) && !keyed,
                []);
        return One(line.NamedOrScan(RecordTypes, Filter, scan), [.. RobCoLinks.Read(line, "workbenchKeyword", RecordLink.WorkbenchKeyword), .. line.UnmodelledActions("categoryKeywordsToRemove", "categoryKeywordsToAdd")]);
    }
}
