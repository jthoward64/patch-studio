// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

/// <summary>A leveled list's flag byte set whole, as a runtime patcher's switches set it.</summary>
public static class LeveledListFlagBits
{
    /// <summary>Skyrim's flags, from the lowest bit.</summary>
    public static IReadOnlyList<RecordFlagKind> Skyrim { get; } =
        [RecordFlagKind.CalculateFromAllLevels, RecordFlagKind.CalculateForEachItem, RecordFlagKind.UseAll, RecordFlagKind.SpecialLoot];

    /// <summary>Fallout 4's flags, from the lowest bit.</summary>
    public static IReadOnlyList<RecordFlagKind> Fallout4 { get; } = [RecordFlagKind.CalculateFromAllLevels, RecordFlagKind.CalculateForEachItem, RecordFlagKind.UseAll];

    /// <summary>Each flag on or off as the byte holds it.</summary>
    /// <param name="bits">The byte.</param>
    /// <param name="kinds">The game's flags, from the lowest bit.</param>
    public static IEnumerable<Change> Set(int bits, IReadOnlyList<RecordFlagKind> kinds) => kinds.Select((kind, i) => new SetRecordFlag(kind, (bits & (1 << i)) != 0));
}
