// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Dock.Controls.DeferredContentControl;
using Dock.Model.Inpc.Controls;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects.Panels;

// each panel's Context holds its view model; panels are shown at once, as Dock's deferred presentation can leave a
// switched tab showing the previous panel's view

/// <summary>A panel docked as a tool.</summary>
internal abstract class PanelTool : Tool, IDeferredContentPresentation
{
    bool IDeferredContentPresentation.DeferContentPresentation => false;
}

/// <summary>The record list.</summary>
internal sealed class RecordsPanel : PanelTool
{
    /// <summary>The ids of the record list's hidden columns.</summary>
    public IReadOnlySet<string> HiddenColumns
    {
        get;
        set => SetProperty(ref field, value);
    } = new HashSet<string> { "Plugin" };
}

/// <summary>The Traits and suggestions for the selection, the layout's one document.</summary>
internal sealed class TraitsPanel : Document, IDeferredContentPresentation
{
    bool IDeferredContentPresentation.DeferContentPresentation => false;
}

/// <summary>Traits kept for the records they were opened on.</summary>
/// <param name="tab">Shows them; released when the panel closes.</param>
internal sealed class KeptTraitsPanel(TraitsTab tab) : Document, IDeferredContentPresentation
{
    public TraitsTab Tab { get; } = tab;

    bool IDeferredContentPresentation.DeferContentPresentation => false;
}

/// <summary>The focused record's fields across its layers.</summary>
internal sealed class InspectorPanel : PanelTool;

/// <summary>How installed mods show the focused record.</summary>
internal sealed class PreviewsPanel : PanelTool;

/// <summary>The placed references of the base objects the current Traits tab shows.</summary>
internal sealed class ReferencesPanel : PanelTool;

/// <summary>The meshes and textures the focused record is drawn from.</summary>
internal sealed class ModelPanel : PanelTool;

/// <summary>The focused record's first mesh, drawn in 3D.</summary>
internal sealed class Mesh3DPanel : PanelTool;

/// <summary>One of the focused record's textures at full size.</summary>
internal sealed class TexturePanel : PanelTool;
