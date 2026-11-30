// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>Nodes on a card of their own, titled by its name when it has one.</summary>
internal sealed class TraitCardViewModel(string? name) : TraitSectionViewModel(name);
