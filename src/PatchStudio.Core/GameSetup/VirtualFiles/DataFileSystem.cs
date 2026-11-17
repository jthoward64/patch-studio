// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Abstractions;

namespace PatchStudio.Core.GameSetup.VirtualFiles;

/// <summary>
/// The real file system with the game's data folder, as <see cref="GameData"/> resolves it, mounted read-only at
/// <see cref="DataFolder"/>. Lets Mutagen read plugins, strings and anything else from the data folder the game sees.
/// Operations the data folder does not support throw <see cref="NotSupportedException"/> there.
/// </summary>
public sealed class DataFileSystem : IFileSystem
{
    private readonly VirtualDataPath _paths = new();

    public DataFileSystem(GameData data)
    {
        var real = new FileSystem();
        var tree = new DataFolderTree(data);
        var guard = new DataFolderGuard(_paths);
        File = new DataFiles(this, real.File, data, tree, _paths, guard);
        Directory = new DataDirectories(this, real.Directory, tree, _paths, guard);
        FileStream = new DataFileStreams(this, real.FileStream, File, _paths);
        FileInfo = new GuardedFileInfoFactory(this, real.FileInfo, guard);
        DirectoryInfo = new GuardedDirectoryInfoFactory(this, real.DirectoryInfo, guard);
        FileSystemWatcher = new GuardedFileSystemWatcherFactory(this, real.FileSystemWatcher, guard);
        FileVersionInfo = new GuardedFileVersionInfoFactory(this, real.FileVersionInfo, guard);
        DriveInfo = real.DriveInfo;
        Path = real.Path;
    }

    /// <summary>The virtual data folder's path; it exists only in this file system.</summary>
    public string DataFolder => _paths.Root;

    public IFile File { get; }

    public IDirectory Directory { get; }

    public IFileStreamFactory FileStream { get; }

    public IFileInfoFactory FileInfo { get; }

    public IDirectoryInfoFactory DirectoryInfo { get; }

    public IFileSystemWatcherFactory FileSystemWatcher { get; }

    public IFileVersionInfoFactory FileVersionInfo { get; }

    public IDriveInfoFactory DriveInfo { get; }

    public IPath Path { get; }
}
