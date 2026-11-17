// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Abstractions;
using System.Runtime.Versioning;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace PatchStudio.Core.GameSetup.VirtualFiles;

// every IFile member not supported in the virtual data folder: refused there, real elsewhere
internal sealed partial class DataFiles
{
    public void AppendAllBytes(string path, byte[] bytes) => Real(nameof(AppendAllBytes), path).AppendAllBytes(path, bytes);

    public void AppendAllBytes(string path, ReadOnlySpan<byte> bytes) => Real(nameof(AppendAllBytes), path).AppendAllBytes(path, bytes);

    public Task AppendAllBytesAsync(string path, byte[] bytes, CancellationToken cancellationToken) => Real(nameof(AppendAllBytesAsync), path).AppendAllBytesAsync(path, bytes, cancellationToken);

    public Task AppendAllBytesAsync(string path, ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken) => Real(nameof(AppendAllBytesAsync), path).AppendAllBytesAsync(path, bytes, cancellationToken);

    public void AppendAllLines(string path, IEnumerable<string> contents) => Real(nameof(AppendAllLines), path).AppendAllLines(path, contents);

    public void AppendAllLines(string path, IEnumerable<string> contents, Encoding encoding) => Real(nameof(AppendAllLines), path).AppendAllLines(path, contents, encoding);

    public Task AppendAllLinesAsync(string path, IEnumerable<string> contents, CancellationToken cancellationToken) => Real(nameof(AppendAllLinesAsync), path).AppendAllLinesAsync(path, contents, cancellationToken);

    public Task AppendAllLinesAsync(string path, IEnumerable<string> contents, Encoding encoding, CancellationToken cancellationToken) => Real(nameof(AppendAllLinesAsync), path).AppendAllLinesAsync(path, contents, encoding, cancellationToken);

    public void AppendAllText(string path, string? contents) => Real(nameof(AppendAllText), path).AppendAllText(path, contents);

    public void AppendAllText(string path, ReadOnlySpan<char> contents) => Real(nameof(AppendAllText), path).AppendAllText(path, contents);

    public void AppendAllText(string path, string? contents, Encoding encoding) => Real(nameof(AppendAllText), path).AppendAllText(path, contents, encoding);

    public void AppendAllText(string path, ReadOnlySpan<char> contents, Encoding encoding) => Real(nameof(AppendAllText), path).AppendAllText(path, contents, encoding);

    public Task AppendAllTextAsync(string path, string? contents, CancellationToken cancellationToken) => Real(nameof(AppendAllTextAsync), path).AppendAllTextAsync(path, contents, cancellationToken);

    public Task AppendAllTextAsync(string path, ReadOnlyMemory<char> contents, CancellationToken cancellationToken) => Real(nameof(AppendAllTextAsync), path).AppendAllTextAsync(path, contents, cancellationToken);

    public Task AppendAllTextAsync(string path, string? contents, Encoding encoding, CancellationToken cancellationToken) => Real(nameof(AppendAllTextAsync), path).AppendAllTextAsync(path, contents, encoding, cancellationToken);

    public Task AppendAllTextAsync(string path, ReadOnlyMemory<char> contents, Encoding encoding, CancellationToken cancellationToken) => Real(nameof(AppendAllTextAsync), path).AppendAllTextAsync(path, contents, encoding, cancellationToken);

    public StreamWriter AppendText(string path) => Real(nameof(AppendText), path).AppendText(path);

    public void Copy(string sourceFileName, string destFileName) => Real(nameof(Copy), sourceFileName, destFileName).Copy(sourceFileName, destFileName);

    public void Copy(string sourceFileName, string destFileName, bool overwrite) => Real(nameof(Copy), sourceFileName, destFileName).Copy(sourceFileName, destFileName, overwrite);

    public FileSystemStream Create(string path) => Real(nameof(Create), path).Create(path);

    public FileSystemStream Create(string path, int bufferSize) => Real(nameof(Create), path).Create(path, bufferSize);

