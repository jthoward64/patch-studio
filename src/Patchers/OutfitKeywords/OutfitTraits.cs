// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywords;

internal static class OutfitTraits
{

    /// <summary>
    /// A Trait per keyword of the groups this patcher owns that the load order has, or every one when it offers missing mods'; opposites, and
    /// the keywords a vocabulary's mod settles on one of, exclude each other.
    /// </summary>
    public static IReadOnlyList<ITrait> Build(Catalog catalog, IReadOnlyDictionary<string, OutfitKeyword> keywords, IModlistContext modlist)
    {
        var sections = keywords.Values.Where(k => k.Owned).ToDictionary(k => k.EditorId, k => OutfitSections.Of(k.Group.Name, k.EditorId), StringComparer.Ordinal);
        // each vocabulary's odd ones out last, the rest as its sections rank them
        var owned = keywords.Values.Where(k => k.Owned)
            .OrderBy(k => catalog.Groups.Index().First(g => g.Item == k.Group).Index).ThenBy(k => sections[k.EditorId].Name == Strings.SectionOther)
            .ThenBy(k => sections[k.EditorId].Rank).ToList();
        var exclusive = sections.Where(s => s.Value.ExclusiveGroup is not null).ToDictionary(s => s.Key, s => s.Value.ExclusiveGroup!, StringComparer.Ordinal);
        foreach (var pair in catalog.Opposites.Where(p => p.Count == 2))
        {
            exclusive[pair[0]] = exclusive[pair[1]] = $"{pair[0]}/{pair[1]}";
        }
        var members = exclusive.ToLookup(e => e.Value, e => e.Key);
        var prefixes = catalog.Groups.ToDictionary(g => g.Name, g => SharedPrefix(g.Keywords.Select(k => k.EditorId)));
        return
        [
            .. owned.Select(k => (Keyword: k, Offered: CatalogKeywords.Offered(modlist, k.Form, k.Catalogued, k.EditorId)))
                .Where(k => k.Offered is not null).Select(o =>
                {
                    var k = o.Keyword;
                    var group = exclusive.GetValueOrDefault(k.EditorId);
                    KeywordRef[] others = group is null
                        ? []
                        : [.. members[group].Where(id => id != k.EditorId).Select(id => keywords.GetValueOrDefault(id)?.Form).OfType<FormKey>().Select(f => new KeywordForm(f))];
                    // a keyword no plugin defines but its framework's is missing only when that plugin is
                    var missing = k.Form is null && !modlist.IsActive(k.Plugin) ? k.Plugin.FileName.String : null;
                    return new KeywordTrait(
                        new TraitInfo(k.EditorId, DisplayNames.FromEditorId(k.EditorId, prefixes[k.Group.Name]), Description(k, modlist), sections[k.EditorId].Category ?? GroupNames.Of(k.Group.Name), group,
                            Group: GroupNames.ShortOf(k.Group.Name), Missing: missing, GroupName: GroupNames.Of(k.Group.Name), Section: sections[k.EditorId].Name, Region: sections[k.EditorId].Region),
                        o.Offered!,
                        ItemTypes.Armor,
                        others,
                        only: TraitGates.Of(k.EditorId, keywords));
                }),
        ];
    }

    /// <summary>The Traits' details to lay out: each Trait, then again under another category for one that shows in two.</summary>
    public static IEnumerable<TraitInfo> Listed(IReadOnlyList<ITrait> traits) =>
        traits.Select(t => t.Info).Concat(traits.Select(t => t.Info).Where(i => i.Group is { } group && OutfitSections.Of(group, i.Name).AlsoUnder is not null)
            .Select(i => i with { Category = OutfitSections.Of(i.Group!, i.Name).AlsoUnder }));

    // catalogue notes that misstate what the keyword does or say it at length
    private static readonly Dictionary<string, string> Rewritten = new(StringComparer.Ordinal)
    {
        ["AND_Ignore"] = Strings.NoteAndIgnore,
        ["AND_NearlyNaked"] = Strings.NoteAndNearlyNaked,
        ["AND_ChestCurtain"] = Strings.NoteAndChestCurtain,
        ["ClothingUnderwear"] = Strings.NoteClothingUnderwear,
        ["CoveredNipples"] = Strings.NoteCaekdCoveredNipples,
        ["CoveredNipplesM"] = Strings.NoteCaekdCoveredNipples,
        ["CoveredNavel"] = Strings.NoteCaekdCoveredNavel,
        ["CoveredNavelM"] = Strings.NoteCaekdCoveredNavel,
        ["CoveredWaist"] = Strings.NoteCaekdCoveredWaist,
        ["CoveredWaistM"] = Strings.NoteCaekdCoveredWaist,
        ["CoveredGenitals"] = Strings.NoteCaekdCoveredGenitals,
        ["CoveredGenitalsM"] = Strings.NoteCaekdCoveredGenitals,
        ["AND_Microskirt"] = Strings.NoteAndMicroskirt,
        ["AND_Microskirt_Male"] = Strings.NoteAndMicroskirt,
    };

    private static string? Description(OutfitKeyword keyword, IModlistContext modlist)
    {
        var notes = (keyword.Entry.IfLoaded ?? [])
            .Where(n => n.Note is not null && modlist.IsActive(ModKey.FromFileName(n.Plugin)))
            .Select(n => n.Note);
        var text = string.Join(' ', new[] { Rewritten.GetValueOrDefault(keyword.EditorId) ?? keyword.Entry.Note }.OfType<string>().Concat(notes));
        return text.Length == 0 ? keyword.EditorId : Punctuation.Qualified(text, keyword.EditorId);
    }

    // "AND_" when most of a group's editor IDs start with it, so names read "Bra" under Advanced Nudity Detection
    private static string SharedPrefix(IEnumerable<string> editorIds)
    {
        var ids = editorIds.ToList();
        var top = ids.Where(i => i.Contains('_', StringComparison.Ordinal))
            .GroupBy(i => i[..(i.IndexOf('_', StringComparison.Ordinal) + 1)])
            .MaxBy(g => g.Count());
        return top is not null && top.Count() * 2 > ids.Count ? top.Key : "";
    }
}
