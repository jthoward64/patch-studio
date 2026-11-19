// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Export;

/// <summary>The modlist with an export's loose files installed after every other mod.</summary>
/// <param name="modlist">The modlist exported from.</param>
/// <param name="folder">Where the export was written, laid out like the data folder.</param>
/// <param name="files">The files it wrote, relative to <paramref name="folder"/>.</param>
internal sealed class ExportOverlay(IModlistContext modlist, string folder, IEnumerable<string> files) : ForwardedModlist(modlist)
{
    private readonly Dictionary<string, string> _files =
        files.ToDictionary(DataPath.Normalize, f => Path.Combine(folder, f), StringComparer.OrdinalIgnoreCase);

    public override bool FileExists(string path) => _files.ContainsKey(DataPath.Normalize(path)) || Inner.FileExists(path);

    public override bool IsLoose(string path) => _files.ContainsKey(DataPath.Normalize(path)) || Inner.IsLoose(path);

    public override Stream? OpenFile(string path) =>
        _files.TryGetValue(DataPath.Normalize(path), out var full) ? File.OpenRead(full) : Inner.OpenFile(path);

    public override IEnumerable<string> FilesUnder(string folder)
    {
        var normalized = DataPath.Normalize(folder);
        var prefix = normalized.Length == 0 ? "" : normalized + "/";
        return Inner.FilesUnder(folder).Concat(_files.Keys.Where(p => p.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            .Distinct(StringComparer.OrdinalIgnoreCase);
    }
}
