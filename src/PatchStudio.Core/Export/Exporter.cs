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
public sealed record ExportResult(IReadOnlyList<string> Files, IReadOnlyList<Problem> Problems, bool Complete = true);

public static class Exporter
{
    /// <summary>Starts the name of each batch written per group, so frameworks reading files in name order read them after the rest.</summary>
    public const string LoadLastPrefix = "zz_";

    /// <summary>Runs each writer in the plan; one that fails is reported and the rest still write.</summary>
    /// <param name="plan">Which writer writes which Edits.</param>
    /// <param name="records">The records the Edits target.</param>
    /// <param name="modlist">The modlist exported from.</param>
    /// <param name="outputDirectory">Laid out like the data folder.</param>
    /// <param name="name">Base name for the files written.</param>
    /// <param name="groupOf">
    /// The group of an Edit's origin, to write a batch per group and patched plugin; null to write each writer's Edits under <paramref name="name"/>.
    /// </param>
    /// <param name="loadLast">Whether each batch written per group gets a name starting with <see cref="LoadLastPrefix"/>.</param>
    public static ExportResult Export(
        ExportPlan plan, IReadOnlyDictionary<FormKey, IRecordContext> records, IModlistContext modlist, string outputDirectory, string name,
        Func<EditOrigin, string>? groupOf, bool loadLast = false)
    {
        var files = new List<string>();
        var problems = plan.Unexpressed.Select(e => ProjectRecords.Names(e.Edit) ? (Problem)new NeedsPlugin(e.Edit) : new Unexpressible(e.Edit, plan.Causes[e])).Concat(plan.Notes).ToList();
        var complete = true;
        var log = Log.For("Export");
        var started = Since.Now();
        var edits = plan.Assignments.Sum(a => a.Edits.Count);
        log.Exporting(edits, plan.Assignments.Count, name, outputDirectory);
        foreach (var writer in plan.Assignments.Select(a => a.Writer).Concat(plan.Rules.Select(r => r.Writer)).Distinct())
        {
            var assignment = plan.Assignments.FirstOrDefault(a => a.Writer == writer) ?? new WriterAssignment(writer, []);
            foreach (var batch in Batches(assignment, [.. plan.Rules.Where(r => r.Writer == writer)], name, groupOf, loadLast ? LoadLastPrefix : ""))
            {
                var request = new WriteRequest(batch.Edits, records, modlist, outputDirectory, batch.Name, batch.Group, batch.Plugin, batch.Rules);
                var writing = Since.Now();
                if (Untrusted.Run(() => assignment.Writer.Write(request)).TryGet(out var result, out var error))
                {
                    log.Wrote(writer.Info.DisplayName, result.Files.Count, result.Problems.Count, writing);
                    files.AddRange(result.Files);
                    problems.AddRange(result.Problems.Select(p => new FromWriter(writer.Info, p)));
                    complete &= result.Files.Count > 0;
                }
                else
                {
                    problems.Add(new WriterFailed(writer.Info, error));
                    complete = false;
                }
            }
        }
        var exported = new ExportResult([.. files.Distinct(StringComparer.OrdinalIgnoreCase)], [.. problems.Distinct()], complete);
        log.Exported(exported.Files.Count, exported.Problems.Count, started);
        if (exported.Problems.Count <= ProblemsListed)
        {
            foreach (var problem in exported.Problems)
            {
                log.ExportProblem(problem);
            }
        }
        else
        {
            foreach (var (kind, count) in exported.Problems.CountBy(p => (p is FromWriter from ? from.Problem : p).GetType().Name).OrderByDescending(k => k.Value))
            {
                log.ExportProblems(count, kind);
            }
        }
        return exported;
    }

    // more problems than this are logged as a count of each kind
    private const int ProblemsListed = 5;

    private sealed record Batch(string Name, string? Group, ModKey? Plugin, IReadOnlyList<Edit> Edits, IReadOnlyList<WrittenRule>? Rules = null);

    // by group, then by the plugin that creates each target record; rules by group alone, as they span plugins
    private static IEnumerable<Batch> Batches(WriterAssignment assignment, List<RuleAssignment> rules, string name, Func<EditOrigin, string>? groupOf, string prefix) =>
        groupOf is null || assignment.Writer.Info.OneFile
            ? [new Batch(name, null, null, [.. assignment.Edits.Select(e => e.Edit)], rules.Count > 0 ? [.. rules.Select(r => r.Rule)] : null)]
            :
            [
                .. assignment.Edits
                    .GroupBy(e => (Group: FileNames.Safe(groupOf(e.Origin)), e.Edit.Target.ModKey))
                    .OrderBy(g => g.Key.Group, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(g => g.Key.ModKey.FileName.String, StringComparer.OrdinalIgnoreCase)
                    .Select(g => new Batch($"{prefix}{g.Key.Group} - {g.Key.ModKey.FileName}", g.Key.Group, g.Key.ModKey, [.. g.Select(e => e.Edit)])),
                .. rules.GroupBy(r => FileNames.Safe(groupOf(r.Origin)))
                    .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
                    .Select(g => new Batch(prefix + g.Key, g.Key, null, [], [.. g.Select(r => r.Rule)])),
            ];
}
