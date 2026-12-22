// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;

namespace PatchStudio.LipSync;

/// <summary>Makes the lip data a project's layers ask for into the project's mod.</summary>
/// <param name="session">The project.</param>
/// <param name="program">LipGenerator.</param>
/// <param name="cache">The folder it runs in.</param>
/// <param name="host">What it runs on, given a folder for what that keeps.</param>
public sealed class LipBuilder(ProjectSession session, LipProgram program, string cache, Func<string, IWindowsHost> host)
{
    // moved into the mod together, so one stopped later keeps them
    private const int AtOnce = 200;

    // that nothing came of any of so many is not the files' doing
    private const int Many = 10;

    // less left on the drive, and the last files may not be whole
    private const long Room = 64L << 20;

    /// <param name="layer">The layer's ID.</param>
    /// <param name="mod">The project's mod.</param>
    /// <param name="progress">Told how many files were tried, of how many.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>; what is in the mod by then stays.</param>
    /// <exception cref="LipFailedException">It cannot run, or it gives nothing.</exception>
    public LipOutcome Build(string layer, string mod, IProgress<(int Done, int Total)>? progress = null, CancellationToken cancel = default)
    {
        session.BuiltFolder = mod;
        var built = new BuiltMod(mod);
        built.Repair();
        var status = LipStatus.Of(session).GetValueOrDefault(layer) ?? throw new ArgumentException($"No enabled layer {layer} makes lip data", nameof(layer));
        var (made, tried) = (0, 0);
        List<string> nothing = [];
        List<Problem> kept = [];
        if (status.Todo.Count > 0)
        {
            using var tools = Hold();
            var run = new LipRun(session.Records.Data, program, tools);
            foreach (var chunk in status.Todo.Chunk(AtOnce))
            {
                var before = tried;
                var output = LayerFolder.In(session.LayerRoot);
                try
                {
                    var paths = Made(run, chunk, output.Location, new Count(done => progress?.Report((before + done, status.Todo.Count))), cancel);
                    var parts = chunk.Zip(paths).ToDictionary(
                        p => p.First.Line.Key,
                        p => (BuiltPart?)(BuiltPart.Of(p.First.Recipe, output.Location, p.Second is { } path ? [path] : []) with { Layer = layer }),
                        StringComparer.OrdinalIgnoreCase);
                    var problems = built.Place(session.Project.Id, output.Location, parts);
                    kept.AddRange(problems);
                    nothing.AddRange(chunk.Zip(paths).Where(p => p.Second is null).Select(p => p.First.Line.Gap.File.Path));
                    made += paths.Count(p => p is not null) - problems.Count;
                }
                finally
                {
                    output.Discard();
                }
                tried += chunk.Length;
            }
        }
        kept.AddRange(built.Place(session.Project.Id, mod, status.Gone.ToDictionary(g => g, _ => (BuiltPart?)null)));
        return new(made, nothing, kept);
    }

    private ToolCache Hold()
    {
        var held = ToolCache.Hold(cache, host) ?? throw new LipFailedException(LipFailure.Running);
        if (held.Host.Installed)
        {
            return held;
        }
        held.Dispose();
        throw new LipFailedException(LipFailure.NoWine);
    }

    private static IReadOnlyList<string?> Made(LipRun run, (LipLine Line, string Recipe)[] chunk, string output, IProgress<int> done, CancellationToken cancel)
    {
        IReadOnlyList<string?> paths;
        try
        {
            paths = run.Make([.. chunk.Select(c => c.Line)], output, done, cancel);
        }
        catch (ToolFailedException stopped)
        {
            throw new LipFailedException(LipFailure.DidNotStart, stopped.Message);
        }
        if (new DriveInfo(output).AvailableFreeSpace < Room)
        {
            throw new LipFailedException(LipFailure.NoRoom);
        }
        return paths.Count >= Many && paths.All(p => p is null) ? throw new LipFailedException(LipFailure.NothingMade) : paths;
    }

    // told on the thread that counts, so the last is never told before one it follows
    private sealed class Count(Action<int> told) : IProgress<int>
    {
        public void Report(int value) => told(value);
    }
}
