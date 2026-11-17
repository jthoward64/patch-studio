// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.Assets.Swf;

/// <summary>Puts a small icon over another's bottom right corner, as FallUI draws sub-icons.</summary>
public static class SwfBadge
{
    /// <summary>The icon's paths with the badge's after them, scaled to half the icon's size over its bottom right quarter.</summary>
    public static IReadOnlyList<SwfPath> Place(IReadOnlyList<SwfPath> icon, IReadOnlyList<SwfPath> badge)
    {
        if (Bounds(icon) is not var (iconMin, iconSize) || Bounds(badge) is not var (badgeMin, badgeSize) || badgeSize <= 0)
        {
            return icon;
        }
        var matrix = Matrix3x2.CreateTranslation(-badgeMin)
            * Matrix3x2.CreateScale(iconSize / 2 / badgeSize)
            * Matrix3x2.CreateTranslation(iconMin + new Vector2(iconSize / 2));
        return [.. icon, .. badge.Select(p => SwfRenderer.Place(p, matrix, SwfColorTransform.Identity))];
    }

    // the top left corner and the larger side, from the contours' points
    private static (Vector2 Min, float Size)? Bounds(IReadOnlyList<SwfPath> paths)
    {
        var points = paths.SelectMany(p => p.Contours).SelectMany(c => c.Segments.Select(s => s.To).Prepend(c.Start)).ToList();
        if (points.Count == 0)
        {
            return null;
        }
        var min = points.Aggregate(Vector2.Min);
        var max = points.Aggregate(Vector2.Max);
        return (min, Math.Max(max.X - min.X, max.Y - min.Y));
    }
}
