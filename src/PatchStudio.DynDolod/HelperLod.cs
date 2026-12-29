// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core;
using PatchStudio.Core.Patching;
using PatchStudio.Tools;
using PatchStudio.VirtualFolder;

namespace PatchStudio.DynDolod;

/// <summary>A generator whose code is in PatchStudio's helper, which goes on from what its last run for a layer made.</summary>
/// <param name="Name">What the layer's step is called.</param>
/// <param name="Generator">What its layers name their generator by.</param>
/// <param name="Version">Its version.</param>
/// <param name="Sources">What it reads.</param>
/// <param name="Stage">What a run of it is at.</param>
internal sealed record HelperLod(string Name, string Generator, string Version, LodSources Sources, LodStage Stage)
{
    /// <summary>Whether a file it writes, by path, is what it remembers of a run, which the mod is not to have.</summary>
    public Func<string, bool> Remembers { get; init; } = _ => false;

    /// <param name="Run">What it runs over.</param>
    /// <param name="Output">The folder it writes into, with what the last run made there.</param>
    /// <param name="Memory">A folder that is kept for the layer's next run.</param>
    /// <param name="Folder">An empty folder for the run.</param>
    /// <param name="World">To tell each world as it begins.</param>
    public sealed record Asked(LodRun Run, string Output, string Memory, string Folder, Action<string> World);

    /// <param name="Files">The files of the data folder it looked for.</param>
    /// <param name="Folders">Those it listed.</param>
    public sealed record Told(IReadOnlyList<string> Files, IReadOnlyList<string> Folders);

    /// <summary>Makes it, and puts the files into the mod whole or not at all.</summary>
    /// <param name="session">The project.</param>
    /// <param name="cache">The folder it runs in, always at the same paths, as what is kept of a build goes by where that was written.</param>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="mod">The exported mod's folder.</param>
    /// <param name="fresh">Whether to start from nothing, also when the last build can be gone on from.</param>
    /// <param name="worlds">The worlds it is for; null for all.</param>
    /// <param name="ask">Runs it.</param>
    /// <param name="notes">What it said the user is to know, read once it is done.</param>
    /// <param name="progress">Told what it is at.</param>
    /// <param name="log">Given what it says as it goes; null for nowhere.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>.</param>
    /// <exception cref="LodFailedException">It gave nothing.</exception>
    /// <exception cref="ProblemException">A file of a layer below is gone or changed, or a file in the mod is in the way.</exception>
    /// <exception cref="MountException">The folder it writes into cannot be mounted, or what serves it stopped.</exception>
    public LodOutcome Run(
        ProjectSession session, string cache, string layer, string mod, bool fresh, IReadOnlyList<string>? worlds, Func<Asked, Told> ask, IReadOnlyList<string> notes,
        IProgress<LodProgress>? progress, ToolLog? log, CancellationToken cancel)
    {
        using var kept = LodRun.Hold(cache, host: null);
        progress?.Report(new(LodStage.Preparing));
        using var run = new LodRun(session, layer, mod, kept, Sources, windows: null, log, cancel);
        var keep = session.KeptOf(layer);
        var goesOn = !fresh && keep is not null && NextBuild.GoesOn(keep, run.Built);
        // a run that is stopped leaves what was kept as it was
        var memory = kept.Run("memory");
        foreach (var (path, real) in goesOn ? NextBuild.Kept(keep!) : [])
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(memory, path))!);
            File.Copy(real, Path.Combine(memory, path));
        }
        List<(string Path, FolderFile File)> last = goesOn ? [.. NextBuild.FilesOf(run.Built!, mod), .. LodRun.In(memory).Where(f => Remembers(f.Path))] : [];

        Told told;
        Dictionary<string, FolderFile> files;
        using (var output = ModlistFolder.Mount(last, kept.Run("output"), kept.Run("written")))
        {
            log?.Name(output.Folder, ToolFolder.Output);
            var (count, begun) = (Math.Max(1, (worlds ?? run.Worlds).Count), 0);
            progress?.Report(new(Stage));
            told = ask(new(run, output.Folder, memory, kept.Run("asked"), world => progress?.Report(new(Stage, world, Math.Min(1, (double)begun++ / count)))));
            cancel.ThrowIfCancellationRequested();
            files = NextBuild.After(last, output.Changes());
        }

        progress?.Report(new(LodStage.Taking));
        run.Note(told.Files, told.Folders);
        Remember(files, last, memory);
        var outcome = run.Take(Name, Generator, Version, files, notes, cancel);
        if (keep is not null)
        {
            NextBuild.Keep(keep, [.. NextBuild.Kept(memory)], outcome.Step.Run.Built!);
        }
        return outcome;
    }

    // moves what it remembers out of the files, in place of what it remembered
    private void Remember(Dictionary<string, FolderFile> files, IEnumerable<(string Path, FolderFile File)> last, string memory)
    {
        var remembered = files.Where(f => Remembers(f.Key)).ToList();
        var same = remembered.Select(f => f.Value.Real).ToHashSet(StringComparer.Ordinal);
        foreach (var (_, old) in last.Where(f => Remembers(f.Path) && !same.Contains(f.File.Real)))
        {
            File.Delete(old.Real);
        }
        foreach (var (path, file) in remembered)
        {
            files.Remove(path);
            var target = Path.Combine(memory, path);
            if (file.Real != target)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Move(file.Real, target);
            }
        }
    }
}
