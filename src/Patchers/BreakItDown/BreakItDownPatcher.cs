// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.BreakItDown;

/// <summary>Break It Down: recipes breaking items made at the forge back down into their materials.</summary>
public sealed class BreakItDownPatcher() : GamePatcher("breakitdown", "Break It Down", GameCategory.Skyrim)
{
    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log) =>
        PatcherOpening.Opened(new PatcherSession([], recipes: [new BreakDownRecipe(modlist)]));
}
