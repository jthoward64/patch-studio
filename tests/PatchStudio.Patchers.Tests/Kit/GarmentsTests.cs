// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Coverage;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class GarmentsTests
{
    public static TheoryData<double, double> ChestAndBelly { get; } = Shares();

    [Theory]
    [MemberData(nameof(ChestAndBelly))]
    public void CoveredBreastsAreATopOrABraNeverBoth(double chest, double belly)
    {
        var readings = Readings(new() { [BodyChecks.BreastSkin] = 1, [BodyChecks.ChestSkin] = chest, [BodyChecks.BellySkin] = belly });

        var top = Garments.Top(MaleFemaleGender.Female).All(t => t.Holds(t.Measure.Value(readings)));
        var bra = Garments.Bra(0, 1).All(t => t.Holds(t.Measure.Value(readings)));

        top.ShouldNotBe(bra);
        top.ShouldBe(Math.Max(chest, belly) >= Garments.TopBeyondBreasts);
    }

    private static TheoryData<double, double> Shares()
    {
        var data = new TheoryData<double, double>();
        foreach (var chest in Enumerable.Range(0, 11).Select(i => i / 10d))
        {
            foreach (var belly in new[] { 0, 0.2, 0.3, 0.6 })
            {
                data.Add(chest, belly);
            }
        }
        return data;
    }

    private static CoverageReadings Readings(Dictionary<CoverageCheck, double> shares) =>
        new(check => new CoverageResult(check, [.. Enumerable.Range(0, 10).Select(i => Hit(i < Math.Round(shares.GetValueOrDefault(check) * 10)))]));

    private static RayHit Hit(bool blocked) =>
        new(new CoverageRay(Vector3.Zero, Vector3.UnitY, 0, 1), blocked ? 0.5f : null, blocked ? "Cloth" : null, blocked ? new HitAlpha(false, false, 0, null) : null);
}
