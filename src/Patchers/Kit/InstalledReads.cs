// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>What is read from installed files, kept for the modlist's life while each file stays as it is, so a framework opened again reads it once;
/// what a file the modlist does not install gives, as a project's layer's, is read every time.</summary>
public static class InstalledReads
{
    // by the modlist's data, each read by its kind, the file's stamp and what else it depends on
    private static readonly ConditionalWeakTable<object, ConcurrentDictionary<(string Kind, string Stamp, string Context), object>> Kept = [];

    /// <summary>What read gives for the file, kept once worked out; it must be immutable.</summary>
    /// <param name="modlist">The modlist the file is read through.</param>
    /// <param name="path">The file's data path.</param>
    /// <param name="kind">What is read, told apart from other reads of the same file.</param>
    /// <param name="context">Everything besides the file that what is read depends on.</param>
    /// <param name="read">Reads it.</param>
    public static T Of<T>(IModlistContext modlist, string path, string kind, string context, Func<T> read)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(modlist);
        ArgumentNullException.ThrowIfNull(read);
        if (modlist.Installed(path) is not { } installed)
        {
            return read();
        }
        var kept = Kept.GetValue(installed.Modlist, static _ => new());
        var key = (kind, installed.Stamp, context);
        if (kept.TryGetValue(key, out var known))
        {
            return (T)known;
        }
        return (T)kept.GetOrAdd(key, read());
    }
}
