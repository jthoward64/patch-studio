// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.LipSync;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Tools;

namespace PatchStudio.ViewModels.LipSync;

/// <summary>Adds LipGenerator layers, sets the mods they make lip data for, and runs them.</summary>
/// <param name="session">The open project; null until it opens.</param>
/// <param name="change">Runs a change to the project as the project view does.</param>
/// <param name="builds">Runs it into the project's mod.</param>
/// <param name="working">Told what is being done; null once it is over.</param>
/// <param name="problems">Shows what went wrong.</param>
/// <param name="settings">Asks for which mods: true to use them.</param>
/// <param name="programs">Asks for LipGenerator; null when the user does not go on.</param>
/// <param name="setup">What it runs with.</param>
/// <param name="downloads">As <see cref="ToolProgramViewModel"/> takes it.</param>
internal sealed class LipRunner(
    Func<ProjectSession?> session,
    Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change,
    LayerBuilds builds,
    ProjectWork working,
    Action<string[]> problems,
    Interaction<LipViewModel, bool> settings,
    Interaction<ToolProgramViewModel, string?> programs,
    Func<LipSetup> setup,
    Func<PatchStudio.Tools.ToolDownloads> downloads) : ILayerBuilder
{
    bool ILayerBuilder.Unattended => true;

    bool ILayerBuilder.Builds(RulesLayer layer) => layer.Settings is LipChoices;

    Task ILayerBuilder.BuildAsync(RulesLayer layer, CancellationToken batch) => BuildAsync(layer.Id, batch);

    /// <summary>Whether lip data can be made for the project's game.</summary>
    public static bool Makes(ProjectSession open) => ModlistLips.Makes(open.Records.Data.Source.Release);

    /// <summary>Asks for which mods to make lip data, starting from every one, then adds a layer for them.</summary>
    /// <returns>The new layer's ID when the user asked for it to be built as well; null otherwise.</returns>
    public async Task<string?> AddAsync()
    {
        var saving = new SaveChoice(adding: true);
        if (session() is not { } open || await ProgramAsync(open).ConfigureAwait(true) is null || await ChosenAsync(open, null, saving).ConfigureAwait(true) is not { } choices)
        {
            return null;
        }
        string? added = null;
        await change((s, p) => s.AddLayer(id => new RulesLayer(added = id, ToolCredit.LipGenerator.Name, EspWriter.Id) { Settings = choices }, p)).ConfigureAwait(true);
        return saving.Build ? added : null;
    }

    /// <summary>Asks again for which mods a layer makes lip data.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="highlight">The anchor key of the setting to focus.</param>
    public async Task ChooseAsync(string layer, string? highlight = null)
    {
        if (session() is { } open && open.Project.Layers.FirstOrDefault(l => l.Id == layer)?.Settings is LipChoices before
            && await ChosenAsync(open, before, new SaveChoice(adding: false, highlight)).ConfigureAwait(true) is { } choices && choices != before)
        {
            await change((s, p) => s.Edit(project => LayerOperations.Choose(project, layer, choices), p)).ConfigureAwait(true);
        }
    }

    /// <summary>Makes the lip data a layer is missing.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="batch">Stops the run of builds it is part of.</param>
    public async Task BuildAsync(string layer, CancellationToken batch = default)
    {
        if (session() is not { } asked || await ProgramAsync(asked).ConfigureAwait(true) is not { } program)
        {
            return;
        }
        var with = setup();
        await builds.RunAsync(
            layer,
            (open, mod, progress, _, cancel) =>
            {
                progress.Report((Strings.LipsReading, null));
                return Told(new LipBuilder(open, program, with.Cache, with.Host).Build(layer, mod, new Stages(progress), cancel));
            },
            failed => failed is LipFailedException making ? LipText.Of(making) : null,
            batch).ConfigureAwait(true);
    }

    /// <summary>How each enabled one stands, by ID.</summary>
    /// <remarks>Reads the files it built and the modlist's voice files; not for the UI thread.</remarks>
    public static IReadOnlyDictionary<string, LayerBuild> States(ProjectSession open) => LipStatus.Of(open).ToDictionary(s => s.Key, s => StateOf(s.Value), StringComparer.Ordinal);

    private static LayerBuild StateOf(LipStatus status)
    {
        var made = status.Files - status.Missing - status.Nothing;
        return LayerBuild.Of(
            status.Nothing > 0 ? Formats.Format(Formats.LipsDetailNothing, made, status.Files, status.Nothing) : Formats.Format(Formats.LipsDetail, made, status.Files),
            [
                (status.Missing > 0, status.Missing == status.Files ? Strings.LayerNotBuilt : Strings.BodySlideOutOfDate, Formats.Format(Formats.LipsTodo, status.Missing, status.Files)),
                (status.Gone.Count > 0, Strings.BodySlideOutOfDate, Formats.Format(Formats.LipsGone, status.Gone.Count)),
                (status.Edited.Count > 0, Strings.ToolEdited, status.Edited.Count > 0 ? ProblemText.Of(new BuiltFileEdited(status.Edited[0])) : null),
            ]);
    }

    private static LayerMade Told(LipOutcome outcome)
    {
        string[] lines = [.. outcome.Nothing, .. outcome.Failed, .. outcome.Kept.Select(p => ProblemText.Of(p))];
        return new(null, lines.Length == 0 ? null : new(Strings.LipsFailedTitle, Formats.Format(Formats.LipsFailedIntro, lines.Length, outcome.Made), lines));
    }

    private async Task<LipChoices?> ChosenAsync(ProjectSession open, LipChoices? before, SaveChoice saving)
    {
        var data = open.Records.Data;
        LipViewModel asked;
        using var run = working.Begin();
        working.OnNext(new BusyWork(Strings.LipsReading, null));
        try
        {
            asked = await Task.Run(() => new LipViewModel(ModlistLips.Of(data).Mods, SupportedGames.Name(data.Source.Release), LipStatus.OwnFiles(open), before) { Saving = saving }).ConfigureAwait(true);
        }
        finally
        {
            working.OnNext(null);
        }
        return !run.IsCancellationRequested && await settings.Handle(asked).ConfigureAwait(true) ? asked.Choices : null;
    }

    private async Task<LipProgram?> ProgramAsync(ProjectSession open)
    {
        var known = setup();
        if (await Task.Run(() => known.Find(open.Records.Data.Source)).ConfigureAwait(true) is { } found)
        {
            return found;
        }
        using var asked = new ToolProgramViewModel(LipText.Program, Strings.LipsPickProgram, LipProgram.FileName, ToolCredit.LipGenerator.Page, null, downloads());
        if (await programs.Handle(asked).ConfigureAwait(true) is not { } path)
        {
            return null;
        }
        var chosen = new LipProgram(path);
        if (!chosen.IsWhole)
        {
            problems([Formats.Format(Formats.LipsNotWhole, path)]);
            return null;
        }
        known.Keep(path);
        return chosen;
    }

    private sealed class Stages(IProgress<(string, double?)> progress) : IProgress<(int Done, int Total)>
    {
        public void Report((int Done, int Total) value) => progress.Report((Formats.Format(Formats.LipsBuilding, value.Done, value.Total), (double)value.Done / value.Total));
    }
}
