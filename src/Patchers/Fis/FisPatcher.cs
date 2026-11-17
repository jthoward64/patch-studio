// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Fis;

/// <summary>FIS (FallUI Item Sorter): its tags as Traits that put <c>[Tag]</c> before an item's name.</summary>
public sealed class FisPatcher : IPatcher
{
    public PatcherManifest Manifest { get; } = new("fis", "FIS (FallUI Item Sorter)", new Version(1, 0), HostContract.Version);

    public IPatcherSession? Open(IModlistContext modlist)
    {
        if (modlist.Release.ToCategory() != GameCategory.Fallout4 || FisConfig.Load(modlist) is not { } config)
        {
            return null;
        }
        return new PatcherSession([.. config.Tags.All
            .Select(t => new FisTag(t.Keyword, config.Categories.Groups.FirstOrDefault(g => g.Tags.Contains(t.Keyword))?.Name is { } name ? config.Names.Text(name) : null))
            .Select(t => new FisTagTrait(t, config))]);
    }
}
