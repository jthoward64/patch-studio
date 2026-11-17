// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>Outfit Keyword Tagger's suggestions for an armor: name rules, links from its keywords, type rules, then what those suggest in turn.</summary>
internal sealed class Suggestions(Catalog catalog, IReadOnlyDictionary<string, OktKeyword> keywords, IModlistContext modlist)
{
    private const int FollowUpPasses = 8;

    public IReadOnlyList<OktKeyword> For(IRecordContext record)
    {
        var current = record.Keywords;
        var found = new List<OktKeyword>();
        void Add(string editorId)
        {
            if (keywords.TryGetValue(editorId, out var keyword) && keyword.Form is { } form && !current.Contains(form) && !found.Contains(keyword))
            {
                found.Add(keyword);
            }
        }

        if (record.Name is { Length: > 0 } name)
        {
            foreach (var rule in catalog.NameRules.Where(r => NameWords.Find(name, r) is not null))
            {
                rule.Add.ToList().ForEach(Add);
            }
        }
        foreach (var keyword in keywords.Values.Where(k => k.Form is { } form && current.Contains(form)))
        {
            Linked(keyword.EditorId).ToList().ForEach(Add);
        }
        var rating = (record.Record as IArmorGetter)?.ArmorRating ?? 0;
        TypeRules(current, rating).ToList().ForEach(Add);

        // bounded: each pass looks only at what the one before added
        var assumed = current.ToHashSet();
        var done = 0;
        for (var pass = 0; pass < FollowUpPasses && done < found.Count; pass++)
        {
            var end = found.Count;
            assumed.UnionWith(found.Skip(done).Select(k => k.Form!.Value));
            foreach (var keyword in found.Skip(done).Take(end - done).ToList())
            {
                Linked(keyword.EditorId).ToList().ForEach(Add);
            }
            TypeRules(assumed, rating).ToList().ForEach(Add);
            done = end;
        }
        return found;
    }

    private IEnumerable<string> Linked(string editorId) =>
        catalog.Links
            .Where(l => (l.Set ?? l.When ?? []).Contains(editorId))
            .SelectMany(l => l.Set ?? l.Add ?? [])
            .Where(k => k != editorId);

    private IEnumerable<string> TypeRules(IReadOnlySet<FormKey> has, float rating)
    {
        foreach (var rule in catalog.TypeRules)
        {
            var any = Forms(rule.HasAny);
            var also = Forms(rule.AlsoAny);
            // a list asked for with no loaded keyword can never match
            if ((rule.HasAny is { Count: > 0 } && any.Count == 0) || (rule.AlsoAny is { Count: > 0 } && also.Count == 0))
            {
                continue;
            }
            var all = Forms(rule.HasAll);
            if ((any.Count == 0 && all.Count == 0)
                || (any.Count > 0 && !any.Any(has.Contains))
                || (also.Count > 0 && !also.Any(has.Contains))
                || !all.All(has.Contains)
                || Forms(rule.HasNone).Any(has.Contains)
                || rating < (rule.MinRating ?? 0))
            {
                continue;
            }
            foreach (var add in rule.Add)
            {
                yield return add;
            }
        }
    }

    // only keywords the load order has, as Outfit Keyword Tagger resolves them
    private List<FormKey> Forms(IReadOnlyList<string>? references) =>
        [.. (references ?? []).Select(OktKeyword.Parse).OfType<FormKey>().Where(k => modlist.KeywordEditorId(k) is not null)];
}
