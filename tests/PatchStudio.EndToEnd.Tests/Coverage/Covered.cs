// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Coverage;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests.Coverage;

/// <summary>How much of a region a woman's armor hides, from fans cast front and back across its middle.</summary>
internal static class Covered
{
    private static IReadOnlyList<CoverageCheck> Around(BodyRegion region) =>
    [
        new(new BodyPoint(region), new Aim(0), new Fan(60, 7)),
        new(new BodyPoint(region), new Aim(180), new Fan(60, 7)),
    ];

    /// <returns>The share of rays that met the armor, 0 to 1.</returns>
    public static double Share(ICoverage coverage, IRecordContext armor, BodyRegion region) => Hits(coverage, armor, region).Average(h => h.Blocked ? 1d : 0d);

    /// <returns>The share of rays that crossed the wearer's skin, 0 to 1.</returns>
    public static double Skin(ICoverage coverage, IRecordContext armor, BodyRegion region) => Hits(coverage, armor, region).Average(h => h.Skin is null ? 0d : 1d);

    /// <returns>Whether the wearer's skeleton has the region's bones.</returns>
    public static bool Reaches(ICoverage coverage, IRecordContext armor, BodyRegion region) =>
        coverage.Check(armor, MaleFemaleGender.Female, Around(region)).ShouldNotBeNull().All(r => r.Hits is not null);

    private static List<RayHit> Hits(ICoverage coverage, IRecordContext armor, BodyRegion region) =>
        [.. coverage.Check(armor, MaleFemaleGender.Female, Around(region)).ShouldNotBeNull().SelectMany(r => r.Hits.ShouldNotBeNull($"{region} has no bones"))];
}
