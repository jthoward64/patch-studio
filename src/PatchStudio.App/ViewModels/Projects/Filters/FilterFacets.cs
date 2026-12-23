// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Traits;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>Each kind of filter's facet: what the listed records hold of it and the values on offer.</summary>
internal static class FilterFacets
{
    /// <param name="lookups">What the facets ask of the session.</param>
    /// <param name="slotNames">What the game's biped slots are for.</param>
    /// <param name="slotGroups">The game's slots grouped by the part of the body they cover.</param>
    /// <param name="measured">Told how many rows a filter measuring them has looked at, off the UI thread.</param>
    /// <returns>A facet for each kind; none for one the session cannot answer.</returns>
    public static IReadOnlyDictionary<FilterKind, IFacet> For(
        FilterLookups lookups, IReadOnlyDictionary<int, string> slotNames, IReadOnlyList<BipedSlotGroup> slotGroups, Action<int, int>? measured = null)
    {
        // keywords, Traits and frameworks come from one read of the records as the project leaves them, which is costly over many records
        var facts = new SharedRead<RecordFacts>((s, stop) => lookups.Facts(s.Listed.Kind, s.Listed.Records, stop), s => (s.Listed, s.Changes));
        var slots = SlotValues(slotNames, slotGroups);
        var facets = new Dictionary<FilterKind, IFacet>
        {
            [FilterKinds.Plugin] = new KindFacet((f, s) => Task.FromResult(Plugins(f, s.Listed)), s => s.Listed),
            [FilterKinds.Framework] = FromFacts(facts, FilterKinds.Framework, r => r.Frameworks, r => r?.Frameworks),
            [FilterKinds.Outfit] = new KindFacet(async (f, s) => Outfits(f, await lookups.Outfits().ConfigureAwait(false), s.Listed), s => (s.Listed, s.OutfitChanges)),
            [FilterKinds.Race] = new KindFacet(async (f, s) => Races(f, await RacesOf(lookups, s.Listed).ConfigureAwait(false)), s => s.Listed),
            [FilterKinds.Uses] = FromRows(row => row.BipedSlots is { Count: > 0 } used ? slots.Where(v => used.Overlaps(v.Slots)).Select(v => v.Key) : [],
                f => [.. slots.Select(v => new RecordOffer(FilterKinds.Uses, v.Name, v.Key, new FacetTest(f, v.Key), terms: v.Terms))]),
            [FilterKinds.UsesOnly] = FromRows(row => row.BipedSlots is { Count: > 0 } used ? slots.Where(v => used.IsSubsetOf(v.Slots)).Select(v => v.Key) : [],
                _ => [.. slots.Select(v => new RecordOffer(FilterKinds.UsesOnly, v.Name, v.Key, new SlotTest(v.Slots, only: true), terms: v.Terms))]),
            [FilterKinds.Keyword] = FromFacts(facts, FilterKinds.Keyword, r => r.Keywords, r => r?.Keywords),
            [FilterKinds.Traits] = new KindFacet(async (f, s) => TraitGroups(f, await facts.Read(s).ConfigureAwait(false)), s => (s.Listed, s.Changes), costly: true),
            [FilterKinds.Trait] = new KindFacet(async (f, s) => Traits(f, await facts.Read(s).ConfigureAwait(false)), s => (s.Listed, s.Changes), costly: true),
            [FilterKinds.Named] = FromRows(row => row.Name.Length > 0 ? Yes : [], f => [new RecordOffer(FilterKinds.Named, "", true, new FacetTest(f, true))]),
            [FilterKinds.Flag] = FromRows(row => Flags[row.Flag], f => [.. Enum.GetValues<FlagKind>().Where(k => k != FlagKind.None).Append(FlagKind.None)
                .Select(k => (Flag: k, Name: k == FlagKind.None ? Strings.FlagUnflagged : FlagNames.Of(k)))
                .Select(k => new RecordOffer(FilterKinds.Flag, k.Name, k.Flag, new FacetTest(f, k.Flag), terms: Terms(k.Name)))]),
            [FilterKinds.Playable] = FromRows(row => row.Playable == true ? Yes : [], f => [new RecordOffer(FilterKinds.Playable, "", true, new FacetTest(f, true))]),
            [FilterKinds.Changed] = FromRows(row => row.Edited ? Yes : [], f => [new RecordOffer(FilterKinds.Changed, "", true, new FacetTest(f, true))]),
        };
        if (lookups.PoorFit is { } poorFit)
        {
            // offered without being read, as finding the records with it is what takes long
            RecordOffer Worn(MaleFemaleGender sex, string name) => new(
                FilterKinds.PoorFit, name, sex, new MeasuredTest(FilterKinds.PoorFit, (kind, records, cancel) => poorFit(kind, records, sex, cancel), measured ?? ((_, _) => { })),
                tip: Strings.ChipPoorFitTip, terms: Terms(name), counted: false);
            var facet = new Facet(new Dictionary<FormKey, IReadOnlySet<object>>(), [Worn(MaleFemaleGender.Female, Strings.OutfitWomen), Worn(MaleFemaleGender.Male, Strings.OutfitMen)]);
            facets[FilterKinds.PoorFit] = new KindFacet((_, _) => Task.FromResult(facet), _ => true);
        }
        return facets;
    }

