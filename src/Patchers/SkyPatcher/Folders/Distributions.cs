// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>Distribution entries of the form <c>form[~level][~count]</c>.</summary>
internal static class Distributions
{
    /// <summary><c>form[~count]</c>: count above zero, 1 when left out.</summary>
    public static IEnumerable<Change> Counted(SkyPatcherLineReader line, string key)
    {
        foreach (var entry in line.Text.Entries(key))
        {
            if (SkyPatcherForms.Resolve(entry[0], line.Modlist) is { } item && (entry.Length < 2 ? 1 : Number(entry[1])) is { } count and > 0)
            {
                yield return new DistributeItem(item, Count: count);
            }
        }
    }

    /// <summary><c>form[~level][~count]</c>: level and count 1 when left out.</summary>
    public static IEnumerable<Change> Leveled(SkyPatcherLineReader line, string key)
    {
        foreach (var entry in line.Text.Entries(key))
        {
            if (SkyPatcherForms.Resolve(entry[0], line.Modlist) is { } item
                && (entry.Length < 2 ? 1 : Number(entry[1])) is { } level
                && (entry.Length < 3 ? 1 : Number(entry[2])) is { } count)
            {
                yield return new DistributeItem(item, level, count);
            }
        }
    }

    private static short? Number(string text) => short.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : null;
}
