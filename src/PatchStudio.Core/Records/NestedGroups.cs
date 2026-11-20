// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records;

/// <summary>The top-level groups Mutagen reads the records of a type nested in other records from.</summary>
internal static class NestedGroups
{
    private static readonly RecordType Cells = new("CELL");
    private static readonly RecordType Worldspaces = new("WRLD");
    private static readonly RecordType Topics = new("DIAL");
    private static readonly RecordType Quests = new("QUST");

    // as each game's generated EnumerateMajorRecords walks them
    private static readonly Dictionary<(GameCategory, string), IReadOnlySet<RecordType>> Holding = new()
    {
        [(GameCategory.Skyrim, "Cell")] = new HashSet<RecordType> { Cells, Worldspaces },
        [(GameCategory.Skyrim, "Landscape")] = new HashSet<RecordType> { Cells, Worldspaces },
        [(GameCategory.Skyrim, "NavigationMesh")] = new HashSet<RecordType> { Cells, Worldspaces },
        [(GameCategory.Skyrim, "DialogResponses")] = new HashSet<RecordType> { Topics },
        [(GameCategory.Fallout4, "Cell")] = new HashSet<RecordType> { Cells, Worldspaces },
        [(GameCategory.Fallout4, "Landscape")] = new HashSet<RecordType> { Cells, Worldspaces },
        [(GameCategory.Fallout4, "NavigationMesh")] = new HashSet<RecordType> { Cells, Worldspaces },
        [(GameCategory.Fallout4, "DialogTopic")] = new HashSet<RecordType> { Quests },
        [(GameCategory.Fallout4, "DialogBranch")] = new HashSet<RecordType> { Quests },
        [(GameCategory.Fallout4, "DialogResponses")] = new HashSet<RecordType> { Quests },
        [(GameCategory.Fallout4, "Scene")] = new HashSet<RecordType> { Quests },
    };

    /// <returns>Null for a type not known to be nested only there.</returns>
    public static IReadOnlySet<RecordType>? Of(GameRelease release, RecordKind kind) => Holding.GetValueOrDefault((release.ToCategory(), kind.Name));
}
