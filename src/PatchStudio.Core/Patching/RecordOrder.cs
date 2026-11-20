// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Patching;

/// <summary>Where a record's outcome sits among the others: by the place of the first step applying to it, then where that step finds it.</summary>
/// <param name="Place">The first applying step's place; no two steps share one.</param>
/// <param name="Ordinal">The record's index among the records the step names, or among the records of its types, in their order.</param>
internal readonly record struct RecordOrder(IReadOnlyList<int> Place, int Ordinal) : IComparable<RecordOrder>
{
    public int CompareTo(RecordOrder other)
    {
        for (var i = 0; i < Math.Min(Place.Count, other.Place.Count); i++)
        {
            if (Place[i] != other.Place[i])
            {
                return Place[i].CompareTo(other.Place[i]);
            }
        }
        return Place.Count != other.Place.Count ? Place.Count.CompareTo(other.Place.Count) : Ordinal.CompareTo(other.Ordinal);
    }
}
