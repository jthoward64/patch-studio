// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Pandora;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Tools;

namespace PatchStudio.ViewModels.Pandora;

/// <summary>Adds Pandora layers, sets the patches they apply, and runs them.</summary>
/// <param name="session">The open project; null until it opens.</param>
/// <param name="change">Runs a change to the project as the project view does.</param>
/// <param name="builds">Runs it into the project's mod.</param>
/// <param name="settings">Asks which patches to apply: true to use them.</param>
/// <param name="cache">Where runs' folders are made.</param>
internal sealed class PandoraRunner(
    Func<ProjectSession?> session,
    Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change,
    LayerBuilds builds,
    Interaction<PandoraViewModel, bool> settings,
    Func<string> cache) : ILayerBuilder
{
    bool ILayerBuilder.Unattended => true;

    bool ILayerBuilder.Builds(RulesLayer layer) => layer.Settings is BehaviorPatching;

    Task ILayerBuilder.BuildAsync(RulesLayer layer, CancellationToken batch) => BuildAsync(layer.Id, batch);

    /// <summary>Whether Pandora takes the project's game.</summary>
    public static bool Patches(ProjectSession open) => open.Records.Data.Source.Release is GameRelease.SkyrimSE or GameRelease.SkyrimSEGog;

    /// <summary>Asks which patches to apply, starting from what the modlist's author does, then adds a layer for them.</summary>
    /// <returns>The new layer's ID when the user asked for it to be built as well; null otherwise.</returns>
    public async Task<string?> AddAsync()
    {
        var saving = new SaveChoice(adding: true);
        if (await ChosenAsync(null, saving).ConfigureAwait(true) is not { } patching)
        {
            return null;
        }
        string? added = null;
        await change((s, p) => s.AddLayer(id => new RulesLayer(added = id, "Pandora", EspWriter.Id) { Settings = patching }, p)).ConfigureAwait(true);
        return saving.Build ? added : null;
    }

    /// <summary>Asks again which patches a layer applies.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="highlight">The anchor key of the setting to focus.</param>
    public async Task ChooseAsync(string layer, string? highlight = null)
    {
        if (session()?.Project.Layers.FirstOrDefault(l => l.Id == layer)?.Settings is BehaviorPatching before && await ChosenAsync(before, new SaveChoice(adding: false, highlight)).ConfigureAwait(true) is { } patching && patching != before)
        {
            await change((s, p) => s.Edit(project => LayerOperations.Choose(project, layer, patching), p)).ConfigureAwait(true);
        }
    }

    /// <summary>Runs Pandora for a layer.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="batch">Stops the run of builds it is part of.</param>
    public Task BuildAsync(string layer, CancellationToken batch = default) => builds.RunAsync(
        layer,
        (open, mod, progress, log, cancel) =>
        {
            progress.Report((Strings.PandoraRunning, null));
            var outcome = new BehaviorPatcher(open, cache()).Run(layer, mod, log, cancel);
            return new LayerMade(outcome.Step, outcome.Errors.Count == 0 ? null : new(Strings.ToolNoticeTitle, Formats.Format(Formats.PandoraNoticeIntro, outcome.Files), outcome.Errors));
        },
        failed => failed is not BehaviorFailedException ? null
            : failed.Message.Length > 0 ? Punctuation.Labeled(Strings.PandoraStopped, failed.Message) : Strings.PandoraStopped,
        batch);

    /// <summary>How each enabled Pandora layer stands, by ID.</summary>
    /// <remarks>Reads the files it built and the modlist's patches; not for the UI thread.</remarks>
    public static IReadOnlyDictionary<string, LayerBuild> States(ProjectSession open)
    {
        List<RulesLayer> layers = [.. open.Project.Enabled(open.LayerOrder).Where(l => l.Settings is BehaviorPatching)];
        var others = layers.Count == 0 ? [] : PandoraOutputs.Enabled(open.Records.Data.Source);
        return layers.ToDictionary(l => l.Id, l => StateOf(l, BehaviorStatus.Of(open, l), others), StringComparer.Ordinal);
    }

    private static LayerBuild StateOf(RulesLayer layer, BehaviorStatus status, IReadOnlyList<string> others) => LayerBuild.Of(
        status.Built is { } built ? Formats.Format(Formats.PandoraDetail, layer.Run!.Ran.LocalDateTime, built.Files) : null,
        [
            (status.Built is null, Strings.LayerNotBuilt, null),
            (status.Changed, Strings.ToolOutOfDate, Strings.PandoraChanged),
            (status.Built?.Broken ?? false, Strings.ToolOutOfDate, Strings.ToolBroken),
            (status.Built?.Edited is not null, Strings.ToolEdited, status.Built?.Edited is { } path ? ProblemText.Of(new BuiltFileEdited(path)) : null),
            (others.Count > 0, Strings.PandoraOtherOutput, others.Count > 0 ? Formats.Format(Formats.PandoraOutputs, Punctuation.List(others)) : null),
        ]);

    private async Task<BehaviorPatching?> ChosenAsync(BehaviorPatching? before, SaveChoice saving)
    {
        if (session() is not { } open)
        {
            return null;
        }
        var data = open.Records.Data;
        var asked = await Task.Run(() =>
        {
            var patches = BehaviorPatches.Of(data);
            var theirs = PandoraOutputs.Choose(data.Source, patches);
            return new PandoraViewModel(patches, before ?? theirs?.Patching ?? BehaviorPatching.Default, theirs, PandoraOutputs.Enabled(data.Source)) { Saving = saving };
        }).ConfigureAwait(true);
        return await settings.Handle(asked).ConfigureAwait(true) ? asked.Patching : null;
    }
}
