// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Keywords outfit mods read (Modesty, Advanced Nudity Detection, ORF, SexLab Aroused, Licenses, BARE, CAEKD), from the outfit keyword catalogue.</summary>
public sealed class OutfitKeywordsPatcher() : GamePatcher("outfit", Strings.PatcherName, GameCategory.Skyrim)
{
    private static readonly Lazy<Catalog> Catalog = new(OutfitKeywords.Catalog.Load);

    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log)
    {
        var catalog = Catalog.Value;
        var keywords = OutfitKeyword.Resolve(catalog, modlist, Manifest.Id);
        var traits = OutfitTraits.Build(catalog, keywords, modlist);
        var exclusive = traits.Where(t => t.Info.ExclusiveGroup is not null).ToDictionary(t => t.Info.Name, t => t.Info.ExclusiveGroup!, StringComparer.Ordinal);
        return PatcherOpening.Opened(new PatcherSession(
            traits,
            [
                new SuggestRecipe(new Suggestions(catalog, keywords, modlist, modlist.MeshShape is null ? new HashSet<string>(StringComparer.Ordinal) : MeshShapeRules.Keywords)),
                .. modlist.MeshShape is { } meshShape
                    ? [new MeshShapeRecipe(
                        new RecipeInfo("mesh-shape", Strings.MeshShapeName, Strings.MeshShapeDescription),
                        meshShape,
                        MeshShapeRules.All,
                        id => keywords.TryGetValue(id, out var k) && k.Form is not null ? k.Trait : null,
                        LearnedHeads.Of(MeshShapeModel.Shipped) with { Group = id => LearnedHeads.SuggestedIn(id, exclusive.GetValueOrDefault(id)) },
                        modlist)]
                    : Array.Empty<IRecipe>(),
                .. ModestyRecipe.For(keywords) is { } modesty ? [modesty] : Array.Empty<IRecipe>(),
            ],
            layout: KeywordLayout.Build(OutfitTraits.Listed(traits), help: OutfitHelp.For(catalog, modlist)),
            facts: OutfitFactKeywords.All));
    }
}