    public FileSystemStream Create(string path, int bufferSize, FileOptions options) => Real(nameof(Create), path).Create(path, bufferSize, options);

    public IFileSystemInfo CreateSymbolicLink(string path, string pathToTarget) => Real(nameof(CreateSymbolicLink), path, pathToTarget).CreateSymbolicLink(path, pathToTarget);

    public StreamWriter CreateText(string path) => Real(nameof(CreateText), path).CreateText(path);

    [SupportedOSPlatform("windows")]
    public void Decrypt(string path) => Real(nameof(Decrypt), path).Decrypt(path);

    public void Delete(string path) => Real(nameof(Delete), path).Delete(path);

    [SupportedOSPlatform("windows")]
    public void Encrypt(string path) => Real(nameof(Encrypt), path).Encrypt(path);

    public FileAttributes GetAttributes(string path) => Real(nameof(GetAttributes), path).GetAttributes(path);

    public FileAttributes GetAttributes(SafeFileHandle fileHandle) => _real.GetAttributes(fileHandle);

    public DateTime GetCreationTime(string path) => Real(nameof(GetCreationTime), path).GetCreationTime(path);

    public DateTime GetCreationTime(SafeFileHandle fileHandle) => _real.GetCreationTime(fileHandle);

    public DateTime GetCreationTimeUtc(string path) => Real(nameof(GetCreationTimeUtc), path).GetCreationTimeUtc(path);

    public DateTime GetCreationTimeUtc(SafeFileHandle fileHandle) => _real.GetCreationTimeUtc(fileHandle);

    public DateTime GetLastAccessTime(string path) => Real(nameof(GetLastAccessTime), path).GetLastAccessTime(path);

    public DateTime GetLastAccessTime(SafeFileHandle fileHandle) => _real.GetLastAccessTime(fileHandle);

    public DateTime GetLastAccessTimeUtc(string path) => Real(nameof(GetLastAccessTimeUtc), path).GetLastAccessTimeUtc(path);

    public DateTime GetLastAccessTimeUtc(SafeFileHandle fileHandle) => _real.GetLastAccessTimeUtc(fileHandle);

    public DateTime GetLastWriteTime(string path) => Real(nameof(GetLastWriteTime), path).GetLastWriteTime(path);

    public DateTime GetLastWriteTime(SafeFileHandle fileHandle) => _real.GetLastWriteTime(fileHandle);

    public DateTime GetLastWriteTimeUtc(string path) => Real(nameof(GetLastWriteTimeUtc), path).GetLastWriteTimeUtc(path);

    public DateTime GetLastWriteTimeUtc(SafeFileHandle fileHandle) => _real.GetLastWriteTimeUtc(fileHandle);

    [UnsupportedOSPlatform("windows")]
    public UnixFileMode GetUnixFileMode(string path) => Real(nameof(GetUnixFileMode), path).GetUnixFileMode(path);

    [UnsupportedOSPlatform("windows")]
    public UnixFileMode GetUnixFileMode(SafeFileHandle fileHandle) => _real.GetUnixFileMode(fileHandle);

    public void Move(string sourceFileName, string destFileName) => Real(nameof(Move), sourceFileName, destFileName).Move(sourceFileName, destFileName);

    public void Move(string sourceFileName, string destFileName, bool overwrite) => Real(nameof(Move), sourceFileName, destFileName).Move(sourceFileName, destFileName, overwrite);

    public FileSystemStream OpenWrite(string path) => Real(nameof(OpenWrite), path).OpenWrite(path);

    public Task<byte[]> ReadAllBytesAsync(string path, CancellationToken cancellationToken) => Real(nameof(ReadAllBytesAsync), path).ReadAllBytesAsync(path, cancellationToken);

    public Task<string[]> ReadAllLinesAsync(string path, CancellationToken cancellationToken) => Real(nameof(ReadAllLinesAsync), path).ReadAllLinesAsync(path, cancellationToken);

    public Task<string[]> ReadAllLinesAsync(string path, Encoding encoding, CancellationToken cancellationToken) => Real(nameof(ReadAllLinesAsync), path).ReadAllLinesAsync(path, encoding, cancellationToken);

