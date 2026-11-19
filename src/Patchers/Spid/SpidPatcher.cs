// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Spid;

/// <summary>Spell Perk Item Distributor: distributes to NPCs at runtime from <c>_DISTR.ini</c> files.</summary>
public sealed class SpidPatcher : IPatcher
{
    public PatcherManifest Manifest { get; } = new("spid", "Spell Perk Item Distributor", new Version(1, 0), HostContract.Version);

    public PatcherOpening Open(IModlistContext modlist, ILogger log) =>
        modlist.Release.ToCategory() == GameCategory.Skyrim ? PatcherOpening.Opened(new PatcherSession([], writers: [new SpidWriter(modlist)], runtimeLayers: () => [new SpidRuntimeLayer(SpidConfig.Read(modlist), modlist)])) : Openings.OnlyFor(GameCategory.Skyrim);
}
