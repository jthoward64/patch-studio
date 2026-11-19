// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Kid;

/// <summary>Keyword Item Distributor: adds keywords at runtime from <c>_KID.ini</c> files.</summary>
public sealed class KidPatcher : IPatcher
{
    public PatcherManifest Manifest { get; } = new("kid", "Keyword Item Distributor (KID)", new Version(1, 0), HostContract.Version);

    public PatcherOpening Open(IModlistContext modlist, ILogger log) =>
        modlist.Release.ToCategory() == GameCategory.Skyrim
            ? PatcherOpening.Opened(new PatcherSession([], writers: [new KidWriter(modlist)], runtimeLayers: () => [new KidRuntimeLayer(modlist, KidRules.Read(modlist))]))
            : Openings.OnlyFor(GameCategory.Skyrim);
}
