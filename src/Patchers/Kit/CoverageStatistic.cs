// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Coverage;

namespace PatchStudio.Patchers.Kit;

/// <summary>One statistic of the cloth a check's rays meet, as a learned model reads it.</summary>
/// <param name="Name">How a reason names it, such as "chest front".</param>
/// <param name="Check">The check.</param>
/// <param name="Statistic">What it reads.</param>
/// <remarks>A share is null when the skeleton lacks the check's bones; a distance, also when no ray meets the cloth it reads.</remarks>
public sealed record CoverageStatistic(string Name, CoverageCheck Check, ClothStatistic Statistic) : CoverageMeasure(Name)
{
    // cloth further off the skin than this hangs, nearer lies on it
    private const double Standoff = 1.5;

    private static readonly ClothFilter Swings = new(ClothOpacity.Visible) { Swinging = true };
    private static readonly ClothFilter Hangs = new(ClothOpacity.Visible, MinGap: Standoff);
    private static readonly ClothFilter Lies = new(ClothOpacity.Visible, MaxGap: Standoff);

    public override IReadOnlyList<CoverageCheck> Checks => [Check];

    public override double? Value(CoverageReadings readings)
    {
        var hits = readings.Result(Check).Hits;
        return Statistic switch
        {
            ClothStatistic.Opaque => readings.Share(ClothFilter.Opaque, Check),
            ClothStatistic.Visible => readings.Share(ClothFilter.Visible, Check),
            ClothStatistic.Swinging => readings.Share(Swings, Check),
            ClothStatistic.Hanging => readings.Share(Hangs, Check),
            ClothStatistic.OnSkin => readings.Share(Lies, Check),
            ClothStatistic.CutOut => Share(hits, h => h.CutOut is not null),
            ClothStatistic.Sheer => Share(hits, h => h.Sheer is not null),
            ClothStatistic.GapLow => Gap(hits, 0.1),
            ClothStatistic.GapMid => Gap(hits, 0.5),
            ClothStatistic.GapHigh => Gap(hits, 0.9),
            ClothStatistic.Thickness => Mean(hits?.Where(h => h.Distance is not null && h.Through is not null).Select(h => (double)(h.Through!.Value - h.Distance!.Value))),
            ClothStatistic.SeeThrough => Mean(hits?.Where(h => h.Drawn is not null || h.CutOut is not null).Select(h => h.Sheer?.Alpha.Transparency ?? (h.Blocked ? h.Alpha?.Transparency ?? 0 : 1))),
            _ => throw new ArgumentOutOfRangeException(nameof(readings), Statistic, null),
        };
    }

    public override string Describe(double? value) => Statistic switch
    {
        ClothStatistic.GapLow or ClothStatistic.GapMid or ClothStatistic.GapHigh or ClothStatistic.Thickness => Strings.FormatCoverageOffSkin(Name, Units(value, Strings.CoverageUnknown)),
        ClothStatistic.SeeThrough => Strings.FormatCoverageSeeThrough(Name, Percent(value)),
        _ => Strings.FormatCoverageCovered(Name, Percent(value)),
    };

    private static double? Share(IReadOnlyList<RayHit>? hits, Func<RayHit, bool> counts) => hits is { Count: > 0 } ? hits.Count(counts) / (double)hits.Count : null;

    private static double? Mean(IEnumerable<double>? values) => values?.ToList() is { Count: > 0 } list ? list.Average() : null;

    // the share-th of the gaps of cloth met beyond the skin, nearest first
    private static double? Gap(IReadOnlyList<RayHit>? hits, double share)
    {
        List<double> gaps = [.. (hits ?? []).Where(h => h.Drawn > h.Skin).Select(h => (double)(h.Drawn!.Value - h.Skin!.Value)).Order()];
        return gaps.Count == 0 ? null : gaps[(int)Math.Round(share * (gaps.Count - 1))];
    }
}
