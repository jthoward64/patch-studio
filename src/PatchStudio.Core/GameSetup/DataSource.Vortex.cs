// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;

namespace PatchStudio.Core.GameSetup;

public sealed partial record DataSource
{
    private const string VortexManifestPattern = "vortex.deployment*.json";

    /// <summary>The data folder as Vortex last deployed it, from its deployment manifests.</summary>
    /// <param name="gameDirectory">The game's install folder.</param>
    /// <param name="pluginsFile">The <c>plugins.txt</c> giving the load order.</param>
    /// <param name="winePrefix">Prefix Vortex runs in, to resolve the Windows paths its manifests record.</param>
    public static DataSource FromVortex(string gameDirectory, string pluginsFile, string? winePrefix = null)
    {
        var data = Path.Combine(gameDirectory, "Data");
        var manifests = new List<(string File, bool InData)>();
        foreach (var (directory, inData) in new[] { (data, true), (gameDirectory, false) })
        {
            if (Directory.Exists(directory))
            {
                manifests.AddRange(Directory.EnumerateFiles(directory, VortexManifestPattern).Select(f => (f, inData)));
            }
        }

        var deployed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var sources = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        var stagingRoots = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (file, inData) in manifests.OrderBy(m => m.File, StringComparer.Ordinal))
        {
            using var document = JsonDocument.Parse(File.ReadAllText(file));
            var root = document.RootElement;
            var staging = WindowsPaths.ToHost(root.GetProperty("stagingPath").GetString()!, winePrefix);
            stagingRoots.Add(staging);
            foreach (var entry in root.GetProperty("files").EnumerateArray())
            {
                var layerPath = Normalize(entry.GetProperty("relPath").GetString()!);
                var target = entry.TryGetProperty("target", out var t) && t.GetString() is { Length: > 0 } sub ? Normalize(sub) + "/" : "";
                var deployedPath = target + layerPath;
                var dataPath = inData ? deployedPath
                    : deployedPath.StartsWith("Data/", StringComparison.OrdinalIgnoreCase) ? deployedPath[5..]
                    : null;
                if (dataPath is null)
                {
                    continue;
                }
                var modRoot = Path.Combine(staging, entry.GetProperty("source").GetString()!);
                if (!sources.TryGetValue(modRoot, out var files))
                {
                    sources[modRoot] = files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                }
                files[layerPath] = dataPath;
                deployed.Add(dataPath);
            }
        }

        var layers = new List<DataLayer> { GameLayer(gameDirectory, new VortexGameMap(deployed)) };
        layers.AddRange(sources.OrderBy(s => s.Key, StringComparer.Ordinal).Select(s =>
            new DataLayer(DataLayerKind.Mod, s.Key, new ModMetadata(Path.GetFileName(s.Key)), new VortexModMap(s.Value))));
        return new DataSource(layers, pluginsFile, [.. stagingRoots.SelectMany(Spellings)]);
    }

    private static string Normalize(string path) => path.Replace('\\', '/').Trim('/');

    private sealed class VortexModMap(Dictionary<string, string> files) : IDataPathMap
    {
        public string? ToDataPath(string layerPath) => files.GetValueOrDefault(layerPath);
    }

    /// <summary>The real data folder without what Vortex deployed into it or keeps there for itself.</summary>
    private sealed class VortexGameMap(HashSet<string> deployed) : IDataPathMap
    {
        public string? ToDataPath(string layerPath)
        {
            var name = layerPath[(layerPath.LastIndexOf('/') + 1)..];
            var vortexFile = name.Equals("__folder_managed_by_vortex", StringComparison.OrdinalIgnoreCase)
                || name.Equals(".__folder_managed_by_vortex", StringComparison.OrdinalIgnoreCase)
                || name.EndsWith(".vortex_backup", StringComparison.OrdinalIgnoreCase)
                || (layerPath == name && name.StartsWith("vortex.deployment", StringComparison.OrdinalIgnoreCase)
                    && name.EndsWith(".json", StringComparison.OrdinalIgnoreCase));
            return vortexFile || deployed.Contains(layerPath) ? null : layerPath;
        }
    }
}
