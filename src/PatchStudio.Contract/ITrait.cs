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

    /// <summary>Record types, as <see cref="IRecordContext.RecordType"/> names them, whose records <see cref="AppliesTo"/> can accept; null for any type.</summary>
    IReadOnlySet<string>? RecordTypes => null;

    /// <summary>The Edits applying the Trait makes; derived each time, so a new patcher version can change them.</summary>
    IEnumerable<Edit> Expand(IRecordContext record);

    /// <summary>Whether the record already has what the Trait gives, such as its keyword.</summary>
    /// <param name="record">The record with the project's Edits applied.</param>
    bool IsPresent(IRecordContext record) => false;

    /// <summary>
    /// The record types the load order uses it on, of those it applies to; empty when it uses it on none. Null when unknown or when
    /// it applies to one type only.
    /// </summary>
    IReadOnlySet<string>? UsedOn => null;
}
