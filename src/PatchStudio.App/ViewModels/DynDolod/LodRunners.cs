// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>What runs each kind of layer for far away.</summary>
/// <param name="Detail">Runs TexGen and DynDOLOD.</param>
/// <param name="Terrain">Runs xLODGen.</param>
/// <param name="Grass">Runs FasterNGIO.</param>
internal sealed record LodRunners(ILodRunner Detail, ILodRunner Terrain, ILodRunner Grass)
{
    /// <summary>The one for a layer; null when it is of none of their kinds.</summary>
    public ILodRunner? Of(RulesLayer? layer) => layer switch
    {
        { Lod: not null } => Detail,
        { Terrain: not null } => Terrain,
        { Grass: not null } => Grass,
        _ => null,
    };
}
