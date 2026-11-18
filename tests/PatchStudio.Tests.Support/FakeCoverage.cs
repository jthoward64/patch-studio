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

    public IReadOnlyList<CoverageResult>? Check(IRecordContext record, MaleFemaleGender sex, IReadOnlyList<CoverageCheck> checks) =>
        Count == 0 ? null : [.. checks.Select(c => Result(c, this.GetValueOrDefault(c)))];

    /// <summary>A check's result with that share of its rays meeting opaque cloth half a unit out.</summary>
    public static CoverageResult Result(CoverageCheck check, double share) => new(check, [.. Enumerable.Range(0, Rays).Select(i => Hit(i < Math.Round(share * Rays)))]);

    private static RayHit Hit(bool blocked) =>
        new(new CoverageRay(Vector3.Zero, Vector3.UnitY, 0, 1), blocked ? 0.5f : null, blocked ? "Cloth" : null, blocked ? new HitAlpha(false, false, 0, null) : null);
}
