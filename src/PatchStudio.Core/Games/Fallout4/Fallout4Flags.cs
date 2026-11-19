// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records.Access;

namespace PatchStudio.Core.Games.Fallout4;

internal static class Fallout4Flags
{
    public static readonly FlagTable Table = Build();

    private static FlagTable Build()
    {
        var table = new FlagTable();
        table.Of<IPlacedObjectGetter, IPlacedObject>().Add(RecordFlagKind.InitiallyDisabled, FlagTable.StartsDisabled, FlagTable.StartDisabled);
        table.Of<IPlacedNpcGetter, IPlacedNpc>().Add(RecordFlagKind.InitiallyDisabled, FlagTable.StartsDisabled, FlagTable.StartDisabled);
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
