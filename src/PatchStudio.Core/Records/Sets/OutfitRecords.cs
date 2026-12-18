// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Records.Sets;

/// <summary>An outfit to make: its editor ID and what it holds.</summary>
public sealed record TakenOutfit(string EditorId, IReadOnlyList<FormKey> Pieces);

public static class OutfitRecords
{
    /// <summary>The actions making each outfit an Outfit record of the project's own holding its pieces, in one step.</summary>
    /// <param name="project">The project as it stands, whose free IDs they take.</param>
    /// <param name="release">The project's game.</param>
    /// <param name="outfits">The outfits.</param>
    /// <returns>The outfits' FormKeys, in order, and the actions.</returns>
    public static (IReadOnlyList<FormKey> Made, IReadOnlyList<ProjectAction> Actions) Plan(Project project, GameRelease release, IReadOnlyList<TakenOutfit> outfits)
    {
        ArgumentNullException.ThrowIfNull(outfits);
        var ids = StableAllocator.For(project, release);
        List<FormKey> made = [];
        List<ProjectAction> actions = [];
        foreach (var outfit in outfits)
        {
            var (record, created) = NewRecords.Plan(ids, "Outfit", outfit.EditorId, null, new Dictionary<RecordLink, FormKey>());
            made.Add(record);
            actions.AddRange(created);
            actions.AddRange(outfit.Pieces.Select(p => new AddRule(new Edit(record, new DistributeItem(p)))));
        }
        return (made, actions);
    }
}
