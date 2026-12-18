// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;

namespace PatchStudio.Core.Projects;

/// <summary>A folder for content not yet in its place, which goes when disposed, at the latest as the process exits; one a crash left is told by the
/// lock file beside it that nothing holds.</summary>
internal sealed class StagingFolder : IDisposable
{
    public const string Prefix = ".staging-";

    private const string Lock = ".lock";

    private static readonly ConcurrentDictionary<StagingFolder, byte> Open = [];

    private readonly FileStream _held;

    static StagingFolder() => AppDomain.CurrentDomain.ProcessExit += (_, _) =>
    {
        foreach (var folder in Open.Keys)
        {
            try
            {
                folder.Dispose();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // the next sweep takes it
            }
        }
    };

    /// <param name="root">The folder it is made in, created when missing.</param>
    public StagingFolder(string root)
    {
        Directory.CreateDirectory(root);
        Path = System.IO.Path.Combine(root, $"{Prefix}{Guid.NewGuid():N}");
        _held = new FileStream(Path + Lock, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
        Directory.CreateDirectory(Path);
        Open[this] = 0;
    }

    public string Path { get; }

    public void Dispose()
    {
        if (!Open.TryRemove(this, out _))
        {
            return;
        }
        try
        {
            Delete(Path);
        }
        finally
        {
            _held.Dispose();
        }
    }

    /// <returns>What processes that ended left in the folder, left as it is.</returns>
    public static IReadOnlyList<string> Left(string root) => [.. Entries(root).Where(path =>
    {
        if (!File.Exists(path + Lock))
        {
            return true;
        }
        try
        {
            using var free = new FileStream(path + Lock, FileMode.Open, FileAccess.ReadWrite, FileShare.None, 1);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    })];

    /// <summary>Removes what processes that ended left in the folder.</summary>
    public static void Sweep(string root)
    {
        foreach (var path in Entries(root))
        {
            try
            {
                if (!File.Exists(path + Lock))
                {
                    Delete(path);
                    continue;
                }
                using var free = new FileStream(path + Lock, FileMode.Open, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
                Delete(path);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // held, or not ours to remove
            }
        }
    }

    // each staging folder once, by its path without the lock's suffix
    private static List<string> Entries(string root) => !Directory.Exists(root)
        ? []
        : [.. Directory.EnumerateFileSystemEntries(root, Prefix + "*").Select(p => p.EndsWith(Lock, StringComparison.Ordinal) ? p[..^Lock.Length] : p).Distinct()];

    private static void Delete(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
