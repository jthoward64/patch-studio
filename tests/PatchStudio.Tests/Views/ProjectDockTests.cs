// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Dock.Avalonia.Controls;
using Dock.Model.Controls;
using Dock.Model.Core;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>A project's panels in a dock control, laid out as the project view lays them.</summary>
public sealed class ProjectDockTests
{
    public static TheoryData<string> Layouts => [.. LayoutLibrary.Presets, "saved"];

    [Theory]
    [MemberData(nameof(Layouts))]
    public Task NoPanelCanBePulledOutToAWindow(string layout) => Headless.Run(() =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        var factory = new ProjectDockFactory(project);
        var root = Lay(factory, layout, game.Tree.Path("saved.xml"));
        var dock = new DockControl { Factory = factory, Layout = root };
        var panels = ProjectDockFactory.Dockables(root).Where(d => ProjectDockFactory.PanelIds.Contains(d.Id)).ToList();

        panels.Select(p => p.Id).Order().ShouldBe(ProjectDockFactory.PanelIds.Order());
        foreach (var panel in panels)
        {
            var dragged = panel switch
            {
                ITool tool => dock.DockManager.ValidateTool(tool, panel.Owner!, DragAction.Move, DockOperation.Window, bExecute: false),
                IDocument document => dock.DockManager.ValidateDocument(document, panel.Owner!, DragAction.Move, DockOperation.Window, bExecute: false),
                _ => throw new ShouldAssertException($"{panel.Id} is neither a tool nor a document"),
            };
            dragged.ShouldBeFalse($"{panel.Id} can be dragged out to a window");
            factory.FloatDockable(panel);
        }
        (root.Windows ?? []).ShouldBeEmpty();
        return Task.CompletedTask;
    });

    [Fact]
    public Task AKeptTraitsTabsPinSaysWhatItMeansToTheScreenReaderAsItsTooltipDoes() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.SelectionTraits is not null, "the Traits tab").ConfigureAwait(true);

        var pin = new PatchStudio.Views.Projects.Panels.TabIcons().Build(new PatchStudio.Views.Projects.Panels.KeptTraitsPanel(project.SelectionTraits!)).ShouldNotBeNull();

        (Avalonia.Automation.AutomationProperties.GetName(pin), Avalonia.Controls.ToolTip.GetTip(pin)).ShouldBe((Resources.Strings.KeptTabTip, Resources.Strings.KeptTabTip));
    });

    [Theory]
    [MemberData(nameof(Layouts))]
    public Task TraitsIsTheOnlyDocumentAndCanNotBeClosedOrMoved(string layout) => Headless.Run(() =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        var factory = new ProjectDockFactory(project);
        var root = Lay(factory, layout, game.Tree.Path("saved.xml"));

        var documents = ProjectDockFactory.Dockables(root).OfType<IDocumentDock>().ShouldHaveSingleItem();
        documents.CanCreateDocument.ShouldBeFalse();
        var traits = documents.VisibleDockables.ShouldNotBeNull().ShouldHaveSingleItem().ShouldBeAssignableTo<IDocument>().ShouldNotBeNull();
        traits.Id.ShouldBe("Traits");
        traits.CanClose.ShouldBeFalse();
        traits.CanDrag.ShouldBeFalse();
        traits.ShouldNotBeAssignableTo<ITool>();
        ProjectDockFactory.Dockables(root).Where(d => d is IDocument and not ITool).ShouldHaveSingleItem();
        return Task.CompletedTask;
    });

    [Theory]
    [MemberData(nameof(Layouts))]
    public Task ToolsStayOutOfTheDocumentsAndTraitsOutOfTheTools(string layout) => Headless.Run(() =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        var factory = new ProjectDockFactory(project);
        var root = Lay(factory, layout, game.Tree.Path("saved.xml"));
        var dock = new DockControl { Factory = factory, Layout = root };
        var documents = ProjectDockFactory.Dockables(root).OfType<IDocumentDock>().Single();
        var traits = documents.VisibleDockables!.OfType<IDocument>().Single();
        var toolDocks = ProjectDockFactory.Dockables(root).OfType<IToolDock>().ToList();
        var records = toolDocks.Single(d => d.VisibleDockables!.Any(p => p.Id == "Records"));
        var inspector = ProjectDockFactory.Dockables(root).OfType<ITool>().Single(t => t.Id == "Inspector");

        foreach (var tool in ProjectDockFactory.Dockables(root).OfType<ITool>())
        {
            dock.DockManager.ValidateTool(tool, documents, DragAction.Move, DockOperation.Fill, bExecute: false).ShouldBeFalse($"{tool.Id} can join the documents");
            dock.DockManager.ValidateTool(tool, traits, DragAction.Move, DockOperation.Fill, bExecute: false).ShouldBeFalse($"{tool.Id} can join Traits");
        }
        foreach (var tools in toolDocks)
        {
            dock.DockManager.ValidateDocument(traits, tools, DragAction.Move, DockOperation.Fill, bExecute: false).ShouldBeFalse($"Traits can join {tools.Id}");
        }
        dock.DockManager.ValidateTool(inspector, records, DragAction.Move, DockOperation.Fill, bExecute: false).ShouldBeTrue("tools can no longer move between tool docks");
        dock.DockManager.ValidateTool(inspector, documents, DragAction.Move, DockOperation.Left, bExecute: false).ShouldBeTrue("tools can no longer split beside Traits");
        return Task.CompletedTask;
    });

    // a preset, or the standard one saved and loaded back
    private static IRootDock Lay(ProjectDockFactory factory, string layout, string path)
    {
        if (layout != "saved")
        {
            return Initialized(factory, factory.Preset(layout));
        }
        LayoutStore.Save(factory.Preset(LayoutLibrary.StandardPreset), path).ShouldBeTrue();
        return Initialized(factory, LayoutStore.Load(factory, path).ShouldNotBeNull());
    }

    private static IRootDock Initialized(ProjectDockFactory factory, IRootDock root)
    {
        factory.InitLayout(root);
        return root;
    }
}
