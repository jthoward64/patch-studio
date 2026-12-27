// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Settings;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class RunEditsTests
{
    private static readonly TableSetting Rules = new("rules", "Rules", [new ChoiceColumn("Part", [new("half", "Half"), new("whole", "Whole")]), new TextColumn("Value"), new ToggleColumn("On")],
        [new TableRow(["whole", "7", "true"])]);

    [Fact]
    public Task ARunsEditsFromItsTableWinOverTheUsersOwnInTheLayerBelowAndTheTableIsKeptForTheNextRun() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var mod = game.Mod("Armory");
        var (cuirass, boots) = (mod.Armors.AddNew("Cuirass"), mod.Armors.AddNew("Boots"));
        // armor rating as the rows say: the first row switched on, its value halved or whole
        var recipe = new FakeRecipe("rate", _ => [], runOnly: true, type: new RecipeType("x:rate", "Rate"), recordTypes: new HashSet<string> { "Armor" }, settings: [Rules],
            edits: (record, ask) => ask.Value(Rules).FirstOrDefault(r => r.Cells[2] == "true") is { } row
                ? [new Edit(record.FormKey, new SetField(RecordField.ArmorRating, double.Parse(row.Cells[1], CultureInfo.InvariantCulture) / (row.Cells[0] == "half" ? 2 : 1)))]
                : []);
        using var tree = new TempTree();
        var runs = RunSettings.Load(tree.Path("runs.xml"));
        using var project = ProjectSetup.Open(game.Write(), patchers: [new FakePatcher("x", [], [recipe])], runs: runs);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        var open = project.Session!;
        var records = open.Contexts(project.Records!.Kind!, [.. project.Records.Rows.Select(r => r.Record)]);
        await project.Act.Execute(ManualEdits.SetField(records, open.Hand, RecordField.ArmorRating, 3, open.Writers).Actions).ToTask().ConfigureAwait(true);
        var first = new RunRecipesViewModel(open.Patchers, new Dictionary<string, int> { ["Armor"] = 2 }, runs.Of).Types.Single(t => t.Id == "x:rate").Settings.OfType<TableSettingViewModel>().Single();
        first.Order.Rows.Select(r => r.Row).ShouldBe(Rules.Default);
        using var asked = project.AskRunRecipes.RegisterHandler(context =>
        {
            var type = context.Input.Types.Single(t => t.Id == "x:rate");
            context.Input.Selected = type;
            var rows = type.Settings.OfType<TableSettingViewModel>().Single().Order;
            rows.Selected = rows.Rows[0];
            rows.Add.Execute().Subscribe();
            ((ToggleCellViewModel)rows.Rows[0].Cells[2]).IsOn = false;
            ((ChoiceCellViewModel)rows.Rows[1].Cells[0]).Selected = new SettingChoice("half", "Half");
            ((TextCellViewModel)rows.Rows[1].Cells[1]).Value = "18";
            ((ToggleCellViewModel)rows.Rows[1].Cells[2]).IsOn = true;
            context.SetOutput(true);
        });

        await project.RunRecipesFor.Execute([.. project.Records.Rows]).ToTask().ConfigureAwait(true);

        SetField? Rating(FormKey record) => project.Session!.Replay.EditsOn[record].Select(e => e.Edit.Change).OfType<SetField>().LastOrDefault();
        await Ui.Until(() => Rating(cuirass.FormKey) == new SetField(RecordField.ArmorRating, 9), "the run's ratings").ConfigureAwait(true);
        Rating(boots.FormKey).ShouldBe(new SetField(RecordField.ArmorRating, 9));
        project.Session!.Project.Layers.Single(l => l.Run is null).Rules.Count.ShouldBe(2);
        TableRow[] kept = [new(["whole", "7", "false"]), new(["half", "18", "true"])];
        RunSettings.Load(tree.Path("runs.xml")).Of("x:rate")["rules"].ShouldBeAssignableTo<IReadOnlyList<TableRow>>().ShouldBe(kept);
        new RunRecipesViewModel(open.Patchers, new Dictionary<string, int> { ["Armor"] = 2 }, runs.Of).Types.Single(t => t.Id == "x:rate").Settings.OfType<TableSettingViewModel>().Single()
            .Order.Rows.Select(r => r.Row).ShouldBe(kept);
    });
}
