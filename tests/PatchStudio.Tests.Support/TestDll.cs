// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers.Binary;
using System.Reflection.PortableExecutable;
using System.Text;

namespace PatchStudio.Tests.Support;

/// <summary>Minimal 64-bit Windows images with one section: script extender plugins with their exports and version data, and programs with a
/// file version.</summary>
public static class TestDll
{
    private const int SectionRva = 0x1000;
    private const int HeadersSize = 0x200;
    private const int OptionalHeader = 0x58;
    private const int ExportDirectory = 0;
    private const int ResourceDirectory = 2;

    /// <summary>A plugin exporting <c>{extender}Plugin_Load</c>, its query function if asked, and its version data if given.</summary>
    public static byte[] Plugin(string extender, byte[]? versionData, bool query = false, Machine machine = Machine.Amd64, DateTimeOffset? built = null)
    {
        List<string> names = [$"{extender}Plugin_Load"];
        if (query)
        {
            names.Add($"{extender}Plugin_Query");
        }
        if (versionData is not null)
        {
            names.Add($"{extender}Plugin_Version");
        }
        names.Sort(StringComparer.Ordinal);
        var n = names.Count;
        var strings = Align(40 + (n * 10), 4);
        var stringBytes = names.Select(s => Encoding.ASCII.GetBytes(s + "\0")).ToList();
        var exportsEnd = strings + stringBytes.Sum(b => b.Length);
        var code = Align(exportsEnd, 16);
        var data = code + 16;
        var section = new byte[data + (versionData?.Length ?? 0)];
        var s = section.AsSpan();
        W32(s, 20, n);
        W32(s, 24, n);
        W32(s, 28, SectionRva + 40);
        W32(s, 32, SectionRva + 40 + (n * 4));
        W32(s, 36, SectionRva + 40 + (n * 8));
        var at = strings;
        for (var i = 0; i < n; i++)
        {
            W32(s, 40 + (i * 4), SectionRva + (names[i].EndsWith("_Version", StringComparison.Ordinal) ? data : code));
            W32(s, 40 + (n * 4) + (i * 4), SectionRva + at);
            BinaryPrimitives.WriteUInt16LittleEndian(s[(40 + (n * 8) + (i * 2))..], (ushort)i);
            stringBytes[i].CopyTo(s[at..]);
            at += stringBytes[i].Length;
        }
        s[code] = 0xC3;
        versionData?.CopyTo(s[data..]);
        return Image(section, ExportDirectory, exportsEnd, machine, built ?? DateTimeOffset.FromUnixTimeSeconds(1_780_000_000), dll: true);
    }

