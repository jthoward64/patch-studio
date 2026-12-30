// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Health;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Health;
using PatchStudio.ViewModels.Inspection;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Health;
using PatchStudio.Views.Inspection;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Inspection;

public sealed class CompareWindowTests
{
    [Fact]
    public Task AnUnmergedListOpensFromItsFindingWithAColumnPerPluginThenTheListMerged() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        using var game = new SkyrimMo2();
        var (sword, axe, bow) = (game.Master.Weapons.AddNew("Sword"), game.Master.Weapons.AddNew("Axe"), game.Master.Weapons.AddNew("Bow"));
        axe.Name = "Fine Axe";
        var list = game.Master.LeveledItems.AddNew("Loot");
        list.Entries = [Entry(sword)];
        game.Mod("Axes").LeveledItems.GetOrAddAsOverride(list).Entries = [Entry(axe), Entry(sword)];
        game.Mod("Bows").LeveledItems.GetOrAddAsOverride(list).Entries = [Entry(sword), Entry(bow)];
        using var project = ProjectSetup.Open(game.Write(), patchers: [new FakePatcher("p", [], checks: [new FakeCheck("c", true, _ => new("t", [
            new(HealthLevel.Warning, "c", new Contract.PatcherText("lost"), [new PluginSubject(ModKey.FromFileName("Bows.esp")), new RecordSubject(list.FormKey, "LeveledItem")])]))])]);
        var main = Show(project);
        await Ui.Until(() => project.Health.Checks.Count == 1, "the check").ConfigureAwait(true);
        await project.Health.Open.Execute(null).ToTask().ConfigureAwait(true);
        project.Health.List.Selected = project.Health.List.Items.OfType<FindingItem>().ShouldHaveSingleItem();
        Settle();

