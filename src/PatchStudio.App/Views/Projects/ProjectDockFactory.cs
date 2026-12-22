// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Dock.Model.Controls;
using Dock.Model.Core;
using Dock.Model.Inpc;
using Dock.Model.Inpc.Controls;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Logging;
using PatchStudio.Logging;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Models;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects.Panels;

namespace PatchStudio.Views.Projects;

/// <summary>A project's panels: Traits as the document, the record list, the inspector and previews as tools around it.</summary>
internal sealed class ProjectDockFactory(ProjectViewModel project) : Factory
{
    // a closed tool waits in the root's hidden dockables, remembering its dock
    public override bool HideToolsOnClose { get; set; } = true;

    /// <summary>The panels by id, as layouts name them.</summary>
    public static IReadOnlyList<string> PanelIds { get; } = ["Records", "Layers", "Traits", "Inspector", "Previews", "Model", "Mesh3D", "Texture", "References", "Health"];

    /// <summary>A new panel, another of a model, mesh or texture panel by its <c>kind:number</c> ID; null for an ID no panel has.</summary>
    public static IDockable? Panel(string id) =>
        !ModelPanels.IsCopy(id) ? First(id) : First(ModelPanels.KindOf(id)) is ModelsPanel { Title: var title } panel ? Copied(panel, id, title) : null;

    private static IDockable? First(string id) => id switch
    {
        "Records" => new RecordsPanel { Id = id, Title = Strings.PanelRecords },
        "Layers" => new LayersPanel { Id = id, Title = Strings.PanelLayers },
        "Traits" => new TraitsPanel { Id = id, Title = Strings.EditorTitle, CanClose = false, CanDrag = false, AllowedDropOperations = DockOperationMask.None },
        "Inspector" => new InspectorPanel { Id = id, Title = Strings.PanelInspector },
        "Previews" => new PreviewsPanel { Id = id, Title = Strings.PanelPreviews },
        "Model" => new ModelPanel { Id = id, Title = Strings.PanelModel },
        "Mesh3D" => new Mesh3DPanel { Id = id, Title = Strings.PanelMesh3D },
        "Texture" => new TexturePanel { Id = id, Title = Strings.PanelTexture },
        "References" => new ReferencesPanel { Id = id, Title = Strings.PanelReferences },
        "Health" => new HealthPanel { Id = id, Title = Strings.PanelHealth },
        _ => null,
    };

    private static ModelsPanel Copied(ModelsPanel panel, string id, string title)
    {
        (panel.Id, panel.Title) = (id, Formats.Format(Formats.PanelCopy, title, ModelPanels.NumberOf(id)));
        return panel;
    }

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

    /// <summary>A layout that ships, Health Checks pinned on the left; the standard one for an unknown ID.</summary>
    public IRootDock Preset(string id) => Pinned(id switch
    {
        LayoutLibrary.StackedPreset => Root(Split("Main", Orientation.Vertical, double.NaN,
            Tools("RecordList", 0.4, "Records", "Layers"),
            Split("Work", Orientation.Horizontal, 0.6, Documents(0.7), Tools("Details", 0.3, DetailIds)))),
        LayoutLibrary.RecordsPreset => Root(Split("Main", Orientation.Horizontal, double.NaN,
            Tools("RecordList", 0.6, "Records", "Layers"),
            Split("Work", Orientation.Vertical, 0.4, Documents(0.6), Tools("Details", 0.4, DetailIds)))),
        LayoutLibrary.PreviewsPreset => Root(Split("Main", Orientation.Horizontal, double.NaN,
            Tools("RecordList", 0.25, ["Records", "Layers", .. DetailIds.Where(id => id != "Mesh3D")]),
            Documents(0.4),
            Split("Meshes", Orientation.Horizontal, 0.35, Worn("Mesh3D", MaleFemaleGender.Female), Worn("Mesh3D:2", MaleFemaleGender.Male)))),
        _ => Standard(),
    });

    // a 3D view of what one sex wears, its camera linked with the other views'
    private ToolDock Worn(string id, MaleFemaleGender sex)
    {
        var mesh = (Mesh3DPanel)Panel(id)!;
        (mesh.Choice, mesh.LinkCamera) = (new MeshChoice(ModelPart.Addon, sex, null), true);
        return new ToolDock { Proportion = 0.5, VisibleDockables = CreateList<IDockable>(mesh), ActiveDockable = mesh };
    }

    public override IRootDock CreateLayout() => Pinned(Standard());

    private IRootDock Standard() =>
        Root(Split("Main", Orientation.Horizontal, double.NaN, Tools("RecordList", 0.3, "Records", "Layers"), Documents(0.45), Tools("Details", 0.25, DetailIds)));

