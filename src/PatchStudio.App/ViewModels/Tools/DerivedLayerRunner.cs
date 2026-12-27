// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Core.Records.Regressions;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Tools;

/// <summary>Adds derived layers and builds them; they write only records, so need no mod folder.</summary>
/// <param name="session">The open project; null until it opens.</param>
/// <param name="change">Runs a change to the project as the project view does.</param>
/// <param name="builds">Runs a build into the layer.</param>
/// <param name="pick">Asks which fields a Restored Fields layer gives back: true to use them.</param>
internal sealed class DerivedLayerRunner(
    Func<ProjectSession?> session,
    Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change,
    LayerBuilds builds,
    Interaction<RestoredFields.RestoredFieldsViewModel, bool> pick) : ILayerBuilder
{
    bool ILayerBuilder.Unattended => true;

    bool ILayerBuilder.Builds(RulesLayer layer) => layer.Settings is DerivedSettings;

    Task<bool> ILayerBuilder.BuildAsync(RulesLayer layer, CancellationToken batch) => BuildAsync(layer.Id, batch);

    /// <summary>Adds a layer of the kind, which becomes the active one; for Restored Fields, once the user picks its fields.</summary>
    /// <returns>The new layer's ID when it is to be built; null otherwise.</returns>
    public async Task<string?> AddAsync(DerivedLayer kind)
    {
        var picks = FieldPicks.Default;
        var build = true;
        if (kind == DerivedLayer.RestoredFields)
        {
            var saving = new SaveChoice(adding: true);
            if (await PickedAsync(picks, saving).ConfigureAwait(true) is not { } picked)
            {
                return null;
            }
            (picks, build) = (picked, saving.Build);
        }
        string? added = null;
        await change((s, p) => s.AddLayer(id => new RulesLayer(added = id, DerivedLayerTexts.For(kind).Name, EspWriter.Id) { Settings = new DerivedSettings(kind) { Picks = picks } }, p)).ConfigureAwait(true);
        return build ? added : null;
    }

    /// <summary>Asks again which fields a Restored Fields layer gives back.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="highlight">The anchor key of the setting to focus.</param>
    public async Task ChooseAsync(string layer, string? highlight = null)
    {
        if (session()?.Project.Layers.FirstOrDefault(l => l.Id == layer) is { Settings: DerivedSettings { Kind: DerivedLayer.RestoredFields } held }
            && await PickedAsync(held.Picks, new SaveChoice(adding: false, highlight)).ConfigureAwait(true) is { } picks && !picks.Equals(held.Picks))
        {
            await change((s, p) => s.Edit(project => LayerOperations.Choose(project, layer, held with { Picks = picks }), p)).ConfigureAwait(true);
        }
    }

    /// <summary>Builds a derived layer again from the load order.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="batch">Stops the run of builds it is part of.</param>
    /// <returns>As <see cref="ILayerBuilder.BuildAsync"/>.</returns>
    public Task<bool> BuildAsync(string layer, CancellationToken batch = default) => builds.RunAsync(
        layer,
        (open, progress, _, _) =>
        {
            var held = open.Project.Layers.First(l => l.Id == layer);
            progress.Report((DerivedLayerTexts.For(((DerivedSettings)held.Settings!).Kind).Building, null));
            return new LayerMade(DerivedBuilds.Run(open, held).Step);
        },
        RunFailureText.Of,
        batch);

    private async Task<FieldPicks?> PickedAsync(FieldPicks picks, SaveChoice saving)
    {
        if (session() is not { } open)
        {
            return null;
        }
        var data = open.Records.Data;
        var asked = await Task.Run(() => new RestoredFields.RestoredFieldsViewModel(RestoreCandidate.Of(data), picks) { Saving = saving }).ConfigureAwait(true);
        return await pick.Handle(asked).ConfigureAwait(true) ? asked.Picks : null;
    }

    /// <summary>How each enabled derived layer stands, by ID.</summary>
    public static IReadOnlyDictionary<string, LayerBuild> States(ProjectSession open) =>
        open.Project.Enabled(open.LayerOrder).Where(l => l.Settings is DerivedSettings).ToDictionary(
            l => l.Id,
            l => LayerBuild.Of(
                l.Run is { } run ? Formats.Format(DerivedLayerTexts.For(((DerivedSettings)l.Settings!).Kind).Detail, run.Ran.LocalDateTime, l.Rules.Count) : null,
                [(l.Run is null, Strings.LayerNotBuilt, null)]),
            StringComparer.Ordinal);
}
