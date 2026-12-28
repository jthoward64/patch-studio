// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Resources;

/// <summary>The warning shown where placed references built into precombined meshes are changed.</summary>
internal static class PrecombinedText
{
    /// <param name="precombined">How many of the references are in precombined meshes.</param>
    /// <param name="shown">How many are shown.</param>
    /// <returns>Null when none is.</returns>
    public static string? Of(int precombined, int shown) => (precombined, shown) switch
    {
        (0, _) => null,
        (_, 1) => Strings.PrecombinedReference,
        _ => Formats.Format(Formats.PrecombinedReferences, precombined, shown),
    };
}
