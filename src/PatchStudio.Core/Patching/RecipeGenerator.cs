// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>A Recipe run type, run again on every record it was asked about or the changed ones.</summary>
/// <param name="patchers">The installed patchers, whose run types it looks among.</param>
public sealed class RecipeGenerator(PatcherSessions patchers) : IGenerator
{
    public GeneratorKind Kind => GeneratorKind.Recipes;

    public bool Reruns => true;

    public string? Version(LayerRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        return RecipeRunType.Of(patchers).FirstOrDefault(t => t.Id == run.Generator)?.Version;
    }

    public IReadOnlyList<Superseded> StillActive(LayerRun run, IModlistContext read, GameData data, IReadOnlyList<LayerRun> runs) => [];
}
