// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.CraftingCategories;

/// <summary>CraftingCategories: previews the crafting menu section and category the installed rules give an item.</summary>
public sealed class CraftingCategoriesPatcher : IPatcher
{
    private static readonly ModKey SkyUI = ModKey.FromFileName("SkyUI_SE.esp");

    public PatcherManifest Manifest { get; } = new("craftingcategories", "CraftingCategories", new Version(1, 0), HostContract.Version);

    public IPatcherSession? Open(IModlistContext modlist, ILogger log)
    {
        if (modlist.Release.ToCategory() != GameCategory.Skyrim || !modlist.IsActive(SkyUI) || !modlist.FileExists("SKSE/Plugins/CraftingCategories.dll"))
        {
            return null;
        }
        var (manager, problems) = CategoryFiles.Load(modlist);
        return new PatcherSession([], previews: [new CraftingPreview(modlist, manager, problems)]);
    }
}
