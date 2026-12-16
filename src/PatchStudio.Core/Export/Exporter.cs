// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using Microsoft.Extensions.Logging;
using PatchStudio.Core.Logging;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Export;

/// <param name="Files">Paths written, relative to the output folder.</param>
/// <param name="Problems">What was not written and why.</param>
/// <param name="Complete">Every writer with Edits to write wrote something.</param>
public sealed record ExportResult(IReadOnlyList<string> Files, IReadOnlyList<Problem> Problems, bool Complete = true)
{
    /// <summary>The places the writers gave the project's own forms that had none.</summary>
    public IdRegistry Placed { get; init; } = IdRegistry.Empty;
}

public static class Exporter
{
    /// <summary>Runs each writer in the plan; one that fails is reported and the rest still write.</summary>
    /// <param name="plan">Which writer writes which Edits.</param>
    /// <param name="records">The records the Edits target.</param>
    /// <param name="modlist">The modlist exported from.</param>
    /// <param name="outputDirectory">Laid out like the data folder.</param>
    /// <param name="nameOf">The name each writer writes its file under.</param>
    public static ExportResult Export(
        ExportPlan plan, IReadOnlyDictionary<FormKey, IRecordContext> records, IModlistContext modlist, string outputDirectory, Func<IWriter, string> nameOf)
    {
        var files = new List<string>();
        var problems = plan.Unexpressed.Select(e => ProjectRecords.Names(e.Edit) ? (Problem)new NeedsPlugin(e.Edit) : new Unexpressible(e.Edit, plan.Causes[e])).Concat(plan.Notes).ToList();
        var complete = true;
        var placed = IdRegistry.Empty;
        var log = Log.For("Export");
        var started = Since.Now();
        var edits = plan.Assignments.Sum(a => a.Edits.Count);
        if (log.IsEnabled(LogLevel.Information))
        {
            log.Exporting(edits, plan.Assignments.Count, string.Join(", ", plan.Assignments.Select(a => nameOf(a.Writer)).Distinct()), outputDirectory);
        }
        foreach (var writer in plan.Assignments.Select(a => a.Writer).Concat(plan.Rules.Select(r => r.Writer)).Distinct())
        {
            var assignment = plan.Assignments.FirstOrDefault(a => a.Writer == writer) ?? new WriterAssignment(writer, []);
            List<RuleAssignment> rules = [.. plan.Rules.Where(r => r.Writer == writer)];
            var request = new WriteRequest([.. assignment.Edits.Select(e => e.Edit)], records, modlist, outputDirectory, nameOf(writer), Rules: rules.Count > 0 ? [.. rules.Select(r => r.Rule)] : null);
            var writing = Since.Now();
            if (Untrusted.Run(() => assignment.Writer is IPlacingWriter placing ? placing.Place(request) : (assignment.Writer.Write(request), IdRegistry.Empty))
                .TryGet(out var written, out var error))
            {
                var (result, places) = written;
                placed = placed.With(places);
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
        var exported = new ExportResult([.. files.Distinct(StringComparer.OrdinalIgnoreCase)], [.. problems.Distinct()], complete) { Placed = placed };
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

}
