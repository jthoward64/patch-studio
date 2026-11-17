// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;

namespace PatchStudio.Core.GameSetup.Archives;

/// <summary>Reads Bethesda BA2 archives.</summary>
internal static class Ba2
{
    private const uint Magic = 0x58445442; // "BTDX"

    /// <summary>The paths of the files in the archive, <c>/</c> separated.</summary>
    /// <remarks>Only the header and the name table are read; their layout is the same in every version and type.</remarks>
    public static IReadOnlyList<string> ListFiles(string path)
    {
        using var stream = File.OpenRead(path);
        using var reader = new BinaryReader(stream, Encoding.Latin1);
        if (reader.ReadUInt32() != Magic)
        {
            throw new InvalidDataException($"{path} is not a BA2 archive");
        }
        reader.ReadUInt32(); // version
        reader.ReadUInt32(); // type
        var count = reader.ReadUInt32();
        var nameTable = reader.ReadInt64();
        if (nameTable <= 0 || nameTable >= stream.Length)
        {
            throw new InvalidDataException($"{path} has no name table");
        }
        stream.Position = nameTable;
        var names = new string[count];
        for (var i = 0; i < count; i++)
        {
            var length = reader.ReadUInt16();
            names[i] = Encoding.Latin1.GetString(reader.ReadBytes(length)).Replace('\\', '/');
        }
        return names;
    }
}
