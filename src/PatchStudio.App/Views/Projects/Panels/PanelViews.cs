// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Dock.Model.Core;
using PatchStudio.ViewModels.BodySlide;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Workspaces;
using PatchStudio.Views.BodySlide;
using PatchStudio.Views.Inspection;
using PatchStudio.Views.Models;
using PatchStudio.Views.Previews;
using PatchStudio.Views.Workspaces;

namespace PatchStudio.Views.Projects.Panels;

/// <summary>Each panel's view, holding the panel's view model for good; a workspace's list and editor change with the workspace.</summary>
/// <remarks>
/// The view's DataContext is set once rather than bound: Dock hands a tab's new panel to the old view before
/// replacing it, and a bound DataContext would give that view another panel's view model.
/// </remarks>
internal sealed class PanelViews : IDataTemplate
{
    public bool Match(object? data) => data is RecordsPanel or LayersPanel or TraitsPanel or KeptTraitsPanel or InspectorPanel or PreviewsPanel or ModelPanel or Mesh3DPanel or TexturePanel or ReferencesPanel or HealthPanel;

    public Control? Build(object? param)
    {
        if (param is RecordsPanel or TraitsPanel)
        {
            return new WorkspaceView(((IDockable)param).Context as WorkspaceSwitch, workspace => param is RecordsPanel records ? ListOf(workspace, records) : EditorOf(workspace));
        }
        Control? view = param switch
        {
            LayersPanel => new LayersView(),
            KeptTraitsPanel => new TraitsDocumentView { Classes = { "kept" } },
            InspectorPanel => new InspectorView(),
            PreviewsPanel => new PreviewsView(),
            ModelPanel => new ModelView(),
            Mesh3DPanel => new Mesh3DView(),
            TexturePanel => new TextureView(),
            ReferencesPanel => new ReferencesView(),
            HealthPanel => new Health.HealthView(),
            _ => null,
        };
        if (view is null)
        {
            return null;
        }
        return Padded(view, ((IDockable)param!).Context);
    }

    private static Control? ListOf(IWorkspace? workspace, RecordsPanel panel) =>
        workspace?.List switch
        {
            null or RecordListViewModel => Padded(new RecordListView(panel), workspace?.List),
            OutfitListViewModel outfits => Padded(new OutfitListView(), outfits),
            ViewModels.NpcAppearance.NpcListViewModel npcs => Padded(new Views.NpcAppearance.NpcListView(), npcs),
            _ => null,
        };

    private static Control? EditorOf(IWorkspace? workspace) =>
        workspace?.Editor switch
        {
            null or TraitsDocumentViewModel => Padded(new TraitsDocumentView(), workspace?.Editor),
            LayerOutfitsViewModel layer => Padded(new LayerOutfitsView(), layer),
            ViewModels.NpcAppearance.NpcAppearanceEditorViewModel faces => Padded(new Views.NpcAppearance.NpcAppearanceEditorView(), faces),
            _ => null,
        };

    private static Control Padded(Control view, object? model)
    {
        view.DataContext = model;
        view.Bind(TemplatedControl.PaddingProperty, view.GetResourceObservable("PanelContentPadding"));
        return view;
    }
}