        var health = main.OwnedWindows.OfType<HealthWindow>().ShouldHaveSingleItem();
        var button = health.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && Equals(b.Content, Strings.CompareVersions)).ShouldHaveSingleItem();
        button.Command!.Execute(button.CommandParameter);
        var compare = project.Compare!;
        await Ui.Until(() => compare.Rows.Count > 0, "the list's versions", () => compare.Error ?? compare.Empty ?? "").ConfigureAwait(true);
        Settle();

        compare.Columns.ShouldBe([new("Skyrim.esm", false), new("Axes.esp", false), new("Bows.esp", false), new("Merge Preview", true)]);
        var axes = compare.Rows.Single(r => r.Name.Contains("Fine Axe", StringComparison.Ordinal));
        axes.Cells.Select(c => (c.Text is not null, c.Changed, c.Lost)).ShouldBe([(false, false, false), (true, true, true), (false, true, true), (true, true, false)]);
        compare.Rows.Single(r => r.Name.Contains("Sword", StringComparison.Ordinal)).Cells.ShouldAllBe(c => c.Text != null && !c.Changed);
        (axes.Name, axes.Cells[1].Text).ShouldBe(($"Fine Axe ({axe.FormKey})", "Level 1, Count 1"));
        // as many entries as the version before, but not the same
        compare.Rows.Single(r => r.Name == "Entries").Cells.Select(c => (c.Text, c.Changed)).ShouldBe([("Entries: 1", false), ("Entries: 2", true), ("Entries: 2", true), ("Entries: 3", true)]);
        axes.CanExpand.ShouldBeTrue();
        axes.Expanded.ShouldBeFalse();
        var window = main.OwnedWindows.OfType<CompareWindow>().ShouldHaveSingleItem();
        var grid = window.FindControl<DataGrid>("Fields")!;
        (grid.Columns.Count, grid.FrozenColumnCount).ShouldBe((5, 1));
        Cells(grid).ShouldContain(c => c.FontWeight == FontWeight.Bold && c.Classes.Contains("danger") && c.Text == axes.Cells[1].Text);

        compare.Rows.ShouldNotContain(r => r.Name == "Reference");
        await axes.Toggle.Execute().ToTask().ConfigureAwait(true);
        compare.Rows.Single(r => r.Name == "Reference").Cells.Select(c => c.Text != null).ShouldBe([false, true, false, true]);
        errors.Logged.ShouldBeEmpty();
        main.Close();
    });

    [Fact]
    public Task ARecordComparedFromTheListFollowsTheProjectsEditsInOneWindowReusedForTheNext() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var plate = game.Master.Armors.AddNew("Plate");
        plate.Value = 10;
        var hood = game.Master.Armors.AddNew("Hood");
        game.Mod("Prices").Armors.GetOrAddAsOverride(plate).Value = 20;
        using var project = ProjectSetup.Open(game.Write());
        var main = Show(project);
        await Ui.Until(() => project.Records!.Rows.Count == 2, "the armors").ConfigureAwait(true);
        var compare = project.Compare!;
        project.Records!.Compare.Execute(project.Records.Rows.Single(r => r.Record.FormKey == plate.FormKey)).Subscribe();
        await Ui.Until(() => compare.Rows.Count == 1, "the price").ConfigureAwait(true);
        compare.Rows[0].Cells.Select(c => (c.Text, c.Changed, c.Lost)).ShouldBe([("10", false, false), ("20", true, false)]);

        await project.Act.Execute([new AddRule(new Edit(plate.FormKey, new SetField(RecordField.Value, 30)))]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => compare.Columns.Count == 3, "the edit").ConfigureAwait(true);
        compare.Rows.ShouldHaveSingleItem().Cells.Select(c => (c.Text, c.Changed, c.Lost)).ShouldBe([("10", false, false), ("20", true, true), ("30", true, false)]);
        compare.Columns.ShouldNotContain(c => c.Offered);

        var window = main.OwnedWindows.OfType<CompareWindow>().ShouldHaveSingleItem();
        project.Records.Compare.Execute(project.Records.Rows.Single(r => r.Record.FormKey == hood.FormKey)).Subscribe();
        await Ui.Until(() => compare.Columns.Count == 1, "the hood").ConfigureAwait(true);
        main.OwnedWindows.OfType<CompareWindow>().ShouldHaveSingleItem().ShouldBeSameAs(window);
        compare.Empty.ShouldNotBeNull();
        window.Close();
        compare.Subject.ShouldBeNull();
        main.Close();
    });

    [Fact]
    public Task ManyPluginsScrollSidewaysUnderTheFrozenFields() => Headless.Run(async () =>
    {
        const int Plugins = 30;
        var layers = Enumerable.Range(0, Plugins).Select(i => $"P{i}.esp").ToArray();
        using var compare = new CompareViewModel();
        var window = new CompareWindow(compare) { Width = 900, Height = 400 };
        window.Show();
        compare.Open.Execute(new Fakes.FakeSubject("Plate")
        {
            Inspected = () => Task.FromResult(new Core.Inspection.InspectedRecord(
                new FormKey(ModKey.FromFileName("P0.esp"), 0x800), layers, [new("Weight", [.. layers.Select((_, i) => $"w{i}")], new Contract.Problem?[Plugins], Plugins - 1, [])])),
        }).Subscribe();
        await Ui.Until(() => compare.Rows.Count == 1, "the weights").ConfigureAwait(true);
        Settle();
        var grid = window.FindControl<DataGrid>("Fields")!;
        bool Lies(string text) => Cells(grid).Single(c => c.Text == text).TranslatePoint(default, grid) is { X: >= 0 } at && at.X < grid.Bounds.Width;
        Lies("w0").ShouldBeTrue();
        Lies($"w{Plugins - 1}").ShouldBeFalse();

        grid.ScrollIntoView(compare.Rows[0], grid.Columns[^1]);
        Settle();

        Lies($"w{Plugins - 1}").ShouldBeTrue();
        Lies(Strings.EditWeight).ShouldBeTrue();
        Lies("w0").ShouldBeFalse();
        window.Close();
    });

    private static LeveledItemEntry Entry(Weapon item) => new() { Data = new LeveledItemEntryData { Reference = item.ToLink<IItemGetter>(), Level = 1, Count = 1 } };

    private static List<TextBlock> Cells(DataGrid grid) =>
        [.. grid.GetVisualDescendants().OfType<DataGridCell>().Where(c => c.IsEffectivelyVisible).SelectMany(c => c.GetVisualDescendants().OfType<TextBlock>()).Where(t => t.IsEffectivelyVisible)];

    private static Window Show(ProjectViewModel project)
    {
        var main = new Window { Width = 1200, Height = 800, Content = new ProjectView { DataContext = project } };
        main.Show();
        Settle();
        return main;
    }

    private static void Settle() => Dispatcher.UIThread.RunJobs();
}
