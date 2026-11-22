// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>What a <see cref="CoverageStatistic"/> reads of the cloth a check's rays meet.</summary>
public enum ClothStatistic
{
    /// <summary>The share of rays meeting opaque cloth.</summary>
    Opaque,

    /// <summary>The share of rays meeting cloth that shows at all.</summary>
    Visible,

    /// <summary>The share of rays meeting cloth weighted to bones that swing free of the body.</summary>
    Swinging,

    /// <summary>The share of rays meeting cloth standing well off the skin.</summary>
    Hanging,

    /// <summary>The share of rays meeting cloth lying on the skin.</summary>
    OnSkin,

    /// <summary>The share of rays passing a cut-out's holes.</summary>
    CutOut,

    /// <summary>The share of rays passing sheer cloth.</summary>
    Sheer,

    /// <summary>How far off the skin the nearest tenth of the cloth stands.</summary>
    GapLow,

    /// <summary>How far off the skin the cloth stands, the median.</summary>
    GapMid,

    /// <summary>How far off the skin the furthest tenth of the cloth stands.</summary>
    GapHigh,

    /// <summary>How thick the cloth met is, the mean over rays that leave it soon after.</summary>
    Thickness,

    /// <summary>How much shows through the cloth met, as <see cref="CoverageTransparency"/> reads it.</summary>
    SeeThrough,
}
