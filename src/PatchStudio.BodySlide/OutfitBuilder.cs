// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;

namespace PatchStudio.BodySlide;

/// <summary>Builds what a project's BodySlide layers are missing, with BodySlide itself, into the project's exported mod.</summary>
/// <param name="session">The project.</param>
/// <param name="program">BodySlide.</param>
/// <param name="cache">Where runs' folders are made.</param>
public sealed class OutfitBuilder(ProjectSession session, BodySlideProgram program, string cache)
{
    // moved into the mod together, so a build stopped later keeps them, and only so many are on disk twice
    private const int AtOnce = 400;

    // less left on the drive, and the last files may not be whole
    private const long Room = 64L << 20;

    /// <summary>What is to be built, worked out from the modlist as it was read and the files as they are now.</summary>
    /// <param name="mod">The exported mod's folder.</param>
    public BuildStatus Status(string mod) =>
        BuildStatus.Of(session.Records.Data, BodySlideData.Of(session.Records.Data), session.Project.Enabled(session.LayerOrder), new BuiltMod(mod), program.Version(), session.FilesOf);

    /// <param name="status">What to build, as <see cref="Status"/> gave it.</param>
    /// <param name="mod">The exported mod's folder.</param>
    /// <param name="progress">Told how many outfits were started.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>; what is in the mod by then stays.</param>
    /// <exception cref="BuildFailedException">BodySlide does not start, or the drive is full; what is in the mod by then stays.</exception>
    /// <exception cref="PatchStudio.VirtualFolder.MountException">The outfits' files cannot be mounted for it.</exception>
    public BuildOutcome Build(BuildStatus status, string mod, IProgress<int>? progress = null, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(status);
        var built = new BuiltMod(mod);
        built.Repair();
        session.BuiltFolder = mod;
        var (done, count) = (0, 0);
        var failed = new List<(OutfitBuild, string)>();
        var kept = new List<Problem>();
        foreach (var run in status.Todo.GroupBy(t => (t.Build.Preset.Id, t.Build.Morphs)).SelectMany(g => g.Chunk(AtOnce)))
        {
            var before = done;
            var recipes = run.ToDictionary(r => r.Build.Outfit.Id, r => r.Recipe);
            Halved([.. run.Select(r => r.Build)], (builds, started) => Placed(builds, recipes, started), started => progress?.Report(before + started), failed, cancel);
            done += run.Length;
            progress?.Report(done);
        }
        var gone = built.Place(session.Project.Id, mod, status.Gone.ToDictionary(g => g, _ => (BuiltPart?)null));
        return new(count, status.Gone.Count - gone.Count, failed, [.. kept, .. gone]);

        bool Placed(IReadOnlyList<OutfitBuild> builds, IReadOnlyDictionary<OutfitId, string> recipes, Action<int> started)
        {
            var output = LayerFolder.In(session.LayerRoot);
            try
            {
                if (Once(builds, output.Location, started, cancel) is not { } made)
                {
                    return false;
                }
                failed.AddRange(made.Where(m => m.Reason is not null).Select(m => (m.Build, m.Reason!)));
                var parts = made.Where(m => m.Reason is null).AsParallel()
                    .ToDictionary(m => m.Build.Outfit.Output, m => (BuiltPart?)(BuiltPart.Of(recipes[m.Build.Outfit.Id], output.Location, m.Build.Files) with { Layer = m.Build.Layer }), StringComparer.OrdinalIgnoreCase);
                var problems = parts.Count == 0 ? [] : built.Place(session.Project.Id, output.Location, parts);
                kept.AddRange(problems);
                count += parts.Count - problems.Count;
                return true;
            }
            finally
            {
                output.Discard();
            }
        }
    }

    /// <summary>Builds outfits into a folder of the caller's and leaves the mod as it is, for a tool that needs files another layer's have since
    /// replaced there.</summary>
    /// <param name="builds">The outfits.</param>
    /// <param name="folder">An empty folder.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>Those that were not built, and why; what they left in the folder may not be whole.</returns>
    /// <exception cref="BuildFailedException">BodySlide does not start, or the drive is full.</exception>
    /// <exception cref="PatchStudio.VirtualFolder.MountException">The outfits' files cannot be mounted for it.</exception>
    public IReadOnlyList<(OutfitBuild Build, string Reason)> Into(IReadOnlyList<OutfitBuild> builds, string folder, CancellationToken cancel = default)
    {
        var failed = new List<(OutfitBuild, string)>();
        foreach (var run in builds.GroupBy(b => (b.Preset.Id, b.Morphs)).SelectMany(g => g.Chunk(AtOnce)))
        {
            Halved(
                run,
                (some, started) =>
                {
                    if (Once(some, folder, started, cancel) is not { } made)
                    {
                        return false;
                    }
                    failed.AddRange(made.Where(m => m.Reason is not null).Select(m => (m.Build, m.Reason!)));
                    return true;
                },
                _ => { }, failed, cancel);
        }
        return failed;
    }

