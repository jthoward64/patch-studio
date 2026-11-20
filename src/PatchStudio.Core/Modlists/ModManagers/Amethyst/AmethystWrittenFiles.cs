// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.Scanning;

namespace PatchStudio.Core.Modlists.ModManagers.Amethyst;

/// <summary>The files of a deployed data folder Amethyst did not put there: neither links nor hard links, which it deploys, nor its marker.</summary>
/// <remarks>As Amethyst's own restore tells them apart (<c>Utils/deployment/standard.py</c> <c>restore_data_core</c>).</remarks>
internal sealed class AmethystWrittenFiles(string root) : IDataPathMap
{
    public bool FollowsLinks => false;

    public string? ToDataPath(string layerPath) =>
        layerPath == AmethystDeployment.Marker || HardLinks.Count(Path.Combine(root, layerPath)) > 1 ? null : layerPath;
}