    /// <summary>SKSE's <c>SKSEPlugin_Version</c> data.</summary>
    public static byte[] SkseData(uint independence, uint extendedIndependence, IReadOnlyList<Version> versions, Version? minimum = null, Version? plugin = null)
    {
        var data = VersionData(0x350, 0x308, independence, 0x304, extendedIndependence, 0x30C, versions, 0x34C, minimum, null, 0);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(4), Pack(plugin ?? new(1, 0, 0)));
        return data;
    }

    /// <summary>F4SE's <c>F4SEPlugin_Version</c> data.</summary>
    public static byte[] F4seData(uint address, uint structure, IReadOnlyList<Version> versions, Version? minimum = null, uint reservedBreaking = 0) =>
        VersionData(0x45C, 0x208, address, 0x20C, structure, 0x210, versions, 0x250, minimum, 0x258, reservedBreaking);

    /// <summary>A program whose version resource gives this file version, or with no resources when null.</summary>
    public static byte[] Executable(Version? version)
    {
        if (version is null)
        {
            return Image(new byte[16], ResourceDirectory, 0, Machine.Amd64, DateTimeOffset.UnixEpoch, dll: false);
        }
        // a resource tree as Windows lays it out: type 16 (version), then a name, then a language, then the data entry and VS_VERSIONINFO
        var section = new byte[180];
        var s = section.AsSpan();
        Directory(s, 0, 16, 0x8000_0000 | 24);
        Directory(s, 24, 1, 0x8000_0000 | 48);
        Directory(s, 48, 1033, 72);
        W32(s, 72, SectionRva + 88);
        W32(s, 76, 92);
        BinaryPrimitives.WriteUInt16LittleEndian(s[88..], 92);
        BinaryPrimitives.WriteUInt16LittleEndian(s[90..], 52);
        Encoding.Unicode.GetBytes("VS_VERSION_INFO\0").CopyTo(s[94..]);
        BinaryPrimitives.WriteUInt32LittleEndian(s[128..], 0xFEEF_04BD);
        W32(s, 132, 0x0001_0000);
        W32(s, 136, (version.Major << 16) | version.Minor);
        W32(s, 140, (Math.Max(version.Build, 0) << 16) | Math.Max(version.Revision, 0));
        return Image(section, ResourceDirectory, section.Length, Machine.Amd64, DateTimeOffset.UnixEpoch, dll: false);
    }

    // a resource directory with one id entry
    private static void Directory(Span<byte> s, int offset, int id, uint entry)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(s[(offset + 14)..], 1);
        W32(s, offset + 16, id);
        BinaryPrimitives.WriteUInt32LittleEndian(s[(offset + 20)..], entry);
    }

    private static byte[] VersionData(int size, int independenceAt, uint independence, int extendedAt, uint extendedIndependence, int versionsAt,
        IReadOnlyList<Version> versions, int minimumAt, Version? minimum, int? reservedAt, uint reserved)
    {
        var data = new byte[size];
        var s = data.AsSpan();
        W32(s, 0, 1);
        "Test"u8.CopyTo(s[8..]);
        BinaryPrimitives.WriteUInt32LittleEndian(s[independenceAt..], independence);
        BinaryPrimitives.WriteUInt32LittleEndian(s[extendedAt..], extendedIndependence);
        for (var i = 0; i < versions.Count; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(s[(versionsAt + (i * 4))..], Pack(versions[i]));
        }
        if (minimum is not null)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(s[minimumAt..], Pack(minimum));
        }
        if (reservedAt is { } r)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(s[r..], reserved);
        }
        return data;
    }

    private static uint Pack(Version v) =>
        ((uint)v.Major << 24) | ((uint)v.Minor << 16) | ((uint)Math.Max(v.Build, 0) << 4) | (uint)Math.Max(v.Revision, 0);

    private static byte[] Image(byte[] section, int directory, int directorySize, Machine machine, DateTimeOffset built, bool dll)
    {
        var raw = Align(section.Length, HeadersSize);
        var file = new byte[HeadersSize + raw];
        var s = file.AsSpan();
        "MZ"u8.CopyTo(s);
        W32(s, 0x3C, 0x40);
        "PE\0\0"u8.CopyTo(s[0x40..]);
        BinaryPrimitives.WriteUInt16LittleEndian(s[0x44..], (ushort)machine);
        BinaryPrimitives.WriteUInt16LittleEndian(s[0x46..], 1);
        BinaryPrimitives.WriteUInt32LittleEndian(s[0x48..], (uint)built.ToUnixTimeSeconds());
        BinaryPrimitives.WriteUInt16LittleEndian(s[0x54..], 240);
        BinaryPrimitives.WriteUInt16LittleEndian(s[0x56..], (ushort)(0x0022 | (dll ? 0x2000 : 0)));
        var o = s[OptionalHeader..];
        BinaryPrimitives.WriteUInt16LittleEndian(o, 0x20B);
        BinaryPrimitives.WriteUInt64LittleEndian(o[24..], 0x1_8000_0000);
        W32(o, 32, SectionRva);
        W32(o, 36, HeadersSize);
        BinaryPrimitives.WriteUInt16LittleEndian(o[40..], 6);
        BinaryPrimitives.WriteUInt16LittleEndian(o[48..], 6);
        W32(o, 56, SectionRva + Align(section.Length, SectionRva));
        W32(o, 60, HeadersSize);
        BinaryPrimitives.WriteUInt16LittleEndian(o[68..], 2);
        W32(o, 108, 16);
        if (directorySize > 0)
        {
            W32(o, 112 + (directory * 8), SectionRva);
            W32(o, 116 + (directory * 8), directorySize);
        }
        var header = o[240..];
        ".rdata"u8.CopyTo(header);
        W32(header, 8, section.Length);
        W32(header, 12, SectionRva);
        W32(header, 16, raw);
        W32(header, 20, HeadersSize);
        BinaryPrimitives.WriteUInt32LittleEndian(header[36..], 0x4000_0040);
        section.CopyTo(s[HeadersSize..]);
        return file;
    }

    private static void W32(Span<byte> span, int offset, int value) => BinaryPrimitives.WriteInt32LittleEndian(span[offset..], value);

    private static int Align(int value, int alignment) => (value + alignment - 1) / alignment * alignment;
}
