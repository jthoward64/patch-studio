// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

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

    /// <summary><c>form[~level][~count]</c>: level and count 1 when left out, each read by <c>std::stoul</c> and held to 16 bits (leveledlist.cpp:303-315, 489-543).</summary>
    /// <param name="line">The line.</param>
    /// <param name="key">The key.</param>
    /// <param name="once">Whether an item the list holds already is left out.</param>
    public static IEnumerable<Change> Leveled(SkyPatcherLineReader line, string key, bool once = false)
    {
        foreach (var entry in line.Text.Entries(key))
        {
            if (SkyPatcherForms.Resolve(entry[0], line.Modlist) is not { } item
                || (entry.Length < 2 ? 1 : Unsigned(entry[1])) is not { } level
                || (entry.Length < 3 ? 1 : Unsigned(entry[2])) is not { } count)
            {
                continue;
            }
            // a level or count above a short's is written by no Change
            yield return level <= short.MaxValue && count <= short.MaxValue
                ? new DistributeItem(item, (short)level, (short)count, once)
                : new FrameworkAction(SkyPatcherFramework.Id, key, string.Join('~', entry));
        }
    }

    private static int? Unsigned(string text) => CNumbers.Stoul(text).Value is { } value and <= ushort.MaxValue ? (int)value : null;

    private static short? Number(string text) => short.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : null;
}
