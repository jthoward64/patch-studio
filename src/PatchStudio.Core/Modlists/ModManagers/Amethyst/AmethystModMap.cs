// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.ModManagers.Amethyst.Routing;

namespace PatchStudio.Core.Modlists.ModManagers.Amethyst;

/// <summary>A mod deployed to the data folder, or wherever a routing rule sends a file.</summary>
internal sealed class AmethystModMap(AmethystModFiles files, AmethystRouting routing, AmethystBlacklist blacklist)
    : AmethystMap(files, blacklist, new AmethystPrefixes(DroppedFolders, files.StripPrefixes))
{
    // bethesda_base.py mod_folder_strip_prefixes
    private static readonly string[] DroppedFolders = ["Data", "oblivion"];

    private readonly HashSet<string> _root = files.Root;

    protected override string? Destination(string layerPath, string staged) =>
        _root.Contains(layerPath) ? null
        : routing.Route(staged) is { Claimed: true } routed ? AmethystRootMap.InData(routed.Destination)
        : staged;

    protected override string? GameDestination(string layerPath, string staged) =>
        _root.Contains(layerPath) ? staged
        : routing.Route(staged) is { Claimed: true, Destination: { } routed } && AmethystRootMap.InData(routed) is null ? routed
        : null;
}
