// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.VisualTree;
using Dock.Avalonia.Controls;
using Dock.Model.Controls;
using PatchStudio.Contract.Edits;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects;
using PatchStudio.Views.Projects.Panels;
using Shouldly;
using static PatchStudio.Tests.Traits.ArmoryProject;

namespace PatchStudio.Tests.Traits;

/// <summary>Traits kept in tabs of their own for the records they were opened on, beside the Traits that follow the selection.</summary>
public sealed class KeptTraitsTests
{
    [Fact]
    public Task AKeptTabShowsAndEditsItsOwnRecordWhileTheSelectionMoves() => Headless.Run(async () =>
    {
        using var game = Game();
        using var project = await Opened(game).ConfigureAwait(true);
        var (plate, helmet) = (Row(project, "Plate Cuirass"), Row(project, "Iron Helmet"));
        ProjectSetup.Select(project, plate);
        await Keep(project, plate, 1).ConfigureAwait(true);
        var kept = project.Kept.ShouldHaveSingleItem();
        kept.Title.ShouldBe("Plate Cuirass");
        var keptWeight = Weight(kept.Traits);
        var liveWeight = Weight(project.Traits!);

        ProjectSetup.Select(project, helmet);
        await Ui.Until(() => liveWeight.Text == "5" && keptWeight.Text == "30", "the helmet selected and the plate kept",
            () => $"live {liveWeight.Text}, kept {keptWeight.Text}").ConfigureAwait(true);
        keptWeight.Text = "40";
        await keptWeight.Commit.Execute().ToTask().ConfigureAwait(true);

        await Ui.Until(() => keptWeight.Text == "40", "the kept plate's new weight").ConfigureAwait(true);
        var set = project.Session!.Replay.Edits.Where(e => e.Edit.Change is SetField { Field: RecordField.Weight }).ShouldHaveSingleItem();
        set.Edit.Target.ShouldBe(plate.Record.FormKey);
        liveWeight.Text.ShouldBe("5");
    });

    [Fact]
    public Task KeepingARowInTheSelectionKeepsTheSelectionAndOneOutsideItKeepsThatRowAlone() => Headless.Run(async () =>
    {
        using var game = Game();
        using var project = await Opened(game).ConfigureAwait(true);
        var (plate, helmet) = (Row(project, "Plate Cuirass"), Row(project, "Iron Helmet"));

        ProjectSetup.Select(project, plate, helmet);
        await Keep(project, plate, 1).ConfigureAwait(true);
        ProjectSetup.Select(project, plate);
        await Keep(project, helmet, 2).ConfigureAwait(true);

        project.Kept.Select(t => t.Title).ShouldBe(["2 selected", "Iron Helmet"]);
    });

    [Fact]
    public Task AKeptTabOpensBesideTraitsOutlivesALayoutResetAndIsReleasedWhenClosed() => Headless.Run(async () =>
    {
        using var game = Game();
        using var project = await Opened(game).ConfigureAwait(true);
        var view = new ProjectView { DataContext = project };
        var window = new Window { Width = 1200, Height = 800, Content = view };
        window.Show();
        var dock = view.GetLogicalDescendants().OfType<DockControl>().Single();
        var plate = Row(project, "Plate Cuirass");

        await Keep(project, plate, 1).ConfigureAwait(true);

        var kept = project.Kept.ShouldHaveSingleItem();
        var documents = Documents(dock);
        documents.VisibleDockables!.Select(d => d.Title).ShouldBe([Resources.Strings.EditorTitle, "Plate Cuirass"]);
        documents.ActiveDockable.ShouldBeOfType<KeptTraitsPanel>().Context.ShouldBeSameAs(kept.Document);
        LayoutStore.Save((IRootDock)dock.Layout!, game.Tree.Path("saved.xml")).ShouldBeTrue();
        (await File.ReadAllTextAsync(game.Tree.Path("saved.xml"), TestContext.Current.CancellationToken).ConfigureAwait(true)).ShouldNotContain("Kept");

        await project.ResetLayout.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Documents(dock).VisibleDockables!.OfType<KeptTraitsPanel>().Any(), "the kept tab in the new layout").ConfigureAwait(true);
        dock.Factory!.CloseDockable(Documents(dock).VisibleDockables!.OfType<KeptTraitsPanel>().Single());

        project.Kept.ShouldBeEmpty();
        Documents(dock).VisibleDockables!.ShouldHaveSingleItem().ShouldBeOfType<TraitsPanel>();
        window.Close();
    });

    [Fact]
    public Task AKeptTabCarriesAPinAndFramesItsPanelWhileTheSelectionsTabDoesNeither() => Headless.Run(async () =>
    {
        using var game = Game();
        using var project = await Opened(game).ConfigureAwait(true);
        var view = new ProjectView { DataContext = project };
        var window = new Window { Width = 1200, Height = 800, Content = view };
        window.Show();
        var dock = view.GetLogicalDescendants().OfType<DockControl>().Single();

        await Keep(project, Row(project, "Plate Cuirass"), 1).ConfigureAwait(true);
        await Ui.Until(() => Frame(view, kept: true) is not null, "the kept tab's panel").ConfigureAwait(true);

        Pins(view, typeof(KeptTraitsPanel)).ShouldHaveSingleItem();
        Pins(view, typeof(TraitsPanel)).ShouldBeEmpty();
        var accent = window.TryFindResource("SemiColorPrimary", window.ActualThemeVariant, out var brush) ? brush : null;
        Frame(view, kept: true)!.BorderBrush.ShouldBeSameAs(accent);

        dock.Factory!.SetActiveDockable(Documents(dock).VisibleDockables!.OfType<TraitsPanel>().Single());
        await Ui.Until(() => Frame(view, kept: false) is not null, "the selection's panel").ConfigureAwait(true);
        Frame(view, kept: false)!.BorderBrush.ShouldBeOfType<ImmutableSolidColorBrush>().Color.ShouldBe(Colors.Transparent);
        window.Close();
    });

    // the pins on the tabs of panels of a type, each with its tooltip
    private static List<Viewbox> Pins(ProjectView view, Type panel) =>
    [
        .. view.GetVisualDescendants().OfType<DocumentTabStripItem>().Where(t => t.DataContext?.GetType() == panel)
            .SelectMany(t => t.GetVisualDescendants().OfType<Viewbox>())
            .Where(v => (ToolTip.GetTip(v) as string) == Resources.Strings.KeptTabTip),
    ];

    // the frame of the Traits panel in view, a kept tab's or the selection's
    private static Border? Frame(ProjectView view, bool kept) =>
        view.GetVisualDescendants().OfType<PatchStudio.Views.Projects.TraitsDocumentView>().Where(v => v.IsEffectivelyVisible && v.Classes.Contains("kept") == kept)
            .SelectMany(v => v.GetVisualDescendants().OfType<Border>()).FirstOrDefault(b => b.Name == "Frame");

    private static IDocumentDock Documents(DockControl dock) => ProjectDockFactory.Dockables(dock.Layout!).OfType<IDocumentDock>().Single();

    // the tab arrives on the main thread once the command has run
    private static async Task Keep(ProjectViewModel project, RecordRowViewModel row, int tabs)
    {
        await project.Records!.KeepTraits.Execute(row).ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Kept.Count == tabs, "the kept tab").ConfigureAwait(true);
    }
}
