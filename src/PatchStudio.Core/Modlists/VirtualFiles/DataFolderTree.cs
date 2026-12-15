// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;

namespace PatchStudio.Core.Modlists.VirtualFiles;

/// <summary>The data folder as folders and files, case-insensitive, without the archives whose contents it already holds.</summary>
internal sealed class DataFolderTree
{
    private readonly Dictionary<string, DataFolder> _folders = [with(StringComparer.OrdinalIgnoreCase)];

    public DataFolderTree(GameData data)
    {
        var archives = data.Archives.Archives.Select(a => a.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        GetOrAdd("");
        foreach (var file in data.Files.Where(f => !archives.Contains(f.Path)))
        {
            var folder = DataPath.Parent(file.Path);
            GetOrAdd(folder).Files[DataPath.FileName(file.Path)] = file;
        }
    }

    /// <param name="path">A folder relative to the data folder; <c>""</c> is the data folder.</param>
    /// <param name="folder">The folder, when it exists.</param>
    public bool TryGetFolder(string path, out DataFolder folder) => _folders.TryGetValue(path, out folder!);

    /// <returns>The files in the folder, and with nested every folder under it; none when it does not exist.</returns>
    /// <param name="path">A folder relative to the data folder; <c>""</c> is the data folder.</param>
    /// <param name="nested">Whether files in the folders under it count too.</param>
    public IEnumerable<GameFile> FilesUnder(string path, bool nested = true)
    {
        if (!_folders.TryGetValue(path, out var top))
        {
            yield break;
        }
        var pending = new Stack<DataFolder>([top]);
        while (pending.TryPop(out var folder))
        {
            foreach (var file in folder.Files.Values)
            {
                yield return file;
            }
            if (!nested)
            {
                yield break;
            }
            foreach (var child in folder.Folders.Values)
            {
                pending.Push(child);
            }
        }
    }

    /// <param name="path">A file relative to the data folder.</param>
    /// <param name="file">The file, when it exists.</param>
    public bool TryGetFile(string path, [MaybeNullWhen(false)] out GameFile file)
    {
        file = null;
        return _folders.TryGetValue(DataPath.Parent(path), out var folder) && folder.Files.TryGetValue(DataPath.FileName(path), out file);
    }

    private DataFolder GetOrAdd(string path)
    {
        if (_folders.TryGetValue(path, out var folder))
        {
            return folder;
        }
        folder = new DataFolder(path);
        _folders[path] = folder;
        if (path.Length > 0)
        {
            GetOrAdd(DataPath.Parent(path)).Folders[DataPath.FileName(path)] = folder;
        }
        return folder;
    }
}
