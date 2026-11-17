// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using System.Text;

namespace PatchStudio.Core.Tests;

internal static class TestBa2
{
    /// <summary>Writes a version 8 BA2; general unless <paramref name="type"/> says otherwise.</summary>
    /// <param name="path">Where to write the archive.</param>
    /// <param name="files">Archive path and contents; a <c>*</c> before the path stores the file compressed.</param>
    /// <param name="type"><c>GNRL</c> or <c>DX10</c>.</param>
    public static void Write(string path, IReadOnlyList<(string Name, string Contents)> files, string type = "GNRL") =>
        Write(path, [.. files.Select(f => (f.Name, Encoding.UTF8.GetBytes(f.Contents)))], type);

    /// <summary>Writes a version 8 BA2; general unless <paramref name="type"/> says otherwise.</summary>
    /// <param name="path">Where to write the archive.</param>
    /// <param name="files">Archive path and contents; a <c>*</c> before the path stores the file compressed.</param>
    /// <param name="type"><c>GNRL</c> or <c>DX10</c>.</param>
    public static void Write(string path, IReadOnlyList<(string Name, byte[] Contents)> files, string type = "GNRL")
    {
        var blobs = files.Select(f => f.Name.StartsWith('*', StringComparison.Ordinal) ? Deflate(f.Contents) : f.Contents).ToList();
        var dataStart = 24L + (36L * files.Count);
        var nameTable = dataStart + blobs.Sum(b => b.Length);
        using var writer = new BinaryWriter(File.Create(path));
        writer.Write(Encoding.ASCII.GetBytes("BTDX"));
        writer.Write(8u);
        writer.Write(Encoding.ASCII.GetBytes(type));
        writer.Write((uint)files.Count);
        writer.Write(nameTable);
        var offset = dataStart;
        for (var i = 0; i < files.Count; i++)
        {
            var compressed = files[i].Name.StartsWith('*', StringComparison.Ordinal);
            writer.Write(new byte[16]);
            writer.Write(offset);
            writer.Write(compressed ? (uint)blobs[i].Length : 0u);
            writer.Write((uint)files[i].Contents.Length);
            writer.Write(0xBAADF00Du);
            offset += blobs[i].Length;
        }
        blobs.ForEach(writer.Write);
        foreach (var (name, _) in files)
        {
            writer.Write((ushort)name.TrimStart('*').Length);
            writer.Write(Encoding.ASCII.GetBytes(name.TrimStart('*')));
        }
    }

    private static byte[] Deflate(byte[] contents)
    {
        using var output = new MemoryStream();
        using (var zlib = new ZLibStream(output, CompressionLevel.Optimal))
        {
            zlib.Write(contents);
        }
        return output.ToArray();
    }
}
