// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.GameSetup.ModManagers.Amethyst.Routing;

namespace PatchStudio.Core.GameSetup.ModManagers.Amethyst;

/// <summary>Where Amethyst deploys one mod's files.</summary>
internal sealed class AmethystModMap(AmethystModFiles files, AmethystRouting routing) : IDataPathMap
{
    private const string DataPrefix = "data/";

    public bool FollowsLinks => false;

    public bool EntersDirectory(string layerPath) => !AmethystScan.SkipsFolder(DataPath.FileName(layerPath));

    public string? ToDataPath(string layerPath)
    {
        if (AmethystScan.SkipsFile(DataPath.FileName(layerPath))
            || files.Excluded.Contains(layerPath)
            || files.Root.Contains(layerPath)
            || ManagerFiles.Contains(layerPath))
        {
            return null;
        }
        if (routing.Route(layerPath) is { Claimed: true } routed)
        {
            return routed.Destination is { } destination && destination.StartsWith(DataPrefix, StringComparison.OrdinalIgnoreCase)
                ? destination[DataPrefix.Length..]
                : null;
        }
        return DataPath.TopFolder(layerPath) is { } top && files.StripPrefixes.Contains(top) ? layerPath[(top.Length + 1)..] : layerPath;
    }
}
