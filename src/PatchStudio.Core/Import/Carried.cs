// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Import;

public enum CarriedKind
{
    NewRecords,
    Field,
    ChangedEntries,
    RemovedEntries,
    RemovedFormListEntries,
}

/// <summary>A change to a record that no Edit kind covers.</summary>
/// <param name="Kind">What changed.</param>
/// <param name="Field">For <see cref="CarriedKind.Field"/>, the field's name as Mutagen's record class has it.</param>
public sealed record CarriedChange(CarriedKind Kind, string? Field = null);

/// <summary>A change a plugin makes that no Edit covers, kept as written and not editable.</summary>
/// <param name="RecordType">The records' type; null for <see cref="CarriedKind.NewRecords"/>.</param>
/// <param name="Change">What changed.</param>
/// <param name="Count">How many records make it.</param>
public sealed record Carried(string? RecordType, CarriedChange Change, int Count) : Problem;
