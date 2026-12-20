// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Tools;

/// <summary>Adds derived layers and builds them; they write only records, so need no mod folder.</summary>
/// <param name="change">Runs a change to the project as the project view does.</param>
/// <param name="builds">Runs a build into the layer.</param>
internal sealed class DerivedLayerRunner(Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change, LayerBuilds builds) : ILayerBuilder
{
    bool ILayerBuilder.Unattended => true;

    bool ILayerBuilder.Builds(RulesLayer layer) => layer.Derived is not null;

    Task ILayerBuilder.BuildAsync(RulesLayer layer, CancellationToken batch) => BuildAsync(layer.Id, batch);

    /// <summary>Adds a layer of the kind, which becomes the active one.</summary>
    /// <returns>The new layer's ID, to build.</returns>
    public async Task<string?> AddAsync(DerivedLayer kind)
    {
        string? added = null;
        await change((s, p) => s.AddLayer(id => new RulesLayer(added = id, DerivedLayerTexts.For(kind).Name, EspWriter.Id) { Derived = kind }, p)).ConfigureAwait(true);
        return added;
    }

    /// <summary>Builds a derived layer again from the load order.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="batch">Stops the run of builds it is part of.</param>
    public Task BuildAsync(string layer, CancellationToken batch = default) => builds.RunAsync(
        layer,
        (open, progress, _, _) =>
        {
            var held = open.Project.Layers.First(l => l.Id == layer);
            var kind = held.Derived!.Value;
            progress.Report((DerivedLayerTexts.For(kind).Building, null));
            return new LayerMade(DerivedBuilds.Run(open, kind, held.Name).Step);
        },
        _ => null,
        batch);

    /// <summary>How each enabled derived layer stands, by ID.</summary>
    public static IReadOnlyDictionary<string, LayerBuild> States(ProjectSession open) =>
        open.Project.Enabled(open.LayerOrder).Where(l => l.Derived is not null).ToDictionary(
            l => l.Id,
            l => LayerBuild.Of(
                l.Run is { } run ? Formats.Format(DerivedLayerTexts.For(l.Derived!.Value).Detail, run.Ran.LocalDateTime, l.Rules.Count) : null,
                [(l.Run is null, Strings.LayerNotBuilt, null)]),
            StringComparer.Ordinal);
}
