// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.InventoryInjector;

/// <summary>InventoryInjector: its installed rules on top of the SkyUI preview, and its keyword rules as Traits.</summary>
public sealed class InventoryInjectorPatcher : IPatcher
{
    private static readonly ModKey SkyUI = ModKey.FromFileName("SkyUI_SE.esp");

    public PatcherManifest Manifest { get; } = new("inventoryinjector", "InventoryInjector", new Version(1, 0), HostContract.Version);

    public IPatcherSession? Open(IModlistContext modlist, ILogger log)
    {
        if (modlist.Release.ToCategory() != GameCategory.Skyrim || !modlist.IsActive(SkyUI) || !modlist.FileExists("SKSE/Plugins/InventoryInjector.dll"))
        {
            return null;
        }
        var files = RuleFiles.Load(modlist);
        return new PatcherSession(RuleTraits.Build(files.Rules, modlist), previews: [new InjectorPreview(modlist, files)]);
    }
}
