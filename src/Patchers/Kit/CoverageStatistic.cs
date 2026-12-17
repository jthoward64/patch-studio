// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.MeshShape;

namespace PatchStudio.Patchers.Kit;

/// <summary>One statistic of the cloth a check's rays meet, as a learned model reads it.</summary>
/// <param name="Name">How a reason names it, such as "chest front".</param>
/// <param name="Check">The check.</param>
/// <param name="Statistic">What it reads.</param>
/// <remarks>A share is null when the skeleton lacks the check's bones; a distance, also when no ray meets the cloth it reads.</remarks>
public sealed record CoverageStatistic(string Name, MeshShapeCheck Check, ClothStatistic Statistic) : MeshShapeMeasure(Name)
{
    // cloth further off the skin than this hangs, nearer lies on it
    private const double Standoff = 1.5;

    private static readonly ClothFilter Swings = new(ClothOpacity.Visible) { Swinging = true };
    private static readonly ClothFilter Hangs = new(ClothOpacity.Visible, MinGap: Standoff);
    private static readonly ClothFilter Lies = new(ClothOpacity.Visible, MaxGap: Standoff);

    public override IReadOnlyList<MeshShapeCheck> Checks => [Check];

    public override double? Value(MeshShapeReadings readings)
    {
        return Statistic switch
        {
            ClothStatistic.Opaque => readings.Share(ClothFilter.Opaque, Check),
            ClothStatistic.Visible => readings.Share(ClothFilter.Visible, Check),
            ClothStatistic.Swinging => readings.Share(Swings, Check),
            ClothStatistic.Hanging => readings.Share(Hangs, Check),
            ClothStatistic.OnSkin => readings.Share(Lies, Check),
            ClothStatistic.CutOut => readings.Tally(Check).CutOut,
            ClothStatistic.Sheer => readings.Tally(Check).Sheer,
            ClothStatistic.GapLow => readings.Tally(Check).Gap(0.1),
            ClothStatistic.GapMid => readings.Tally(Check).Gap(0.5),
            ClothStatistic.GapHigh => readings.Tally(Check).Gap(0.9),
            ClothStatistic.Thickness => readings.Tally(Check).Thickness,
            ClothStatistic.SeeThrough => readings.Tally(Check).SeeThrough,
            _ => throw new ArgumentOutOfRangeException(nameof(readings), Statistic, null),
        };
    }

    public override string Describe(double? value) => Statistic switch
    {
        ClothStatistic.GapLow or ClothStatistic.GapMid or ClothStatistic.GapHigh or ClothStatistic.Thickness => Strings.FormatCoverageOffSkin(Name, Units(value, Strings.CoverageUnknown)),
        ClothStatistic.SeeThrough => Strings.FormatCoverageSeeThrough(Name, Percent(value)),
        _ => Strings.FormatCoverageCovered(Name, Percent(value)),
    };
}
