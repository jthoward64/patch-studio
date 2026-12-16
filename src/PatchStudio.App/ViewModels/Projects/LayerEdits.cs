// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects;

/// <summary>The Edits one layer makes, shown on their own.</summary>
/// <param name="Layer">The layer's name.</param>
/// <param name="Edits">Its Edits; disposed by whoever asked for them to be shown.</param>
internal sealed record LayerEdits(string Layer, EditsViewModel Edits);
