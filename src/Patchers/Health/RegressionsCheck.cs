// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Health;

/// <summary>Plugins whose winning overrides put back fields lower plugins changed on purpose, while the project has no Restored Fields layer: a warning for
/// fields whose setter carries Wrye Bash's tag for them (or that no tag covers), information for the rest.</summary>
internal sealed class RegressionsCheck : IHealthCheck
{
    private static readonly WinnerFindings Findings =
        new(GeneratorKind.RestoredFields, "FieldsRegressed", Strings.CheckRegressionsLayered, Strings.CheckRegressionsOk, Strings.CheckRegressionsFound);

    private const int ShownFields = 5;

    public HealthCheckInfo Info { get; } = new("regressions", Strings.CheckRegressionsName, Strings.CheckRegressionsDescription);

    public bool Live => true;

    public HealthResult Run(HealthAsk ask) => Findings.Run(
        ask, () => (IReadOnlyList<RegressedRecord>)[.. ask.Modlist.Regressions().SelectMany(Split)], r => r.Winner, r => new RecordSubject(r.Record, r.RecordType),
        (winner, records) => Strings.FormatFieldsRegressed(
            winner.FileName.String, records.Count, Punctuation.Shortened([.. records.SelectMany(r => r.Fields).Select(f => f.Label).Distinct(StringComparer.Ordinal)], ShownFields)),
        (r, record) => r.Fields.Select(f => new FieldReverted(record, f)), r => r.Fields[0].Tagged ? HealthLevel.Warning : HealthLevel.Info);

    // one part per record holding its tagged fields, one its others
    private static IEnumerable<RegressedRecord> Split(RegressedRecord record) =>
        record.Fields.GroupBy(f => f.Tagged).Select(g => record with { Fields = [.. g] });
}
