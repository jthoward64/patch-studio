// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>The catalogue's suggestions for an armor, as Outfit Keyword Tagger's <c>Store::ArmorSuggestions</c> makes them.</summary>
/// <remarks>
/// Name rules, links from its keywords, then type rules; opposites dropped last. Rules for rings, necklaces and circlets
/// pass over an item that covers more of the body than jewellery does, such as a cape keyed as a necklace. Name rules, and
/// links from keywords only assumed for now, leave out keywords mesh shape measures on an item it can measure, so neither a
/// name nor another framework's reading of the mesh, whose meaning seldom matches, overrules mesh shape's own.
/// </remarks>
internal sealed class Suggestions(Catalog catalog, IReadOnlyDictionary<string, OutfitKeyword> keywords, IModlistContext modlist, IReadOnlySet<string> measured)
{
    private readonly NameWords[] _names = [.. catalog.NameRules.Select(r => new NameWords(r))];
    // jewellery covers almost none of the body; a cape a tenth or more
    private const double JewelleryBody = 0.03;

    private static readonly ClothFilter AnyCloth = new(ClothOpacity.Any);

    private readonly ResolvedTypeRule[] _typeRules = [.. catalog.TypeRules.Select(r => new ResolvedTypeRule(r, Forms(r.HasAny, modlist), Forms(r.AlsoAny, modlist), Forms(r.HasAll, modlist), Forms(r.HasNone, modlist)))];

    private readonly HashSet<FormKey> _jewellery = [.. Forms(["Skyrim.esm|0x10CD08", "Skyrim.esm|0x10CD09", "Skyrim.esm|0x10CD0A"], modlist)];

    /// <summary>Qualified names of the Traits of every loaded keyword a rule or link can add.</summary>
    public IReadOnlySet<string> Traits { get; } =
        catalog.NameRules.SelectMany(r => r.Add)
            .Concat(catalog.Links.SelectMany(l => l.Set ?? l.Add ?? []))
            .Concat(catalog.TypeRules.SelectMany(r => r.Add))
            .Select(id => keywords.GetValueOrDefault(id))
            .Where(k => k?.Form is not null)
            .Select(k => k!.Trait)
            .ToHashSet(StringComparer.Ordinal);

    /// <param name="record">The armor.</param>
    /// <param name="declined">Qualified Trait names the user dismissed; not offered.</param>
    /// <param name="assumed">Keywords the armor carries only because other suggestions are assumed taken.</param>
    public IReadOnlyList<(OutfitKeyword Keyword, string Reason)> For(IRecordContext record, IReadOnlySet<string> declined, IReadOnlySet<FormKey> assumed)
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

        var measurable = new Lazy<bool>(() => Measurable(record));
        bool Measured(string editorId) => measured.Contains(editorId) && measurable.Value;
        if (record.Name is { Length: > 0 } name)
        {
            var lowered = AsciiText.Lower(name);
            foreach (var words in _names)
            {
                if (words.Find(lowered) is { } word)
                {
                    words.Rule.Add.Where(k => !Measured(k)).ToList().ForEach(k => Add(k, Strings.FormatNameContains(word)));
                }
            }
        }
        foreach (var keyword in keywords.Values.Where(k => k.Form is { } form && current.Contains(form)))
        {
            foreach (var (linked, reason) in Linked(keyword.EditorId).Where(l => !assumed.Contains(keyword.Form!.Value) || !Measured(l.Keyword)))
            {
                Add(linked, Strings.FormatAlreadyHas(keyword.EditorId, reason));
            }
        }
        var rating = record.Record is IArmorGetter ? (float)(record.Field(RecordField.ArmorRating) ?? 0) : 0;
        var small = new Lazy<bool>(() => JewellerySized(record));
        foreach (var (add, reason) in TypeRules(current, rating, small))
        {
            Add(add, reason);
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

    private IEnumerable<(string Keyword, string Reason)> TypeRules(IReadOnlySet<FormKey> has, float rating, Lazy<bool> jewellerySized)
    {
        foreach (var (rule, any, also, all, none) in _typeRules)
        {
            if (any.Count > 0 && any.All(_jewellery.Contains) && any.Any(has.Contains) && !jewellerySized.Value)
            {
                continue;
            }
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

    // mesh shape reads the item's women's mesh
    private bool Measurable(IRecordContext record) => modlist.MeshShape?.Check(record, MaleFemaleGender.Female, [BodyChecks.Body]) is [_];

    // as little of the body as jewellery covers; with no mesh shape or no women's mesh, taken as so
    private bool JewellerySized(IRecordContext record) =>
        modlist.MeshShape?.Check(record, MaleFemaleGender.Female, [BodyChecks.Body]) is not [var body] || AnyCloth.Share(body) is not > JewelleryBody;

    // only keywords the load order has, as Outfit Keyword Tagger resolves them
    private static List<FormKey> Forms(IReadOnlyList<string>? references, IModlistContext modlist) =>
        [.. (references ?? []).Select(OutfitKeyword.Parse).OfType<FormKey>().Where(k => modlist.KeywordEditorId(k) is not null)];

    // a type rule with its keyword lists as the load order's forms
    private readonly record struct ResolvedTypeRule(TypeRule Rule, List<FormKey> Any, List<FormKey> Also, List<FormKey> All, List<FormKey> None);
}
