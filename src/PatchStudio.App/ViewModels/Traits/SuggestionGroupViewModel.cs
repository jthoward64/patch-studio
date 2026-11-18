// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Traits;

/// <summary>One Recipe's suggestions for the selection.</summary>
/// <param name="title">The Recipe's name.</param>
/// <param name="rows">Its suggestions.</param>
internal sealed class SuggestionGroupViewModel(string title, IReadOnlyList<SuggestionRowViewModel> rows)
{
    public string Title => title;

    public IReadOnlyList<SuggestionRowViewModel> Rows => rows;
}
