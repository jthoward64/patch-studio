// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Patching;

/// <summary>Where a record's outcome sits among the others: by the first step applying to it, then where that step finds it.</summary>
/// <param name="First">The first step applying to it.</param>
/// <param name="Ordinal">The record's index among the records the step names, or among the records of its types, in their order.</param>
internal readonly record struct RecordOrder(ReplayStep First, int Ordinal)
{
    /// <summary>Orders by the steps' positions now.</summary>
    /// <param name="positions">Each step's position.</param>
    public static IComparer<RecordOrder> By(IReadOnlyDictionary<ReplayStep, int> positions) =>
        Comparer<RecordOrder>.Create((a, b) => positions[a.First].CompareTo(positions[b.First]) is var byStep and not 0 ? byStep : a.Ordinal.CompareTo(b.Ordinal));
}
