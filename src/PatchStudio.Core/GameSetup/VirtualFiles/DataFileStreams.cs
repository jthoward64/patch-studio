// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Abstractions;
using Microsoft.Win32.SafeHandles;

namespace PatchStudio.Core.GameSetup.VirtualFiles;

/// <summary>Opens streams: the virtual data folder's files through <see cref="DataFiles"/>, other paths for real.</summary>
internal sealed class DataFileStreams(IFileSystem fileSystem, IFileStreamFactory real, IFile files, VirtualDataPath paths) : IFileStreamFactory
{
    public IFileSystem FileSystem { get; } = fileSystem;

    public FileSystemStream New(string path, FileMode mode) =>
        paths.ToData(path) is null ? real.New(path, mode) : files.Open(path, mode);

    public FileSystemStream New(string path, FileMode mode, FileAccess access) =>
        paths.ToData(path) is null ? real.New(path, mode, access) : files.Open(path, mode, access);

    public FileSystemStream New(string path, FileMode mode, FileAccess access, FileShare share) =>
        paths.ToData(path) is null ? real.New(path, mode, access, share) : files.Open(path, mode, access, share);

    public FileSystemStream New(string path, FileMode mode, FileAccess access, FileShare share, int bufferSize) =>
        paths.ToData(path) is null ? real.New(path, mode, access, share, bufferSize) : files.Open(path, mode, access, share);

    public FileSystemStream New(string path, FileMode mode, FileAccess access, FileShare share, int bufferSize, bool useAsync) =>
        paths.ToData(path) is null ? real.New(path, mode, access, share, bufferSize, useAsync) : files.Open(path, mode, access, share);

    public FileSystemStream New(string path, FileMode mode, FileAccess access, FileShare share, int bufferSize, FileOptions options) =>
        paths.ToData(path) is null ? real.New(path, mode, access, share, bufferSize, options) : files.Open(path, mode, access, share);

    public FileSystemStream New(string path, FileStreamOptions options) =>
        paths.ToData(path) is null ? real.New(path, options) : files.Open(path, options.Mode, options.Access, options.Share);

    public FileSystemStream New(SafeFileHandle handle, FileAccess access) => real.New(handle, access);

    public FileSystemStream New(SafeFileHandle handle, FileAccess access, int bufferSize) => real.New(handle, access, bufferSize);

    public FileSystemStream New(SafeFileHandle handle, FileAccess access, int bufferSize, bool isAsync) => real.New(handle, access, bufferSize, isAsync);

    public FileSystemStream Wrap(FileStream fileStream) => real.Wrap(fileStream);
}
