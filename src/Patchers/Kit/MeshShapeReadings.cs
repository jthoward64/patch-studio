// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using PatchStudio.Contract.MeshShape;

namespace PatchStudio.Patchers.Kit;

/// <summary>What measures read for one armor on a wearer of one sex.</summary>
/// <param name="Result">Each check's result.</param>
/// <param name="HeelHeight">How far a heels framework raises the wearer; null when none does or it is not known.</param>
public sealed record MeshShapeReadings(Func<MeshShapeCheck, MeshShapeResult> Result, Func<float?>? HeelHeight = null)
{
    private readonly ConcurrentDictionary<(ClothFilter Cloth, MeshShapeCheck Check), double?> _shares = new();

    /// <summary>The share of a check's rays that met cloth the filter counts, as <see cref="ClothFilter.Share"/> gives it, worked out once however many measures ask.</summary>
    /// <param name="cloth">Which cloth counts.</param>
    /// <param name="check">The check.</param>
    public double? Share(ClothFilter cloth, MeshShapeCheck check) => _shares.GetOrAdd((cloth, check), static (key, result) => key.Cloth.Share(result(key.Check)), Result);

    private readonly ConcurrentDictionary<MeshShapeCheck, ClothTally> _tallies = new();

    /// <summary>What a check's rays met, tallied in one pass however many statistics ask.</summary>
    /// <param name="check">The check.</param>
    public ClothTally Tally(MeshShapeCheck check) => _tallies.GetOrAdd(check, static (key, result) => ClothTally.Of(result(key).Hits), Result);
}
