// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records.Sets;

namespace PatchStudio.Core.Records.Placement;

/// <summary>A leveled list of the project's own holding items, added to broad loot lists.</summary>
public static class LootSubList
{
    /// <summary><c>LItem</c> and the words the items' editor IDs share, or the first's whole when they share none.</summary>
    /// <param name="items">The items' editor IDs.</param>
    public static string Name(IReadOnlyList<string?> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var shared = SetWords.Shared(items);
        return "LItem" + (shared.Length > 0 ? shared : SetWords.Shared([.. items.Take(1)]));
    }

    /// <summary>The actions making the list, each item in it at level 1, and adding it to each loot list at the level, in one step.</summary>
    /// <param name="project">The project as it stands, whose free IDs it takes.</param>
    /// <param name="release">The project's game.</param>
    /// <param name="editorId">The list's editor ID.</param>
    /// <param name="items">The items.</param>
    /// <param name="lists">The loot lists.</param>
    /// <param name="level">The level it is added at.</param>
    public static (FormKey Made, IReadOnlyList<ProjectAction> Actions) Plan(
        Project project, GameRelease release, string editorId, IReadOnlyList<FormKey> items, IReadOnlyList<FormKey> lists, short level)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(lists);
        var (record, created) = NewRecords.Plan(StableAllocator.For(project, release), "LeveledItem", editorId, null, new Dictionary<RecordLink, FormKey>());
        return (record,
        [
            .. created,
            .. items.Select(i => new AddRule(new Edit(record, new DistributeItem(i)))),
            .. lists.Select(l => new AddRule(new Edit(l, new DistributeItem(record, level)))),
        ]);
    }
}
