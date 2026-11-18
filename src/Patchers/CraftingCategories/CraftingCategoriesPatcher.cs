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

    public PatcherOpening Open(IModlistContext modlist, ILogger log)
    {
        if (modlist.Release.ToCategory() != GameCategory.Skyrim)
        {
            return Openings.OnlyFor(GameCategory.Skyrim);
        }
        string[] missing = [.. modlist.IsActive(SkyUI) ? [] : new[] { "SkyUI" }, .. modlist.FileExists("SKSE/Plugins/CraftingCategories.dll") ? [] : new[] { "Crafting Categories" }];
        if (missing.Length > 0)
        {
            return Openings.Needs(missing);
        }
        var (manager, problems) = CategoryFiles.Load(modlist);
        return PatcherOpening.Opened(new PatcherSession([], previews: [new CraftingPreview(modlist, manager, problems)]));
    }
}
