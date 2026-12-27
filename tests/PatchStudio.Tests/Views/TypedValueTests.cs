// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Projects;
using PatchStudio.Tests.Projects;
using PatchStudio.Tests.Traits;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>What is typed in a field and not yet entered, as the user goes on to something else.</summary>
public sealed class TypedValueTests
{
    [Theory]
    [InlineData(PhysicalKey.E, false)]
    [InlineData(PhysicalKey.Q, false)]
    [InlineData(PhysicalKey.E, true)]
    public Task SteppingToAnotherRecordSetsItOnTheRecordItWasTypedForAndShowsTheOthersOwn(PhysicalKey key, bool done) => Headless.Run(async () =>
    {
        using var game = ArmoryProject.Game();
        var (window, main, project) = await Opened(game).ConfigureAwait(true);
        var (from, to) = key == PhysicalKey.E ? (project.Records!.Rows[0], project.Records.Rows[1]) : (project.Records!.Rows[1], project.Records.Rows[0]);
        var own = Own(to);
        await Type(window, project, from, "77").ConfigureAwait(true);

        window.KeyPressQwerty(key, RawInputModifiers.Control | (done ? RawInputModifiers.Shift : RawInputModifiers.None));

        await Ui.Until(() => project.Records.Selected == to && Weights(project).Count > 0, "the weight to be set").ConfigureAwait(true);
        await Ui.Until(() => Box(window, project).Text == own, "the other record's own weight", () => Box(window, project).Text ?? "").ConfigureAwait(true);
        Weights(project).ShouldBe([new Edit(from.Record.FormKey, new SetField(RecordField.Weight, 77))]);
        await Close(window, main).ConfigureAwait(true);
    });

    [Fact]
    public Task ARefusedValueIsReportedWithItsRecordAndNeitherSetNorCarriedToTheNext() => Headless.Run(async () =>
    {
        using var game = ArmoryProject.Game();
        var (window, main, project) = await Opened(game).ConfigureAwait(true);
        var (from, to) = (project.Records!.Rows[0], project.Records.Rows[1]);
        await Type(window, project, from, "12x").ConfigureAwait(true);

        window.KeyPressQwerty(PhysicalKey.E, RawInputModifiers.Control);

        await Ui.Until(() => project.Records.Selected == to && Box(window, project).Text == Own(to), "the next record's own weight", () => Box(window, project).Text ?? "").ConfigureAwait(true);
        await Ui.Until(() => project.Problems.Count == 1, "the refusal").ConfigureAwait(true);
        project.Problems[0].ShouldStartWith(from.Name);
        project.Problems[0].ShouldContain(Resources.Strings.EditWeight);
        Weights(project).ShouldBeEmpty();
        await Close(window, main).ConfigureAwait(true);
    });

    [Fact]
    public Task WhatIsTypedWhileTheNextRecordIsStillReadIsSetOnNeither() => Headless.Run(async () =>
    {
        using var game = ArmoryProject.Game();
        var (window, main, project) = await Opened(game).ConfigureAwait(true);
        var (from, to) = (project.Records!.Rows[0], project.Records.Rows[1]);
        await Type(window, project, from, "77").ConfigureAwait(true);

        ProjectSetup.Select(project, to);
        ArmoryProject.Weight(project.Traits!).Text = "7799";

        await Ui.Until(() => Box(window, project).Text == Own(to) && Weights(project).Count > 0, "the next record's own weight", () => Box(window, project).Text ?? "").ConfigureAwait(true);
        await main.SaveProject.Execute().ToTask().ConfigureAwait(true);
        Weights(project).ShouldBe([new Edit(from.Record.FormKey, new SetField(RecordField.Weight, 77))]);
        await Close(window, main).ConfigureAwait(true);
    });

    [Fact]
    public Task TextTheBoxShowsDifferentlyThanItIsTypedIsNotSetByStepping() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var plate = armory.Armors.AddNew("PlateCuirass");
        (plate.Name, plate.Description) = (" Plate Cuirass ", "One\r\nTwo\nThree ");
        armory.Armors.AddNew("IronHelmet").Name = "Iron Helmet";
        var (window, main, project) = await Opened(game).ConfigureAwait(true);
        var record = project.Traits!.Record;
        ProjectSetup.Select(project, project.Records!.Rows.Single(r => r.Record.FormKey == plate.FormKey));
        await Ui.Until(() => record.Description.Text.StartsWith("One", StringComparison.Ordinal), "the plate's description").ConfigureAwait(true);
        await Ui.Until(() => window.GetVisualDescendants().OfType<TextBox>().Any(b => b.DataContext == record.Description), "its box").ConfigureAwait(true);

        ProjectSetup.Select(project, project.Records.Rows.Single(r => r.Record.FormKey != plate.FormKey));
        await Ui.Until(() => record.Name.Text == "Iron Helmet", "the helmet").ConfigureAwait(true);

