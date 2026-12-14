// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Tests.ReadBack;

public sealed class BosReadBackTests
{
    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void SwapsWholeTransformsScalesAndStartingDisabledReadBackAsTheSameChanges()
    {
        var chair = _master.Furniture.AddNew("Chair");
        var stool = _master.Furniture.AddNew("Stool");
        var cell = new Cell(_master.GetNextFormKey(), SkyrimRelease.SkyrimSE) { EditorID = "InnCell", Flags = Cell.Flag.IsInteriorCell };
        _master.Cells.Records.Add(new CellBlock
        {
            GroupType = GroupTypeEnum.InteriorCellBlock,
            SubBlocks = [new CellSubBlock { GroupType = GroupTypeEnum.InteriorCellSubBlock, Cells = [cell] }],
        });
        var swapped = Place(cell, chair);
        var moved = Place(cell, chair);
        var hidden = Place(cell, chair);
        (IMajorRecordGetter, Change)[] edits =
        [
            (swapped, new SetLink(RecordLink.BaseObject, stool.FormKey)),
            (swapped, new SetField(RecordField.Scale, 1.5)),
            (moved, new SetField(RecordField.PositionX, 5)),
            (moved, new SetField(RecordField.PositionY, -2)),
            (moved, new SetField(RecordField.PositionZ, 7)),
            (moved, new SetField(RecordField.RotationX, 0)),
            (moved, new SetField(RecordField.RotationY, 0)),
            (moved, new SetField(RecordField.RotationZ, Math.PI / 2)),
            (hidden, new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true)),
        ];
        var readBack = new WriterReadBack("bos", () => new TestModlist(GameRelease.SkyrimSE, _master));

        readBack.Write(edits);

        readBack.ShouldExpandAsWritten(edits);
    }

    private PlacedObject Place(Cell cell, Furniture furniture)
    {
        var placed = new PlacedObject(_master.GetNextFormKey(), SkyrimRelease.SkyrimSE) { Base = new FormLinkNullable<IPlaceableObjectGetter>(furniture.FormKey) };
        cell.Temporary.Add(placed);
        return placed;
    }
}
