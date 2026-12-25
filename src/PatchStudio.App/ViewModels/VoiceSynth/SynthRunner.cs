// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tools;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Tools;
using PatchStudio.VoiceSynth;

namespace PatchStudio.ViewModels.VoiceSynth;

/// <summary>Adds xVASynth layers, sets the lines they make voice files for and the voices, and runs them.</summary>
/// <param name="session">The open project; null until it opens.</param>
/// <param name="change">Runs a change to the project as the project view does.</param>
/// <param name="builds">Runs it into the project's mod.</param>
/// <param name="working">Told what is being done; null once it is over.</param>
/// <param name="problems">Shows what went wrong.</param>
/// <param name="settings">Asks for which lines and voices: true to use them.</param>
/// <param name="programs">Asks for the program; null when the user does not go on.</param>
/// <param name="setup">What it runs with.</param>
/// <param name="downloads">As <see cref="ToolProgramViewModel"/> takes it.</param>
internal sealed class SynthRunner(
    Func<ProjectSession?> session,
    Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change,
    LayerBuilds builds,
    ProjectWork working,
    Action<string[]> problems,
    Interaction<SynthViewModel, bool> settings,
    Interaction<ToolProgramViewModel, string?> programs,
    Func<SynthSetup> setup,
    Func<ToolDownloads> downloads)
    : ToolProgramRunner<VoiceChoices, SynthSetup, SynthProgram>(session, change, builds, programs, setup, downloads)
{
    private const int Shown = 5;

    /// <summary>Whether voice files can be made for the project's game.</summary>
    public static bool Makes(ProjectSession open) => ModlistVoices.Makes(open.Records.Data.Source.Release);

    protected override string Name => ToolCredit.XVaSynth.Name;

    protected override (string Title, string File, Uri Page) Wanted => (Strings.SynthPickProgram, SynthProgram.FileName, ToolCredit.XVaSynth.Page);

    /// <summary>How each enabled one stands, by ID.</summary>
    /// <remarks>Reads the files it built, the modlist's dialogue and the voices installed; not for the UI thread.</remarks>
    public IReadOnlyDictionary<string, LayerBuild> States(ProjectSession open) =>
        SynthStatus.Of(open, open.Project.Layers.Any(l => l.Settings is VoiceChoices) ? Installed(open) : []).ToDictionary(s => s.Key, s => StateOf(s.Value), StringComparer.Ordinal);

    private static LayerBuild StateOf(SynthStatus status)
    {
        var made = status.Files - status.Missing - status.Nothing;
        return LayerBuild.Of(
            status.Nothing > 0 ? Formats.Format(Formats.SynthDetailNothing, made, status.Files, status.Nothing) : Formats.Format(Formats.SynthDetail, made, status.Files),
            [
                (status.Missing > 0, status.Missing == status.Files ? Strings.LayerNotBuilt : Strings.BodySlideOutOfDate, Formats.Format(Formats.LipsTodo, status.Missing, status.Files)),
                (status.Gone.Count > 0, Strings.BodySlideOutOfDate, Formats.Format(Formats.LipsGone, status.Gone.Count)),
                (status.Absent.Count > 0, Strings.SynthVoicesMissing, Formats.Format(Formats.SynthAbsent, Named(status.Absent))),
                (status.Unset.Count > 0, Strings.SynthVoicesMissing, Formats.Format(Formats.SynthUnset, Named(status.Unset))),
                (status.Edited.Count > 0, Strings.ToolEdited, status.Edited.Count > 0 ? ProblemText.Of(new BuiltFileEdited(status.Edited[0])) : null),
            ]);
    }

    private static LayerMade Told(SynthOutcome outcome)
    {
        string[] lines = [.. outcome.Nothing, .. outcome.Kept.Select(p => ProblemText.Of(p))];
        return new(null, lines.Length == 0 ? null : new(Strings.SynthFailedTitle, Formats.Format(Formats.LipsFailedIntro, lines.Length, outcome.Made), lines));
    }

    protected override async Task<VoiceChoices?> AskAsync(ProjectSession open, string? layer, VoiceChoices? before, SaveChoice saving)
    {
        if (await ProgramAsync(open).ConfigureAwait(true) is not { } program)
        {
            return null;
        }
        var release = open.Records.Data.Source.Release;
        SynthViewModel asked;
        using var run = working.Begin();
        working.OnNext(new BusyWork(Strings.SynthReading, null));
        try
        {
            asked = await Task.Run(() => new SynthViewModel(ModlistVoices.Of(open.Records), program.Voices(release), program.VoicesFolder(release), before) { Saving = saving }).ConfigureAwait(true);
        }
        finally
        {
            working.OnNext(null);
        }
        return !run.IsCancellationRequested && await settings.Handle(asked).ConfigureAwait(true) ? asked.Choices : null;
    }

    private IReadOnlyList<SynthVoice> Installed(ProjectSession open)
    {
        var source = open.Records.Data.Source;
        return Setup.Find(source)?.Voices(source.Release) ?? [];
    }

    private static string Named(IReadOnlyList<string> names) => Punctuation.List(names.Take(Shown)) + (names.Count > Shown ? "…" : "");

    protected override SynthProgram? Find(SynthSetup setup, DataSource source) => setup.Find(source);

    protected override SynthProgram? Keep(SynthSetup setup, string path)
    {
        var chosen = new SynthProgram(path);
        if (!chosen.IsWhole)
        {
            problems([Formats.Format(Formats.SynthNotWhole, path)]);
            return null;
        }
        setup.Keep(path);
        return chosen;
    }

    protected override Task BuildAsync(string layer, CancellationToken batch) => RunAsync(
        layer,
        (program, with) => (open, mod, progress, _, cancel) =>
        {
            progress.Report((Strings.SynthReading, null));
            var stages = new StageProgress<(int Done, int Total)>(progress, at => (Formats.Format(Formats.SynthBuilding, at.Done, at.Total), (double)at.Done / at.Total));
            return Told(new SynthBuilder(open, program, with.Cache, with.Host).Build(layer, mod, stages, cancel));
        },
        batch);

    protected override string? Said(Exception failed) => failed is SynthFailedException making ? SynthText.Of(making) : null;
}
