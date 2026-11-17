// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Abstractions;
using System.IO.Enumeration;

namespace PatchStudio.Core.GameSetup.VirtualFiles;

/// <summary>Folder operations: listings in the virtual data folder come from the game's data; everything else is real.</summary>
internal sealed partial class DataDirectories(IFileSystem fileSystem, IDirectory real, DataFolderTree tree, VirtualDataPath paths, DataFolderGuard guard) : IDirectory
{
    private readonly IDirectory _real = real;
    private readonly DataFolderTree _tree = tree;
    private readonly VirtualDataPath _paths = paths;
    private readonly DataFolderGuard _guard = guard;

    private static readonly Func<DataFolder, IEnumerable<string>> Files = folder => folder.Files.Keys;
    private static readonly Func<DataFolder, IEnumerable<string>> Folders = folder => folder.Folders.Keys;
    private static readonly Func<DataFolder, IEnumerable<string>> Both = folder => folder.Files.Keys.Concat(folder.Folders.Keys);

    public IFileSystem FileSystem { get; } = fileSystem;

    public bool Exists(string? path) => _paths.ToData(path) is { } dataPath ? _tree.TryGetFolder(dataPath, out _) : _real.Exists(path);

    public IEnumerable<string> EnumerateFiles(string path) => List(path, "*", false, Files) ?? _real.EnumerateFiles(path);

    public IEnumerable<string> EnumerateFiles(string path, string searchPattern) =>
        List(path, searchPattern, false, Files) ?? _real.EnumerateFiles(path, searchPattern);

    public IEnumerable<string> EnumerateFiles(string path, string searchPattern, SearchOption searchOption) =>
        List(path, searchPattern, searchOption == SearchOption.AllDirectories, Files) ?? _real.EnumerateFiles(path, searchPattern, searchOption);

    public IEnumerable<string> EnumerateFiles(string path, string searchPattern, EnumerationOptions enumerationOptions) =>
        List(path, searchPattern, enumerationOptions.RecurseSubdirectories, Files) ?? _real.EnumerateFiles(path, searchPattern, enumerationOptions);

    public string[] GetFiles(string path) => [.. EnumerateFiles(path)];

    public string[] GetFiles(string path, string searchPattern) => [.. EnumerateFiles(path, searchPattern)];

    public string[] GetFiles(string path, string searchPattern, SearchOption searchOption) => [.. EnumerateFiles(path, searchPattern, searchOption)];

    public string[] GetFiles(string path, string searchPattern, EnumerationOptions enumerationOptions) =>
        [.. EnumerateFiles(path, searchPattern, enumerationOptions)];

    public IEnumerable<string> EnumerateDirectories(string path) => List(path, "*", false, Folders) ?? _real.EnumerateDirectories(path);

    public IEnumerable<string> EnumerateDirectories(string path, string searchPattern) =>
        List(path, searchPattern, false, Folders) ?? _real.EnumerateDirectories(path, searchPattern);

    public IEnumerable<string> EnumerateDirectories(string path, string searchPattern, SearchOption searchOption) =>
        List(path, searchPattern, searchOption == SearchOption.AllDirectories, Folders)
        ?? _real.EnumerateDirectories(path, searchPattern, searchOption);

    public IEnumerable<string> EnumerateDirectories(string path, string searchPattern, EnumerationOptions enumerationOptions) =>
        List(path, searchPattern, enumerationOptions.RecurseSubdirectories, Folders)
        ?? _real.EnumerateDirectories(path, searchPattern, enumerationOptions);

    public string[] GetDirectories(string path) => [.. EnumerateDirectories(path)];

    public string[] GetDirectories(string path, string searchPattern) => [.. EnumerateDirectories(path, searchPattern)];

    public string[] GetDirectories(string path, string searchPattern, SearchOption searchOption) =>
        [.. EnumerateDirectories(path, searchPattern, searchOption)];

    public string[] GetDirectories(string path, string searchPattern, EnumerationOptions enumerationOptions) =>
        [.. EnumerateDirectories(path, searchPattern, enumerationOptions)];

    public IEnumerable<string> EnumerateFileSystemEntries(string path) =>
        List(path, "*", false, Both) ?? _real.EnumerateFileSystemEntries(path);

    public IEnumerable<string> EnumerateFileSystemEntries(string path, string searchPattern) =>
        List(path, searchPattern, false, Both) ?? _real.EnumerateFileSystemEntries(path, searchPattern);

    public IEnumerable<string> EnumerateFileSystemEntries(string path, string searchPattern, SearchOption searchOption) =>
        List(path, searchPattern, searchOption == SearchOption.AllDirectories, Both)
        ?? _real.EnumerateFileSystemEntries(path, searchPattern, searchOption);

    public IEnumerable<string> EnumerateFileSystemEntries(string path, string searchPattern, EnumerationOptions enumerationOptions) =>
        List(path, searchPattern, enumerationOptions.RecurseSubdirectories, Both)
        ?? _real.EnumerateFileSystemEntries(path, searchPattern, enumerationOptions);

    public string[] GetFileSystemEntries(string path) => [.. EnumerateFileSystemEntries(path)];

    public string[] GetFileSystemEntries(string path, string searchPattern) => [.. EnumerateFileSystemEntries(path, searchPattern)];

    public string[] GetFileSystemEntries(string path, string searchPattern, SearchOption searchOption) =>
        [.. EnumerateFileSystemEntries(path, searchPattern, searchOption)];

    public string[] GetFileSystemEntries(string path, string searchPattern, EnumerationOptions enumerationOptions) =>
        [.. EnumerateFileSystemEntries(path, searchPattern, enumerationOptions)];

    // null outside the virtual data folder
    private IEnumerable<string>? List(string path, string pattern, bool recurse, Func<DataFolder, IEnumerable<string>> names)
    {
        if (_paths.ToData(path) is not { } dataPath)
        {
            return null;
        }
        if (!_tree.TryGetFolder(dataPath, out var start))
        {
            throw new DirectoryNotFoundException($"Not in the data folder: {path}");
        }
        return Entries(start, pattern, recurse, names);
    }

    private IEnumerable<string> Entries(DataFolder start, string pattern, bool recurse, Func<DataFolder, IEnumerable<string>> names)
    {
        var pending = new Stack<DataFolder>([start]);
        while (pending.TryPop(out var folder))
        {
            foreach (var name in names(folder).Where(n => FileSystemName.MatchesSimpleExpression(pattern, n, ignoreCase: true)))
            {
                yield return _paths.ToFull(folder.Path.Length == 0 ? name : folder.Path + "/" + name);
            }
            if (recurse)
            {
                foreach (var child in folder.Folders.Values)
                {
                    pending.Push(child);
                }
            }
        }
    }

    private IDirectory Real(string member, params ReadOnlySpan<string?> paths) => _guard.Outside(_real, member, paths);
}
