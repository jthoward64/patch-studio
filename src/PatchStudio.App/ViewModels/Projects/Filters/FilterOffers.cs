// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Traits;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>The values each kind of filter chip offers.</summary>
internal static class FilterOffers
{
    private static readonly IReadOnlySet<FormKey> None = new HashSet<FormKey>();

    /// <returns>The plugins that add the listed records, each with how many.</returns>
    public static IReadOnlyList<FilterOffer> Plugins(RecordCatalog catalog) =>
    [
        .. catalog.Records.GroupBy(r => r.Origin).OrderBy(g => g.Key.FileName.String, StringComparer.OrdinalIgnoreCase)
            .Select(g => new FilterOffer(FilterKinds.Plugin, g.Key.FileName, g.Key, new RowTest(row => row.Record.Origin == g.Key), g.Count())),
    ];

    public static IReadOnlyList<FilterOffer> Frameworks(IReadOnlyList<string> frameworks, FilterLookups lookups) =>
    [
        .. frameworks.Select(f => new FilterOffer(FilterKinds.Framework, f, f,
            new SetTest((s, _) => lookups.ChangedBy(s.Listed.Kind, s.Listed.Records, f), s => (s.Listed, s.Changes)))),
    ];

    /// <returns>The outfits that hold any of the listed records, each with how many; each finds its items again after the project changes.</returns>
    public static IReadOnlyList<FilterOffer> Outfits(IReadOnlyList<OutfitGroup> groups, RecordCatalog catalog, FilterLookups lookups)
    {
        var listed = catalog.Records.Select(r => r.FormKey).ToHashSet();
        return
        [
            .. groups.Select(g => (Group: g, Count: g.Items.Count(listed.Contains))).Where(g => g.Count > 0)
                .Select(g => new FilterOffer(FilterKinds.Outfit, g.Group.Label, g.Group.Outfit, new SetTest(
                    async (_, _) => (await lookups.Outfits().ConfigureAwait(false)).FirstOrDefault(o => o.Outfit == g.Group.Outfit)?.Items ?? None,
                    s => s.Changes), g.Count)),
        ];
    }

    /// <returns>The races any listed record is built for, the most built for first.</returns>
    public static IReadOnlyList<FilterOffer> Races(RaceSupport support) =>
    [
        .. support.ByRecord.Values.SelectMany(r => r).GroupBy(r => r)
            .Select(g => (Name: support.Races.GetValueOrDefault(g.Key) is { } race ? LinkChoice.Of(race) : g.Key.ToString(), Race: g.Key, Count: g.Count()))
            .OrderByDescending(r => r.Count)
            .ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
            .Select(r => new FilterOffer(FilterKinds.Race, r.Name, r.Race, new RowTest(row => row.Races?.Contains(r.Race) ?? false), r.Count)),
    ];

    /// <returns>Each slot group then each slot, picking the records that use any of its slots.</returns>
    public static IReadOnlyList<FilterOffer> Uses(IReadOnlyDictionary<int, string> slotNames, IReadOnlyList<BipedSlotGroup> groups) =>
        Slots(FilterKinds.Uses, slotNames, groups, (used, slots) => used.Overlaps(slots));

    /// <returns>Each slot group then each slot, picking the records that use no slot outside it.</returns>
    public static IReadOnlyList<FilterOffer> UsesOnly(IReadOnlyDictionary<int, string> slotNames, IReadOnlyList<BipedSlotGroup> groups) =>
        Slots(FilterKinds.UsesOnly, slotNames, groups, (used, slots) => used.Count > 0 && used.IsSubsetOf(slots));

    public static IReadOnlyList<FilterOffer> Keywords(IReadOnlyList<string> editorIds, FilterLookups lookups) =>
    [
        .. editorIds.Select(id => new FilterOffer(FilterKinds.Keyword, id, id,
            new SetTest((s, _) => lookups.Passing(s.Listed.Kind, s.Listed.Records, new HasKeyword(new RuntimeKeyword(id))), s => (s.Listed, s.Changes)))),
    ];

    public static IReadOnlyList<FilterOffer> Traits(IReadOnlyList<TraitGroup> groups, FilterLookups lookups) =>
    [
        .. groups.Select(g => new FilterOffer(FilterKinds.Traits, g.Group, g.Group,
            new SetTest((s, _) => lookups.WithTraitOf(s.Listed.Kind, s.Listed.Records, g.Group), s => (s.Listed, s.Changes)), tip: g.Name == g.Group ? null : g.Name)),
    ];

    /// <returns>Each flag, then none.</returns>
    public static IReadOnlyList<FilterOffer> Flags() =>
    [
        .. Enum.GetValues<FlagKind>().Where(f => f != FlagKind.None).Append(FlagKind.None)
            .Select(f => new FilterOffer(FilterKinds.Flag, f == FlagKind.None ? Strings.FlagUnflagged : FlagNames.Of(f), f, new RowTest(row => row.Flag == f))),
    ];

    public static IReadOnlyList<FilterOffer> Changed() => [new FilterOffer(FilterKinds.Changed, "", true, new RowTest(row => row.Edited))];

    /// <returns>The records built from the same meshes as the rows, as they are now; null with none.</returns>
    public static FilterOffer? SameMeshes(IReadOnlyList<RecordRowViewModel> rows, FilterLookups lookups)
    {
        if (new TraitsTarget(rows).Kind is not { } kind)
        {
            return null;
        }
        IReadOnlyList<RecordSummary> records = [.. rows.Select(r => r.Record)];
        var name = rows switch
        {
            [var one] => Formats.Format(Formats.RecordsSameMeshesAs, Named(one)),
            [var first, ..] => Formats.Format(Formats.RecordsSameMeshesAsMany, Named(first), rows.Count - 1),
            _ => "",
        };
        return new FilterOffer(FilterKinds.SameMeshes, name, new object(), new SetTest((s, _) => lookups.SameMeshes(kind, records, s.Textures), s => s.Textures));

        static string? Named(RecordRowViewModel row) => row.Name.Length > 0 ? row.Name : row.EditorId;
    }

    private static IReadOnlyList<FilterOffer> Slots(
        FilterKind kind, IReadOnlyDictionary<int, string> slotNames, IReadOnlyList<BipedSlotGroup> groups, Func<IReadOnlySet<int>, IReadOnlySet<int>, bool> holds)
    {
        return
        [
            .. groups.Select(g => new FilterOffer(kind, SlotNames.Group(g.Kind), g.Kind, Test(g.Slots))),
            .. slotNames.OrderBy(n => n.Key).Select(n => new FilterOffer(kind, $"{n.Key} {n.Value}", n.Key, Test(new HashSet<int> { n.Key }))),
        ];

        RowTest Test(IReadOnlySet<int> slots) => new(row => row.BipedSlots is { } used && holds(used, slots));
    }
}
