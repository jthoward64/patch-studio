// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Kid;

/// <summary>A filter field as KID's <c>DistributableFilterSet</c> reads and checks it (BaseFilters.cpp:9-219).</summary>
/// <param name="modlist">Resolves forms and keywords.</param>
/// <param name="created">Keywords KID creates, by lowercase editor ID, with the spelling it creates them with.</param>
/// <param name="recordType">The record type the line distributes to.</param>
/// <param name="editorIds">Whether such a record's editor ID exists in game.</param>
internal sealed class KidFilterField(IModlistContext modlist, IReadOnlyDictionary<string, string> created, string recordType, bool editorIds)
{
    // the types KID looks through to an effect for keywords
    private static readonly HashSet<string> Carriers = ["Armor", "Weapon", "Ingestible", "Scroll", "Spell", "ObjectEffect", "Ingredient", "Book"];

    private readonly List<KidMention> _mentions = [];
    private KidRelatedForms? _related;

    /// <summary>The keywords and partial strings of the entries KID keeps.</summary>
    public IReadOnlyList<KidMention> Mentions => _mentions;

    /// <summary>Whether a filter looks through to the effect a record carries.</summary>
    public bool SeesEffects { get; private set; }

    /// <summary>The field's filter; null for none.</summary>
    public RuleFilter? Filter { get; private set; }

    /// <summary>Index keys one of which a record must have; null when there are none to index by.</summary>
    public IReadOnlyList<KidKey>? Required { get; private set; }

    /// <summary>Lowercase partial strings one of which a record's texts must hold, when there are no exact entries; null when there are none to index by.</summary>
    public IReadOnlyList<string>? Needles { get; private set; }

    // an entry read: the filter, the index key it can be found by, and the keyword or partial string it names
    private readonly record struct Found(RuleFilter Filter, KidKey? Key = null, KidKeyword? Keyword = null, string? Partial = null)
    {
        public IEnumerable<KidMention> Mentions(bool negated, int group) => Keyword is null && Partial is null ? [] : [new KidMention(Keyword, Partial, negated, group)];
    }

