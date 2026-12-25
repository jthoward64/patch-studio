// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>An item of the list at the Filters flyout's left: a kind of filter, kinds under one heading, or, with none, the saved filters.</summary>
/// <param name="title">Read in the language of the moment.</param>
/// <param name="kinds">Its kinds; none for the saved filters.</param>
/// <param name="turned">Called when its switch turns.</param>
/// <param name="oneAtATime">Whether a switch chooses which of its two kinds shows.</param>
internal sealed class FacetEntry(Func<string> title, IReadOnlyList<FilterKind> kinds, Action turned, bool oneAtATime = false) : ReactiveObject
{
    public string Title => title();

    public IReadOnlyList<FilterKind> Kinds => kinds;

    public bool IsSaved => kinds.Count == 0;

    /// <summary>Whether a switch chooses which of its two kinds shows.</summary>
    public bool OneAtATime => oneAtATime;

    public string FirstTitle => oneAtATime ? kinds[0].Name : "";

    public string SecondTitle => oneAtATime ? kinds[1].Name : "";

    /// <summary>Whether the second of its two kinds shows rather than the first.</summary>
    public bool ShowsSecond
    {
        get;
        set
        {
            if (value != field)
            {
                this.RaiseAndSetIfChanged(ref field, value);
                turned();
            }
        }
    }

    /// <summary>How many of its values filter; null with none.</summary>
    public string? ActiveText
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether no record left holds any of its values, so it is shown faint.</summary>
    public bool IsEmpty
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <returns>Whether the kind's values show while this is chosen.</returns>
    public bool Shows(FilterKind kind) => oneAtATime ? kind == kinds[ShowsSecond ? 1 : 0] : kinds.Contains(kind);

    /// <param name="active">How many values of a kind filter.</param>
    /// <param name="empty">Whether no record left holds any of its values.</param>
    public void Show(Func<FilterKind, int> active, bool empty)
    {
        ActiveText = kinds.Sum(active) is > 0 and var count ? count.ToString(CultureInfo.CurrentCulture) : null;
        IsEmpty = empty;
    }

    /// <summary>Turns the switch to the kind that filters, when only the other one does.</summary>
    public void TurnToActive(Func<FilterKind, int> active)
    {
        if (oneAtATime && (active(kinds[0]) > 0) != (active(kinds[1]) > 0))
        {
            ShowsSecond = active(kinds[1]) > 0;
        }
    }
}
