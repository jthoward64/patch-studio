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

    /// <summary>A Trait per keyword in the load order that a family contains; the first family to contain one wins.</summary>
    /// <remarks>Of keywords sharing an editor ID, only the one that wins it in the load order is offered.</remarks>
    /// <param name="modlist">Where the keywords come from.</param>
    /// <param name="families">In order of precedence.</param>
    /// <param name="defines">Which plugins' keywords to offer.</param>
    public static IReadOnlyList<KeywordTrait> Build(IModlistContext modlist, IReadOnlyList<KeywordFamily> families, Func<ModKey, bool> defines)
    {
        var members = new List<(int Order, KeywordFamily Family, string EditorId, FormKey Keyword)>();
        foreach (var keyword in modlist.Keywords.Where(k => defines(k.ModKey)))
        {
            var editorId = FormRefs.UniqueEditorId(modlist, keyword);
            var order = editorId is null ? -1 : families.Index().FirstOrDefault(f => f.Item.Contains(editorId, keyword.ModKey, modlist.KeywordType(keyword)), (-1, null!)).Index;
            if (order >= 0)
            {
                members.Add((order, families[order], editorId!, keyword));
            }
        }
        var groups = members.Where(m => m.Family.ExclusiveGroup is not null)
            .ToLookup(m => m.Family.ExclusiveGroup, m => m.Keyword);
        // the part of its family each keyword of a split family would be listed under, kept where enough keywords share it
        var parts = members.Where(m => m.Family.SplitAfter is not null)
            .ToDictionary(m => m.Keyword, m => m.Family.WordOf(m.EditorId) is { } word ? $"{Split(m.Family)}: {word}" : null);
        var shared = parts.Values.OfType<string>().CountBy(p => p).Where(p => p.Value >= SplitAtLeast).Select(p => p.Key).ToHashSet(StringComparer.Ordinal);
        bool Other((int Order, KeywordFamily Family, string EditorId, FormKey Keyword) m) =>
            m.Family.SplitAfter is not null && !(parts[m.Keyword] is { } part && shared.Contains(part));
        string CategoryOf((int Order, KeywordFamily Family, string EditorId, FormKey Keyword) m) =>
            m.Family.SplitAfter is null ? m.Family.Category : Other(m) ? Strings.FormatCategoryOther(Split(m.Family)) : parts[m.Keyword]!;
        return
        [
            .. members.OrderBy(m => m.Order).ThenBy(Other).ThenBy(m => m.EditorId, StringComparer.Ordinal).Select(m => new KeywordTrait(
                m.Family.Notes?.GetValueOrDefault(m.EditorId) is { } note
                    ? new TraitInfo(m.EditorId, note.Name, $"{note.Description} ({m.EditorId})", CategoryOf(m), m.Family.ExclusiveGroup, Group: m.Family.Group, GroupName: m.Family.GroupName)
                    : new TraitInfo(m.EditorId, DisplayNames.FromEditorId(m.Family.Stem(m.EditorId), m.Family.Prefix), m.EditorId, CategoryOf(m), m.Family.ExclusiveGroup, Group: m.Family.Group, GroupName: m.Family.GroupName),
                new KeywordForm(m.Keyword),
                m.Family.RecordTypes,
                m.Family.ExclusiveGroup is { } group ? [.. groups[group].Where(k => k != m.Keyword)] : [],
                modlist)),
        ];
    }
}
