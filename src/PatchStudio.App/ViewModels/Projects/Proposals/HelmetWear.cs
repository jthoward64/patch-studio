// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects.Proposals;

/// <summary>How an outfit's helmet is worn.</summary>
internal enum HelmetWear
{
    /// <summary>Now and then, by a chance of none.</summary>
    Sometimes,

    Always,

    /// <summary>Always, with the outfit without it taken as one of its own.</summary>
    Separate,
}

/// <summary>A way of wearing the helmet, as offered.</summary>
internal sealed record HelmetChoice(HelmetWear Wear, string Label)
{
    public static IReadOnlyList<HelmetChoice> All { get; } =
    [
        new(HelmetWear.Sometimes, Resources.Strings.CreateOutfitsHelmetSometimes),
        new(HelmetWear.Always, Resources.Strings.CreateOutfitsHelmetAlways),
        new(HelmetWear.Separate, Resources.Strings.CreateOutfitsHelmetSeparate),
    ];
}
