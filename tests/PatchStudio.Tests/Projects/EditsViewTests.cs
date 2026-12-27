// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Reactive.Threading.Tasks;
using Avalonia.Threading;
using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

/// <summary>A Traits tab shown as its records' Edits: the project's own to take back, and those frameworks make in game, read only.</summary>
public sealed class EditsViewTests
{
    [Fact]
    public Task WhyAChangeWasNotMadeStaysWhileTheProjectChangesAndGoesWithTheNextChangeOrOtherRecords() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Boots").Weight = 5;
        armory.Armors.AddNew("Plate").Weight = 30;
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        var (boots, plate) = (project.Records!.Rows.Single(r => r.Record.EditorId == "Boots"), project.Records.Rows.Single(r => r.Record.EditorId == "Plate"));
        await project.Act.Execute([new AddRule(new Edit(plate.Record.FormKey, new SetField(RecordField.Weight, 40)))]).ToTask().ConfigureAwait(true);
        ProjectSetup.Select(project, plate);
        project.Document!.ShowsEdits = true;
        var edits = project.Document.Edits;
        await Ui.Until(() => edits.Rows is [{ Value: "40" }], "the weight", () => string.Join(" / ", edits.Rows)).ConfigureAwait(true);
        var refused = Formats.Format(Formats.EditInvalidNumber, Strings.EditWeight);

        await edits.TypeAsync(edits.Rows[0], "heavy").ConfigureAwait(true);
        await project.Act.Execute([new AddRule(new Edit(plate.Record.FormKey, new SetName("Plate Cuirass")))]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => edits.Rows.Count == 2, "the name listed too", () => string.Join(" / ", edits.Rows)).ConfigureAwait(true);
        edits.Message.ShouldBe(refused);

