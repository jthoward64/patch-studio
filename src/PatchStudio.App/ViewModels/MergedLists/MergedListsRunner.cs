// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records.Merges;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Tools;

namespace PatchStudio.ViewModels.MergedLists;

/// <summary>Adds Merged Lists layers and builds them.</summary>
/// <param name="change">Runs a change to the project as the project view does.</param>
/// <param name="builds">Runs a build into the layer.</param>
internal sealed class MergedListsRunner(Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change, LayerBuilds builds) : ILayerBuilder
{
    bool ILayerBuilder.Unattended => true;

    bool ILayerBuilder.Builds(RulesLayer layer) => layer.Merging is not null;

    Task ILayerBuilder.BuildAsync(RulesLayer layer, CancellationToken batch) => BuildAsync(layer.Id, batch);

    /// <summary>Adds a layer, which becomes the active one.</summary>
    /// <returns>The new layer's ID, to build.</returns>
    public async Task<string?> AddAsync()
    {
        string? added = null;
        await change((s, p) => s.AddLayer(id => new RulesLayer(added = id, Strings.MergedListsName, EspWriter.Id) { Merging = ListMerging.Default }, p)).ConfigureAwait(true);
        return added;
    }

    /// <summary>Merges the load order's lists into a layer.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="batch">Stops the run of builds it is part of.</param>
    public Task BuildAsync(string layer, CancellationToken batch = default) => builds.RunAsync(
        layer,
        (open, progress, _, _) =>
        {
            progress.Report((Strings.MergedListsBuilding, null));
            var name = open.Project.Layers.First(l => l.Id == layer).Name;
            return new LayerMade(ListMergeBuild.Run(open, name).Step);
        },
        _ => null,
        batch);

    /// <summary>How each enabled Merged Lists layer stands, by ID.</summary>
    public static IReadOnlyDictionary<string, LayerBuild> States(ProjectSession open) =>
        open.Project.Enabled(open.LayerOrder).Where(l => l.Merging is not null).ToDictionary(
            l => l.Id,
            l => LayerBuild.Of(
                l.Run is { } run ? Formats.Format(Formats.MergedListsDetail, run.Ran.LocalDateTime, l.Rules.Count) : null,
                [(l.Run is null, Strings.LayerNotBuilt, null)]),
            StringComparer.Ordinal);
}
