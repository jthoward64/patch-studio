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
    public static IReadOnlyList<string> PanelIds { get; } = ["Records", "Traits", "Edit", "Inspector", "Previews", "Model", "Mesh3D", "Texture"];

    /// <summary>A new panel; null for an id no panel has.</summary>
    public static IDockable? Panel(string id) => id switch
    {
        "Records" => new RecordsPanel { Id = id, Title = Strings.PanelRecords, CanClose = false },
        "Traits" => new TraitsPanel { Id = id, Title = Strings.TraitsTitle, CanClose = false },
        "Edit" => new EditPanel { Id = id, Title = Strings.EditTitle, CanClose = false },
        "Inspector" => new InspectorPanel { Id = id, Title = Strings.PanelInspector, CanClose = false },
        "Previews" => new PreviewsPanel { Id = id, Title = Strings.PanelPreviews, CanClose = false },
        "Model" => new ModelPanel { Id = id, Title = Strings.PanelModel, CanClose = false },
        "Mesh3D" => new Mesh3DPanel { Id = id, Title = Strings.PanelMesh3D, CanClose = false },
        "Texture" => new TexturePanel { Id = id, Title = Strings.PanelTexture, CanClose = false },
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

    /// <summary>A layout that ships; the standard one for an unknown ID.</summary>
    public IRootDock Preset(string id) => id switch
    {
        LayoutLibrary.ColumnsPreset => Columns(),
        LayoutLibrary.RecordsPreset => RecordsFirst(),
        _ => CreateLayout(),
    };

    public override IRootDock CreateLayout()
    {
        var records = Panel("Records")!;
        var documents = new DocumentDock { Id = "Documents", VisibleDockables = CreateList(records), ActiveDockable = records, Proportion = 0.56 };
        var traits = Panel("Traits")!;
        var edit = Panel("Edit")!;
        var inspector = Panel("Inspector")!;
        var previews = Panel("Previews")!;
        var model = Panel("Model")!;
        var mesh3D = Panel("Mesh3D")!;
        var texture = Panel("Texture")!;
        var actions = new ToolDock { Id = "Actions", Proportion = 0.6, VisibleDockables = CreateList(traits, edit), ActiveDockable = traits };
        var details = new ToolDock { Id = "Details", Proportion = 0.4, VisibleDockables = CreateList(inspector, previews, model, mesh3D, texture), ActiveDockable = inspector };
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

    // records, then the Traits and editing, then the inspector and previews, side by side
    private IRootDock Columns()
    {
        var records = Panel("Records")!;
        var traits = Panel("Traits")!;
        var inspector = Panel("Inspector")!;
        var documents = new DocumentDock { Id = "Documents", VisibleDockables = CreateList(records), ActiveDockable = records, Proportion = 0.4 };
        var actions = new ToolDock { Id = "Actions", Proportion = 0.3, VisibleDockables = CreateList(traits, Panel("Edit")!), ActiveDockable = traits };
        var details = new ToolDock { Id = "Details", Proportion = 0.3, VisibleDockables = CreateList(inspector, Panel("Previews")!, Panel("Model")!, Panel("Mesh3D")!, Panel("Texture")!), ActiveDockable = inspector };
        return Root(new ProportionalDock
        {
            Id = "Main",
            Orientation = Orientation.Horizontal,
            VisibleDockables = CreateList<IDockable>(documents, new ProportionalDockSplitter(), actions, new ProportionalDockSplitter(), details),
            ActiveDockable = documents,
        });
    }

    // the record list wide, every tool as a tab beside it
    private IRootDock RecordsFirst()
    {
        var records = Panel("Records")!;
        var traits = Panel("Traits")!;
        var documents = new DocumentDock { Id = "Documents", VisibleDockables = CreateList(records), ActiveDockable = records, Proportion = 0.68 };
        var tools = new ToolDock
        {
            Id = "Tools",
            Proportion = 0.32,
            VisibleDockables = CreateList(traits, Panel("Edit")!, Panel("Inspector")!, Panel("Previews")!, Panel("Model")!, Panel("Mesh3D")!, Panel("Texture")!),
            ActiveDockable = traits,
        };
        return Root(new ProportionalDock
        {
            Id = "Main",
            Orientation = Orientation.Horizontal,
            VisibleDockables = CreateList<IDockable>(documents, new ProportionalDockSplitter(), tools),
            ActiveDockable = documents,
        });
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
                ModelPanel => project.Model,
                Mesh3DPanel => project.Mesh3D,
                TexturePanel => project.Texture,
                _ => dockable.Context,
            };
        }
    }

    public override void OnActiveDockableChanged(IDockable? dockable)
    {
        base.OnActiveDockableChanged(dockable);
        Shown(dockable);
    }

    // a panel is in view when it is the tab its dock shows; panels out of view do no work
    public void Shown(IDockable? layout)
    {
        if (layout is null)
        {
            return;
        }
        foreach (var panel in Dockables(TopOf(layout)))
        {
            var shown = panel.Owner is IDock { ActiveDockable: var active } && ReferenceEquals(active, panel);
            switch (panel)
            {
                case PreviewsPanel when project.Previews is { } previews:
                    previews.IsShown = shown;
                    break;
                case ModelPanel when project.Model is { } model:
                    model.IsShown = shown;
                    break;
                case Mesh3DPanel when project.Mesh3D is { } mesh3D:
                    mesh3D.IsShown = shown;
                    break;
                case TexturePanel when project.Texture is { } texture:
                    texture.IsShown = shown;
                    break;
                default:
                    break;
            }
        }
    }

    private static IDockable TopOf(IDockable dockable)
    {
        while (dockable.Owner is { } owner)
        {
            dockable = owner;
        }
        return dockable;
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
