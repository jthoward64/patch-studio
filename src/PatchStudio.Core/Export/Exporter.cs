// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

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
    /// <param name="perPlugin">Each writer writes a file for each plugin whose records it changes, named "name - plugin".</param>
    public static ExportResult Export(
        ExportPlan plan, IReadOnlyDictionary<FormKey, IRecordContext> records, IModlistContext modlist, string outputDirectory, string name, bool perPlugin = false)
    {
        var files = new List<string>();
        var problems = plan.Unexpressed.Select(e => $"{e.Edit}: no chosen format can express this").ToList();
        var complete = true;
        foreach (var (assignment, fileName, edits) in Batches(plan, name, perPlugin))
        {
            var request = new WriteRequest(edits, records, modlist, outputDirectory, fileName);
            if (Untrusted.Try(() => assignment.Writer.Write(request), out var error) is { } result)
            {
                files.AddRange(result.Files);
                problems.AddRange(result.Problems.Select(p => $"{assignment.Writer.Info.DisplayName}: {p}"));
                complete &= result.Files.Count > 0;
            }
            else
            {
                problems.Add($"{assignment.Writer.Info.DisplayName} failed: {error?.Message}");
                complete = false;
            }
        }
        return new ExportResult(files, problems, complete);
    }

    // by the plugin that creates each target record, in its file name's order
    private static IEnumerable<(WriterAssignment Assignment, string Name, IReadOnlyList<Edit> Edits)> Batches(ExportPlan plan, string name, bool perPlugin) =>
        plan.Assignments.SelectMany(a => perPlugin
            ? a.Edits.GroupBy(e => e.Edit.Target.ModKey)
                .OrderBy(g => g.Key.FileName.String, StringComparer.OrdinalIgnoreCase)
                .Select(g => (a, $"{name} - {g.Key.Name}", (IReadOnlyList<Edit>)[.. g.Select(e => e.Edit)]))
            : [(a, name, (IReadOnlyList<Edit>)[.. a.Edits.Select(e => e.Edit)])]);
}
