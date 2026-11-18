// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Logging;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Export;

/// <param name="Files">Paths written, relative to the output folder.</param>
/// <param name="Problems">What was not written and why.</param>
/// <param name="Complete">Every writer with Edits to write wrote something.</param>
public sealed record ExportResult(IReadOnlyList<string> Files, IReadOnlyList<string> Problems, bool Complete = true);

public static class Exporter
{
    /// <summary>Runs each writer in the plan; one that fails is reported and the rest still write.</summary>
    /// <param name="plan">Which writer writes which Edits.</param>
    /// <param name="records">The records the Edits target.</param>
    /// <param name="modlist">The modlist exported from.</param>
    /// <param name="outputDirectory">Laid out like the data folder.</param>
    /// <param name="name">Base name for the files written.</param>
    /// <param name="groupOf">
    /// The group of an Edit's origin, to write a batch per group and patched plugin; null to write each writer's Edits under <paramref name="name"/>.
    /// </param>
    public static ExportResult Export(
        ExportPlan plan, IReadOnlyDictionary<FormKey, IRecordContext> records, IModlistContext modlist, string outputDirectory, string name,
        Func<EditOrigin, string>? groupOf)
    {
        var files = new List<string>();
        var problems = plan.Unexpressed.Select(e => ProjectRecords.Names(e.Edit)
            ? $"{e.Edit}: on or naming a record the project creates, which only a plugin export writes"
            : $"{e.Edit}: no format can express this, or not the one chosen for its kind").Concat(plan.Notes).ToList();
        var complete = true;
        var log = Log.For("Export");
        var started = Since.Now();
        var edits = plan.Assignments.Sum(a => a.Edits.Count);
        log.Exporting(edits, plan.Assignments.Count, name, outputDirectory);
        foreach (var writer in plan.Assignments.Select(a => a.Writer).Concat(plan.Rules.Select(r => r.Writer)).Distinct())
        {
            var assignment = plan.Assignments.FirstOrDefault(a => a.Writer == writer) ?? new WriterAssignment(writer, []);
            foreach (var batch in Batches(assignment, [.. plan.Rules.Where(r => r.Writer == writer)], name, groupOf))
            {
                var request = new WriteRequest(batch.Edits, records, modlist, outputDirectory, batch.Name, batch.Group, batch.Plugin, batch.Rules);
                var writing = Since.Now();
                if (Untrusted.Try(() => assignment.Writer.Write(request), out var error) is { } result)
                {
                    log.Wrote(writer.Info.DisplayName, result.Files.Count, result.Problems.Count, writing);
                    files.AddRange(result.Files);
                    problems.AddRange(result.Problems.Select(p => $"{writer.Info.DisplayName}: {p}"));
                    complete &= result.Files.Count > 0;
                }
                else
                {
                    problems.Add($"{writer.Info.DisplayName} failed: {error?.Message}");
                    complete = false;
                }
            }
        }
        var exported = new ExportResult([.. files.Distinct(StringComparer.OrdinalIgnoreCase)], [.. problems.Distinct(StringComparer.Ordinal)], complete);
        log.Exported(exported.Files.Count, exported.Problems.Count, started);
        return exported;
    }

    private sealed record Batch(string Name, string? Group, ModKey? Plugin, IReadOnlyList<Edit> Edits, IReadOnlyList<WrittenRule>? Rules = null);

    // by group, then by the plugin that creates each target record; rules by group alone, as they span plugins
    private static IEnumerable<Batch> Batches(WriterAssignment assignment, List<RuleAssignment> rules, string name, Func<EditOrigin, string>? groupOf) =>
        groupOf is null || assignment.Writer.Info.OneFile
            ? [new Batch(name, null, null, [.. assignment.Edits.Select(e => e.Edit)], rules.Count > 0 ? [.. rules.Select(r => r.Rule)] : null)]
            :
            [
                .. assignment.Edits
                    .GroupBy(e => (Group: FileNames.Safe(groupOf(e.Origin)), e.Edit.Target.ModKey))
                    .OrderBy(g => g.Key.Group, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(g => g.Key.ModKey.FileName.String, StringComparer.OrdinalIgnoreCase)
                    .Select(g => new Batch($"{g.Key.Group} - {g.Key.ModKey.Name}", g.Key.Group, g.Key.ModKey, [.. g.Select(e => e.Edit)])),
                .. rules.GroupBy(r => FileNames.Safe(groupOf(r.Origin)))
                    .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
                    .Select(g => new Batch(g.Key, g.Key, null, [], [.. g.Select(r => r.Rule)])),
            ];
}
