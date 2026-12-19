// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Health;

/// <summary>Enabled layers a generator or tool made whose inputs or settings changed since they were built.</summary>
internal sealed class StaleLayersCheck : IHealthCheck
{
    public HealthCheckInfo Info { get; } = new("stale", Strings.CheckStaleName, Strings.CheckStaleDescription);

    public bool Live => true;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        if (ask.Project is not { } project)
        {
            return HealthResult.Ok(Strings.NoProject);
        }
        List<Finding> findings = [.. project.Layers
            .Where(l => l.Enabled && l.Made is not null)
            .Select(l => (Layer: l, Staleness: project.StalenessOf(l.Id)))
            .Where(l => l.Staleness.Stale)
            .Select(l => new Finding(HealthLevel.Warning, "LayerStale",
                new PatcherText(Strings.FormatLayerStale(l.Layer.Name, Punctuation.List([.. l.Staleness.Reasons.Select(Reason)]))),
                [new LayerSubject(l.Layer.Id)], new RerunLayer(l.Layer.Id)))];
        return findings.Count == 0 ? HealthResult.Ok(Strings.CheckStaleOk) : new HealthResult(Strings.CheckStaleFound, findings);
    }

    private static string Reason(StaleReason reason) => reason switch
    {
        StaleReason.Generator => Strings.StaleGenerator,
        StaleReason.LoadOrder => Strings.StaleLoadOrder,
        StaleReason.Records => Strings.StaleRecords,
        StaleReason.Files => Strings.StaleFiles,
        StaleReason.Settings => Strings.StaleSettings,
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, null),
    };
}
