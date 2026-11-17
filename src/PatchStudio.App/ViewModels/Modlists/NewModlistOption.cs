// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only


namespace PatchStudio.ViewModels.Modlists;

/// <param name="Label">The kind of source, as the user sees it.</param>
/// <param name="Create">Makes an empty editor for it.</param>
internal sealed record NewModlistOption(string Label, Func<Interaction<PathRequest, string?>, SourceEditorViewModel> Create);
