// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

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

    /// <summary>The bytes kept under a folder, without what links in it lead to; 0 when it is absent.</summary>
    /// <param name="root">The folder, as <see cref="Root"/>.</param>
    public static long Size(string root) =>
        Directory.Exists(root) ? Entries(root).Sum(e => IsLink(e) || IsMounted(e) ? 0 : e is DirectoryInfo ? Size(e.FullName) : ((FileInfo)e).Length) : 0;

    /// <summary>Deletes everything kept under a folder, file by file, so one that cannot be deleted leaves the rest gone. A link is deleted, never what it leads to.</summary>
    /// <param name="root">The folder, as <see cref="Root"/>.</param>
    /// <returns>The files left, such as one another PatchStudio holds open, and the folders that cannot be read.</returns>
    public static IReadOnlyList<string> Clear(string root)
    {
        var left = new List<string>();
        if (Directory.Exists(root))
        {
            ClearIn(root, left);
        }
        return left;
    }

    private static void ClearIn(string folder, List<string> left) => Try(folder, left, () =>
    {
        foreach (var entry in Entries(folder).ToList())
        {
            var path = entry.FullName;
            if (entry is not DirectoryInfo)
            {
                Try(path, left, () => File.Delete(path));
            }
            else if (IsLink(entry) && !IsMounted(entry))
            {
                // Windows deletes a link to a folder as a folder, others as a file
                Try(path, left, () => (OperatingSystem.IsWindows() ? (Action<string>)Directory.Delete : File.Delete)(path));
            }
            else
            {
                if (!IsMounted(entry))
                {
                    ClearIn(path, left);
                }
                Try(path, left, () => DeleteEmpty(path));
            }
        }
    });

    private static void DeleteEmpty(string folder)
    {
        if (!Directory.EnumerateFileSystemEntries(folder).Any())
        {
            Directory.Delete(folder);
        }
    }

    private static void Try(string path, List<string> left, Action act)
    {
        try
        {
            act();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            if (!left.Contains(path))
            {
                left.Add(path);
            }
        }
    }

    private static bool IsLink(FileSystemInfo entry) => entry.Attributes.HasFlag(FileAttributes.ReparsePoint);

    // on Windows a mounted folder is itself a link
    private static bool IsMounted(FileSystemInfo entry) => entry is DirectoryInfo && entry.Name == Mounted;

    private static IEnumerable<FileSystemInfo> Entries(string folder) =>
        new DirectoryInfo(folder).EnumerateFileSystemInfos("*", new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false });
}
