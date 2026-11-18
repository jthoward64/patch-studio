// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Bos;

/// <summary>Base Object Swapper: swaps placed references' base objects and changes their transforms at runtime from <c>_SWAP.ini</c> files.</summary>
public sealed class BosPatcher : IPatcher
{
    public PatcherManifest Manifest { get; } = new("bos", "Base Object Swapper", new Version(1, 0), HostContract.Version);

    public IPatcherSession? Open(IModlistContext modlist) =>
        modlist.Release.ToCategory() == GameCategory.Skyrim ? new PatcherSession([], writers: [new BosWriter()], runtimeLayers: [new BosRuntimeLayer(BosConfig.Read(modlist), modlist)]) : null;
}
