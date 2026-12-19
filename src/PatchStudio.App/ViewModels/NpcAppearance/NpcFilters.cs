// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Projects.Filters;

namespace PatchStudio.ViewModels.NpcAppearance;

/// <summary>The NPC list's filters: its search and chips.</summary>
internal sealed class NpcFilters : RowFilters<NpcRow>
{
    protected override IReadOnlyList<FilterKind> Kinds => NpcFilterKinds.All;

    protected override object Alike(NpcRow row) => row;

    protected override IEnumerable<object> KeysOf(FilterKind kind, NpcRow row) => NpcFilterKinds.KeysOf(kind, row);

    protected override bool Holds(NpcRow row, string search) =>
        row.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase) || row.EditorId.Contains(search, StringComparison.CurrentCultureIgnoreCase);
}
