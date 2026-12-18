// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records.Sets;

/// <param name="Armor">The armor asked about.</param>
/// <param name="Pieces">The armors of its set, copies of them such as enchanted ones included, it among them.</param>
/// <param name="Missing">Of the head, torso, arms and legs, those no piece of the set takes a slot of.</param>
public sealed record ArmorSet(FormKey Armor, IReadOnlySet<FormKey> Pieces, IReadOnlyList<SlotGroupKind> Missing);

/// <summary>The sets of armors made to be worn together, worked out afresh from one mod's armors at a time.</summary>
public static class ArmorSets
{
    private static readonly SlotGroupKind[] Body = [SlotGroupKind.Head, SlotGroupKind.Torso, SlotGroupKind.Arms, SlotGroupKind.Legs];

    /// <summary>Each armor's set among the armors its mod adds.</summary>
    /// <param name="records">The modlist's records.</param>
    /// <param name="modOf">The mod installing a data file, such as a plugin; null where no mod manager gives one, the plugin then being a mod alone.</param>
    /// <param name="armors">The armors asked about.</param>
    public static IReadOnlyList<ArmorSet> Of(RecordResolver records, Func<string, string?> modOf, IReadOnlyList<RecordSummary> armors)
    {
        var mods = ModArmors.Of(records, modOf, armors);
        Dictionary<FormKey, IReadOnlyList<FormKey>> setOf = [];
        foreach (var set in mods.Sets)
        {
            foreach (var piece in set)
            {
                setOf[piece] = set;
            }
        }
        var copies = mods.Templates.ToLookup(t => t.Value, t => t.Key);
        var slots = mods.Pieces.Keys.ToDictionary(p => p, p => BipedSlotMask.Of(mods.Read[p]) ?? new HashSet<int>());
        var groups = BipedSlotGroups.For(mods.Release).Where(g => Body.Contains(g.Kind)).ToList();

        return
        [
            .. armors.Select(a =>
            {
                var own = mods.Templates.GetValueOrDefault(a.FormKey, a.FormKey);
                var set = setOf.TryGetValue(own, out var found) ? found : [own];
                var taken = set.SelectMany(p => slots.GetValueOrDefault(p) ?? new HashSet<int>()).ToHashSet();
                return new ArmorSet(
                    a.FormKey,
                    set.Concat(set.SelectMany(p => copies[p])).Append(a.FormKey).ToHashSet(),
                    [.. groups.Where(g => !g.Slots.Overlaps(taken)).Select(g => g.Kind)]);
            }),
        ];
    }
}
