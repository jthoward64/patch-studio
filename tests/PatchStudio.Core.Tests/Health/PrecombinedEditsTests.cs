// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Health;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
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

        problem.Area.ShouldBe(ProblemArea.Records);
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

    [Fact]
    public void ACellThePrevisLayerBuiltAgainIsNoProblemUntilItsEditsChange()
    {
        using var tree = new TempTree();
        var hall = PrecombinedHall.In(tree);
        var session = Session(tree, hall, Move(hall.Baked[0]));
        Fix(session).ShouldBe(new AddToolLayer(ToolKind.Previsibine));

        Build(session, Cells(hall, 0x3000, 0x3000));

        session.PrecombinedEdits.ShouldBeNull();
        session.PrecombinedOf(hall.Baked).ShouldBeEmpty();

        session.Activate(session.Project.Layers[0].Id);
        session.Do([new AddRule(Move(hall.Baked[1]))]);
        session.PrecombinedEdits.ShouldNotBeNull().References.ShouldBe([hall.Baked[0], hall.Baked[1]], ignoreOrder: true);
        Fix(session).ShouldBe(new RerunLayer("previs"));
        session.Undo();
        session.PrecombinedEdits.ShouldBeNull();

        session.Edit(p => LayerOperations.SetEnabled(p, "previs", false));
        Fix(session).ShouldBe(new AddToolLayer(ToolKind.Previsibine));
    }

    [Fact]
    public void ACellWhosePrevisAloneWasBuiltAndEditsAboveThePrevisLayerStayAProblem()
    {
        using var tree = new TempTree();
        var hall = PrecombinedHall.In(tree);
        var session = Session(tree, hall, Move(hall.Baked[0]));

        Build(session, Cells(hall, PrecombinedHall.Combined, 0x3000));
        session.PrecombinedEdits.ShouldNotBeNull().References.ShouldBe([hall.Baked[0]]);
        Fix(session).ShouldBe(new OpenLayerSettings("previs", "ProjectCells"));

        session.Rerun("previs", Step(session, Cells(hall, 0x3000, 0x3000)));
        session.PrecombinedEdits.ShouldBeNull();
        session.AddLayer(id => new RulesLayer(id, "Above", EspWriter.Id));
        session.Do([new AddRule(Move(hall.Baked[1]))]);
        session.PrecombinedEdits.ShouldNotBeNull().References.ShouldBe([hall.Baked[1]]);
    }

    private static FindingAction? Fix(ProjectSession session) => ProjectProblems.Of(session).ShouldHaveSingleItem().Finding.Action;

    private static void Build(ProjectSession session, Fallout4Mod built) => session.Generate("previs", Step(session, built));

    // what a previs layer's run leaves
    private static GeneratedStep Step(ProjectSession session, Fallout4Mod built)
    {
        var again = session.Project.Layers.Any(l => l.Id == "previs") ? "previs" : null;
        var folder = LayerFolder.In(session.LayerRoot);
        var written = folder.Beside("written");
        var file = Path.Combine(written, "Previsibine.esp");
        built.WriteToBinary(file);
        var files = LayerFiles.Take(new Dictionary<string, WrittenFile> { ["Previsibine.esp"] = new(file) }, written, folder, TestContext.Current.CancellationToken);
        var run = new LayerRun(ToolGenerator.Of(ToolKind.Previsibine), "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch) { Inputs = session.NewLayerInputs(again) };
        return new GeneratedStep("Previs", EspWriter.Id, run, []) { Files = files };
    }

    private static Fallout4Mod Cells(PrecombinedHall hall, ushort combined, ushort previs)
    {
        var index = new RecordResolver(hall.Data, RecordKinds.For(GameRelease.Fallout4)).ReferencesAsync().Result;
        var mod = new Fallout4Mod(ModKey.FromFileName("Previsibine.esp"), Fallout4Release.Fallout4);
        var cell = new Cell(index.Find(hall.Loose)!.Cell, Fallout4Release.Fallout4) { Flags = Cell.Flag.IsInteriorCell, PreCombinedFilesTimestamp = combined, PreVisFilesTimestamp = previs };
        mod.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [cell] }] });
        return mod;
    }

    private static Edit Move(FormKey reference) => new(reference, new SetField(RecordField.PositionX, 100));

    private static ProjectSession Session(TempTree tree, PrecombinedHall hall, params Edit[] edits)
    {
        var session = new ProjectSession(hall.Data, Project.Of([]), tree.Path("project"), []);
        session.Do([.. edits.Select(e => new AddRule(e))]);
        return session;
    }
}
