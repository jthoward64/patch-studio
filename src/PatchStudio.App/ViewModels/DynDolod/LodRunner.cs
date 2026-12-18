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
        open.Project.Enabled(open.LayerOrder).Where(l => l.Lod is not null || l.Terrain is not null || l.Grass is not null).ToDictionary(l => l.Id, l => StateOf(l, LodStatus.Of(open, l)), StringComparer.Ordinal);

    private static LayerBuild StateOf(RulesLayer layer, LodStatus status) => LayerBuild.Of(
        status.Built is { } built ? Formats.Format(Formats.PandoraDetail, layer.Run!.Ran.LocalDateTime, built.Files) : null,
        [
            (status.Built is null, Strings.LayerNotBuilt, null),
            (status.Settings, Strings.ToolOutOfDate, Strings.PgPatcherSettingsChanged),
            (status.Changed, Strings.ToolOutOfDate, Strings.LodChanged),
            (status.Built?.Broken ?? false, Strings.ToolOutOfDate, layer.Grass is null ? Strings.LodBroken : Strings.GrassBroken),
            (status.Built?.Edited is not null, Strings.ToolEdited, status.Built?.Edited is { } path ? ProblemText.Of(new BuiltFileEdited(path)) : null),
        ]);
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
    Func<PatchStudio.Tools.ToolDownloads> downloads) : ILodRunner
    where TSettings : class
    where TProgram : class
{
    /// <summary>The program's name, which a new layer gets.</summary>
    protected abstract string Name { get; }

    /// <summary>What the window that asks for the program says, the file it wants, and its page.</summary>
    protected abstract (string Title, string File, Uri Page) Wanted { get; }

    /// <summary>The version to download; null when its authors do not let anyone.</summary>
    protected virtual PatchStudio.Tools.ToolDownload? Download => null;

    /// <summary>What comes before what it reported: a title, and how many files it made.</summary>
    protected abstract (string Title, System.Text.CompositeFormat Intro) Notice { get; }

    /// <inheritdoc/>
    public async Task<string?> AddAsync()
    {
        var saving = new SaveChoice(adding: true);
        if (await ChosenAsync(null, null, saving).ConfigureAwait(true) is not { } settings)
        {
            return null;
        }
        string? added = null;
        await change((s, p) => s.AddLayer(id => Set(new RulesLayer(added = id, Name, EspWriter.Id), settings), p)).ConfigureAwait(true);
        return saving.Build ? added : null;
    }

    /// <inheritdoc/>
    public async Task ChooseAsync(string layer, string? highlight = null)
    {
        if (session()?.Project.Layers.FirstOrDefault(l => l.Id == layer) is { } found && Of(found) is { } before && await ChosenAsync(layer, before, new SaveChoice(adding: false, highlight)).ConfigureAwait(true) is { } settings && !settings.Equals(before))
        {
            await change((s, p) => s.Edit(project => Choose(project, layer, settings), p)).ConfigureAwait(true);
        }
    }

    /// <inheritdoc/>
    public Task BuildAsync(string layer, bool fresh, CancellationToken batch) => RunAsync(layer, (run, mod, progress, log, cancel) => Made(Run(run, layer, mod, fresh, progress, log, cancel)), batch);

    /// <inheritdoc/>
    public Task SetUpAsync(string layer) => RunAsync(layer, (run, mod, progress, log, cancel) =>
    {
        var (settings, outcome) = SetUp(run, layer, mod, progress, log, cancel);
        return (outcome is null ? new LayerMade(null) : Made(outcome)) with { Edit = project => Choose(project, layer, settings) };
    }, CancellationToken.None);

    /// <summary>What a layer sets; null when it is of another kind.</summary>
    protected abstract TSettings? Of(RulesLayer layer);

    protected abstract RulesLayer Set(RulesLayer layer, TSettings settings);

    protected abstract Project Choose(Project project, string layer, TSettings settings);

    protected abstract TProgram? Find(LodSetup setup);

    /// <summary>Keeps the program the user chose.</summary>
    protected abstract TProgram Keep(LodSetup setup, string path);

    /// <summary>Asks the user for settings; null when they do not go on.</summary>
    /// <param name="open">The project.</param>
    /// <param name="program">The program.</param>
    /// <param name="layer">The layer; null for a new one.</param>
    /// <param name="before">What the layer sets so far; null for a new one.</param>
    /// <param name="saving">Told how the window was left.</param>
    protected abstract Task<TSettings?> AskAsync(ProjectSession open, TProgram program, string? layer, TSettings? before, SaveChoice saving);

    protected abstract LodOutcome Run(With with, string layer, string mod, bool fresh, IProgress<LodProgress> progress, ToolLog log, CancellationToken cancel);

    protected abstract (TSettings Settings, LodOutcome? Outcome) SetUp(With with, string layer, string mod, IProgress<LodProgress> progress, ToolLog log, CancellationToken cancel);

    /// <summary>How a run stands.</summary>
    protected virtual string TextOf(LodProgress progress) => LodText.Of(progress);

    /// <summary>Why one gave nothing.</summary>
    protected virtual string TextOf(LodFailedException failed) => LodText.Of(failed);

    private LayerMade Made(LodOutcome outcome)
    {
        NoticeRow[] rows =
        [
            .. outcome.TexturesFrom is { } from ? [new NoticeRow(Formats.Format(Formats.LodTexturesFrom, from.LocalDateTime))] : Array.Empty<NoticeRow>(),
            .. outcome.LeftOut.Select(m => new NoticeRow(Formats.Format(Formats.LodLeftOut, m))),
            .. outcome.Skipped.Select(w => new NoticeRow(Formats.Format(Formats.GrassSkipped, w))),
            .. LodMessageGroups.Of(outcome.Messages).Select(Row),
        ];
        var link = outcome.Summary is { } summary ? new NoticeLink(Strings.LodOpenSummary, new Uri(summary)) : null;
        return new(outcome.Step, rows.Length == 0 && link is null ? null : new(Notice.Title, Formats.Format(Notice.Intro, outcome.Files), rows) { Link = link });
    }

    private static NoticeRow Row(LodMessageGroup group) => group.Page is { } page
        ? new(LodText.Of(group), LodText.Help(group.Kind), page, group.Lines)
        : new(group.Lines[0]);

    private async Task RunAsync(string layer, Func<With, string, IProgress<LodProgress>, ToolLog, CancellationToken, LayerMade> run, CancellationToken batch)
    {
        if (await ProgramAsync().ConfigureAwait(true) is not { } program)
        {
            return;
        }
        var with = setup();
        await builds.RunAsync(
            layer,
            (open, mod, progress, log, cancel) => run(new(open, program, with, q => Ask(q, cancel)), mod, new Stages(progress, TextOf), log, cancel),
            failed => failed is LodFailedException making ? TextOf(making) : null,
            batch).ConfigureAwait(true);
    }

    // the run waits off the UI thread for what the user answers on it
    private string? Ask(LodQuestion question, CancellationToken cancel) =>
        Observable.Start(async () => await questions.Message.Handle(question).ConfigureAwait(true), RxSchedulers.MainThreadScheduler).SelectMany(a => a).ToTask(cancel).GetAwaiter().GetResult();

    private async Task<TSettings?> ChosenAsync(string? layer, TSettings? before, SaveChoice saving) =>
        session() is { } open && await ProgramAsync().ConfigureAwait(true) is { } program ? await AskAsync(open, program, layer, before, saving).ConfigureAwait(true) : null;

    private async Task<TProgram?> ProgramAsync()
    {
        var known = setup();
        if (await Task.Run(() => Find(known)).ConfigureAwait(true) is { } found)
        {
            return found;
        }
        using var asked = new ToolProgramViewModel(Name, Wanted.Title, Wanted.File, Wanted.Page, Download, downloads());
        return await questions.Program.Handle(asked).ConfigureAwait(true) is { } path ? Keep(known, path) : null;
    }

    /// <summary>What a run is made with.</summary>
    /// <param name="Open">The project.</param>
    /// <param name="Program">The program.</param>
    /// <param name="Setup">The folder it runs in, and what runs it.</param>
    /// <param name="Ask">Asks the user about a message.</param>
    internal sealed record With(ProjectSession Open, TProgram Program, LodSetup Setup, Func<LodQuestion, string?> Ask);

    private sealed class Stages(IProgress<(string, double?)> progress, Func<LodProgress, string> text) : IProgress<LodProgress>
    {
        public void Report(LodProgress value) => progress.Report((text(value), value.Share));
    }
}
