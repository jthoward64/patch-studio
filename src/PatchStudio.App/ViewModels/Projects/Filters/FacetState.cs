// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>Whether a value narrows the list: to the records with it, to those without it, or not at all.</summary>
internal enum FacetState
{
    Off,
    Include,
    Exclude,
}
