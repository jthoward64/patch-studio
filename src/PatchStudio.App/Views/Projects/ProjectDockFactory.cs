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

/// <summary>A project's panels: Traits as the document, the record list, the inspector and previews as tools around it.</summary>
internal sealed class ProjectDockFactory(ProjectViewModel project) : Factory
{
    /// <summary>The panels by id, as layouts name them.</summary>
    public static IReadOnlyList<string> PanelIds { get; } = ["Records", "Traits", "Inspector", "Previews", "Model", "Mesh3D", "Texture"];

    /// <summary>A new panel; null for an id no panel has.</summary>
    public static IDockable? Panel(string id) => id switch
    {
        "Records" => new RecordsPanel { Id = id, Title = Strings.PanelRecords, CanClose = false },
        "Traits" => new TraitsPanel { Id = id, Title = Strings.TraitsTitle, CanClose = false, CanDrag = false, AllowedDropOperations = DockOperationMask.None },
        "Inspector" => new InspectorPanel { Id = id, Title = Strings.PanelInspector, CanClose = false },
        "Previews" => new PreviewsPanel { Id = id, Title = Strings.PanelPreviews, CanClose = false },
        "Model" => new ModelPanel { Id = id, Title = Strings.PanelModel, CanClose = false },
        "Mesh3D" => new Mesh3DPanel { Id = id, Title = Strings.PanelMesh3D, CanClose = false },
        "Texture" => new TexturePanel { Id = id, Title = Strings.PanelTexture, CanClose = false },
        _ => null,
    };

    /// <summary>A root holding the layout's main dock, whose panels stay in the window.</summary>
    public IRootDock Root(IDockable main)
    {
        var root = (RootDock)CreateRootDock();
        root.Id = "Root";
        root.IsCollapsable = false;
        root.RootDockCapabilityPolicy = new DockCapabilityPolicy { CanFloat = false };
        root.VisibleDockables = CreateList(main);
        root.DefaultDockable = main;
        root.ActiveDockable = main;
        return root;
    }

    /// <summary>A layout that ships; the standard one for an unknown ID.</summary>
    public IRootDock Preset(string id) => id switch
    {
        LayoutLibrary.StackedPreset => Root(Split("Main", Orientation.Vertical, double.NaN,
            Tools("RecordList", 0.4, "Records"),
            Split("Work", Orientation.Horizontal, 0.6, Documents(0.7), Tools("Details", 0.3, DetailIds)))),
        LayoutLibrary.RecordsPreset => Root(Split("Main", Orientation.Horizontal, double.NaN,
            Tools("RecordList", 0.6, "Records"),
            Split("Work", Orientation.Vertical, 0.4, Documents(0.6), Tools("Details", 0.4, DetailIds)))),
        _ => CreateLayout(),
    };

    public override IRootDock CreateLayout() =>
        Root(Split("Main", Orientation.Horizontal, double.NaN, Tools("RecordList", 0.25, "Records"), Documents(0.5), Tools("Details", 0.25, DetailIds)));

    private static readonly string[] DetailIds = ["Inspector", "Previews", "Model", "Mesh3D", "Texture"];

    /// <summary>The dock for Traits, which holds nothing else.</summary>
    public DocumentDock Documents(double proportion = double.NaN)
    {
        var traits = Panel("Traits")!;
        return new DocumentDock
        {
            Id = "Documents",
            Proportion = proportion,
            CanCreateDocument = false,
            AllowedDropOperations = DockOperationMask.Left | DockOperationMask.Right | DockOperationMask.Top | DockOperationMask.Bottom,
            VisibleDockables = CreateList(traits),
            ActiveDockable = traits,
        };
    }

    private ToolDock Tools(string id, double proportion, params string[] panels)
    {
        var tools = panels.Select(p => Panel(p)!).ToArray();
        return new ToolDock { Id = id, Proportion = proportion, VisibleDockables = CreateList(tools), ActiveDockable = tools[0] };
    }

    // the docks side by side or stacked, a splitter between each
    private ProportionalDock Split(string id, Orientation orientation, double proportion, params IDockable[] docks) => new()
    {
        Id = id,
        Orientation = orientation,
        Proportion = proportion,
        VisibleDockables = CreateList([.. docks.SelectMany((d, i) => i == 0 ? [d] : new IDockable[] { new ProportionalDockSplitter(), d })]),
        ActiveDockable = docks[0],
    };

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
