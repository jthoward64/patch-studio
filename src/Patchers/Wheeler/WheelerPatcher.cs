// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Wheeler;

/// <summary>Wheeler: previews which custom icon its wheel draws for an item.</summary>
public sealed class WheelerPatcher() : GamePatcher("wheeler", "Wheeler", GameCategory.Skyrim)
{
    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log) =>
        modlist.FileExists("SKSE/Plugins/wheeler.dll") ? PatcherOpening.Opened(new PatcherSession([], previews: [new WheelerPreview(CustomIcons.Load(modlist))])) : Openings.Needs("Wheeler");
}
