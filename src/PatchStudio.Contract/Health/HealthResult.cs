// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Health;

/// <param name="Text">The check's line, read at any level, such as how many plugins it looked at or how many lack a master.</param>
/// <param name="Findings">What is worth a look or wrong; none when all is well.</param>
public sealed record HealthResult(string Text, IReadOnlyList<Finding> Findings)
{
    /// <summary>The worst level of <see cref="Findings"/>; ok with none.</summary>
    public HealthLevel Level => Findings.Count == 0 ? HealthLevel.Ok : Findings.Max(f => f.Level);

    /// <summary>A result with nothing found.</summary>
    /// <param name="text">The check's line.</param>
    public static HealthResult Ok(string text) => new(text, []);
}
