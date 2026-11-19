// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Spid;

/// <summary>Spell Perk Item Distributor: distributes to NPCs at runtime from <c>_DISTR.ini</c> files.</summary>
public sealed class SpidPatcher() : GamePatcher("spid", "Spell Perk Item Distributor", GameCategory.Skyrim)
{
    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log) =>
        PatcherOpening.Opened(new PatcherSession([], writers: [new SpidWriter(modlist)], runtimeLayers: () => [new SpidRuntimeLayer(SpidConfig.Read(modlist), modlist)]));
}
