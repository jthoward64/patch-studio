// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;

namespace PatchStudio.BodySlide;

/// <summary>Builds what a project's BodySlide layers are missing into the project's exported mod.</summary>
/// <param name="session">The project.</param>
/// <param name="cache">Where runs' folders are made.</param>
/// <param name="helper">As <see cref="OutfitRun"/> takes it.</param>
public sealed class OutfitBuilder(ProjectSession session, string cache, string? helper = null)
{
    // moved into the mod together, so a build stopped later keeps them, and only so many are on disk twice
    private const int AtOnce = 400;

    // less left on the drive, and the last files may not be whole
    private const long Room = 64L << 20;

    private readonly OutfitRun _run = new(session.Records.Data, cache, helper);

    /// <summary>What is to be built, worked out from the modlist as it was read and the files as they are now.</summary>
    /// <param name="mod">The exported mod's folder.</param>
    public BuildStatus Status(string mod) =>
        BuildStatus.Of(session.Records.Data, BodySlideData.Of(session.Records.Data), session.Project.Enabled(session.LayerOrder), new BuiltMod(mod), session.FilesOf);

    /// <summary>What is to be built for one layer, what the others are missing left out.</summary>
    /// <param name="mod">The exported mod's folder.</param>
    /// <param name="layer">The layer's ID.</param>
    public BuildStatus Status(string mod, string layer)
    {
        var (all, parts) = (Status(mod), new BuiltMod(mod).Parts);
        return all with { Todo = [.. all.Todo.Where(t => t.Build.Layer == layer)], Gone = [.. all.Gone.Where(g => parts[g].Layer == layer)] };
    }

    /// <param name="status">What to build, as <see cref="Status(string)"/> gave it.</param>
    /// <param name="mod">The exported mod's folder.</param>
    /// <param name="progress">Told how many outfits were started.</param>
    /// <param name="log">Given what the helper says as it goes; null for nowhere.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>; what is in the mod by then stays.</param>
    /// <exception cref="BuildFailedException">The helper does not start, or the drive is full; what is in the mod by then stays.</exception>
    public BuildOutcome Build(BuildStatus status, string mod, IProgress<int>? progress = null, ToolLog? log = null, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(status);
        var built = session.BuildInto(mod);
        var (done, count) = (0, 0);
        var failed = new List<(OutfitBuild, string)>();
        var kept = new List<Problem>();
        foreach (var run in status.Todo.Chunk(AtOnce))
        {
            var before = done;
            var recipes = run.ToDictionary(r => r.Build, r => r.Recipe);
            var output = LayerFolder.In(session.LayerRoot);
            try
            {
                var made = Made([.. recipes.Keys], output.Location, started => progress?.Report(before + started), log, cancel);
                failed.AddRange(made.Where(m => m.Reason is not null).Select(m => (m.Build, m.Reason!)));
                var parts = made.Where(m => m.Reason is null).AsParallel()
                    .ToDictionary(m => m.Build.Outfit.Output, m => (BuiltPart?)(BuiltPart.Of(recipes[m.Build], output.Location, m.Build.Files) with { Layer = m.Build.Layer }), StringComparer.OrdinalIgnoreCase);
                var problems = parts.Count == 0 ? [] : built.Place(session.Project.Id, output.Location, parts);
                kept.AddRange(problems);
                Note(built, [.. made.Where(m => m.Reason is not null).Select(m => (m.Build, recipes[m.Build], true))]);
                count += parts.Count - problems.Count;
            }
            finally
            {
                output.Discard();
            }
            done += run.Length;
            progress?.Report(done);
        }
        var there = built.Parts;
        var going = status.Gone.Where(there.ContainsKey).ToDictionary(g => g, _ => (BuiltPart?)null);
        var gone = built.Place(session.Project.Id, mod, going);
        return new(count, going.Count - gone.Count, failed, [.. kept, .. gone]);
    }

    /// <summary>Builds outfits into a folder of the caller's and leaves the mod as it is, for a tool that needs files another layer's have since
    /// replaced there.</summary>
    /// <param name="builds">The outfits.</param>
    /// <param name="folder">An empty folder.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>Those that were not built, and why; what they left in the folder may not be whole.</returns>
    /// <exception cref="BuildFailedException">The helper does not start, or the drive is full.</exception>
    public IReadOnlyList<(OutfitBuild Build, string Reason)> Into(IReadOnlyList<OutfitBuild> builds, string folder, CancellationToken cancel = default) =>
        [.. Made(builds, folder, null, null, cancel).Where(m => m.Reason is not null).Select(m => (m.Build, m.Reason!))];

    /// <summary>Keeps with outfits in the mod whether building them failed; their files stay as they are.</summary>
    /// <param name="built">The mod.</param>
    /// <param name="tried">The outfits, with their recipes.</param>
    public void Note(BuiltMod built, IReadOnlyCollection<(OutfitBuild Build, string Recipe, bool Failed)> tried)
    {
        ArgumentNullException.ThrowIfNull(built);
        var parts = built.Parts;
        Dictionary<string, BuiltPart?> changes = [with(StringComparer.OrdinalIgnoreCase)];
        foreach (var (build, recipe, failed) in tried)
        {
            var was = parts.GetValueOrDefault(build.Outfit.Output);
            if (failed)
            {
                changes[build.Outfit.Output] = (was ?? new BuiltPart("", new Dictionary<string, LayerFile>()) { Layer = build.Layer }) with { Failed = recipe };
            }
            else if (was?.Failed is not null)
            {
                changes[build.Outfit.Output] = was.Files.Count > 0 ? was with { Failed = null } : null;
            }
        }
        if (changes.Count == 0)
        {
            return;
        }
        var nothing = LayerFolder.In(session.LayerRoot);
        try
        {
            _ = built.Place(session.Project.Id, nothing.Location, changes);
        }
        finally
        {
            nothing.Discard();
        }
    }

    /// <returns>Each outfit, with why it was not built.</returns>
    private List<(OutfitBuild Build, string? Reason)> Made(IReadOnlyList<OutfitBuild> builds, string output, Action<int>? started, ToolLog? log, CancellationToken cancel)
    {
        IReadOnlyList<(OutfitBuild Build, string? Reason)> made;
        try
        {
            made = _run.Build(builds, output, started, log, cancel);
        }
        catch (ToolFailedException stopped)
        {
            throw new BuildFailedException(BuildFailure.DidNotStart, stopped);
        }
        if (new DriveInfo(output).AvailableFreeSpace < Room)
        {
            throw new BuildFailedException(BuildFailure.NoRoom, "");
        }
        return [.. made.Select(m => (m.Build, m.Reason ?? (m.Build.Files.All(f => new FileInfo(Path.Combine(output, f)) is { Exists: true, Length: > 0 }) ? null : "")))];
    }
}
