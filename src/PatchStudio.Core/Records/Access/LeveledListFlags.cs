// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Records.Access;

/// <summary>The flags of a leveled list's LVLF byte, which every leveled list type holds alike in game.</summary>
internal static class LeveledListFlags
{
    /// <summary>Adds the flags to a leveled list type, read and written as bits of its flags whether or not Mutagen names them for the type.</summary>
    /// <param name="members">The type's flags.</param>
    /// <param name="get">Reads its flags.</param>
    /// <param name="set">Writes its flags.</param>
    /// <param name="kinds">The flags the game has.</param>
    public static void Add<TGetter, TSetter>(AccessTable<RecordFlagKind, bool?, bool>.Members<TGetter, TSetter> members, Func<TGetter, int> get, Action<TSetter, int> set, params RecordFlagKind[] kinds)
        where TGetter : class, IMajorRecordGetter
        where TSetter : class, TGetter, IMajorRecord
    {
        foreach (var kind in kinds)
        {
            var bit = Bit(kind);
            members.Add(kind, r => (get(r) & bit) != 0, (r, on) => set(r, on ? get(r) | bit : get(r) & ~bit));
        }
    }

    private static int Bit(RecordFlagKind kind) => kind switch
    {
        RecordFlagKind.CalculateFromAllLevels => 1,
        RecordFlagKind.CalculateForEachItem => 2,
        RecordFlagKind.UseAll => 4,
        RecordFlagKind.SpecialLoot => 8,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };
}
