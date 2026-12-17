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
using PatchStudio.VirtualFolder;

namespace PatchStudio.DynDolod;

/// <summary>What of a modlist and the layers below distant detail is made from.</summary>
internal static class LodInputs
{
    // in a mod that holds what DynDOLOD or TexGen made before
    private static readonly string[] Marks = ["DynDOLOD.esp", "textures/DynDOLOD/LOD/TexGen_SSE.ini"];

    private const string WorldFiles = "lodsettings";

    private static readonly ConditionalWeakTable<GameData, Known> Read = [];

    /// <summary>What a run takes of a modlist, read once.</summary>
    /// <param name="Data">The modlist without the mods that hold earlier output.</param>
    /// <param name="Left">Those mods.</param>
    /// <param name="Worlds">The editor IDs of the worlds that can have distant detail, by name.</param>
    public sealed record Known(GameData Data, IReadOnlyList<string> Left, IReadOnlyList<string> Worlds)
    {
        private readonly ConcurrentDictionary<LodSources, string> _prints = new(ReferenceEqualityComparer.Instance);

        internal string Print(LodSources sources) => _prints.GetOrAdd(sources, s => PrintOf(Data, s));
    }

    public static Known Of(GameData data) => Read.GetValue(data, all =>
    {
        List<string> left = [.. all.Source.Layers.Where(l => l.Mod is not null && Marks.Any(m => File.Exists(Path.Combine(l.Root, m)))).Select(l => l.Name).Distinct(StringComparer.OrdinalIgnoreCase)];
        var shown = left.Count == 0 ? all : all.Excluding(left);
        return new(shown, left, [.. shown.FilesUnder(WorldFiles).Where(f => f.EndsWith(".lod", StringComparison.OrdinalIgnoreCase)).Select(f => Path.GetFileNameWithoutExtension(f))
            .Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)]);
    });

    /// <summary>Another once something changes that shows far away: plugins with worlds, the Edits of the layers below, or files that count without a run noting them.</summary>
    public static string Print(ProjectSession session, string layer, LodSources sources) => Hash(string.Join('\n', new[] { Of(session.Records.Data).Print(sources), session.EditsBelow(layer, sources.Types) }
        .Concat(session.FilesBelow(layer).SelectMany(f => f.List).Where(f => !sources.Noted && sources.Counts(f.Key)).Select(f => $"{f.Key.ToUpperInvariant()}|{f.Value.Sha256}"))));

    /// <summary>The files a run depends on by what it looked at: plugins are told by their records, archives by the files looked for in them, and scripts only run in the game.</summary>
    public static (IReadOnlyCollection<string> Files, IReadOnlyCollection<string> Folders) Noted(LodSources sources, IEnumerable<FolderReads> reads)
    {
        HashSet<string> files = [with(StringComparer.OrdinalIgnoreCase)], folders = [with(StringComparer.OrdinalIgnoreCase)];
        if (!sources.Noted)
        {
            return (files, folders);
        }
        foreach (var run in reads)
        {
            files.UnionWith(run.Read.Where(Matters));
            // of a folder that is not there nothing else is looked for
            files.UnionWith(run.Missing.Where(m => Matters(m) && Path.HasExtension(m)));
            folders.UnionWith(run.Missing.Where(m => Matters(m) && !Path.HasExtension(m)));
            folders.UnionWith(run.Listed.Where(sources.Counts).Select(f => InputFingerprints.ListingOf(f, nested: false)));
        }
        return (files, folders);
    }

    private static bool Matters(string path) => path.Contains('/', StringComparison.Ordinal) && !path.StartsWith("scripts/", StringComparison.OrdinalIgnoreCase);

    private static string PrintOf(GameData data, LodSources sources)
    {
        var text = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        Parallel.ForEach(data.LoadOrder.Active.Select((p, i) => (p.File, Place: i)), plugin =>
        {
            if (plugin.File is { } file && HasWorlds(file.FullPath))
            {
                text[$"0{plugin.Place.ToString("d5", CultureInfo.InvariantCulture)}"] = Line(data, file.Path);
            }
        });
        Parallel.ForEach(sources.Noted ? [] : sources.Folders.SelectMany(f => data.FilesUnder(f)), path => text["1" + path.ToUpperInvariant()] = Line(data, path));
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
