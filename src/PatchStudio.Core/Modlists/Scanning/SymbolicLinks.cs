// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Enumeration;

namespace PatchStudio.Core.Modlists.Scanning;

internal static class SymbolicLinks
{
    private static readonly StringComparison PathComparison =
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    public static StringComparer PathComparer { get; } =
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    public static bool IsLink(ref FileSystemEntry entry) => (entry.Attributes & FileAttributes.ReparsePoint) != 0;

    /// <summary>The full path a link points at, resolved against the link's folder.</summary>
    public static string Target(ref FileSystemEntry entry)
    {
        var full = entry.ToFullPath();
        var target = new FileInfo(full).LinkTarget ?? full;
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(target, Path.GetDirectoryName(full)!));
    }

    /// <summary>Whether <paramref name="path"/> is <paramref name="root"/> or inside it.</summary>
    public static bool IsUnder(string path, string root) =>
        path.StartsWith(root, PathComparison)
        && (path.Length == root.Length || Path.EndsInDirectorySeparator(root) || path[root.Length] == Path.DirectorySeparatorChar);

    /// <summary>Whether <paramref name="path"/> is one of <paramref name="roots"/> or inside one.</summary>
    /// <param name="path">A full path.</param>
    /// <param name="roots">Full paths, compared with <see cref="PathComparer"/>.</param>
    public static bool IsUnderAny(string path, HashSet<string> roots)
    {
        var lookup = roots.GetAlternateLookup<ReadOnlySpan<char>>();
        for (var directory = path.AsSpan(); !directory.IsEmpty; directory = Path.GetDirectoryName(directory))
        {
            if (lookup.Contains(directory))
            {
                return true;
            }
        }
        return false;
    }
}
