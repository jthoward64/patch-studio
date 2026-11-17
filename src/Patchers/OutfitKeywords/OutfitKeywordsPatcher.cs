// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Keywords outfit mods read (Modesty, Advanced Nudity Detection, ORF, SexLab Aroused, Licenses, BARE, CAEKD), from Outfit Keyword Tagger's catalogue.</summary>
public sealed class OutfitKeywordsPatcher : IPatcher
{
    private static readonly Lazy<Catalog> Catalog = new(OutfitKeywords.Catalog.Load);

    public PatcherManifest Manifest { get; } = new("okt", "Outfit keywords", new Version(1, 0), HostContract.Version);

    public IPatcherSession? Open(IModlistContext modlist)
    {
        if (modlist.Release.ToCategory() != GameCategory.Skyrim)
        {
            return null;
        }
        var catalog = Catalog.Value;
        var keywords = OktKeyword.Resolve(catalog, modlist, Manifest.Id);
        return new PatcherSession(
            OktTraits.Build(catalog, keywords, modlist),
            [new SuggestRecipe(new Suggestions(catalog, keywords, modlist))],
            [new EditsWriter(modlist)],
            [new EditsLayer(modlist)]);
    }
}
