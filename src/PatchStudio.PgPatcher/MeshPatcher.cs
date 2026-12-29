// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.BodySlide;
using PatchStudio.Contract.Projects;
using PatchStudio.Core;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Tools;
using PatchStudio.VirtualFolder;

namespace PatchStudio.PgPatcher;

/// <summary>Runs PGPatcher for a layer of a project, with no window shown: over the modlist and the layers below, into the project's exported mod.</summary>
/// <param name="session">The project.</param>
/// <param name="program">PGPatcher.</param>
/// <param name="cache">Where it runs, as <see cref="PatcherCache"/> has it.</param>
/// <param name="outfits">Builds the project's outfits.</param>
public sealed class MeshPatcher(ProjectSession session, PgPatcherProgram program, OutfitBuilder outfits, string cache)
{
    /// <summary>What its layers name their generator by.</summary>
    public static string Generator { get; } = ToolGenerator.Of(ToolKind.PgPatcher);

    // less left on the drive, and the last files may not be whole
    private const long Room = 64L << 20;

    private static readonly string[] ArchiveLists = ["sResourceArchiveList", "sResourceArchiveList2"];

    private const string UpdateCache = "PGPatcher_UpdateCache.bin";
    private const string StateOf = "built";
    private const string Diff = "ParallaxGen_Diff.json";

    // what tells a mod holds its own earlier output, DynDOLOD's or VRAMr's, with which it refuses to run
    private static readonly string[] Refused = [Diff, "DynDOLOD.esp", "vramroutput.tmp"];

    /// <summary>Its own earlier output, which a layer makes anew.</summary>
    public static EarlierOutputs Earlier { get; } = EarlierOutputs.Named(Generator, Diff);

