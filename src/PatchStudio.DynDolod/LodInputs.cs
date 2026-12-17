// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;

namespace PatchStudio.DynDolod;

/// <summary>What of a modlist and the layers below distant detail is made from.</summary>
internal static class LodInputs
{
    // in a mod that holds what DynDOLOD or TexGen made before
    private static readonly string[] Marks = ["DynDOLOD.esp", "textures/DynDOLOD/LOD/TexGen_SSE.ini"];

    private static readonly string[] Folders =
        ["dyndolod", "grass", "lodsettings", "meshes/dlc01/lod", "meshes/dlc02/lod", "meshes/dyndolod", "meshes/lod", "meshes/terrain", "textures/dlc01/lod", "textures/dlc02/lod", "textures/lod", "textures/terrain"];

    // the records that are placed in worlds or make them up
    private static readonly HashSet<string> Types =
        ["Activator", "Cell", "Container", "Door", "Furniture", "Grass", "Landscape", "LandscapeTexture", "Light", "MoveableStatic", "PlacedObject", "Static", "Tree", "Worldspace"];

    private const string WorldFiles = "lodsettings";

    private static readonly ConditionalWeakTable<GameData, Known> Read = [];

    /// <summary>What a run takes of a modlist, read once.</summary>
    /// <param name="Data">The modlist without the mods that hold earlier output.</param>
    /// <param name="Left">Those mods.</param>
    /// <param name="Worlds">The editor IDs of the worlds that can have distant detail, by name.</param>
    public sealed record Known(GameData Data, IReadOnlyList<string> Left, IReadOnlyList<string> Worlds)
    {
        internal Lazy<string> Print => field ??= new(() => PrintOf(Data));
    }

    public static Known Of(GameData data) => Read.GetValue(data, all =>
    {
        List<string> left = [.. all.Source.Layers.Where(l => l.Mod is not null && Marks.Any(m => File.Exists(Path.Combine(l.Root, m)))).Select(l => l.Name).Distinct(StringComparer.OrdinalIgnoreCase)];
        var shown = left.Count == 0 ? all : all.Excluding(left);
        return new(shown, left, [.. shown.FilesUnder(WorldFiles).Where(f => f.EndsWith(".lod", StringComparison.OrdinalIgnoreCase)).Select(f => Path.GetFileNameWithoutExtension(f))
            .Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)]);
    });

    /// <summary>Another once something changes that shows far away: plugins with worlds, the files and Edits of the layers below, or files for distant detail.</summary>
    public static string Print(ProjectSession session, string layer) => Hash(string.Join('\n', new[] { Of(session.Records.Data).Print.Value, session.EditsBelow(layer, Types) }
        .Concat(session.FilesBelow(layer).SelectMany(f => f.List).Where(f => Counts(f.Key)).Select(f => $"{f.Key.ToUpperInvariant()}|{f.Value.Sha256}"))));

    private static bool Counts(string path) => Folders.Any(f => path.StartsWith(f + "/", StringComparison.OrdinalIgnoreCase));

    private static string PrintOf(GameData data)
    {
        var text = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        Parallel.ForEach(data.LoadOrder.Active.Select((p, i) => (p.File, Place: i)), plugin =>
        {
            if (plugin.File is { } file && HasWorlds(file.FullPath))
            {
                text[$"0{plugin.Place.ToString("d5", CultureInfo.InvariantCulture)}"] = Line(data, file.Path);
            }
        });
        Parallel.ForEach(Folders.SelectMany(f => data.FilesUnder(f)), path => text["1" + path.ToUpperInvariant()] = Line(data, path));
        // a plugin's place tells only which comes first
        return Hash(string.Join('\n', text.OrderBy(t => t.Key, StringComparer.Ordinal).Select(t => t.Value)));
    }

    private static string Line(GameData data, string path)
    {
        var stamp = data.Stamp(path);
        return $"{path.ToUpperInvariant()}|{stamp?.From}|{stamp?.Stamp}";
    }

    private static string Hash(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..32];

    /// <summary>Whether a plugin has a group of worlds, told by the headers of its groups.</summary>
    private static bool HasWorlds(string path)
    {
        const int header = 24;
        Span<byte> read = stackalloc byte[header];
        using var plugin = File.OpenRead(path);
        // its first record counts its header apart, a group counts its own
        for (var first = true; plugin.ReadAtLeast(read, header, throwOnEndOfStream: false) == header; first = false)
        {
            if (!first && read[8..12].SequenceEqual("WRLD"u8))
            {
                return true;
            }
            var size = BinaryPrimitives.ReadUInt32LittleEndian(read[4..]);
            plugin.Seek(first ? size : Math.Max(0, size - header), SeekOrigin.Current);
        }
        return false;
    }
}
