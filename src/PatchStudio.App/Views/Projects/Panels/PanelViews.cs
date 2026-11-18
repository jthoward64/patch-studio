// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Dock.Model.Core;
using PatchStudio.Views.Inspection;
using PatchStudio.Views.Models;
using PatchStudio.Views.Previews;

namespace PatchStudio.Views.Projects.Panels;

/// <summary>Each panel's view, holding the panel's view model for good.</summary>
/// <remarks>
/// The view's DataContext is set once rather than bound: Dock hands a tab's new panel to the old view before
/// replacing it, and a bound DataContext would give that view another panel's view model.
/// </remarks>
[SuppressMessage("Performance", "CA1812", Justification = "Created by ProjectView.axaml")]
internal sealed class PanelViews : IDataTemplate
{
    public bool Match(object? data) => data is RecordsPanel or TraitsPanel or KeptTraitsPanel or InspectorPanel or PreviewsPanel or ModelPanel or Mesh3DPanel or TexturePanel or ReferencesPanel;

    public Control? Build(object? param)
    {
        Control? view = param switch
        {
            RecordsPanel records => new RecordListView(records),
            TraitsPanel or KeptTraitsPanel => new TraitsDocumentView(),
            InspectorPanel => new InspectorView(),
            PreviewsPanel => new PreviewsView(),
            ModelPanel => new ModelView(),
            Mesh3DPanel => new Mesh3DView(),
            TexturePanel => new TextureView(),
            ReferencesPanel => new ReferencesView(),
            _ => null,
        };
        if (view is null)
        {
            return null;
        }
        view.DataContext = ((IDockable)param!).Context;
        view.Bind(TemplatedControl.PaddingProperty, view.GetResourceObservable("PanelContentPadding"));
        return view;
    }
}
