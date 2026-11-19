// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Coverage;

namespace PatchStudio.Tests.Support;

/// <summary>Coverage read from a table of each check's share of rays meeting cloth; checks not in it meet none, and an empty table is an armor with no mesh.</summary>
public sealed class FakeCoverage : Dictionary<CoverageCheck, double>, ICoverage
{
    // enough that shares step by 5%
    private const int Rays = 20;

    /// <summary>How far each check's cloth stands off the skin its rays cross; a check not in it crosses no skin.</summary>
    public Dictionary<CoverageCheck, float> Gaps { get; init; } = [];

    /// <summary>Checks whose cloth is modelled solid, each ray leaving it again; others meet single sheets.</summary>
    public HashSet<CoverageCheck> Solid { get; init; } = [];

    /// <summary>How far a heels framework raises the wearer; none by default.</summary>
    public float? Heel { get; init; }

    public float? HeelHeight(IRecordContext record, MaleFemaleGender sex) => Count == 0 ? null : Heel;

    public IReadOnlyList<CoverageResult>? Check(IRecordContext record, MaleFemaleGender sex, IReadOnlyList<CoverageCheck> checks) =>
        Count == 0 ? null : [.. checks.Select(c => Result(c, this.GetValueOrDefault(c), Gaps.TryGetValue(c, out var gap) ? gap : null, Solid.Contains(c)))];

    /// <summary>A check's result with that share of its rays meeting opaque cloth half a unit out, or that gap beyond the skin, and leaving it half a unit on where solid.</summary>
    public static CoverageResult Result(CoverageCheck check, double share, float? gap = null, bool solid = false) =>
        new(check, [.. Enumerable.Range(0, Rays).Select(i => Hit(i < Math.Round(share * Rays), gap, solid))]);

    private static RayHit Hit(bool blocked, float? gap, bool solid)
    {
        var distance = blocked ? gap ?? 0.5f : (float?)null;
        return new(new CoverageRay(Vector3.Zero, Vector3.UnitY, 0, 1), distance, blocked ? "Cloth" : null, blocked ? new HitAlpha(false, false, 0, null) : null, gap is null ? null : 0, solid ? distance + 0.5f : null);
    }
}