    public Task<string> ReadAllTextAsync(string path, CancellationToken cancellationToken) => Real(nameof(ReadAllTextAsync), path).ReadAllTextAsync(path, cancellationToken);

    public Task<string> ReadAllTextAsync(string path, Encoding encoding, CancellationToken cancellationToken) => Real(nameof(ReadAllTextAsync), path).ReadAllTextAsync(path, encoding, cancellationToken);

    public IAsyncEnumerable<string> ReadLinesAsync(string path, CancellationToken cancellationToken) => Real(nameof(ReadLinesAsync), path).ReadLinesAsync(path, cancellationToken);

    public IAsyncEnumerable<string> ReadLinesAsync(string path, Encoding encoding, CancellationToken cancellationToken) => Real(nameof(ReadLinesAsync), path).ReadLinesAsync(path, encoding, cancellationToken);

    public void Replace(string sourceFileName, string destinationFileName, string? destinationBackupFileName) => Real(nameof(Replace), sourceFileName, destinationFileName, destinationBackupFileName).Replace(sourceFileName, destinationFileName, destinationBackupFileName);

    public void Replace(string sourceFileName, string destinationFileName, string? destinationBackupFileName, bool ignoreMetadataErrors) => Real(nameof(Replace), sourceFileName, destinationFileName, destinationBackupFileName).Replace(sourceFileName, destinationFileName, destinationBackupFileName, ignoreMetadataErrors);

    public IFileSystemInfo? ResolveLinkTarget(string linkPath, bool returnFinalTarget) => Real(nameof(ResolveLinkTarget), linkPath).ResolveLinkTarget(linkPath, returnFinalTarget);

    public void SetAttributes(string path, FileAttributes fileAttributes) => Real(nameof(SetAttributes), path).SetAttributes(path, fileAttributes);

    public void SetAttributes(SafeFileHandle fileHandle, FileAttributes fileAttributes) => _real.SetAttributes(fileHandle, fileAttributes);

    public void SetCreationTime(string path, DateTime creationTime) => Real(nameof(SetCreationTime), path).SetCreationTime(path, creationTime);

    public void SetCreationTime(SafeFileHandle fileHandle, DateTime creationTime) => _real.SetCreationTime(fileHandle, creationTime);

    public void SetCreationTimeUtc(string path, DateTime creationTimeUtc) => Real(nameof(SetCreationTimeUtc), path).SetCreationTimeUtc(path, creationTimeUtc);

    public void SetCreationTimeUtc(SafeFileHandle fileHandle, DateTime creationTimeUtc) => _real.SetCreationTimeUtc(fileHandle, creationTimeUtc);

    public void SetLastAccessTime(string path, DateTime lastAccessTime) => Real(nameof(SetLastAccessTime), path).SetLastAccessTime(path, lastAccessTime);

    public void SetLastAccessTime(SafeFileHandle fileHandle, DateTime lastAccessTime) => _real.SetLastAccessTime(fileHandle, lastAccessTime);

    public void SetLastAccessTimeUtc(string path, DateTime lastAccessTimeUtc) => Real(nameof(SetLastAccessTimeUtc), path).SetLastAccessTimeUtc(path, lastAccessTimeUtc);

    public void SetLastAccessTimeUtc(SafeFileHandle fileHandle, DateTime lastAccessTimeUtc) => _real.SetLastAccessTimeUtc(fileHandle, lastAccessTimeUtc);

    public void SetLastWriteTime(string path, DateTime lastWriteTime) => Real(nameof(SetLastWriteTime), path).SetLastWriteTime(path, lastWriteTime);

    public void SetLastWriteTime(SafeFileHandle fileHandle, DateTime lastWriteTime) => _real.SetLastWriteTime(fileHandle, lastWriteTime);

    public void SetLastWriteTimeUtc(string path, DateTime lastWriteTimeUtc) => Real(nameof(SetLastWriteTimeUtc), path).SetLastWriteTimeUtc(path, lastWriteTimeUtc);

