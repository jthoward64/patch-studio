// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;

namespace PatchStudio.ViewModels.Health;

/// <summary>A check as last read: its level, what it says, and its findings.</summary>
/// <param name="Name">The check's qualified name.</param>
/// <param name="Title">The check's own name.</param>
/// <param name="Description">What it looks for; null when it does not say.</param>
/// <param name="Level">Its level, leaving out what the user acknowledged.</param>
/// <param name="Text">What it found, why it failed, or that it has not run.</param>
/// <param name="HasRun">Whether it has run or failed to.</param>
/// <param name="HasFailed">Whether it failed, so it says why and has no findings.</param>
/// <param name="CanRun">Whether it runs only when asked, so it has a Run button.</param>
/// <param name="CanRunFull">Whether it runs only when asked and has a fuller run, so it has a Run Full button.</param>
/// <param name="IsOutdated">Whether it runs only when asked and something it read changed since it ran.</param>
/// <param name="Findings">Its findings, the worst first, acknowledged ones too.</param>
internal sealed record CheckRowViewModel(
    string Name, string Title, string? Description, HealthLevel Level, string Text, bool HasRun, bool HasFailed, bool CanRun, bool CanRunFull, bool IsOutdated,
    IReadOnlyList<FindingRowViewModel> Findings)
{
    public string Glyph => HasRun ? HealthGlyph.Of(Level) : HealthGlyph.NotRun;

    public bool IsOk => HasRun && Level == HealthLevel.Ok;

    public bool IsWarning => Level == HealthLevel.Warning;

    public bool IsProblem => Level == HealthLevel.Problem;
}
