// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;
using PatchStudio.Core;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;
using PatchStudio.VirtualFolder;

namespace PatchStudio.DynDolod;

/// <summary>Runs TexGen and then DynDOLOD for a layer of a project: over the modlist and the layers below, into the project's
/// exported mod.</summary>
/// <param name="session">The project.</param>
/// <param name="program">DynDOLOD.</param>
/// <param name="cache">The folder they run in, which keeps a copy of them between runs.</param>
/// <param name="host">As <see cref="ToolCache.Hold"/> takes it.</param>
/// <param name="ask">Asks the user about a message, and waits: the text of the button to press; null to stop.</param>
public sealed class LodMaker(ProjectSession session, LodProgram program, string cache, Func<string, IWindowsHost> host, Func<LodQuestion, string?> ask)
{
    private const string Medium = "Medium";

    private static readonly string[] Qualities = ["Low", Medium, "High"];

    /// <summary>What its layers name their generator by.</summary>
    public static string Generator { get; } = ToolGenerator.Of(ToolKind.DynDolod);

    /// <summary>DynDOLOD's own earlier output and TexGen's, which a layer makes anew.</summary>
    public static EarlierOutputs Earlier { get; } =
        EarlierOutputs.Named(Generator, "DynDOLOD.esm", "DynDOLOD.esp", "Occlusion.esp", "textures/DynDOLOD/LOD/TexGen_SSE.ini");

    /// <summary>Makes the detail with no window shown, and puts the files into the mod whole or not at all.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="mod">The exported mod's folder.</param>
    /// <param name="fresh">Whether TexGen runs also when what it made before is made from what it would be now.</param>
    /// <param name="progress">Told what it is at.</param>
    /// <param name="log">Given what TexGen and DynDOLOD say as they go; null for nowhere.</param>
    /// <param name="cancel">Stops it with an <see cref="OperationCanceledException"/>.</param>
    /// <returns>What the layer is to take; until it does, it counts as not built.</returns>
    /// <exception cref="LodFailedException">It gave nothing.</exception>
    /// <exception cref="ProblemException">A file of a layer below is gone or changed, or a file in the mod is in the way.</exception>
    /// <exception cref="MountException">The data folder cannot be mounted, or what serves it stopped.</exception>
    public LodOutcome Run(string layer, string mod, bool fresh = false, IProgress<LodProgress>? progress = null, ToolLog? log = null, CancellationToken cancel = default) =>
        Go(layer, mod, shown: false, fresh, progress, log, cancel).Outcome!;

    /// <summary>Opens TexGen and then DynDOLOD for the user to set up as they are, over what a run would be over.</summary>
    /// <returns>The settings as the user left them, and what they made when both were run to the end; until the layer takes it, it counts as not built.</returns>
    /// <inheritdoc cref="Run"/>
    public (LodSettings Settings, LodOutcome? Outcome) SetUp(string layer, string mod, IProgress<LodProgress>? progress = null, ToolLog? log = null, CancellationToken cancel = default) =>
        Go(layer, mod, shown: true, fresh: true, progress, log, cancel);

    private (LodSettings Settings, LodOutcome? Outcome) Go(string layer, string mod, bool shown, bool fresh, IProgress<LodProgress>? progress, ToolLog? log, CancellationToken cancel)
    {
        var settings = session.Project.Layers.First(l => l.Id == layer).Lod ?? LodSettings.Default;
        if (!program.IsWhole)
        {
            throw new LodFailedException(LodFailure.NoTexGen);
        }
        using var kept = LodRun.Hold(cache, host);
        progress?.Report(new(LodStage.Preparing));
        using var run = new LodRun(session, layer, mod, kept, LodSources.Detail, shown ? ProgramWindows.Drawn : ProgramWindows.Undrawn, log, cancel);
        var app = new LodCopy(program.Folder, program.Files(), Path.Combine(kept.Root, "app"), LodFolders.Cache, LodFolders.Outputs, cancel);
        var (made, over) = (Path.Combine(app.Folder, LodFolders.TexGenOutput), Path.Combine(app.Folder, LodFolders.Output));
        try
        {
            var (preset, texGen) = (program.Preset(), program.TexGenPreset());
            var (presetFile, texGenFile) = (LodFolders.Preset(app.Folder, "Default"), LodFolders.Preset(app.Folder, "TexGen"));
            new LodPreset(texGen.Over(settings.TexGen), []).Write(texGenFile, "TexGen");
            // it starts with the one of this name
            var asked = preset.With(settings, run.Worlds);
            asked.Write(presetFile, "DynDOLOD");
            var (texGenSaid, texGenDone, texturesFrom) = Textures(run, kept, app, layer, shown, fresh, texGenFile, progress, cancel);

            progress?.Report(new(shown ? LodStage.Open : LodStage.Detail));
            var (detail, _) = Ran(run, kept, app, "DynDOLOD", shown ? null : Steps(asked), "Save and Exit", LodRun.Over(run.Files, LodRun.In(made)), cancel);
            if (shown)
            {
                settings = LodPreset.Read(Saved(app, presetFile)).Over(LodPreset.Read(texGenFile), preset, texGen, run.Worlds);
                if (!texGenDone || !detail.Finished)
                {
                    return (settings, null);
                }
            }
            progress?.Report(new(LodStage.Taking));
            var outcome = run.Take("DynDOLOD", Generator, program.Version(), LodSettingsXml.PrintOf(settings), [made, over], [.. texGenSaid, .. detail.Messages], cancel);
            return (settings, outcome with { Summary = LodSummary.Keep(app.Folder, ProjectFolder.LayerOwn(session.Folder, layer)), TexturesFrom = texturesFrom });
        }
        finally
        {
            app.Clear();
        }
    }