    /// <summary>Patches the meshes, and puts them into the mod whole or not at all.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="mod">The exported mod's folder.</param>
    /// <param name="fresh">Whether to start from nothing, also when the last run could be updated.</param>
    /// <param name="progress">Told what it is at, and how much of that is done when it can tell.</param>
    /// <param name="log">Given what PGPatcher says as it goes; null for nowhere.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>What the layer is to take; until it does, it counts as not built.</returns>
    /// <exception cref="PatchFailedException">It gave nothing.</exception>
    /// <exception cref="ProblemException">A file of a layer below is gone or changed, or a file in the mod is in the way.</exception>
    /// <exception cref="BuildFailedException">An outfit it needs was not built, as the helper does not start or the drive is full.</exception>
    /// <exception cref="MountException">The data folder cannot be mounted, or what serves it stopped.</exception>
    public PatchOutcome Run(string layer, string mod, bool fresh = false, IProgress<(PatchStage Stage, double? Share)>? progress = null, ToolLog? log = null, CancellationToken cancel = default)
    {
        var patching = session.Project.Layers.First(l => l.Id == layer).Settings as MeshPatching ?? MeshPatching.Default;
        var built = session.BuildInto(mod);
        var key = BuiltPart.KeyOf(layer);
        WholeBuilds.ThrowIfEdited(built, layer);
        using var kept = new PatcherCache(cache);
        var (made, copies) = (LayerFolder.In(session.LayerRoot), LayerFolder.In(session.LayerRoot));
        try
        {
            progress?.Report((PatchStage.Outfits, null));
            var dressed = OutfitsBelow.Of(session, layer);
            var (rebuilt, unbuilt) = Rebuilt(built, dressed.Missing(built), kept.Run("outfits"), cancel);

            progress?.Report((PatchStage.Preparing, null));
            var (data, left) = Shown(session.Records.Data);
            var below = session.PluginBelow(layer);
            var order = data.LoadOrder.Active.Select(p => p.ModKey).ToList();
            var plugins = BelowPlugins.Write(below, order, data.Language, kept.Below);
            // what its last run kept, its own plugins among it
            var keep = session.BuildData?.Of(layer);
            var last = fresh || keep is null ? null : Last(built.Parts.GetValueOrDefault(key), keep);

            Dictionary<string, FolderFile> all;
            PgLog patched;
            // the mounts are let go before what they gave is taken
            {
                WritePlugins(kept.Run("appdata"), order.Select(p => p.FileName.String).Concat(plugins));
                WriteIni(kept.Run("documents"), data);
                using var pinned = new LayerPins(session.FilesBelow(layer));
                var ranks = ModRanks.Of(data, patching.Mods);
                List<(string Path, FolderFile File)> files =
                [
                    .. pinned.Files.Select(f => (f.Path, f.File)),
                    .. rebuilt.Select(f => (f, new FolderFile(Path.Combine(kept.Run("outfits"), f)))),
                ];
                var over = files.Select(f => f.Path).Concat(plugins).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var theirs = Files(data).Where(f => !over.Contains(f.Path)).ToList();
                var sources = Path.Combine(kept.Run("settings"), "vortex.deployment.json");
                PgSettings.WriteSources(sources, kept.Run("staging"), ranks, theirs.Where(f => f.Mod is not null).Select(f => (f.Path, f.Mod)).Concat(files.Select(f => (f.Path, (string?)null))));
                files.AddRange([
                    .. theirs.Select(f => (f.Path, new FolderFile(f.Real))), .. plugins.Select(p => (p, new FolderFile(Path.Combine(kept.Below, p)))),
                    (Path.GetFileName(sources), new FolderFile(sources)),
                ]);
                using var game = ModlistFolder.Mount(files, kept.Run("game"), kept.Run("written"));
                using var output = ModlistFolder.Mount(
                    last?.Files.Select(f => (f.Path, new FolderFile(f.Real, f.Written))) ?? [], kept.Run("output"), copies.Location);
                PgSettings.Write(kept.Run("cfg"), patching, ranks, Path.GetDirectoryName(game.Folder)!, output.Folder, data.Language);
                progress?.Report((PatchStage.Patching, null));
                log?.Name(game.Folder, ToolFolder.Data);
                log?.Name(output.Folder, ToolFolder.Output);
                patched = Patched(kept, last is not null, progress, log, cancel);
                cancel.ThrowIfCancellationRequested();
                var changes = output.Changes();
                var gone = changes.Deleted.ToHashSet(StringComparer.OrdinalIgnoreCase);
                all = last?.Files.Where(f => !gone.Contains(f.Path)).ToDictionary(f => f.Path, f => new FolderFile(f.Real, f.Written), StringComparer.OrdinalIgnoreCase) ?? [with(StringComparer.OrdinalIgnoreCase)];
                foreach (var (path, file) in changes.Written)
                {
                    all[path] = file;
                }
            }
            if (new DriveInfo(copies.Location).AvailableFreeSpace < Room)
            {
                throw new PatchFailedException(PatchFailure.NoRoom);
            }

            progress?.Report((PatchStage.Taking, null));
            var id = Guid.NewGuid().ToString("N");
            var (state, meshes) = (all.Where(f => IsState(f.Key)).ToList(), all.Where(f => !IsState(f.Key)).ToList());
            // what it changed is told by the records it saw, not by those of a mod it was not shown
            var shown = left.Count == 0 ? session.Records : new RecordResolver(data, session.Records.Kinds);
            var records = PluginRecords.Of(session, layer, [.. state.Where(f => !Is(f.Key, UpdateCache)).Select(f => (f.Key, f.Value.Real))], shown, below);
            var part = Part(id, layer, meshes, built.Parts.GetValueOrDefault(key), mod, made.Location, cancel);
            WholeBuilds.Place(built, session.Project.Id, part, made.Location);
            if (keep is not null)
            {
                Keep(state, keep, id);
            }
            var run = new LayerRun(
                Generator, program.Version(),
                new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    [LayerRun.BuiltSetting] = id,
                    [PatchStatus.Below] = dressed.Print(built),
                },
                DateTimeOffset.Now)
            {
                Inputs = session.FileInputsBelow([], ["meshes", "textures"], layer) with { Below = session.NewLayerInputs(layer).Below },
            };
            return new(new GeneratedStep("PGPatcher", EspWriter.Id, run, records.Actions) { Carried = records.Stored }, part.Files.Count, left, unbuilt, patched.Errors);
        }
        finally
        {
            made.Discard();
            copies.Discard();
        }
    }

    private static bool Is(string path, string name) => path.Equals(name, StringComparison.OrdinalIgnoreCase);

    // what only its next run and the layer's records need
    private static bool IsState(string path) => Is(path, UpdateCache) || (!path.Contains('/', StringComparison.Ordinal) && path.EndsWith(".esp", StringComparison.OrdinalIgnoreCase));

    // the files of outfits another layer's replaced in the mod, or that were never built, and the names of those that cannot be
    private (List<string> Files, List<string> Failed) Rebuilt(BuiltMod built, IReadOnlyList<(OutfitBuild Build, string Recipe)> missing, string folder, CancellationToken cancel)
    {
        if (missing.Count == 0)
        {
            return ([], []);
        }
        var failed = outfits.Into([.. missing.Select(m => m.Build)], folder, cancel).Select(f => f.Build.Outfit.Id).ToHashSet();
        outfits.Note(built, [.. missing.Select(m => (m.Build, m.Recipe, failed.Contains(m.Build.Outfit.Id)))]);
        return ([.. missing.Where(m => !failed.Contains(m.Build.Outfit.Id)).SelectMany(m => m.Build.Files)], [.. missing.Where(m => failed.Contains(m.Build.Outfit.Id)).Select(m => m.Build.Outfit.Id.Name)]);
    }

    private static (GameData Data, IReadOnlyList<string> Left) Shown(GameData data)
    {
        List<string> left = [.. Refused.SelectMany(f => data.Source.Layers
            .Where(l => l.Mod is not null && File.Exists(Path.Combine(l.Root, f))).Select(l => l.Name)).Distinct(StringComparer.OrdinalIgnoreCase)];
        return (left.Count == 0 ? data : data.Excluding(left), left);
    }

    private static IEnumerable<(string Path, string Real, string? Mod)> Files(GameData data) =>
        data.FilesUnder("").Concat(data.Archives.Archives.Select(a => a.Path)).Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(p => (Path: p, Real: data.LoosePath(p), Mod: data.TryGet(p, out var file) && file.Source.Value is DataFile { Layer.Mod.Name: var mod } ? mod : null))
            .Where(f => f.Real is not null).Select(f => (f.Path, f.Real!, f.Mod));

    private static void WritePlugins(string folder, IEnumerable<string> plugins) =>
        File.WriteAllText(Path.Combine(folder, "plugins.txt"), string.Concat(plugins.Select(p => $"*{p}\r\n")));

    // it finds the text of the game's own plugins in the archives the INI names
    private static void WriteIni(string folder, GameData data)
    {
        var ini = BethesdaIni.Load(data.Source.IniFiles);
        File.WriteAllText(Path.Combine(folder, "Skyrim.ini"), "[Archive]\r\n" + string.Concat(
            ArchiveLists.Select(k => $"{k}={string.Join(", ", ini.GetList($"Archive/{k}"))}\r\n")));
    }

    private sealed record Output(IReadOnlyList<(string Path, string Real, DateTime? Written)> Files);

    // the last run's files, when what it kept goes with those in the mod
    private Output? Last(BuiltPart? part, string state)
    {
        var mark = Path.Combine(state, StateOf);
        if (part is null || !File.Exists(mark) || File.ReadAllText(mark) != part.Recipe)
        {
            return null;
        }
        return new(
        [
            .. part.Files.Select(f => (f.Key, Path.Combine(session.BuiltFolder!, f.Key), (DateTime?)f.Value.Written)).Where(f => File.Exists(f.Item2)),
            .. Directory.EnumerateFiles(state).Where(f => f != mark).Select(f => (Path.GetFileName(f), f, (DateTime?)null)),
        ]);
    }

    private PgLog Patched(PatcherCache kept, bool update, IProgress<(PatchStage, double?)>? progress, ToolLog? log, CancellationToken cancel)
    {
        var logs = kept.Run("log");
        log?.Name(kept.Run("cfg"), ToolFolder.Settings);
        log?.Name(program.Folder, ToolFolder.Program);
        var told = (double?)null;
        string? Told(string printed)
        {
            var now = PgLog.Read(logs, printed);
            if (now.Share != told)
            {
                told = now.Share;
                progress?.Report((PatchStage.Patching, told));
            }
            return null;
        }
        string[] arguments =
        [
            "run", "--cfg", kept.Run("cfg"), "--log", logs, "--appdata", kept.Run("appdata"), "--documents", kept.Run("documents"),
            .. update ? ["--update"] : Array.Empty<string>(),
        ];
        string said;
        try
        {
            (_, said) = ToolProcess.Run(new ToolCommand(program.Path, arguments, program.Folder), Told, log: log, cancel: cancel);
        }
        catch (ToolFailedException ended)
        {
            throw new PatchFailedException(PatchFailure.Stopped, ended);
        }
        var read = PgLog.Read(logs, said);
        return read.Critical is { } critical ? throw new PatchFailedException(PatchFailure.GaveUp, critical)
            : read.Finished ? read
            : throw new PatchFailedException(PatchFailure.Stopped, said.Split('\n')[^1].Trim());
    }

    // a file it left alone stays where it is in the mod; the others are laid out to be moved there
    private static BuiltPart Part(
        string id, string layer, IReadOnlyList<KeyValuePair<string, FolderFile>> files, BuiltPart? was, string mod, string made, CancellationToken cancel)
    {
        var part = new System.Collections.Concurrent.ConcurrentDictionary<string, LayerFile>(StringComparer.OrdinalIgnoreCase);
        Parallel.ForEach(files, new ParallelOptions { CancellationToken = cancel, MaxDegreeOfParallelism = 8 }, file =>
        {
            var path = file.Key.Replace('\\', '/');
            if (was?.Files.GetValueOrDefault(path) is { } same && file.Value.Real == Path.Combine(mod, path))
            {
                part[path] = same;
                return;
            }
            var target = Path.Combine(made, path);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Move(file.Value.Real, target);
            if (file.Value.Written is { } written)
            {
                File.SetLastWriteTimeUtc(target, written);
            }
            part[path] = LayerFile.Of(target);
        });
        return new BuiltPart(id, part.ToDictionary(StringComparer.OrdinalIgnoreCase)) { Layer = layer };
    }

    private static void Keep(IEnumerable<KeyValuePair<string, FolderFile>> state, string folder, string id)
    {
        Directory.CreateDirectory(folder);
        var mark = Path.Combine(folder, StateOf);
        File.Delete(mark);
        HashSet<string> names = [with(StringComparer.OrdinalIgnoreCase)];
        foreach (var (path, file) in state)
        {
            names.Add(path);
            var target = Path.Combine(folder, path);
            if (file.Real != target)
            {
                File.Move(file.Real, target, overwrite: true);
            }
        }
        foreach (var old in Directory.EnumerateFiles(folder).Where(f => !names.Contains(Path.GetFileName(f))).ToList())
        {
            File.Delete(old);
        }
        File.WriteAllText(mark, id.ToString(CultureInfo.InvariantCulture));
    }
}
