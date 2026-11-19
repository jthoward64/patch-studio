// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Security.Cryptography;
using System.Text;

namespace PatchStudio.Core.Caching;

/// <summary>A file kept between sessions: a header naming what it was written for, then a payload trusted only while its hash matches.</summary>
public static class CacheFile
{
    /// <summary>The payload, when the file is there, was written for this header and is whole.</summary>
    /// <param name="path">The file.</param>
    /// <param name="header">What it must have been written for.</param>
    /// <param name="read">Reads the payload.</param>
    /// <returns>Null when the file is absent, written for another header, cut short, damaged, or its payload does not read.</returns>
    public static T? Read<T>(string path, string header, Func<BinaryReader, T> read) where T : class => Untrusted.Try(() =>
    {
        if (!File.Exists(path))
        {
            return null;
        }
        using var reader = new BinaryReader(File.OpenRead(path), Encoding.UTF8);
        if (reader.ReadString() != header)
        {
            return null;
        }
        var hash = reader.ReadBytes(SHA256.HashSizeInBytes);
        var length = reader.ReadInt64();
        if (length < 0 || length > reader.BaseStream.Length - reader.BaseStream.Position)
        {
            return null;
        }
        var payload = reader.ReadBytes((int)length);
        if (!SHA256.HashData(payload).AsSpan().SequenceEqual(hash))
        {
            return null;
        }
        using var body = new BinaryReader(new MemoryStream(payload), Encoding.UTF8);
        return read(body);
    });

    /// <summary>Writes the file beside its path and moves it over, so one cut short never stands; a failure leaves the old file or none.</summary>
    /// <param name="path">The file.</param>
    /// <param name="header">What it is written for.</param>
    /// <param name="write">Writes the payload.</param>
    public static void Write(string path, string header, Action<BinaryWriter> write) => Untrusted.Try(() =>
    {
        var payload = new MemoryStream();
        using (var body = new BinaryWriter(payload, Encoding.UTF8, leaveOpen: true))
        {
            write(body);
        }
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = $"{path}.{Environment.ProcessId}.tmp";
        try
        {
            using (var writer = new BinaryWriter(File.Create(temporary), Encoding.UTF8))
            {
                writer.Write(header);
                writer.Write(SHA256.HashData(payload.GetBuffer().AsSpan(0, (int)payload.Length)));
                writer.Write(payload.Length);
                writer.Write(payload.GetBuffer(), 0, (int)payload.Length);
            }
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
        return path;
    });
}
