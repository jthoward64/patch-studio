// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Health;

/// <summary>Winning records that link to forms no active plugin gives; reads every plugin, so it runs when asked.</summary>
internal sealed class LinksCheck : IHealthCheck
{
    public HealthCheckInfo Info { get; } = new("links", Strings.CheckLinksName, Strings.CheckLinksDescription);

    public bool Live => false;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        List<Finding> findings = [.. ask.Modlist.UnresolvedLinks().GroupBy(l => (l.Record, l.RecordType)).Select(g => new Finding(
            HealthLevel.Warning, "Unresolved", new PatcherText(Strings.FormatLinksUnresolved(Punctuation.List(g.Select(l => l.Target)))),
            [new RecordSubject(g.Key.Record, g.Key.RecordType)], new OpenRecord(g.Key.Record, g.Key.RecordType)))];
        return findings.Count == 0 ? HealthResult.Ok(Strings.CheckLinksOk) : new HealthResult(Strings.CheckLinksFound, findings);
    }
}
