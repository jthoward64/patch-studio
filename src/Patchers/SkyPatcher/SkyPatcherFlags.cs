// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>A list key naming flags to turn on or off, each name in any case.</summary>
internal static class SkyPatcherFlags
{
    /// <param name="line">The line.</param>
    /// <param name="key">The list key.</param>
    /// <param name="on">Whether the key turns its flags on.</param>
    /// <param name="names">The framework's names; null for a flag no change here sets, which carries the key as written. Any other name does nothing.</param>
    public static IEnumerable<Change> Read(SkyPatcherLineReader line, string key, bool on, IReadOnlyDictionary<string, RecordFlagKind?> names)
    {
        List<Change> flags = [];
        foreach (var name in line.Text.List(key))
        {
            if (!names.TryGetValue(name, out var kind))
            {
                continue;
            }
            if (kind is not { } flag)
            {
                return line.ListActions(key);
            }
            flags.Add(new SetRecordFlag(flag, on));
        }
        return flags;
    }
}
