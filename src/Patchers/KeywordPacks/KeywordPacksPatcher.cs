// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.KeywordPacks;

/// <summary>Keywords that frameworks and resource mods define, and Equipment and Crafting Overhaul's entry point, offered when those mods are installed.</summary>
public sealed class KeywordPacksPatcher : IPatcher
{
    public PatcherManifest Manifest { get; } = new("packs", Strings.PatcherName, new Version(1, 0), HostContract.Version);

    public PatcherOpening Open(IModlistContext modlist, ILogger log)
    {
        var families = modlist.Release.ToCategory() switch
        {
            GameCategory.Skyrim => SkyrimPacks.All,
            GameCategory.Fallout4 => Fallout4Packs.All,
            _ => null,
        };
        if (families is null)
        {
            return Openings.OnlyFor(GameCategory.Skyrim, GameCategory.Fallout4);
        }
        IReadOnlyList<ITrait> keywords = KeywordTraits.Build(modlist, families, _ => true);
        if (modlist.Release.ToCategory() != GameCategory.Fallout4)
        {
            return PatcherOpening.Opened(new PatcherSession(keywords, layout: KeywordLayout.Build(keywords)));
        }
        IReadOnlyList<ITrait> all = [.. keywords, .. EcoEntryPoint.For(modlist) is { } eco ? [eco] : Array.Empty<ITrait>(), .. new EcoAmmoFramework(modlist).Conversions()];
        return PatcherOpening.Opened(new PatcherSession(all, layout: KeywordLayout.Build(all)));
    }
}
