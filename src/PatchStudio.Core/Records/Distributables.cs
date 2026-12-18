// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Games;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Records;

/// <summary>Where records of a type can be distributed to, as the game's records hold them.</summary>
public static class Distributables
{
    /// <summary>Whether records of the type go in leveled item lists.</summary>
    public static bool Listed(RecordKind kind) =>
        KnownGames.All.Any(g => g.Holds.TryGetValue("LeveledItem", out var held) && held.IsAssignableFrom(kind?.Getter ?? throw new ArgumentNullException(nameof(kind))));

    /// <summary>The places records of the type can go, in the order offered; none for a type nothing holds.</summary>
    public static IReadOnlyList<DistributionPlace> Places(GameRelease release, RecordKind kind)
    {
        var holders = Holders(release, kind);
        return
        [
            .. Distribution.NpcList(kind.Name) is not null || Distribution.NpcLink(kind.Name) is not null || holders.Contains("Npc") ? [DistributionPlace.Npcs] : Array.Empty<DistributionPlace>(),
            .. Enum.GetValues<DistributionPlace>().Where(p => p != DistributionPlace.Npcs && Targets(holders, p).Any()),
        ];
    }

    /// <summary>The record types of the place's records that hold records of the type, such as <c>LeveledItem</c>; none for a group of NPCs.</summary>
    /// <remarks>Worn ones are outfits and the item lists outfits draw from.</remarks>
    public static IReadOnlyList<string> Targets(GameRelease release, RecordKind kind, DistributionPlace place) => [.. Targets(Holders(release, kind), place)];

    /// <summary>Those of the kinds whose records a record of the holder's type holds, such as the items in an NPC's inventory.</summary>
    /// <param name="release">The game.</param>
    /// <param name="holder">The holder's type, such as <c>Npc</c>.</param>
    /// <param name="kinds">The kinds to pick from.</param>
    public static IReadOnlyList<RecordKind> HeldBy(GameRelease release, string holder, IEnumerable<RecordKind> kinds) =>
        KnownGames.For(release).Holds.TryGetValue(holder, out var held) ? [.. kinds.Where(k => held.IsAssignableFrom(k.Getter))] : [];

    /// <summary>The place a record of the type is, given into; null for a type nothing is distributed into.</summary>
    public static DistributionPlace? PlaceOf(string recordType) => recordType switch
    {
        "Npc" => DistributionPlace.Npcs,
        "Outfit" => DistributionPlace.Worn,
        "LeveledItem" or "LeveledNpc" or "LeveledSpell" => DistributionPlace.LeveledList,
        "Container" => DistributionPlace.Container,
        "FormList" => DistributionPlace.FormList,
        _ => null,
    };

    private static IEnumerable<string> Targets(IReadOnlyList<string> holders, DistributionPlace place) => place switch
    {
        DistributionPlace.Npcs => [],
        DistributionPlace.Worn => holders.Where(h => h is "Outfit" || (h is "LeveledItem" && holders.Contains("Outfit"))),
        _ => holders.Where(h => PlaceOf(h) == place),
    };

    private static List<string> Holders(GameRelease release, RecordKind kind) =>
        [.. KnownGames.For(release).Holds.Where(h => h.Value.IsAssignableFrom(kind.Getter)).Select(h => h.Key)];
}
