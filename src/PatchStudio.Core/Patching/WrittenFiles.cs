// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Patching;

/// <summary>The modlist with files held in memory installed after every other mod.</summary>
/// <param name="modlist">The modlist.</param>
/// <param name="files">Each file's content, by data path.</param>
internal sealed class WrittenFiles(IModlistContext modlist, IReadOnlyDictionary<string, byte[]> files) : ForwardedModlist(modlist)
{
    private readonly Dictionary<string, byte[]> _files = files.ToDictionary(f => DataPath.Normalize(f.Key), f => f.Value, StringComparer.OrdinalIgnoreCase);

    public override bool FileExists(string path) => _files.ContainsKey(DataPath.Normalize(path)) || Inner.FileExists(path);

    public override bool IsLoose(string path) => _files.ContainsKey(DataPath.Normalize(path)) || Inner.IsLoose(path);

    public override Stream? OpenFile(string path) =>
        _files.TryGetValue(DataPath.Normalize(path), out var content) ? new MemoryStream(content, writable: false) : Inner.OpenFile(path);

    public override InstalledFile? Installed(string path) => _files.ContainsKey(DataPath.Normalize(path)) ? null : Inner.Installed(path);

    public override IEnumerable<string> FilesUnder(string folder, bool nested = true) =>
        Inner.FilesUnder(folder, nested).Concat(_files.Keys.Where(p => DataPath.IsUnder(p, folder, nested))).Distinct(StringComparer.OrdinalIgnoreCase);
}
