// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>Leaves what is typed as a search for text, above the filters suggested for it.</summary>
internal sealed record SuggestedText(string Search)
{
    public string Text => Formats.Format(Formats.SuggestText, Search);
}
