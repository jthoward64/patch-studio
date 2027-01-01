// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;

namespace PatchStudio.Previsibine;

/// <summary>The distance the game asks a previs with, which regions raise for the cells they cover.</summary>
internal static class OcclusionThreshold
{
    // fAccurateOcclusionThreshold:General
    private const float Default = 768;

    public static float Of(ICellGetter cell, FormKey world, ILinkCache links) =>
        (cell.Regions ?? []).Select(r => links.TryResolve<IRegionGetter>(r.FormKey, out var region) && Covers(region, world) ? Distance(region) : 0).Append(Default).Max();

    private static bool Covers(IRegionGetter region, FormKey world) =>
        !region.IsDeleted && region.RegionAreas.Count > 0 && (region.Worldspace.IsNull || region.Worldspace.FormKey == world);

    // an ANAM after an area is Mutagen's Unknown of that area, one after region data its OcclusionAccuracyDist
    private static float Distance(IRegionGetter region) =>
        new IRegionDataGetter?[] { region.Objects, region.Weather, region.Map, region.Land, region.Grasses, region.Sounds }.Select(d => d?.OcclusionAccuracyDist)
            .Prepend(region.RegionAreas.Select(a => a.Unknown).LastOrDefault(u => u is not null) is { } bits ? BitConverter.UInt32BitsToSingle(bits) : null)
            .LastOrDefault(d => d is not null) ?? 0;
}