    /// <summary>Reads the field.</summary>
    /// <returns>Why KID skips the line; null when it does not.</returns>
    public UnreadReason? Read(string field)
    {
        if (field.Length == 0 || field.Equals("NONE", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }
        List<RuleFilter> groups = [];
        var hadGroups = false;
        List<RuleFilter> excluded = [];
        List<RuleFilter> exact = [];
        List<RuleFilter> partial = [];
        List<KidKey>? keys = [];
        List<KidKey>? groupKeys = [];
        List<string> needles = [];
        var indexable = true;
        var hadExact = false;
        var hadExcluded = false;
        foreach (var piece in field.Split(',').Select(p => p.Trim()).Where(p => p.Length > 0 && !p.Equals("NONE", StringComparison.OrdinalIgnoreCase)))
        {
            if (piece.Contains('+', StringComparison.Ordinal))
            {
                hadGroups = true;
                List<RuleFilter> members = [];
                List<KidMention> mentions = [];
                KidKey? groupKey = null;
                var valid = true;
                foreach (var member in piece.Split('+').Select(m => m.Trim()).Where(m => m.Length > 0))
                {
                    var (negated, isPartial, text) = Prefixes(member);
                    if (Entry(text, isPartial) is not { } entry)
                    {
                        valid = false;
                        continue;
                    }
                    members.Add(negated ? new Negated(entry.Filter) : entry.Filter);
                    mentions.AddRange(entry.Mentions(negated, groups.Count + 1));
                    // a record the group matches has every member it does not negate
                    groupKey ??= negated ? null : entry.Key;
                }
                // an AND group with an entry KID drops is dropped whole; one of no entries, only a '+', always holds (BaseFilters.cpp:30-41, 113)
                if (valid)
                {
                    groups.Add(new AllOf(members));
                    _mentions.AddRange(mentions);
                    if (groupKey is { } key)
                    {
                        groupKeys?.Add(key);
                    }
                    else
                    {
                        groupKeys = null;
                    }
                }
                continue;
            }
            var (exclusion, partialEntry, rest) = Prefixes(piece);
            var read = Entry(rest, partialEntry);
            _mentions.AddRange(read?.Mentions(exclusion, 0) ?? []);
            if (exclusion)
            {
                hadExcluded = true;
                if (read is not null)
                {
                    excluded.Add(read.Value.Filter);
                }
            }
            else if (partialEntry)
            {
                if (read is not null)
                {
                    partial.Add(read.Value.Filter);
                    // a model path or an empty string cannot narrow which records to try
                    indexable &= read.Value.Filter is not (FrameworkFilter or TextMatches { Source: TextSource.Model }) && rest.Length > 0;
                    needles.Add(AsciiText.Lower(rest));
                }
            }
            else
            {
                hadExact = true;
                if (read is { } found)
                {
                    exact.Add(found.Filter);
                    if (found.Key is { } key)
                    {
                        keys?.Add(key);
                    }
                    else
                    {
                        keys = null;
                    }
                }
            }
        }
        if ((hadExact && exact.Count == 0) || (hadExcluded && excluded.Count == 0) || (hadGroups && groups.Count == 0))
        {
            return UnreadReason.Skipped(Strings.InvalidFilters);
        }
        if (groups.Count == 0 && excluded.Count == 0 && exact.Count == 0 && partial.Count == 0)
        {
            return hadGroups || hadExact || hadExcluded ? UnreadReason.Skipped(Strings.InvalidFilters) : null;
        }
        var or = excluded.Count + exact.Count + partial.Count == 0
            ? null
            : new AllOf(
            [
                new Negated(new AnyOf(excluded)),
                .. exact.Count > 0 ? [new AnyOf(exact)] : Array.Empty<RuleFilter>(),
                .. partial.Count > 0 ? [new AnyOf(partial)] : Array.Empty<RuleFilter>(),
            ]);
        Filter = new AllOf([.. groups.Count > 0 ? [new AnyOf(groups)] : Array.Empty<RuleFilter>(), .. or is null ? [] : new[] { or }]);
        // a record the line matches matches one of its groups and one of its exact entries
        Required = exact.Count > 0 && keys is not null ? keys : groups.Count > 0 ? groupKeys : null;
        Needles = Required is null && exact.Count == 0 && partial.Count > 0 && indexable ? needles : null;
        return null;
    }

    // a leading '-' then a leading '*' (BaseFilters.cpp:9-23)
    private static (bool Negated, bool Partial, string Text) Prefixes(string entry)
    {
        var negated = entry is ['-', ..];
        var rest = negated ? entry[1..] : entry;
        var partial = rest is ['*', ..];
        return (negated, partial, partial ? rest[1..] : rest);
    }

    // null for an entry KID drops; throws for one KID cannot parse
    private Found? Entry(string text, bool partial)
    {
        // an entry holding .nif is sanitized as a path and, ending in .nif, compared with the lowered model (BaseFilters.cpp:18-20, BaseFilters.h:35,
        // ItemData.cpp:32-40, 240-262); one that does not end in it is left undecided
        if (text.Contains(".nif", StringComparison.OrdinalIgnoreCase))
        {
            var path = KidModelPath.Sanitize(text);
            return path.EndsWith(".nif", StringComparison.Ordinal)
                ? new Found(new TextMatches(TextSource.Model, partial ? TextMatch.Contains : TextMatch.Equals, path, TextCase.AsciiInsensitive))
                : new Found(new FrameworkFilter(KidFramework.Id, "model", text));
        }
        if (partial)
        {
            var needle = AsciiText.Lower(text);
            return new Found(new AnyOf(
            [
                .. editorIds ? [new TextMatches(TextSource.EditorId, TextMatch.Contains, needle, TextCase.AsciiInsensitive)] : Array.Empty<RuleFilter>(),
                new TextMatches(TextSource.Name, TextMatch.Contains, needle, TextCase.AsciiInsensitive),
                new TextMatches(TextSource.KeywordEditorIds, TextMatch.Contains, needle, TextCase.AsciiInsensitive),
            ]), Partial: needle);
        }
        switch (KidReference.Parse(text, modlist) ?? throw new FormatException($"no form ID in {text}"))
        {
            case KidReference.Form { Key: null }:
                return null;
            case KidReference.Form { Key: { } form }:
                return Form(form);
            case KidReference.RuntimeId runtime when runtime.Resolve(modlist) is { } form:
                return Form(form);
            case KidReference.RuntimeId runtime:
                return new Found(new FrameworkFilter(KidFramework.Id, "runtimeFormId", runtime.Text));
            case KidReference.Name { IsPlugin: true } plugin:
                return modlist.ActivePlugin(plugin.Text) is not null
                    ? new Found(new DefinedIn(plugin.Text, TextCase.AsciiInsensitive), KidKey.Of(KidKeyKind.Plugin, AsciiText.Lower(plugin.Text)))
                    : null;
            case KidReference.Name name when modlist.FindKeyword(name.Text) is { } keyword:
                return Keyword(new KidKeyword(keyword, null), KidKey.Of(keyword));
            case KidReference.Name name when GameEditorIds.For(modlist).Find(name.Text) is { } form:
                return Form(form);
            case KidReference.Name name when created.TryGetValue(AsciiText.Lower(name.Text), out var spelling):
                return Keyword(new KidKeyword(null, spelling), KidKey.Of(KidKeyKind.Runtime, AsciiText.Lower(spelling)));
            case KidReference.Name name:
                var lower = AsciiText.Lower(name.Text);
                var effect = KidEffectNames.Read(name.Text, recordType);
                return new Found(new AnyOf(
                [
                    .. editorIds ? [new TextMatches(TextSource.EditorId, TextMatch.Equals, lower, TextCase.AsciiInsensitive)] : Array.Empty<RuleFilter>(),
                    new TextMatches(TextSource.Name, TextMatch.Equals, lower, TextCase.AsciiInsensitive),
                    .. effect is null ? Array.Empty<RuleFilter>() : [effect],
                ]), effect is null ? KidKey.Of(KidKeyKind.Text, lower) : null);
            default:
                return null;
        }
    }

    // null for a form of a type KID does not filter by
    private Found? Form(FormKey form)
    {
        if (modlist.KeywordEditorId(form) is not null)
        {
            return Keyword(new KidKeyword(form, null), KidKey.Of(form));
        }
        _related ??= new KidRelatedForms(modlist, recordType, k => Holding(new KidKeyword(k, null)));
        return _related.TypeOf(form) switch
        {
            (true, null) => null,
            (_, KidRelatedForms.Keyword) => Keyword(new KidKeyword(form, null), KidKey.Of(form)),
            (_, { } type) when _related.Of(form, type) is { } related => new Found(new AnyOf([new FormIs(form), related])),
            _ => new Found(new FormIs(form), KidKey.Of(form)),
        };
    }

    private Found Keyword(KidKeyword keyword, KidKey key) => new(Holding(keyword), key, keyword);

    // the record holds the keyword, else the effect it carries does (ItemData.cpp:62-79)
    private RuleFilter Holding(KidKeyword keyword)
    {
        var holds = new HasKeyword(keyword.Ref);
        if (!Carriers.Contains(recordType))
        {
            return holds;
        }
        SeesEffects = true;
        return new AnyOf([holds, new EffectHasKeyword(keyword.Ref)]);
    }
}
