// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Health;

namespace PatchStudio.Patchers.Health;

/// <summary>Plugins that delete records of their masters or carry them unchanged; reads every plugin's records, so it runs when asked.</summary>
internal sealed class DirtyEditsCheck : IHealthCheck
{
    public HealthCheckInfo Info { get; } = new("dirty", Strings.CheckDirtyName, Strings.CheckDirtyDescription, Thorough: true, Kinds: new Dictionary<string, string>
    {
        ["DeletedRecords"] = Strings.KindDeletedRecords,
        ["SameAsOrigin"] = Strings.KindSameAsOrigin,
        ["SameAsMaster"] = Strings.KindSameAsMaster,
    });

    public bool Live => false;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        var deleted = ask.Modlist.DeletedRecords().GroupBy(d => d.Plugin).Select(g => new Finding(
            HealthLevel.Warning, "DeletedRecords", new PatcherText(Strings.FormatDirtyDeleted(g.Key.FileName.String, g.Count())),
            [new PluginSubject(g.Key), .. g.Select(d => new RecordSubject(d.Record, d.RecordType))]));
        var identical = ask.Modlist.IdenticalRecords(ask.Thorough).GroupBy(i => i.Plugin).Select(g => new Finding(
            HealthLevel.Warning, ask.Thorough ? "SameAsMaster" : "SameAsOrigin",
            new PatcherText(ask.Thorough ? Strings.FormatDirtySameAsMaster(g.Key.FileName.String, g.Count()) : Strings.FormatDirtySameAsOrigin(g.Key.FileName.String, g.Count())),
            [new PluginSubject(g.Key), .. g.Select(i => new RecordSubject(i.Record, i.RecordType))]));
        List<Finding> findings = [.. deleted, .. identical];
        var text = Strings.FormatSentences(findings.Count == 0 ? Strings.CheckDirtyOk : Strings.CheckDirtyFound, ask.Thorough ? Strings.CheckDirtyByMaster : Strings.CheckDirtyByOrigin);
        return new HealthResult(text, findings);
    }
}
