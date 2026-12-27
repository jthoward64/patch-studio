// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using PatchStudio.Core.NpcAppearance;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Tools;

namespace PatchStudio.ViewModels.NpcAppearance;

/// <summary>Adds NPC Appearance layers and builds them.</summary>
/// <param name="change">Runs a change to the project as the project view does.</param>
/// <param name="builds">Runs a build into the project's mod.</param>
internal sealed class NpcAppearanceRunner(Func<Func<ProjectSession, IProgress<ChangeProgress>, ReplayResult>, Task> change, LayerBuilds builds) : ILayerBuilder
{
    bool ILayerBuilder.Unattended => true;

    bool ILayerBuilder.Builds(RulesLayer layer) => layer.Settings is NpcFaceChoices;

    Task<bool> ILayerBuilder.BuildAsync(RulesLayer layer, CancellationToken batch) => BuildAsync(layer.Id, batch);

    /// <summary>Adds a layer, which becomes the active one.</summary>
    /// <param name="name">Its name; NPC Appearance when null.</param>
    /// <param name="faces">The faces it chooses; none when null.</param>
    public Task AddAsync(string? name = null, NpcFaceChoices? faces = null) =>
        change((s, p) => s.AddLayer(id => new RulesLayer(id, name ?? Strings.NpcAppearanceName, EspWriter.Id) { Settings = faces ?? NpcFaceChoices.None }, p));

    /// <summary>Builds the faces a layer chose.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="batch">Stops the run of builds it is part of.</param>
    /// <returns>As <see cref="ILayerBuilder.BuildAsync"/>.</returns>
    public Task<bool> BuildAsync(string layer, CancellationToken batch = default) => builds.RunAsync(
        layer,
        (open, mod, progress, _, cancel) =>
        {
            progress.Report((Strings.NpcAppearanceBuilding, null));
            var built = new NpcFaceBuild(open).Run(layer, mod, cancel);
            if (built.Problems.Count == 0)
            {
                return new LayerMade(built.Step);
            }
            var names = FormNames.Of(open, ProblemText.Forms(built.Problems));
            return new LayerMade(built.Step, new(Strings.NpcAppearanceNoticeTitle, Formats.Format(Formats.NpcAppearanceNoticeIntro, built.Files), [.. built.Problems.Select(p => ProblemText.Of(p, names))]));
        },
        RunFailureText.Of,
        batch);

    /// <summary>How each enabled NPC Appearance layer stands, by ID.</summary>
    public static IReadOnlyDictionary<string, LayerBuild> States(ProjectSession open) =>
        open.Project.Enabled(open.LayerOrder).Where(l => l.Settings is NpcFaceChoices).ToDictionary(
            l => l.Id,
            l => LayerBuild.Of(
                l.Run is { } run ? Formats.Format(Formats.NpcAppearanceDetail, run.Ran.LocalDateTime, ((NpcFaceChoices)l.Settings!).Chosen.Count) : null,
                [(l.Run is null, Strings.LayerNotBuilt, null)]),
            StringComparer.Ordinal);
}
