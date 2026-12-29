// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;
using PatchStudio.Core.Projects;
using PatchStudio.ViewModels.Tools;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>What runs each kind of layer for far away.</summary>
/// <param name="Detail">Runs TexGen and DynDOLOD.</param>
/// <param name="Terrain">Runs xLODGen.</param>
/// <param name="Grass">Runs FasterNGIO.</param>
/// <param name="Distance">Runs EasyLODF4.</param>
/// <param name="Lodlite">Runs lodlite.</param>
internal sealed record LodRunners(ILodRunner Detail, ILodRunner Terrain, ILodRunner Grass, ILodRunner Distance, ILodRunner Lodlite) : ILayerBuilder
{
    bool ILayerBuilder.Unattended => true;

    bool ILayerBuilder.Builds(RulesLayer layer) => Of(layer) is not null;

    Task<bool> ILayerBuilder.BuildAsync(RulesLayer layer, CancellationToken batch) => Of(layer)?.BuildAsync(layer.Id, fresh: false, batch) ?? Task.FromResult(false);

    /// <summary>The one for a layer; null when it is of none of their kinds.</summary>
    public ILodRunner? Of(RulesLayer? layer) => layer switch
    {
        { Settings: LodSettings } => Detail,
        { Settings: TerrainSettings } => Terrain,
        { Settings: GrassSettings } => Grass,
        { Settings: EasyLodF4Settings } => Distance,
        { Settings: LodliteSettings } => Lodlite,
        _ => null,
    };
}