    private static readonly object[] Yes = [true];

    private static readonly Dictionary<FlagKind, object[]> Flags = Enum.GetValues<FlagKind>().ToDictionary(k => k, k => new object[] { k });

    // a value worth offering whatever the records hold, read off the rows as they are marked; read again only once a row's values change, not each
    // time the rows are made again, each list of rows read once
    private static KindFacet FromRows(Func<RecordRowViewModel, IEnumerable<object>> keys, Func<IFacet, IReadOnlyList<FilterOffer>> offers)
    {
        var read = new System.Runtime.CompilerServices.ConditionalWeakTable<IReadOnlyList<RecordRowViewModel>, RowValues>();
        RowValues Of(FilterScope s) => read.GetValue(s.Rows, rows => new RowValues(Held(rows, keys)));
        return new((f, s) => Task.FromResult(new Facet(Of(s).Held, offers(f))), Of);
    }

    // rows holding none left out, and rows holding the same values sharing one set
    private static Dictionary<FormKey, IReadOnlySet<object>> Held(IReadOnlyList<RecordRowViewModel> rows, Func<RecordRowViewModel, IEnumerable<object>> keys)
    {
        var shared = new Dictionary<IReadOnlySet<object>, IReadOnlySet<object>>(ValueSets.Comparer);
        var held = new Dictionary<FormKey, IReadOnlySet<object>>();
        var scratch = new HashSet<object>();
        foreach (var row in rows)
        {
            scratch.Clear();
            foreach (var key in keys(row))
            {
                scratch.Add(key);
            }
            if (scratch.Count == 0)
            {
                continue;
            }
            if (!shared.TryGetValue(scratch, out var same))
            {
                same = scratch.ToHashSet();
                shared[same] = same;
            }
            held[row.Record.FormKey] = same;
        }
        return held;
    }

