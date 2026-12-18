// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Health;

namespace PatchStudio.Patchers.Health;

/// <summary>Plugins that delete records of their masters; reads every plugin's records, so it runs when asked.</summary>
internal sealed class DirtyEditsCheck : IHealthCheck
{
    public HealthCheckInfo Info { get; } = new("dirty", Strings.CheckDirtyName, Strings.CheckDirtyDescription);

    public bool Live => false;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        List<Finding> findings = [.. ask.Modlist.DeletedRecords().GroupBy(d => d.Plugin).Select(g => new Finding(
            HealthLevel.Warning, "DeletedRecords", new PatcherText(Strings.FormatDirtyDeleted(g.Key.FileName.String, g.Count())),
            [new PluginSubject(g.Key), .. g.Select(d => new RecordSubject(d.Record, d.RecordType))]))];
        return findings.Count == 0 ? HealthResult.Ok(Strings.CheckDirtyOk) : new HealthResult(Strings.CheckDirtyFound, findings);
    }
}
