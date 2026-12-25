// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>What kinds of filter shown as one in the Filters flyout are called together.</summary>
/// <param name="title">Read in the language of the moment.</param>
/// <param name="oneAtATime">Whether a switch chooses which of its two kinds shows, rather than both showing.</param>
internal sealed class FilterHeading(Func<string> title, bool oneAtATime = false)
{
    /// <summary>The filters that say yes or no of a record, their one value each being that it is so.</summary>
    public static FilterHeading Status { get; } = new(() => Strings.FacetStatus);

    public string Title => title();

    public bool OneAtATime => oneAtATime;
}
