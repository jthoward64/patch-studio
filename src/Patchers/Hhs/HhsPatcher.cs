// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Contract.Layout;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Hhs;

/// <summary>Fallout 4's High Heels System: how far an armor's meshes raise whoever wears it, from text and JSON files and the meshes themselves.</summary>
public sealed class HhsPatcher() : GamePatcher(HhsFramework.Identity, GameCategory.Fallout4)
{
    public override RuleFilePlaces? RuleFilePlaces { get; } = new([HhsFramework.Folder], [HhsFramework.Folder]);

    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log)
    {
        if (!modlist.FileExists($"F4SE/Plugins/{HhsFramework.Dll}"))
        {
            return Openings.Needs(Manifest.Name);
        }
        var heights = new Lazy<HhsHeights>(() => new HhsHeights(modlist));
        var writer = new HhsWriter(modlist, heights);
        IReadOnlyList<ITrait> traits = [new HeelHeightTrait(modlist)];
        return PatcherOpening.Opened(new PatcherSession(
            traits,
            modlist.MeshShape is { } meshShape ? [new HeelShapeRecipe(meshShape, modlist, heights, writer)] : null,
            writers: [writer],
            runtimeLayers: () => [new HhsRuntimeLayer(modlist, heights.Value)],
            layout: TraitLayouts.ByCategory(traits)));
    }
}
