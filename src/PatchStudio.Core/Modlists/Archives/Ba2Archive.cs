// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using System.Text;
using PatchStudio.Core.Assets;

namespace PatchStudio.Core.Modlists.Archives;

/// <summary>A Fallout 4 BA2 (versions 1, 7 and 8): general archives, and texture (DX10) archives, whose files open as DDS.</summary>
internal sealed class Ba2Archive : IGameArchive
{
    private const uint Magic = 0x58445442; // "BTDX"
    private const uint General = 0x4C524E47; // "GNRL"
    private const int HeaderSize = 24;
    private const int GeneralEntrySize = 36;

    private readonly string _path;
    private readonly bool _general;
    private readonly Dictionary<string, int> _indices = [with(StringComparer.OrdinalIgnoreCase)];
    private readonly List<Ba2Texture> _textures = [];

    public Ba2Archive(string path)
    {
        _path = path;
        using var reader = new BinaryReader(File.OpenRead(path), Encoding.Latin1);
        if (reader.ReadUInt32() != Magic)
        {
            throw new ProblemException(new UnreadableFile(path, FileKind.Ba2, FileFault.WrongFormat));
        }
        reader.ReadUInt32(); // version
        _general = reader.ReadUInt32() == General;
        var count = reader.ReadUInt32();
        var nameTable = reader.ReadInt64();
        if (nameTable <= 0 || nameTable >= reader.BaseStream.Length)
        {
            throw new ProblemException(new UnreadableFile(path, FileKind.Ba2, FileFault.NoNameTable));
        }
        if (!_general)
        {
            for (var i = 0; i < count; i++)
            {
                _textures.Add(Ba2Texture.Read(reader));
            }
        }
        reader.BaseStream.Position = nameTable;
        var files = new string[count];
        for (var i = 0; i < count; i++)
        {
            files[i] = DataPath.Normalize(Encoding.Latin1.GetString(reader.ReadBytes(reader.ReadUInt16())));
            _indices.TryAdd(files[i], i);
        }
        Files = files;
    }

    public IReadOnlyList<string> Files { get; }

    /// <summary>The format version of the BA2 at <paramref name="path"/> and whether it is a texture (DX10) archive, by its header alone; null when it is
    /// not a BA2.</summary>
    public static (uint Version, bool Textures)? Header(string path)
    {
        using var reader = new BinaryReader(File.OpenRead(path), Encoding.Latin1);
        return reader.ReadUInt32() == Magic ? (reader.ReadUInt32(), reader.ReadUInt32() != General) : null;
    }

    public Stream OpenTexture(string path, int maxSize)
    {
        if (_general)
        {
            using var whole = Open(path);
            return DdsTrim.From(whole, maxSize);
        }
        var texture = _textures[_indices[DataPath.Normalize(path)]];
        using var file = File.OpenRead(_path);
        using var dds = texture.ToDds(file, DdsLayout.Level(texture.Width, texture.Height, texture.Mips, maxSize));
        return DdsTrim.From(dds, maxSize);
    }

    public DdsFacts? Facts(string path)
    {
        if (!_general)
        {
            return DdsFacts.Of(_textures[_indices[DataPath.Normalize(path)]]);
        }
        using var file = Open(path);
        return DdsFacts.Read(file);
    }

    public Stream Open(string path)
    {
        if (!_general)
        {
            using var file = File.OpenRead(_path);
            return _textures[_indices[DataPath.Normalize(path)]].ToDds(file);
        }
        using var reader = new BinaryReader(File.OpenRead(_path));
        var (packedSize, size) = Seek(reader, path);
        var data = reader.ReadBytes((int)(packedSize == 0 ? size : packedSize));
        if (packedSize == 0)
        {
            return new MemoryStream(data, writable: false);
        }
        using var inflater = new ZLibStream(new MemoryStream(data), CompressionMode.Decompress);
        var unpacked = new MemoryStream((int)size);
        inflater.CopyTo(unpacked);
        unpacked.Position = 0;
        return unpacked;
    }

    public int ReadStart(string path, Span<byte> start)
    {
        if (_general)
        {
            using var reader = new BinaryReader(File.OpenRead(_path));
            var (packedSize, size) = Seek(reader, path);
            if (packedSize == 0)
            {
                var length = (int)Math.Min(size, start.Length);
                return reader.BaseStream.ReadAtLeast(start[..length], length, throwOnEndOfStream: false);
            }
        }
        using var file = Open(path);
        return file.ReadAtLeast(start, start.Length, throwOnEndOfStream: false);
    }

    // leaves the reader at the file's data
    private (uint PackedSize, uint Size) Seek(BinaryReader reader, string path)
    {
        reader.BaseStream.Position = HeaderSize + ((long)_indices[DataPath.Normalize(path)] * GeneralEntrySize) + 16;
        var offset = reader.ReadInt64();
        var sizes = (reader.ReadUInt32(), reader.ReadUInt32());
        reader.BaseStream.Position = offset;
        return sizes;
    }
}
