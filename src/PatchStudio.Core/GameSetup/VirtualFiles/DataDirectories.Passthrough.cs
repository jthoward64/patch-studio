// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Abstractions;

namespace PatchStudio.Core.GameSetup.VirtualFiles;

// every IDirectory member not supported in the virtual data folder: refused there, real elsewhere
internal sealed partial class DataDirectories
{
    public IDirectoryInfo CreateDirectory(string path) => Real(nameof(CreateDirectory), path).CreateDirectory(path);

    public IDirectoryInfo CreateDirectory(string path, UnixFileMode unixCreateMode) => Real(nameof(CreateDirectory), path).CreateDirectory(path, unixCreateMode);

    public IFileSystemInfo CreateSymbolicLink(string path, string pathToTarget) => Real(nameof(CreateSymbolicLink), path, pathToTarget).CreateSymbolicLink(path, pathToTarget);

    public IDirectoryInfo CreateTempSubdirectory(string? prefix) => _real.CreateTempSubdirectory(prefix);

    public void Delete(string path) => Real(nameof(Delete), path).Delete(path);

    public void Delete(string path, bool recursive) => Real(nameof(Delete), path).Delete(path, recursive);

    public DateTime GetCreationTime(string path) => Real(nameof(GetCreationTime), path).GetCreationTime(path);

    public DateTime GetCreationTimeUtc(string path) => Real(nameof(GetCreationTimeUtc), path).GetCreationTimeUtc(path);

    public string GetCurrentDirectory() => _real.GetCurrentDirectory();

    public string GetDirectoryRoot(string path) => Real(nameof(GetDirectoryRoot), path).GetDirectoryRoot(path);

    public DateTime GetLastAccessTime(string path) => Real(nameof(GetLastAccessTime), path).GetLastAccessTime(path);

    public DateTime GetLastAccessTimeUtc(string path) => Real(nameof(GetLastAccessTimeUtc), path).GetLastAccessTimeUtc(path);

    public DateTime GetLastWriteTime(string path) => Real(nameof(GetLastWriteTime), path).GetLastWriteTime(path);

    public DateTime GetLastWriteTimeUtc(string path) => Real(nameof(GetLastWriteTimeUtc), path).GetLastWriteTimeUtc(path);

    public string[] GetLogicalDrives() => _real.GetLogicalDrives();

    public IDirectoryInfo? GetParent(string path) => Real(nameof(GetParent), path).GetParent(path);

    public void Move(string sourceDirName, string destDirName) => Real(nameof(Move), sourceDirName, destDirName).Move(sourceDirName, destDirName);

    public IFileSystemInfo? ResolveLinkTarget(string linkPath, bool returnFinalTarget) => Real(nameof(ResolveLinkTarget), linkPath).ResolveLinkTarget(linkPath, returnFinalTarget);

    public void SetCreationTime(string path, DateTime creationTime) => Real(nameof(SetCreationTime), path).SetCreationTime(path, creationTime);

    public void SetCreationTimeUtc(string path, DateTime creationTimeUtc) => Real(nameof(SetCreationTimeUtc), path).SetCreationTimeUtc(path, creationTimeUtc);

    public void SetCurrentDirectory(string path) => Real(nameof(SetCurrentDirectory), path).SetCurrentDirectory(path);

    public void SetLastAccessTime(string path, DateTime lastAccessTime) => Real(nameof(SetLastAccessTime), path).SetLastAccessTime(path, lastAccessTime);

    public void SetLastAccessTimeUtc(string path, DateTime lastAccessTimeUtc) => Real(nameof(SetLastAccessTimeUtc), path).SetLastAccessTimeUtc(path, lastAccessTimeUtc);

    public void SetLastWriteTime(string path, DateTime lastWriteTime) => Real(nameof(SetLastWriteTime), path).SetLastWriteTime(path, lastWriteTime);

    public void SetLastWriteTimeUtc(string path, DateTime lastWriteTimeUtc) => Real(nameof(SetLastWriteTimeUtc), path).SetLastWriteTimeUtc(path, lastWriteTimeUtc);
}
