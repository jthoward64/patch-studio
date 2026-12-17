// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Caching;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;
using PatchStudio.VirtualFolder;

namespace PatchStudio.Tools;

/// <summary>A modlist's loose files and archives, each its winning copy, and files of layers over them, mounted as the data folder of one run: what the
/// run does to them there never reaches the files themselves.</summary>
public sealed class ModlistFolder : IDisposable
{
    // the data folder is inside the mount, so a Windows path joined onto it as text, one name elsewhere, is looked up in the mount too
    private const string DataName = "Data";

    private readonly MountedFolder _mounted;

    private ModlistFolder(MountedFolder mounted, IReadOnlyList<string> real) =>
        (_mounted, Real, Folder) = (mounted, real, Path.Combine(mounted.Folder, DataName));

    /// <summary>The data folder.</summary>
    public string Folder { get; }

    /// <summary>The modlist's files on disk.</summary>
    public IReadOnlyList<string> Real { get; }

    /// <summary>Whether the program that mounts it is there, a <c>fusermount3</c> on Linux.</summary>
    public static bool CanMount => !OperatingSystem.IsLinux() || ProgramPath.Find("fusermount3") is not null;

    /// <param name="data">The modlist's data.</param>
    /// <param name="over">Files of layers over the modlist's, lowest first, at their recorded times.</param>
    /// <param name="folder">The run's folder, which holds the mount; the caller removes it.</param>
    /// <param name="copies">An empty folder for the content of files the run writes; the caller removes it.</param>
    /// <param name="plugins">Plugins beside those, by name in a folder of their own.</param>
    /// <exception cref="MountException">It cannot be mounted.</exception>
    public static ModlistFolder Mount(GameData data, IEnumerable<PinnedFiles> over, string folder, string copies, params IEnumerable<string> plugins)
    {
        ArgumentNullException.ThrowIfNull(data);
        List<(string Path, string Real)> modlist =
        [
            .. data.FilesUnder("").Concat(data.Archives.Archives.Select(a => a.Path))
                .Select(p => (Path: p, Real: data.LoosePath(p))).Where(p => p.Real is not null).Select(p => (p.Path, p.Real!)),
        ];
        List<(string Path, FolderFile File)> files =
        [
            .. modlist.Select(f => ($"{DataName}/{f.Path}", new FolderFile(f.Real))),
            .. over.SelectMany(l => l.Files).Select(f => ($"{DataName}/{f.Key}", new FolderFile(f.Value.Real, f.Value.File.Written))),
            .. plugins.Select(p => ($"{DataName}/{Path.GetFileName(p)}", new FolderFile(p))),
        ];
        return Mount(files, [.. modlist.Select(f => f.Real)], folder, copies);
    }

    /// <summary>Mounts only these files as a data folder.</summary>
    /// <param name="files">The files, by path in the data folder.</param>
    /// <param name="folder">As the other takes it.</param>
    /// <param name="copies">As the other takes it.</param>
    /// <param name="beside">Files shown beside the data folder, by name, such as the game's program.</param>
    /// <exception cref="MountException">It cannot be mounted.</exception>
    public static ModlistFolder Mount(IEnumerable<(string Path, FolderFile File)> files, string folder, string copies, params IEnumerable<(string Name, FolderFile File)> beside) =>
        Mount([.. files.Select(f => ($"{DataName}/{f.Path}", f.File)), .. beside], [], folder, copies);

    private static ModlistFolder Mount(List<(string Path, FolderFile File)> files, IReadOnlyList<string> real, string folder, string copies)
    {
        var mounted = MountedFolder.Mount(
            Path.Combine(AppContext.BaseDirectory, "PatchStudio.VirtualFolder.Helper" + (OperatingSystem.IsWindows() ? ".exe" : "")),
            Directory.CreateDirectory(Path.Combine(folder, CacheFolder.Mounted)).FullName, copies, files);
        return new ModlistFolder(mounted, real);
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

    /// <summary>What was looked at in the data folder so far, by path there.</summary>
    /// <exception cref="MountException">What serves the folder stopped.</exception>
    public FolderReads Reads()
    {
        var reads = _mounted.Reads();
        // Wine looks for each missing file again with a question mark after it, which no name on Windows has
        return new FolderReads(Inside(reads.Read), Inside(reads.Missing.Where(m => !m.EndsWith('?', StringComparison.Ordinal))), Inside(reads.Listed.Select(f => f + "/")));

        static string[] Inside(IEnumerable<string> paths) => [.. paths.Where(InData).Select(p => p[(DataName.Length + 1)..].TrimEnd('/'))];
    }

    private static bool InData(string path) => path.StartsWith(DataName + "/", StringComparison.OrdinalIgnoreCase);

    public void Dispose() => _mounted.Dispose();
}
