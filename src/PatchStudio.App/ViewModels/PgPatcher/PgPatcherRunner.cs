// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.BodySlide;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.PgPatcher;
using PatchStudio.Resources;
using PatchStudio.Tools;
using PatchStudio.ViewModels.Tools;

namespace PatchStudio.ViewModels.PgPatcher;

/// <summary>Adds PGPatcher layers to a project, changes how they patch, and runs PGPatcher for them.</summary>
/// <param name="session">The open project; null while it opens.</param>
/// <param name="change">Runs a change to the project.</param>
/// <param name="builds">Runs it into the project's mod.</param>
/// <param name="questions">What it asks the user.</param>
/// <param name="setup">What it runs with.</param>
/// <param name="outfitsCache">Where runs that build outfits have their folders.</param>
/// <param name="downloads">Downloads PGPatcher.</param>
internal sealed class PgPatcherRunner(
    Func<ProjectSession?> session,
    Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change,
    LayerBuilds builds,
    PgPatcherQuestions questions,
    Func<PgPatcherSetup> setup,
    Func<string> outfitsCache,
    Func<ToolDownloads> downloads) : ILayerBuilder
{
    bool ILayerBuilder.Unattended => true;

    bool ILayerBuilder.Builds(RulesLayer layer) => layer.Patching is not null;

    Task ILayerBuilder.BuildAsync(RulesLayer layer) => BuildAsync(layer.Id, fresh: false);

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
        await change((s, p) => s.AddLayer(id => new RulesLayer(added = id, "PGPatcher", EspWriter.Id) { Patching = patching }, p)).ConfigureAwait(true);
        return saving.Build ? added : null;
    }

    /// <summary>Asks again how a layer patches.</summary>
    public async Task ChooseAsync(string layer)
    {
        if (session()?.Project.Layers.FirstOrDefault(l => l.Id == layer)?.Patching is { } before && await ChosenAsync(before, new SaveChoice(adding: false)).ConfigureAwait(true) is { } patching && patching != before)
        {
            await change((s, p) => s.Edit(project => LayerOperations.Choose(project, layer, patching), p)).ConfigureAwait(true);
        }
    }

    /// <summary>Runs PGPatcher for a layer, and puts what it gives into the layer and the project's mod.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="fresh">Whether to start from nothing, also when the last run could be updated.</param>
    public async Task BuildAsync(string layer, bool fresh)
    {
        if (await ProgramAsync().ConfigureAwait(true) is not { } program)
        {
            return;
        }
        var (with, outfits) = (setup(), outfitsCache());
        await builds.RunAsync(
            layer,
            (open, mod, progress, cancel) =>
            {
                var outcome = new MeshPatcher(open, program, new OutfitBuilder(open, outfits), with.Cache, with.Host)
                    .Run(layer, mod, fresh, new Stages(progress), cancel);
                string[] lines = [.. outcome.LeftOut.Select(m => Formats.Format(Formats.PgPatcherLeftOut, m)), .. outcome.Errors];
                return new LayerMade(outcome.Step, lines.Length == 0 ? null : new(Strings.ToolNoticeTitle, Formats.Format(Formats.PgPatcherNoticeIntro, outcome.Files), lines));
            },
            failed => failed switch
            {
                PatchFailedException patching => PgPatcherText.Of(patching),
                BuildFailedException building => BodySlideText.Of(building),
                _ => null,
            }).ConfigureAwait(true);
    }

    /// <summary>How each enabled PGPatcher layer stands, by ID.</summary>
    /// <remarks>Reads the files it built; not for the UI thread.</remarks>
    public static IReadOnlyDictionary<string, LayerBuild> States(ProjectSession open)
    {
        List<RulesLayer> layers = [.. open.Project.Enabled(open.LayerOrder).Where(l => l.Patching is not null)];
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

    private async Task<PgPatcherProgram?> ProgramAsync()
    {
        var known = setup();
        if (await Task.Run(known.Find).ConfigureAwait(true) is { } found)
        {
            return found;
        }
        using var asked = new ToolProgramViewModel(
            "PGPatcher", Strings.PgPatcherPickProgram, PgPatcherProgram.FileName, new("https://github.com/hakasapl/PGPatcher"), ToolDownload.PgPatcher, downloads());
        if (await questions.Program.Handle(asked).ConfigureAwait(true) is not { } path)
        {
            return null;
        }
        known.Programs.Keep(path);
        return new(path);
    }

    private sealed class Stages(IProgress<(string, double?)> progress) : IProgress<(PatchStage Stage, double? Share)>
    {
        public void Report((PatchStage Stage, double? Share) value) => progress.Report((PgPatcherText.Of(value.Stage), value.Share));
    }
}
