// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Caching;
using PatchStudio.Core.Modlists;
using PatchStudio.VirtualFolder;

namespace PatchStudio.Tools;

/// <summary>A modlist's loose files and archives, each its winning copy, mounted as the data folder of one run: what the run does to them there never
/// reaches the modlist's own files.</summary>
public sealed class ModlistFolder : IDisposable
{
    // the data folder is inside the mount, so a Windows path joined onto it as text, one name elsewhere, is looked up in the mount too
    private const string DataName = "Data";

    private readonly MountedFolder _mounted;
    private readonly List<(string Path, string Real)> _files;

    private ModlistFolder(MountedFolder mounted, List<(string Path, string Real)> files) =>
        (_mounted, _files, Folder) = (mounted, files, Path.Combine(mounted.Folder, DataName));

    /// <summary>The data folder.</summary>
    public string Folder { get; }

    /// <summary>The modlist's files on disk.</summary>
    public IEnumerable<string> Real => _files.Select(f => f.Real);

    /// <summary>Whether the program that mounts it is there, a <c>fusermount3</c> on Linux.</summary>
    public static bool CanMount => !OperatingSystem.IsLinux() || ProgramPath.Find("fusermount3") is not null;

    /// <param name="data">The modlist's data.</param>
    /// <param name="folder">The run's folder, which holds the mount; the caller removes it.</param>
    /// <param name="copies">An empty folder for the content of files the run writes; the caller removes it.</param>
    /// <exception cref="MountException">It cannot be mounted.</exception>
    public static ModlistFolder Mount(GameData data, string folder, string copies)
    {
        ArgumentNullException.ThrowIfNull(data);
        List<(string Path, string Real)> files =
        [
            .. data.FilesUnder("").Concat(data.Archives.Archives.Select(a => a.Path))
                .Select(p => (Path: $"{DataName}/{p}", Real: data.LoosePath(p))).Where(p => p.Real is not null).Select(p => (p.Path, p.Real!)),
        ];
        var mounted = MountedFolder.Mount(
            Path.Combine(AppContext.BaseDirectory, "PatchStudio.VirtualFolder.Helper" + (OperatingSystem.IsWindows() ? ".exe" : "")),
            Directory.CreateDirectory(Path.Combine(folder, CacheFolder.Mounted)).FullName, copies, files);
        return new ModlistFolder(mounted, files);
    }

    /// <summary>What was done in the data folder so far, by path there.</summary>
    /// <exception cref="MountException">What serves the folder stopped.</exception>
    public FolderChanges Changes()
    {
        var changes = _mounted.Changes();
        return new FolderChanges(
            changes.Written.Where(w => InData(w.Key)).ToDictionary(w => w.Key[(DataName.Length + 1)..], w => w.Value, StringComparer.OrdinalIgnoreCase),
            [.. changes.Deleted.Where(InData).Select(d => d[(DataName.Length + 1)..]).Order(StringComparer.OrdinalIgnoreCase)]);
    }

    private static bool InData(string path) => path.StartsWith(DataName + "/", StringComparison.OrdinalIgnoreCase);

    public void Dispose() => _mounted.Dispose();
}