    private static KindFacet FromFacts(
        SharedRead<RecordFacts> facts, FilterKind kind, Func<RecordFacts, IReadOnlyDictionary<FormKey, IReadOnlySet<string>>> held,
        Func<PossibleFacts?, IReadOnlyDictionary<FormKey, IReadOnlySet<string>>?> possible) =>
        new(async (f, s) =>
        {
            var read = await facts.Read(s).ConfigureAwait(false);
            return new Facet(
                Keys(held(read)),
                [
                    .. held(read).Values.Concat(possible(read.Possible)?.Values ?? []).SelectMany(v => v).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)
                        .Select(v => new RecordOffer(kind, v, v, new FacetTest(f, v))),
                ],
                possible(read.Possible) is { } may ? Keys(may) : null);
        }, s => (s.Listed, s.Changes), costly: true);

    private static Dictionary<FormKey, IReadOnlySet<object>> Keys(IReadOnlyDictionary<FormKey, IReadOnlySet<string>> held) =>
        held.ToDictionary(r => r.Key, r => (IReadOnlySet<object>)r.Value.ToHashSet<object>());

    private static Facet Plugins(IFacet facet, RecordCatalog catalog)
    {
        // one set for each plugin, shared by its records
        var of = catalog.Records.Select(r => r.Origin).Distinct().ToDictionary(p => p, p => (IReadOnlySet<object>)new HashSet<object> { p });
        return Plugins(facet, catalog, of);
    }

    private static Facet Plugins(IFacet facet, RecordCatalog catalog, Dictionary<ModKey, IReadOnlySet<object>> of) => new(
        catalog.Records.ToDictionary(r => r.FormKey, r => of[r.Origin]),
        [.. catalog.Records.Select(r => r.Origin).Distinct().OrderBy(p => p.FileName.String, StringComparer.OrdinalIgnoreCase)
            .Select(p => new RecordOffer(FilterKinds.Plugin, p.FileName, p, new FacetTest(facet, p)))]);

    private static Facet Outfits(IFacet facet, IReadOnlyList<OutfitGroup> groups, RecordCatalog catalog)
    {
        var listed = catalog.Records.Select(r => r.FormKey).ToHashSet();
        List<OutfitGroup> holding = [.. groups.Where(g => g.Items.Any(listed.Contains))];
        return new Facet(
            holding.SelectMany(g => g.Items.Where(listed.Contains).Select(i => (Item: i, g.Outfit))).GroupBy(p => p.Item)
                .ToDictionary(g => g.Key, g => (IReadOnlySet<object>)g.Select(p => (object)p.Outfit).ToHashSet()),
            [.. holding.Select(g => new RecordOffer(FilterKinds.Outfit, g.Label, g.Outfit, new FacetTest(facet, g.Outfit)))]);
    }

    // each raced type's records read as their own type
    private static async Task<RaceSupport> RacesOf(FilterLookups lookups, RecordCatalog listed)
    {
        var read = await Task.WhenAll(listed.Records.GroupBy(listed.KindOf).Where(g => g.Key.Raced).Select(g => lookups.Races(g.Key, [.. g]))).ConfigureAwait(false);
        return new RaceSupport(
            read.SelectMany(r => r.ByRecord).DistinctBy(r => r.Key).ToDictionary(r => r.Key, r => r.Value),
            read.SelectMany(r => r.Races).DistinctBy(r => r.Key).ToDictionary(r => r.Key, r => r.Value));
    }

    private static Facet Races(IFacet facet, RaceSupport support) => new(
        support.ByRecord.ToDictionary(r => r.Key, r => (IReadOnlySet<object>)r.Value.Select(k => (object)k).ToHashSet()),
        [
            .. support.ByRecord.Values.SelectMany(r => r).Distinct()
                .Select(race => (Race: race, Summary: support.Races.GetValueOrDefault(race)))
                .Select(r => (r.Race, Name: r.Summary is { } summary ? LinkChoice.Of(summary) : r.Race.ToString(), r.Summary))
                .OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
                .Select(r => new RecordOffer(FilterKinds.Race, r.Name, r.Race, new FacetTest(facet, r.Race),
                    terms: [r.Name, .. new[] { r.Summary?.Name, r.Summary?.EditorId }.OfType<string>()])),
        ]);

    private static Facet TraitGroups(IFacet facet, RecordFacts facts)
    {
        var groupOf = facts.Applying.ToDictionary(t => t.QualifiedName, t => t.Group);
        return new Facet(
            Groups(facts.Traits),
            [
                .. facts.Applying.DistinctBy(t => t.Group).OrderBy(t => t.Group, StringComparer.OrdinalIgnoreCase)
                    .Select(t => new RecordOffer(FilterKinds.Traits, t.Group, t.Group, new FacetTest(facet, t.Group), tip: t.GroupName == t.Group ? null : t.GroupName)),
            ],
            facts.Possible is { } possible ? Groups(possible.Traits) : null);

        Dictionary<FormKey, IReadOnlySet<object>> Groups(IReadOnlyDictionary<FormKey, IReadOnlySet<string>> held) =>
            held.ToDictionary(r => r.Key, r => (IReadOnlySet<object>)r.Value.Select(t => groupOf.GetValueOrDefault(t)).OfType<object>().ToHashSet());
    }

    private static Facet Traits(IFacet facet, RecordFacts facts) => new(
        Keys(facts.Traits),
        [.. facts.Applying.Select(t => new RecordOffer(FilterKinds.Trait, t.Name, t.QualifiedName, new FacetTest(facet, t.QualifiedName), section: t.Group))],
        facts.Possible is { } possible ? Keys(possible.Traits) : null);

    private static IReadOnlyList<SlotValue> SlotValues(IReadOnlyDictionary<int, string> slotNames, IReadOnlyList<BipedSlotGroup> groups) =>
    [
        .. groups.Select(g => new SlotValue(SlotNames.Group(g.Kind), g.Kind, g.Slots, Terms(SlotNames.Group(g.Kind)))),
        .. slotNames.OrderBy(n => n.Key).Select(n => new SlotValue($"{n.Key} {n.Value}", n.Key, new HashSet<int> { n.Key },
            [$"{n.Key} {n.Value}", n.Key.ToString(System.Globalization.CultureInfo.InvariantCulture), .. Terms(n.Value)])),
    ];

    // its own words, and the English they translate
    private static IReadOnlyList<string> Terms(string name) => InvariantText.Of(name) is { } english ? [name, english] : [name];

    private sealed record SlotValue(string Name, object Key, IReadOnlySet<int> Slots, IReadOnlyList<string> Terms);
}
