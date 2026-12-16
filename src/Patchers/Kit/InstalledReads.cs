// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>What is read from installed files, shared while each file stays as it is and a framework opened over the modlist still holds the read, so
/// a framework opened again reads it once; what a file the modlist does not install gives, as a project's layer's, is read every time.</summary>
public static class InstalledReads
{
    // by the modlist's data, each read by its kind, the file's stamp and what else it depends on
    private static readonly ConditionalWeakTable<object, HeldMemo<(string Kind, string Stamp, string Context)>> Kept = [];

    /// <summary>What read gives for the file, shared while the caller or another holds it; it must be immutable.</summary>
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
        return modlist.Installed(path) is { } installed
            ? Kept.GetValue(installed.Modlist, static _ => new()).Of((kind, installed.Stamp, context), read)
            : read();
    }

    /// <summary>How many reads are kept for the modlist's data, some perhaps let go but not yet swept out.</summary>
    /// <param name="data">The modlist's data, as <see cref="InstalledFile.Modlist"/> names it.</param>
    public static int Count(object data) => Kept.TryGetValue(data, out var kept) ? kept.Count : 0;
}
