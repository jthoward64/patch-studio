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

    /// <summary>The outfit of each tie whose project file is from the mod that wins over the others', as it would for a file they share; a tie within one
    /// mod is left out.</summary>
    /// <param name="data">The modlist's data.</param>
    /// <param name="folder">The folder BodySlide keeps its projects in.</param>
    /// <param name="ties">The ties.</param>
    public static IEnumerable<(OutfitsTied Tie, OutfitId Winner)> ByModOrder(GameData data, string folder, IEnumerable<OutfitsTied> ties)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(ties);
        var order = data.Source.Layers.Index().ToDictionary(l => l.Item.Root, l => l.Index, StringComparer.Ordinal);
        int At(OutfitId id) =>
            data.TryGet($"{folder}/SliderSets/{id.File}", out var file) && file.Source.Value is DataFile loose ? order.GetValueOrDefault(loose.Layer.Root, -1) : -1;
        foreach (var tie in ties)
        {
            var highest = tie.Outfits.GroupBy(o => At(o.Id)).MaxBy(g => g.Key)!.ToList();
            if (highest.Count == 1)
            {
                yield return (tie, highest[0].Id);
            }
        }
    }
}
