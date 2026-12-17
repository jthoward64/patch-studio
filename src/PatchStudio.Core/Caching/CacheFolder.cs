// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Enumeration;

namespace PatchStudio.Core.Caching;

/// <summary>Where PatchStudio keeps what it can build again: <c>$XDG_CACHE_HOME/PatchStudio</c> (<c>~/.cache</c> by default), or the local application data folder on Windows.</summary>
public static class CacheFolder
{
    public static string Root =>
        OperatingSystem.IsWindows()
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PatchStudio", "Cache")
            : Path.Combine(Environment.GetEnvironmentVariable("XDG_CACHE_HOME") is { Length: > 0 } xdg ? xdg : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache"), "PatchStudio");

    /// <summary>What a folder anywhere under the cache is named when files that are not the cache's are mounted on it.</summary>
    public const string Mounted = "mounted";

    /// <summary>The bytes kept under a folder; 0 when it is absent.</summary>
    /// <param name="root">The folder, as <see cref="Root"/>.</param>
    public static long Size(string root) =>
        Directory.Exists(root) ? Entries(root, directories: false).Sum(f => ((FileInfo)f).Length) : 0;

    /// <summary>Deletes everything kept under a folder, file by file, so one that cannot be deleted leaves the rest gone.</summary>
    /// <param name="root">The folder, as <see cref="Root"/>.</param>
    /// <returns>The files left, such as one another PatchStudio holds open.</returns>
    public static IReadOnlyList<string> Clear(string root)
    {
        if (!Directory.Exists(root))
        {
            return [];
        }
        var left = new List<string>();
        foreach (var file in Entries(root, directories: false).Select(f => f.FullName).ToList())
        {
            try
            {
                File.Delete(file);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                left.Add(file);
            }
        }
        foreach (var folder in Entries(root, directories: true).Select(d => d.FullName).OrderByDescending(d => d.Length).ToList())
        {
            if (!Directory.EnumerateFileSystemEntries(folder).Any())
            {
                Directory.Delete(folder);
            }
        }
        return left;
    }

    // without what is in a mounted folder
    private static FileSystemEnumerable<FileSystemInfo> Entries(string root, bool directories) =>
        new(root, (ref entry) => entry.ToFileSystemInfo(), new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0, IgnoreInaccessible = false })
        {
            ShouldIncludePredicate = (ref entry) => entry.IsDirectory == directories,
            ShouldRecursePredicate = (ref entry) => !entry.FileName.SequenceEqual(Mounted),
        };
}
