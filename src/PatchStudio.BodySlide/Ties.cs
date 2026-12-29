// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.BodySlide;

/// <summary>Settles which of several outfits that write one file is built.</summary>
public static class Ties
{
    /// <summary>The choices with one of a tie's outfits chosen by itself, and none of its others.</summary>
    public static OutfitChoices Settle(OutfitChoices choices, OutfitsTied tie, OutfitId winner)
    {
        ArgumentNullException.ThrowIfNull(choices);
        ArgumentNullException.ThrowIfNull(tie);
        return choices with { Outfits = choices.Outfits.Except(tie.Outfits.Select(o => o.Id)).Append(winner).ToHashSet() };
    }

    /// <summary>The outfits a layer that builds groups has for each file several of them write, whether one is picked or not.</summary>
    /// <param name="data">What the modlist has.</param>
    /// <param name="layer">The layer's ID.</param>
    /// <param name="choices">The layer's choices.</param>
    public static IEnumerable<OutfitsTied> Shared(BodySlideData data, string layer, OutfitChoices choices)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(choices);
        return data.In(choices).Concat(choices.Outfits.Select(data.Find).OfType<Outfit>()).DistinctBy(o => o.Id)
            .GroupBy(o => o.Output, StringComparer.OrdinalIgnoreCase).Select(g => new OutfitsTied(layer, g.Key, [.. g])).Where(t => t.Outfits.Count > 1);
    }

    /// <summary>The outfit of a tie the choices have picked; null while it is not settled.</summary>
    public static Outfit? Winner(OutfitChoices choices, OutfitsTied tie)
    {
        ArgumentNullException.ThrowIfNull(choices);
        ArgumentNullException.ThrowIfNull(tie);
        return tie.Outfits.Where(o => choices.Outfits.Contains(o.Id)).ToList() is [var winner] ? winner : null;
    }

    /// <summary>The choices with each outfit picked winning over the others a chosen group or body type has for its file, where one alone of them is picked.</summary>
    /// <param name="data">What the modlist has.</param>
    /// <param name="choices">The choices.</param>
    /// <param name="picked">The outfits picked; those no chosen group or body type has are passed over.</param>
    /// <returns>The same choices when that changes nothing.</returns>
    public static OutfitChoices Pick(BodySlideData data, OutfitChoices choices, IReadOnlySet<OutfitId> picked)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(choices);
        ArgumentNullException.ThrowIfNull(picked);
        var settled = Shared(data, "", choices).Where(t => t.Outfits.Count(o => picked.Contains(o.Id)) == 1)
            .Aggregate(choices, (c, t) => Settle(c, t, t.Outfits.Single(o => picked.Contains(o.Id)).Id));
        return settled == choices ? choices : settled;
    }

    /// <summary>The choices without the winners no chosen group or body type has any more.</summary>
    /// <param name="data">What the modlist has.</param>
    /// <param name="choices">The choices.</param>
    public static OutfitChoices Grouped(BodySlideData data, OutfitChoices choices)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(choices);
        var grouped = data.In(choices).Select(o => o.Id).ToHashSet();
        return choices.Outfits.IsSubsetOf(grouped) ? choices : choices with { Outfits = choices.Outfits.Where(grouped.Contains).ToHashSet() };
    }

    /// <summary>The outfit of each tie a rule comes down to; a tie it leaves several of, or none, is left out.</summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="folder">The folder BodySlide keeps its projects in.</param>
    /// <param name="ties">The ties.</param>
    /// <param name="rule">The rule.</param>
    public static IEnumerable<(OutfitsTied Tie, OutfitId Winner)> By(GameData data, string folder, IEnumerable<OutfitsTied> ties, TieRule rule)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(ties);
        ArgumentNullException.ThrowIfNull(rule);
        var order = data.Source.Layers.Index().ToDictionary(l => l.Item.Root, l => l.Index, StringComparer.Ordinal);
        // the mod its project file is from, higher for one that wins over others
        int ModOf(OutfitId id) =>
            data.TryGet($"{folder}/SliderSets/{id.File}", out var file) && file.Source.Value is DataFile loose ? order.GetValueOrDefault(loose.Layer.Root, -1) : -1;
        foreach (var tie in ties)
        {
            var mods = tie.Outfits.Where(o => rule.Body is null || o.Body == rule.Body).Select(o => o.Id).GroupBy(ModOf);
            var left = (rule.Physics is { } physics ? mods.Select(m => (m.Key, Outfits: Nearest(m, physics))) : mods.Select(m => (m.Key, Outfits: m.ToList()))).ToList();
            if (rule.ModOrder && left.Count > 1)
            {
                left = [left.MaxBy(m => m.Key)];
            }
            if (left is [{ Outfits: [var winner] }])
            {
                yield return (tie, winner);
            }
        }
    }

    // those that say so, else those that say nothing, else the opposite
    private static List<OutfitId> Nearest(IEnumerable<OutfitId> outfits, bool physics) =>
        [.. outfits.GroupBy(o => OutfitPhysics.Of(o) is { } has ? has == physics ? 0 : 2 : 1).MinBy(g => g.Key)!];
}
