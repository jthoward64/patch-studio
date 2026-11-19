// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyUI;

/// <summary>SkyUI: previews how its inventory shows armor and weapons.</summary>
public sealed class SkyUIPatcher() : GamePatcher("skyui", "SkyUI", GameCategory.Skyrim)
{
    private static readonly ModKey Plugin = ModKey.FromFileName("SkyUI_SE.esp");

    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log) =>
        modlist.IsActive(Plugin) ? PatcherOpening.Opened(new PatcherSession([], previews: [new InventoryPreview()])) : Openings.Needs("SkyUI");
}
