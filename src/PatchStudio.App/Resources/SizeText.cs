// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Resources;

/// <summary>Sizes of files as text.</summary>
internal static class SizeText
{
    private const double Megabyte = 1 << 20;

    private const double Gigabyte = 1 << 30;

    /// <param name="bytes">The size in bytes, given as at least 1 MB.</param>
    public static string Of(long bytes) =>
        bytes >= Gigabyte ? Formats.Format(Formats.SizeGigabytes, bytes / Gigabyte) : Formats.Format(Formats.SizeMegabytes, Math.Max(1, bytes / Megabyte));
}
