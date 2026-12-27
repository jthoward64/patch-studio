// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.ViewModels.Tools;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Builds a generated layer by running what made it again: its Synthesis patcher or its Recipes.</summary>
/// <param name="session">The open project; null while it opens.</param>
/// <param name="synthesis">Runs Synthesis patchers.</param>
/// <param name="recipes">Runs Recipes.</param>
internal sealed class GeneratedBuilder(Func<ProjectSession?> session, Synthesis.SynthesisRunner synthesis, RecipeRunner recipes) : ILayerBuilder
{
    public bool Unattended => true;

    public bool Builds(RulesLayer layer) => layer.Run is { } run && session() is { } open && open.GeneratorOf(run).Reruns;

    public async Task<bool> BuildAsync(RulesLayer layer, CancellationToken batch)
    {
        await (layer.Run is { } run && session() is { } open && open.GeneratorOf(run).Kind == GeneratorKind.Synthesis ? synthesis.RerunAsync(layer.Id, batch) : recipes.RerunAsync(layer.Id, batch))
            .ConfigureAwait(true);
        return false;
    }
}
