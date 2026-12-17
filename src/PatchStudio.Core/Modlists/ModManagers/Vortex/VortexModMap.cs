// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.ModManagers.Vortex;

/// <summary>A staging folder's files that Vortex deployed, at the paths it deployed them to.</summary>
/// <param name="deployed">The deployed files by their path in the staging folder, in any case.</param>
internal sealed class VortexModMap(IReadOnlyDictionary<string, VortexManifestEntry> deployed) : IDataPathMap
{
    public string? ToDataPath(string layerPath) => deployed.GetValueOrDefault(layerPath)?.DataPath;

    // a path cased as the manifest has it is the one deployed, whatever else differs from it only in case
    public IEnumerable<(string LayerPath, string DataPath)> Place(IReadOnlyList<string> layerPaths) =>
        layerPaths.Order(StringComparer.Ordinal)
            .Select(path => (Path: path, Entry: deployed.GetValueOrDefault(path)))
            .Where(f => f.Entry is not null)
            .OrderBy(f => f.Path == f.Entry!.LayerPath)
            .Select(f => (f.Path, f.Entry!.DataPath));
}
