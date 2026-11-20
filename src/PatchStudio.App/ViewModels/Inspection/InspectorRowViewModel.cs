// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using Avalonia;
using PatchStudio.Core.Inspection;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Inspection;

/// <summary>One field in the inspector, at its depth in the record's tree.</summary>
internal sealed class InspectorRowViewModel(InspectedField field, int depth, bool expanded, IReadOnlyList<string> plugins, Action toggle)
{
    public string Name { get; } = field.Name;

    public Thickness Indent { get; } = new(depth * 16, 0, 0, 0);

    public bool HasChildren { get; } = field.Children.Count > 0;

    public bool Expanded { get; } = expanded;

    public string SetBy { get; } = plugins[field.SetBy];

    /// <summary>One per plugin in the record's chain, in load order.</summary>
    /// <remarks>An array, so the view's per-plugin columns can bind by index.</remarks>
    public InspectorCell[] Cells { get; } =
    [
        .. field.Values.Select((value, i) => new InspectorCell(
            value ?? (field.Errors[i] is { } error ? Formats.Format(Formats.FieldError, ProblemText.Of(error)) : ""),
            i > 0 && (value != field.Values[i - 1] || field.Errors[i] != field.Errors[i - 1]))),
    ];

    public ReactiveCommand<Unit, Unit> Toggle { get; } = ReactiveCommand.Create(toggle);
}
