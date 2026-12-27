// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Lists the same Edit on several records as one row, its records under it while open.</summary>
internal static class EditGroups
{
    /// <param name="edits">The Edits, one on one record each.</param>
    /// <param name="open">Edits whose group is open.</param>
    public static IReadOnlyList<EditRowViewModel> Of(IReadOnlyList<EditRowViewModel> edits, IReadOnlySet<EditKey> open) =>
    [
        .. edits.GroupBy(e => (e.Made.Edit.Change, e.From, e.Mod, e.File, e.Tip, e.IsManual, e.Key.Layer, e.Key.Trait)).SelectMany(group => Rows([.. group], open)),
    ];

    /// <summary>The rows standing for what was selected in the rows before, and nothing more.</summary>
    /// <param name="rows">The rows now.</param>
    /// <param name="before">The rows selected before.</param>
    public static IReadOnlyList<EditRowViewModel> Selected(IReadOnlyList<EditRowViewModel> rows, IReadOnlyList<EditRowViewModel> before)
    {
        HashSet<EditKey> alone = [.. before.Where(r => !r.IsGroup).Select(r => r.Key)];
        HashSet<EditKey> grouped = [.. before.SelectMany(r => r.Members).Select(m => m.Key)];
        List<EditRowViewModel> selected = [];
        var whole = false;
        foreach (var row in rows)
        {
            whole = row.IsMember ? whole : row.Edits.All(e => grouped.Contains(e.Key));
            // a group selected whole stands for its records, which need no selecting too
            if (row.IsGroup ? whole : alone.Contains(row.Key) || (grouped.Contains(row.Key) && !(row.IsMember && whole)))
            {
                selected.Add(row);
            }
        }
        return selected;
    }

    private static IReadOnlyList<EditRowViewModel> Rows(IReadOnlyList<EditRowViewModel> same, IReadOnlySet<EditKey> open)
    {
        var records = same.DistinctBy(e => e.Key.Record).Count();
        if (records == 1)
        {
            return same;
        }
        var name = Formats.Format(Formats.EditsGroup, records);
        var isOpen = same.Any(e => open.Contains(e.Key));
        IReadOnlyList<EditRowViewModel> members = [.. same.Select(e => e with { Under = name })];
        var group = same[0] with { Record = name, Members = members, IsOpen = isOpen, Key = same[0].Key with { Groups = true } };
        return isOpen ? [group, .. members] : [group];
    }
}
