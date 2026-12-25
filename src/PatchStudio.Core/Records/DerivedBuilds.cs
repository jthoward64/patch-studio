// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records.Merges;
using PatchStudio.Core.Records.Regressions;

namespace PatchStudio.Core.Records;

/// <summary>Builds a derived layer of either kind.</summary>
public static class DerivedBuilds
{
    /// <param name="session">The open project, whose modlist is read without the project's own export.</param>
    /// <param name="layer">The layer, a derived one.</param>
    /// <returns>What the layer is to take, and how many records it holds.</returns>
    public static (GeneratedStep Step, int Records) Run(ProjectSession session, RulesLayer layer)
    {
        ArgumentNullException.ThrowIfNull(layer);
        return layer.Settings switch
        {
            DerivedSettings { Kind: DerivedLayer.MergedLists } => ListMergeBuild.Run(session, layer.Name),
            DerivedSettings { Kind: DerivedLayer.RestoredFields } derived => RestoreBuild.Run(session, layer.Name, derived.Picks),
            _ => throw new ArgumentException($"{layer.Id} is not a derived layer", nameof(layer)),
        };
    }
}
