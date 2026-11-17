// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Assets.Swf;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Previews;

/// <summary>Draws a SWF icon: a labelled frame, or an exported class with its layers tinted, and any badge over it.</summary>
internal static class IconDrawing
{
    public static async Task<(IReadOnlyList<SwfPath>? Paths, string? Error)> DrawAsync(PreviewIcon icon, IconFiles files)
    {
        if (await files.Movie(icon.Path).ConfigureAwait(false) is not { } movie)
        {
            return (null, Strings.ModelTextureMissing);
        }
        var (paths, error) = icon.Class is { } name ? Symbol(movie, icon, name) : Frame(movie, icon);
        if (paths is not null && icon.Badge is { } badge && (await DrawAsync(badge, files).ConfigureAwait(false)).Paths is { } badgePaths)
        {
            paths = SwfBadge.Place(paths, badgePaths);
        }
        return (paths, error);
    }

    private static (IReadOnlyList<SwfPath>?, string?) Frame(SwfMovie movie, PreviewIcon icon) =>
        movie.Frame(icon.Label ?? "", icon.Color is { } rgb ? SwfColorTransform.Rgb(rgb) : null) is { } paths
            ? (paths, null)
            : (null, Formats.Format(Formats.IconNoFrame, icon.Path, icon.Label));

    // the last layer colour carries on to the children after it
    private static (IReadOnlyList<SwfPath>?, string?) Symbol(SwfMovie movie, PreviewIcon icon, string name)
    {
        if (movie.ChildCount(name) is not { } children)
        {
            return (null, Formats.Format(Formats.IconNoClass, icon.Path, name));
        }
        var layers = icon.Layers is { Count: > 0 } colors
            ? Enumerable.Range(0, Math.Max(children, colors.Count)).Select(i => SwfColorTransform.Multiply(colors[Math.Min(i, colors.Count - 1)])).ToList()
            : null;
        return (movie.Symbol(name, layers), null);
    }
}
