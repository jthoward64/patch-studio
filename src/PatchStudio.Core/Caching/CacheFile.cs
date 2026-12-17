// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.MemoryMappedFiles;
using System.Security.Cryptography;
using System.Text;

namespace PatchStudio.Core.Caching;

/// <summary>A file kept between sessions: a header naming what it was written for, then a payload trusted only while its hash matches.</summary>
public static class CacheFile
{
    private static long _writes;

    /// <summary>The payload, when the file is there, was written for this header and is whole.</summary>
    /// <param name="path">The file.</param>
    /// <param name="header">What it must have been written for.</param>
    /// <param name="read">Reads the payload.</param>
    /// <returns>Null when the file is absent, written for another header, cut short, damaged, or its payload does not read.</returns>
    public static T? Read<T>(string path, string header, Func<BinaryReader, T> read) where T : class => Untrusted.Try(() =>
    {
        using var stream = Verified(File.OpenRead, path, header, out var start, out _);
        if (stream is null)
        {
            return null;
        }
        stream.Position = start;
        using var body = new BinaryReader(stream, Encoding.UTF8);
        return read(body);
    });

    /// <summary>The payload mapped into memory, read only, when the file is there, was written for this header and is whole.</summary>
    /// <param name="path">The file.</param>
    /// <param name="header">What it must have been written for.</param>
    /// <param name="temporary">Whether the file goes once no longer mapped, or at once where a mapped file can be deleted.</param>
    /// <returns>Null when the file is absent, written for another header, cut short or damaged.</returns>
    public static MappedPayload? Map(string path, string header, bool temporary = false) => Untrusted.Try(() =>
    {
        if (Verified(temporary ? OpenTemporary : File.OpenRead, path, header, out var start, out var length) is not { } stream)
        {
            return null;
        }
        try
        {
            var file = MemoryMappedFile.CreateFromFile(stream, null, 0, MemoryMappedFileAccess.Read, HandleInheritability.None, leaveOpen: false);
            var payload = new MappedPayload(file, file.CreateViewAccessor(start, length, MemoryMappedFileAccess.Read), length);
            // closing is not certain to run when the process ends, and only Windows then deletes the file itself
            if (temporary && !OperatingSystem.IsWindows())
            {
                File.Delete(path);
            }
            return payload;
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    });

    /// <summary>Writes the file beside its path and moves it over, so one cut short never stands; a failure leaves the old file or none.</summary>
    /// <param name="path">The file.</param>
    /// <param name="header">What it is written for.</param>
    /// <param name="write">Writes the payload.</param>
    /// <returns>Whether the file was written.</returns>
    public static bool Write(string path, string header, Action<BinaryWriter> write) => Untrusted.Try(() =>
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = $"{path}.{Environment.ProcessId}.{Interlocked.Increment(ref _writes)}.tmp";
        try
        {
            using (var stream = File.Create(temporary))
            using (var writer = new BinaryWriter(stream, Encoding.UTF8))
            {
                writer.Write(header);
                var sizes = stream.Position;
                writer.Write(new byte[SHA256.HashSizeInBytes]);
                writer.Write(0L);
                var start = stream.Position;
                write(writer);
                writer.Flush();
                var length = stream.Position - start;
                stream.Position = start;
                var hash = SHA256.HashData(stream);
                stream.Position = sizes;
                writer.Write(hash);
                writer.Write(length);
            }
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
        return path;
    }) is not null;

    private static FileStream OpenTemporary(string path) =>
        new(path, new FileStreamOptions { Share = FileShare.Read | FileShare.Delete, Options = FileOptions.DeleteOnClose });

    // the file open after its header, with where its payload starts and how long it is, once the payload's hash matches; null otherwise
    private static FileStream? Verified(Func<string, FileStream> open, string path, string header, out long start, out long length)
    {
        (start, length) = (0, 0);
        if (!File.Exists(path))
        {
            return null;
        }
        var stream = open(path);
        try
        {
            using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
            if (reader.ReadString() != header)
            {
                stream.Dispose();
                return null;
            }
            var hash = reader.ReadBytes(SHA256.HashSizeInBytes);
            length = reader.ReadInt64();
            start = stream.Position;
            if (length < 0 || length != stream.Length - start || !SHA256.HashData(stream).AsSpan().SequenceEqual(hash))
            {
                stream.Dispose();
                return null;
            }
            return stream;
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }
}

/// <summary>A cache file's payload mapped into memory, read only; the file stays mapped until disposed.</summary>
/// <param name="file">The mapping, owned.</param>
/// <param name="view">The payload's bytes, owned.</param>
/// <param name="length">How many bytes the payload has.</param>
public sealed class MappedPayload(MemoryMappedFile file, MemoryMappedViewAccessor view, long length) : IDisposable
{
    /// <summary>The payload's bytes from its start.</summary>
    public MemoryMappedViewAccessor View { get; } = view;

    /// <summary>How many bytes the payload has.</summary>
    public long Length { get; } = length;

    public void Dispose()
    {
        View.Dispose();
        file.Dispose();
    }
}
