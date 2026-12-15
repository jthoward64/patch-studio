// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.CcorCompatibility;

/// <summary>CCOR Compatibility: other mods' recipes tied to Complete Crafting Overhaul Remastered's toggles.</summary>
public sealed class CcorCompatibilityPatcher() : GamePatcher("ccorcompatibility", "CCOR Compatibility", GameCategory.Skyrim)
{
    private static readonly ModKey[] Ccor = [ModKey.FromFileName("Complete Crafting Overhaul_Remastered.esp"), ModKey.FromFileName("CCOResource.esp")];

    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log) =>
        PatcherOpening.Opened(new PatcherSession(
            [], recipes: [new CcorRecipe(modlist, (modlist.GamePlugins ?? Implicits.Get(modlist.Release).Listings.ToHashSet()).Concat(Ccor).ToHashSet())]));
}