        edits.SelectedRows = [edits.Rows.Single(r => r.Made.Edit.Change is SetName)];
        await edits.Remove.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => edits.Rows.Count == 1, "the name taken back", () => string.Join(" / ", edits.Rows)).ConfigureAwait(true);
        edits.Message.ShouldBeNull();

        await edits.TypeAsync(edits.Rows[0], "heavy").ConfigureAwait(true);
        edits.Message.ShouldBe(refused);
        ProjectSetup.Select(project, boots);
        await Ui.Until(() => edits.Rows.Count == 0, "the boots' Edits, none").ConfigureAwait(true);
        edits.Message.ShouldBeNull();
    });

    [Fact]
    public Task TheEditsViewListsAHandMadeEditAndAFrameworksAndRemovesOnlyTheHandMadeOne() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        (plate.Name, plate.Weight) = ("Plate Cuirass", 30);
        game.Files("Rules", "A_KID.ini", "Keyword = Shiny|Armor\n");
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the plate to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        var weight = project.Traits!.Record.Numbers.Single(n => n.Label == Strings.EditWeight);
        await Ui.Until(() => weight.Text == "30", "the plate's weight").ConfigureAwait(true);
        weight.Text = "40";
        await weight.Commit.Execute().ToTask().ConfigureAwait(true);
        var edits = project.Document!.Edits;

        project.Document.ShowsEdits = true;

        await Ui.Until(() => edits.Rows.Count == 2 && edits.Rows.Any(r => r.IsManual), "the plate's Edits", () => string.Join(" / ", edits.Rows)).ConfigureAwait(true);
        edits.Rows.Select(r => (r.Record, r.Change, r.Value, r.From, r.Mod, r.File, r.IsManual)).ShouldBe(
        [
            ("Plate Cuirass", Strings.EditWeight, "40", Strings.RulesProject, project.Project.Layers.Single().Name, "", true),
            ("Plate Cuirass", Strings.ChangeAddKeyword, "Shiny", "Keyword Item Distributor (KID)", "Rules", "A_KID.ini:1", false),
        ]);
        edits.SelectedRows = [edits.Rows[1]];
        (await edits.Remove.CanExecute.FirstAsync()).ShouldBeFalse();
        edits.SelectedRows = edits.Rows;
        await edits.Remove.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => edits.Rows.Count == 1, "only the framework's Edit left", () => string.Join(" / ", edits.Rows)).ConfigureAwait(true);
        edits.Rows.ShouldHaveSingleItem().IsManual.ShouldBeFalse();
        project.Session!.Replay.Edits.ShouldNotContain(e => e.Edit.Change is SetField);
    });

    [Fact]
    public Task RemovingAnEditFromItsLayerMasksItThereEvenInAGeneratedLayerAndUndoBringsItBack() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        plate.Name = "Plate Cuirass";
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the plate to be listed").ConfigureAwait(true);
        var run = new Core.Projects.LayerRun("x", "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch);
        await project.GenerateAsync(new Core.Projects.GeneratedStep("Run", Core.Export.EspWriter.Id, run, [new Core.Projects.AddRule(new Edit(plate.FormKey, new SetField(RecordField.Weight, 9)))]))
            .ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        var edits = project.Document!.Edits;
        project.Document.ShowsEdits = true;
        await Ui.Until(() => edits.Rows.Count == 1, "the run's Edit", () => string.Join(" / ", edits.Rows)).ConfigureAwait(true);
        edits.SelectedRows = edits.Rows;

        await edits.RemoveFromLayer.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => edits.Rows.Count == 0, "the Edit left out", () => string.Join(" / ", edits.Rows)).ConfigureAwait(true);
        var layer = project.Session!.Active.ShouldNotBeNull();
        (layer.Run is not null, layer.Mask.Single().Part).ShouldBe((true, ChangeParts.Of(new SetField(RecordField.Weight, 9))));
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => edits.Rows.Count == 1, "the Edit back").ConfigureAwait(true);
    });

    [Fact]
    public Task ShowingTheTraitThatMadeAnEditSwitchesToTheTraitsViewAndMarksThatPatchersSectionForAMoment() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        plate.Name = "Plate Cuirass";
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the plate to be listed").ConfigureAwait(true);
        await project.Act.Execute([new Core.Projects.ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]).ToTask().ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        var (document, traits) = (project.Document!, project.Traits!);
        await Ui.Until(() => traits.Layouts.Count > 0, "the Traits laid out").ConfigureAwait(true);
        traits.Search = "nothing like it";
        var edits = document.Edits;
        document.ShowsEdits = true;
        await Ui.Until(() => edits.Rows.Any(r => r.Trait is not null), "the Trait's Edit", () => string.Join(" / ", edits.Rows)).ConfigureAwait(true);
        (await edits.ShowTrait.CanExecute.FirstAsync()).ShouldBeFalse();

        edits.SelectedRows = [edits.Rows.First(r => r.Trait is not null)];
        await edits.ShowTrait.Execute().ToTask().ConfigureAwait(true);

        document.ShowsTraits.ShouldBeTrue();
        traits.Search.ShouldBeEmpty();
        traits.Layouts.Where(l => l.Revealed).ShouldHaveSingleItem().Title.ShouldBe(project.Session!.Patchers.Sessions.Single(s => s.Patcher.Id == "vanilla").Patcher.Name);
        await Ui.Until(() => traits.Layouts.All(l => !l.Revealed), "the mark to go").ConfigureAwait(true);
    });

    [Fact]
    public Task AnEditOfATraitARecipesRuleAppliedNamesTheRuleAndItsModAndTheTraitsTipSaysSo() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        plate.Name = "Plate Cuirass";
        game.Files("Sorting Rules", "Sorter/Rules.ini", "[Rules]\nheavy = yes\n");
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the plate to be listed").ConfigureAwait(true);
        var because = new RuleReason(new RuleSource("Sorter/Rules.ini", 2), "Rule heavy in [Rules]");
        await project.Act.Execute([new Core.Projects.ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey], "vanilla:sorted", because)]).ToTask().ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        var (document, traits) = (project.Document!, project.Traits!);
        var applied = Formats.Format(Formats.TraitsAppliedByMod, because.Reason, because.Rule, "Sorting Rules");

        await Ui.Until(() => Traits.TraitTree.Tips(traits, "vanilla:ArmorHeavy").Any(t => t?.Split('\n').Contains(applied) == true), "the Trait's tip naming the rule",
            () => string.Join(" / ", Traits.TraitTree.Tips(traits, "vanilla:ArmorHeavy"))).ConfigureAwait(true);
        document.ShowsEdits = true;
        var edits = document.Edits;
        await Ui.Until(() => edits.Rows.Any(r => r.Trait is not null), "the Trait's Edit", () => string.Join(" / ", edits.Rows)).ConfigureAwait(true);
        edits.Rows.Where(r => r.Trait is not null).Select(r => (r.Mod, r.File, r.Reason)).Distinct().ShouldBe([(project.Project.Layers.Single().Name, "Sorter/Rules.ini:2", applied)]);
    });

    [Fact]
    public Task TypingAHandMadeValueChangesItOnItsRecordAndATypoChangesNothing() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        (plate.Name, plate.Weight) = ("Plate Cuirass", 30);
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the plate to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        var weight = project.Traits!.Record.Numbers.Single(n => n.Label == Strings.EditWeight);
        await Ui.Until(() => weight.Text == "30", "the plate's weight").ConfigureAwait(true);
        weight.Text = "40";
        await weight.Commit.Execute().ToTask().ConfigureAwait(true);
        var edits = project.Document!.Edits;
        project.Document.ShowsEdits = true;
        await Ui.Until(() => edits.Rows is [{ Value: "40", IsTyped: true }], "the hand-made weight", () => string.Join(" / ", edits.Rows)).ConfigureAwait(true);

        await edits.TypeAsync(edits.Rows[0], "35").ConfigureAwait(true);
        await Ui.Until(() => edits.Rows is [{ Value: "35" }], "the weight typed in place", () => string.Join(" / ", edits.Rows)).ConfigureAwait(true);
        project.Session!.Replay.Edits.Select(e => e.Edit.Change).ShouldBe([new SetField(RecordField.Weight, 35)]);

        await edits.TypeAsync(edits.Rows[0], "heavy").ConfigureAwait(true);
        edits.Message.ShouldBe(Formats.Format(Formats.EditInvalidNumber, Strings.EditWeight));
        project.Session.Replay.Edits.Select(e => e.Edit.Change).ShouldBe([new SetField(RecordField.Weight, 35)]);

        await edits.TypeAsync(edits.Rows[0], "").ConfigureAwait(true);
        await Ui.Until(() => edits.Rows.Count == 0, "the weight taken back", () => string.Join(" / ", edits.Rows)).ConfigureAwait(true);
        project.Session.Replay.Edits.ShouldBeEmpty();
    });

    [Fact]
    public Task ARecordsDescriptionIsShownTypedInTheRecordPanelAndTypedAgainInPlace() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        (plate.Name, plate.Description) = ("Plate Cuirass", "Heavy plate");
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the plate to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        var description = project.Traits!.Record.Description;
        await Ui.Until(() => description.Text == "Heavy plate", "the plate's description").ConfigureAwait(true);
        description.Text = "Light plate";
        await description.Commit.Execute().ToTask().ConfigureAwait(true);
        var edits = project.Document!.Edits;
        project.Document.ShowsEdits = true;
        await Ui.Until(() => edits.Rows is [{ Value: "Light plate", IsTyped: true }], "the hand-made description", () => string.Join(" / ", edits.Rows)).ConfigureAwait(true);

        await edits.TypeAsync(edits.Rows[0], "Shiny plate").ConfigureAwait(true);
        await Ui.Until(() => edits.Rows is [{ Value: "Shiny plate" }], "the description typed in place", () => string.Join(" / ", edits.Rows)).ConfigureAwait(true);
        project.Session!.Replay.Edits.Select(e => e.Edit.Change).ShouldBe([new SetDescription("Shiny plate")]);
    });

    [Fact]
    public Task EditGivesHandMadeEditsOfOneKindANewValueOnEachOfTheirRecordsAndIsGreyedOutForMixedKinds() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var plate = armory.Armors.AddNew("PlateCuirass");
        (plate.Name, plate.Weight) = ("Plate Cuirass", 30);
        var helmet = armory.Armors.AddNew("IronHelmet");
        (helmet.Name, helmet.Weight) = ("Iron Helmet", 5);
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        var (plateRow, helmetRow) = (project.Records!.Rows.Single(r => r.Name == "Plate Cuirass"), project.Records.Rows.Single(r => r.Name == "Iron Helmet"));
        var record = project.Traits!.Record;
        var weight = record.Numbers.Single(n => n.Label == Strings.EditWeight);
        ProjectSetup.Select(project, plateRow);
        await Ui.Until(() => weight.Text == "30", "the plate's weight").ConfigureAwait(true);
        weight.Text = "40";
        await weight.Commit.Execute().ToTask().ConfigureAwait(true);
        record.Name.Text = "Shiny Plate";
        await record.Name.Commit.Execute().ToTask().ConfigureAwait(true);
        ProjectSetup.Select(project, helmetRow);
        await Ui.Until(() => weight.Text == "5", "the helmet's weight").ConfigureAwait(true);
        weight.Text = "6";
        await weight.Commit.Execute().ToTask().ConfigureAwait(true);
        ProjectSetup.Select(project, plateRow, helmetRow);
        var edits = project.Document!.Edits;
        project.Document.ShowsEdits = true;
        await Ui.Until(() => edits.Rows.Count == 3, "the armors' Edits", () => string.Join(" / ", edits.Rows)).ConfigureAwait(true);
        var weights = edits.Rows.Where(r => r.Change == Strings.EditWeight).ToList();
        string? asked = null;
        using var answer = edits.AskValue.RegisterHandler(context =>
        {
            asked = context.Input.Text;
            context.Input.Text = "25";
            context.SetOutput(true);
        });

        edits.SelectedRows = [weights[0], edits.Rows.Single(r => r.Change == Strings.EditName)];
        (await edits.Edit.CanExecute.FirstAsync()).ShouldBeFalse();
        edits.SelectedRows = weights;
        await edits.Edit.Execute().ToTask().ConfigureAwait(true);

        asked.ShouldBe("");
        project.Session!.Replay.Edits.Select(e => (e.Edit.Target, e.Edit.Change)).ShouldBe(
        [
            (plate.FormKey, new SetName("Shiny Plate")),
            (plate.FormKey, new SetField(RecordField.Weight, 25)),
            (helmet.FormKey, new SetField(RecordField.Weight, 25)),
        ], ignoreOrder: true);
    });

    [Fact]
    public Task AChangeMadeInPlaceThatFailsIsShownAsAProblemWhicheverWayItWasMade() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        (plate.Name, plate.Weight) = ("Plate Cuirass", 30);
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the plate to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        var weight = project.Traits!.Record.Numbers.Single(n => n.Label == Strings.EditWeight);
        await Ui.Until(() => weight.Text == "30", "the plate's weight").ConfigureAwait(true);
        weight.Text = "40";
        await weight.Commit.Execute().ToTask().ConfigureAwait(true);
        project.Document!.ShowsEdits = true;
        await Ui.Until(() => project.Document.Edits.Rows is [{ Value: "40", IsTyped: true }], "the hand-made weight").ConfigureAwait(true);
        var typed = project.Document.Edits.Rows[0];
        var flipped = typed with { Made = typed.Made with { Edit = typed.Made.Edit with { Change = new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true) } } };
        List<string[]> shown = [];
        using var edits = new ViewModels.Projects.EditsViewModel(
            () => Task.FromException<Core.Patching.ProjectSession>(new InvalidOperationException("the project would not open")),
            Observable.Never<ViewModels.Projects.EditsSource>(), Observable.Return(false), project.Act, shown.Add);

        await edits.TypeAsync(typed, "35").ConfigureAwait(true);
        await edits.FlipAsync(flipped).ConfigureAwait(true);
        await edits.EditRowAsync(typed).ConfigureAwait(true);

        await Ui.Until(() => shown.Count == 3, "each failure to be shown", () => $"{shown.Count} shown").ConfigureAwait(true);
        shown.ShouldAllBe(lines => lines.Length == 1 && lines[0].Contains("the project would not open"));
        project.Session!.Replay.Edits.Select(e => e.Edit.Change).ShouldBe([new SetField(RecordField.Weight, 40)]);
    });

    [Fact]
    public Task RecordsPickedTwiceWhileTheWindowIsBusyLeaveNothingBeingRead() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("PlateCuirass").Name = "Plate Cuirass";
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        using var sources = new Subject<EditsSource>();
        using var edits = new EditsViewModel(() => Task.FromResult(project.Session!), sources, Observable.Return(true), project.Act, _ => { });
        using var read = new ManualResetEventSlim();

        sources.OnNext(new EditsSource(false, (_, _) => []));
        sources.OnNext(new EditsSource(false, (_, _) =>
        {
            read.Set();
            return [];
        }));
        // the UI thread held until the answer waits for it
        read.Wait(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken).ShouldBeTrue();
        SpinWait.SpinUntil(() => false, TimeSpan.FromMilliseconds(100));

        await Ui.Until(() => edits.Status == Strings.EditsNoRecords, "no records' Edits", () => $"{edits.Status}").ConfigureAwait(true);
        Dispatcher.UIThread.RunJobs();
        edits.Status.ShouldBe(Strings.EditsNoRecords);
    });

    [Fact]
    public Task TypingTheValueAnEditAlreadyHasRecordsNoUndoStep() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        (plate.Name, plate.Weight) = ("Plate Cuirass", 30);
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the plate to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        var weight = project.Traits!.Record.Numbers.Single(n => n.Label == Strings.EditWeight);
        await Ui.Until(() => weight.Text == "30", "the plate's weight").ConfigureAwait(true);
        weight.Text = "40";
        await weight.Commit.Execute().ToTask().ConfigureAwait(true);
        var edits = project.Document!.Edits;
        project.Document.ShowsEdits = true;
        await Ui.Until(() => edits.Rows is [{ Value: "40", IsTyped: true }], "the hand-made weight", () => string.Join(" / ", edits.Rows)).ConfigureAwait(true);
        var before = project.Project.Actions(TestOrder.Plain);

        await edits.TypeAsync(edits.Rows[0], "40").ConfigureAwait(true);
        await edits.TypeAsync(edits.Rows[0], " 40 ").ConfigureAwait(true);

        project.Project.Actions(TestOrder.Plain).ShouldBe(before);
    });
}
