// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;

namespace PatchStudio.Core.Patching;

/// <summary>
/// Work over records spread across threads one record at a time, as one record can cost a hundred times another, with results in the records' order; one
/// thread per physical core, as a core's second thread adds little to it.
/// </summary>
internal static class RecordsInParallel
{
    public static ParallelQuery<T> Of<T>(IReadOnlyList<T> records, CancellationToken cancel) =>
        Partitioner.Create(records, EnumerablePartitionerOptions.NoBuffering).AsParallel().AsOrdered().WithDegreeOfParallelism(PhysicalCores.Count).WithCancellation(cancel);
}
