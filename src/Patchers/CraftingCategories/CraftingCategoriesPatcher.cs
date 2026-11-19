// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.CraftingCategories;

/// <summary>CraftingCategories: previews the crafting menu section and category the installed rules give an item.</summary>
public sealed class CraftingCategoriesPatcher() : GamePatcher("craftingcategories", "CraftingCategories", GameCategory.Skyrim)
{
    private static readonly ModKey SkyUI = ModKey.FromFileName("SkyUI_SE.esp");

    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log)
    {
        var missing = Openings.Missing(("SkyUI", modlist.IsActive(SkyUI)), ("Crafting Categories", modlist.FileExists("SKSE/Plugins/CraftingCategories.dll")));
        if (missing.Count > 0)
        {
            return Openings.Needs(missing);
        }
        var (manager, problems) = CategoryFiles.Load(modlist);
        return PatcherOpening.Opened(new PatcherSession([], previews: [new CraftingPreview(modlist, manager, problems)]));
    }
}
