// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>The catalogue's suggestions for an armor, as Outfit Keyword Tagger's <c>Store::ArmorSuggestions</c> makes them.</summary>
/// <remarks>Name rules, links from its keywords, type rules, then what those suggest in turn; opposites dropped last.</remarks>
internal sealed class Suggestions(Catalog catalog, IReadOnlyDictionary<string, OutfitKeyword> keywords, IModlistContext modlist)
{
    private const int FollowUpPasses = 8;

    private readonly NameWords[] _names = [.. catalog.NameRules.Select(r => new NameWords(r))];
    private readonly ResolvedTypeRule[] _typeRules = [.. catalog.TypeRules.Select(r => new ResolvedTypeRule(r, Forms(r.HasAny, modlist), Forms(r.AlsoAny, modlist), Forms(r.HasAll, modlist), Forms(r.HasNone, modlist)))];

    /// <param name="record">The armor.</param>
    /// <param name="declined">Qualified Trait names the user dismissed: not offered, and assumed absent for follow-ups.</param>
    public IReadOnlyList<(OutfitKeyword Keyword, string Reason)> For(IRecordContext record, IReadOnlySet<string> declined)
    {
        var current = record.Keywords;
        var found = new List<(OutfitKeyword Keyword, string Reason)>();
        void Add(string editorId, string reason)
        {
            if (keywords.TryGetValue(editorId, out var keyword) && keyword.Form is { } form && !current.Contains(form) && !found.Any(f => f.Keyword == keyword))
            {
                found.Add((keyword, reason));
            }
        }

        if (record.Name is { Length: > 0 } name)
        {
            var lowered = NameWords.LowerAscii(name);
            foreach (var words in _names)
            {
                if (words.Find(lowered) is { } word)
                {
                    words.Rule.Add.ToList().ForEach(k => Add(k, $"Name contains \"{word}\""));
                }
            }
        }
        foreach (var keyword in keywords.Values.Where(k => k.Form is { } form && current.Contains(form)))
        {
            foreach (var (linked, reason) in Linked(keyword.EditorId))
            {
                Add(linked, $"Already has {keyword.EditorId} - {reason}");
            }
        }
        var rating = (record.Record as IArmorGetter)?.ArmorRating ?? 0;
        foreach (var (add, reason) in TypeRules(current, rating))
        {
            Add(add, reason);
        }

        // bounded: each pass looks only at what the one before added
        var assumed = current.ToHashSet();
        var done = 0;
        for (var pass = 0; pass < FollowUpPasses && done < found.Count; pass++)
        {
            var end = found.Count;
            var fresh = found.Skip(done).Take(end - done).Where(f => !declined.Contains(f.Keyword.Trait)).ToList();
            assumed.UnionWith(fresh.Select(f => f.Keyword.Form!.Value));
            foreach (var (keyword, _) in fresh)
            {
                foreach (var (linked, reason) in Linked(keyword.EditorId))
                {
                    Add(linked, $"With {keyword.EditorId} - {reason}");
                }
            }
            foreach (var (add, reason) in TypeRules(assumed, rating))
            {
                Add(add, $"With the suggestions above - {reason}");
            }
            done = end;
        }
        return [.. DropOpposed(found, current).Where(f => !declined.Contains(f.Keyword.Trait))];
    }

    // a suggestion goes when its opposite is on the armor, or it is the second of a pair whose first is suggested
    private List<(OutfitKeyword Keyword, string Reason)> DropOpposed(List<(OutfitKeyword Keyword, string Reason)> found, IReadOnlySet<FormKey> current)
    {
        var listed = found.Select(f => f.Keyword.EditorId).ToHashSet(StringComparer.Ordinal);
        return
        [
            .. found.Where(f => !catalog.Opposites.Where(p => p.Count == 2).Any(pair =>
            {
                var isFirst = pair[0] == f.Keyword.EditorId;
                var isSecond = pair[1] == f.Keyword.EditorId;
                if (!isFirst && !isSecond)
                {
                    return false;
                }
                var other = isFirst ? pair[1] : pair[0];
                return (keywords.TryGetValue(other, out var o) && o.Form is { } form && current.Contains(form)) || (isSecond && listed.Contains(pair[0]));
            })),
        ];
    }

    private IEnumerable<(string Keyword, string Reason)> Linked(string editorId) =>
        catalog.Links
            .Where(l => (l.Set ?? l.When ?? []).Contains(editorId))
            .SelectMany(l => (l.Set ?? l.Add ?? []).Select(k => (k, l.Reason ?? "")))
            .Where(k => k.k != editorId);

    private IEnumerable<(string Keyword, string Reason)> TypeRules(IReadOnlySet<FormKey> has, float rating)
    {
        foreach (var (rule, any, also, all, none) in _typeRules)
        {
            // a list asked for with no loaded keyword can never match
            if ((rule.HasAny is { Count: > 0 } && any.Count == 0) || (rule.AlsoAny is { Count: > 0 } && also.Count == 0))
            {
                continue;
            }
            if ((any.Count == 0 && all.Count == 0)
                || (any.Count > 0 && !any.Any(has.Contains))
                || (also.Count > 0 && !also.Any(has.Contains))
                || !all.All(has.Contains)
                || none.Any(has.Contains)
                || rating < (rule.MinRating ?? 0))
            {
                continue;
            }
            foreach (var add in rule.Add)
            {
                yield return (add, rule.Reason ?? "");
            }
        }
    }

    // only keywords the load order has, as Outfit Keyword Tagger resolves them
    private static List<FormKey> Forms(IReadOnlyList<string>? references, IModlistContext modlist) =>
        [.. (references ?? []).Select(OutfitKeyword.Parse).OfType<FormKey>().Where(k => modlist.KeywordEditorId(k) is not null)];

    // a type rule with its keyword lists as the load order's forms
    private readonly record struct ResolvedTypeRule(TypeRule Rule, List<FormKey> Any, List<FormKey> Also, List<FormKey> All, List<FormKey> None);
}
