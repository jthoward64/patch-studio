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

    /// <summary>The bytes kept under a folder; 0 when it is absent.</summary>
    /// <param name="root">The folder, as <see cref="Root"/>.</param>
    public static long Size(string root) =>
        Directory.Exists(root) ? new DirectoryInfo(root).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length) : 0;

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
        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).ToList())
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
        foreach (var folder in Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories).OrderByDescending(d => d.Length).ToList())
        {
            if (!Directory.EnumerateFileSystemEntries(folder).Any())
            {
                Directory.Delete(folder);
            }
        }
        return left;
    }
}
