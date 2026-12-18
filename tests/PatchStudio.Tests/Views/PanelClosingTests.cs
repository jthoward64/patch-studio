// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Dock.Avalonia.Controls;
using Dock.Model.Controls;
using Dock.Model.Core;
using Dock.Model.Inpc.Controls;
using PatchStudio.Core.Patchers;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views;
using PatchStudio.Views.Projects;
using PatchStudio.Tests.Logging;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>Panels closed from their tabs and brought back from the View menu.</summary>
[Collection(GlobalLog.Name)]
public sealed class PanelClosingTests
{
    public static TheoryData<string> Presets => [.. LayoutLibrary.Presets];

    private static IEnumerable<string> ToolIds => ProjectDockFactory.PanelIds.Where(id => id != "Traits");

    [Theory]
    [MemberData(nameof(Presets))]
    public Task EveryToolClosesAndReopensInItsDockAndTraitsStays(string preset) => Headless.Run(() =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        var factory = new ProjectDockFactory(project);
        var root = factory.Preset(preset);
        factory.InitLayout(root);
        var homes = ToolIds.ToDictionary(id => id, id => Find(root, id).Owner.ShouldNotBeNull());

        foreach (var id in ToolIds)
        {
            factory.CloseDockable(Find(root, id));
        }
        var traits = Find(root, "Traits");
        factory.CloseDockable(traits);

        root.HiddenDockables.ShouldNotBeNull().Select(p => p.Id).ShouldBe(ToolIds, ignoreOrder: true);
        traits.Owner.ShouldBeAssignableTo<IDocumentDock>().ShouldNotBeNull().VisibleDockables!.ShouldContain(traits);
        foreach (var id in ToolIds)
        {
            factory.Show(root, id);
            var panel = Find(root, id);
            panel.Owner.ShouldBeSameAs(homes[id], $"{id} reopened elsewhere");
            panel.Owner.ShouldBeAssignableTo<IDock>().ShouldNotBeNull().ActiveDockable.ShouldBeSameAs(panel, $"{id} reopened behind another tab");
        }
        root.HiddenDockables.ShouldBeEmpty();
        return Task.CompletedTask;
    });

    [Fact]
    public Task AClosedPanelDoesNoWorkUntilItIsReopened() => Headless.Run(() =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        var factory = new ProjectDockFactory(project);
        var root = factory.Preset(LayoutLibrary.StandardPreset);
        factory.InitLayout(root);
        var previews = project.Previews.ShouldNotBeNull();
        factory.Show(root, "Previews");
        previews.IsShown.ShouldBeTrue();
        var title = Find(root, "Previews").Title;
        using var log = LogCapture.Start();

        factory.CloseDockable(Find(root, "Previews"));
        previews.IsShown.ShouldBeFalse();
        log.Text.ShouldContain($"info Ui: Closed the {title} panel");

        factory.Show(root, "Previews");
        previews.IsShown.ShouldBeTrue();
        log.Text.ShouldContain($"dbug Ui: Showing the {title} panel");
        return Task.CompletedTask;
    });

    [Fact]
    public Task TheInspectorReadsOnlyWhileItIsTheTabInView() => Headless.Run(() =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        var factory = new ProjectDockFactory(project);
        var root = factory.Preset(LayoutLibrary.StandardPreset);
        factory.InitLayout(root);
        var inspector = project.Inspector.ShouldNotBeNull();
        factory.Show(root, "Inspector");
        inspector.IsShown.ShouldBeTrue();

        factory.CloseDockable(Find(root, "Inspector"));

        inspector.IsShown.ShouldBeFalse();
        return Task.CompletedTask;
    });

    [Fact]
    public Task APanelWhoseDockIsGoneReopensBesideTheInspector() => Headless.Run(() =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        var factory = new ProjectDockFactory(project);
        var root = factory.Preset(LayoutLibrary.StandardPreset);
        factory.InitLayout(root);
        var records = Find(root, "Records");
        factory.CloseDockable(records);
        records.OriginalOwner = new ToolDock { Id = "Gone" };

        factory.Show(root, "Records");

        records.Owner.ShouldNotBeNull().Id.ShouldBe("Details");
        ProjectDockFactory.Dockables(root).ShouldContain(records);
        return Task.CompletedTask;
    });

    [Fact]
    public Task ClosedPanelsStayClosedWhenTheLayoutIsLoadedAndReopenInTheirDock() => Headless.Run(() =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        var factory = new ProjectDockFactory(project);
        var saved = factory.Preset(LayoutLibrary.StandardPreset);
        factory.InitLayout(saved);
        factory.CloseDockable(Find(saved, "Records"));
        factory.CloseDockable(Find(saved, "Texture"));
        LayoutStore.Save(saved, game.Tree.Path("saved.xml")).ShouldBeTrue();

        var loaded = LayoutStore.Load(factory, game.Tree.Path("saved.xml")).ShouldNotBeNull();
        factory.InitLayout(loaded);

        loaded.HiddenDockables.ShouldNotBeNull().Select(p => p.Id).ShouldBe(["Records", "Texture"], ignoreOrder: true);
        Find(loaded, "Texture").Context.ShouldBeSameAs(project.Texture);
        factory.Show(loaded, "Records");
        factory.Show(loaded, "Texture");
        Find(loaded, "Records").Owner.ShouldNotBeNull().Id.ShouldBe("RecordList");
        Find(loaded, "Texture").Owner.ShouldNotBeNull().Id.ShouldBe("Details");
        return Task.CompletedTask;
    });

    [Fact]
    public Task TheViewMenuReopensAPanelInTheProjectView() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        var view = new ProjectView { DataContext = project };
        var window = new Window { Width = 1200, Height = 800, Content = view };
        window.Show();
        var dock = view.GetLogicalDescendants().OfType<DockControl>().Single();
        var factory = (ProjectDockFactory)dock.Factory!;
        var root = (IRootDock)dock.Layout!;
        factory.CloseDockable(Find(root, "Model"));

        await project.ShowPanel.Execute("Model").ToTask().ConfigureAwait(true);

        await Ui.Until(() => root.HiddenDockables?.Count == 0, "Model to reopen").ConfigureAwait(true);
        Find(root, "Model").Owner.ShouldNotBeNull().Id.ShouldBe("Details");
        window.Close();
    });

    [Fact]
    public Task TheViewMenuListsEveryPanelButTraitsByItsTitle() => Headless.Run(() =>
    {
        using var game = new SkyrimMo2();
        var config = TestTemp.Path("config");
        var data = new UserData(Path.Combine(config, "modlists.xml"), Path.Combine(config, "settings.xml"), Path.Combine(config, "gui.xml"), () => []);
        var window = new MainWindow { ViewModel = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), data) };
        var panels = window.GetLogicalDescendants().OfType<MenuItem>().Single(m => Equals(m.Header, Strings.MenuPanels));

        var items = panels.Items.TakeWhile(i => i is not Separator).OfType<MenuItem>().ToList();
        items.Select(m => m.CommandParameter).ShouldBe(ToolIds);
        panels.Items.SkipWhile(i => i is not Separator).OfType<MenuItem>().Select(m => m.CommandParameter).ShouldBe(["Mesh3D", "Texture", "Model"]);
        // read past each item's access key
        items.Select(m => ((string)m.Header!).Replace("_", "", StringComparison.Ordinal)).ShouldBe(ToolIds.Select(id => ProjectDockFactory.Panel(id)!.Title));
        return Task.CompletedTask;
    });

    private static IDockable Find(IRootDock root, string id) => ProjectDockFactory.Dockables(root).Single(d => d.Id == id);
}
