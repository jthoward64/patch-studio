// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.KeywordPacks;

/// <summary>Keywords that frameworks and resource mods define, and Equipment and Crafting Overhaul's entry point, offered when those mods are installed.</summary>
public sealed class KeywordPacksPatcher() : GamePatcher("packs", Strings.PatcherName, GameCategory.Skyrim, GameCategory.Fallout4)
{
    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log)
    {
        var fallout4 = modlist.Release.ToCategory() == GameCategory.Fallout4;
        IReadOnlyList<ITrait> keywords = KeywordTraits.Build(modlist, fallout4 ? Fallout4Packs.All : SkyrimPacks.All, _ => true);
        if (!fallout4)
        {
            return PatcherOpening.Opened(new PatcherSession(keywords, layout: KeywordLayout.Build(keywords, help: PackHelp.Of)));
        }
        IReadOnlyList<ITrait> all = [.. keywords, .. EcoEntryPoint.For(modlist) is { } eco ? [eco] : Array.Empty<ITrait>(), .. new EcoAmmoFramework(modlist).Conversions()];
        return PatcherOpening.Opened(new PatcherSession(all, layout: KeywordLayout.Build(all, help: PackHelp.Of)));
    }
}
