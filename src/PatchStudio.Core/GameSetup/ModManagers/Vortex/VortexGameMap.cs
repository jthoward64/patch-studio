// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.ModManagers.Vortex;

/// <summary>The real data folder without what Vortex deployed into it or keeps there for itself.</summary>
/// <param name="deployed">Data paths Vortex deployed.</param>
internal sealed class VortexGameMap(IReadOnlySet<string> deployed) : IDataPathMap
{
    public string? ToDataPath(string layerPath) => VortexFiles.Contains(layerPath) || deployed.Contains(layerPath) ? null : layerPath;
}