    public void SetLastWriteTimeUtc(SafeFileHandle fileHandle, DateTime lastWriteTimeUtc) => _real.SetLastWriteTimeUtc(fileHandle, lastWriteTimeUtc);

    [UnsupportedOSPlatform("windows")]
    public void SetUnixFileMode(string path, UnixFileMode mode) => Real(nameof(SetUnixFileMode), path).SetUnixFileMode(path, mode);

    [UnsupportedOSPlatform("windows")]
    public void SetUnixFileMode(SafeFileHandle fileHandle, UnixFileMode mode) => _real.SetUnixFileMode(fileHandle, mode);

    public void WriteAllBytes(string path, byte[] bytes) => Real(nameof(WriteAllBytes), path).WriteAllBytes(path, bytes);

    public void WriteAllBytes(string path, ReadOnlySpan<byte> bytes) => Real(nameof(WriteAllBytes), path).WriteAllBytes(path, bytes);

    public Task WriteAllBytesAsync(string path, byte[] bytes, CancellationToken cancellationToken) => Real(nameof(WriteAllBytesAsync), path).WriteAllBytesAsync(path, bytes, cancellationToken);

    public Task WriteAllBytesAsync(string path, ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken) => Real(nameof(WriteAllBytesAsync), path).WriteAllBytesAsync(path, bytes, cancellationToken);

    public void WriteAllLines(string path, string[] contents) => Real(nameof(WriteAllLines), path).WriteAllLines(path, contents);

    public void WriteAllLines(string path, IEnumerable<string> contents) => Real(nameof(WriteAllLines), path).WriteAllLines(path, contents);

    public void WriteAllLines(string path, string[] contents, Encoding encoding) => Real(nameof(WriteAllLines), path).WriteAllLines(path, contents, encoding);

    public void WriteAllLines(string path, IEnumerable<string> contents, Encoding encoding) => Real(nameof(WriteAllLines), path).WriteAllLines(path, contents, encoding);

    public Task WriteAllLinesAsync(string path, IEnumerable<string> contents, CancellationToken cancellationToken) => Real(nameof(WriteAllLinesAsync), path).WriteAllLinesAsync(path, contents, cancellationToken);

    public Task WriteAllLinesAsync(string path, IEnumerable<string> contents, Encoding encoding, CancellationToken cancellationToken) => Real(nameof(WriteAllLinesAsync), path).WriteAllLinesAsync(path, contents, encoding, cancellationToken);

    public void WriteAllText(string path, string? contents) => Real(nameof(WriteAllText), path).WriteAllText(path, contents);

    public void WriteAllText(string path, ReadOnlySpan<char> contents) => Real(nameof(WriteAllText), path).WriteAllText(path, contents);

    public void WriteAllText(string path, string? contents, Encoding encoding) => Real(nameof(WriteAllText), path).WriteAllText(path, contents, encoding);

    public void WriteAllText(string path, ReadOnlySpan<char> contents, Encoding encoding) => Real(nameof(WriteAllText), path).WriteAllText(path, contents, encoding);

    public Task WriteAllTextAsync(string path, string? contents, CancellationToken cancellationToken) => Real(nameof(WriteAllTextAsync), path).WriteAllTextAsync(path, contents, cancellationToken);

    public Task WriteAllTextAsync(string path, ReadOnlyMemory<char> contents, CancellationToken cancellationToken) => Real(nameof(WriteAllTextAsync), path).WriteAllTextAsync(path, contents, cancellationToken);

    public Task WriteAllTextAsync(string path, string? contents, Encoding encoding, CancellationToken cancellationToken) => Real(nameof(WriteAllTextAsync), path).WriteAllTextAsync(path, contents, encoding, cancellationToken);

    public Task WriteAllTextAsync(string path, ReadOnlyMemory<char> contents, Encoding encoding, CancellationToken cancellationToken) => Real(nameof(WriteAllTextAsync), path).WriteAllTextAsync(path, contents, encoding, cancellationToken);
}
