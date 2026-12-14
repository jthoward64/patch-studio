// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.ReBalancer;

/// <summary>Re-Balancer: works out weapons' damage and armor's armor rating from rules over their keywords and names.</summary>
public sealed class ReBalancerPatcher() : GamePatcher("rebalancer", "Re-Balancer", GameCategory.Skyrim)
{
    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log) =>
        PatcherOpening.Opened(new PatcherSession([], recipes: [new ReBalanceRecipe(modlist.GamePlugins ?? Implicits.Get(modlist.Release).Listings.ToHashSet())]));
}
