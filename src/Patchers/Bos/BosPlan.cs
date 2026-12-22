// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Bos;

/// <summary>BOS's lines with their forms looked up, by what each is keyed by, in the order tried (Manager.cpp:96-196, SwapData.cpp).</summary>
internal sealed class BosPlan
{
    private static readonly string[] Bound =
    [
        "Activator", "TalkingActivator", "Armor", "Book", "Container", "Door", "Ingredient", "Light", "MiscItem", "Static", "MoveableStatic", "MovableStatic", "Grass",
        "Tree", "Flora", "Furniture", "Weapon", "Ammunition", "Npc", "LeveledNpc", "Key", "Ingestible", "IdleMarker", "Scroll", "SoulGem", "LeveledItem",
        "Explosion", "Projectile", "Hazard", "TextureSet", "AddonNode", "ArtObject",
    ];

    private BosPlan()
    {
    }

    /// <summary>[References] lines by reference.</summary>
    public IReadOnlyDictionary<FormKey, IReadOnlyList<BosEntry>> References { get; private init; } = null!;

    /// <summary>[Forms] lines by base.</summary>
    public IReadOnlyDictionary<FormKey, IReadOnlyList<BosEntry>> Forms { get; private init; } = null!;

    /// <summary>[Transforms] lines by reference or base.</summary>
    public IReadOnlyDictionary<FormKey, IReadOnlyList<BosEntry>> Transforms { get; private init; } = null!;

    /// <summary>Conditional swap lines by base.</summary>
    public IReadOnlyDictionary<FormKey, IReadOnlyList<BosGroup>> ConditionalForms { get; private init; } = null!;

    /// <summary>Conditional property lines by base.</summary>
    public IReadOnlyDictionary<FormKey, IReadOnlyList<BosGroup>> ConditionalTransforms { get; private init; } = null!;

    /// <summary>Lines the plan leaves out, as only the game can tell what they apply to.</summary>
    public ProblemLog Problems { get; private init; } = null!;

    /// <summary>The bound object's record type a form is, a movable static as each game names it; null for a form that cannot be placed.</summary>
    public static string? BoundType(FormKey form, IModlistContext modlist) => Bound.FirstOrDefault(t => modlist.IsRecordType(form, t) == true);

    public static BosPlan Make(BosConfig config, IModlistContext modlist, BosVersion version)
    {
        var problems = new ProblemLog();
        var loaded = Enum.GetValues<BosKind>().ToDictionary(k => k, _ => new Dictionary<FormKey, List<BosEntry>>());
        foreach (var line in config.Lines)
        {
            var keys = BosReference.List(line.Fields[0], modlist, version.ListsKeys && line.Kind is not BosKind.Transforms and not BosKind.ConditionalTransforms);
            // a material swap key matches any base carrying that swap in game, which records here do not say (F:src/Hooks.cpp:10-15)
            if (keys.Any(k => modlist.IsRecordType(k, "MaterialSwap") == true))
            {
                problems.Add(UnreadReason.Unsupported(Strings.MaterialSwap), line.Source.ToString());
                continue;
            }
            foreach (var (key, entry) in Entries(line, keys, modlist, version))
            {
                if (!loaded[line.Kind].TryGetValue(key, out var entries))
                {
                    loaded[line.Kind][key] = entries = [];
                }
                entries.Add(entry);
            }
        }
        Dictionary<string, BosFilter> filters = [];
        return new BosPlan
        {
            Problems = problems,
            References = Tried(BosKind.References),
            Forms = Tried(BosKind.Forms),
            Transforms = Tried(BosKind.Transforms),
            ConditionalForms = Groups(BosKind.ConditionalForms),
            ConditionalTransforms = Groups(BosKind.ConditionalTransforms),
        };

        Dictionary<FormKey, IReadOnlyList<BosEntry>> Tried(BosKind kind) => loaded[kind].ToDictionary(k => k.Key, k => version.Tried(k.Value));

        Dictionary<FormKey, IReadOnlyList<BosGroup>> Groups(BosKind kind) => loaded[kind].ToDictionary(k => k.Key, k => version.Groups(k.Value, Filter));

        BosFilter Filter(string conditions) => filters.TryGetValue(conditions, out var filter) ? filter : filters[conditions] = version.Filter(conditions, modlist);
    }

    // one target for any key; for one key, a pick from several; for several keys, as many targets as keys or more, each key drawing its own once
    // when the game loads; a key that is its own target needs properties
    private static IEnumerable<(FormKey Key, BosEntry Entry)> Entries(BosLine line, IReadOnlyList<FormKey> keys, IModlistContext modlist, BosVersion version)
    {
        if (!line.Swaps)
        {
            return keys.Select(k => (k, new BosEntry(line, BosSwap.None)));
        }
        var targets = BosReference.List(line.Fields[1], modlist, list: true);
        if (targets.Count <= 1 || keys.Count <= 1)
        {
            var rejected = targets.Count == 1 && keys.Count == 1 && line.Fields[0] == line.Fields[1] && !line.Properties.Valid;
            var swap = rejected ? BosSwap.None
                : targets.Count <= 1 ? new BosSwap(targets, false)
                : version.Drawn(targets, modlist) is { } drawn ? new BosSwap(drawn, false) : new BosSwap(targets, true);
            return keys.Select(k => (k, new BosEntry(line, swap)));
        }
        return targets.Count < keys.Count ? [] : Assigned(line, keys, targets, version);
    }

    private static IEnumerable<(FormKey Key, BosEntry Entry)> Assigned(BosLine line, IReadOnlyList<FormKey> keys, IReadOnlyList<FormKey> targets, BosVersion version)
    {
        if (version.Assignment(line) is not { } dice || version.Sorted(keys) is not { } sortedKeys || version.Sorted(targets) is not { } sortedTargets)
        {
            foreach (var key in keys)
            {
                yield return (key, new BosEntry(line, new BosSwap(targets, true), Assigned: true));
            }
            yield break;
        }
        var left = sortedTargets.ToList();
        foreach (var key in sortedKeys)
        {
            var pick = (int)dice.Whole((ulong)left.Count - 1);
            yield return (key, new BosEntry(line, new BosSwap([left[pick]], false), Assigned: true));
            left.RemoveAt(pick);
        }
    }
}
