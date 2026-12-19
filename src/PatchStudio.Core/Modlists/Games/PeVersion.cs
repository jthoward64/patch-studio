// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers.Binary;
using System.Reflection.PortableExecutable;

namespace PatchStudio.Core.Modlists.Games;

/// <summary>The file version a Windows executable's version resource carries.</summary>
internal static class PeVersion
{
    private const uint VersionType = 16; // RT_VERSION
    private const uint Subdirectory = 0x8000_0000;
    private const uint FixedSignature = 0xFEEF_04BD;
    private const int FixedInfoOffset = 40; // after VS_VERSIONINFO's header and its key, aligned to 4

    /// <returns>Null when the file is not a PE or has no version resource.</returns>
    public static Version? Of(string path)
    {
        try
        {
            using var pe = new PEReader(File.OpenRead(path));
            var table = pe.PEHeaders.PEHeader?.ResourceTableDirectory ?? default;
            if (table.Size == 0)
            {
                return null;
            }
            var resources = pe.GetSectionData(table.RelativeVirtualAddress).GetContent().AsSpan();
            if (Entry(resources, 0, VersionType) is not { } type || (type & Subdirectory) == 0
                || Entry(resources, (int)(type & ~Subdirectory), null) is not { } name || (name & Subdirectory) == 0
                || Entry(resources, (int)(name & ~Subdirectory), null) is not { } language || (language & Subdirectory) != 0)
            {
                return null;
            }
            var data = pe.GetSectionData((int)BinaryPrimitives.ReadUInt32LittleEndian(resources[(int)language..])).GetContent().AsSpan();
            if (data.Length < FixedInfoOffset + 16 || BinaryPrimitives.ReadUInt32LittleEndian(data[FixedInfoOffset..]) != FixedSignature)
            {
                return null;
            }
            var high = BinaryPrimitives.ReadUInt32LittleEndian(data[(FixedInfoOffset + 8)..]);
            var low = BinaryPrimitives.ReadUInt32LittleEndian(data[(FixedInfoOffset + 12)..]);
            return new Version((int)(high >> 16), (int)(high & 0xFFFF), (int)(low >> 16), (int)(low & 0xFFFF));
        }
        catch (Exception e) when (e is BadImageFormatException or IOException or ArgumentOutOfRangeException or InvalidOperationException)
        {
            return null;
        }
    }

    // a directory's id entry, the one with this id or with none given its first, as its offset word
    private static uint? Entry(ReadOnlySpan<byte> resources, int directory, uint? id)
    {
        var named = BinaryPrimitives.ReadUInt16LittleEndian(resources[(directory + 12)..]);
        var ids = BinaryPrimitives.ReadUInt16LittleEndian(resources[(directory + 14)..]);
        for (var i = named; i < named + ids; i++)
        {
            var entry = resources[(directory + 16 + (i * 8))..];
            if (id is null || BinaryPrimitives.ReadUInt32LittleEndian(entry) == id)
            {
                return BinaryPrimitives.ReadUInt32LittleEndian(entry[4..]);
            }
        }
        return null;
    }
}
