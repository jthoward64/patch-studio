// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;
using PatchStudio.Core;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;
using PatchStudio.VirtualFolder;

namespace PatchStudio.DynDolod;

/// <summary>Runs xLODGen for the terrain of a layer of a project: over the modlist and the layers below, into the project's exported mod.</summary>
/// <param name="session">The project.</param>
/// <param name="program">xLODGen.</param>
/// <param name="cache">The folder it runs in, which keeps a copy of it between runs.</param>
/// <param name="host">As <see cref="ToolCache.Hold"/> takes it.</param>
/// <param name="ask">Asks the user about a message, and waits: the text of the button to press; null to stop.</param>
public sealed class TerrainMaker(ProjectSession session, TerrainProgram program, string cache, Func<string, IWindowsHost> host, Func<LodQuestion, string?> ask)
{
    private const string Name = "xLODGen";

    /// <summary>What its layers name their generator by.</summary>
    public static string Generator { get; } = ToolGenerator.Of(ToolKind.XLodGen);

    /// <summary>Makes the terrain with no window shown, and puts the files into the mod whole or not at all.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="mod">The exported mod's folder.</param>
    /// <param name="progress">Told what it is at.</param>
    /// <param name="log">Given what xLODGen says as it goes; null for nowhere.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>What the layer is to take; until it does, it counts as not built.</returns>
    /// <exception cref="LodFailedException">It gave nothing.</exception>
    /// <exception cref="ProblemException">A file of a layer below is gone or changed, or a file in the mod is in the way.</exception>
    /// <exception cref="MountException">The data folder cannot be mounted, or what serves it stopped.</exception>
    public LodOutcome Run(string layer, string mod, IProgress<LodProgress>? progress = null, ToolLog? log = null, CancellationToken cancel = default) =>
        Go(layer, mod, shown: false, progress, log, cancel).Outcome!;

    /// <summary>Opens xLODGen for the user to set up, over what a run would be over; it saves its settings once it generates.</summary>
    /// <returns>The settings as the user left them, and what it made when it ran to the end; until the layer takes it, it counts as not built.</returns>
    /// <inheritdoc cref="Run"/>
    public (TerrainSettings Settings, LodOutcome? Outcome) SetUp(string layer, string mod, IProgress<LodProgress>? progress = null, ToolLog? log = null, CancellationToken cancel = default) =>
        Go(layer, mod, shown: true, progress, log, cancel);

    private (TerrainSettings Settings, LodOutcome? Outcome) Go(string layer, string mod, bool shown, IProgress<LodProgress>? progress, ToolLog? log, CancellationToken cancel)
    {
        var settings = session.Project.Layers.First(l => l.Id == layer).Settings as TerrainSettings ?? TerrainSettings.Default;
        using var kept = LodRun.Hold(cache, host);
        progress?.Report(new(LodStage.Preparing));
        using var run = new LodRun(session, layer, mod, kept, LodSources.Terrain, shown ? ProgramWindows.Drawn : ProgramWindows.Undrawn, log, cancel);
        var app = new LodCopy(program.Folder, program.Files(), Path.Combine(kept.Root, "xlodgen"), null, [], cancel);
        TerrainOptions.Write(run.Settings, settings);
        progress?.Report(new(shown ? LodStage.TerrainOpen : LodStage.Terrain));
        var worlds = settings.Worlds ?? run.Worlds;
        var messages = new LodMessages(Name, question =>
        {
            cancel.ThrowIfCancellationRequested();
            return ask(question) ?? throw new OperationCanceledException();
        });
        var presser = new TerrainPresser(worlds, messages, progress);
        var output = kept.Run("made");
        // without a folder for what it needs only for a while: it crashes with one named
        try
        {
            run.Start(
                Path.Combine(app.Folder, Path.GetFileName(program.Path)), run.Files, [$"-o:{run.PathOf(output)}"], shown ? null : presser.Next,
                () => presser.IsStuck ? "" : null, cancel);
        }
        catch (LodFailedException) when (presser.IsStuck)
        {
            throw new LodFailedException(LodFailure.Crashed);
        }

        var said = LodLog.Read(Path.Combine(app.Folder, "SSELODGen_log.txt"));
        if (shown)
        {
            settings = settings with { Options = TerrainOptions.Read(run.Settings) };
            if (!said.Finished)
            {
                return (settings, null);
            }
            settings = settings with { Worlds = LodSettings.SameWorlds(said.Worlds, run.Worlds) ? null : said.Worlds };
        }
        else if (!said.Finished || presser.NoWorlds)
        {
            throw new LodFailedException(LodFailure.Stopped, messages.Answered ?? (presser.NoWorlds ? string.Join(", ", worlds) : said.Last));
        }
        else if (said.Worlds.Except(worlds, StringComparer.OrdinalIgnoreCase).ToList() is { Count: > 0 } others)
        {
            throw new LodFailedException(LodFailure.Stopped, string.Join(", ", others));
        }
        progress?.Report(new(LodStage.Taking));
        return (settings, run.Take(Name, Generator, program.Version(), [output], said.Messages, cancel));
    }
}
