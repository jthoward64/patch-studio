// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using System.Text.RegularExpressions;
using PatchStudio.Contract.Projects;
using PatchStudio.Core;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;
using PatchStudio.VirtualFolder;

namespace PatchStudio.DynDolod;

/// <summary>Runs FasterNGIO for a layer of a project: over the modlist and the layers below, into the project's exported mod.</summary>
/// <param name="session">The project.</param>
/// <param name="program">FasterNGIO.</param>
/// <param name="cache">The folder it runs in.</param>
public sealed partial class GrassMaker(ProjectSession session, GrassProgram program, string cache)
{
    private const string Name = "FasterNGIO";

    private const string Grass = "Grass";

    // it adds these itself, and takes one listed for a mod's
    private static readonly HashSet<string> Masters = [with(StringComparer.OrdinalIgnoreCase), "*Skyrim.esm", "*Update.esm", "*Dawnguard.esm", "*HearthFires.esm", "*Dragonborn.esm"];

    // a cell's file that says no grass grows there
    private static readonly byte[] None = new byte[4];

    /// <summary>What its layers name their generator by.</summary>
    public static string Generator { get; } = ToolGenerator.Of(ToolKind.GrassCache);

    /// <summary>An earlier grass cache, which a layer makes anew.</summary>
    public static EarlierOutputs Earlier { get; } =
        new(Generator, p => p.StartsWith(Grass + "/", StringComparison.OrdinalIgnoreCase) && p.EndsWith(".cgid", StringComparison.OrdinalIgnoreCase));

    /// <summary>Makes the cache, and puts the files into the mod whole or not at all. Files of an older one for cells it finds without grass are hidden.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="mod">The exported mod's folder.</param>
    /// <param name="progress">Told what it is at.</param>
    /// <param name="log">Given what it says as it goes; null for nowhere.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>What the layer is to take; until it does, it counts as not built.</returns>
    /// <exception cref="LodFailedException">It gave nothing.</exception>
    /// <exception cref="ProblemException">A file of a layer below is gone or changed, or a file in the mod is in the way.</exception>
    /// <exception cref="MountException">The data folder cannot be mounted, or what serves it stopped.</exception>
    public LodOutcome Run(string layer, string mod, IProgress<LodProgress>? progress = null, ToolLog? log = null, CancellationToken cancel = default)
    {
        var settings = session.Project.Layers.First(l => l.Id == layer).Grass ?? GrassSettings.Default;
        var worlds = GrassWorlds.Of(session);
        // told none, it makes it for every world
        if (settings.Worlds is { } only && !worlds.All.Intersect(only, StringComparer.OrdinalIgnoreCase).Any())
        {
            throw new LodFailedException(LodFailure.Stopped, string.Join(", ", only));
        }
        using var kept = LodRun.Hold(cache, null);
        progress?.Report(new(LodStage.Preparing));
        using var run = new LodRun(session, layer, mod, kept, LodSources.Grass, null, log, cancel);
        var plugins = Path.Combine(run.Settings, "plugins.txt");
        File.WriteAllLines(plugins, File.ReadAllLines(plugins).Where(p => !Masters.Contains(p)));
        var files = run.Files;
        // what it has of other languages stays as it is
        var control = new GrassControl(files.Find(f => f.Path.Equals(GrassControl.FileName, StringComparison.OrdinalIgnoreCase)).File is { } theirs ? File.ReadAllLines(theirs.Real, Encoding.Latin1) : []);
        if (settings.Worlds is { } asked)
        {
            var ours = Path.Combine(kept.Run("control"), Path.GetFileName(GrassControl.FileName));
            File.WriteAllLines(ours, control.For(asked), Encoding.Latin1);
            files = LodRun.Over(files, [(GrassControl.FileName, new FolderFile(ours))]);
        }

        MakeStartable(program.Path);
        progress?.Report(new(LodStage.Grass));
        var (changes, warnings) = Ran(run, files, plugins, settings, control.Rejects, progress, cancel);
        progress?.Report(new(LodStage.Taking));
        var made = kept.Run("made");
        var grass = Directory.CreateDirectory(Path.Combine(made, Grass)).FullName;
        foreach (var (path, file) in changes.Written.Where(w => IsGrass(w.Key)))
        {
            File.Move(file.Real, Path.Combine(grass, Path.GetFileName(path)));
        }
        // it finds no grass on land a world borrows, where the older cache can have some
        foreach (var path in changes.Deleted.Where(p => IsGrass(p) && !worlds.Borrowing.Contains(WorldOf(p), StringComparer.OrdinalIgnoreCase)))
        {
            File.WriteAllBytes(Path.Combine(grass, Path.GetFileName(path)), None);
        }
        return run.Take(Name, Generator, program.Version(), GrassSettingsXml.PrintOf(settings), [made], warnings, cancel) with { Skipped = Skipped(worlds, settings, files) };
    }

