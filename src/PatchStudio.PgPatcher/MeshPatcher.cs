// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.BodySlide;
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
/// <param name="bodySlide">What builds outfits; null when it is not found.</param>
/// <param name="cache">Where what runs keep between them is, as <see cref="PatcherCache"/> has it.</param>
/// <param name="outfitsCache">Where BodySlide's runs' folders are made.</param>
/// <param name="host">As <see cref="PatcherCache"/> takes it.</param>
public sealed class MeshPatcher(
    ProjectSession session, PgPatcherProgram program, BodySlideProgram? bodySlide, string cache, string outfitsCache, Func<string, IWindowsHost> host)
{
    /// <summary>What its layers name their generator by.</summary>
    public static string Generator { get; } = ToolGenerator.Of("pgpatcher");

    // less left on the drive, and the last files may not be whole
    private const long Room = 64L << 20;

    private static readonly string[] ArchiveLists = ["sResourceArchiveList", "sResourceArchiveList2"];

    private const string UpdateCache = "PGPatcher_UpdateCache.bin";
    private const string StateOf = "built";

    // what tells a mod holds its own earlier output, DynDOLOD's or VRAMr's, with which it refuses to run
    private static readonly string[] Refused = ["ParallaxGen_Diff.json", "DynDOLOD.esp", "vramroutput.tmp"];

    /// <summary>Patches the meshes, and puts them into the mod whole or not at all.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="mod">The exported mod's folder.</param>
    /// <param name="fresh">Whether to start from nothing, also when the last run could be updated.</param>
    /// <param name="progress">Told what it is at, and how much of that is done when it can tell.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>What the layer is to take; until it does, it counts as not built.</returns>
    /// <exception cref="PatchFailedException">It gave nothing.</exception>
    /// <exception cref="ProblemException">A file of a layer below is gone or changed, or a file in the mod is in the way.</exception>
    /// <exception cref="BuildFailedException">An outfit it needs was not built, as BodySlide does not start or the drive is full.</exception>
    /// <exception cref="MountException">The data folder cannot be mounted, or what serves it stopped.</exception>
    public PatchOutcome Run(string layer, string mod, bool fresh = false, IProgress<(PatchStage Stage, double? Share)>? progress = null, CancellationToken cancel = default)
    {
        var patching = session.Project.Layers.First(l => l.Id == layer).Patching ?? MeshPatching.Default;
        var built = new BuiltMod(mod);
        built.Repair();
        session.BuiltFolder = mod;
        var key = BuiltPart.KeyOf(layer);
        if (built.States().GetValueOrDefault(key) == BuiltState.Edited)
        {
            throw new ProblemException(new BuiltFileEdited(built.Parts[key].Files.First(f => Path.Combine(mod, f.Key) is var real && File.Exists(real) && !f.Value.Is(real)).Key));
        }
        using var kept = new PatcherCache(cache, host);
        if (!kept.Host.Installed)
        {
            throw new PatchFailedException(PatchFailure.NoWine);
        }
        var (made, copies) = (LayerFolder.In(session.LayerRoot), LayerFolder.In(session.LayerRoot));
        try
        {
            progress?.Report((PatchStage.Outfits, null));
            var outfits = OutfitsBelow.Of(session, layer, bodySlide?.Version() ?? "");
            var rebuilt = Rebuilt(outfits.Missing(built), kept.Run("outfits"), cancel);

            progress?.Report((PatchStage.Preparing, null));
            var (data, left) = Shown(session.Records.Data);
            var below = session.PluginBelow(layer);
            var order = data.LoadOrder.Active.Select(p => p.ModKey).ToList();
            var plugins = BelowPlugins.Write(below, order, data.Language, kept.Below);
            var last = fresh ? null : Last(built.Parts.GetValueOrDefault(key), kept.State(session.Project.Id, layer));
            var app = kept.Copied(program, cancel);

            Dictionary<string, FolderFile> all;
            PgLog log;
            using (var display = new HiddenDisplay(kept.Run("home")))
            {
                kept.Host.Prepare(display, cancel);
                WritePlugins(kept.Host, order.Select(p => p.FileName.String).Concat(plugins));
                WriteIni(kept.Host, data);
                using var pinned = new Pins(session.FilesBelow(layer));
                var ranks = ModRanks.Of(data, patching.Mods);
                List<(string Path, FolderFile File)> files =
                [
                    .. pinned.Files.Select(f => (f.Path, f.File)),
                    .. rebuilt.Select(f => (f, new FolderFile(Path.Combine(kept.Run("outfits"), f)))),
                ];
                var over = files.Select(f => f.Path).Concat(plugins).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var theirs = Files(data).Where(f => !over.Contains(f.Path)).ToList();
                var sources = Path.Combine(kept.Run("settings"), "vortex.deployment.json");
                PgSettings.WriteSources(kept.Host, sources, kept.Run("staging"), ranks, theirs.Where(f => f.Mod is not null).Select(f => (f.Path, f.Mod)).Concat(files.Select(f => (f.Path, (string?)null))));
                files.AddRange([
                    .. theirs.Select(f => (f.Path, new FolderFile(f.Real))), .. plugins.Select(p => (p, new FolderFile(Path.Combine(kept.Below, p)))),
                    (Path.GetFileName(sources), new FolderFile(sources)),
                ]);
                using var game = ModlistFolder.Mount(files, kept.Run("game"), kept.Run("written"));
                using var output = ModlistFolder.Mount(
                    last?.Files.Select(f => (f.Path, new FolderFile(f.Real, f.Written))) ?? [], kept.Run("output"), copies.Location);
                PgSettings.Write(kept.Host, Path.Combine(kept.App, "cfg"), patching, ranks, Path.GetDirectoryName(game.Folder)!, output.Folder, data.Language);
                progress?.Report((PatchStage.Patching, null));
                log = Patched(kept, display, app, last is not null, progress, cancel);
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
            var records = PatchedRecords.Of(session, layer, [.. state.Where(f => !Is(f.Key, UpdateCache)).Select(f => (f.Key, f.Value.Real))], shown, below);
            var part = Part(id, layer, meshes, built.Parts.GetValueOrDefault(key), mod, made.Location, cancel);
            Place(built, key, part, made.Location);
            Keep(state, kept.State(session.Project.Id, layer), id);
            var run = new LayerRun(
                Generator, program.Version(),
                new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    [LayerRun.BuiltSetting] = id,
                    [PatchStatus.Asked] = PatchStatus.PrintOf(patching),
                    [PatchStatus.Below] = outfits.Print,
                },
                DateTimeOffset.Now)
            {
                Inputs = session.FileInputsBelow([], ["meshes", "textures"], layer) with { Below = session.NewLayerInputs(layer).Below },
            };
            return new(new GeneratedStep("PGPatcher", EspWriter.Id, run, records.Actions) { Carried = records.Stored }, part.Files.Count, left, log.Errors);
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

    // the files of outfits another layer's replaced in the mod, or that were never built
    private List<string> Rebuilt(IReadOnlyList<OutfitBuild> missing, string folder, CancellationToken cancel)
    {
        if (missing.Count == 0)
        {
            return [];
        }
        var failed = new OutfitBuilder(session, bodySlide ?? throw new PatchFailedException(PatchFailure.NoBodySlide), outfitsCache).Into(missing, folder, cancel).Select(f => f.Build.Outfit.Id).ToHashSet();
        return [.. missing.Where(b => !failed.Contains(b.Outfit.Id)).SelectMany(b => b.Files)];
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

    private static void WritePlugins(IWindowsHost host, IEnumerable<string> plugins)
    {
        var folder = Directory.CreateDirectory(Path.Combine(host.LocalAppData, "Skyrim Special Edition")).FullName;
        File.WriteAllText(Path.Combine(folder, "plugins.txt"), string.Concat(plugins.Select(p => $"*{p}\r\n")));
    }

    // it finds the text of the game's own plugins in the archives the INI names
    private static void WriteIni(IWindowsHost host, GameData data)
    {
        var ini = BethesdaIni.Load(data.Source.IniFiles);
        var folder = Directory.CreateDirectory(Path.Combine(host.Documents, "My Games", "Skyrim Special Edition")).FullName;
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

    private static PgLog Patched(
        PatcherCache kept, HiddenDisplay display, string app, bool update, IProgress<(PatchStage, double?)>? progress, CancellationToken cancel)
    {
        var told = (double?)null;
        // it waits on a dialog once it is done
        string? Ended(string printed)
        {
            var now = PgLog.Read(kept.Logs, printed);
            if (now.Share != told)
            {
                told = now.Share;
                progress?.Report((PatchStage.Patching, told));
            }
            return now.Critical ?? (now.Finished ? "finished" : null);
        }
        var said = "";
        try
        {
            (_, said) = ToolProcess.Run(display.On(kept.Host.Command(app, [update ? "--autostart-update" : "--autostart"])), Ended, cancel);
        }
        catch (ToolFailedException ended)
        {
            said = ended.Output.Length > 0 ? ended.Output : ended.Message;
        }
        var log = PgLog.Read(kept.Logs, said);
        return log.Critical is { } critical ? throw new PatchFailedException(PatchFailure.GaveUp, critical)
            : log.Finished ? log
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

    // the outfits give up the files it rewrote, in the same step
    private void Place(BuiltMod built, string key, BuiltPart part, string made)
    {
        Dictionary<string, BuiltPart?> changes = new(StringComparer.OrdinalIgnoreCase) { [key] = part };
        foreach (var (other, its) in built.Parts.Where(p => !p.Key.Equals(key, StringComparison.OrdinalIgnoreCase) && p.Value.Files.Keys.Any(part.Files.ContainsKey)))
        {
            var rest = its.Files.Where(f => !part.Files.ContainsKey(f.Key)).ToDictionary(StringComparer.OrdinalIgnoreCase);
            // one that counts whole goes whole
            changes[other] = rest.Count == 0 || other == BuiltPart.KeyOf(its.Layer) ? null : its with { Files = rest };
        }
        if (built.Place(session.Project.Id, made, changes, together: true) is [var problem, ..])
        {
            throw new ProblemException(problem);
        }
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

    // the files of the layers below, kept where they are while they are mounted
    private sealed class Pins : IDisposable
    {
        private readonly List<PinnedFiles> _pinned = [];

        public Pins(IEnumerable<LayerFiles> layers)
        {
            try
            {
                foreach (var layer in layers)
                {
                    _pinned.Add(layer.Pin().Unwrap());
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        // a later layer's over an earlier one's
        public IEnumerable<(string Path, FolderFile File)> Files => _pinned.SelectMany(p => p.Files).GroupBy(f => f.Key, StringComparer.OrdinalIgnoreCase)
            .Select(f => f.Last()).Select(f => (f.Key, new FolderFile(f.Value.Real, f.Value.File.Written)));

        public void Dispose() => _pinned.ForEach(p => p.Dispose());
    }
}
