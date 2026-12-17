// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Sakr;

/// <summary>Skimpy Armor Keyword Resource's vocabulary, grouped and labelled as SAKR Tagger presents it.</summary>
/// <remarks>Keywords are found by editor ID: SAKR REDUX renumbered most of them under the same plugin name.</remarks>
public sealed class SakrPatcher() : GamePatcher("sakr", "Skimpy Armor Keyword Resource", GameCategory.Fallout4)
{
    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log)
    {
        // the catalogue gives editor IDs only, so a keyword the load order lacks is offered for a runtime distributor to resolve
        var offered = SakrCatalog.All
            .Select(k => (Keyword: k, Form: modlist.FindKeyword(k.EditorId)))
            .Select(k => (k.Keyword, k.Form, Offered: CatalogKeywords.Offered(modlist, k.Form, null, k.Keyword.EditorId)))
            .Where(k => k.Offered is not null)
            .ToList();
        var groups = offered.Where(k => k.Keyword.Radio && k.Form is not null).ToLookup(k => Group(k.Keyword), k => (KeywordRef)new KeywordForm(k.Form!.Value));
        IReadOnlyList<ITrait> traits =
        [
            .. offered.Select(k => new KeywordTrait(
                new TraitInfo(k.Keyword.EditorId, k.Keyword.Label, SakrHelp.NoteOf(k.Keyword.EditorId) is { } note ? Punctuation.Qualified(note, k.Keyword.EditorId) : k.Keyword.EditorId, k.Keyword.Sex == "Female" ? Strings.Female : Strings.Male, k.Keyword.Radio ? Group(k.Keyword) : null,
                    Group: "SAKR", Missing: k.Form is null ? Manifest.Name : null, GroupName: Manifest.Name, Section: k.Keyword.GroupLabel, Region: Region(k.Keyword.Group)),
                k.Offered!,
                ItemTypes.Armor,
                k.Keyword.Radio ? [.. groups[Group(k.Keyword)].Where(f => f != k.Offered)] : Array.Empty<KeywordRef>())),
        ];
        var exclusive = traits.Where(t => t.Info.ExclusiveGroup is not null).ToDictionary(t => t.Info.Name, t => t.Info.ExclusiveGroup!, StringComparer.Ordinal);
        return offered.Count == 0 ? Openings.Needs(Manifest.Name) : PatcherOpening.Opened(new PatcherSession(
        traits,
        modlist.MeshShape is { } meshShape
            ? [new MeshShapeRecipe(
                new RecipeInfo("mesh-shape", Strings.RecipeName, Strings.RecipeDescription),
                meshShape,
                MeshShapeRules.All,
                id => offered.Any(k => k.Keyword.EditorId == id) ? $"{Manifest.Id}:{id}" : null,
                LearnedHeads.Of(MeshShapeModel.Shipped) with { Group = id => exclusive.GetValueOrDefault(id) },
                modlist)]
            : null,
        layout: KeywordLayout.Build(traits, help: (_, section) => SakrHelp.Of(section)),
        facts: SakrFacts.All));
    }

    private static string Group(SakrKeyword keyword) => $"{keyword.Sex}/{keyword.Group}";

    private static string Region(string group) => group switch
    {
        "armorTop" or "bra" or "top" => BodyRegions.Top,
        "armorBottom" or "panty" or "pants" or "skirt" => BodyRegions.Bottom,
        "stockings" or "shoes" => BodyRegions.LegsAndFeet,
        _ => BodyRegions.Other,
    };
}
