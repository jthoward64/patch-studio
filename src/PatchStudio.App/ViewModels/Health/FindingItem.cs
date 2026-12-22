// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Health;

/// <summary>A finding's line.</summary>
/// <param name="row">The finding.</param>
/// <param name="check">Its check's own name.</param>
internal sealed class FindingItem(FindingRowViewModel row, string check) : HealthItem(row.Check)
{
    public string CheckTitle => check;

    /// <summary>Its kind's name, else its check's.</summary>
    public string Heading => Row.Kind ?? check;

    public FindingRowViewModel Row
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = row;

    /// <summary>Whether a kind's heading stands above it.</summary>
    public bool IsUnderKind
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }
}
