// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyUI;

/// <summary>SkyUI: previews how its inventory shows armor and weapons.</summary>
public sealed class SkyUIPatcher : IPatcher
{
    private static readonly ModKey Plugin = ModKey.FromFileName("SkyUI_SE.esp");

    public PatcherManifest Manifest { get; } = new("skyui", "SkyUI", new Version(1, 0), HostContract.Version);

    public PatcherOpening Open(IModlistContext modlist, ILogger log) =>
        modlist.Release.ToCategory() != GameCategory.Skyrim ? Openings.OnlyFor(GameCategory.Skyrim)
        : modlist.IsActive(Plugin) ? PatcherOpening.Opened(new PatcherSession([], previews: [new InventoryPreview()]))
        : Openings.Needs("SkyUI");
}
