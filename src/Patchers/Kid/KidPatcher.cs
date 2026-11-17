// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Kid;

/// <summary>Keyword Item Distributor: adds keywords at runtime from <c>_KID.ini</c> files.</summary>
public sealed class KidPatcher : IPatcher
{
    public PatcherManifest Manifest { get; } = new("kid", "Keyword Item Distributor (KID)", new Version(1, 0), HostContract.Version);

    public IPatcherSession? Open(IModlistContext modlist) =>
        modlist.Release.ToCategory() == GameCategory.Skyrim
            ? new PatcherSession([], writers: [new KidWriter(modlist)], runtimeLayers: [new KidRuntimeLayer(modlist, KidConfig.Read(modlist))])
            : null;
}
