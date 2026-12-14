// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>A Trait for each change some Complex Sorter plugins' rules make, in the category of the first plugin making it.</summary>
internal static class CsTraits
{
    public static IReadOnlyList<ITrait> For(IEnumerable<(CsEdit Edit, CsPlugin Plugin)> edits, CsTargets targets) =>
    [
        .. edits.GroupBy(e => e.Edit.Trait, StringComparer.Ordinal).Select(g =>
            new CsActionTrait(
                new TraitInfo(g.Key, DisplayNames.FromEditorId(g.First().Edit.EditorId), Description(g.First().Edit, g.First().Plugin.Name), g.First().Plugin.Name),
                g.First().Edit, targets, Types(g.Select(e => e.Edit.RecordType)))),
    ];

    private static string Description(CsEdit edit, string plugin) => edit switch
    {
        { Kind: CsEditKind.Keyword } => Strings.FormatActionKeyword(plugin),
        { Kind: CsEditKind.AttachParentSlot } => Strings.FormatActionSlot(plugin),
        { Link: RecordLink.WorkbenchKeyword } => Strings.FormatActionWorkbench(plugin),
        _ => Strings.FormatActionNamingRule(plugin),
    };

    // the host's names of the record types the rules' sections sort
    private static HashSet<string> Types(IEnumerable<string> signatures) =>
        [.. signatures.SelectMany(s => s == CsPath.AnyType ? CsRecordTypes.All : [s]).SelectMany(CsRecordTypes.Names)];
}
