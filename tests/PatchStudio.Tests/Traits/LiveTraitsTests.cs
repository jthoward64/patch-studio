// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects;
using static PatchStudio.Tests.Traits.ArmoryProject;

namespace PatchStudio.Tests.Traits;

/// <summary>The Traits tab that follows the record list's selection, with no tab kept.</summary>
public sealed class LiveTraitsTests
{
    [Fact]
    public Task TraitsFollowEachNewSelection() => Headless.Run(async () =>
    {
        using var game = Game();
        using var project = await Opened(game).ConfigureAwait(true);

        ProjectSetup.Select(project, Row(project, "Plate Cuirass"));
        await Ui.Until(() => Weight(project.Traits!).Text == "30", "the plate's weight", () => Weight(project.Traits!).Text).ConfigureAwait(true);
        ProjectSetup.Select(project, Row(project, "Iron Helmet"));
        await Ui.Until(() => Weight(project.Traits!).Text == "5", "the helmet's weight", () => Weight(project.Traits!).Text).ConfigureAwait(true);
    });

    [Fact]
    public Task TraitsFollowEachRowPickedInTheGrid() => Headless.Run(async () =>
    {
        using var game = Game();
        using var project = await Opened(game).ConfigureAwait(true);
        var window = new Window { Width = 1200, Height = 800, Content = new ProjectView { DataContext = project } };
        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<DataGridRow>().Count() == 2, "the armor rows").ConfigureAwait(true);
        var grid = window.GetVisualDescendants().OfType<DataGrid>().Single(g => g.Name == "Records");

        grid.SelectedItem = Row(project, "Plate Cuirass");
        await Ui.Until(() => Weight(project.Traits!).Text == "30", "the plate's weight", () => Weight(project.Traits!).Text).ConfigureAwait(true);
        grid.SelectedItem = Row(project, "Iron Helmet");
        await Ui.Until(() => Weight(project.Traits!).Text == "5", "the helmet's weight", () => Weight(project.Traits!).Text).ConfigureAwait(true);
        window.Close();
    });

    [Fact]
    public Task TraitsFollowTheSelectionAcrossRecordTypes() => Headless.Run(async () =>
    {
        using var game = Game();
        using var project = await Opened(game).ConfigureAwait(true);
        var records = project.Records!;
        var armor = records.Kind!;

        ProjectSetup.Select(project, Row(project, "Plate Cuirass"));
        records.Kind = records.Kinds.Single(k => k.Name == "Weapon");
        await Ui.Until(() => records.Rows.Select(r => r.Name).SequenceEqual(["Iron Sword"]), "the sword listed").ConfigureAwait(true);
        ProjectSetup.Select(project, Row(project, "Iron Sword"));
        await Ui.Until(() => Weight(project.Traits!).Text == "9", "the sword's weight", () => Weight(project.Traits!).Text).ConfigureAwait(true);

        records.Kind = armor;
        await Ui.Until(() => records.Rows.Count == 2, "the armors listed").ConfigureAwait(true);
        ProjectSetup.Select(project, Row(project, "Iron Helmet"));
        await Ui.Until(() => Weight(project.Traits!).Text == "5", "the helmet's weight", () => Weight(project.Traits!).Text).ConfigureAwait(true);
    });

    [Fact]
    public Task TheDrawnTraitsFollowRowsPickedInTheGridAcrossRecordTypes() => Headless.Run(async () =>
    {
        using var game = Game();
        using var project = await Opened(game).ConfigureAwait(true);
        var records = project.Records!;
        var armor = records.Kind!;
        var window = new Window { Width = 1200, Height = 800, Content = new ProjectView { DataContext = project } };
        window.Show();

        await Pick("Plate Cuirass", "30").ConfigureAwait(true);
        records.Kind = records.Kinds.Single(k => k.Name == "Weapon");
        await Ui.Until(() => records.Rows.Count == 1, "the sword listed").ConfigureAwait(true);
        await Pick("Iron Sword", "9").ConfigureAwait(true);
        records.Kind = armor;
        await Ui.Until(() => records.Rows.Count == 2, "the armors listed").ConfigureAwait(true);
        await Pick("Iron Helmet", "5").ConfigureAwait(true);
        window.Close();

        async Task Pick(string name, string weight)
        {
            await Ui.Until(() => window.GetVisualDescendants().OfType<DataGridRow>().Any(r => r.DataContext is RecordRowViewModel row && row.Name == name), name + "'s row").ConfigureAwait(true);
            window.GetVisualDescendants().OfType<DataGrid>().Single(g => g.Name == "Records").SelectedItem = Row(project, name);
            await Ui.Until(() => DrawnWeight() == weight, name + "'s weight drawn", () => $"drawn {DrawnWeight()}, model {Weight(project.Traits!).Text}").ConfigureAwait(true);
        }

        string? DrawnWeight() => window.GetVisualDescendants().OfType<TextBox>()
            .SingleOrDefault(t => Avalonia.Automation.AutomationProperties.GetName(t) == Resources.Strings.EditWeight && t.IsEffectivelyVisible)?.Text;
    });
}