    // when it crashes on one of them, the others are parted from it
    private static void Halved(
        OutfitBuild[] builds, Func<IReadOnlyList<OutfitBuild>, Action<int>, bool> built, Action<int> started, List<(OutfitBuild, string)> failed, CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        if (built(builds, started))
        {
            return;
        }
        if (builds.Length == 1)
        {
            failed.Add((builds[0], ""));
            return;
        }
        Halved([.. builds.Take(builds.Length / 2)], built, _ => { }, failed, cancel);
        Halved([.. builds.Skip(builds.Length / 2)], built, _ => { }, failed, cancel);
    }

    /// <returns>Each outfit, with why it was not built; null when BodySlide ended without saying how it went.</returns>
    private List<(OutfitBuild Build, string? Reason)>? Once(IReadOnlyList<OutfitBuild> builds, string output, Action<int> started, CancellationToken cancel)
    {
        var folder = Directory.CreateDirectory(Path.Combine(cache, "runs", Guid.NewGuid().ToString("N"))).FullName;
        string In(string name) => Directory.CreateDirectory(Path.Combine(folder, name)).FullName;
        try
        {
            var app = In("app");
            var project = OutfitProject.Write(session.Records.Data, BodySlideData.FolderOf(session.Records.Data.Source.Release), builds, In("project"), app);
            var log = BuildLogOf(project, app, In, output, started, cancel);
            if (new DriveInfo(output).AvailableFreeSpace < Room)
            {
                throw new BuildFailedException(BuildFailure.NoRoom, "");
            }
            if (!log.Done && log.Failed.Count == 0)
            {
                return log.Started > 0 ? null : throw new BuildFailedException(BuildFailure.DidNotStart, log.Crash ?? "");
            }
            var names = project.Named.ToDictionary(n => n.Value.Outfit.Id, n => n.Key);
            return
            [
                .. builds.Select(b => (b, !names.TryGetValue(b.Outfit.Id, out var name) ? ""
                    : log.Failed.TryGetValue(name, out var reason) ? reason
                    : b.Files.All(f => new FileInfo(Path.Combine(output, f)) is { Exists: true, Length: > 0 }) ? null : "")),
            ];
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private BuildLog BuildLogOf(OutfitProject project, string app, Func<string, string> folder, string output, Action<int> started, CancellationToken cancel)
    {
        using var data = ModlistFolder.Mount(project.Files, folder("mount"), folder("copies"));
        using var display = new HiddenDisplay(folder("home"));
        var log = Path.Combine(app, "Log_BS.txt");
        var command = new ToolCommand(
            program.Path,
            ["--groupbuild", OutfitProject.Name, "-t", output, "-p", OutfitProject.Name, .. project.Named.Values.Any(b => b.Morphs) ? ["-tri"] : Array.Empty<string>()],
            app)
        {
            Environment = new Dictionary<string, string?>
            {
                ["BSOS_APPDIR"] = app,
                ["BSOS_TARGET_GAME"] = session.Records.Data.Source.Release.ToCategory() == GameCategory.Fallout4 ? "Fallout4" : "SkyrimSpecialEdition",
                ["BSOS_GAME_DATA_PATH"] = data.Folder,
                ["BSOS_OUTPUT_DATA_PATH"] = output,
            },
        };
        var told = 0;
        string? Ended(string printed)
        {
            var now = BuildLog.Read(log);
            started(now.Started);
            // it lists every failure at once, then waits on a dialog
            var all = now.Failed.Count > 0 && now.Failed.Count == told;
            told = now.Failed.Count;
            return all ? "failed" : now.Crash;
        }
        try
        {
            ToolProcess.Run(display.On(command), Ended, cancel: cancel);
        }
        catch (ToolFailedException stopped)
        {
            // else the log tells what it built before
            if (!File.Exists(log))
            {
                throw new BuildFailedException(BuildFailure.DidNotStart, stopped.Message);
            }
        }
        return BuildLog.Read(log);
    }
}
