// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Security.Cryptography;
using PatchStudio.Core.Caching;

namespace PatchStudio.DynDolod;

/// <summary>Tells whether a save's content changed since a build read it.</summary>
internal static class SavePrint
{
    public static string Of(string path)
    {
        var stamp = StampOf(path);
        using var save = File.OpenRead(path);
        return $"{stamp}|{Convert.ToHexStringLower(SHA256.HashData(save))}";
    }

    /// <summary>Whether the save has other content than it was printed with; one that is gone does not.</summary>
    /// <param name="path">The save.</param>
    /// <param name="print">What <see cref="Of"/> gave for it.</param>
    public static bool Changed(string path, string print)
    {
        ArgumentNullException.ThrowIfNull(print);
        try
        {
            return StampOf(path) is { } stamp && !print.StartsWith(stamp + "|", StringComparison.Ordinal) && Of(path).Split('|')[^1] != print.Split('|')[^1];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // the game may be writing it
            return false;
        }
    }

    private static string? StampOf(string path) => FileStamp.Of(path) is { } stamp ? string.Create(CultureInfo.InvariantCulture, $"{stamp.Length}|{stamp.Ticks}") : null;
}
