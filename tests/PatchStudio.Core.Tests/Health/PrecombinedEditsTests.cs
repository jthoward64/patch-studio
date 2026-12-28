// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Health;
using PatchStudio.Core.Health;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Health;

public sealed class PrecombinedEditsTests
{
    public static TheoryData<Change> Looks =>
    [
        new SetField(RecordField.PositionX, 9), new AddToField(RecordField.RotationZ, 1), new MultiplyField(RecordField.Scale, 2),
        new SetLink(RecordLink.BaseObject, null), new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true), new CarryField("Rotation"),
    ];

    [Theory]
    [MemberData(nameof(Looks), DisableDiscoveryEnumeration = true)]
    public void AChangeToTheLookOfAReferenceInAPrecombinedMeshIsAProblem(Change change)
    {
        using var tree = new TempTree();
        var hall = PrecombinedHall.In(tree);
        var session = Session(tree, hall, new Edit(hall.Baked[0], change));

        var problem = ProjectProblems.Of(session).ShouldHaveSingleItem();

        problem.Area.ShouldBe(Contract.Projects.ProblemArea.Records);
        problem.Finding.Level.ShouldBe(HealthLevel.Warning);
        problem.Finding.Problem.ShouldBe(new PrecombinedEdits([hall.Baked[0]], 1));
        problem.Finding.Subjects.ShouldBe([new RecordSubject(hall.Baked[0], "PlacedObject")]);
    }

    [Fact]
    public void EveryReferenceIsInOneProblemWhichGoesWithTheEdits()
    {
        using var tree = new TempTree();
        var hall = PrecombinedHall.In(tree);
        var session = Session(tree, hall, [.. hall.Baked.Select(b => Move(b)), new Edit(hall.Baked[0], new SetField(RecordField.Scale, 2))]);

        session.PrecombinedEdits.ShouldNotBeNull().References.ShouldBe(hall.Baked, ignoreOrder: true);
        session.PrecombinedEdits.ShouldNotBeNull().Cells.ShouldBe(1);
        session.Undo();
        session.PrecombinedEdits.ShouldBeNull();
    }

    [Fact]
    public void AReferenceInNoMeshAndOneTheGameDropsTheMeshesOverAreNoProblem()
    {
        using var tree = new TempTree();
        var hall = PrecombinedHall.In(tree);

        Session(tree, hall, Move(hall.Loose), Move(hall.Newer), Move(hall.Undated)).PrecombinedEdits.ShouldBeNull();
    }

    [Fact]
    public void AReferenceAnotherPluginAddsStaysInTheMeshWhateverItsDate()
    {
        using var tree = new TempTree();
        var hall = PrecombinedHall.In(tree, annex: true);

        Session(tree, hall, Move(hall.Annexed!.Value)).PrecombinedEdits.ShouldBe(new PrecombinedEdits([hall.Annexed.Value], 1));
    }

    private static Edit Move(FormKey reference) => new(reference, new SetField(RecordField.PositionX, 100));

    private static ProjectSession Session(TempTree tree, PrecombinedHall hall, params Edit[] edits)
    {
        var session = new ProjectSession(hall.Data, Project.Of([]), tree.Path("project"), []);
        session.Do([.. edits.Select(e => new AddRule(e))]);
        return session;
    }
}
