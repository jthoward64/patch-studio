// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.ViewModels.Projects.Filters;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Where the user left off in a project, kept for the next time it opens.</summary>
/// <param name="Records">The record list.</param>
/// <param name="Selection">The Traits tab following the selection.</param>
/// <param name="Kept">The kept Traits tabs, in the order opened.</param>
/// <param name="Active">The index in <paramref name="Kept"/> of the Traits tab in front; null for the selection's.</param>
/// <param name="Layer">The ID of the layer edits go into; null for the one a project opens with.</param>
internal sealed record LeftOff(RecordsLeftOff Records, TabLeftOff Selection, IReadOnlyList<KeptLeftOff> Kept, int? Active, string? Layer);

/// <param name="Kind">The record type listed; null for none.</param>
/// <param name="Filter">The chips and how records sharing meshes are grouped.</param>
/// <param name="Search">The search typed.</param>
/// <param name="Selected">The selected records, those stacked under them included.</param>
/// <param name="Focused">The selected record focused.</param>
/// <param name="Top">The record at the top of the list.</param>
/// <param name="Sort">How the list is sorted; null for the order read.</param>
internal sealed record RecordsLeftOff(string? Kind, SavedFilter Filter, string Search, IReadOnlyList<FormKey> Selected, FormKey? Focused, FormKey? Top, ColumnSort? Sort);

/// <param name="View">How the tab shows its records.</param>
/// <param name="ForMen">Whether the Outfit view asks men's answers.</param>
/// <param name="Sync">Whether the Outfit view writes women's and men's answers alike.</param>
internal sealed record TabLeftOff(TraitsDocumentView View, bool ForMen, bool Sync);

/// <param name="Kind">The record type the records were listed as.</param>
/// <param name="Records">The records the tab was opened on.</param>
/// <param name="Tab">How it shows them.</param>
internal sealed record KeptLeftOff(string Kind, IReadOnlyList<FormKey> Records, TabLeftOff Tab);

/// <param name="Column">The column's id.</param>
/// <param name="Descending">Whether it sorts high to low.</param>
internal sealed record ColumnSort(string Column, bool Descending);
