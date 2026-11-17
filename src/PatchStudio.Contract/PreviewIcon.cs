// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>An icon: a labelled frame of a SWF, as SkyUI's menus load their icons, an exported class of one, as FallUI's do, or an SVG.</summary>
/// <param name="Path">Relative to the data folder, such as <c>Interface/skyui/icons_item_psychosteve.swf</c>; a <c>.svg</c> is drawn whole.</param>
/// <param name="Label">The SWF frame's label.</param>
/// <param name="Color">The RGB colour a SWF icon is drawn in, as SkyUI sets a <c>ColorTransform</c>'s <c>rgb</c>; null to draw it as it is.</param>
public sealed record PreviewIcon(string Path, string? Label = null, int? Color = null)
{
    /// <summary>The ActionScript class drawn instead of a frame.</summary>
    public string? Class { get; init; }

    /// <summary>RGB values multiplying the class's direct children in depth order, the last repeating for the rest.</summary>
    public IReadOnlyList<int>? Layers { get; init; }

    /// <summary>An icon drawn at half size over its bottom right corner.</summary>
    public PreviewIcon? Badge { get; init; }
}
