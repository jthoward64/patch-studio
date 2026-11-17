// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Abstractions;

namespace PatchStudio.Core.GameSetup.VirtualFiles;

/// <summary>Real file info, refused in the virtual data folder.</summary>
internal sealed class GuardedFileInfoFactory(IFileSystem fileSystem, IFileInfoFactory real, DataFolderGuard guard) : IFileInfoFactory
{
    public IFileSystem FileSystem { get; } = fileSystem;

    public IFileInfo New(string fileName) => guard.Outside(real, nameof(New), fileName).New(fileName);

    public IFileInfo? Wrap(FileInfo? fileInfo) => guard.Outside(real, nameof(Wrap), fileInfo?.FullName).Wrap(fileInfo);
}
