// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Wheeler;

/// <summary>Wheeler: previews which custom icon its wheel draws for an item.</summary>
public sealed class WheelerPatcher : IPatcher
{
    public PatcherManifest Manifest { get; } = new("wheeler", "Wheeler", new Version(1, 0), HostContract.Version);

    public PatcherOpening Open(IModlistContext modlist, ILogger log) =>
        modlist.Release.ToCategory() != GameCategory.Skyrim ? Openings.OnlyFor(GameCategory.Skyrim)
        : modlist.FileExists("SKSE/Plugins/wheeler.dll") ? PatcherOpening.Opened(new PatcherSession([], previews: [new WheelerPreview(CustomIcons.Load(modlist))]))
        : Openings.Needs("Wheeler");
}
