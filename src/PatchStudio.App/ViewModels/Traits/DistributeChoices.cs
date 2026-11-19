// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Traits;

/// <summary>What the Distribute section offers to give records to, for one place.</summary>
internal static class DistributeChoices
{
    // how many of the groups installed rules test for most are offered above the rest
    private const int Common = 20;

    /// <summary>Reads them from the session, which takes a while on a large load order.</summary>
    /// <param name="session">The project.</param>
    /// <param name="kind">The records' type.</param>
    /// <param name="place">Where they are given.</param>
    /// <returns>For a group of NPCs: the game's named groups, those installed rules test for most, then every faction, race, class and keyword.</returns>
    public static IReadOnlyList<(DistributePick Pick, string Label)> Of(ProjectSession session, RecordKind kind, DistributionPlace place) => place == DistributionPlace.Npcs
        ? Groups(session)
        : [.. Distributables.Targets(session.Modlist.Release, kind, place).SelectMany(type => Records(session, type, place))];

    private static List<(DistributePick, string)> Groups(ProjectSession session)
    {
        var game = session.Modlist.Release.ToCategory();
        var common = session.NpcGroups().Take(Common).ToList();
        var names = FormNames.Of(session, common.Select(c => c.Group.Form));
        return
        [
            .. NamedNpcGroups.For(game).Where(n => session.Modlist.IsRecordType(n.Group.Form, "Faction") == true).Select(n => (Pick(n.Group), DistributeText.Named(n.Name))),
            .. common.Select(c => (Pick(c.Group), Formats.Format(Formats.DistributeCommon, names(c.Group.Form), DistributeText.Kind(c.Group.Kind), c.Rules))),
            .. Enum.GetValues<NpcGroupKind>().SelectMany(k => session.Records.FindKind(k.ToString()) is { } found
                ? LinkChoices.Of(session.Catalog(found).Records).Select(c => (Pick(new NpcGroup(k, c.Form!.Value)), Formats.Format(Formats.DistributeKindLabel, c.Label, DistributeText.Kind(k))))
                : []),
        ];
    }

    // worn item lists are those outfits draw from, named with the outfits
    private static IEnumerable<(DistributePick, string)> Records(ProjectSession session, string type, DistributionPlace place)
    {
        if (session.Records.FindKind(type) is not { } kind)
        {
            return [];
        }
        var catalog = session.Catalog(kind);
        if (place == DistributionPlace.Worn && type == "LeveledItem")
        {
            return Outfits.Lists(session)
                .Select(l => (new DistributePick(null, Into: l.Key, IntoType: type),
                    Formats.Format(Formats.DistributeWornList, catalog.Find(l.Key) is { } list ? LinkChoice.Of(list) : l.Key.ToString(), string.Join(", ", l.Value))))
                .OrderBy(c => c.Item2, StringComparer.CurrentCultureIgnoreCase);
        }
        return LinkChoices.Of(catalog.Records).Select(c => (new DistributePick(null, Into: c.Form, IntoType: type), c.Label));
    }

    private static DistributePick Pick(NpcGroup group) => new(null, group);
}
