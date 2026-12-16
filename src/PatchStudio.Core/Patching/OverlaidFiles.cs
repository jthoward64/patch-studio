// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Patching;

/// <summary>The modlist with files on disk laid over its data folder listing, as frameworks see files picked to import.</summary>
/// <remarks>A file not laid over, such as a framework's own settings, is the modlist's.</remarks>
internal sealed class OverlaidFiles : ForwardedModlist
{
    // data path to the file on disk
    private readonly Dictionary<string, string> _files;
    private readonly bool _picked;

    private OverlaidFiles(IModlistContext modlist, IEnumerable<(string Path, string File)> files, bool picked)
        : base(modlist)
    {
        _files = files.Select(f => (Path: DataPath.Normalize(f.Path), f.File))
            .DistinctBy(f => f.Path, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(f => f.Path, f => f.File, StringComparer.OrdinalIgnoreCase);
        _picked = picked;
    }

    /// <summary>A folder laid out as a data folder listing in place of the modlist's own, read as if installed.</summary>
    public static OverlaidFiles Folder(IModlistContext modlist, string folder) =>
        new(modlist, Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Select(f => (Path.GetRelativePath(folder, f), f)), picked: false);

    /// <summary>Files the user picked, each at its data path, read even where a name would have them skipped.</summary>
    /// <param name="modlist">The modlist.</param>
    /// <param name="placed">The file on disk at each data path.</param>
    public static OverlaidFiles Picked(IModlistContext modlist, IReadOnlyDictionary<string, string> placed) =>
        new(modlist, placed.Select(p => (p.Key, p.Value)), picked: true);

    public override bool FileExists(string path) => _files.ContainsKey(DataPath.Normalize(path)) || Inner.FileExists(path);

    public override bool IsLoose(string path) => _files.ContainsKey(DataPath.Normalize(path)) || Inner.IsLoose(path);

    public override bool IsPicked(string path) => _picked && _files.ContainsKey(DataPath.Normalize(path));

    public override Stream? OpenFile(string path) => _files.TryGetValue(DataPath.Normalize(path), out var file) ? File.OpenRead(file) : Inner.OpenFile(path);

    public override InstalledFile? Installed(string path) => _files.ContainsKey(DataPath.Normalize(path)) ? null : Inner.Installed(path);

    public override IEnumerable<string> FilesUnder(string folder, bool nested = true) => _files.Keys.Where(p => DataPath.IsUnder(p, folder, nested));
}
