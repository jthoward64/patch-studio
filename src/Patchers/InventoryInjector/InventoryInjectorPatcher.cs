// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.InventoryInjector;

/// <summary>InventoryInjector: its installed rules on top of the SkyUI preview, and its keyword rules as Traits.</summary>
public sealed class InventoryInjectorPatcher() : GamePatcher("inventoryinjector", "InventoryInjector", GameCategory.Skyrim)
{
    private static readonly ModKey SkyUI = ModKey.FromFileName("SkyUI_SE.esp");

    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log)
    {
        var missing = Openings.Missing(("SkyUI", modlist.IsActive(SkyUI)), ("Inventory Injector", modlist.FileExists("SKSE/Plugins/InventoryInjector.dll")));
        if (missing.Count > 0 && !modlist.OffersMissing)
        {
            return Openings.Needs(missing);
        }
        // other mods ship the rules, so tagging items for them is worth doing without the framework; there is no menu to preview
        var files = RuleFiles.Load(modlist);
        var traits = RuleTraits.Build(files.Rules, modlist, missing.Count > 0 ? Openings.Listed(missing) : null);
        var layout = RuleTraits.Layout(traits);
        return missing.Count == 0 ? PatcherOpening.Opened(new PatcherSession(traits, previews: [new InjectorPreview(modlist, files)], layout: layout))
            : traits.Count > 0 ? PatcherOpening.Opened(new PatcherSession(traits, layout: layout))
            : Openings.Needs(missing);
    }
}