        await main.SaveProject.Execute().ToTask().ConfigureAwait(true);
        project.Session!.Replay.Edits.ShouldBeEmpty();
        await Close(window, main).ConfigureAwait(true);
    });

    [Fact]
    public Task SavingTakesItIn() => Headless.Run(async () =>
    {
        using var game = ArmoryProject.Game();
        var (window, main, project) = await Opened(game).ConfigureAwait(true);
        var row = project.Records!.Rows[0];
        await Type(window, project, row, "88").ConfigureAwait(true);
        var saving = false;
        using var executing = main.SaveProject.IsExecuting.Subscribe(e => saving = e);

        window.KeyPressQwerty(PhysicalKey.S, RawInputModifiers.Control);

        saving.ShouldBeTrue();
        await Ui.Until(() => !saving, "the save").ConfigureAwait(true);
        var expected = new Edit(row.Record.FormKey, new SetField(RecordField.Weight, 88));
        Weights(project).ShouldContain(expected);
        project.HasUnsaved.ShouldBeFalse();
        ProjectFolder.Load(project.Path).Unwrap().Project.Actions(TestOrder.Plain).OfType<AddRule>().Count().ShouldBe(1);
        await Close(window, main).ConfigureAwait(true);
    });

    [Fact]
    public Task SavingKeepsWhatElseChangedAndSaysWhyARefusedValueWasLeftInItsBox() => Headless.Run(async () =>
    {
        using var game = ArmoryProject.Game();
        var (window, main, project) = await Opened(game).ConfigureAwait(true);
        var row = project.Records!.Rows[0];
        await Type(window, project, row, "12x").ConfigureAwait(true);
        await project.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [row.Record.FormKey])]).ToTask().ConfigureAwait(true);

        window.KeyPressQwerty(PhysicalKey.S, RawInputModifiers.Control);

        await Ui.Until(() => main.Status is { Tone: StatusTone.Error } && !project.IsDirty, "the save and the refusal").ConfigureAwait(true);
        main.Status!.Text.ShouldContain(Resources.Strings.EditWeight);
        Box(window, project).Text.ShouldBe("12x");
        ProjectFolder.Load(project.Path).Unwrap().Project.Actions(TestOrder.Plain).OfType<AddRule>().Count().ShouldBe(1);
        await Close(window, main).ConfigureAwait(true);
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task ClosingAsksAndSavesItOnlyWhenTold(bool save) => Headless.Run(async () =>
    {
        using var game = ArmoryProject.Game();
        var (window, main, project) = await Opened(game).ConfigureAwait(true);
        await Type(window, project, project.Records!.Rows[0], "88").ConfigureAwait(true);
        project.IsDirty.ShouldBeFalse();
        var asked = 0;
        using var answer = main.AskToSave.RegisterHandler(context =>
        {
            asked++;
            context.SetOutput(save);
        });

        window.Close();

        await Ui.Until(() => !window.IsVisible, "the window to close").ConfigureAwait(true);
        asked.ShouldBe(1);
        ProjectFolder.Load(project.Path).Unwrap().Project.Actions(TestOrder.Plain).OfType<AddRule>().Count().ShouldBe(save ? 1 : 0);
        project.Dispose();
    });

    [Fact]
    public Task ATraitsValueIsSetOnTheRecordItWasTypedFor() => Headless.Run(async () =>
    {
        using var game = ArmoryProject.Game();
        using var project = ProjectSetup.Open(game.Write(), patchers: [new FakePatcher("p", [new FakeValueTrait("weight")])]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        var (from, to) = (project.Records!.Rows[0], project.Records.Rows[1]);
        ProjectSetup.Select(project, from);
        await Ui.Until(() => TraitTree.Field(project.Traits!, "weight")?.Field.Text == Own(from), "the first record's value").ConfigureAwait(true);
        TraitTree.Field(project.Traits!, "weight")!.Field.Text = "77";

        ProjectSetup.Select(project, to);

        await Ui.Until(() => project.Project.Actions(TestOrder.Plain).Count > 0, "the value to be set").ConfigureAwait(true);
        await Ui.Until(() => TraitTree.Field(project.Traits!, "weight")?.Field.Text == Own(to), "the other record's own value").ConfigureAwait(true);
        Weights(project).ShouldBe([new Edit(from.Record.FormKey, new SetField(RecordField.Weight, 77))]);
    });

    private static string Own(RecordRowViewModel row) => row.Name == "Plate Cuirass" ? "30" : "5";

    private static IReadOnlyList<Edit> Weights(ProjectViewModel project) =>
        [.. project.Session!.Replay.Edits.Select(e => e.Edit).Where(e => e.Change is SetField { Field: RecordField.Weight })];

    private static TextBox Box(MainWindow window, ProjectViewModel project) =>
        window.GetVisualDescendants().OfType<TextBox>().First(b => ReferenceEquals(b.DataContext, ArmoryProject.Weight(project.Traits!)));

    private static async Task Type(MainWindow window, ProjectViewModel project, RecordRowViewModel row, string text)
    {
        ProjectSetup.Select(project, row);
        var weight = ArmoryProject.Weight(project.Traits!);
        await Ui.Until(() => weight.Text == Own(row) && window.GetVisualDescendants().OfType<TextBox>().Any(b => b.DataContext == weight), "the record's weight").ConfigureAwait(true);
        var box = Box(window, project);
        box.Focus();
        box.SelectAll();
        window.KeyTextInput(text);
        weight.Text.ShouldBe(text);
    }

    private static async Task<(MainWindow Window, MainWindowViewModel Main, ProjectViewModel Project)> Opened(SkyrimMo2 game)
    {
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), MainWindowViewModelTests.Data(game.Write()));
        var window = new MainWindow { ViewModel = main, Width = 1600, Height = 1000 };
        window.Show();
        await Ui.Until(() => window.IsLoaded, "the main window to load").ConfigureAwait(true);
        // registered after the window's own, so these answer instead of its dialogs
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(game.Tree.Path("Typed")));
        main.AskToSave.RegisterHandler(context => context.SetOutput(false));
        await main.NewProject.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => main.Project?.Session is not null, "the new project to open").ConfigureAwait(true);
        ProjectSetup.PickKind(main.Project!);
        await Ui.Until(() => main.Project!.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        await main.SaveProject.Execute().ToTask().ConfigureAwait(true);
        return (window, main, main.Project!);
    }

    private static async Task Close(MainWindow window, MainWindowViewModel main)
    {
        var project = main.Project;
        window.Close();
        await Ui.Until(() => !window.IsVisible, "the window to close").ConfigureAwait(true);
        project?.Dispose();
    }
}
