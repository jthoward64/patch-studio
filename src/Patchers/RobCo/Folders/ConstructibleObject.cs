// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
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
                // the workbench keyword is one, or a category keyword is one, of those named (object_cobjs.cpp:71-112)
                [
                    line.Listed("filterByWorkbenchKeywordsOr") ? new AnyOf([.. line.Keywords("filterByWorkbenchKeywordsOr").Select(k => (RuleFilter)new LinksTo(RecordLink.WorkbenchKeyword, k))]) : null,
                    line.Listed("filterByCategoryKeywordsOr") ? new AnyOf([.. line.Keywords("filterByCategoryKeywordsOr").Select(k => (RuleFilter)new InList(RecordList.Categories, k))]) : null,
                ],
                !line.Listed(Filter) && !keyed,
                []);
        // removals before additions (object_cobjs.cpp:233-277)
        return One(line.NamedOrScan(RecordTypes, Filter, scan),
        [
            .. RobCoLinks.Read(line, "workbenchKeyword", RecordLink.WorkbenchKeyword),
            .. line.Keywords("categoryKeywordsToRemove").Select(k => new RemoveEntry(RecordList.Categories, k)),
            .. line.Keywords("categoryKeywordsToAdd").Select(k => new AddEntry(RecordList.Categories, k)),
        ]);
    }
}