    private (FolderChanges Changes, IReadOnlyList<string> Warnings) Ran(
        LodRun run, List<(string Path, FolderFile File)> files, string plugins, GrassSettings settings, bool rejects, IProgress<LodProgress>? progress, CancellationToken cancel)
    {
        using var shown = run.Mount("grass", files);
        run.Log?.Name(shown.Folder, ToolFolder.Data);
        run.Log?.Name(run.Settings, ToolFolder.Settings);
        run.Log?.Name(program.Folder, ToolFolder.Program);
        List<string> arguments =
        [
            "--data", shown.Folder, "--plugins", plugins, "--game-ini-dir", run.Settings, "--out", Path.Combine(shown.Folder, Grass), "--world", "all",
            "--placement", settings.AsInGame ? "vanilla" : "smooth", "--overwrite",
            // said, it counts over what the modlist's settings turn off
            .. rejects ? ["--reject", settings.OnGraphicsCard ? "auto" : "cpu"] : Array.Empty<string>(),
        ];
        string? world = null;
        string? Follow(string printed)
        {
            if (GrassLog.World(printed) is { } at && at != world)
            {
                world = at;
                progress?.Report(new(LodStage.Grass, at));
            }
            return null;
        }
        try
        {
            var (exit, printed) = ToolProcess.Run(new ToolCommand(program.Path, arguments, program.Folder), Follow, log: run.Log, cancel: cancel);
            if (exit != 0)
            {
                throw new LodFailedException(LodFailure.Stopped, GrassLog.Failure(printed));
            }
            run.Note(shown);
            return (shown.Changes(), GrassLog.Warnings(printed));
        }
        catch (ToolFailedException failed)
        {
            throw new LodFailedException(LodFailure.Stopped, failed.Message);
        }
    }

    // worlds on borrowed land with no older cache to stay in use
    private static IReadOnlyList<string> Skipped(GrassWorlds worlds, GrassSettings settings, List<(string Path, FolderFile File)> files)
    {
        var asked = (settings.Worlds ?? worlds.Told).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var older = files.Where(f => IsGrass(f.Path)).Select(f => WorldOf(f.Path)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return [.. worlds.Borrowing.Where(w => asked.Contains(w) && !older.Contains(w))];
    }

    private static bool IsGrass(string path) => path.StartsWith(Grass + "/", StringComparison.OrdinalIgnoreCase);

    // empty for a file of another kind
    private static string WorldOf(string path) => CellFile().Match(Path.GetFileName(path)).Groups[1].Value;

    // an archive of it does not say it is a program
    private static void MakeStartable(string path)
    {
        if (!OperatingSystem.IsWindows() && File.GetUnixFileMode(path) is var mode && !mode.HasFlag(UnixFileMode.UserExecute))
        {
            try
            {
                File.SetUnixFileMode(path, mode | UnixFileMode.UserExecute);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                throw new LodFailedException(LodFailure.Stopped, e.Message);
            }
        }
    }

    [GeneratedRegex(@"^(.+)x-?\d+y-?\d+(?:\.\w+)?\.cgid$", RegexOptions.IgnoreCase)]
    private static partial Regex CellFile();
}
