// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Core.Records;

/// <summary>A group of NPCs offered by name.</summary>
public enum NpcGroupName
{
    Bandits,
    Guards,
    Raiders,
    Gunners,
}

/// <summary>The groups of NPCs each game's master names, offered first.</summary>
public static class NamedNpcGroups
{
    private static readonly ModKey Skyrim = ModKey.FromFileName("Skyrim.esm");
    private static readonly ModKey Fallout4 = ModKey.FromFileName("Fallout4.esm");

    public static IReadOnlyList<(NpcGroupName Name, NpcGroup Group)> For(GameCategory game) => game switch
    {
        GameCategory.Skyrim =>
        [
            (NpcGroupName.Bandits, new(NpcGroupKind.Faction, new FormKey(Skyrim, 0x01BCC0))), // BanditFaction
            (NpcGroupName.Guards, new(NpcGroupKind.Faction, new FormKey(Skyrim, 0x086EEE))), // IsGuardFaction
        ],
        GameCategory.Fallout4 =>
        [
            (NpcGroupName.Raiders, new(NpcGroupKind.Faction, new FormKey(Fallout4, 0x01CBED))), // RaiderFaction
            (NpcGroupName.Gunners, new(NpcGroupKind.Faction, new FormKey(Fallout4, 0x058303))), // GunnerFaction
        ],
        _ => [],
    };
}
