// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.DynDolod;
using PatchStudio.Tools;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>What DynDOLOD and xLODGen run with; for tests to give their own.</summary>
/// <param name="Applications">The folders mod managers install programs in.</param>
internal sealed record LodSetup(IReadOnlyList<string> Applications)
{
    /// <summary>Finds DynDOLOD, and keeps the one the user chose.</summary>
    public LodPrograms Programs { get; init; } = LodPrograms.Installed;

    /// <summary>Finds xLODGen, and keeps the one the user chose.</summary>
    public LodPrograms Terrain { get; init; } = LodPrograms.Installed;

    /// <summary>Finds FasterNGIO, and keeps the one the user chose.</summary>
    public LodPrograms Grass { get; init; } = LodPrograms.Installed;

    /// <summary>Where what its runs keep is.</summary>
    public string Cache { get; init; } = Path.Combine(Core.Caching.CacheFolder.Root, "dyndolod");

    /// <summary>Where FasterNGIO runs.</summary>
    public string GrassCache { get; init; } = Path.Combine(Core.Caching.CacheFolder.Root, "fasterngio");

    /// <summary>Where EasyLODF4 runs.</summary>
    public string EasyLodF4Cache { get; init; } = Path.Combine(Core.Caching.CacheFolder.Root, "easylodf4");

    /// <summary>Where lodlite runs.</summary>
    public string LodliteCache { get; init; } = Path.Combine(Core.Caching.CacheFolder.Root, "lodlite");

    /// <summary>What runs Windows programs, keeping its files in the folder it is given.</summary>
    public Func<string, IWindowsHost> Host { get; init; } = WindowsHosts.For;

    public LodProgram? Find() => Programs.Find(Applications, "DynDOLOD", LodProgram.FileName) is { } path ? new(path) : null;

    public TerrainProgram? FindTerrain() => Terrain.Find(Applications, "xLODGen", TerrainProgram.FileName) is { } path ? new(path) : null;

    public GrassProgram? FindGrass() => Grass.Find(Applications, "FasterNGIO", GrassProgram.FileName) is { } path ? new(path) : null;
}