    private IRootDock Pinned(IRootDock root)
    {
        Place(root, Panel("Health")!);
        return root;
    }

    /// <summary>Puts a panel where it goes by default: Health Checks pinned on the left, any other in the inspector's dock.</summary>
    /// <returns>Whether the layout had a place for it.</returns>
    public bool Place(IRootDock root, IDockable panel)
    {
        if (panel is not HealthPanel)
        {
            return Home(root, panel);
        }
        panel.Owner = root;
        (root.LeftPinnedDockables ??= CreateList<IDockable>()).Add(panel);
        return true;
    }

    private static readonly string[] DetailIds = ["Inspector", "Previews", "Model", "Mesh3D", "Texture", "References"];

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
                RecordsPanel or TraitsPanel => project.Workspaces,
                LayersPanel => project.Layers,
                InspectorPanel => project.Inspector,
                PreviewsPanel => project.Previews,
                ModelsPanel => project.Panels?.For(dockable.Id),
                ReferencesPanel => project.References,
                HealthPanel => project.Health,
                _ => dockable.Context,
            };
            Kept(dockable);
        }
        Name(layout);
    }

    /// <summary>Titles the panels holding the workspace's list and editor as the one shown names them.</summary>
    public void Name(IDockable layout)
    {
        if (project.Workspaces?.Current is not { } workspace)
        {
            return;
        }
        foreach (var dockable in Dockables(layout))
        {
            dockable.Title = dockable switch
            {
                RecordsPanel => workspace.ListTitle,
                TraitsPanel => workspace.EditorTitle,
                _ => dockable.Title,
            };
        }
    }

    // a panel restored with what its layout kept hands it to its view model once; a 3D view's over its own, a texture's only where it has none
    private static void Kept(IDockable dockable)
    {
        switch (dockable)
        {
            case Mesh3DPanel { Context: Mesh3DViewModel mesh } panel:
                if (panel.Choice is { } choice)
                {
                    mesh.Keep(choice);
                }
                if (panel.LinkCamera is { } link)
                {
                    mesh.LinkCamera = link;
                }
                (panel.Choice, panel.LinkCamera) = (null, null);
                break;
            case TexturePanel { Kind: { } kind, Context: TextureViewerViewModel { Kind: null } texture }:
                texture.Kind = kind;
                break;
            default:
                break;
        }
    }

    public override void OnActiveDockableChanged(IDockable? dockable)
    {
        base.OnActiveDockableChanged(dockable);
        switch (dockable)
        {
            case TraitsPanel:
                project.CurrentTraits = null;
                break;
            case KeptTraitsPanel kept:
                project.CurrentTraits = kept.Tab;
                break;
            default:
                break;
        }
        if (dockable is { Title.Length: > 0 })
        {
            Log.For(UiTrace.Category).PanelShown(dockable.Title);
        }
        Shown(dockable);
    }

    // Dock closes a pinned panel by unpinning it into a new dock, which stays in the layout empty
    public override void CloseDockable(IDockable? dockable)
    {
        if (dockable?.Owner is not IRootDock root || !PinnedOf(root).Contains(dockable))
        {
            base.CloseDockable(dockable);
            return;
        }
        HidePreviewingDockables(root);
        foreach (var side in new[] { root.LeftPinnedDockables, root.RightPinnedDockables, root.TopPinnedDockables, root.BottomPinnedDockables })
        {
            side?.Remove(dockable);
        }
        dockable.OriginalOwner = null;
        (root.HiddenDockables ??= CreateList<IDockable>()).Add(dockable);
        OnDockableClosed(dockable);
    }

    public override void OnDockableClosed(IDockable? dockable)
    {
        base.OnDockableClosed(dockable);
        if (dockable is KeptTraitsPanel kept)
        {
            project.Release(kept.Tab);
        }
        // another model, mesh or texture panel goes for good, not waiting with the closed panels
        if (dockable is ModelsPanel && ModelPanels.IsCopy(dockable.Id))
        {
            (TopOf(dockable) as IRootDock)?.HiddenDockables?.Remove(dockable);
            project.Panels?.Release(dockable.Id);
        }
        if (dockable is { Title.Length: > 0 })
        {
            Log.For(UiTrace.Category).PanelClosed(dockable.Title);
        }
        Shown(dockable);
    }

    /// <summary>Adds a kept tab of Traits beside Traits.</summary>
    public IDockable Keep(IRootDock root, TraitsTab tab)
    {
        var panel = new KeptTraitsPanel(tab) { Id = "KeptTraits", Title = tab.Title, Context = tab.Document, CanDrag = false, AllowedDropOperations = DockOperationMask.None };
        AddDockable(Docked(root).OfType<IDocumentDock>().First(), panel);
        return panel;
    }

    /// <summary>Brings a Traits tab to the front, the selection's or a kept one.</summary>
    public void ShowTraits(IRootDock root, TraitsTab tab)
    {
        if (Docked(root).FirstOrDefault(d => d is KeptTraitsPanel kept ? ReferenceEquals(kept.Tab, tab) : d is TraitsPanel && ReferenceEquals(tab, project.SelectionTraits)) is { } panel)
        {
            SetActiveDockable(panel);
        }
    }

    /// <summary>Opens another panel of a model, mesh or texture panel's kind, beside the first of it or in the inspector's dock.</summary>
    public IDockable? Copy(IRootDock root, string kind)
    {
        if (project.Panels is not { } panels || Panel(panels.NextId(kind)) is not { } panel)
        {
            return null;
        }
        panel.Context = panels.For(panel.Id);
        if (Docked(root).FirstOrDefault(d => d.Id == kind)?.Owner is IDock beside)
        {
            AddDockable(beside, panel);
        }
        else if (!Home(root, panel))
        {
            return null;
        }
        SetActiveDockable(panel);
        return panel;
    }

    /// <summary>Brings a panel to the front, reopening it if closed: in its dock, or where it goes by default when that dock is gone.</summary>
    public void Show(IRootDock root, string id)
    {
        if (PinnedOf(root).FirstOrDefault(d => d.Id == id) is { } pinned)
        {
            PreviewPinnedDockable(pinned);
            return;
        }
        if (root.HiddenDockables?.FirstOrDefault(d => d.Id == id) is { } closed)
        {
            var docked = closed.OriginalOwner is { } owner && Docked(root).Contains(owner);
            if (!docked)
            {
                closed.OriginalOwner = null;
            }
            RestoreDockable(closed);
            if (!docked)
            {
                Place(root, closed);
            }
        }
        if (Docked(root).FirstOrDefault(d => d.Id == id) is { } panel)
        {
            SetActiveDockable(panel);
        }
    }

    /// <summary>Adds a tool to the inspector's dock, or another tool dock when the inspector's is gone.</summary>
    /// <returns>Whether the layout had a tool dock to take it.</returns>
    public bool Home(IRootDock root, IDockable tool)
    {
        var docks = Docked(root).OfType<IToolDock>().ToList();
        if ((docks.FirstOrDefault(d => d.VisibleDockables?.Any(v => v.Id == "Inspector") == true) ?? docks.FirstOrDefault()) is not { } dock)
        {
            return false;
        }
        AddDockable(dock, tool);
        return true;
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
                case LayersPanel when project.Layers is { } layers:
                    layers.IsShown = shown;
                    break;
                case InspectorPanel when project.Inspector is { } inspector:
                    inspector.IsShown = shown;
                    break;
                case PreviewsPanel when project.Previews is { } previews:
                    previews.IsShown = shown;
                    break;
                case ModelsPanel { Context: ISubjectPanel models }:
                    models.IsShown = shown;
                    break;
                case ReferencesPanel when project.References is { } references:
                    references.IsShown = shown;
                    break;
                case TraitsPanel when project.Workspaces is { } workspaces:
                    workspaces.IsEditorShown = shown;
                    break;
                case KeptTraitsPanel kept:
                    kept.Tab.IsShown = shown;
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

    /// <summary>Every dockable in the layout, closed panels included.</summary>
    public static IEnumerable<IDockable> Dockables(IDockable dockable) => Walk(dockable, closed: true);

    private static IEnumerable<IDockable> Docked(IDockable dockable) => Walk(dockable, closed: false);

    /// <summary>The panels pinned to the layout's edges.</summary>
    public static IEnumerable<IDockable> PinnedOf(IRootDock root) =>
        new[] { root.LeftPinnedDockables, root.RightPinnedDockables, root.TopPinnedDockables, root.BottomPinnedDockables }.SelectMany(p => p ?? []);

    private static IEnumerable<IDockable> Walk(IDockable dockable, bool closed)
    {
        yield return dockable;
        var children = (dockable as IDock)?.VisibleDockables ?? [];
        var hidden = closed ? (dockable as IRootDock)?.HiddenDockables ?? [] : [];
        var pinned = dockable is IRootDock root ? PinnedOf(root) : [];
        foreach (var child in children.Concat(hidden).Concat(pinned).SelectMany(c => Walk(c, closed)))
        {
            yield return child;
        }
    }
}
