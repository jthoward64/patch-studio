// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Fis;

/// <summary>FIS (FallUI Item Sorter): its tags as Traits that put <c>[Tag]</c>, or two of them, before an item's name.</summary>
public sealed class FisPatcher : IPatcher
{
    public PatcherManifest Manifest { get; } = new("fis", "FallUI Item Sorter (FIS)", new Version(1, 0), HostContract.Version);

    public IPatcherSession? Open(IModlistContext modlist, ILogger log) =>
        modlist.Release.ToCategory() == GameCategory.Fallout4 && FisConfig.Load(modlist) is { } config ? new FisSession(config) : null;
}
