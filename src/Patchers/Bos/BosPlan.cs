// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Bos;

/// <summary>A conditional section's lines with its conditions looked up.</summary>
internal sealed record BosGroup(IReadOnlyList<BosResolvedCondition> Conditions, IReadOnlyDictionary<FormKey, List<BosLine>> Lines);

/// <summary>What a swap line swaps to: one target, a pick decided per reference or session, or nothing, which rejects the line.</summary>
internal sealed record BosSwap(FormKey? Target, bool Undecided);

/// <summary>BOS's lines with their forms looked up, by what each is keyed by (Manager.cpp:96-196, SwapData.cpp).</summary>
internal sealed class BosPlan
{
    /// <summary>Record types a swap target may be: the game's bound objects, a movable static as each game names it.</summary>
    public static IReadOnlyList<string> Bound { get; } =
    [
        "Activator", "TalkingActivator", "Armor", "Book", "Container", "Door", "Ingredient", "Light", "MiscItem", "Static", "MoveableStatic", "MovableStatic", "Grass",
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

    /// <summary>Lines the plan leaves out, as only the game can tell what they apply to.</summary>
    public ProblemLog Problems { get; } = new();

    public BosSwap SwapOf(BosLine line) => _swaps[line];

    /// <param name="config">The installed lines.</param>
    /// <param name="modlist">Looks the forms up.</param>
    /// <param name="fallout4">The Fallout 4 build: a key is one form, a conditional line is its own group, worldspaces are no condition.</param>
    public static BosPlan Make(BosConfig config, IModlistContext modlist, bool fallout4 = false)
    {
        var plan = new BosPlan();
        var groups = new SortedDictionary<string, (BosLine First, Dictionary<FormKey, List<BosLine>> Lines)>(StringComparer.Ordinal);
        var ordinal = 0;
        foreach (var line in config.Lines)
        {
            var keys = BosReference.List(line.Fields[0], modlist, !fallout4 && line.Kind is not BosKind.Transforms);
            // a material swap key matches any base carrying that swap in game, which records here do not say (F:src/Hooks.cpp:10-15)
            if (fallout4 && keys.Any(k => modlist.IsRecordType(k, "MaterialSwap") == true))
            {
                plan.Problems.Add(UnreadReason.Unsupported(Strings.MaterialSwap), line.Source.ToString());
                continue;
            }
            if (line.Swaps)
            {
                plan._swaps[line] = Swap(line, keys.Count, modlist);
            }
            var into = line.Kind switch
            {
                BosKind.References => plan.References,
                BosKind.Forms => plan.Forms,
                BosKind.Transforms => plan.Transforms,
                // one group per line in Fallout 4, numbered so they sort in load order
                _ => GroupOf(fallout4 ? $"{ordinal++:D9}" : line.Group!, line),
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
            var group = new BosGroup([.. first.Conditions.Select(c => Condition(c, modlist, fallout4))], lines);
            (first.Kind == BosKind.ConditionalForms ? plan.SwapGroups : plan.TransformGroups).Add(group);
        }
        return plan;

        Dictionary<FormKey, List<BosLine>> GroupOf(string id, BosLine line) => groups.TryGetValue(id, out var group) ? group.Lines : (groups[id] = (line, [])).Lines;
    }

    // one target for any key; as many as the keys or more, drawn once when the game loads; a key that is its own target needs properties
    private static BosSwap Swap(BosLine line, int keys, IModlistContext modlist)
    {
        var targets = BosReference.List(line.Fields[1], modlist, list: true);
        if (targets.Count == 1)
        {
            return keys == 1 && line.Fields[0] == line.Fields[1] && !line.Parsed.Valid ? new BosSwap(null, false) : new BosSwap(targets[0], false);
        }
        return new BosSwap(null, targets.Count > 1 && (keys == 1 || targets.Count >= keys));
    }

    // Fallout 4 has no worldspace conditions (F:src/ConditionalData.cpp:23-56)
    private static BosResolvedCondition Condition(BosCondition condition, IModlistContext modlist, bool fallout4)
    {
        if (BosReference.Resolve(condition.Text, modlist) is not { } form)
        {
            return new BosResolvedCondition(condition, null, null);
        }
        string[] types = fallout4 ? ["Location", "Region", "Keyword", "Cell"] : ["Location", "Region", "Keyword", "Cell", "Worldspace"];
        return new BosResolvedCondition(condition, form, types.FirstOrDefault(t => modlist.IsRecordType(form, t) == true) ?? "Other");
    }
}
