// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Traits;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A record for the user to pick from a list.</summary>
/// <param name="title">What is being picked.</param>
/// <param name="choices">The records to pick from.</param>
/// <param name="action">What the button that picks says.</param>
internal sealed class PickRecordViewModel(string title, IReadOnlyList<LinkChoice> choices, string action) : ReactiveObject
{
    public string Title => title;

    public string Action => action;

    public IReadOnlyList<LinkChoice> Choices => choices;

    public LinkChoice? Picked
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }
}
