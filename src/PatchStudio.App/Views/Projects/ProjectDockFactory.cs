// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Dock.Model.Controls;
using Dock.Model.Core;
using Dock.Model.Inpc;
using Dock.Model.Inpc.Controls;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects.Panels;

namespace PatchStudio.Views.Projects;

/// <summary>A project's panels: the record list as a document, Traits and editing beside it, the inspector and previews below them.</summary>
internal sealed class ProjectDockFactory(ProjectViewModel project) : Factory
{
    /// <summary>The panels by id, as layouts name them.</summary>
    public static IReadOnlyList<string> PanelIds { get; } = ["Records", "Traits", "Edit", "Inspector", "Previews"];

    /// <summary>A new panel; null for an id no panel has.</summary>
    public static IDockable? Panel(string id) => id switch
    {
        "Records" => new RecordsPanel { Id = id, Title = Strings.PanelRecords, CanClose = false },
        "Traits" => new TraitsPanel { Id = id, Title = Strings.TraitsTitle, CanClose = false },
        "Edit" => new EditPanel { Id = id, Title = Strings.EditTitle, CanClose = false },
        "Inspector" => new InspectorPanel { Id = id, Title = Strings.PanelInspector, CanClose = false },
        "Previews" => new PreviewsPanel { Id = id, Title = Strings.PanelPreviews, CanClose = false },
        _ => null,
    };

    /// <summary>A root holding the layout's main dock.</summary>
    public IRootDock Root(IDockable main)
    {
        var root = (RootDock)CreateRootDock();
        root.Id = "Root";
        root.IsCollapsable = false;
        root.VisibleDockables = CreateList(main);
        root.DefaultDockable = main;
        root.ActiveDockable = main;
        return root;
    }

    public override IRootDock CreateLayout()
    {
        var records = Panel("Records")!;
        var documents = new DocumentDock { Id = "Documents", VisibleDockables = CreateList(records), ActiveDockable = records, Proportion = 0.56 };
        var traits = Panel("Traits")!;
        var edit = Panel("Edit")!;
        var inspector = Panel("Inspector")!;
        var previews = Panel("Previews")!;
        var actions = new ToolDock { Id = "Actions", Proportion = 0.6, VisibleDockables = CreateList(traits, edit), ActiveDockable = traits };
        var details = new ToolDock { Id = "Details", Proportion = 0.4, VisibleDockables = CreateList(inspector, previews), ActiveDockable = inspector };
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
        return Root(main);
    }

    // fresh or restored, each panel gets its view model
    public override void InitLayout(IDockable layout)
    {
        base.InitLayout(layout);
        foreach (var dockable in Dockables(layout))
        {
            dockable.Context = dockable switch
            {
                RecordsPanel => project.Records,
                TraitsPanel => project.Traits,
                EditPanel => project.Editor,
                InspectorPanel => project.Inspector,
                PreviewsPanel => project.Previews,
                _ => dockable.Context,
            };
        }
    }

    /// <summary>Every dockable in the layout, floating windows included.</summary>
    public static IEnumerable<IDockable> Dockables(IDockable dockable)
    {
        yield return dockable;
        var children = (dockable as IDock)?.VisibleDockables ?? [];
        var windows = (dockable as IRootDock)?.Windows?.Select(w => w.Layout).OfType<IDockable>() ?? [];
        foreach (var child in children.Concat(windows).SelectMany(Dockables))
        {
            yield return child;
        }
    }
}
