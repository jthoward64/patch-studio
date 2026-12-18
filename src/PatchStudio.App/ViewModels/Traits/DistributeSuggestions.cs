// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Core.Records.Placement;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Traits;

/// <summary>The places suggested for the selected items in the Distribute section.</summary>
internal static class DistributeSuggestions
{
    private const int Count = 6;
    private const int LikeShown = 5;

    /// <summary>Reads them from the session; the first time over the whole modlist, which takes a while.</summary>
    /// <param name="session">The project.</param>
    /// <param name="kind">The items' type.</param>
    /// <param name="records">The items.</param>
    public static IReadOnlyList<DistributeSuggestion> Of(ProjectSession session, RecordKind kind, IReadOnlyList<FormKey> records)
    {
        var catalog = session.Catalog(kind);
        var items = records.Select(catalog.Find).OfType<RecordSummary>().ToList();
        if (items.Count == 0)
        {
            return [];
        }
        if (Distribution.NpcLink(kind.Name) is not null)
        {
            return Outfits(session, kind, items);
        }
        var places = ItemPlaces.Shared(session.Places.Of(kind, items).Values, Count);
        var lists = session.Catalog(session.Records.Kind("LeveledItem"));
        var containers = session.Records.FindKind("Container") is { } container ? session.Catalog(container) : null;
        return
        [
            .. places.Select(p =>
            {
                var (summary, type) = lists.Find(p.Holder) is { } list ? (list, "LeveledItem") : (containers?.Find(p.Holder), "Container");
                var name = summary is null ? p.Holder.ToString() : LinkChoice.Of(summary);
                var line = type == "LeveledItem"
                    ? Formats.Format(Formats.DistributeSuggestedAt, name, Kind(p.Kind), p.Level)
                    : Formats.Format(Formats.DistributeSuggestedIn, name, Kind(p.Kind));
                var like = p.Like.Take(LikeShown).Select(l => catalog.Find(l) is { } found ? LinkChoice.Of(found) : l.ToString()).ToList();
                return new DistributeSuggestion(line, Formats.Format(Formats.DistributeSuggestedTip, Punctuation.List(like)), Distributions.Into(p.Holder, type, p.Level, 1));
            }),
        ];
    }

    // a join only for one outfit, so each is one plain edit
    private static IReadOnlyList<DistributeSuggestion> Outfits(ProjectSession session, RecordKind kind, List<RecordSummary> outfits)
    {
        var catalog = session.Catalog(kind);
        var listKind = session.Records.Kind("LeveledItem");
        var lists = session.Catalog(listKind);
        IEnumerable<FormKey>? Live(FormKey form) =>
            (catalog.Find(form) is { } outfit ? session.Contexts(kind, [outfit]) : lists.Find(form) is { } list ? session.Contexts(listKind, [list]) : [])
                .SingleOrDefault()?.Items?.Select(i => i.Item);
        var found = OutfitWearers.Of(session.Records, session.Places, [.. outfits.Select(o => o.FormKey)], Live, Count);
        var names = FormNames.Of(session, [.. found.Groups.Select(g => g.Group.Form), .. found.Groups.SelectMany(g => g.Like), .. found.Outfits.Select(o => o.Outfit)]);
        var game = session.Modlist.Release.ToCategory();
        return
        [
            .. found.Groups.Select(g =>
            {
                var target = new DistributionTarget(g.Group, null, Levels: g.Levels);
                return new DistributeSuggestion(DistributeText.Target(target, names, _ => null, game),
                    Formats.Format(Formats.DistributeSuggestedWearTip, Punctuation.List([.. g.Like.Take(LikeShown).Select(names)])), target);
            }),
            .. outfits.Count == 1
                ? found.Outfits.Select(o => new DistributeSuggestion(Formats.Format(Formats.DistributeSuggestedWorn, names(o.Outfit), o.Wearers),
                    Formats.Format(Formats.DistributeSuggestedJoinTip, names(o.Outfit)), null, o.Outfit))
                : [],
        ];
    }

    private static string Kind(PlaceKind kind) => kind switch
    {
        PlaceKind.Vendor => Strings.DistributeSuggestedVendor,
        PlaceKind.Container => Strings.DistributeSuggestedContainer,
        _ => Strings.DistributeSuggestedList,
    };
}
