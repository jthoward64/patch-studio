// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Traits;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>What kind of value an Edit takes.</summary>
internal enum EditValueKind
{
    /// <summary>Text or a number, typed.</summary>
    Typed,

    /// <summary>On or off.</summary>
    Flag,

    /// <summary>A record picked from a list.</summary>
    Link,
}

/// <summary>A new value for one kind of Edit on one or more records; blank where their values differ.</summary>
/// <param name="title">What is being changed.</param>
/// <param name="kind">The kind of value.</param>
/// <param name="choices">The records a link can be set to.</param>
internal sealed class EditValueViewModel(string title, EditValueKind kind, IReadOnlyList<LinkChoice> choices) : ReactiveObject
{
    public string Title => title;

    public bool IsTyped => kind == EditValueKind.Typed;

    public bool IsFlag => kind == EditValueKind.Flag;

    public bool IsLink => kind == EditValueKind.Link;

    public IReadOnlyList<LinkChoice> Choices => choices;

    public string Text
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public bool IsOn
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public LinkChoice? Picked
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(CanApply));
        }
    }

    /// <summary>Whether the value given can be applied: a link needs a record picked.</summary>
    public bool CanApply => !IsLink || Picked is not null;
}
