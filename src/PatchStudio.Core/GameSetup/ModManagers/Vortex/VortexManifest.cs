// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;

namespace PatchStudio.Core.GameSetup.ModManagers.Vortex;

/// <summary>A <c>vortex.deployment*.json</c>: what Vortex deployed for one mod type, after resolving conflicts.</summary>
/// <param name="StagingDirectory">Vortex's staging folder, on this host.</param>
/// <param name="Entries">The deployed files that reach the data folder.</param>
internal sealed record VortexManifest(string StagingDirectory, IReadOnlyList<VortexManifestEntry> Entries)
{
    public const string Pattern = "vortex.deployment*.json";

    /// <param name="path">The manifest.</param>
    /// <param name="inData">Whether the mod type deploys into the data folder rather than the game root.</param>
    /// <param name="winePrefix">Prefix Vortex runs in, to resolve the Windows paths the manifest records.</param>
    public static VortexManifest Read(string path, bool inData, string? winePrefix)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;
        var staging = WindowsPaths.ToHost(root.GetProperty("stagingPath").GetString()!, winePrefix);
        var entries = new List<VortexManifestEntry>();
        foreach (var file in root.GetProperty("files").EnumerateArray())
        {
            var layerPath = DataPath.Normalize(file.GetProperty("relPath").GetString()!);
            var target = file.Text("target") is { } sub ? DataPath.Normalize(sub) + "/" : "";
            if (ToDataPath(target + layerPath, inData) is { } dataPath)
            {
                entries.Add(new VortexManifestEntry(Path.Combine(staging, file.GetProperty("source").GetString()!), layerPath, dataPath));
            }
        }
        return new VortexManifest(staging, entries);
    }

    private static string? ToDataPath(string deployedPath, bool inData) =>
        inData ? deployedPath
        : deployedPath.StartsWith("Data/", StringComparison.OrdinalIgnoreCase) ? deployedPath["Data/".Length..]
        : null;
}
