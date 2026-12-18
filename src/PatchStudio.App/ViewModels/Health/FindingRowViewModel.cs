// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Health;

/// <summary>A finding of a check, as listed under it.</summary>
/// <param name="Check">The check's qualified name.</param>
/// <param name="Finding">The finding.</param>
/// <param name="Details">What it is about, by name; null when it names nothing.</param>
/// <param name="IsAcknowledged">Whether the user acknowledged it, so it neither colours the button nor counts.</param>
internal sealed record FindingRowViewModel(string Check, Finding Finding, string? Details, bool IsAcknowledged)
{
    public string Glyph => HealthGlyph.Of(Finding.Level);

    public bool IsWarning => Finding.Level == HealthLevel.Warning;

    public bool IsProblem => Finding.Level == HealthLevel.Problem;

    public string Text => ProblemText.Of(Finding.Problem);

    /// <summary>The fix's button; null when nothing can fix it.</summary>
    public string? ActionText => Finding.Action is { } action ? FindingActionText.Of(action) : null;
}
