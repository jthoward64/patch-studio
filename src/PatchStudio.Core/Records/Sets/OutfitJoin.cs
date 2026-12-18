// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Records.Sets;

/// <summary>An outfit as the project leaves it.</summary>
/// <param name="Form">The outfit.</param>
/// <param name="EditorId">Its editor ID.</param>
/// <param name="Parts">The armors and leveled lists it holds.</param>
public sealed record WornOutfit(FormKey Form, string EditorId, IReadOnlyList<FormKey> Parts);

/// <summary>Joins an outfit to a worn one as an alternative, so the worn one's wearers wear either.</summary>
public static class OutfitJoin
{
    /// <summary>The editor ID of the list picking among a worn outfit's alternatives.</summary>
    public static string Alternatives(string editorId) => editorId + "Alternatives";

    /// <summary>
    /// The actions, in one step: the worn outfit comes to hold one list picking its own pieces as they stand, or the other's;
    /// joined before, that list gains the other. The other comes to hold its parts as one list giving them all, shared with the
    /// worn one, unless it holds one already.
    /// </summary>
    /// <param name="project">The project as it stands, whose free IDs they take.</param>
    /// <param name="release">The project's game.</param>
    /// <param name="worn">The outfit worn.</param>
    /// <param name="other">The outfit joined to it.</param>
    /// <param name="made">A record of the project's own by editor ID; null for none.</param>
    /// <param name="givesAll">Whether a record is a leveled list giving all it holds.</param>
    public static IReadOnlyList<ProjectAction> Plan(
        Project project, GameRelease release, WornOutfit worn, WornOutfit other, Func<string, FormKey?> made, Func<FormKey, bool> givesAll)
    {
        ArgumentNullException.ThrowIfNull(worn);
        ArgumentNullException.ThrowIfNull(other);
        ArgumentNullException.ThrowIfNull(made);
        ArgumentNullException.ThrowIfNull(givesAll);
        var ids = StableAllocator.For(project, release);
        List<ProjectAction> actions = [];
        FormKey List(string editorId, IEnumerable<FormKey> entries, bool all)
        {
            var (key, created) = NewRecords.Plan(ids, "LeveledItem", editorId, null, new Dictionary<RecordLink, FormKey>());
            actions.AddRange(created);
            actions.AddRange(entries.Select(e => new AddRule(new Edit(key, new DistributeItem(e)))));
            if (all)
            {
                actions.Add(new AddRule(new Edit(key, new SetRecordFlag(RecordFlagKind.UseAll, true))));
            }
            return key;
        }
        void Hold(FormKey outfit, FormKey list) =>
            actions.AddRange([new AddRule(new Edit(outfit, new ClearItems())), new AddRule(new Edit(outfit, new DistributeItem(list)))]);

        var joining = other.Parts is [var single] && givesAll(single) ? single : List(other.EditorId + "All", other.Parts, all: true);
        if (joining != (other.Parts is [var held] ? held : default))
        {
            Hold(other.Form, joining);
        }
        if (worn.Parts is [var picking] && made(Alternatives(worn.EditorId)) == picking)
        {
            actions.Add(new AddRule(new Edit(picking, new DistributeItem(joining))));
            return actions;
        }
        var own = List(worn.EditorId + "Own", worn.Parts, all: true);
        Hold(worn.Form, List(Alternatives(worn.EditorId), [own, joining], all: false));
        return actions;
    }
}
