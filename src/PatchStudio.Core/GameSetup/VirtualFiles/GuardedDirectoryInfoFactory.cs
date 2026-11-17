// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Abstractions;

namespace PatchStudio.Core.GameSetup.VirtualFiles;

/// <summary>Real folder info, refused in the virtual data folder.</summary>
internal sealed class GuardedDirectoryInfoFactory(IFileSystem fileSystem, IDirectoryInfoFactory real, DataFolderGuard guard) : IDirectoryInfoFactory
{
    public IFileSystem FileSystem { get; } = fileSystem;

    public IDirectoryInfo New(string path) => guard.Outside(real, nameof(New), path).New(path);

    public IDirectoryInfo? Wrap(DirectoryInfo? directoryInfo) => guard.Outside(real, nameof(Wrap), directoryInfo?.FullName).Wrap(directoryInfo);
}
