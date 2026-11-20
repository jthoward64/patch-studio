// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>Reads what the listed records hold of one kind of filter, the same answer for every ask about one scope.</summary>
internal interface IFacet
{
    /// <summary>Whether reading it takes long enough to be left until its values are wanted.</summary>
    bool Costly { get; }

    /// <summary>Whether <see cref="Read"/> answers at once for the scope.</summary>
    bool Ready(FilterScope scope);

    Task<Facet> Read(FilterScope scope);
}
