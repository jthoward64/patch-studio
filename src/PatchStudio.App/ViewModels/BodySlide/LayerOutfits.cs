// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;
using PatchStudio.Core.Export;
using PatchStudio.Core.Projects;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>What a BodySlide layer's choices come to by themselves.</summary>
/// <param name="Layer">The layer's ID.</param>
/// <param name="Name">The layer's name.</param>
/// <param name="Choices">Its choices.</param>
/// <param name="Plan">What it has built.</param>
/// <param name="Chosen">The outfits it has, less those another is picked over.</param>
/// <param name="Shared">The files several of its outfits write, whether one is picked or not.</param>
internal sealed record LayerOutfits(string Layer, string Name, OutfitChoices Choices, BuildPlan Plan, IReadOnlySet<OutfitId> Chosen, IReadOnlyList<OutfitsTied> Shared)
{
    /// <summary>The outfits that write one file, none of them picked.</summary>
    public IReadOnlyList<OutfitsTied> Ties { get; } = [.. Plan.Problems.OfType<OutfitsTied>().OrderBy(t => t.Output, StringComparer.OrdinalIgnoreCase)];

    /// <summary>Its outfits, with those another is picked over.</summary>
    public IReadOnlySet<OutfitId> Offered { get; } = Chosen.Concat(Shared.SelectMany(t => t.Outfits).Select(o => o.Id)).ToHashSet();

    public static LayerOutfits Of(BodySlideData data, string layer, string name, OutfitChoices choices)
    {
        var picked = (choices.Custom?.Keys ?? choices.Outfits).Select(data.Find).OfType<Outfit>().ToList();
        var settled = picked.Select(o => o.Output).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return new(layer, name, choices, BuildPlan.Of(data, [new RulesLayer(layer, name, EspWriter.Id) { Settings = choices }]),
            choices.Groups.SelectMany(data.In).Where(o => !settled.Contains(o.Output)).Concat(picked).Select(o => o.Id).ToHashSet(),
            [.. PatchStudio.BodySlide.Ties.Shared(data, layer, choices).OrderBy(t => t.Output, StringComparer.OrdinalIgnoreCase)]);
    }
}
