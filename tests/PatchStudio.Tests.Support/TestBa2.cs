// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using System.Text;

namespace PatchStudio.Tests.Support;

public static class TestBa2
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

    /// <summary>Writes a version 8 DX10 BA2 of single-chunk textures, packed with zlib.</summary>
    /// <param name="path">Where to write the archive.</param>
    /// <param name="textures">Archive path, size, DXGI format, mip count and the mips' bytes.</param>
    public static void WriteTextures(string path, IReadOnlyList<(string Name, int Width, int Height, byte Format, byte Mips, byte[] Data)> textures)
    {
        var blobs = textures.Select(t => Deflate(t.Data)).ToList();
        var dataStart = 24L + (48L * textures.Count);
        var nameTable = dataStart + blobs.Sum(b => b.Length);
        using var writer = new BinaryWriter(File.Create(path));
        writer.Write(Encoding.ASCII.GetBytes("BTDX"));
        writer.Write(8u);
        writer.Write(Encoding.ASCII.GetBytes("DX10"));
        writer.Write((uint)textures.Count);
        writer.Write(nameTable);
        var offset = dataStart;
        for (var i = 0; i < textures.Count; i++)
        {
            var (_, width, height, format, mips, data) = textures[i];
            writer.Write(new byte[12]);
            writer.Write((byte)0);
            writer.Write((byte)1);
            writer.Write((ushort)24);
            writer.Write((ushort)height);
            writer.Write((ushort)width);
            writer.Write(mips);
            writer.Write(format);
            writer.Write((ushort)0x800);
            writer.Write(offset);
            writer.Write((uint)blobs[i].Length);
            writer.Write((uint)data.Length);
            writer.Write((ushort)0);
            writer.Write((ushort)(mips - 1));
            writer.Write(0xBAADF00Du);
            offset += blobs[i].Length;
        }
        blobs.ForEach(writer.Write);
        foreach (var (name, _, _, _, _, _) in textures)
        {
            writer.Write((ushort)name.Length);
            writer.Write(Encoding.ASCII.GetBytes(name));
        }
    }

    /// <summary>A DX10 BA2 holding one texture split into chunks, each a run of its mip levels, packed.</summary>
    public static void WriteChunkedTexture(string path, string name, int width, int height, byte format, IReadOnlyList<(int FirstMip, int LastMip, byte[] Data)> chunks)
    {
        var blobs = chunks.Select(c => Deflate(c.Data)).ToList();
        var dataStart = 24L + 24 + (24L * chunks.Count);
        using var writer = new BinaryWriter(File.Create(path));
        writer.Write(Encoding.ASCII.GetBytes("BTDX"));
        writer.Write(8u);
        writer.Write(Encoding.ASCII.GetBytes("DX10"));
        writer.Write(1u);
        writer.Write(dataStart + blobs.Sum(b => b.Length));
        writer.Write(new byte[12]);
        writer.Write((byte)0);
        writer.Write((byte)chunks.Count);
        writer.Write((ushort)24);
        writer.Write((ushort)height);
        writer.Write((ushort)width);
        writer.Write((byte)(chunks[^1].LastMip + 1));
        writer.Write(format);
        writer.Write((ushort)0x800);
        var offset = dataStart;
        for (var i = 0; i < chunks.Count; i++)
        {
            writer.Write(offset);
            writer.Write((uint)blobs[i].Length);
            writer.Write((uint)chunks[i].Data.Length);
            writer.Write((ushort)chunks[i].FirstMip);
            writer.Write((ushort)chunks[i].LastMip);
            writer.Write(0xBAADF00Du);
            offset += blobs[i].Length;
        }
        blobs.ForEach(writer.Write);
        writer.Write((ushort)name.Length);
        writer.Write(Encoding.ASCII.GetBytes(name));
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
