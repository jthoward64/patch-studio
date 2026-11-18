// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class NewLocationTests
{
    [Fact]
    public void AsksForAnEditorIdOfLettersDigitsAndUnderscoresThatNoOtherLocationHas()
    {
        var town = new RecordSummary(FormKey.Factory("000800:Base.esm"), "TownLocation", "Town", [ModKey.FromFileName("Base.esm")]);
        var asked = new NewLocationViewModel([town], cells: 0);

        (asked.Problem, asked.CanCreate, asked.Cells).ShouldBe((Strings.NewLocationEditorIdMissing, false, null));
        asked.EditorId = "My Place";
        asked.Problem.ShouldBe(Strings.NewLocationEditorIdInvalid);
        asked.EditorId = "townlocation";
        asked.Problem.ShouldBe(Strings.NewLocationEditorIdTaken);
        asked.EditorId = " PS_Camp ";
        (asked.Problem, asked.CanCreate).ShouldBe((null, true));
        asked.Parents.Select(p => p.Label).ShouldBe([Strings.EditLinkNone, "Town (TownLocation)"]);
        (asked.GivenName, asked.GivenParent).ShouldBe((null, null));
        asked.Name = " Camp ";
        asked.Parent = asked.Parents[1];
        (asked.GivenName, asked.GivenParent).ShouldBe(("Camp", town.FormKey));
        new NewLocationViewModel([], cells: 3).Cells.ShouldBe(string.Format(System.Globalization.CultureInfo.CurrentCulture, Formats.NewLocationCells, 3));
    }

    [Fact]
    public Task CreatesALocationForTheCellsActedOnAndOneOnItsOwnThatTheLocationListShowsAndUndoTakesAway() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var mod = game.Mod("Hamlet");
        var hold = mod.Locations.AddNew("HoldLocation");
        hold.Name = "The Hold";
        var inn = new Cell(mod) { EditorID = "Inn", Flags = Cell.Flag.IsInteriorCell };
        var shack = new Cell(mod) { EditorID = "Shack", Flags = Cell.Flag.IsInteriorCell };
        mod.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [inn, shack] }] });
        mod.Armors.AddNew("Filler");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var answers = new Queue<(string EditorId, string Name, bool Parent)>([("PS_Hamlet", "Hamlet", true), ("PS_Camp", "Camp", false)]);
        NewLocationViewModel? lastAsked = null;
        using var handler = project.AskNewLocation.RegisterHandler(context =>
        {
            var (editorId, name, parent) = answers.Dequeue();
            (context.Input.EditorId, context.Input.Name) = (editorId, name);
            context.Input.Parent = parent ? context.Input.Parents.Single(p => p.Form == hold.FormKey) : null;
            lastAsked = context.Input;
            context.SetOutput(true);
        });
        project.Records!.Kind = project.Records.Kinds.Single(k => k.Name == "Cell");
        await Ui.Until(() => project.Records.Rows.Select(r => r.Record.EditorId).Order().SequenceEqual(["Inn", "Shack"]), "the cells to be listed").ConfigureAwait(true);
        project.Records.ShowsCells.ShouldBeTrue();
        ProjectSetup.Select(project, [.. project.Records.Rows]);

        await project.Records.NewLocation.Execute(project.Records.Rows[0]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Replay.Edits.Count(e => e.Edit.Change is SetLink { Link: RecordLink.Location }) == 2, "both cells in the new location").ConfigureAwait(true);

        var hamlet = ProjectRecords.Next([]);
        lastAsked!.Cells.ShouldNotBeNull();
        project.Session!.Replay.Edits.Select(e => e.Edit).ShouldBe(
        [
            new Edit(hamlet, new SetName("Hamlet")),
            new Edit(hamlet, new SetLink(RecordLink.ParentLocation, hold.FormKey)),
            new Edit(inn.FormKey, new SetLink(RecordLink.Location, hamlet)),
            new Edit(shack.FormKey, new SetLink(RecordLink.Location, hamlet)),
        ], ignoreOrder: true);
        project.Records.Kind = project.Records.Kinds.Single(k => k.Name == "Location");
        await Ui.Until(() => ProjectSetup.Listed(project).Order().SequenceEqual(["Hamlet", "The Hold"]), "the new location listed by its name").ConfigureAwait(true);
        project.Records.ShowsCells.ShouldBeFalse();
        await project.NewLocation.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => ProjectSetup.Listed(project).Order().SequenceEqual(["Camp", "Hamlet", "The Hold"]), "the location made on its own, listed at once").ConfigureAwait(true);
        lastAsked.Cells.ShouldBeNull();
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => ProjectSetup.Listed(project).Order().SequenceEqual(["Hamlet", "The Hold"]), "undo to take the camp away").ConfigureAwait(true);
    });
}
