// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;

namespace PatchStudio.Core.Projects;

/// <summary>The part of a project each project file on disk was last read as or written from in this process, by instance, with the file's size and
/// time then.</summary>
internal static class SavedFiles
{
    private static readonly ConcurrentDictionary<string, (WeakReference<object> Part, long Length, DateTime Written)> Held = new(StringComparer.Ordinal);

    /// <summary>Whether the file holds the part as it was read or written, unchanged on disk since.</summary>
    public static bool Holds(string path, object part) =>
        Held.TryGetValue(path, out var held) && held.Part.TryGetTarget(out var kept) && ReferenceEquals(kept, part)
        && new FileInfo(path) is { Exists: true } now && now.Length == held.Length && now.LastWriteTimeUtc == held.Written;

    /// <summary>Notes that the file holds the part as it stands on disk now.</summary>
    public static void Keep(string path, object part)
    {
        var now = new FileInfo(path);
        Held[path] = (new WeakReference<object>(part), now.Length, now.LastWriteTimeUtc);
    }

    public static void Forget(string path) => Held.TryRemove(path, out _);
}
