// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Traits;

/// <param name="Title">The patcher and category.</param>
/// <param name="Rows">Its Traits.</param>
internal sealed record TraitGroupViewModel(string Title, IReadOnlyList<TraitRowViewModel> Rows);
