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
    public HealthCheckInfo Info { get; } = new("stale", Strings.CheckStaleName, Strings.CheckStaleDescription, Kinds: new Dictionary<string, string>
    {
        ["LayerStale"] = Strings.KindLayerStale,
        ["LayerUnbuilt"] = Strings.KindLayerUnbuilt,
    });

    public bool Live => true;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        var project = ask.Project;
        List<Finding> findings = [.. project.Layers.Where(l => l.Enabled && l.Made is not null).SelectMany(l => Found(l, project.StalenessOf(l.Id)))];
        return findings.Count == 0 ? HealthResult.Ok(Strings.CheckStaleOk) : new HealthResult(Strings.CheckStaleFound, findings);
    }

    private static IEnumerable<Finding> Found(ProjectLayer layer, Staleness staleness)
    {
        if (staleness.Reasons.Count > 0)
        {
            yield return Found(layer, "LayerStale", Strings.FormatLayerStale(layer.Name, Punctuation.List([.. staleness.Reasons.Select(Reason)])));
        }
        if (staleness.Build.Count > 0)
        {
            yield return Found(layer, "LayerUnbuilt", Strings.FormatLayerUnbuilt(layer.Name, string.Join(Strings.ReasonSeparator, staleness.Build)));
        }
    }

    private static Finding Found(ProjectLayer layer, string code, string text) =>
        new(HealthLevel.Warning, code, new PatcherText(text), [new LayerSubject(layer.Id)], new RerunLayer(layer.Id));

    private static string Reason(StaleReason reason) => reason switch
    {
        StaleReason.Generator => Strings.StaleGenerator,
        StaleReason.LoadOrder => Strings.StaleLoadOrder,
        StaleReason.Records => Strings.StaleRecords,
        StaleReason.Files => Strings.StaleFiles,
        StaleReason.Settings => Strings.StaleSettings,
        StaleReason.PluginName => Strings.StalePluginName,
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, null),
    };
}
