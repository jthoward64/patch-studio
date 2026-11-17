// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Patching;

/// <summary>What the selected records hold in each field the user can set by hand, as the distinct values across them.</summary>
/// <param name="Names">Their names, without tags; null for a record without one.</param>
/// <param name="Prefixes">The tag their manual Edits put before the name; null where they put none.</param>
/// <param name="Suffixes">The tag their manual Edits put after the name; null where they put none.</param>
/// <param name="Fields">Each field's values among the records that have it; a field none of them has is left out.</param>
public sealed record ManualState(
    IReadOnlySet<string?> Names, IReadOnlySet<string?> Prefixes, IReadOnlySet<string?> Suffixes, IReadOnlyDictionary<RecordField, IReadOnlySet<double>> Fields)
{
    public static ManualState None { get; } = new(new HashSet<string?>(), new HashSet<string?>(), new HashSet<string?>(), new Dictionary<RecordField, IReadOnlySet<double>>());
}
