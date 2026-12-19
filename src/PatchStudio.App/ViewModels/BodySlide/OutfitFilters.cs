// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Projects.Filters;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>The outfit list's filters: its search and chips.</summary>
internal sealed class OutfitFilters : RowFilters<OutfitRow>
{
    protected override IReadOnlyList<FilterKind> Kinds => OutfitFilterKinds.All;

    protected override object Alike(OutfitRow row) => (row.Membership, row.InLayer, row.IsTied);

    protected override IEnumerable<object> KeysOf(FilterKind kind, OutfitRow row) => OutfitFilterKinds.KeysOf(kind, row);

    protected override bool Has(OutfitRow row, FilterOffer value) => OutfitFilterKinds.Has(row, value);

    protected override bool Holds(OutfitRow row, string search) =>
        row.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase) || row.File.Contains(search, StringComparison.CurrentCultureIgnoreCase);
}
