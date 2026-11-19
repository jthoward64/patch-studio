// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Fis;

/// <summary>FIS (FallUI Item Sorter): its tags as Traits that put <c>[Tag]</c>, or two of them, before an item's name.</summary>
public sealed class FisPatcher() : GamePatcher("fis", "FallUI Item Sorter (FIS)", GameCategory.Fallout4)
{
    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log) =>
        FisConfig.Load(modlist) is { } config ? PatcherOpening.Opened(new FisSession(config)) : Openings.Needs("FIS (Fallout 4 Item Sorting)");
}
