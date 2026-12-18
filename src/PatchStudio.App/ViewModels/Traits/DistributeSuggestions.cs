// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Patching;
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
                return new DistributeSuggestion(p.Holder, type, p.Level, line, Formats.Format(Formats.DistributeSuggestedTip, Punctuation.List(like)));
            }),
        ];
    }

    private static string Kind(PlaceKind kind) => kind switch
    {
        PlaceKind.Vendor => Strings.DistributeSuggestedVendor,
        PlaceKind.Container => Strings.DistributeSuggestedContainer,
        _ => Strings.DistributeSuggestedList,
    };
}
