// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Bos;

/// <summary>A conditional section's lines with its conditions looked up.</summary>
internal sealed record BosGroup(IReadOnlyList<BosResolvedCondition> Conditions, IReadOnlyDictionary<FormKey, List<BosLine>> Lines);

/// <summary>What a swap line swaps to: one target, a pick decided per reference or session, or nothing, which rejects the line.</summary>
internal sealed record BosSwap(FormKey? Target, bool Undecided);

/// <summary>BOS's lines with their forms looked up, by what each is keyed by (Manager.cpp:96-196, SwapData.cpp).</summary>
internal sealed class BosPlan
{
    /// <summary>Record types a swap target may be: the game's bound objects.</summary>
    public static IReadOnlyList<string> Bound { get; } =
    [
        "Activator", "TalkingActivator", "Armor", "Book", "Container", "Door", "Ingredient", "Light", "MiscItem", "Static", "MoveableStatic", "Grass",
        "Tree", "Flora", "Furniture", "Weapon", "Ammunition", "Npc", "LeveledNpc", "Key", "Ingestible", "IdleMarker", "Scroll", "SoulGem", "LeveledItem",
        "Explosion", "Projectile", "Hazard", "TextureSet", "AddonNode", "ArtObject",
    ];

    private readonly Dictionary<BosLine, BosSwap> _swaps = [];

    private BosPlan()
    {
    }

    /// <summary>[References] lines by reference, in load order.</summary>
    public Dictionary<FormKey, List<BosLine>> References { get; } = [];

    /// <summary>[Forms] lines by base, in load order.</summary>
    public Dictionary<FormKey, List<BosLine>> Forms { get; } = [];

    /// <summary>[Transforms] lines by reference or base, in load order.</summary>
    public Dictionary<FormKey, List<BosLine>> Transforms { get; } = [];

    /// <summary>Conditional swap sections in the order tried: by group id, last first.</summary>
    public List<BosGroup> SwapGroups { get; } = [];

    /// <summary>Conditional property sections in the order tried.</summary>
    public List<BosGroup> TransformGroups { get; } = [];

    public BosSwap SwapOf(BosLine line) => _swaps[line];

    public static BosPlan Make(BosConfig config, IModlistContext modlist)
    {
        var plan = new BosPlan();
        var groups = new SortedDictionary<string, (BosLine First, Dictionary<FormKey, List<BosLine>> Lines)>(StringComparer.Ordinal);
        foreach (var line in config.Lines)
        {
            var keys = BosReference.List(line.Fields[0], modlist, line.Kind is not BosKind.Transforms);
            if (line.Swaps)
            {
                plan._swaps[line] = Swap(line, keys.Count, modlist);
            }
            var into = line.Kind switch
            {
                BosKind.References => plan.References,
                BosKind.Forms => plan.Forms,
                BosKind.Transforms => plan.Transforms,
                _ => groups.TryGetValue(line.Group!, out var group) ? group.Lines : (groups[line.Group!] = (line, [])).Lines,
            };
            foreach (var key in keys)
            {
                if (!into.TryGetValue(key, out var lines))
                {
                    into[key] = lines = [];
                }
                lines.Add(line);
            }
        }
        foreach (var (_, (first, lines)) in groups.Reverse())
        {
            var group = new BosGroup([.. first.Conditions.Select(c => Condition(c, modlist))], lines);
            (first.Kind == BosKind.ConditionalForms ? plan.SwapGroups : plan.TransformGroups).Add(group);
        }
        return plan;
    }

    // one target for any key; as many as the keys or more, drawn once when the game loads; a key that is its own target needs properties
    private static BosSwap Swap(BosLine line, int keys, IModlistContext modlist)
    {
        var targets = BosReference.List(line.Fields[1], modlist, list: true);
        if (targets.Count == 1)
        {
            return keys == 1 && line.Fields[0] == line.Fields[1] && !BosProperties.Parse(line.Properties).Valid ? new BosSwap(null, false) : new BosSwap(targets[0], false);
        }
        return new BosSwap(null, targets.Count > 1 && (keys == 1 || targets.Count >= keys));
    }

    private static BosResolvedCondition Condition(BosCondition condition, IModlistContext modlist)
    {
        if (BosReference.Resolve(condition.Text, modlist) is not { } form)
        {
            return new BosResolvedCondition(condition, null, null);
        }
        string[] types = ["Location", "Region", "Keyword", "Cell", "Worldspace"];
        return new BosResolvedCondition(condition, form, types.FirstOrDefault(t => modlist.IsRecordType(form, t) == true) ?? "Other");
    }
}
