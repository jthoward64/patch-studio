// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>A Trait for each change the active Complex Sorter plugins' rules make, in the category of the first plugin making it.</summary>
internal static class CsTraits
{
    public static IReadOnlyList<ITrait> For(CsRuleBook book, IModlistContext modlist) =>
    [
        .. book.Edits.GroupBy(e => e.Edit.Trait, StringComparer.Ordinal).Select(g => Trait(g.First().Edit, g.First().Plugin.Name, Types(g.Select(e => e.Edit.RecordType)), modlist)),
    ];

    private static ITrait Trait(CsEdit edit, string plugin, IReadOnlySet<string> types, IModlistContext modlist)
    {
        var info = new TraitInfo(edit.Trait, DisplayNames.FromEditorId(edit.EditorId), Description(edit, plugin), plugin);
        return edit.Kind switch
        {
            CsEditKind.Keyword => new KeywordTrait(info, new KeywordForm(edit.Target), types, [], modlist),
            CsEditKind.AttachParentSlot => new CsSlotTrait(info, edit.Target, types),
            _ => new LinkTrait(info, edit.Link!.Value, edit.Target, types),
        };
    }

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
