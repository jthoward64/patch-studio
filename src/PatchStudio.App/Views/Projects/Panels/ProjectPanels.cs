// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Dock.Controls.DeferredContentControl;
using Dock.Model.Inpc.Controls;
using PatchStudio.ViewModels.Models;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects.Panels;

// each panel's Context holds its view model; panels are shown at once, as Dock's deferred presentation can leave a
// switched tab showing the previous panel's view

/// <summary>A panel docked as a tool.</summary>
internal abstract class PanelTool : Tool, IDeferredContentPresentation
{
    bool IDeferredContentPresentation.DeferContentPresentation => false;
}

/// <summary>The workspace's list.</summary>
internal sealed class RecordsPanel : PanelTool
{
    /// <summary>The ids of the record list's hidden columns.</summary>
    public IReadOnlySet<string> HiddenColumns
    {
        get;
        set => SetProperty(ref field, value);
    } = new HashSet<string> { "Plugin" };
}

/// <summary>The workspace's editor, the layout's one document.</summary>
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

/// <summary>The project's layers by section.</summary>
internal sealed class LayersPanel : PanelTool;

/// <summary>How installed mods show the focused record.</summary>
internal sealed class PreviewsPanel : PanelTool;

/// <summary>The placed references of the base objects the current Traits tab shows.</summary>
internal sealed class ReferencesPanel : PanelTool;

/// <summary>The health checks of the modlist and project.</summary>
internal sealed class HealthPanel : PanelTool;

/// <summary>A panel of a record's models, meshes or textures, of which several can be open.</summary>
internal abstract class ModelsPanel : PanelTool;

/// <summary>The meshes and textures the focused record is drawn from.</summary>
internal sealed class ModelPanel : ModelsPanel;

/// <summary>The focused record's first mesh, drawn in 3D.</summary>
internal sealed class Mesh3DPanel : ModelsPanel
{
    /// <summary>The kind of mesh the layout kept for it, handed to its view model as it is laid out.</summary>
    public MeshChoice? Choice { get; set; }

    /// <summary>Whether the layout kept its camera linked, handed to its view model as it is laid out; null when the layout says nothing.</summary>
    public bool? LinkCamera { get; set; }
}

/// <summary>One of the focused record's textures at full size.</summary>
internal sealed class TexturePanel : ModelsPanel
{
    /// <summary>The kind of texture the layout kept for it, handed to its view model as it is laid out.</summary>
    public string? Kind { get; set; }
}
