// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>Entries taking items out of a container, outfit or NPC inventory.</summary>
internal static class Removals
{
    /// <summary>A list of forms, each taken out wherever it is.</summary>
    public static IEnumerable<Change> Every(SkyPatcherLineReader line, string key) => line.Forms(key).Select(f => (Change)new RemoveItem(f));

    /// <summary><c>form~count</c>: the entries of the form holding exactly that count (enginelists.cpp:301-306); an entry without a count is skipped.</summary>
    /// <param name="line">The line.</param>
    /// <param name="key">The key.</param>
    /// <param name="count">The count as the folder reads it; null for one it skips.</param>
    public static IEnumerable<Change> ByCount(SkyPatcherLineReader line, string key, Func<string, int?> count)
    {
        foreach (var entry in line.Text.Entries(key))
        {
            if (entry.Length >= 2 && count(entry[1]) is { } held && SkyPatcherForms.Resolve(entry[0], line.Modlist) is { } item)
            {
                yield return new RemoveItem(item, MinCount: held, MaxCount: held);
            }
        }
    }

    /// <summary>A count as <c>std::stoi</c> reads it (container.cpp:288-313).</summary>
    public static int? Stoi(string text) => CNumbers.Stoi(text).Value is { } count ? (int)count : null;

    /// <summary>A count as <c>std::stoul</c> reads it into 32 bits, taken signed (npc.cpp:1347-1372).</summary>
    public static int? Stoul(string text) => CNumbers.Stoul(text).Value is { } count ? unchecked((int)(uint)count) : null;
}
