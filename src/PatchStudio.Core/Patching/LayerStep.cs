// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>The actions one user command records, in one layer.</summary>
/// <param name="Layer">The layer's ID.</param>
/// <param name="Actions">The actions, in order.</param>
public sealed record LayerStep(string Layer, IReadOnlyList<ProjectAction> Actions);
