// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>Nodes folded away under a name until opened.</summary>
internal sealed class TraitFoldViewModel(string? name) : TraitSectionViewModel(name);
