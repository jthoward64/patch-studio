// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.MeshShape;

namespace PatchStudio.Patchers.Kit;

/// <summary>The statistics of the cloth a check's rays met that count rays or average over them, from one pass.</summary>
/// <param name="CutOut">The share of rays passing a cut-out's holes; null with no rays.</param>
/// <param name="Sheer">The share of rays passing sheer cloth; null with no rays.</param>
/// <param name="Thickness">How thick the cloth met is, the mean over rays that leave it; null when none does.</param>
/// <param name="SeeThrough">How much shows through the cloth met, the mean over rays meeting any; null when none does.</param>
/// <param name="Gaps">How far off the skin the cloth met beyond it stands, nearest first.</param>
public sealed record ClothTally(double? CutOut, double? Sheer, double? Thickness, double? SeeThrough, IReadOnlyList<double> Gaps)
{
    /// <summary>The gap a share of the way through <see cref="Gaps"/>; null when no cloth stands beyond the skin.</summary>
    /// <param name="share">How far through, 0 the nearest and 1 the furthest.</param>
    public double? Gap(double share) => Gaps.Count == 0 ? null : Gaps[(int)Math.Round(share * (Gaps.Count - 1))];

    /// <summary>The tally of a check's hits; of none, nothing known.</summary>
    /// <param name="hits">The hits; null when the skeleton lacks the check's bones.</param>
    public static ClothTally Of(IReadOnlyList<RayHit>? hits)
    {
        if (hits is null)
        {
            return new ClothTally(null, null, null, null, []);
        }
        var (cutOut, sheer, thick, met) = (0, 0, 0, 0);
        double thickness = 0;
        double seeThrough = 0;
        List<double> gaps = [];
        for (var i = 0; i < hits.Count; i++)
        {
            var h = hits[i];
            cutOut += h.CutOut is not null ? 1 : 0;
            sheer += h.Sheer is not null ? 1 : 0;
            if (h.Distance is not null && h.Through is not null)
            {
                thickness += h.Through.Value - h.Distance.Value;
                thick++;
            }
            if (h.Drawn is not null || h.CutOut is not null)
            {
                seeThrough += h.Sheer?.Alpha.Transparency ?? (h.Blocked ? h.Alpha?.Transparency ?? 0 : 1);
                met++;
            }
            if (h.Drawn > h.Skin)
            {
                gaps.Add(h.Drawn.Value - h.Skin.Value);
            }
        }
        gaps.Sort();
        double? Share(int count) => hits.Count > 0 ? count / (double)hits.Count : null;
        return new ClothTally(Share(cutOut), Share(sheer), thick > 0 ? thickness / thick : null, met > 0 ? seeThrough / met : null, gaps);
    }
}
