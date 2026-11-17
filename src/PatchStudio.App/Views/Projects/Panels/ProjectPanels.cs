// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Dock.Model.Inpc.Controls;

namespace PatchStudio.Views.Projects.Panels;

// each panel's Context holds its view model

/// <summary>The record list.</summary>
internal sealed class RecordsPanel : Document;

/// <summary>The Traits and suggestions for the selection.</summary>
internal sealed class TraitsPanel : Tool;

/// <summary>Direct changes to the selection.</summary>
internal sealed class EditPanel : Tool;

/// <summary>The focused record's fields across its layers.</summary>
internal sealed class InspectorPanel : Tool;

/// <summary>How installed mods show the focused record.</summary>
internal sealed class PreviewsPanel : Tool;

/// <summary>The meshes and textures the focused record is drawn from.</summary>
internal sealed class ModelPanel : Tool;

/// <summary>The focused record's first mesh, drawn in 3D.</summary>
internal sealed class Mesh3DPanel : Tool;

/// <summary>One of the focused record's textures at full size.</summary>
internal sealed class TexturePanel : Tool;
