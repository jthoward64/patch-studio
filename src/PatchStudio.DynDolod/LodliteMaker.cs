// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection;
using System.Text.RegularExpressions;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Lod.Skyrim;
using PatchStudio.Tools;

namespace PatchStudio.DynDolod;

/// <summary>Makes distant terrain, objects and trees for a layer of a Skyrim project with lodlite's code: over the modlist and the layers below, into the project's exported mod.</summary>
/// <param name="session">The project.</param>
/// <param name="cache">The folder it runs in, as <see cref="HelperLod"/> takes it.</param>
public sealed partial class LodliteMaker(ProjectSession session, string cache)
{
    private const string Name = "lodlite";

    private static readonly HelperLod Helper = new(
        Name, ToolGenerator.Of(ToolKind.Lodlite), typeof(LodliteMaker).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == Name)?.Value ?? "", LodSources.Skyrim, LodStage.DistantSkyrim)
    {
        // all it keeps beside what its game plugin reads
        Remembers = path => path.StartsWith("lodlite/", StringComparison.OrdinalIgnoreCase) && !ReadInGame().IsMatch(path),
    };

    /// <summary>What its layers name their generator by.</summary>
    public static string Generator => Helper.Generator;

    /// <summary>The version it runs at: lodlite's commit.</summary>
    public static string Version => Helper.Version;

    /// <summary>What lodlite made for a mod of its own.</summary>
    public static EarlierOutputs Earlier { get; } = new(Generator, path => path.Replace('\\', '/').StartsWith("lodlite/", StringComparison.OrdinalIgnoreCase));

    /// <summary>The editor IDs of the worlds that can have distant detail, by name.</summary>
    public static IReadOnlyList<string> Worlds(GameData data) => LodInputs.Of(data).Worlds;

    /// <summary>Makes it, and puts the files into the mod whole or not at all.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="mod">The exported mod's folder.</param>
    /// <param name="fresh">Whether to start from nothing, also when the last build can be gone on from.</param>
    /// <param name="progress">Told what it is at.</param>
    /// <param name="log">Given what lodlite says as it goes; null for nowhere.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>What the layer is to take; until it does, it counts as not built.</returns>
    /// <exception cref="LodFailedException">It gave nothing.</exception>
    /// <exception cref="Core.ProblemException">A file of a layer below is gone or changed, or a file in the mod is in the way.</exception>
    /// <exception cref="VirtualFolder.MountException">The folder it writes into cannot be mounted, or what serves it stopped.</exception>
    public LodOutcome Run(string layer, string mod, bool fresh = false, IProgress<LodProgress>? progress = null, ToolLog? log = null, CancellationToken cancel = default)
    {
        var settings = session.Project.Layers.First(l => l.Id == layer).Settings as LodliteSettings ?? LodliteSettings.Default;
        List<string> notes = [];
        SkyrimLodReply? reply = null;
        var outcome = Helper.Run(
            session, cache, layer, mod, fresh, settings.Worlds,
            asked =>
            {
                reply = LodHelper.Run(
                    Request(asked, settings), asked.Folder, asked.World,
                    said =>
                    {
                        if (Noted().Match(said) is { Success: true } note)
                        {
                            notes.Add(note.Groups["told"].Value);
                        }
                    },
                    log, cancel);
                // which files the others hold it finds by listing them is told by LodSources.Skyrim
                return new([.. reply.Files.Where(LodSources.Skyrim.Matters)], [.. reply.Folders.Where(f => f is not ("" or "meshes" or "textures"))]);
            },
            notes, progress, log, cancel);
        return outcome with { Unread = reply!.Unread, Undrawn = reply.Undrawn };
    }

    private static SkyrimLodRequest Request(HelperLod.Asked asked, LodliteSettings settings)
    {
        var data = asked.Run.Data;
        var mods = data.Source.Layers.Where(l => l.Kind is DataLayerKind.Mod).Reverse().ToList();
        var places = mods.Select((l, i) => (l, i)).ToDictionary(m => m.l, m => m.i);
        int ModOf(DataFile file) => file.Layer.Kind is DataLayerKind.Game ? ModFile.Game : places.GetValueOrDefault(file.Layer, ModFile.Own);

        List<ModFile> files = [];
        foreach (var (path, file) in asked.Run.Files)
        {
            var installed = data.Loose.All(path).Reverse().ToList();
            var from = installed.FirstOrDefault(i => i.FullPath == file.Real);
            files.Add(new(path, file.Real, from.Layer is null ? ModFile.Own : ModOf(from), file.Written));
            if (Compared().IsMatch(path))
            {
                files.AddRange(installed.Where(i => i.FullPath != file.Real).Select(i => new ModFile(path, i.FullPath, ModOf(i))));
            }
        }
        var plugins = files.Where(f => !f.Path.Contains('/', StringComparison.Ordinal)).ToDictionary(f => f.Path, StringComparer.OrdinalIgnoreCase);
        var ini = BethesdaIni.Load(data.Source.IniFiles);
        return new(
            [.. asked.Run.Plugins.Where(plugins.ContainsKey).Select(p => plugins[p] with { Path = p })],
            files,
            [.. data.Archives.Archives.Select(a => new ModFile(a.Path, a.FullPath, ModOf(a)))],
            [.. mods.Select(m => m.Name)],
            ini.Get("Landscape/sDefaultLandDiffuseTexture") ?? "",
            ini.Get("Landscape/sDefaultLandNormalTexture") ?? "",
            asked.Output,
            Directory.CreateDirectory(Path.Combine(asked.Memory, "trees")).FullName,
            settings.Worlds ?? [],
            new(
                settings.Terrain, settings.VertexColors, settings.Trees, settings.TreeSize, settings.Generated, settings.Atlas, settings.Stitched, settings.Map, settings.Seasons, settings.LargeReferences));
    }

    [GeneratedRegex(@"^lodlite/[^/]+\.(?:ring|standins|dynamic|tvdt)$", RegexOptions.IgnoreCase)]
    private static partial Regex ReadInGame();

    // models for far away can be named for the full model another mod's copy is of
    [GeneratedRegex(@"^(?:meshes/.+\.nif|textures/.+\.dds)$", RegexOptions.IgnoreCase)]
    private static partial Regex Compared();

    [GeneratedRegex(@"^\s*(?:note|warning): (?<told>.+)$", RegexOptions.ExplicitCapture | RegexOptions.IgnoreCase)]
    private static partial Regex Noted();
}
