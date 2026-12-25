// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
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
/// <param name="programs">Asks for xVASynth; null when the user does not go on.</param>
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
    Func<PatchStudio.Tools.ToolDownloads> downloads) : ILayerBuilder
{
    private const int Shown = 5;

    bool ILayerBuilder.Unattended => true;

    bool ILayerBuilder.Builds(RulesLayer layer) => layer.Settings is VoiceChoices;

    Task ILayerBuilder.BuildAsync(RulesLayer layer, CancellationToken batch) => BuildAsync(layer.Id, batch);

    /// <summary>Whether voice files can be made for the project's game.</summary>
    public static bool Makes(ProjectSession open) => ModlistVoices.Makes(open.Records.Data.Source.Release);

    /// <summary>Asks for which lines to make voice files, starting from every plugin but the game's own, then adds a layer for them.</summary>
    /// <returns>The new layer's ID when the user asked for it to be built as well; null otherwise.</returns>
    public async Task<string?> AddAsync()
    {
        var saving = new SaveChoice(adding: true);
        if (session() is not { } open || await ProgramAsync(open).ConfigureAwait(true) is not { } program || await ChosenAsync(open, program, null, saving).ConfigureAwait(true) is not { } choices)
        {
            return null;
        }
        string? added = null;
        await change((s, p) => s.AddLayer(id => new RulesLayer(added = id, ToolCredit.XVaSynth.Name, EspWriter.Id) { Settings = choices }, p)).ConfigureAwait(true);
        return saving.Build ? added : null;
    }

    /// <summary>Asks again for which lines a layer makes voice files, and with which voices.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="highlight">The anchor key of the setting to focus.</param>
    public async Task ChooseAsync(string layer, string? highlight = null)
    {
        if (session() is { } open && open.Project.Layers.FirstOrDefault(l => l.Id == layer)?.Settings is VoiceChoices before
            && await ProgramAsync(open).ConfigureAwait(true) is { } program && await ChosenAsync(open, program, before, new SaveChoice(adding: false, highlight)).ConfigureAwait(true) is { } choices && choices != before)
        {
            await change((s, p) => s.Edit(project => LayerOperations.Choose(project, layer, choices), p)).ConfigureAwait(true);
        }
    }

    /// <summary>Makes the voice files a layer is missing.</summary>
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
                progress.Report((Strings.SynthReading, null));
                return Told(new SynthBuilder(open, program, with.Cache, with.Host).Build(layer, mod, new Stages(progress), cancel));
            },
            failed => failed is SynthFailedException making ? SynthText.Of(making) : null,
            batch).ConfigureAwait(true);
    }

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

    private async Task<VoiceChoices?> ChosenAsync(ProjectSession open, SynthProgram program, VoiceChoices? before, SaveChoice saving)
    {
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
        return setup().Find(source)?.Voices(source.Release) ?? [];
    }

    private static string Named(IReadOnlyList<string> names) => Punctuation.List(names.Take(Shown)) + (names.Count > Shown ? "…" : "");

    private async Task<SynthProgram?> ProgramAsync(ProjectSession open)
    {
        var known = setup();
        if (await Task.Run(() => known.Find(open.Records.Data.Source)).ConfigureAwait(true) is { } found)
        {
            return found;
        }
        using var asked = new ToolProgramViewModel(ToolCredit.XVaSynth.Name, Strings.SynthPickProgram, SynthProgram.FileName, ToolCredit.XVaSynth.Page, null, downloads());
        if (await programs.Handle(asked).ConfigureAwait(true) is not { } path)
        {
            return null;
        }
        var chosen = new SynthProgram(path);
        if (!chosen.IsWhole)
        {
            problems([Formats.Format(Formats.SynthNotWhole, path)]);
            return null;
        }
        known.Keep(path);
        return chosen;
    }

    private sealed class Stages(IProgress<(string, double?)> progress) : IProgress<(int Done, int Total)>
    {
        public void Report((int Done, int Total) value) => progress.Report((Formats.Format(Formats.SynthBuilding, value.Done, value.Total), (double)value.Done / value.Total));
    }
}
