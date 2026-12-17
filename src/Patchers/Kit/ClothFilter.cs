// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.MeshShape;

namespace PatchStudio.Patchers.Kit;

/// <summary>Which cloth a ray must meet to count.</summary>
/// <param name="Opacity">Which cloth counts by how much it hides.</param>
/// <param name="MinGap">The least it stands off the skin, in game units.</param>
/// <param name="MaxGap">The most it stands off the skin, in game units.</param>
/// <remarks>
/// Cloth met before the skin, clipping inside the body or under a foot, stands off it by less than nothing. Without a
/// gap asked for, any cloth counts; with one, only cloth beyond skin the ray crosses.
/// </remarks>
public sealed record ClothFilter(ClothOpacity Opacity = ClothOpacity.Opaque, double MinGap = double.NegativeInfinity, double MaxGap = double.PositiveInfinity)
{
    /// <summary>Whether only cloth met before the ray reaches the skin, or clipping just into it, counts, as a sole is met from below and a trouser leg above the foot is not; where the ray crosses no skin, any.</summary>
    public bool BeforeSkin { get; init; }

    /// <summary>Whether only cloth that swings free of the body counts, or with a gap asked for, cloth that swings or stands in it.</summary>
    public bool Swinging { get; init; }

    // soles clip into the foot by fractions of a unit
    private const float Clipping = 0.5f;

    /// <summary>Opaque cloth at any distance.</summary>
    public static ClothFilter Opaque { get; } = new();

    /// <summary>Cloth that shows at all at any distance.</summary>
    public static ClothFilter Visible { get; } = new(ClothOpacity.Visible);

    // sheer cloth this see-through or more hides nothing
    private const double Clear = 0.9;

    /// <summary>Whether a ray met cloth that counts.</summary>
    /// <param name="hit">The ray's hit.</param>
    public bool Counts(RayHit hit)
    {
        if (Met(hit) is not { } distance || (BeforeSkin && hit.Skin is { } reached && distance > reached + Clipping))
        {
            return false;
        }
        var anyGap = double.IsNegativeInfinity(MinGap) && double.IsPositiveInfinity(MaxGap);
        var inGap = !anyGap && hit.Skin is { } skin && distance - skin >= MinGap && distance - skin <= MaxGap;
        return Swinging ? hit.Swings || inGap : anyGap || inGap;
    }

    /// <summary>How far along the ray the nearest cloth of the opacity asked sits, a cut-out's holes and sheer cloth being see-through; null when it met none.</summary>
    /// <param name="hit">The ray's hit.</param>
    public float? Met(RayHit hit) => Opacity switch
    {
        ClothOpacity.Opaque => hit.Alpha is { Opaque: false } ? null : hit.Distance,
        ClothOpacity.SeeThrough => hit.Passed ?? (hit.Alpha is { Opaque: false } ? hit.Distance : null),
        ClothOpacity.Visible => hit.Sheer is { } sheer && sheer.Alpha.Transparency < Clear ? sheer.Distance
            : hit.Alpha is { Transparency: >= Clear } ? null : hit.Distance,
        _ => hit.Passed ?? hit.Distance,
    };

    /// <summary>The share of a result's rays that met cloth that counts; null when the skeleton lacks the region's bones.</summary>
    /// <param name="result">The check's result.</param>
    public double? Share(MeshShapeResult result)
    {
        if (result.Hits is not { Count: > 0 } hits)
        {
            return null;
        }
        var met = 0;
        for (var i = 0; i < hits.Count; i++)
        {
            if (Counts(hits[i]))
            {
                met++;
            }
        }
        return met / (double)hits.Count;
    }
}
