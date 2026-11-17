// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.ModManagers.Vortex;

/// <summary>A staging folder's files that Vortex deployed, at the paths it deployed them to.</summary>
/// <param name="deployed">Paths in the staging folder to paths in the data folder.</param>
internal sealed class VortexModMap(IReadOnlyDictionary<string, string> deployed) : IDataPathMap
{
    public string? ToDataPath(string layerPath) => deployed.GetValueOrDefault(layerPath);
}
