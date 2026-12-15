// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.ReEvaluator;

/// <summary>Re-Evaluator: works out the value of items made at the forge from what their materials are worth.</summary>
public sealed class ReEvaluatorPatcher() : GamePatcher("reevaluator", "Re-Evaluator", GameCategory.Skyrim)
{
    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log) =>
        PatcherOpening.Opened(new PatcherSession(
            [], recipes: [new ReEvaluateRecipe(new ForgeRecipes(modlist), modlist.GamePlugins ?? Implicits.Get(modlist.Release).Listings.ToHashSet())]));
}
