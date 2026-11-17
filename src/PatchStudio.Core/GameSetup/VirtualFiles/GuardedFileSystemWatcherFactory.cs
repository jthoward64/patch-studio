// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Abstractions;

namespace PatchStudio.Core.GameSetup.VirtualFiles;

/// <summary>Real file watchers, refused in the virtual data folder.</summary>
internal sealed class GuardedFileSystemWatcherFactory(IFileSystem fileSystem, IFileSystemWatcherFactory real, DataFolderGuard guard)
    : IFileSystemWatcherFactory
{
    public IFileSystem FileSystem { get; } = fileSystem;

    public IFileSystemWatcher New() => real.New();

    public IFileSystemWatcher New(string path) => guard.Outside(real, nameof(New), path).New(path);

    public IFileSystemWatcher New(string path, string filter) => guard.Outside(real, nameof(New), path).New(path, filter);

    public IFileSystemWatcher? Wrap(FileSystemWatcher? fileSystemWatcher) =>
        guard.Outside(real, nameof(Wrap), fileSystemWatcher?.Path).Wrap(fileSystemWatcher);
}
