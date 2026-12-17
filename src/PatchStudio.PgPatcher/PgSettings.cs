// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.Json;
using Mutagen.Bethesda.Strings;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;

namespace PatchStudio.PgPatcher;

/// <summary>The files PGPatcher reads what to do from.</summary>
internal static class PgSettings
{
    private const string Layers = "layers";

    private static readonly (MeshOption Option, string Section, string Key)[] Switches =
    [
        (MeshOption.Parallax, "shaderpatcher", "parallax"),
        (MeshOption.ComplexMaterial, "shaderpatcher", "complexmaterial"),
        (MeshOption.TruePbr, "shaderpatcher", "truepbr"),
        (MeshOption.ParallaxToComplexMaterial, "shadertransforms", "parallaxtocm"),
        (MeshOption.FixMeshLighting, "prepatcher", "fixmeshlighting"),
        (MeshOption.DisablePrePatchedMaterials, "postpatcher", "disableprepatchedmaterials"),
        (MeshOption.FixSubsurfaceScattering, "postpatcher", "fixsss"),
        (MeshOption.HairFlowMap, "postpatcher", "hairflowmap"),
        (MeshOption.RecalculateBounds, "globalpatcher", "recalculatebounds"),
    ];

    /// <summary>Writes its settings and how it ranks the mods.</summary>
    /// <param name="host">Where it runs.</param>
    /// <param name="folder">Its settings folder, emptied first.</param>
    /// <param name="patching">What the layer asks for.</param>
    /// <param name="ranks">As <see cref="ModRanks"/> gives them.</param>
    /// <param name="game">The game's folder, with the data folder in it.</param>
    /// <param name="output">The folder it writes into.</param>
    /// <param name="language">The language names are written in.</param>
    public static void Write(IWindowsHost host, string folder, MeshPatching patching, IReadOnlyList<(string Mod, bool Counts)> ranks, string game, string output, Language language)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
        Directory.CreateDirectory(folder);
        var sections = Switches.GroupBy(s => s.Section).ToDictionary(s => s.Key, s => (object)s.ToDictionary(o => o.Key, o => patching.IsOn(o.Option)));
        sections["game"] = new Dictionary<string, object> { ["dir"] = host.PathOf(game), ["type"] = 0 };
        // the mods are told as Vortex would, by a file in the data folder
        sections["modmanager"] = new Dictionary<string, object> { ["type"] = 1 };
        sections["output"] = new Dictionary<string, object> { ["dir"] = host.PathOf(output), ["zip"] = false, ["pluginlang"] = language.ToString() };
        sections["processing"] = new Dictionary<string, object>
        {
            ["allowlist"] = Windows(patching.Only ?? []),
            ["blocklist"] = Windows(patching.Never ?? MeshDefaults.Never),
        };
        File.WriteAllText(Path.Combine(folder, "settings.json"), JsonSerializer.Serialize(new Dictionary<string, object> { ["params"] = sections }));
        var rules = ranks.Index().ToDictionary(r => Source(r.Index), r => Rule(r.Index, r.Item.Counts));
        rules[Layers] = Rule(ranks.Count, counts: true);
        File.WriteAllText(Path.Combine(folder, "modrules.json"), JsonSerializer.Serialize(rules));
    }

    /// <summary>Writes which mod each file is from, as Vortex lists what it put into the data folder.</summary>
    /// <param name="host">Where PGPatcher runs.</param>
    /// <param name="path">The file to write.</param>
    /// <param name="staging">An empty folder, which gets one for each mod.</param>
    /// <param name="ranks">As <see cref="ModRanks"/> gives them.</param>
    /// <param name="files">The files of the data folder, with the mod each is from; null for one of the project's layers.</param>
    public static void WriteSources(IWindowsHost host, string path, string staging, IReadOnlyList<(string Mod, bool Counts)> ranks, IEnumerable<(string Path, string? Mod)> files)
    {
        // plain names: PGPatcher cuts what looks like a Nexus ID off a name, and takes no letters outside ASCII
        var sources = ranks.Index().ToDictionary(r => r.Item.Mod, r => Source(r.Index), StringComparer.OrdinalIgnoreCase);
        foreach (var source in sources.Values.Append(Layers))
        {
            Directory.CreateDirectory(Path.Combine(staging, source));
        }
        using var file = File.Create(path);
        using var json = new Utf8JsonWriter(file);
        json.WriteStartObject();
        json.WriteString("stagingPath", host.PathOf(staging));
        json.WriteStartArray("files");
        foreach (var (relative, mod) in files)
        {
            if ((mod is null ? Layers : sources.GetValueOrDefault(mod)) is { } source)
            {
                json.WriteStartObject();
                json.WriteString("relPath", relative.Replace('/', '\\'));
                json.WriteString("source", source);
                json.WriteEndObject();
            }
        }
        json.WriteEndArray();
        json.WriteEndObject();
    }

    private static string Source(int rank) => string.Create(CultureInfo.InvariantCulture, $"m{rank:D5}");

    private static Dictionary<string, object> Rule(int rank, bool counts) => new() { ["priority"] = rank + 1, ["enabled"] = counts, ["meshesignored"] = false };

    private static string[] Windows(IEnumerable<string> meshes) => [.. meshes.Select(m => m.Replace('/', '\\'))];
}
