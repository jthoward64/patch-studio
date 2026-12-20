// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;

namespace PatchStudio.Patchers.Health;

/// <summary>Plugins whose winning overrides put back fields lower plugins changed on purpose, while the project has no Restored Fields layer.</summary>
internal sealed class RegressionsCheck : IHealthCheck
{
    private static readonly WinnerFindings Findings =
        new(GeneratorKind.RestoredFields, "FieldsRegressed", Strings.CheckRegressionsLayered, Strings.CheckRegressionsOk, Strings.CheckRegressionsFound);

    public HealthCheckInfo Info { get; } = new("regressions", Strings.CheckRegressionsName, Strings.CheckRegressionsDescription);

    public bool Live => true;

    public HealthResult Run(HealthAsk ask) => Findings.Run(
        ask, () => ask.Modlist.Regressions(), r => r.Winner, r => new RecordSubject(r.Record, r.RecordType),
        (winner, records) => Strings.FormatFieldsRegressed(
            winner.FileName.String, records.Count, string.Join(Strings.FieldSeparator, records.SelectMany(r => r.Fields).Select(f => f.Field).Distinct(StringComparer.Ordinal).Select(FieldLabels.Of))));
}
