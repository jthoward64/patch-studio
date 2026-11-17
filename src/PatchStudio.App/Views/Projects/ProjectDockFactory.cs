// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Dock.Model.Avalonia;
using Dock.Model.Avalonia.Controls;
using Dock.Model.Controls;
using Dock.Model.Core;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Editing;
using PatchStudio.Views.Inspection;
using PatchStudio.Views.Traits;

namespace PatchStudio.Views.Projects;

/// <summary>A project's panels: the record list as a document, Traits and editing beside it, the inspector below them.</summary>
/// <remarks>Panel content is a template, so Dock can rebuild a view after moving it to another host.</remarks>
internal sealed class ProjectDockFactory(ProjectViewModel project) : Factory
{
    public override IRootDock CreateLayout()
    {
        var records = new Document { Id = "Records", Title = Strings.PanelRecords, CanClose = false, Content = View(() => new RecordListView { DataContext = project.Records }) };
        var documents = new DocumentDock
        {
            Id = "Documents",
            VisibleDockables = CreateList<IDockable>(records),
            ActiveDockable = records,
            Proportion = 0.56,
        };
        var traits = Panel("Traits", Strings.TraitsTitle, () => new TraitsView { DataContext = project.Traits });
        var edit = Panel("Edit", Strings.EditTitle, () => new ManualEditView { DataContext = project.Editor });
        var inspector = Panel("Inspector", Strings.PanelInspector, () => new InspectorView { DataContext = project.Inspector });
        var actions = new ToolDock { Id = "Actions", Proportion = 0.6, VisibleDockables = CreateList<IDockable>(traits, edit), ActiveDockable = traits };
        var details = new ToolDock { Id = "Details", Proportion = 0.4, VisibleDockables = CreateList<IDockable>(inspector), ActiveDockable = inspector };
        var side = new ProportionalDock
        {
            Id = "Side",
            Orientation = Orientation.Vertical,
            Proportion = 0.44,
            VisibleDockables = CreateList<IDockable>(actions, new ProportionalDockSplitter(), details),
        };
        var main = new ProportionalDock
        {
            Id = "Main",
            Orientation = Orientation.Horizontal,
            VisibleDockables = CreateList<IDockable>(documents, new ProportionalDockSplitter(), side),
            ActiveDockable = documents,
        };
        var root = (RootDock)CreateRootDock();
        root.Id = "Root";
        root.IsCollapsable = false;
        root.VisibleDockables = CreateList<IDockable>(main);
        root.DefaultDockable = main;
        root.ActiveDockable = main;
        return root;
    }

    private static Tool Panel(string id, string title, Func<Control> view) => new() { Id = id, Title = title, CanClose = false, Content = View(view) };

    private static Func<IServiceProvider, object> View(Func<Control> view) => _ => view();
}
