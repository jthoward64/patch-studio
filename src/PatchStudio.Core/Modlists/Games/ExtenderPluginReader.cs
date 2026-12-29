// SPDX-FileCopyrightText: 2026 ChrisDKN
// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only
// Ported from https://github.com/ChrisDKN/Amethyst-Mod-Manager edde06e518c0a3ca5ba47a8bbf065c4ecc4a8f92: src/Utils/bethesda/skse_plugins.py

using System.Buffers.Binary;
using System.Reflection.PortableExecutable;
using System.Text;
using PatchStudio.Contract;

namespace PatchStudio.Core.Modlists.Games;

/// <summary>What a script extender plugin declares, read from its headers and exports without loading it.</summary>
internal static class ExtenderPluginReader
{
    private const int ExportDirectorySize = 40;
    private const int MaxExports = 65536;
    private const int MaxExportName = 128;

    /// <summary>The loose DLLs in the extender's plugin folder that export its plugin functions.</summary>
    public static IReadOnlyList<ExtenderPlugin> Of(GameData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var game = GameInfo.Of(data.Source.Release);
        return [.. data.FilesUnder(game.Extender.Plugins, nested: false)
            .Where(f => f.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(data.LoosePath).OfType<string>()
            .Select(p => Read(p, game.Extender, game.ExtenderLayout)).OfType<ExtenderPlugin>()];
    }

    /// <returns>Null when the file is not a DLL or exports none of the extender's plugin functions.</returns>
    public static ExtenderPlugin? Read(string path, ScriptExtender extender, ExtenderLayout layout)
    {
        ArgumentNullException.ThrowIfNull(extender);
        ArgumentNullException.ThrowIfNull(layout);
        try
        {
            using var pe = new PEReader(File.OpenRead(path));
            var headers = pe.PEHeaders;
            if (!headers.IsDll || headers.PEHeader is not { } optional || optional.ExportTableDirectory.Size < ExportDirectorySize)
            {
                return null;
            }
            var prefix = $"{extender.Name}Plugin_";
            var exports = Exports(pe, optional.ExportTableDirectory, [$"{prefix}Version", $"{prefix}Load", $"{prefix}Query"]);
            if (exports.Count == 0)
            {
                return null;
            }
            var coff = headers.CoffHeader;
            var data = coff.Machine == Machine.Amd64 && exports.TryGetValue($"{prefix}Version", out var version) ? VersionData(At(pe, version, layout.Size), layout) : null;
            return new ExtenderPlugin(Path.GetFileName(path), coff.Machine, DateTimeOffset.FromUnixTimeSeconds((uint)coff.TimeDateStamp),
                exports.ContainsKey($"{prefix}Query"), data);
        }
        catch (Exception e) when (e is BadImageFormatException or IOException or ArgumentOutOfRangeException or InvalidOperationException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // the wanted names the DLL exports itself, not forwarded to another DLL, by their addresses
    private static Dictionary<string, int> Exports(PEReader pe, DirectoryEntry directory, IReadOnlyList<string> wanted)
    {
        var table = At(pe, directory.RelativeVirtualAddress, ExportDirectorySize);
        var functions = BinaryPrimitives.ReadInt32LittleEndian(table[20..]);
        var names = BinaryPrimitives.ReadInt32LittleEndian(table[24..]);
        if (names <= 0 || functions < names || functions > MaxExports)
        {
            return [];
        }
        var addresses = At(pe, BinaryPrimitives.ReadInt32LittleEndian(table[28..]), functions * 4);
        var nameAddresses = At(pe, BinaryPrimitives.ReadInt32LittleEndian(table[32..]), names * 4);
        var ordinals = At(pe, BinaryPrimitives.ReadInt32LittleEndian(table[36..]), names * 2);
        Dictionary<string, int> found = [];
        for (var i = 0; i < names; i++)
        {
            var name = Name(pe, BinaryPrimitives.ReadInt32LittleEndian(nameAddresses[(i * 4)..]));
            if (!wanted.Contains(name, StringComparer.Ordinal))
            {
                continue;
            }
            var ordinal = BinaryPrimitives.ReadUInt16LittleEndian(ordinals[(i * 2)..]);
            if (ordinal >= functions)
            {
                throw new BadImageFormatException("Export ordinal past the function table.");
            }
            var address = BinaryPrimitives.ReadInt32LittleEndian(addresses[(ordinal * 4)..]);
            if (address != 0 && (address < directory.RelativeVirtualAddress || address >= directory.RelativeVirtualAddress + directory.Size))
            {
                found[name] = address;
            }
        }
        return found;
    }

    private static ExtenderVersionData? VersionData(ReadOnlySpan<byte> data, ExtenderLayout layout)
    {
        if (BinaryPrimitives.ReadUInt32LittleEndian(data) != 1 || data[8] == 0)
        {
            return null;
        }
        List<Version> versions = [];
        for (var i = 0; i < 16; i++)
        {
            var packed = BinaryPrimitives.ReadUInt32LittleEndian(data[(layout.Versions + (i * 4))..]);
            if (packed == 0)
            {
                break;
            }
            versions.Add(Unpack(packed));
        }
        var minimum = BinaryPrimitives.ReadUInt32LittleEndian(data[layout.Minimum..]);
        return new ExtenderVersionData(
            BinaryPrimitives.ReadUInt32LittleEndian(data[layout.Independence..]),
            BinaryPrimitives.ReadUInt32LittleEndian(data[layout.ExtendedIndependence..]),
            versions,
            minimum == 0 ? null : Unpack(minimum),
            layout.ReservedBreaking is { } reserved ? BinaryPrimitives.ReadUInt32LittleEndian(data[reserved..]) : 0)
        {
            Plugin = Unpack(BinaryPrimitives.ReadUInt32LittleEndian(data[4..])),
        };
    }

    // the extenders' packing: major 8 bits, minor 8, build 12, then 4 that name the store
    private static Version Unpack(uint packed) =>
        new((int)(packed >> 24), (int)((packed >> 16) & 0xFF), (int)((packed >> 4) & 0xFFF), (int)(packed & 0xF));

    private static string Name(PEReader pe, int address)
    {
        var block = pe.GetSectionData(address);
        var bytes = block.GetContent(0, Math.Min(block.Length, MaxExportName)).AsSpan();
        var end = bytes.IndexOf((byte)0);
        return end < 0 ? "" : Encoding.ASCII.GetString(bytes[..end]);
    }

    private static ReadOnlySpan<byte> At(PEReader pe, int address, int length)
    {
        var block = pe.GetSectionData(address);
        return block.Length < length ? throw new BadImageFormatException("Data past the end of its section.") : block.GetContent(0, length).AsSpan();
    }
}
