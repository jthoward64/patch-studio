// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Abstractions;

namespace PatchStudio.Core.GameSetup.VirtualFiles;

/// <summary>Real file version info, refused in the virtual data folder.</summary>
internal sealed class GuardedFileVersionInfoFactory(IFileSystem fileSystem, IFileVersionInfoFactory real, DataFolderGuard guard)
    : IFileVersionInfoFactory
{
    public IFileSystem FileSystem { get; } = fileSystem;

    public IFileVersionInfo GetVersionInfo(string fileName) => guard.Outside(real, nameof(GetVersionInfo), fileName).GetVersionInfo(fileName);
}
