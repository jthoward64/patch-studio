// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.KeywordPacks;

/// <summary>Keywords that frameworks and resource mods define, offered when those mods are installed.</summary>
public sealed class KeywordPacksPatcher : IPatcher
{
    public PatcherManifest Manifest { get; } = new("packs", "Keyword packs", new Version(1, 0), HostContract.Version);

    public IPatcherSession? Open(IModlistContext modlist)
    {
        var families = modlist.Release.ToCategory() switch
        {
            GameCategory.Skyrim => SkyrimPacks.All,
            GameCategory.Fallout4 => Fallout4Packs.All,
            _ => null,
        };
        return families is null ? null : new PatcherSession(KeywordTraits.Build(modlist, families, _ => true));
    }
}
