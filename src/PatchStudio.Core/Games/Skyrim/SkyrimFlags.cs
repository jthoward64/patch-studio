// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records.Access;

namespace PatchStudio.Core.Games.Skyrim;

internal static class SkyrimFlags
{
    public static readonly FlagTable Table = Build();

    private static FlagTable Build()
    {
        var table = new FlagTable();
        table.Of<IPlacedObjectGetter, IPlacedObject>().Add(RecordFlagKind.InitiallyDisabled, FlagTable.StartsDisabled, FlagTable.StartDisabled);
        table.Of<IPlacedNpcGetter, IPlacedNpc>().Add(RecordFlagKind.InitiallyDisabled, FlagTable.StartsDisabled, FlagTable.StartDisabled);
        RecordFlagKind[] leveled = [RecordFlagKind.CalculateFromAllLevels, RecordFlagKind.CalculateForEachItem, RecordFlagKind.UseAll, RecordFlagKind.SpecialLoot];
        LeveledListFlags.Add(table.Of<ILeveledItemGetter, ILeveledItem>(), l => (int)l.Flags, (l, v) => l.Flags = (LeveledItem.Flag)v, leveled);
        LeveledListFlags.Add(table.Of<ILeveledNpcGetter, ILeveledNpc>(), l => (int)l.Flags, (l, v) => l.Flags = (LeveledNpc.Flag)v, leveled);
        LeveledListFlags.Add(table.Of<ILeveledSpellGetter, ILeveledSpell>(), l => (int)l.Flags, (l, v) => l.Flags = (LeveledSpell.Flag)v, leveled);
        // a flag is a cell's when Mutagen's cell flags name it
        var cells = table.Of<ICellGetter, ICell>();
        foreach (var kind in Enum.GetValues<RecordFlagKind>())
        {
            if (Enum.TryParse<Cell.Flag>(kind.ToString(), out var bit))
            {
                cells.Add(kind, c => c.Flags.HasFlag(bit), (c, on) => c.Flags = on ? c.Flags | bit : c.Flags & ~bit);
            }
        }
        return table;
    }
}
