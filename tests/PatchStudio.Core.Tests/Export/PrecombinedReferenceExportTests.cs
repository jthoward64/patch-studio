// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Export;

public sealed class PrecombinedReferenceExportTests
{
    [Fact]
    public void AnEditedReferenceKeepsItsOldDateAndItsCellTheCombinedMeshesItIsPartOf()
    {
        using var tree = new TempTree();
        var hall = PrecombinedHall.In(tree);
        var session = new ProjectSession(hall.Data, Project.Of([]), tree.Path("project"), []);
        var (moved, scaled, swapped, disabled) = (hall.Baked[0], hall.Baked[1], hall.Baked[2], hall.Baked[3]);

        var replay = session.Do(
        [
            new AddRule(new Edit(moved, new SetField(RecordField.PositionX, 100))),
            new AddRule(new Edit(scaled, new SetField(RecordField.Scale, 2))),
            new AddRule(new Edit(swapped, new SetLink(RecordLink.BaseObject, hall.Crate))),
            new AddRule(new Edit(disabled, new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true))),
        ]);
        var result = session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Refs");

        replay.Problems.ShouldBeEmpty();
        result.Problems.ShouldBeEmpty();
        using var patch = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Refs.esp"), Fallout4Release.Fallout4);
        // the source's own forms sit at another index here, so ids copied as they were would name other forms
        patch.ModHeader.MasterReferences.Select(m => m.Master).ShouldBe([PrecombinedHall.Base]);
        var placed = patch.EnumerateMajorRecords<IPlacedObjectGetter>().ToDictionary(p => p.FormKey);
        placed.Keys.ShouldBe(hall.Baked, ignoreOrder: true);
        placed[moved].Position.X.ShouldBe(100f);
        placed[scaled].Scale.ShouldBe(2f);
        placed[swapped].Base.FormKey.ShouldBe(hall.Crate);
        (placed[disabled].MajorRecordFlagsRaw & 0x800).ShouldBe(0x800);
        placed.Values.ShouldAllBe(p => p.VersionControl == PrecombinedHall.Placed);
        var cell = patch.EnumerateMajorRecords<ICellGetter>().ShouldHaveSingleItem();
        (cell.PreCombinedFilesTimestamp, cell.PreVisFilesTimestamp).ShouldBe((PrecombinedHall.Combined, PrecombinedHall.Previs));
        cell.CombinedMeshes.ShouldBe([PrecombinedHall.Mesh]);
        cell.CombinedMeshReferences.ShouldNotBeNull().Select(r => (r.Reference.FormKey, r.CombinedMesh)).ShouldBe(hall.InMesh.Select(r => (r, PrecombinedHall.Mesh)));
        cell.PhysicsReferences.ShouldNotBeNull().Select(r => r.FormKey).ShouldBe([moved]);
    }
}
