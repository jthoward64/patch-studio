// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Keywords outfit mods read (Modesty, Advanced Nudity Detection, ORF, SexLab Aroused, Licenses, BARE, CAEKD), from the outfit keyword catalogue.</summary>
public sealed class OutfitKeywordsPatcher : IPatcher
{
    private static readonly Lazy<Catalog> Catalog = new(OutfitKeywords.Catalog.Load);

    public PatcherManifest Manifest { get; } = new("outfit", "Outfit keywords", new Version(1, 0), HostContract.Version);

    public PatcherOpening Open(IModlistContext modlist, ILogger log)
    {
        if (modlist.Release.ToCategory() != GameCategory.Skyrim)
        {
            return Openings.OnlyFor(GameCategory.Skyrim);
        }
        var catalog = Catalog.Value;
        var keywords = OutfitKeyword.Resolve(catalog, modlist, Manifest.Id);
        return PatcherOpening.Opened(new PatcherSession(
            OutfitTraits.Build(catalog, keywords, modlist),
            [
                new SuggestRecipe(new Suggestions(catalog, keywords, modlist)),
                .. modlist.Coverage is { } coverage
                    ? [new CoverageRecipe(
                        new RecipeInfo("coverage", "Outfit keywords from coverage", "Keywords that follow from what the armor's meshes cover, measured from the body's bones"),
                        coverage,
                        CoverageRules.All,
                        id => keywords.TryGetValue(id, out var k) && k.Form is not null ? k.Trait : null)]
                    : Array.Empty<IRecipe>(),
            ]));
    }
}
