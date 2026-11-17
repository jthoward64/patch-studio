// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract;

/// <summary>A patcher's option on a record, expanding to Edits.</summary>
public interface ITrait
{
    /// <summary>Identity, description and grouping.</summary>
    TraitInfo Info { get; }

    /// <summary>Whether the Trait can be applied to the record at all.</summary>
    bool AppliesTo(IRecordContext record);

    /// <summary>The Edits applying the Trait makes; derived each time, so a new patcher version can change them.</summary>
    IEnumerable<Edit> Expand(IRecordContext record);
}
