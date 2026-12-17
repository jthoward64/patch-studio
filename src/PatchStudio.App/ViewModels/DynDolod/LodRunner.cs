// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.DynDolod;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Tools;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>Adds DynDOLOD layers to a project, changes their settings, and runs TexGen and DynDOLOD for them.</summary>
/// <param name="session">The open project; null while it opens.</param>
/// <param name="change">Runs a change to the project.</param>
/// <param name="builds">Runs it into the project's mod.</param>
/// <param name="questions">What it asks the user.</param>
/// <param name="setup">What it runs with.</param>
/// <param name="downloads">As <see cref="ToolProgramViewModel"/> takes it.</param>
internal sealed class LodRunner(
    Func<ProjectSession?> session,
    Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change,
    LayerBuilds builds,
    LodQuestions questions,
    Func<LodSetup> setup,
    Func<PatchStudio.Tools.ToolDownloads> downloads)
{
    /// <summary>Whether DynDOLOD layers can be made for the project's game.</summary>
    public static bool Makes(ProjectSession open) => open.Records.Data.Source.Release is GameRelease.SkyrimSE or GameRelease.SkyrimSEGog;

    /// <summary>Asks for the settings, then adds a layer with them.</summary>
    public async Task AddAsync()
    {
        if (await ChosenAsync(LodSettings.Default).ConfigureAwait(true) is { } settings)
        {
            await change((s, p) => s.Edit(
                project => LayerOperations.Add(project, new RulesLayer(LayerOperations.NewId(project), "DynDOLOD", EspWriter.Id) { Lod = settings }), p)).ConfigureAwait(true);
        }
    }

    /// <summary>Asks again for the settings of a layer.</summary>
    public async Task ChooseAsync(string layer)
    {
        if (session()?.Project.Layers.FirstOrDefault(l => l.Id == layer)?.Lod is { } before && await ChosenAsync(before).ConfigureAwait(true) is { } settings && settings != before)
        {
            await change((s, p) => s.Edit(project => LayerOperations.Choose(project, layer, settings), p)).ConfigureAwait(true);
        }
    }

    /// <summary>Runs TexGen and DynDOLOD for a layer with no window shown.</summary>
    /// <param name="layer">The layer's ID.</param>
    public Task BuildAsync(string layer) => RunAsync(layer, (maker, mod, progress, cancel) => Made(maker.Run(layer, mod, progress, cancel)));

    /// <summary>Opens TexGen and DynDOLOD for the user to set a layer up, and takes their settings and what they made.</summary>
    /// <param name="layer">The layer's ID.</param>
    public Task SetUpAsync(string layer) => RunAsync(layer, (maker, mod, progress, cancel) =>
    {
        var (settings, outcome) = maker.SetUp(layer, mod, progress, cancel);
        return (outcome is null ? new LayerMade(null) : Made(outcome)) with { Edit = project => LayerOperations.Choose(project, layer, settings) };
    });

    /// <summary>How each enabled DynDOLOD layer stands, by ID.</summary>
    /// <remarks>Reads the files it built and the modlist's; not for the UI thread.</remarks>
    public static IReadOnlyDictionary<string, LayerBuild> States(ProjectSession open) =>
        open.Project.Enabled(open.LayerOrder).Where(l => l.Lod is not null).ToDictionary(l => l.Id, l => StateOf(l, LodStatus.Of(open, l)), StringComparer.Ordinal);

    private static LayerBuild StateOf(RulesLayer layer, LodStatus status) => LayerBuild.Of(
        status.Built is { } built ? Formats.Format(Formats.PandoraDetail, layer.Run!.Ran.LocalDateTime, built.Files) : null,
        [
            (status.Built is null, Strings.LayerNotBuilt, null),
            (status.Settings, Strings.PgPatcherOutOfDate, Strings.PgPatcherSettingsChanged),
            (status.Changed, Strings.PgPatcherOutOfDate, Strings.LodChanged),
            (status.Built?.Broken ?? false, Strings.PgPatcherOutOfDate, Strings.LodBroken),
            (status.Built?.Edited is not null, Strings.PgPatcherEdited, status.Built?.Edited is { } path ? ProblemText.Of(new BuiltFileEdited(path)) : null),
        ]);

    private static LayerMade Made(LodOutcome outcome)
    {
        string[] lines = [.. outcome.LeftOut.Select(m => Formats.Format(Formats.LodLeftOut, m)), .. outcome.Errors];
        return new(outcome.Step, lines.Length == 0 ? null : new(Strings.LodNoticeTitle, Formats.Format(Formats.LodNoticeIntro, outcome.Files), lines));
    }

    private async Task RunAsync(string layer, Func<LodMaker, string, IProgress<LodStage>, CancellationToken, LayerMade> run)
    {
        if (await ProgramAsync().ConfigureAwait(true) is not { } program)
        {
            return;
        }
        var with = setup();
        await builds.RunAsync(
            layer,
            (open, mod, progress, cancel) => run(new LodMaker(open, program, with.Cache, with.Host, q => Ask(q, cancel)), mod, new Stages(progress), cancel),
            failed => failed is LodFailedException making ? LodText.Of(making) : null).ConfigureAwait(true);
    }

    // the run waits off the UI thread for what the user answers on it
    private string? Ask(LodQuestion question, CancellationToken cancel) =>
        Observable.Start(async () => await questions.Message.Handle(question).ConfigureAwait(true), RxSchedulers.MainThreadScheduler).SelectMany(a => a).ToTask(cancel).GetAwaiter().GetResult();

    private async Task<LodSettings?> ChosenAsync(LodSettings before)
    {
        if (session() is not { } open || await ProgramAsync().ConfigureAwait(true) is not { } program)
        {
            return null;
        }
        var asked = await Task.Run(() => new LodViewModel(program.Preset(), program.Worlds(open.Records.Data), before)).ConfigureAwait(true);
        return await questions.Settings.Handle(asked).ConfigureAwait(true) ? asked.Settings : null;
    }

    private async Task<LodProgram?> ProgramAsync()
    {
        var known = setup();
        if (await Task.Run(known.Find).ConfigureAwait(true) is { } found)
        {
            return found;
        }
        using var asked = new ToolProgramViewModel("DynDOLOD", Strings.LodPickProgram, LodProgram.FileName, new("https://dyndolod.info/"), null, downloads());
        if (await questions.Program.Handle(asked).ConfigureAwait(true) is not { } path)
        {
            return null;
        }
        known.Programs.Keep(path);
        return new(path);
    }

    private sealed class Stages(IProgress<(string, double?)> progress) : IProgress<LodStage>
    {
        public void Report(LodStage value) => progress.Report((LodText.Of(value), null));
    }
}
