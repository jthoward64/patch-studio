// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Vanilla;

/// <summary>The base game's own keywords: weight class, slot, material, type, vendor and survival.</summary>
public sealed class VanillaPatcher : IPatcher
{
    public PatcherManifest Manifest { get; } = new("vanilla", "Vanilla", new Version(1, 0), HostContract.Version);

    public IPatcherSession? Open(IModlistContext modlist)
    {
        var (families, advanced) = modlist.Release.ToCategory() switch
        {
            GameCategory.Skyrim => (SkyrimFamilies.All, SkyrimFamilies.Advanced),
            GameCategory.Fallout4 => (Fallout4Families.All, Fallout4Families.Advanced),
            _ => (null, null),
        };
        if (families is null || advanced is null)
        {
            return null;
        }
        var masters = BaseMasters(modlist);
        var traits = KeywordTraits.Build(modlist, families, masters.Contains);
        return new PatcherSession(
            traits,
            [modlist.Release.ToCategory() == GameCategory.Skyrim ? new SkyrimSuggestions(traits) : new Fallout4Suggestions(traits)],
            layout: KeywordLayout.Build(traits, WarnOn, advanced));
    }

    private static readonly HashSet<string> WarnOn = ["Object type", "Armor type", "Weapon type", "Weight class"];

    private static HashSet<ModKey> BaseMasters(IModlistContext modlist) =>
    [
        .. modlist.GamePlugins ?? (IEnumerable<ModKey>)Implicits.Get(modlist.Release).Listings,
        ModKey.FromFileName("ccQDRSSE001-SurvivalMode.esl"),
    ];
}
