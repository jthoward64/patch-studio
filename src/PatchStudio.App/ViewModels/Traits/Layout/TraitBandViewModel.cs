// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>Cards, or bands of them, under a heading that folds them all away when named.</summary>
internal sealed class TraitBandViewModel(string? name) : TraitSectionViewModel(name);
