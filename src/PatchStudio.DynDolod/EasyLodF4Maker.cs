// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection;
using System.Text.RegularExpressions;
using PatchStudio.Contract.Projects;
using PatchStudio.Core;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Lod.Helper;
using PatchStudio.Tools;
using PatchStudio.VirtualFolder;

namespace PatchStudio.DynDolod;

/// <summary>Makes distant terrain, objects and grass for a layer of a Fallout 4 project with EasyLODF4's code: over the modlist and the layers below, into the project's exported mod.</summary>
/// <param name="session">The project.</param>
/// <param name="cache">The folder it runs in, always at the same paths, as what is kept of a build goes by where that was written.</param>
public sealed partial class EasyLodF4Maker(ProjectSession session, string cache)
{
    private const string Name = "EasyLODF4";

    // the setting of a run that keeps what the save it followed held
    private const string SaveRead = "save";

    /// <summary>What its layers name their generator by.</summary>
    public static string Generator { get; } = ToolGenerator.Of(ToolKind.EasyLodF4);

    /// <summary>The version it runs at: EasyLODF4's commit.</summary>
    public static string Version { get; } =
        typeof(EasyLodF4Maker).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == Name)?.Value ?? "";

    /// <summary>What EasyLODF4 made for a mod of its own.</summary>
    public static EarlierOutputs Earlier { get; } = new(Generator, path => Own().IsMatch(path.Replace('\\', '/')));

    /// <summary>The editor IDs of the worlds that can have distant detail, by name.</summary>
    public static IReadOnlyList<string> Worlds(Core.Modlists.GameData data) => LodInputs.Of(data).Worlds;

    /// <summary>Makes it, and puts the files into the mod whole or not at all.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="mod">The exported mod's folder.</param>
    /// <param name="fresh">Whether to start from nothing, also when the last build can be gone on from.</param>
    /// <param name="progress">Told what it is at.</param>
    /// <param name="log">Given what EasyLODF4 says as it goes; null for nowhere.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>What the layer is to take; until it does, it counts as not built.</returns>
    /// <exception cref="LodFailedException">It gave nothing.</exception>
    /// <exception cref="ProblemException">A file of a layer below is gone or changed, or a file in the mod is in the way.</exception>
    /// <exception cref="MountException">The folder it writes into cannot be mounted, or what serves it stopped.</exception>
    public LodOutcome Run(string layer, string mod, bool fresh = false, IProgress<LodProgress>? progress = null, ToolLog? log = null, CancellationToken cancel = default)
    {
        var settings = session.Project.Layers.First(l => l.Id == layer).Settings as EasyLodF4Settings ?? EasyLodF4Settings.Default;
        if (settings.Save is { } save && !File.Exists(save))
        {
            throw new LodFailedException(LodFailure.NoSave, save);
        }
        using var kept = LodRun.Hold(cache, host: null);
        progress?.Report(new(LodStage.Preparing));
        using var run = new LodRun(session, layer, mod, kept, LodSources.Fallout4, windows: null, log, cancel);
        var followed = settings.Save is null ? null : SavePrint.Of(settings.Save);
        var keep = session.KeptOf(layer);
        var last = !fresh && keep is not null && NextBuild.GoesOn(keep, run.Built) ? NextBuild.FilesOf(run.Built!, mod).ToList() : null;
        // a run that is stopped leaves what was kept as it was
        var memory = kept.Run("memory");
        foreach (var (path, real) in last is null ? [] : NextBuild.Kept(keep!))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(memory, path))!);
            File.Copy(real, Path.Combine(memory, path));
        }

        LodReply reply;
        List<string> notes = [];
        Dictionary<string, FolderFile> files;
        using (var output = ModlistFolder.Mount(last ?? [], kept.Run("output"), kept.Run("written")))
        {
            log?.Name(output.Folder, ToolFolder.Output);
            var worlds = settings.Worlds ?? run.Worlds;
            var begun = 0;
            progress?.Report(new(LodStage.Distance));
            reply = LodHelper.Run(
                Request(run, settings, output.Folder, memory), kept.Run("asked"),
                world => progress?.Report(new(LodStage.Distance, world, Math.Min(1, (double)begun++ / Math.Max(1, worlds.Count)))),
                said =>
                {
                    if (Noted().Match(said) is { Success: true } note)
                    {
                        notes.Add(note.Groups["told"].Value);
                    }
                },
                log, cancel);
            cancel.ThrowIfCancellationRequested();
            files = NextBuild.After(last ?? [], output.Changes());
        }

        progress?.Report(new(LodStage.Taking));
        run.Note(reply.Files, reply.Folders);
        var outcome = run.Take(Name, Generator, Version, files, notes, cancel);
        if (keep is not null)
        {
            NextBuild.Keep(keep, [.. NextBuild.Kept(memory)], outcome.Step.Run.Built!);
        }
        return outcome with
        {
            Bare = [.. reply.Skipped.Select(s => new BareTerrain(s.World, s.Tiles, s.Of))],
            Step = followed is null ? outcome.Step : outcome.Step with { Run = outcome.Step.Run with { Settings = new Dictionary<string, object>(outcome.Step.Run.Settings, StringComparer.Ordinal) { [SaveRead] = followed } } },
        };
    }

    /// <summary>Whether the save a layer follows holds something else since it was built.</summary>
    internal static bool SaveChanged(RulesLayer layer) =>
        layer is { Settings: EasyLodF4Settings { Save: { } save }, Run: { } run } && run.Settings.GetValueOrDefault(SaveRead) is string read && SavePrint.Changed(save, read);

    private static Fallout4LodRequest Request(LodRun run, EasyLodF4Settings settings, string output, string memory)
    {
        var files = run.Files.ToDictionary(f => f.Path, f => new GivenFile(f.File.Real, f.File.Written), StringComparer.OrdinalIgnoreCase);
        return new(
            [.. run.Plugins.Where(files.ContainsKey).Select(p => new GivenPlugin(p, files[p].Real))],
            files,
            [.. run.Data.Archives.Archives.Select(a => a.FullPath)],
            output,
            memory,
            settings.Save,
            settings.Worlds ?? [],
            new(
                settings.Terrain, settings.Objects, settings.Generated, (int)settings.Detail, settings.TextureSize, settings.Grass, settings.GrassSpacing, (float)settings.GrassFullness, (float)settings.GrassHeight,
                settings.GrassCarpet, settings.GrassDebris, settings.Settlements));
    }

    [GeneratedRegex(@"^(?:EasyLODF4(?:-readme)?\.txt|textures/terrain/.+/easylodf4_[^/]+\.dds)$", RegexOptions.IgnoreCase)]
    private static partial Regex Own();

    // an archive it cannot read, and a save
    [GeneratedRegex(@"^(?:\s*note: (?<told>.+)|save: (?<told>.+ could not be read.*))$", RegexOptions.ExplicitCapture)]
    private static partial Regex Noted();
}
