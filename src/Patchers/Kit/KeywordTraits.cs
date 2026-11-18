// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

public static class KeywordTraits
{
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
        return
        [
            .. members.OrderBy(m => m.Order).ThenBy(m => m.EditorId, StringComparer.Ordinal).Select(m => new KeywordTrait(
                m.Family.Notes?.GetValueOrDefault(m.EditorId) is { } note
                    ? new TraitInfo(m.EditorId, note.Name, $"{note.Description} ({m.EditorId})", m.Family.Category, m.Family.ExclusiveGroup, Group: m.Family.Group)
                    : new TraitInfo(m.EditorId, DisplayNames.FromEditorId(m.Family.Stem(m.EditorId), m.Family.Prefix), m.EditorId, m.Family.Category, m.Family.ExclusiveGroup, Group: m.Family.Group),
                new KeywordForm(m.Keyword),
                m.Family.RecordTypes,
                m.Family.ExclusiveGroup is { } group ? [.. groups[group].Where(k => k != m.Keyword)] : [],
                modlist)),
        ];
    }
}
