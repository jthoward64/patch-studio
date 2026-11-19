// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>Distribution entries of the form <c>form[~level][~count]</c>.</summary>
internal static class Distributions
{
    /// <summary><c>form[~count]</c>: count read by <c>std::stoi</c> and above zero, 1 when left out (container.cpp:47-61, 331-383).</summary>
    /// <param name="line">The line.</param>
    /// <param name="key">The key.</param>
    /// <param name="once">Whether an item the record holds already is left out.</param>
    public static IEnumerable<Change> Counted(SkyPatcherLineReader line, string key, bool once = false) =>
        Given(line, key, once, text => Removals.Stoi(text) is { } count and > 0 ? count : null);

    /// <summary><c>form[~count]</c>: count read by <c>std::stoul</c> into 32 bits and taken signed, 1 when left out or empty (npc.cpp:1410-1445).</summary>
    public static IEnumerable<Change> Inventory(SkyPatcherLineReader line, string key) =>
        Given(line, key, once: true, text => text.Length == 0 ? 1 : Removals.Stoul(text));

    // a count of 0 adds nothing (enginelists.cpp:274-280); one beyond a short's is written by no Change
    private static IEnumerable<Change> Given(SkyPatcherLineReader line, string key, bool once, Func<string, int?> count)
    {
        foreach (var entry in line.Text.Entries(key))
        {
            if (SkyPatcherForms.Resolve(entry[0], line.Modlist) is not { } item || (entry.Length < 2 ? 1 : count(entry[1])) is not { } given || given == 0)
            {
                continue;
            }
            yield return given is >= short.MinValue and <= short.MaxValue
                ? new DistributeItem(item, Count: (short)given, Once: once)
                : new FrameworkAction(SkyPatcherFramework.Id, key, string.Join('~', entry));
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
}
