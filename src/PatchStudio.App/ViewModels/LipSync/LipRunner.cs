// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.LipSync;
using PatchStudio.Resources;
using PatchStudio.Tools;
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
/// <param name="programs">Asks for the program; null when the user does not go on.</param>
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
    Func<ToolDownloads> downloads)
    : ToolProgramRunner<LipChoices, LipSetup, LipProgram>(session, change, builds, programs, setup, downloads)
{
    /// <summary>Whether lip data can be made for the project's game.</summary>
    public static bool Makes(ProjectSession open) => ModlistLips.Makes(open.Records.Data.Source.Release);

    protected override string Name => ToolCredit.LipGenerator.Name;

    protected override string ProgramName => LipText.Program;

    protected override (string Title, string File, Uri Page) Wanted => (Strings.LipsPickProgram, LipProgram.FileName, ToolCredit.LipGenerator.Page);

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

    protected override async Task<LipChoices?> AskAsync(ProjectSession open, string? layer, LipChoices? before, SaveChoice saving)
    {
        // the program is not needed to change a layer's mods
        if (layer is null && await ProgramAsync(open).ConfigureAwait(true) is null)
        {
            return null;
        }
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

    protected override LipProgram? Find(LipSetup setup, DataSource source) => setup.Find(source);

    protected override LipProgram? Keep(LipSetup setup, string path)
    {
        var chosen = new LipProgram(path);
        if (!chosen.IsWhole)
        {
            problems([Formats.Format(Formats.LipsNotWhole, path)]);
            return null;
        }
        setup.Keep(path);
        return chosen;
    }

    protected override Task BuildAsync(string layer, CancellationToken batch) => RunAsync(
        layer,
        (program, with) => (open, mod, progress, _, cancel) =>
        {
            progress.Report((Strings.LipsReading, null));
            var stages = new StageProgress<(int Done, int Total)>(progress, at => (Formats.Format(Formats.LipsBuilding, at.Done, at.Total), (double)at.Done / at.Total));
            return Told(new LipBuilder(open, program, with.Cache, with.Host).Build(layer, mod, stages, cancel));
        },
        batch);

    protected override string? Said(Exception failed) => failed is LipFailedException making ? LipText.Of(making) : null;
}
