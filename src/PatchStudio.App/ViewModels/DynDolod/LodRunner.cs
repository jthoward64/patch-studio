// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.DynDolod;
using PatchStudio.Resources;
using PatchStudio.Tools;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Tools;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>What the layers for far away have in common.</summary>
internal static class LodRunner
{
    /// <summary>Whether they can be made for the project's game.</summary>
    public static bool Makes(ProjectSession open) => open.Records.Data.Source.Release is GameRelease.SkyrimSE or GameRelease.SkyrimSEGog;

    /// <summary>How each enabled one stands, by ID.</summary>
    /// <remarks>Reads the files it built and the modlist's; not for the UI thread.</remarks>
    public static IReadOnlyDictionary<string, LayerBuild> States(ProjectSession open) =>
        open.Project.Enabled(open.LayerOrder).Where(l => l.Settings is LodSettings or TerrainSettings or GrassSettings or EasyLodF4Settings or LodliteSettings).ToDictionary(l => l.Id, l => StateOf(l, LodStatus.Of(open, l)), StringComparer.Ordinal);

    private static LayerBuild StateOf(RulesLayer layer, LodStatus status) => LayerBuild.Of(
        status.Built is { } built ? Formats.Format(Formats.PandoraDetail, layer.Run!.Ran.LocalDateTime, built.Files) : null,
        [
            (status.Built is null, Strings.LayerNotBuilt, null),
            (status.Settings, Strings.ToolOutOfDate, Strings.PgPatcherSettingsChanged),
            (status.Changed, Strings.ToolOutOfDate, Strings.LodChanged),
            (status.Built?.Broken ?? false, Strings.ToolOutOfDate, layer.Settings is GrassSettings ? Strings.GrassBroken : Strings.LodBroken),
            (status.Built?.Edited is not null, Strings.ToolEdited, status.Built?.Edited is { } path ? ProblemText.Of(new BuiltFileEdited(path)) : null),
        ]);

    /// <summary>What a layer is to take of a run, with a notice of what was reported.</summary>
    /// <param name="outcome">What the run gave.</param>
    /// <param name="title">The notice's title.</param>
    /// <param name="intro">What comes before what was reported, with how many files were made.</param>
    /// <param name="warning">What the user is to know of besides; null for nothing.</param>
    public static LayerMade Made(LodOutcome outcome, string title, System.Text.CompositeFormat intro, string? warning = null)
    {
        NoticeRow[] rows =
        [
            .. warning is null ? Array.Empty<NoticeRow>() : [new NoticeRow(warning)],
            .. outcome.TexturesFrom is { } from ? [new NoticeRow(Formats.Format(Formats.LodTexturesFrom, from.LocalDateTime))] : Array.Empty<NoticeRow>(),
            .. outcome.LeftOut.Select(m => new NoticeRow(Formats.Format(Formats.LodLeftOut, m))),
            .. outcome.Skipped.Select(w => new NoticeRow(Formats.Format(Formats.GrassSkipped, w))),
            .. outcome.Bare.Select(b => new NoticeRow(Formats.Format(Formats.EasyLodF4Bare, b.World, b.Tiles, b.Of))),
            .. outcome.Missing.Count == 0 ? Array.Empty<NoticeRow>() : [new NoticeRow(Formats.Format(Formats.EasyLodF4MissingTextures, outcome.Missing.Count), Strings.EasyLodF4MissingTexturesHelp, Details: outcome.Missing)],
            .. outcome.Unread.Select(p => new NoticeRow(p)),
            .. outcome.Undrawn.Select(t => new NoticeRow(Formats.Format(Formats.LodliteUndrawn, t))),
            .. LodMessageGroups.Of(outcome.Messages).Select(Row),
        ];
        var link = outcome.Summary is { } summary ? new NoticeLink(Strings.LodOpenSummary, new Uri(summary)) : null;
        return new(outcome.Step, rows.Length == 0 && link is null ? null : new(title, Formats.Format(intro, outcome.Files), rows) { Link = link });
    }

    private static NoticeRow Row(LodMessageGroup group) => group.Page is { } page
        ? new(LodText.Of(group), LodText.Help(group.Kind), page, group.Lines)
        : new(group.Lines[0]);
}

