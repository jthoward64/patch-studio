// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using Avalonia;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Inspection;

/// <summary>A field across a record's plugins and layers.</summary>
/// <param name="name">Its label.</param>
/// <param name="indent">How far in it sits.</param>
/// <param name="cells">It in each column.</param>
/// <param name="canExpand">Whether it has fields of its own.</param>
/// <param name="expanded">Whether those are listed under it.</param>
/// <param name="toggle">Lists or hides them.</param>
internal sealed class CompareRowViewModel(string name, Thickness indent, IReadOnlyList<CompareCell> cells, bool canExpand, bool expanded, Action toggle)
{
    public string Name => name;

    public Thickness Indent => indent;

    public IReadOnlyList<CompareCell> Cells => cells;

    public bool CanExpand => canExpand;

    public bool Expanded => expanded;

    public ReactiveCommand<Unit, Unit> Toggle { get; } = ReactiveCommand.Create(toggle);
}
