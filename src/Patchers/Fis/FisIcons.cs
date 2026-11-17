// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Fis;

/// <summary>A tag's icon as FallUI's <c>makeTagIcon</c> draws it.</summary>
/// <remarks>Without a colour FallUI tints by the HUD colour, which is drawn here as the icon's own grey.</remarks>
internal static class FisIcons
{
    /// <returns>Null when no SWF names the tag's icon class.</returns>
    public static PreviewIcon? For(string keyword, FisConfig config)
    {
        if (config.Tags.Get(keyword) is not { } tag || config.Tags.Library(tag.IconClass) is not { } library)
        {
            return null;
        }
        var layers = config.Colored ? Layers(tag.ColorNames, config.Colors) : [];
        PreviewIcon? badge = null;
        if (tag.SubIcon is { } sub && config.Tags.Library(sub) is { } subLibrary)
        {
            var color = tag.ColorNames.Count > 1 ? (config.Colored ? config.Colors.Get(tag.ColorNames[1]) : null)
                : layers.Count > 0 ? Darker(layers[^1])
                : null;
            badge = new PreviewIcon(subLibrary) { Class = "m_" + sub, Layers = color is { } c ? [c] : null };
        }
        return new PreviewIcon(library) { Class = "m_" + tag.IconClass, Layers = layers.Count > 0 ? layers : null, Badge = badge };
    }

    // a name without a colour keeps the colour before it
    private static List<int> Layers(IReadOnlyList<string> names, FisColors colors)
    {
        var layers = new List<int>();
        int? last = null;
        foreach (var name in names)
        {
            last = colors.Get(name) ?? last;
            if (last is { } rgb)
            {
                layers.Add(rgb);
            }
        }
        return layers;
    }

    private static int Darker(int rgb) => (Channel(rgb, 16) << 16) | (Channel(rgb, 8) << 8) | Channel(rgb, 0);

    private static int Channel(int rgb, int shift) => ((rgb >> shift) & 0xFF) * 6 / 10;
}
