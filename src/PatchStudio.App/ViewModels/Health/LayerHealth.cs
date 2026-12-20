// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;

namespace PatchStudio.ViewModels.Health;

/// <summary>What the checks found about one layer, leaving out what the user acknowledged.</summary>
/// <param name="Level">The worst level found.</param>
/// <param name="Count">How many findings.</param>
internal sealed record LayerHealth(HealthLevel Level, int Count)
{
    /// <summary>The layers the checks found anything alerting about, by ID.</summary>
    public static IReadOnlyDictionary<string, LayerHealth> Of(IEnumerable<CheckRowViewModel> checks) =>
        checks.SelectMany(c => c.Findings).Where(f => !f.IsAcknowledged && f.Finding.Level.Alerts())
            .SelectMany(f => f.Finding.Subjects.OfType<LayerSubject>().Distinct().Select(s => (s.Layer, Finding: f)))
            .GroupBy(f => f.Layer, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => new LayerHealth(LevelOf(g.Select(f => f.Finding)), g.Count()), StringComparer.Ordinal);

    /// <summary>The worst level of the findings the user has not acknowledged; ok for none.</summary>
    public static HealthLevel LevelOf(IEnumerable<FindingRowViewModel> findings) =>
        findings.Where(f => !f.IsAcknowledged).Select(f => f.Finding.Level).DefaultIfEmpty(HealthLevel.Ok).Max();
}