    // its messages, whether it finished, and when it made what is used again; null when it ran now
    private (IReadOnlyList<string> Said, bool Done, DateTimeOffset? From) Textures(
        LodRun run, ToolCache kept, LodCopy app, string layer, bool shown, bool fresh, string preset, IProgress<LodProgress>? progress, CancellationToken cancel)
    {
        var made = Path.Combine(app.Folder, LodFolders.TexGenOutput);
        var own = new LodTextures(ProjectFolder.LayerOwn(session.Folder, layer));
        var print = LodTextures.Print(session, layer, LodInputs.Of(session.Records.Data).Data, program, [preset, .. Directory.EnumerateFiles(run.Settings)]);
        if (!fresh && own.Fitting(session, layer, print) is { } reused)
        {
            progress?.Report(new(LodStage.TexturesKept));
            own.CopyTo(made);
            run.Note(reused.Files, reused.Folders);
            return (reused.Messages, true, reused.Ran);
        }
        progress?.Report(new(shown ? LodStage.Open : LodStage.Textures));
        var (said, read) = Ran(run, kept, app, "TexGen", shown ? null : [("TfrmTexGen", "Start")], "Exit TexGen", run.Files, cancel);
        if (said.Finished)
        {
            var (_, files, folders) = LodInputs.Noted(LodSources.Detail, [read]);
            own.Keep(made, print, session.FileInputsBelow(files, folders, layer), said.Messages);
        }
        return (said.Messages, said.Finished, null);
    }

    private static List<(string Window, string Button)> Steps(LodPreset preset)
    {
        List<(string, string)> steps = [("TfrmDynDOLOD", "Advanced >>>")];
        if (preset.Rules.Count == 0)
        {
            var quality = preset.Options.GetValueOrDefault(LodPreset.Quality);
            steps.Add(("TfrmDynDOLODAdvanced", Qualities.Contains(quality, StringComparer.Ordinal) ? quality! : Medium));
        }
        steps.Add(("TfrmDynDOLODAdvanced", "OK"));
        return steps;
    }

    // it saves one when it starts its work, and another when the user says to
    private static string Saved(LodCopy app, string started) =>
        new[] { started, LodFolders.Preset(app.Folder, "Preset") }.Where(File.Exists).MaxBy(File.GetLastWriteTimeUtc)!;

    // without steps the user goes through its windows
    private (LodLog Said, FolderReads Read) Ran(
        LodRun run, ToolCache kept, LodCopy app, string name, IReadOnlyList<(string Window, string Button)>? steps, string last, List<(string Path, FolderFile File)> files, CancellationToken cancel)
    {
        var messages = new LodMessages(name, question =>
        {
            cancel.ThrowIfCancellationRequested();
            return ask(question) ?? throw new OperationCanceledException();
        });
        var presser = new LodPresser(steps ?? [], last, messages);
        var read = run.Start(
            Path.Combine(app.Folder, name + "x64.exe"), files, [$"-t:{run.PathOf(kept.Run("temp"))}"],
            steps is null ? null : windows => presser.Next(windows) is { } button ? ToolAction.Press(button) : null, () => presser.IsStuck ? messages.Answered ?? "" : null, cancel);
        var said = LodLog.Read(LodFolders.Log(app.Folder, name), LodFolders.DebugLog(app.Folder, name));
        return steps is null || (presser.Ended && said.Finished) ? (said, read) : throw new LodFailedException(LodFailure.Stopped, messages.Answered ?? said.Last);
    }
}
