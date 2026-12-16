// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class NewRecordTests
{
    private static readonly RecordKind Location = RecordKinds.For(GameRelease.SkyrimSE).Single(k => k.Name == "Location");
    private static readonly RecordKind Outfit = RecordKinds.For(GameRelease.SkyrimSE).Single(k => k.Name == "Outfit");

    [Fact]
    public void AsksForAnEditorIdOfLettersDigitsAndUnderscoresThatNoOtherRecordOfItsTypeHasAndANameOnlyForATypeThatTakesOne()
    {
        var town = new RecordSummary(FormKey.Factory("000800:Base.esm"), "TownLocation", "Town", [ModKey.FromFileName("Base.esm")]);
        var parent = new NewRecordLink(RecordLink.ParentLocation, [town]);
        var asked = new NewRecordViewModel(Location, [town], [parent], cells: 0);

        asked.Title.ShouldBe(Strings.NewRecordKindLocation);
        (asked.Problem, asked.CanCreate, asked.Cells).ShouldBe((Strings.NewRecordEditorIdMissing, false, null));
        asked.EditorId = "My Place";
        asked.Problem.ShouldBe(Strings.NewRecordEditorIdInvalid);
        asked.EditorId = "townlocation";
        asked.Problem.ShouldBe(Strings.NewRecordEditorIdTaken);
        asked.EditorId = " PS_Camp ";
        (asked.Problem, asked.CanCreate).ShouldBe((null, true));
        parent.Label.ShouldBe(Strings.EditParentLocation);
        parent.Choices.Select(p => p.Label).ShouldBe([Strings.EditLinkNone, "Town (TownLocation)"]);
        (asked.GivenName, asked.GivenLinks.Count).ShouldBe((null, 0));
        asked.Name = " Camp ";
        parent.Picked = parent.Choices[1];
        asked.GivenName.ShouldBe("Camp");
        asked.GivenLinks.ShouldBe(new Dictionary<RecordLink, FormKey> { [RecordLink.ParentLocation] = town.FormKey });
        new NewRecordViewModel(Location, [], [], cells: 3).Cells.ShouldBe(string.Format(System.Globalization.CultureInfo.CurrentCulture, Formats.NewLocationCells, 3));
        var outfit = new NewRecordViewModel(Outfit, [], [], cells: 0) { Name = "Ignored", EditorId = "TownLocation" };
        (outfit.Kind.Named, outfit.GivenName, outfit.Problem).ShouldBe((false, null, null));
    }

    [Fact]
    public Task CreatesALocationForTheCellsActedOnUnderItsParentAndOneOnItsOwnFromTheRecordListThatSelectsItAndUndoTakesAway() => Headless.Run(async () =>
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
        NewRecordViewModel? lastAsked = null;
        using var handler = project.AskNewRecord.RegisterHandler(context =>
        {
            var (editorId, name, parent) = answers.Dequeue();
            (context.Input.EditorId, context.Input.Name) = (editorId, name);
            var link = context.Input.Links.ShouldHaveSingleItem();
            link.Picked = parent ? link.Choices.Single(p => p.Form == hold.FormKey) : null;
            lastAsked = context.Input;
            context.SetOutput(true);
        });
        project.Records!.Kind = project.Records.Kinds.Single(k => k.Name == "Cell");
        await Ui.Until(() => project.Records.Rows.Select(r => r.Record.EditorId).Order().SequenceEqual(["Inn", "Shack"]), "the cells to be listed").ConfigureAwait(true);
        project.Records.ShowsCells.ShouldBeTrue();
        ((System.Windows.Input.ICommand)project.Records.NewRecord).CanExecute(null).ShouldBeFalse();
        ProjectSetup.Select(project, [.. project.Records.Rows]);

        await project.Records.NewLocation.Execute(project.Records.Rows[0]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Replay.Edits.Count(e => e.Edit.Change is SetLink { Link: RecordLink.Location }) == 2, "both cells in the new location").ConfigureAwait(true);

        var hamlet = project.Session!.Project.Active!.Created.Single(c => c.EditorId == "PS_Hamlet").Record;
        lastAsked!.Kind.Name.ShouldBe("Location");
        lastAsked.Cells.ShouldNotBeNull();
        project.Session!.Replay.Edits.Select(e => e.Edit).ShouldBe(
        [
            new Edit(hamlet, new SetName("Hamlet")),
            new Edit(hamlet, new SetLink(RecordLink.ParentLocation, hold.FormKey)),
            new Edit(inn.FormKey, new SetLink(RecordLink.Location, hamlet)),
            new Edit(shack.FormKey, new SetLink(RecordLink.Location, hamlet)),
        ], ignoreOrder: true);
        project.Records.Selected!.Record.EditorId.ShouldBe("Inn");
        project.Records.Kind = project.Records.Kinds.Single(k => k.Name == "Location");
        await Ui.Until(() => ProjectSetup.Listed(project).Order().SequenceEqual(["Hamlet", "The Hold"]), "the new location listed by its name").ConfigureAwait(true);
        project.Records.ShowsCells.ShouldBeFalse();
        await project.Records.NewRecord.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => ProjectSetup.Listed(project).Order().SequenceEqual(["Camp", "Hamlet", "The Hold"]), "the location made on its own, listed at once").ConfigureAwait(true);
        await Ui.Until(() => project.Records.Selected?.Name == "Camp", "the new location selected", () => project.Records.Selected?.Name ?? "none").ConfigureAwait(true);
        project.Records.SelectedRows.Select(r => r.Name).ShouldBe(["Camp"]);
        lastAsked.Cells.ShouldBeNull();
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => ProjectSetup.Listed(project).Order().SequenceEqual(["Hamlet", "The Hold"]), "undo to take the camp away").ConfigureAwait(true);
    });

    [Theory]
    [InlineData("Outfit", false)]
    [InlineData("LeveledItem", false)]
    [InlineData("Keyword", false)]
    [InlineData("FormList", false)]
    [InlineData("Armor", true)]
    [InlineData("Npc", true)]
    public Task TheRecordListOffersANewRecordOnlyForTheTypesAProjectCreatesAndCreatesItUnnamedWhereTheTypeTakesNoName(string type, bool refused) => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Filler");
        using var project = ProjectSetup.Open(game.Write(), kind: type);
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Kind?.Name == type, "the type to be listed").ConfigureAwait(true);
        using var handler = project.AskNewRecord.RegisterHandler(context =>
        {
            (context.Input.EditorId, context.Input.Name) = ("PS_New", "Fresh");
            context.Input.Links.ShouldBeEmpty();
            context.SetOutput(true);
        });

        records.NewRecordName.ShouldBe(refused ? null : Formats.Format(Formats.RecordsNewRecord, NewRecordText.Of(records.Kind!)));
        ((System.Windows.Input.ICommand)records.NewRecord).CanExecute(null).ShouldBe(!refused);
        if (refused)
        {
            return;
        }
        await records.NewRecord.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => records.Selected?.Record.EditorId == "PS_New", "the new record listed and selected", () => records.Selected?.Record.EditorId ?? "none").ConfigureAwait(true);
        var created = project.Project.Active!.Created.Single().Record;
        project.Project.Actions(TestOrder.Plain)[0].ShouldBe(new CreateRecord(type, created, "PS_New"));
        project.Session!.Replay.Edits.Select(e => e.Edit).ShouldBe(records.Kind!.Named ? [new Edit(created, new SetName("Fresh"))] : []);
    });

    [Fact]
    public Task TheRecordListsPlusButtonIsOnForATypeAProjectCreatesAndSaysWhatItMakes() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Filler");
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var view = new global::PatchStudio.Views.Projects.RecordListView { DataContext = records };
        var window = new Window { Width = 1400, Height = 600, Content = view };
        var plus = view.FindControl<Button>("NewRecord")!;
        window.Show();
        await Ui.Until(() => view.Bounds.Width > 0, "the list laid out").ConfigureAwait(true);

        plus.IsEffectivelyEnabled.ShouldBeFalse();
        records.Kind = records.Kinds.Single(k => k.Name == "Outfit");
        await Ui.Until(() => plus.IsEffectivelyEnabled, "the button on for outfits").ConfigureAwait(true);
        ToolTip.GetTip(plus).ShouldBe(Formats.Format(Formats.RecordsNewRecord, Strings.NewRecordKindOutfit));
        window.Close();
    });

    [Fact]
    public Task InAReadOnlyProjectThePlusButtonIsOffAndSaysWhy() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Filler");
        using var project = ProjectSetup.Open(game.Write(), kind: "Outfit", readOnly: true);
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Kind?.Name == "Outfit", "the outfits listed").ConfigureAwait(true);
        var view = new global::PatchStudio.Views.Projects.RecordListView { DataContext = records };
        var window = new Window { Width = 1400, Height = 600, Content = view };
        var plus = view.FindControl<Button>("NewRecord")!;
        window.Show();
        await Ui.Until(() => view.Bounds.Width > 0, "the list laid out").ConfigureAwait(true);

        ((System.Windows.Input.ICommand)records.NewRecord).CanExecute(null).ShouldBeFalse();
        plus.IsEffectivelyEnabled.ShouldBeFalse();
        ToolTip.GetTip(plus).ShouldBe(Strings.RecordsNewRecordReadOnly);
        window.Close();
    });

    [Fact]
    public Task DeleteRecordOnARecordTheProjectCreatedTakesItOutOfTheListAndTheProject() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Hamlet").Armors.AddNew("Filler");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var den = new FormKey(ProjectRecords.Plugin, 0x800);
        await project.Act.Execute([new CreateRecord("Location", den, "PS_Den"), new AddRule(new Edit(den, new SetName("Den")))]).ToTask().ConfigureAwait(true);
        project.Records!.Kind = project.Records.Kinds.Single(k => k.Name == "Location");
        await Ui.Until(() => ProjectSetup.Listed(project).SequenceEqual(["Den"]), "the created location listed").ConfigureAwait(true);
        var row = project.Records.Rows.Single();
        project.Records.ActsOnCreated(row).ShouldBeTrue();

        await project.Records.DeleteRecords.Execute(row).ToTask().ConfigureAwait(true);

        await Ui.Until(() => project.Records.Rows.Count == 0, "the location gone from the list", () => string.Join(", ", ProjectSetup.Listed(project))).ConfigureAwait(true);
        project.Session!.Project.Active!.Created.ShouldBeEmpty();
        project.Session.Replay.Edits.ShouldBeEmpty();
    });
}
