// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

public static class KeywordTraits
{
    /// <summary>A word fewer keywords share than this is not a part of its family of its own, but some mod's naming, so they go under Other.</summary>
    public const int SplitAtLeast = 3;

    private static string Split(KeywordFamily family) => family.Group ?? family.Category;

    /// <summary>A Trait per keyword in the load order that a family contains, and per keyword a family's mod creates; the first family to contain an editor ID wins.</summary>
    /// <remarks>
    /// Of keywords sharing an editor ID, the one that wins it in the load order is offered, unless a family names the plugins defining its
    /// keywords and one of those defines it.
    /// </remarks>
    /// <param name="modlist">Where the keywords come from.</param>
    /// <param name="families">In order of precedence.</param>
    /// <param name="defines">Which plugins' keywords to offer.</param>
    public static IReadOnlyList<KeywordTrait> Build(IModlistContext modlist, IReadOnlyList<KeywordFamily> families, Func<ModKey, bool> defines)
    {
        var found = new List<Member>();
        foreach (var keyword in modlist.Keywords.Where(k => defines(k.ModKey)))
        {
            if (modlist.KeywordEditorId(keyword) is not { } editorId)
            {
                continue;
            }
            var wins = modlist.FindKeyword(editorId) == keyword;
            var order = families.Index().FirstOrDefault(f => (wins || f.Item.Plugins is not null) && f.Item.Contains(editorId, keyword.ModKey, modlist.KeywordType(keyword)), (-1, null!)).Index;
            if (order >= 0)
            {
                found.Add(new(order, families[order], editorId, new KeywordForm(keyword), null));
            }
        }
        foreach (var (order, family) in families.Index().Where(f => f.Item.Created is not null))
        {
            var installed = family.CreatedBy is null || modlist.IsActive(ModKey.FromFileName(family.CreatedBy));
            if (installed || modlist.OffersMissing)
            {
                found.AddRange(family.Created!.Select(id => new Member(order, family, id, Named(id), installed ? null : family.CreatedBy)));
            }
        }
        var members = found.GroupBy(m => m.EditorId, StringComparer.Ordinal)
            .Select(g => g.OrderBy(m => m.Order).ThenBy(m => m.Keyword is KeywordForm form && modlist.FindKeyword(m.EditorId) == form.FormKey ? 0 : 1).First())
            .ToList();
        KeywordRef Named(string id) => modlist.FindKeyword(id) is { } form ? new KeywordForm(form) : new RuntimeKeyword(id);
        IReadOnlyList<KeywordRef> Needed(Member m) => [.. (m.Family.Needs?.GetValueOrDefault(m.EditorId) ?? []).Select(Named)];
        var groups = members.Where(m => m.Family.ExclusiveGroup is not null)
            .ToLookup(m => m.Family.ExclusiveGroup, m => (IReadOnlyList<KeywordRef>)[m.Keyword, .. Needed(m)]);
        // the section of its family each keyword of a split family would be listed under, kept where enough keywords share it
        var parts = members.Where(m => m.Family.SplitAfter is not null)
            .ToDictionary(m => m.EditorId, m => m.Family.WordOf(m.EditorId) is { } word ? (Split(m.Family), word) : ((string, string)?)null, StringComparer.Ordinal);
        var shared = parts.Values.OfType<(string, string)>().CountBy(p => p).Where(p => p.Value >= SplitAtLeast).Select(p => p.Key).ToHashSet();
        // a family whose keywords exclude each other keeps its own section
        bool Other(Member m) => m.Family.SplitAfter is not null && !(parts[m.EditorId] is { } part && (shared.Contains(part) || m.Family.ExclusiveGroup is not null));
        string? SectionOf(Member m) => m.Family.SplitAfter is null ? null : Other(m) ? Strings.SectionOther : parts[m.EditorId]!.Value.Item2;
        // a category's split keywords that fit no section go after those that do, whichever family they are in
        var categoryOrder = members.GroupBy(m => m.Family.Category).ToDictionary(g => g.Key, g => g.Min(m => m.Order), StringComparer.Ordinal);
        return
        [
            .. members.OrderBy(m => categoryOrder[m.Family.Category]).ThenBy(Other).ThenBy(m => m.Order).ThenBy(m => m.EditorId, StringComparer.Ordinal).Select(m => new KeywordTrait(
                m.Family.Notes?.GetValueOrDefault(m.EditorId) is { } note
                    ? new TraitInfo(m.EditorId, note.Name, Punctuation.Qualified(note.Description, m.EditorId), m.Family.Category, m.Family.ExclusiveGroup, Group: m.Family.Group, Missing: m.Missing, GroupName: m.Family.GroupName, Section: SectionOf(m))
                    : new TraitInfo(m.EditorId, m.Family.NameOf(m.EditorId), m.EditorId, m.Family.Category, m.Family.ExclusiveGroup, Group: m.Family.Group, Missing: m.Missing, GroupName: m.Family.GroupName, Section: SectionOf(m)),
                m.Keyword,
                m.Family.RecordTypes,
                m.Family.ExclusiveGroup is { } group ? [.. groups[group].SelectMany(k => k).Distinct().Except([m.Keyword, .. Needed(m)])] : [],
                modlist,
                Needed(m))),
        ];
    }

    // Missing: the plugin of the mod creating it that the load order lacks; null when installed
    private sealed record Member(int Order, KeywordFamily Family, string EditorId, KeywordRef Keyword, string? Missing);
}
