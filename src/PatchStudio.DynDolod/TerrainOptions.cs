// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.DynDolod;

/// <summary>xLODGen's settings file, which is beside <c>plugins.txt</c>.</summary>
public static class TerrainOptions
{
    /// <summary>The number xLODGen has for DXT1.</summary>
    public const string Small = "200";

    /// <summary>The number xLODGen has for BC7, made quickly.</summary>
    public const string Fine = "225";

    private const string FileName = "plugins.sseviewsettings";

    private const string Section = "[SSE LOD Options]";

    // how far below water terrain is kept apart, as a place in xLODGen's list: 550
    private const string Deepest = "22";

    private static readonly (int Level, string Quality, string Water, string Mips)[] PerLevel = [(4, "5", "0", "1"), (8, "8", "1", "0"), (16, "8", "1", "0"), (32, "10", Deepest, "0")];

    /// <summary>The levels it makes, nearest first.</summary>
    public static IReadOnlyList<int> Levels { get; } = [.. PerLevel.Select(l => l.Level)];

    /// <summary>What a layer starts with: what DynDOLOD's manual calls typical for Skyrim, and only terrain.</summary>
    public static IReadOnlyDictionary<string, string> Start { get; } = Started();

    internal static void Write(string folder, TerrainSettings settings)
    {
        var options = new Dictionary<string, string>(Start, StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in settings.Options)
        {
            options[name] = value;
        }
        File.WriteAllLines(Path.Combine(folder, FileName), [Section, .. options.Select(o => $"{o.Key}={o.Value}")]);
    }

    /// <summary>What differs in the file from what a layer starts with; what xLODGen has besides is left out.</summary>
    internal static Dictionary<string, string> Read(string folder)
    {
        var options = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in File.ReadLines(Path.Combine(folder, FileName)))
        {
            if (line.Split('=', 2) is [var name, var value] && Start.TryGetValue(name.Trim(), out var start) && value.Trim() != start)
            {
                options[name.Trim()] = value.Trim();
            }
        }
        return options;
    }

    private static Dictionary<string, string> Started()
    {
        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["TerrainLOD"] = "1",
            ["ObjectsLOD"] = "0",
            ["TreesLOD"] = "0",
            ["Occlusion"] = "0",
            ["HeightMaps"] = "0",
            ["Seasons"] = "0",
            ["Chunk"] = "0",
            ["TerrainBuildMeshes"] = "1",
            ["TerrainBuildDiffuseTextures"] = "1",
            ["TerrainBuildNormalTextures"] = "1",
            ["TerrainProtectCellBorders"] = "1",
            ["TerrainHideQuads"] = "0",
            ["TerrainNormalBakeMaps"] = "1",
            ["TerrainNormalBakeSpecs"] = "0",
            ["TerrainVertexColorMultiplier"] = "1.00",
            ["TerrainDefaultDiffuseSize"] = "16",
            ["TerrainDefaultNormalSize"] = "16",
        };
        foreach (var (level, quality, water, mips) in PerLevel)
        {
            foreach (var (name, value) in new[]
            {
                ("Quality", quality), ("WaterDelta", water), ("MaxVerts", "32767"), ("DiffuseSize", "512"), ("DiffuseComp", Fine), ("DiffuseMipMap", mips), ("Gamma", "1.00"),
                ("Brightness", "0"), ("Contrast", "0"), ("NormalSize", "512"), ("NormalComp", Fine), ("NormalMipMap", "0"), ("NormalRaiseSteepness", "0"),
            })
            {
                options[Of(name, level)] = value;
            }
        }
        return options;
    }

    /// <summary>The name of an option each level has.</summary>
    /// <param name="option">The option, such as <c>Quality</c>.</param>
    /// <param name="level">The level.</param>
    public static string Of(string option, int level) => FormattableString.Invariant($"Terrain{option}LOD{level}");
}
