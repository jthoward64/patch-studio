// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.BodySlide;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.PgPatcher;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Tools;

namespace PatchStudio.ViewModels.PgPatcher;

/// <summary>Adds PGPatcher layers to a project, changes how they patch, and runs PGPatcher for them.</summary>
/// <param name="session">The open project; null while it opens.</param>
/// <param name="change">Runs a change to the project.</param>
/// <param name="builds">Runs it into the project's mod.</param>
/// <param name="questions">What it asks the user.</param>
/// <param name="setup">What it runs with.</param>
/// <param name="outfitsCache">Where runs that build outfits have their folders.</param>
internal sealed class PgPatcherRunner(
    Func<ProjectSession?> session,
    Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change,
    LayerBuilds builds,
    PgPatcherQuestions questions,
    Func<PgPatcherSetup> setup,
    Func<string> outfitsCache) : ILayerBuilder
{
    bool ILayerBuilder.Unattended => true;

    bool ILayerBuilder.Builds(RulesLayer layer) => layer.Settings is MeshPatching;

    Task ILayerBuilder.BuildAsync(RulesLayer layer, CancellationToken batch) => BuildAsync(layer.Id, fresh: false, batch);

    /// <summary>Whether PGPatcher patches the project's game.</summary>
    public static bool Patches(ProjectSession open) => open.Records.Data.Source.Release is GameRelease.SkyrimSE or GameRelease.SkyrimSEGog;

    /// <summary>Asks how to patch, then adds a layer for it.</summary>
    /// <returns>The new layer's ID when the user asked for it to be built as well; null otherwise.</returns>
    public async Task<string?> AddAsync()
    {
        var saving = new SaveChoice(adding: true);
        if (await ChosenAsync(MeshPatching.Default, saving).ConfigureAwait(true) is not { } patching)
        {
            return null;
        }
        string? added = null;
        await change((s, p) => s.AddLayer(id => new RulesLayer(added = id, "PGPatcher", EspWriter.Id) { Settings = patching }, p)).ConfigureAwait(true);
        return saving.Build ? added : null;
    }

    /// <summary>Asks again how a layer patches.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="highlight">The anchor key of the setting to focus.</param>
    public async Task ChooseAsync(string layer, string? highlight = null)
    {
        if (session()?.Project.Layers.FirstOrDefault(l => l.Id == layer)?.Settings is MeshPatching before && await ChosenAsync(before, new SaveChoice(adding: false, highlight)).ConfigureAwait(true) is { } patching && patching != before)
        {
            await change((s, p) => s.Edit(project => LayerOperations.Choose(project, layer, patching), p)).ConfigureAwait(true);
        }
    }

    /// <summary>Runs PGPatcher for a layer, and puts what it gives into the layer and the project's mod.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="fresh">Whether to start from nothing, also when the last run could be updated.</param>
    /// <param name="batch">Stops the run of builds it is part of.</param>
    public async Task BuildAsync(string layer, bool fresh, CancellationToken batch = default)
    {
        var (with, outfits) = (setup(), outfitsCache());
        await builds.RunAsync(
            layer,
            (open, mod, progress, log, cancel) =>
            {
                var outcome = new MeshPatcher(open, with.Program, new OutfitBuilder(open, outfits), with.Cache)
                    .Run(layer, mod, fresh, new Stages(progress), log, cancel);
                string[] lines = [.. outcome.LeftOut.Select(m => Formats.Format(Formats.PgPatcherLeftOut, m)), .. outcome.Errors];
                return new LayerMade(outcome.Step, lines.Length == 0 ? null : new(Strings.ToolNoticeTitle, Formats.Format(Formats.PgPatcherNoticeIntro, outcome.Files), lines));
            },
            failed => failed switch
            {
                PatchFailedException patching => PgPatcherText.Of(patching),
                BuildFailedException building => BodySlideText.Of(building),
                _ => null,
            },
            batch).ConfigureAwait(true);
    }

    /// <summary>How each enabled PGPatcher layer stands, by ID.</summary>
    /// <remarks>Reads the files it built; not for the UI thread.</remarks>
    public static IReadOnlyDictionary<string, LayerBuild> States(ProjectSession open)
    {
        List<RulesLayer> layers = [.. open.Project.Enabled(open.LayerOrder).Where(l => l.Settings is MeshPatching)];
        return layers.ToDictionary(l => l.Id, l => StateOf(open, l, PatchStatus.Of(open, l)), StringComparer.Ordinal);
    }

    private static LayerBuild StateOf(ProjectSession open, RulesLayer layer, PatchStatus status) => LayerBuild.Of(
        status.Built ? Formats.Format(Formats.PgPatcherDetail, layer.Run!.Ran.LocalDateTime, status.Files, open.ContentOf(layer.Id).Records.Count) : null,
        [
            (!status.Built, Strings.LayerNotBuilt, null),
            (status.Settings, Strings.ToolOutOfDate, Strings.PgPatcherSettingsChanged),
            (status.Outfits, Strings.ToolOutOfDate, Strings.PgPatcherOutfitsChanged),
            (status.Broken, Strings.ToolOutOfDate, Strings.ToolBroken),
            (status.Edited is not null, Strings.ToolEdited, status.Edited is { } path ? ProblemText.Of(new BuiltFileEdited(path)) : null),
            (status.Hidden, Strings.PgPatcherHidden, Strings.PgPatcherHiddenReason),
        ]);

    private async Task<MeshPatching?> ChosenAsync(MeshPatching before, SaveChoice saving)
    {
        if (session() is not { } open)
        {
            return null;
        }
        var asked = new PgPatcherViewModel(open.Records.Data.Source.Mods.Select(m => m.Name), before) { Saving = saving };
        return await questions.Settings.Handle(asked).ConfigureAwait(true) ? asked.Patching : null;
    }

    private sealed class Stages(IProgress<(string, double?)> progress) : IProgress<(PatchStage Stage, double? Share)>
    {
        public void Report((PatchStage Stage, double? Share) value) => progress.Report((PgPatcherText.Of(value.Stage), value.Share));
    }
}
