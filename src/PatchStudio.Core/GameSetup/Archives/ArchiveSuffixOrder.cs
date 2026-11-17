// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.Archives;

/// <summary>One plugin's archives: the bare name first, then suffixes in reverse order, as Mutagen orders them.</summary>
internal sealed class ArchiveSuffixOrder : IComparer<string?>
{
    public static readonly ArchiveSuffixOrder Instance = new();

    public int Compare(string? x, string? y) => (x, y) switch
    {
        (null, null) => 0,
        (null, _) => -1,
        (_, null) => 1,
        _ => string.CompareOrdinal(y, x),
    };
}