/// <summary>Runs one kind of layer for far away.</summary>
/// <typeparam name="TSettings">What such a layer sets.</typeparam>
/// <typeparam name="TProgram">The program.</typeparam>
/// <param name="session">The open project; null while it opens.</param>
/// <param name="change">Runs a change to the project.</param>
/// <param name="builds">Runs it into the project's mod.</param>
/// <param name="questions">What it asks the user.</param>
/// <param name="setup">What it runs with.</param>
/// <param name="downloads">As <see cref="ToolProgramViewModel"/> takes it.</param>
internal abstract class LodRunner<TSettings, TProgram>(
    Func<ProjectSession?> session,
    Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change,
    LayerBuilds builds,
    LodQuestions questions,
    Func<LodSetup> setup,
    Func<ToolDownloads> downloads) : ToolProgramRunner<TSettings, LodSetup, TProgram>(session, change, builds, questions.Program, setup, downloads), ILodRunner
    where TSettings : class, ILayerSettings
    where TProgram : class
{
    /// <summary>What comes before what it reported: a title, and how many files it made.</summary>
    protected abstract (string Title, System.Text.CompositeFormat Intro) Notice { get; }

    /// <inheritdoc/>
    public Task<bool> BuildAsync(string layer, bool fresh, CancellationToken batch) => MakeAsync(layer, (run, mod, progress, log, cancel) => Made(Run(run, layer, mod, fresh, progress, log, cancel)), batch);

    /// <inheritdoc/>
    public Task SetUpAsync(string layer) => MakeAsync(layer, (run, mod, progress, log, cancel) =>
    {
        var (settings, outcome) = SetUp(run, layer, mod, progress, log, cancel);
        return (outcome is null ? new LayerMade(null) : Made(outcome)) with { Edit = project => LayerOperations.Choose(project, layer, settings) };
    }, CancellationToken.None);

    /// <summary>Asks the user for settings; null when they do not go on.</summary>
    /// <param name="open">The project.</param>
    /// <param name="program">The program.</param>
    /// <param name="layer">The layer; null for a new one.</param>
    /// <param name="before">What the layer sets so far; null for a new one.</param>
    /// <param name="saving">Told how the window was left.</param>
    protected abstract Task<TSettings?> AskAsync(ProjectSession open, TProgram program, string? layer, TSettings? before, SaveChoice saving);

    protected override async Task<TSettings?> AskAsync(ProjectSession open, string? layer, TSettings? before, SaveChoice saving) =>
        await ProgramAsync(open).ConfigureAwait(true) is { } program ? await AskAsync(open, program, layer, before, saving).ConfigureAwait(true) : null;

    protected override Task<bool> BuildAsync(string layer, CancellationToken batch) => BuildAsync(layer, fresh: false, batch);

    protected abstract LodOutcome Run(With with, string layer, string mod, bool fresh, IProgress<LodProgress> progress, ToolLog log, CancellationToken cancel);

    protected abstract (TSettings Settings, LodOutcome? Outcome) SetUp(With with, string layer, string mod, IProgress<LodProgress> progress, ToolLog log, CancellationToken cancel);

    /// <summary>How a run stands.</summary>
    protected virtual string TextOf(LodProgress progress) => LodText.Of(progress);

    private LayerMade Made(LodOutcome outcome) => LodRunner.Made(outcome, Notice.Title, Notice.Intro);

    private Task<bool> MakeAsync(string layer, Func<With, string, IProgress<LodProgress>, ToolLog, CancellationToken, LayerMade> run, CancellationToken batch) => RunAsync(
        layer,
        (program, with) => (open, mod, progress, log, cancel) =>
            run(new(open, program, with, q => Ask(q, cancel)), mod, new StageProgress<LodProgress>(progress, at => (TextOf(at), at.Share)), log, cancel),
        batch);

    // the run waits off the UI thread for what the user answers on it
    private string? Ask(LodQuestion question, CancellationToken cancel) =>
        Observable.Start(async () => await questions.Message.Handle(question).ConfigureAwait(true), RxSchedulers.MainThreadScheduler).SelectMany(a => a).ToTask(cancel).GetAwaiter().GetResult();

    /// <summary>What a run is made with.</summary>
    /// <param name="Open">The project.</param>
    /// <param name="Program">The program.</param>
    /// <param name="Setup">The folder it runs in, and what runs it.</param>
    /// <param name="Ask">Asks the user about a message.</param>
    internal sealed record With(ProjectSession Open, TProgram Program, LodSetup Setup, Func<LodQuestion, string?> Ask);
}
