// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Health;

/// <summary>One thing a health check found worth a look or wrong.</summary>
/// <remarks>Its identity, which acknowledgements hold to, is its check, <paramref name="Code"/> and <paramref name="Subjects"/> as a set; never its text.</remarks>
/// <param name="Level">Worth a look or wrong.</param>
/// <param name="Code">The kind of finding, stable within its check; the user can acknowledge every finding of a code at once.</param>
/// <param name="Problem">What the user reads: <see cref="PatcherText"/> worded by the check, or a kind the host words.</param>
/// <param name="Subjects">What it is about, culprit included, for linking and grouping; a few, such as a cell and the plugin breaking it rather than every
/// reference in it.</param>
/// <param name="Action">What fixes it; null when nothing the host can do does.</param>
public sealed record Finding(HealthLevel Level, string Code, Problem Problem, IReadOnlyList<Subject> Subjects, FindingAction? Action = null)
{
    /// <summary>What is wrong with each subject, for those with more to say than their name.</summary>
    public IReadOnlyList<SubjectDetail> Details { get; init; } = [];

    /// <inheritdoc/>
    public bool Equals(Finding? other) =>
        other is not null && Level == other.Level && Code == other.Code && Problem.Equals(other.Problem) && Subjects.SequenceEqual(other.Subjects) && Equals(Action, other.Action)
        && Details.SequenceEqual(other.Details);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Level, Code, Problem, Subjects.Count, Action);
}
