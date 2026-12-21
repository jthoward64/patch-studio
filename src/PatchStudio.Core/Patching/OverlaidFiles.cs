// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Bash;

namespace PatchStudio.Core.Patching;

/// <summary>The modlist with files laid over its data folder, as frameworks read them: installed after every other mod, or in place of the modlist's
/// own listing.</summary>
/// <remarks>A file not laid over, such as a framework's own settings, is the modlist's.</remarks>
internal sealed class OverlaidFiles : ForwardedModlist
{
    // each file's content by data path
    private readonly Dictionary<string, Func<Stream>> _files;
    private readonly bool _picked;
    private readonly bool _ownListing;

    private OverlaidFiles(IModlistContext modlist, IEnumerable<(string Path, Func<Stream> Open)> files, bool picked, bool ownListing)
        : base(modlist)
    {
        _files = files.Select(f => (Path: DataPath.Normalize(f.Path), f.Open))
            .DistinctBy(f => f.Path, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(f => f.Path, f => f.Open, StringComparer.OrdinalIgnoreCase);
        (_picked, _ownListing) = (picked, ownListing);
    }

    /// <summary>Files held in memory, installed after every other mod.</summary>
    /// <param name="modlist">The modlist.</param>
    /// <param name="files">Each file's content, by data path.</param>
    public static OverlaidFiles Written(IModlistContext modlist, IReadOnlyDictionary<string, byte[]> files) =>
        new(modlist, files.Select(f => (f.Key, (Func<Stream>)(() => new MemoryStream(f.Value, writable: false)))), picked: false, ownListing: false);

    /// <summary>A folder laid out as a data folder listing in place of the modlist's own, read as if installed.</summary>
    public static OverlaidFiles Folder(IModlistContext modlist, string folder) =>
        new(modlist, Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Select(f => (Path.GetRelativePath(folder, f), OnDisk(f))), picked: false, ownListing: true);

    /// <summary>Files the user picked, each at its data path, read even where a name would have them skipped.</summary>
    /// <param name="modlist">The modlist.</param>
    /// <param name="placed">The file on disk at each data path.</param>
    public static OverlaidFiles Picked(IModlistContext modlist, IReadOnlyDictionary<string, string> placed) =>
        new(modlist, placed.Select(p => (p.Key, OnDisk(p.Value))), picked: true, ownListing: true);

    public override bool FileExists(string path) => _files.ContainsKey(DataPath.Normalize(path)) || Inner.FileExists(path);

    public override bool IsLoose(string path) => _files.ContainsKey(DataPath.Normalize(path)) || Inner.IsLoose(path);

    public override bool IsPicked(string path) => _files.ContainsKey(DataPath.Normalize(path)) ? _picked : Inner.IsPicked(path);

    public override Stream? OpenFile(string path) => _files.TryGetValue(DataPath.Normalize(path), out var open) ? open() : Inner.OpenFile(path);

    public override string? ModOf(string path) => _files.ContainsKey(DataPath.Normalize(path)) ? null : Inner.ModOf(path);

    public override uint? Checksum(string path)
    {
        if (!_files.TryGetValue(DataPath.Normalize(path), out var open))
        {
            return Inner.Checksum(path);
        }
        using var file = open();
        return Crc32.Of(file);
    }

    public override InstalledFile? Installed(string path) => _files.ContainsKey(DataPath.Normalize(path)) ? null : Inner.Installed(path);

    public override IEnumerable<string> FilesUnder(string folder, bool nested = true)
    {
        var laid = _files.Keys.Where(p => DataPath.IsUnder(p, folder, nested));
        return _ownListing ? laid : Inner.FilesUnder(folder, nested).Concat(laid).Distinct(StringComparer.OrdinalIgnoreCase);
    }

    private static Func<Stream> OnDisk(string file) => () => File.OpenRead(file);
}
