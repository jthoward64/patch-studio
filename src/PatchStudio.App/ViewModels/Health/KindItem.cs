// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Health;

/// <summary>The heading of one kind of a check's findings.</summary>
internal sealed class KindItem(CheckRowViewModel row, string code, string title) : HealthGroupItem(row.Name)
{
    public CheckRowViewModel Row
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = row;

    /// <summary>What Ignore This Kind takes.</summary>
    public (string Check, string Code) Ignoring => (Row.Name, code);

    public string Title => title;

    /// <summary>How many of its findings are listed.</summary>
    public int Count
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }
}
