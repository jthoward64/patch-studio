// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Records of a kind to show the Traits of.</summary>
/// <param name="Rows">The records, all listed as one type.</param>
internal sealed record TraitsTarget(IReadOnlyList<RecordRowViewModel> Rows)
{
    /// <summary>The type the records were listed as; null with none.</summary>
    public RecordKind? Kind => Rows is [var first, ..] ? first.Kind : null;
}
