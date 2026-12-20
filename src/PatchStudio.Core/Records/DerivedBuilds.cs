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
    /// <param name="layer">Which kind of layer.</param>
    /// <param name="name">The layer's name.</param>
    /// <returns>What the layer is to take, and how many records it holds.</returns>
    public static (GeneratedStep Step, int Records) Run(ProjectSession session, DerivedLayer layer, string name) => layer switch
    {
        DerivedLayer.MergedLists => ListMergeBuild.Run(session, name),
        DerivedLayer.RestoredFields => RestoreBuild.Run(session, name),
        _ => throw new ArgumentOutOfRangeException(nameof(layer), layer, null),
    };
}
