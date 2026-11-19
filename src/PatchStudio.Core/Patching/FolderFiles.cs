// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Patching;

/// <summary>The modlist with a folder laid out as a data folder listing in place of its own, as frameworks see files picked to import.</summary>
/// <remarks>A file the folder lacks, such as a framework's own settings, is the modlist's.</remarks>
/// <param name="modlist">The modlist.</param>
/// <param name="folder">The folder on disk.</param>
internal sealed class FolderFiles(IModlistContext modlist, string folder) : ForwardedModlist(modlist)
{
    // data path to the file on disk
    private readonly Dictionary<string, string> _files = Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
        .Select(f => (Path: DataPath.Normalize(Path.GetRelativePath(folder, f)), File: f))
        .DistinctBy(f => f.Path, StringComparer.OrdinalIgnoreCase)
        .ToDictionary(f => f.Path, f => f.File, StringComparer.OrdinalIgnoreCase);

    public override bool FileExists(string path) => _files.ContainsKey(DataPath.Normalize(path)) || Inner.FileExists(path);

    public override bool IsLoose(string path) => _files.ContainsKey(DataPath.Normalize(path)) || Inner.IsLoose(path);

    public override Stream? OpenFile(string path) => _files.TryGetValue(DataPath.Normalize(path), out var file) ? File.OpenRead(file) : Inner.OpenFile(path);

    public override IEnumerable<string> FilesUnder(string folder) =>
        DataPath.Normalize(folder) is var under && under.Length == 0
            ? _files.Keys
            : _files.Keys.Where(p => p.StartsWith(under + "/", StringComparison.OrdinalIgnoreCase));
}
