// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Projects;

/// <summary>What a layer leaves out: a whole record, or the part of a record a change decides, whatever value the layer gives it.</summary>
/// <param name="Record">The record.</param>
/// <param name="Change">A change deciding the part left out; null to leave the whole record out.</param>
public sealed record MaskEntry(FormKey Record, Change? Change = null)
{
    /// <summary>The part left out; null for the whole record.</summary>
    public ChangePart? Part => Change is null ? null : ChangeParts.Of(Change);

    /// <inheritdoc/>
    public bool Equals(MaskEntry? other) => other is not null && Record == other.Record && Part == other.Part && (Change is null) == (other.Change is null);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Record, Part);
}
